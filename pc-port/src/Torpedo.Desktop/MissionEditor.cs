using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Text.Json;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class MissionEditor : Form
{
    private readonly LegacyContent content;
    private readonly string root, directory;
    private readonly Simulation scene;
    private readonly OriginalArt art;
    private SeaCanvasBase sea;
    private readonly EditorNavigation navigation;
    private readonly ComboBox templates = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300, Margin = new Padding(6, 16, 6, 6) };
    private readonly TreeView objects = new() { Dock = DockStyle.Fill, HideSelection = false };
    private readonly PropertyGrid properties = new() { Dock = DockStyle.Fill, HelpVisible = true, PropertySort = PropertySort.Categorized };
    private readonly Label status = new() { Dock = DockStyle.Bottom, Height = 48 };
    private object? selected;
    private readonly List<object> selection = [];
    private bool moving, resizing, dirty;
    private string? currentFile;
    private WorldPoint offset;
    private sealed record Revision(string Json, string[] Selection);
    private readonly List<Revision> undo = [], redo = [];
    private string checkpoint = "", savedCheckpoint = "";
    private string[] checkpointSelection = [];
    public MissionEditor(LegacyContent content, string root, RenderEngine engine)
    {
        this.content = content; this.root = root; directory = Path.Combine(root, "pc-port", "user-data", "关卡");
        Directory.CreateDirectory(directory);
        scene = new(content); art = new(content);
        sea = engine == RenderEngine.Direct2D ? new Direct2DSeaCanvas(scene, art) : new SeaCanvas(scene, art);
        if (sea is Direct2DSeaCanvas gpu) gpu.DeviceUnavailable += UseCompatibleRenderer;
        navigation = new(this, () => (sea, sea.Camera, scene.Map));
        properties.Enter += (_, _) => navigation.StopPan();
        templates.DropDown += (_, _) => navigation.StopPan();
        ConfigureEditorCanvas();
        Icon = GameIcon.Value; Text = "关卡编辑器 · 自定义初始场景";
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft YaHei UI", 11);
        ClientSize = new(1680, 1040); StartPosition = FormStartPosition.CenterParent; KeyPreview = true;
        WindowState = FormWindowState.Maximized;
        BackColor = Color.FromArgb(17, 33, 39); ForeColor = Color.Wheat;
        var tools = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true, Padding = new Padding(6) };
        templates.Items.AddRange(MissionChoice.Ordered(content)); templates.SelectedIndex = 0; tools.Controls.Add(templates);
        void Button(string title, Action action)
        {
            var button = new OriginalButton(art) { Text = title, AutoSize = false, Font = Font,
                Size = new(Math.Max(150, TextRenderer.MeasureText(title, Font).Width + 48), 54), Margin = new Padding(6) };
            button.Click += (_, _) => Safe(action); tools.Controls.Add(button);
        }
        Button("从模板新建", () => { if (Discard()) NewScene(((MissionChoice)templates.SelectedItem!).Index); });
        Button("加载外部海图…", NewRegionalScene);
        Button("打开", Open); Button("保存", () => Save(false)); Button("另存为", () => Save(true));
        Button("添加船只", AddShip); Button("添加事件", AddEvent); Button("新建航线", AddRoute); Button("添加航点", AddPoint);
        Button("删除选中", Delete); Button("出航", Play);
        Button("事件设置", EditEvent); Button("文字／原文", EditText); Button("撤销 Ctrl+Z", Undo); Button("重做 Ctrl+Y", Redo);
        Button("复制 Ctrl+C", () => CopySelected(MouseAnchor())); Button("粘贴 Ctrl+V", () => Paste(MouseAnchor()));
        Button("插入航点", InsertPoint); Button("删除整条航线", DeleteRoute); Button("检查事件链", CheckEventChains);
        var body = new SplitContainer { Size = new(1400, 780), Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel2, Panel2MinSize = 300 };
        body.Panel1.Controls.Add(sea);
        var side = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
        side.Panel1.Controls.Add(objects); side.Panel2.Controls.Add(properties); body.Panel2.Controls.Add(side);
        Controls.Add(body); Controls.Add(status); Controls.Add(tools);
        Shown += (_, _) =>
        {
            var area = System.Windows.Forms.Screen.FromControl(this).WorkingArea;
            Size = new(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            Location = new(Math.Clamp(Left, area.Left, area.Right - Width), Math.Clamp(Top, area.Top, area.Bottom - Height));
            int sidebar = (int)Math.Round(430 * DeviceDpi / 96f);
            body.SplitterDistance = Math.Max(1, body.Width - Math.Min(sidebar, body.Width / 2));
            side.SplitterDistance = Math.Max(1, side.Height / 3);
            sea.Focus();
            status.Height = Math.Max(status.Height, Font.Height * 3);
        };
        objects.AfterSelect += (_, e) =>
        {
            if (e.Action == TreeViewAction.ByKeyboard) SelectObject(e.Node?.Tag, true);
        };
        objects.NodeMouseClick += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            bool add = (ModifierKeys & Keys.Control) != 0;
            SelectObject(e.Node?.Tag, !add, add);
        };
        properties.PropertyValueChanged += (_, _) => { Commit(); Rebuild(); sea.Invalidate(); };
        KeyDown += (_, e) =>
        {
            if (properties.ContainsFocus) return;
            if (e.KeyCode == Keys.F2) { scene.State.ShowDetectionRanges = !scene.State.ShowDetectionRanges; sea.Invalidate(); e.Handled = true; }
            if (e.KeyCode == Keys.F3) { scene.State.ShowEventBoundaries = !scene.State.ShowEventBoundaries; sea.Invalidate(); e.Handled = true; }
            if (e.KeyCode == Keys.Delete) { Safe(Delete); e.Handled = true; }
            if (e.Control && e.KeyCode == Keys.S) { Safe(() => Save(false)); e.SuppressKeyPress = true; }
            if (e.Control && e.KeyCode == Keys.Z) { Safe(Undo); e.SuppressKeyPress = true; }
            if (e.Control && e.KeyCode == Keys.Y) { Safe(Redo); e.SuppressKeyPress = true; }
            if (e.Control && e.KeyCode == Keys.C) { Safe(() => CopySelected(MouseAnchor())); e.SuppressKeyPress = true; }
            if (e.Control && e.KeyCode == Keys.V) { Safe(() => Paste(MouseAnchor())); e.SuppressKeyPress = true; }
        };
        FormClosing += (_, e) => { if (!Discard()) e.Cancel = true; };
        NewScene(0);
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!properties.ContainsFocus && !templates.ContainsFocus &&
            navigation.NavigationKey(keyData, Environment.TickCount64)) return true;
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void ConfigureEditorCanvas()
    {
        sea.Dock = DockStyle.Fill;
        sea.EditorMode = true;
        sea.Follow = false;
        sea.EditorPaint = DrawHandles;
        sea.EditorDown = MouseDownOnMap;
        sea.EditorMove = MouseMoveOnMap;
        sea.EditorUp = _ =>
        {
            bool changed = moving || resizing;
            moving = resizing = false;
            sea.Capture = false;
            if (changed) { Commit(); Rebuild(); }
            properties.Refresh();
        };
    }

    private void UseCompatibleRenderer()
    {
        if (IsDisposed || Disposing || sea.Parent is not Control host) return;
        var center = sea.Camera.Center;
        var scale = sea.Camera.IsFit ? 0 : sea.Camera.Zoom;
        sea.Dispose();
        sea = new SeaCanvas(scene, art);
        ConfigureEditorCanvas();
        host.Controls.Add(sea);
        sea.Camera.Width = sea.Width;
        sea.Camera.Height = sea.Height;
        sea.Camera.SelectScale(scene.Map, scale, default);
        sea.CenterOn(center);
        Rebuild();
        status.Text = "Direct2D 初始化失败，已切换到 GDI+。";
    }

    private void Safe(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException or InvalidOperationException or System.Text.Json.JsonException or FormatException or OverflowException)
        { MessageBox.Show(this, ex.Message, "编辑未完成", MessageBoxButtons.OK, MessageBoxIcon.Information); }
    }
    private bool Discard() => !dirty || MessageBox.Show(this, "放弃尚未保存的编辑？", "关卡编辑器", MessageBoxButtons.YesNo) == DialogResult.Yes;
    private void NewScene(int index)
    {
        scene.Start(index, false); scene.State.CustomMissionName = "自定义 · " + MissionChoice.Name(content, index);
        scene.State.CustomBriefing = content.Missions[index].Briefing;
        for (int i = 0; i < content.Missions.Count; i++) scene.State.CustomRoutes[i] = content.Missions[i].Routes.Select(r => r.ToArray()).ToArray();
        scene.State.Paused = true; scene.State.ShowDetectionRanges = scene.State.ShowEventBoundaries = true;
        ClearSelection(); currentFile = null; dirty = false; Rebuild(); SelectObject(scene.Player, true); ResetHistory();
    }
    private void Rebuild()
    {
        objects.BeginUpdate(); objects.Nodes.Clear();
        var ships = objects.Nodes.Add("船只（含未激活）");
        foreach (var ship in scene.State.Vessels.OrderBy(v => v.Id)) ships.Nodes.Add(new TreeNode($"#{ship.Id} {scene.VesselName(ship.Type)}{(!ship.Active ? " [未激活]" : "")}") { Tag = ship });
        var events = objects.Nodes.Add("事件（ID 不随列表顺序改变）");
        foreach (var item in scene.State.Events.OrderBy(e => e.Id)) events.Nodes.Add(new TreeNode(EventSettingsDialog.Label(item) + (!item.Enabled ? " [未启用]" : "")) { Tag = item });
        var routes = objects.Nodes.Add("航线 / 航点");
        foreach (var source in scene.State.CustomRoutes.OrderBy(p => p.Key))
            for (int route = 0; route < source.Value.Length; route++)
            {
                var node = routes.Nodes.Add($"来源 {source.Key} · 航线 {route}");
                for (int point = 0; point < source.Value[route].Length; point++)
                    node.Nodes.Add(new TreeNode($"航点 {point} ({source.Value[route][point].X:0.#},{source.Value[route][point].Y:0.#})") { Tag = new RoutePoint(source.Key, route, point) });
            }
        ships.Expand(); events.Expand(); objects.EndUpdate();
        status.Text = "左键选择／拖动，Ctrl+左键多选，Ctrl+C / Ctrl+V 按鼠标位置复制／粘贴。\n中键／WASD／方向键平移，滚轮或 +/- 缩放，F2 探测圈，F3 事件区；白色方块调整单个事件区域。";
        HighlightSelection();
        Text = "关卡编辑器 · " + (sea is Direct2DSeaCanvas ? "Direct2D" : "GDI+") + " · " + scene.State.CustomMissionName + (dirty ? " *" : "");
    }
    private WorldPoint Position(object item) => item switch
    {
        Vessel ship => ship.Position, RuntimeEvent ev => ev.Definition.Position,
        RoutePoint p => scene.State.CustomRoutes[p.Source][p.Route][p.Index], _ => scene.Player.Position
    };
    private void ClearSelection()
    {
        selection.Clear(); selected = null; properties.SelectedObject = null;
    }
    private void SelectObject(object? item, bool center, bool toggle = false)
    {
        if (!toggle) selection.Clear();
        if (item != null && (!toggle || !selection.Remove(item))) selection.Add(item);
        UpdateSelection();
        if (center && selected != null) sea.CenterOn(Position(selected));
    }
    private void UpdateSelection()
    {
        selected = selection.LastOrDefault();
        properties.SelectedObject = selected == null ? null : new PropertyView(new SceneProperties(scene, selected), selected);
        checkpointSelection = SelectionKeys();
        HighlightSelection();
        sea.Invalidate();
    }
    private void HighlightSelection()
    {
        void Mark(TreeNodeCollection nodes)
        {
            foreach (TreeNode node in nodes)
            {
                node.BackColor = node.Tag != null && selection.Contains(node.Tag) ? Color.LightSkyBlue : Color.Empty;
                Mark(node.Nodes);
            }
        }
        Mark(objects.Nodes);
    }
    private PointF Screen(WorldPoint point)
    { var p = sea.Camera.WorldToScreen(point); return new((float)p.X, (float)p.Y); }
    private PointF ResizeHandle(RuntimeEvent ev) => Screen(new(ev.Definition.Position.X + (ev.Definition.Shape == 0 ? ev.Definition.Width : ev.Definition.Width / 2d),
        ev.Definition.Position.Y + (ev.Definition.Shape == 0 ? 0 : ev.Definition.Height / 2d)));
    private static float Distance(PointF a, Point b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    private void MouseDownOnMap(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        lastMapPointer = e.Location;
        bool toggle = (ModifierKeys & Keys.Control) != 0;
        if (!toggle && selection.Count == 1 && selected is RuntimeEvent size && Distance(ResizeHandle(size), e.Location) < 12)
        { resizing = true; sea.Capture = true; return; }
        var candidates = scene.State.Vessels.Cast<object>().Concat(scene.State.Events.Where(ev => ev.Id >= 2));
        if (selected is RoutePoint p) candidates = candidates.Concat(scene.State.CustomRoutes[p.Source][p.Route].Select((_, i) => (object)new RoutePoint(p.Source, p.Route, i)));
        object? hit = candidates.Select(item => (item, d: Distance(Screen(Position(item)), e.Location)))
            .Where(pair => pair.d < 14).OrderBy(pair => pair.d).Select(pair => pair.item).FirstOrDefault();
        // A click on the boundary also selects the region, without making
        // large overlapping region interiors swallow ship/waypoint handles.
        hit ??= scene.State.Events.Where(ev => ev.Id >= 2).OrderBy(ev => ev.Definition.Width * (long)ev.Definition.Height).FirstOrDefault(ev =>
        {
            var d = ev.Definition; var w = sea.Camera.MapPoint(new(e.X, e.Y));
            double dx = Math.Abs(scene.Map.DeltaX(w.X - d.Position.X)), dy = Math.Abs(w.Y - d.Position.Y), tolerance = 8 / sea.Camera.Zoom;
            return d.Shape == 0 ? Math.Abs(scene.Map.Distance(d.Position, w) - d.Width) < tolerance : d.Shape == 1 &&
                (Math.Abs(dx - d.Width / 2d) < tolerance && dy <= d.Height / 2d + tolerance || Math.Abs(dy - d.Height / 2d) < tolerance && dx <= d.Width / 2d + tolerance);
        });
        if (toggle || hit == null) { SelectObject(hit, false, toggle); return; }
        SelectObject(hit, false); var mouse = sea.Camera.MapPoint(new(e.X, e.Y)); var position = Position(hit);
        offset = new(position.X - mouse.X, position.Y - mouse.Y); moving = true; sea.Capture = true;
    }
    private void MouseMoveOnMap(MouseEventArgs e)
    {
        if (sea.ClientRectangle.Contains(e.Location)) lastMapPointer = e.Location;
        if ((e.Button & MouseButtons.Left) == 0) { moving = resizing = false; return; }
        if ((!moving && !resizing) || selected == null) return;
        var mouse = sea.Camera.MapPoint(new(e.X, e.Y));
        if (resizing && selected is RuntimeEvent ev)
        {
            var d = ev.Definition;
            ev.Definition = d with { Width = Math.Clamp((int)Math.Round(Math.Abs(scene.Map.DeltaX(mouse.X - d.Position.X)) * (d.Shape == 0 ? 1 : 2)), 1, 10000),
                Height = d.Shape == 0 ? d.Height : Math.Clamp((int)Math.Round(Math.Abs(mouse.Y - d.Position.Y) * 2), 1, 10000) };
        }
        else
        {
            var value = new WorldPoint(scene.Map.BoundX(mouse.X + offset.X), Math.Clamp(mouse.Y + offset.Y, 0, scene.Map.Height - 1));
            if (selected is Vessel ship) { ship.Position = value; if (ship.Id == 0) scene.State.ReferenceCenter = null; }
            else if (selected is RuntimeEvent item) item.Definition = item.Definition with { Position = value };
            else if (selected is RoutePoint p) scene.State.CustomRoutes[p.Source][p.Route][p.Index] = value;
        }
        dirty = true; sea.Invalidate();
    }
    private void DrawHandles(Graphics g)
    {
        using var routePen = new Pen(Color.DeepSkyBlue, Math.Max(1, DeviceDpi / 96f)) { DashStyle = DashStyle.Dot };
        if (selected is RoutePoint || selected is Vessel { Route: >= 0 })
        {
            int source = selected is RoutePoint r ? r.Source : ((Vessel)selected).RouteSource;
            int index = selected is RoutePoint r2 ? r2.Route : ((Vessel)selected).Route;
            var route = scene.State.CustomRoutes[source][index];
            if (route.Length > 1) g.DrawLines(routePen, route.Select(Screen).ToArray());
            foreach (var waypoint in route) { var p = Screen(waypoint); g.FillRectangle(Brushes.DeepSkyBlue, p.X - 4, p.Y - 4, 8, 8); }
        }
        foreach (var item in scene.State.Vessels.Cast<object>().Concat(scene.State.Events.Where(ev => ev.Id >= 2)))
        {
            var p = Screen(Position(item)); bool active = item is Vessel ship ? ship.Active : ((RuntimeEvent)item).Enabled;
            bool marked = selection.Contains(item);
            using var pen = new Pen(marked ? Color.White : active ? Color.LightGreen : Color.Gray, marked ? 2 : 1);
            g.DrawRectangle(pen, p.X - 5, p.Y - 5, 10, 10);
            if (item is Vessel { Active: false } hidden) art.DrawVessel(g, hidden, new(p.X, p.Y), sea.Camera.Zoom);
        }
        foreach (var item in selection)
        {
            var p = Screen(Position(item)); g.DrawEllipse(Pens.White, p.X - 10, p.Y - 10, 20, 20);
        }
        if (selected != null)
        {
            if (selection.Count == 1 && selected is RuntimeEvent ev) { var h = ResizeHandle(ev); g.FillRectangle(Brushes.White, h.X - 5, h.Y - 5, 10, 10); }
            if (selected is RuntimeEvent linked)
                for (int group = 0; group < 4; group++)
                    foreach (int id in group == 3 ? linked.DeleteLinks : linked.Links[group])
                    {
                        var target = scene.State.Events.FirstOrDefault(e => e.Id == id);
                        if (target == null || target == linked) continue;
                        using var pen = new Pen(group == 0 ? Color.HotPink : group == 1 ? Color.Cyan : group == 2 ? Color.Orange : Color.Red, 2) { DashStyle = DashStyle.Dash, EndCap = LineCap.ArrowAnchor };
                        g.DrawLine(pen, Screen(linked.Definition.Position), Screen(target.Definition.Position));
                    }
        }
    }
    private void AddShip()
    {
        if (scene.State.Vessels.Count >= 4096) throw new ArgumentException("船只数量已达上限。");
        var ship = new Vessel { Id = scene.State.Vessels.Max(v => v.Id) + 1, Type = 3, Position = sea.Camera.Center,
            Health = 2, Behavior = 1, Anchored = true, RouteSource = scene.State.MissionIndex };
        scene.State.Vessels.Add(ship); Changed(ship);
    }
    private void AddEvent()
    {
        if (scene.State.Events.Count >= 2000) throw new ArgumentException("事件数量已达上限。");
        int id = Math.Max(51, scene.State.Events.Max(ev => ev.Id) + 1);
        var ev = new RuntimeEvent { Id = id, Enabled = true, Definition = new(sea.Camera.Center, true, 1, 9, 1, 48, 48, [[], [], []], [1]) };
        scene.State.Events.Add(ev); Changed(ev);
    }
    private void AddRoute()
    {
        int source = scene.State.MissionIndex; var routes = scene.State.CustomRoutes[source];
        if (routes.Length >= 100) throw new ArgumentException("该来源航线数量已达上限。");
        scene.State.CustomRoutes[source] = [.. routes, [sea.Camera.Center]];
        if (selected is Vessel ship) { ship.RouteSource = source; ship.Route = routes.Length; ship.Waypoint = 0; ship.Behavior = 2; ship.Anchored = false; }
        Changed(new RoutePoint(source, routes.Length, 0));
    }
    private void AddPoint()
    {
        var p = selected as RoutePoint ?? (selected is Vessel { Route: >= 0 } ship ? new RoutePoint(ship.RouteSource, ship.Route, 0) : null);
        if (p == null) throw new ArgumentException("先选择航点或有航线的船只。");
        var route = scene.State.CustomRoutes[p.Source][p.Route];
        if (route.Length >= 1000) throw new ArgumentException("航线最多 1000 个航点。");
        scene.State.CustomRoutes[p.Source][p.Route] = [.. route, sea.Camera.Center]; Changed(new RoutePoint(p.Source, p.Route, route.Length));
    }
    private void Changed(object item) { Commit(); Rebuild(); SelectObject(item, false); sea.Invalidate(); }
    private void Delete()
    {
        if (selected is RuntimeEvent ev)
        {
            if (ev.Id < 2 || scene.State.Events.Any(e => e != ev && (e.Links.Any(ids => ids.Contains(ev.Id)) || e.DeleteLinks.Contains(ev.Id))) || scene.State.Vessels.Any(s => s.EventId == ev.Id))
                throw new ArgumentException("该事件为保留事件或正被引用，请先解除链接／船只沉没事件。");
            scene.State.Events.Remove(ev);
        }
        else if (selected is Vessel ship)
        {
            if (ship.Id == 0 || scene.State.Vessels.Any(s => s.EscortLeaderId == ship.Id) || scene.State.Events.Any(e => References(e, ship.Id)))
                throw new ArgumentException("本艇或被事件／编队引用的船只不能直接删除。");
            scene.State.Vessels.Remove(ship);
        }
        else if (selected is RoutePoint p)
        {
            var route = scene.State.CustomRoutes[p.Source][p.Route];
            if (route.Length == 1) throw new ArgumentException("航线至少保留一个航点。");
            scene.State.CustomRoutes[p.Source][p.Route] = route.Where((_, i) => i != p.Index).ToArray();
            foreach (var s in scene.State.Vessels.Where(s => s.RouteSource == p.Source && s.Route == p.Route)) s.Waypoint = Math.Clamp(s.Waypoint > p.Index ? s.Waypoint - 1 : s.Waypoint, 0, route.Length - 2);
        }
        else return;
        ClearSelection(); Commit(); checkpointSelection = []; Rebuild(); sea.Invalidate();
    }
    private static bool References(RuntimeEvent ev, int id)
    {
        var d = ev.Definition;
        int parameter = TargetShipParameter(d);
        return parameter >= 0 && d.Parameters.Length > parameter && d.Parameters[parameter] != 255 &&
            ev.ShipOffset + d.Parameters[parameter] == id;
    }
    private static int TargetShipParameter(LegacyEvent e) => e.Type switch
    {
        19 => 1,
        2 when e.Parameters.FirstOrDefault() is 1 or 3 => 1,
        6 or 7 or 14 or 18 => 0,
        _ => -1,
    };
    private RoutePoint SelectedRoute()
        => selected as RoutePoint ?? (selected is Vessel { Route: >= 0 } s ? new RoutePoint(s.RouteSource, s.Route, s.Waypoint) :
            throw new ArgumentException("请先选择航点或使用该航线的船只。"));
    private void InsertPoint()
    {
        var p = SelectedRoute(); var routes = scene.State.CustomRoutes[p.Source]; var route = routes[p.Route];
        if (route.Length >= 1000) throw new ArgumentException("航点数量已达上限。");
        int at = Math.Clamp(p.Index + 1, 0, route.Length); var a = route[Math.Clamp(p.Index, 0, route.Length - 1)];
        var b = at < route.Length ? route[at] : new WorldPoint(Math.Min(scene.Map.Width - 1, a.X + 24), a.Y);
        routes[p.Route] = [.. route.Take(at), new((a.X + b.X) / 2, (a.Y + b.Y) / 2), .. route.Skip(at)];
        foreach (var ship in scene.State.Vessels.Where(v => v.RouteSource == p.Source && v.Route == p.Route && v.Waypoint >= at)) ship.Waypoint++;
        Changed(new RoutePoint(p.Source, p.Route, at));
    }
    private void DeleteRoute()
    {
        var p = SelectedRoute();
        if (scene.State.Vessels.Any(v => v.RouteSource == p.Source && v.Route == p.Route) ||
            scene.State.CustomFleetWaves is { } w && w.RouteSource == p.Source && w.Routes.Contains(p.Route))
            throw new ArgumentException("该航线正被船只或编队刷新引用，请先解除引用。");
        scene.State.CustomRoutes[p.Source] = scene.State.CustomRoutes[p.Source].Where((_, i) => i != p.Route).ToArray();
        foreach (var ship in scene.State.Vessels.Where(v => v.RouteSource == p.Source && v.Route > p.Route)) ship.Route--;
        if (scene.State.CustomFleetWaves is { } waves && waves.RouteSource == p.Source)
            waves.Routes = waves.Routes.Select(id => id > p.Route ? id - 1 : id).ToArray();
        clipboard = [];
        ClearSelection(); Commit(); checkpointSelection = []; Rebuild(); sea.Invalidate();
    }
    private void CheckEventChains()
    {
        ValidateScene();
        var notes = new List<string>(); var all = scene.State.Events.ToDictionary(e => e.Id);
        var reachable = new HashSet<int>(all.Values.Where(e => e.Exists && e.Enabled && (e.Definition.Flags & 16) == 0 && (e.Definition.Flags & 15) != 0).Select(e => e.Id));
        foreach (var ship in scene.State.Vessels.Where(v => v.Health > 0 && v.EventId >= 0)) reachable.Add(ship.EventId);
        var queue = new Queue<int>(reachable);
        while (queue.Count > 0)
            if (all.TryGetValue(queue.Dequeue(), out var current))
                foreach (int id in current.Links[1].Concat(current.Links[2])) if (reachable.Add(id)) queue.Enqueue(id);
        foreach (var e in all.Values.Where(e => e.Id >= 2 && e.Exists && !reachable.Contains(e.Id)))
            notes.Add($"#{e.Id} 未发现触发入口；可能是预留事件或遗漏了启用／调用链接。");
        var visited = new HashSet<int>(); var visiting = new HashSet<int>();
        void Visit(int id)
        {
            if (visiting.Contains(id)) { notes.Add($"#{id} 存在循环调用路径；请确认有计数、禁用或删除来终止。"); return; }
            if (!visited.Add(id) || !all.TryGetValue(id, out var e)) return;
            visiting.Add(id); foreach (int child in e.Links[2]) Visit(child); visiting.Remove(id);
        }
        foreach (int id in all.Keys) Visit(id);
        foreach (var e in all.Values.Where(e => e.DeleteLinks.Any(id => id < 2))) notes.Add($"#{e.Id} 会删除系统保留事件，可能影响无线电奖励或清理。");
        foreach (var e in all.Values.Where(e => e.Definition.Type == 9 && !reachable.Contains(e.Id))) notes.Add($"成功事件 #{e.Id} 可能不可达。");
        using var window = new Form { Icon = GameIcon.Value, Text = "事件链检查（静态分析）", ClientSize = new(800, 600), AutoScaleMode = AutoScaleMode.Dpi, StartPosition = FormStartPosition.CenterParent, Font = Font };
        EventSettingsDialog.FitToScreen(window);
        window.Controls.Add(new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
            Text = "参数和引用检查通过。\r\n以下为静态提示，不代表实际任务一定有错：\r\n\r\n" + (notes.Count == 0 ? "未发现明显的孤立事件或调用环。" : string.Join("\r\n", notes.Distinct())) });
        window.ShowDialog(this);
    }
    private void ValidateScene()
    {
        scene.ValidateFleetWaveSettings(scene.State);
        foreach (var ev in scene.State.Events)
        {
            var d = ev.Definition;
            if (ev.DeleteLinks.Length > 100 || ev.Links.Any(ids => ids.Length > 100)) throw new ArgumentException($"事件 #{ev.Id} 每组链接最多100项。");
            int count = d.Type switch { 5 or 6 => 3, 10 => 2, 1 or 4 or 7 or 9 or 13 or 14 or 16 => 1, 18 or 19 => 2, 2 => d.Parameters.FirstOrDefault() == 2 ? 4 : d.Parameters.FirstOrDefault() is 1 or 3 ? 3 : 2, _ => 0 };
            if (d.Parameters.Length < count || ev.Links.Append(ev.DeleteLinks).Any(ids => ids.Any(id => scene.State.Events.All(e => e.Id != id)))) throw new ArgumentException($"事件 #{ev.Id} 参数不足或存在无效链接。");
            int text = d.Type == 5 && d.Parameters.Length >= 2 ? d.Parameters[0] * 256 + d.Parameters[1] : -1;
            if (d.Type == 5 && ev.CustomText.Length == 0 && (text < 0 || text >= content.Chinese.Length)) throw new ArgumentException($"事件 #{ev.Id} 文字索引无效。");
            if (d.Parameters.Any(value => value is < 0 or > 255)) throw new ArgumentException($"事件 #{ev.Id} 的原版参数应在 0–255 之间。");
            int targetIndex = d.Type == 19 || d.Type == 2 && d.Parameters.FirstOrDefault() is 1 or 3 ? 1 : 0;
            if ((d.Type is 6 or 7 or 14 or 18 or 19 || d.Type == 2 && d.Parameters.FirstOrDefault() is 1 or 3) &&
                d.Parameters[targetIndex] != 255 && scene.State.Vessels.All(ship => ship.Id != ev.ShipOffset + d.Parameters[targetIndex]))
                throw new ArgumentException($"事件 #{ev.Id} 引用的船只不存在。");
            if (d.Type == 13 && ev.Counter <= 0) throw new ArgumentException($"计数器 #{ev.Id} 剩余次数必须大于零。");
        }
        foreach (var ship in scene.State.Vessels)
            if (ship.Behavior == 2 && ship.Route < 0 || ship.Route >= 0 && (ship.Route >= scene.State.CustomRoutes[ship.RouteSource].Length || ship.Waypoint >= scene.State.CustomRoutes[ship.RouteSource][ship.Route].Length))
                throw new ArgumentException($"船 #{ship.Id} 的巡逻航线／起始航点无效。");
    }
    private void NewRegionalScene()
    {
        if (!Discard()) return;
        var charts = Path.Combine(root, "pc-port", "user-data", "海图");
        using var file = new OpenFileDialog { Title = "选择区域海图", Filter = RegionalChart.Filter,
            InitialDirectory = Directory.Exists(charts) ? charts : Path.Combine(AppContext.BaseDirectory, "regions") };
        if (file.ShowDialog(this) != DialogResult.OK) return;
        var chart = RegionalChart.Load(file.FileName);
        var map = new LegacyMap(chart.Terrain, true, chart.WrapX);
        var places = chart.Places;
        string mapName = Path.GetFileNameWithoutExtension(file.FileName);
        if (file.FileName.EndsWith(".places.json", StringComparison.OrdinalIgnoreCase))
            mapName = Path.GetFileNameWithoutExtension(mapName);
        using var previewArt = new OriginalArt(content);
        previewArt.EnsureMap(map, places);
        using var overview = OriginalArt.UsesMapChunks(map) ? OriginalArt.TerrainOverview(map, OriginalArt.StrategicLayout(map, false).Size) : null;
        using var picker = new Form { Icon = GameIcon.Value, Text = "选择战区 · " + mapName,
            StartPosition = FormStartPosition.CenterParent, ClientSize = new(930, 740), AutoScaleMode = AutoScaleMode.Dpi };
        EventSettingsDialog.FitToScreen(picker);
        var preview = new RegionalMapPicker(overview ?? previewArt.Map, map, places) { Dock = DockStyle.Fill };
        var hint = new Label { Dock = DockStyle.Top, Height = 32, Text = "拖出矩形选择战区，或直接使用整张海图。新战区从空白场景开始。" };
        var create = new OriginalButton(art) { Text = "创建所选战区", Dock = DockStyle.Bottom, Height = 52, DialogResult = DialogResult.OK };
        picker.Controls.Add(preview); picker.Controls.Add(hint); picker.Controls.Add(create);
        picker.AcceptButton = create;
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        Rectangle area = preview.TileSelection;
        scene.StartRegion(map.Crop(area.Left, area.Top, area.Width + 1, area.Height + 1), mapName[..Math.Min(mapName.Length, 180)],
            map.WrapX && area.Width == map.Columns - 1);
        scene.State.RegionalPlaces = places.Select(p => p with
        {
            Position = new(p.Position.X - area.Left * 24, p.Position.Y - area.Top * 24)
        }).Where(p => p.Position.X >= 0 && p.Position.Y >= 0 &&
            p.Position.X < scene.Map.Width && p.Position.Y < scene.Map.Height).ToArray();
        scene.State.Paused = true;
        scene.State.ShowDetectionRanges = scene.State.ShowEventBoundaries = true;
        currentFile = null; ClearSelection(); Rebuild();
        SelectObject(scene.Player, true); ResetHistory(); dirty = true; Rebuild();
    }
    private void Open()
    {
        if (!Discard()) return;
        using var dialog = new OpenFileDialog { Filter = "自定义关卡|*.mission.json", InitialDirectory = directory };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var candidate = new Simulation(content); candidate.Load(dialog.FileName);
        if (candidate.State.CustomMissionName.Length == 0) throw new ArgumentException("请选择编辑器保存的自定义关卡文件。");
        scene.Load(dialog.FileName);
        scene.State.Paused = true; ClearSelection(); currentFile = dialog.FileName; dirty = false; Rebuild(); sea.CenterOn(scene.Player.Position); ResetHistory();
    }
    private bool Save(bool saveAs)
    {
        ValidateScene();
        string? path = currentFile;
        if (saveAs || path == null)
        {
            using var dialog = new SaveFileDialog { Filter = "自定义关卡|*.mission.json", DefaultExt = "mission.json", InitialDirectory = directory, FileName = "自定义关卡.mission.json" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            path = dialog.FileName;
        }
        scene.State.Paused = false;
        try { scene.Save(path); } finally { scene.State.Paused = true; }
        currentFile = path; dirty = false; savedCheckpoint = checkpoint = JsonSerializer.Serialize(scene.State); Rebuild(); return true;
    }
    private static string? SelectionKey(object? item) => item switch
    {
        Vessel v => "S:" + v.Id, RuntimeEvent e => "E:" + e.Id,
        RoutePoint p => $"P:{p.Source}:{p.Route}:{p.Index}", _ => null
    };
    private string[] SelectionKeys() => selection.Select(SelectionKey).OfType<string>().ToArray();
    private void ResetHistory()
    {
        undo.Clear(); redo.Clear(); checkpoint = savedCheckpoint = JsonSerializer.Serialize(scene.State);
        checkpointSelection = SelectionKeys();
        clipboard = [];
        lastMapPointer = null;
    }
    private void Commit()
    {
        string next = JsonSerializer.Serialize(scene.State);
        if (next == checkpoint) return;
        undo.Add(new(checkpoint, checkpointSelection));
        if (undo.Count > 50) undo.RemoveAt(0);
        redo.Clear(); checkpoint = next; dirty = checkpoint != savedCheckpoint;
    }
    private void Restore(Revision revision)
    {
        var snapshot = JsonSerializer.Deserialize<GameState>(revision.Json) ?? throw new InvalidDataException("编辑历史无效。");
        foreach (var property in typeof(GameState).GetProperties().Where(p => p.CanRead && p.CanWrite))
            property.SetValue(scene.State, property.GetValue(snapshot));
        ClearSelection(); checkpoint = revision.Json;
        selection.AddRange(revision.Selection.Select(ResolveSelection).OfType<object>());
        dirty = checkpoint != savedCheckpoint; Rebuild(); UpdateSelection();
    }
    private object? ResolveSelection(string key)
    {
        string[] parts = key.Split(':');
        if (parts.Length == 2 && int.TryParse(parts[1], out int id))
            return parts[0] == "S" ? scene.State.Vessels.FirstOrDefault(v => v.Id == id) : scene.State.Events.FirstOrDefault(e => e.Id == id);
        if (parts.Length == 4 && int.TryParse(parts[1], out int source) && int.TryParse(parts[2], out int route) && int.TryParse(parts[3], out int point) &&
            scene.State.CustomRoutes.TryGetValue(source, out var routes) && route < routes.Length && point < routes[route].Length)
            return new RoutePoint(source, route, point);
        return null;
    }
    private void Undo()
    {
        if (undo.Count == 0) return;
        redo.Add(new(JsonSerializer.Serialize(scene.State), SelectionKeys()));
        var revision = undo[^1]; undo.RemoveAt(undo.Count - 1); Restore(revision);
    }
    private void Redo()
    {
        if (redo.Count == 0) return;
        undo.Add(new(JsonSerializer.Serialize(scene.State), SelectionKeys()));
        var revision = redo[^1]; redo.RemoveAt(redo.Count - 1); Restore(revision);
    }
    private RuntimeEvent? ChooseEvent(bool textOnly)
    {
        if (selected is RuntimeEvent current && (!textOnly || current.Definition.Type == 5)) return current;
        using var window = new Form { Icon = GameIcon.Value, Text = textOnly ? "选择文字事件" : "选择事件", ClientSize = new(700, 520),
            AutoScaleMode = AutoScaleMode.Dpi, StartPosition = FormStartPosition.CenterParent, Font = Font };
        EventSettingsDialog.FitToScreen(window);
        var list = new ListBox { Dock = DockStyle.Fill, HorizontalScrollbar = true };
        var choices = scene.State.Events.Where(e => !textOnly || e.Definition.Type == 5).OrderBy(e => e.Id).ToArray();
        foreach (var e in choices)
        {
            int id = e.Definition.Parameters.Length > 1 ? e.Definition.Parameters[0] * 256 + e.Definition.Parameters[1] : -1;
            string text = e.CustomText.Length > 0 ? e.CustomText : e.Definition.Type == 5 && id >= 0 && id < content.Chinese.Length ? content.Chinese[id] : "";
            list.Items.Add(EventSettingsDialog.Label(e) + "  " + text.Replace("\r", " ").Replace("\n", " "));
        }
        if (choices.Length == 0) { MessageBox.Show(this, "尚无文字事件。请添加事件，再用“事件设置”选择横幅文字类型。"); return null; }
        int preferred = selected is RuntimeEvent parent ? Array.FindIndex(choices, e => parent.Links.Any(ids => ids.Contains(e.Id))) : -1;
        list.SelectedIndex = Math.Max(0, preferred);
        var okay = new OriginalButton(art) { Text = "选择", Dock = DockStyle.Bottom, Height = 54, DialogResult = DialogResult.OK };
        window.Controls.Add(list); window.Controls.Add(okay); window.AcceptButton = okay;
        return window.ShowDialog(this) == DialogResult.OK && list.SelectedIndex >= 0 ? choices[list.SelectedIndex] : null;
    }
    private void EditEvent()
    {
        var item = ChooseEvent(false); if (item == null) return;
        var draft = JsonSerializer.Deserialize<RuntimeEvent>(JsonSerializer.Serialize(item))!;
        if (!EventSettingsDialog.Edit(this, scene, art, draft)) return;
        scene.State.Events[scene.State.Events.IndexOf(item)] = draft; Changed(draft);
    }
    private void EditText()
    {
        var item = ChooseEvent(true); if (item == null) return;
        var draft = JsonSerializer.Deserialize<RuntimeEvent>(JsonSerializer.Serialize(item))!;
        if (!EventTextDialog.Edit(this, content, art, draft)) return;
        scene.State.Events[scene.State.Events.IndexOf(item)] = draft; Changed(draft);
    }
    private void Play()
    {
        if (!Save(false)) return;
        var voyage = new Simulation(content); voyage.Load(currentFile!); voyage.State.Paused = false; voyage.State.InBattle = true;
        voyage.State.RenderEngine = sea is Direct2DSeaCanvas ? RenderEngine.Direct2D : RenderEngine.GdiPlus;
        if (!TransitionDialogs.Briefing(this, voyage, art)) return;
        string previewSave = Path.Combine(Path.GetTempPath(), "torpedo-editor-" + Guid.NewGuid().ToString("N") + ".json");
        using var battle = new MainForm(content, root, voyage, previewSave, currentFile, editorPreview: true);
        Hide();
        try { battle.ShowDialog(); }
        finally
        {
            Show(); Activate();
            File.Delete(previewSave);
            File.Delete(previewSave + ".tmp");
        }
    }
    protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) { navigation.Dispose(); art.Dispose(); } }

    private sealed class PropertyView(SceneProperties model, object item) : CustomTypeDescriptor(TypeDescriptor.GetProvider(model).GetTypeDescriptor(model))
    {
        public override object GetPropertyOwner(PropertyDescriptor? pd) => model;
        public override PropertyDescriptorCollection GetProperties() => GetProperties(null);
        public override PropertyDescriptorCollection GetProperties(Attribute[]? attributes)
            => new(base.GetProperties(attributes).Cast<PropertyDescriptor>().Where(p => p.Category is "标识" or "位置" or "关卡" ||
                item is Vessel && p.Category is "船只" or "航行" || item is RuntimeEvent && p.Category is "事件" or "区域" or "事件链接" or "事件文字").ToArray());
    }
}
