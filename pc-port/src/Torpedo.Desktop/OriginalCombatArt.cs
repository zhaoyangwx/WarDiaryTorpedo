using System.Drawing.Drawing2D;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class OriginalArt
{
    public void DrawButton(Graphics g, Rectangle bounds, int scale)
    {
        var sprite = content.Sprites[832]; var image = images[sprite.File];
        int edge = Math.Min(4 * scale, Math.Min(bounds.Width, bounds.Height) / 2);
        int[] xs = [bounds.Left, bounds.Left + edge, bounds.Right - edge, bounds.Right];
        int[] ys = [bounds.Top, bounds.Top + edge, bounds.Bottom - edge, bounds.Bottom];
        int[] sx = [sprite.X, sprite.X + 4, sprite.X + sprite.Width - 4, sprite.X + sprite.Width];
        int[] sy = [sprite.Y, sprite.Y + 4, sprite.Y + sprite.Height - 4, sprite.Y + sprite.Height];
        for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++)
            if (xs[x+1] > xs[x] && ys[y+1] > ys[y])
                g.DrawImage(image, Rectangle.FromLTRB(xs[x], ys[y], xs[x+1], ys[y+1]), sx[x], sy[y], sx[x+1]-sx[x], sy[y+1]-sy[y], GraphicsUnit.Pixel);
    }
    public void DrawAnimation(Graphics g, Effect animation, WorldPoint point, double scale, Rectangle? viewport = null)
    {
        int[] frames = content.Animations[animation.Animation];
        int frame = Math.Clamp((int)(animation.Age * frames.Length / animation.Duration), 0, frames.Length - 1);
        if (viewport is Rectangle visible && !PartBounds(frames[frame], point.X, point.Y, scale).IntersectsWith(visible)) return;
        Draw(g, frames[frame], point.X, point.Y, scale);
    }
    public Bitmap Cockpit(Simulation game)
    {
        var bitmap = new Bitmap(176, 52, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bitmap);
        PaintCockpit(g, game);
        return bitmap;
    }

    public void PaintCockpit(Graphics g, Simulation game)
    {
        Configure(g);
        var state = game.State;
        // a.n()/a.j(): original 41px instrument + 94px observation slit + compass.
        // a.n(): 261 is the persistent instrument backing. The surfaced
        // frame 297 has transparent pixels and must be drawn over it.
        Draw(g, 239, 0, 0, 1); Draw(g, 261, 0, 0, 1); Draw(g, 232, 176, 0, 1);
        // m.var_short_arr_k: five native engine-order/radar faces.
        Draw(g, 233 + Math.Clamp(state.Throttle, 0, 4), 176, 0, 1);
        g.SetClip(new Rectangle(41, 0, 94, 52));
        if (state.Depth == Depth.Deep)
        {
            using var deep = new SolidBrush(Color.FromArgb(17, 34, 119)); g.FillRectangle(deep, 41, 0, 94, 52);
            foreach (var particle in state.Bubbles)
                Draw(g, 214, (particle.X >> 14) + 94 * Simulation.SignedAngle(particle.Heading - game.Player.Heading) / 45, particle.Y >> 14, 1);
        }
        else
        {
            double attackHeading = game.AttackHeading;
            DrawScopeWater(g, state.Depth);
            DrawHorizon(g, game, attackHeading);
            // Filter the observation slit before selecting its three nearest
            // contacts. PC world zoom must not expand the original scope.
            foreach (var vessel in state.Vessels.Skip(1)
                         .Where(v => v.Active && (v.Health > 0 || v.SinkingRemaining > 0) && game.InOriginalSceneRange(v.Position) &&
                             Math.Abs(Simulation.SignedAngle(Simulation.Bearing(game.Player.Position, v.Position) - attackHeading)) < 35 &&
                             v.Position.Distance(game.Player.Position) < ScopeMaximumRange)
                         .OrderBy(v => v.Position.Distance(game.Player.Position)).Take(3).Reverse())
                DrawScopeVessel(g, game, vessel, attackHeading);
            var waveClip = g.Save();
            g.SetClip(new Rectangle(41, ScopeBaseline(state.Depth), 94, Math.Max(1, 52 - ScopeBaseline(state.Depth))), CombineMode.Intersect);
            foreach (var wave in state.ScopeWaves) DrawAnimation(g, wave, wave.Position, 1);
            g.Restore(waveClip);
            // Original effect group 4 uses animations 10..13, on top of
            // waves and ships. Share the ship's angular projection rather
            // than the original effect's doubled horizontal displacement.
            var impactClip = g.Save();
            g.SetClip(new Rectangle(41, ScopeTop, 94, Math.Max(1, 52 - ScopeTop)), CombineMode.Intersect);
            foreach (var impact in state.ScopeImpacts)
            {
                double relative = Simulation.SignedAngle(impact.Bearing - attackHeading);
                if (Math.Abs(relative) > 40) continue;
                var position = new WorldPoint(88 + (int)(47 * relative / 35), ScopeBaseline(state.Depth));
                DrawAnimation(g, new(position, impact.Age, impact.Animation, 1), position, 1);
            }
            g.Restore(impactClip);
        }
        g.ResetClip();
        for (int x = 41; x < 135; x += Math.Max(1, content.Sprites[242].Width)) { Draw(g, 242, x, 0, 1); Draw(g, 243, x, 52, 1); }
        Draw(g, 245, 41, 0, 1); Draw(g, 244, 135, 0, 1);
        bool firing = state.FireAnimationSeconds > 0;
        // Cheat firing at deep depth borrows only the periscope firing
        // instrument artwork; world depth and observation remain deep.
        var firingDepth = firing && state.GodMode && state.Depth == Depth.Deep ? Depth.Periscope : state.Depth;
        if (state.Realistic && state.AttackMode || firing)
        {
            Draw(g, 240, 88, 0, 1);
            for (int x = 46; x < 133; x += Math.Max(1, content.Sprites[241].Width)) if (Math.Abs(x - 88) > 15) Draw(g, 241, x, 0, 1);
            if (state.DepthAnimationSeconds <= 0)
            {
                if (firingDepth != Depth.Deep)
                {
                    Draw(g, firingDepth == Depth.Surface ? 306 : 307, 0, 0, 1);
                    Draw(g, firingDepth == Depth.Surface ? 308 : 296, 0, 0, 1);
                    if (firingDepth == Depth.Surface) Draw(g, 305, 0, 0, 1);
                }
                else Draw(g, 256, 0, 0, 1);
            }
        }
        else if (state.DepthAnimationSeconds <= 0)
            Draw(g, state.Depth switch { Depth.Surface => 297, Depth.Periscope => 261, _ => 256 }, 0, 0, 1);
        if (!firing && (!state.AttackMode || state.Depth == Depth.Deep) && state.DepthAnimationSeconds <= 0 && state.Depth != Depth.Surface)
            Draw(g, state.Depth == Depth.Periscope ? 301 : 291, 0, 0, 1);
        if (state.DepthAnimationSeconds > 0)
        {
            int frame = Math.Clamp((int)((.75 - state.DepthAnimationSeconds) / .15), 0, 4);
            int[] frames = state.InstrumentDepthTo > state.InstrumentDepthFrom
                ? state.InstrumentDepthFrom == Depth.Surface ? [297, 298, 299, 300, 301] : [295, 294, 293, 292, 291]
                : state.InstrumentDepthTo == Depth.Surface ? [301, 300, 299, 298, 297] : [292, 293, 294, 295, 301];
            if (state.InstrumentDepthTo == Depth.Deep) Draw(g, 260 - frame, 0, 0, 1);
            else if (state.InstrumentDepthFrom == Depth.Deep) Draw(g, 257 + Math.Min(frame, 3), 0, 0, 1);
            Draw(g, frames[frame], 0, 0, 1);
        }
        if (state.FireAnimationSeconds > 0)
            Draw(g, 280 + Math.Clamp((int)((1.65 - state.FireAnimationSeconds) / .15), 0, 10), 0, 0, 1);
        var d = Simulation.Direction(game.Player.Heading);
        using var pen = new Pen(Color.Red);
        if (state.ForcedSurfaceFlashSeconds > 0 && (int)(state.ForcedSurfaceFlashSeconds * 1000) % 400 > 200) g.DrawRectangle(pen, 1, 1, 38, 49);
        g.DrawLine(pen, 156 + (float)d.X * 17, 26 + (float)d.Y * 17, 156 + (float)d.X * 21, 26 + (float)d.Y * 21);
        // a.d()/a.m(): native six-frame direction lights, on the radar rim.
        // The two targets use separate original colour/frame sequences.
        int phase = (int)(state.Seconds * 10) % 6;
        void TargetLight(WorldPoint point, bool radio)
        {
            double x = point.X - game.Player.Position.X, y = point.Y - game.Player.Position.Y;
            double distance = Math.Sqrt(x * x + y * y);
            if (distance <= 0) return;
            int[] frames = radio ? [238, 247, 248, 249, 249, 249] : [250, 251, 252, 253, 253, 253];
            Draw(g, frames[phase], 156 + x * 18 / distance, 26 + y * 18 / distance, 1);
        }
        if (game.PrimaryGoal is WorldPoint primary) TargetLight(primary, false);
        if (state.RadioTask is RadioTask radio)
        {
            var mine = state.Events.Where(e => e.RadioGenerated && e.Exists && e.Enabled && e.Definition.Type == 11)
                .OrderBy(e => e.Definition.Position.Distance(game.Player.Position)).FirstOrDefault();
            TargetLight(mine?.Definition.Position ?? radio.Position, true);
        }
    }
    private int ScopeRange(int threshold) => OriginalTables.SegmentCounts[5] * content.Sprites[4].Width * 94 / Math.Max(1, threshold * sine[35] / 360);
    private int ScopeMaximumRange => ScopeRange(52) + 50;
    private int ScopeHeight => content.Sprites[239].Height - content.Sprites[242].Height - content.Sprites[243].Height;
    private int ScopeTop => 52 - content.Sprites[243].Height - ScopeHeight;
    private int ScopeBaseline(Depth depth) => ScopeTop + (depth == Depth.Periscope ? content.Sprites[480].Width
        : content.Sprites[480].Width + ((ScopeHeight - content.Sprites[480].Width) >> 1));
    private void DrawScopeWater(Graphics g, Depth depth)
    {
        int horizon = ScopeBaseline(depth), skyHeight = horizon - ScopeTop, seaHeight = ScopeHeight - skyHeight;
        void Fill(int color, int y, int height)
        { using var brush = new SolidBrush(Color.FromArgb(255, Color.FromArgb(color))); g.FillRectangle(brush, 41, y, 94, Math.Max(0, height)); }
        Fill(9096439, ScopeTop, skyHeight + 1);
        int[] skyColors = [10539247, 12047592], skyBands = [50, 75];
        for (int i = 0; i < 2; i++) { int band = skyBands[i] * skyHeight >> 7; Fill(skyColors[i], ScopeTop + band, skyHeight - band); }
        Fill(2316230, horizon, seaHeight + 1);
        int[] seaColors = [5078749, 7513331], seaBands = [40, 20];
        for (int i = 0; i < 2; i++) Fill(seaColors[i], horizon, seaBands[i] * seaHeight >> 7);
    }
    private void DrawHorizon(Graphics g, Simulation game, double attackHeading)
    {
        // a.J/K/j(): five shoreline LOD triplets, including each coast's
        // leading/trailing cap and variable native sprite width.
        int[] frames = [481, 480, 482, 484, 483, 485, 487, 486, 488, 490, 489, 491, 493, 492, 494];
        int minimum = content.Sprites[492].Width, columns = Math.Min(15, (94 + 94 % (minimum * 2)) / (minimum * 2));
        columns = Math.Max(1, columns);
        int x = 41 - minimum, skip = 0, priorLod = -1;
        double angle = attackHeading - 35;
        for (int column = 0; column < columns; column++, angle += 70 / columns)
        {
            if (skip > 0) { skip--; continue; }
            int step = game.TerrainRaySteps(game.Player.Position, angle, 104, -1);
            if (step >= 0)
            {
                int lod = Math.Clamp(step * 4 / (104 / 24), 0, 4), width = content.Sprites[frames[lod * 3]].Width;
                Draw(g, frames[lod * 3 + (priorLod >= 0 ? 1 : 0)], x, ScopeBaseline(game.State.Depth), 1); x += width;
                Draw(g, frames[lod * 3 + 1], x, ScopeBaseline(game.State.Depth), 1); x += width;
                skip = Math.Max(0, width / minimum - 1); priorLod = lod;
            }
            else { if (priorLod >= 0) Draw(g, frames[priorLod * 3 + 2], x, ScopeBaseline(game.State.Depth), 1);
                x += priorLod >= 0 ? content.Sprites[frames[priorLod * 3]].Width : minimum; x += minimum; priorLod = -1; }
        }
    }
    private void DrawScopeVessel(Graphics g, Simulation game, Vessel vessel, double attackHeading)
    {
        int type = OriginalTables.TypeMap[vessel.Type] - 3;
        if (type < 0 || type >= OriginalTables.ScopePartKinds.Length) return;
        double bearing = Simulation.Bearing(game.Player.Position, vessel.Position);
        double relative = Simulation.SignedAngle(bearing - attackHeading);
        if (Math.Abs(relative) >= 35) return;
        double distance = Math.Max(1, vessel.Position.Distance(game.Player.Position));
        int orientation = (int)Simulation.Normalize(attackHeading - vessel.Heading);
        int count = OriginalTables.SegmentCounts[OriginalTables.TypeMap[vessel.Type]];
        var direction = Simulation.Direction(vessel.Heading);
        int length = count * content.Sprites[4].Width;
        double front = Simulation.Bearing(game.Player.Position, new(vessel.Position.X + direction.X * length / 2, vessel.Position.Y + direction.Y * length / 2));
        double rear = Simulation.Bearing(game.Player.Position, new(vessel.Position.X - direction.X * length / 2, vessel.Position.Y - direction.Y * length / 2));
        if (game.TerrainRaySteps(game.Player.Position, front, (int)distance, 1) >= 0 || game.TerrainRaySteps(game.Player.Position, rear, (int)distance, 1) >= 0) return;
        int full = (int)(length * 94 / Math.Max(1, distance * sine[35] / 360));
        int span = Math.Min(full, (int)(Math.Abs(Simulation.SignedAngle(front - rear)) * full / 70));
        int center = 88 + (int)(47 * relative / 35);
        int lod = 4;
        int[] thresholds = [231, 141, 86, 52];
        for (int i = 0; i < 4; i++) if (distance < ScopeRange(thresholds[i])) { lod = i; break; }
        var hull = content.Sprites[OriginalTables.ScopeHulls[lod]];
        int minimumSpan = content.Sprites[OriginalTables.ScopeFourWay[lod * 7][0]].Width * OriginalTables.ScopeCoverage[type][1] / 100;
        int bodySpan = Math.Max(span, minimumSpan);
        int descent = vessel.Health <= 0 ? (int)(hull.Height * 8 * (5 - vessel.SinkingRemaining) / 5) : 0;
        int seaLine = ScopeBaseline(game.State.Depth), baseline = seaLine + descent;
        var saved = g.Save();
        // The original sinking path alters clip coordinates with the moving
        // hull. Keep the sea line fixed instead: the ship passes beneath it,
        // and its clip never becomes negative or spills over the cockpit.
        g.SetClip(new Rectangle(41, ScopeTop, 94, Math.Max(1, seaLine - ScopeTop + 1)), CombineMode.Intersect);
        var bodyState = g.Save();
        g.SetClip(new Rectangle(center - bodySpan / 2, ScopeTop, Math.Max(1, bodySpan), Math.Max(1, seaLine - ScopeTop + 1)), CombineMode.Intersect);
        int tileWidth = Math.Max(1, hull.Width);
        for (int tile = (int)Math.Floor((41d - center) / tileWidth) - 1; tile <= (int)Math.Ceiling((135d - center) / tileWidth) + 1; tile++)
            if (Math.Abs(tile * tileWidth) < Math.Max(1, bodySpan)) Draw(g, hull.Id, center + tile * tileWidth, baseline, 1);
        g.Restore(bodyState);
        int[] indices = OriginalTables.ScopePartIndices[type];
        int start = orientation < 90 || orientation >= 270 ? indices.Length - 2 : 0;
        int end = orientation < 90 || orientation >= 270 ? -1 : indices.Length;
        int step = start == 0 ? 1 : -1;
        int sign = orientation < 180 ? -1 : 1;
        int origin = center - sign * span / 2;
        for (int i = start; i != end; i += step)
        {
            int part = indices[i];
            int sprite = OriginalTables.ScopePartKinds[type][i] switch
            {
                0 => OriginalTables.ScopeParts[part + lod * 15],
                1 => OriginalTables.ScopeFourWay[part + lod * 7][(orientation + 45) / 90 % 4],
                _ => OriginalTables.ScopeTwelveWay[part + lod * 8][(orientation + 15) / 30 % 12]
            };
            int x = origin + sign * span * OriginalTables.ScopePartPositions[type][i] / 100;
            Draw(g, sprite, x, baseline, 1);
        }
        if (type == 2)
        {
            if (orientation > 155 && orientation < 205) Draw(g, 397, origin + sign * span, baseline, 1);
            else if (orientation > 25 && orientation < 155 || orientation < 335)
            {
                int[] decks = [403, 503, 583, 663, 743, 404, 504, 584, 664, 744];
                int deck = decks[(orientation > 25 && orientation < 155 ? 5 : 0) + lod];
                for (int offset = 0; offset < span; offset += content.Sprites[deck].Width) Draw(g, deck, origin + sign * offset, baseline, 1);
            }
        }
        g.Restore(saved);
    }
    private Bitmap? strategicBackdrop;
    private LegacyMap? strategicTerrain;
    private RegionalPlace[]? strategicPlaces;
    private int strategicRevision;
    private bool strategicFrame;

    internal static (Size Size, Rectangle Chart) StrategicLayout(LegacyMap map, bool frame)
    {
        if (!map.IsCustom)
            return frame ? (new Size(176, 208), new Rectangle(21, 4, 133, 200)) :
                (new Size(133, 200), new Rectangle(0, 0, 133, 200));
        // World Y is projected at 3/4 scale on both the battle map and the
        // original paper chart. Fit the chart in these native-pixel limits.
        double factor = Math.Min(320d / map.Width, 200d / (map.Height * .75));
        int width = Math.Max(1, (int)Math.Round(map.Width * factor));
        int height = Math.Max(1, (int)Math.Round(map.Height * .75 * factor));
        if (!frame) return (new Size(width, height), new Rectangle(0, 0, width, height));
        int outside = Math.Max(110, width + 17);
        return (new Size(outside, height + 28), new Rectangle((outside - width + 3) / 2, 16, width, height));
    }

    public Bitmap StrategicMap(Simulation game, bool frame)
    {
        var layout = StrategicLayout(game.Map, frame);
        var image = new Bitmap(layout.Size.Width, layout.Size.Height);
        using var g = Graphics.FromImage(image);
        PaintStrategicMap(g, game, frame);
        return image;
    }

    internal void PaintStrategicMap(Graphics g, Simulation game, bool frame)
    {
        var (size, chart) = StrategicLayout(game.Map, frame);
        if (strategicBackdrop == null || strategicTerrain != game.Map || strategicRevision != game.Map.Revision ||
            strategicFrame != frame || !ReferenceEquals(strategicPlaces, game.State.RegionalPlaces))
        {
            strategicBackdrop?.Dispose();
            strategicBackdrop = new Bitmap(size.Width, size.Height);
            strategicTerrain = game.Map;
            strategicPlaces = game.State.RegionalPlaces;
            strategicRevision = game.Map.Revision;
            strategicFrame = frame;
            using var background = Graphics.FromImage(strategicBackdrop);
            Configure(background);
            background.Clear(game.Map.IsCustom ? Color.FromArgb(0, 28, 29) : Color.FromArgb(0, 40, 40));
            if (game.Map.IsCustom)
            {
                // The four opaque colours sampled from the original chart, sprite 829.
                Color[] palette = [Color.FromArgb(0, 28, 29), Color.FromArgb(0, 40, 43),
                    Color.FromArgb(30, 70, 73), Color.FromArgb(120, 146, 148)];
                using var relief = new Bitmap(chart.Width, chart.Height);
                for (int y = 0; y < relief.Height; y++)
                    for (int x = 0; x < relief.Width; x++)
                        relief.SetPixel(x, y, palette[game.Map.DepthAt(
                            (x + .5) * game.Map.Width / relief.Width, (y + .5) * game.Map.Height / relief.Height)]);
                background.DrawImageUnscaled(relief, chart.Location);
            }
            else Draw(background, 829, chart.X + 66, chart.Y, 1);
            if (frame && game.Map.IsCustom) DrawStrategicFrame(background, size);
            if (game.Map.IsCustom)
            {
                background.SetClip(chart);
                foreach (var place in strategicPlaces)
                    if (place.Port && place.TileSprite == 0) Draw(background, 864,
                        chart.X + (int)(place.Position.X * chart.Width / game.Map.Width),
                        chart.Y + (int)(place.Position.Y * chart.Height / game.Map.Height), 1);
            }
        }
        Configure(g);
        g.DrawImageUnscaled(strategicBackdrop, 0, 0);
        void Marker(WorldPoint position, int sprite) => Draw(g, sprite,
            chart.X + (game.Map.IsCustom ? (int)(position.X * chart.Width / game.Map.Width) : (int)position.X * 133 / 100 / 12),
            chart.Y + (game.Map.IsCustom ? (int)(position.Y * chart.Height / game.Map.Height) : (int)position.Y / 12), 1);
        var saved = g.Save();
        if (game.Map.IsCustom) g.SetClip(chart);
        for (int i = 0; !game.Map.IsCustom && i < 3; i++)
            Marker(new((OriginalTables.HarbourX[new[] { 1, 4, 9 }[i]] - (i == 1 ? 2 : 0)) * 24,
                (OriginalTables.HarbourY[new[] { 1, 5, 9 }[i]] + new[] { 3, 1, -2 }[i]) * 24), 864);
        Marker(game.Player.Position, 865);
        if (game.PrimaryGoal is WorldPoint goal) Marker(goal, 866);
        if (game.State.RadioTask is RadioTask task) Marker(task.Position, 867);
        foreach (var supply in game.State.Events.Where(e => e.Exists && e.Enabled && e.Definition.Type == 1)) Marker(supply.Definition.Position, 868);
        g.Restore(saved);
        if (frame && !game.Map.IsCustom) DrawStrategicFrame(g, size);
    }

    private void DrawStrategicFrame(Graphics g, Size size)
    {
        // Art 830/831 tile horizontally every 14 pixels and 841/842
        // vertically every 20. Keep corner plates and buttons at native size.
        for (int x = 0; x < size.Width; x += content.Sprites[830].Width) Draw(g, 830, x, 0, 1);
        for (int x = 0; x < size.Width; x += content.Sprites[831].Width) Draw(g, 831, x, size.Height - content.Sprites[831].Height, 1);
        for (int y = 0; y < size.Height; y += content.Sprites[841].Height)
        {
            Draw(g, 841, 0, y, 1);
            Draw(g, 842, size.Width - content.Sprites[842].Width, y, 1);
        }
        Draw(g, 843, 0, 0, 1);
        Draw(g, 844, size.Width - content.Sprites[844].Width, 0, 1);
        Draw(g, 849, 0, size.Height - content.Sprites[849].Height, 1);
        Draw(g, 850, size.Width - content.Sprites[850].Width, size.Height - content.Sprites[850].Height, 1);
        int tabWidth = content.Sprites[832].Width, tabStart = size.Width / 2 - 2 * tabWidth;
        for (int i = 0; i < 4; i++)
        {
            Draw(g, 832, tabStart + i * tabWidth, 0, 1);
            Draw(g, i == 1 ? 834 : 837 + i, tabStart + i * tabWidth + 4, 2, 1);
        }
    }
}
