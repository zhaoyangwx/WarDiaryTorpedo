using Torpedo.Core;

namespace Torpedo.Desktop;

// Layout metadata only: the sea canvas draws these icons in its own frame,
// so no child-window background can obscure the water beneath them.
internal sealed class TubePanel(Simulation game, OriginalArt art) : Control
{
    private readonly bool[] compact = new bool[2];
    public void LayoutOverlay(int canvasWidth, double interfacePixelScale, bool nativeRows = false)
    {
        double scale = Math.Max(1, Math.Round(interfacePixelScale));
        int available = Math.Max(1, canvasWidth - Left - (int)(8 * scale));
        int width = 1, rowHeight = Font.Height + (int)(4 * scale);
        for (int row = 0; row < 2; row++)
        {
            int capacity = row == 0 ? game.FrontCapacity : game.RearCapacity;
            int loaded = row == 0 ? game.State.Ammunition : game.State.RearAmmunition;
            var sprite = game.Content.Sprites[row == 0 ? 231 : 330];
            int full = (int)(capacity * (sprite.Width + 3) * scale);
            compact[row] = full > available;
            int needed = compact[row] ? (int)((sprite.Width + 8) * scale) + TextRenderer.MeasureText($"{loaded}/{capacity}", Font).Width : full;
            width = Math.Max(width, needed); rowHeight = Math.Max(rowHeight, (int)((sprite.Height + 4) * scale));
        }
        if (nativeRows) rowHeight = game.Content.Sprites[231].Height + 3;
        Size = new(Math.Min(available, width), rowHeight * 2);
    }
    public void DrawOverlay(Graphics graphics, double interfacePixelScale)
    {
        var saved = graphics.Save();
        OriginalArt.Configure(graphics);
        graphics.SetClip(Bounds, System.Drawing.Drawing2D.CombineMode.Intersect);
        double scale = Math.Max(1, Math.Round(interfacePixelScale));
        int rowHeight = Height / 2;
        for (int row = 0; row < 2; row++)
        {
            var bank = row == 0 ? TubeBank.Front : TubeBank.Rear;
            int capacity = row == 0 ? game.FrontCapacity : game.RearCapacity;
            int loaded = row == 0 ? game.State.Ammunition : game.State.RearAmmunition;
            var sprite = game.Content.Sprites[row == 0 ? 231 : 330];
            int shown = compact[row] ? Math.Min(1, capacity) : capacity;
            bool ready = game.BankReady(bank);
            for (int i = 0; i < shown; i++)
            {
                int id = row == 0 ? i >= loaded ? 231 : ready ? 230 : 229
                    : i >= loaded ? 330 : ready ? 331 : 332;
                art.Draw(graphics, id, Left + (sprite.AnchorX + i * (sprite.Width + 3)) * scale,
                    Top + row * rowHeight + sprite.AnchorY * scale, scale);
            }
            if (compact[row])
                TextRenderer.DrawText(graphics, $"{loaded}/{capacity}", Font,
                    new Rectangle(Left + (int)((sprite.Width + 6) * scale), Top + row * rowHeight,
                        Math.Max(1, Width - (int)((sprite.Width + 6) * scale)), rowHeight),
                    Color.FromArgb(238, 221, 171), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        graphics.Restore(saved);
    }
}
