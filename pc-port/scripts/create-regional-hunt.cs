#:project ../src/Torpedo.Core/Torpedo.Core.csproj
#:property PublishAot=false

using System.Text.Json;
using Torpedo.Core;

if (args.Length != 2) throw new ArgumentException("用法：create-regional-hunt.cs <仓库目录> <输出关卡文件>");
var port = Path.Combine(args[0], "pc-port");
var chart = Path.Combine(port, "content", "regions", "bay-andaman-malacca");
var content = new LegacyContent(Path.Combine(port, "content", "original"));
var game = new Simulation(content);
var origin = new WorldPoint(86 * 24, 36 * 24);
game.StartRegionalHunt(File.ReadAllBytes(chart + ".dat"), "自由猎杀·印度洋扩展海域", origin, false);
var state = game.State;
state.RegionalPlaces = JsonSerializer.Deserialize<RegionalPlace[]>(File.ReadAllText(chart + ".places.json"))!;
state.CustomBriefing = "从原版自由猎杀的出航点出发。原战区的固定舰船、巡逻、雷区、补给、空袭和返航规则保留。"
    + "\n扩展港口增设停泊油轮、军舰巡逻和水面空袭区。随机无线电任务和常规增援覆盖整个海域。"
    + "\n东南向运输编队经马六甲驶往新加坡以东，西北向编队沿孟加拉湾转向斯里兰卡。返航仍使用原来的西侧区域。";
state.CustomObjectiveText = "自由猎杀。完成巡航后，返回原战区西侧的返航区。";
var routes = state.CustomRoutes[0].ToList();
int vesselId = 100, eventId = 60;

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
int fallback = eventId;
AddEvent(10, new(game.Map.Width / 2d, game.Map.Height / 2d), game.Map.Width, game.Map.Height, [20, 5]);

// Heading faces land, and the patrol density follows the original ports:
// outlying roadsteads get one escort, major anchorages get up to four.
(string Name, int Heading, int Patrols)[] ports =
[
    ("Singapore", 270, 4), ("Bangkok", 270, 3), ("Visakhapatnam", 270, 3),
    ("Colombo", 0, 3), ("Pondicherry", 180, 1), ("Trincomalee", 180, 3),
    ("Bassein", 0, 1), ("Malacca", 0, 2), ("Songkhla", 180, 2), ("Chennai", 180, 4),
    ("Pulau Pinang", 0, 3), ("Kakinada", 180, 2), ("Galle", 0, 2), ("Kemaman", 180, 1)
];
var placePatrols = new List<Action>();
foreach (var (name, heading, patrols) in ports)
{
    var decoration = state.RegionalPlaces.Where(p => p.Name == name && p.TileSprite != 0).ToArray();
    var centre = new WorldPoint((decoration.Min(p => p.Position.X) + decoration.Max(p => p.Position.X) + 24) / 2,
        (decoration.Min(p => p.Position.Y) + decoration.Max(p => p.Position.Y) + 24) / 2);
    var landward = Simulation.PreciseDirection(heading);
    var transverse = Simulation.PreciseDirection(heading + 90);
    WorldPoint At(double offshore, double cross) => Shift(Shift(centre, landward, -offshore), transverse, cross);
    double[] stations = heading % 180 == 0 ? [-12, 12] : [-24, 0, 24];
    double hullHalf = OriginalTables.SegmentCounts[8] * content.Sprites[4].Width / 2d;
    int DistanceToBank(WorldPoint position) => Enumerable.Range(1, 55)
        .FirstOrDefault(distance => !Water(Shift(position, landward, distance)));
    // The original harbour groups use 24-unit station spacing. Rank complete
    // rows together so isolated headlands do not pull individual ships away.
    var berths = (from cross in Enumerable.Range(-20, 41).Select(i => i * 4)
                  let row = stations.Select(station => (
                      from offshore in Enumerable.Range(0, 46).Select(i => i * 4)
                      let position = At(offshore, station + cross)
                      let bank = DistanceToBank(position)
                      where bank >= hullHalf + 4 &&
                          Leg(Shift(position, landward, -hullHalf), Shift(position, landward, hullHalf), 5) &&
                          state.Vessels.All(v => v.Position.Distance(position) >= 24)
                      orderby Math.Abs(bank - 34) * 3 + offshore
                      select (Position: position, Offshore: offshore, Bank: bank)).FirstOrDefault()).ToArray()
                  where row.All(berth => berth.Bank > 0)
                  orderby row.Average(berth => berth.Offshore) + Math.Abs(cross) * 1.5 +
                      row.Average(berth => Math.Abs(berth.Bank - 34)) * 2 +
                      (row.Max(berth => berth.Offshore) - row.Min(berth => berth.Offshore)) * 2
                  select row).FirstOrDefault() ?? throw new InvalidDataException($"找不到 {name} 的紧凑油轮泊位。");
    foreach (var berth in berths)
    {
        state.Vessels.Add(new Vessel { Id = vesselId++, Type = 8, Position = berth.Position, Heading = heading,
            Health = OriginalTables.Health[8] * 133 / 100, Anchored = true, Behavior = 1 });
    }
    int firstPatrolId = vesselId;
    vesselId += patrols;
    placePatrols.Add(PlacePatrol);
    int raidSize = patrols switch { 1 => 276, 2 => 300, 3 => 324, _ => 336 };
    AddEvent(3, centre, raidSize, raidSize, [], shape: 0);
    Console.WriteLine($"{name}: {stations.Length} tankers, {patrols} patrol ships, air zone {raidSize}");

    void PlacePatrol()
    {
        // Original harbour loops have 5–9 bends and follow the available water.
        // Fit an elongated octagon along the local coast, with alternate tilt
        // and bow to follow headlands or islands without crossing shallow banks.
        (double Along, double Across)[] ring =
            [(-1, 0), (-.72, -.74), (0, -1), (.72, -.74), (1, 0), (.72, .74), (0, 1), (-.72, .74)];
        int desiredLength = patrols >= 3 ? 84 : patrols == 2 ? 72 : 60;
        var nearbyShips = state.Vessels.Where(v => v.Position.Distance(centre) < 420).ToArray();
        var patrol = (from run in new[] { (desiredLength, 30), (desiredLength - 12, 26), (48, 22), (40, 20) }
                      from offshore in Enumerable.Range(0, 16).Select(i => 76 + i * 12)
                      from cross in new[] { 0, -24, 24, -48, 48, -72, 72, -96, 96, -120, 120 }
                      from tilt in new[] { 0, -18, 18, -36, 36, -54, 54 }
                      from bow in new[] { 0, -12, 12 }
                      let waypoints = ring.Select(p => At(offshore + run.Item2 * p.Across +
                          tilt * p.Along + bow * p.Along * p.Along, cross + run.Item1 * p.Along)).ToArray()
                      where Enumerable.Range(0, waypoints.Length).All(i =>
                      {
                          var a = waypoints[i]; var b = waypoints[(i + 1) % waypoints.Length];
                          return Leg(a, b, 16) && nearbyShips.All(ship => DistanceToLeg(ship.Position, a, b) > 28);
                      })
                      select waypoints).FirstOrDefault() ?? throw new InvalidDataException($"找不到 {name} 的巡逻航路。");
        int route = routes.Count;
        routes.Add(patrol);
        for (int i = 0; i < patrols; i++)
        {
            int start = i * patrol.Length / patrols, next = (start + 1) % patrol.Length;
            int type = i == 0 && patrols >= 3 ? 4 : 3;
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
int north = AddCourse(new(2860, 1070), new(2412, 816), new(2030, 650), new(1740, 510),
    new(1404, 540), new(1080, 750), new(840, 1032), new(600, 1464), new(540, 1848), new(486, 2268));
int south = AddCourse(new(3240, 3024), new(3396, 2988), new(3528, 3096), new(3756, 3240),
    new(3894, 3348), new(4056, 3372), new(4176, 3408));
state.CustomRoutes[0] = routes.ToArray();
state.RegionalHunt = new(origin, north, south, fallback);
if (File.Exists(args[1])) throw new IOException("输出关卡已存在，请使用新的文件路径。");
game.Save(args[1]);
new Simulation(content).Load(args[1]);
