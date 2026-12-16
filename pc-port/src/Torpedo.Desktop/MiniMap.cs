using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed class MiniMap : Control
{
    private readonly Simulation game;
    private readonly OriginalArt art;
    private readonly SeaCanvasBase sea;
    private RectangleF mapBounds, visible;
    private Bitmap? buffer;
    private int magnification = 1;
    private int wheelDelta;
    internal bool IsMagnified => magnification > 1;

    public MiniMap(Simulation game, OriginalArt art, SeaCanvasBase sea)
    {
        this.game = game; this.art = art; this.sea = sea; DoubleBuffered = true; BackColor = Color.FromArgb(0, 40, 40);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    private RectangleF Viewport()
    {
        // Only the original 1× artwork includes the extra sampling row and column.
        float width = game.Map.IsCustom || IsMagnified ? game.Map.Width : 1200;
        float height = game.Map.IsCustom || IsMagnified ? game.Map.Height : 2400;
        float w = width / magnification, h = height / magnification;
        var center = sea.Follow ? game.Player.Position : sea.Camera.Center;
        return new(Math.Clamp((float)center.X - w / 2, 0, width - w),
            Math.Clamp((float)center.Y - h / 2, 0, height - h), w, h);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        wheelDelta += e.Delta;
        int step = SystemInformation.MouseWheelScrollDelta;
        while (Math.Abs(wheelDelta) >= step)
        {
            magnification = Math.Clamp(wheelDelta > 0 ? magnification * 2 : magnification / 2, 1, 16);
            wheelDelta -= Math.Sign(wheelDelta) * step;
        }
        if (e is HandledMouseEventArgs handled) handled.Handled = true;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); var g = e.Graphics; OriginalArt.Configure(g);
        var (size, chart) = OriginalArt.StrategicLayout(game.Map, true);
        float scale = Math.Min(Width / (float)size.Width, Height / (float)size.Height);
        if (scale <= 0) return;
        if (buffer == null || buffer.Size != size)
        {
            buffer?.Dispose();
            buffer = new Bitmap(size.Width, size.Height);
        }
        visible = Viewport();
        using (var mapGraphics = Graphics.FromImage(buffer)) art.PaintStrategicMap(mapGraphics, game, true, visible);
        float width = size.Width * scale, height = size.Height * scale;
        float x = (Width - width) / 2, y = (Height - height) / 2;
        g.DrawImage(buffer, new RectangleF(x, y, width, height));
        mapBounds = new(x + chart.X * scale, y + chart.Y * scale, chart.Width * scale, chart.Height * scale);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e); if (!mapBounds.Contains(e.Location)) return;
        var target = new WorldPoint(visible.X + (e.X - mapBounds.X) / mapBounds.Width * visible.Width,
            visible.Y + (e.Y - mapBounds.Y) / mapBounds.Height * visible.Height);
        sea.Follow = false;
        sea.CenterOn(target);
        Invalidate();
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e); sea.Recenter(); Invalidate(); }
    internal void ReplayClick(int x,int y) => OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
    internal void ReplayZoom(int delta) => OnMouseWheel(new MouseEventArgs(MouseButtons.None, 0, 0, 0, delta));
    internal void SmokeNavigation(string path)
    {
        var (size, chart) = OriginalArt.StrategicLayout(game.Map, true);
        Size = size * 2;
        using var image = new Bitmap(Width, Height);
        void Wheel(int steps) => OnMouseWheel(new HandledMouseEventArgs(MouseButtons.None, 0, Width / 2, Height / 2,
            steps * SystemInformation.MouseWheelScrollDelta));
        sea.Follow = true;
        var zoom = sea.Camera.Zoom;
        Wheel(2);
        DrawToBitmap(image, ClientRectangle);
        image.Save(path);
        if (!sea.Follow || !visible.Contains((float)game.Player.Position.X, (float)game.Player.Position.Y))
            throw new InvalidOperationException("放大小地图后未跟随潜艇。");
        sea.Follow = false;
        sea.CenterOn(new(game.Map.Width - 1, 0));
        Wheel(5);
        DrawToBitmap(image, ClientRectangle);
        if (magnification != 16 || visible.Top != 0 || visible.Right != game.Map.Width)
            throw new InvalidOperationException("小地图越界。");
        OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, chart.X * 2 + chart.Width, chart.Y * 2 + chart.Height, 0));
        if (sea.Follow || sea.Camera.Center.Distance(new(visible.X + visible.Width / 2, visible.Y + visible.Height / 2)) > .01)
            throw new InvalidOperationException("小地图定位偏差。");
        Wheel(-6);
        if (IsMagnified || sea.Camera.Zoom != zoom || sea.Follow)
            throw new InvalidOperationException("小地图缩放影响主地图。");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) buffer?.Dispose();
        base.Dispose(disposing);
    }
}
