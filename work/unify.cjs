const fs=require('fs'),dir='pc-port/src/Torpedo.Desktop/';
function edit(file,fn){let x=fs.readFileSync(dir+file+'.cs','utf8');fs.writeFileSync(dir+file+'.cs',fn(x.replaceAll('\r\n','\n')).replaceAll('\n',x.includes('\r\n')?'\r\n':'\n'))}
edit('MainMenu',s=>s.replace(/^ +Action\("海图地点编辑器".*\n/m,'').replace('"地图编辑器", "海图地点编辑器",','"地图编辑器",'))
edit('MissionEditor',s=>s.replace('Filter = "区域海图 (*.dat)|*.dat"','Filter = RegionalChart.Filter').replace(/        if \(new FileInfo\(file.FileName\).Length > LegacyMap[\s\S]*?string mapName = Path.GetFileNameWithoutExtension\(file.FileName\);/,`        var chart = RegionalChart.Load(file.FileName);
        var map = new LegacyMap(chart.Terrain, true);
        var places = chart.Places;
        string mapName = Path.GetFileNameWithoutExtension(file.FileName);
        if (file.FileName.EndsWith(".places.json", StringComparison.OrdinalIgnoreCase))
            mapName = Path.GetFileNameWithoutExtension(mapName);`).replace('ex is IOException or ArgumentException','ex is IOException or InvalidDataException or ArgumentException'))
edit('TerrainEditor',s=>s.replace('    private readonly LegacyContent content;\n','').replace('private readonly bool editPlaces;', 'private bool editPlaces;').replace(/string root, bool editPlaces = false,[\s\S]*? charts = Path/,`string root)
    {
        this.root = root;
        charts = Path`).replace('currentTerrain ?? ','').replace(/        file = currentTerrainPath;\n        places = terrainContext \?\? \[\];\n/,'').replace(/        if \(editPlaces\)\n        \{[\s\S]*?        Controls.Add\(status\);/,`        Button("新建海图…", NewMap);
        Button("打开海图…", OpenTerrain);
        Button("另存为…", SaveAs);
        Button("撤销 Ctrl+Z", () => Restore(undo, redo));
        Button("重做 Ctrl+Y", () => Restore(redo, undo));
        Button("添加港口", () => PickPlace(true));
        Button("添加城市", () => PickPlace(false));
        Button("编辑选中", EditSelectedPlace);
        Button("删除选中", DeletePlace);
        tools.SetFlowBreak(tools.Controls[^1], true);
        tools.Controls.Add(new Label { Text = "地形", AutoSize = true, Margin = new(6, 15, 4, 0) });
        AddTerrainTools(tools);
        brush.Margin = new Padding(6, 12, 6, 4);
        tools.Controls.Add(new Label { Text = "宽度", AutoSize = true, Margin = new(6, 15, 0, 0) });
        tools.Controls.Add(brush);
        tools.Controls.Add(grid);
        grid.CheckedChanged += (_, _) => view.Invalidate();
        brush.ValueChanged += (_, _) => view.Invalidate();
        AddDockTools(tools);
        placesList.SelectedIndexChanged += (_, _) =>
        {
            if (SelectedPlace is { Port: true, TileSprite: 0 } port) selectedPortName = port.Name;
            view.Invalidate();
        };
        placesList.DoubleClick += (_, _) => Safe(EditSelectedPlace);
        Controls.Add(view);
        Controls.Add(placesList);
        Controls.Add(status);`).replaceAll('if (editPlaces) SetDockMode','SetDockMode').replace('editPlaces ? places.SequenceEqual(previous.Places) :','places.SequenceEqual(previous.Places) &&').replace('if (editPlaces) { places = state.Places; RefreshPlaces(); }\n        else map = new(state.Terrain, true);','map = new(state.Terrain, true);\n        places = state.Places; RefreshPlaces();').replace('ex is IOException or','ex is IOException or InvalidDataException or').replace('editPlaces ? "海图地点编辑器" : "地图编辑器"','"地图编辑器"').replace('if (editPlaces) PaintPlaces(graphics);\n        else\n        {\n            if (grid.Checked) DrawGrid(graphics);','if (grid.Checked) DrawGrid(graphics);\n        if (editPlaces) PaintPlaces(graphics);\n        else\n        {').replace(/    private LegacyMap ReadMap[\s\S]*?    private void NewMap/,`    private void OpenTerrain()
    {
        using var dialog = new OpenFileDialog { Filter = RegionalChart.Filter,
            InitialDirectory = Directory.Exists(charts) ? charts : Path.Combine(AppContext.BaseDirectory, "regions") };
        if (dialog.ShowDialog(this) != DialogResult.OK || !Discard()) return;
        var chart = RegionalChart.Load(dialog.FileName);
        map = new(chart.Terrain, true);
        places = chart.Places;
        ResetHistory(dialog.FileName);
    }
    private void NewMap`).replace('map = new(LegacyMap.CreateBlank','places = [];\n        map = new(LegacyMap.CreateBlank').replace(/            FileName = file == null[\s\S]*?\n        };/,`            FileName = file == null ? "自定义海图.chart" : Path.GetFileNameWithoutExtension(
                file.EndsWith(".places.json", StringComparison.OrdinalIgnoreCase) ? Path.GetFileNameWithoutExtension(file) : file) + ".chart",
            DefaultExt = "chart", Filter = "单文件海图 (*.chart)|*.chart"
        };`).replace(/        string temporary =[\s\S]*?baseline = Snapshot\(\); file = path; UpdateStatus\(\);/,`        var state = Snapshot();
        new RegionalChart(1, state.Terrain, state.Places).Save(path);
        baseline = state; file = path; UpdateStatus();`))
edit('TerrainEditorBrush',s=>s.replace('        selectedDepth = value;',`        if (value < 0) { SetDockMode(DockMode.Inspect); return; }
        CancelDockMove();
        placeTool = null;
        editPlaces = false;
        view.Cursor = Cursors.Default;
        placesList.Visible = false;
        foreach (var button in dockModeButtons.Values.Concat(dockPalette.Values)) MarkDockButton(button, false);
        selectedDepth = value;
        UpdateStatus();`))
edit('TerrainEditorDocks',s=>s.replace('        tools.SetFlowBreak(tools.Controls[^1], true);','').replace('        strip.Controls.Add(modes);','        strip.Controls.Add(new Label { Text = "码头", AutoSize = true, Margin = new(10, 15, 4, 0) });\n        strip.Controls.Add(modes);').replace('        if (mode != dockMode)\n        {\n            CancelDockMove();','        bool changed = !editPlaces || mode != dockMode;\n        editPlaces = true;\n        CancelDockMove();\n        placeTool = null;\n        view.Cursor = Cursors.Default;\n        placesList.Visible = true;\n        foreach (var button in terrainTools) MarkDockButton(button, false);\n        foreach (var (id, button) in dockPalette) MarkDockButton(button, mode == DockMode.Set && id == dockSprite);\n        if (changed)\n        {').replace('            placeTool = null;\n            view.Cursor = Cursors.Default;\n',''))
edit('TerrainEditorPlaces',s=>s.replace('using System.Text.Json;\n','').replace('    private string? terrainPath;\n','').replace(/    private void ChooseBase[\s\S]*?    private void PaintPlaces/,'    private void PaintPlaces').replace('SmokeEdit(string output)','SmokeEdit(string output, bool testPlaces)').replace('if (editPlaces)','if (testPlaces)').replace(/            using var terrainWindow[\s\S]*?            finally \{ File.Delete\(path\); \}/,`            int originalDepth = map.DepthAt(600, 600);
            int changedDepth = (originalDepth + 1) % 4;
            SelectTerrain(changedDepth);
            var before = Snapshot();
            PaintStroke(new(600, 600));
            Record(before);
            SetDockMode(DockMode.Set);
            Restore(undo, redo);
            if (map.DepthAt(600, 600) != originalDepth || !places.SequenceEqual(contentBefore))
                throw new InvalidOperationException("跨笔刷撤销错误。");
            Restore(redo, undo);
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".chart");
            try
            {
                new RegionalChart(1, Snapshot().Terrain, places).Save(path);
                var loaded = RegionalChart.Load(path);
                if (new LegacyMap(loaded.Terrain, true).DepthAt(600, 600) != changedDepth ||
                    !loaded.Places.SequenceEqual(contentBefore) || camera.Center != cameraBefore)
                    throw new InvalidOperationException("单文件海图往返或视野保持错误。");
            }
            finally { File.Delete(path); }`))
edit('Program',s=>s.replace('new TerrainEditor(content, root, editPlaces)','new TerrainEditor(content, root)').replace('"terrain-editor.png"));','"terrain-editor.png"), editPlaces);'))
