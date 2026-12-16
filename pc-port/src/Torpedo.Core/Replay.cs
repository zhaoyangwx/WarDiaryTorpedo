using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace Torpedo.Core;

// Each independently compressed block begins with a complete dynamic frame.
// Only the current block is kept in memory. A truncated tail is recoverable.
public sealed class BattleReplay : IDisposable
{
    private readonly BinaryReader input;
    private readonly string temp = Path.Combine(Path.GetTempPath(), "wdt-" + Guid.NewGuid().ToString("N"));
    private readonly List<(double At, long Offset)> index = [];
    private readonly GameState initial;
    private BinaryReader? block;
    private int current = -1;
    private bool reset;
    private bool loaded;
    private readonly List<Vessel> ships = [];
    private readonly List<RuntimeEvent> events = [];
    public RecordingHeader Header { get; }
    public Simulation Game { get; }
    public string Audio => Path.Combine(temp, "audio");
    public RecordedView View { get; private set; } = new(default, 1, 0);
    public double Duration { get; private set; }
    public double Position { get; private set; }
    public List<ReplayCue> Cues { get; } = [];
    public bool Recovered { get; private set; } = true;

    private static RecordingHeader HeaderOf(BinaryReader reader)
    {
        if (Encoding.ASCII.GetString(reader.ReadBytes(8)) != RecordingFormat.Magic)
            throw new InvalidDataException("不支持此录像格式");
        return JsonSerializer.Deserialize<RecordingHeader>(RecordingFormat.ReadBlock(reader)) ?? throw new InvalidDataException();
    }
    public static RecordingHeader Inspect(string path)
    {
        using var file = new BinaryReader(File.OpenRead(path));
        return HeaderOf(file);
    }
    public static double? InspectDuration(string path)
    {
        using var reader = new BinaryReader(File.OpenRead(path));
        if (reader.BaseStream.Length < 9) return null;
        reader.BaseStream.Seek(-9, SeekOrigin.End);
        if (reader.ReadByte() != 0) return null;
        double seconds = reader.ReadDouble();
        return seconds >= 0 && seconds <= 1e8 ? seconds : null;
    }
    public BattleReplay(string path)
    {
        input = new(File.OpenRead(path));
        try
        {
            Header = HeaderOf(input);
            Directory.CreateDirectory(temp);
            using (var assets = new ZipArchive(new MemoryStream(RecordingFormat.ReadBlock(input))))
            {
                long remaining = RecordingFormat.Limit;
                foreach (var entry in assets.Entries)
                {
                    if ((remaining -= entry.Length) < 0 || entry.FullName.Contains(':') ||
                        entry.FullName.Contains('\\') || entry.FullName.Split('/').Any(x => x is "" or "." or "..") ||
                        !(entry.FullName.StartsWith("audio/", StringComparison.Ordinal) || entry.FullName.StartsWith("original/", StringComparison.Ordinal)))
                        throw new InvalidDataException("无效录像素材");
                    var dest = Path.GetFullPath(Path.Combine(temp, entry.FullName));
                    if (!dest.StartsWith(temp + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    entry.ExtractToFile(dest);
                }
            }
            var content = new LegacyContent(Path.Combine(temp, "original"));
            content.SelectLanguage(Header.Language);
            Game = new Simulation(content);
            initial = JsonSerializer.Deserialize<GameState>(RecordingFormat.ReadBlock(input)) ?? throw new InvalidDataException();
            try
            {
                while (input.BaseStream.Position < input.BaseStream.Length)
                {
                    byte kind = input.ReadByte();
                    double time = input.ReadDouble();
                    if (!double.IsFinite(time) || time < 0 || time > 1e8) throw new InvalidDataException();
                    if (kind == 0) { Duration = time; Recovered = false; break; }
                    if (kind == 1)
                    {
                        long offset = input.BaseStream.Position;
                        RecordingFormat.ReadBlock(input, true);
                        if (index.Count > 0 && index[^1].At > time) throw new InvalidDataException();
                        index.Add((time, offset));
                    }
                    else if (kind == 2) Cues.AddRange(JsonSerializer.Deserialize<ReplayCue[]>(RecordingFormat.ReadBlock(input)) ?? []);
                    else throw new InvalidDataException("未知录像数据块");
                }
            }
            catch (EndOfStreamException) { }
            if (index.Count == 0) throw new InvalidDataException("没有完整的录像帧");
            if (Recovered)
            {
                LoadBlock(index.Count - 1);
                while (block!.BaseStream.Position < block.BaseStream.Length)
                {
                    Duration = block.ReadDouble();
                    int size = block.ReadInt32();
                    if (size <= 0) throw new InvalidDataException();
                    block.BaseStream.Position += size;
                }
                current = -1;
            }
            if (!double.IsFinite(Duration) || Duration < index[^1].At || Duration > 1e8 ||
                Cues.Any(c => !double.IsFinite(c.Time) || c.Time < 0 || c.Text == null)) throw new InvalidDataException("录像时间无效");
            var ordered = Cues.Where(c => c.Time <= Duration).OrderBy(c => c.Time).ToArray();
            Cues.Clear(); Cues.AddRange(ordered);
            Seek(0);
        }
        catch { Dispose(); throw; }
    }

    private void LoadBlock(int n)
    {
        input.BaseStream.Position = index[n].Offset;
        var data = RecordingFormat.ReadBlock(input);
        block?.Dispose();
        block = new(new MemoryStream(data)); current = n;
        ships.Clear(); events.Clear();
        foreach (var ship in initial.Vessels) ships.Add(ship.ReplayCopy());
        events.AddRange(initial.Events); reset = true;
    }
    private static void Merge<T>(List<T> target, List<T> changes, int[] slots, int count)
    {
        if (slots.Length != changes.Count || count < 0) throw new InvalidDataException();
        if (target.Count > count) target.RemoveRange(count, target.Count - count);
        for (int i = 0; i < changes.Count; i++)
        {
            if (slots[i] == target.Count) target.Add(changes[i]);
            else target[slots[i]] = changes[i];
        }
        if (target.Count != count) throw new InvalidDataException("录像对象缺失");
    }
    private static double Coordinate(BinaryReader data, double previous)
    {
        short delta = data.ReadInt16();
        return delta == short.MinValue ? data.ReadDouble() : previous + delta / 256d;
    }
    public double AdjacentFrame(bool forward)
    {
        if (forward && block!.BaseStream.Position < block.BaseStream.Length)
        {
            double at = block.ReadDouble(); block.BaseStream.Position -= 8; return at;
        }
        if (forward) return current + 1 < index.Count ? index[current+1].At : Duration;
        double previous = 0;
        for (int i = current; i >= 0; i--)
        {
            if (index[i].At >= Position) continue;
            input.BaseStream.Position = index[i].Offset;
            using var frames = new BinaryReader(new MemoryStream(RecordingFormat.ReadBlock(input)));
            while (frames.BaseStream.Position < frames.BaseStream.Length)
            {
                double at = frames.ReadDouble();
                if (at >= Position) break;
                previous = at;
                int size = frames.ReadInt32();
                if (size <= 0) throw new InvalidDataException();
                frames.BaseStream.Position += size;
            }
            break;
        }
        return previous;
    }

    public void Seek(double time)
    {
        time = Math.Clamp(time, 0, Duration);
        int lo = 0, hi = index.Count;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (index[mid].At <= time) lo = mid; else hi = mid;
        }
        if (current != lo || time < Position) LoadBlock(lo);
        Position = time;
        var data = block!;
        while (data.BaseStream.Position < data.BaseStream.Length)
        {
            double at = data.ReadDouble();
            if (at > time) { data.BaseStream.Position -= 8; break; }
            int size = data.ReadInt32();
            if (size < 1 || size > data.BaseStream.Length - data.BaseStream.Position) throw new InvalidDataException();
            long end = data.BaseStream.Position + size;
            while (true)
            {
                int code = data.Read7BitEncodedInt();
                if (code == 0) break;
                int slot = (code >> 4) - 1;
                if ((uint)slot >= ships.Count) throw new InvalidDataException("无效船只索引");
                var ship = ships[slot];
                if ((code & 1) != 0) ship.Position = new(Coordinate(data,ship.Position.X),Coordinate(data,ship.Position.Y));
                if ((code & 2) != 0) ship.Heading = data.ReadDouble();
                if ((code & 4) != 0) ship.Speed = data.ReadDouble();
                if ((code & 8) != 0) ship.OrderedSpeed = data.ReadDouble();
            }
            var frame = JsonSerializer.Deserialize<FrameData>(data.ReadBytes(checked((int)(end - data.BaseStream.Position)))) ?? throw new InvalidDataException();
            var state = frame.State;
            Merge(ships, state.Vessels, frame.ShipSlots, frame.Ships);
            Merge(events, state.Events, frame.EventSlots, frame.Events);
            state.CustomMap = initial.CustomMap; state.RegionalPlaces = initial.RegionalPlaces;
            state.CustomRoutes = initial.CustomRoutes; state.Vessels = ships; state.Events = events;
            state.CustomBriefing = initial.CustomBriefing; state.CustomObjectiveText = initial.CustomObjectiveText;
            state.Paused = false; state.Notices.Clear();
            Game.ShowRecorded(state, reset && (!loaded ||
                !Game.State.TerrainEdits.SequenceEqual(state.TerrainEdits))); reset = false; loaded = true; View = frame.View;
        }
        if (reset) throw new InvalidDataException("录像缺少关键帧");
    }
    public void Dispose()
    {
        input.Dispose(); block?.Dispose();
        if (Directory.Exists(temp)) Directory.Delete(temp, true);
    }
}

// Popup display consumes wall time, never the seek bar's time.
public sealed class ReplayClock(BattleReplay replay)
{
    private int next;
    public double Rate = 1, PopupSeconds = 1;
    public ReplayCue? Popup { get; private set; }
    public double Remaining { get; private set; }
    public bool Finished => Popup == null && replay.Position >= replay.Duration && next >= replay.Cues.Count;
    public void Seek(double time)
    {
        replay.Seek(time); Popup = null; Remaining = 0; next = 0;
        while (next < replay.Cues.Count && replay.Cues[next].Time < time) next++;
    }
    public void Advance(double seconds)
    {
        while (true)
        {
            if (Popup != null)
            {
                if (seconds < Remaining) { Remaining -= seconds; return; }
                seconds -= Remaining; Popup = null; Remaining = 0;
            }
            double end = Math.Min(replay.Duration, replay.Position + seconds * Rate);
            if (next >= replay.Cues.Count || replay.Cues[next].Time > end) { replay.Seek(end); return; }
            var cue = replay.Cues[next++];
            if (!cue.Popup || PopupSeconds == 0) continue;
            seconds = Math.Max(0, seconds - (cue.Time - replay.Position) / Rate);
            replay.Seek(cue.Time); Popup = cue; Remaining = PopupSeconds;
        }
    }
}
