namespace Torpedo.Core;

public sealed record ScopeImpact(double Bearing, int Animation, double Age = 0);

public sealed class LegacyParticle
{
    public int Life { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Vx { get; set; }
    public int Vy { get; set; }
    public int Heading { get; set; }
}
public sealed partial class Simulation
{
    private ulong extraVisualSeed = 25214858656;
    private int ExtraVisualRandom()
    { extraVisualSeed = (extraVisualSeed * 25214903917UL + 11) & 0xFFFFFFFFFFFFUL; return unchecked((int)(extraVisualSeed >> 16)); }
    private bool NeedsVisualEffects(WorldPoint p) => InOriginalSceneRange(p) || VisualInterest?.Invoke(p) == true;
    private int RandomRaw()
    {
        State.RandomSeed = (State.RandomSeed * 25214903917UL + 11) & 0xFFFFFFFFFFFFUL;
        return unchecked((int)(State.RandomSeed >> 16));
    }
    private void EmitParticle(List<LegacyParticle> particles, int capacity, int x, int y, int speed, int spreadSpeed, int angle, int spreadAngle, int life, bool extraVisual = false)
    {
        if (particles.Count >= capacity) return;
        int heading = (int)Normalize(angle + (extraVisual ? ExtraVisualRandom() : RandomRaw()) % (spreadAngle / 2 + 1));
        int velocity = speed + (extraVisual ? ExtraVisualRandom() : RandomRaw()) % spreadSpeed;
        particles.Add(new() { X = x * 16384, Y = y * 16384, Life = life, Vx = velocity * LegacyMath.Sin(heading),
            Vy = velocity * LegacyMath.Sin(heading + 90), Heading = (int)Player.Heading });
    }
    private static void AdvanceParticles(List<LegacyParticle> particles, int dt, int drag, int accelerationY)
    {
        for (int i = 0; i < particles.Count; i++)
        {
            var p = particles[i]; p.Life -= dt;
            if (p.Life < 1) { particles[i] = particles[^1]; particles.RemoveAt(particles.Count - 1); i--; continue; }
            p.Vx -= p.Vx * drag * dt >> 14; p.Vy -= p.Vy * drag * dt >> 14;
            p.Vy += accelerationY * dt;
            p.X += p.Vx * dt >> 4; p.Y += p.Vy * dt >> 4;
        }
    }
    private void UpdateLegacyParticles(double dt)
    {
        State.ParticleRemainder += dt * 1000; int elapsed = (int)State.ParticleRemainder; State.ParticleRemainder -= elapsed;
        // Original group-3 fixed-point displacement: hull orientation and
        // actual forward motion both move the existing observation waves.
        int heading = (int)Player.Heading, length = Math.Max(1, (int)(HullHalfLength(Player) * 2));
        int bowX = LegacyMath.Sin(heading + 90) * (length / 2) / 360, bowY = LegacyMath.Sin(heading) * (length / 2) / 360;
        long drift = (long)elapsed * 3 << 9;
        long vx = (long)(Player.Speed * 256) * LegacyMath.Sin(heading + 90) / 360;
        long vy = (long)(Player.Speed * 256) * LegacyMath.Sin(heading) / 360;
        double waveX = ((bowX * -drift / length - ((elapsed * vx) >> 3)) >> 10) / 256d;
        double waveY = ((bowY * drift / length + ((elapsed * vy) >> 3)) >> 10) / 256d;
        for (int i = 0; i < State.ScopeWaves.Count; i++)
        {
            var wave = State.ScopeWaves[i];
            State.ScopeWaves[i] = wave with { Position = new(wave.Position.X + waveX, wave.Position.Y + waveY) };
        }
        for (int i = State.ScopeImpacts.Count - 1; i >= 0; i--)
        {
            var impact = State.ScopeImpacts[i] with { Age = State.ScopeImpacts[i].Age + dt };
            if (State.Depth == Depth.Deep || impact.Age >= 1 || Math.Abs(SignedAngle(impact.Bearing - AttackHeading)) > 40)
                State.ScopeImpacts.RemoveAt(i);
            else State.ScopeImpacts[i] = impact;
        }
        AdvanceEffects(State.ScopeWaves, dt, 100);
        State.ScopeWaveClock += dt;
        if (State.ScopeWaveClock > .7)
        {
            State.ScopeWaveClock = 0;
            int left = Content.Sprites[239].Width, width = 176 - left - Content.Sprites[232].Width;
            int height = Content.Sprites[239].Height - Content.Sprites[242].Height - Content.Sprites[243].Height;
            int coast = Content.Sprites[480].Width;
            int horizon = State.Depth == Depth.Deep ? 0 : State.Depth == Depth.Periscope ? coast : coast + ((height - coast) >> 1);
            int count = 3 + RandomPositive() % 3;
            for (int i = 0; i < count; i++)
            {
                int x = left + RandomPositive() % width, y = RandomPositive() % Math.Max(1, height - horizon);
                int kind = y * 2 / Math.Max(1, height - horizon);
                State.ScopeWaves.Add(new(new(x, 52 - Content.Sprites[243].Height - height + horizon + y + (40 * (height - horizon) >> 7)),
                    0, kind == 0 ? 7 : kind == 1 ? 8 : 9, ((kind < 2 ? 800 : 1000) + RandomPositive() % 250) / 1000d));
            }
        }
        AdvanceParticles(State.Smoke, elapsed, 4, 0);
        State.SmokeClock += elapsed;
        if (State.SmokeClock > 300)
        {
            State.SmokeClock -= 300;
            foreach (var ship in State.Vessels.Where(v => v.Active && v.Health > 0 && NeedsVisualEffects(v.Position) && (v.Id != 0 || State.Depth == Depth.Surface)))
            {
                double half = Math.Floor((ship.Id == 0 ? State.Submarine.MaximumHealth : OriginalTables.Health[OriginalTables.TypeMap[ship.Type]]) / 2);
                if (ship.Health > half || half <= 0) continue;
                int count = (int)(7 * (1 + half - ship.Health) / half);
                for (int i = 0; i < count; i++) EmitParticle(State.Smoke, VisualInterest == null ? 40 : 2048, (int)ship.Position.X, (int)ship.Position.Y, 6, 5, 225, 45, 3000, !InOriginalSceneRange(ship.Position));
            }
        }
        if (State.Depth == Depth.Deep)
        {
            AdvanceParticles(State.Bubbles, elapsed, 10, 0); State.BubbleClock += elapsed;
            if (State.BubbleClock > 500)
            {
                State.BubbleClock -= 500; int count = RandomPositive() % 3;
                for (int i = 0; i < count; i++) EmitParticle(State.Bubbles, 20, 88 - 132 + Math.Abs(RandomRaw() % 265), 52 + Math.Abs(RandomRaw() % 7), 41, 5, 185, 10, 5073);
            }
        }
        State.SurfaceWakeClock -= dt;
        if (State.SurfaceWakeClock < 0)
        {
            State.SurfaceWakeClock += .5;
            foreach (var ship in State.Vessels.Where(v => v.Active && v.Health > 0 && v.Speed > 0 && NeedsVisualEffects(v.Position)))
            {
                if (ship.Id == 0 && State.Depth == Depth.Deep) continue;
                var d = Direction(ship.Heading); var point = ship.Id == 0 ? new WorldPoint(ship.Position.X - d.X * HullHalfLength(ship), ship.Position.Y - d.Y * HullHalfLength(ship)) : ship.Position;
                State.Wakes.Add(new(point, 0, ship.Id == 0 && State.Depth == Depth.Periscope ? 6 : 5, ship.Id == 0 && State.Depth == Depth.Periscope ? 2 : 3));
            }
        }
    }

    private void EmitSinkingExplosions(Vessel vessel)
    {
        int segments = OriginalTables.SegmentCounts[OriginalTables.TypeMap[vessel.Type]];
        int heading = (int)vessel.Heading, length = (int)(HullHalfLength(vessel) * 2);
        int sx = LegacyMath.Sin(heading + 90), sy = LegacyMath.Sin(heading);
        int originX = (int)vessel.Position.X - (length / 2) * sx / 360;
        int originY = (int)vessel.Position.Y - (length / 2) * sy / 360;
        for (int segment = 0; segment < segments; segment += 3)
        {
            int distance = Math.Max(1, Math.Abs((segments >> 1) - segment));
            var position = new WorldPoint(originX + segment * (length * sx / segments) / 360,
                originY + segment * (length * sy / segments) / 360);
            State.Effects.Add(new(position, 0, 4, .75, 4 / distance));
        }
    }
    private void EmitScopeImpact(Vessel target)
    {
        if (State.Depth == Depth.Deep) return;
        // a.boolean_a(byte): four animation IDs selected by the target's
        // integer squared distance; a.M keeps two scope impacts, one second.
        long dx = (int)target.Position.X - (int)Player.Position.X, dy = (int)target.Position.Y - (int)Player.Position.Y;
        long distanceSquared = dx * dx + dy * dy;
        int lod = distanceSquared < 1000 ? 0 : distanceSquared < 2000 ? 1 : distanceSquared < 3000 ? 2 : 3;
        if (State.ScopeImpacts.Count >= 2) State.ScopeImpacts.RemoveAt(0);
        State.ScopeImpacts.Add(new(Bearing(Player.Position, target.Position), 10 + lod));
    }
}
