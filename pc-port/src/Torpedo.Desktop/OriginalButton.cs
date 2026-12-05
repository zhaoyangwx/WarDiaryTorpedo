namespace Torpedo.Desktop;

internal sealed class OriginalButton(OriginalArt art) : Button
{
    private bool pressed;
    protected override void OnPaint(PaintEventArgs e)
    {
        OriginalArt.Configure(e.Graphics);
        art.DrawButton(e.Graphics, ClientRectangle, Math.Max(1, DeviceDpi / 96));
        if (pressed) { using var shade = new SolidBrush(Color.FromArgb(75, 0, 0, 0)); e.Graphics.FillRectangle(shade, ClientRectangle); }
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(4, 2 + (pressed ? 1 : 0), Math.Max(1, Width - 8), Math.Max(1, Height - 4)),
            Enabled ? Color.FromArgb(238, 221, 171) : Color.FromArgb(110, 123, 119), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
    protected override void OnMouseDown(MouseEventArgs mevent) { base.OnMouseDown(mevent); pressed = mevent.Button == MouseButtons.Left; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs mevent) { base.OnMouseUp(mevent); pressed = false; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); pressed = false; Invalidate(); }
}
