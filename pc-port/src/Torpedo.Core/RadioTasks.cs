namespace Torpedo.Core;

public sealed class RadioTask
{
    public int Kind { get; set; }
    public WorldPoint Position { get; set; }
    public int ShipId { get; set; } = -1;
    public int Sprite { get; set; }
    public double Remaining { get; set; } = 120;
    public int CompletionText { get; set; }
    public List<int> MineIds { get; set; } = [];
    public bool SurfaceReminderShown { get; set; }
}

public sealed partial class Simulation
{
    private int offshoreHeading;
    private WorldPoint? OffshorePoint(double extra = 0)
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int angle = RandomPositive() % 360; var direction = Direction(angle);
            double range = 208 + RandomPositive() % 208 + extra;
            var p = new WorldPoint((int)Player.Position.X + (int)(direction.X * range), (int)Player.Position.Y + (int)(direction.Y * range));
            if (p.X > 200 && p.Y > 200 && p.X < Map.Width - 200 && p.Y < Map.Height - 200 && !Map.HasLandSamples((int)p.X / 24, (int)p.Y / 24, 1))
            { offshoreHeading = angle; return p; }
        }
        return null;
    }
    private void UpdateDynamicEncounters(double dt, double realDt)
    {
        if (State.CustomMissionName.Length > 0 && State.CustomFleetWaves is { Enabled: true })
            UpdateCustomFleetWaves(realDt);
        if (Map.IsCustom && State.RegionalHunt == null) return;
        if (State.MissionIndex is 1 or 2) return;
        if (State.RadioTask is RadioTask task)
        {
            var ship = State.Vessels.FirstOrDefault(v => v.Id == task.ShipId);
            if (ship != null) task.Position = ship.Position;
            bool nearby = task.MineIds.Count > 0
                ? State.Events.Any(e => task.MineIds.Contains(e.Id) && e.Exists && e.Enabled && InOriginalSceneRange(e.Definition.Position))
                : InOriginalSceneRange(task.Position);
            if (!nearby) task.Remaining -= realDt;
            bool minesDone = task.MineIds.Count > 0 && task.MineIds.All(id => State.Events.All(e => e.Id != id || !e.Exists));
            bool killDone = (task.Kind == 14 || task.Kind >= 18) && ship is { Friendly: false, Health: <= 0 };
            // Identification can still be completed at a friendly target's
            // sinking position. Its death is not an immediate identification,
            // and repair tasks must continue to require a living vessel.
            bool identifyFriendlyWreck = task.Kind >= 18 && ship is { Friendly: true, Health: <= 0 };
            bool recovery = task.ShipId < 0 && task.MineIds.Count == 0;
            double radius = recovery ? 10 : task.Kind >= 18 ? 88 : 30;
            bool reached = task.MineIds.Count == 0 && task.Kind != 14 && Map.Distance(task.Position, Player.Position) < radius &&
                (task.ShipId < 0 || ship is { Active: true, Health: > 0 } || identifyFriendlyWreck);
            // a.A(): only physical recovery has a state-5 (surfaced) gate.
            // Repair (kinds 11..13) is a radius-30 ship interaction without it.
            if (reached && recovery && State.Depth != Depth.Surface && !State.GodMode)
            {
                if (!task.SurfaceReminderShown) { task.SurfaceReminderShown = true; PresentNotice(Content.Chinese[156]); }
            }
            else if (minesDone || killDone || reached)
            {
                if (reached) { State.Throttle = 0; Player.Speed = 0; CancelNavigation(); }
                if (ship != null && ship.Friendly && task.Kind is >= 11 and < 14)
                {
                    ship.Health = OriginalTables.Health[OriginalTables.TypeMap[ship.Type]];
                    SetVesselBehavior(ship, 0);
                    OrderVesselMove(ship, NativeHarbour(ship));
                }
                State.BonusPercent += 10; PresentNotice(Content.Chinese[task.CompletionText]); EndRadioTask();
            }
            else if (task.Remaining <= 0) { EndRadioTask(); Tell("无线电任务已过期。"); }
        }
        else if (!State.Vessels.Skip(1).Any(InOriginalEncounterRange))
        {
            State.RadioTaskClock -= dt;
            if (State.RadioTaskClock <= 0)
            {
                State.RadioTaskClock = 15;
                if (RandomPositive() % 100 < 50 && OffshorePoint() is WorldPoint point) GenerateRadioTask(point);
            }
        }
        var formation = State.Vessels.Where(v => v.Dynamic && !v.CustomFleetMember && !v.RadioGenerated && !v.WaveReleased && v.Active && v.Health > 0 && v.Formation != 0).ToArray();
        // a.C(): recycle a generated formation once its nearest surviving
        // member is farther than 624 and none remains in the reference view.
        // Scripted mission fleets are protected by the native briefing list.
        if (formation.Length > 0 && formation.All(v => v.Dynamic && !InOriginalSceneRange(v.Position) && Map.Distance(v.Position, Player.Position) > 624))
        {
            foreach (var member in formation) member.WaveReleased = true;
            State.ReinforcementClock = State.MissionIndex == 0 ? 5 : 10;
        }
        if (State.ReinforcementEnabled && State.ReinforcementClock > 0 && formation.Length == 0)
        {
            State.ReinforcementClock = Math.Max(0, State.ReinforcementClock - realDt);
            if (State.ReinforcementClock == 0)
            {
                State.ReinforcementClock = State.ReinforcementInterval;
                if (RandomPositive() % 100 < State.ReinforcementChance) SpawnNativeReinforcements();
            }
        }
    }
    private void EndRadioTask()
    {
        State.RadioTask = null; State.RadioTaskClock = 15;
        State.Events.RemoveAll(e => e.RadioGenerated);
        foreach (var ship in State.Vessels.Where(v => v.RadioGenerated))
        {
            if (ship.Friendly)
            {
                if (InOriginalSceneRange(ship.Position)) ship.RetireWhenOffscreen = true;
                else ship.Active = false;
            }
            else ship.RetireWhenOffscreen = false;
        }
    }
    private void SpawnNativeReinforcements()
    {
        // a.D(): the surface search group and the harbour-bound convoy are
        // separate branches, including their original behavior stacks.
        bool searching = RandomPositive() % 100 < 50;
        if (searching && State.Depth != Depth.Surface) return;
        int count = searching ? State.Realistic ? 2 + RandomPositive() % 2 : 4 : State.Realistic ? 1 + RandomPositive() % 5 : 6;
        int harbour = searching ? -1 : RandomPositive() % 4;
        var destination = searching ? Player.Position : NativeHarbour(harbour);
        if (OffshorePoint(count * 35) is not WorldPoint point) return;
        List<WorldPoint> course = [];
        if (harbour is 0 or 3 && State.RegionalHunt is RegionalHuntSettings hunt)
        {
            var extension = State.CustomRoutes[0][harbour == 0 ? hunt.NorthwestRoute : hunt.SoutheastRoute];
            var approach = PlanSurfaceCourse(point, extension[0]);
            if (approach == null) return;
            course = [.. approach, .. extension.Skip(1)];
            destination = course[0];
        }
        double heading = Bearing(point, searching ? Player.Position : destination);
        var forward = Direction(heading); var left = Direction(heading - 45); var right = Direction(heading + 45);
        int leaderId = -1;
        for (int i = 0; i < count; i++)
        {
            // Hidden mission vessels already own their slots. Only retired
            // dynamic vessels may be replaced by a random reinforcement.
            int slot = Enumerable.Range(29, 12).FirstOrDefault(id => State.Vessels.All(v =>
                v.Id != id || v.Dynamic && (v.Health <= 0 || !v.Active)));
            if (slot == 0) slot = State.Vessels.Max(v => v.Id) + 1;
            if (State.Vessels.Count >= 4096) break;
            int formation = 1, type; WorldPoint position = point;
            int Warship() => new[] { 3, 3, 3, 4, 4 }[RandomPositive() % 5];
            if (i == 0) type = Warship();
            else if (searching)
            {
                type = Warship();
                if ((count is 2 or 4) && i == 1) { formation = 5; position = new(point.X - forward.X * 70, point.Y - forward.Y * 70); }
                else
                {
                    bool port = count == 3 ? i == 1 : i == 2;
                    var offset = port ? left : right; formation = port ? 2 : 3;
                    position = new(point.X - offset.X * 35, point.Y - offset.Y * 35);
                }
            }
            else
            {
                int member = i - 1;
                type = new[] { 6, 6, 7, 7, 8, 3 }[RandomPositive() % 6];
                bool escort = type == 3; if (escort) type = Warship();
                int lane = escort ? member % 2 == 0 ? 2 : 3 : 1; formation = (i << 2) | lane;
                var side = lane == 2 ? left : right;
                position = new(point.X - forward.X * i * 70 - (escort ? side.X * 35 : 0), point.Y - forward.Y * i * 70 - (escort ? side.Y * 35 : 0));
            }
            if (Map.HasLandSamples((int)position.X / 24, (int)position.Y / 24, 1)) continue;
            State.Vessels.RemoveAll(v => v.Id == slot);
            var ship = new Vessel { Id = slot, Type = type, Position = position, Heading = heading,
                Health = OriginalTables.Health[OriginalTables.TypeMap[type]], Formation = formation, FormationCruiseSpeed = searching ? 18 : 9, Dynamic = true,
                Behavior = i == 0 ? 10 : 4, BehaviorStack = i == 0 ? searching ? [13, 3] : [13] : [13],
                MoveTarget = destination, RegionalCourse = i == 0 ? course : [], EscortLeaderId = i == 0 ? -1 : leaderId };
            if (i == 0) leaderId = slot;
            State.Vessels.Add(ship);
        }
        if (leaderId >= 0) Tell("新的敌舰编队进入海域。");
    }
    private void GenerateRadioTask(WorldPoint point)
    {
        State.Events.RemoveAll(e => e.RadioGenerated);
        State.Vessels.RemoveAll(v => v.RadioGenerated && (!v.Active || v.Health <= 0 && v.SinkingRemaining <= 0));
        int kind = RandomPositive() % 21;
        var task = new RadioTask { Kind = kind, Position = point, Sprite = kind is >= 4 and < 8 ? 2 : 0, CompletionText = kind is >= 4 and < 8 ? 96 : 98 };
        int identification = kind >= 19 ? RandomPositive() % 100 : -1;
        int briefing;
        if (kind < 11) briefing = kind < 4 ? 94 : kind < 8 ? 95 : 97;
        else if (kind >= 19 && identification >= 70)
        { briefing = 106; task.Sprite = 2; task.CompletionText = 96; }
        else if (kind < 15 || kind >= 18)
        {
            int type = kind < 14 ? 12 : kind == 14 ? 7 : kind >= 19 && identification < 30 ? 12 : 3;
            int slot = Enumerable.Range(27, 2).FirstOrDefault(id => State.Vessels.All(v => v.Id != id));
            if (slot == 0) slot = State.Vessels.Max(v => v.Id) + 1;
            if (State.Vessels.Count >= 4096) return;
            task.ShipId = slot; task.CompletionText = kind < 14 ? 100 : 108;
            var vessel = new Vessel { Id = slot, Type = type, Position = point,
                Health = kind < 14 ? 1 : OriginalTables.Health[OriginalTables.TypeMap[type]],
                EventId = kind < 14 ? 1 : kind is 14 or 18 ? 0 : -1,
                Dynamic = true, RadioGenerated = true, Behavior = kind >= 18 ? 0 : 1, Heading = (offshoreHeading + 180) % 360 };
            State.Vessels.Add(vessel);
            if (kind >= 18) OrderVesselMove(vessel, NativeHarbour(vessel));
            briefing = kind < 14 ? 99 : kind == 14 ? 101 : kind == 18 ? 107 : 106;
        }
        else
        {
            briefing = 104; task.CompletionText = 105;
            int count = 3 + RandomPositive() % 3;
            for (int i = 0; i < count; i++)
            {
                int id = Enumerable.Range(42, 9).FirstOrDefault(slot => State.Events.All(e => e.Id != slot || !e.Exists));
                if (id == 0) break;
                State.Events.RemoveAll(e => e.Id == id);
                var p = new WorldPoint(point.X + RandomRaw() % 38, point.Y + RandomRaw() % 38);
                State.Events.Add(new RuntimeEvent { Id = id, Enabled = true, RadioGenerated = true, Definition = new(p, true, 33, 11, 0, 5, 5, [[], [], []], []) });
                task.MineIds.Add(id);
            }
        }
        State.RadioTask = task;
        int directionIndex = (offshoreHeading + 22) % 360 / 45;
        int[] directionText = [113, 117, 114, 118, 115, 119, 112, 116];
        PresentNotice(Content.Chinese[briefing].Replace("1%", Content.Chinese[directionText[directionIndex]]).Replace("%1", Content.Chinese[directionText[directionIndex]]));
    }
}

