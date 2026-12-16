using System.Runtime.InteropServices;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed class MainMenu : Form
{
    private readonly LegacyContent content;
    private readonly string root;
    private readonly string savePath;
    private readonly Simulation game;
    private readonly OriginalArt art;
    private readonly MenuAnimation animation;
    private readonly MidiPlayer music = new();
    private readonly string preferencesPath;
    private int currentMenu;
    private bool OperationsRoom => currentMenu is 9 or 15;
    private int MenuTrack => OperationsRoom ? 27 : 23;
    private Action<bool> changeLayer = _ => { };
    private Action<int> changeMenu = _ => { };
    public MainMenu(LegacyContent content, string root)
    {
        Icon = GameIcon.Value;
        this.content = content; this.root = root; savePath = Path.Combine(root, "pc-port", "user-data", "航行存档.json");
        game = new(content); art = new(content); animation = new(art, content.Sprites[890].Width) { Dock = DockStyle.Fill };
        game.InitializeBoatLibrary(Path.Combine(root, "pc-port", "user-data", "船型库.json"));
        preferencesPath = Path.Combine(root, "pc-port", "user-data", "设置.json"); game.LoadPreferences(preferencesPath);
        Text = $"鱼雷战纪 · PC {Program.Version}"; BackColor = Color.Black; ForeColor = Color.FromArgb(237, 221, 172);
        Font = new Font("Microsoft YaHei UI", 11); AutoScaleMode = AutoScaleMode.None;
        MinimumSize = SizeFromClientSize(new Size(176, 208));
        ClientSize = InitialMenuSize(Screen.FromPoint(Cursor.Position).WorkingArea);
        StartPosition = FormStartPosition.CenterScreen;
        Load += (_, _) =>
        {
            // The window now has the DPI of its actual startup monitor.
            var area = Screen.FromControl(this).WorkingArea;
            ClientSize = InitialMenuSize(area);
            if (StartPosition == FormStartPosition.CenterScreen)
                Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
        };
        LocationChanged += (_, _) => UpdateMaximizedBounds();
        Shown += (_, _) => UpdateMaximizedBounds();
        DpiChanged += (_, _) => BeginInvoke(() =>
        {
            MinimumSize = SizeFromClientSize(new Size(176, 208));
            if (WindowState == FormWindowState.Normal)
                ClientSize = MenuSize(ClientSize.Width / 11d);
            UpdateMaximizedBounds();
        });
        Controls.Add(animation);
        var actions = new Dictionary<string, Action>();
        void Action(string label, Action action)
        {
            actions.Add(label, () =>
            {
                try { action(); }
                catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException or ArgumentException)
                { MessageBox.Show(this, ex.Message, "操作未完成"); }
            });
        }
        void ContinueSaved()
        {
            if (File.Exists(savePath)) game.Load(savePath);
            if (game.State.Failed) { RestartFailedVoyage(); OpenBattle(); return; }
            if (game.State.Completed)
            {
                if (!ShowAward()) return;
                game.Execute(new(CommandKind.NextMission)); game.Save(savePath);
                changeLayer(true); return;
            }
            if (game.State.InBattle || game.State.Seconds > 0) OpenBattle();
            else changeLayer(true);
        }
        Action("新游戏", () => changeMenu(5));
        Action("自动射击", () => StartCareer(false));
        Action("手动射击", () => StartCareer(true));
        void StartCareer(bool manual)
        {
            if (File.Exists(savePath) && MessageBox.Show(this, "开始新的生涯并替换当前航行？", "新游戏", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            game.State.Career = new(); game.Start(manual ? 1 : 2, manual); game.SelectBoatProfile("original-0");
            game.Save(savePath); game.SavePreferences(preferencesPath);
            using (var background = new CareerWindow(game, PlayMenuMusic, page: 2, issue: 0))
                if (background.ShowDialog(this) != DialogResult.OK) { changeLayer(false); return; }
            changeLayer(true);
            OpenBattle();
        }
        Action("军旅生涯", () =>
        {
            if (!ShowAward()) return;
            if (game.State.Career.Finished) { ReplayMission(); return; }
            if (game.State.MissionIndex == 0) game.Start(game.State.Career.Stage == 0 ? game.State.Realistic ? 1 : 2 : Math.Min(15, game.State.Career.Stage + 2), game.State.Realistic);
            OpenBattle();
        });
        Action("自由猎杀", () => { if (!ShowAward()) return; game.Start(0, game.State.Realistic); OpenBattle(); });
        Action("打开自定义关卡…", OpenCustomMission);
        Action("继续游戏", ContinueSaved);        Action("读取存档…", () =>
        {
            using var dialog = new OpenFileDialog { Filter = "航行存档|*.json", InitialDirectory = Path.GetDirectoryName(savePath) };
            if (dialog.ShowDialog(this) == DialogResult.OK) { game.Load(dialog.FileName); OpenBattle(); }
        });
        Action("保存游戏", () =>
        {
            using var dialog = new SaveFileDialog { Filter = "航行存档 (*.json)|*.json", DefaultExt = "json",
                InitialDirectory = Path.GetDirectoryName(savePath), FileName = "航行存档副本.json", AddExtension = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) game.Save(dialog.FileName);
        });
        Action("设置", ShowSettings);
        Action("出航作战", () => changeMenu(15));
        Action("生涯纪录", () => { using var window = new CareerWindow(game, PlayMenuMusic, page: 1); window.ShowDialog(this); });
        Action("战地快报", () => { using var window = new CareerWindow(game, PlayMenuMusic, page: 2); window.ShowDialog(this); UpdateMusic(); });
        Action("潜艇信息", ShowSubmarineInfo);
        Action("PC扩展", () => changeMenu(90));
        Action("游戏回放", () =>
        {
            music.Stop();
            try
            {
                using var library = new ReplayLibrary(Path.Combine(root, "pc-port", "user-data", "录像"), game.ReplayNoticeSeconds);
                library.ShowDialog(this);
            }
            finally { UpdateMusic(); }
        });
        Action("关卡编辑器", () => { using var editor = new MissionEditor(content, root, game.State.RenderEngine); editor.ShowDialog(this); });
        Action("地图编辑器", () => { using var editor = new TerrainEditor(content, root); editor.ShowDialog(this); });
        Action("数据编辑器", () => { using var editor = new DataEditor(game, savePath); editor.ShowDialog(this); });
        Action("军旅档案 / 新闻", () =>
        {
            using (var window = new CareerWindow(game, id => { if (game.State.MusicEnabled) music.Play(content.AssetPath(content.Resources[id].File), id == 27, game.State.MusicVolume); }))
            { window.ShowDialog(this); if (window.ContinueRequested && game.Execute(new(CommandKind.NextMission))) OpenBattle(); }
            UpdateMusic();
        });
        Action("导入原版存档…", () =>
        {
            using var dialog = new OpenFileDialog { Filter = "原版 game 记录1（14字节）|*.bin;*.dat;*.rms|所有文件|*.*" };
            if (dialog.ShowDialog(this) == DialogResult.OK) { game.ImportLegacyCareer(dialog.FileName); game.Save(savePath); OpenBattle(); }
        });
        Action("导出原版存档…", () =>
        {
            using var dialog = new SaveFileDialog { Filter = "原版 game 记录1|*.bin", FileName = "game-record-1.bin" };
            if (dialog.ShowDialog(this) == DialogResult.OK) game.ExportLegacyCareer(dialog.FileName);
        });
        Action("帮助", () => MessageBox.Show(this, content.Chinese[33] + "\n\nPC：手动瞄准时右键切换瞄准器，鼠标跟随、左键发射。目标操控点击自动航行。F1 海图，F5 保存，F9 读取。", content.Chinese[14]));
        Action("关于", () => CareerWindow.ShowCredits(this, content));
        Action("返回", () => changeMenu(currentMenu == 15 ? 9 : 0));
        Action("退出", Close);
        changeMenu = menu =>
        {
            currentMenu = menu;
            animation.SetOperationsRoom(OperationsRoom);
            if (Visible && IsHandleCreated) UpdateMusic();
            string[] order = menu switch
            {
                5 => ["自动射击", "手动射击", "返回"],
                9 => ["出航作战", "生涯纪录", "战地快报", "潜艇信息", "返回"],
                15 => ["军旅生涯", "自由猎杀", "打开自定义关卡…", "返回"],
                90 => ["保存游戏", "读取存档…", "数据编辑器", "关卡编辑器", "地图编辑器", "游戏回放", "导入原版存档…", "导出原版存档…", "返回"],
                _ => ["继续游戏", "新游戏", "设置", "PC扩展", "帮助", "关于", "退出"]
            };
            string title = menu switch { 5 => "选择射击模式", 9 => "作战室", 15 => "出航作战", 90 => "PC扩展", _ => "鱼雷战纪" };
            animation.SetMenu(title, order, actions, menu == 0 ? "退出" : "返回", content);
        };
        changeLayer = inner => changeMenu(inner ? 9 : 0);
        changeLayer(false);
        Shown += (_, _) => { animation.Focus(); UpdateMusic(); };
        VisibleChanged += (_, _) => { if (Visible && IsHandleCreated) UpdateMusic(); else music.Stop(); };
    }
    private Size InitialMenuSize(Rectangle area)
    {
        var frame = SizeFromClientSize(Size.Empty);
        int limit = Math.Min((area.Width - frame.Width) / 11, (area.Height - frame.Height) / 13);
        // One native 176×208 frame is 16 units of 11×13.
        return MenuSize(Math.Min(16 * 2 * DeviceDpi / 96d, limit));
    }

    // The frame and caption are outside the original 176:208 canvas.
    private static Size MenuSize(double units)
    {
        int n = Math.Max(16, (int)Math.Round(units));
        return new Size(11 * n, 13 * n);
    }

    private void UpdateMaximizedBounds()
    {
        if (!IsHandleCreated || WindowState != FormWindowState.Normal) return;
        var screen = Screen.FromControl(this);
        var area = screen.WorkingArea;
        var frame = SizeFromClientSize(Size.Empty);
        var client = MenuSize(Math.Min((area.Width - frame.Width) / 11, (area.Height - frame.Height) / 13));
        var size = SizeFromClientSize(client);
        // Windows interprets the maximized position relative to the current monitor.
        var rect = new Rectangle(area.X - screen.Bounds.X + (area.Width - size.Width) / 2,
            area.Y - screen.Bounds.Y + (area.Height - size.Height) / 2, size.Width, size.Height);
        if (MaximizedBounds != rect) MaximizedBounds = rect;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SizingRect { public int Left, Top, Right, Bottom; }

    private void ConstrainSizing(ref SizingRect rect, int edge)
    {
        var frame = SizeFromClientSize(Size.Empty);
        int w = rect.Right - rect.Left - frame.Width, h = rect.Bottom - rect.Top - frame.Height;
        double units = edge switch
        {
            1 or 2 => w / 11d,
            3 or 6 => h / 13d,
            _ => (11d * w + 13d * h) / (11 * 11 + 13 * 13)
        };
        var outer = SizeFromClientSize(MenuSize(units));
        if (edge is 1 or 4 or 7) rect.Left = rect.Right - outer.Width;
        else rect.Right = rect.Left + outer.Width;
        if (edge is 3 or 4 or 5) rect.Top = rect.Bottom - outer.Height;
        else rect.Bottom = rect.Top + outer.Height;
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_SIZING = 0x0214;
        if (m.Msg == WM_SIZING && m.LParam != IntPtr.Zero)
        {
            var rect = Marshal.PtrToStructure<SizingRect>(m.LParam);
            ConstrainSizing(ref rect, (int)m.WParam);
            Marshal.StructureToPtr(rect, m.LParam, false);
            m.Result = 1;
            return;
        }
        base.WndProc(ref m);
    }

    private void PlayMenuMusic(int id)
    {
        if (game.State.MusicEnabled) music.Play(content.AssetPath(content.Resources[id].File), id is 23 or 27, game.State.MusicVolume);
    }
    private void ReplayMission()
    {
        using var window = new Form { Icon = GameIcon.Value, Text = "军旅生涯 · 关卡重打",
            ClientSize = new(720, 620), AutoScaleMode = AutoScaleMode.Dpi, StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.FromArgb(17, 33, 39), ForeColor = Color.Wheat, Font = Font };
        var list = new ListBox { Dock = DockStyle.Fill, BackColor = window.BackColor, ForeColor = window.ForeColor,
            BorderStyle = BorderStyle.None, IntegralHeight = false };
        var briefing = new Label { Dock = DockStyle.Bottom, Height = 170, Padding = new Padding(16), AutoEllipsis = true };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 64, FlowDirection = FlowDirection.RightToLeft };
        var launch = new OriginalButton(art) { Text = "出航", Size = new(150, 48), DialogResult = DialogResult.OK };
        var back = new OriginalButton(art) { Text = "返回", Size = new(150, 48), DialogResult = DialogResult.Cancel };
        buttons.Controls.AddRange([launch, back]);
        list.Items.AddRange(MissionChoice.Ordered(content, includeFree: false));
        list.SelectedIndexChanged += (_, _) =>
        {
            if (list.SelectedItem is MissionChoice choice) briefing.Text = content.Missions[choice.Index].Briefing;
        };
        list.SelectedIndex = Math.Max(0, list.Items.Cast<MissionChoice>().ToList().FindIndex(choice => choice.Index == game.State.MissionIndex));
        window.Controls.Add(list); window.Controls.Add(briefing); window.Controls.Add(buttons);
        window.AcceptButton = launch; window.CancelButton = back;
        if (window.ShowDialog(this) != DialogResult.OK || list.SelectedItem is not MissionChoice selected) return;
        game.Start(selected.Index, selected.Index is 1 or 2 ? selected.Index == 1 : game.State.Realistic);
        OpenBattle();
    }
    private bool ShowAward()
    {
        try
        {
            if (game.State.PendingNews == 0) return TransitionDialogs.Award(this, game, art, PlayMenuMusic);
            using var result = new CareerWindow(game, PlayMenuMusic);
            result.ShowDialog(this);
            game.Save(savePath);
            if (result.ReturnToTitle) { changeLayer(false); return false; }
            if (result.ContinueRequested && game.Execute(new(CommandKind.NextMission))) { OpenBattle(); return false; }
            changeLayer(true);
            return false;
        }
        finally { UpdateMusic(); }
    }
    private void UpdateMusic()
    { MidiPlayer.UseWindowsSoundFont = game.State.SystemMidi; if (game.State.MusicEnabled) music.Play(content.AssetPath(content.Resources[MenuTrack].File), true, game.State.MusicVolume); else music.Stop(); }
    private void OpenCustomMission()
    {
        string directory = Path.Combine(root, "pc-port", "user-data", "关卡"); Directory.CreateDirectory(directory);
        using var dialog = new OpenFileDialog { Filter = "自定义关卡|*.mission.json", InitialDirectory = directory };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var candidate = new Simulation(content); candidate.Load(dialog.FileName);
        if (candidate.State.CustomMissionName.Length == 0) throw new ArgumentException("请选择关卡编辑器保存的自定义关卡。");
        if (!ShowAward()) return;
        game.StartCustomMission(dialog.FileName);
        OpenBattle();
    }
    private void RestartFailedVoyage()
    {
        game.RestartCurrentMission();
    }
    private void OpenBattle()
    {
        if (game.State.Failed) RestartFailedVoyage();
        // A completed snapshot is a departure point for the next mission,
        // never another battle instance of the already completed mission.
        if (game.State.Completed)
        {
            if (!ShowAward()) return;
            if (!game.Execute(new(CommandKind.NextMission)))
            {
                using var archive = new CareerWindow(game, PlayMenuMusic);
                archive.ShowDialog(this); UpdateMusic(); return;
            }
            game.Save(savePath);
        }
        if (!game.State.InBattle && !TransitionDialogs.Briefing(this, game, art)) { game.Save(savePath); return; }
        game.State.InBattle = true; game.Save(savePath);
        bool returnToTitle = false;
        Hide();
        try
        {
            while (true)
            {
                bool showOutcome;
                using (var battle = new MainForm(content, root, game))
                {
                    battle.ShowDialog(); showOutcome = battle.OutcomeRequested;
                }
                if (showOutcome) game.State.Notices.Clear();
                game.Save(savePath); game.SavePreferences(preferencesPath);
                if (!showOutcome) break;
                Show(); Activate();
                using var result = new CareerWindow(game, id => { if (game.State.MusicEnabled) music.Play(content.AssetPath(content.Resources[id].File), id == 27, game.State.MusicVolume); });
                result.ShowDialog(this); game.Save(savePath);
                returnToTitle = result.ReturnToTitle;
                if (!result.ContinueRequested || !game.Execute(new(CommandKind.NextMission))) break;
                if (!TransitionDialogs.Briefing(this, game, art)) { game.Save(savePath); break; }
                game.State.InBattle = true; game.Save(savePath); Hide();
            }
        }
        finally { changeLayer(!returnToTitle); Show(); Activate(); }
    }
    private void ShowSubmarineInfo()
    {
        using var window = new Form { Icon = GameIcon.Value, Text = "潜艇信息", ClientSize = new(620, 470), AutoScaleMode = AutoScaleMode.Dpi,
            StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(17, 35, 41) };
        var page = new Panel { Dock = DockStyle.Fill };
        page.Paint += (_, e) =>
        {
            OriginalArt.Configure(e.Graphics); int scale = Math.Max(1, window.DeviceDpi / 96);
            int id = 856 + game.Player.Type; var sprite = content.Sprites[id];
            art.Draw(e.Graphics, id, page.Width / 2 + (sprite.AnchorX - sprite.Width / 2) * scale, 20 * scale + sprite.AnchorY * scale, scale);
            var p = game.State.Submarine;
            TextRenderer.DrawText(e.Graphics, $"{game.PlayerName}\n最大航速 {p.MaximumSpeed:0.##}\n转向速度 {p.TurnRate:0.##}\n耐久 {p.MaximumHealth:0.##}\n鱼雷管 前 {game.FrontCapacity} / 后 {game.RearCapacity}",
                window.Font, new Rectangle(20, page.Height / 2, page.Width - 40, page.Height / 2), Color.Wheat, TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter);
        };
        var back = new OriginalButton(art) { Text = "返回", Dock = DockStyle.Bottom, Height = 48, DialogResult = DialogResult.OK };
        window.Controls.Add(page); window.Controls.Add(back); window.ShowDialog(this);
    }
    private void ShowSettings()
    {
        using var settings = CreateSettings();
        settings.ShowDialog(this);
    }
    private Form CreateSettings()
    {
        int Px(int value) => (int)Math.Round(value * DeviceDpi / 96d);
        var settings = new Form { Icon = GameIcon.Value, Text = "设置", StartPosition = FormStartPosition.CenterParent, AutoScaleMode = AutoScaleMode.None };
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, GrowStyle = TableLayoutPanelGrowStyle.AddRows,
            AutoScroll = true, Padding = new Padding(Px(12))
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.SuspendLayout();
        settings.Controls.Add(panel);
        var manual = new CheckBox { Text = "手动瞄准（关闭为自动瞄准）", Checked = game.State.Realistic, AutoSize = true };
        var target = new CheckBox { Text = "目标操控（关闭为原版操控）", Checked = game.State.NavigationMode == NavigationMode.Target, AutoSize = true };
        var timed = new CheckBox { Text = "任务横幅 3 秒消失（关闭为暂停确认）", Checked = game.State.NoticeMode == NoticeMode.Timed, AutoSize = true };
        var prevent = new CheckBox { Text = "禁止自动上浮", Checked = game.State.PreventAutomaticSurface, AutoSize = true };
        var fast = new CheckBox { Text = "启用原版自动快进", Checked = game.State.AutoFastForward, AutoSize = true };
        var record = new CheckBox { Text = "启用录制（战斗中 Ctrl+R）", Checked = game.RecordingEnabled, AutoSize = true };
        settings.KeyPreview = true;
        settings.KeyDown += (_,e) =>
        {
            if (e.KeyData == (Keys.Control | Keys.R)) { record.Checked = !record.Checked; e.SuppressKeyPress = true; }
        };
        var duration = new NumericUpDown { DecimalPlaces = 1, Increment = .1m, Maximum = 30, Value = (decimal)game.ReplayNoticeSeconds };
        var sound = new CheckBox { Text = "音乐", Checked = game.State.MusicEnabled, AutoSize = true };
        var volume = new NumericUpDown { Minimum = 0, Maximum = 100, Value = game.State.MusicVolume, Width = 150 };
        var soundfont = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        soundfont.Items.AddRange(["内置 TimGM6mb（MeltySynth，低延迟）", "Windows GM（本机 gm.dls 转 SF2，低延迟）"]);
        soundfont.SelectedIndex = game.State.SystemMidi ? 1 : 0;
        var language = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        language.Items.AddRange(content.Languages.Keys.Cast<object>().ToArray()); language.SelectedItem = content.Language;
        var engine = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        engine.Items.AddRange(["GDI+（原版兼容渲染）", "Direct2D（GPU 硬件加速渲染，独立海图引擎）"]);
        engine.SelectedIndex = game.State.RenderEngine == RenderEngine.Direct2D ? 1 : 0;
        panel.Controls.AddRange([manual, target, timed, prevent, fast, record, new Label { Text = "回放提示秒数（0 跳过）", AutoSize = true }, duration, sound, new Label { Text = "音乐音色 / 播放方式", AutoSize = true }, soundfont,
            new Label { Text = "两种音色均由 MeltySynth 播放，不调用系统 MIDI 设备。", AutoSize = true }, new Label { Text = "音乐音量", AutoSize = true }, volume,
            new Label { Text = "原版文本语言", AutoSize = true }, language,
            new Label { Text = "海图渲染引擎（重开战斗生效）", AutoSize = true }, engine]);
        int contentWidth = 0, contentHeight = panel.Padding.Vertical;
        foreach (Control item in panel.Controls)
        {
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            item.Margin = new Padding(Px(3));
            item.Anchor = AnchorStyles.Left;
            int width;
            if (item is ComboBox combo)
            {
                combo.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                width = combo.Items.Cast<object>().Max(option =>
                    TextRenderer.MeasureText(combo.GetItemText(option), combo.Font).Width) + Px(26);
                combo.DropDownWidth = width;
            }
            else
            {
                if (!item.AutoSize) item.Width = Px(item.Width);
                width = item.AutoSize ? item.GetPreferredSize(Size.Empty).Width : item.Width;
            }
            contentWidth = Math.Max(contentWidth, width + item.Margin.Horizontal);
            contentHeight += item.GetPreferredSize(Size.Empty).Height + item.Margin.Vertical;
        }
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowCount = panel.Controls.Count + 1;
        var apply = new Button { Text = "确认并保存设置", Dock = DockStyle.Bottom, Height = Px(42) };
        apply.Click += (_, _) =>
        {
            game.Execute(new(CommandKind.SetAimMode, manual.Checked ? 1 : 0)); game.Execute(new(CommandKind.NavigationMode, target.Checked ? 1 : 0));
            game.Execute(new(CommandKind.NoticeMode, timed.Checked ? 1 : 0)); game.State.PreventAutomaticSurface = prevent.Checked; game.State.AutoFastForward = fast.Checked;
            game.RecordingEnabled = record.Checked; game.ReplayNoticeSeconds = (double)duration.Value;
            game.State.MusicEnabled = sound.Checked; game.State.MusicVolume = (int)volume.Value;
            game.State.SystemMidi = soundfont.SelectedIndex == 1;
            game.State.RenderEngine = engine.SelectedIndex == 1 ? RenderEngine.Direct2D : RenderEngine.GdiPlus;
            content.SelectLanguage((string)language.SelectedItem!); game.SavePreferences(preferencesPath); UpdateMusic(); settings.Close();
        };
        settings.Controls.Add(apply);
        var area = Screen.FromControl(this).WorkingArea;
        int height = contentHeight + apply.Height;
        int scrollbar = height > area.Height * 9 / 10 ? SystemInformation.VerticalScrollBarWidth : 0;
        settings.ClientSize = new(Math.Min(area.Width * 9 / 10, contentWidth + panel.Padding.Horizontal + scrollbar),
            Math.Min(area.Height * 9 / 10, height));
        panel.ResumeLayout(true);
        return settings;
    }
    public void RenderSmoke(string directory)
    {
        Directory.CreateDirectory(directory);
        using var first = animation.NativeFrame(); first.Save(Path.Combine(directory, "menu-frame-1.png"));
        animation.Advance(250); using var second = animation.NativeFrame(); second.Save(Path.Combine(directory, "menu-frame-2.png"));
        using var screen = new Bitmap(Width, Height); DrawToBitmap(screen, new Rectangle(0, 0, Width, Height)); screen.Save(Path.Combine(directory, "main-menu.png"));
        var sample = new Simulation(content);
        sample.State.PendingPromotion = 2;
        foreach (int medal in new[] { 1, -1 })
        {
            sample.State.PendingMedal = medal;
            using var award = TransitionDialogs.AwardWindow(sample, art);
            using var snapshot = new Bitmap(award.Width, award.Height);
            award.StartPosition = FormStartPosition.Manual;
            award.Location = new(-20000, -20000);
            award.ShowInTaskbar = false;
            award.Opacity = 0;
            award.Show();
            award.DrawToBitmap(snapshot, new Rectangle(Point.Empty, snapshot.Size));
            snapshot.Save(Path.Combine(directory, medal < 0 ? "promotion-only.png" : "promotion.png"));
        }
        sample.State.PendingPromotion = 0;
        sample.State.PendingMedal = -1;
        sample.State.Completed = true;
        sample.State.Career.Stage = 8;
        sample.State.PendingNews = 2;
        int track = 0;
        using (var wizard = new CareerWindow(sample, id => track = id))
        {
            wizard.StartPosition = FormStartPosition.Manual;
            wizard.Location = new(-20000, -20000);
            wizard.ShowInTaskbar = false;
            wizard.Opacity = 0;
            wizard.Show();
            wizard.AcceptButton!.PerformClick();
            if (track != 24 || wizard.Text != "战地快报") throw new InvalidOperationException("结算快报未切换");
            using var snapshot = new Bitmap(wizard.Width, wizard.Height);
            wizard.DrawToBitmap(snapshot, new Rectangle(Point.Empty, snapshot.Size));
            snapshot.Save(Path.Combine(directory, "career-news.png"));
            wizard.AcceptButton.PerformClick();
            if (sample.State.PendingNews != 0) throw new InvalidOperationException("快报未确认");
        }
        using (var settings = CreateSettings())
        {
            settings.StartPosition = FormStartPosition.Manual;
            settings.Location = new(-20000, -20000);
            settings.ShowInTaskbar = false;
            settings.Opacity = 0;
            settings.Show();
            using var snapshot = new Bitmap(settings.Width, settings.Height);
            settings.DrawToBitmap(snapshot, new Rectangle(Point.Empty, snapshot.Size));
            snapshot.Save(Path.Combine(directory, "settings.png"));
            var combos = settings.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<ComboBox>().ToArray();
            int initialWidth = combos.First().Width;
            settings.Width += 120;
            if (combos.Length != 3 || combos.Any(combo => combo.Width != initialWidth + 120))
                throw new InvalidOperationException("设置下拉框未随窗口伸缩");
            settings.Width -= 120;
            if (combos.Any(combo => combo.Width != initialWidth))
                throw new InvalidOperationException("设置下拉框缩窄后宽度错误");
        }
        using var source = new Bitmap(content.AssetPath(content.Sprites[869].File));
        using var expected = new Bitmap(source.Width, source.Height);
        using (var g = Graphics.FromImage(expected)) { g.Clear(Color.Black); g.DrawImageUnscaled(source, 0, 0); }
        foreach (int layer in new[] { 9, 15 })
        {
            changeMenu(layer);
            DrawToBitmap(screen, new Rectangle(0, 0, Width, Height));
            screen.Save(Path.Combine(directory, $"menu-{layer}.png"));
            using var frame = animation.NativeFrame();
            if (MenuTrack != 27 || frame.Size != expected.Size) throw new InvalidOperationException("作战室资源错误");
            for (int y = 0; y < frame.Height; y++)
                for (int x = 0; x < frame.Width; x++)
                    if (frame.GetPixel(x, y).ToArgb() != expected.GetPixel(x, y).ToArgb())
                        throw new InvalidOperationException("作战室背景不一致");
            frame.Save(Path.Combine(directory, layer == 9 ? "operations-room.png" : "sortie.png"));
        }
        changeMenu(0);
        if (MenuTrack != 23) throw new InvalidOperationException("主菜单音乐未恢复");
        changeMenu(5);
        DrawToBitmap(screen, new Rectangle(0, 0, Width, Height));
        screen.Save(Path.Combine(directory, "new-game-menu.png"));
        changeMenu(90);
        DrawToBitmap(screen, new Rectangle(0, 0, Width, Height));
        screen.Save(Path.Combine(directory, "pc-extensions-menu.png"));
        for (int edge = 1; edge <= 8; edge++)
        {
            var proposed = new SizingRect { Left = 20, Top = 40, Right = 632, Bottom = 861 };
            ConstrainSizing(ref proposed, edge);
            var frame = SizeFromClientSize(Size.Empty);
            if ((proposed.Right - proposed.Left - frame.Width) * 13 != (proposed.Bottom - proposed.Top - frame.Height) * 11)
                throw new InvalidOperationException("菜单窗口比例错误");
        }
        ClientSize = MenuSize(47);
        animation.SmokeScroll();
        using var resized = new Bitmap(Width, Height);
        DrawToBitmap(resized, new Rectangle(Point.Empty, resized.Size));
        resized.Save(Path.Combine(directory, "pc-extensions-end.png"));
        animation.SmokeNavigation();
        Opacity = 0;
        WindowState = FormWindowState.Maximized;
        Application.DoEvents();
        if (ClientSize.Width * 13 != ClientSize.Height * 11 || animation.Size != ClientSize)
            throw new InvalidOperationException($"菜单最大化比例错误 {ClientSize} / {MaximizedBounds}");
        WindowState = FormWindowState.Normal;
    }
    protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) { music.Dispose(); art.Dispose(); Font.Dispose(); } }
}









