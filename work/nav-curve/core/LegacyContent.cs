using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Torpedo.Core;

public sealed record Sprite(int Id, string File, int X, int Y, int Width, int Height, int AnchorX, int AnchorY);
public sealed record ResourceEntry(int Id, int Offset, string File, int Length);
public sealed record AssetHash(string Path, int Length, string Sha256);

/// <summary>Exact resource layout recovered from b.java; no converted image files.</summary>
public sealed class LegacyContent
{
    public string DirectoryPath { get; }
    public Dictionary<int, Sprite> Sprites { get; } = [];
    public ResourceEntry[] Resources { get; }
    public Dictionary<string, string[]> Languages { get; } = [];
    public LegacyMap Map { get; }
    public List<LegacyMission> Missions { get; } = [];
    public int[][] Animations { get; }
    public string Language { get; private set; } = "简体中文";
    public string[] Chinese => Languages[Language];
    public void SelectLanguage(string name)
    {
        if (!Languages.ContainsKey(name)) throw new ArgumentException("语言不存在。");
        Language = name;
        for (int i = 0; i < Missions.Count; i++)
            Missions[i] = Missions[i] with { Briefing = i == 0 ? Chinese[54] : i < 3 ? Chinese[41] : Chinese[OriginalTables.BriefingIds[i - 2]] };
    }

    public LegacyContent(string directory)
    {
        DirectoryPath = Path.GetFullPath(directory);
        var animations = new BigEndianReader(File.ReadAllBytes(AssetPath("g")));
        Animations = Enumerable.Range(0, 18).Select(_ => Enumerable.Range(0, animations.UInt16()).Select(_ => (int)animations.UInt16()).ToArray()).ToArray();
        animations.RequireEnd();
        var index = new BigEndianReader(File.ReadAllBytes(AssetPath("h")));
        Resources = Enumerable.Range(0, 48).Select(i => new ResourceEntry(i, index.Int32(), index.Utf(), index.Int32())).ToArray();
        index.RequireEnd();
        foreach (var entry in Resources.Where(e => e.Id is > 0 and < 23))
        {
            var reader = new BigEndianReader(ResourceBytes(entry.Id));
            int start = reader.UInt16(), end = reader.UInt16();
            if (end <= start || end > 907) throw new InvalidDataException("Invalid sprite range.");
            var regions = new List<int[]>();
            for (int id = start; id < end; id++) regions.Add(Enumerable.Range(0, 6).Select(_ => (int)reader.Int16()).ToArray());
            string image = Encoding.ASCII.GetString(reader.Bytes(8)).TrimEnd('\0');
            if (image.Length == 0) throw new InvalidDataException("Embedded images are not yet supported by this archive adapter.");
            _ = AssetPath(image);
            for (int id = start; id < end; id++)
            {
                var r = regions[id - start];
                if (r[0] < 0 || r[1] < 0 || r[2] < 1 || r[3] < 1) throw new InvalidDataException("Invalid sprite rectangle.");
                Sprites.Add(id, new(id, image, r[0], r[1], r[2], r[3], r[4], r[5]));
            }
        }
        // This localized JAR's h entry predates the final text length (47 bytes
        // shorter). Original b.java also streams l to EOF rather than slicing it.
        var strings = new BigEndianReader(File.ReadAllBytes(AssetPath(Resources[0].File)).AsSpan(Resources[0].Offset).ToArray());
        var languageIndex = Enumerable.Range(0, 6).Select(_ => (Name: strings.Utf(), Offset: strings.Int32())).ToArray();
        int textBase = strings.Position;
        foreach (var language in languageIndex)
        {
            strings.Position = checked(textBase + language.Offset);
            Languages.Add(language.Name, Enumerable.Range(0, 194).Select(_ => strings.Utf()).ToArray());
        }
        Map = new LegacyMap(ResourceBytes(31));
        for (int i = 0; i < OriginalTables.MissionResources.Length; i++)
        {
            int resource = OriginalTables.MissionResources[i];
            Missions.Add(LegacyMission.Parse(Resources[resource].File, ResourceBytes(resource), i,
                i == 0 ? Chinese[54] : i < 3 ? Chinese[41] + (i == 2 ? " · 街机" : " · 真实") : i - 2 < OriginalTables.BriefingIds.Length && OriginalTables.BriefingIds[i - 2] >= 0
                ? Chinese[OriginalTables.BriefingIds[i - 2]] : "终章"));
        }
    }

    public string AssetPath(string relative)
    {
        string full = Path.GetFullPath(Path.Combine(DirectoryPath, relative));
        if (Path.IsPathRooted(relative) || relative.Contains(':') ||
            !full.StartsWith(DirectoryPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Unsafe resource path: " + relative);
        return full;
    }

    public byte[] ResourceBytes(int id)
    {
        var entry = Resources[id];
        byte[] file = File.ReadAllBytes(AssetPath(entry.File));
        if (entry.Offset < 0 || entry.Length < 0 || entry.Offset > file.Length - entry.Length)
            throw new InvalidDataException("Resource index outside file: " + entry.File);
        return file.AsSpan(entry.Offset, entry.Length).ToArray();
    }

    public static void Import(string jarPath, string targetDirectory)
    {
        string root = Path.GetFullPath(targetDirectory);
        Directory.CreateDirectory(root);
        using var archive = ZipFile.OpenRead(jarPath);
        var planned = new List<(ZipArchiveEntry Entry, string Path)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in archive.Entries)
        {
            if (entry.FullName.EndsWith('/')) continue;
            string target = Path.GetFullPath(Path.Combine(root, entry.FullName));
            if (Path.IsPathRooted(entry.FullName) || entry.FullName.Contains(':') ||
                !target.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !seen.Add(target))
                throw new InvalidDataException("Unsafe or duplicate archive entry: " + entry.FullName);
            if (entry.Length > 16 * 1024 * 1024) throw new InvalidDataException("Oversized archive resource.");
            // Refuse redirecting extraction through filesystem links.
            for (string? parent = Path.GetDirectoryName(target); parent != null; parent = Path.GetDirectoryName(parent))
            {
                if (Directory.Exists(parent) && (File.GetAttributes(parent) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Resource directory is a filesystem link.");
                if (parent.Equals(root, StringComparison.OrdinalIgnoreCase)) break;
            }
            if (File.Exists(target) && (File.GetAttributes(target) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Resource file is a filesystem link.");
            planned.Add((entry, target));
        }
        var hashes = new List<AssetHash>();
        foreach (var (entry, path) in planned)
        {
            using var input = entry.Open(); using var buffer = new MemoryStream(); input.CopyTo(buffer);
            byte[] bytes = buffer.ToArray();
            if (File.Exists(path) && !File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
                throw new IOException("Refusing to overwrite modified original asset: " + path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes);
            hashes.Add(new(entry.FullName, bytes.Length, Convert.ToHexString(SHA256.HashData(bytes))));
        }
        File.WriteAllText(Path.Combine(root, "import-manifest.json"), JsonSerializer.Serialize(new
        {
            SourceSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(jarPath))),
            Files = hashes
        }, new JsonSerializerOptions { WriteIndented = true }));
    }
}

public sealed class BigEndianReader(byte[] bytes)
{
    public int Position { get; set; }
    public int Length => bytes.Length;
    public byte Byte() { Check(1); return bytes[Position++]; }
    public sbyte SignedByte() => unchecked((sbyte)Byte());
    public short Int16() { Check(2); short n = BinaryPrimitives.ReadInt16BigEndian(bytes.AsSpan(Position)); Position += 2; return n; }
    public ushort UInt16() => unchecked((ushort)Int16());
    public int Int32() { Check(4); int n = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(Position)); Position += 4; return n; }
    public byte[] Bytes(int count) { Check(count); byte[] result = bytes.AsSpan(Position, count).ToArray(); Position += count; return result; }
    public string Utf() => Encoding.UTF8.GetString(Bytes(UInt16()));
    public void RequireEnd() { if (Position != bytes.Length) throw new InvalidDataException("Unexpected trailing resource data."); }
    private void Check(int count) { if (count < 0 || Position < 0 || Position > bytes.Length - count) throw new InvalidDataException("Truncated legacy resource."); }
}
