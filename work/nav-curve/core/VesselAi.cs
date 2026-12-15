namespace Torpedo.Core;

public sealed partial class Simulation
{
    private int nativeAiMilliseconds;
    private readonly List<Vessel> friendlyContacts = [];
    private readonly List<Vessel> activeAiShips = [];
    private readonly Dictionary<int, Vessel> vesselById = [];
    private readonly Dictionary<(int RouteSource, int LeaderKey), double> formationMinSpeeds = [];
    private void ParkPersistentShip(Vessel ship)
    {
        foreach (var member in State.Vessels.Where(v => v.Id == ship.Id || v.EscortLeaderId == ship.Id))
        {
            member.RegionalCourse.Clear();
            if (member.Friendly)
            {
                member.Active = false; member.Speed = member.OrderedSpeed = 0;
                member.Parked = false; continue;
            }
            member.WaveReleased = true; member.Parked = true; member.Formation = 0; member.EscortLeaderId = -1;
            SetVesselBehavior(member, 0); member.Speed = member.OrderedSpeed = 0; member.Anchored = true;
        }
        if (!ship.Friendly) State.ReinforcementClock = State.MissionIndex == 0 ? 5 : 10;
    }
    // a.var_byte_arr_t; behavior IDs are retained so script conditions use
    // the same states as the original, rather than a new PC search system.
    private static readonly int[] AiThrottle = [0, 0, 2, 2, 2, 0, 4, 2, 2, 4, 3, 4, 4];
    public static string VesselActivity(Vessel ship) => ship.Behavior switch
    {
        0 or 1 => ship.Anchored ? "固定停泊" : "停泊", 2 => "沿航线航行", 3 => "前往港口", 4 => "编队跟随",
        9 => "追踪目标", 10 => ship.LeaveAfterMove ? "驶离海域" : "前往指定位置",
        11 => "调查记录位置", 12 => "投放深水炸弹", 13 => "离开海域", _ => "执行指令"
    };
    private void PushBehavior(Vessel ship, int behavior)
    {
        int prior = ship.Behavior;
        if (prior == 12 || prior == behavior || behavior == 11 && prior == 9) return;
        if (ship.BehaviorStack.Count >= 7 && prior is 0 or 13) return;
        if (ship.Formation != 0 && ship.EscortLeaderId < 0) TransferFormationLeader(ship, false);
        if (ship.BehaviorStack.Count < 7) ship.BehaviorStack.Add(ship.Behavior);
        ship.Behavior = behavior;
        if (prior != 10) ship.MoveTarget = null;
    }
    private void PopBehavior(Vessel ship)
    {
        if (ship.Behavior == 4) return; // a.a(byte,byte,true)
        if (ship.BehaviorStack.Count > 0)
        { ship.Behavior = ship.BehaviorStack[^1]; ship.BehaviorStack.RemoveAt(ship.BehaviorStack.Count - 1); }
        else ship.Behavior = 1;
        if (ship.Type <= 5) ship.MoveTarget = null;
        if (ship.Behavior != 9) ship.TargetId = -1;
        ship.Alerted = ship.Behavior is 9 or 10 or 11;
    }
    private void SetVesselBehavior(Vessel ship, int behavior)
    {
        ship.BehaviorStack.Clear(); ship.Behavior = behavior; ship.TargetId = -1;
        ship.MoveTarget = null; ship.Alerted = false; ship.LeaveAfterMove = false;
        if (behavior is 0 or 1) ship.Speed = 0;
    }
    private void OrderVesselMove(Vessel ship, WorldPoint point, bool leave = false)
    {
        ship.Parked = false;
        PushBehavior(ship, 10); ship.MoveTarget = point; ship.LeaveAfterMove = leave; ship.Anchored = false;
    }
    public static double PlayerDetectionRange(Vessel ship, Depth depth, int throttle)
    {
        bool alert = ship.Behavior is 9 or 10 or 11;
        if (ship.Type <= 5)
            return alert ? depth switch { Depth.Surface => 189, Depth.Periscope => 84 + 21 * throttle, _ => 24 + 9 * throttle }
                : depth switch { Depth.Surface => 52, Depth.Periscope => 42, _ => 0 };
        return alert ? depth switch { Depth.Surface => 147, Depth.Periscope => 84, _ => 0 }
            : depth == Depth.Surface ? 84 : 0;
    }
    public static double OtherShipDetectionRange(Vessel ship) => ship.Type <= 5 ? ship.Behavior is 9 or 10 or 11 ? 189 : 52 : ship.Behavior is 9 or 10 or 11 ? 147 : 84;
    public static double GunRange(Vessel ship) => ship.Type == 6 ? 0 : ship.Type > 5 ? 62 : 45;
    private double DetectionRange(Vessel ship, Vessel target) => target.Id == 0 ? PlayerDetectionRange(ship, State.Depth, State.Throttle) : OtherShipDetectionRange(ship);
    // a.boolean_a(torpedo): a torpedo hit records the submarine's position
    // and sends nearby enemy warships (or an existing formation) to investigate.
    private void AlertFormation(Vessel source, Vessel target)
    {
        State.EnemyLastContact = target.Position;
        foreach (var ship in State.Vessels.Skip(1).Where(v => v.Active && v.Health > 0 && v.Type is >= 3 and <= 8 &&
            (Map.Distance(v.Position, Player.Position) < 176 || source.Formation != 0 && v.Formation != 0) && (v.Type <= 5 || v.Behavior != 1)))
        {
            PushBehavior(ship, 11);
            if (ship.Type <= 4) OrderVesselMove(ship, target.Position);
            ship.Alerted = ship.Behavior is 9 or 10 or 11;
        }
    }
    private void SenseTargets(Vessel ship)
    {
        // a.d()/a.g(): friendly shipping runs its navigation orders; it does
        // not acquire enemies or launch the enemy combat state machine.
        if (ship.Type is < 3 or > 8 || ship.Behavior == 12) return;
        Vessel candidate = Player;
        double distance = Map.Distance(ship.Position, Player.Position), range = DetectionRange(ship, Player);
        Vessel? nearest = null;
        double nearestSquared = double.PositiveInfinity;
        foreach (var friendly in friendlyContacts)
        {
            if (!friendly.Active || friendly.Health <= 0) continue;
            double dx = Map.DeltaX(friendly.Position.X - ship.Position.X);
            if (dx > 190 || dx < -190) continue;
            double dy = friendly.Position.Y - ship.Position.Y;
            if (dy > 190 || dy < -190) continue;
            double squared = dx * dx + dy * dy;
            if (squared >= nearestSquared) continue;
            nearest = friendly; nearestSquared = squared;
        }
        if (nearest != null)
        {
            double nearestDistance = Math.Sqrt(nearestSquared);
            if (nearestDistance < distance || distance > range)
            { candidate = nearest; distance = nearestDistance; range = DetectionRange(ship, nearest); }
        }
        if (ship.TargetId == candidate.Id || ship.Behavior == 9)
        {
            if (candidate.Health <= 0 || distance > range) { PopBehavior(ship); return; }
            if (ship.Type <= 4) ship.MoveTarget = candidate.Position;
            if (candidate.Id == 0) State.EnemyLastContact = candidate.Position;
            return;
        }
        if (candidate.Health <= 0 || distance >= range) return;
        PushBehavior(ship, 11); ship.TargetId = candidate.Id;
        if (ship.Type <= 4) { PushBehavior(ship, 9); ship.MoveTarget = candidate.Position; }
        if (candidate.Id == 0) State.EnemyLastContact = candidate.Position;
        ship.Alerted = ship.Behavior is 9 or 10 or 11;
    }
    private WorldPoint NativeHarbour(Vessel ship)
    {
        return ship.Friendly ? OriginalMapPoint(0, 1200) : NativeHarbour(RandomPositive() % 4);
    }
    private WorldPoint NativeHarbour(int index) => index switch
    {
        0 => OriginalMapPoint(OriginalTables.HarbourX[1] * 24, (OriginalTables.HarbourY[1] + 3) * 24),
        1 => OriginalMapPoint((OriginalTables.HarbourX[4] - 2) * 24, (OriginalTables.HarbourY[5] + 1) * 24),
        2 => OriginalMapPoint(OriginalTables.HarbourX[9] * 24, (OriginalTables.HarbourY[9] - 2) * 24),
        _ => OriginalMapPoint(49 * 24, 90 * 24),
    };
    private bool vesselActivated;

    private void BuildVesselIndex()
    {
        vesselActivated = false;
        friendlyContacts.Clear();
        activeAiShips.Clear();
        vesselById.Clear();
        formationMinSpeeds.Clear();
        foreach (var vessel in State.Vessels)
        {
            vesselById[vessel.Id] = vessel;
            if (!vessel.Active || vessel.Health <= 0) continue;
            // a.void_a(byte) registers types 9–13 as enemy contacts. Type 14
            // supply ships are still part of the separate torpedo hit scan.
            if (vessel.Type is >= 9 and <= 13) friendlyContacts.Add(vessel);
            if (vessel.Id != 0) activeAiShips.Add(vessel);
            if (vessel.Formation != 0)
            {
                int leaderKey = vessel.CustomFleetMember ? (vessel.EscortLeaderId >= 0 ? vessel.EscortLeaderId : vessel.Id) : -1;
                var fKey = (vessel.RouteSource, leaderKey);
                double speed = Math.Min(vessel.FormationCruiseSpeed > 0 ? vessel.FormationCruiseSpeed : 18, OriginalTables.Speed[OriginalTables.TypeMap[vessel.Type]]);
                if (!formationMinSpeeds.TryGetValue(fKey, out double minSpeed) || speed < minSpeed)
                    formationMinSpeeds[fKey] = speed;
            }
        }
    }

    private void UpdateVesselAi(double dt)
    {
        State.AiMillisecondRemainder += dt * 1000;
        nativeAiMilliseconds = (int)State.AiMillisecondRemainder;
        State.AiMillisecondRemainder -= nativeAiMilliseconds;
        dt = nativeAiMilliseconds / 1000d;
        foreach (var ship in activeAiShips)
        {
            if (ship.Friendly && ship.RetireWhenOffscreen && !InOriginalSceneRange(ship.Position))
            { ship.Active = false; continue; }
            if (!ship.Friendly) ship.RetireWhenOffscreen = false;
            ship.Alerted = ship.Behavior is 9 or 10 or 11;
            var target = ship.TargetId < 0 ? null : (vesselById.TryGetValue(ship.TargetId, out var t) ? t : null);
            if (target?.Type == 14)
            {
                // Saves from earlier PC versions may still contain a supply lock.
                while (ship.Behavior is 9 or 11) PopBehavior(ship);
                ship.TargetId = -1;
            }
            if (target is { Type: 14 } or { Active: false } or { Health: <= 0 }) target = null;
            if (ship.Parked)
            {
                SenseTargets(ship);
                target = ship.TargetId < 0 ? null : (vesselById.TryGetValue(ship.TargetId, out var t2) && t2.Active && t2.Health > 0 ? t2 : null);
                if (target != null && ship.Type is >= 3 and <= 8) UpdateVesselWeapons(ship, target, dt);
                ship.Speed = ship.OrderedSpeed = 0; continue;
            }
            if (ship.Behavior == 12)
            {
                ship.BombingRunSeconds -= dt; ship.BombCooldown -= dt;
                if (ship.BombCooldown < 0) { ship.BombCooldown = 1.5; State.Bombs.Add(new(ship.Position, 1)); }
                if (ship.BombingRunSeconds < 0 || NativeAvoidance(ship, 24) != 0) PopBehavior(ship);
                else { SteerVessel(ship, null, 4, dt, true); continue; }
            }
            if (ship.Type is >= 3 and <= 8 && target != null)
            {
                UpdateVesselWeapons(ship, target, dt);
                double bearingError = Math.Abs(SignedAngle(Bearing(ship.Position, Map.Nearest(ship.Position, target.Position)) - ship.Heading));
                if (target.Id == 0 && ship.Type <= 5 && State.Depth != Depth.Surface && ship.Behavior == 9 &&
                    Map.Distance(ship.Position, target.Position) < 48 && bearingError < 30)
                {
                    PushBehavior(ship, 12); ship.BombingRunSeconds = 5; ship.BombCooldown = 1.5;
                    SteerVessel(ship, null, 4, dt, true); continue;
                }
            }
            if (ship.Behavior is 0 or 1)
            { SteerVessel(ship, null, 0, dt); SenseTargets(ship); continue; }
            WorldPoint? goal = ship.MoveTarget;
            double throttle = ship.Behavior < AiThrottle.Length ? AiThrottle[ship.Behavior] : 0;
            int formationLeader = ship.EscortLeaderId >= 0 ? ship.EscortLeaderId : ship.Id;
            double FormationSpeed() => formationMinSpeeds.TryGetValue((ship.RouteSource, ship.CustomFleetMember ? formationLeader : -1), out double min) ? min : 12;
            if (ship.Formation != 0 && ship.EscortLeaderId < 0)
                throttle = FormationSpeed() * 4 / OriginalTables.Speed[OriginalTables.TypeMap[ship.Type]];
            if (ship.Behavior == 2 && ship.Route >= 0)
            {
                var route = (State.CustomRoutes.TryGetValue(ship.RouteSource, out var customRoutes) ? customRoutes : Content.Missions[ship.RouteSource].Routes)[ship.Route]; ship.Waypoint %= route.Length;
                goal = route[ship.Waypoint];
                double distance = Map.Distance(ship.Position, goal.Value);
                bool passed = ship.PreviousGoalDistance >= 0 && distance < 10 && distance > ship.PreviousGoalDistance;
                ship.PreviousGoalDistance = distance;
                if (distance < 12 || passed)
                {
                    int next = ship.Waypoint + ((ship.RouteFlags & 1) != 0 ? 1 : -1);
                    if ((next < 0 || next >= route.Length) && (ship.RouteFlags & 4) != 0) { PopBehavior(ship); goal = ship.MoveTarget; }
                    else { ship.Waypoint = (next + route.Length) % route.Length; goal = route[ship.Waypoint]; }
                    ship.PreviousGoalDistance = -1;
                }
            }
            else if (ship.EscortLeaderId >= 0 && ship.Behavior == 4)
            {
                var leader = vesselById.TryGetValue(ship.EscortLeaderId, out var l) && l.Active && l.Health > 0 ? l : null;
                if (leader != null)
                {
                    var behind = Direction(leader.Heading + 180); int lane = ship.Formation & 3, rank = ship.Formation >> 2;
                    var flank = Direction(leader.Heading + 180 + (lane == 2 ? -45 : 45));
                    goal = new(leader.Position.X + behind.X * rank * 35 + (lane == 1 ? 0 : flank.X * 35),
                        leader.Position.Y + behind.Y * rank * 35 + (lane == 1 ? 0 : flank.Y * 35));
                    throttle = Map.Distance(ship.Position, goal.Value) > Math.Sqrt(60) ? AiThrottle[11] : FormationSpeed() * 4 / OriginalTables.Speed[OriginalTables.TypeMap[ship.Type]];
                }
            }
            else if (ship.Behavior == 3 && goal == null) goal = ship.MoveTarget = NativeHarbour(ship);
            else if (ship.Behavior == 11 && goal == null && ship.Type <= 5) goal = ship.MoveTarget = State.EnemyLastContact;
            if (ship.Behavior == 10 && ship.RegionalCourse.Count > 0)
            {
                while (ship.RegionalCourse.Count > 1 && Map.Distance(ship.Position, ship.RegionalCourse[0]) < 18)
                    ship.RegionalCourse.RemoveAt(0);
                goal = ship.MoveTarget = ship.RegionalCourse[0];
            }
            if (goal == null)
            { PopBehavior(ship); SteerVessel(ship, null, 0, dt); SenseTargets(ship); continue; }
            if (ship.Behavior != 4 && Map.Distance(ship.Position, goal.Value) < 12)
            {
                bool leave = ship.LeaveAfterMove || ship.BehaviorStack.Count == 0 || ship.BehaviorStack[^1] == 13;
                if (leave) { ParkPersistentShip(ship); continue; }
                ship.MoveTarget = null; PopBehavior(ship);
                if (ship.Behavior == 3) ship.MoveTarget = NativeHarbour(ship);
                goal = ship.MoveTarget;
            }
            SteerVessel(ship, goal, throttle, dt); SenseTargets(ship);
        }
        foreach (var shell in State.Shells.Where(s => s.Seconds <= dt).ToArray())
        {
            var victim = State.Vessels.FirstOrDefault(v => v.Id == shell.TargetId && v.Type != 14 && v.Active && v.Health > 0);
            var shooter = State.Vessels.FirstOrDefault(v => v.Id == shell.ShooterId);
            if (victim == null || shooter == null) continue;
            int chance = shooter.Type > 5 ? 60 : 80;
            if (victim.Id == 0 && State.Depth == Depth.Deep) chance = 0;
            if (RandomPositive() % 100 < chance)
            {
                int damage = shooter.Type == 4 ? 2 : shooter.Type == 5 ? 3 : 1;
                Damage(victim, damage, false); State.Effects.Add(new(victim.Position, 0, 0, .5));
                State.Effects.Add(new(victim.Position, 0, 17, .4));
            }
            else State.Effects.Add(new(new(victim.Position.X + RandomPositive() % 10, victim.Position.Y + RandomPositive() % 10), 0, 2, .5));
        }
        State.Shells = State.Shells.Where(s => s.Seconds > dt).Select(s => s with { Seconds = s.Seconds - dt }).ToList();
    }
    private void UpdateVesselWeapons(Vessel ship, Vessel target, double dt)
    {
        double distance = Map.Distance(ship.Position, target.Position);
        if (ship.Type != 6 && (target.Id != 0 || State.Depth != Depth.Deep))
        {
            if (distance < GunRange(ship))
            {
                ship.AttackCooldown -= dt;
                if (ship.AttackCooldown < 0)
                {
                    if (State.Shells.Count >= 3) State.Shells.RemoveAt(0);
                    State.Shells.Add(new(target.Position, State.Realistic ? 1 : 2, target.Id, ship.Id));
                    State.Effects.Add(new(ship.Position, 0, 15, .8));
                    ship.AttackCooldown = ship.Type == 3 ? 2 : ship.Type > 5 ? 3 : 1;
                }
            }
            else ship.AttackCooldown = 0;
        }
        if (ship.Type == 5 && State.Depth == Depth.Surface && InOriginalEncounterRange(ship))
        {
            ship.AircraftCooldown -= dt;
            if (ship.AircraftCooldown < 0) { ship.AircraftCooldown = 5; SpawnNativeAirRaid(ship.Position, Player, Math.Floor(distance)); }
        }
    }
    private int NativeAvoidance(Vessel ship, double goalDistanceSquared)
    {
        // a.f(byte) calls the general avoidance helper only when by4 != 2.
        // Route patrols must steer toward their authored waypoints, even
        // near anchored ships; otherwise docked vessels override the turn.
        if (ship.Behavior == 2) return 0;
        int side = 0;
        var forward = Direction(ship.Heading);
        if (ship.Formation == 0)
        {
            var other = State.Vessels.FirstOrDefault(v => v.Id != ship.Id && v.Active && v.Health > 0 && (v.Id != 0 || State.Depth == Depth.Surface) &&
                ((int)v.Position.X / 24 == (int)ship.Position.X / 24 && (int)v.Position.Y / 24 == (int)ship.Position.Y / 24 ||
                 (int)v.Position.X / 24 == (int)Map.NormalizeX(ship.Position.X + forward.X * 24) / 24 && (int)v.Position.Y / 24 == (int)(ship.Position.Y + forward.Y * 24) / 24));
            if (other != null) side = Map.DeltaX(other.Position.X - ship.Position.X) > 0 ? -1 : 1;
        }
        for (int offset = 0; offset <= 180; offset += 15)
        {
            int hit = NativeTerrainRay(ship.Position, ship.Heading + offset, 48);
            if (hit < 0 || hit * 24 > goalDistanceSquared) { if (offset > 0) side = 1; break; }
            if (NativeTerrainRay(ship.Position, ship.Heading - offset, 48) < 0) { side = -1; break; }
        }
        return side;
    }
    private int NativeTerrainRay(WorldPoint origin, double heading, int range)
        => TerrainRaySteps(origin, heading, range, 1);

    public int TerrainRaySteps(WorldPoint origin, double heading, int range, int allowedLandSamples)
    {
        var d = Direction(heading);
        int x = (int)(origin.X * 256), y = (int)(origin.Y * 256);
        int dx = (int)(d.X * 24 * 256), dy = (int)(d.Y * 24 * 256);
        for (int step = 0; step < range / 24; step++)
        {
            x += dx; y += dy;
            if (allowedLandSamples < 0 ? Map.DepthAt(x >> 8, y >> 8) == 3 : Map.HasLandSamples((x >> 8) / 24, (y >> 8) / 24, allowedLandSamples)) return step;
        }
        return -1;
    }
    private void SteerVessel(Vessel ship, WorldPoint? destination, double throttle, double dt, bool straight = false)
    {
        int kind = OriginalTables.TypeMap[ship.Type]; double maximum = OriginalTables.Speed[kind];
        double desired = maximum * Math.Clamp(throttle, 0, 4) / 4;
        bool damaged = ship.Health <= (OriginalTables.Health[kind] >> 1);
        double error = destination is WorldPoint point ? Math.Clamp(SignedAngle(Bearing(ship.Position, Map.Nearest(ship.Position, point)) - (int)ship.Heading), -127, 127) : 0;
        double navigationError = error;
        double distance = destination is WorldPoint goal ? Map.Distance(ship.Position, goal) : 0;
        int avoidance = !straight && destination != null ? NativeAvoidance(ship, distance * distance) : 0;
        if (avoidance != 0) error = avoidance;
        int turn = nativeAiMilliseconds * OriginalTables.TurnRate[kind] * 256 >> 10;
        if (Math.Abs(error) > 3 || avoidance != 0)
        {
            int delta = Math.Sign(error) * Math.Min(turn, (int)(Math.Abs(error) * 256));
            ship.Heading = Normalize(((int)(ship.Heading * 256) + delta) / 256d);
        }
        bool rawOrder = destination != null && Math.Abs(navigationError) > 10 && distance * distance < 100 || avoidance != 0;
        if (destination != null && Math.Abs(navigationError) > 10 && distance * distance < 100)
            desired = ((int)(ship.OrderedSpeed * 256) >> (((int)Math.Abs(navigationError) >> 2) & 31)) / 256d;
        else if (avoidance != 0) desired = Math.Max(3, ship.OrderedSpeed / 2);
        if (damaged) desired = rawOrder ? Math.Max(1, (int)(desired * 256) >> 1) / 256d : throttle > 0 ? maximum / 2 : 0;
        if (!straight && destination == null) desired = 0;
        ship.OrderedSpeed = desired;
        int speed = (int)(ship.Speed * 256), targetSpeed = (int)(desired * 256);
        int acceleration = nativeAiMilliseconds * ((int)maximum >> 2) * 256 / 500;
        ship.Speed = (speed + Math.Clamp(targetSpeed - speed, -acceleration, acceleration)) / 256d;
        Move(ship, dt);
    }
    private void TransferFormationLeader(Vessel prior, bool forced)
    {
        if (prior.Formation == 0 || prior.EscortLeaderId >= 0) return;
        var members = State.Vessels.Where(v => v.EscortLeaderId == prior.Id && v.Formation != 0 && v.Active && v.Health > 0).OrderBy(v => v.Id).ToArray();
        if (!forced && members.Length < 1) return;
        var next = members.FirstOrDefault(v => forced || v.Behavior is not (9 or 12 or 10));
        if (next == null) return;
        int behavior = next.Behavior;
        prior.Formation = next.Formation; next.Formation = 1;
        next.MoveTarget = prior.MoveTarget;
        if (prior.RegionalCourse.Count > 0)
        {
            next.RegionalCourse = prior.RegionalCourse;
            prior.RegionalCourse = [];
        }
        next.BehaviorStack = [.. prior.BehaviorStack]; next.Behavior = prior.Behavior; prior.Behavior = behavior;
        if (prior.Route >= 0)
        { next.Route = prior.Route; next.RouteSource = prior.RouteSource; next.RouteFlags = prior.RouteFlags; next.Waypoint = prior.Waypoint; next.PreviousGoalDistance = -1; }
        int center = 1, left = 0, right = 0;
        foreach (var member in members.Append(prior).OrderBy(v => v.Id))
        {
            if (member.Id == next.Id) { member.EscortLeaderId = -1; continue; }
            member.EscortLeaderId = next.Id;
            member.Formation = (member.Formation & 3) switch { 2 => (left++ << 2) | 2, 3 => (right++ << 2) | 3, _ => (center++ << 2) | 1 };
        }
    }
}

