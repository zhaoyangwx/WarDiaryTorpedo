using System.Diagnostics;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed class ReplayLibrary : Form
{
    public ReplayLibrary(string folder, double seconds)
    {
        Directory.CreateDirectory(folder);
        Text = "游戏回放"; Icon = GameIcon.Value; StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        int Px(int n) => (int)Math.Round(n * DeviceDpi / 96d);
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        ClientSize = new(Math.Min(Px(830), area.Width * 9 / 10), Math.Min(Px(490), area.Height * 4 / 5));
        MinimumSize = new(Px(340), Px(260)); BackColor = Color.FromArgb(15,34,39);
        var files = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false,
            BackColor = BackColor, ForeColor = Color.Wheat, HideSelection = false };
        foreach (var (title,width) in new[] { ("录制时间",170), ("关卡",180), ("时长",100), ("潜艇",110), ("版本",95), ("文件大小",120) })
            files.Columns.Add(title,Px(width));
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(Px(4)), WrapContents = true };
        Controls.Add(files); Controls.Add(bar);
        void RefreshList()
        {
            files.Items.Clear();
            foreach (var file in new DirectoryInfo(folder).EnumerateFiles().Where(f => f.Name.EndsWith(".wdtrec") ||
                f.Name.EndsWith(".wdtrec.tmp")).OrderByDescending(f => f.LastWriteTime))
            {
                try
                {
                    var header = BattleReplay.Inspect(file.FullName);
                    files.Items.Add(new ListViewItem(new[] { header.Date.ToString("yyyy-MM-dd HH:mm:ss"),
                        (file.Extension == ".tmp" ? "[恢复] " : "") + header.Mission, BattleReplay.InspectDuration(file.FullName) is double duration ? TimeSpan.FromSeconds(duration).ToString(@"hh\:mm\:ss") : "未完成", header.Boat, header.Version,
                        $"{file.Length / 1048576d:F1} MB" }) { Tag = file.FullName });
                }
                catch { files.Items.Add(new ListViewItem("无法读取 " + file.Name) { Tag = file.FullName }); }
            }
        }
        void Play(string? path)
        {
            if (path == null) return;
            try
            {
                using var recording = new BattleReplay(path);
                using var window = new ReplayWindow(recording, seconds);
                window.ShowDialog(this);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "录像读取失败"); }
        }
        string? Selected() => files.SelectedItems.Count == 0 ? null : (string?)files.SelectedItems[0].Tag;
        void Add(string text, Action action)
        {
            var button = new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new(Px(124), Px(35)), Margin = new Padding(Px(3)), Padding = new Padding(Px(4), Px(2), Px(4), Px(2)), ForeColor = Color.Wheat, FlatStyle = FlatStyle.Flat };
            button.Click += (_,_) => action(); bar.Controls.Add(button);
        }
        Add("播放", () => Play(Selected()));
        Add("打开文件…", () =>
        {
            using var picker = new OpenFileDialog { InitialDirectory = folder, Filter = "游戏录像|*.wdtrec;*.wdtrec.tmp" };
            if (picker.ShowDialog(this) == DialogResult.OK) Play(picker.FileName);
        });
        Add("打开录像目录", () => Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true }));
        Add("刷新", RefreshList);
        Add("删除", () =>
        {
            if (Selected() is string path && MessageBox.Show(this, "永久删除 " + Path.GetFileName(path) + "？", "删除录像", MessageBoxButtons.YesNo) == DialogResult.Yes)
            { try { File.Delete(path); RefreshList(); } catch (IOException ex) { MessageBox.Show(ex.Message); } }
        });
        Add("返回", Close);
        files.DoubleClick += (_,_) => Play(Selected());
        RefreshList();
    }
}

internal sealed class ReplayDurationDialog : Form
{
    private readonly NumericUpDown value = new() { Minimum = 0, Maximum = 30, DecimalPlaces = 1, Increment = .1m };
    internal double Seconds => (double)value.Value;
    internal ReplayDurationDialog(double seconds)
    {
        Text = "弹窗时长"; Icon = GameIcon.Value;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
        int Px(int n) => (int)Math.Round(n * DeviceDpi / 96d);
        var layout = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2, RowCount = 2, Padding = new Padding(Px(12)), Dock = DockStyle.Fill };
        var label = new Label { Text = "显示秒数（0 跳过）", AutoSize = true, Anchor = AnchorStyles.Left };
        value.Value = (decimal)seconds; value.Width = Px(110);
        layout.Controls.Add(label,0,0); layout.Controls.Add(value,1,0);
        var buttons = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(0,Px(10),0,0) };
        Button Add(string text, DialogResult result)
        {
            var button = new Button { Text = text, DialogResult = result, AutoSize = true,
                MinimumSize = new(Px(86), Px(32)), Margin = new Padding(Px(3)) };
            buttons.Controls.Add(button);
            return button;
        }
        AcceptButton = Add("确定", DialogResult.OK); CancelButton = Add("取消", DialogResult.Cancel);
        layout.Controls.Add(buttons,0,1); layout.SetColumnSpan(buttons,2);
        Controls.Add(layout);
    }
}

internal sealed partial class ReplayWindow : Form
{
    internal static void Smoke(LegacyContent content, string root, bool export)
    {
        string dir = Path.Combine(root,"pc-port","outputs","smoke");
        Directory.CreateDirectory(dir);
        string work = Path.Combine(root,"work","replay-check");
        void Snapshot(Form form, string name)
        {
            using (form)
            {
                form.StartPosition = FormStartPosition.Manual; form.Location = new(-20000,-20000);
                form.ShowInTaskbar = false; form.Opacity = 0; form.Show(); Application.DoEvents();
                using var image = new Bitmap(form.Width, form.Height);
                form.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                image.Save(Path.Combine(dir, name + ".png"));
            }
        }
        Snapshot(new ReplayDurationDialog(1), "replay-duration");
        Snapshot(new ReplayLibrary(work,1), "replay-library");
        var sim = new Simulation(content);
        sim.State.Notices.Clear();
        sim.State.Realistic = false; sim.State.AutomaticTubes = new(6,3); sim.State.RearAmmunition = 3;
        // Exercise all four original edge sprites on the native replay surface.
        var center = sim.Player.Position;
        sim.State.ReferenceCenter = center;
        foreach (var (type, dx, dy) in new[] { (3,-150,0), (6,150,0), (9,0,-150), (12,0,150) })
            sim.State.Vessels.Add(new Vessel { Id = 1000 + type, Type = type, Health = 10,
                Position = new(center.X + dx, center.Y + dy) });
        var view = new RecordedView(sim.Player.Position, 2, 28);
        string path;
        using (var rec = new BattleRecorder(sim,work,Path.Combine(AppContext.BaseDirectory,"audio"),
            new(Program.Version,"试航",sim.PlayerName,content.Language,DateTime.Now),view))
        {
            path = rec.PathName;
            sim.PresentNotice("无线电任务：发现船只。", NoticeAction.ReturnToBase);
            rec.Capture(.4,view);
            sim.Execute(new(CommandKind.ConfirmNotice,0));
            sim.State.Notices.Clear();
            rec.Capture(.6,view);
        }
        using var file = new BattleReplay(path);
        using var window = new ReplayWindow(file,1,true) { StartPosition = FormStartPosition.Manual, Location = new(-20000,-20000), ShowInTaskbar = false, Opacity = 0 };
        window.Show(); Application.DoEvents(); window.timer.Stop(); window.Seek(.4);
        window.clock.Advance(.88);
        void Save(string name)
        {
            using var bmp = new Bitmap(window.scene.Width, window.scene.Height);
            using (var g = Graphics.FromImage(bmp)) window.scene.Render(g);
            bmp.Save(Path.Combine(dir,name + ".png"));
        }
        window.scene.MiniVisible = true; Save("replay");
        window.TogglePhone();
        window.Location = new(-20000,-20000);
        window.Seek(.1);
        if (window.scene.Size != new Size(176 * window.scene.PixelScale,208 * window.scene.PixelScale))
            throw new InvalidOperationException("原版回放尺寸错误 " + window.scene.Size);
        window.scene.Mode(false,false);
        window.scene.Pan(75,40);
        Save("replay-phone");
        if (window.scene.Camera.Zoom != 1 || window.scene.Camera.Center.Distance(file.Game.OriginalReferenceCenter) > .01)
            throw new InvalidOperationException("原版回放镜头未锁定");
        if (export)
        {
            foreach(bool whole in new[]{false,true})
            {
                var task = window.Encode(Path.Combine(work,whole ? "window.mp4" : "scene.mp4"),whole,30,true,0,1,()=>false,_=>{});
                while (!task.IsCompleted) { Application.DoEvents(); Thread.Sleep(1); }
                task.GetAwaiter().GetResult();
            }
        }
        window.Close(); file.Dispose(); File.Delete(path);
    }
    private readonly BattleReplay replay;
    private readonly ReplayClock clock;
    private readonly ReplayScene scene;
    private readonly MidiPlayer music = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 15 };
    private readonly Stopwatch watch = Stopwatch.StartNew();
    private readonly ToolStrip tools = new() { Dock = DockStyle.Bottom, GripStyle = ToolStripGripStyle.Hidden, AutoSize = false, Height = 36 };
    private readonly Panel timeline = new() { Dock = DockStyle.Bottom, Height = 32 };
    private readonly ToolStripLabel time = new();
    private readonly ToolStripButton phoneButton = new("原版大小");
    private readonly ToolStripButton play = new("暂停");
    private readonly ToolTip tips = new();
    private bool running = true, dragging;
    private Size normal;
    private int ScaleFactor => Math.Max(1, (86 * DeviceDpi / 96 - 8) / 52);
    internal ReplayWindow(BattleReplay file, double popup, bool silent = false)
    {
        replay = file; clock = new(file) { PopupSeconds = popup };
        Text = $"游戏回放 · {file.Header.Mission}" + (file.Recovered ? " · 恢复片段" : "");
        Icon = GameIcon.Value; KeyPreview = true; AutoScaleMode = AutoScaleMode.None;
        ClientSize = new(1120, 740); StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(15,34,39);
        scene = new(file,clock) { Dock = DockStyle.Fill, PixelScale = ScaleFactor };
        Controls.Add(scene); Controls.Add(timeline); Controls.Add(tools);
        tools.Items.Add(play); play.Click += (_,_) => Toggle();
        void Add(string label, Action action)
        {
            var button = new ToolStripButton(label);
            button.Click += (_,_) => action(); tools.Items.Add(button);
        }
        tools.Height = Math.Max(36, tools.Font.Height + 16 * DeviceDpi / 96);
        tools.Items.Add(phoneButton);
        phoneButton.Click += (_,_) => TogglePhone();
        Add("导出 MP4", Export);
        tools.Items.Add(time);
        var rate = new ToolStripComboBox { AutoSize = false, Width = 70 * DeviceDpi / 96, DropDownStyle = ComboBoxStyle.DropDownList };
        rate.Items.AddRange(["0.5×","1×","2×","4×","8×"]); rate.SelectedIndex = 1;
        rate.SelectedIndexChanged += (_,_) => clock.Rate = Math.Pow(2, rate.SelectedIndex - 1);
        tools.Items.Add(rate);
        Add("跟随潜艇", () => scene.Mode(false,true));
        Add("自由镜头", () => scene.Mode(false,false));
        Add("原始镜头", () => scene.Mode(true,false));
        Add("小地图", () => { scene.MiniVisible = !scene.MiniVisible; scene.Invalidate(); });
        Add("仪表板", () => { scene.Dashboard = !scene.Dashboard; scene.Invalidate(); });
        Add("弹窗时长", () =>
        {
            using var dialog = new ReplayDurationDialog(clock.PopupSeconds);
            timer.Stop();
            if (dialog.ShowDialog(this) == DialogResult.OK) clock.PopupSeconds = dialog.Seconds;
            watch.Restart(); timer.Start();
        });
        Add("全屏", FullScreen);
        Add("退出", Close);
        tips.SetToolTip(scene,"拖动平移 · 滚轮缩放 · 单击跟随船只 · 中键回艇 · 空格暂停 · 左右跳转 · F1/F2/F3 叠加");
        timeline.Paint += (_,e) => DrawTimeline(e.Graphics);
        timeline.MouseDown += (_,e) => { dragging = true; timeline.Capture = true; SeekBar(e.X); };
        timeline.MouseMove += (_,e) =>
        {
            if (dragging) { SeekBar(e.X); return; }
            double t = Math.Clamp((e.X-10d)/Math.Max(1,timeline.Width-20),0,1)*replay.Duration;
            var cue = replay.Cues.MinBy(c => Math.Abs(c.Time-t));
            var hint = cue != null && Math.Abs(cue.Time-t)*timeline.Width < replay.Duration*5
                ? $"{TimeSpan.FromSeconds(cue.Time):hh\\:mm\\:ss}  {cue.Text}" : "";
            if (tips.GetToolTip(timeline) != hint) tips.SetToolTip(timeline,hint);
        };
        timeline.MouseUp += (_,_) => { dragging = false; timeline.Capture = false; watch.Restart(); };
        timeline.MouseCaptureChanged += (_,_) => { if (!timeline.Capture) dragging = false; };
        if (!silent)
        {
            try { music.OpenReplay(file.Game.Content, Path.Combine(file.Audio,"TimGM6mb.sf2")); }
            catch (Exception ex) { Text += " · 无声 " + ex.Message; }
        }
        timer.Tick += (_,_) =>
        {
            double elapsed = watch.Elapsed.TotalSeconds; watch.Restart();
            if (!running || dragging) return;
            try
            {
                clock.Advance(elapsed);
                if (clock.Finished) running = false;
                RefreshFrame(naturalEnd: clock.Finished);
            }
            catch (Exception ex) { timer.Stop(); MessageBox.Show(this, ex.Message, "回放中断"); Close(); }
        };
        Shown += (_,_) => { scene.Focus(); watch.Restart(); timer.Start(); };
        RefreshFrame();
    }
    private void RefreshFrame(bool naturalEnd = false)
    {
        time.Text = $"{TimeSpan.FromSeconds(replay.Position):hh\\:mm\\:ss} / {TimeSpan.FromSeconds(replay.Duration):hh\\:mm\\:ss}";
        play.Text = running ? "暂停" : "播放";
        int track = replay.View.Music;
        music.RecordedFont = replay.Game.State.SystemMidi;
        bool loop = track is 28 or 29;
        // The final frame can itself start the victory or defeat cue. Reissuing
        // the same request leaves an already playing sequencer uninterrupted.
        if (!dragging && track is >= 26 and <= 30 && (running || naturalEnd && !loop))
            music.Play(replay.Game.Content.AssetPath(replay.Game.Content.Resources[track].File), loop, replay.Game.State.MusicVolume);
        else music.Stop();
        scene.Invalidate(); timeline.Invalidate();
    }
    private void Toggle()
    {
        if (!running && clock.Finished) clock.Seek(0);
        running = !running; watch.Restart(); RefreshFrame();
    }
    private void DrawTimeline(Graphics g)
    {
        int w = Math.Max(1,timeline.Width-20);
        int X(double t) => 10 + (int)(w * t / Math.Max(.001,replay.Duration));
        g.FillRectangle(Brushes.DarkSlateGray,10,15,w,5);
        g.FillRectangle(Brushes.Goldenrod,10,15,X(replay.Position)-10,5);
        foreach (var cue in replay.Cues) g.FillRectangle(cue.Popup ? Brushes.Gold : Brushes.Coral, X(cue.Time)-1,4,3,10);
        g.FillEllipse(Brushes.WhiteSmoke,X(replay.Position)-5,12,11,11);
    }
    private void SeekBar(int x)
    {
        double t = Math.Clamp((x-10d)/Math.Max(1,timeline.Width-20),0,1)*replay.Duration;
        var near = replay.Cues.MinBy(c => Math.Abs(c.Time-t));
        if (near != null && Math.Abs(near.Time-t) * timeline.Width < replay.Duration * 4) t = near.Time;
        Seek(t);
    }
    private void Seek(double t) { clock.Seek(Math.Clamp(t,0,replay.Duration)); clock.Advance(0); RefreshFrame(); }
    private void TogglePhone()
    {
        if (FormBorderStyle == FormBorderStyle.None) FullScreen();
        if (!scene.Phone)
        {
            WindowState = FormWindowState.Normal; normal = ClientSize;
            scene.PixelScale = ScaleFactor;
            scene.SetPhone(true);
            ClientSize = new(176*scene.PixelScale,208*scene.PixelScale + tools.Height + timeline.Height);
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            CenterToScreen();
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable; ClientSize = normal; CenterToScreen();
            scene.SetPhone(false);
        }
        phoneButton.Text = scene.Phone ? "恢复大小" : "原版大小";
        foreach (ToolStripItem item in tools.Items)
            if (item.Text is "跟随潜艇" or "自由镜头" or "原始镜头" or "小地图" or "仪表板")
                item.Enabled = !scene.Phone;
    }
    private void FullScreen()
    {
        if (scene.Phone) TogglePhone();
        bool enter = FormBorderStyle != FormBorderStyle.None;
        FormBorderStyle = enter ? FormBorderStyle.None : FormBorderStyle.Sizable;
        WindowState = enter ? FormWindowState.Maximized : FormWindowState.Normal;
        tools.Visible = timeline.Visible = !enter;
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        Keys key = keyData & Keys.KeyCode;
        switch (key)
        {
            case Keys.Space: Toggle(); break;
            case Keys.Left: case Keys.Right:
                Seek(replay.Position + (key == Keys.Left ? -1 : 1) * (keyData.HasFlag(Keys.Shift) ? 30 : keyData.HasFlag(Keys.Control) ? 1 : 5)); break;
            case Keys.Oemcomma: case Keys.OemPeriod: running = false; Seek(replay.AdjacentFrame(key == Keys.OemPeriod)); break;
            case Keys.W: scene.Pan(0,-24); break;
            case Keys.S: scene.Pan(0,24); break;
            case Keys.A: scene.Pan(-24,0); break;
            case Keys.D: scene.Pan(24,0); break;
            case Keys.F1: case Keys.F2: case Keys.F3: scene.Overlay(key); break;
            case Keys.Home: scene.Mode(false,true); break;
            case Keys.F11: FullScreen(); break;
            case Keys.Escape: if (FormBorderStyle == FormBorderStyle.None) FullScreen(); else Close(); break;
            default: return base.ProcessCmdKey(ref msg,keyData);
        }
        return true;
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { timer.Dispose(); tips.Dispose(); music.Dispose(); }
        base.Dispose(disposing);
    }
}
