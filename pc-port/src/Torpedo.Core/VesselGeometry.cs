namespace Torpedo.Core;

public sealed partial class Simulation
{
    private void UpdateVesselCollisions()
    {
        // a.N(): surface ramming tests the two centre-line segments and
        // sinks the player. Submerged boats and the god cheat are excluded.
        if (State.Depth != Depth.Surface || State.GodMode || Player.Health <= 0) return;
        var playerDirection = Direction(Player.Heading); double playerHalf = HullHalfLength(Player);
        var a = new WorldPoint(Player.Position.X - playerDirection.X * playerHalf, Player.Position.Y - playerDirection.Y * playerHalf);
        var b = new WorldPoint(Player.Position.X + playerDirection.X * playerHalf, Player.Position.Y + playerDirection.Y * playerHalf);
        foreach (var ship in State.Vessels.Skip(1).Where(v => v.Active && v.Health > 0))
        {
            double half = HullHalfLength(ship);
            if (ship.Position.Distance(Player.Position) >= half + playerHalf) continue;
            var d = Direction(ship.Heading);
            var c = new WorldPoint(ship.Position.X - d.X * half, ship.Position.Y - d.Y * half);
            var e = new WorldPoint(ship.Position.X + d.X * half, ship.Position.Y + d.Y * half);
            double dx = b.X - a.X, dy = b.Y - a.Y, sx = e.X - c.X, sy = e.Y - c.Y;
            double divisor = dx * sy - dy * sx;
            if (Math.Abs(divisor) < 1e-10) continue;
            double t = ((c.X - a.X) * sy - (c.Y - a.Y) * sx) / divisor;
            double u = ((c.X - a.X) * dy - (c.Y - a.Y) * dx) / divisor;
            if (t is < 0 or > 1 || u is < 0 or > 1) continue;
            PresentNotice(Content.Chinese[91]); Damage(Player, Player.Health + 1, false); break;
        }
    }
    private double HullHalfLength(Vessel vessel) => OriginalTables.SegmentCounts[OriginalTables.TypeMap[vessel.Type]] *
        (vessel.Type < 3 ? 4 : Content.Sprites[4].Width) / 2;
    private bool TorpedoHitsHull(Torpedo torpedo, Vessel vessel)
    {
        double half = HullHalfLength(vessel), beam = Content.Sprites[4].Height;
        // Reject distant hulls using the entire swept segment, so a fast
        // projectile still cannot tunnel through a ship between substeps.
        double extent = half + beam + 1;
        if (Math.Max(torpedo.Previous.X, torpedo.Position.X) < vessel.Position.X - extent ||
            Math.Min(torpedo.Previous.X, torpedo.Position.X) > vessel.Position.X + extent ||
            Math.Max(torpedo.Previous.Y, torpedo.Position.Y) < vessel.Position.Y - extent ||
            Math.Min(torpedo.Previous.Y, torpedo.Position.Y) > vessel.Position.Y + extent) return false;
        var axis = Direction(vessel.Heading);
        var normal = Direction(vessel.Heading + 90);
        Span<WorldPoint> corners = stackalloc WorldPoint[4];
        for (int i = 0; i < 4; i++)
        {
            int along = i is 0 or 3 ? -1 : 1, across = i < 2 ? 1 : -1;
            corners[i] = new(vessel.Position.X + along * (int)(axis.X * half) + across * normal.X * beam,
                vessel.Position.Y + along * (int)(axis.Y * half) + across * normal.Y * beam);
        }
        if (HullContains(corners, torpedo.Previous) || HullContains(corners, torpedo.Position)) return true;
        for (int i = 0; i < 4; i++)
        {
            var a = corners[i]; var b = corners[(i + 1) % 4];
            double c = Cross(a, b, torpedo.Previous), d = Cross(a, b, torpedo.Position);
            double e = Cross(torpedo.Previous, torpedo.Position, a), f = Cross(torpedo.Previous, torpedo.Position, b);
            if (c * d <= 0 && e * f <= 0 && Math.Max(a.X, b.X) >= Math.Min(torpedo.Previous.X, torpedo.Position.X) &&
                Math.Min(a.X, b.X) <= Math.Max(torpedo.Previous.X, torpedo.Position.X) && Math.Max(a.Y, b.Y) >= Math.Min(torpedo.Previous.Y, torpedo.Position.Y) &&
                Math.Min(a.Y, b.Y) <= Math.Max(torpedo.Previous.Y, torpedo.Position.Y)) return true;
        }
        return false;
    }
    private static double Cross(WorldPoint a, WorldPoint b, WorldPoint p) => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
    private static bool HullContains(ReadOnlySpan<WorldPoint> corners, WorldPoint point)
    {
        bool positive = false, negative = false;
        for (int i = 0; i < 4; i++) { double c = Cross(corners[i], corners[(i + 1) % 4], point); positive |= c > 1e-8; negative |= c < -1e-8; }
        return !(positive && negative);
    }
}
