namespace Torpedo.Core;

public sealed class RuntimeEvent
{
    public int Id { get; set; }
    public LegacyEvent Definition { get; set; } = new(new(0, 0), false, 0, 0, 0, 0, 0, [[], [], []], []);
    public bool Exists { get; set; } = true;
    public bool Enabled { get; set; }
    public int[][] Links { get; set; } = [[], [], []];
    public int[] DeleteLinks { get; set; } = [];
    public int ShipOffset { get; set; }
    public int Counter { get; set; }
    public int TriggerCount { get; set; }
    public double Cooldown { get; set; }
    public bool Generated { get; set; }
    public bool RadioGenerated { get; set; }
    public int SourceMinefieldId { get; set; } = -1;
    public HashSet<int> DepartedActors { get; set; } = [];
    public string CustomText { get; set; } = "";
}
public sealed class CareerProgress
{
    public List<int> CompletedMissions { get; set; } = [];
    public int TotalShipsSunk { get; set; }
    public long TotalTonnage { get; set; }
    public int Rank { get; set; }
    public int UnlockedBoat { get; set; }
    public long TotalScore { get; set; }
    public int[] Medals { get; set; } = new int[4];
    public bool MedalLimitUnlocked { get; set; }
    public bool Finished { get; set; }
    public int Stage { get; set; }
    public List<int> News { get; set; } = [];
    // m.s and m.int_a select the most recent issue by completed campaign stage.
    private static readonly int[] NewsStages = [0, 1, 8, 13, 14];
    public int CurrentIssue() => Array.FindLastIndex(NewsStages, stage => stage <= (Finished ? 14 : Stage));
    public bool IsNewsStage() => Array.IndexOf(NewsStages, Stage) >= 0;
}
public sealed class AirRaid
{
    public WorldPoint Position { get; set; }
    public double Heading { get; set; }
    public double Remaining { get; set; }
    public WorldPoint? Velocity { get; set; }
}
public sealed record PendingBomb(WorldPoint Position, double Seconds, int TargetId = 0, bool Splashed = false);
public sealed record PendingShell(WorldPoint Position, double Seconds, int TargetId, int ShooterId);

public sealed partial class Simulation
{
    private int eventBudget;
    private readonly List<RuntimeEvent> eventScan = [];
    public WorldPoint? PrimaryGoal
    {
        get
        {
            if (State.ObjectiveComplete) return new WorldPoint(0, Player.Position.Y);
            // a.boolean_a(): event objectives take precedence over ship
            // objectives, even when a ship has a smaller priority number.
            var goals = new List<(int Priority, WorldPoint Position)>();
            foreach (var item in State.Events.Where(e => e.Id >= 2 && (e.Id < 42 || State.CustomMissionName.Length > 0 && !e.RadioGenerated) && e.Exists && e.Enabled).OrderBy(e => e.Id))
            {
                var e = item.Definition;
                int priority = e.Type switch
                {
                    9 => e.Parameters.FirstOrDefault(),
                    2 => e.Parameters.LastOrDefault(),
                    5 when e.Parameters.Length > 2 => e.Parameters[2],
                    _ => 0
                };
                if (priority is > 0 and < 100) goals.Add((priority, e.Position));
            }
            if (goals.Count == 0)
                foreach (var ship in State.Vessels.Where(v => v.Id > 0 && (v.Id < 41 || State.CustomMissionName.Length > 0 && !v.Dynamic) && v.Active && v.Health > 0 && v.Objective is > 0 and < 100).OrderBy(v => v.Id))
                    goals.Add((ship.Objective, ship.Position));
            return goals.Count == 0 ? null : goals.OrderBy(g => g.Priority).First().Position;
        }
    }
    public bool InOriginalEncounterRange(Vessel vessel)
        => vessel.Active && vessel.Health > 0 && InOriginalSceneRange(vessel.Position);
    public bool InOriginalSceneRange(WorldPoint position)
    {
        // Original 176x156 sea window + 15-unit margin. This reference window
        // is independent of the PC camera, zoom, client size and UI layout.
        var p = OriginalReferenceCenter;
        double cx = p.X, cy = p.Y;
        return Math.Abs(Map.DeltaX(position.X - cx)) <= 103 && Math.Abs(position.Y - cy) <= 119;
    }
    public bool Encounter => State.Vessels.Skip(1).Any(v => !v.Friendly && InOriginalEncounterRange(v));
    private const double FastForwardContactRadius = 176;
    public bool AutomaticFastForward
    {
        get
        {
            if (!State.AutoFastForward || State.MissionIndex is 1 or 2 || State.Throttle != 4 || State.Paused || NoticePaused || State.Completed || State.Failed ||
                State.Vessels.Skip(1).Any(v => v.Active && v.Health > 0 && (InOriginalEncounterRange(v) || Map.Distance(v.Position, Player.Position) < FastForwardContactRadius)) ||
                State.AirRaids.Count != 0 || State.Bombs.Count != 0) return false;
            var direction = Direction(AttackHeading);
            for (int i = 8; i <= 104; i += 8)
                if (Map.DepthAt(Player.Position.X + direction.X * i, Player.Position.Y + direction.Y * i) == 3) return false;
            return true;
        }
    }
    public double EffectiveTimeScale => State.TimeScale * (AutomaticFastForward ? 2 : 1);

    private void InitializeMissionObjects()
    {
        eventBudget = 256;
        State.Events.Clear(); State.Vessels.RemoveRange(1, State.Vessels.Count - 1);
        EnsureImplicitRadioEvents();
        int nextShip = 1, nextEvent = 2;
        int[] sources = State.MissionIndex >= 3 ? [0, State.MissionIndex] : [State.MissionIndex];
        foreach (int source in sources)
        {
            var mission = Content.Missions[source];
            int startShip = nextShip;
            if (source > 2 && OriginalTables.BriefingIds[source - 2] is 67 or 69 or 70 or 73 or 76 or 77 or 80) startShip = 29;
            int eventOffset = nextEvent;
            foreach (var item in mission.Ships)
            {
                State.Vessels.Add(new Vessel
                {
                    Id = startShip++, Type = item.Type, Position = item.Position, Heading = item.Heading, Active = item.Active,
                    Health = MissionShipHealth(item),
                    Route = item.Route, RouteSource = source, Waypoint = Math.Max(0, item.RouteStart), RouteSpeed = 2, RouteFlags = Math.Max(0, item.RouteFlags),
                    EventId = item.EventIndex < 0 ? -1 : item.EventIndex + eventOffset, Objective = item.Objective,
                    Behavior = item.Route >= 0 ? 2 : item.Formation != 0 ? 4 : 1, Formation = item.Formation < 3 ? item.Formation : item.Formation - 1,
                    Anchored = item.Route < 0 && item.Formation == 0
                });
            }
            foreach (var ship in State.Vessels.Where(v => v.Id > 0 && v.RouteSource == source && v.Formation != 0))
            {
                var leader = State.Vessels.FirstOrDefault(v => v.Id > 0 && v.RouteSource == source && v.Formation is 1 or 2);
                if (leader != null && ship.Id != leader.Id) ship.EscortLeaderId = leader.Id;
            }
            foreach (var item in mission.Events)
            {
                var runtime = new RuntimeEvent
                {
                    Id = nextEvent++, Definition = item, Enabled = item.Active,
                    ShipOffset = source > 2 && OriginalTables.BriefingIds[source - 2] is 67 or 69 or 70 or 73 or 76 or 77 or 80 ? 29 : nextShip,
                    Links = item.Links.Select(link => link.Select(id => id + eventOffset).ToArray()).ToArray(),
                    Counter = item.Type == 13 && item.Parameters.Length > 0 ? item.Parameters[0] : 0
                };
                State.Events.Add(runtime);
                if (source > 2 && OriginalTables.BriefingIds[source - 2] == 75 && item.Type == 5)
                {
                    var counter = State.Events.FirstOrDefault(e => e.Definition.Type == 13);
                    if (counter != null)
                    {
                        // a.java writes the third flattened link count at
                        // [2] and its target at [3]: invoke, not enable.
                        counter.Links[2] = [runtime.Id];
                        foreach (var ship in State.Vessels.Where(v => v.EventId == counter.Id)) ship.Objective = 1;
                    }
                }
            }
            nextShip = Math.Max(nextShip, startShip);
        }
        foreach (var supply in State.Events.Where(e => e.Definition.Type == 1))
        {
            int slot = Enumerable.Range(1, 28).FirstOrDefault(id => State.Vessels.All(v => v.Id != id));
            if (slot > 0) State.Vessels.Add(new Vessel { Id = slot, Type = 14, Position = supply.Definition.Position, Health = 6 });
        }
        if (State.MissionIndex is 1 or 2) State.Ammunition = State.RearAmmunition = 0;
        FixRexDepartureRegion();
    }

    private void FixRexDepartureRegion()
    {
        if (State.CustomMissionName.Length != 0 || Mission.File != "Mission 5") return;
        int departureId = 2 + Content.Missions[0].Events.Length + 10;
        var departure = State.Events.FirstOrDefault(e => e.Id == departureId);
        if (departure?.Definition is { Type: 14, Flags: 4, Shape: 1, Position: { X: 120, Y: 0 }, Width: 36, Height: 12 } definition)
        {
            // The PC arrival radius is 12, but the original edge rectangle
            // extends just 6 units into the map. Cover the full arrival area.
            departure.Definition = definition with { Height = 24 };
        }
    }

    private int MissionShipHealth(LegacyShip ship)
    {
        int health = OriginalTables.Health[OriginalTables.TypeMap[ship.Type]] * ship.HealthPercent / 100;
        return State.Realistic ? health : health * 133 / 100;
    }

    private void RestoreOverwrittenCarrier()
    {
        // Earlier reinforcement allocation could replace the hidden carrier
        // before its activation. Its death event proves whether it was sunk;
        // do not resurrect a legitimately completed objective.
        if (Mission.File != "Mission 7" || State.Completed || State.Failed) return;
        int index = Array.FindIndex(Mission.Ships, ship => ship.Type == 5);
        if (index < 0) return;
        var original = Mission.Ships[index];
        int eventOffset = 2 + Content.Missions[0].Events.Length;
        int deathEvent = eventOffset + original.EventIndex;
        var death = State.Events.FirstOrDefault(e => e.Id == deathEvent && e.Definition.Type == 5 && e.Definition.Parameters is [0, 164, _]);
        if (death == null || death.TriggerCount > 0) return;
        var carrier = State.Vessels.FirstOrDefault(v => v.Id == 29 + index);
        if (carrier is not { Dynamic: true }) return; // Require positive evidence of slot replacement.
        if (carrier != null && !carrier.Dynamic && carrier.RouteSource == State.MissionIndex && carrier.Type == original.Type) return;
        // Restore the overwritten formation together so the carrier retains
        // its original route leader instead of becoming a stationary ship.
        for (int shipIndex = 0; shipIndex < Mission.Ships.Length; shipIndex++)
        {
            original = Mission.Ships[shipIndex];
            int id = 29 + shipIndex;
            var occupant = State.Vessels.FirstOrDefault(v => v.Id == id);
            if (occupant != null && !occupant.Dynamic && occupant.RouteSource == State.MissionIndex) continue;
            bool activated = original.Active || State.Events.Any(e => e.ShipOffset == 29 && e.Definition.Type == 7 &&
                e.Definition.Parameters is [var target] && target == shipIndex && e.TriggerCount > 0);
            // Only the carrier has a recorded death event proving it was not
            // sunk. An activated escort with lost history must not be revived.
            if (shipIndex != index && activated) continue;
            if (occupant != null)
            {
                // Keep the retained random ship, including references to it.
                int relocated = State.Vessels.Max(v => v.Id) + 1;
                occupant.Id = relocated;
                foreach (var ship in State.Vessels)
                {
                    if (ship.TargetId == id) ship.TargetId = relocated;
                    if (ship.EscortLeaderId == id) ship.EscortLeaderId = relocated;
                }
                foreach (var torpedo in State.Torpedoes)
                    if (torpedo.ShooterId == id) torpedo.ShooterId = relocated;
                for (int i = 0; i < State.Bombs.Count; i++)
                    if (State.Bombs[i].TargetId == id) State.Bombs[i] = State.Bombs[i] with { TargetId = relocated };
                for (int i = 0; i < State.Shells.Count; i++)
                {
                    var shell = State.Shells[i];
                    State.Shells[i] = shell with { TargetId = shell.TargetId == id ? relocated : shell.TargetId,
                        ShooterId = shell.ShooterId == id ? relocated : shell.ShooterId };
                }
                if (State.RadioTask?.ShipId == id) State.RadioTask.ShipId = relocated;
            }
            State.Vessels.Add(new Vessel { Id = id, Type = original.Type, Position = original.Position,
                Heading = original.Heading, Active = activated, Health = MissionShipHealth(original),
                Route = original.Route, RouteSource = State.MissionIndex, Waypoint = Math.Max(0, original.RouteStart),
                RouteSpeed = 2, RouteFlags = Math.Max(0, original.RouteFlags),
                EventId = original.EventIndex < 0 ? -1 : eventOffset + original.EventIndex,
                Objective = original.Objective, Behavior = original.Route >= 0 ? 2 : original.Formation != 0 ? 4 : 1,
                Formation = original.Formation < 3 ? original.Formation : original.Formation - 1,
                Anchored = original.Route < 0 && original.Formation == 0 });
        }
        var leader = State.Vessels.FirstOrDefault(v => v.RouteSource == State.MissionIndex && v.Formation is 1 or 2);
        if (leader == null)
        {
            var recovered = State.Vessels.FirstOrDefault(v => v.Id == 29 + index && !v.Dynamic);
            var routeLeader = Mission.Ships.FirstOrDefault(v => v.Formation is 1 or 2 && v.Route >= 0);
            if (recovered != null && routeLeader != null)
            {
                recovered.Formation = 1; recovered.EscortLeaderId = -1; recovered.Behavior = 2;
                recovered.Route = routeLeader.Route; recovered.RouteFlags = routeLeader.RouteFlags;
                recovered.Waypoint = Math.Max(0, routeLeader.RouteStart); leader = recovered;
            }
        }
        if (leader != null)
            foreach (var ship in State.Vessels.Where(v => v.RouteSource == State.MissionIndex && v.Formation != 0 && v.Id != leader.Id))
                ship.EscortLeaderId = leader.Id;
        Tell("已恢复被覆盖且未记为击沉的航母；不补回历史不明的已激活护航船。缺少领舰时由航母接管原领舰航线。");
    }

    private void EnsureImplicitRadioEvents()
    {
        // a.a(): slots 0/1 always hold bonus-and-clear / cancel-and-clear.
        for (int id = 0; id < 2; id++)
            if (State.Events.All(e => e.Id != id)) State.Events.Add(new RuntimeEvent { Id = id, Enabled = true,
                Definition = new(new(0, 0), true, 0, id == 0 ? 12 : 17, 3, 0, 0, [[], [], []], []) });
    }

    private bool Inside(LegacyEvent e, WorldPoint p)
    {
        if (e.Shape == 0) return Map.Distance(e.Position, p) < e.Width;
        return e.Shape == 1 && Math.Abs(Map.DeltaX(p.X - e.Position.X)) <= e.Width / 2d && Math.Abs(p.Y - e.Position.Y) <= e.Height / 2d;
    }
    // Standalone event updates have no preceding AI tick. Never reuse an index
    // from a previous scene or advance the simulation just to populate it.
    public void UpdateMission(double dt)
    {
        BuildVesselIndex();
        ProcessMissionEvents(dt);
    }

    private void ProcessMissionEvents(double dt)
    {
        eventBudget = 256;
        PresentPendingObjectiveReturn();
        RecoverHarborClearanceEvent();
        if (NoticePaused) return;
        State.ReinforcementEnabled = false;
        RuntimeEvent? minefield = null;
        double minefieldDistSq = double.PositiveInfinity;
        for (int i = 0; i < State.Events.Count; i++)
        {
            var e = State.Events[i];
            if (!e.Exists || !e.Enabled || e.Generated || e.Definition.Type != 4) continue;
            double limit = 208 + Math.Max(e.Definition.Width, e.Definition.Height) / 2d;
            double dx = Map.DeltaX(e.Definition.Position.X - Player.Position.X), dy = e.Definition.Position.Y - Player.Position.Y;
            double dSq = dx * dx + dy * dy;
            if (dSq < limit * limit && dSq < minefieldDistSq) { minefield = e; minefieldDistSq = dSq; }
        }
        int minefieldId = minefield?.Id ?? -1;
        if (minefieldId != State.ActiveMinefieldId)
        {
            State.ActiveMinefieldId = minefieldId;
            if (minefield != null) GenerateMinefield(minefield);
        }
        eventScan.Clear(); eventScan.AddRange(State.Events);
        eventScan.Sort(static (a, b) => a.Id.CompareTo(b.Id));
        foreach (var item in eventScan)
        {
            if (!item.Exists || !item.Enabled) continue;
            // Air zones each get their surface tick before the queued warnings pause play.
            if (NoticePaused && item.Definition.Type != 3) continue;
            if (item.Definition.Type != 3) item.Cooldown = Math.Max(0, item.Cooldown - dt);
            var definition = item.Definition;
            if (definition.Type == 2 && definition.Parameters.FirstOrDefault() == 1)
            {
                if (vesselById.TryGetValue(item.ShipOffset + definition.Parameters[1], out var target))
                    definition = item.Definition = definition with { Position = target.Position };
            }
            if (definition.Type == 4) continue;
            if ((definition.Flags & 16) != 0) continue;
            if ((definition.Flags & 1) != 0 && Inside(definition, Player.Position)) TriggerEvent(item.Id, 0);
            if ((definition.Flags & (2 | 4)) != 0)
            {
                // A preceding event can activate a ship during this scan. Refresh
                // between events so the current actor loop is never invalidated.
                if (vesselActivated) BuildVesselIndex();
                for (int s = 0; s < activeAiShips.Count; s++)
                {
                    var ship = activeAiShips[s];
                    if (!ship.Active || ship.Health <= 0) continue;
                    bool allowed = ship.Friendly ? (definition.Flags & 4) != 0 : (definition.Flags & 2) != 0;
                    if (allowed && Inside(definition, ship.Position)) TriggerEvent(item.Id, ship.Id);
                }
            }
            if ((definition.Flags & 8) != 0) TriggerEvent(item.Id, -1);
        }
        if (Player.Health <= 0 && !State.Failed) { State.Failed = true; PresentNotice(Content.Chinese[89]); }
    }

    private void RecoverHarborClearanceEvent()
    {
        // Repair snapshots written with the old enable-only harbor link.
        // Completion still requires the original north/west exit regions.
        if (State.CustomMissionName.Length > 0 || State.MissionIndex < 3 || OriginalTables.BriefingIds[State.MissionIndex - 2] != 75) return;
        var counter = State.Events.FirstOrDefault(e => e.Definition.Type == 13);
        var notice = State.Events.FirstOrDefault(e => e.Definition.Type == 5 &&
            e.Definition.Parameters is [0, 169, _]);
        if (counter == null || notice == null) return;
        if (counter.Links[1].Contains(notice.Id))
            counter.Links[1] = counter.Links[1].Where(id => id != notice.Id).ToArray();
        if (!counter.Links[2].Contains(notice.Id))
            counter.Links[2] = [.. counter.Links[2], notice.Id];
        if (!counter.Exists && counter.Counter <= 0 && notice.TriggerCount == 0 && notice.Exists && notice.Enabled)
            TriggerEvent(notice.Id);
    }
    public bool TriggerEvent(int id, int actorId = -1)
    {
        if (--eventBudget < 0) return false;
        var item = State.Events.FirstOrDefault(e => e.Id == id);
        if (item == null || !item.Exists || !item.Enabled || item.Cooldown > 0 && item.Definition.Type != 3) return false;
        var e = item.Definition; var args = e.Parameters;
        int Param(int i, int fallback = 0) => i < args.Length ? args[i] : fallback;
        int TargetShip(int i) => Param(i) == 255 ? actorId : item.ShipOffset + Param(i);
        var actor = State.Vessels.FirstOrDefault(v => v.Id == actorId);
        switch (e.Type)
        {
            case 0:
                if (actorId != 0) return false;
                if (Encounter) PresentNotice(Content.Chinese[128]);
                else if (State.MissionIndex == 0 || State.ObjectiveComplete) PresentNotice(Content.Chinese[127], NoticeAction.ReturnToBase);
                else PresentNotice(Content.Chinese[121]);
                item.Cooldown = 10; break;
            case 1:
                if (actorId != 0) return false;
                Refill(); State.Throttle = 0; Player.Speed = 0; PresentNotice(Content.Chinese[93]); item.Cooldown = 10; break;
            case 2:
                if (State.MissionIndex >= 3 && OriginalTables.BriefingIds[State.MissionIndex - 2] == 77 && Param(0) == 1 &&
                    item.Links[0].Length == 1 && item.Links[1].Length == 0 && item.Links[2].Length == 2 &&
                    State.Events.Any(ev => ev.Id == item.Links[2][1] && ev.Definition.Type == 9))
                {
                    var scripted = State.Vessels.FirstOrDefault(v => v.Id == TargetShip(1));
                    if (scripted != null) { scripted.Objective = 0; scripted.EventId = -1; Damage(scripted, scripted.Health + 1, false); }
                }
                if (Param(0) == 3 && Param(1) != 255 && TargetShip(1) != actorId) return false;
                if (Param(0) is 1 or 2) { State.Throttle = 0; Player.Speed = 0; CancelNavigation(); }
                break;
            case 3:
                // Keep counting while inside the zone at any depth. Only
                // the raid itself requires surfacing; links also run submerged.
                item.Cooldown = Math.Max(0, item.Cooldown - nativeAiMilliseconds / 1000d);
                if (State.Depth == Depth.Surface && item.Cooldown <= 0) { SpawnAirRaid(); item.Cooldown = 10; }
                break;
            case 5:
                int textId = Param(0) * 256 + Param(1);
                if (item.CustomText.Length > 0) { PresentNotice(item.CustomText); if (Param(2) > 0) State.CustomObjectiveText = item.CustomText; }
                else if (textId >= 0 && textId < Content.Chinese.Length) { PresentNotice(Content.Chinese[textId]); if (Param(2) > 0) { State.ObjectiveText = textId; State.CustomObjectiveText = ""; } }
                break;
            case 6:
                var moving = State.Vessels.FirstOrDefault(v => v.Id == TargetShip(0));
                if (moving != null) OrderVesselMove(moving, new(Param(1) * 12, Param(2) * 12));
                break;
            case 7:
                var activated = State.Vessels.FirstOrDefault(v => v.Id == TargetShip(0));
                if (activated is { Active: false })
                {
                    activated.Active = true;
                    vesselActivated = true;
                }
                break;
            case 8:
                State.Failed = true; PresentNotice(Content.Chinese[89]); break;
            case 9:
                if (Player.Health <= 0) return false;
                if (!State.ObjectiveComplete) State.PendingObjectiveReturn = true;
                State.ObjectiveComplete = true; State.NextMissionIndex = Math.Min(Content.Missions.Count - 1, State.MissionIndex == 1 ? 3 : State.MissionIndex + 1);
                PresentPendingObjectiveReturn();
                break;
            case 10:
                if (State.ReinforcementEnabled && item.Id == State.RegionalHunt?.ReinforcementFallbackEvent) return false;
                if (!State.Vessels.Skip(1).Any(v => v.Active && !(v.Dynamic && v.WaveReleased) && InOriginalSceneRange(v.Position)) &&
                    !State.Vessels.Any(v => (v.Dynamic || v.Id is >= 29 and <= 40) && !v.CustomFleetMember && !v.RadioGenerated && !v.WaveReleased && v.Active && v.Health > 0 && v.Formation != 0))
                {
                    State.ReinforcementInterval = Math.Max(1, Param(1)); State.ReinforcementChance = Param(0); State.ReinforcementEnabled = true;
                }
                break;
            case 11:
                item.Exists = item.Enabled = false; State.Effects.Add(new(e.Position));
                if (item.SourceMinefieldId >= 0 && !State.Events.Any(ev => ev.SourceMinefieldId == item.SourceMinefieldId && ev.Exists && ev.Enabled))
                {
                    var field = State.Events.FirstOrDefault(ev => ev.Id == item.SourceMinefieldId);
                    if (field != null) field.Exists = field.Enabled = false;
                }
                if (actor != null) Damage(actor, 5, false); break;
            case 13:
                item.Counter--; if (item.Counter > 0) return true;
                item.Exists = false; break;
            case 14:
                if (Param(0) != 255 && TargetShip(0) != actorId) return false;
                // A retained, parked ship can remain inside the departure
                // region. Its departure links must still execute only once.
                if (!item.DepartedActors.Add(actorId)) return false;
                if (actor != null) ParkPersistentShip(actor);
                break;
            case 12: State.BonusPercent += 10; EndRadioTask(); break;
            case 17: EndRadioTask(); break;
            case 18:
                var healed = State.Vessels.FirstOrDefault(v => v.Id == TargetShip(0));
                if (healed != null) healed.Health = (healed.Id == 0 ? State.Submarine.MaximumHealth : OriginalTables.Health[OriginalTables.TypeMap[healed.Type]]) * Param(1) / 100d;
                break;
            case 19:
                var changed = State.Vessels.FirstOrDefault(v => v.Id == TargetShip(1));
                if (changed != null) SetVesselBehavior(changed, Param(0));
                break;
            case 16:
                if (actor == null) return false;
                int required = Param(0);
                int state = actorId == 0 ? State.GodMode && required == 5 ? 5 : 5 + (int)State.Depth : actor.Behavior;
                // File events use equality (y=0); generated events can
                // request the inverse condition or link-only blocking.
                bool blocked = Param(1) == 0 ? state != required : state == required;
                if (!blocked) return false;
                if (Param(2) != 0) break;
                actor.Speed = 0; if (actorId == 0) State.Throttle = 0;
                // Original condition regions are barriers: push back outside.
                double left = e.Position.X - e.Width / 2d, right = e.Position.X + e.Width / 2d;
                double top = e.Position.Y - e.Height / 2d, bottom = e.Position.Y + e.Height / 2d;
                double[] distances = [Math.Abs(actor.Position.X - left), Math.Abs(actor.Position.X - right), Math.Abs(actor.Position.Y - bottom), Math.Abs(actor.Position.Y - top)];
                int side = Array.IndexOf(distances, distances.Min());
                actor.Position = side switch { 0 => new(left - 1, actor.Position.Y), 1 => new(right + 1, actor.Position.Y),
                    2 => new(actor.Position.X, bottom + 1), _ => new(actor.Position.X, top - 1) };
                break;
        }
        item.TriggerCount++;
        foreach (int link in item.Links[0]) { var target = State.Events.FirstOrDefault(x => x.Id == link); if (target != null) target.Enabled = false; }
        foreach (int link in item.Links[1]) { var target = State.Events.FirstOrDefault(x => x.Id == link); if (target != null) target.Enabled = true; }
        foreach (int link in item.Links[2]) TriggerEvent(link, -1);
        // Original fourth group runs after calls and destroys existence,
        // unlike disabling, which can later be reversed.
        foreach (int link in item.DeleteLinks)
        {
            var target = State.Events.FirstOrDefault(e => e.Id == link);
            if (target != null) target.Exists = target.Enabled = false;
        }
        return true;
    }
    private void PresentPendingObjectiveReturn()
    {
        if (!State.PendingObjectiveReturn || Encounter || State.Failed || State.Completed || Player.Health <= 0) return;
        State.PendingObjectiveReturn = false;
        PresentNotice(Content.Chinese[88].Replace("%1", "") + "\n" + Content.Chinese[127], NoticeAction.ReturnToBase);
    }
    private void CompleteMission()
    {
        if (State.Completed) return;
        State.Completed = true; State.NextMissionIndex = Math.Min(Content.Missions.Count - 1, State.MissionIndex == 0 ? 0 : State.MissionIndex is 1 or 2 ? 3 : State.MissionIndex + 1);
        if (!State.Career.CompletedMissions.Contains(State.MissionIndex)) State.Career.CompletedMissions.Add(State.MissionIndex);
        State.Career.TotalShipsSunk += State.ShipsSunk; State.Career.TotalTonnage += State.TonnageSunk;
        int careerLevel = State.MissionIndex >= 3 ? State.MissionIndex - 2 : 0;
        long baseScore = State.TonnageSunk + (State.ShipsSunk > 0 ? (careerLevel + 1) * 500 : 0);
        State.MissionScore = baseScore + baseScore * State.BonusPercent / 100;
        int award = PredictMedal(State.MissionScore);
        if (award >= 0) { State.Career.Medals[award]++; State.PendingMedal = award; }
        if (State.Career.Medals.All(n => n >= 3)) State.Career.MedalLimitUnlocked = true;
        State.InBattle = false;
        State.Career.TotalScore += State.MissionScore;
        int nextCareer = State.MissionIndex == 0 ? 0 : State.NextMissionIndex - 2;
        // Original menu 12 combines the newly granted command with any medal.
        int rank = nextCareer switch { >= 10 => 3, >= 4 => 2, >= 1 => 1, _ => 0 };
        if (rank > State.Career.Rank && State.CustomMissionName.Length == 0)
        {
            State.Career.Rank = rank;
            State.PendingPromotion = rank;
        }
        State.Career.UnlockedBoat = Math.Max(0, State.Career.Rank - 1);
        if (State.MissionIndex > 0 && State.CustomMissionName.Length == 0 && !State.Career.Finished)
        {
            var career = State.Career;
            int previousStage = career.Stage;
            career.Finished = State.MissionIndex == Content.Missions.Count - 1;
            career.Stage = career.Finished ? 14 : Math.Max(previousStage, nextCareer);
            if (career.Stage > previousStage && career.IsNewsStage())
            {
                State.PendingNews = career.CurrentIssue();
                if (!career.News.Contains(career.Stage)) career.News.Add(career.Stage);
            }
        }
        PresentNotice(Content.Chinese[88].Replace("%1", "") + $"\n击沉 {State.ShipsSunk} 艘，吨位 {State.TonnageSunk}\n本次评分 {State.MissionScore}，累计 {State.Career.TotalScore}" +
            (award >= 0 ? "\n" + Content.Chinese[34].Replace("%1", Content.Chinese[35 + award]) : ""));
    }
    private void Damage(Vessel vessel, double amount, bool playerCredit = true)
    {
        if (vessel.Id == 0 && State.GodMode) return;
        bool alive = vessel.Health > 0; vessel.Health = Math.Max(0, vessel.Health - amount);
        if (!alive || vessel.Health > 0) return;
        vessel.SinkingRemaining = 5; vessel.Speed = 0;
        EmitSinkingExplosions(vessel);
        if (vessel.Id == 0 && State.Depth != Depth.Deep) CommitDepth(Depth.Deep);
        TransferFormationLeader(vessel, true);
        if (vessel.Id != 0)
        {
            if (vessel.Friendly && playerCredit) { State.Failed = true; PresentNotice(Content.Chinese[126]); }
            else if (!vessel.Friendly && playerCredit)
            {
                int type = OriginalTables.TypeMap[vessel.Type];
                State.ShipsSunk++; State.TonnageSunk += OriginalTables.Tonnage[type] + (OriginalTables.TonnageVariation[type] > 0 ? RandomPositive() % OriginalTables.TonnageVariation[type] : 0);
                Tell(VesselName(vessel.Type) + "已击沉。");
            }
            bool completedRadio = false;
            if (!vessel.Friendly && State.RadioTask is RadioTask task && task.ShipId == vessel.Id && (task.Kind == 14 || task.Kind >= 18))
            {
                // A lethal torpedo can arrive before the identification
                // radius is reached. Death also satisfies this radio target.
                State.BonusPercent += 10;
                PresentNotice("无线电目标已击沉，任务完成。");
                EndRadioTask(); completedRadio = true;
            }
            if ((!completedRadio || vessel.EventId != 0) && (!playerCredit || !vessel.Friendly || vessel.EventId == 1))
            { eventBudget = 256; TriggerEvent(vessel.EventId, vessel.Id); }
        }
    }
    private int RandomPositive()
        => (int)((uint)RandomRaw() >> 1);
    private void GenerateMinefield(RuntimeEvent item)
    {
        var e = item.Definition;
        if (item.Generated || Map.Distance(e.Position, Player.Position) > 208 + Math.Max(e.Width, e.Height) / 2d) return;
        item.Generated = true;
        int count = Math.Min(15, e.Parameters.FirstOrDefault());
        for (int i = 0; i < count; i++)
        {
            double x = e.Position.X, y = e.Position.Y;
            if (e.Shape == 0) { var d = Direction(RandomPositive() % 360); double r = RandomPositive() % Math.Max(1, e.Width); x += (int)(d.X * r); y += (int)(d.Y * r); }
            else { x += RandomRaw() % Math.Max(1, e.Width / 2); y += RandomRaw() % Math.Max(1, e.Height / 2); }
            var pos = new WorldPoint(Map.BoundX(x), Math.Clamp(y, 0, Map.Height - 1));
            int mineId = Math.Max(51, State.Events.Select(ev => ev.Id).DefaultIfEmpty(50).Max() + 1);
            State.Events.Add(new RuntimeEvent { Id = mineId, Enabled = true, SourceMinefieldId = item.Id,
                Generated = true, Definition = new(pos, true, 1, 11, 0, 8, 8, [[], [], []], []) });
        }
        if (count > 0) PresentNotice(Content.Chinese[110]);
    }
    private void SpawnAirRaid()
    {
        double angle = RandomPositive() % 360; var d = Direction(angle);
        var start = new WorldPoint(Player.Position.X + d.X * 208, Player.Position.Y + d.Y * 208);
        SpawnNativeAirRaid(start, Player, 208); PresentNotice(Content.Chinese[87], allowRepeat: true);
    }
    private void SpawnNativeAirRaid(WorldPoint start, Vessel target, double range)
    {
        // a.a(range,x,y,targetX,targetY,vx,vy): the original integer
        // prediction uses the flight time including the extra 1000 ms.
        int flightMs = (int)range * 1024 / 100 + 1000;
        var motion = Direction(target.Heading); var toward = Direction(Bearing(start, target.Position));
        int vx = (int)(motion.X * target.Speed * 256), vy = (int)(motion.Y * target.Speed * 256);
        var impact = new WorldPoint((int)target.Position.X + ((long)vx * flightMs >> 18),
            (int)target.Position.Y + ((long)vy * flightMs >> 18));
        if (State.AirRaids.Count >= 4) State.AirRaids.RemoveAt(0);
        State.AirRaids.Add(new() { Position = start, Heading = Bearing(start, impact), Remaining = flightMs / 1000d,
            Velocity = new((toward.X * 100 + vx / 256d) * 1000 / 1024, (toward.Y * 100 + vy / 256d) * 1000 / 1024) });
        if (!Map.HasLandSamples((int)impact.X / 24, (int)impact.Y / 24, 0))
        {
            if (State.Bombs.Count >= 5) State.Bombs.RemoveAt(0);
            State.Bombs.Add(new(impact, (flightMs - 1000) / 1000d, target.Id));
        }
    }
    private void UpdateAirRaids(double dt)
    {
        foreach (var plane in State.AirRaids)
        {
            var direction = Direction(plane.Heading); var velocity = plane.Velocity ?? new WorldPoint(direction.X * 100, direction.Y * 100);
            plane.Position = new(plane.Position.X + velocity.X * dt, plane.Position.Y + velocity.Y * dt); plane.Remaining -= dt;
        }
        var reference = OriginalReferenceCenter;
        State.AirRaids.RemoveAll(p => p.Remaining < 0 && (Math.Abs(Map.DeltaX(p.Position.X - reference.X)) > 140 || Math.Abs(p.Position.Y - reference.Y) > 130 / .75));
        var pending = new List<PendingBomb>();
        foreach (var bomb in State.Bombs)
        {
            if (bomb.Seconds > dt) { pending.Add(bomb with { Seconds = bomb.Seconds - dt }); continue; }
            if (!bomb.Splashed)
            {
                State.Effects.Add(new(bomb.Position, 0, 2, .5));
                pending.Add(bomb with { Seconds = 1, Splashed = true }); continue;
            }
            State.Effects.Add(new(bomb.Position, 0, 3, .8)); State.Effects.Add(new(bomb.Position, 0, 16, .75)); State.Effects.Add(new(bomb.Position, 0, 17, .4));
            var victim = State.Vessels.FirstOrDefault(v => v.Id == bomb.TargetId && v.Active && v.Health > 0);
            double distance = victim == null ? double.MaxValue : Map.Distance(victim.Position, bomb.Position);
            if (victim != null && distance <= 36) Damage(victim, distance <= 18 ? 2 : 1, false);
        }
        State.Bombs = pending;
    }
}


