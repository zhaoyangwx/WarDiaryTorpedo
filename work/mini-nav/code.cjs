const fs=require('fs')
function edit(n,fn){
let p='pc-port/'+(n.startsWith('tests/')?n:'src/Torpedo.'+(n.startsWith('C:')?'Core/'+n.slice(2):'Desktop/'+n))+'.cs'
let s=fs.readFileSync(p,'utf8'),out=fn(s.replaceAll('\r',''));fs.writeFileSync(p,out.replaceAll('\n',s.includes('\r\n')?'\r\n':'\n'))}
edit('C:CameraScale',s=>s.replace('IsFit ? "全图"', 'IsFit ? (Wrapping ? "全图" : "适配")').replace(/    private double FitZoom[^;]*;/,`    // A looping world can show a complete revolution. A bounded map must cover the viewport.
    private double FitZoom(double width, double height, bool loop)
    {
        if (Width <= 0 || Height <= 0) return Zoom;
        double x = Width / width, y = Height / (height * .75);
        return loop ? Math.Min(x, y) : Math.Max(x, y);
    }`).replaceAll('FitZoom(map.Width, map.Height)','FitZoom(map.Width, map.Height, map.WrapX)').replace('if (!IsFit) Center','if (!IsFit && map.WrapX) Center').replace('a resize or a splitter drag preserves the whole chart','a resize or a splitter drag updates the minimum scale'))
edit('C:Simulation',s=>s.replace('Zoom = FitZoom(worldWidth, worldHeight)','Zoom = FitZoom(worldWidth, worldHeight, Wrapping)').replace('IsFit || half * 2 >= length ? Math.Clamp(value, 0, length) : Math.Clamp(value, half, length - half);','Wrapping && (IsFit || half * 2 >= length) ? Math.Clamp(value, 0, length) :\n            half * 2 >= length ? length / 2 : Math.Clamp(value, half, length - half);'))
edit('SeaCanvasBase',s=>s.replace('    public abstract void CenterOn','    public abstract void Recenter();\n    public abstract void CenterOn'))
for(let f of ['SeaCanvas','Direct2DSeaCanvas'])edit(f,s=>s.replace('public void Recenter()', 'public override void Recenter()'))
edit('MainForm',s=>s.replace('zoomBox.Items.Add("全图")','zoomBox.Items.Add(game.Map.WrapX ? "全图" : "适配")').replace('if (now - previousMini >= .5)','if (now - previousMini >= (mini.IsMagnified ? .1 : .5))').replace('        window.Controls.Add(map); window.Show(this);',`        var refresh = new System.Windows.Forms.Timer { Interval = 100 };
        refresh.Tick += (_, _) => map.Invalidate();
        window.Disposed += (_, _) => refresh.Dispose();
        window.Controls.Add(map); window.Show(this); refresh.Start();`))
edit('OriginalMapChunks',s=>s.replace('Size size, int[]? palette = null)','Size size, int[]? palette = null, RectangleF? area = null)').replace('        palette ??= OverviewColors;', '        palette ??= OverviewColors;\n        var region = area ?? new RectangleF(0, 0, map.Width, map.Height);').replace('map.DepthAt((x + .5) * map.Width / size.Width,\n                        (y + .5) * map.Height / size.Height)','map.DepthAt(region.X + (x + .5) * region.Width / size.Width,\n                        region.Y + (y + .5) * region.Height / size.Height)'))
edit('OriginalCombatArt',s=>s.replace('    private bool strategicFrame;', '    private bool strategicFrame;\n    private RectangleF strategicArea;').replace('void PaintStrategicMap(Graphics g, Simulation game, bool frame)','void PaintStrategicMap(Graphics g, Simulation game, bool frame, RectangleF? viewport = null)').replace('        if (strategicBackdrop == null',`        var full = new RectangleF(0, 0, game.Map.IsCustom ? game.Map.Width : 1200, game.Map.IsCustom ? game.Map.Height : 2400);
        var area = viewport ?? full;
        int X(double x) => chart.X + (int)Math.Floor((x - area.X) * chart.Width / area.Width);
        int Y(double y) => chart.Y + (int)Math.Floor((y - area.Y) * chart.Height / area.Height);
        if (strategicArea != area || strategicBackdrop == null`).replace('            strategicFrame = frame;','            strategicFrame = frame;\n            strategicArea = area;').replace(/                \/\/ The four opaque colours[^]*?            else Draw\(background, 829, chart.X \+ 66, chart.Y, 1\);/,`                using var relief = TerrainOverview(game.Map, chart.Size, area: area);
                background.DrawImageUnscaled(relief, chart.Location);
            }
            else if (area == full) Draw(background, 829, chart.X + 66, chart.Y, 1);
            else
            {
                var src = new RectangleF(area.X * chart.Width / full.Width, area.Y * chart.Height / full.Height,
                    area.Width * chart.Width / full.Width, area.Height * chart.Height / full.Height);
                background.DrawImage(sprites[829], chart, src, GraphicsUnit.Pixel);
            }`).replace(/Draw\(background, 864,\n[^]*?chart.Height \/ game.Map.Height\), 1\);/,'Draw(background, 864, X(place.Position.X), Y(place.Position.Y), 1);').replace(/        void Marker\(WorldPoint position, int sprite\) => Draw[^]*?        if \(game.Map.IsCustom\) g.SetClip\(chart\);/,`        void Marker(WorldPoint position, int sprite)
        {
            if (area == full && !game.Map.IsCustom)
                Draw(g, sprite, chart.X + (int)position.X * 133 / 100 / 12, chart.Y + (int)position.Y / 12, 1);
            else Draw(g, sprite, X(position.X), Y(position.Y), 1);
        }
        var saved = g.Save();
        if (game.Map.IsCustom || area != full) g.SetClip(chart);`))
edit('MiniMap',s=>s.replace(/    private readonly SeaCanvas\? sea;[^]*?    protected override void OnPaint/,`    private readonly SeaCanvasBase sea;
    private RectangleF mapBounds, visible;
    private Bitmap? buffer;
    private int magnification = 1;
    private int wheelDelta;
    internal bool IsMagnified => magnification > 1;

    public MiniMap(Simulation game, OriginalArt art, SeaCanvasBase sea)
    {
        this.game = game; this.art = art; this.sea = sea; DoubleBuffered = true; BackColor = Color.FromArgb(0, 40, 40);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    private RectangleF Viewport()
    {
        // Sprite 829 includes the original map's extra sampling row and column.
        float width = game.Map.IsCustom ? game.Map.Width : 1200;
        float height = game.Map.IsCustom ? game.Map.Height : 2400;
        float w = width / magnification, h = height / magnification;
        var center = sea.Follow ? game.Player.Position : sea.Camera.Center;
        return new(Math.Clamp((float)center.X - w / 2, 0, width - w),
            Math.Clamp((float)center.Y - h / 2, 0, height - h), w, h);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        wheelDelta += e.Delta;
        int step = SystemInformation.MouseWheelScrollDelta;
        while (Math.Abs(wheelDelta) >= step)
        {
            magnification = Math.Clamp(wheelDelta > 0 ? magnification * 2 : magnification / 2, 1, 16);
            wheelDelta -= Math.Sign(wheelDelta) * step;
        }
        if (e is HandledMouseEventArgs handled) handled.Handled = true;
        Invalidate();
    }

    protected override void OnPaint`).replace('        using (var mapGraphics = Graphics.FromImage(buffer)) art.PaintStrategicMap(mapGraphics, game, true);','        visible = Viewport();\n        using (var mapGraphics = Graphics.FromImage(buffer)) art.PaintStrategicMap(mapGraphics, game, true, visible);').replace(/        var target = new WorldPoint[^]*?        Invalidate\(\);/,`        var target = new WorldPoint(visible.X + (e.X - mapBounds.X) / mapBounds.Width * visible.Width,
            visible.Y + (e.Y - mapBounds.Y) / mapBounds.Height * visible.Height);
        sea.Follow = false;
        sea.CenterOn(target);
        Invalidate();`).replace('sea?.Recenter(); d2dSea?.Recenter();','sea.Recenter();'))
edit('tests/Torpedo.Checks/Program',s=>s.replace('    var voyage = new Simulation(content);',`    foreach (var size in new[] { (1400, 500), (500, 1400) })
    {
        var bounded = new Camera { Width = size.Item1, Height = size.Item2 };
        bounded.SelectScale(content.Map, 0, default);
        foreach (int edge in new[] { -1, 1 })
        {
            bounded.Center = new(edge * 50000, edge * 50000);
            bounded.Constrain(content.Map);
            var a = bounded.ScreenToWorld(default);
            var b = bounded.ScreenToWorld(new(bounded.Width, bounded.Height));
            Assert(!bounded.Wrapping && a.X >= -.001 && a.Y >= -.001 &&
                b.X <= content.Map.Width + .001 && b.Y <= content.Map.Height + .001, "非循环地图边缘不得露出图外区域");
        }
    }
    var voyage = new Simulation(content);`))
