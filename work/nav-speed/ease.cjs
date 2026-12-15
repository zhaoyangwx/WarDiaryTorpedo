const fs=require('fs'),p='pc-port/src/Torpedo.Core/Navigation.cs'
let s=fs.readFileSync(p,'utf8').replaceAll('\r','')
s=s.replace('Passable, out bool endpoints);','Passable, out bool endpoints, cruise: CurrentCruise);').replace('        int depth = plannedDepth','        var cruise = CurrentCruise;\n        int depth = plannedDepth').replace('out bool endpoints, token: token','out bool endpoints, token: token, cruise: cruise').replace('CancellationToken token = default)','CancellationToken token = default, Cruise? cruise = null)').replace('        return smooth;',`        if (cruise is Cruise profile && smooth.Count > 1)
            EaseTurns(map, origin, smooth, profile, passable, token);
        return smooth;`)
s=s.replace('    private bool Passable(WorldPoint point)',`    private readonly record struct Cruise(double Speed, double AngularRate, double Acceleration)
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
            double best = Cost(b);
            double step = pass == 0 ? Math.Clamp(cruise.Radius * 2, 12, 96) : 6;
            for (int y = -2; y <= 2; y++)
            for (int x = -2; x <= 2; x++)
            {
                if (x == 0 && y == 0) continue;
                var p = new WorldPoint(map.NormalizeX(b.X + x * step), b.Y + y * step);
                if (p.X < 0 || p.X >= map.Width || p.Y < 0 || p.Y >= map.Height ||
                    map.Distance(a, p) < 6 || map.Distance(p, c) < 6 || !passable(p)) continue;
                double score = Cost(p);
                if (score + .01 >= best || !NavigationLineClear(map, a, p, passable) ||
                    !NavigationLineClear(map, p, c, passable)) continue;
                route[i] = p;
                best = score;
            }
        }
    }

    private bool Passable(WorldPoint point)`)
s=s.replace('        double radiansPerSecond = State.Submarine.TurnRate * LegacySpeedScale * Math.PI / 180;\n        double TurnSpeed(double angle) => 2.5 * radiansPerSecond /\n            Math.Max(.000001, 1 - Math.Cos(angle * Math.PI / 180));','        var cruise = CurrentCruise;').replace('double limit = TurnSpeed(error);','double limit = cruise.BendSpeed(error * Math.PI / 180);').replace('double bendSpeed = TurnSpeed(SignedAngle(exit - heading));',`double angle = Math.Abs(SignedAngle(exit - heading)) * Math.PI / 180;
            double bendSpeed = Math.Min(cruise.BendSpeed(angle),
                Map.Distance(waypoint, route[1]) * cruise.AngularRate / (2 * Math.Max(.000001, Math.Tan(angle / 2))));`)
fs.writeFileSync(p,s.replaceAll('\n','\r\n'))
let f='work/nav-speed/Program.cs'
fs.writeFileSync(f,fs.readFileSync(f,'utf8').replace('Range(0,13)','Range(0,55)'))
