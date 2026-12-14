namespace Torpedo.Desktop;

internal sealed partial class TerrainEditor
{
    private readonly System.Windows.Forms.Timer panTimer = new() { Interval = 15 };
    private readonly Dictionary<Keys, long> heldPanKeys = [];
    private readonly Dictionary<Keys, long> panSteps = [];

    private void BindNavigationKeys()
    {
        panTimer.Tick += (_, _) => AdvancePan(Environment.TickCount64);
        KeyUp += (_, e) =>
        {
            if (!heldPanKeys.ContainsKey(e.KeyCode)) return;
            AdvancePan(Environment.TickCount64);
            heldPanKeys.Remove(e.KeyCode);
            panSteps.Remove(e.KeyCode);
            if (heldPanKeys.Count == 0) panTimer.Stop();
            e.Handled = true;
        };
        Deactivate += (_, _) => StopPan();
    }

    private void StopPan()
    {
        panTimer.Stop();
        heldPanKeys.Clear();
        panSteps.Clear();
    }

    private static Point Direction(Keys key) => key switch
    {
        Keys.A or Keys.Left => new(-1, 0),
        Keys.D or Keys.Right => new(1, 0),
        Keys.W or Keys.Up => new(0, -1),
        Keys.S or Keys.Down => new(0, 1),
        _ => Point.Empty
    };

    private bool NavigationKey(Keys data, long now)
    {
        if ((data & (Keys.Control | Keys.Alt)) != 0) return false;
        var key = data & Keys.KeyCode;
        if (key is Keys.Oemplus or Keys.Add or Keys.OemMinus or Keys.Subtract)
        {
            ZoomView(key is Keys.Oemplus or Keys.Add, view.Width / 2d, view.Height / 2d);
            return true;
        }
        if (Direction(key).IsEmpty) return false;
        if (heldPanKeys.TryAdd(key, now))
        {
            panSteps[key] = 0;
            AdvancePan(now);
            panTimer.Start();
        }
        return true;
    }

    private void AdvancePan(long now)
    {
        int x = 0, y = 0;
        foreach (var (key, start) in heldPanKeys)
        {
            // One step immediately, then round total held time up, not each timer tick.
            long total = Math.Max(1, (now - start + 99) / 100);
            int delta = (int)(total - panSteps[key]);
            panSteps[key] = total;
            var direction = Direction(key);
            x += direction.X * delta;
            y += direction.Y * delta;
        }
        if (x == 0 && y == 0) return;
        // One major grid cell at maximum zoom, constant screen travel at lower zooms.
        double step = 24d * Torpedo.Core.Camera.ZoomLevels[^1] / camera.Zoom;
        camera.Center = new(camera.Center.X + step * x, camera.Center.Y + step * y);
        camera.ClampToWorld(map.Width, map.Height);
        view.Invalidate();
    }

    private void ZoomView(bool closer, double x, double y)
    {
        var levels = Torpedo.Core.Camera.ZoomLevels;
        camera.SetZoom(closer ? levels.FirstOrDefault(v => v > camera.Zoom, levels[^1]) :
            levels.LastOrDefault(v => v < camera.Zoom, levels[0]), new(x, y));
        camera.ClampToWorld(map.Width, map.Height);
        view.Invalidate();
    }
}
