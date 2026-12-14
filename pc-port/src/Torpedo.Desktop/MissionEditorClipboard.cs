using System.Text.Json;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class MissionEditor
{
    private sealed record CopiedItem(object Snapshot, WorldPoint Offset);
    private CopiedItem[] clipboard = [];
    private Point? lastMapPointer;

    private WorldPoint MouseAnchor()
    {
        var pointer = sea.PointToClient(Cursor.Position);
        if (sea.ClientRectangle.Contains(pointer)) lastMapPointer = pointer;
        return lastMapPointer is Point last && sea.ClientRectangle.Contains(last)
            ? sea.Camera.MapPoint(new(last.X, last.Y)) : sea.Camera.Center;
    }

    private static T Clone<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))!;

    private void CopySelected(WorldPoint anchor)
    {
        if (selection.Count == 0) throw new ArgumentException("请先选择要复制的船只、事件或航点。");
        clipboard = selection.Select(item =>
        {
            var position = Position(item);
            object snapshot = item switch
            {
                Vessel { Id: > 0 } ship => Clone(ship),
                RuntimeEvent { Id: >= 2 } ev => Clone(ev),
                RoutePoint point => point,
                _ => throw new ArgumentException("玩家潜艇和系统保留事件不能复制。")
            };
            return new CopiedItem(snapshot, new(position.X - anchor.X, position.Y - anchor.Y));
        }).ToArray();
        status.Text = $"已复制 {clipboard.Length} 个对象。移动鼠标后按 Ctrl+V 粘贴。";
    }

    private void Paste(WorldPoint anchor)
    {
        if (clipboard.Length == 0) throw new ArgumentException("请先复制对象。");
        var state = scene.State;
        var items = clipboard.Select(item => (item.Snapshot, Position: new WorldPoint(
            anchor.X + item.Offset.X, anchor.Y + item.Offset.Y))).ToArray();
        if (items.Any(item => item.Position.X < 0 || item.Position.X >= scene.Map.Width ||
            item.Position.Y < 0 || item.Position.Y >= scene.Map.Height))
            throw new ArgumentException("有对象将落在地图外。请移动鼠标后重试。");
        var ships = items.Select(item => item.Snapshot).OfType<Vessel>().ToArray();
        var events = items.Select(item => item.Snapshot).OfType<RuntimeEvent>().ToArray();
        if (state.Vessels.Count + ships.Length > 4096 || state.Events.Count + events.Length > 2000)
            throw new ArgumentException("粘贴后会超过船只或事件数量上限。");
        foreach (var group in items.Select(item => item.Snapshot).OfType<RoutePoint>().GroupBy(p => (p.Source, p.Route)))
        {
            var (source, route) = group.Key;
            if (!state.CustomRoutes.TryGetValue(source, out var routes) || route >= routes.Length)
                throw new ArgumentException("要粘贴航点的航线已不存在。");
            if (routes[route].Length + group.Count() > 1000)
                throw new ArgumentException("粘贴后航线会超过 1000 个航点。");
        }

        int nextShip = state.Vessels.Max(v => v.Id);
        int nextEvent = Math.Max(50, state.Events.Max(e => e.Id));
        var shipIds = ships.ToDictionary(v => v.Id, _ => checked(++nextShip));
        var eventIds = events.ToDictionary(e => e.Id, _ => checked(++nextEvent));
        int ShipId(int id) => shipIds.GetValueOrDefault(id, id);
        int EventId(int id) => eventIds.GetValueOrDefault(id, id);
        List<object> pasted = [];
        Dictionary<(int Source, int Route), List<WorldPoint>> newPoints = [];
        foreach (var item in items)
        {
            switch (item.Snapshot)
            {
                case Vessel originalShip:
                    var ship = Clone(originalShip);
                    ship.Id = ShipId(originalShip.Id);
                    ship.Position = item.Position;
                    ship.EventId = EventId(originalShip.EventId);
                    ship.EscortLeaderId = ShipId(originalShip.EscortLeaderId);
                    ship.TargetId = ShipId(originalShip.TargetId);
                    if (ship.Route >= 0 && (!state.CustomRoutes.TryGetValue(ship.RouteSource, out var routes) || ship.Route >= routes.Length))
                        throw new ArgumentException("复制的船只使用了已删除的航线。");
                    pasted.Add(ship);
                    break;
                case RuntimeEvent originalEvent:
                    var ev = Clone(originalEvent);
                    ev.Id = EventId(originalEvent.Id);
                    ev.Definition = ev.Definition with { Position = item.Position };
                    ev.Links = ev.Links.Select(ids => ids.Select(EventId).ToArray()).ToArray();
                    ev.DeleteLinks = ev.DeleteLinks.Select(EventId).ToArray();
                    ev.SourceMinefieldId = EventId(ev.SourceMinefieldId);
                    ev.DepartedActors = ev.DepartedActors.Select(ShipId).ToHashSet();
                    int parameter = TargetShipParameter(ev.Definition);
                    if (parameter >= 0 && parameter < ev.Definition.Parameters.Length &&
                        ev.Definition.Parameters[parameter] != 255 &&
                        shipIds.TryGetValue(ev.ShipOffset + ev.Definition.Parameters[parameter], out int target))
                    {
                        ev.ShipOffset = target;
                        ev.Definition.Parameters[parameter] = 0;
                    }
                    pasted.Add(ev);
                    break;
                case RoutePoint point:
                    var key = (point.Source, point.Route);
                    if (!newPoints.TryGetValue(key, out var points)) newPoints.Add(key, points = []);
                    pasted.Add(new RoutePoint(point.Source, point.Route,
                        state.CustomRoutes[point.Source][point.Route].Length + points.Count));
                    points.Add(item.Position);
                    break;
            }
        }
        state.Vessels.AddRange(pasted.OfType<Vessel>());
        state.Events.AddRange(pasted.OfType<RuntimeEvent>());
        foreach (var ((source, route), points) in newPoints)
            state.CustomRoutes[source][route] = [.. state.CustomRoutes[source][route], .. points];
        Commit();
        selection.Clear();
        selection.AddRange(pasted);
        Rebuild();
        UpdateSelection();
        status.Text = $"已粘贴 {pasted.Count} 个对象。Ctrl+Z 可撤销整组粘贴。";
    }

    internal void SmokeClipboard(string? path)
    {
        var ship = scene.State.Vessels[1];
        var ev = scene.State.Events.First(item => item.Id == ship.EventId || item.Id == 2);
        var point = new RoutePoint(0, 0, 0);
        ship.Position = new(600, 600);
        ship.EventId = ev.Id;
        ev.Definition = ev.Definition with { Position = new(636, 636) };
        ev.Links[1] = [ev.Id];
        scene.State.CustomRoutes[0][0][0] = new(648, 612);
        ResetHistory();
        SelectObject(ship, false);
        SelectObject(ev, false, true);
        SelectObject(point, false, true);
        CopySelected(new(570, 580));
        int ships = scene.State.Vessels.Count, events = scene.State.Events.Count;
        int waypoints = scene.State.CustomRoutes[0][0].Length;
        Paste(new(450, 656));
        var copiedShip = selection.OfType<Vessel>().Single();
        var copiedEvent = selection.OfType<RuntimeEvent>().Single();
        if (copiedShip.Position != new WorldPoint(480, 676) || copiedEvent.Definition.Position != new WorldPoint(516, 712) ||
            copiedEvent.Links[1].Single() != copiedEvent.Id || copiedShip.EventId != copiedEvent.Id ||
            scene.State.CustomRoutes[0][0][^1] != new WorldPoint(528, 688))
            throw new InvalidOperationException("批量粘贴坐标或事件引用错误。");
        Undo();
        if (selection.Count != 3 || scene.State.Vessels.Count != ships || scene.State.Events.Count != events ||
            scene.State.CustomRoutes[0][0].Length != waypoints)
            throw new InvalidOperationException("批量粘贴撤销错误。");
        Redo();
        if (selection.Count != 3 || scene.State.Vessels.Count != ships + 1 || scene.State.Events.Count != events + 1 ||
            scene.State.CustomRoutes[0][0].Length != waypoints + 1)
            throw new InvalidOperationException("批量粘贴重做错误。");
        sea.Focus();
        var lens = sea.Camera;
        var oldZoom = lens.IsFit ? 0 : lens.Zoom;
        lens.SelectScale(scene.Map, 8, default);
        sea.CenterOn(new(510, 690));
        navigation.NavigationKey(Keys.D, 0);
        navigation.NavigationKey(Keys.Up, 0);
        navigation.AdvancePan(101);
        navigation.StopPan();
        if (lens.Center != new WorldPoint(558, 642) || navigation.NavigationKey(Keys.Control | Keys.S, 102))
            throw new InvalidOperationException("关卡编辑器方向键、WASD 或保存快捷键冲突。");
        navigation.NavigationKey(Keys.OemMinus | Keys.Shift, 110);
        navigation.NavigationKey(Keys.A, 120);
        navigation.StopPan();
        if (lens.Zoom != 4 || lens.Center != new WorldPoint(510, 642))
            throw new InvalidOperationException("关卡编辑器缩小或平移步长错误。");
        navigation.NavigationKey(Keys.Add, 130);
        if (lens.Zoom != 8 || selection.Count != 3) throw new InvalidOperationException("关卡编辑器放大或选择错误。");
        lens.SelectScale(scene.Map, oldZoom, default);
        sea.CenterOn(new(510, 690));
        Application.DoEvents();
        if (path == null)
        {
            dirty = false;
            sea.Refresh();
            if (sea is not Direct2DSeaCanvas { EditorFrameRendered: true })
                throw new InvalidOperationException("Direct2D 关卡编辑器未绘制编辑层。");
            var before = sea.Camera.Center;
            UseCompatibleRenderer();
            sea.Refresh();
            if (sea is not SeaCanvas || !sea.EditorMode || sea.Camera.Center != before ||
                selection.Count != 3 || !selection.OfType<RuntimeEvent>().Any())
                throw new InvalidOperationException("编辑器兼容渲染回退未保留视野或选择。");
            return;
        }
        using var preview = new Bitmap(Width, Height);
        DrawToBitmap(preview, new Rectangle(Point.Empty, preview.Size));
        preview.Save(path);
        dirty = false;
    }
}
