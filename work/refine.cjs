const fs=require('fs'),d='pc-port/src/Torpedo.Desktop/';
function change(name,fn){let path=d+name+'.cs',x=fs.readFileSync(path,'utf8');fs.writeFileSync(path,fn(x.replaceAll('\r','')).replaceAll('\n',x.includes('\r\n')?'\r\n':'\n'))}
change('TerrainEditor',s=>s.replace('Math.Max(118, TextRenderer.MeasureText(text, Font).Width + 34)','Math.Max(96, (int)Math.Ceiling(TextRenderer.MeasureText(text, Font).Width * 96d / DeviceDpi) + 18)').replace('Dock = DockStyle.Right, Width = 250','Dock = DockStyle.Right, Width = 230, BackColor = Color.FromArgb(22, 43, 50), ForeColor = Color.Wheat, IntegralHeight = false').replace('        map = new(state.Terrain, true);','        CancelDockMove();\n        placeTool = null; view.Cursor = Cursors.Default;\n        map = new(state.Terrain, true);').replace('        places = state.Places; RefreshPlaces();','        if (places != state.Places)\n        {\n            places = state.Places;\n            selectedPortName = null;\n            RefreshPlaces();\n        }').replace('if (dialog.ShowDialog(this) != DialogResult.OK || !Discard()) return;','if (dialog.ShowDialog(this) != DialogResult.OK) return;\n        const string suffix = ".places.json";\n        if (dialog.FileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) &&\n            !File.Exists(dialog.FileName[..^suffix.Length] + ".dat"))\n        {\n            if (MessageBox.Show(this, "未找到同名底图。用此文件替换当前海图的地点和建筑？", Text,\n                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;\n            var before = Snapshot();\n            places = RegionalChart.ImportPlaces(dialog.FileName, before.Terrain);\n            selectedPortName = null; SetDockMode(DockMode.Inspect); RefreshPlaces(); Record(before);\n            return;\n        }\n        if (!Discard()) return;').replace('if (editPlaces) PaintPlaces(graphics);','if (editPlaces) PaintPlaces(graphics);'))
change('TerrainEditorBrush',s=>s.replace('        placesList.Visible = false;',`        if (dockMode != DockMode.Inspect)
        {
            dockMode = DockMode.Inspect;
            RefreshPlaces();
        }`))
change('TerrainEditorDocks',s=>s.replace('        placesList.Visible = true;\n','').replace('bool changed = !editPlaces || mode != dockMode;', 'bool changed = mode != dockMode;'))
change('TerrainEditorPlaces',s=>s.replace('        if (!editPlaces) return;\n','').replace('private RegionalPlace? SelectedPlace => ListedPlaces.ElementAtOrDefault(placesList.SelectedIndex);','private RegionalPlace[] displayedPlaces = [];\n    private RegionalPlace? SelectedPlace => displayedPlaces.ElementAtOrDefault(placesList.SelectedIndex);').replace('        var names = ListedPlaces;\n        foreach (var place in names)', '        var names = displayedPlaces = ListedPlaces;\n        foreach (var place in names)').replace('        Record(before); RefreshPlaces(updated);','        if (old?.Name == selectedPortName) selectedPortName = updated.Port ? updated.Name : null;\n        Record(before); RefreshPlaces(updated);').replace('        places = places.Where(p => p != selected','        if (selected.TileSprite == 0 && selected.Name == selectedPortName) selectedPortName = null;\n        places = places.Where(p => p != selected'))
change('../Torpedo.Core/RegionalChart',s=>s.replace('    private static T Read<T>',`    public static RegionalPlace[] ImportPlaces(string path, byte[] terrain)
    {
        var chart = new RegionalChart(1, terrain, Read<RegionalPlace[]>(path));
        chart.Validate();
        return chart.Places;
    }

    private static T Read<T>`))
