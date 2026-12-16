using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace Torpedo.Core;

public sealed partial class Simulation
{
    public bool RecordingEnabled { get; set; }
    public double ReplayNoticeSeconds { get; set; } = 1;
    public event Action<MissionNotice, bool>? NoticeAnswered;
    public double LastStepSeconds { get; private set; }

    internal void ShowRecorded(GameState frame, bool reset)
    {
        if (frame.Vessels.Count == 0 || frame.Vessels.Any(v => v.Type is < 0 or > 14) ||
            (uint)frame.MissionIndex >= Content.Missions.Count) throw new InvalidDataException("录像状态无效");
        if (reset) Map = new(frame.CustomMap ?? Content.ResourceBytes(31), frame.CustomMap != null, frame.WrapX);
        if (reset || !State.TerrainEdits.SequenceEqual(frame.TerrainEdits))
            foreach (var change in frame.TerrainEdits) Map.Apply(change);
        State = frame;
    }
}

public sealed record RecordingHeader(string Version, string Mission, string Boat, string Language, DateTime Date);
public sealed record ReplayCue(double Time, string Text, bool Choice, bool Accepted, bool Popup = true);
public sealed record RecordedView(WorldPoint Center, double Zoom, int Music, Effect[]? Ripples = null);
internal sealed record FrameData(double Time, RecordedView View, GameState State, int Ships, int Events, int[] ShipSlots, int[] EventSlots);
internal static class RecordingFormat
{
    internal const string Magic = "WDTREC01";
    internal const int Limit = 128 * 1024 * 1024;
    internal static void WriteBlock(BinaryWriter writer, byte[] raw)
    {
        if (raw.Length > Limit) throw new InvalidDataException("录像数据块过大");
        using var buffer = new MemoryStream();
        using (var zip = new DeflateStream(buffer, CompressionLevel.Fastest, true)) zip.Write(raw);
        var data = buffer.ToArray();
        writer.Write(data.Length);
        writer.Write(raw.Length);
        writer.Write(SHA256.HashData(data));
        writer.Write(data);
    }
    internal static byte[] ReadBlock(BinaryReader reader, bool skip = false)
    {
        int size = reader.ReadInt32(), length = reader.ReadInt32();
        if (size is < 1 or > Limit || length is < 1 or > Limit) throw new InvalidDataException("录像块长度无效");
        if (reader.BaseStream.Length - reader.BaseStream.Position < size + 32) throw new EndOfStreamException();
        if (skip) { reader.BaseStream.Position += size + 32; return []; }
        var hash = reader.ReadBytes(32);
        byte[] data = reader.ReadBytes(size);
        if (!SHA256.HashData(data).SequenceEqual(hash)) throw new InvalidDataException("录像校验失败");
        using var zip = new DeflateStream(new MemoryStream(data), CompressionMode.Decompress);
        var result = new byte[length];
        zip.ReadExactly(result);
        return result;
    }
}

// The recorder samples the state presented to the player, never replays input.
public sealed class BattleRecorder : IDisposable
{
    private readonly Simulation game;
    private readonly GameState source;
    private readonly BinaryWriter writer;
    private readonly Task worker;
    private readonly Channel<(byte Kind, double Time, byte[] Data)> queue =
        Channel.CreateBounded<(byte, double, byte[])>(8);
    private readonly List<ReplayCue> cues = [];
    private readonly Dictionary<MissionNotice, double> noticeTimes = new(ReferenceEqualityComparer.Instance);
    private readonly List<ShipStamp> ships = [];
    private readonly List<EventStamp> events = [];
    private ShipStamp[]? initialShips;
    private EventStamp[]? initialEvents;
    private readonly List<Motion> motion = [];
    private Motion[]? initialMotion;
    private readonly record struct Motion(WorldPoint Position,double Heading,double Speed,double Ordered);
    // Original fleet movement uses 1/256 coordinates. Encode only exact
    // differences as shorts and preserve all other values as full doubles.
    private void Coordinate(double value, double previous)
    {
        double units = (value - previous) * 256;
        if (units > short.MinValue && units <= short.MaxValue && units == (short)units && previous + units / 256 == value)
            frames.Write((short)units);
        else { frames.Write(short.MinValue); frames.Write(value); }
    }
    private void WriteMotion(int slot, Motion before, Motion after)
    {
        int flags = (before.Position != after.Position ? 1 : 0) |
            (before.Heading != after.Heading ? 2 : 0) | (before.Speed != after.Speed ? 4 : 0) |
            (before.Ordered != after.Ordered ? 8 : 0);
        if (flags == 0) return;
        frames.Write7BitEncodedInt(((slot+1) << 4) | flags);
        if ((flags & 1) != 0)
        {
            Coordinate(after.Position.X, before.Position.X); Coordinate(after.Position.Y, before.Position.Y);
        }
        if ((flags & 2) != 0) frames.Write(after.Heading);
        if ((flags & 4) != 0) frames.Write(after.Speed);
        if ((flags & 8) != 0) frames.Write(after.Ordered);
    }
    private readonly List<int> shipSlots = [], eventSlots = [];
    private readonly List<Vessel> shipChanges = [];
    private readonly List<RuntimeEvent> eventChanges = [];
    private readonly MemoryStream chunk = new();
    private readonly BinaryWriter frames;
    private bool closed;
    private double start;
    private int sunk;
    private bool contact, completed, failed;
    private int edits;
    public double Time { get; private set; }
    public string PathName { get; }
    public bool Matches(Simulation simulation) => ReferenceEquals(source, simulation.State);
    private readonly record struct ShipStamp(Vessel Instance, int Id, int Type, double Health, double Sinking, bool Active, bool Alerted, int Behavior, int Objective, int Target,
        int Formation, int Waypoint, bool Parked, bool Anchored, bool ContactSeen, WorldPoint? Goal);
    private readonly record struct EventStamp(RuntimeEvent Instance, LegacyEvent Definition, bool Enabled, bool Exists,
        double Cooldown, int Count, int Triggers, int Id, string Text);

    public BattleRecorder(Simulation sim, string folder, string audio, RecordingHeader header, RecordedView view)
    {
        game = sim; source = sim.State;
        Directory.CreateDirectory(folder);
        string name = string.Concat(header.Mission.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        PathName = Path.Combine(folder, $"{header.Date:yyyyMMdd_HHmmss_fff}_{name[..Math.Min(name.Length,48)]}_{Guid.NewGuid().ToString("N")[..6]}.wdtrec");
        var initial = JsonSerializer.SerializeToUtf8Bytes(source);
        writer = new(new FileStream(PathName + ".tmp", FileMode.CreateNew, FileAccess.Write, FileShare.Read));
        frames = new(chunk, Encoding.UTF8, true);
        worker = Task.Run(async () =>
        {
            writer.Write(Encoding.ASCII.GetBytes(RecordingFormat.Magic));
            RecordingFormat.WriteBlock(writer, JsonSerializer.SerializeToUtf8Bytes(header));
            using (var resources = new MemoryStream())
            {
                using (var zip = new ZipArchive(resources, ZipArchiveMode.Create, true))
                {
                    foreach (var (prefix, dir) in new[] { ("original", sim.Content.DirectoryPath), ("audio", audio) })
                    foreach (string file in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                        zip.CreateEntryFromFile(file, prefix + "/" + Path.GetRelativePath(dir, file).Replace('\\', '/'), CompressionLevel.NoCompression);
                }
                RecordingFormat.WriteBlock(writer, resources.ToArray());
            }
            RecordingFormat.WriteBlock(writer, initial);
            await foreach (var block in queue.Reader.ReadAllAsync())
            {
                writer.Write(block.Kind); writer.Write(block.Time);
                RecordingFormat.WriteBlock(writer, block.Data);
                writer.Flush();
            }
        });
        edits = source.TerrainEdits.Count;
        sunk = source.ShipsSunk;
        game.NoticeAnswered += Answered;
        try { Capture(0, view); }
        catch { Dispose(); throw; }
    }

    private void Answered(MissionNotice notice, bool accepted)
    {
        if (!noticeTimes.Remove(notice, out double at)) at = Time;
        cues.Add(new(at, notice.Text, notice.RequiresChoice, accepted));
    }

    public void Capture(double elapsed, RecordedView view)
    {
        if (worker.IsFaulted) worker.GetAwaiter().GetResult();
        Time += elapsed;
        if (Time - start >= 2 || chunk.Length > 8 * 1024 * 1024) Flush();
        bool key = chunk.Length == 0;
        if (key)
        {
            start = Time;
            if (initialShips != null)
            {
                ships.Clear(); ships.AddRange(initialShips);
                events.Clear(); events.AddRange(initialEvents!);
                motion.Clear(); motion.AddRange(initialMotion!);
            }
        }
        long pos = chunk.Position;
        frames.Write(Time); frames.Write(0);
        if (source.Notices.Count > 0) noticeTimes.TryAdd(source.Notices[0], Time);
        if (source.Completed && !completed) cues.Add(new(Time, "任务完成", false, false, false));
        if (source.Failed && !failed) cues.Add(new(Time, "任务失败", false, false, false));
        if (source.TerrainEdits.Count > edits) cues.Add(new(Time, "地形变化", false, false, false));
        edits = source.TerrainEdits.Count; completed = source.Completed; failed = source.Failed;
        if (source.ShipsSunk != sunk) cues.Add(new(Time, "击沉", false, false, false));
        if (source.EncounterFlashSeconds > 0 && !contact) cues.Add(new(Time, "遇敌", false, false, false));
        contact = source.EncounterFlashSeconds > 0; sunk = source.ShipsSunk;
        shipSlots.Clear(); eventSlots.Clear(); shipChanges.Clear(); eventChanges.Clear();
        for (int i = 0; i < source.Vessels.Count; i++)
        {
            var v = source.Vessels[i];
            var current = new Motion(v.Position,v.Heading,v.Speed,v.OrderedSpeed);
            if (i == motion.Count) motion.Add(current);
            if (initialShips != null) WriteMotion(i, motion[i], current);
            motion[i] = current;
            var stamp = new ShipStamp(v,v.Id,v.Type,v.Health,v.SinkingRemaining,v.Active,
                v.Alerted,v.Behavior,v.Objective,v.TargetId,v.Formation,v.Waypoint,v.Parked,v.Anchored,v.ContactSeen,v.MoveTarget);
            if (i == ships.Count) { ships.Add(stamp); if (initialShips == null) continue; }
            else if (ships[i] == stamp) continue;
            ships[i] = stamp; shipSlots.Add(i); shipChanges.Add(v);
        }
        frames.Write7BitEncodedInt(0);
        if (motion.Count > source.Vessels.Count) motion.RemoveRange(source.Vessels.Count, motion.Count - source.Vessels.Count);
        if (ships.Count > source.Vessels.Count) ships.RemoveRange(source.Vessels.Count, ships.Count - source.Vessels.Count);
        for (int i = 0; i < source.Events.Count; i++)
        {
            var e = source.Events[i];
            var stamp = new EventStamp(e,e.Definition,e.Enabled,e.Exists,e.Cooldown,e.Counter,e.TriggerCount,e.Id,e.CustomText);
            if (i == events.Count) { events.Add(stamp); if (initialEvents == null) continue; }
            else if (events[i] == stamp) continue;
            events[i] = stamp; eventSlots.Add(i); eventChanges.Add(e);
        }
        if (events.Count > source.Events.Count) events.RemoveRange(source.Events.Count, events.Count - source.Events.Count);
        var copy = source.RecordingCopy();
        copy.Vessels = shipChanges; copy.Events = eventChanges;
        var frame = new FrameData(Time, view, copy, ships.Count, events.Count, shipSlots.ToArray(), eventSlots.ToArray());
        initialShips ??= ships.ToArray(); initialMotion ??= motion.ToArray(); initialEvents ??= events.ToArray();
        JsonSerializer.Serialize(chunk, frame);
        long end = chunk.Position;
        chunk.Position = pos + 8; frames.Write(checked((int)(end - pos - 12))); chunk.Position = end;
    }

    private void Flush()
    {
        if (chunk.Length == 0) return;
        if (!queue.Writer.TryWrite((1, start, chunk.ToArray()))) throw new IOException("录像写入跟不上游戏，已停止录制。");
        chunk.SetLength(0);
        if (cues.Count > 0 && !queue.Writer.TryWrite((2, start, JsonSerializer.SerializeToUtf8Bytes(cues))))
            throw new IOException("录像写入缓冲区已满。");
        cues.Clear();
    }

    public void Dispose()
    {
        if (closed) return;
        closed = true; game.NoticeAnswered -= Answered;
        try
        {
            foreach (var pair in noticeTimes) cues.Add(new(pair.Value, pair.Key.Text, pair.Key.RequiresChoice, true));
            Flush();
            queue.Writer.Complete();
            worker.GetAwaiter().GetResult();
            writer.Write((byte)0); writer.Write(Time); writer.Flush();
        }
        finally
        {
            queue.Writer.TryComplete();
            try { worker.GetAwaiter().GetResult(); }
            finally { frames.Dispose(); chunk.Dispose(); writer.Dispose(); }
        }
        File.Move(PathName + ".tmp", PathName);
    }
}
