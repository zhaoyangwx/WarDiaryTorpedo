namespace Torpedo.Core;

// a.E/F, a.short_a and a.int_a: original integer sine and inverse lookup.
public static class LegacyMath
{
    private static readonly int[] Sines = MakeSines();
    private static readonly int[] Angles = MakeAngles();
    private static int[] MakeSines()
    {
        var table = new int[360]; int velocity = 20520, position = 0;
        for (int i = 0; i < 360; i++) { int value = position / 57; position += (velocity -= value) / 57; table[i] = value; }
        return table;
    }
    private static int[] MakeAngles()
    {
        var result = new int[Math.Max(361, Sines.Take(91).Max() + 1)]; int start = 0;
        for (int angle = 0; angle <= 90; angle++)
        { for (int sample = start; sample <= Sines[angle] && sample < result.Length; sample++) result[sample] = angle; start = Sines[angle] + 1; }
        return result;
    }
    public static int Sin(int heading) => Sines[(heading % 360 + 360) % 360];
    public static WorldPoint Direction(double heading)
    {
        int angle = (int)Simulation.Normalize(heading);
        return new(Sin(angle + 90) / 360d, Sin(angle) / 360d);
    }
    public static int IntegerSqrt(long value)
    {
        if (value <= 0) return 0;
        long root = (long)Math.Sqrt(value);
        while ((root + 1) * (root + 1) <= value) root++;
        while (root * root > value) root--;
        return (int)root;
    }
    public static int Bearing(WorldPoint from, WorldPoint to)
    {
        int x = (int)to.X - (int)from.X, y = (int)to.Y - (int)from.Y;
        int distance = IntegerSqrt((long)x * x + (long)y * y);
        if (distance == 0) return 0;
        int sample = (int)Math.Min(Angles.Length - 1, Math.Abs((long)y * 360 / distance));
        int angle = Angles[sample];
        if (x < 0) return y < 0 ? 180 + angle : 180 - angle;
        return y < 0 ? 359 - angle : angle;
    }
}
