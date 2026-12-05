using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed class RegionalMapPicker : Control
{
    private readonly Bitmap bitmap;
    private readonly LegacyMap map;
    private readonly RegionalPlace[] places;
    private Point origin;
    public Rectangle TileSelection { get; private set; }

    public RegionalMapPicker(Bitmap bitmap, LegacyMap map, RegionalPlace[] places)
    {
        this.bitmap = bitmap;
        this.map = map;
        this.places = places;
        TileSelection = new(0, 0, map.Columns - 1, map.Rows - 1);
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(17, 33, 39);
    }

    private RectangleF PictureBounds
    {
        get
        {
            float scale = Math.Min(Width / (float)bitmap.Width, Height / (float)bitmap.Height);
            float w = bitmap.Width * scale, h = bitmap.Height * scale;
            return new((Width - w) / 2, (Height - h) / 2, w, h);
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var bounds = PictureBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        OriginalArt.Configure(e.Graphics);
        e.Graphics.DrawImage(bitmap, bounds);
        foreach (var place in places)
        {
            if (place.TileSprite != 0) continue;
            float px = bounds.Left + (float)(place.Position.X / map.Width * bounds.Width);
            float py = bounds.Top + (float)(place.Position.Y / map.Height * bounds.Height);
            e.Graphics.FillRectangle(place.Port ? Brushes.Gold : Brushes.Bisque, px - 1, py - 1, place.Port ? 4 : 2, place.Port ? 4 : 2);
        }
        float x = bounds.Width / (map.Columns - 1), y = bounds.Height / (map.Rows - 1);
        using var pen = new Pen(Color.Gold, 2);
        e.Graphics.DrawRectangle(pen, bounds.Left + TileSelection.X * x, bounds.Top + TileSelection.Y * y,
            TileSelection.Width * x, TileSelection.Height * y);
    }
    private Point Tile(Point p)
    {
        var bounds = PictureBounds;
        return new(Math.Clamp((int)((p.X - bounds.Left) / bounds.Width * (map.Columns - 1)), 0, map.Columns - 2),
            Math.Clamp((int)((p.Y - bounds.Top) / bounds.Height * (map.Rows - 1)), 0, map.Rows - 2));
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !PictureBounds.Contains(e.Location)) return;
        origin = Tile(e.Location); Capture = true;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!Capture || (e.Button & MouseButtons.Left) == 0) return;
        var end = Tile(e.Location);
        TileSelection = Rectangle.FromLTRB(Math.Min(origin.X, end.X), Math.Min(origin.Y, end.Y),
            Math.Max(origin.X, end.X) + 1, Math.Max(origin.Y, end.Y) + 1);
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left) Capture = false;
    }
}
