using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class SeaCanvas : Control
{
    public Camera Camera { get; } = new();
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Follow { get; set; } = true;
    private readonly Simulation game;
    private readonly OriginalArt art;
    private bool dragging;
    private bool middleMoved;
    private Point middleOrigin;
    private Point last;
    private List<Effect> navigationRipples = [];
    private readonly List<(Vessel Vessel, WorldPoint Screen, Depth Depth)> hullCandidates = [];
    private bool[] visibleHulls = [];
    private RegionalPlace[]? labelSource;
    private RegionalPlace[] labelPlaces = [];
    private readonly Dictionary<string, Size> labelSizes = [];
    private readonly List<Rectangle> labelBounds = [];
    private Font? labelFont;
    private int labelDpi;
    internal TubePanel? TubeOverlay;
    internal double InterfacePixelScale = 1;
    public event Action? Changed;
    public Action<int>? ZoomInterface;
    internal bool EditorMode;
    internal Action<Graphics>? EditorPaint;
    internal Action<MouseEventArgs>? EditorDown, EditorMove, EditorUp;
    public SeaCanvas(Simulation game, OriginalArt art)
    {
        this.game = game; this.art = art;
        DoubleBuffered = true; BackColor = Color.FromArgb(10, 26, 34); TabStop = true;
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Camera.Center = game.Player.Position;
        game.VisualInterest = position =>
        {
            var p = Camera.WorldToScreen(position);
            return p.X >= -128 && p.Y >= -128 && p.X <= Width + 128 && p.Y <= Height + 128;
        };
    }
    public void Recenter() { Follow = true; Camera.Width = Width; Camera.Height = Height; Camera.UpdateFollow(game, 0, true); Invalidate(); Changed?.Invoke(); }
    public void AdvanceCamera(double seconds)
    {
        Simulation.AdvanceEffects(navigationRipples, seconds, 64);
        Camera.Width = Width; Camera.Height = Height;
        if (Follow && !game.State.Paused && !game.NoticePaused) Camera.UpdateFollow(game, seconds * game.EffectiveTimeScale);
    }
    public void CenterOn(WorldPoint point) { Camera.Center = point; Invalidate(); Changed?.Invoke(); }
    public void SetWorldZoom(double zoom, Point? anchor = null)
    {
        Camera.Width = Width; Camera.Height = Height;
        var p = anchor ?? new Point(Width / 2, Height / 2);
        Camera.SetZoom(zoom, new(p.X, p.Y)); Invalidate(); Changed?.Invoke();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); var g = e.Graphics; OriginalArt.Configure(g);
        TubeOverlay?.LayoutOverlay(Width, InterfacePixelScale);
        Camera.Width = Width; Camera.Height = Height;
        Camera.ClampToWorld(game.Map.Width, game.Map.Height);
        art.EnsureMap(game.Map, game.State.RegionalPlaces);
        art.DrawMap(g, Camera.WorldToScreen(default), Camera.Zoom, ClientSize);
        if ((EditorMode || Camera.Zoom >= 2) && game.State.RegionalPlaces.Length != 0)
        {
            if (!ReferenceEquals(labelSource, game.State.RegionalPlaces))
            {
                labelSource = game.State.RegionalPlaces;
                labelPlaces = labelSource.Where(p => p.TileSprite == 0).OrderByDescending(p => p.Port).ToArray();
                labelSizes.Clear();
            }
            if (labelFont != Font || labelDpi != DeviceDpi)
            {
                labelFont = Font;
                labelDpi = DeviceDpi;
                labelSizes.Clear();
            }
            labelBounds.Clear();
            foreach (var place in labelPlaces)
            {
                var point = Camera.WorldToScreen(place.Position);
                if (!ClientRectangle.Contains((int)point.X, (int)point.Y)) continue;
                if (!labelSizes.TryGetValue(place.Name, out var size))
                {
                    size = TextRenderer.MeasureText(g, place.Name, Font, Size.Empty, TextFormatFlags.NoPrefix);
                    labelSizes.Add(place.Name, size);
                }
                var bounds = new Rectangle(new Point((int)point.X + 6, (int)point.Y - Font.Height), size);
                if (bounds.Right > Width) bounds.X = Math.Max(0, (int)point.X - size.Width - 6);
                if (labelBounds.Any(label => label.IntersectsWith(bounds))) continue;
                TextRenderer.DrawText(g, place.Name, Font, bounds.Location, place.Port ? Color.Gold : Color.Bisque,
                    Color.FromArgb(14, 30, 38), TextFormatFlags.NoPrefix);
                labelBounds.Add(bounds);
            }
        }
        foreach (var runtime in game.State.Events.Where(ev => ev.Exists && ev.Enabled))
        {
            var ev = runtime.Definition;
            var point = Camera.WorldToScreen(ev.Position);
            if (ev.Type == 11) art.Draw(g, 73, point.X, point.Y, Camera.Zoom);
            if (ev.Type == 2 && ev.Parameters.FirstOrDefault() == 2 && ev.Parameters.Length >= 3)
            {
                int sprite = ev.Parameters[1] * 256 + ev.Parameters[2];
                art.Draw(g, sprite, point.X, point.Y, Camera.Zoom);
            }
            if (ev.Type == 11 ? runtime.RadioGenerated : (ev.Flags & 32) != 0)
            {
                DrawBrackets(g, point, ev.Type == 11 ? Color.Red : Color.White);
            }
        }
        var state = game.State;
        if (state.RadioTask is RadioTask task)
        {
            var point = Camera.WorldToScreen(task.Position);
            if (task.ShipId < 0 && task.MineIds.Count == 0) art.Draw(g, task.Sprite, point.X, point.Y, Camera.Zoom);
            if (task.MineIds.Count == 0) DrawBrackets(g, point, Color.White);
        }
        DrawVisibleVessels(g);
            // The hull can be culled while its aiming geometry still crosses
            // the viewport. Render the guide independently of hull visibility.
            if (game.Player.Active && game.Player.Health > 0 && game.AimGuideVisible)
            {
                var p = Camera.WorldToScreen(game.Player.Position);
                using var pen = new Pen(Color.Red, (float)Math.Max(Camera.Zoom, DeviceDpi / 96d));
                double angle = game.AttackHeading;
                var dir = Simulation.PreciseDirection(angle);
                var muzzle = Camera.WorldToScreen(game.LaunchPosition);
                if (game.SelectedBank != TubeBank.Unavailable)
                    g.DrawLine(pen, (float)muzzle.X, (float)muzzle.Y, (float)(muzzle.X + dir.X * game.AimRange * Camera.Zoom), (float)(muzzle.Y + dir.Y * game.AimRange * .75 * Camera.Zoom));
                else
                {
                    using var dot = new SolidBrush(Color.Red);
                    g.FillRectangle(dot, (float)(p.X + dir.X * game.AimRange * Camera.Zoom), (float)(p.Y + dir.Y * game.AimRange * .75 * Camera.Zoom), pen.Width * 2, pen.Width * 2);
                }
            }
        foreach (var plane in state.AirRaids)
        {
            var p = Camera.WorldToScreen(plane.Position); int direction = ((int)plane.Heading + 22) % 360 / 45;
            art.Draw(g, 200 + direction, p.X, p.Y, Camera.Zoom);
            art.Draw(g, 192 + direction, p.X, p.Y - 15 * Camera.Zoom, Camera.Zoom);
        }
        void DrawEffects(List<Effect> effects)
        {
            foreach (var effect in effects)
            {
                var p = Camera.WorldToScreen(effect.Position);
                art.DrawAnimation(g, effect, p, Camera.Zoom, ClientRectangle);
            }
        }
        DrawEffects(state.Wakes); DrawEffects(state.Effects); DrawEffects(navigationRipples);
        int[] smokeFrames = [222, 222, 221, 220, 219, 96];
        foreach (var particle in state.Smoke)
        {
            var point = Camera.WorldToScreen(new(particle.X >> 14, particle.Y >> 14));
            int sprite = smokeFrames[Math.Clamp(particle.Life / 500, 0, 5)];
            var region = game.Content.Sprites[sprite];
            if (point.X + (region.Width - region.AnchorX) * Camera.Zoom < 0 || point.X - region.AnchorX * Camera.Zoom > Width ||
                point.Y + (region.Height - region.AnchorY) * Camera.Zoom < 0 || point.Y - region.AnchorY * Camera.Zoom > Height) continue;
            art.Draw(g, sprite, point.X, point.Y, Camera.Zoom);
        }
        DrawAttackSectors(g);
        DrawOverlays(g);
        int px = Math.Max(8, (int)Math.Round(12 * DeviceDpi / 96f));
        using var background = new SolidBrush(Color.FromArgb(205, 10, 24, 32));
        bool wideTubes = TubeOverlay != null && Width - TubeOverlay.Right < 220 * DeviceDpi / 96f;
        int textLeft = wideTubes ? px : TubeOverlay?.Right + px ?? px;
        int textTop = wideTubes ? TubeOverlay!.Bottom + px : px;
        var message = new Rectangle(textLeft, textTop, Math.Max(1, Width - textLeft - px), Font.Height + px);
        g.FillRectangle(background, message);
        string status = state.Completed ? "任务完成" : state.Failed ? "任务失败" : state.Paused ? "已暂停" : "航行中";
        TextRenderer.DrawText(g, $"{status}   {Camera.Zoom:0.#}×   {(Follow ? "自动取景" : "自由观察")}   {game.EffectiveTimeScale:0}× 时间{(game.AutomaticFastForward ? "（自动快进）" : "")}", Font, message, Color.FromArgb(238, 221, 181), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        if (state.EncounterFlashSeconds > 0 && (int)(state.Seconds * 1000 / 256) % 2 == 1)
        {
            using var alert = new Pen(Color.Red, Math.Max(1, DeviceDpi / 96f));
            g.DrawRectangle(alert, 1, 1, Math.Max(1, Width - 3), Math.Max(1, Height - 3));
            TextRenderer.DrawText(g, "遇敌", Font, new Point(Math.Max(px, Width - px - Font.Height * 3), px), Color.OrangeRed);
        }
        var tip = new Rectangle(textLeft, textTop + px + Font.Height, Math.Max(1, Width - textLeft - px), Font.Height + px);
        g.FillRectangle(background, tip);
        string controls = state.Paused || game.NoticePaused ? "暂停查看 · 中键移动视野 · 滚轮缩放 · 小地图定位" : state.Realistic && state.AttackMode ? "鼠标跟随瞄准 · 左键发射 · 右键关闭瞄准器" : state.Realistic ? "左键航向 · 右键打开手动瞄准器" : "自动瞄准 · 左键航向 · 5 / 空格发射";
        TextRenderer.DrawText(g, controls + " · 中键拖动 · Home 回艇", Font, tip, Color.WhiteSmoke, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        TubeOverlay?.DrawOverlay(g, InterfacePixelScale);
        DrawOffscreenMarkers(g);
        EditorPaint?.Invoke(g);
    }
    private void DrawVisibleVessels(Graphics graphics)
    {
        double zoom = Camera.Zoom;
        Rectangle viewport = ClientRectangle;
        var loose = Rectangle.Inflate(viewport, (int)Math.Ceiling(art.VesselCullRadius * zoom),
            (int)Math.Ceiling(art.VesselCullRadius * zoom));
        hullCandidates.Clear();
        var state = game.State;
        foreach (var vessel in state.Vessels)
        {
            if (!vessel.Active || vessel.Health <= 0 && vessel.SinkingRemaining <= 0) continue;
            var point = Camera.WorldToScreen(vessel.Position);
            if (point.X < loose.Left || point.X > loose.Right || point.Y < loose.Top || point.Y > loose.Bottom) continue;
            hullCandidates.Add((vessel, point, vessel.Id == 0 ? state.Depth : Depth.Surface));
        }
        if (visibleHulls.Length < hullCandidates.Count) Array.Resize(ref visibleHulls, hullCandidates.Count * 2);
        void Prepare(int index)
        {
            var item = hullCandidates[index];
            visibleHulls[index] = art.VesselBounds(item.Vessel, item.Screen, zoom, item.Depth).IntersectsWith(viewport);
        }
        // Projection and hull geometry are CPU-only; WinForms/GDI drawing and
        // compositing stay on the UI thread in original back-to-front order.
        if (hullCandidates.Count >= 96 && Environment.ProcessorCount > 1)
            Parallel.For(0, hullCandidates.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 4) }, Prepare);
        else
            for (int i = 0; i < hullCandidates.Count; i++) Prepare(i);
        foreach (var item in hullCandidates.Where((_, i) => visibleHulls[i]).OrderBy(item => item.Vessel.Position.Y))
        {
            art.DrawVessel(graphics, item.Vessel, item.Screen, zoom, item.Depth);
            if (item.Vessel.Health > 0) DrawHealth(graphics, item.Vessel, item.Screen);
        }
    }
    private void DrawOffscreenMarkers(Graphics g)
    {
        double range = game.State.Submarine.OffscreenMarkerRange;
        if (range <= 0) return;
        double scale = 2 * Math.Max(1, Math.Round(InterfacePixelScale)), padding = 2 * scale;
        double margin = art.VesselCullRadius * Camera.Zoom;
        foreach (var vessel in game.State.Vessels)
        {
            if (vessel.Id == 0 || !vessel.Active || vessel.Health <= 0) continue;
            double dx = vessel.Position.X - game.Player.Position.X, dy = vessel.Position.Y - game.Player.Position.Y;
            if (dx * dx + dy * dy > range * range) continue;
            var point = Camera.WorldToScreen(vessel.Position);
            if (point.X >= -margin && point.X <= Width + margin && point.Y >= -margin && point.Y <= Height + margin &&
                art.VesselBounds(vessel, point, Camera.Zoom).IntersectsWith(ClientRectangle)) continue;
            int id = Simulation.ContactSprite(vessel.Type); var sprite = game.Content.Sprites[id];
            double left = padding + sprite.AnchorX * scale, right = Width - padding - (sprite.Width - sprite.AnchorX) * scale;
            double top = padding + sprite.AnchorY * scale, bottom = Height - padding - (sprite.Height - sprite.AnchorY) * scale;
            if (right < left || bottom < top) continue;
            art.Draw(g, id, Math.Clamp(point.X, left, right), Math.Clamp(point.Y, top, bottom), scale);
        }
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e); Focus();
        if (EditorMode && e.Button != MouseButtons.Middle) { EditorDown?.Invoke(e); return; }
        if (e.Button == MouseButtons.Middle) { dragging = true; middleMoved = false; middleOrigin = last = e.Location; Capture = true; return; }
        var target = Camera.ScreenToWorld(new(e.X, e.Y));
        if (e.Button == MouseButtons.Left)
        {
            if (game.State.Realistic && game.State.AttackMode)
            {
                game.Execute(new(CommandKind.Aim, MouseBearing(target)));
                game.Execute(new(CommandKind.Fire));
            }
            else NavigateOrTurn(target);
        }
        if (e.Button == MouseButtons.Right && game.State.Realistic) game.Execute(new(CommandKind.AttackMode));
        Invalidate(); Changed?.Invoke();
    }
    private double MouseBearing(WorldPoint point) => Simulation.Normalize(Math.Atan2(point.Y - game.Player.Position.Y, point.X - game.Player.Position.X) * 180 / Math.PI);
    public void NavigateOrTurn(WorldPoint target)
    {
        if (game.State.Paused || game.NoticePaused) { CenterOn(target); return; }
        if (game.State.NavigationMode == NavigationMode.Target)
        {
            navigationRipples.Add(new(target, 0, 16, .75));
            game.NavigateTo(target);
        }
        else game.Execute(new(CommandKind.Heading, MouseBearing(target)));
        Changed?.Invoke(); Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (EditorMode && !dragging) { EditorMove?.Invoke(e); return; }
        if (!dragging)
        {
            if (game.State.Realistic && game.State.AttackMode)
            {
                var point = Camera.ScreenToWorld(new(e.X, e.Y));
                game.Execute(new(CommandKind.Aim, MouseBearing(point)));
                // Mouse events can arrive at 1000 Hz. The frame timer paints
                // the latest angle; do not refresh every native UI control
                // and the minimap for every input sample.
            }
            return;
        }
        if (!middleMoved)
        {
            if (Math.Abs(e.X - middleOrigin.X) < SystemInformation.DragSize.Width / 2 && Math.Abs(e.Y - middleOrigin.Y) < SystemInformation.DragSize.Height / 2) return;
            middleMoved = true; Follow = false;
        }
        Camera.Center = new(Camera.Center.X - (e.X - last.X) / Camera.Zoom, Camera.Center.Y - (e.Y - last.Y) / (Camera.Zoom * .75));
        last = e.Location; Invalidate(); Changed?.Invoke();
    }
    private void DrawAttackSectors(Graphics g)
    {
        if (!game.AimGuideVisible) return;
        double range = game.AimRange * Camera.Zoom;
        foreach (var bank in new[] { TubeBank.Front, TubeBank.Rear })
        {
            double half = (game.State.Realistic ? bank == TubeBank.Front ? game.State.Submarine.FrontArc : game.State.Submarine.RearArc : game.State.Submarine.AutomaticAimAngle);
            int ammo = bank == TubeBank.Front ? game.State.Ammunition : game.State.RearAmmunition;
            if (ammo == 0) continue;
            double angle = game.Player.Heading + (bank == TubeBank.Rear ? 180 : 0);
            var hull = Simulation.Direction(game.Player.Heading);
            double offset = OriginalTables.SegmentCounts[game.Player.Type] * 2 * (bank == TubeBank.Rear ? -1 : 1);
            var position = Camera.WorldToScreen(new(game.Player.Position.X + hull.X * offset, game.Player.Position.Y + hull.Y * offset));
            using var pen = new Pen(game.SelectedBank == bank ? Color.FromArgb(254, 254, 254) : Color.FromArgb(153, 153, 153), (float)Math.Max(Camera.Zoom, DeviceDpi / 96d));
            pen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dot;
            foreach (int sign in new[] { -1, 1 })
            {
                var d = Simulation.PreciseDirection(angle + sign * half);
                g.DrawLine(pen, (float)(position.X + d.X * range / 16), (float)(position.Y + d.Y * range * .75 / 16), (float)(position.X + d.X * range), (float)(position.Y + d.Y * range * .75));
            }
            g.DrawArc(pen, (float)(position.X - range), (float)(position.Y - range * .75), (float)(range * 2), (float)(range * 1.5), (float)(angle - half), (float)(half * 2));
        }
    }
    private void DrawBrackets(Graphics g, WorldPoint point, Color color)
    {
        float scale = (float)Math.Max(1, Camera.Zoom), radius = 8 * scale, arm = 3 * scale;
        using var pen = new Pen(color, scale);
        foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 })
        {
            float px = (float)point.X + x * radius, py = (float)point.Y + y * radius;
            g.DrawLine(pen, px, py, px - x * arm, py);
            g.DrawLine(pen, px, py, px, py - y * arm);
        }
    }
    private void DrawHealth(Graphics g, Vessel vessel, WorldPoint p)
    {
        double zoom = Camera.Zoom;
        int type = OriginalTables.TypeMap[vessel.Type];
        double maximum = vessel.Id == 0 ? game.State.Submarine.MaximumHealth : OriginalTables.Health[type];
        // a.c(Graphics,byte): seven pixels at the native baseline, but
        // strengthened mission ships may extend beyond that baseline.
        // Bound only offscreen geometry, not the visible health ratio.
        double visibleLimit = Math.Max(7, (Width + Math.Abs(p.X) + 100) / zoom);
        double fillPixels = Math.Min(visibleLimit, Math.Max(1, Math.Floor(vessel.Health * 7 / maximum)));
        double barPixels = Math.Max(7, fillPixels);
        float x = (float)(p.X + 5 * zoom), y = (float)(p.Y - 13 * zoom - Math.Abs(Simulation.Direction(vessel.Heading).Y) * OriginalTables.SegmentCounts[type] * 1.5 * zoom);
        using var bg = new SolidBrush(Color.FromArgb(0, 0, 1));
        using var hp = new SolidBrush(vessel.Health < Math.Floor(maximum / 4) ? Color.Red : vessel.Health < Math.Floor(maximum / 2) ? Color.Yellow : Color.Lime);
        g.FillRectangle(bg, x - (float)zoom, y - (float)zoom, (float)((barPixels + 2) * zoom), (float)(5 * zoom));
        g.FillRectangle(hp, x, y, (float)(fillPixels * zoom), (float)(3 * zoom));
        int marker = vessel.Id == 0 ? 163 : Simulation.ContactSprite(vessel.Type);
        art.Draw(g, marker, x - 4 * zoom, y + zoom, zoom);
        if (!vessel.Friendly && vessel.TargetId >= 0 && (int)(game.State.Seconds * 1000 / 256) % 2 == 1)
        {
            using var border = new Pen(Color.Red, Math.Max(1, (float)zoom));
            g.DrawRectangle(border, x - (float)(8 * zoom), y - (float)(2 * zoom), (float)((barPixels + 10) * zoom), (float)(6 * zoom));
        }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (EditorMode && e.Button != MouseButtons.Middle) { EditorUp?.Invoke(e); return; }
        if (e.Button == MouseButtons.Middle && dragging)
        {
            bool recenter = !middleMoved; dragging = false; Capture = false;
            if (recenter) Recenter();
        }
    }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) dragging = false; }
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if ((ModifierKeys & Keys.Control) != 0) { ZoomInterface?.Invoke(e.Delta); return; }
        var steps = Camera.ZoomLevels;
        double next = e.Delta > 0 ? steps.FirstOrDefault(v => v > Camera.Zoom, steps[^1]) : steps.LastOrDefault(v => v < Camera.Zoom, steps[0]);
        SetWorldZoom(next, e.Location);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            game.VisualInterest = null;
            foreach (var pen in overlayPens.Values) pen.Dispose();
            foreach (var path in overlayPaths.Values) path.Dispose();
        }
        base.Dispose(disposing);
    }
}



