using System.Text.Json;

namespace Torpedo.Core;

public enum Depth { Surface, Periscope, Deep }
public enum CommandKind { Throttle, Turn, Heading, Aim, AimStep, Fire, Rise, Dive, Pause, AttackMode, TimeScale, GodMode, Reload, Complete, Fail, DestructibleTerrain, SetAimMode, NextMission, SelectBoat, NoticeMode, ConfirmNotice, NavigationMode, DetectionOverlay, EventOverlay, HudOverlay, FireProtection }
public enum TubeBank { Front, Rear, Unavailable }
public readonly record struct GameCommand(CommandKind Kind, double Value = 0);
public sealed class Vessel
{
    internal Vessel ReplayCopy() => (Vessel)MemberwiseClone();
    public int Id { get; set; }
    public int Type { get; set; }
    public WorldPoint Position { get; set; }
    public double Heading { get; set; }
    public double Speed { get; set; }
    public double OrderedSpeed { get; set; }
    public double Health { get; set; }
    public double SinkingRemaining { get; set; }
    public int Route { get; set; } = -1;
    public int RouteSource { get; set; }
    public bool Active { get; set; } = true;
    public int EventId { get; set; } = -1;
    public int Objective { get; set; }
    public int Behavior { get; set; }
    public WorldPoint? MoveTarget { get; set; }
    public List<WorldPoint> RegionalCourse { get; set; } = [];
    public bool Dynamic { get; set; }
    public bool CustomFleetMember { get; set; }
    public bool RadioGenerated { get; set; }
    public double AttackCooldown { get; set; }
    public int Waypoint { get; set; }
    public double RouteSpeed { get; set; }
    public int RouteFlags { get; set; }
    public bool ContactSeen { get; set; }
    public bool Alerted { get; set; }
    public int Formation { get; set; }
    public double FormationCruiseSpeed { get; set; }
    public int EscortLeaderId { get; set; } = -1;
    public List<int> BehaviorStack { get; set; } = [];
    public int TargetId { get; set; } = -1;
    public double BombingRunSeconds { get; set; }
    public double BombCooldown { get; set; }
    public double AircraftCooldown { get; set; }
    public bool LeaveAfterMove { get; set; }
    public bool Anchored { get; set; }
    public bool RetireWhenOffscreen { get; set; }
    public bool WaveReleased { get; set; }
    public bool Parked { get; set; }
    public double PreviousGoalDistance { get; set; } = -1;
    public bool Friendly => Type < 3 || Type >= 9;
}
public sealed class Torpedo
{
    public int ShooterId { get; set; }
    public WorldPoint Position { get; set; }
    public WorldPoint Previous { get; set; }
    public double Heading { get; set; }
    public double Life { get; set; } = 4.5;
    public double WakeClock { get; set; }
    public double Speed { get; set; } = 120 * 1000d / 1024;
}
public readonly record struct Effect(WorldPoint Position, double Age = 0, int Animation = 1, double Duration = .8, int Repeats = 0);
public sealed class GameState
{
    internal GameState RecordingCopy()
    {
        var copy = (GameState)MemberwiseClone();
        copy.CustomMap = null; copy.RegionalPlaces = []; copy.CustomRoutes = [];
        copy.CustomBriefing = copy.CustomObjectiveText = copy.CustomMissionSourcePath = "";
        copy.Notices = [];
        return copy;
    }
    public bool WrapX { get; set; }
    public byte[]? CustomMap { get; set; }
    public RegionalPlace[] RegionalPlaces { get; set; } = [];
    public RegionalHuntSettings? RegionalHunt { get; set; }
    public string CustomMissionName { get; set; } = "";
    public string CustomMissionSourcePath { get; set; } = "";
    public bool LegacyCarrierRepairApplied { get; set; }
    public string CustomBriefing { get; set; } = "";
    public string CustomObjectiveText { get; set; } = "";
    public Dictionary<int, WorldPoint[][]> CustomRoutes { get; set; } = [];
    public FleetWaveSettings? CustomFleetWaves { get; set; }
    public int Version { get; set; } = 4;
    public bool InBattle { get; set; }
    public int PendingNews { get; set; }
    public int PendingPromotion { get; set; }
    public int PendingMedal { get; set; } = -1;
    public SubmarineParameters Submarine { get; set; } = new();
    public TubeLayout AutomaticTubes { get; set; } = new();
    public TubeLayout ManualTubes { get; set; } = new(4, 0);
    public NoticeMode NoticeMode { get; set; } = NoticeMode.OriginalPause;
    public List<MissionNotice> Notices { get; set; } = [];
    public double NoticeRemaining { get; set; } = 3;
    public List<RuntimeEvent> Events { get; set; } = [];
    public List<AirRaid> AirRaids { get; set; } = [];
    public List<PendingBomb> Bombs { get; set; } = [];
    public List<PendingShell> Shells { get; set; } = [];
    public CareerProgress Career { get; set; } = new();
    public long TonnageSunk { get; set; }
    public long MissionScore { get; set; }
    public int BonusPercent { get; set; }
    public bool ObjectiveComplete { get; set; }
    public bool PendingObjectiveReturn { get; set; }
    public int ObjectiveText { get; set; } = -1;
    public double ReinforcementClock { get; set; }
    public double ReinforcementInterval { get; set; } = 10;
    public int ReinforcementChance { get; set; }
    public bool ReinforcementEnabled { get; set; }
    public RadioTask? RadioTask { get; set; }
    public double RadioTaskClock { get; set; } = 15;
    public ulong RandomSeed { get; set; } = 25214858656;
    public WorldPoint? EnemyLastContact { get; set; }
    public WorldPoint? ReferenceCenter { get; set; }
    public bool AutoFastForward { get; set; } = true;
    public bool PreventAutomaticSurface { get; set; }
    public bool ShowDetectionRanges { get; set; }
    public bool ShowEventBoundaries { get; set; }
    public bool ShowHudOverlay { get; set; } = true;
    public bool MusicEnabled { get; set; } = true;
    public int MusicVolume { get; set; } = 60;
    public bool SystemMidi { get; set; } = true;
    public RenderEngine RenderEngine { get; set; } = RenderEngine.GdiPlus;
    public double ForcedSurfaceFlashSeconds { get; set; }
    public NavigationMode NavigationMode { get; set; }
    public WorldPoint? NavigationTarget { get; set; }
    public List<WorldPoint> NavigationPath { get; set; } = [];
    public int MissionIndex { get; set; }
    public bool Realistic { get; set; }
    public List<Vessel> Vessels { get; set; } = [];
    public List<Torpedo> Torpedoes { get; set; } = [];
    public List<Effect> Effects { get; set; } = [];
    public List<Effect> Wakes { get; set; } = [];
    public List<TerrainEdit> TerrainEdits { get; set; } = [];
    public List<string> Log { get; set; } = [];
    public Depth Depth { get; set; }
    public Depth? PendingDepth { get; set; }
    public double DepthChangeSeconds { get; set; }
    public Depth InstrumentDepthFrom { get; set; }
    public Depth InstrumentDepthTo { get; set; }
    public double DepthAnimationSeconds { get; set; }
    public int Throttle { get; set; }
    public double? TargetHeading { get; set; }
    public double AimOffset { get; set; }
    public bool AttackMode { get; set; }
    public bool Paused { get; set; }
    public bool GodMode { get; set; }
    public bool FireProtection { get; set; }
    public bool DestructibleTerrain { get; set; }
    public string BoatId { get; set; } = "original-0";
    public string BoatName { get; set; } = "";
    public bool Completed { get; set; }
    public bool Failed { get; set; }
    public int Ammunition { get; set; } = 6;
    public int RearAmmunition { get; set; }
    public int NextMissionIndex { get; set; }
    public double ReloadSeconds { get; set; }
    public double FireAnimationSeconds { get; set; }
    public double EncounterFlashSeconds { get; set; }
    public double TimeScale { get; set; } = 1;
    public double Seconds { get; set; }
    public int ShipsSunk { get; set; }
    public int ActiveMinefieldId { get; set; } = -1;
    public List<LegacyParticle> Smoke { get; set; } = [];
    public List<LegacyParticle> Bubbles { get; set; } = [];
    public List<Effect> ScopeWaves { get; set; } = [];
    public List<ScopeImpact> ScopeImpacts { get; set; } = [];
    public double ScopeWaveClock { get; set; } = .701;
    public int SmokeClock { get; set; }
    public int BubbleClock { get; set; }
    public double ParticleRemainder { get; set; }
    public double SurfaceWakeClock { get; set; }
    public double AiMillisecondRemainder { get; set; }
}

/// <summary>Recovered mission/AI rules with explicit PC control and data extensions.</summary>
public sealed partial class Simulation
{
    // Cosmetic interest only. Never used by encounters, sensing or events.
    public Func<WorldPoint, bool>? VisualInterest { get; set; }
    public const double LegacySpeedScale = 1000d / 1024;
    public const int MaximumTorpedoes = 1024;
    private const int MaximumWakes = 4096;
    private readonly List<RuntimeEvent> torpedoMines = [];
    public LegacyContent Content { get; }
    public LegacyMap Map { get; private set; }
    public GameState State { get; private set; } = new();
    public Vessel Player => State.Vessels[0];
    public LegacyMission Mission => State.CustomMissionName.Length == 0 ? Content.Missions[State.MissionIndex]
        : Content.Missions[State.MissionIndex] with { Briefing = State.CustomBriefing };
    public event Action<string>? Message;
    public Simulation(LegacyContent content) { Content = content; Boats = BoatLibrary.Create(content); Map = new(content.ResourceBytes(31)); Start(0, false); }
    public int FrontCapacity => (State.Realistic ? State.ManualTubes : State.AutomaticTubes).Front;
    public int RearCapacity => (State.Realistic ? State.ManualTubes : State.AutomaticTubes).Rear;
    public bool NoticePaused => State.Notices.Count > 0 && State.NoticeMode == NoticeMode.OriginalPause;
    public bool AimGuideVisible => (State.Depth != Depth.Deep || State.GodMode) && State.Ammunition + State.RearAmmunition > 0 &&
        (State.Realistic ? State.AttackMode : AutoTarget != null);
    public double AimRange => State.Realistic ? State.Submarine.ManualAimRange : State.Submarine.AutomaticAimRange;
    private bool HasTerrainBetween(WorldPoint from, WorldPoint to)
    {
        double dx = Map.DeltaX(to.X - from.X), dy = to.Y - from.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance <= 0) return Map.DepthAt(to.X, to.Y) == 3;
        int steps = Math.Max(1, (int)Math.Ceiling(distance / 6d));
        for (int i = 0; i <= steps; i++)
        {
            double t = (double)i / steps;
            if (Map.DepthAt(Map.NormalizeX(from.X + dx * t), from.Y + dy * t) == 3) return true;
        }
        return false;
    }

    private WorldPoint LaunchPositionFor(TubeBank bank)
    {
        var hull = PreciseDirection(Player.Heading);
        double offset = OriginalTables.SegmentCounts[Player.Type] * 2 * (bank == TubeBank.Rear ? -1 : 1);
        return new(Map.NormalizeX(Player.Position.X + hull.X * offset), Player.Position.Y + hull.Y * offset);
    }

    // Preview only the first sprite contact at current game velocities. No simulation side effects.
    private bool FirstContactFriendly(Torpedo preview)
    {
        if (State.GodMode) return false;
        var d = PreciseDirection(preview.Heading);
        double vx = d.X * preview.Speed, vy = d.Y * preview.Speed;
        double first = preview.Life;
        Vessel? contact = null;
        foreach (var v in State.Vessels)
        {
            if (v.Id == preview.ShooterId || !v.Active || v.Health <= 0) continue;
            var axis = Direction(v.Heading);
            double speed = v.Speed * LegacySpeedScale;
            double rx = Map.DeltaX(preview.Position.X - v.Position.X), ry = preview.Position.Y - v.Position.Y;
            double dx = vx - axis.X * speed, dy = vy - axis.Y * speed;
            double half = HullHalfLength(v), beam = Content.Sprites[4].Height;
            if (Math.Abs(ry) > Math.Abs(dy) * first + half + beam) continue;
            int copies = Map.WrapX ? (int)Math.Floor((Math.Abs(rx) + Math.Abs(dx) * first + half + beam) / Map.Width) : 0;
            for (int i = -copies; i <= copies; i++)
            {
                if (!SpriteOverlapTime(rx + i * Map.Width, ry, dx, dy, axis, Direction(v.Heading + 90),
                    half, beam, first, out double time) || contact != null && time >= first) continue;
                first = time;
                contact = v;
            }
        }
        if (contact?.Friendly != true) return false;
        int steps = Math.Max(1, (int)Math.Ceiling(preview.Speed * first / 6));
        for (int i = 1; i < steps; i++)
        {
            double t = first * i / steps;
            var point = new WorldPoint(Map.NormalizeX(preview.Position.X + vx * t), preview.Position.Y + vy * t);
            if (!FinitePoint(point) || Map.DepthAt(point.X, point.Y) == 3) return false;
        }
        return true;
    }

    private bool WillTorpedoesSink(Vessel target)
    {
        if (State.Torpedoes.Count == 0) return false;
        var td = Direction(target.Heading);
        double tvx = td.X * target.Speed * LegacySpeedScale, tvy = td.Y * target.Speed * LegacySpeedScale;
        var normal = Direction(target.Heading + 90);
        double half = HullHalfLength(target), beam = Content.Sprites[4].Height;
        double radiusSq = half * half;
        double expectedDamage = 0;

        for (int i = 0; i < State.Torpedoes.Count; i++)
        {
            var torpedo = State.Torpedoes[i];
            if (torpedo.Life <= 0 || torpedo.ShooterId == target.Id) continue;
            if (State.GodMode && torpedo.ShooterId == 0 && target.Friendly) continue;
            var pd = PreciseDirection(torpedo.Heading);
            double pvx = pd.X * torpedo.Speed, pvy = pd.Y * torpedo.Speed;
            double rx = Map.DeltaX(torpedo.Position.X - target.Position.X);
            double ry = torpedo.Position.Y - target.Position.Y;
            double rvx = pvx - tvx, rvy = pvy - tvy;

            if (!SpriteOverlapTime(rx, ry, rvx, rvy, td, normal, half, beam, torpedo.Life, out double uMin)) continue;

            var hitPos = new WorldPoint(Map.NormalizeX(torpedo.Position.X + pvx * uMin), torpedo.Position.Y + pvy * uMin);
            if (!State.DestructibleTerrain && HasTerrainBetween(torpedo.Position, hitPos)) continue;

            double hitDx = rx + rvx * uMin, hitDy = ry + rvy * uMin;
            double factor = Math.Max(0, radiusSq - (hitDx * hitDx + hitDy * hitDy)) / radiusSq;
            double dmg = State.Realistic
                ? State.Submarine.ManualTorpedoDamage + Math.Floor(State.Submarine.ManualTorpedoBonusDamage * factor)
                : State.Submarine.AutomaticTorpedoDamage + Math.Floor(State.Submarine.AutomaticTorpedoBonusDamage * factor);
            expectedDamage += dmg;
            if (expectedDamage >= target.Health) return true;
        }
        return false;

    }

    private static bool SpriteOverlapTime(double rx, double ry, double rvx, double rvy, WorldPoint td,
        WorldPoint normal, double half, double beam, double life, out double uMin)
    {
        double a0 = rx * td.X + ry * td.Y, va = rvx * td.X + rvy * td.Y;
        double b0 = rx * normal.X + ry * normal.Y, vb = rvx * normal.X + rvy * normal.Y;
        uMin = 0; double uMax = life;
        if (!ClipSlab(a0, va, -half, half, ref uMin, ref uMax)) return false;
        if (!ClipSlab(b0, vb, -beam, beam, ref uMin, ref uMax)) return false;

        return true;

        static bool ClipSlab(double p0, double v, double min, double max, ref double t0, ref double t1)
        {
            if (Math.Abs(v) < 1e-9) return p0 >= min && p0 <= max;
            double inv = 1d / v;
            double enter = (min - p0) * inv, exit = (max - p0) * inv;
            if (enter > exit) (enter, exit) = (exit, enter);
            t0 = Math.Max(t0, enter);
            t1 = Math.Min(t1, exit);
            return t0 <= t1;
        }
    }

    private (Vessel Target, TubeBank Bank)? AutomaticChoice
    {
        get
        {
            (Vessel Target, TubeBank Bank)? best = null;
            double nearest = double.PositiveInfinity, limit = State.Submarine.AutomaticAimRange * State.Submarine.AutomaticAimRange;
            foreach (var target in State.Vessels)
            {
                if (!target.Active || target.Health <= 0 || target.Friendly) continue;
                double dx = Map.DeltaX(target.Position.X - Player.Position.X), dy = target.Position.Y - Player.Position.Y, squared = dx * dx + dy * dy;
                if (squared > limit || squared >= nearest) continue;
                double angle = SignedAngle(PreciseBearing(Player.Position, Map.Nearest(Player.Position, target.Position)) - Player.Heading);
                TubeBank bank;
                if (State.Ammunition > 0 && Math.Abs(angle) <= State.Submarine.AutomaticAimAngle) bank = TubeBank.Front;
                else if (State.RearAmmunition > 0 && Math.Abs(SignedAngle(angle - 180)) <= State.Submarine.AutomaticAimAngle) bank = TubeBank.Rear;
                else continue;
                if (!State.DestructibleTerrain)
                {
                    var launch = LaunchPositionFor(bank);
                    var d = Direction(target.Heading);
                    var targetPos = Map.Nearest(launch, target.Position);
                    var lead = Intercept.Solve(launch, targetPos, new(d.X * target.Speed * LegacySpeedScale, d.Y * target.Speed * LegacySpeedScale),
                        State.Submarine.AutomaticTorpedoSpeed * 1000 / 1024, State.Submarine.AutomaticTorpedoRange);
                    var aimPoint = lead is { InRange: true } sol ? sol.Point : targetPos;
                    if (HasTerrainBetween(launch, aimPoint)) continue;
                }
                if (WillTorpedoesSink(target)) continue;
                best = (target, bank);
                nearest = squared;
            }
            return best;
        }
    }
    public Vessel? AutoTarget => AutomaticChoice?.Target;
    public WorldPoint LaunchPosition => LaunchPositionFor(SelectedBank);
    public InterceptSolution? AutomaticIntercept
    {
        get
        {
            if (State.Realistic || AutoTarget is not Vessel target) return null;
            var d = Direction(target.Heading);
            return Intercept.Solve(LaunchPosition, Map.Nearest(LaunchPosition, target.Position), new(d.X * target.Speed * LegacySpeedScale, d.Y * target.Speed * LegacySpeedScale),
                State.Submarine.AutomaticTorpedoSpeed * 1000 / 1024, State.Submarine.AutomaticTorpedoRange);
        }
    }
    public double AttackHeading => !State.Realistic && AutomaticIntercept is InterceptSolution { InRange: true } lead ? PreciseBearing(LaunchPosition, lead.Point)
        : !State.Realistic && AutoTarget is Vessel target ? PreciseBearing(LaunchPosition, Map.Nearest(LaunchPosition, target.Position))
        : Normalize(Player.Heading + (State.Realistic && State.AttackMode ? State.AimOffset : !State.Realistic && SelectedBank == TubeBank.Rear ? 180 : 0));
    public static int ContactSprite(int type) => type < 3 ? 208 : new[] { 209, 211, 208, 210 }[(type - 3) / 3];
    public TubeBank SelectedBank
    {
        get
        {
            if (!State.Realistic) return AutomaticChoice?.Bank ?? (State.Ammunition > 0 || State.RearAmmunition == 0 ? TubeBank.Front : TubeBank.Rear);
            double angle = Normalize(State.AimOffset);
            return angle < State.Submarine.FrontArc || angle > 360 - State.Submarine.FrontArc ? TubeBank.Front
                : angle > 180 - State.Submarine.RearArc && angle < 180 + State.Submarine.RearArc ? TubeBank.Rear : TubeBank.Unavailable;
        }
    }
    public bool BankReady(TubeBank bank) => (State.Depth != Depth.Deep || State.GodMode) && (!State.Realistic || State.AttackMode) && SelectedBank == bank &&
        (bank == TubeBank.Front ? State.Ammunition : State.RearAmmunition) > 0;

    public void Start(int missionIndex, bool realistic)
    {
        if (missionIndex < 0 || missionIndex >= Content.Missions.Count) throw new ArgumentOutOfRangeException(nameof(missionIndex));
        StopPlanning();
        var prior = State; int boatType = prior.Vessels.FirstOrDefault()?.Type ?? 0;
        State = new GameState { MissionIndex = missionIndex, Realistic = realistic, Career = prior.Career, NoticeMode = prior.NoticeMode,
            NavigationMode = prior.NavigationMode, GodMode = prior.GodMode, FireProtection = prior.FireProtection, Submarine = prior.Submarine, AutomaticTubes = prior.AutomaticTubes, ManualTubes = prior.ManualTubes, BoatId = prior.BoatId, BoatName = prior.BoatName,
            PreventAutomaticSurface = prior.PreventAutomaticSurface, AutoFastForward = prior.AutoFastForward, ShowDetectionRanges = prior.ShowDetectionRanges,
            ShowEventBoundaries = prior.ShowEventBoundaries, ShowHudOverlay = prior.ShowHudOverlay, MusicEnabled = prior.MusicEnabled, MusicVolume = prior.MusicVolume, SystemMidi = prior.SystemMidi, RenderEngine = prior.RenderEngine };
        Map = new(Content.ResourceBytes(31));
        State.Vessels.Add(new Vessel { Id = 0, Type = boatType, Position = Mission.Start, Heading = 45, Health = State.Submarine.MaximumHealth });
        State.ReferenceCenter = ClampOriginalCenter(Player.Position);
        Refill(); State.ReinforcementClock = missionIndex == 0 ? 5 : 10;
        InitializeMissionObjects();
        Tell("已出航。非瞄准时左键操舵；手动模式右键开关瞄准器，鼠标跟随，左键或空格发射。");
    }

    public bool Execute(GameCommand command) => Execute(command, false);
    public bool RepeatFire() => State.ReloadSeconds <= 0 && State.Notices.Count == 0 && Execute(new(CommandKind.Fire), true);

    private bool Execute(GameCommand command, bool repeating)
    {
        if (!double.IsFinite(command.Value)) return false;
        MaintainInfiniteAmmunition();
        // Configuration/cheat commands remain available while paused or ended.
        switch (command.Kind)
        {
            case CommandKind.DetectionOverlay: State.ShowDetectionRanges = !State.ShowDetectionRanges; return true;
            case CommandKind.EventOverlay: State.ShowEventBoundaries = !State.ShowEventBoundaries; return true;
            case CommandKind.HudOverlay: State.ShowHudOverlay = !State.ShowHudOverlay; return true;
            case CommandKind.NavigationMode:
                if (command.Value is not (0 or 1)) return false;
                State.NavigationMode = (NavigationMode)(int)command.Value; CancelNavigation(); return true;
            case CommandKind.NoticeMode:
                if (command.Value is not (0 or 1)) return false;
                State.NoticeMode = (NoticeMode)(int)command.Value; State.NoticeRemaining = 3; return true;
            case CommandKind.ConfirmNotice:
                if (State.Notices.Count == 0) return false;
                var notice = DismissNotice(command.Value > 0);
                if (notice.Action == NoticeAction.ReturnToBase)
                {
                    if (command.Value <= 0) PresentNotice(Content.Chinese[121]);
                    else if (Encounter) PresentNotice(Content.Chinese[128]);
                    else CompleteMission();
                }
                return true;
            case CommandKind.Pause: State.Paused = !State.Paused; return true;
            case CommandKind.TimeScale:
                if (command.Value is not (1 or 2 or 4 or 8)) return false;
                State.TimeScale = command.Value; return true;
            case CommandKind.FireProtection:
                State.FireProtection = !State.FireProtection;
                Tell("开火保护：" + (State.FireProtection ? "开" : "关")); return true;
            case CommandKind.GodMode:
                State.GodMode = !State.GodMode;
                if (State.GodMode) { Player.Health = State.Submarine.MaximumHealth; MaintainInfiniteAmmunition(); }
                Tell("无敌模式：" + (State.GodMode ? "开（鱼雷自动补满）" : "关")); return true;
            case CommandKind.DestructibleTerrain:
                State.DestructibleTerrain = !State.DestructibleTerrain;
                Tell("地表可破坏：" + (State.DestructibleTerrain ? "开" : "关")); return true;
            case CommandKind.Reload: Refill(); Tell("前后发射管已补满。"); return true;
            case CommandKind.Complete:
                CompleteMission(); State.NextMissionIndex = Math.Min(Content.Missions.Count - 1, State.NextMissionIndex + Math.Max(0, (int)command.Value));
                Tell($"作弊：任务完成，继续将进入 {Content.Missions[State.NextMissionIndex].File}。"); return true;
            case CommandKind.Fail: State.Failed = true; Tell("作弊：任务失败。"); return true;
            case CommandKind.SetAimMode:
                if (command.Value is not (0 or 1)) return false;
                State.Realistic = command.Value == 1; State.AttackMode = false; State.AimOffset = 0;
                State.Ammunition = Math.Min(State.Ammunition, FrontCapacity); State.RearAmmunition = Math.Min(State.RearAmmunition, RearCapacity);
                MaintainInfiniteAmmunition();
                Tell(State.Realistic ? "手动瞄准：右键或 9 打开瞄准器，鼠标跟随，左键发射。" : "自动瞄准：艇首方向射击，左键指定航向。"); return true;
            case CommandKind.SelectBoat:
                if (command.Value < 0 || command.Value >= Boats.Profiles.Count || command.Value != (int)command.Value) return false;
                var profile = Boats.Profiles[(int)command.Value];
                if (profile.Original && State.MissionIndex > 0 && !State.GodMode && profile.Hull > State.Career.UnlockedBoat)
                { Tell("该原版船型尚未在生涯中解锁。"); return false; }
                SelectBoatProfile(Boats.Profiles[(int)command.Value].Id); return true;
            case CommandKind.NextMission:
                if (!State.Completed) return false;
                if (State.CustomMissionName.Length > 0) return false;
                if (State.Career.Finished && State.MissionIndex == Content.Missions.Count - 1) return false;
                int next = State.NextMissionIndex; bool mode = State.Realistic; int boat = Player.Type;
                Start(next, mode);
                if (State.BoatId.StartsWith("original-", StringComparison.Ordinal) && Player.Type < State.Career.UnlockedBoat)
                    SelectBoatProfile("original-" + State.Career.UnlockedBoat);
                return true;
        }
        if (State.Paused || NoticePaused || State.Completed || State.Failed || Player.Health <= 0) return false;
        switch (command.Kind)
        {
            case CommandKind.Throttle: CancelNavigation(); State.Throttle = Math.Clamp(State.Throttle + Math.Sign(command.Value), 0, 4); return true;
            case CommandKind.Turn: CancelNavigation(); State.TargetHeading = null; Player.Heading = Normalize(Player.Heading + command.Value); return true;
            case CommandKind.Heading: CancelNavigation(); State.TargetHeading = Normalize(command.Value); return true;
            case CommandKind.Aim:
                if (!State.Realistic || !State.AttackMode) return false;
                State.AimOffset = SignedAngle(command.Value - Player.Heading); return true;
            case CommandKind.AimStep:
                if (!State.Realistic || !State.AttackMode) return false;
                State.AimOffset = SignedAngle(State.AimOffset + command.Value); return true;
            case CommandKind.AttackMode:
                if (!State.Realistic) return false;
                if (State.Depth == Depth.Deep && !State.GodMode) { Tell(Content.Chinese[125]); return false; }
                if (!State.AttackMode && State.Ammunition + State.RearAmmunition == 0) { Tell(Content.Chinese[111]); return false; }
                State.AttackMode = !State.AttackMode;
                State.FireAnimationSeconds = 0;
                State.AimOffset = State.AttackMode && State.Ammunition == 0 ? 180 : 0; return true;
            case CommandKind.Rise: return BeginDepthChange((Depth)Math.Max(0, (int)State.Depth - 1));
            case CommandKind.Dive:
                return BeginDepthChange((Depth)Math.Min(2, (int)State.Depth + 1));
            case CommandKind.Fire:
                bool Block(string reason) { if (!repeating) Tell(reason); return false; }
                if (State.Depth == Depth.Deep && !State.GodMode) return Block(Content.Chinese[125]);
                if (State.ReloadSeconds > 0) return false;
                if (State.Torpedoes.Count >= MaximumTorpedoes) return Block("在航鱼雷已达上限，请等待现有鱼雷结束航行。");
                if (State.FireProtection && !State.Realistic && !AimGuideVisible) return Block("开火保护：没有自动瞄准线。");
                if (!State.Realistic && AutoTarget != null && (AutomaticIntercept == null || AutomaticIntercept.Value.InRange == false))
                    return Block("当前速度或射程无法形成鱼雷交会解。");
                if (State.Realistic && !State.AttackMode) return Block("请先打开手动瞄准器。");
                if (SelectedBank == TubeBank.Unavailable) return Block("瞄准方向超出前后发射管射界。");
                if (SelectedBank == TubeBank.Front ? State.Ammunition < 1 : State.RearAmmunition < 1) return Block("当前发射管已空，请换向或补给。");
                bool rear = SelectedBank == TubeBank.Rear;
                double heading = AttackHeading; var pos = LaunchPosition;
                double projectileSpeed = (State.Realistic ? State.Submarine.ManualTorpedoSpeed : State.Submarine.AutomaticTorpedoSpeed) * 1000 / 1024;
                double projectileRange = State.Realistic ? State.Submarine.ManualTorpedoRange : State.Submarine.AutomaticTorpedoRange;
                var preview = new Torpedo { Position = pos, Previous = pos, Heading = heading, Life = projectileRange / projectileSpeed, Speed = projectileSpeed };
                if (State.FireProtection && FirstContactFriendly(preview)) return Block("开火保护：可能命中友船。");
                if (!State.GodMode) { if (rear) State.RearAmmunition--; else State.Ammunition--; }
                State.ReloadSeconds = State.Submarine.LaunchInterval;
                State.FireAnimationSeconds = State.Ammunition + State.RearAmmunition > 0 ? 1.65 : 0;
                State.DepthAnimationSeconds = 0;
                State.Torpedoes.Add(preview);
                Tell(rear ? "尾部鱼雷发射。" : "前部鱼雷发射。"); return true;
            default: return false;
        }
    }

    public void Step(double realSeconds)
    {
        LastStepSeconds = 0;
        if (!double.IsFinite(realSeconds) || realSeconds < 0) throw new ArgumentOutOfRangeException(nameof(realSeconds));
        if (State.Paused || NoticePaused || State.Completed || State.Failed) return;
        // Fixed internal tick: collision accuracy does not depend on render rate or time acceleration.
        double scale = EffectiveTimeScale, remaining = Math.Min(realSeconds, .25) * scale;
        while (remaining > .0000001) { double dt = Math.Min(remaining, 1d / 60); Tick(dt, dt / scale); LastStepSeconds += dt / scale; remaining -= dt; if (NoticePaused || State.Completed || State.Failed) break; }
    }

    private void Tick(double dt, double realDt)
    {
        MaintainInfiniteAmmunition();
        UpdateDepthChange(dt);
        UpdateNavigator();
        State.Seconds += dt;
        for (int i = 0; i < State.Vessels.Count; i++)
        {
            var vessel = State.Vessels[i];
            if (!vessel.Active) continue;
            if (vessel.Health <= 0 && vessel.SinkingRemaining > 0)
            {
                vessel.SinkingRemaining = Math.Max(0, vessel.SinkingRemaining - dt);
                if (vessel.SinkingRemaining == 0) vessel.Active = false;
            }
        }
        State.ReloadSeconds = Math.Max(0, State.ReloadSeconds - dt);
        State.FireAnimationSeconds = Math.Max(0, State.FireAnimationSeconds - dt);
        State.EncounterFlashSeconds = Math.Max(0, State.EncounterFlashSeconds - dt);
        for (int i = 1; i < State.Vessels.Count; i++)
        {
            var vessel = State.Vessels[i];
            if (!vessel.Active || vessel.Friendly || vessel.Health <= 0) continue;
            bool visible = InOriginalEncounterRange(vessel);
            if (visible && !vessel.ContactSeen)
            {
                State.EncounterFlashSeconds = 2.4; Tell("发现" + VesselName(vessel.Type) + "！");
            }
            vessel.ContactSeen = visible;
        }
        if (State.TargetHeading is double target)
        {
            double difference = SignedAngle(target - Player.Heading);
            double turn = State.Submarine.TurnRate * dt * 1000 / 1024;
            Player.Heading = Normalize(Player.Heading + Math.Clamp(difference, -turn, turn));
            if (Math.Abs(difference) <= turn) { Player.Heading = Normalize(target); State.TargetHeading = null; }
        }
        double maxSpeed = State.Submarine.MaximumSpeed * State.Throttle / 4d * (State.Depth == Depth.Surface ? 1 : State.Submarine.SubmergedSpeedFactor);
        Player.Speed += Math.Clamp(maxSpeed - Player.Speed, -dt * State.Submarine.Acceleration, dt * State.Submarine.Acceleration);
        Player.OrderedSpeed = maxSpeed;
        if (Player.Speed > 0 || State.NavigationTarget == null) Move(Player, dt);
        BuildVesselIndex();
        UpdateVesselAi(dt);
        UpdateVesselCollisions();
        UpdateOriginalCamera(dt);
        UpdateLegacyParticles(dt);
        torpedoMines.Clear();
        foreach (var item in State.Events)
            if (item.Exists && item.Enabled && item.Definition.Type == 11) torpedoMines.Add(item);
        foreach (var torpedo in State.Torpedoes)
        {
            torpedo.Previous = torpedo.Position;
            var dir = PreciseDirection(torpedo.Heading); double speed = torpedo.Speed;
            torpedo.Position = new(Map.NormalizeX(torpedo.Position.X + dir.X * speed * dt), torpedo.Position.Y + dir.Y * speed * dt);
            torpedo.Life -= dt;
            if (!FinitePoint(torpedo.Position)) { torpedo.Life = 0; continue; }
            torpedo.WakeClock -= dt;
            if (torpedo.WakeClock <= 0) { State.Wakes.Add(new(torpedo.Previous, 0, 5, (1200 + RandomPositive() % 1000) / 1000d)); torpedo.WakeClock += .07; }
            foreach (var vessel in State.Vessels)
            {
                if (vessel.Id == torpedo.ShooterId || !vessel.Active || vessel.Health <= 0 || State.GodMode && torpedo.ShooterId == 0 && vessel.Friendly) continue;
                if (!TorpedoHitsHull(torpedo, vessel)) continue;
                double radius = HullHalfLength(vessel);
                double radiusSquared = radius * radius;
                double distance = Map.Distance(vessel.Position, torpedo.Previous);
                double factor = Math.Max(0, radiusSquared - distance * distance) / radiusSquared;
                double damage = State.Realistic ? State.Submarine.ManualTorpedoDamage + Math.Floor(State.Submarine.ManualTorpedoBonusDamage * factor)
                    : State.Submarine.AutomaticTorpedoDamage + Math.Floor(State.Submarine.AutomaticTorpedoBonusDamage * factor);
                Damage(vessel, damage); torpedo.Life = 0;
                AlertFormation(vessel, Player);
                State.Effects.Add(new(vessel.Position));
                State.Effects.Add(new(vessel.Position, 0, 17, .4));
                EmitScopeImpact(vessel);
                if (vessel.Health > 0) Tell("鱼雷命中。");
                break;
            }
            if (torpedo.Life > 0)
            {
                foreach (var mine in torpedoMines)
                {
                    if (!mine.Exists || !mine.Enabled || DistanceToSegment(Map.Nearest(torpedo.Previous, mine.Definition.Position), torpedo.Previous, Map.Nearest(torpedo.Previous, torpedo.Position)) >= 8) continue;
                    eventBudget = 256; TriggerEvent(mine.Id);
                }
            }
            if (torpedo.Life > 0 && Map.DepthAt(torpedo.Position.X, torpedo.Position.Y) == 3)
            {
                torpedo.Life = 0; State.Effects.Add(new(torpedo.Position));
                if (State.DestructibleTerrain && Map.DestroyAt(torpedo.Position) is TerrainEdit edit)
                {
                    State.TerrainEdits.RemoveAll(e => e.Column == edit.Column && e.Row == edit.Row);
                    State.TerrainEdits.Add(edit); Tell("地形已被鱼雷炸开，形成浅水航道。");
                }
            }
        }
        State.Torpedoes.RemoveAll(t => t.Life <= 0);
        AdvanceEffects(State.Effects, dt, 1024);
        AdvanceEffects(State.Wakes, dt, MaximumWakes);
        bool supply = false;
        for (int i = 1; i < State.Vessels.Count; i++)
        {
            var v = State.Vessels[i];
            if (v.Active && v.Type == 14 && v.Health > 0 && Map.Distance(v.Position, Player.Position) < 28) { supply = true; break; }
        }
        if (supply && (State.Ammunition < FrontCapacity || State.RearAmmunition < RearCapacity)) { Refill(); Tell("靠近补给点，前后发射管装填完毕。"); }
        UpdateAirRaids(dt); ProcessMissionEvents(dt);
        if (!NoticePaused && !State.Completed && !State.Failed) UpdateDynamicEncounters(dt, realDt);
    }

    private void Move(Vessel vessel, double dt)
    {
        var direction = vessel.Id == 0 ? PreciseDirection(vessel.Heading) : Direction(vessel.Heading);
        // a.i(byte): 8-bit speed * integer sine * milliseconds / 368640.
        // The previous /1.44 approximation slowed every boat and its lead.
        var next = new WorldPoint(Map.BoundX(vessel.Position.X + direction.X * vessel.Speed * dt * LegacySpeedScale),
            Math.Clamp(vessel.Position.Y + direction.Y * vessel.Speed * dt * LegacySpeedScale, 0, Map.Height - 1));
        if (vessel.Id != 0)
        {
            int speed = (int)(vessel.Speed * 256), heading = (int)vessel.Heading;
            long dx = (long)speed * LegacyMath.Sin(heading + 90) * nativeAiMilliseconds / 368640;
            long dy = (long)speed * LegacyMath.Sin(heading) * nativeAiMilliseconds / 368640;
            next = new(Map.BoundX(((long)(vessel.Position.X * 256) + dx) / 256d),
                Math.Clamp(((long)(vessel.Position.Y * 256) + dy) / 256d, 0, Map.Height - 1));
        }
        double bow = HullHalfLength(vessel);
        if (vessel.Id != 0 && (!Map.WrapX && (next.X <= 0 || next.X >= Map.Width - 1) || next.Y <= 0 || next.Y >= Map.Height - 1))
        { vessel.Position = next; ParkPersistentShip(vessel); return; }
        int depth = Map.DepthAt(next.X + direction.X * bow, next.Y + direction.Y * bow);
        if (vessel.Id == 0 && !State.GodMode && depth < 3 && (State.Depth == Depth.Deep && depth > 0 || State.Depth == Depth.Periscope && depth > 1))
        {
            State.ForcedSurfaceFlashSeconds = 1.2;
            if (State.PreventAutomaticSurface)
            {
                vessel.Speed = 0; State.Throttle = 0; CancelNavigation(); Tell("前方水深不足，已停车并保持潜深。"); return;
            }
            CommitDepth(depth == 1 ? Depth.Periscope : Depth.Surface); State.AttackMode = false; State.AimOffset = 0;
            Tell(State.Depth == Depth.Surface ? "水深不足，被迫上浮至水面！" : "水深不足，被迫上浮至潜望深度！");
        }
        if (depth != 3) vessel.Position = next;
        else
        {
            if (Map.DepthAt(next.X + direction.X * (bow + 12), next.Y + direction.Y * (bow + 12)) == 3)
            {
                double maximum = vessel.Id == 0 ? State.Submarine.MaximumSpeed : OriginalTables.Speed[OriginalTables.TypeMap[vessel.Type]];
                int force = (int)(vessel.OrderedSpeed * 4), divisor = Math.Max(1, (int)maximum);
                int damage = (force + force % divisor) / divisor;
                if (damage > 0) Damage(vessel, damage, false);
                vessel.Speed = vessel.OrderedSpeed = 0;
                if (vessel.Id == 0) { State.Throttle = 0; CancelNavigation(); }
            }
            else vessel.Position = next;
        }
    }

    public bool Visible(Vessel vessel) => vessel.Active && (vessel.Id == 0 || vessel.Friendly || Map.Distance(vessel.Position, Player.Position) < 176);
    public string VesselName(int type) => Content.Chinese[type switch
    {
        < 3 => 31 - type,
        14 => 122,
        _ => OriginalTables.VesselNameIds[OriginalTables.TypeMap[type] - 3]
    }];
    public long CurrentScore
    {
        get
        {
            long score = State.TonnageSunk + (State.ShipsSunk > 0 ? (State.MissionIndex >= 3 ? State.MissionIndex - 1 : 1) * 500 : 0);
            return score + score * State.BonusPercent / 100;
        }
    }
    public int ExpectedMedal => State.Failed ? -1 : State.Completed ? State.PendingMedal : PredictMedal(CurrentScore);
    private int PredictMedal(long score)
    {
        int award = -1;
        for (int tier = 0; tier < 4; tier++)
            if ((State.Career.MedalLimitUnlocked || State.Career.Medals.All(n => n >= 3) || State.Career.Medals[tier] < 3) && State.Career.Medals[tier] < int.MaxValue && (score >= (tier + 1) * 20000 ||
                State.Career.TotalScore < (tier + 1) * 60000 && State.Career.TotalScore + score >= (tier + 1) * 60000)) award = tier;
        return award;
    }
    private void Refill() { State.Ammunition = FrontCapacity; State.RearAmmunition = RearCapacity; State.ReloadSeconds = 0; }
    private void MaintainInfiniteAmmunition()
    {
        if (!State.GodMode) return;
        State.Ammunition = FrontCapacity; State.RearAmmunition = RearCapacity;
    }
    public void PresentNotice(string text, NoticeAction action = NoticeAction.None, bool allowRepeat = false)
    {
        if (string.IsNullOrWhiteSpace(text) || State.Notices.Count >= 500 ||
            !allowRepeat && State.Notices.Any(n => n.Text == text && n.Action == action)) return;
        State.Notices.Add(new(text, action)); Tell(text);
    }
    private MissionNotice DismissNotice(bool accepted = true)
    {
        var notice = State.Notices[0];
        NoticeAnswered?.Invoke(notice, accepted);
        State.Notices.RemoveAt(0);
        State.NoticeRemaining = 3;
        return notice;
    }
    public void AdvancePresentation(double realSeconds)
    {
        if (!double.IsFinite(realSeconds) || realSeconds < 0) throw new ArgumentOutOfRangeException(nameof(realSeconds));
        State.ForcedSurfaceFlashSeconds = Math.Max(0, State.ForcedSurfaceFlashSeconds - Math.Max(0, realSeconds));
        if (State.Notices.Count == 0 || State.NoticeMode != NoticeMode.Timed) return;
        State.NoticeRemaining -= Math.Max(0, realSeconds);
        if (State.NoticeRemaining <= 0) DismissNotice();
    }
    public void ApplyConfiguration(SubmarineParameters parameters, TubeLayout automatic, TubeLayout manual, int frontLoaded, int rearLoaded, double health)
    {
        var active = State.Realistic ? manual : automatic;
        if (!parameters.Valid() || !SubmarineParameters.ValidTubes(automatic) || !SubmarineParameters.ValidTubes(manual) ||
            frontLoaded < 0 || frontLoaded > active.Front || rearLoaded < 0 || rearLoaded > active.Rear || !double.IsFinite(health) || health < 0 || health > parameters.MaximumHealth)
            throw new InvalidDataException("参数、装填数或血量超出允许范围。");
        State.Submarine = parameters; State.AutomaticTubes = automatic; State.ManualTubes = manual;
        State.Ammunition = frontLoaded; State.RearAmmunition = rearLoaded; Player.Health = health;
        MaintainInfiniteAmmunition();
    }
    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(State, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, path, true);
    }
    public void Load(string path) => Load(path, restoreBoatIdentity: true);

    private void Load(string path, bool restoreBoatIdentity)
    {
        var next = JsonSerializer.Deserialize<GameState>(File.ReadAllText(path)) ?? throw new InvalidDataException("空存档。");
        if (next.CustomMap != null && (string.IsNullOrWhiteSpace(next.CustomMissionName) || next.MissionIndex != 0))
            throw new InvalidDataException("区域底图只能用于独立自定义关卡。");
        var restoredMap = new LegacyMap(next.CustomMap ?? Content.ResourceBytes(31), next.CustomMap != null, next.WrapX);
        bool InLoadedMap(WorldPoint point) => FinitePoint(point, restoredMap);
        if (next.RegionalPlaces == null || next.RegionalPlaces.Length > RegionalPlace.MaximumCount ||
            next.RegionalPlaces.Length > 0 && !restoredMap.IsCustom ||
            next.RegionalPlaces.Any(p => p == null || !p.IsValid(restoredMap)))
            throw new InvalidDataException("区域地名数据无效。");
        bool rebuildLegacyEvents = next.Version == 1 && next.Events is { Count: 0 };
        if (next.CustomMissionName == null || next.CustomMissionName.Length > 200 || next.CustomMissionSourcePath == null || next.CustomMissionSourcePath.Length > 4096 || next.CustomBriefing == null || next.CustomBriefing.Length > 20000 ||
            next.CustomObjectiveText == null || next.CustomObjectiveText.Length > 20000 ||
            next.CustomRoutes == null || next.CustomRoutes.Count > Content.Missions.Count || next.CustomRoutes.Any(pair =>
                pair.Key < 0 || pair.Key >= Content.Missions.Count || pair.Value == null || pair.Value.Length > 1200 ||
                pair.Value.Any(route => route == null || route.Length is < 1 or > 1000 || route.Any(point => !InLoadedMap(point)))))
            throw new InvalidDataException("自定义关卡数据无效。");
        ValidateFleetWaveSettings(next);
        if (next.RegionalHunt is RegionalHuntSettings hunt &&
            (!restoredMap.IsCustom || !InLoadedMap(hunt.OriginalOrigin) ||
             hunt.OriginalOrigin.X + Content.Map.Width > restoredMap.Width ||
             hunt.OriginalOrigin.Y + Content.Map.Height > restoredMap.Height ||
             !next.CustomRoutes.TryGetValue(0, out var regionalRoutes) ||
             hunt.NorthwestRoute < 0 || hunt.NorthwestRoute >= regionalRoutes.Length ||
             hunt.SoutheastRoute < 0 || hunt.SoutheastRoute >= regionalRoutes.Length))
            throw new InvalidDataException("区域自由猎杀航线无效。");
        if (next.Version is 1 or 2 && next.Vessels != null)
            foreach (var ship in next.Vessels.Where(v => v.Id != 0))
            {
                if (ship.Route >= 0) { ship.RouteFlags = (int)Math.Clamp(ship.RouteSpeed, 0, 255); ship.RouteSpeed = 2; }
                ship.Anchored = !ship.Dynamic && ship.Route < 0 && ship.Formation == 0 && ship.MoveTarget == null;
                if (ship.Dynamic && ship.MoveTarget != null && ship.Behavior == 0) ship.Behavior = 10;
                else if (ship.Dynamic && !ship.Friendly && ship.Behavior == 0) ship.Behavior = 1;
            }
        if (next.Version is not (1 or 2 or 3 or 4) || next.MissionIndex < 0 || next.MissionIndex >= Content.Missions.Count ||
            next.Vessels == null || next.Vessels.Count is < 1 or > 4096 || next.Vessels[0].Id != 0 || next.Vessels[0].Type is < 0 or > 2 ||
            next.Vessels.Select(v => v.Id).Distinct().Count() != next.Vessels.Count ||
            next.Vessels.Any(v => v.Type is < 0 or > 14 || !InLoadedMap(v.Position) || !double.IsFinite(v.Heading) ||
                !double.IsFinite(v.Health) || v.Health < 0 || !double.IsFinite(v.SinkingRemaining) || v.SinkingRemaining is < 0 or > 5 || !double.IsFinite(v.Speed) || Math.Abs(v.Speed) > 10000 || !double.IsFinite(v.OrderedSpeed) || Math.Abs(v.OrderedSpeed) > 10000 ||
                !double.IsFinite(v.RouteSpeed) || v.Waypoint < 0 || v.RouteSource < 0 || v.RouteSource >= Content.Missions.Count || v.Route < -1 || v.Route >= (next.CustomRoutes.TryGetValue(v.RouteSource, out var customRoutes) ? customRoutes.Length : Content.Missions[Math.Clamp(v.RouteSource, 0, Content.Missions.Count - 1)].Routes.Length) ||
                v.RegionalCourse == null || v.RegionalCourse.Count > 1000 || v.RegionalCourse.Any(point => !InLoadedMap(point)) ||
                v.BehaviorStack == null || v.BehaviorStack.Count > 8 || v.BehaviorStack.Any(b => b is < 0 or > 13) || v.Behavior is < 0 or > 13 ||
                !double.IsFinite(v.PreviousGoalDistance) ||
                !double.IsFinite(v.BombingRunSeconds) || !double.IsFinite(v.BombCooldown) || !double.IsFinite(v.AircraftCooldown)) ||
            next.Submarine == null || !next.Submarine.Valid() || !SubmarineParameters.ValidTubes(next.AutomaticTubes) || !SubmarineParameters.ValidTubes(next.ManualTubes) ||
            next.Throttle is < 0 or > 4 || !Enum.IsDefined(next.Depth) ||
            next.MusicVolume is < 0 or > 100 ||
            next.PendingDepth is Depth pending && !Enum.IsDefined(pending) || !Enum.IsDefined(next.InstrumentDepthFrom) || !Enum.IsDefined(next.InstrumentDepthTo) ||
            !double.IsFinite(next.DepthChangeSeconds) || !double.IsFinite(next.DepthAnimationSeconds) ||
            next.BoatId == null || next.BoatId.Length > 80 || next.BoatName == null || next.BoatName.Length > 80 ||
            next.Ammunition is < 0 or > 4096 || next.RearAmmunition is < 0 or > 4096 ||
            next.NextMissionIndex < 0 || next.NextMissionIndex >= Content.Missions.Count ||
            !double.IsFinite(next.AimOffset) || !double.IsFinite(next.Seconds) || next.Seconds < 0 ||
            !double.IsFinite(next.ReloadSeconds) || next.ReloadSeconds < 0 ||
            next.TargetHeading is double heading && !double.IsFinite(heading) ||
            next.TimeScale is not (1 or 2 or 4 or 8) || next.Torpedoes == null || next.Torpedoes.Count > MaximumTorpedoes ||
            next.Torpedoes.Any(t => !FiniteCoordinate(t.Position) || !FiniteCoordinate(t.Previous) || !double.IsFinite(t.Heading) || !double.IsFinite(t.Life) || !double.IsFinite(t.Speed) || t.Speed <= 0 || !double.IsFinite(t.WakeClock)) ||
            next.Effects == null || next.Effects.Count > 1024 || next.Effects.Any(e => !ValidEffect(e)) ||
            next.Wakes == null || next.Wakes.Count > MaximumWakes || next.Wakes.Any(e => !ValidEffect(e)) ||
            next.TerrainEdits == null || next.TerrainEdits.Count > 5000 || next.Log == null || next.Log.Count > 200 ||
            !Enum.IsDefined(next.NoticeMode) || next.Notices == null || next.Notices.Count > 500 || next.Notices.Any(n => n == null || n.Text == null || !Enum.IsDefined(n.Action)) || !double.IsFinite(next.NoticeRemaining) ||
            !Enum.IsDefined(next.NavigationMode) || next.NavigationPath == null || next.NavigationPath.Count > 30000 || next.NavigationPath.Any(p => !InLoadedMap(p)) ||
            next.NavigationTarget is WorldPoint destination && !InLoadedMap(destination) || next.Career == null || next.Career.CompletedMissions == null || next.Career.Medals == null || next.Career.Medals.Length != 4 ||
            next.PendingNews is < 0 or > 4 || next.PendingPromotion is < 0 or > 3 || next.PendingPromotion > next.Career.Rank || next.PendingMedal is < -1 or > 3 || next.Career.News == null || next.Career.News.Count > 100 || next.Career.News.Any(n => n is < 0 or > 14) || next.Career.Stage is < 0 or > 14 || next.Career.Rank is < 0 or > 3 || (next.Career.Medals.Any(n => n < 0) || next.Career.Medals.Any(n => n > 3) && !next.Career.MedalLimitUnlocked && !next.Career.Medals.All(n => n >= 3)) ||
            next.Events == null || next.Events.Count > 2000 || next.Events.Any(e => !ValidEvent(e)) || next.Events.Select(e => e.Id).Distinct().Count() != next.Events.Count ||
            next.EnemyLastContact is WorldPoint last && !FiniteCoordinate(last) ||
            next.ReferenceCenter is WorldPoint reference && !InLoadedMap(reference) ||
            next.AirRaids == null || next.AirRaids.Count > 100 || next.AirRaids.Any(p => !FiniteCoordinate(p.Position) || !double.IsFinite(p.Heading) || !double.IsFinite(p.Remaining) || p.Velocity is WorldPoint velocity && !FiniteCoordinate(velocity)) ||
            next.Bombs == null || next.Bombs.Count > 1000 || next.Bombs.Any(b => !FiniteCoordinate(b.Position) || !double.IsFinite(b.Seconds)) ||
            next.Shells == null || next.Shells.Count > 1000 || next.Shells.Any(s => !InLoadedMap(s.Position) || !double.IsFinite(s.Seconds)) ||
            !double.IsFinite(next.RadioTaskClock) || !double.IsFinite(next.ReinforcementClock) || !double.IsFinite(next.ForcedSurfaceFlashSeconds) ||
            next.Smoke == null || next.Smoke.Count > 2048 || next.Bubbles == null || next.Bubbles.Count > 20 ||
            next.ScopeImpacts == null || next.ScopeImpacts.Count > 2 || next.ScopeImpacts.Any(e => e == null || !double.IsFinite(e.Bearing) || !double.IsFinite(e.Age) || e.Age is < 0 or > 1 || e.Animation is < 10 or > 13) ||
            next.ScopeWaves == null || next.ScopeWaves.Count > 100 || next.ScopeWaves.Any(e => !ValidEffect(e)) || !double.IsFinite(next.ScopeWaveClock) ||
            !double.IsFinite(next.ParticleRemainder) || !double.IsFinite(next.SurfaceWakeClock) || !double.IsFinite(next.AiMillisecondRemainder) || next.AiMillisecondRemainder is < 0 or >= 1 ||
            next.RadioTask is RadioTask task && (!InLoadedMap(task.Position) || !double.IsFinite(task.Remaining) || task.MineIds == null))
            throw new InvalidDataException("存档格式或状态无效。");
        foreach (var edit in next.TerrainEdits) restoredMap.Apply(edit);
        if (next.RegionalHunt != null)
            foreach (var item in next.Events.Where(e => e.Definition.Type == 3 && e.Definition.Shape == 1))
            {
                int radius = Math.Max(item.Definition.Width, item.Definition.Height);
                item.Definition = item.Definition with { Shape = 0, Width = radius, Height = radius };
            }
        if (next.Version < 4 && next.ReinforcementChance > 0 && next.Events.All(e => e.Definition.Type != 10 || !e.Enabled))
        {
            // Earlier ports treated a persistent spawn controller as a
            // one-shot event. Reattach the last recorded controller.
            var controller = next.Events.LastOrDefault(e => e.Exists && e.Definition.Type == 10 && e.Definition.Parameters.FirstOrDefault() == next.ReinforcementChance);
            if (controller != null) controller.Enabled = true;
        }
        StopPlanning();
        next.Version = 4; Map = restoredMap;
        if (next.Career.Medals.All(n => n >= 3)) next.Career.MedalLimitUnlocked = true;
        next.RenderEngine = State.RenderEngine;
        State = next; EnsureImplicitRadioEvents();
        if (restoreBoatIdentity) RestoreBoatIdentity();
        MaintainInfiniteAmmunition(); Tell("已读取航行存档。");
        if (!rebuildLegacyEvents && State.CustomMissionName.Length == 0 && !State.LegacyCarrierRepairApplied) RestoreOverwrittenCarrier();
        State.LegacyCarrierRepairApplied = true;
        FixRexDepartureRegion();
        if (State.RadioTask == null) State.Events.RemoveAll(e => e.RadioGenerated);
        foreach (var ship in State.Vessels.Where(v => v.Active && v.Friendly && v.RadioGenerated && State.RadioTask?.ShipId != v.Id))
        {
            if (ship.Parked) OrderVesselMove(ship, NativeHarbour(ship));
            ship.RetireWhenOffscreen = true;
        }
        foreach (var field in State.Events.Where(e => e.Definition.Type == 4))
            if (State.Events.Any(e => e.SourceMinefieldId == field.Id)) field.Generated = true;
        if (rebuildLegacyEvents)
        {
            // Version 1 did not persist an event VM. Recover its current
            // mission definitions and preserve the vessel snapshot where
            // possible; missing historical trigger state cannot be inferred.
            var snapshots = State.Vessels.Skip(1).ToDictionary(v => v.Id);
            int front = State.Ammunition, rear = State.RearAmmunition;
            InitializeMissionObjects();
            foreach (var ship in State.Vessels.Skip(1))
                if (snapshots.TryGetValue(ship.Id, out var saved) && saved.Type == ship.Type)
                {
                    ship.Position = saved.Position; ship.Heading = saved.Heading; ship.Speed = saved.Speed;
                    ship.Health = saved.Health; ship.Active = saved.Active;
                }
            State.Ammunition = Math.Min(front, FrontCapacity); State.RearAmmunition = Math.Min(rear, RearCapacity); MaintainInfiniteAmmunition();
            PresentNotice("此旧存档未记录任务事件进度。已恢复该关初始事件，并尽量保留舰船现场；此前触发状态无法从旧文件还原。");
        }
    }
    private bool FinitePoint(WorldPoint p) => FinitePoint(p, Map);
    private static bool FinitePoint(WorldPoint p, LegacyMap map) => double.IsFinite(p.X) && double.IsFinite(p.Y) && p.X >= 0 && p.Y >= 0 && p.X <= map.Width && p.Y <= map.Height;
    private static bool FiniteCoordinate(WorldPoint p) => double.IsFinite(p.X) && double.IsFinite(p.Y) && Math.Abs(p.X) < 1000000 && Math.Abs(p.Y) < 1000000;
    private bool ValidEvent(RuntimeEvent e) => e != null && e.Definition != null && e.Id >= 0 && FiniteCoordinate(e.Definition.Position) && e.Definition.Type is >= 0 and <= 19 &&
        e.DeleteLinks != null && e.DeleteLinks.Length <= 100 && e.DeleteLinks.All(id => id >= 0) &&
        e.CustomText != null && e.CustomText.Length <= 20000 &&
        e.DepartedActors != null && e.DepartedActors.Count <= 4096 &&
        e.Definition.Links != null && e.Links != null && e.Links.Length == 3 && e.Links.All(link => link != null && link.Length <= 100 && link.All(id => id >= 0)) &&
        e.Definition.Parameters != null && double.IsFinite(e.Cooldown);
    private bool ValidEffect(Effect e) => FiniteCoordinate(e.Position) && double.IsFinite(e.Age) && double.IsFinite(e.Duration) && e.Duration > 0 && e.Animation >= 0 && e.Animation < Content.Animations.Length && e.Repeats is >= 0 and <= 16;
    public static void AdvanceEffects(List<Effect> effects, double dt, int limit)
    {
        int count = 0;
        for (int i = 0; i < effects.Count; i++)
        {
            var effect = effects[i] with { Age = effects[i].Age + dt };
            if (effect.Age >= effect.Duration && effect.Repeats > 0) effect = effect with { Age = 0, Repeats = effect.Repeats - 1 };
            if (effect.Age < effect.Duration) effects[count++] = effect;
        }
        if (count < effects.Count) effects.RemoveRange(count, effects.Count - count);
        if (effects.Count > limit) effects.RemoveRange(0, effects.Count - limit);
    }
    public void Tell(string text)
    {
        State.Log.Add($"{TimeSpan.FromSeconds(State.Seconds):hh\\:mm\\:ss}  {text}");
        if (State.Log.Count > 200) State.Log.RemoveAt(0);
        Message?.Invoke(text);
    }
    public static double Normalize(double angle) => (angle % 360 + 360) % 360;
    public static double SignedAngle(double angle) { double n = Normalize(angle); return n > 180 ? n - 360 : n; }
    public static WorldPoint Direction(double angle) => LegacyMath.Direction(angle);
    public static WorldPoint PreciseDirection(double angle) => new(Math.Cos(angle * Math.PI / 180), Math.Sin(angle * Math.PI / 180));
    public static double PreciseBearing(WorldPoint from, WorldPoint to) => Normalize(Math.Atan2(to.Y - from.Y, to.X - from.X) * 180 / Math.PI);
    public static double Bearing(WorldPoint from, WorldPoint to) => LegacyMath.Bearing(from, to);
    private static double DistanceToSegment(WorldPoint p, WorldPoint a, WorldPoint b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, squared = dx * dx + dy * dy;
        double t = squared == 0 ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / squared, 0, 1);
        return p.Distance(new(a.X + t * dx, a.Y + t * dy));
    }
}

public sealed class CheatKeys
{
    private string digits = "";
    public GameCommand? Push(int digit)
    {
        if (digit is < 0 or > 9) return null;
        digits = (digits + digit); if (digits.Length > 16) digits = digits[^16..];
        if (digits.EndsWith("226666668")) return new(CommandKind.GodMode);
        if (digits.EndsWith("2288777744")) return new(CommandKind.DestructibleTerrain);
        if (digits.EndsWith("23338")) return new(CommandKind.Fail);
        if (digits.Length >= 11 && digits[^11..^2] == "344488833") return new(CommandKind.Complete, int.Parse(digits[^2..]));
        return null;
    }
}

public sealed partial class Camera
{
    public static IReadOnlyList<double> ZoomLevels { get; } = Array.AsReadOnly(new[] { .5, 1, 2, 4, 8 });
    public WorldPoint Center { get; set; }
    public double Zoom { get; private set; } = 2;
    public double Width { get; set; }
    public double Height { get; set; }
    public void ClampToWorld(double worldWidth, double worldHeight)
    {
        if (IsFit) Zoom = FitZoom(worldWidth, worldHeight, Wrapping);
        double halfX = Width / Zoom / 2, halfY = Height / Zoom / .75 / 2;
        // Full view is a scale, not a lock on the camera. Keep the focus on the chart.
        double Limit(double value, double half, double length) =>
            Wrapping && (IsFit || half * 2 >= length) ? Math.Clamp(value, 0, length) :
            half * 2 >= length ? length / 2 : Math.Clamp(value, half, length - half);
        Center = new(Wrapping ? wrapMap!.NormalizeX(Center.X) : Limit(Center.X, halfX, worldWidth),
            Limit(Center.Y, halfY, worldHeight));
    }
    public WorldPoint WorldToScreen(WorldPoint point) => Project(Wrapping ? wrapMap!.Nearest(Center, point) : point);
    public WorldPoint Project(WorldPoint point) => new(Width / 2 + (point.X - Center.X) * Zoom, Height / 2 + (point.Y - Center.Y) * Zoom * .75);
    public WorldPoint ScreenToWorld(WorldPoint point) => new(Center.X + (point.X - Width / 2) / Zoom, Center.Y + (point.Y - Height / 2) / (Zoom * .75));
    public void SetZoom(double zoom, WorldPoint anchor)
    {
        if (!ScaleSteps.Contains(zoom)) throw new ArgumentOutOfRangeException(nameof(zoom));
        IsFit = false;
        var before = ScreenToWorld(anchor); Zoom = zoom; var after = ScreenToWorld(anchor);
        Center = new(Center.X + before.X - after.X, Center.Y + before.Y - after.Y);
    }
    public WorldPoint FollowTarget(Simulation game)
    {
        var player = game.Player.Position;
        var enemy = game.State.Vessels.Skip(1).Where(v => v.Health > 0 && !v.Friendly && game.InOriginalEncounterRange(v))
            .OrderBy(v => game.Map.Distance(v.Position, player)).FirstOrDefault();
        if (enemy == null) return player;
        double x = game.Map.DeltaX(enemy.Position.X - player.X) / 2, y = (enemy.Position.Y - player.Y) / 2;
        // a.z(): choose the player/nearest-enemy midpoint only when its
        // projected offset fits the 44px camera budget. Adapt that budget to
        // the PC viewport rather than hard-coding the original 176px window.
        double budget = Math.Max(0, Math.Min(Width, Height) / Zoom / 4);
        return x * x + y * y * .75 * .75 < budget * budget ? new(player.X + x, player.Y + y) : player;
    }
    public void UpdateFollow(Simulation game, double seconds, bool snap = false)
    {
        var target = FollowTarget(game);
        double x = game.Map.DeltaX(target.X - Center.X), y = (target.Y - Center.Y) * .75;
        double distance = Math.Sqrt(x * x + y * y);
        double step = Math.Min(distance, Math.Max(0, seconds) * game.State.Submarine.MaximumSpeed * 1000 / 512d);
        if (snap || distance < 2) Center = target;
        else if (distance > 0) Center = new(Center.X + x / distance * step, Center.Y + y / distance * step / .75);
        Constrain(game.Map);
    }
}




