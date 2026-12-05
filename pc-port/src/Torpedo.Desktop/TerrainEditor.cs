using System.Text.Json;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class TerrainEditor : Form
{
    private readonly string root;
    private readonly LegacyContent content;
    private readonly string charts;
    private readonly bool editPlaces;
    private readonly OriginalArt art;
    private readonly Camera camera = new();
    private readonly MapView view = new() { Dock = DockStyle.Fill };
    private readonly Label status = new() { Dock = DockStyle.Bottom, Height = 32 };
    private readonly List<Button> terrainTools = [];
    private readonly ToolTip terrainHints = new();
    private readonly CheckBox grid = new() { Text = "网格", Checked = true, AutoSize = true, Margin = new(6, 15, 6, 4) };
    private int selectedDepth = 3;
    private readonly NumericUpDown brush = new() { Minimum = 1, Maximum = 9, Value = 1, Width = 52 };
    private readonly ListBox placesList = new() { Dock = DockStyle.Right, Width = 250 };
    private readonly List<Revision> undo = [], redo = [];
    private sealed record Revision(byte[] Terrain, RegionalPlace[] Places);
    private LegacyMap map;
    private RegionalPlace[] places = [];
    private Revision baseline;
    private Revision? stroke;
    private Point? lastSample, drag, hover;
    private bool? placeTool;
    private string? file;

    private sealed class MapView : Control
    {
        public MapView()
        {
            DoubleBuffered = true;
            TabStop = true;
            SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        }
    }

    public TerrainEditor(LegacyContent content, string root, bool editPlaces = false,
        byte[]? currentTerrain = null, string? currentTerrainPath = null, RegionalPlace[]? terrainContext = null)
    {
        this.root = root; this.content = content; this.editPlaces = editPlaces;
        charts = Path.Combine(root, "pc-port", "user-data", "海图");
        art = new(content);
        map = new(currentTerrain ?? content.ResourceBytes(31), true);
        file = currentTerrainPath;
        places = terrainContext ?? [];
        baseline = Snapshot();
        Icon = GameIcon.Value; ClientSize = new(1280, 800); MinimumSize = new(700, 470);
        StartPosition = FormStartPosition.CenterParent; AutoScaleMode = AutoScaleMode.Dpi; KeyPreview = true;
        Font = new Font("Microsoft YaHei UI", 10);
        ForeColor = Color.Wheat; BackColor = Color.FromArgb(17, 33, 39);
        var tools = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new(6) };
        void Button(string text, Action action)
        {
            var button = new OriginalButton(art) { Text = text, Size = new(Math.Max(118, TextRenderer.MeasureText(text, Font).Width + 34), 46) };
            button.Click += (_, _) => Safe(action); tools.Controls.Add(button);
        }
        if (editPlaces)
        {
            Button("选择底图…", ChooseBase);
            Button("编辑地图", EditCurrentTerrain);
            Button("打开地点文件…", OpenPlaces);
            Button("添加港口", () => PickPlace(true));
            Button("添加城市", () => PickPlace(false));
            Button("编辑选中", EditSelectedPlace);
            Button("删除选中", DeletePlace);
            placesList.SelectedIndexChanged += (_, _) =>
            {
                if (SelectedPlace is { Port: true, TileSprite: 0 } port) selectedPortName = port.Name;
                view.Invalidate();
            };
            placesList.DoubleClick += (_, _) => Safe(EditSelectedPlace);
        }
        else
        {
            if (currentTerrain == null)
            {
                Button("新建海图…", NewMap);
                Button("打开海图…", OpenTerrain);
            }
            AddTerrainTools(tools);
            brush.Margin = new Padding(6, 12, 6, 4);
            tools.Controls.Add(new Label { Text = "笔刷宽度", AutoSize = true, Margin = new(6, 15, 0, 0) });
            tools.Controls.Add(brush);
            tools.Controls.Add(grid);
            grid.CheckedChanged += (_, _) => view.Invalidate();
            brush.ValueChanged += (_, _) => view.Invalidate();
        }
        Button("另存为…", SaveAs);
        Button("撤销 Ctrl+Z", () => Restore(undo, redo));
        Button("重做 Ctrl+Y", () => Restore(redo, undo));
        if (editPlaces) AddDockTools(tools);
        Controls.Add(view);
        if (editPlaces) Controls.Add(placesList);
        Controls.Add(status); Controls.Add(tools);
        Shown += (_, _) =>
        {
            EventSettingsDialog.FitToScreen(this);
            ResetCamera();
            view.Focus();
        };
        view.Paint += (_, e) => PaintMap(e.Graphics);
        view.MouseDown += PointerDown;
        view.MouseMove += PointerMove;
        view.MouseLeave += (_, _) => { hover = null; view.Invalidate(); };
        view.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && draggedDock != null) Safe(() => DropDockTile(World(e.Location)));
            EndPointer();
        };
        view.MouseCaptureChanged += (_, _) => { if (!view.Capture) { draggedDock = null; EndPointer(); } };
        view.MouseWheel += (_, e) =>
        {
            var levels = Camera.ZoomLevels;
            camera.SetZoom(e.Delta > 0 ? levels.FirstOrDefault(v => v > camera.Zoom, levels[^1]) :
                levels.LastOrDefault(v => v < camera.Zoom, levels[0]), new(e.X, e.Y));
            view.Invalidate();
        };
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                placeTool = null; CancelDockMove();
                if (editPlaces) SetDockMode(DockMode.Inspect);
                view.Cursor = Cursors.Default; UpdateStatus();
            }
            if (!e.Control) return;
            switch (e.KeyCode)
            {
                case Keys.S: Safe(SaveAs); break;
                default: return;
            }
            e.SuppressKeyPress = true;
        };
        FormClosing += (_, e) => { if (!Discard()) e.Cancel = true; };
        UpdateStatus();
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Z)) { Restore(undo, redo); return true; }
        if (keyData == (Keys.Control | Keys.Y) || keyData == (Keys.Control | Keys.Shift | Keys.Z))
        { Restore(redo, undo); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void ResetCamera()
    {
        camera.Width = view.Width; camera.Height = view.Height;
        camera.SetZoom(.5, new(view.Width / 2d, view.Height / 2d));
        camera.Center = new(map.Width / 2d, map.Height / 2d);
        view.Invalidate();
    }

    private Revision Snapshot() => new(map.Crop(0, 0, map.Columns, map.Rows), places);
    private bool Matches(Revision previous) => editPlaces ? places.SequenceEqual(previous.Places) :
        Snapshot().Terrain.AsSpan().SequenceEqual(previous.Terrain);
    private bool Discard() => Matches(baseline) || MessageBox.Show(this, "放弃尚未保存的修改？", Text,
        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    private void Record(Revision before)
    {
        if (Matches(before)) return;
        undo.Add(before);
        if (undo.Count > 50) undo.RemoveAt(0);
        redo.Clear();
        UpdateStatus();
    }
    private void Restore(List<Revision> from, List<Revision> to)
    {
        if (from.Count == 0) return;
        to.Add(Snapshot());
        var state = from[^1]; from.RemoveAt(from.Count - 1);
        if (editPlaces) { places = state.Places; RefreshPlaces(); }
        else map = new(state.Terrain, true);
        UpdateStatus(); view.Invalidate();
    }
    private void ResetHistory(string? path)
    {
        undo.Clear(); redo.Clear(); baseline = Snapshot(); file = path;
        placeTool = null; CancelDockMove(); view.Cursor = Cursors.Default;
        selectedPortName = null;
        if (editPlaces) SetDockMode(DockMode.Inspect);
        RefreshPlaces(); UpdateStatus(); ResetCamera();
    }
    private void Safe(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or JsonException)
        { MessageBox.Show(this, ex.Message, "编辑未完成", MessageBoxButtons.OK, MessageBoxIcon.Information); }
    }
    private void UpdateStatus()
    {
        string name = editPlaces ? "海图地点编辑器" : "地图编辑器";
        Text = name + (file == null ? "" : " · " + Path.GetFileName(file)) + (Matches(baseline) ? "" : " *");
        status.Text = editPlaces ? $"港口和城市 · 中键平移，滚轮缩放 · 共 {places.Count(p => p.TileSprite == 0)} 个地点" :
            $"{map.Columns - 1} × {map.Rows - 1} 格 · 左键绘制，右键取样，中键平移，滚轮缩放";
    }
    private void PaintMap(Graphics graphics)
    {
        graphics.Clear(Color.FromArgb(10, 26, 34));
        OriginalArt.Configure(graphics);
        camera.Width = view.Width; camera.Height = view.Height;
        camera.ClampToWorld(map.Width, map.Height);
        art.EnsureMap(map, places);
        art.DrawMap(graphics, camera.WorldToScreen(default), camera.Zoom, view.ClientSize);
        if (editPlaces) PaintPlaces(graphics);
        else
        {
            if (grid.Checked) DrawGrid(graphics);
            if (camera.Zoom == Camera.ZoomLevels[^1]) DrawDepthLabels(graphics);
            DrawBrushOutline(graphics);
        }
    }
    private WorldPoint World(Point point) => camera.ScreenToWorld(new(point.X, point.Y));
    private bool Inside(WorldPoint point) => point.X >= 0 && point.Y >= 0 && point.X < map.Width && point.Y < map.Height;
    private void PointerDown(object? sender, MouseEventArgs e)
    {
        view.Focus();
        hover = e.Location;
        if (e.Button == MouseButtons.Middle) { drag = e.Location; view.Capture = true; return; }
        if (!Inside(World(e.Location))) return;
        if (editPlaces)
        {
            if (e.Button == MouseButtons.Left) Safe(() => ClickPlace(World(e.Location)));
            return;
        }
        if (e.Button == MouseButtons.Right)
        {
            var p = World(e.Location); SelectTerrain(map.DepthAt(p.X, p.Y));
        }
        if (e.Button != MouseButtons.Left || selectedDepth < 0) return;
        stroke = Snapshot(); lastSample = null; view.Capture = true;
        PaintStroke(World(e.Location));
    }
    private void PointerMove(object? sender, MouseEventArgs e)
    {
        hover = view.ClientRectangle.Contains(e.Location) ? e.Location : null;
        if (drag is Point previous)
        {
            camera.Center = new(camera.Center.X - (e.X - previous.X) / camera.Zoom,
                camera.Center.Y - (e.Y - previous.Y) / (camera.Zoom * .75));
            drag = e.Location; view.Invalidate();
        }
        else if (stroke != null) PaintStroke(World(e.Location));
        else if (!editPlaces || dockMode != DockMode.Inspect) view.Invalidate();
    }
    private void PaintStroke(WorldPoint point)
    {
        var sample = DepthSample(point);
        Point start = lastSample ?? sample;
        int steps = Math.Max(1, Math.Max(Math.Abs(start.X - sample.X), Math.Abs(start.Y - sample.Y)));
        var brushBounds = BrushSamples(sample);
        for (int step = 0; step <= steps; step++)
        {
            int x = start.X + (int)Math.Round((sample.X - start.X) * step / (double)steps);
            int y = start.Y + (int)Math.Round((sample.Y - start.Y) * step / (double)steps);
            for (int dy = 0; dy < brushBounds.Height; dy++)
                for (int dx = 0; dx < brushBounds.Width; dx++)
                    map.PaintDepth(x + brushBounds.X - sample.X + dx, y + brushBounds.Y - sample.Y + dy, selectedDepth);
        }
        lastSample = sample;
        view.Invalidate();
    }
    private void EndPointer()
    {
        var before = stroke;
        stroke = null; lastSample = drag = null;
        if (view.Capture) view.Capture = false;
        if (before != null) Record(before);
    }
    private LegacyMap ReadMap(string path)
    {
        if (new FileInfo(path).Length > 3 + 180 * 180) throw new InvalidDataException("海图超过可编辑尺寸。");
        return new LegacyMap(File.ReadAllBytes(path), true);
    }
    private string? ChooseChartFile()
    {
        using var dialog = new OpenFileDialog { Filter = "区域海图 (*.dat)|*.dat",
            InitialDirectory = Directory.Exists(charts) ? charts : Path.Combine(AppContext.BaseDirectory, "regions") };
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }
    private void OpenTerrain()
    {
        if (!Discard() || ChooseChartFile() is not string path) return;
        map = ReadMap(path); ResetHistory(path);
    }
    private void NewMap()
    {
        if (!Discard()) return;
        using var dialog = new Form { Text = "新建空白海图", ClientSize = new(320, 172), StartPosition = FormStartPosition.CenterParent,
            AutoScaleMode = AutoScaleMode.Dpi, Font = Font };
        var width = new NumericUpDown { Minimum = 1, Maximum = 179, Value = 80, Dock = DockStyle.Top };
        var height = new NumericUpDown { Minimum = 1, Maximum = 179, Value = 60, Dock = DockStyle.Top };
        var create = new Button { Text = "创建", DialogResult = DialogResult.OK, Dock = DockStyle.Bottom, Height = 36 };
        dialog.Controls.AddRange([height, new Label { Text = "高度（格）", Dock = DockStyle.Top }, width,
            new Label { Text = "宽度（格）", Dock = DockStyle.Top }, create]);
        dialog.AcceptButton = create;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        int columns = (int)width.Value + 1, rows = (int)height.Value + 1;
        var bytes = new byte[3 + columns * rows];
        bytes[0] = (byte)columns; bytes[2] = (byte)rows;
        map = new(bytes, true); ResetHistory(null);
    }
    private void SaveAs()
    {
        Directory.CreateDirectory(charts);
        using var dialog = new SaveFileDialog
        {
            InitialDirectory = charts, AddExtension = true,
            FileName = file == null ? (editPlaces ? "自定义海图.places.json" : "自定义海图.dat") : Path.GetFileName(file),
            DefaultExt = editPlaces ? "places.json" : "dat",
            Filter = editPlaces ? "海图地点 (*.places.json)|*.places.json" : "区域海图 (*.dat)|*.dat"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var path = Path.GetFullPath(dialog.FileName);
        foreach (var source in new[] { Path.Combine(root, "prototype"), Path.Combine(root, "pc-port", "content", "original") })
            if (path.StartsWith(Path.GetFullPath(source) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("请把修改另存到自定义海图目录。");
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            if (editPlaces) File.WriteAllText(temporary, JsonSerializer.Serialize(places, new JsonSerializerOptions { WriteIndented = true }));
            else File.WriteAllBytes(temporary, Snapshot().Terrain);
            File.Move(temporary, path, true);
        }
        finally { File.Delete(temporary); }
        baseline = Snapshot(); file = path; UpdateStatus();
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            terrainHints.Dispose();
            art.Dispose();
        }
    }
}
