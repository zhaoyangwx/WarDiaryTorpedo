using Torpedo.Core;

namespace Torpedo.Desktop;

// The live game canvas is used as an offscreen painter only. It never receives
// keyboard, button, wheel or mouse messages from the replay window.
internal sealed class ReplayScene : Control
{
    internal readonly BattleReplay Replay;
    internal readonly ReplayClock Clock;
    private readonly OriginalArt art;
    private readonly SeaCanvas canvas;
    private readonly TubePanel tubes;
    private readonly MiniMap mini;
    private Bitmap? miniImage;
    private int Px(int value) => (int)Math.Round(value * DeviceDpi / 96d);
    private Rectangle MiniBounds
    {
        get
        {
            var size = OriginalArt.StrategicLayout(Game.Map, true).Size;
            double ratio = Math.Min(Math.Min(Px(308), Width * .45) / size.Width,
                Math.Min(Px(210), Height * .6) / size.Height);
            int w = Math.Max(1, (int)Math.Round(size.Width * ratio));
            return new(Width - w - Px(6), Px(6), w, Math.Max(1, (int)Math.Round(size.Height * ratio)));
        }
    }
    internal bool MiniVisible;
    private bool DisplayMini => !Phone && MiniVisible && Width > 380 && Height > 240;
    private readonly Bitmap cockpit = new(176, 52);
    private Bitmap? surface;
    private Point? drag;
    private int? tracked;
    private bool hud, ranges, boundaries;
    private WorldPoint savedCenter;
    private double savedZoom;
    internal bool Phone { get; private set; }
    internal bool OriginalCamera = true, Follow, Dashboard = true;
    internal int PixelScale = 1;
    internal Camera Camera => canvas.Camera;
    private Simulation Game => Replay.Game;
    internal ReplayScene(BattleReplay replay, ReplayClock clock)
    {
        Replay = replay; Clock = clock;
        DoubleBuffered = true; TabStop = true;
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        art = new(Game.Content); tubes = new(Game, art);
        canvas = new(Game, art) { TubeOverlay = tubes, ReplayMode = true };
        mini = new MiniMap(Game,art,canvas) { Size = MiniBounds.Size };
        Camera.Center = Game.Player.Position;
    }

    internal void Overlay(Keys key)
    {
        if (key == Keys.F1) hud = !hud;
        if (key == Keys.F2) ranges = !ranges;
        if (key == Keys.F3) boundaries = !boundaries;
        Invalidate();
    }
    internal void SetPhone(bool enabled)
    {
        if (Phone == enabled) return;
        Phone = enabled;
        drag = null; Capture = false;
        if (enabled)
        {
            savedCenter = Camera.Center;
            savedZoom = Camera.IsFit ? 0 : Camera.Zoom;
        }
        else
        {
            Camera.Width = Width; Camera.Height = Height;
            Camera.SelectScale(Game.Map, savedZoom, default);
            Camera.Center = savedCenter;
            Camera.Constrain(Game.Map);
        }
        Invalidate();
    }
    internal void Mode(bool original, bool follow)
    {
        if (Phone) return;
        OriginalCamera = original; Follow = follow; tracked = null; Invalidate();
    }
    internal void Pan(int x, int y)
    {
        if (Phone) return;
        Mode(false, false);
        double scale = Camera.Zoom;
        Camera.Center = new(Camera.Center.X + x / scale, Camera.Center.Y + y / scale / .75);
        Camera.Constrain(Game.Map);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (Phone) return;
        if (e.Button == MouseButtons.Middle) { Mode(false, true); return; }
        if (Clock.Popup != null) return;
        if (DisplayMini && MiniBounds.Contains(e.Location))
        {
            Mode(false,false);
            mini.ReplayClick(e.X - MiniBounds.X, e.Y - MiniBounds.Y);
            Invalidate(); return;
        }
        if (e.Button == MouseButtons.Left)
        {
            var target = Game.State.Vessels.Where(v => v.Active && v.Health > 0)
                .MinBy(v => Camera.WorldToScreen(v.Position).Distance(new(e.X, e.Y)));
            if (target != null && Camera.WorldToScreen(target.Position).Distance(new(e.X, e.Y)) < 12)
            { Mode(false, false); tracked = target.Id; return; }
        }
        drag = e.Location; Capture = true;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (drag is not Point p || !Capture) return;
        Pan(p.X - e.X, p.Y - e.Y); drag = e.Location;
    }
    protected override void OnMouseUp(MouseEventArgs e) { drag = null; Capture = false; }
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (Phone) return;
        if (DisplayMini && MiniBounds.Contains(e.Location)) { mini.ReplayZoom(e.Delta); Invalidate(); return; }
        if (OriginalCamera) Mode(false, false);
        Camera.SelectScale(Game.Map, Camera.NextScale(Game.Map, e.Delta > 0), new(e.X, e.Y));
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e) => Render(e.Graphics);
    internal void Render(Graphics graphics)
    {
        if (Width < 1 || Height < 1) return;
        int scale = Phone ? PixelScale : 1;
        int w = Math.Max(1, Width / scale), h = Math.Max(1, Height / scale - (Phone ? 52 : 0));
        canvas.Size = new(w, h);
        Camera.Width = w; Camera.Height = h;
        canvas.InterfacePixelScale = Phone ? 1 : PixelScale;
        canvas.NativeContactMarkers = Phone;
        canvas.Follow = Phone || Follow;
        canvas.navigationRipples.Clear();
        if (Replay.View.Ripples != null) canvas.navigationRipples.AddRange(Replay.View.Ripples);
        if (Phone)
        {
            Camera.SetZoom(1, new(w / 2, h / 2));
            Camera.Center = Game.OriginalReferenceCenter;
        }
        else if (OriginalCamera)
        {
            Camera.SelectScale(Game.Map, Replay.View.Zoom, new(w / 2, h / 2));
            Camera.Center = Replay.View.Center;
        }
        else if (Follow) Camera.Center = Game.OriginalReferenceCenter;
        else if (tracked.HasValue && Game.State.Vessels.FirstOrDefault(v => v.Id == tracked && v.Active) is Vessel ship)
            Camera.Center = ship.Position;
        Camera.Constrain(Game.Map);
        Game.State.ShowHudOverlay = hud;
        Game.State.ShowDetectionRanges = ranges;
        Game.State.ShowEventBoundaries = boundaries;
        if (surface == null || surface.Size != canvas.Size)
        {
            surface?.Dispose(); surface = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        }
        using (var g = Graphics.FromImage(surface))
        {
            g.Clear(Color.FromArgb(10,26,34));
            canvas.RenderReplay(g);
        }
        OriginalArt.Configure(graphics);
        graphics.Clear(Color.FromArgb(15,32,37));
        graphics.DrawImage(surface, new Rectangle(0,0,w * scale,h * scale),0,0,w,h,GraphicsUnit.Pixel);
        if (Dashboard || Phone)
        {
            using (var cg = Graphics.FromImage(cockpit)) { cg.Clear(Color.Transparent); art.PaintCockpit(cg, Game); }
            int cw = 176 * PixelScale, ch = 52 * PixelScale;
            graphics.DrawImage(cockpit, new Rectangle((Width - cw) / 2, Height - ch, cw, ch), 0, 0, 176, 52, GraphicsUnit.Pixel);
        }
        if (DisplayMini)
        {
            var bounds = MiniBounds;
            if (miniImage == null || miniImage.Size != bounds.Size)
            {
                miniImage?.Dispose();
                mini.Size = bounds.Size;
                miniImage = new Bitmap(bounds.Width, bounds.Height);
            }
            mini.DrawToBitmap(miniImage,mini.ClientRectangle);
            graphics.DrawImageUnscaled(miniImage,bounds.Location);
        }
        if (Clock.Popup is ReplayCue cue) DrawPopup(graphics, cue, h * scale);
    }

    private void DrawPopup(Graphics g, ReplayCue cue, int height)
    {
        int Unit(int value) => Phone ? value : Px(value);
        int w = Math.Max(80, Width - Unit(12)), x = (Width - w) / 2;
        int pad = Unit(12), bottom = Phone ? 48 : Px(56);
        using var font = new Font("Microsoft YaHei UI", Phone ? 11 * PixelScale : Px(12), GraphicsUnit.Pixel);
        int h = Math.Min(height, TextRenderer.MeasureText(cue.Text, font, new Size(Math.Max(1,w - 2 * pad), height),
            TextFormatFlags.WordBreak).Height + bottom + Unit(14));
        int y = (height - h) / 2;
        using var bg = new SolidBrush(Color.FromArgb(10, 30, 38));
        g.FillRectangle(bg, x,y,w,h);
        for (int i = 0; i < w - 7; i += 8) { art.Draw(g,830,x+i,y,1); art.Draw(g,831,x+i,y+h-8,1); }
        TextRenderer.DrawText(g, cue.Text, font, new Rectangle(x+pad,y+Unit(14),Math.Max(1,w-2*pad),Math.Max(1,h-bottom-Unit(14))), Color.WhiteSmoke,
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        void ButtonFace(string text, int cx, bool selected)
        {
            bool down = selected && Clock.Remaining <= Math.Min(.22, Clock.PopupSeconds * .35);
            int bw = Phone ? 66 : Math.Min(Px(130), w * 2 / 5);
            int bh = Phone ? 24 : Px(32);
            var rect = new Rectangle(cx - bw / 2, y + h - bh - Unit(10) + (down ? Unit(2) : 0), bw, bh);
            g.FillRectangle(down ? Brushes.DarkGoldenrod : Brushes.DarkSlateGray, rect);
            ControlPaint.DrawBorder3D(g, rect, down ? Border3DStyle.Sunken : Border3DStyle.Raised);
            using var faceFont = new Font("Microsoft YaHei UI", Phone ? 13 : Px(12), GraphicsUnit.Pixel);
            TextRenderer.DrawText(g, text, faceFont, rect, Color.Wheat, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        int offset = Phone ? 37 : Math.Min(Px(80), w / 4);
        ButtonFace("确认", Width/2 - (cue.Choice ? offset : 0), !cue.Choice || cue.Accepted);
        if (cue.Choice) ButtonFace("取消", Width/2+offset, !cue.Accepted);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { miniImage?.Dispose(); mini.Dispose(); surface?.Dispose(); cockpit.Dispose(); canvas.Dispose(); tubes.Dispose(); art.Dispose(); }
        base.Dispose(disposing);
    }
}
