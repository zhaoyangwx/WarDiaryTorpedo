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
    private Action<bool> changeLayer = _ => { };
    private Action<int> changeMenu = _ => { };
    public MainMenu(LegacyContent content, string root)
    {
        Icon = GameIcon.Value;
        this.content = content; this.root = root; savePath = Path.Combine(root, "pc-port", "user-data", "航行存档.json");
        game = new(content); art = new(content); animation = new(art) { Dock = DockStyle.Fill };
        game.InitializeBoatLibrary(Path.Combine(root, "pc-port", "user-data", "船型库.json"));
        preferencesPath = Path.Combine(root, "pc-port", "user-data", "设置.json"); game.LoadPreferences(preferencesPath);
        Text = "鱼雷战纪 · PC 0.6.2"; BackColor = Color.Black; ForeColor = Color.FromArgb(237, 221, 172);
        Font = new Font("Microsoft YaHei UI", 11); AutoScaleMode = AutoScaleMode.None;
        int Px(int value) => (int)Math.Round(value * DeviceDpi / 96f);
        ClientSize = new(Px(1160), Px(800)); StartPosition = FormStartPosition.CenterScreen;
        var panel = new FlowLayoutPanel { Dock = DockStyle.Right, Width = Px(320), FlowDirection = FlowDirection.TopDown, WrapContents = false,
            AutoScroll = true, Padding = new Padding(Px(16)), BackColor = Color.FromArgb(17, 33, 39) };
        panel.Controls.Add(new Label { Text = "鱼雷战纪", AutoSize = false, Size = new Size(Px(270), Px(56)), TextAlign = ContentAlignment.MiddleCenter });
        Controls.Add(animation); Controls.Add(panel);
        var layers = new List<(Control Control, string Label)>();
        int currentMenu = 0;
        void Action(string label, Action action)
        {
            var button = new OriginalButton(art) { Text = label, Size = new Size(Px(270), Px(46)), Margin = new Padding(Px(4), Px(6), Px(4), Px(6)) };
            button.Click += (_, _) => { try { action(); } catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException or ArgumentException) { MessageBox.Show(this, ex.Message, "操作未完成"); } };
            panel.Controls.Add(button);
            layers.Add((button, label));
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
        Action("开始", () =>
        {
            if (File.Exists(savePath) && MessageBox.Show(this, "开始新的生涯并替换当前航行？", "新游戏", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            bool? manual = TransitionDialogs.ShootingMode(this, art);
            if (manual == null) return;
            game.State.Career = new(); game.Start(manual.Value ? 1 : 2, manual.Value); game.SelectBoatProfile("original-0");
            game.Save(savePath); game.SavePreferences(preferencesPath);
            using (var background = new CareerWindow(game, PlayMenuMusic, page: 2) { Text = "背景介绍" }) background.ShowDialog(this);
            changeLayer(true);
        });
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
        Action("战地快报", () => { using var window = new CareerWindow(game, PlayMenuMusic, page: 2); window.ShowDialog(this); });
        Action("潜艇信息", ShowSubmarineInfo);
        Action("PC扩展", () => changeMenu(90));
        Action("关卡编辑器", () => { using var editor = new MissionEditor(content, root); editor.ShowDialog(this); });
        Action("地图编辑器", () => { using var editor = new TerrainEditor(content, root); editor.ShowDialog(this); });
        Action("海图地点编辑器", () => { using var editor = new TerrainEditor(content, root, editPlaces: true); editor.ShowDialog(this); });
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
        Action("关于", () => MessageBox.Show(this, content.Chinese[21].Replace("%1", "PC 0.6.2") + "\n\n" + content.Chinese[22], content.Chinese[15]));
        Action("返回", () => changeMenu(currentMenu == 15 ? 9 : 0));
        Action("退出", Close);
        changeMenu = menu =>
        {
            currentMenu = menu;
            string[] order = menu switch
            {
                9 => ["出航作战", "生涯纪录", "战地快报", "潜艇信息", "返回"],
                15 => ["军旅生涯", "自由猎杀", "打开自定义关卡…", "返回"],
                90 => ["保存游戏", "读取存档…", "数据编辑器", "关卡编辑器", "地图编辑器", "海图地点编辑器", "导入原版存档…", "导出原版存档…", "返回"],
                _ => ["继续游戏", "开始", "设置", "PC扩展", "帮助", "关于", "退出"]
            };
            panel.SuspendLayout();
            foreach (var item in layers) item.Control.Visible = order.Contains(item.Label);
            int index = 1;
            foreach (string name in order) panel.Controls.SetChildIndex(layers.First(item => item.Label == name).Control, index++);
            ((Label)panel.Controls[0]).Text = menu switch { 9 => "作战室", 15 => "出航作战", 90 => "PC扩展", _ => "鱼雷战纪" };
            panel.ResumeLayout();
        };
        changeLayer = inner => changeMenu(inner ? 9 : 0);
        changeLayer(false);
        DpiChanged += (_, _) =>
        {
            panel.Width = Px(320); panel.Padding = new Padding(Px(16));
            foreach (Control child in panel.Controls)
            {
                child.Size = new Size(Px(270), Px(child is Label ? 56 : 46));
                child.Margin = new Padding(Px(4), Px(6), Px(4), Px(6));
            }
            animation.Invalidate();
        };
        Shown += (_, _) => UpdateMusic();
        VisibleChanged += (_, _) => { if (Visible && IsHandleCreated) UpdateMusic(); else music.Stop(); };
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
        try { return TransitionDialogs.Award(this, game, art, PlayMenuMusic); }
        finally { UpdateMusic(); }
    }
    private void UpdateMusic()
    { MidiPlayer.UseWindowsSoundFont = game.State.SystemMidi; if (game.State.MusicEnabled) music.Play(content.AssetPath(content.Resources[23].File), true, game.State.MusicVolume); else music.Stop(); }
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
                archive.ShowDialog(this); return;
            }
            game.Save(savePath);
        }
        if (!game.State.InBattle && !TransitionDialogs.Briefing(this, game, art)) { game.Save(savePath); return; }
        game.State.InBattle = true; game.Save(savePath);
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
                if (!result.ContinueRequested || !game.Execute(new(CommandKind.NextMission))) break;
                if (!TransitionDialogs.Briefing(this, game, art)) { game.Save(savePath); break; }
                game.State.InBattle = true; game.Save(savePath); Hide();
            }
        }
        finally { Show(); changeLayer(true); Activate(); UpdateMusic(); }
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
        using var settings = new Form { Icon = GameIcon.Value, Text = "设置", ClientSize = new Size(620, 720), StartPosition = FormStartPosition.CenterParent, AutoScaleMode = AutoScaleMode.Dpi };
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(20) }; settings.Controls.Add(panel);
        var manual = new CheckBox { Text = "手动瞄准（关闭为自动瞄准）", Checked = game.State.Realistic, AutoSize = true };
        var target = new CheckBox { Text = "目标操控（关闭为原版操控）", Checked = game.State.NavigationMode == NavigationMode.Target, AutoSize = true };
        var timed = new CheckBox { Text = "任务横幅 3 秒消失（关闭为暂停确认）", Checked = game.State.NoticeMode == NoticeMode.Timed, AutoSize = true };
        var prevent = new CheckBox { Text = "禁止自动上浮", Checked = game.State.PreventAutomaticSurface, AutoSize = true };
        var fast = new CheckBox { Text = "启用原版自动快进", Checked = game.State.AutoFastForward, AutoSize = true };
        var sound = new CheckBox { Text = "音乐", Checked = game.State.MusicEnabled, AutoSize = true };
        var volume = new NumericUpDown { Minimum = 0, Maximum = 100, Value = game.State.MusicVolume, Width = 150 };
        var soundfont = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 540 };
        soundfont.Items.AddRange(["内置 TimGM6mb（MeltySynth，低延迟）", "Windows GM（本机 gm.dls 转 SF2，低延迟）"]);
        soundfont.SelectedIndex = game.State.SystemMidi ? 1 : 0;
        var language = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        language.Items.AddRange(content.Languages.Keys.Cast<object>().ToArray()); language.SelectedItem = content.Language;
        var engine = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 540 };
        engine.Items.AddRange(["GDI+（原版兼容渲染）", "Direct2D（GPU 硬件加速渲染，独立海图引擎）"]);
        engine.SelectedIndex = game.State.RenderEngine == RenderEngine.Direct2D ? 1 : 0;
        panel.Controls.AddRange([manual, target, timed, prevent, fast, sound, new Label { Text = "音乐音色 / 播放方式", AutoSize = true }, soundfont,
            new Label { Text = "两种音色均由 MeltySynth 播放，不调用系统 MIDI 设备。", AutoSize = true }, new Label { Text = "音乐音量", AutoSize = true }, volume,
            new Label { Text = "原版文本语言", AutoSize = true }, language,
            new Label { Text = "海图渲染引擎（重开战斗生效）", AutoSize = true }, engine]);
        var apply = new Button { Text = "确认并保存设置", AutoSize = true };
        apply.Click += (_, _) =>
        {
            game.Execute(new(CommandKind.SetAimMode, manual.Checked ? 1 : 0)); game.Execute(new(CommandKind.NavigationMode, target.Checked ? 1 : 0));
            game.Execute(new(CommandKind.NoticeMode, timed.Checked ? 1 : 0)); game.State.PreventAutomaticSurface = prevent.Checked; game.State.AutoFastForward = fast.Checked;
            game.State.MusicEnabled = sound.Checked; game.State.MusicVolume = (int)volume.Value;
            game.State.SystemMidi = soundfont.SelectedIndex == 1;
            game.State.RenderEngine = engine.SelectedIndex == 1 ? RenderEngine.Direct2D : RenderEngine.GdiPlus;
            content.SelectLanguage((string)language.SelectedItem!); game.SavePreferences(preferencesPath); UpdateMusic(); settings.Close();
        };
        panel.Controls.Add(apply); settings.ShowDialog(this);
    }
    public void RenderSmoke(string directory)
    {
        Directory.CreateDirectory(directory);
        using var first = animation.NativeFrame(); first.Save(Path.Combine(directory, "menu-frame-1.png"));
        animation.Advance(250); using var second = animation.NativeFrame(); second.Save(Path.Combine(directory, "menu-frame-2.png"));
        using var screen = new Bitmap(Width, Height); DrawToBitmap(screen, new Rectangle(0, 0, Width, Height)); screen.Save(Path.Combine(directory, "main-menu.png"));
        changeMenu(90);
        DrawToBitmap(screen, new Rectangle(0, 0, Width, Height));
        screen.Save(Path.Combine(directory, "pc-extensions-menu.png"));
        changeMenu(0);
    }
    protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) { music.Dispose(); art.Dispose(); Font.Dispose(); } }
}









