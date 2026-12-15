namespace Torpedo.Core;

public sealed partial class Simulation
{
    private (List<WorldPoint> Path, WorldPoint Entry, WorldPoint Exit, int Gear)? rollingTurn;

    private bool BrakeForPassage(WorldPoint entry, WorldPoint exit, double remaining, double speed, Cruise cruise)
    {
        double angle = Math.Abs(SignedAngle(PreciseBearing(entry, Map.Nearest(entry, exit)) - Player.Heading)) * Math.PI / 180;
        // Reserve room for the bow to finish turning before the shallow lip.
        double margin = HullHalfLength(Player) > 6 ? .5 : 3.5;
        double turnTime = angle / cruise.AngularRate;
        double through = Math.Min(cruise.Speed, 1 / Math.Max(.01, turnTime));
        double brakeDistance = Math.Max(0, (speed * speed - through * through) / (2 * cruise.Acceleration));
        return remaining <= brakeDistance + margin + speed / 60;
    }

    // The narrow passage is crossed parallel to its axis. Test a moving turn
    // with simultaneous throttle changes before falling back to a pivot.
    private bool TryRollingTurn(List<WorldPoint> route, Cruise cruise, double speed, double approach)
    {
        var entry = route[0];
        var exit = route[1];
        double heading = PreciseBearing(entry, Map.Nearest(entry, exit));
        double angle = SignedAngle(heading - Player.Heading);
        if (rollingTurn is { } turn && turn.Path == route && turn.Entry == entry && turn.Exit == exit)
        {
            if (Math.Abs(angle) <= .001) return false;
            State.TargetHeading = heading;
            State.Throttle = turn.Gear == 0 ? (speed > 1 ? 0 : 1) : turn.Gear;
            return true;
        }
        if (approach > cruise.Radius + 6 || cruise.Speed <= 0 || Math.Abs(angle) > 120) return false;
        var axis = PreciseDirection(heading);
        double bow = HullHalfLength(Player);
        double duration = Math.Abs(angle) * Math.PI / 180 / cruise.AngularRate;
        if (duration > 5) return false;
        int steps = Math.Max(1, (int)Math.Ceiling(duration * 60));
        double dt = duration / steps;
        for (int gear = 4; gear >= 0; gear--)
        {
            double target = gear == 0 ? 1 : cruise.Speed * gear / 4;
            double velocity = speed;
            var p = Player.Position;
            bool clear = true;
            for (int i = 1; i <= steps; i++)
            {
                velocity += Math.Clamp(target - velocity, -cruise.Acceleration * dt, cruise.Acceleration * dt);
                var d = PreciseDirection(Player.Heading + angle * i / steps);
                p = new(Map.NormalizeX(p.X + d.X * velocity * dt), p.Y + d.Y * velocity * dt);
                var nose = new WorldPoint(p.X + d.X * bow, p.Y + d.Y * bow);
                int depth = Map.DepthAt(nose.X, nose.Y);
                if (!FinitePoint(p) || depth > NavigableDepth && (depth != 3 ||
                    Map.DepthAt(nose.X + d.X * 12, nose.Y + d.Y * 12) == 3))
                {
                    clear = false;
                    break;
                }
            }
            if (!clear) continue;
            double dx = Map.DeltaX(p.X - entry.X), dy = p.Y - entry.Y;
            double along = dx * axis.X + dy * axis.Y;
            double across = dx * axis.Y - dy * axis.X;
            if (Math.Abs(across) > 3.8 || along < -5 || along > 6 - bow - .3 ||
                velocity * velocity / (2 * cruise.Acceleration) > 20 - along) continue;
            rollingTurn = (route, entry, exit, gear);
            State.TargetHeading = heading;
            State.Throttle = gear == 0 ? (speed > 1 ? 0 : 1) : gear;
            return Math.Abs(angle) > .001;
        }
        return false;
    }
}
