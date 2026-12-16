using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed class CareerWindow : Form
{
    internal static int SpriteScale(int dpi) => Math.Max(1, dpi / 96);
    private readonly OriginalArt art;
    public bool ReturnToTitle { get; private set; }
    public bool ContinueRequested { get; private set; }
    public CareerWindow(Simulation game, Action<int>? selectMusic = null, int? page = null, int? issue = null)
    {
        Icon = GameIcon.Value; art = new(game.Content); AutoScaleMode = AutoScaleMode.Dpi; Font = new Font("Microsoft YaHei UI", 11);
        Icon = GameIcon.Value; Text = "军旅档案"; ClientSize = new(760, 740); StartPosition = FormStartPosition.CenterParent;
        var tabs = new TabControl { Dock = DockStyle.Fill };
        void Add(string label, int mode, int? number = null)
        {
            var tab = new TabPage(label);
            tab.Controls.Add(new CareerPage(game, art, mode, number ?? game.State.Career.CurrentIssue()) { Dock = DockStyle.Fill });
            tabs.TabPages.Add(tab);
        }
        if (page == 2 && issue == null && game.State.Career.Finished)
        {
            Text = "战地快报";
            for (int i = 0; i <= game.State.Career.CurrentIssue(); i++) Add($"第 {i + 1} 期", 2, i);
            tabs.SelectedIndex = tabs.TabCount - 1;
        }
        else if (page is int selected)
        {
            Text = selected == 1 ? "生涯纪录" : issue is >= 0 and < 4 ? game.Content.Chinese[41] : game.Content.Chinese[49];
            Add(Text, selected, issue);
        }
        else
        {
            Add("任务结算", 0);
            Add("生涯纪录", 1);
            if (game.State.PendingNews == 0) Add("战地快报", 2);
        }

        bool wizard = !page.HasValue && game.State.PendingNews > 0;
        bool reading = false;
        void Music() => selectMusic?.Invoke(reading || page == 2 || tabs.SelectedIndex == 2 ? 24 :
            page == 1 || tabs.SelectedIndex == 1 ? 27 : game.State.Failed ? 30 : game.State.Completed ? 26 : 27);
        tabs.SelectedIndexChanged += (_, _) => Music(); Shown += (_, _) => Music();
        int height = Math.Max(48, Font.Height + 18);
        var close = new OriginalButton(art) { Text = wizard ? "继续" : issue.HasValue ? "确认" : page.HasValue ? "返回" : "返回菜单",
            Dock = DockStyle.Bottom, Height = height };
        Controls.Add(tabs); Controls.Add(close);
        var next = new OriginalButton(art) { Text = "下一任务", Dock = DockStyle.Bottom, Height = height,
            Visible = !wizard && !page.HasValue && game.State.Completed && !game.State.Career.Finished && game.State.MissionIndex != 0 };
        next.Click += (_, _) => { ContinueRequested = true; Close(); };
        Controls.Add(next);
        if (wizard || issue.HasValue) { AcceptButton = close; ControlBox = false; }
        if (issue is >= 0 and < 4)
        {
            var back = new OriginalButton(art) { Text = "返回主菜单", Dock = DockStyle.Bottom, Height = height };
            back.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(back); CancelButton = back;
        }
        close.Click += (_, _) =>
        {
            if (wizard && !reading)
            {
                if (!TransitionDialogs.Award(this, game, art, selectMusic)) return;
                reading = true;
                Text = "战地快报";
                tabs.Visible = false;
                var news = new CareerPage(game, art, 2, game.State.PendingNews) { Dock = DockStyle.Fill };
                Controls.Add(news); news.BringToFront();
                bool ending = game.State.PendingNews == 4;
                close.Text = ending ? "确认" : "返回菜单";
                next.Visible = !ending;
                Music();
                return;
            }
            if (issue.HasValue) DialogResult = DialogResult.OK;
            Close();
        };
        FormClosing += (_, e) =>
        {
            if (page.HasValue || e.CloseReason != CloseReason.UserClosing) return;
            if (!wizard)
            {
                if (!TransitionDialogs.Award(this, game, art, selectMusic)) e.Cancel = true;
                return;
            }
            if (!reading) { e.Cancel = true; return; }
            ReturnToTitle = game.State.PendingNews == 4;
            if (ReturnToTitle) ShowCredits(this, game.Content);
            game.State.PendingNews = 0;
        };
    }
    internal static void ShowCredits(IWin32Window owner, LegacyContent content) =>
        MessageBox.Show(owner, content.Chinese[21].Replace("%1", $"PC {Program.Version}") + "\n\n" + content.Chinese[22], content.Chinese[15]);

    protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) { art.Dispose(); Font.Dispose(); } }
    private sealed class CareerPage(Simulation game, OriginalArt art, int mode, int issue) : ScrollableControl
    {
        protected override void OnCreateControl() { base.OnCreateControl(); DoubleBuffered = true; AutoScroll = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); var g = e.Graphics; OriginalArt.Configure(g); g.Clear(Color.FromArgb(17, 35, 41));
            int scale = SpriteScale(DeviceDpi); int y = AutoScrollPosition.Y + 20 * scale, center = ClientSize.Width / 2;
            void Sprite(int id)
            {
                var s = game.Content.Sprites[id]; art.Draw(g, id, center + (s.AnchorX - s.Width / 2) * scale, y + s.AnchorY * scale, scale); y += (s.Height + 12) * scale;
            }
            void TextBlock(string value)
            {
                var size = TextRenderer.MeasureText(value, Font, new Size(Math.Max(1, ClientSize.Width - 40 * scale), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, value, Font, new Rectangle(20 * scale, y, Math.Max(1, ClientSize.Width - 40 * scale), size.Height), Color.FromArgb(237, 221, 172), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                y += size.Height + 16 * scale;
            }
            string Format(int id, params string[] values)
            { string result = game.Content.Chinese[id]; for (int i = 0; i < values.Length; i++) result = result.Replace("%" + (i + 1), values[i]); return result; }
            var c = game.State.Career;
            if (mode == 0)
            {
                Sprite(game.State.Failed ? 892 : 891);
                TextBlock(game.State.Failed ? game.Content.Chinese[89] : game.State.Completed ? Format(88, "") : "当前航行尚未结算");
                TextBlock(Format(39, game.State.ShipsSunk.ToString(), game.State.TonnageSunk.ToString(), game.State.BonusPercent.ToString(), c.TotalScore.ToString()));
                TextBlock($"本次评分 {game.State.MissionScore}\n{(c.Finished ? game.Content.Chinese[47] : game.PlayerName)}");
            }
            else if (mode == 1)
            {
                Sprite(860 + Math.Clamp(c.Rank, 0, 3));
                TextBlock(Format(40, c.Finished ? game.Content.Chinese[47] : Math.Max(1, game.State.MissionIndex - 1).ToString(), game.PlayerName, c.TotalScore.ToString(), "", game.Content.Chinese[24 + Math.Clamp(c.Rank, 0, 3)]));
                int[] icons = [851, 853, 854, 855];
                for (int i = 0; i < 4; i++) if (c.Medals[i] > 0) { Sprite(icons[i]); TextBlock(game.Content.Chinese[35 + i] + " × " + c.Medals[i]); }
                if (c.Medals.All(n => n == 0)) TextBlock(game.Content.Chinese[50]);
                TextBlock($"累计击沉 {c.TotalShipsSunk} 艘\n累计吨位 {c.TotalTonnage}");
            }
            else
            {
                Sprite(870 + issue);
                TextBlock(game.Content.Chinese[61 + issue]);
            }
            var extent = new Size(0, y - AutoScrollPosition.Y + 20 * scale);
            if (AutoScrollMinSize != extent) AutoScrollMinSize = extent;
        }
    }
}

