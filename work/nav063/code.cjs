const fs=require('fs')
function edit(n,fn){
let p='pc-port/'+(n.startsWith('tests/')?n:'src/Torpedo.'+(n.startsWith('D:')?'Desktop/'+n.slice(2):'Core/'+n))+'.cs'
let s=fs.readFileSync(p,'utf8'),out=fn(s.replaceAll('\r',''));fs.writeFileSync(p,out.replaceAll('\n',s.includes('\r\n')?'\r\n':'\n'))}
edit('Navigation',s=>{
let a=s.indexOf('    public bool NavigateTo'),b=s.indexOf('    public List<WorldPoint>? PlanSurfaceCourse'),c=s.indexOf('    private List<WorldPoint>? FindWaterPath'),d=s.indexOf('        var queue'),e=s.indexOf('    private void UpdateNavigator')
let closest=s.slice(c,d).replace('private List<WorldPoint>? FindWaterPath(', 'private static List<WorldPoint>? FindWaterPath(LegacyMap map, ').replace('out bool hasEndpoints)','out bool hasEndpoints, int budget = int.MaxValue, CancellationToken token = default)').replaceAll('Map.','map.').replace('int px = Math.Clamp((int)Math.Round(p.X / 12), 0, columns - 1), py =','int px = (int)Math.Round(p.X / 12);\n            px = map.WrapX ? px % columns : Math.Clamp(px, 0, columns - 1);\n            int py =')
let ai=s.slice(b,c).replace('NavigationLineClear(origin','NavigationLineClear(Map, origin').replace('FindWaterPath(origin, destination, ClearWater, out _)','FindWaterPath(Map, origin, destination, ClearWater, out _, 30000)')
return s.slice(0,a)+`    private CancellationTokenSource? courseCancellation;
    private Task<(List<WorldPoint>? Path, bool Endpoints)>? courseTask;
    private int plannedDepth;
    private int NavigableDepth => State.GodMode ? 2 : State.Depth == Depth.Deep ? 0 : State.Depth == Depth.Periscope ? 1 : 2;
    public bool PlanningCourse => courseTask != null;
    public double RemainingCourseDistance
    {
        get
        {
            var from = Player.Position;
            double distance = 0;
            foreach (var point in State.NavigationPath) { distance += Map.Distance(from, point); from = point; }
            return distance;
        }
    }

    public bool NavigateTo(WorldPoint destination, bool background = false)
    {
        if (State.NavigationMode != NavigationMode.Target || State.AttackMode || State.Paused || NoticePaused || State.Completed || State.Failed ||
            !double.IsFinite(destination.X) || !double.IsFinite(destination.Y)) return false;
        destination = new(Map.BoundX(destination.X), Math.Clamp(destination.Y, 0, Map.Height - 1));
        StopPlanning();
        if (Passable(destination) && NavigationLineClear(Map, Player.Position, destination, Passable))
            return SetCourse([destination], true);
        if (background)
        {
            State.NavigationTarget = destination;
            State.NavigationPath.Clear();
            BeginPlanning(destination);
            Tell("正在规划航路…");
            return true;
        }
        var path = FindWaterPath(Map, Player.Position, destination, Passable, out bool endpoints);
        return SetCourse(path, endpoints);
    }

    private void StopPlanning()
    {
        courseCancellation?.Cancel();
        courseCancellation?.Dispose();
        courseCancellation = null;
        courseTask = null;
    }

    private void BeginPlanning(WorldPoint destination)
    {
        StopPlanning();
        State.TargetHeading = null;
        State.Throttle = 0;
        var origin = Player.Position;
        int depth = plannedDepth = NavigableDepth;
        // Workers only read a terrain snapshot. Orders and save state stay on the simulation thread.
        var terrain = Map.Crop(0, 0, Map.Columns, Map.Rows);
        bool loop = Map.WrapX;
        courseCancellation = new();
        var token = courseCancellation.Token;
        courseTask = Task.Run(() =>
        {
            var snapshot = new LegacyMap(terrain, true, loop);
            var path = FindWaterPath(snapshot, origin, destination,
                p => snapshot.DepthAt(p.X, p.Y) <= depth, out bool endpoints, token: token);
            return (path, endpoints);
        }, token);
    }

    private bool SetCourse(List<WorldPoint>? path, bool endpoints)
    {
        if (path == null)
        {
            CancelNavigation();
            State.Throttle = 0;
            State.TargetHeading = null;
            Tell(endpoints ? "未找到可达航路。" : "目标附近没有可航行水域。");
            return false;
        }
        State.NavigationTarget = path[^1];
        State.NavigationPath = path;
        State.TargetHeading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, path[0]));
        Tell("自动航行目标已设置。");
        return true;
    }

`+ai+closest+`        // Allocate only touched rows. A full world has over eleven million samples.
        var cost = new int[rows][];
        var parent = new int[rows][];
        int[] Costs(int y) => cost[y] ??= new int[columns];
        int[] Parents(int y) => parent[y] ??= new int[columns];
        var queue = new PriorityQueue<int, int>();
        int gx = goal % columns, gy = goal / columns;
        int Estimate(int x, int y)
        {
            int dx = Math.Abs(x - gx), dy = Math.Abs(y - gy);
            if (map.WrapX) dx = Math.Min(dx, columns - dx);
            return 10 * Math.Max(dx, dy) + 4 * Math.Min(dx, dy);
        }
        Costs(start / columns)[start % columns] = 1;
        queue.Enqueue(start, 0);
        bool found = false;
        while (queue.TryDequeue(out int current, out _) && budget > 0)
        {
            token.ThrowIfCancellationRequested();
            int x = current % columns, y = current / columns;
            int currentCost = Costs(y)[x];
            if (currentCost < 0) continue;
            Costs(y)[x] = -currentCost;
            budget--;
            if (current == goal) { found = true; break; }
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (dx == 0 && dy == 0 || ny < 0 || ny >= rows) continue;
                if (nx < 0 || nx >= columns)
                {
                    if (!map.WrapX) continue;
                    nx = nx < 0 ? columns - 1 : 0;
                }
                int next = ny * columns + nx;
                bool diagonal = dx != 0 && dy != 0;
                int candidate = currentCost + (diagonal ? 14 : 10);
                int known = Costs(ny)[nx];
                if (known != 0 && known <= candidate) continue;
                if (!Water(next) || diagonal && (!Water(y * columns + nx) || !Water(ny * columns + x))) continue;
                Costs(ny)[nx] = candidate;
                Parents(ny)[nx] = current;
                int estimate = Estimate(nx, ny);
                queue.Enqueue(next, candidate + estimate + estimate / 5);
            }
        }
        if (!found) return null;
        var path = new List<WorldPoint>();
        for (int current = goal; current != start; current = Parents(current / columns)[current % columns])
            path.Add(At(current));
        path.Reverse();
        var final = passable(destination) ? destination : At(goal);
        if (path.Count == 0 || map.Distance(path[^1], final) > .01) path.Add(final);
        // Grow the visible prefix exponentially, then refine the last clear bend.
        var smooth = new List<WorldPoint>();
        var anchor = origin;
        for (int first = 0; first < path.Count;)
        {
            token.ThrowIfCancellationRequested();
            int low = first, high = path.Count;
            for (int step = 1; first + step < path.Count; step *= 2)
            {
                int probe = first + step;
                if (!NavigationLineClear(map, anchor, path[probe], passable)) { high = probe; break; }
                low = probe;
            }
            while (high - low > 1)
            {
                int mid = low + (high - low) / 2;
                if (NavigationLineClear(map, anchor, path[mid], passable)) low = mid;
                else high = mid;
            }
            if (low == first && !NavigationLineClear(map, anchor, path[low], passable))
            {
                if (first != 0 || !NavigationLineClear(map, origin, At(start), passable)) return null;
                smooth.Add(At(start));
                anchor = At(start);
                if (!NavigationLineClear(map, anchor, path[low], passable)) return null;
            }
            smooth.Add(path[low]);
            anchor = path[low];
            first = low + 1;
        }
        return smooth;
    }

    private bool Passable(WorldPoint point) => Map.DepthAt(point.X, point.Y) <= NavigableDepth;
    private static bool NavigationLineClear(LegacyMap map, WorldPoint from, WorldPoint to, Func<WorldPoint, bool> passable)
    {
        to = map.Nearest(from, to);
        int steps = Math.Max(1, (int)Math.Ceiling(from.Distance(to) / 2));
        for (int i = 1; i <= steps; i++)
        {
            double t = i / (double)steps;
            if (!passable(new(map.NormalizeX(from.X + (to.X - from.X) * t), from.Y + (to.Y - from.Y) * t))) return false;
        }
        return true;
    }

    private void UpdateNavigator()
    {
        if (State.NavigationMode != NavigationMode.Target || State.NavigationTarget is not WorldPoint target) return;
        if (State.NavigationPath.Count == 0)
        {
            // An empty pending course also resumes after loading a save made during planning.
            if (courseTask == null || plannedDepth != NavigableDepth) BeginPlanning(target);
            if (courseTask is not { IsCompleted: true } task) return;
            StopPlanning();
            if (!task.IsCompletedSuccessfully) { _ = task.Exception; SetCourse(null, true); return; }
            var (path, endpoints) = task.Result;
            if (path != null && !NavigationLineClear(Map, Player.Position, path[0], Passable))
            {
                BeginPlanning(target);
                return;
            }
            if (!SetCourse(path, endpoints)) return;
        }
        var waypoint = State.NavigationPath[0];
        double distance = Map.Distance(Player.Position, waypoint);
        bool last = State.NavigationPath.Count == 1;
        double radius = last ? State.Submarine.ArrivalRadius : 1.5;
        if (distance < radius)
        {
            State.Throttle = 0; State.TargetHeading = null;
            if (Player.Speed >= .5) return;
            Player.Position = waypoint; Player.Speed = 0;
            if (last) { CancelNavigation(); Tell("已到达目标位置，停车。"); return; }
            State.NavigationPath.RemoveAt(0);
            waypoint = State.NavigationPath[0];
            distance = Map.Distance(Player.Position, waypoint);
            radius = State.NavigationPath.Count == 1 ? State.Submarine.ArrivalRadius : 1.5;
        }
        State.TargetHeading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, waypoint));
        double error = Math.Abs(SignedAngle(State.TargetHeading.Value - Player.Heading));
        double speed = Player.Speed * LegacySpeedScale, acceleration = State.Submarine.Acceleration * LegacySpeedScale;
        double braking = speed * speed / (2 * acceleration);
        State.Throttle = distance < braking + radius || error > 20 ? 0 : error > 8 ? 1 : 4;
    }
    private void CancelNavigation() { StopPlanning(); State.NavigationTarget = null; State.NavigationPath.Clear(); }
}
`})
edit('Simulation',s=>s.replace('        var prior = State; int boatType','        StopPlanning();\n        var prior = State; int boatType').replace('        next.Version = 4; Map = restoredMap;', '        StopPlanning();\n        next.Version = 4; Map = restoredMap;'))
for(let n of ['D:SeaCanvas','D:Direct2DSeaCanvas'])edit(n,s=>s.replace('game.NavigateTo(target);','game.NavigateTo(target, background: true);'))
edit('D:MainForm',s=>s.replace('if (s.NavigationTarget is WorldPoint target) lines.Add($"自动航行：距目标 {game.Player.Position.Distance(target):0.0}，剩余航点 {s.NavigationPath.Count}");','if (s.NavigationTarget != null) lines.Add(game.PlanningCourse ? "正在规划航路…" : $"自动航行：剩余航程 {game.RemainingCourseDistance:0.0}，剩余航点 {s.NavigationPath.Count}");'))
