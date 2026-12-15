const fs=require("fs"),file="pc-port/src/Torpedo.Core/Navigation.cs";let s=fs.readFileSync(file,"utf8").replaceAll("\r","")
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,()=>b)}
sub("Cruise? cruise = null)", "Cruise? cruise = null, bool checkPocket = true)")
sub("        // Allocate only touched",`        // Move checks both the bow and a point 12 units ahead. A single sample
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
        // Allocate only touched`)
sub('        while (route.Count > 1)',`        bool Crossing(WorldPoint a, WorldPoint b)
        {
            double dx = Map.DeltaX(b.X - a.X), dy = b.Y - a.Y;
            return Math.Abs(dx) + Math.Abs(dy) == 24 && dx * dy == 0 &&
                Map.DepthAt(a.X + dx / 2, a.Y + dy / 2) == 3;
        }
        while (route.Count > 1)`)
sub('            if (approach > 6) break;',`            if (Crossing(route[0], route[1]))
            {
                if (approach > .5 || speed > .1) break;
                State.TargetHeading = PreciseBearing(route[0], Map.Nearest(route[0], route[1]));
                State.Throttle = 0;
                if (Math.Abs(SignedAngle(State.TargetHeading.Value - Player.Heading)) > .1) return;
                route.RemoveAt(0);
                break;
            }
            if (approach > Math.Max(6, cruise.Radius * 1.5)) break;`)
sub('        double heading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, waypoint));',`        bool gate = !last && Crossing(waypoint, route[1]);
        double heading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, waypoint));`)
sub('        double limit = cruise.BendSpeed(error * Math.PI / 180);',`        if (gate && distance <= braking + .35)
        {
            State.Throttle = 0;
            return;
        }
        double limit = cruise.BendSpeed(error * Math.PI / 180);
        // Keep power through an open bend if a cruise-speed arc and bow fit.
        if (error > 0 && error < 95 && limit < cruise.Speed && ArcClear(Player.Position, Player.Heading, heading, cruise))
            limit = cruise.Speed;`)
sub('if (!last && distance < braking + 8)', 'if (!last && !gate && distance < braking + 8)')
sub('            limit = Math.Min(limit, Math.Sqrt(bendSpeed',`            double lead = cruise.Radius * Math.Tan(angle / 2);
            var direction = PreciseDirection(heading);
            var tangent = new WorldPoint(waypoint.X - direction.X * lead, waypoint.Y - direction.Y * lead);
            if (angle < Math.PI / 2 && lead <= Math.Min(Map.Distance(waypoint, route[1]) / 2, distance + 1)
                && ArcClear(tangent, heading, exit, cruise)) bendSpeed = cruise.Speed;
            limit = Math.Min(limit, Math.Sqrt(bendSpeed`)
sub('    private void UpdateNavigator()',`    private bool ArcClear(WorldPoint start, double from, double to, Cruise cruise)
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

    private void UpdateNavigator()`)
fs.writeFileSync(file,s)
