#:project ../src/Torpedo.Core/Torpedo.Core.csproj
#:property PublishAot=false

using System.Text.Json;
using Torpedo.Core;

if (args.Length is < 2 or > 4) throw new ArgumentException("用法：create-regional-hunt.cs <仓库目录> <输出关卡文件> [用于扩展的原关卡] [北扩后的海图路径，不含扩展名]");
if (File.Exists(args[1])) throw new IOException("输出关卡已存在，请使用新的文件路径。");
bool expanding = args.Length >= 3, doubling = args.Length == 4;
var port = Path.Combine(args[0], "pc-port");
var chart = doubling ? args[3] : Path.Combine(port, "content", "regions", expanding ? "bay-andaman-southeast" : "bay-andaman-malacca");
var content = new LegacyContent(Path.Combine(port, "content", "original"));
var game = new Simulation(content);
var origin = new WorldPoint(86 * 24, 36 * 24);
var terrain = File.ReadAllBytes(chart + ".dat");
bool global = terrain[0] == 0 && terrain[1] * 256 + terrain[2] == LegacyMap.MaxCustomColumns &&
    terrain[3] * 256 + terrain[4] == LegacyMap.MaxCustomRows;
var chartPlaces = JsonSerializer.Deserialize<RegionalPlace[]>(File.ReadAllText(chart + ".places.json"))!;
var newPortNames = new HashSet<string>();
if (expanding)
{
    var prior = JsonSerializer.Deserialize<GameState>(File.ReadAllText(args[2])) ?? throw new InvalidDataException("原关卡无法读取。");
    var oldTerrain = prior.CustomMap ?? throw new InvalidDataException("原关卡没有区域底图。");
    var oldMap = new LegacyMap(oldTerrain, true);
    var expanded = new LegacyMap(terrain, true);
    var expected = global ? (351, 353) : doubling ? (236, 226) : (176, 152);
    if (prior.RegionalHunt == null || (oldMap.Columns, oldMap.Rows) != expected)
        throw new InvalidDataException("原关卡与扩展海图的范围不匹配。");
    int northRows = global ? 403 : doubling ? 50 : 0, westColumns = global ? 1727 : 0;
    int northOffset = northRows * 24, westOffset = westColumns * 24;
    int header = terrain[0] == 0 ? 5 : 3, oldHeader = oldTerrain[0] == 0 ? 5 : 3;
    WorldPoint Translate(WorldPoint p) => new(p.X + westOffset, p.Y + northOffset);
    for (int x = 0; x < oldMap.Columns; x++)
        oldTerrain.AsSpan(oldHeader + x * oldMap.Rows, oldMap.Rows)
            .CopyTo(terrain.AsSpan(header + (x + westColumns) * expanded.Rows + northRows));
    if (doubling)
    {
        if (prior.Seconds != 0) throw new InvalidDataException("请使用自定义关卡初始文件扩展海域。");
        prior.RegionalHunt = prior.RegionalHunt with { OriginalOrigin = Translate(prior.RegionalHunt.OriginalOrigin) };
        prior.RegionalPlaces = prior.RegionalPlaces.Select(p => p with { Position = Translate(p.Position) }).ToArray();
        foreach (var vessel in prior.Vessels)
        {
            vessel.Position = Translate(vessel.Position);
            if (vessel.MoveTarget is WorldPoint target) vessel.MoveTarget = Translate(target);
            vessel.RegionalCourse = vessel.RegionalCourse.Select(Translate).ToList();
        }
        foreach (var item in prior.Events.Where(e => e.Id >= 2))
            item.Definition = item.Definition with { Position = Translate(item.Definition.Position) };
        foreach (int key in prior.CustomRoutes.Keys.ToArray())
            prior.CustomRoutes[key] = prior.CustomRoutes[key].Select(route => route.Select(Translate).ToArray()).ToArray();
        if (prior.ReferenceCenter is WorldPoint center) prior.ReferenceCenter = Translate(center);
        if (prior.NavigationTarget is WorldPoint destination) prior.NavigationTarget = Translate(destination);
        prior.NavigationPath = prior.NavigationPath.Select(Translate).ToList();
        prior.TerrainEdits = prior.TerrainEdits.Select(edit => edit with { Column = edit.Column + westColumns, Row = edit.Row + northRows }).ToList();
    }
    var additions = chartPlaces.Where(p => p.Position.X < westOffset || p.Position.X >= westOffset + oldMap.Width || p.Position.Y < northOffset ||
        p.Position.Y >= northOffset + oldMap.Height).ToArray();
    newPortNames.UnionWith(additions.Where(p => p.Port && p.TileSprite == 0).Select(p => p.Name));
    prior.CustomMap = terrain;
    prior.RegionalPlaces = global ? chartPlaces : [.. prior.RegionalPlaces, .. additions.Where(p => !prior.RegionalPlaces.Contains(p))];
    prior.CustomMissionName = global ? "自由猎杀·全球海域" : "自由猎杀·南海与爪哇海";
    prior.CustomBriefing += global ? "\n航区扩展至全球，新增港口防区。原有运输船队航线及返航区保留。" :
        doubling ? "\n本次继续向北、东和南扩图，新增沿海港口防区。" :
        "\n东南扩展至南海和爪哇海，新增港口泊位、巡逻和空袭区。";
    prior.CustomMissionSourcePath = "";
    var controller = prior.Events.Single(e => e.Id == prior.RegionalHunt.ReinforcementFallbackEvent);
    controller.Definition = controller.Definition with { Position = new(expanded.Width / 2d, expanded.Height / 2d),
        Width = expanded.Width, Height = expanded.Height };
    string temporary = Path.GetFullPath(args[1]) + ".source-" + Guid.NewGuid().ToString("N");
    try { File.WriteAllText(temporary, JsonSerializer.Serialize(prior)); game.Load(temporary); }
    finally { File.Delete(temporary); }
}
else game.StartRegionalHunt(terrain, "自由猎杀·印度洋扩展海域", origin, false);
var state = game.State;
if (!expanding)
{
state.RegionalPlaces = chartPlaces;
state.CustomBriefing = "从原版自由猎杀的出航点出发。原战区的固定舰船、巡逻、雷区、补给、空袭和返航规则保留。"
    + "\n扩展港口增设停泊油轮、军舰巡逻和水面空袭区。随机无线电任务和常规增援覆盖整个海域。"
    + "\n东南向运输编队经马六甲驶往新加坡以东，西北向编队沿孟加拉湾转向斯里兰卡。返航仍使用原来的西侧区域。";
state.CustomObjectiveText = "自由猎杀。完成巡航后，返回原战区西侧的返航区。";
}
var routes = state.CustomRoutes[0].ToList();
int vesselId = Math.Max(100, state.Vessels.Max(v => v.Id) + 1);
int eventId = Math.Max(60, state.Events.Max(e => e.Id) + 1);

WorldPoint Shift(WorldPoint point, WorldPoint axis, double distance) => new(point.X + axis.X * distance, point.Y + axis.Y * distance);
bool Water(WorldPoint point) => point.X >= 0 && point.Y >= 0 && point.X < game.Map.Width && point.Y < game.Map.Height &&
    game.Map.DepthAt(point.X, point.Y) != 3;
bool Clear(WorldPoint point, double radius) =>
    Water(point) &&
    Water(new(point.X + radius, point.Y)) && Water(new(point.X - radius, point.Y)) &&
    Water(new(point.X, point.Y + radius)) && Water(new(point.X, point.Y - radius));
bool Leg(WorldPoint a, WorldPoint b, double clearance)
{
    int steps = Math.Max(1, (int)Math.Ceiling(a.Distance(b) / 4));
    return Enumerable.Range(0, steps + 1).All(i =>
        Clear(new(a.X + (b.X - a.X) * i / steps, a.Y + (b.Y - a.Y) * i / steps), clearance));
}
double DistanceToLeg(WorldPoint point, WorldPoint a, WorldPoint b)
{
    double dx = b.X - a.X, dy = b.Y - a.Y;
    double t = Math.Clamp(((point.X - a.X) * dx + (point.Y - a.Y) * dy) / (dx * dx + dy * dy), 0, 1);
    return point.Distance(new(a.X + dx * t, a.Y + dy * t));
}
void AddEvent(int type, WorldPoint position, int width, int height, int[] parameters, int shape = 1)
{
    state.Events.Add(new RuntimeEvent
    {
        Id = eventId++, Enabled = true,
        Definition = new(position, true, 1, type, shape, width, height, [[], [], []], parameters)
    });
}
// Native regions keep their spawn intervals and chances. The fallback
// supplies the same open-sea settings wherever no native region applies.
int fallback = state.RegionalHunt?.ReinforcementFallbackEvent ?? eventId;
if (!expanding) AddEvent(10, new(game.Map.Width / 2d, game.Map.Height / 2d), game.Map.Width, game.Map.Height, [20, 5]);

// Heading faces land, and the patrol density follows the original ports:
// outlying roadsteads get one escort, major anchorages get up to four.
(string Name, int Heading, int Patrols)[] ports = expanding ?
[
    ("Surabaya", 90, 4), ("Ho Chi Minh City", 270, 3), ("Haikou", 90, 2), ("Da Nang", 180, 2),
    ("Beihai", 270, 1), ("Tanjung Pandan", 0, 1), ("Sanya", 270, 2), ("Zhanjiang", 270, 2),
    ("Panjang", 180, 2), ("Tanjung Priok", 90, 4), ("Hai Phong", 270, 2), ("Semarang", 90, 2),
    ("Kuching", 270, 2), ("Miri", 0, 1)
] :
[
    ("Singapore", 270, 4), ("Bangkok", 270, 3), ("Visakhapatnam", 270, 3),
    ("Colombo", 0, 3), ("Pondicherry", 180, 1), ("Trincomalee", 180, 3),
    ("Bassein", 0, 1), ("Malacca", 0, 2), ("Songkhla", 180, 2), ("Chennai", 180, 4),
    ("Pulau Pinang", 0, 3), ("Kakinada", 180, 2), ("Galle", 0, 2), ("Kemaman", 180, 1)
];
if (doubling)
    ports = state.RegionalPlaces.Where(p => p.Port && newPortNames.Contains(p.Name)).Select(p =>
    {
        int sprite = state.RegionalPlaces.First(tile => tile.Name == p.Name && tile.TileSprite != 0).TileSprite;
        int heading = sprite switch { 390 => 0, 393 => 90, _ => 270 };
        int count = p.Name is "New York" or "Rotterdam" or "Yokohama" or "Sydney" or "San Francisco" or "上海" ? 4 :
            p.Name is "Hong Kong" or "Manila" or "Kaohsiung" or "Cape Town" or "Lisbon" or "Liverpool" or "Valparaiso" ? 3 : 2;
        return (p.Name, heading, count);
    }).ToArray();
var placePatrols = new List<Action>();
foreach (var (name, fixedHeading, patrols) in ports)
{
    if (expanding && !newPortNames.Contains(name)) continue;
    var decoration = state.RegionalPlaces.Where(p => p.Name == name && p.TileSprite != 0).ToArray();
    var centre = new WorldPoint((decoration.Min(p => p.Position.X) + decoration.Max(p => p.Position.X) + 24) / 2,
        (decoration.Min(p => p.Position.Y) + decoration.Max(p => p.Position.Y) + 24) / 2);
    int heading = fixedHeading;
    WorldPoint landward = default, transverse = default;
    WorldPoint At(double offshore, double cross) => Shift(Shift(centre, landward, -offshore), transverse, cross);
    double[] stations = heading % 180 == 0 ? [-12, 12] : [-24, 0, 24];
    double hullHalf = OriginalTables.SegmentCounts[8] * content.Sprites[4].Width / 2d;
    var localBerths = state.Vessels.Where(v => v.Position.Distance(centre) < 420).ToArray();
    int DistanceToBank(WorldPoint position, int limit) => Enumerable.Range(1, limit)
        .FirstOrDefault(distance => !Water(Shift(position, landward, distance)));
    // The original harbour groups use 24-unit station spacing. Rank complete
    // rows together so isolated headlands do not pull individual ships away.
    int[] headings = [fixedHeading, (fixedHeading + 90) % 360, (fixedHeading + 270) % 360, (fixedHeading + 180) % 360];
    (WorldPoint Position, int Offshore, int Bank)[]? FindBerths(bool compact) =>
        headings.Where(value => expanding || value == fixedHeading).Select(value =>
    {
        heading = value;
        landward = Simulation.PreciseDirection(heading);
        transverse = Simulation.PreciseDirection(heading + 90);
        stations = heading % 180 == 0 || !compact ? [-12, 12] : [-24, 0, 24];
        int crossSteps = compact ? 20 : 38;
        return (from cross in Enumerable.Range(-crossSteps, 2 * crossSteps + 1).Select(i => i * 4)
                  let row = stations.Select(station => (
                      from offshore in Enumerable.Range(0, compact ? 46 : 72).Select(i => i * 4)
                      let position = At(offshore, station + cross)
                      where Water(position)
                      let bank = DistanceToBank(position, compact ? 55 : 92)
                      where bank >= hullHalf + 4 &&
                          Leg(Shift(position, landward, -hullHalf), Shift(position, landward, hullHalf), compact ? 5 : 3) &&
                          localBerths.All(v => v.Position.Distance(position) >= 24)
                      orderby Math.Abs(bank - 34) * 3 + offshore
                      select (Position: position, Offshore: offshore, Bank: bank)).FirstOrDefault()).ToArray()
                  where row.All(berth => berth.Bank > 0)
                  orderby row.Average(berth => berth.Offshore) + Math.Abs(cross) * 1.5 +
                      row.Average(berth => Math.Abs(berth.Bank - 34)) * 2 +
                      (row.Max(berth => berth.Offshore) - row.Min(berth => berth.Offshore)) * 2
                  select row).FirstOrDefault();
    }).FirstOrDefault(row => row != null);
    var berths = FindBerths(true);
    if (berths == null && global) berths = FindBerths(false);
    if (berths == null)
    {
        if (!doubling) throw new InvalidDataException($"找不到 {name} 的紧凑油轮泊位。");
        Console.WriteLine($"{name}: 没有足够的近岸泊位");
    }
    foreach (var berth in berths ?? [])
    {
        state.Vessels.Add(new Vessel { Id = vesselId++, Type = 8, Position = berth.Position, Heading = heading,
            Health = OriginalTables.Health[8] * 133 / 100, Anchored = true, Behavior = 1 });
    }
    int firstPatrolId = vesselId;
    vesselId += patrols;
    placePatrols.Add(PlacePatrol);
    int raidSize = patrols switch { 1 => 276, 2 => 300, 3 => 324, _ => 336 };
    AddEvent(3, centre, raidSize, raidSize, [], shape: 0);
    Console.WriteLine($"{name}: {berths?.Length ?? 0} tankers, {patrols} planned patrol ships, air zone {raidSize}");

    void PlacePatrol()
    {
        // Original harbour loops have 5–9 bends and follow the available water.
        // Fit an elongated octagon along the local coast, with alternate tilt
        // and bow to follow headlands or islands without crossing shallow banks.
        (double Along, double Across)[] ring =
            [(-1, 0), (-.72, -.74), (0, -1), (.72, -.74), (1, 0), (.72, .74), (0, 1), (-.72, .74)];
        int desiredLength = patrols >= 3 ? 84 : patrols == 2 ? 72 : 60;
        var nearbyShips = state.Vessels.Where(v => v.Position.Distance(centre) < 420).ToArray();
        WorldPoint[]? FitPatrol((int Length, int Width)[] sizes, int first, int count, int clearance, int shipGap) =>
                     (from run in sizes
                      from offshore in Enumerable.Range(0, count).Select(i => first + i * 12)
                      from cross in new[] { 0, -24, 24, -48, 48, -72, 72, -96, 96, -120, 120 }
                      from tilt in new[] { 0, -18, 18, -36, 36, -54, 54 }
                      from bow in new[] { 0, -12, 12 }
                      let waypoints = ring.Select(p => At(offshore + run.Width * p.Across +
                          tilt * p.Along + bow * p.Along * p.Along, cross + run.Length * p.Along)).ToArray()
                      where Enumerable.Range(0, waypoints.Length).All(i =>
                      {
                          var a = waypoints[i]; var b = waypoints[(i + 1) % waypoints.Length];
                          return Leg(a, b, clearance) && nearbyShips.All(ship => DistanceToLeg(ship.Position, a, b) > shipGap);
                      })
                      select waypoints).FirstOrDefault();
        var patrol = FitPatrol([(desiredLength, 30), (desiredLength - 12, 26), (48, 22), (40, 20)], 76, 16, 16, 28);
        int shipCount = patrols;
        if (patrol == null && global)
        {
            shipCount = 1;
            foreach (int bearing in new[] { heading, (heading + 90) % 360, (heading + 270) % 360, (heading + 180) % 360 })
            {
                landward = Simulation.PreciseDirection(bearing);
                transverse = Simulation.PreciseDirection(bearing + 90);
                patrol = FitPatrol([(42, 18), (34, 14), (26, 12)], 28, name == "Quebec" ? 48 : 27, 10, 24);
                if (patrol != null) break;
            }
        }
        if (patrol == null)
        {
            if (!doubling) throw new InvalidDataException($"找不到 {name} 的巡逻航路。");
            Console.WriteLine($"{name}: 没有足够的巡逻水域");
            return;
        }
        int route = routes.Count;
        routes.Add(patrol);
        for (int i = 0; i < shipCount; i++)
        {
            int start = i * patrol.Length / shipCount, next = (start + 1) % patrol.Length;
            int type = i == 0 && shipCount >= 3 ? 4 : 3;
            state.Vessels.Add(new Vessel { Id = firstPatrolId + i, Type = type, Position = patrol[start],
                Heading = Simulation.PreciseBearing(patrol[start], patrol[next]), Health = OriginalTables.Health[type] * 133 / 100,
                Route = route, RouteFlags = 1, RouteSpeed = 2, Waypoint = next, Behavior = 2 });
        }
    }
}
// Fit every patrol after all anchorages are known, including adjacent harbours.
foreach (var placePatrol in placePatrols) placePatrol();
state.Vessels.Sort(static (left, right) => left.Id.CompareTo(right.Id));

WorldPoint NearbyWater(WorldPoint hint)
{
    const int step = 12;
    return (from x in Enumerable.Range(-8, 17)
            from y in Enumerable.Range(-8, 17)
            let point = new WorldPoint(hint.X + x * step, hint.Y + y * step)
            where Clear(point, 12) && !game.Map.HasLandSamples((int)point.X / 24, (int)point.Y / 24, 1)
            orderby point.Distance(hint)
            select (WorldPoint?)point).FirstOrDefault() ?? throw new InvalidDataException($"船队航点附近没有水域：{hint}");
}
int AddCourse(params WorldPoint[] hints)
{
    var course = new List<WorldPoint> { NearbyWater(hints[0]) };
    foreach (var hint in hints.Skip(1))
    {
        var points = game.PlanSurfaceCourse(course[^1], NearbyWater(hint))
            ?? throw new InvalidDataException($"船队航段不可通行：{course[^1]}至{hint}");
        foreach (var point in points)
            if (point.Distance(course[^1]) >= 1) course.Add(point);
    }
    int route = routes.Count;
    routes.Add(course.ToArray());
    Console.WriteLine($"Convoy {route}: {string.Join(" → ", course.Select(p => $"({p.X},{p.Y})"))}");
    return route;
}
int north = state.RegionalHunt?.NorthwestRoute ?? AddCourse(new(2860, 1070), new(2412, 816), new(2030, 650), new(1740, 510),
    new(1404, 540), new(1080, 750), new(840, 1032), new(600, 1464), new(540, 1848), new(486, 2268));
int south = state.RegionalHunt?.SoutheastRoute ?? AddCourse(new(3240, 3024), new(3396, 2988), new(3528, 3096), new(3756, 3240),
    new(3894, 3348), new(4056, 3372), new(4176, 3408));
state.CustomRoutes[0] = routes.ToArray();
state.RegionalHunt ??= new(origin, north, south, fallback);
game.Save(args[1]);
new Simulation(content).Load(args[1]);
