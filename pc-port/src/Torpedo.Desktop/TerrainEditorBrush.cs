using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class TerrainEditor
{
    private static readonly string[] DepthNames = ["深水", "中水", "浅水", "陆地"];

    private void AddTerrainTools(FlowLayoutPanel toolbar)
    {
        for (int value = -1; value <= 3; value++)
        {
            int tool = value;
            string name = value < 0 ? "不选" : DepthNames[value];
            var icon = new Bitmap(36, 36);
            using (var graphics = Graphics.FromImage(icon))
            {
                graphics.Clear(Color.FromArgb(17, 33, 39));
                OriginalArt.Configure(graphics);
                if (value < 0)
                    graphics.DrawLine(Pens.Gainsboro, 8, 27, 27, 8);
                else
                {
                    byte packed = (byte)(value * 0x55);
                    art.EnsureMap(new LegacyMap([2, 0, 2, packed, packed, packed, packed], true));
                    graphics.DrawImage(art.Map, new Rectangle(Point.Empty, icon.Size), 0, 0,
                        art.Map.Width, art.Map.Height, GraphicsUnit.Pixel);
                }
            }
            var button = new Button
            {
                AccessibleName = name, Size = new(46, 46), Margin = new(2, 3, 2, 3),
                FlatStyle = FlatStyle.Flat, BackColor = BackColor, UseVisualStyleBackColor = false,
            };
            button.Paint += (_, e) =>
            {
                OriginalArt.Configure(e.Graphics);
                int padding = Math.Max(5, button.DeviceDpi / 24);
                var bounds = Rectangle.Inflate(button.ClientRectangle, -padding, -padding);
                if (bounds.Width > 0 && bounds.Height > 0)
                    e.Graphics.DrawImage(icon, bounds, 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel);
            };
            button.Disposed += (_, _) => icon.Dispose();
            button.Click += (_, _) => SelectTerrain(tool);
            terrainHints.SetToolTip(button, name);
            terrainTools.Add(button);
            toolbar.Controls.Add(button);
        }
        SelectTerrain(selectedDepth);
    }

    private void SelectTerrain(int value)
    {
        if (value < 0) { SetDockMode(DockMode.Inspect); return; }
        CancelDockMove();
        placeTool = null;
        editPlaces = false;
        view.Cursor = Cursors.Default;
        if (dockMode != DockMode.Inspect)
        {
            dockMode = DockMode.Inspect;
            RefreshPlaces();
        }
        foreach (var button in dockModeButtons.Values.Concat(dockPalette.Values)) MarkDockButton(button, false);
        selectedDepth = value;
        UpdateStatus();
        for (int index = 0; index < terrainTools.Count; index++)
        {
            bool selected = index == value + 1;
            terrainTools[index].FlatAppearance.BorderColor = selected ? Color.Gold : Color.FromArgb(86, 110, 116);
            terrainTools[index].FlatAppearance.BorderSize = selected ? 3 : 1;
        }
        view.Invalidate();
    }

    private Point DepthSample(WorldPoint point) => new(
        (int)((Math.Clamp(point.X, 0, map.Width) + 6) / 12),
        (int)((Math.Clamp(point.Y, 0, map.Height) + 6) / 12));

    private Rectangle BrushSamples(Point sample)
    {
        int width = (int)brush.Value;
        return new(sample.X - width / 2, sample.Y - width / 2, width, width);
    }

    private void DrawGrid(Graphics graphics)
    {
        var start = camera.ScreenToWorld(default);
        var end = camera.ScreenToWorld(new(view.Width, view.Height));
        var low = camera.Project(new(camera.Wrapping ? start.X : Math.Max(0, start.X), Math.Max(0, start.Y)));
        var high = camera.Project(new(camera.Wrapping ? end.X : Math.Min(map.Width, end.X), Math.Min(map.Height, end.Y)));
        using var major = new Pen(Color.FromArgb(108, 205, 233, 237));
        using var minor = new Pen(Color.FromArgb(46, 205, 233, 237));
        Lines(24, 0, major);
        if (camera.Zoom >= 2) Lines(12, 6, minor);
        void Lines(int spacing, int offset, Pen pen)
        {
            for (int x = Math.Max(camera.Wrapping ? int.MinValue : offset, (int)Math.Ceiling((start.X - offset) / spacing) * spacing + offset);
                x <= (camera.Wrapping ? end.X : Math.Min(map.Width, end.X)); x += spacing)
            {
                float screen = (float)camera.WorldToScreen(new(x, 0)).X;
                graphics.DrawLine(pen, screen, (float)low.Y, screen, (float)high.Y);
            }
            for (int y = Math.Max(offset, (int)Math.Ceiling((start.Y - offset) / spacing) * spacing + offset);
                y <= Math.Min(map.Height, end.Y); y += spacing)
            {
                float screen = (float)camera.WorldToScreen(new(0, y)).Y;
                graphics.DrawLine(pen, (float)low.X, screen, (float)high.X, screen);
            }
        }
    }

    private void DrawBrushOutline(Graphics graphics)
    {
        if (selectedDepth < 0 || drag != null || hover is not Point cursor) return;
        var position = World(cursor);
        if (!Inside(position)) return;
        var samples = BrushSamples(DepthSample(position));
        var top = camera.WorldToScreen(new(camera.Wrapping ? samples.Left * 12 - 6 : Math.Max(0, samples.Left * 12 - 6), Math.Max(0, samples.Top * 12 - 6)));
        var bottom = camera.WorldToScreen(new(camera.Wrapping ? samples.Right * 12 - 6 : Math.Min(map.Width, samples.Right * 12 - 6), Math.Min(map.Height, samples.Bottom * 12 - 6)));
        var bounds = RectangleF.FromLTRB((float)top.X, (float)top.Y, (float)bottom.X, (float)bottom.Y);
        using var shadow = new Pen(Color.FromArgb(220, 0, 0, 0), 3);
        graphics.DrawRectangle(shadow, bounds.X, bounds.Y, bounds.Width, bounds.Height);
        graphics.DrawRectangle(Pens.White, bounds.X, bounds.Y, bounds.Width, bounds.Height);
    }

    private void DrawDepthLabels(Graphics graphics)
    {
        Point first = DepthSample(World(Point.Empty));
        Point last = DepthSample(World(new(view.Width, view.Height)));
        if (camera.Wrapping && last.X < first.X) last.X += map.Width / 12;
        const TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        for (int y = first.Y; y <= last.Y; y++)
        {
            for (int x = first.X; x <= last.X; x++)
            {
                int worldX = x * 12, worldY = y * 12;
                var top = camera.WorldToScreen(new(camera.Wrapping ? worldX - 6 : Math.Max(0, worldX - 6), Math.Max(0, worldY - 6)));
                var bottom = camera.WorldToScreen(new(map.WrapX ? worldX + 6 : Math.Min(map.Width, worldX + 6), Math.Min(map.Height, worldY + 6)));
                var bounds = Rectangle.FromLTRB((int)Math.Ceiling(top.X), (int)Math.Ceiling(top.Y),
                    (int)Math.Floor(bottom.X), (int)Math.Floor(bottom.Y));
                bounds.Intersect(view.ClientRectangle);
                if (bounds.Width < Font.Height * 2 || bounds.Height < Font.Height) continue;
                int terrain = map.DepthAt(map.WrapX ? map.NormalizeX(worldX) : Math.Min(worldX, map.Width - 1), Math.Min(worldY, map.Height - 1));
                TextRenderer.DrawText(graphics, DepthNames[terrain], Font, bounds, Color.WhiteSmoke, flags);
            }
        }
    }
}
