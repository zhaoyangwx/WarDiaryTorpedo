let fs=require('fs'),d='pc-port/src/Torpedo.Desktop/';
function edit(file,f){let p=d+file+'.cs',s=fs.readFileSync(p,'utf8');fs.writeFileSync(p,f(s.replaceAll('\r','')).replaceAll('\n',s.includes('\r\n')?'\r\n':'\n'))}
edit('TerrainEditor',s=>s.replace('Dock = DockStyle.Right, Width = 230, ','').replace('Controls.Add(placesList);','AddNavigator();').replace('        art.EnsureMap(map, places);','        navigator.Invalidate();\n        art.EnsureMap(map, places);').replace('            terrainHints.Dispose();','            overview?.Dispose();\n            terrainHints.Dispose();'))
edit('TerrainEditorPlaces',s=>s.replace('        using var image = new Bitmap(Width, Height);',`        if (!testPlaces)
        {
            var bounds = NavigationBounds();
            var previous = Snapshot();
            Navigate(new(bounds.Right, bounds.Bottom), PointF.Empty);
            var frame = ViewportBounds(bounds);
            if (bounds.IsEmpty || Math.Abs(frame.Right - bounds.Right) > .01 ||
                Math.Abs(frame.Bottom - bounds.Bottom) > .01 || !Matches(previous) || camera.Zoom != 8)
                throw new InvalidOperationException("小地图导航、视野边界或笔刷隔离错误。");
            Navigate(new(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2), PointF.Empty);
        }
        using var image = new Bitmap(Width, Height);`))
