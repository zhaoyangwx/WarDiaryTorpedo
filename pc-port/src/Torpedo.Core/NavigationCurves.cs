namespace Torpedo.Core;

public sealed partial class Simulation
{
    // Fit tangent arcs as a chain. Adjacent turns share the same straight leg,
    // so the sum of their tangent lengths must fit before either turn is cut.
    private static void RoundCourse(LegacyMap map, WorldPoint origin, List<WorldPoint> path,
        Cruise cruise, Func<WorldPoint, bool> water, CancellationToken token)
    {
        if (cruise.Radius < 1 || cruise.Radius > 160 || path.Count < 2) return;
        var result = new List<WorldPoint>();
        var arcs = new List<WorldPoint>();
        double reserved = 0;
        for (int i = 0; i < path.Count - 1; i++)
        {
            token.ThrowIfCancellationRequested();
            var v = path[i];
            var a = map.Nearest(v, i == 0 ? origin : path[i - 1]);
            var b = map.Nearest(v, path[i + 1]);
            double heading = PreciseBearing(a, v);
            double angle = SignedAngle(PreciseBearing(v, b) - heading);
            double tangent = Math.Tan(Math.Abs(angle) * Math.PI / 360);
            double available = a.Distance(v) - reserved;
            if (i + 2 < path.Count)
            {
                var c = map.Nearest(b, path[i + 2]);
                double next = Math.Abs(SignedAngle(PreciseBearing(b, c) - PreciseBearing(v, b)));
                double nextLead = cruise.Radius * Math.Tan(next * Math.PI / 360);
                available = Math.Min(available, v.Distance(b) - Math.Min(nextLead, v.Distance(b) / 2));
            }
            else available = Math.Min(available, v.Distance(b) - 4);
            reserved = 0;
            if (Math.Abs(angle) is < 12 or > 150 || available < cruise.Radius * tangent)
            {
                result.Add(v);
                continue;
            }
            // Approximate the circle with intersections of successive tangents.
            // The normal steering controller starts each small turn at its tangent.
            foreach (double factor in new[] { 1.7, 1.3, 1.05, 1.0 })
            {
                double radius = Math.Min(cruise.Radius * factor, available / tangent);
                double lead = radius * tangent;
                if (lead < 5) break;
                int count = Math.Max(2, (int)Math.Ceiling(Math.Abs(angle) / Math.Min(25, 360 / Math.PI * Math.Atan(5 / radius))));
                double delta = angle / count;
                double halfStep = radius * Math.Tan(Math.Abs(delta) * Math.PI / 360);
                var d = PreciseDirection(heading);
                var point = new WorldPoint(v.X - d.X * (lead - halfStep), v.Y - d.Y * (lead - halfStep));
                arcs.Clear();
                for (int j = 0; j < count; j++)
                {
                    if (point.Y < 0 || point.Y >= map.Height || !map.WrapX && (point.X < 0 || point.X >= map.Width)) break;
                    var p = new WorldPoint(map.NormalizeX(point.X), point.Y);
                    if (!water(p) || j > 0 && !NavigationLineClear(map, arcs[^1], p, water)) break;
                    arcs.Add(p);
                    d = PreciseDirection(heading + (j + 1) * delta);
                    point = new(point.X + 2 * halfStep * d.X, point.Y + 2 * halfStep * d.Y);
                }
                if (arcs.Count != count) continue;
                result.AddRange(arcs);
                reserved = lead;
                break;
            }
            if (reserved == 0) result.Add(v);
        }
        if (result.Count >= 30000) return;
        result.Add(path[^1]);
        path.Clear();
        path.AddRange(result);
    }

    // Propagate downstream speed constraints back across short legs. A new
    // throttle order must still leave room to brake for the next tight bend.
    private double PreviewSpeedLimit(List<WorldPoint> route, Cruise cruise, double distance, double incoming, double limit)
    {
        double horizon = cruise.Speed * cruise.Speed / (2 * cruise.Acceleration) + 6;
        for (int i = 1; i < route.Count - 1 && distance < horizon; i++)
        {
            var a = route[i - 1];
            var b = route[i];
            var c = route[i + 1];
            double leg = Map.Distance(a, b);
            double heading = PreciseBearing(a, Map.Nearest(a, b));
            double exit = PreciseBearing(b, Map.Nearest(b, c));
            double angle = Math.Abs(SignedAngle(exit - heading)) * Math.PI / 180;
            double entry = Math.Abs(SignedAngle(heading - incoming)) * Math.PI / 180;
            distance += leg;
            incoming = heading;
            if (distance >= horizon || angle < .001) continue;
            double tangent = Math.Tan(angle / 2);
            double fit = cruise.AngularRate * Math.Min(6 / tangent,
                Math.Min(leg / (tangent + Math.Tan(entry / 2)), Map.Distance(b, c) / tangent));
            if (fit >= cruise.Speed) continue;
            double speed = Math.Min(fit, cruise.BendSpeed(angle));
            limit = Math.Min(limit, Math.Sqrt(speed * speed + 2 * cruise.Acceleration * Math.Max(0, distance - 2)));
        }
        return limit;
    }
}