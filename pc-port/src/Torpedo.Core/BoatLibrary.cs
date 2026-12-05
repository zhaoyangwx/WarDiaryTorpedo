using System.Text.Json;

namespace Torpedo.Core;

public sealed class BoatProfile
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Hull { get; set; }
    public SubmarineParameters Parameters { get; set; } = new();
    public TubeLayout AutomaticTubes { get; set; } = new();
    public TubeLayout ManualTubes { get; set; } = new();
    public bool Original => Id is "original-0" or "original-1" or "original-2";
    public override string ToString() => Name;
    public BoatProfile Copy() => JsonSerializer.Deserialize<BoatProfile>(JsonSerializer.Serialize(this))!;
    public bool Valid() => !string.IsNullOrWhiteSpace(Id) && Id.Length <= 80 && !string.IsNullOrWhiteSpace(Name) && Name.Length <= 80 &&
        Hull is >= 0 and <= 2 && Parameters != null && Parameters.Valid() && SubmarineParameters.ValidTubes(AutomaticTubes) && SubmarineParameters.ValidTubes(ManualTubes);
}
public sealed class BoatLibrary
{
    public int Version { get; set; } = 1;
    public string SelectedId { get; set; } = "original-0";
    public List<BoatProfile> Profiles { get; set; } = [];
    public static BoatLibrary Create(LegacyContent content) => new()
    {
        Profiles = Enumerable.Range(0, 3).Select(i => new BoatProfile
        {
            Id = "original-" + i, Name = content.Chinese[31 - i], Hull = i, Parameters = SubmarineParameters.Original(i),
            AutomaticTubes = new(OriginalTables.ArcadeTubes[i], OriginalTables.RearTubes[i]),
            ManualTubes = new(OriginalTables.FrontTubes[i], OriginalTables.RearTubes[i])
        }).ToList()
    };
}

public sealed partial class Simulation
{
    public BoatLibrary Boats { get; private set; } = new();
    private string? boatLibraryPath;
    public string PlayerName => string.IsNullOrWhiteSpace(State.BoatName) ? VesselName(Player.Type) : State.BoatName;
    public void InitializeBoatLibrary(string path)
    {
        var library = File.Exists(path) ? JsonSerializer.Deserialize<BoatLibrary>(File.ReadAllText(path)) : BoatLibrary.Create(Content);
        if (library == null || library.Version != 1 || library.Profiles == null || library.Profiles.Count is < 3 or > 256 ||
            library.Profiles.Any(p => p == null || !p.Valid()) || library.Profiles.Select(p => p.Id).Distinct().Count() != library.Profiles.Count ||
            Enumerable.Range(0, 3).Any(i => library.Profiles.All(p => p.Id != "original-" + i)))
            throw new InvalidDataException("船型库格式无效。");
        Boats = library; boatLibraryPath = path;
        SelectBoatProfile(Boats.Profiles.Any(p => p.Id == library.SelectedId) ? library.SelectedId : "original-0");
    }
    private void PersistBoatLibrary()
    {
        if (boatLibraryPath == null) return;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(boatLibraryPath))!);
        File.WriteAllText(boatLibraryPath + ".tmp", JsonSerializer.Serialize(Boats, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(boatLibraryPath + ".tmp", boatLibraryPath, true);
    }
    public void SelectBoatProfile(string id)
    {
        var profile = Boats.Profiles.FirstOrDefault(p => p.Id == id) ?? throw new ArgumentException("船型不存在。");
        Player.Type = profile.Hull; State.BoatId = id; State.BoatName = profile.Name;
        State.Submarine = profile.Copy().Parameters; State.AutomaticTubes = profile.AutomaticTubes; State.ManualTubes = profile.ManualTubes;
        Player.Health = State.Submarine.MaximumHealth; Refill();
        Boats.SelectedId = id; PersistBoatLibrary();
    }
    public void SaveBoatProfile(BoatProfile profile)
    {
        if (!profile.Valid()) throw new ArgumentException("船名、船体或参数无效。");
        int index = Boats.Profiles.FindIndex(p => p.Id == profile.Id);
        if (index < 0)
        {
            if (Boats.Profiles.Count >= 256) throw new ArgumentException("船型数量已达上限。");
            Boats.Profiles.Add(profile.Copy());
        }
        else Boats.Profiles[index] = profile.Copy();
        if (State.BoatId == profile.Id)
        {
            Player.Type = profile.Hull; State.BoatName = profile.Name; State.Submarine = profile.Copy().Parameters;
            State.AutomaticTubes = profile.AutomaticTubes; State.ManualTubes = profile.ManualTubes;
            Player.Health = Math.Min(Player.Health, profile.Parameters.MaximumHealth);
            State.Ammunition = Math.Min(State.Ammunition, FrontCapacity); State.RearAmmunition = Math.Min(State.RearAmmunition, RearCapacity);
            MaintainInfiniteAmmunition();
        }
        PersistBoatLibrary();
    }
    public void DeleteBoatProfile(string id)
    {
        var profile = Boats.Profiles.FirstOrDefault(p => p.Id == id) ?? throw new ArgumentException("船型不存在。");
        if (profile.Original) throw new ArgumentException("原版三种船型不能删除。");
        if (State.BoatId == id) SelectBoatProfile("original-0");
        Boats.Profiles.Remove(profile); PersistBoatLibrary();
    }
    private void RestoreBoatIdentity()
    {
        if (string.IsNullOrWhiteSpace(State.BoatName)) State.BoatId = "original-" + Player.Type;
        var profile = Boats.Profiles.FirstOrDefault(p => p.Id == State.BoatId);
        if (profile == null)
        {
            profile = new BoatProfile { Id = string.IsNullOrWhiteSpace(State.BoatId) ? "custom-" + Guid.NewGuid().ToString("N") : State.BoatId,
                Name = string.IsNullOrWhiteSpace(State.BoatName) ? VesselName(Player.Type) : State.BoatName, Hull = Player.Type,
                Parameters = State.Submarine, AutomaticTubes = State.AutomaticTubes, ManualTubes = State.ManualTubes };
            SaveBoatProfile(profile); State.BoatId = profile.Id;
        }
        State.BoatName = profile.Name; Boats.SelectedId = profile.Id; PersistBoatLibrary();
    }
}
