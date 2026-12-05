namespace Torpedo.Core;

public readonly record struct WorldPoint(double X, double Y)
{
    public double Distance(WorldPoint b) => Math.Sqrt((X - b.X) * (X - b.X) + (Y - b.Y) * (Y - b.Y));
}
public sealed record LegacyShip(WorldPoint Position, int Type, int Objective, int EventIndex, bool Active,
    int HealthPercent, int Formation, int Heading, int Route, int RouteFlags, int RouteStart);
public sealed record LegacyEvent(WorldPoint Position, bool Active, int Flags, int Type, int Shape,
    int Width, int Height, int[][] Links, int[] Parameters);

public sealed record LegacyMission(string File, string Briefing, WorldPoint Start, WorldPoint[][] Routes,
    LegacyShip[] Ships, LegacyEvent[] Events)
{
    // Recovered a.void_b(int), a.a(int,byte[],int), a.b(int,byte[],int).
    public static LegacyMission Parse(string file, byte[] bytes, int index, string briefing)
    {
        var r = new BigEndianReader(bytes);
        WorldPoint Point() => new(r.Byte() * 12, r.Byte() * 12);
        var start = Point();
        var routes = new List<WorldPoint[]>();
        int routeCount = r.Byte();
        for (int i = 0; i < routeCount; i++)
        {
            int count = r.Byte();
            if (count == 0) throw new InvalidDataException("Empty legacy route.");
            var points = new WorldPoint[count]; points[0] = Point();
            for (int j = 1; j < count; j++) points[j] = new(points[j - 1].X + r.SignedByte() * 12, points[j - 1].Y + r.SignedByte() * 12);
            routes.Add(points);
        }
        var ships = new List<LegacyShip>(); int shipCount = r.Byte();
        for (int i = 0; i < shipCount; i++)
        {
            var pos = Point(); int type = r.Byte(), objective = r.Byte(), ev = r.SignedByte();
            bool active = r.Byte() != 1; int hp = r.Byte(), formation = r.Byte(), heading = r.Byte() * 45 % 360;
            int route = r.SignedByte(), routeSpeed = -1, routeStart = -1;
            if (route != -1) { routeSpeed = r.Byte(); routeStart = r.Byte(); }
            if (type > 14 || route >= routes.Count) throw new InvalidDataException("Unknown legacy vessel or route.");
            ships.Add(new(pos, type, objective, ev, active, hp, formation, heading, route, routeSpeed, routeStart));
        }
        var events = new List<LegacyEvent>(); int eventCount = r.Byte();
        for (int i = 0; i < eventCount; i++)
        {
            var pos = Point(); bool active = r.Byte() != 1; int flags = r.Byte(), type = r.Byte(), shape = r.Byte();
            int width = 0, height = 0;
            int Radius() { int value = r.Byte() * 12; return value > 0 ? value : type == 2 ? 12 : 6; }
            if (shape == 0) width = height = Radius();
            else if (shape is 1 or 2) { width = Radius(); height = Radius(); }
            else throw new InvalidDataException("Unknown event shape.");
            int[][] links = Enumerable.Range(0, 3).Select(_ => Enumerable.Range(0, r.Byte()).Select(_ => (int)r.Byte()).ToArray()).ToArray();
            var args = new List<int>();
            int Read() { int value = r.Byte(); args.Add(value); return value; }
            switch (type)
            {
                case 9: case 16: case 1: case 7: case 14: case 13: case 4: Read(); break;
                case 5: case 6: Read(); Read(); Read(); break;
                case 10: Read(); Read(); break;
                case 2:
                    int kind = Read();
                    if (kind is 1 or 3) Read(); else if (kind == 2) { Read(); Read(); }
                    Read(); break;
                case 0: case 3: case 8: case 11: case 12: case 15: break;
                default: throw new InvalidDataException("Unknown event type: " + type);
            }
            events.Add(new(pos, active, flags, type, shape, width, height, links, args.ToArray()));
        }
        r.RequireEnd();
        return new(file, briefing, start, routes.ToArray(), ships.ToArray(), events.ToArray());
    }
}
