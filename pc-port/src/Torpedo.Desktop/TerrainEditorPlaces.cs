using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class TerrainEditor
{
    private RegionalPlace[] NamedPlaces => places.Where(p => p.TileSprite == 0).ToArray();
    private RegionalPlace[] ListedPlaces => dockMode != DockMode.Inspect
        ? places.Where(p => p.TileSprite is >= 386 and <= 393).ToArray() : NamedPlaces;
    private RegionalPlace[] displayedPlaces = [];
    private RegionalPlace? SelectedPlace => displayedPlaces.ElementAtOrDefault(placesList.SelectedIndex);

    private void RefreshPlaces(RegionalPlace? selected = null)
    {
        placesList.BeginUpdate();
        placesList.Items.Clear();
        var names = displayedPlaces = ListedPlaces;
        foreach (var place in names) placesList.Items.Add(place.TileSprite == 0
            ? (place.Port ? "港口 · " : "城市 · ") + place.Name
            : $"{place.Name} · {place.TileSprite} ({place.Position.X / 24},{place.Position.Y / 24})");
        if (selected != null) placesList.SelectedIndex = Array.IndexOf(names, selected);
        placesList.EndUpdate();
    }
    private void PaintPlaces(Graphics graphics)
    {
        var selected = SelectedPlace;
        if (camera.Zoom < .5)
        {
            foreach (var place in places)
            {
                if (place != selected && (!place.Port || place.TileSprite != 0)) continue;
                var pos = camera.WorldToScreen(place.Position);
                if (place == selected) graphics.DrawEllipse(Pens.White, (float)pos.X - 5, (float)pos.Y - 5, 10, 10);
                graphics.FillRectangle(Brushes.Gold, (float)pos.X, (float)pos.Y, 2, 2);
            }
            return;
        }
        if (selected is { TileSprite: > 0 })
        {
            var corner = camera.WorldToScreen(selected.Position);
            graphics.DrawRectangle(Pens.Gold, (float)corner.X, (float)corner.Y,
                (float)(24 * camera.Zoom), (float)(18 * camera.Zoom));
        }
        DrawDockCursor(graphics);
        foreach (var place in places)
        {
            if (place.TileSprite != 0) continue;
            var p = camera.WorldToScreen(place.Position);
            if (p.X < 0 || p.X >= view.Width || p.Y < 0 || p.Y >= view.Height) continue;
            bool current = place == selected;
            var marker = place.Port ? Brushes.Gold : Brushes.Bisque;
            graphics.FillRectangle(marker, (float)p.X - 3, (float)p.Y - 3, 6, 6);
            if (current) graphics.DrawEllipse(Pens.White, (float)p.X - 8, (float)p.Y - 8, 16, 16);
            if (current || camera.Zoom >= 2)
                TextRenderer.DrawText(graphics, place.Name, Font, new Point((int)p.X + 8, (int)p.Y),
                    place.Port ? Color.Gold : Color.Bisque, Color.FromArgb(14, 30, 38), TextFormatFlags.NoPrefix);
        }
    }
    private void PickPlace(bool port)
    {
        SetDockMode(DockMode.Inspect);
        placeTool = port;
        view.Cursor = Cursors.Cross;
        status.Text = port ? "点击底图放置港口，Esc 取消。" : "点击底图放置城市，Esc 取消。";
    }
    private void ClickPlace(WorldPoint point)
    {
        if (placeTool is bool port)
        {
            placeTool = null; view.Cursor = Cursors.Default; UpdateStatus();
            if (EditPlaceDialog(new("", point, port)) is RegionalPlace place) ChangePlace(null, place);
            return;
        }
        var names = ListedPlaces;
        if (dockMode != DockMode.Inspect)
        {
            ClickDockTile(DockTileOrigin(point), names);
            return;
        }
        var nearest = names.Select((place, index) => (index, Distance: map.Distance(place.Position, point)))
            .Where(candidate => candidate.Distance < 12 / camera.Zoom).OrderBy(candidate => candidate.Distance).FirstOrDefault((-1, 0d));
        if (nearest.Item1 >= 0) placesList.SelectedIndex = nearest.Item1;
    }
    private void EditSelectedPlace()
    {
        var old = SelectedPlace ?? throw new ArgumentException("请先选择一个地点。");
        if (old.TileSprite != 0)
        {
            SelectDockSprite(old.TileSprite);
            SetDockMode(DockMode.Set);
            status.Text = "选择素材后点击原格换图；移动图块请切换为「移动」。";
            return;
        }
        if (EditPlaceDialog(old) is RegionalPlace edited) ChangePlace(old, edited);
    }
    private RegionalPlace? EditPlaceDialog(RegionalPlace place)
    {
        using var dialog = new Form { Text = "编辑地点", ClientSize = new(400, 260), StartPosition = FormStartPosition.CenterParent,
            AutoScaleMode = AutoScaleMode.Dpi, Font = Font };
        var form = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new(10) };
        var name = new TextBox { Text = place.Name, MaxLength = 200, Dock = DockStyle.Fill };
        var port = new CheckBox { Text = "港口", Checked = place.Port, AutoSize = true };
        var x = new NumericUpDown { DecimalPlaces = 1, Maximum = map.Width - .1m, Value = Math.Min(map.Width - .1m, (decimal)place.Position.X), Dock = DockStyle.Fill };
        var y = new NumericUpDown { DecimalPlaces = 1, Maximum = map.Height - .1m, Value = Math.Min(map.Height - .1m, (decimal)place.Position.Y), Dock = DockStyle.Fill };
        var okay = new Button { Text = "确认", DialogResult = DialogResult.OK, AutoSize = true };
        form.Controls.Add(new Label { Text = "名称", AutoSize = true }, 0, 0); form.Controls.Add(name, 1, 0);
        form.Controls.Add(new Label { Text = "类型", AutoSize = true }, 0, 1); form.Controls.Add(port, 1, 1);
        form.Controls.Add(new Label { Text = "横坐标", AutoSize = true }, 0, 2); form.Controls.Add(x, 1, 2);
        form.Controls.Add(new Label { Text = "纵坐标", AutoSize = true }, 0, 3); form.Controls.Add(y, 1, 3);
        form.Controls.Add(okay, 1, 4);
        dialog.Controls.Add(form); dialog.AcceptButton = okay;
        return dialog.ShowDialog(this) == DialogResult.OK ? new(name.Text.Trim(), new((double)x.Value, (double)y.Value), port.Checked) : null;
    }
    private void ChangePlace(RegionalPlace? old, RegionalPlace updated)
    {
        if (!updated.IsValid(map) || NamedPlaces.Any(p => p != old && p.Name == updated.Name))
            throw new ArgumentException("地点须有唯一名称，坐标也须位于海图中。");
        if (old == null && places.Length >= RegionalPlace.MaximumCount) throw new ArgumentException("地点数量已达上限。");
        var before = Snapshot();
        var result = places.Select(p =>
        {
            if (p == old) return updated;
            if (old == null || p.TileSprite == 0 || p.Name != old.Name) return p;
            var x = p.Position.X + 24 * (Math.Floor(updated.Position.X / 24) - Math.Floor(old.Position.X / 24));
            var y = p.Position.Y + 24 * (Math.Floor(updated.Position.Y / 24) - Math.Floor(old.Position.Y / 24));
            return p with { Name = updated.Name, Position = new(x, y) };
        }).ToArray();
        if (result.Any(p => !p.IsValid(map))) throw new ArgumentException("关联建筑移出海图，请调整坐标。");
        places = old == null ? [.. result, updated] : result;
        if (old?.Name == selectedPortName) selectedPortName = updated.Port ? updated.Name : null;
        Record(before); RefreshPlaces(updated); view.Invalidate();
    }
    private void DeletePlace()
    {
        var selected = SelectedPlace ?? throw new ArgumentException("请先选择一个地点。");
        var before = Snapshot();
        if (selected.TileSprite == 0 && selected.Name == selectedPortName) selectedPortName = null;
        places = places.Where(p => p != selected && (selected.TileSprite != 0 || p.TileSprite == 0 || p.Name != selected.Name)).ToArray();
        Record(before); RefreshPlaces(); view.Invalidate();
    }

    internal void SmokeEdit(string output, bool testPlaces)
    {
        var sidebar = navigator.Parent!;
        var initialMap = map;
        map = new(LegacyMap.CreateBlank(1001, 501), true);
        ResetCamera();
        var wide = NavigationBounds();
        if (wide.Width + 2 != placesList.Width || Math.Abs(wide.Height - wide.Width * .375) > .5)
            throw new InvalidOperationException("横向小地图未按列表宽度等比缩放。");
        foreach (double zoom in Camera.ZoomLevels)
        {
            camera.SetZoom(zoom, new(view.Width / 2d, view.Height / 2d));
            var center = camera.Center;
            navigation.NavigationKey(Keys.Right, 0);
            navigation.NavigationKey(Keys.W, 0);
            navigation.StopPan();
            var screen = camera.WorldToScreen(center);
            if (screen.X != view.Width / 2d - 192 || screen.Y != view.Height / 2d + 144)
                throw new InvalidOperationException($"地图在 {zoom}× 下的键盘平移距离错误。");
        }
        map = initialMap;
        ResetCamera();
        var portrait = NavigationBounds();
        if (Math.Abs(portrait.Height - portrait.Width * .75 * map.Height / map.Width) > 1 ||
            (placesList.Width - 2) * .75 * map.Height / map.Width <= navigator.Height - 1.5 &&
            portrait.Width + 2 != placesList.Width)
            throw new InvalidOperationException("纵向小地图比例或宽度错误。");
        if (sidebar.Top != 0 || sidebar.Bottom != ClientSize.Height || sidebar.Right != ClientSize.Width ||
            sidebarGrip.Right != sidebar.Left || view.Right != sidebarGrip.Left || status.Right != sidebarGrip.Left || view.Bottom != status.Top ||
            navigator.Bottom != placesList.Top || placesList.Bottom != sidebar.Height)
            throw new InvalidOperationException("地图编辑器侧栏或画布布局错误。");
        if (testPlaces)
        {
            var added = new RegionalPlace("试验港", new(map.Width / 2d, map.Height / 2d), true);
            ChangePlace(null, added);
            var moved = added with { Name = "试验港（移动后）", Position = new(added.Position.X + 24, added.Position.Y) };
            ChangePlace(added, moved);
            Restore(undo, redo);
            if (NamedPlaces.Single() != added) throw new InvalidOperationException("地点撤销错误。");
            Restore(redo, undo);
            if (NamedPlaces.Single() != moved || !Snapshot().Terrain.SequenceEqual(baseline.Terrain))
                throw new InvalidOperationException("地点重做或底图隔离错误。");
            RefreshPlaces(moved);
            SetDockMode(DockMode.Set);
            SelectDockSprite(392);
            var from = DockTileOrigin(moved.Position);
            var to = new WorldPoint(from.X + 24, from.Y);
            ClickDockTile(from, ListedPlaces);
            SetDockMode(DockMode.Move);
            ClickDockTile(from, ListedPlaces);
            DropDockTile(to);
            view.Capture = false;
            if (ListedPlaces.Single() is not { TileSprite: 392 } movedTile || movedTile.Position != to)
                throw new InvalidOperationException("码头图块设置或拖动错误。");
            SetDockMode(DockMode.Delete);
            ClickDockTile(to, ListedPlaces);
            if (ListedPlaces.Length != 0) throw new InvalidOperationException("码头图块删除错误。");
            Restore(undo, redo);
            if (ListedPlaces.Single().Position != to || !Snapshot().Terrain.SequenceEqual(baseline.Terrain))
                throw new InvalidOperationException("码头图块撤销或底图隔离错误。");
            RefreshPlaces(movedTile);
            SetDockMode(DockMode.Inspect);
            if (ListedPlaces.Single() != moved) throw new InvalidOperationException("无操作应恢复地点点选。");
            var contentBefore = places;
            var cameraBefore = camera.Center;
            int originalDepth = map.DepthAt(600, 600);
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
            finally { File.Delete(path); }
        }
        else
        {
            var before = Snapshot();
            int old = map.DepthAt(600, 600), value = (old + 1) % 4;
            map.PaintDepth(50, 50, value);
            Record(before);
            var key = new Message();
            ProcessCmdKey(ref key, Keys.Control | Keys.Z);
            if (map.DepthAt(600, 600) != old) throw new InvalidOperationException("地形撤销错误。");
            ProcessCmdKey(ref key, Keys.Control | Keys.Y);
            var exported = new LegacyMap(Snapshot().Terrain, true);
            if (exported.DepthAt(600, 600) != value || places.Length != 0)
                throw new InvalidOperationException("地形数据往返或地点隔离错误。");
            if (!grid.Checked || terrainTools.Count != 5) throw new InvalidOperationException("地形图标或默认网格缺失。");
            camera.Center = new(600, 600);
            hover = new(view.Width / 2, view.Height / 2);
            camera.SetZoom(8, new(hover.Value.X, hover.Value.Y));
            brush.Value = 3;
            SelectTerrain(-1);
            PointerDown(view, new MouseEventArgs(MouseButtons.Left, 1, hover.Value.X, hover.Value.Y, 0));
            if (stroke != null) throw new InvalidOperationException("未选择地形时仍开始绘制。");
            SelectTerrain(3);
        }
        if (!testPlaces)
        {
            int oldWidth = sidebar.Width;
            sidebarGrip.SplitPosition = oldWidth - 40;
            if (sidebar.Width != oldWidth - 40 || navigator.Width != placesList.Width)
                throw new InvalidOperationException("右栏宽度调整未同步。");
            sidebarGrip.SplitPosition = oldWidth;
            var bounds = NavigationBounds();
            var previous = Snapshot();
            var start = camera.Center;
            navigation.NavigationKey(Keys.D, 0);
            navigation.NavigationKey(Keys.D, 40);
            navigation.AdvancePan(100);
            if (camera.Center.X != start.X + 24) throw new InvalidOperationException("地图点动或重复按键错误。");
            navigation.AdvancePan(201);
            navigation.NavigationKey(Keys.Up, 201);
            navigation.StopPan();
            if (camera.Center != new WorldPoint(start.X + 72, start.Y - 24))
                throw new InvalidOperationException("地图长按平移或向上取整错误。");
            navigation.NavigationKey(Keys.OemMinus | Keys.Shift, 300);
            if (camera.Zoom != 4) throw new InvalidOperationException("键盘缩小失败。");
            navigation.NavigationKey(Keys.Add, 301);
            Navigate(new(bounds.Right, bounds.Bottom), PointF.Empty);
            var frame = ViewportBounds(bounds);
            if (bounds.IsEmpty || Math.Abs(frame.Right - bounds.Right) > .01 ||
                Math.Abs(frame.Bottom - bounds.Bottom) > .01 || !Matches(previous) || camera.Zoom != 8)
                throw new InvalidOperationException("小地图导航、视野边界或笔刷隔离错误。");
            Navigate(new(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2), PointF.Empty);
        }
        using var image = new Bitmap(Width, Height);
        DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
        image.Save(output);
        var worldPath = Path.Combine(charts, "world.chart");
        if (!testPlaces && File.Exists(worldPath))
        {
            var chart = RegionalChart.Load(worldPath);
            map = new(chart.Terrain, true, chart.WrapX);
            places = chart.Places;
            ResetHistory(worldPath);
            foreach (double scale in new[] { 0d, .5 })
            {
                camera.SelectScale(map, scale, default);
                camera.Center = scale == 0 ? new(map.Width * .75, map.Height / 2) : new(0, map.Height * .135);
                camera.Constrain(map);
                view.Refresh();
                DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                image.Save(Path.Combine(Path.GetDirectoryName(output)!, scale == 0 ? "world-fit.png" : "world-edge.png"));
            }
        }
        baseline = Snapshot();
    }
}
