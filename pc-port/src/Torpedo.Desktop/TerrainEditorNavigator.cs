using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class TerrainEditor
{
    private readonly MapView navigator = new() { Dock = DockStyle.Top, Height = 190, Cursor = Cursors.Cross };
    private Bitmap? overview;
    private LegacyMap? overviewMap;
    private int overviewRevision;
    private RegionalPlace[]? overviewPlaces;
    private PointF? navigationOffset;

    private readonly Splitter sidebarGrip = new()
    {
        Dock = DockStyle.Right, Width = 6, BackColor = Color.FromArgb(74, 101, 110),
        AccessibleName = "调整右栏宽度"
    };

    private void AddNavigator()
    {
        var sidebar = new Panel { Dock = DockStyle.Right, Width = 230 };
        placesList.Dock = DockStyle.Fill;
        sidebar.Controls.Add(placesList);
        sidebar.Controls.Add(navigator);
        Controls.Add(sidebarGrip);
        Controls.Add(sidebar);
        terrainHints.SetToolTip(sidebarGrip, "左右拖动调整小地图与列表宽度");
        void LimitSidebar()
        {
            sidebarGrip.MinSize = LogicalToDeviceUnits(128);
            sidebarGrip.MinExtra = LogicalToDeviceUnits(470);
            int maximum = Math.Max(sidebarGrip.MinSize, ClientSize.Width - sidebarGrip.Width - sidebarGrip.MinExtra);
            sidebar.Width = Math.Clamp(sidebar.Width, sidebarGrip.MinSize, maximum);
        }
        Shown += (_, _) => LimitSidebar();
        ClientSizeChanged += (_, _) => { if (Visible) LimitSidebar(); };
        sidebarGrip.SplitterMoved += (_, _) => { LimitSidebar(); view.Focus(); };
        // Size from the final scaled panel, after WinForms has scaled its children.
        sidebar.Layout += (_, _) =>
        {
            // Match the list edges, leaving one pixel on each side for the chart border.
            int height = 2 + (int)Math.Round(Math.Max(1, sidebar.Width - 2) * .75 * map.Height / map.Width);
            int reserved = Math.Min(sidebar.Height / 3, placesList.ItemHeight * 4);
            navigator.Height = Math.Min(height, sidebar.Height - reserved);
        };
        terrainHints.SetToolTip(navigator, "单击定位，拖动视野框平移");
        navigator.Paint += (_, e) => PaintNavigator(e.Graphics);
        navigator.MouseDown += (_, e) =>
        {
            var bounds = NavigationBounds();
            if (e.Button != MouseButtons.Left || !bounds.Contains(e.Location)) return;
            view.Focus();
            var frame = VisibleFrame(bounds);
            navigationOffset = frame.Contains(e.Location)
                ? new(e.X - bounds.Left - (float)(camera.Center.X / map.Width * bounds.Width),
                    e.Y - bounds.Top - (float)(camera.Center.Y / map.Height * bounds.Height))
                : PointF.Empty;
            navigator.Capture = true;
            if (!frame.Contains(e.Location)) Navigate(e.Location, PointF.Empty);
        };
        navigator.MouseMove += (_, e) =>
        {
            if (navigator.Capture && navigationOffset is PointF offset) Navigate(e.Location, offset);
        };
        navigator.MouseUp += (_, e) => { if (e.Button == MouseButtons.Left) navigator.Capture = false; };
        navigator.MouseCaptureChanged += (_, _) => { if (!navigator.Capture) navigationOffset = null; };
    }

    private Rectangle NavigationBounds()
    {
        if (navigator.Width <= 2 || navigator.Height <= 2) return Rectangle.Empty;
        int w = navigator.Width - 2;
        int h = Math.Max(1, (int)Math.Round(w * .75 * map.Height / map.Width));
        if (h > navigator.Height - 2)
        {
            h = navigator.Height - 2;
            w = Math.Max(1, (int)Math.Round(h * map.Width / (map.Height * .75)));
        }
        return new((navigator.Width - w) / 2, (navigator.Height - h) / 2, w, h);
    }

    private RectangleF ViewportBounds(Rectangle bounds)
    {
        var start = camera.ScreenToWorld(default);
        var end = camera.ScreenToWorld(new(view.Width, view.Height));
        float X(double x) => bounds.Left + (float)Math.Clamp(x / map.Width, 0, 1) * bounds.Width;
        float Y(double y) => bounds.Top + (float)Math.Clamp(y / map.Height, 0, 1) * bounds.Height;
        return RectangleF.FromLTRB(X(start.X), Y(start.Y), X(end.X), Y(end.Y));
    }

    private void Navigate(Point point, PointF offset)
    {
        var bounds = NavigationBounds();
        if (bounds.IsEmpty) return;
        camera.Center = new((point.X - offset.X - bounds.Left) / bounds.Width * map.Width,
            (point.Y - offset.Y - bounds.Top) / bounds.Height * map.Height);
        camera.ClampToWorld(map.Width, map.Height);
        view.Invalidate();
    }

    private RectangleF VisibleFrame(Rectangle bounds)
    {
        var box = ViewportBounds(bounds);
        // At 8x the global viewport is smaller than a pixel. Use the same
        // minimum rectangle for painting and hit testing, keeping its center.
        int minimum = navigator.LogicalToDeviceUnits(6);
        float w = Math.Min(bounds.Width, Math.Max(minimum, box.Width));
        float h = Math.Min(bounds.Height, Math.Max(minimum, box.Height));
        return new(Math.Clamp(box.Left + (box.Width - w) / 2, bounds.Left, bounds.Right - w),
            Math.Clamp(box.Top + (box.Height - h) / 2, bounds.Top, bounds.Bottom - h), w, h);
    }

    private void PaintNavigator(Graphics g)
    {
        g.Clear(BackColor);
        var bounds = NavigationBounds();
        if (bounds.IsEmpty) return;
        if (overview == null || overviewMap != map || overviewRevision != map.Revision ||
            overviewPlaces != places || overview.Size != bounds.Size)
        {
            overview?.Dispose();
            overview = OriginalArt.TerrainOverview(map, bounds.Size);
            overviewMap = map;
            overviewRevision = map.Revision;
            overviewPlaces = places;
            using var surface = Graphics.FromImage(overview);
            foreach (var place in places)
                if (place.Port && place.TileSprite == 0)
                    surface.FillRectangle(Brushes.Gold, (int)(place.Position.X / map.Width * bounds.Width),
                        (int)(place.Position.Y / map.Height * bounds.Height), 1, 1);
        }
        g.DrawImageUnscaled(overview, bounds.Location);
        g.DrawRectangle(Pens.SlateGray, bounds.Left - 1, bounds.Top - 1, bounds.Width + 1, bounds.Height + 1);
        var frame = VisibleFrame(bounds);
        int stroke = navigator.LogicalToDeviceUnits(2);
        using var outline = new Pen(Color.Black, stroke + 2);
        using var border = new Pen(Color.White, stroke);
        g.DrawRectangle(outline, frame);
        g.DrawRectangle(border, frame);
    }
}
