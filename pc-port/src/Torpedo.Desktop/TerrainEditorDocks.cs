using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class TerrainEditor
{
    private enum DockMode { Inspect, Set, Move, Delete }
    private readonly Dictionary<DockMode, Button> dockModeButtons = [];
    private readonly Dictionary<int, Button> dockPalette = [];
    private DockMode dockMode;
    private string? selectedPortName;
    private int dockSprite = 386;
    private RegionalPlace? draggedDock;

    private void AddDockTools(FlowLayoutPanel tools)
    {

        var strip = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new(0) };
        var modes = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, WrapContents = false };
        foreach (var (mode, symbol, label) in new[]
        {
            (DockMode.Inspect, "╱", "无操作"), (DockMode.Set, "+", "设置"),
            (DockMode.Move, "↔", "移动"), (DockMode.Delete, "×", "删除")
        })
        {
            var button = new Button { Text = symbol, AccessibleName = label, Size = new(46, 46),
                Margin = new(1), FlatStyle = FlatStyle.Flat, BackColor = BackColor,
                ForeColor = ForeColor, UseVisualStyleBackColor = false };
            button.Click += (_, _) => SetDockMode(mode);
            terrainHints.SetToolTip(button, label);
            dockModeButtons.Add(mode, button);
            modes.Controls.Add(button);
        }
        strip.Controls.Add(new Label { Text = "码头", AutoSize = true, Margin = new(10, 15, 4, 0) });
        strip.Controls.Add(modes);
        AddGroup("仰光港", [386, 387, 388, 389]);
        AddGroup("墨吉港", [392, 391, 393, 390]);
        void AddGroup(string name, int[] sprites)
        {
            var group = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, AutoSize = true, Margin = new(8, 0, 4, 0) };
            for (int index = 0; index < sprites.Length; index++)
            {
                int id = sprites[index];
                var tile = new Button { AccessibleName = $"{name}图块 {id}", Size = new(46, 46), FlatStyle = FlatStyle.Flat,
                    BackColor = BackColor, UseVisualStyleBackColor = false, Margin = new(1) };
                tile.Paint += (_, e) =>
                {
                    OriginalArt.Configure(e.Graphics);
                    double zoom = Math.Min((tile.ClientSize.Width - 8) / 24d, (tile.ClientSize.Height - 8) / 18d);
                    if (zoom > 0) art.Draw(e.Graphics, id, (tile.ClientSize.Width - 24 * zoom) / 2,
                        (tile.ClientSize.Height - 18 * zoom) / 2, zoom);
                };
                tile.Click += (_, _) => { SelectDockSprite(id); SetDockMode(DockMode.Set); };
                terrainHints.SetToolTip(tile, $"{name} · {id}");
                dockPalette.Add(id, tile);
                group.Controls.Add(tile, index % 2, index / 2);
            }
            strip.Controls.Add(group);
        }
        SelectDockSprite(dockSprite);
        tools.Controls.Add(strip);
        SetDockMode(DockMode.Inspect);
    }

    private void SetDockMode(DockMode mode)
    {
        bool changed = mode != dockMode;
        editPlaces = true;
        CancelDockMove();
        placeTool = null;
        view.Cursor = Cursors.Default;
        foreach (var button in terrainTools) MarkDockButton(button, false);
        foreach (var (id, button) in dockPalette) MarkDockButton(button, mode == DockMode.Set && id == dockSprite);
        if (changed)
        {
            dockMode = mode;
            RefreshPlaces();
        }
        foreach (var (tool, button) in dockModeButtons)
            MarkDockButton(button, tool == mode);
        status.Text = mode switch
        {
            DockMode.Set => "设置 · 选择图块素材，左键放置或替换。",
            DockMode.Move => "移动 · 用左键拖动图块，松开后落到目标格。",
            DockMode.Delete => "删除 · 左键删除图块。",
            _ => "无操作 · 点击选择港口或城市。",
        };
        view.Invalidate();
    }

    private void SelectDockSprite(int sprite)
    {
        dockSprite = sprite;
        foreach (var (id, button) in dockPalette)
            MarkDockButton(button, id == sprite);
    }

    private static void MarkDockButton(Button button, bool selected)
    {
        button.FlatAppearance.BorderSize = selected ? 3 : 1;
        button.FlatAppearance.BorderColor = selected ? Color.Gold : Color.FromArgb(86, 110, 116);
    }

    private static WorldPoint DockTileOrigin(WorldPoint point) =>
        new(Math.Floor(point.X / 24) * 24, Math.Floor(point.Y / 24) * 24);

    private void ClickDockTile(WorldPoint cell, RegionalPlace[] listed)
    {
        int index = Array.FindLastIndex(listed, tile => tile.Position == cell);
        placesList.SelectedIndex = index;
        var tile = index < 0 ? null : listed[index];
        switch (dockMode)
        {
            case DockMode.Set:
                string name = tile?.Name ?? selectedPortName ?? "自定义码头";
                var replacement = tile ?? new RegionalPlace(name, cell, false, dockSprite);
                ChangeDockTile(tile, replacement with { Name = name, TileSprite = dockSprite });
                break;
            case DockMode.Move when tile != null:
                draggedDock = tile;
                view.Capture = true;
                break;
            case DockMode.Delete when tile != null:
                DeletePlace();
                break;
        }
    }

    private void DropDockTile(WorldPoint position)
    {
        var tile = draggedDock;
        draggedDock = null;
        if (tile == null || !Inside(position)) { view.Invalidate(); return; }
        var cell = DockTileOrigin(position);
        if (tile.Position != cell) ChangeDockTile(tile, tile with { Position = cell });
    }

    private void CancelDockMove()
    {
        if (draggedDock == null) return;
        draggedDock = null;
        view.Capture = false;
        view.Invalidate();
    }

    private void ChangeDockTile(RegionalPlace? oldTile, RegionalPlace newTile)
    {
        if (!newTile.IsValid(map)) throw new ArgumentException("码头图块超出海图范围。");
        if (places.Any(p => p.TileSprite != 0 && p != oldTile && p.Position == newTile.Position))
            throw new ArgumentException("目标格已有建筑图块。");
        if (oldTile == null && places.Length >= RegionalPlace.MaximumCount) throw new ArgumentException("地点数量已达上限。");
        var before = Snapshot();
        places = oldTile == null ? [.. places, newTile] : places.Select(p => p == oldTile ? newTile : p).ToArray();
        Record(before);
        RefreshPlaces(newTile);
        view.Invalidate();
    }

    private void DrawDockCursor(Graphics graphics)
    {
        if (dockMode == DockMode.Inspect || hover is not Point pointer ||
            !Inside(World(pointer))) return;
        var cell = camera.WorldToScreen(DockTileOrigin(World(pointer)));
        if (draggedDock != null) art.Draw(graphics, draggedDock.TileSprite, cell.X, cell.Y, camera.Zoom);
        graphics.DrawRectangle(dockMode == DockMode.Delete ? Pens.OrangeRed : Pens.White,
            (float)cell.X, (float)cell.Y, (float)(24 * camera.Zoom), (float)(18 * camera.Zoom));
    }
}
