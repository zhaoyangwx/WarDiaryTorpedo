using System.Diagnostics;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed class MenuAnimation : Control
{
    private sealed class Particle
    {
        public int Life, X, Y, Vx, Vy, Layer;
    }
    private readonly OriginalArt art;
    private readonly List<Particle> particles = [];
    private readonly int[] sine = new int[360];
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 33 };
    private readonly Stopwatch watch = Stopwatch.StartNew();
    private ulong seed = 25214858656;
    private double previous;
    private int spawnClock;
    private int milliseconds;
    public MenuAnimation(OriginalArt art)
    {
        this.art = art; DoubleBuffered = true; BackColor = Color.Black;
        int velocity = 20520, position = 0;
        for (int i = 0; i < 360; i++) { int n = position / 57; position += (velocity -= n) / 57; sine[i] = n; }
        for (int i = 0; i < 80; i++) Advance(100);
        timer.Tick += (_, _) => { double now = watch.Elapsed.TotalMilliseconds; int dt = (int)Math.Clamp(now - previous, 1, 100); previous = now; Advance(dt); Invalidate(); };
        timer.Start();
    }
    private int Next()
    {
        seed = (seed * 25214903917UL + 11) & 0xFFFFFFFFFFFFUL; return (int)(seed >> 17);
    }
    public void Advance(int dt)
    {
        milliseconds += dt; spawnClock += dt;
        foreach (var p in particles)
        {
            p.Life -= dt;
            p.Vx -= p.Vx * 5 * dt >> 14; p.Vy -= p.Vy * 5 * dt >> 14;
            p.Vx += dt; p.Vy -= dt;
            p.X += p.Vx * dt >> 4; p.Y += p.Vy * dt >> 4;
        }
        particles.RemoveAll(p => p.Life <= 0);
        while (spawnClock >= 500)
        {
            spawnClock -= 500;
            for (int layer = 0; layer < 2; layer++)
            {
                int angle = 170 + Next() % 41 - 20, speed = new[] { 7, 10 }[layer] + Next() % 2;
                particles.Add(new Particle { Life = (layer == 0 ? 500 : 600) * 16, X = (44 + 7 - layer * 17) << 14, Y = 130 << 14,
                    Vx = speed * sine[angle], Vy = speed * sine[(angle + 90) % 360], Layer = layer });
            }
        }
    }
    public Bitmap NativeFrame()
    {
        var image = new Bitmap(176, 208); using var g = Graphics.FromImage(image); OriginalArt.Configure(g); g.Clear(Color.Black);
        art.Draw(g, 890, 0, 130, 1);
        var saved = g.Save(); g.SetClip(new Rectangle(0, 0, 176, 130));
        int[] frames = [887, 886, 886, 886, 886, 886, 885, 884, 883, 882, 881, 880, 879, 878, 877, 876, 875];
        for (int layer = 0; layer < 2; layer++)
        {
            foreach (var p in particles.Where(p => p.Layer == layer).OrderBy(p => p.Life))
                art.Draw(g, frames[Math.Min(16, p.Life / (layer == 0 ? 500 : 600))], p.X >> 14, p.Y >> 14, 1);
            art.Draw(g, 889 - layer, 44, 130, 1);
        }
        g.Restore(saved);
        using var source = new Bitmap(image);
        int[] wave = [16,14,12,10,8,7,6,5,4,3,2,1,0,-1,-2,-3,-4,-5,-6,-6,-7,-7,-8,-8,-9,-9,-10,-10,-11,-11,-12,-12,-13,-13,-13,-14,-14,-15,-15,-15,-16,-16,-16,-15,-15,-14,-14,-13,-12,-11,-10,-9,-8,-7,-6,-5,-4,-3,-2,-1,0,2,6,10];
        for (int row = 0; row < 78;)
        {
            int height = Math.Min(1 + (row >> 5), 78 - row);
            int offset = wave[(8000 / (row + 1) + (milliseconds >> 5)) & 63];
            if (offset < -row || offset > row) offset = -row;
            int sy = Math.Clamp(130 - row + (offset >> 1) + offset, 0, 208 - height);
            g.DrawImage(source, new Rectangle(0, 130 + row, 176, height), 0, sy, 176, height, GraphicsUnit.Pixel);
            row += height;
        }
        return image;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); OriginalArt.Configure(e.Graphics); using var frame = NativeFrame();
        int scale = Math.Max(1, Math.Min(Width / 176, Height / 208));
        e.Graphics.DrawImage(frame, new Rectangle((Width - 176 * scale) / 2, (Height - 208 * scale) / 2, 176 * scale, 208 * scale), 0, 0, 176, 208, GraphicsUnit.Pixel);
    }
    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
}
