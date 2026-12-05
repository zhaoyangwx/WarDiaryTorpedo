using Torpedo.Core;

namespace Torpedo.Desktop;

internal static class TransitionDialogs
{
    public static bool? ShootingMode(IWin32Window owner, OriginalArt art)
    {
        using var window = new Form { Icon = GameIcon.Value, Text = "选择射击模式", ClientSize = new(360, 250),
            AutoScaleMode = AutoScaleMode.Dpi, StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.FromArgb(17, 35, 41), ForeColor = Color.Wheat,
            Font = new Font("Microsoft YaHei UI", 11), FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false };
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, Padding = new Padding(20) };
        bool? manual = null;
        var automatic = new OriginalButton(art) { Text = "自动射击", Size = new(310, 54), Margin = new Padding(4, 6, 4, 6) };
        var aim = new OriginalButton(art) { Text = "手动射击", Size = new(310, 54), Margin = automatic.Margin };
        var cancel = new OriginalButton(art) { Text = "返回", Size = new(310, 54), Margin = automatic.Margin, DialogResult = DialogResult.Cancel };
        automatic.Click += (_, _) => { manual = false; window.DialogResult = DialogResult.OK; };
        aim.Click += (_, _) => { manual = true; window.DialogResult = DialogResult.OK; };
        panel.Controls.AddRange([automatic, aim, cancel]); window.Controls.Add(panel); window.CancelButton = cancel;
        return window.ShowDialog(owner) == DialogResult.OK ? manual : null;
    }

    public static bool Award(IWin32Window owner, Simulation game, OriginalArt art, Action<int>? selectMusic = null)
    {
        int medal = game.State.PendingMedal;
        if (medal is < 0 or > 3) return true;
        using var window = new Form { Icon = GameIcon.Value, Text = "授勋", ClientSize = new(520, 420), AutoScaleMode = AutoScaleMode.Dpi,
            StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(17, 35, 41), ControlBox = false };
        var picture = new Panel { Dock = DockStyle.Fill };
        picture.Paint += (_, e) =>
        {
            OriginalArt.Configure(e.Graphics); int scale = Math.Max(1, window.DeviceDpi / 96);
            int id = new[] { 851, 853, 854, 855 }[medal]; var sprite = game.Content.Sprites[id];
            art.Draw(e.Graphics, id, picture.Width / 2 + (sprite.AnchorX - sprite.Width / 2) * scale, 45 * scale + sprite.AnchorY * scale, scale);
            TextRenderer.DrawText(e.Graphics, game.Content.Chinese[34].Replace("%1", game.Content.Chinese[35 + medal]),
                window.Font, new Rectangle(20, picture.Height - 100, picture.Width - 40, 90), Color.Wheat, TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter);
        };
        var confirm = new OriginalButton(art) { Text = "确认", Dock = DockStyle.Bottom, Height = 48, DialogResult = DialogResult.OK };
        window.Controls.Add(picture); window.Controls.Add(confirm); window.AcceptButton = confirm;
        if (game.State.MusicEnabled) selectMusic?.Invoke(25);
        if (window.ShowDialog(owner) != DialogResult.OK) return false;
        game.State.PendingMedal = -1; return true;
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

