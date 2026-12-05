using System.Text.Json;

namespace Torpedo.Core;

public sealed class Preferences
{
    public string Language { get; set; } = "简体中文";
    public bool Music { get; set; } = true;
    public int Volume { get; set; } = 60;
    public bool SystemMidi { get; set; } = true;
    public bool ManualAim { get; set; }
    public bool GodMode { get; set; }
    public NoticeMode NoticeMode { get; set; }
    public NavigationMode NavigationMode { get; set; }
    public bool PreventSurface { get; set; }
    public bool AutoFast { get; set; } = true;
}
public sealed partial class Simulation
{
    public void LoadPreferences(string path)
    {
        if (!File.Exists(path)) return;
        var p = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path)) ?? throw new InvalidDataException("设置无效。");
        if (!Content.Languages.ContainsKey(p.Language) || p.Volume is < 0 or > 100 || !Enum.IsDefined(p.NoticeMode) || !Enum.IsDefined(p.NavigationMode))
            throw new InvalidDataException("设置无效。");
        Content.SelectLanguage(p.Language); State.MusicEnabled = p.Music; State.MusicVolume = p.Volume; State.SystemMidi = p.SystemMidi;
        Execute(new(CommandKind.SetAimMode, p.ManualAim ? 1 : 0)); State.NoticeMode = p.NoticeMode; State.NavigationMode = p.NavigationMode;
        State.PreventAutomaticSurface = p.PreventSurface; State.AutoFastForward = p.AutoFast;
        State.GodMode = p.GodMode; MaintainInfiniteAmmunition();
    }
    public void SavePreferences(string path)
    {
        var p = new Preferences { Language = Content.Language, Music = State.MusicEnabled, Volume = State.MusicVolume, SystemMidi = State.SystemMidi,
            ManualAim = State.Realistic, GodMode = State.GodMode, NoticeMode = State.NoticeMode, NavigationMode = State.NavigationMode,
            PreventSurface = State.PreventAutomaticSurface, AutoFast = State.AutoFastForward };
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(p, new JsonSerializerOptions { WriteIndented = true })); File.Move(path + ".tmp", path, true);
    }
}

