namespace Torpedo.Core;

public enum NavigationMode { Original, Target }

public sealed partial class Simulation
{
    public bool NavigateTo(WorldPoint destination)
    {
        if (State.NavigationMode != NavigationMode.Target || State.AttackMode || State.Paused || NoticePaused || State.Completed || State.Failed ||
            !double.IsFinite(destination.X) || !double.IsFinite(destination.Y)) return false;
        destination = new(Map.BoundX(destination.X), Math.Clamp(destination.Y, 0, Map.Height - 1));
        if (Passable(destination) && NavigationLineClear(Player.Position, destination))
        {
            State.NavigationTarget = destination; State.NavigationPath = [destination];
            State.TargetHeading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, destination));
            Tell("自动航行目标已设置。"); return true;
        }
        var path = FindWaterPath(Player.Position, destination, Passable, out bool hasEndpoints);
        if (path == null) { Tell(hasEndpoints ? "未找到可达航路。" : "目标附近没有可航行水域。"); return false; }
        State.NavigationTarget = path[^1]; State.NavigationPath = path; State.TargetHeading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, path[0]));
        Tell("自动航行目标已设置。"); return true;
    }
    public List<WorldPoint>? PlanSurfaceCourse(WorldPoint origin, WorldPoint destination)
    {
        bool ClearWater(WorldPoint p) => p.X >= 0 && p.Y >= 0 && p.X < Map.Width && p.Y < Map.Height &&
            Map.DepthAt(p.X, p.Y) < 3 && !Map.HasLandSamples((int)p.X / 24, (int)p.Y / 24, 1);
        return NavigationLineClear(origin, destination, ClearWater) ? [destination] : FindWaterPath(origin, destination, ClearWater, out _);
    }
    private List<WorldPoint>? FindWaterPath(WorldPoint origin, WorldPoint destination, Func<WorldPoint, bool> passable, out bool hasEndpoints)
    {
        int columns = (Map.Width + 11) / 12, rows = (Map.Height + 11) / 12;
        WorldPoint At(int id) => new(id % columns * 12, id / columns * 12);
        bool Water(int id) => id >= 0 && id < columns * rows && passable(At(id));
        int Closest(WorldPoint p)
        {
            int px = Math.Clamp((int)Math.Round(p.X / 12), 0, columns - 1), py = Math.Clamp((int)Math.Round(p.Y / 12), 0, rows - 1);
            for (int radius = 0; radius <= 8; radius++)
            {
                int best = -1; double distance = double.MaxValue;
                for (int y = Math.Max(0, py - radius); y <= Math.Min(rows - 1, py + radius); y++)
                    for (int x = px - radius; x <= px + radius; x++)
                    {
                        if (!Map.WrapX && (x < 0 || x >= columns)) continue;
                        int id = y * columns + ((x % columns) + columns) % columns;
                        double d = Map.Distance(At(id), p);
                        if (Water(id) && d < distance) { best = id; distance = d; }
                    }
                if (best >= 0) return best;
            }
            return -1;
        }
        int start = Closest(origin), goal = Closest(destination);
        hasEndpoints = start >= 0 && goal >= 0;
        if (!hasEndpoints) return null;
        var queue = new PriorityQueue<int, double>(); var costs = new Dictionary<int, double> { [start] = 0 }; var previous = new Dictionary<int, int>();
        queue.Enqueue(start, 0); var visited = new HashSet<int>();
        while (queue.TryDequeue(out int current, out _) && visited.Count < 30000)
        {
            if (!visited.Add(current)) continue;
            if (current == goal) break;
            int x = current % columns, y = current / columns;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0 || !Map.WrapX && (x + dx < 0 || x + dx >= columns) || y + dy < 0 || y + dy >= rows) continue;
                int nx = (x + dx + columns) % columns;
                int next = (y + dy) * columns + nx;
                if (!Water(next) || dx != 0 && dy != 0 && (!Water(y * columns + nx) || !Water((y + dy) * columns + x))) continue;
                double cost = costs[current] + (dx != 0 && dy != 0 ? Math.Sqrt(2) : 1);
                if (costs.TryGetValue(next, out double known) && cost >= known) continue;
                costs[next] = cost; previous[next] = current; queue.Enqueue(next, cost + Map.Distance(At(next), At(goal)) / 12);
            }
        }
        if (!visited.Contains(goal)) return null;
        var path = new List<WorldPoint>();
        for (int current = goal; current != start; current = previous[current]) path.Add(At(current));
        path.Reverse();
        var final = passable(destination) ? destination : At(goal);
        if (path.Count == 0 || Map.Distance(path[^1], final) > .01) path.Add(final);
        // Steer towards the farthest reachable bend rather than chasing
        // every 12-unit grid cell and alternating diagonal/cardinal headings.
        var smooth = new List<WorldPoint>(); var anchor = origin; int first = 0;
        while (first < path.Count)
        {
            int next = path.Count - 1;
            while (next > first && !NavigationLineClear(anchor, path[next], passable)) next--;
            smooth.Add(path[next]); anchor = path[next]; first = next + 1;
        }
        return smooth;
    }
    private bool Passable(WorldPoint point) => Map.DepthAt(point.X, point.Y) <= (State.GodMode ? 2 : State.Depth == Depth.Deep ? 0 : State.Depth == Depth.Periscope ? 1 : 2);
    private bool NavigationLineClear(WorldPoint from, WorldPoint to) => NavigationLineClear(from, to, Passable);
    private bool NavigationLineClear(WorldPoint from, WorldPoint to, Func<WorldPoint, bool> passable)
    {
        to = Map.Nearest(from, to);
        int steps = Math.Max(1, (int)Math.Ceiling(from.Distance(to) / 4));
        for (int i = 1; i <= steps; i++)
        {
            double t = i / (double)steps;
            var point = new WorldPoint(Map.NormalizeX(from.X + (to.X - from.X) * t), from.Y + (to.Y - from.Y) * t);
            if (!passable(point)) return false;
        }
        return true;
    }
    private void UpdateNavigator()
    {
        if (State.NavigationMode != NavigationMode.Target || State.NavigationTarget is not WorldPoint target || State.NavigationPath.Count == 0) return;
        while (State.NavigationPath.Count > 1 && Map.Distance(Player.Position, State.NavigationPath[0]) < 8) State.NavigationPath.RemoveAt(0);
        var waypoint = State.NavigationPath[0]; double distance = Map.Distance(Player.Position, target);
        if (distance < State.Submarine.ArrivalRadius)
        {
            State.Throttle = 0; State.TargetHeading = null;
            if (Player.Speed >= .5) return;
        }
        if (distance < State.Submarine.ArrivalRadius && Player.Speed < .5)
        {
            Player.Position = target; Player.Speed = 0; State.Throttle = 0; State.TargetHeading = null; CancelNavigation(); Tell("已到达目标位置，停车。"); return;
        }
        State.TargetHeading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, waypoint));
        double error = Math.Abs(SignedAngle(State.TargetHeading.Value - Player.Heading));
        double speed = Player.Speed * LegacySpeedScale, acceleration = State.Submarine.Acceleration * LegacySpeedScale;
        double braking = speed * speed / (2 * acceleration);
        State.Throttle = distance < braking + State.Submarine.ArrivalRadius || error > 20 ? 0 : error > 8 ? 1 : 4;
    }
    private void CancelNavigation() { State.NavigationTarget = null; State.NavigationPath.Clear(); }
}


