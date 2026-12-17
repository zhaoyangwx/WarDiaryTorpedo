using System.Diagnostics;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class MainForm : Form
{
    private readonly LegacyContent content;
    private readonly string? customMissionPath;
    private readonly bool editorPreview;
    private readonly Simulation game;
    private readonly OriginalArt art;
    private Camera SeaCamera => gdiSea?.Camera ?? d2dSea!.Camera;
    private void RecenterSea() { gdiSea?.Recenter(); d2dSea?.Recenter(); }
    private void AdvanceSeaCamera(double dt) { gdiSea?.AdvanceCamera(dt); d2dSea?.AdvanceCamera(dt); }
    private void SetSeaZoom(double zoom) { gdiSea?.SetWorldZoom(zoom); d2dSea?.SetWorldZoom(zoom); }
    private void SetSeaInterfaceScale(double scale) { if (gdiSea != null) gdiSea.InterfacePixelScale = scale; if (d2dSea != null) d2dSea.InterfacePixelScale = scale; }
    private readonly Control sea;
    private readonly SeaCanvas? gdiSea;
    private readonly Direct2DSeaCanvas? d2dSea;
    private readonly MiniMap mini;
    private readonly TubePanel tubes;
    private readonly InstrumentDashboard instruments;
    private readonly NoticeBanner notice;
    private readonly FlowLayoutPanel toolbar = new() { WrapContents = true, AutoScroll = true };
    private readonly Panel dashboard = new();
    private readonly Panel controlsHost = new() { AutoScroll = true };
    private readonly FlowLayoutPanel commands = new() { WrapContents = true, AutoSize = false };
    private readonly Label status = new() { AutoSize = false };
    private readonly Label title = new() { Text = "鱼雷战纪   /   航行控制台", AutoSize = false };
    private readonly TabControl information = new();
    private readonly TextBox log = TextBox();
    private readonly TextBox briefing = TextBox();
    private readonly TextBox help = TextBox();
    private readonly EventStatusBox events = new();
    private readonly ComboBox missionBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox modeBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox boatBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox navigationBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox noticeBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox preventSurface = new() { Text = "禁止自动上浮", AutoSize = false, ForeColor = Ink };
    private readonly CheckBox autoFast = new() { Text = "自动快进", AutoSize = false, ForeColor = Ink };
    private readonly CheckBox hudOverlay = new() { Text = "状态框 F1", AutoSize = false, ForeColor = Ink };
    private readonly CheckBox distanceRanges = new() { Text = "距离圈 F2", AutoSize = false, ForeColor = Ink };
    private readonly CheckBox eventBoundaries = new() { Text = "事件边界 F3", AutoSize = false, ForeColor = Ink };
    private readonly ComboBox timeBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox zoomBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Button pause;
    private readonly Button attack;
    private readonly Button god;
    private readonly Button terrain;
    private readonly Button fireProtection;
    private readonly ToolTip tips = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 15 };
    private readonly Stopwatch watch = Stopwatch.StartNew();
    private readonly CheatKeys cheats = new();
    private readonly HashSet<Keys> fireKeysDown = [];
    private readonly HashSet<Keys> pressed = [];
    private readonly string savePath;
    private readonly MidiPlayer music = new();
    private readonly List<(Control Control, int Width, int Height)> toolbarItems = [];
    private double previous;
    private double previousUi;
    private double previousMini;
    private float interfaceScale = 1;
    private Font? uiFont;
    private bool ready;
    private bool compact;
    private bool fullscreen;
    private FormBorderStyle savedBorderStyle;
    private FormWindowState savedWindowState;
    private Rectangle savedBounds;
    internal bool OutcomeRequested { get; private set; }
    private int lastLogCount = -1;
    private static readonly Color Ink = Color.FromArgb(233, 224, 202);
    private static readonly Color PanelColor = Color.FromArgb(25, 42, 48);

    public MainForm(LegacyContent content, string root, Simulation? session = null, string? customSavePath = null, string? customMissionPath = null,
        bool editorPreview = false)
    {
        this.content = content; this.customMissionPath = customMissionPath; game = session ?? new(content); art = new(content);
        this.editorPreview = editorPreview;
        if (this.customMissionPath == null && game.State.CustomMissionName.Length > 0 && File.Exists(game.State.CustomMissionSourcePath))
            this.customMissionPath = game.State.CustomMissionSourcePath;
        if (this.customMissionPath != null) game.State.CustomMissionSourcePath = this.customMissionPath;
        if (session == null) game.InitializeBoatLibrary(Path.Combine(root, "pc-port", "user-data", "船型库.json"));
        if (game.State.RenderEngine == RenderEngine.Direct2D)
        {
            d2dSea = new(game, art);
            sea = d2dSea;
            mini = new(game, art, d2dSea);
        }
        else
        {
            gdiSea = new(game, art);
            sea = gdiSea;
            mini = new(game, art, gdiSea);
        }
        if (d2dSea != null) timer.Interval = 10;
        tubes = new(game, art) { ForeColor = Ink };
        instruments = new(game, art); notice = new(game, art) { Visible = false };
        savePath = customSavePath ?? Path.Combine(root, "pc-port", "user-data", "航行存档.json");
        Text = $"鱼雷战纪 · PC {Program.Version}"; BackColor = Color.FromArgb(12, 25, 32); ForeColor = Ink;
        AutoScaleMode = AutoScaleMode.None; KeyPreview = true; DoubleBuffered = true;
        StartPosition = FormStartPosition.CenterScreen;
        float dpi = DeviceDpi / 96f;
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
        ClientSize = new(Math.Min((int)(1440 * dpi), area.Width - 50), Math.Min((int)(900 * dpi), area.Height - 100));
        MinimumSize = new(800, 600);
        WindowState = FormWindowState.Maximized;
        Icon = GameIcon.Value;
        events.Dock = DockStyle.None;
        Controls.AddRange([toolbar, dashboard, sea, instruments, information, events, notice]);
        dashboard.BackColor = PanelColor; toolbar.BackColor = PanelColor;
        dashboard.Controls.AddRange([title, mini, status, controlsHost]); controlsHost.Controls.Add(commands);
        if (gdiSea != null) gdiSea.TubeOverlay = tubes;
        if (d2dSea != null) d2dSea.TubeOverlay = tubes;
        title.ForeColor = Color.FromArgb(233, 198, 120); status.ForeColor = Ink;
        missionBox.Items.AddRange(MissionChoice.Ordered(content));
        missionBox.Enabled = this.customMissionPath == null;
        missionBox.SelectedItem = missionBox.Items.Cast<MissionChoice>().First(item => item.Index == game.State.MissionIndex);
        modeBox.Items.AddRange(["自动瞄准", "手动瞄准"]); modeBox.SelectedIndex = game.State.Realistic ? 1 : 0;
        modeBox.SelectedIndexChanged += (_, _) => { if (ready && game.State.Realistic != (modeBox.SelectedIndex == 1)) Send(CommandKind.SetAimMode, modeBox.SelectedIndex); };
        boatBox.Items.AddRange(game.Boats.Profiles.Cast<object>().ToArray());
        boatBox.SelectedIndex = Math.Max(0, game.Boats.Profiles.FindIndex(p => p.Id == game.State.BoatId));
        boatBox.SelectedIndexChanged += (_, _) => { if (ready && boatBox.SelectedItem is BoatProfile profile && game.State.BoatId != profile.Id) { Send(CommandKind.SelectBoat, boatBox.SelectedIndex); RefreshBoatChoices(); } };
        timeBox.Items.AddRange(["时间 1×", "时间 2×", "时间 4×", "时间 8×"]); timeBox.SelectedIndex = 0;
        zoomBox.Items.Add(game.Map.WrapX ? "全图" : "适配");
        zoomBox.Items.AddRange(Camera.ScaleSteps.Select(level => $"{level:0.#####}×").ToArray());
        zoomBox.SelectedIndex = 1 + Camera.ScaleSteps.TakeWhile(z => z < 2).Count();
        timeBox.SelectedIndexChanged += (_, _) => Send(CommandKind.TimeScale, 1 << timeBox.SelectedIndex);
        zoomBox.SelectionChangeCommitted += (_, _) =>
        {
            if (ready && zoomBox.SelectedIndex >= 0)
                SetSeaZoom(zoomBox.SelectedIndex == 0 ? 0 : Camera.ScaleSteps[zoomBox.SelectedIndex - 1]);
        };
        AddToolbar(missionBox, 180); AddToolbar(modeBox, 108);
        AddToolbar(boatBox, 130);
        AddToolbar(Button("海图 F1", ShowMap), 80);
        AddToolbar(Button("原版视图 F4", ToggleOriginalView), 116);
        AddToolbar(Button("数据编辑", ShowEditor), 90);
        navigationBox.Items.AddRange(["原版操控", "目标操控"]); navigationBox.SelectedIndex = (int)game.State.NavigationMode;
        navigationBox.SelectedIndexChanged += (_, _) => { if (ready) Send(CommandKind.NavigationMode, navigationBox.SelectedIndex); };
        AddToolbar(navigationBox, 110);
        noticeBox.Items.AddRange(["横幅：暂停确认", "横幅：3秒消失"]); noticeBox.SelectedIndex = (int)game.State.NoticeMode;
        noticeBox.SelectedIndexChanged += (_, _) => { if (ready) { Send(CommandKind.NoticeMode, noticeBox.SelectedIndex); notice.Synchronize(); } };
        AddToolbar(noticeBox, 150);
        preventSurface.Checked = game.State.PreventAutomaticSurface;
        preventSurface.CheckedChanged += (_, _) => game.State.PreventAutomaticSurface = preventSurface.Checked;
        AddToolbar(preventSurface, 130);
        autoFast.Checked = game.State.AutoFastForward; autoFast.CheckedChanged += (_, _) => game.State.AutoFastForward = autoFast.Checked;
        AddToolbar(autoFast, 100);
        if (!editorPreview)
        {
            recording.Checked = game.RecordingEnabled;
            recording.CheckedChanged += (_, _) => ToggleRecording();
            AddToolbar(recording, 175);
        }
        hudOverlay.Checked = game.State.ShowHudOverlay;
        hudOverlay.CheckedChanged += (_, _) => { if (ready && game.State.ShowHudOverlay != hudOverlay.Checked) Send(CommandKind.HudOverlay); };
        AddToolbar(hudOverlay, 110);
        distanceRanges.Checked = game.State.ShowDetectionRanges;
        distanceRanges.CheckedChanged += (_, _) => { if (ready && game.State.ShowDetectionRanges != distanceRanges.Checked) Send(CommandKind.DetectionOverlay); };
        AddToolbar(distanceRanges, 120);
        eventBoundaries.Checked = game.State.ShowEventBoundaries;
        eventBoundaries.CheckedChanged += (_, _) => { if (ready && game.State.ShowEventBoundaries != eventBoundaries.Checked) Send(CommandKind.EventOverlay); };
        AddToolbar(eventBoundaries, 130);
        AddToolbar(Button("重新出航", () => Guard(NewVoyage)), 90);
        AddToolbar(Button("保存", () => Guard(() => game.Save(savePath))), 60);
        AddToolbar(Button("读取", () => Guard(LoadGame)), 60);
        AddToolbar(timeBox, 100); AddToolbar(zoomBox, 105);
        AddToolbar(Button("界面 −", () => SetInterfaceScale(interfaceScale - .125f)), 70);
        AddToolbar(Button("界面 ＋", () => SetInterfaceScale(interfaceScale + .125f)), 70);
        AddToolbar(Button("音乐", ToggleMusic), 64);
        AddToolbar(Button("返回主菜单", Close), 105);
        AddCommand("减速  8 / S", () => Send(CommandKind.Throttle, -1));
        AddCommand("加速  2 / W", () => Send(CommandKind.Throttle, 1));
        AddCommand("左转  4 / A", () => Send(game.State.AttackMode ? CommandKind.AimStep : CommandKind.Heading, game.State.AttackMode ? -15 : game.Player.Heading - 15));
        AddCommand("右转  6 / D", () => Send(game.State.AttackMode ? CommandKind.AimStep : CommandKind.Heading, game.State.AttackMode ? 15 : game.Player.Heading + 15));
        AddCommand("上浮  1 / Q", () => Send(CommandKind.Rise));
        AddCommand("下潜  7 / E", () => Send(CommandKind.Dive));
        AddCommand("发射鱼雷  5 / 空格", () => Send(CommandKind.Fire));
        attack = AddCommand("攻击模式  9", () => Send(CommandKind.AttackMode));
        pause = AddCommand("暂停  P", () => Send(CommandKind.Pause));
        AddCommand("回到潜艇  Home", RecenterSea);
        god = AddCommand("无敌：关", () => Send(CommandKind.GodMode));
        terrain = AddCommand("地形破坏：关", () => Send(CommandKind.DestructibleTerrain));
        fireProtection = AddCommand("开火保护：关", () => Send(CommandKind.FireProtection));
        tips.SetToolTip(fireProtection, "预计会命中友船时禁止发射。自动模式还要求有瞄准线。");
        AddCommand("补满鱼雷", () => Send(CommandKind.Reload));
        AddCommand("作弊：任务成功", () => Send(CommandKind.Complete));
        AddCommand("作弊：任务失败", () => Send(CommandKind.Fail));
        AddCommand("进入下一任务", () =>
        {
            if (!game.State.Completed) return;
            if (game.State.PendingNews > 0) { ShowCareer(); return; }
            timer.Stop();
            try
            {
                if (TransitionDialogs.Award(this, game, art, id => music.Play(content.AssetPath(content.Resources[id].File), false, game.State.MusicVolume))
                    && game.Execute(new(CommandKind.NextMission))) SyncVoyage();
            }
            finally { previous = watch.Elapsed.TotalSeconds; UpdateMusic(); timer.Start(); }
        });
        AddCommand("结算 / 军旅档案", ShowCareer);
        tips.SetToolTip(god, "原版按键序列：226666668；鼠标可直接切换。");
        AddPage("航海日志", log); AddPage("任务简报", briefing); AddPage("操作说明", help);
        help.Text = "航行：2/8 或 W/S 调速；4/6 或 A/D 持续转向。\r\n深度：1/7 或 Q/E 上浮、下潜。\r\n攻击：按住 5/空格/回车连续发射；手动模式下 9 / 右键开关瞄准器，鼠标跟随瞄准、左键发射。\r\n非瞄准状态：原版操控左键指定航向；目标操控左键选择目的地，自动转向和调速，到达停车。键盘操舵可接管。\r\n中键拖动视野；滚轮缩放世界；Ctrl+滚轮缩放界面；Home 恢复跟随。\r\nP 暂停；F5 保存；F9 读取；F1 独立海图；F4 切换原版视图；Esc 返回场景或取消返航。\r\n任务横幅可切换暂停确认或三秒消失。返航可用按钮或 Enter 确认。\r\n数据编辑器可修改管数、速度、转向、耐久、鱼雷速度和射程并保存。\r\n禁止自动上浮：默认关闭，开启后在需要被迫上浮的位置停止。\r\n\r\n原版作弊序列：\r\n226666668：无敌\r\n344488833NN：任务成功及跳关\r\n23338：任务失败\r\n2288777744：地形破坏\r\n\r\n完整迁移差异见 outputs/原版功能核对.md。";
        void OnSeaChanged()
        {
            int idx = SeaCamera.IsFit ? 0 : 1 + Camera.ScaleSteps.TakeWhile(level => level < SeaCamera.Zoom).Count();
            if (zoomBox.SelectedIndex != idx) zoomBox.SelectedIndex = idx;
            mini.Invalidate();
        }
        if (gdiSea != null)
        {
            gdiSea.ZoomInterface = delta => SetInterfaceScale(interfaceScale + (delta > 0 ? .125f : -.125f));
            gdiSea.Changed += OnSeaChanged;
        }
        if (d2dSea != null)
        {
            d2dSea.ZoomInterface = delta => SetInterfaceScale(interfaceScale + (delta > 0 ? .125f : -.125f));
            d2dSea.Changed += OnSeaChanged;
        }
        // Coalesce bursts of combat messages instead of rebuilding the
        // native text control synchronously inside simulation callbacks.
        game.Message += _ => logDirty = true;
        DpiChanged += (_, _) => ApplyScale();
        Deactivate += (_, _) => { pressed.Clear(); fireKeysDown.Clear(); };
        KeyDown += HandleKeyDown; KeyUp += (_, e) => { pressed.Remove(e.KeyCode); fireKeysDown.Remove(e.KeyCode); };
        timer.Tick += (_, _) =>
        {
            double now = watch.Elapsed.TotalSeconds, dt = Math.Min(.1, now - previous); previous = now;
            if (!InputHasFocus() && !game.State.Paused)
            {
                int sign = (pressed.Any(k => k is Keys.D6 or Keys.NumPad6 or Keys.D or Keys.Right) ? 1 : 0)
                    - (pressed.Any(k => k is Keys.D4 or Keys.NumPad4 or Keys.A or Keys.Left) ? 1 : 0);
                if (sign != 0) game.Execute(new(game.State.AttackMode ? CommandKind.AimStep : CommandKind.Turn, sign * game.State.Submarine.TurnRate * 1000 / 1024 * dt));
            }
            if (game.State.Notices.Count > 0 || game.State.Paused || InputHasFocus())
                pressed.RemoveWhere(IsFireKey);
            else if (game.State.ReloadSeconds <= 0 && pressed.Any(IsFireKey))
                game.RepeatFire();
            game.AdvancePresentation(dt); game.Step(dt);
            if (originalView == null) AdvanceSeaCamera(dt);
            else
            {
                originalView.Advance(dt);
                UpdateOriginalCaption();
            }
            RecordFrame();
            if (game.State.Completed || game.State.Failed && game.State.Notices.Count == 0)
            {
                // The menu owns the result window. Close and dispose this
                // battle first, rather than leaving a modal battle behind it.
                OutcomeRequested = true; timer.Stop(); Close(); return;
            }
            if (!game.State.Paused && !game.NoticePaused)
            {
                sea.Invalidate();
                if (!fullscreen) instruments.Invalidate();
            }
            notice.Synchronize();
            if (now - previousUi >= .2)
            {
                previousUi = now; UpdateStatus(); UpdateMusic();
            }
            if (now - previousMini >= (mini.IsMagnified ? .1 : .5))
            {
                previousMini = now; mini.Invalidate();
            }
        };
        ready = true; ApplyScale(); UpdateBriefing(); UpdateStatus(); RefreshLog();
        FormClosed += (_, _) => FinishRecording();
        Shown += (_, _) => { RecordFrame(true); previous = watch.Elapsed.TotalSeconds; timer.Start(); sea.Focus(); };
    }

    private static TextBox TextBox() => new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
        BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(19, 34, 41), ForeColor = Ink, Dock = DockStyle.Fill };
    private Button Button(string text, Action action)
    {
        var button = new OriginalButton(art) { Text = text, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(41, 60, 63), ForeColor = Ink,
            UseVisualStyleBackColor = false, TabStop = false, Margin = new Padding(3) };
        button.FlatAppearance.BorderColor = Color.FromArgb(94, 111, 105);
        button.Click += (_, _) => { action(); sea.Focus(); };
        return button;
    }
    private Button AddCommand(string text, Action action) { var button = Button(text, action); commands.Controls.Add(button); return button; }
    private void AddToolbar(Control control, int width) { toolbar.Controls.Add(control); toolbarItems.Add((control, width, 30)); }
    private void AddPage(string text, Control control)
    {
        var page = new TabPage(text) { BackColor = control.BackColor, Padding = new Padding(8) };
        page.Controls.Add(control); information.TabPages.Add(page);
    }
    private int Px(float value) => Math.Max(1, (int)Math.Round(value * DeviceDpi / 96f * interfaceScale));
    public void SetInterfaceScale(float factor) { interfaceScale = Math.Clamp(factor, .75f, 1.75f); ApplyScale(); }
    private void ApplyScale()
    {
        if (!ready) return;
        if (uiFont == null || Math.Abs(uiFont.SizeInPoints - 9f * interfaceScale) > .001f)
        {
            var old = uiFont;
            uiFont = new Font("Microsoft YaHei UI", 9f * interfaceScale, FontStyle.Regular, GraphicsUnit.Point);
            Font = uiFont; old?.Dispose();
        }
        toolbar.Padding = new Padding(Px(5));
        foreach (var (control, width, height) in toolbarItems)
        {
            control.Size = new(Px(width), Px(height)); control.Margin = new Padding(Px(3));
        }
        commands.Padding = new Padding(Px(2));
        title.Padding = new Padding(Px(8), Px(3), 0, 0);
        status.Padding = new Padding(Px(8), Px(3), 0, 0);
        LayoutPanels();
    }
    protected override void OnResize(EventArgs e) { base.OnResize(e); if (ready) LayoutPanels(); }
    private void LayoutPanels()
    {
        if (!ready || ClientSize.Width < 1 || ClientSize.Height < 1) return;
        int width = ClientSize.Width, height = ClientSize.Height, gap = Px(6);
        if (originalView != null)
        {
            int buttonHeightPx = Px(32);
            int scale = Math.Max(1, Math.Min(width / 176, (height - buttonHeightPx - gap) / 208));
            int left = (width - 176 * scale) / 2, top = (height - 208 * scale - buttonHeightPx - gap) / 2;
            originalView.SetBounds(left, top, 176 * scale, 208 * scale);
            exitOriginal!.SetBounds(left, originalView.Bottom + gap, originalView.Width, buttonHeightPx);
            int banner = Math.Min(156 * scale, Px(210));
            notice.SetBounds(left, top + (156 * scale - banner) / 2, originalView.Width, banner);
            notice.Synchronize();
            return;
        }
        if (fullscreen)
        {
            sea.SetBounds(0, 0, width, height);
            tubes.SetBounds(Px(8), Px(8), Math.Min(Px(360), Math.Max(Px(160), sea.Width / 2 - Px(16))), Px(72));
            tubes.Font = Font;
            SetSeaInterfaceScale(DeviceDpi / 96d * interfaceScale);
            notice.SetBounds(gap, Math.Max(gap, (height - Px(180)) / 2), Math.Max(1, width - gap * 2), Math.Min(Px(260), Math.Max(Px(180), height - gap * 2)));
            notice.Synchronize();
            sea.Invalidate();
            return;
        }
        int rows = 1, used = 0, available = Math.Max(1, width - toolbar.Padding.Horizontal);
        foreach (var item in toolbarItems)
        {
            int span = item.Control.Width + item.Control.Margin.Horizontal;
            if (used > 0 && used + span > available) { rows++; used = 0; }
            used += span;
        }
        int toolbarHeight = rows * Px(36) + toolbar.Padding.Vertical;
        toolbar.SetBounds(0, 0, width, toolbarHeight);
        compact = width < Px(1100) || height < Px(740);
        if (!compact)
        {
            int side = Px(320), bottom = Px(120), instrumentHeight = Px(86);
            sea.SetBounds(gap, toolbarHeight + gap, width - side - gap * 3, height - toolbarHeight - bottom - instrumentHeight - gap * 4);
            instruments.SetBounds(gap, sea.Bottom + gap, sea.Width, instrumentHeight);
            information.SetBounds(gap, instruments.Bottom + gap, (sea.Width - gap) * 3 / 5, bottom);
            events.SetBounds(information.Right + gap, instruments.Bottom + gap, sea.Width - information.Width - gap, bottom);
            dashboard.SetBounds(sea.Right + gap, toolbarHeight + gap, side, height - toolbarHeight - gap * 2);
            title.SetBounds(0, 0, side, Px(30));
            int mapHeight = Math.Clamp(dashboard.Height - Px(540), Px(140), Px(210));
            mini.SetBounds(gap, title.Bottom, side - gap * 2, mapHeight);
            status.SetBounds(0, mini.Bottom + gap, side, Px(144));
            controlsHost.SetBounds(0, status.Bottom + gap, side, Math.Max(1, dashboard.Height - status.Bottom - gap));
        }
        else
        {
            int dashHeight = Math.Min(Px(220), Math.Max(Px(170), height / 3));
            int logHeight = Math.Min(Px(105), Math.Max(Px(70), height / 7));
            int instrumentHeight = Px(65);
            sea.SetBounds(gap, toolbarHeight + gap, width - gap * 2, Math.Max(50, height - toolbarHeight - dashHeight - logHeight - instrumentHeight - gap * 5));
            instruments.SetBounds(gap, sea.Bottom + gap, sea.Width, instrumentHeight);
            dashboard.SetBounds(gap, instruments.Bottom + gap, width - gap * 2, dashHeight);
            information.SetBounds(gap, dashboard.Bottom + gap, width - gap * 2, Math.Max(25, height - dashboard.Bottom - gap * 2));
            information.Width = (width - gap * 3) * 3 / 5;
            events.SetBounds(information.Right + gap, information.Top, Math.Max(1, width - information.Right - gap * 2), information.Height);
            int mapWidth = Math.Min(Px(140), width / 5), statsWidth = Math.Min(Px(210), width / 3);
            title.SetBounds(0, 0, mapWidth + statsWidth, Px(28));
            mini.SetBounds(0, title.Bottom, mapWidth, Math.Max(1, dashHeight - title.Height));
            status.SetBounds(mapWidth, title.Bottom, statsWidth, Math.Min(Px(108), Math.Max(1, dashHeight - title.Height)));
            controlsHost.SetBounds(mapWidth + statsWidth + gap, 0, Math.Max(1, dashboard.Width - mapWidth - statsWidth - gap), dashHeight);
        }
        tubes.SetBounds(Px(8), Px(8), Math.Min(Px(360), Math.Max(Px(160), sea.Width / 2 - Px(16))), Px(72));
        tubes.Font = Font;
        SetSeaInterfaceScale(DeviceDpi / 96d * interfaceScale);
        commands.SuspendLayout();
        commands.Width = Math.Max(1, controlsHost.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - Px(4));
        int columns = compact && commands.Width >= Px(390) ? 3 : 2;
        int buttonWidth = Math.Max(Px(110), (commands.Width - commands.Padding.Horizontal) / columns - Px(6));
        int buttonHeight = compact ? 28 : 31;
        foreach (Control button in commands.Controls) { button.Size = new(buttonWidth, Px(buttonHeight)); button.Margin = new Padding(Px(2)); }
        commands.Height = ((commands.Controls.Count + columns - 1) / columns) * Px(buttonHeight + 4) + commands.Padding.Vertical;
        commands.ResumeLayout(true);
        controlsHost.AutoScrollMinSize = new(0, commands.Height);
        notice.SetBounds(sea.Left + gap, Math.Max(toolbar.Bottom + gap, sea.Top + (sea.Height - Px(180)) / 2), Math.Max(1, sea.Width - gap * 2), Math.Min(Px(260), Math.Max(Px(180), sea.Height - gap * 2)));
        notice.Synchronize();
        sea.Invalidate(); mini.Invalidate();
    }
    private bool logDirty;
    private int lastLogRenderedCount;
    private string? lastLogFirstLine;
    private void Send(CommandKind kind, double value = 0)
    {
        if (game.Execute(new(kind, value)) && (kind is CommandKind.GodMode or CommandKind.FireProtection) && !editorPreview)
            Guard(() => game.SavePreferences(Path.Combine(Path.GetDirectoryName(savePath)!, "设置.json")));
        UpdateStatus();
        if (kind != CommandKind.Fire || game.State.Paused || game.NoticePaused) sea.Invalidate();
        if (kind != CommandKind.Fire) mini.Invalidate();
    }
    private void ShowMap()
    {
        var map = gdiSea != null ? new MiniMap(game, art, gdiSea) { Dock = DockStyle.Fill } : new MiniMap(game, art, d2dSea!) { Dock = DockStyle.Fill };
        var window = new Form { Icon = GameIcon.Value, Text = "海图", ClientSize = new Size(Px(352), Px(416)), StartPosition = FormStartPosition.CenterParent, BackColor = PanelColor };
        var refresh = new System.Windows.Forms.Timer { Interval = 100 };
        refresh.Tick += (_, _) => map.Invalidate();
        window.Disposed += (_, _) => refresh.Dispose();
        window.Controls.Add(map); window.Show(this); refresh.Start();
    }
    private void ShowEditor()
    {
        bool wasPaused = game.State.Paused; game.State.Paused = true;
        try { using var editor = new DataEditor(game, savePath, wasPaused); editor.ShowDialog(this); }
        finally { game.State.Paused = wasPaused; previous = watch.Elapsed.TotalSeconds; }
        RefreshBoatChoices(); UpdateStatus(); sea.Invalidate(); instruments.Invalidate();
    }
    private void RefreshBoatChoices()
    {
        bool wasReady = ready; ready = false;
        boatBox.Items.Clear(); boatBox.Items.AddRange(game.Boats.Profiles.Cast<object>().ToArray());
        boatBox.SelectedIndex = Math.Max(0, game.Boats.Profiles.FindIndex(p => p.Id == game.State.BoatId)); ready = wasReady;
    }
    private void SyncVoyage()
    {
        missionBox.Enabled = game.State.CustomMissionName.Length == 0;
        missionBox.SelectedItem = missionBox.Items.Cast<MissionChoice>().First(item => item.Index == game.State.MissionIndex);
        modeBox.SelectedIndex = game.State.Realistic ? 1 : 0; RefreshBoatChoices();
        navigationBox.SelectedIndex = (int)game.State.NavigationMode; noticeBox.SelectedIndex = (int)game.State.NoticeMode;
        preventSurface.Checked = game.State.PreventAutomaticSurface; autoFast.Checked = game.State.AutoFastForward;
        hudOverlay.Checked = game.State.ShowHudOverlay;
        distanceRanges.Checked = game.State.ShowDetectionRanges;
        eventBoundaries.Checked = game.State.ShowEventBoundaries;
        timeBox.SelectedIndex = Array.IndexOf(new[] { 1d, 2, 4, 8 }, game.State.TimeScale);
        pressed.Clear(); lastLogCount = -1; RecenterSea(); UpdateBriefing(); RefreshLog(); UpdateStatus();
    }
    private void NewVoyage()
    {
        // Protect an existing voyage from an accidental menu click.
        if (game.State.Seconds > 5 && MessageBox.Show(this, "重新出航会替换当前航行，是否继续？", "重新出航", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        if (missionBox.SelectedItem is not MissionChoice selected) return;
        if (game.State.CustomMissionName.Length > 0)
        {
            game.RestartCurrentMission(); game.State.InBattle = true;
        }
        else game.Start(selected.Index, modeBox.SelectedIndex == 1);
        timeBox.SelectedIndex = 0;
        if (boatBox.SelectedItem is BoatProfile profile && game.State.BoatId != profile.Id) game.SelectBoatProfile(profile.Id);
        pressed.Clear(); lastLogCount = -1; RecenterSea(); UpdateBriefing(); RefreshLog(); UpdateStatus();
    }
    private void LoadGame()
    {
        game.Load(savePath); SyncVoyage();
    }
    private void Guard(Action action)
    {
        try { action(); game.Tell("操作完成。"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException)
        { MessageBox.Show(this, ex.Message, "操作未完成", MessageBoxButtons.OK, MessageBoxIcon.Information); }
    }
    private void ToggleMusic()
    {
        game.State.MusicEnabled = !game.State.MusicEnabled; UpdateMusic();
    }
    private void ShowCareer()
    {
        bool paused = game.State.Paused; game.State.Paused = true; timer.Stop();
        try
        {
            using var window = new CareerWindow(game, id => { if (game.State.MusicEnabled) music.Play(content.AssetPath(content.Resources[id].File), id == 27, game.State.MusicVolume); }); window.ShowDialog(this);
            if (window.ContinueRequested && game.Execute(new(CommandKind.NextMission))) SyncVoyage();
        }
        finally { game.State.Paused = paused; previous = watch.Elapsed.TotalSeconds; UpdateMusic(); timer.Start(); }
    }
    private void UpdateMusic()
    {
        MidiPlayer.UseWindowsSoundFont = game.State.SystemMidi;
        if (!game.State.MusicEnabled) { music.Stop(); return; }
        int resource = game.State.Failed ? 30 : game.State.Completed ? 26 : game.Encounter ? 29 : 28;
        music.Play(content.AssetPath(content.Resources[resource].File), resource is 28 or 29, game.State.MusicVolume);
    }
    private void UpdateBriefing()
    {
        var m = game.Mission;
        string name = game.State.CustomMissionName.Length > 0 ? game.State.CustomMissionName : MissionChoice.Name(content, game.State.MissionIndex);
        briefing.Text = $"{name}\r\n\r\n{m.Briefing.Replace("\n", "\r\n")}\r\n\r\n任务事件状态见右侧提示框。横幅可随时切换暂停确认或三秒消失；返航选择也可点击实体按钮。";
    }
    private void UpdateStatus()
    {
        var s = game.State; var p = game.Player;
        if (hudOverlay.Checked != s.ShowHudOverlay) hudOverlay.Checked = s.ShowHudOverlay;
        if (distanceRanges.Checked != s.ShowDetectionRanges) distanceRanges.Checked = s.ShowDetectionRanges;
        if (eventBoundaries.Checked != s.ShowEventBoundaries) eventBoundaries.Checked = s.ShowEventBoundaries;
        string heading = $"{Simulation.Normalize(p.Heading + 90):000}°";
        string medalLine = game.ExpectedMedal is int medal && medal >= 0 ? $"预计勋章：{content.Chinese[35 + medal]}\r\n" : "";
        string nextStatus = $"{game.PlayerName}   {s.ShipsSunk} 艘击沉 · 得分 {game.CurrentScore}\r\n{medalLine}累计 {s.Career.TotalScore}\r\n航速 {p.Speed:0.0} 节 · 车钟 {s.Throttle}/4\r\n航向 {heading} · {new[] { "水面", "潜望深度", "深潜" }[(int)s.Depth]}\r\n艇体 {p.Health:0.##}/{s.Submarine.MaximumHealth:0.##} · 鱼雷 前{s.Ammunition} / 后{s.RearAmmunition}\r\n{(s.ReloadSeconds > 0 ? $"发射间隔 {s.ReloadSeconds:0.0}s" : "发射管就绪")}   {(s.GodMode ? "无敌已开启" : "")}";
        if (status.Text != nextStatus) status.Text = nextStatus;
        string nextPause = s.Paused ? "继续  P" : "暂停  P";
        if (pause.Text != nextPause) pause.Text = nextPause;
        string nextAttack = s.AttackMode ? "瞄准器：开 / 右键" : "瞄准器 9 / 右键";
        if (attack.Text != nextAttack) attack.Text = nextAttack;
        if (attack.Enabled != s.Realistic) attack.Enabled = s.Realistic;
        string nextGod = s.GodMode ? "无敌：开" : "无敌：关";
        if (god.Text != nextGod) god.Text = nextGod;
        string nextTerrain = s.DestructibleTerrain ? "地形破坏：开" : "地形破坏：关";
        if (terrain.Text != nextTerrain) terrain.Text = nextTerrain;
        string nextProtection = game.State.FireProtection ? "开火保护：开" : "开火保护：关";
        if (fireProtection.Text != nextProtection) fireProtection.Text = nextProtection;
        UpdateEventStatus();
        RefreshLog();
    }
    private void RefreshLog()
    {
        var entries = game.State.Log;
        int signature = entries.Count == 0 ? 0 : HashCode.Combine(entries.Count, entries[^1]);
        if (!logDirty && signature == lastLogCount) return;
        logDirty = false;
        if (entries.Count == 0)
        {
            if (log.TextLength != 0) log.Clear();
            lastLogCount = 0; lastLogRenderedCount = 0; lastLogFirstLine = null;
            return;
        }
        if (lastLogRenderedCount > 0 && entries.Count > lastLogRenderedCount && lastLogFirstLine == entries[0])
        {
            string added = string.Join("\r\n", entries.Skip(lastLogRenderedCount));
            log.AppendText(log.TextLength == 0 ? added : "\r\n" + added);
        }
        else if (signature != lastLogCount)
        {
            log.Text = string.Join("\r\n", entries);
            log.SelectionStart = log.TextLength; log.ScrollToCaret();
        }
        lastLogCount = signature;
        lastLogRenderedCount = entries.Count;
        lastLogFirstLine = entries[0];
    }
    private void UpdateEventStatus()
    {
        var s = game.State; var lines = new List<string> { "事件状态", game.Encounter ? "遇敌 · 自动快进停止" : "未遇敌",
            s.ObjectiveComplete ? "主目标已达成，等待返航确认" : s.CustomObjectiveText.Length > 0 ? s.CustomObjectiveText : s.ObjectiveText >= 0 ? content.Chinese[s.ObjectiveText] : "按关卡条件推进" };
        if (s.NavigationTarget != null) lines.Add(game.PlanningCourse ? "正在规划航路…" : $"自动航行：剩余航程 {game.RemainingCourseDistance:0.0}，剩余航点 {s.NavigationPath.Count}");
        if (s.CustomFleetWaves is { Enabled: true } waves)
        {
            int active = s.Vessels.Count(v => v.Id != 0 && !v.Friendly && v.Active && v.Health > 0);
            lines.Add($"航母编队增援：{waves.Remaining:0.0}s · 敌舰 {active}/{waves.MaxActiveShips} · 已出场 {waves.SpawnedGroups} 支");
            if (active + waves.Carriers + waves.Cruisers + waves.Destroyers > waves.MaxActiveShips) lines.Add("等待击沉敌舰腾出编队刷新空间");
        }
        if (s.ReinforcementClock > 0) lines.Add($"敌舰刷新 / 增援：{s.ReinforcementClock:0.0}s{(s.ReinforcementEnabled ? "" : "（条件未满足，暂停计时）")}");
        if (s.MissionIndex is not (1 or 2)) lines.Add(s.RadioTask == null ? $"随机任务检查：{s.RadioTaskClock:0.0}s" : $"无线电任务剩余：{s.RadioTask.Remaining:0.0}s");
        foreach (var bomb in s.Bombs) lines.Add($"{(bomb.Splashed ? "深弹引爆" : "炸弹落水")}：{bomb.Seconds:0.0}s");
        int shownShips = 0;
        for (int i = 1; i < s.Vessels.Count && shownShips < 6; i++)
        {
            var ship = s.Vessels[i];
            if (!ship.Active || ship.Health <= 0) continue;
            if (ship.Position.Distance(game.Player.Position) >= 176 && !(ship.RadioGenerated && ship.LeaveAfterMove)) continue;
            lines.Add($"{(ship.Friendly ? "友舰" : "敌舰")} #{ship.Id} {game.VesselName(ship.Type)}：{Simulation.VesselActivity(ship)}");
            shownShips++;
        }
        int shownEvents = 0;
        for (int i = 0; i < s.Events.Count && shownEvents < 12; i++)
        {
            var item = s.Events[i];
            if (!item.Exists || !item.Enabled) continue;
            string state = item.Cooldown > 0 ? $"冷却 {item.Cooldown:0.0}s" : item.Definition.Type switch
            {
                2 => "等待接近 / 交互", 5 => "等待区域触发", 13 => $"等待事件 {item.Counter} 次", 16 => "检查深度 / 行为状态", 11 => "水雷有效", 4 => item.Generated ? "雷区已生成" : "等待接近生成雷区", 3 => "空袭区有效", _ => "等待触发"
            };
            lines.Add($"#{item.Id} {state}");
            shownEvents++;
        }
        string text = string.Join("\r\n", lines);
        if (events.Text != text) events.Text = text;
    }
    private static bool IsFireKey(Keys key) => key is Keys.Space or Keys.Enter or Keys.D5 or Keys.NumPad5;
    private bool InputHasFocus() => missionBox.ContainsFocus || modeBox.ContainsFocus || boatBox.ContainsFocus || navigationBox.ContainsFocus || noticeBox.ContainsFocus || timeBox.ContainsFocus || zoomBox.ContainsFocus || information.ContainsFocus || events.ContainsFocus;
    private void ToggleFullscreen()
    {
        fullscreen = !fullscreen;
        if (fullscreen)
        {
            savedBorderStyle = FormBorderStyle;
            savedWindowState = WindowState;
            savedBounds = Bounds;
            toolbar.Visible = false;
            dashboard.Visible = false;
            instruments.Visible = false;
            information.Visible = false;
            events.Visible = false;
            if (gdiSea != null) gdiSea.ShowCockpitOverlay = true;
            if (d2dSea != null) d2dSea.ShowCockpitOverlay = true;
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            Bounds = Screen.FromControl(this).Bounds;
        }
        else
        {
            if (gdiSea != null) gdiSea.ShowCockpitOverlay = false;
            if (d2dSea != null) d2dSea.ShowCockpitOverlay = false;
            FormBorderStyle = savedBorderStyle;
            Bounds = savedBounds;
            WindowState = savedWindowState;
            toolbar.Visible = true;
            dashboard.Visible = true;
            instruments.Visible = true;
            information.Visible = true;
            events.Visible = true;
        }
        ApplyScale();
        sea.Focus();
    }

    private void HandleKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyData == Keys.F4)
        {
            if (pressed.Add(Keys.F4)) ToggleOriginalView();
            e.SuppressKeyPress = true; return;
        }
        if (e.KeyCode == Keys.F11)
        {
            if (pressed.Add(e.KeyCode)) { if (originalView != null) ToggleOriginalView(); ToggleFullscreen(); }
            e.SuppressKeyPress = true; return;
        }
        if (e.KeyCode is Keys.F1 or Keys.F2 or Keys.F3)
        {
            if (pressed.Add(e.KeyCode))
                Send(e.KeyCode == Keys.F1 ? CommandKind.HudOverlay : e.KeyCode == Keys.F2 ? CommandKind.DetectionOverlay : CommandKind.EventOverlay);
            e.SuppressKeyPress = true; return;
        }
        // Ignore OS auto-repeat, including across a notice or pause.
        if (IsFireKey(e.KeyCode) && fireKeysDown.Contains(e.KeyCode)) { e.SuppressKeyPress = true; return; }
        if (game.State.Notices.Count > 0 && e.KeyCode is Keys.Enter or Keys.Space or Keys.D5 or Keys.NumPad5 or Keys.Escape)
        {
            if (IsFireKey(e.KeyCode)) fireKeysDown.Add(e.KeyCode);
            Send(CommandKind.ConfirmNotice, e.KeyCode == Keys.Escape ? 0 : 1); notice.Synchronize(); e.SuppressKeyPress = true; return;
        }
        if (e.KeyCode == Keys.Escape)
        {
            if (originalView != null) ToggleOriginalView();
            else if (fullscreen) ToggleFullscreen();
            sea.Focus(); pressed.Clear(); e.SuppressKeyPress = true; return;
        }
        if (InputHasFocus()) return;
        if (IsFireKey(e.KeyCode)) fireKeysDown.Add(e.KeyCode);
        bool first = pressed.Add(e.KeyCode);
        int digit = e.KeyCode >= Keys.D0 && e.KeyCode <= Keys.D9 ? e.KeyCode - Keys.D0 : e.KeyCode >= Keys.NumPad0 && e.KeyCode <= Keys.NumPad9 ? e.KeyCode - Keys.NumPad0 : -1;
        if (first && digit >= 0 && cheats.Push(digit) is GameCommand cheat) Send(cheat.Kind, cheat.Value);
        if (!first) { e.SuppressKeyPress = true; return; }
        CommandKind? kind = e.KeyCode switch
        {
            Keys.D2 or Keys.NumPad2 or Keys.W or Keys.Up => CommandKind.Throttle,
            Keys.D8 or Keys.NumPad8 or Keys.S or Keys.Down => CommandKind.Throttle,
            Keys.D1 or Keys.NumPad1 or Keys.Q => CommandKind.Rise,
            Keys.D7 or Keys.NumPad7 or Keys.E => CommandKind.Dive,
            Keys.D5 or Keys.NumPad5 or Keys.Space or Keys.Enter => CommandKind.Fire,
            Keys.D9 or Keys.NumPad9 => CommandKind.AttackMode,
            Keys.P => CommandKind.Pause, _ => null
        };
        if (kind != null) Send(kind.Value, e.KeyCode is Keys.D8 or Keys.NumPad8 or Keys.S or Keys.Down ? -1 : 1);
        if (e.KeyCode == Keys.Home && originalView == null) RecenterSea();
        if (e.KeyCode == Keys.F5) Guard(() => game.Save(savePath));
        if (e.KeyCode == Keys.F9) Guard(LoadGame);
        e.SuppressKeyPress = true;
    }
    protected override bool ProcessCmdKey(ref System.Windows.Forms.Message msg, Keys keyData)
    {
        // Arrow keys otherwise become WinForms focus-navigation keys.
        if (!editorPreview && keyData == (Keys.Control | Keys.R))
        { if ((msg.LParam.ToInt64() & (1L << 30)) == 0) recording.Checked = !recording.Checked; return true; }
        if (!InputHasFocus() && keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
        { HandleKeyDown(this, new KeyEventArgs(keyData)); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }
    public void RenderSmoke(string directory)
    {
        timer.Stop(); game.Execute(new(CommandKind.Pause));
        UpdateStatus();
        Directory.CreateDirectory(directory);
        var cases = new[] { ("wide", 1440, 900, 1f), ("compact", 960, 640, 1f), ("large-ui", 1920, 1080, 1.5f) };
        var records = new List<object>();
        foreach (var item in cases)
        {
            ClientSize = new((int)(item.Item2 * DeviceDpi / 96f), (int)(item.Item3 * DeviceDpi / 96f));
            SetInterfaceScale(item.Item4); PerformLayout();
            Refresh(); Application.DoEvents();
            ValidateLayout();
            using var bitmap = new Bitmap(Width, Height); DrawToBitmap(bitmap, new Rectangle(0, 0, Width, Height));
            bitmap.Save(Path.Combine(directory, item.Item1 + ".png"));
            records.Add(new { Name = item.Item1, ClientWidth = ClientSize.Width, ClientHeight = ClientSize.Height, DeviceDpi, InterfaceScale = interfaceScale, Compact = compact, Scene = sea.Bounds, Dashboard = dashboard.Bounds });
        }
        var priorCenter = SeaCamera.Center;
        double priorZoom = SeaCamera.Zoom;
        ToggleOriginalView();
        using (var original = new Bitmap(originalView!.Width, originalView.Height))
        {
            originalView.DrawToBitmap(original, new Rectangle(Point.Empty, original.Size));
            original.Save(Path.Combine(directory, "battle-original.png"));
        }
        ToggleOriginalView();
        if (SeaCamera.Center != priorCenter || SeaCamera.Zoom != priorZoom)
            throw new InvalidOperationException("原版视图改变了普通镜头");
        // All 907 source rectangles are validated by OriginalArt's constructor.
        using var atlas = new Bitmap(1100, 1500); using (var g = Graphics.FromImage(atlas))
        {
            g.Clear(Color.FromArgb(38, 54, 61)); OriginalArt.Configure(g);
            for (int type = 0; type < 9; type++)
                for (int heading = 0; heading < 16; heading++)
                {
                    var vessel = new Vessel { Type = type, Heading = heading * 22.5, Health = 10 };
                    art.DrawVessel(g, vessel, new(45 + heading % 8 * 135, 50 + type * 160 + heading / 8 * 65), 3);
                }
        }
        atlas.Save(Path.Combine(directory, "original-vessels.png"));
        art.Map.Save(Path.Combine(directory, "original-map.png"));
        ClientSize = new((int)(1440 * DeviceDpi / 96f), (int)(900 * DeviceDpi / 96f));
        SetInterfaceScale(1); game.State.Paused = false; modeBox.SelectedIndex = 1;
        game.Execute(new(CommandKind.Reload)); game.Execute(new(CommandKind.AttackMode));
        game.State.Paused = true;
        game.PresentNotice("任务事件横幅：是否返回基地？", NoticeAction.ReturnToBase);
        UpdateStatus(); notice.Synchronize(); Refresh(); Application.DoEvents(); ValidateLayout();
        if (!notice.Visible || !notice.IsHandleCreated || !game.State.AttackMode)
            throw new InvalidOperationException($"Notice/aim not visible: {notice.Visible}/{notice.IsHandleCreated}/{game.State.AttackMode}");
        records.Add(new { Name = "notice", Bounds = notice.Bounds, notice.Visible, ZOrder = Controls.GetChildIndex(notice), Count = game.State.Notices.Count });
        using (var banner = new Bitmap(notice.Width, notice.Height))
        { notice.DrawToBitmap(banner, new Rectangle(0, 0, banner.Width, banner.Height)); banner.Save(Path.Combine(directory, "notice-banner.png")); }
        using (var bitmap = new Bitmap(Width, Height))
        {
            DrawToBitmap(bitmap, new Rectangle(0, 0, Width, Height));
            // WM_PRINT used by DrawToBitmap can paint an overlapping sibling
            // over a foreground control. Composite the separately verified
            // banner at its actual bounds for this offscreen capture.
            using var banner = new Bitmap(notice.Width, notice.Height);
            notice.DrawToBitmap(banner, new Rectangle(0, 0, banner.Width, banner.Height));
            using (var graphics = Graphics.FromImage(bitmap)) graphics.DrawImageUnscaled(banner, notice.Left + (Width - ClientSize.Width) / 2, notice.Top + Height - ClientSize.Height - (Width - ClientSize.Width) / 2);
            bitmap.Save(Path.Combine(directory, "manual-notice.png"));
        }
        using (var editor = new DataEditor(game, savePath))
        {
            editor.StartPosition = FormStartPosition.Manual; editor.Location = new(-20000, -20000);
            editor.Show(this); Application.DoEvents();
            using var bitmap = new Bitmap(editor.Width, editor.Height);
            editor.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height)); bitmap.Save(Path.Combine(directory, "data-editor.png")); editor.Close();
        }
        File.WriteAllText(Path.Combine(directory, "layout-checks.json"), System.Text.Json.JsonSerializer.Serialize(records, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    }
    private void ValidateLayout()
    {
        foreach (var control in new Control[] { toolbar, sea, instruments, dashboard, information, events })
            if (control.Width <= 0 || control.Height <= 0 || control.Left < 0 || control.Top < 0 || control.Right > ClientSize.Width || control.Bottom > ClientSize.Height)
                throw new InvalidOperationException("Layout outside client bounds: " + control.GetType().Name);
        if (sea.Bounds.IntersectsWith(dashboard.Bounds) || sea.Bounds.IntersectsWith(information.Bounds) || dashboard.Bounds.IntersectsWith(information.Bounds))
            throw new InvalidOperationException("Overlapping primary panels.");
        foreach (Control button in commands.Controls)
            if (button.Right > commands.ClientSize.Width || button.Top < 0 || button.Bottom > commands.Height || button.Text.Length == 0)
                throw new InvalidOperationException("Command button outside flow bounds: " + button.Text);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { FinishRecording(); timer.Stop(); timer.Dispose(); tips.Dispose(); music.Dispose(); art.Dispose(); }
        base.Dispose(disposing); if (disposing) uiFont?.Dispose();
    }
}

internal static class NativeIcon
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    internal static extern bool DestroyIcon(IntPtr handle);
}









