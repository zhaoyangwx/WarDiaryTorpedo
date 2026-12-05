namespace Torpedo.Desktop;

// Native multiline EDIT repaints its background on every timer-text change.
// Paint this read-only status panel as a single buffered frame instead.
internal sealed class EventStatusBox : ScrollableControl
{
    public EventStatusBox()
    {
        DoubleBuffered = true; AutoScroll = true; TabStop = true;
        BackColor = Color.FromArgb(19, 34, 41); ForeColor = Color.FromArgb(233, 224, 202);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); MeasureContent(); Invalidate(); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); MeasureContent(); }
    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); MeasureContent(); }
    private void MeasureContent()
    {
        if (ClientSize.Width <= 0) return;
        int width = Math.Max(1, ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8);
        var size = TextRenderer.MeasureText(Text, Font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        AutoScrollMinSize = new(0, size.Height + 8);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        TextRenderer.DrawText(e.Graphics, Text, Font,
            new Rectangle(4, 4 + AutoScrollPosition.Y, Math.Max(1, ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8), Math.Max(ClientSize.Height, AutoScrollMinSize.Height)),
            ForeColor, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }
}
