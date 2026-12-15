const fs=require('fs')
function edit(n,fn){let p='pc-port/src/Torpedo.Desktop/'+n+'.cs',s=fs.readFileSync(p,'utf8');fs.writeFileSync(p,fn(s.replaceAll('\r','')).replaceAll('\n',s.includes('\r\n')?'\r\n':'\n'))}
edit('OriginalArt',s=>s.replace('            else DrawMapBitmap(graphics, Map, x, y, zoom, viewport);',`            else if (zoom * 2 != Math.Truncate(zoom * 2))
                graphics.DrawImage(Map, new RectangleF((float)origin.X, (float)origin.Y,
                    (float)(Map.Width * zoom), (float)(Map.Height * zoom)), new Rectangle(Point.Empty, Map.Size), GraphicsUnit.Pixel);
            else DrawMapBitmap(graphics, Map, x, y, zoom, viewport);`))
edit('OriginalMapChunks',s=>s.replace('                DrawMapBitmap(graphics, zoom == .5 ? cached.HalfSize! : cached.Image,',`                if (zoom * 2 != Math.Truncate(zoom * 2))
                {
                    // Adjacent chunks share rounded edges at fractional fit scales.
                    int X(int pixel) => originX + (int)Math.Round((x * MapChunkSize * 24 + pixel) * zoom);
                    int Y(int pixel) => originY + (int)Math.Round((y * MapChunkSize * 18 + pixel) * zoom);
                    var dest = Rectangle.FromLTRB(X(0), Y(0), X(cached.Image.Width), Y(cached.Image.Height));
                    graphics.DrawImage(cached.Image, dest, new Rectangle(Point.Empty, cached.Image.Size), GraphicsUnit.Pixel);
                    continue;
                }
                DrawMapBitmap(graphics, zoom == .5 ? cached.HalfSize! : cached.Image,`))
edit('MiniMap',s=>s.replace('    protected override void Dispose(bool disposing)',`    internal void SmokeNavigation(string path)
    {
        var (size, chart) = OriginalArt.StrategicLayout(game.Map, true);
        Size = size * 2;
        using var image = new Bitmap(Width, Height);
        void Wheel(int steps) => OnMouseWheel(new HandledMouseEventArgs(MouseButtons.None, 0, Width / 2, Height / 2,
            steps * SystemInformation.MouseWheelScrollDelta));
        sea.Follow = true;
        var zoom = sea.Camera.Zoom;
        Wheel(2);
        DrawToBitmap(image, ClientRectangle);
        image.Save(path);
        if (!sea.Follow || !visible.Contains((float)game.Player.Position.X, (float)game.Player.Position.Y))
            throw new InvalidOperationException("放大小地图后未跟随潜艇。");
        sea.Follow = false;
        sea.CenterOn(new(game.Map.Width - 1, 0));
        Wheel(5);
        DrawToBitmap(image, ClientRectangle);
        if (magnification != 16 || visible.Top != 0 || visible.Right != (game.Map.IsCustom ? game.Map.Width : 1200))
            throw new InvalidOperationException("小地图越界。");
        OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, chart.X * 2 + chart.Width, chart.Y * 2 + chart.Height, 0));
        if (sea.Follow || sea.Camera.Center.Distance(new(visible.X + visible.Width / 2, visible.Y + visible.Height / 2)) > .01)
            throw new InvalidOperationException("小地图定位偏差。");
        Wheel(-6);
        if (IsMagnified || sea.Camera.Zoom != zoom || sea.Follow)
            throw new InvalidOperationException("小地图缩放影响主地图。");
    }

    protected override void Dispose(bool disposing)`))
edit('Program',s=>s.replace('                using var regionPreview =',`                using (var testSea = new SeaCanvas(region, regionArt))
                using (var testMini = new MiniMap(region, regionArt, testSea))
                    testMini.SmokeNavigation(Path.Combine(root, "pc-port", "outputs", "smoke", "mini-region.png"));
                var originalGame = new Simulation(content);
                using (var testSea = new SeaCanvas(originalGame, regionArt))
                using (var testMini = new MiniMap(originalGame, regionArt, testSea))
                    testMini.SmokeNavigation(Path.Combine(root, "pc-port", "outputs", "smoke", "mini-original.png"));
                using var regionPreview =`).replace('                    expanded.Load(globalHunt);',`                    expanded.Load(globalHunt);
                    using var testSea = new Direct2DSeaCanvas(expanded, regionArt);
                    using var testMini = new MiniMap(expanded, regionArt, testSea);
                    testMini.SmokeNavigation(Path.Combine(root, "pc-port", "outputs", "smoke", "mini-world.png"));`))
