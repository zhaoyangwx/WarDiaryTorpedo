namespace Torpedo.Core;

public sealed partial class Simulation
{
    public WorldPoint OriginalReferenceCenter => State.ReferenceCenter ?? ClampOriginalCenter(Player.Position);
    private WorldPoint ClampOriginalCenter(WorldPoint point)
    {
        if (State.RegionalHunt is RegionalHuntSettings hunt &&
            Player.Position.X >= hunt.OriginalOrigin.X && Player.Position.X <= hunt.OriginalOrigin.X + Content.Map.Width &&
            Player.Position.Y >= hunt.OriginalOrigin.Y && Player.Position.Y <= hunt.OriginalOrigin.Y + Content.Map.Height)
        {
            var origin = hunt.OriginalOrigin;
            return new(Math.Clamp(point.X, origin.X + 88, origin.X + Content.Map.Width - 88),
                Math.Clamp(point.Y, origin.Y + 104, origin.Y + Content.Map.Height - 104));
        }
        double x = Math.Min(88, Map.Width / 2d), y = Math.Min(104, Map.Height / 2d);
        return new(Map.WrapX ? Map.NormalizeX(point.X) : Math.Clamp(point.X, x, Map.Width - x), Math.Clamp(point.Y, y, Map.Height - y));
    }
    // a.N() selects the closest ship before a.z() tests its projected midpoint.
    // The port photograph events only advance the objective, even at an empty dock.
    internal WorldPoint OriginalFollowTarget()
    {
        var player = Player.Position;
        int px = (int)player.X, py = (int)player.Y;
        int dx = 0, dy = 0;
        double best = double.PositiveInfinity;
        for (int i = 1; i < State.Vessels.Count; i++)
        {
            var v = State.Vessels[i];
            if (!v.Active || v.Friendly || v.Health <= 0) continue;
            int x = (int)Map.DeltaX((int)v.Position.X - px), y = (int)v.Position.Y - py;
            double distance = (double)x * x + (double)y * y;
            if (distance >= best) continue;
            best = distance;
            dx = x; dy = y;
        }
        int halfX = dx >> 1, projectedY = (3 * dy) >> 3;
        if ((double)halfX * halfX + (double)projectedY * projectedY >= 44 * 44) return player;
        return new(player.X + halfX, player.Y + (dy >> 1));
    }

    private void UpdateOriginalCamera(double dt)
    {
        var target = OriginalFollowTarget();
        var center = OriginalReferenceCenter;
        double x = Map.DeltaX(target.X - center.X), y = (target.Y - center.Y) * .75;
        if (Math.Abs(x) < 2 && Math.Abs(y) < 2) { State.ReferenceCenter = ClampOriginalCenter(target); return; }
        double distance = Math.Sqrt(x * x + y * y), step = Math.Min(distance, State.Submarine.MaximumSpeed * 1000 / 512 * dt);
        if (distance > 0) center = new(center.X + x / distance * step, center.Y + y / distance * step / .75);
        State.ReferenceCenter = ClampOriginalCenter(center);
    }
}
