namespace Torpedo.Core;

public enum NavigationMode { Original, Target }

public sealed partial class Simulation
{
    private CancellationTokenSource? courseCancellation;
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
        var path = FindWaterPath(Map, Player.Position, destination, Passable, out bool endpoints, cruise: CurrentCruise);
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
        var cruise = CurrentCruise;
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
                p => snapshot.DepthAt(p.X, p.Y) <= depth, out bool endpoints, token: token, cruise: cruise);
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
        PreferFastWater(path);
        State.NavigationTarget = path[^1];
        State.NavigationPath = path;
        State.TargetHeading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, path[0]));
        Tell("自动航行目标已设置。");
        return true;
    }

    public List<WorldPoint>? PlanSurfaceCourse(WorldPoint origin, WorldPoint destination)
    {
        bool ClearWater(WorldPoint p) => p.X >= 0 && p.Y >= 0 && p.X < Map.Width && p.Y < Map.Height &&
            Map.DepthAt(p.X, p.Y) < 3 && !Map.HasLandSamples((int)p.X / 24, (int)p.Y / 24, 1);
        return NavigationLineClear(Map, origin, destination, ClearWater) ? [destination] : FindWaterPath(Map, origin, destination, ClearWater, out _, 30000);
    }
    private static List<WorldPoint>? FindWaterPath(LegacyMap map, WorldPoint origin, WorldPoint destination, Func<WorldPoint, bool> passable, out bool hasEndpoints, int budget = int.MaxValue, CancellationToken token = default, Cruise? cruise = null, bool checkPocket = true)
    {
        int columns = (map.Width + 11) / 12, rows = (map.Height + 11) / 12;
        WorldPoint At(int id) => new(id % columns * 12, id / columns * 12);
        bool Water(int id) => id >= 0 && id < columns * rows && passable(At(id));
        int Closest(WorldPoint p)
        {
            int px = (int)Math.Round(p.X / 12);
            px = map.WrapX ? px % columns : Math.Clamp(px, 0, columns - 1);
            int py = Math.Clamp((int)Math.Round(p.Y / 12), 0, rows - 1);
            for (int radius = 0; radius <= 8; radius++)
            {
                int best = -1; double distance = double.MaxValue;
                for (int y = Math.Max(0, py - radius); y <= Math.Min(rows - 1, py + radius); y++)
                    for (int x = px - radius; x <= px + radius; x++)
                    {
                        if (!map.WrapX && (x < 0 || x >= columns)) continue;
                        int id = y * columns + ((x % columns) + columns) % columns;
                        double d = map.Distance(At(id), p);
                        if (Water(id) && d < distance) { best = id; distance = d; }
                    }
                if (best >= 0) return best;
            }
            return -1;
        }
        int start = Closest(origin), goal = Closest(destination);
        hasEndpoints = start >= 0 && goal >= 0;
        if (!hasEndpoints) return null;
        // Move checks both the bow and a point 12 units ahead. A single sample
        // can be crossed along a cardinal axis. Only consider this if an endpoint
        // is otherwise isolated, never as a shortcut through an ordinary island.
        if (checkPocket && cruise != null && map.IsCustom)
        {
            IEnumerable<int> Neighbours(int id)
            {
                int x = id % columns, y = id / columns;
                if (x > 0 || map.WrapX) yield return y * columns + (x + columns - 1) % columns;
                if (x + 1 < columns || map.WrapX) yield return y * columns + (x + 1) % columns;
                if (y > 0) yield return id - columns;
                if (y + 1 < rows) yield return id + columns;
            }
            HashSet<int> Region(int seed)
            {
                var seen = new HashSet<int> { seed };
                var pending = new Queue<int>();
                pending.Enqueue(seed);
                while (seen.Count <= 256 && pending.TryDequeue(out int id))
                    foreach (int n in Neighbours(id))
                        if (Water(n) && seen.Add(n)) pending.Enqueue(n);
                return seen;
            }
            foreach (bool reverse in new[] { false, true })
            {
                var pocket = Region(reverse ? goal : start);
                if (pocket.Count > 256 || pocket.Contains(reverse ? start : goal)) continue;
                foreach (int inside in pocket)
                foreach (int gap in Neighbours(inside))
                {
                    if (map.DepthAt(At(gap).X, At(gap).Y) != 3) continue;
                    foreach (int outside in Neighbours(gap))
                    {
                        if (pocket.Contains(outside) || !Water(outside) || map.Distance(At(inside), At(outside)) != 24) continue;
                        var other = Region(outside);
                        if (other.Count <= 256 && !other.Contains(reverse ? start : goal)) continue;
                        var entry = At(reverse ? outside : inside);
                        var exit = At(reverse ? inside : outside);
                        var before = FindWaterPath(map, origin, entry, passable, out _, budget, token, cruise, false);
                        if (before == null) continue;
                        var after = FindWaterPath(map, exit, destination, passable, out _, budget, token, cruise, false);
                        if (after == null) continue;
                        before.Add(exit);
                        if (map.Distance(exit, after[0]) > .01) before.AddRange(after);
                        return before;
                    }
                }
                return null;
            }
        }
        // Allocate only touched rows. A full world has over eleven million samples.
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
            // Visibility need not be monotone around islands. Remove a bend if the
            // newly discovered point is reachable directly from its predecessor.
            while (smooth.Count > 0 && NavigationLineClear(map,
                smooth.Count == 1 ? origin : smooth[^2], path[low], passable))
                smooth.RemoveAt(smooth.Count - 1);
            smooth.Add(path[low]);
            anchor = path[low];
            first = low + 1;
        }
        if (cruise is Cruise profile && smooth.Count > 1)
        {
            EaseTurns(map, origin, smooth, profile, passable, token);
            if (checkPocket) RoundCourse(map, origin, smooth, profile, passable, token);
        }
        return smooth;
    }

    private readonly record struct Cruise(double Speed, double AngularRate, double Acceleration)
    {
        public double Radius => Speed / AngularRate;
        public double BendSpeed(double radians) => 1.5 * AngularRate / Math.Max(.000001, 1 - Math.Cos(radians));
    }

    private Cruise CurrentCruise => new(
        State.Submarine.MaximumSpeed * LegacySpeedScale * (State.Depth == Depth.Surface ? 1 : State.Submarine.SubmergedSpeedFactor),
        State.Submarine.TurnRate * LegacySpeedScale * Math.PI / 180,
        State.Submarine.Acceleration * LegacySpeedScale);

    // Local time optimisation after grid search. Score detours in equivalent cruising
    // distance, including both neighbours because moving a bend changes their angles.
    private static void EaseTurns(LegacyMap map, WorldPoint origin, List<WorldPoint> route, Cruise cruise,
        Func<WorldPoint, bool> passable, CancellationToken token)
    {
        if (cruise.Speed <= 0) return;
        // Time saved at a bend is only useful if there is room for tracking error.
        bool ClearLeg(WorldPoint a, WorldPoint b)
        {
            if (!NavigationLineClear(map, a, b, passable)) return false;
            var direction = PreciseDirection(PreciseBearing(a, map.Nearest(a, b)));
            WorldPoint Shift(WorldPoint p, double shift) => new(map.NormalizeX(p.X - direction.Y * shift), p.Y + direction.X * shift);
            return NavigationLineClear(map, Shift(a, 2), Shift(b, 2), passable) &&
                NavigationLineClear(map, Shift(a, -2), Shift(b, -2), passable);
        }
        double Penalty(WorldPoint a, WorldPoint b, WorldPoint c)
        {
            var angle = Math.Abs(SignedAngle(PreciseBearing(b, map.Nearest(b, c)) -
                PreciseBearing(a, map.Nearest(a, b)))) * Math.PI / 180;
            var available = Math.Min(map.Distance(a, b), map.Distance(b, c)) / 2;
            // Tangent length required to fit a constant-radius arc between the legs.
            double fitSpeed = available * cruise.AngularRate / Math.Max(.000001, Math.Tan(angle / 2));
            double cornerSpeed = Math.Min(fitSpeed, cruise.BendSpeed(angle));
            double lost = Math.Max(0, cruise.Speed - cornerSpeed);
            return lost * lost / cruise.Acceleration + angle * cruise.Radius;
        }
        for (int pass = 0; pass < 2; pass++)
        for (int i = route.Count - 2; i >= 0; i--)
        {
            token.ThrowIfCancellationRequested();
            var a = i == 0 ? origin : route[i - 1];
            var b = route[i];
            var c = route[i + 1];
            double Cost(WorldPoint point) => map.Distance(a, point) + map.Distance(point, c)
                + Penalty(a, point, c)
                + (i > 0 ? Penalty(i == 1 ? origin : route[i - 2], a, point) : 0)
                + (i + 2 < route.Count ? Penalty(point, c, route[i + 2]) : 0);
            double best = Cost(b) + (ClearLeg(a, b) && ClearLeg(b, c) ? 0 : cruise.Radius * 2);
            double step = pass == 0 ? Math.Clamp(cruise.Radius * 2, 12, 96) : 6;
            for (int y = -2; y <= 2; y++)
            for (int x = -2; x <= 2; x++)
            {
                if (x == 0 && y == 0) continue;
                var p = new WorldPoint(map.NormalizeX(b.X + x * step), b.Y + y * step);
                if (p.X < 0 || p.X >= map.Width || p.Y < 0 || p.Y >= map.Height ||
                    map.Distance(a, p) < 6 || map.Distance(p, c) < 6 || !passable(p)) continue;
                double score = Cost(p);
                if (score + .01 >= best || !ClearLeg(a, p) || !ClearLeg(p, c)) continue;
                route[i] = p;
                best = score;
            }
        }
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

    private bool ArcClear(WorldPoint start, double from, double to, Cruise cruise)
    {
        double angle = SignedAngle(to - from);
        int steps = Math.Clamp((int)Math.Ceiling(Math.Abs(angle) * Math.PI / 180 * cruise.Radius), 1, 100);
        double step = cruise.Radius * angle * Math.PI / 180 / steps;
        double bow = HullHalfLength(Player);
        for (int i = 1; i <= steps; i++)
        {
            var d = PreciseDirection(from + angle * (i - .5) / steps);
            start = new(Map.NormalizeX(start.X + Math.Abs(step) * d.X), start.Y + Math.Abs(step) * d.Y);
            if (!Passable(start) || !Passable(new(start.X + bow * d.X, start.Y + bow * d.Y))) return false;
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
        var route = State.NavigationPath;
        if (rollingTurn is { } turnPlan && (turnPlan.Path != route || route.Count < 2 ||
            route[0] != turnPlan.Entry || route[1] != turnPlan.Exit)) rollingTurn = null;
        var cruise = CurrentCruise;
        double speed = Player.Speed * LegacySpeedScale;
        bool Crossing(WorldPoint a, WorldPoint b)
        {
            double dx = Map.DeltaX(b.X - a.X), dy = b.Y - a.Y;
            return Math.Abs(dx) + Math.Abs(dy) == 24 && dx * dy == 0 &&
                Map.DepthAt(a.X + dx / 2, a.Y + dy / 2) == 3;
        }
        while (route.Count > 1)
        {
            double approach = Map.Distance(Player.Position, route[0]);
            if (Crossing(route[0], route[1]))
            {
                if (TryRollingTurn(route, cruise, speed, approach))
                {
                    if (YieldToTraffic(route, cruise, speed)) { State.Throttle = 0; rollingTurn = null; }
                    return;
                }
                if (rollingTurn == null && (approach > 4.5 || speed > .1)) break;
                rollingTurn = null;
                State.TargetHeading = PreciseBearing(route[0], Map.Nearest(route[0], route[1]));
                State.Throttle = 0;
                if (Math.Abs(SignedAngle(State.TargetHeading.Value - Player.Heading)) > .1) return;
                var exit = route[1];
                var aligned = route[0].X == exit.X ? new WorldPoint(Player.Position.X, exit.Y) : new WorldPoint(exit.X, Player.Position.Y);
                route.RemoveAt(0);
                if (route.Count == 1) route.Insert(0, aligned);
                else route[0] = aligned;
                break;
            }
            if (approach > 6) break;
            if (approach > 1.5)
            {
                // Start the arc before reaching its vertex, particularly in narrow channels.
                double outgoing = PreciseBearing(route[0], Map.Nearest(route[0], route[1]));
                double turn = Math.Abs(SignedAngle(outgoing - Player.Heading)) * Math.PI / 180;
                double lead = speed / cruise.AngularRate * Math.Tan(turn / 2);
                double bow = HullHalfLength(Player);
                var forward = PreciseDirection(Player.Heading);
                bool blocked = approach <= Math.Max(0, bow - 3) &&
                    !Passable(new(Player.Position.X + forward.X * (bow + 4), Player.Position.Y + forward.Y * (bow + 4)));
                if (!blocked && (approach > lead || !NavigationLineClear(Map, Player.Position, route[1], Passable))) break;
            }
            route.RemoveAt(0);
        }
        if (YieldToTraffic(route, cruise, speed)) { State.Throttle = 0; return; }
        var waypoint = route[0];
        double distance = Map.Distance(Player.Position, waypoint);
        bool last = route.Count == 1;
        if (last && distance < State.Submarine.ArrivalRadius)
        {
            State.Throttle = 0; State.TargetHeading = null;
            if (Player.Speed >= .5) return;
            Player.Position = waypoint; Player.Speed = 0;
            CancelNavigation(); Tell("已到达目标位置，停车。"); return;
        }
        bool gate = !last && Crossing(waypoint, route[1]);
        if (gate && HullHalfLength(Player) > 6)
        {
            var axis = PreciseDirection(PreciseBearing(waypoint, Map.Nearest(waypoint, route[1])));
            var staging = new WorldPoint(Map.NormalizeX(waypoint.X - axis.X * 3.8), waypoint.Y - axis.Y * 3.8);
            if (NavigationLineClear(Map, Player.Position, staging, Passable))
            {
                waypoint = staging;
                distance = Map.Distance(Player.Position, staging);
            }
        }
        double heading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, waypoint));
        State.TargetHeading = heading;
        double error = Math.Abs(SignedAngle(heading - Player.Heading));
        double acceleration = cruise.Acceleration;
        double braking = speed * speed / (2 * acceleration);
        // A shallow turn at cruising speed should not drop out of fast-forward.
        // R * (1 - cos(angle)) estimates lateral travel during the turn.
        if (last && distance < braking + State.Submarine.ArrivalRadius)
        {
            State.Throttle = 0;
            return;
        }
        if (gate && BrakeForPassage(route[0], route[1], distance, speed, cruise) ||
            route.Count > 2 && Crossing(route[1], route[2]) && Map.Distance(Player.Position, route[1]) <= braking + 4)
        {
            State.Throttle = 0;
            return;
        }
        double limit = cruise.BendSpeed(error * Math.PI / 180);
        // Keep power through an open bend if a cruise-speed arc and bow fit.
        if (error > 0 && error < 95 && cruise.Radius * Math.Tan(error * Math.PI / 360) <= 6 && limit < cruise.Speed && ArcClear(Player.Position, Player.Heading, heading, cruise))
            limit = cruise.Speed;
        if (!last && !gate && distance < braking + 8)
        {
            double exit = PreciseBearing(waypoint, Map.Nearest(waypoint, route[1]));
            double angle = Math.Abs(SignedAngle(exit - heading)) * Math.PI / 180;
            double bendSpeed = Math.Min(cruise.BendSpeed(angle),
                Map.Distance(waypoint, route[1]) * cruise.AngularRate / (2 * Math.Max(.000001, Math.Tan(angle / 2))));
            double lead = cruise.Radius * Math.Tan(angle / 2);
            var direction = PreciseDirection(heading);
            var tangent = new WorldPoint(waypoint.X - direction.X * lead, waypoint.Y - direction.Y * lead);
            if (lead <= 6 && angle < Math.PI / 2 && lead <= Math.Min(Map.Distance(waypoint, route[1]) / 2, distance + 1)
                && ArcClear(tangent, heading, exit, cruise)) bendSpeed = cruise.Speed;
            limit = Math.Min(limit, Math.Sqrt(bendSpeed * bendSpeed + 2 * acceleration * Math.Max(0, distance - 2)));
        }
        if (!gate && route.Count > 2 && !Crossing(route[1], route[2]))
            limit = PreviewSpeedLimit(route, cruise, distance, heading, limit);
        // Steering and throttle are applied together by Tick. Even during a reversal,
        // allow low-speed movement if the bow has room, then raise power as the arc opens.
        if (error > 20)
        {
            // Check the rotating bow too when starting next to a shore.
            if (speed < 1 && error > 60 && route.Count > 2 && Crossing(route[1], route[2]))
            {
                double delta = SignedAngle(heading - Player.Heading);
                for (double offset = 0; offset < error; offset += 3)
                {
                    var d = PreciseDirection(Player.Heading + Math.CopySign(offset, delta));
                    var nose = new WorldPoint(Player.Position.X + d.X * HullHalfLength(Player), Player.Position.Y + d.Y * HullHalfLength(Player));
                    if (Map.DepthAt(nose.X, nose.Y) == 3 && Map.DepthAt(nose.X + 12 * d.X, nose.Y + 12 * d.Y) == 3)
                    {
                        State.Throttle = 0;
                        return;
                    }
                }
            }
            var forward = PreciseDirection(Player.Heading);
            double reach = HullHalfLength(Player) + Math.Min(24, braking + 4);
            var ahead = new WorldPoint(Player.Position.X + forward.X * reach, Player.Position.Y + forward.Y * reach);
            if (ahead.Y < 0 || ahead.Y >= Map.Height || !Map.WrapX && (ahead.X < 0 || ahead.X >= Map.Width)
                || !NavigationLineClear(Map, Player.Position, ahead, Passable))
            {
                State.Throttle = 0;
                return;
            }
        }
        if (limit >= cruise.Speed) State.Throttle = 4;
        else if (speed > limit) State.Throttle = (int)(4 * limit / cruise.Speed);
        else State.Throttle = Math.Max(1, (int)Math.Ceiling(4 * limit / cruise.Speed));
    }
    private void CancelNavigation() { rollingTurn = null; StopPlanning(); State.NavigationTarget = null; State.NavigationPath.Clear(); }
}
