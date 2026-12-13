using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed class InstrumentDashboard(Simulation game, OriginalArt art) : Control
{
    private readonly SolidBrush background = new(Color.FromArgb(20, 38, 44));
    private Bitmap? cockpitBuffer;
    protected override void OnCreateControl() { DoubleBuffered = true; SetStyle(ControlStyles.ResizeRedraw, true); base.OnCreateControl(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); var g = e.Graphics; OriginalArt.Configure(g);
        g.FillRectangle(background, ClientRectangle);
        cockpitBuffer ??= new Bitmap(176, 52, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var cg = Graphics.FromImage(cockpitBuffer))
        {
            cg.Clear(Color.Transparent);
            art.PaintCockpit(cg, game);
        }
        int scale = Math.Max(1, (Height - 8) / 52), width = 176 * scale;
        int x = (Width - width) / 2, y = (Height - 52 * scale) / 2;
        g.DrawImage(cockpitBuffer, new Rectangle(x, y, width, 52 * scale), 0, 0, 176, 52, GraphicsUnit.Pixel);
        int padding = Math.Max(6, DeviceDpi / 96 * 8);
        string left = $"{game.PlayerName}\n航速  {game.Player.Speed:0.00} 节\n航向  {Simulation.Normalize(game.Player.Heading + 90):000.0}°";
        string right = $"{new[] { "水面航行", "潜望深度", "深潜" }[(int)game.State.Depth]}\n耐久  {game.Player.Health:0.##} / {game.State.Submarine.MaximumHealth:0.##}\n鱼雷  前 {game.State.Ammunition}/{game.FrontCapacity} · 后 {game.State.RearAmmunition}/{game.RearCapacity}";
        int side = Math.Max(1, x - padding * 2);
        TextRenderer.DrawText(g, left, Font, new Rectangle(padding, padding, side, Height - padding), Color.FromArgb(232, 219, 184), TextFormatFlags.WordBreak);
        TextRenderer.DrawText(g, right, Font, new Rectangle(x + width + padding, padding, Math.Max(1, Width - x - width - padding * 2), Height - padding), Color.WhiteSmoke, TextFormatFlags.WordBreak);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Right && game.State.Realistic) game.Execute(new(CommandKind.AttackMode));
        if (e.Button == MouseButtons.Left && game.State.Realistic && game.State.AttackMode) game.Execute(new(CommandKind.Fire));
        Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!game.State.Realistic || !game.State.AttackMode) return;
        int scale = Math.Max(1, (Height - 8) / 52), x = (Width - 176 * scale) / 2;
        if (e.X < x + 41 * scale || e.X > x + 135 * scale) return;
        double offset = (e.X - x - 88 * scale) * 70d / (94 * scale);
        game.Execute(new(CommandKind.Aim, game.Player.Heading + (game.SelectedBank == TubeBank.Rear ? 180 : 0) + offset));
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            cockpitBuffer?.Dispose();
            background.Dispose();
        }
        base.Dispose(disposing);
    }
}
