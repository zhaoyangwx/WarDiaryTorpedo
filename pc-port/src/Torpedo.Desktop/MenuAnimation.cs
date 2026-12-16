using System.Diagnostics;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class MenuAnimation : Control
{
    private sealed class Particle
    {
        public int Life, X, Y, Vx, Vy, Layer;
    }
    // Match the emulator's 320-line scene independently of menu hit testing.
    // Keep square pixels and extend the tiled horizon to the PC canvas aspect.
    private const int SceneHeight = 320, SceneWidth = (SceneHeight * 176 / 208 + 2) & ~3;
    private const int Waterline = SceneHeight * 5 / 8 - 1, ShipX = SceneWidth / 4;
    private readonly int skyWidth;
    private readonly OriginalArt art;
    private readonly List<Particle> particles = [];
    private readonly int[] sine = new int[360];
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 33 };
    private readonly Stopwatch watch = Stopwatch.StartNew();
    private ulong seed = 25214858656;
    private double previous;
    private int spawnClock;
    private int milliseconds;
    public MenuAnimation(OriginalArt art, int skyWidth)
    {
        this.skyWidth = skyWidth;
        this.art = art; DoubleBuffered = true; ResizeRedraw = true; TabStop = true; BackColor = Color.FromArgb(8, 21, 26);
        int velocity = 20520, position = 0;
        for (int i = 0; i < 360; i++) { int n = position / 57; position += (velocity -= n) / 57; sine[i] = n; }
        for (int i = 0; i < 80; i++) Advance(100);
        timer.Tick += (_, _) => { double now = watch.Elapsed.TotalMilliseconds; int dt = (int)Math.Clamp(now - previous, 1, 100); previous = now; Advance(dt); Invalidate(); };
        timer.Start();
    }
    private int Next()
    {
        seed = (seed * 25214903917UL + 11) & 0xFFFFFFFFFFFFUL; return unchecked((int)(seed >> 16));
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
                int angle = 170 + Next() % 21, speed = (layer == 0 ? 7 : 10) + Next() % 2;
                particles.Add(new Particle { Life = (layer == 0 ? 500 : 600) * 16, X = (ShipX + 7 - layer * 17) << 14, Y = Waterline << 14,
                    Vx = speed * sine[angle], Vy = speed * sine[(angle + 90) % 360], Layer = layer });
            }
        }
    }
    private bool operationsRoom;
    public void SetOperationsRoom(bool enabled)
    {
        if (operationsRoom == enabled) return;
        operationsRoom = enabled;
        previous = watch.Elapsed.TotalMilliseconds;
        timer.Enabled = !enabled;
        Invalidate();
    }

    public Bitmap NativeFrame()
    {
        var image = operationsRoom ? new Bitmap(176, 208) : new Bitmap(SceneWidth, SceneHeight);
        using var g = Graphics.FromImage(image);
        OriginalArt.Configure(g);
        g.Clear(Color.Black);
        if (operationsRoom)
        {
            art.Draw(g, 869, image.Width / 2, image.Height / 2, 1);
            return image;
        }
        for (int x = 0; x < SceneWidth; x += skyWidth) art.Draw(g, 890, x, Waterline, 1);
        var saved = g.Save();
        g.SetClip(new Rectangle(0, 0, SceneWidth, Waterline));
        int[] frames = [887, 886, 886, 886, 886, 886, 885, 884, 883, 882, 881, 880, 879, 878, 877, 876, 875];
        for (int layer = 0; layer < 2; layer++)
        {
            foreach (var p in particles.Where(p => p.Layer == layer).OrderBy(p => p.Life))
                art.Draw(g, frames[Math.Min(16, p.Life / (layer == 0 ? 500 : 600))], p.X >> 14, p.Y >> 14, 1);
            art.Draw(g, 889 - layer, ShipX, Waterline, 1);
        }
        g.Restore(saved);
        g.Flush();
        Reflect(image);
        return image;
    }

    private readonly int[] pixels = new int[SceneWidth * SceneHeight];
    private void Reflect(Bitmap image)
    {
        var data = image.LockBits(new Rectangle(0, 0, SceneWidth, SceneHeight),
            System.Drawing.Imaging.ImageLockMode.ReadWrite, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try
        {
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            ReflectRows();
            System.Runtime.InteropServices.Marshal.Copy(pixels, Waterline * SceneWidth,
                data.Scan0 + Waterline * data.Stride, 81 * SceneWidth);
        }
        finally { image.UnlockBits(data); }
    }

    private void ReflectRows()
    {
        int[] wave = [16,14,12,10,8,7,6,5,4,3,2,1,0,-1,-2,-3,-4,-5,-6,-6,-7,-7,-8,-8,-9,-9,-10,-10,-11,-11,-12,-12,-13,-13,-13,-14,-14,-15,-15,-15,-16,-16,-16,-15,-15,-14,-14,-13,-12,-11,-10,-9,-8,-7,-6,-5,-4,-3,-2,-1,0,2,6,10];
        // Original high-detail reflection: vary the sampled line across each strip.
        int phase = milliseconds >> 5;
        const int strip = 23;
        for (int row = 0; row <= 80;)
        {
            int height = 1 + (row >> 5);
            int stagger = ((phase & 1) * 2 + row & 2) + (((phase - 1 & 2) + (row - 1 & 2)) >> 1);
            for (int x = -(stagger << 3) - (phase & 31); x < SceneWidth; x += strip)
            {
                int offset = wave[(((1000 - x) << 3) / (row + 1) + phase) & 63];
                if (offset <= -row || offset >= row) offset = -row - 1;
                int sy = Waterline - row + 2 * offset;
                int left = Math.Max(0, x), width = Math.Min(SceneWidth, x + strip) - left;
                if (width <= 0 || sy < 0) continue;
                for (int i = 0; i < height && row + i <= 80; i++)
                    Array.Copy(pixels, (sy + i) * SceneWidth + left, pixels, (Waterline + row + i) * SceneWidth + left, width);
            }
            row += height;
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); OriginalArt.Configure(e.Graphics); using var frame = NativeFrame();
        var bounds = CanvasBounds;
        e.Graphics.DrawImage(frame, bounds, 0, 0, frame.Width, frame.Height, GraphicsUnit.Pixel);
        PaintMenu(e.Graphics, bounds);
    }
    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
}
