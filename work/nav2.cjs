let fs=require('fs'),p='pc-port/src/Torpedo.Desktop/TerrainEditorNavigator.cs',s=fs.readFileSync(p,'utf8');
s=s.replace('var frame = ViewportBounds(bounds);','var frame = VisibleFrame(bounds);').replace('    private void PaintNavigator(Graphics g)',`    private RectangleF VisibleFrame(Rectangle bounds)
    {
        var box = ViewportBounds(bounds);
        // At 8x the global viewport is smaller than a pixel. Use the same
        // minimum rectangle for painting and hit testing, keeping its center.
        int minimum = navigator.LogicalToDeviceUnits(6);
        float w = Math.Min(bounds.Width, Math.Max(minimum, box.Width));
        float h = Math.Min(bounds.Height, Math.Max(minimum, box.Height));
        return new(Math.Clamp(box.Left + (box.Width - w) / 2, bounds.Left, bounds.Right - w),
            Math.Clamp(box.Top + (box.Height - h) / 2, bounds.Top, bounds.Bottom - h), w, h);
    }

    private void PaintNavigator(Graphics g)`).replace(/        var box = ViewportBounds\(bounds\);\s*\/\/ Keep a subpixel[\s\S]*?g.DrawRectangle\(Pens.White, left, top, w, h\);/,`        var frame = VisibleFrame(bounds);
        int stroke = navigator.LogicalToDeviceUnits(2);
        using var outline = new Pen(Color.Black, stroke + 2);
        using var border = new Pen(Color.White, stroke);
        g.DrawRectangle(outline, frame);
        g.DrawRectangle(border, frame);`).replace('e.X - (frame.Left + frame.Width / 2), e.Y - (frame.Top + frame.Height / 2)','e.X - bounds.Left - (float)(camera.Center.X / map.Width * bounds.Width),\n                    e.Y - bounds.Top - (float)(camera.Center.Y / map.Height * bounds.Height)');
fs.writeFileSync(p,s);
p='pc-port/关卡编辑器说明.md';s=fs.readFileSync(p,'utf8');fs.writeFileSync(p,s.replace('网格默认开启。','网格默认开启。右上角小地图用白框标出当前视野，金点表示港口。点击框外可跳转，拖动白框可平移，不会改变缩放或使用笔刷。极高倍率下白框有最小显示尺寸，方便拖动。'))
