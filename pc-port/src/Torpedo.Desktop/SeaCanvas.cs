using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class SeaCanvas : SeaCanvasBase
{
    private readonly Simulation game;
    private readonly OriginalArt art;
    private bool dragging;
    private bool middleMoved;
    private Point middleOrigin;
    private Point last;
    internal readonly List<Effect> navigationRipples = [];
    private readonly List<(Vessel Vessel, WorldPoint Screen, Depth Depth)> hullCandidates = [];
    private readonly List<(Vessel Vessel, WorldPoint Screen, Depth Depth)> visibleVessels = [];
    private bool[] visibleHulls = [];
    private RegionalPlace[]? labelSource;
    private RegionalPlace[] labelPlaces = [];
    private readonly Dictionary<string, Size> labelSizes = [];
    private readonly Dictionary<(string Name, bool Port), Bitmap> labelBitmaps = [];
    private readonly List<Rectangle> labelBounds = [];
    private Font? labelFont;
    private int labelDpi;
    private Bitmap? hudStatusBitmap;
    private string? hudStatusText;
    private Size hudStatusSize;
    private Bitmap? hudTipBitmap;
    private string? hudTipText;
    private Size hudTipSize;
    private Font? hudFont;
    private int hudDpi;
    private readonly SolidBrush hudBgBrush = new(Color.FromArgb(205, 10, 24, 32));
    private readonly SolidBrush aimDotBrush = new(Color.Red);
    private readonly SolidBrush healthBgBrush = new(Color.FromArgb(0, 0, 1));
    private readonly SolidBrush hpRedBrush = new(Color.Red);
    private readonly SolidBrush hpYellowBrush = new(Color.Yellow);
    private readonly SolidBrush hpLimeBrush = new(Color.Lime);
    private readonly Dictionary<(Color Color, float Width, System.Drawing.Drawing2D.DashStyle Dash), Pen> cachedPens = [];
    private readonly System.Diagnostics.Stopwatch fpsWatch = System.Diagnostics.Stopwatch.StartNew();
    private int fpsFrames;
    private double currentFps;
    internal TubePanel? TubeOverlay;
    internal double InterfacePixelScale = 1;
    internal bool ShowCockpitOverlay;
    internal bool ReplayMode;
    internal bool NativeContactMarkers;
    private Bitmap? cockpitOverlayBitmap;
    public event Action? Changed;
    public Action<int>? ZoomInterface;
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
    public override void Recenter() { Follow = true; Camera.Width = Width; Camera.Height = Height; Camera.UpdateFollow(game, 0, true); Invalidate(); Changed?.Invoke(); }
    public void AdvanceCamera(double seconds)
    {
        Simulation.AdvanceEffects(navigationRipples, seconds, 64);
        Camera.Width = Width; Camera.Height = Height;
        if (Follow && !game.State.Paused && !game.NoticePaused) Camera.UpdateFollow(game, seconds * game.EffectiveTimeScale);
    }
    private Pen GetPen(Color color, float width, System.Drawing.Drawing2D.DashStyle dash = System.Drawing.Drawing2D.DashStyle.Solid)
    {
        var key = (color, width, dash);
        if (!cachedPens.TryGetValue(key, out var pen))
        {
            pen = new Pen(color, width);
            if (dash != System.Drawing.Drawing2D.DashStyle.Solid) pen.DashStyle = dash;
            cachedPens.Add(key, pen);
        }
        return pen;
    }

    private static void DrawHudBanner(Graphics g, ref Bitmap? cached, ref string? cachedText, ref Size cachedSize,
        string text, Rectangle bounds, Font font, Color foreColor, SolidBrush bgBrush, TextFormatFlags flags)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        if (cached == null || cachedText != text || cachedSize != bounds.Size)
        {
            cached?.Dispose();
            cached = new Bitmap(bounds.Width, bounds.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using var target = Graphics.FromImage(cached);
            target.Clear(bgBrush.Color);
            TextRenderer.DrawText(target, text, font, new Rectangle(0, 0, bounds.Width, bounds.Height), foreColor, flags);
            cachedText = text;
            cachedSize = bounds.Size;
        }
        g.DrawImageUnscaled(cached, bounds.Location);
    }
    public override void CenterOn(WorldPoint point) { Camera.Center = point; Invalidate(); Changed?.Invoke(); }
    public void SetWorldZoom(double zoom, Point? anchor = null)
    {
        Camera.Width = Width; Camera.Height = Height;
        double oldZoom = Camera.Zoom;
        var p = anchor ?? new Point(Width / 2, Height / 2);
        Camera.SelectScale(game.Map, zoom, new(p.X, p.Y));
        if (Follow && (Camera.IsFit || zoom > oldZoom)) Camera.UpdateFollow(game, 0, true);
        Invalidate(); Changed?.Invoke();
    }
    internal void RenderReplay(Graphics graphics) => OnPaint(new PaintEventArgs(graphics, ClientRectangle));
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); var g = e.Graphics; OriginalArt.Configure(g);
        TubeOverlay?.LayoutOverlay(Width, InterfacePixelScale, NativeContactMarkers);
        Camera.Width = Width; Camera.Height = Height;
        Camera.Constrain(game.Map);
        art.EnsureMap(game.Map, game.State.RegionalPlaces);
        art.DrawChart(g, Camera, game.Map, ClientSize);
        if ((EditorMode && Camera.Zoom >= .5 || Camera.Zoom >= 2) && game.State.RegionalPlaces.Length != 0)
        {
            if (!ReferenceEquals(labelSource, game.State.RegionalPlaces))
            {
                labelSource = game.State.RegionalPlaces;
                labelPlaces = labelSource.Where(p => p.TileSprite == 0).OrderByDescending(p => p.Port).ToArray();
                labelSizes.Clear();
                foreach (var bmp in labelBitmaps.Values) bmp.Dispose();
                labelBitmaps.Clear();
            }
            if (labelFont != Font || labelDpi != DeviceDpi)
            {
                labelFont = Font;
                labelDpi = DeviceDpi;
                labelSizes.Clear();
                foreach (var bmp in labelBitmaps.Values) bmp.Dispose();
                labelBitmaps.Clear();
            }
            var topLeft = Camera.ScreenToWorld(new(-300, -100));
            var bottomRight = Camera.ScreenToWorld(new(Width + 100, Height + 100));
            double minWX = topLeft.X, maxWX = bottomRight.X, minWY = topLeft.Y, maxWY = bottomRight.Y;
            double zoom = Camera.Zoom;
            labelBounds.Clear();
            foreach (var place in labelPlaces)
            {
                if (!Camera.Wrapping && (place.Position.X < minWX || place.Position.X > maxWX) ||
                    place.Position.Y < minWY || place.Position.Y > maxWY) continue;
                var point = Camera.WorldToScreen(place.Position);
                if (!labelSizes.TryGetValue(place.Name, out var size))
                {
                    size = TextRenderer.MeasureText(g, place.Name, Font, Size.Empty, TextFormatFlags.NoPrefix);
                    labelSizes.Add(place.Name, size);
                }
                var bounds = new Rectangle(new Point((int)Math.Round(point.X) + 6, (int)Math.Round(point.Y) - Font.Height), size);
                if (bounds.Right <= 0 || bounds.Left >= Width || bounds.Bottom <= 0 || bounds.Top >= Height) continue;
                var worldRect = new Rectangle((int)Math.Round(place.Position.X * zoom) + 6, (int)Math.Round(place.Position.Y * zoom * .75) - Font.Height, size.Width, size.Height);
                bool overlaps = false;
                for (int i = 0; i < labelBounds.Count; i++)
                    if (labelBounds[i].IntersectsWith(worldRect)) { overlaps = true; break; }
                if (overlaps) continue;
                var bmpKey = (place.Name, place.Port);
                if (!labelBitmaps.TryGetValue(bmpKey, out var bmp))
                {
                    if (labelBitmaps.Count >= 512)
                    {
                        foreach (var old in labelBitmaps.Values) old.Dispose();
                        labelBitmaps.Clear();
                    }
                    bmp = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    using (var target = Graphics.FromImage(bmp))
                    {
                        target.Clear(Color.FromArgb(14, 30, 38));
                        TextRenderer.DrawText(target, place.Name, Font, Point.Empty,
                            place.Port ? Color.Gold : Color.Bisque, Color.FromArgb(14, 30, 38), TextFormatFlags.NoPrefix);
                    }
                    labelBitmaps.Add(bmpKey, bmp);
                }
                g.DrawImageUnscaled(bmp, bounds.Location);
                labelBounds.Add(worldRect);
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
                var pen = GetPen(Color.Red, (float)Math.Max(Camera.Zoom, DeviceDpi / 96d));
                double angle = game.AttackHeading;
                var dir = Simulation.PreciseDirection(angle);
                var muzzle = Camera.WorldToScreen(game.LaunchPosition);
                if (game.SelectedBank != TubeBank.Unavailable)
                    g.DrawLine(pen, (float)muzzle.X, (float)muzzle.Y, (float)(muzzle.X + dir.X * game.AimRange * Camera.Zoom), (float)(muzzle.Y + dir.Y * game.AimRange * .75 * Camera.Zoom));
                else
                    g.FillRectangle(aimDotBrush, (float)(p.X + dir.X * game.AimRange * Camera.Zoom), (float)(p.Y + dir.Y * game.AimRange * .75 * Camera.Zoom), pen.Width * 2, pen.Width * 2);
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
        fpsFrames++;
        double fpsElapsed = fpsWatch.Elapsed.TotalSeconds;
        if (fpsElapsed >= 0.25)
        {
            currentFps = fpsFrames / fpsElapsed;
            fpsFrames = 0;
            fpsWatch.Restart();
        }
        int px = Math.Max(8, (int)Math.Round(12 * DeviceDpi / 96f));
        if (state.ShowHudOverlay)
        {
            if (hudFont != Font || hudDpi != DeviceDpi)
            {
                hudFont = Font;
                hudDpi = DeviceDpi;
                hudStatusText = null;
                hudTipText = null;
            }
            bool wideTubes = TubeOverlay != null && Width - TubeOverlay.Right < 220 * DeviceDpi / 96f;
            int textLeft = wideTubes ? px : TubeOverlay?.Right + px ?? px;
            int textTop = wideTubes ? TubeOverlay!.Bottom + px : px;
            var message = new Rectangle(textLeft, textTop, Math.Max(1, Width - textLeft - px), Font.Height + px);
            string status = state.Completed ? "任务完成" : state.Failed ? "任务失败" : state.Paused ? "已暂停" : "航行中";
            string statusText = $"{status}   {Camera.ZoomLabel}   {(Follow ? "自动取景" : "自由观察")}   {game.EffectiveTimeScale:0}× 时间{(game.AutomaticFastForward ? "（自动快进）" : "")}   GDI+   {currentFps:0} FPS";
            if (ReplayMode) statusText = $"回放   {Camera.ZoomLabel}    {game.PlayerName}    航速 {game.Player.Speed:F1}    耐久 {game.Player.Health:F0}";
            DrawHudBanner(g, ref hudStatusBitmap, ref hudStatusText, ref hudStatusSize, statusText, message, Font,
                Color.FromArgb(238, 221, 181), hudBgBrush, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            var tip = new Rectangle(textLeft, textTop + px + Font.Height, Math.Max(1, Width - textLeft - px), Font.Height + px);
            string controls = state.Paused || game.NoticePaused ? "暂停查看 · 中键移动视野 · 滚轮缩放 · 小地图定位" : state.Realistic && state.AttackMode ? "鼠标跟随瞄准 · 左键发射 · 右键关闭瞄准器" : state.Realistic ? "左键航向 · 右键打开手动瞄准器" : "自动瞄准 · 左键航向 · 5 / 空格发射";
            string tipText = ReplayMode ? "拖动平移 · 滚轮缩放 · 单击跟随船只 · Home 回艇" : controls + " · 中键拖动 · Home 回艇";
            DrawHudBanner(g, ref hudTipBitmap, ref hudTipText, ref hudTipSize, tipText, tip, Font,
                Color.WhiteSmoke, hudBgBrush, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        if (state.EncounterFlashSeconds > 0 && (int)(state.Seconds * 1000 / 256) % 2 == 1)
        {
            g.DrawRectangle(GetPen(Color.Red, Math.Max(1, DeviceDpi / 96f)), 1, 1, Math.Max(1, Width - 3), Math.Max(1, Height - 3));
            TextRenderer.DrawText(g, "遇敌", Font, new Point(Math.Max(px, Width - px - Font.Height * 3), px), Color.OrangeRed);
        }
        TubeOverlay?.DrawOverlay(g, InterfacePixelScale);
        DrawOffscreenMarkers(g);
        if (ShowCockpitOverlay)
        {
            cockpitOverlayBitmap ??= new Bitmap(176, 52, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var cg = Graphics.FromImage(cockpitOverlayBitmap))
            {
                cg.Clear(Color.Transparent);
                art.PaintCockpit(cg, game);
            }
            int dashHeight = Math.Max(1, (int)Math.Round(86 * InterfacePixelScale));
            int scale = Math.Max(1, (dashHeight - 8) / 52);
            int cw = 176 * scale, ch = 52 * scale;
            int margin = Math.Max(12, (int)Math.Round(16 * DeviceDpi / 96f));
            int cx = (Width - cw) / 2, cy = Math.Max(0, Height - ch - margin);
            g.DrawImage(cockpitOverlayBitmap, new Rectangle(cx, cy, cw, ch), 0, 0, 176, 52, GraphicsUnit.Pixel);
        }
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
        visibleVessels.Clear();
        for (int i = 0; i < hullCandidates.Count; i++)
            if (visibleHulls[i]) visibleVessels.Add(hullCandidates[i]);
        visibleVessels.Sort((a, b) => a.Vessel.Position.Y.CompareTo(b.Vessel.Position.Y));
        for (int i = 0; i < visibleVessels.Count; i++)
        {
            var item = visibleVessels[i];
            art.DrawVessel(graphics, item.Vessel, item.Screen, zoom, item.Depth);
            if (item.Vessel.Health > 0) DrawHealth(graphics, item.Vessel, item.Screen);
        }
    }
    private void DrawOffscreenMarkers(Graphics g)
    {
        double range = game.State.Submarine.OffscreenMarkerRange;
        if (range <= 0) return;
        // Phone replay scales the completed 176 × 156 sea image, including contacts.
        double scale = NativeContactMarkers ? 1 : 2 * Math.Max(1, Math.Round(InterfacePixelScale));
        double padding = NativeContactMarkers ? 0 : 2 * scale;
        double margin = art.VesselCullRadius * Camera.Zoom;
        foreach (var vessel in game.State.Vessels)
        {
            if (vessel.Id == 0 || !vessel.Active || vessel.Health <= 0) continue;
            double dx = game.Map.DeltaX(vessel.Position.X - game.Player.Position.X), dy = vessel.Position.Y - game.Player.Position.Y;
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
        var target = Camera.MapPoint(new(e.X, e.Y));
        if (target.X < 0 || target.X >= game.Map.Width || target.Y < 0 || target.Y >= game.Map.Height) return;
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
    private double MouseBearing(WorldPoint point) => Simulation.Normalize(Math.Atan2(point.Y - game.Player.Position.Y, game.Map.DeltaX(point.X - game.Player.Position.X)) * 180 / Math.PI);
    public void NavigateOrTurn(WorldPoint target)
    {
        if (game.State.Paused || game.NoticePaused) { CenterOn(target); return; }
        if (game.State.NavigationMode == NavigationMode.Target)
        {
            navigationRipples.Add(new(target, 0, 16, .75));
            game.NavigateTo(target, background: true);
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
                var point = Camera.MapPoint(new(e.X, e.Y));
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
            var pen = GetPen(game.SelectedBank == bank ? Color.FromArgb(254, 254, 254) : Color.FromArgb(153, 153, 153),
                (float)Math.Max(Camera.Zoom, DeviceDpi / 96d), System.Drawing.Drawing2D.DashStyle.Dot);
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
        var pen = GetPen(color, scale);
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
        var hp = vessel.Health < Math.Floor(maximum / 4) ? hpRedBrush : vessel.Health < Math.Floor(maximum / 2) ? hpYellowBrush : hpLimeBrush;
        g.FillRectangle(healthBgBrush, x - (float)zoom, y - (float)zoom, (float)((barPixels + 2) * zoom), (float)(5 * zoom));
        g.FillRectangle(hp, x, y, (float)(fillPixels * zoom), (float)(3 * zoom));
        int marker = vessel.Id == 0 ? 163 : Simulation.ContactSprite(vessel.Type);
        art.Draw(g, marker, x - 4 * zoom, y + zoom, zoom);
        if (!vessel.Friendly && vessel.TargetId >= 0 && (int)(game.State.Seconds * 1000 / 256) % 2 == 1)
        {
            var border = GetPen(Color.Red, Math.Max(1, (float)zoom));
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
        SetWorldZoom(Camera.NextScale(game.Map, e.Delta > 0), e.Location);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            game.VisualInterest = null;
            foreach (var pen in overlayPens.Values) pen.Dispose();
            foreach (var path in overlayPaths.Values) path.Dispose();
            foreach (var bmp in overlayLabelBitmaps.Values) bmp.Dispose();
            foreach (var stamp in ringStamps.Values) stamp.Image.Dispose();
            overlayLayerCache?.Dispose();
            foreach (var bmp in labelBitmaps.Values) bmp.Dispose();
            foreach (var pen in cachedPens.Values) pen.Dispose();
            hudStatusBitmap?.Dispose();
            hudTipBitmap?.Dispose();
            cockpitOverlayBitmap?.Dispose();
            hudBgBrush.Dispose();
            aimDotBrush.Dispose();
            healthBgBrush.Dispose();
            hpRedBrush.Dispose();
            hpYellowBrush.Dispose();
            hpLimeBrush.Dispose();
        }
        base.Dispose(disposing);
    }
}



