using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed class CareerWindow : Form
{
    private readonly OriginalArt art;
    public bool ContinueRequested { get; private set; }
    public CareerWindow(Simulation game, Action<int>? selectMusic = null, int? page = null)
    {
        Icon = GameIcon.Value; art = new(game.Content); AutoScaleMode = AutoScaleMode.Dpi; Font = new Font("Microsoft YaHei UI", 11);
        Icon = GameIcon.Value; Text = "军旅档案"; ClientSize = new(760, 740); StartPosition = FormStartPosition.CenterParent;
        var tabs = new TabControl { Dock = DockStyle.Fill };
        void Add(string label, int mode) { var page = new TabPage(label); page.Controls.Add(new CareerPage(game, art, mode) { Dock = DockStyle.Fill }); tabs.TabPages.Add(page); }
        if (page is int selected) { Text = selected == 1 ? "生涯纪录" : "战地快报"; Add(Text, selected); }
        else { Add("任务结算", 0); Add("生涯纪录", 1); Add("战地快报", 2); }
        void Music() => selectMusic?.Invoke((page ?? tabs.SelectedIndex) == 2 ? 24 : (page ?? tabs.SelectedIndex) == 1 ? 27 : game.State.Failed ? 30 : game.State.Completed ? 26 : 27);
        tabs.SelectedIndexChanged += (_, _) => Music(); Shown += (_, _) => Music();
        bool Award()
        {
            try { return TransitionDialogs.Award(this, game, art, selectMusic); }
            finally { Music(); }
        }
        var close = new OriginalButton(art) { Text = page.HasValue ? "返回" : "返回菜单", Dock = DockStyle.Bottom, Height = 48 };
        close.Click += (_, _) => { if (Award()) Close(); }; Controls.Add(tabs); Controls.Add(close);
        if (!page.HasValue && game.State.Completed && !game.State.Career.Finished && game.State.MissionIndex != 0)
        {
            var next = new OriginalButton(art) { Text = "下一任务", Dock = DockStyle.Bottom, Height = 48 };
            next.Click += (_, _) => { if (Award()) { ContinueRequested = true; Close(); } }; Controls.Add(next);
        }
    }
    protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) { art.Dispose(); Font.Dispose(); } }
    private sealed class CareerPage(Simulation game, OriginalArt art, int mode) : ScrollableControl
    {
        protected override void OnCreateControl() { base.OnCreateControl(); DoubleBuffered = true; AutoScroll = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); var g = e.Graphics; OriginalArt.Configure(g); g.Clear(Color.FromArgb(17, 35, 41));
            int scale = Math.Max(1, DeviceDpi / 96); int y = AutoScrollPosition.Y + 20 * scale, center = ClientSize.Width / 2;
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
                int[] milestones = [0, 1, 8, 13, 14];
                foreach (int level in c.News.Prepend(0).Distinct().OrderBy(v => v))
                {
                    int index = Array.IndexOf(milestones, level); if (index < 0) continue;
                    Sprite(870 + index); TextBlock(game.Content.Chinese[61 + index]);
                }
                for (int rank = 1; rank <= c.Rank && rank <= 3; rank++) { Sprite(860 + rank); TextBlock(Format(32, game.Content.Chinese[24 + rank], game.Content.Chinese[32 - rank])); }
            }
            var extent = new Size(0, y - AutoScrollPosition.Y + 20 * scale);
            if (AutoScrollMinSize != extent) AutoScrollMinSize = extent;
        }
    }
}

