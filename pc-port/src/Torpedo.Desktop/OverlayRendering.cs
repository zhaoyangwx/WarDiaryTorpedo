using System.Drawing.Drawing2D;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class SeaCanvas
{
    private readonly Dictionary<(Color Color, DashStyle Style), Pen> overlayPens = [];
    private readonly Dictionary<Pen, GraphicsPath> overlayPaths = [];
    private readonly List<(Bitmap Stamp, int X, int Y)> overlayStamps = [];
    private readonly Dictionary<(int Rx, int Ry, Color Color, DashStyle Style, int Dpi), (Bitmap Image, int Pad)> ringStamps = [];
    private readonly List<(string Text, Rectangle Bounds, Color Color)> overlayLabels = [];
    private readonly Dictionary<(Color Color, string Text), Bitmap> overlayLabelBitmaps = [];
    private int overlayDpi;
    private Font? overlayLabelFont;
    private Bitmap? overlayLayerCache;
    private (int Width, int Height, WorldPoint Center, double Zoom, bool Detect, bool Events, int Bucket, int Dpi) overlayCacheKey;

    private Pen OverlayPen(Color color, DashStyle style = DashStyle.Dash)
    {
        if (overlayDpi != DeviceDpi)
        {
            foreach (var old in overlayPens.Values) old.Dispose();
            overlayPens.Clear();
            foreach (var old in overlayPaths.Values) old.Dispose();
            overlayPaths.Clear();
            foreach (var bmp in overlayLabelBitmaps.Values) bmp.Dispose();
            overlayLabelBitmaps.Clear();
            foreach (var stamp in ringStamps.Values) stamp.Image.Dispose();
            ringStamps.Clear();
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
            int irx = Math.Max(1, (int)Math.Round(rx)), iry = Math.Max(1, (int)Math.Round(ry));
            if (irx <= 512 && iry <= 512)
            {
                var stampKey = (irx, iry, pen.Color, pen.DashStyle, DeviceDpi);
                if (!ringStamps.TryGetValue(stampKey, out var stamp))
                {
                    if (ringStamps.Count >= 256)
                    {
                        foreach (var old in ringStamps.Values) old.Image.Dispose();
                        ringStamps.Clear();
                    }
                    int pad = (int)Math.Ceiling(pen.Width) + 1;
                    var bmp = new Bitmap(irx * 2 + pad * 2, iry * 2 + pad * 2, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    using (var g = Graphics.FromImage(bmp))
                    {
                        OriginalArt.Configure(g);
                        g.Clear(Color.Transparent);
                        using var p = new GraphicsPath();
                        p.AddEllipse(pad, pad, irx * 2, iry * 2);
                        g.DrawPath(pen, p);
                    }
                    stamp = (bmp, pad);
                    ringStamps.Add(stampKey, stamp);
                }
                overlayStamps.Add((stamp.Image, (int)Math.Round(screen.X) - irx - stamp.Pad, (int)Math.Round(screen.Y) - iry - stamp.Pad));
                return true;
            }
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
        if (overlayLabels.Count >= 256) return;
        int width = Math.Max(1, (int)(Font.Height * (text.Length * .82 + 1)));
        int lx = (int)Math.Round(x), ly = (int)Math.Round(y);
        if (lx + width <= 0 || lx >= Width || ly + Font.Height <= 0 || ly >= Height) return;
        overlayLabels.Add((text, new Rectangle(lx, ly, width, Font.Height), color));
    }

    private void DrawOverlays(Graphics graphics)
    {
        if (!game.State.ShowDetectionRanges && !game.State.ShowEventBoundaries) return;
        if (Width <= 0 || Height <= 0) return;
        if (!ReferenceEquals(overlayLabelFont, Font))
        {
            foreach (var bmp in overlayLabelBitmaps.Values) bmp.Dispose();
            overlayLabelBitmaps.Clear();
            overlayLabelFont = Font;
            overlayLayerCache?.Dispose();
            overlayLayerCache = null;
        }
        bool canCacheLayer = game.State.Paused || game.NoticePaused;
        if (canCacheLayer)
        {
            var key = (Width, Height, Camera.Center, Camera.Zoom, game.State.ShowDetectionRanges, game.State.ShowEventBoundaries, 0, DeviceDpi);
            if (overlayLayerCache == null || overlayLayerCache.Width != Width || overlayLayerCache.Height != Height || overlayCacheKey != key)
            {
                if (overlayLayerCache == null || overlayLayerCache.Width != Width || overlayLayerCache.Height != Height)
                {
                    overlayLayerCache?.Dispose();
                    overlayLayerCache = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                }
                overlayCacheKey = key;
                using var layer = Graphics.FromImage(overlayLayerCache);
                OriginalArt.Configure(layer);
                layer.Clear(Color.Transparent);
                RenderOverlaysTo(layer);
            }
            graphics.DrawImageUnscaled(overlayLayerCache, 0, 0);
            return;
        }
        RenderOverlaysTo(graphics);
    }

    private void RenderOverlaysTo(Graphics target)
    {
        overlayLabels.Clear();
        overlayStamps.Clear();
        foreach (var path in overlayPaths.Values) path.Reset();
        QueueEventBoundaries();
        QueueDetectionRanges();
        for (int i = 0; i < overlayStamps.Count; i++)
        {
            var st = overlayStamps[i];
            target.DrawImageUnscaled(st.Stamp, st.X, st.Y);
        }
        foreach (var (pen, path) in overlayPaths)
            if (path.PointCount != 0) target.DrawPath(pen, path);
        foreach (var (text, bounds, color) in overlayLabels)
        {
            var bmpKey = (color, text);
            if (!overlayLabelBitmaps.TryGetValue(bmpKey, out var bmp))
            {
                if (overlayLabelBitmaps.Count >= 256)
                {
                    foreach (var old in overlayLabelBitmaps.Values) old.Dispose();
                    overlayLabelBitmaps.Clear();
                }
                var sz = TextRenderer.MeasureText(target, text, Font, Size.Empty, TextFormatFlags.NoPrefix);
                bmp = new Bitmap(Math.Max(1, sz.Width), Math.Max(1, Math.Max(sz.Height, Font.Height)), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.FromArgb(14, 30, 38));
                    TextRenderer.DrawText(g, text, Font, Point.Empty, color, Color.FromArgb(14, 30, 38),
                        TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                }
                overlayLabelBitmaps.Add(bmpKey, bmp);
            }
            int drawW = Math.Min(bmp.Width, bounds.Width);
            target.DrawImage(bmp, bounds.X, bounds.Y, new Rectangle(0, 0, drawW, bmp.Height), GraphicsUnit.Pixel);
        }
        DrawEventLegend(target);
        DrawDetectionLegend(target);
    }
}
