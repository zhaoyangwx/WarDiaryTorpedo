using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed class NoticeBanner : Control
{
    private readonly Simulation game;
    private readonly OriginalArt art;
    private readonly Button yes;
    private readonly Button no;
    private string renderedState = "";
    public NoticeBanner(Simulation game, OriginalArt art)
    {
        this.game = game; this.art = art;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        yes = new OriginalButton(art) { Text = "确认", AutoSize = false };
        no = new OriginalButton(art) { Text = "继续航行", AutoSize = false };
        Controls.AddRange([yes, no]);
        yes.Click += (_, _) => Confirm(true); no.Click += (_, _) => Confirm(false);
    }
    private void Confirm(bool accepted) { game.Execute(new(CommandKind.ConfirmNotice, accepted ? 1 : 0)); Synchronize(); }
    public void Synchronize()
    {
        bool show = game.State.Notices.Count > 0;
        if (Visible != show) { Visible = show; if (show) BringToFront(); }
        bool choice = game.State.Notices.FirstOrDefault()?.RequiresChoice == true;
        yes.Text = choice ? "返回基地" : "确认"; no.Visible = choice;
        int scale = Math.Max(1, DeviceDpi / 96);
        yes.SetBounds(Math.Max(8, Width / 2 - (choice ? 145 : 65) * scale), Math.Max(0, Height - 42 * scale), 130 * scale, 32 * scale);
        no.SetBounds(Width / 2 + 10 * scale, Math.Max(0, Height - 42 * scale), 130 * scale, 32 * scale);
        string next = (game.State.Notices.FirstOrDefault()?.Text ?? "") + ":" + game.State.NoticeMode + ":" +
            (game.State.NoticeMode == NoticeMode.Timed ? Math.Ceiling(game.State.NoticeRemaining * 10) : 0);
        if (Visible && next != renderedState) { renderedState = next; Invalidate(); }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); OriginalArt.Configure(e.Graphics);
        using var background = new SolidBrush(Color.FromArgb(10, 30, 38)); e.Graphics.FillRectangle(background, ClientRectangle);
        int scale = Math.Max(1, DeviceDpi / 96);
        for (int x = 0; x < Width; x += 8 * scale) { art.Draw(e.Graphics, 830, x, 0, scale); art.Draw(e.Graphics, 831, x, Height - 8 * scale, scale); }
        string text = game.State.Notices.FirstOrDefault()?.Text ?? "";
        string footer = game.State.NoticeMode == NoticeMode.OriginalPause ? "点击 / 5 / 空格确认后继续" : $"{Math.Max(0, game.State.NoticeRemaining):0.0} 秒后关闭 · 点击关闭";
        TextRenderer.DrawText(e.Graphics, text, Font, new Rectangle(12 * scale, 14 * scale, Math.Max(1, Width - 24 * scale), Math.Max(1, Height - 84 * scale)), Color.WhiteSmoke, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(e.Graphics, footer, Font, new Rectangle(12 * scale, Height - 68 * scale, Math.Max(1, Width - 24 * scale), Font.Height + 4), Color.FromArgb(240, 206, 133));
    }
    protected override void OnClick(EventArgs e) { base.OnClick(e); if (game.State.Notices.FirstOrDefault()?.RequiresChoice != true) Confirm(true); }
}
