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
    private void UpdateOriginalCamera(double dt)
    {
        // a.z()/a.void_b: the original reference viewport has its own smoothed
        // center. Free PC camera movement never feeds back into this state.
        var player = Player.Position; var target = player;
        Vessel? nearest = null;
        double nearestSq = double.PositiveInfinity;
        for (int i = 1; i < State.Vessels.Count; i++)
        {
            var v = State.Vessels[i];
            if (!v.Active || v.Friendly || v.Health <= 0) continue;
            double dx = Map.DeltaX(v.Position.X - player.X), dy = v.Position.Y - player.Y;
            double sq = dx * dx + dy * dy;
            if (sq < nearestSq) { nearest = v; nearestSq = sq; }
        }
        if (nearest != null)
        {
            double dx = (Map.DeltaX(nearest.Position.X - player.X)) / 2, dy = (nearest.Position.Y - player.Y) * 3 / 8;
            if (dx * dx + dy * dy < 1936) target = new(player.X + dx, player.Y + (nearest.Position.Y - player.Y) / 2);
        }
        var center = OriginalReferenceCenter;
        double x = Map.DeltaX(target.X - center.X), y = (target.Y - center.Y) * .75;
        if (Math.Abs(x) < 2 && Math.Abs(y) < 2) { State.ReferenceCenter = ClampOriginalCenter(target); return; }
        double distance = Math.Sqrt(x * x + y * y), step = Math.Min(distance, State.Submarine.MaximumSpeed * 1000 / 512 * dt);
        if (distance > 0) center = new(center.X + x / distance * step, center.Y + y / distance * step / .75);
        State.ReferenceCenter = ClampOriginalCenter(center);
    }
}
