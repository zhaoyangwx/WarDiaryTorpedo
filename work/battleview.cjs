const fs=require('fs');
function edit(n,f){
let p='pc-port/src/Torpedo.Desktop/'+n+'.cs',src=fs.readFileSync(p,'utf8'),s=src.replaceAll('\r','');
f((a,b)=>{if(!s.includes(a))throw Error(a);s=s.replace(a,()=>b)});
fs.writeFileSync(p,src.includes('\r\n')?s.replaceAll('\n','\r\n'):s)
}
edit('MainForm',r=>{
r('        AddToolbar(Button("海图 F1", ShowMap), 80);','        AddToolbar(Button("海图 F1", ShowMap), 80);\n        AddToolbar(Button("原版视图 F4", ToggleOriginalView), 116);')
r('F1 独立海图；','F1 独立海图；F4 切换原版视图；')
r('            AdvanceSeaCamera(dt);','            if (originalView == null) AdvanceSeaCamera(dt);\n            else originalView.Advance(dt);')
r('        if (fullscreen)\n        {\n            sea.SetBounds',`        if (originalView != null)
        {
            int buttonHeightPx = Px(32);
            int scale = Math.Max(1, Math.Min(width / 176, (height - buttonHeightPx - gap) / 208));
            int left = (width - 176 * scale) / 2, top = (height - 208 * scale - buttonHeightPx - gap) / 2;
            originalView.SetBounds(left, top, 176 * scale, 208 * scale);
            exitOriginal!.SetBounds(left, originalView.Bottom + gap, originalView.Width, buttonHeightPx);
            int banner = Math.Min(156 * scale, Px(210));
            notice.SetBounds(left, top + (156 * scale - banner) / 2, originalView.Width, banner);
            notice.Synchronize();
            return;
        }
        if (fullscreen)
        {
            sea.SetBounds`)
r('        if (e.KeyCode == Keys.F11)','        if (e.KeyCode == Keys.F11)')
})
edit('MainForm',r=>{
r('        if (e.KeyCode == Keys.F11)',`        if (e.KeyData == Keys.F4)
        {
            if (pressed.Add(Keys.F4)) ToggleOriginalView();
            e.SuppressKeyPress = true; return;
        }
        if (e.KeyCode == Keys.F11)`)
r('if (pressed.Add(e.KeyCode)) ToggleFullscreen();','if (pressed.Add(e.KeyCode)) { if (originalView != null) ToggleOriginalView(); ToggleFullscreen(); }')
r('if (fullscreen) ToggleFullscreen();\n            sea.Focus();','if (originalView != null) ToggleOriginalView();\n            else if (fullscreen) ToggleFullscreen();\n            sea.Focus();')
r('if (e.KeyCode == Keys.Home) RecenterSea();','if (e.KeyCode == Keys.Home && originalView == null) RecenterSea();')
r('        // All 907 source rectangles',`        var priorCenter = SeaCamera.Center;
        double priorZoom = SeaCamera.Zoom;
        ToggleOriginalView();
        using (var original = new Bitmap(originalView!.Width, originalView.Height))
        {
            originalView.DrawToBitmap(original, new Rectangle(Point.Empty, original.Size));
            original.Save(Path.Combine(directory, "battle-original.png"));
        }
        ToggleOriginalView();
        if (SeaCamera.Center != priorCenter || SeaCamera.Zoom != priorZoom)
            throw new InvalidOperationException("原版视图改变了普通镜头");
        // All 907 source rectangles`)
})
edit('SeaCanvas',r=>{
r('    protected override void OnMouseDown(MouseEventArgs e)',`    internal void NativePointer(MouseEventArgs e, bool down)
    {
        if (down) OnMouseDown(e);
        else OnMouseMove(e);
    }
    protected override void OnMouseDown(MouseEventArgs e)`)
})
edit('MainForm.Recording',r=>{
r('private RecordedView CurrentView() => new(SeaCamera.Center, SeaCamera.IsFit ? 0 : SeaCamera.Zoom,',`private RecordedView CurrentView() => new(originalView?.Canvas.Camera.Center ?? SeaCamera.Center,
        originalView != null ? 1 : SeaCamera.IsFit ? 0 : SeaCamera.Zoom,`)
r('(gdiSea?.navigationRipples ?? d2dSea!.navigationRipples)', '(originalView?.Canvas.navigationRipples ?? gdiSea?.navigationRipples ?? d2dSea!.navigationRipples)')
})
