namespace Torpedo.Core;

public sealed record RegionalHuntSettings(WorldPoint OriginalOrigin, int NorthwestRoute, int SoutheastRoute, int ReinforcementFallbackEvent);

public sealed record RegionalPlace(string Name, WorldPoint Position, bool Port, int TileSprite = 0, bool OverlayOnly = false,
    int QuarterTurns = 0, bool MirrorX = false)
{
    public const int MaximumCount = 16000;
    public bool IsValid(LegacyMap map) =>
        !string.IsNullOrWhiteSpace(Name) && Name.Length <= 200 &&
        Position.X >= 0 && Position.Y >= 0 && Position.X < map.Width && Position.Y < map.Height &&
        (QuarterTurns == 0 || OverlayOnly && TileSprite is >= 386 and <= 393 && QuarterTurns is >= 1 and <= 3) &&
        (!MirrorX || !OverlayOnly && TileSprite is >= 386 and <= 393) &&
        (TileSprite == 0 && !OverlayOnly || (TileSprite == 337 || TileSprite is >= 386 and <= 393) &&
            Position.X % 24 == 0 && Position.Y % 24 == 0);
}

public sealed partial class Simulation
{
    private WorldPoint OriginalMapPoint(double x, double y)
    {
        var origin = State.RegionalHunt?.OriginalOrigin ?? default;
        return new(x + origin.X, y + origin.Y);
    }
    public void StartRegionalHunt(byte[] terrain, string name, WorldPoint origin, bool realistic)
    {
        var map = new LegacyMap(terrain, true);
        if (origin.X < 0 || origin.Y < 0 || origin.X % 24 != 0 || origin.Y % 24 != 0 ||
            origin.X + Content.Map.Width > map.Width || origin.Y + Content.Map.Height > map.Height ||
            !map.Crop((int)origin.X / 24, (int)origin.Y / 24, Content.Map.Columns, Content.Map.Rows)
                .AsSpan().SequenceEqual(Content.ResourceBytes(31)))
            throw new ArgumentException("区域底图与原版自由猎杀战区不匹配。");
        Start(0, realistic);
        Map = map;
        State.CustomMap = terrain;
        State.CustomMissionName = name;
        WorldPoint Offset(WorldPoint point) => new(point.X + origin.X, point.Y + origin.Y);
        State.CustomRoutes[0] = Content.Missions[0].Routes.Select(route => route.Select(Offset).ToArray()).ToArray();
        foreach (var ship in State.Vessels) ship.Position = Offset(ship.Position);
        foreach (var item in State.Events.Where(e => e.Id >= 2))
            item.Definition = item.Definition with { Position = Offset(item.Definition.Position) };
        State.ReferenceCenter = Offset(State.ReferenceCenter ?? Content.Missions[0].Start);
    }
    public void StartRegion(byte[] terrain, string name, bool wrapX = false)
    {
        var map = new LegacyMap(terrain, true, wrapX);
        var center = new WorldPoint(map.Width / 2d, map.Height / 2d);
        var start = Enumerable.Range(0, map.Columns - 1)
            .SelectMany(x => Enumerable.Range(0, map.Rows - 1).Select(y => new WorldPoint(x * 24 + 12, y * 24 + 12)))
            .Where(p => map.DepthAt(p.X, p.Y) <= 1)
            .OrderBy(p => p.Distance(center)).Select(p => (WorldPoint?)p).FirstOrDefault()
            ?? throw new ArgumentException("所选战区没有可出航水域。");
        Start(0, false);
        Map = map;
        State.WrapX = map.WrapX;
        State.CustomMissionName = name;
        State.CustomBriefing = name + " · 自定义战区。可在编辑器布置舰船、航线和事件。";
        State.CustomMap = terrain;
        State.CustomRoutes[0] = [];
        State.Vessels.RemoveRange(1, State.Vessels.Count - 1);
        State.Events.RemoveAll(e => e.Id >= 2);
        Player.Position = start;
        State.ReferenceCenter = null;
        // A simple initial objective makes the blank template playable.
        var exit = new WorldPoint(Math.Min(map.Width - 1, start.X + 24), start.Y);
        if (map.DepthAt(exit.X, exit.Y) > 1) exit = start;
        State.Events.Add(new RuntimeEvent { Id = 2, Enabled = true,
            Definition = new(exit, true, 1, 0, 0, 8, 8, [[], [], []], []) });
    }
}
