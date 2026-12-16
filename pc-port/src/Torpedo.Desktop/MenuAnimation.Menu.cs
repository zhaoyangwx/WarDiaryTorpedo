using System.Drawing.Drawing2D;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class MenuAnimation
{
    private const int Rows = 7, TopInset = 23, RowHeight = 20, ListHeight = Rows * RowHeight;
    private string title = "", back = "";
    private string[] labels = [];
    private IReadOnlyDictionary<string, Action> commands = new Dictionary<string, Action>();
    private LegacyContent? content;
    private int selected, first, wheel, pressed = -1, dragOffset = -1;
    private int LastStart => Math.Max(0, labels.Length - Rows);
    private Rectangle CanvasBounds => ClientRectangle;
    private int X(int x) => (int)Math.Round(x * Width / 176d);
    private int Y(int y) => (int)Math.Round(y * Height / 208d);
    private int Stroke => Math.Max(1, X(1));
    internal void SetMenu(string heading, string[] items, IReadOnlyDictionary<string, Action> actions,
        string returnLabel, LegacyContent resources)
    {
        title = heading; labels = items; commands = actions; back = returnLabel; content = resources;
        first = selected = wheel = 0;
        pressed = dragOffset = -1;
        Capture = false;
        Invalidate();
    }

    private Rectangle Thumb
    {
        get
        {
            if (LastStart == 0) return Rectangle.Empty;
            int h = Y(TopInset + ListHeight) - Y(TopInset), size = Math.Max(Y(8), h * Rows / labels.Length);
            var bounds = CanvasBounds;
            return new(bounds.Right - X(4), bounds.Y + Y(TopInset) + (h - size) * first / LastStart,
                Math.Max(2, X(2)), size);
        }
    }
    private void PaintMenu(Graphics g, Rectangle bounds)
    {
        if (content == null) return;
        float s = Math.Max(1f, Height / 208f);
        Rectangle Box(int x, int y, int w, int h) => Rectangle.FromLTRB(X(x), Y(y), X(x + w), Y(y + h));
        using var font = new Font(Font.FontFamily, 10 * s, FontStyle.Bold, GraphicsUnit.Pixel);
        using var heading = new Font(Font.FontFamily, 12 * s, FontStyle.Bold, GraphicsUnit.Pixel);
        void Caption(string text, Rectangle rect, Font face, Color color, TextFormatFlags align = TextFormatFlags.HorizontalCenter)
        {
            var flags = align | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            var shadow = rect;
            shadow.Offset(Stroke, Stroke);
            TextRenderer.DrawText(g, text, face, shadow, Color.Black, flags);
            TextRenderer.DrawText(g, text, face, rect, color, flags);
        }
        Caption(title, Box(2, 0, 172, 16), heading, Color.White);
        using var fill = new SolidBrush(Color.FromArgb(30, 70, 73));
        using var border = new SolidBrush(Color.FromArgb(120, 146, 148));
        for (int i = first; i < Math.Min(labels.Length, first + Rows); i++)
        {
            var row = Box(5, TopInset + (i - first) * RowHeight, 166, RowHeight - 2);
            if (i == selected)
            {
                g.FillRectangle(border, row);
                g.FillRectangle(fill, Rectangle.Inflate(row, -Stroke, -Stroke));
            }
            Caption(labels[i], row, font, i == selected ? Color.FromArgb(255, 125, 0) : Color.White);
        }
        Caption("选择", Box(2, 192, 80, 16), font, Color.White, TextFormatFlags.Left);
        Caption(back, Box(94, 192, 80, 16), font, Color.White, TextFormatFlags.Right);
        if (LastStart == 0) return;
        void Arrow(int id, int edge, bool above)
        {
            var sprite = content.Sprites[id];
            art.Draw(g, id, bounds.X + (88 + sprite.AnchorX - sprite.Width / 2) * s,
                bounds.Y + (edge + sprite.AnchorY - (above ? sprite.Height : 0)) * s, s);
        }
        if (first > 0) Arrow(223, TopInset - 2, true);
        if (first < LastStart) Arrow(224, TopInset + ListHeight + 2, false);
        var t = Thumb;
        using var path = new GraphicsPath();
        path.AddArc(t.X, t.Y, t.Width, t.Width, 180, 180);
        path.AddArc(t.X, t.Bottom - t.Width, t.Width, t.Width, 0, 180);
        path.CloseFigure();
        using var brush = new SolidBrush(Color.FromArgb(dragOffset >= 0 ? 160 : 85, 212, 239, 239));
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.FillPath(brush, path);
        g.Restore(state);
    }

    private void SelectRow(int index)
    {
        if (labels.Length == 0) return;
        selected = Math.Clamp(index, 0, labels.Length - 1);
        first = Math.Clamp(first, Math.Max(0, selected - Rows + 1), selected);
        Invalidate();
    }
    private void ScrollMenu(int delta)
    {
        if (LastStart == 0) return;
        first = Math.Clamp(first + delta, 0, LastStart);
        SelectRow(Math.Clamp(selected, first, first + Rows - 1));
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Up: SelectRow(selected - 1); break;
            case Keys.Down: SelectRow(selected + 1); break;
            case Keys.Home: SelectRow(0); break;
            case Keys.End: SelectRow(labels.Length - 1); break;
            case Keys.PageUp: SelectRow(selected - Rows); break;
            case Keys.PageDown: SelectRow(selected + Rows); break;
            case Keys.Enter: case Keys.Space: commands[labels[selected]](); break;
            case Keys.Escape: commands[back](); break;
            default: return base.ProcessCmdKey(ref msg, keyData);
        }
        return true;
    }
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        wheel += e.Delta;
        int step = SystemInformation.MouseWheelScrollDelta;
        ScrollMenu(-wheel / step);
        wheel %= step;
    }
    private enum Hit { None = -1, Back = -2, Up = -3, Down = -4, Slider = -5 }
    private int HitTest(Point point)
    {
        var bounds = CanvasBounds;
        if (!bounds.Contains(point)) return (int)Hit.None;
        int x = point.X * 176 / Width, y = point.Y * 208 / Height;
        if (y >= 192) return x < 88 ? selected : (int)Hit.Back;
        if (LastStart > 0 && Rectangle.Inflate(Thumb, Stroke, 0).Contains(point)) return (int)Hit.Slider;
        if (x is < 5 or >= 171) return (int)Hit.None;
        if (y < TopInset) return first > 0 && y >= 16 && Math.Abs(x - 88) <= 10 ? (int)Hit.Up : (int)Hit.None;
        if (y >= TopInset + ListHeight) return y < TopInset + ListHeight + 10 && first < LastStart && Math.Abs(x - 88) <= 10 ? (int)Hit.Down : (int)Hit.None;
        int index = first + (y - TopInset) / RowHeight;
        return index < labels.Length ? index : (int)Hit.None;
    }
    internal void SmokeScroll()
    {
        var bounds = CanvasBounds;
        OnMouseWheel(new MouseEventArgs(MouseButtons.None, 0, bounds.X + bounds.Width / 2,
            bounds.Y + bounds.Height / 2, -2 * SystemInformation.MouseWheelScrollDelta));
        if (first != LastStart || Thumb.Bottom != Y(TopInset + ListHeight))
            throw new InvalidOperationException("菜单滚动位置错误");
    }
    internal void SmokeNavigation()
    {
        var bounds = CanvasBounds;
        int x = bounds.Left + bounds.Width / 2;
        int y = Y(TopInset + ListHeight - RowHeight / 2);
        var click = new MouseEventArgs(MouseButtons.Left, 1, x, y, 0);
        if (HitTest(click.Location) != labels.Length - 1 || labels[^1] != "返回")
            throw new InvalidOperationException("菜单末项点击位置错误");
        OnMouseMove(click); OnMouseDown(click); OnMouseUp(click);
        if (title != "鱼雷战纪") throw new InvalidOperationException("菜单鼠标返回失败");
        Message msg = default;
        ProcessCmdKey(ref msg, Keys.Down);
        if (labels[selected] != "新游戏") throw new InvalidOperationException("菜单方向键选择失败");
        ProcessCmdKey(ref msg, Keys.Enter);
        if (title != "选择射击模式") throw new InvalidOperationException("菜单键盘进入失败");
        ProcessCmdKey(ref msg, Keys.Escape);
        if (title != "鱼雷战纪") throw new InvalidOperationException("菜单键盘返回失败");
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragOffset >= 0 && LastStart > 0)
        {
            int travel = Y(TopInset + ListHeight) - Y(TopInset) - Thumb.Height;
            double fraction = (e.Y - dragOffset - Y(TopInset)) / (double)travel;
            ScrollMenu((int)Math.Round(fraction * LastStart) - first);
            return;
        }
        int hit = HitTest(e.Location);
        Cursor = hit == (int)Hit.None ? Cursors.Default : Cursors.Hand;
        if (hit >= 0 && hit != selected) SelectRow(hit);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        Focus();
        pressed = HitTest(e.Location);
        if (pressed >= 0) SelectRow(pressed);
        if (pressed == (int)Hit.Slider) { dragOffset = e.Y - Thumb.Top; Capture = true; Invalidate(); }
    }
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if (!Capture) { dragOffset = -1; Invalidate(); }
        base.OnMouseCaptureChanged(e);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        int hit = pressed;
        pressed = -1;
        Capture = false;
        if (hit != HitTest(e.Location)) return;
        if (hit >= 0) commands[labels[hit]]();
        else if (hit == (int)Hit.Back) commands[back]();
        else if (hit == (int)Hit.Up) ScrollMenu(-1);
        else if (hit == (int)Hit.Down) ScrollMenu(1);
    }
}
