namespace Torpedo.Core;

public readonly record struct InterceptSolution(WorldPoint Point, double Seconds, bool InRange);
public static class Intercept
{
    public static InterceptSolution? Solve(WorldPoint origin, WorldPoint target, WorldPoint velocity, double speed, double range)
    {
        double x = target.X - origin.X, y = target.Y - origin.Y;
        double a = velocity.X * velocity.X + velocity.Y * velocity.Y - speed * speed;
        double b = 2 * (x * velocity.X + y * velocity.Y), c = x * x + y * y;
        if (c < 1e-12) return new(target, 0, true);
        double time;
        if (Math.Abs(a) < 1e-10)
        {
            if (Math.Abs(b) < 1e-10 || -c / b < 0) return null;
            time = -c / b;
        }
        else
        {
            double discriminant = b * b - 4 * a * c;
            if (discriminant < 0) return null;
            double root = Math.Sqrt(discriminant);
            double t1 = (-b - root) / (2 * a), t2 = (-b + root) / (2 * a);
            time = t1 >= 0 && t2 >= 0 ? Math.Min(t1, t2) : t1 >= 0 ? t1 : t2;
            if (time < 0 || !double.IsFinite(time)) return null;
        }
        return new(new(target.X + velocity.X * time, target.Y + velocity.Y * time), time, speed * time <= range);
    }
}
