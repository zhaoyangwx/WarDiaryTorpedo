using System.Drawing.Drawing2D;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class SeaCanvas
{
    private readonly Dictionary<(Color Color, DashStyle Style), Pen> overlayPens = [];
    private readonly Dictionary<Pen, GraphicsPath> overlayPaths = [];
    private readonly List<(string Text, Rectangle Bounds, Color Color)> overlayLabels = [];
    private int overlayDpi;

    private Pen OverlayPen(Color color, DashStyle style = DashStyle.Dash)
    {
        if (overlayDpi != DeviceDpi)
        {
            foreach (var old in overlayPens.Values) old.Dispose();
            overlayPens.Clear();
            foreach (var old in overlayPaths.Values) old.Dispose();
            overlayPaths.Clear();
            overlayDpi = DeviceDpi;
        }
        var key = (color, style);
        if (!overlayPens.TryGetValue(key, out var pen))
            overlayPens.Add(key, pen = new Pen(color, Math.Max(1, DeviceDpi / 96f)) { DashStyle = style });
        return pen;
    }

    private bool QueueOverlayBoundary(WorldPoint screen, float rx, float ry, bool circle, Pen pen)
    {
        if (rx <= 0 || ry <= 0 || screen.X + rx < 0 || screen.X - rx > Width ||
            screen.Y + ry < 0 || screen.Y - ry > Height) return false;
        double farX = Math.Max(Math.Abs(screen.X), Math.Abs(screen.X - Width)) / rx;
        double farY = Math.Max(Math.Abs(screen.Y), Math.Abs(screen.Y - Height)) / ry;
        if (circle)
        {
            double nearX = (screen.X - Math.Clamp(screen.X, 0, Width)) / rx;
            double nearY = (screen.Y - Math.Clamp(screen.Y, 0, Height)) / ry;
            if (farX * farX + farY * farY < 1 || nearX * nearX + nearY * nearY > 1) return false;
        }
        else
        {
            if (farX < 1 && farY < 1) return false;
        }
        if (!overlayPaths.TryGetValue(pen, out var path)) overlayPaths.Add(pen, path = new GraphicsPath());
        var bounds = new RectangleF((float)screen.X - rx, (float)screen.Y - ry, rx * 2, ry * 2);
        if (circle) path.AddEllipse(bounds);
        else path.AddRectangle(bounds);
        return true;
    }

    private void QueueOverlayLabel(string text, double x, double y, Color color)
    {
        int width = Math.Min(Width, Math.Max(1, (int)(Font.Height * (text.Length * .82 + 1))));
        var bounds = new Rectangle((int)Math.Clamp(x, 0, Math.Max(0, Width - width)),
            (int)Math.Clamp(y, 0, Math.Max(0, Height - Font.Height)), width, Font.Height);
        foreach (var prior in overlayLabels)
            if (prior.Bounds.IntersectsWith(bounds)) return;
        overlayLabels.Add((text, bounds, color));
    }

    private void DrawOverlays(Graphics graphics)
    {
        if (!game.State.ShowDetectionRanges && !game.State.ShowEventBoundaries) return;
        overlayLabels.Clear();
        foreach (var path in overlayPaths.Values) path.Reset();
        QueueEventBoundaries();
        QueueDetectionRanges();
        foreach (var (pen, path) in overlayPaths)
            if (path.PointCount != 0) graphics.DrawPath(pen, path);
        foreach (var (text, bounds, color) in overlayLabels)
            TextRenderer.DrawText(graphics, text, Font, bounds, color, Color.FromArgb(14, 30, 38),
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        DrawEventLegend(graphics);
        DrawDetectionLegend(graphics);
    }
}
