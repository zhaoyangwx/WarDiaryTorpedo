using System.Text.Json;

namespace Torpedo.Core;

// Single-file custom chart. Terrain is the existing packed .dat payload.
public sealed record RegionalChart(int Version, byte[] Terrain, RegionalPlace[] Places, bool WrapX = false)
{
    public const string Filter = "海图 (*.chart;*.dat;*.places.json)|*.chart;*.dat;*.places.json|单文件海图 (*.chart)|*.chart";
    private const int MaxBytes = 32 * 1024 * 1024;

    public static RegionalChart Load(string path)
    {
        const string suffix = ".places.json";
        if (path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            path = path[..^suffix.Length] + ".dat";
        RegionalChart chart;
        if (Path.GetExtension(path).Equals(".dat", StringComparison.OrdinalIgnoreCase))
        {
            if (new FileInfo(path).Length > LegacyMap.MaxCustomFileBytes)
                throw new InvalidDataException("地形文件过大。");
            var companion = Path.ChangeExtension(path, suffix);
            chart = new(1, File.ReadAllBytes(path), File.Exists(companion) ? Read<RegionalPlace[]>(companion) : []);
        }
        else chart = Read<RegionalChart>(path);
        chart.Validate();
        return chart;
    }

    public static RegionalPlace[] ImportPlaces(string path, byte[] terrain)
    {
        var chart = new RegionalChart(1, terrain, Read<RegionalPlace[]>(path));
        chart.Validate();
        return chart.Places;
    }

    private static T Read<T>(string path) where T : class
    {
        using var input = File.OpenRead(path);
        if (input.Length > MaxBytes) throw new InvalidDataException("海图文件过大。");
        return JsonSerializer.Deserialize<T>(input) ?? throw new InvalidDataException("海图数据为空。");
    }

    private void Validate()
    {
        if (Version != 1 || Terrain is not { Length: >= 3 and <= LegacyMap.MaxCustomFileBytes } ||
            Places == null || Places.Length > RegionalPlace.MaximumCount)
            throw new InvalidDataException("海图版本、地形或地点数量无效。");
        var map = new LegacyMap(Terrain, true);
        if (Places.Any(p => p == null || !p.IsValid(map)))
            throw new InvalidDataException("海图含无效的地点或图块。");
    }

    public void Save(string path)
    {
        Validate();
        if (!path.EndsWith(".chart", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请使用 .chart 扩展名。");
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(output, this);
                if (output.Length > MaxBytes) throw new InvalidDataException("海图文件过大。");
            }
            File.Move(temporary, path, true);
        }
        finally { File.Delete(temporary); }
    }
}
