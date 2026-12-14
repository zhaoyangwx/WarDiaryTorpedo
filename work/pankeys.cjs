let fs=require('fs'),d='pc-port/src/Torpedo.Desktop/';
function edit(name,fn){let p=d+name+'.cs',x=fs.readFileSync(p,'utf8');fs.writeFileSync(p,fn(x.replaceAll('\r','')).replaceAll('\n',x.includes('\r\n')?'\r\n':'\n'))}
edit('TerrainEditor',s=>s.replace(/        view.MouseWheel \+= [\s\S]*?        KeyDown \+=/,`        view.MouseWheel += (_, e) => ZoomView(e.Delta > 0, e.X, e.Y);
        BindNavigationKeys();
        KeyDown +=`).replace('        return base.ProcessCmdKey(ref msg, keyData);','        if (NavigationKey(keyData, Environment.TickCount64)) return true;\n        return base.ProcessCmdKey(ref msg, keyData);').replace('            overview?.Dispose();','            panTimer.Dispose();\n            overview?.Dispose();'))
edit('TerrainEditorNavigator',s=>s.replace('    private void AddNavigator()',`    private readonly Splitter sidebarGrip = new()
    {
        Dock = DockStyle.Right, Width = 6, BackColor = Color.FromArgb(74, 101, 110),
        AccessibleName = "调整右栏宽度"
    };

    private void AddNavigator()`).replace('        Controls.Add(sidebar);',`        Controls.Add(sidebarGrip);
        Controls.Add(sidebar);
        terrainHints.SetToolTip(sidebarGrip, "左右拖动调整小地图与列表宽度");
        void LimitSidebar()
        {
            sidebarGrip.MinSize = LogicalToDeviceUnits(128);
            sidebarGrip.MinExtra = LogicalToDeviceUnits(470);
            int maximum = Math.Max(sidebarGrip.MinSize, ClientSize.Width - sidebarGrip.Width - sidebarGrip.MinExtra);
            sidebar.Width = Math.Clamp(sidebar.Width, sidebarGrip.MinSize, maximum);
        }
        Shown += (_, _) => LimitSidebar();
        ClientSizeChanged += (_, _) => { if (Visible) LimitSidebar(); };
        sidebarGrip.SplitterMoved += (_, _) => { LimitSidebar(); view.Focus(); };`))
edit('TerrainEditorPlaces',s=>s.replace('view.Right != sidebar.Left || status.Right != sidebar.Left','sidebarGrip.Right != sidebar.Left || view.Right != sidebarGrip.Left || status.Right != sidebarGrip.Left').replace('            var bounds = NavigationBounds();\n            var previous = Snapshot();',`            int oldWidth = sidebar.Width;
            sidebarGrip.SplitPosition = oldWidth - 40;
            if (sidebar.Width != oldWidth - 40 || navigator.Width != placesList.Width)
                throw new InvalidOperationException("右栏宽度调整未同步。");
            sidebarGrip.SplitPosition = oldWidth;
            var bounds = NavigationBounds();
            var previous = Snapshot();
            var start = camera.Center;
            NavigationKey(Keys.D, 0);
            NavigationKey(Keys.D, 40);
            AdvancePan(100);
            if (camera.Center.X != start.X + 24) throw new InvalidOperationException("地图点动或重复按键错误。");
            AdvancePan(201);
            NavigationKey(Keys.Up, 201);
            StopPan();
            if (camera.Center != new WorldPoint(start.X + 72, start.Y - 24))
                throw new InvalidOperationException("地图长按平移或向上取整错误。");
            NavigationKey(Keys.OemMinus | Keys.Shift, 300);
            if (camera.Zoom != 4) throw new InvalidOperationException("键盘缩小失败。");
            NavigationKey(Keys.Add, 301);`))
