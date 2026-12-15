namespace Torpedo.Core;

public sealed partial class Simulation
{
    // Distance travelled at normal speed costs twice as much real time as
    // distance travelled in automatic fast-forward. Overlapping zones count once.
    private void PreferFastWater(List<WorldPoint> route)
    {
        if (!State.AutoFastForward || State.MissionIndex is 1 or 2 ||
            State.Ammunition < FrontCapacity || State.RearAmmunition < RearCapacity) return;
        var stations = State.Vessels.Where(v => v.Type == 14 && v.Active && v.Health > 0).Select(v => v.Position).ToArray();
        if (stations.Length == 0) return;
        var start = Player.Position;
        var intervals = new List<(double Begin, double End)>();
        double Cost(WorldPoint a, WorldPoint b)
        {
            intervals.Clear();
            var end = Map.Nearest(a, b);
            double length = a.Distance(end);
            if (length < .01) return 0;
            foreach (var station in stations)
            {
                var p = Map.Nearest(a, station);
                double along = ((p.X - a.X) * (end.X - a.X) + (p.Y - a.Y) * (end.Y - a.Y)) / length;
                double side = ((p.X - a.X) * (end.Y - a.Y) - (p.Y - a.Y) * (end.X - a.X)) / length;
                if (Math.Abs(side) >= FastForwardContactRadius) continue;
                double half = Math.Sqrt(FastForwardContactRadius * FastForwardContactRadius - side * side);
                if (along + half > 0 && along - half < length)
                    intervals.Add((Math.Max(0, along - half), Math.Min(length, along + half)));
            }
            intervals.Sort();
            double total = length, covered = 0;
            foreach (var (begin, finish) in intervals)
            {
                total += Math.Max(0, finish - Math.Max(covered, begin));
                covered = Math.Max(covered, finish);
            }
            return total;
        }
        for (int i = 0; i < route.Count; i++)
        {
            var end = route[i];
            double length = Map.Distance(start, end);
            if (length >= FastForwardContactRadius && NavigationLineClear(Map, start, end, Passable))
            {
                var d = PreciseDirection(PreciseBearing(start, Map.Nearest(start, end)));
                double best = Cost(start, end);
                WorldPoint? via = null;
                foreach (var station in stations)
                {
                    var center = Map.Nearest(start, station);
                    if (DistanceToSegment(center, start, Map.Nearest(start, end)) >= FastForwardContactRadius) continue;
                    foreach (int side in new[] { -1, 1 })
                    foreach (double factor in new[] { 1.04, 1.2, 1.5 })
                    {
                        double offset = side * factor * FastForwardContactRadius;
                        var p = new WorldPoint(Map.NormalizeX(center.X - d.Y * offset), center.Y + d.X * offset);
                        if (!FinitePoint(p) || !Passable(p)) continue;
                        double angle = Math.Abs(SignedAngle(PreciseBearing(start, Map.Nearest(start, p)) -
                            PreciseBearing(p, Map.Nearest(p, end)))) * Math.PI / 180;
                        double score = Cost(start, p) + Cost(p, end) + CurrentCruise.Radius * angle;
                        if (score + 4 >= best || !NavigationLineClear(Map, start, p, Passable) ||
                            !NavigationLineClear(Map, p, end, Passable)) continue;
                        best = score;
                        via = p;
                    }
                }
                if (via.HasValue) route.Insert(i++, via.Value);
            }
            start = end;
        }
    }

    private bool YieldToTraffic(List<WorldPoint> route, Cruise cruise, double speed)
    {
        if (State.GodMode || State.Depth != Depth.Surface || State.Vessels.Count < 2) return false;
        var a = Player.Position;
        var b = Map.Nearest(a, route[0]);
        double length = a.Distance(b);
        if (length < .01) return false;
        var d = PreciseDirection(PreciseBearing(a, b));
        double braking = speed * speed / (2 * cruise.Acceleration);
        double look = Math.Min(length, braking + 2 * cruise.Radius + 64);
        for (int i = 1; i < State.Vessels.Count; i++)
        {
            var ship = State.Vessels[i];
            if (!ship.Active || ship.Health <= 0) continue;
            var p = Map.Nearest(a, ship.Position);
            double clearance = HullHalfLength(Player) + HullHalfLength(ship) + 2;
            double along = (p.X - a.X) * d.X + (p.Y - a.Y) * d.Y;
            if (along < 0 || along > look + clearance) continue;
            bool moving = ship.Speed > .01;
            if (moving)
            {
                var v = Direction(ship.Heading);
                double horizon = Math.Min(look / Math.Max(1, speed), speed / cruise.Acceleration + 2);
                double vx = v.X * ship.Speed * LegacySpeedScale - d.X * speed;
                double vy = v.Y * ship.Speed * LegacySpeedScale - d.Y * speed;
                double closing = (a.X - p.X) * vx + (a.Y - p.Y) * vy;
                if (closing <= 0) continue;
                double time = Math.Min(horizon, closing / (vx * vx + vy * vy));
                var separation = new WorldPoint(p.X + vx * time, p.Y + vy * time);
                if (a.Distance(separation) >= clearance) continue;
                // Yield across traffic. For opposing courses, stopping would
                // leave us in the other ship's path, so pass to one side.
                if (v.X * d.X + v.Y * d.Y > -.8) return true;
                p = new(p.X + v.X * ship.Speed * LegacySpeedScale * time,
                    p.Y + v.Y * ship.Speed * LegacySpeedScale * time);
            }
            else if (DistanceToSegment(p, a, b) >= clearance) continue;
            WorldPoint? detour = null;
            double best = double.MaxValue;
            foreach (int side in new[] { -1, 1 })
            {
                double shift = side * (clearance + Math.Max(moving ? clearance : 8, cruise.Radius));
                var via = new WorldPoint(Map.NormalizeX(p.X - d.Y * shift), p.Y + d.X * shift);
                var local = Map.Nearest(a, via);
                double cost = a.Distance(local) + local.Distance(b);
                if (cost >= best || !FinitePoint(via) || DistanceToSegment(p, a, local) < clearance ||
                    DistanceToSegment(p, local, b) < clearance || !NavigationLineClear(Map, a, via, Passable) ||
                    !NavigationLineClear(Map, via, route[0], Passable)) continue;
                best = cost;
                detour = via;
            }
            if (detour.HasValue && route.Count < 30000) { route.Insert(0, detour.Value); return false; }
            if (moving || along <= braking + clearance + 4)
            {
                if (!moving && route.Count == 1 && p.Distance(b) < clearance && speed < .1)
                {
                    CancelNavigation();
                    State.TargetHeading = null;
                    Tell("目标位置有船停泊，已在附近停车。");
                }
                return true;
            }
        }
        return false;
    }
}
