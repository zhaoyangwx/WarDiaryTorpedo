using System.ComponentModel;
namespace Torpedo.Core;

// Explicit PC custom-mission extension; original reinforcement rules remain
// unchanged when this configuration is absent.
public sealed class FleetWaveSettings
{
    [DisplayName("启用航母编队刷新")]
    public bool Enabled { get; set; } = true;
    [DisplayName("刷新间隔（秒）")]
    public double Interval { get; set; } = 45;
    [DisplayName("距下次刷新（秒）")]
    public double Remaining { get; set; } = 45;
    [DisplayName("敌舰存活数量上限")]
    public int MaxActiveShips { get; set; } = 112;
    [DisplayName("每支编队航母数")]
    public int Carriers { get; set; } = 2;
    [DisplayName("每支编队巡洋舰数")]
    public int Cruisers { get; set; } = 2;
    [DisplayName("每支编队驱逐舰数")]
    public int Destroyers { get; set; } = 3;
    [DisplayName("巡逻航线来源")]
    public int RouteSource { get; set; }
    [DisplayName("轮换使用的航线编号")]
    public int[] Routes { get; set; } = [0];
    [DisplayName("下次航线轮换位置"), ReadOnly(true)]
    public int NextRoute { get; set; }
    [DisplayName("累计出场编队数"), ReadOnly(true)]
    public int SpawnedGroups { get; set; }
}

public sealed partial class Simulation
{
    public void ValidateFleetWaveSettings(GameState state)
    {
        if (state.CustomFleetWaves is not FleetWaveSettings w) return;
        long count = (long)w.Carriers + w.Cruisers + w.Destroyers;
        if (string.IsNullOrEmpty(state.CustomMissionName) || state.CustomRoutes == null ||
            !double.IsFinite(w.Interval) || w.Interval < 3 || !double.IsFinite(w.Remaining) || w.Remaining < 0 ||
            w.Carriers < 1 || w.Cruisers < 0 || w.Destroyers < 0 || count > 24 ||
            w.MaxActiveShips < count || w.MaxActiveShips > 512 || w.RouteSource < 0 || w.RouteSource >= Content.Missions.Count ||
            w.Routes == null || w.Routes.Length is < 1 or > 100 || w.NextRoute < 0 || w.NextRoute >= w.Routes.Length || w.SpawnedGroups < 0)
            throw new InvalidDataException("航母刷新：间隔至少 3 秒，每组 1–24 艘（至少 1 航母），存活上限不超过 512 且不小于单组数量；航线轮换配置必须有效。");
        var routes = state.CustomRoutes.TryGetValue(w.RouteSource, out var custom) ? custom : Content.Missions[w.RouteSource].Routes;
        if (routes == null || w.Routes.Any(id => id < 0 || id >= routes.Length || routes[id] == null || routes[id].Length == 0))
            throw new InvalidDataException("航母刷新引用了不存在或空的巡逻航线。");
    }
    private void UpdateCustomFleetWaves(double dt)
    {
        var waves = State.CustomFleetWaves!;
        waves.Remaining = Math.Max(0, waves.Remaining - dt);
        if (waves.Remaining > 0) return;
        int count = waves.Carriers + waves.Cruisers + waves.Destroyers;
        int active = State.Vessels.Count(v => v.Id != 0 && !v.Friendly && v.Active && v.Health > 0);
        if (active + count > waves.MaxActiveShips) return;
        var routes = State.CustomRoutes.TryGetValue(waves.RouteSource, out var custom) ? custom : Content.Missions[waves.RouteSource].Routes;
        for (int attempt = 0; attempt < waves.Routes.Length; attempt++)
        {
            int routeId = waves.Routes[waves.NextRoute++ % waves.Routes.Length];
            waves.NextRoute %= waves.Routes.Length;
            var route = routes[routeId]; var center = route[0];
            double heading = route.Length > 1 ? Bearing(center, route[1]) : 90;
            var positions = new WorldPoint[count];
            for (int i = 0; i < count; i++)
            {
                int rank = i == 0 ? 0 : (i + 1) / 2;
                var behind = Direction(heading + 180);
                var side = Direction(heading + 180 + (i % 2 == 1 ? -45 : 45));
                positions[i] = i == 0 ? center : new(center.X + behind.X * rank * 35 + side.X * 35,
                    center.Y + behind.Y * rank * 35 + side.Y * 35);
            }
            if (positions.Any(p => p.X < 36 || p.Y < 36 || p.X >= Map.Width - 36 || p.Y >= Map.Height - 36 ||
                Map.HasLandSamples((int)p.X / 24, (int)p.Y / 24, 1) ||
                State.Vessels.Any(v => v.Active && v.Health > 0 && v.Position.Distance(p) < 32))) continue;
            // Do not recycle IDs that a surviving unit still references.
            var referenced = new HashSet<int>();
            foreach (var alive in State.Vessels.Where(v => v.Active && v.Health > 0)) { referenced.Add(alive.EscortLeaderId); referenced.Add(alive.TargetId); }
            foreach (var shell in State.Shells) { referenced.Add(shell.TargetId); referenced.Add(shell.ShooterId); }
            foreach (var bomb in State.Bombs) referenced.Add(bomb.TargetId);
            var reusable = State.Vessels.Where(v => v.Dynamic && !v.RadioGenerated && v.EventId == -1 && v.Health <= 0 && v.SinkingRemaining <= 0 &&
                !referenced.Contains(v.Id)).Take(count).ToArray();
            if (State.Vessels.Count - reusable.Length + count > 4096) return;
            int fresh = State.Vessels.Max(v => v.Id) + 1, leader = -1;
            for (int i = 0; i < count; i++)
            {
                int id = i < reusable.Length ? reusable[i].Id : fresh++;
                if (i < reusable.Length) State.Vessels.Remove(reusable[i]);
                int type = i < waves.Carriers ? 5 : i < waves.Carriers + waves.Cruisers ? 4 : 3;
                if (i == 0) leader = id;
                State.Vessels.Add(new Vessel { Id = id, Type = type, Position = positions[i], Heading = heading,
                    Health = OriginalTables.Health[OriginalTables.TypeMap[type]], Dynamic = true, CustomFleetMember = true,
                    RouteSource = waves.RouteSource, Route = i == 0 ? routeId : -1, Waypoint = route.Length > 1 ? 1 : 0,
                    RouteFlags = 1, Behavior = i == 0 ? 2 : 4, Formation = i == 0 ? 1 : ((i + 1) / 2 << 2) | (i % 2 == 1 ? 2 : 3),
                    FormationCruiseSpeed = 12, EscortLeaderId = i == 0 ? -1 : leader });
            }
            waves.SpawnedGroups++; waves.Remaining = waves.Interval;
            Tell($"航母编队增援：第 {waves.SpawnedGroups} 支，{count} 艘。"); return;
        }
        // All entry points are occupied; retry later, never overlap ships.
        waves.Remaining = Math.Min(3, waves.Interval);
    }
}
