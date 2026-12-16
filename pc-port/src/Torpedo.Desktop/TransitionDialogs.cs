using Torpedo.Core;

namespace Torpedo.Desktop;

internal static class TransitionDialogs
{
    public static bool Award(IWin32Window owner, Simulation game, OriginalArt art, Action<int>? selectMusic = null)
    {
        if (game.State.PendingPromotion == 0 && game.State.PendingMedal < 0) return true;
        using var window = AwardWindow(game, art);
        if (game.State.MusicEnabled) selectMusic?.Invoke(25);
        if (window.ShowDialog(owner) != DialogResult.OK) return false;
        game.State.PendingPromotion = 0;
        game.State.PendingMedal = -1;
        return true;
    }

    internal static Form AwardWindow(Simulation game, OriginalArt art)
    {
        int rank = game.State.PendingPromotion, medal = game.State.PendingMedal;
        var text = game.Content.Chinese;
        var entries = new List<(int Sprite, string Text)>();
        if (rank > 0)
            entries.Add((860 + rank, text[32].Replace("%1", text[24 + rank]).Replace("%2", text[32 - rank])));
        if (medal >= 0)
            entries.Add((new[] { 851, 853, 854, 855 }[medal], text[34].Replace("%1", text[35 + medal])));
        var window = new Form { Icon = GameIcon.Value, Text = rank == 0 ? "授勋" : medal < 0 ? "晋升" : "晋升与授勋",
            AutoScaleMode = AutoScaleMode.None, FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(17, 35, 41), ControlBox = false };
        int Px(int n) => (int)Math.Round(n * window.DeviceDpi / 96d);
        int width = Px(480), inset = Px(20);
        const TextFormatFlags flags = TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix;
        int scale = CareerWindow.SpriteScale(window.DeviceDpi);
        int y = inset;
        foreach (var entry in entries)
        {
            var sprite = game.Content.Sprites[entry.Sprite];
            int height = TextRenderer.MeasureText(entry.Text, window.Font, new Size(width - 2 * inset, int.MaxValue), flags).Height;
            var label = new Label { AutoSize = false, Text = entry.Text, ForeColor = Color.Wheat,
                TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false, Padding = Padding.Empty };
            label.SetBounds(inset, y, width - 2 * inset, height + Px(8));
            window.Controls.Add(label);
            y = label.Bottom + Px(6);
            var icon = new Panel();
            icon.SetBounds(0, y, width, sprite.Height * scale);
            icon.Paint += (_, e) =>
            {
                OriginalArt.Configure(e.Graphics);
                art.Draw(e.Graphics, entry.Sprite, (icon.Width - sprite.Width * scale) / 2 + sprite.AnchorX * scale,
                    sprite.AnchorY * scale, scale);
            };
            window.Controls.Add(icon);
            y = icon.Bottom + inset;
        }
        var confirm = new OriginalButton(art) { Text = "确认", Dock = DockStyle.Bottom, Height = Px(42), DialogResult = DialogResult.OK };
        window.ClientSize = new(width, y + confirm.Height);
        window.Controls.Add(confirm); window.AcceptButton = confirm;
        return window;
    }
    public static bool Briefing(IWin32Window owner, Simulation game, OriginalArt art)
    {
        using var window = new Form { Icon = GameIcon.Value, Text = "战报及任务目标 · " + (game.State.CustomMissionName.Length > 0 ? game.State.CustomMissionName : MissionChoice.Name(game.Content, game.State.MissionIndex)), ClientSize = new(680, 650), AutoScaleMode = AutoScaleMode.Dpi,
            StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(17, 35, 41) };
        var report = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
            BackColor = window.BackColor, ForeColor = Color.Wheat, BorderStyle = BorderStyle.None, Font = new Font("Microsoft YaHei UI", 12),
            Text = $"战报\r\n累计评分：{game.State.Career.TotalScore}\r\n累计击沉：{game.State.Career.TotalShipsSunk}\r\n勋章：{string.Join(" / ", game.State.Career.Medals)}\r\n\r\n任务目标\r\n{game.Mission.Briefing.Replace("\n", "\r\n")}" };
        var begin = new OriginalButton(art) { Text = "选择 / 开始任务", Dock = DockStyle.Bottom, Height = 48, DialogResult = DialogResult.OK };
        window.Controls.Add(report); window.Controls.Add(begin); window.AcceptButton = begin;
        return window.ShowDialog(owner) == DialogResult.OK;
    }
}

