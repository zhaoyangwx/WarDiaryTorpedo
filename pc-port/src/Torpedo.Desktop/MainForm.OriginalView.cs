using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class MainForm
{
    private OriginalBattleView? originalView;
    private Button? exitOriginal;
    private Func<WorldPoint, bool>? previousInterest;

    private void UpdateOriginalCaption()
    {
        string text = game.State.Paused ? "已暂停 · 退出原版视图 F4" : "退出原版视图 F4";
        if (exitOriginal!.Text != text) exitOriginal.Text = text;
    }

    private void ToggleOriginalView()
    {
        bool entering = originalView == null;
        var ripples = gdiSea?.navigationRipples ?? d2dSea!.navigationRipples;
        if (entering)
        {
            previousInterest = game.VisualInterest;
            originalView = new OriginalBattleView(game, art);
            originalView.Canvas.navigationRipples.AddRange(ripples);
            exitOriginal = Button("退出原版视图 F4", ToggleOriginalView);
            UpdateOriginalCaption();
            Controls.Add(originalView);
            Controls.Add(exitOriginal);
            notice.BringToFront();
        }
        else
        {
            ripples.Clear();
            ripples.AddRange(originalView!.Canvas.navigationRipples);
            originalView.Dispose();
            originalView = null;
            exitOriginal!.Dispose();
            exitOriginal = null;
            game.VisualInterest = previousInterest;
            previousInterest = null;
        }
        sea.Visible = !entering;
        toolbar.Visible = dashboard.Visible = instruments.Visible = information.Visible = events.Visible = !entering && !fullscreen;
        LayoutPanels();
        (originalView ?? sea).Focus();
        Invalidate(true);
    }

    // Keep the desktop camera untouched while the native painter follows the
    // same reference viewport as the original-size replay.
    private sealed class OriginalBattleView : Control
    {
        internal readonly SeaCanvas Canvas;
        private readonly Simulation game;
        private readonly OriginalArt art;
        private readonly TubePanel overlay;
        private readonly Bitmap chart = new(176, 156);
        private readonly Bitmap cockpit = new(176, 52);

        internal OriginalBattleView(Simulation game, OriginalArt art)
        {
            this.game = game;
            this.art = art;
            DoubleBuffered = true;
            ResizeRedraw = true;
            TabStop = true;
            overlay = new(game, art);
            Canvas = new(game, art) { Size = chart.Size, TubeOverlay = overlay, NativeContactMarkers = true };
            Canvas.Camera.Width = chart.Width;
            Canvas.Camera.Height = chart.Height;
            Canvas.Camera.SetZoom(1, default);
            Advance(0);
        }

        internal void Advance(double dt)
        {
            Canvas.Camera.Center = game.OriginalReferenceCenter;
            Canvas.Camera.Constrain(game.Map);
            Simulation.AdvanceEffects(Canvas.navigationRipples, dt, 64);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (var g = Graphics.FromImage(chart)) Canvas.RenderReplay(g);
            using (var g = Graphics.FromImage(cockpit)) art.PaintCockpit(g, game);
            OriginalArt.Configure(e.Graphics);
            int split = Height * 156 / 208;
            e.Graphics.DrawImage(chart, new Rectangle(0, 0, Width, split), 0, 0, 176, 156, GraphicsUnit.Pixel);
            e.Graphics.DrawImage(cockpit, new Rectangle(0, split, Width, Height - split), 0, 0, 176, 52, GraphicsUnit.Pixel);
        }

        private void Pointer(MouseEventArgs e, bool down)
        {
            if (down) Focus();
            if (game.State.Paused || game.NoticePaused || (e.Button & MouseButtons.Middle) != 0 ||
                !ClientRectangle.Contains(e.Location) || e.Y >= Height * 156 / 208) return;
            Canvas.NativePointer(new MouseEventArgs(e.Button, e.Clicks, e.X * 176 / Width, e.Y * 208 / Height, 0), down);
        }
        protected override void OnMouseDown(MouseEventArgs e) => Pointer(e, true);
        protected override void OnMouseMove(MouseEventArgs e) => Pointer(e, false);
        protected override void Dispose(bool disposing)
        {
            if (disposing) { Canvas.Dispose(); overlay.Dispose(); chart.Dispose(); cockpit.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
