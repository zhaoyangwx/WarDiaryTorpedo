namespace Torpedo.Core;

public sealed partial class Simulation
{
    public void RestartCurrentMission()
    {
        var previous = State;
        if (previous.CustomMissionName.Length == 0) { Start(previous.MissionIndex, previous.Realistic); return; }
        string source = previous.CustomMissionSourcePath;
        if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
            throw new IOException("自定义关卡初始文件已移动，请从出航作战重新打开该关卡；当前进度未重置。");
        StartCustomMission(source);
    }

    public void StartCustomMission(string source)
    {
        var previous = State; var previousMap = Map; int hull = Player.Type;
        try
        {
            Load(source, restoreBoatIdentity: false);
            if (State.CustomMissionName.Length == 0 || State.Completed || State.Failed)
                throw new InvalidDataException("该文件不是有效的自定义关卡初始场景，请重新选择；当前进度未重置。");
        }
        catch { State = previous; Map = previousMap; throw; }
        State.CustomMissionSourcePath = Path.GetFullPath(source); State.Career = previous.Career;
        State.Submarine = previous.Submarine; State.AutomaticTubes = previous.AutomaticTubes; State.ManualTubes = previous.ManualTubes;
        State.BoatId = previous.BoatId; State.BoatName = previous.BoatName; Player.Type = hull; Player.Health = State.Submarine.MaximumHealth;
        State.Realistic = previous.Realistic; State.GodMode = previous.GodMode; State.FireProtection = previous.FireProtection; State.NoticeMode = previous.NoticeMode;
        State.DestructibleTerrain = previous.DestructibleTerrain;
        State.NavigationMode = previous.NavigationMode; State.PreventAutomaticSurface = previous.PreventAutomaticSurface;
        State.AutoFastForward = previous.AutoFastForward; State.ShowDetectionRanges = previous.ShowDetectionRanges; State.ShowEventBoundaries = previous.ShowEventBoundaries; State.ShowHudOverlay = previous.ShowHudOverlay;
        State.MusicEnabled = previous.MusicEnabled; State.MusicVolume = previous.MusicVolume; State.SystemMidi = previous.SystemMidi;
        Refill(); State.InBattle = false;
    }
}
