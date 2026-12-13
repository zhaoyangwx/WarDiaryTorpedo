using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed class MiniMap : Control
{
    private readonly Simulation game;
    private readonly OriginalArt art;
    private readonly SeaCanvas? sea;
    private readonly Direct2DSeaCanvas? d2dSea;
    private RectangleF mapBounds;
    private Bitmap? buffer;
    public MiniMap(Simulation game, OriginalArt art, SeaCanvas sea)
    {
        this.game = game; this.art = art; this.sea = sea; DoubleBuffered = true; BackColor = Color.FromArgb(0, 40, 40);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }
    public MiniMap(Simulation game, OriginalArt art, Direct2DSeaCanvas d2dSea)
    {
        this.game = game; this.art = art; this.d2dSea = d2dSea; DoubleBuffered = true; BackColor = Color.FromArgb(0, 40, 40);
        SetStyle(ControlStyles.ResizeRedraw, true);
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
        using (var mapGraphics = Graphics.FromImage(buffer)) art.PaintStrategicMap(mapGraphics, game, true);
        float width = size.Width * scale, height = size.Height * scale;
        float x = (Width - width) / 2, y = (Height - height) / 2;
        g.DrawImage(buffer, new RectangleF(x, y, width, height));
        mapBounds = new(x + chart.X * scale, y + chart.Y * scale, chart.Width * scale, chart.Height * scale);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e); if (!mapBounds.Contains(e.Location)) return;
        var target = new WorldPoint((e.X - mapBounds.X) / mapBounds.Width * (game.Map.IsCustom ? game.Map.Width : 1200),
            (e.Y - mapBounds.Y) / mapBounds.Height * (game.Map.IsCustom ? game.Map.Height : 2400));
        if (sea != null) { sea.Follow = false; sea.CenterOn(target); }
        else if (d2dSea != null) { d2dSea.Follow = false; d2dSea.CenterOn(target); }
        Invalidate();
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e); sea?.Recenter(); d2dSea?.Recenter(); Invalidate(); }
    protected override void Dispose(bool disposing)
    {
        if (disposing) buffer?.Dispose();
        base.Dispose(disposing);
    }
}
