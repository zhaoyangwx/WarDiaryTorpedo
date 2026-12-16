using MeltySynth;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Torpedo.Core;

namespace Torpedo.Desktop;

// Lightweight ownership handles. Audio device, SoundFont and parsed MIDI data
// live for the application lifetime, never for the lifetime of a window.
internal sealed class MidiPlayer : IDisposable
{
    private static Engine? engine;
    public static bool UseWindowsSoundFont { get; set; } = true;
    private bool disposed;
    private Engine? replayEngine;
    public bool? RecordedFont { get; set; }
    public void OpenReplay(LegacyContent content, string soundFont) => replayEngine = new Engine(content, soundFont);
    public static void Initialize(LegacyContent content, string soundFont)
    {
        if (engine != null) throw new InvalidOperationException("Audio already initialized.");
        engine = new Engine(content, soundFont);
    }
    public static void Shutdown() { var current = engine; engine = null; current?.Dispose(); }
    public bool Play(string path, bool loop = false, int volume = 60)
        => !disposed && (replayEngine ?? engine)?.Request(this, path, loop, volume) == true;
    public void Stop() => (replayEngine ?? engine)?.Stop(this);
    public void Dispose() { if (disposed) return; disposed = true; Stop(); replayEngine?.Dispose(); }

    private sealed class Engine : ISampleProvider, IDisposable
    {
        private readonly record struct Command(MidiPlayer? Owner, string? Path, MidiFile? File, bool Loop, int Volume, bool WindowsFont);
        private readonly object gate = new();
        private readonly Dictionary<string, MidiFile> files = new(StringComparer.OrdinalIgnoreCase);
        private Synthesizer synth;
        private readonly Synthesizer[] synths;
        private readonly MidiFileSequencer[] sequencers;
        private bool windowsFont;
        private MidiFileSequencer sequencer;
        private readonly WasapiOut output;
        private Command requested;
        private long version;
        private long appliedVersion = -1;
        private string? playing;
        private bool looping;
        private bool closed;
        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
        public Engine(LegacyContent content, string soundFont)
        {
            // All parsing, sample loading and JIT warmup happen before menus
            // are shown, not while a battle asks to switch songs.
            synths = [new Synthesizer(soundFont, 44100), new Synthesizer(Path.Combine(Path.GetDirectoryName(soundFont)!, "WindowsGM.sf2"), 44100)];
            sequencers = synths.Select(s => new MidiFileSequencer(s)).ToArray();
            synth = synths[0]; sequencer = sequencers[0];
            foreach (var resource in content.Resources.Where(r => r.File.EndsWith(".mid", StringComparison.OrdinalIgnoreCase)))
            {
                string path = Path.GetFullPath(content.AssetPath(resource.File));
                files.TryAdd(path, new MidiFile(path));
            }
            var warmup = new float[512];
            for (int i = 0; i < synths.Length; i++)
            { synths[i].NoteOn(0, 60, 1); sequencers[i].RenderInterleaved(warmup); synths[i].Reset(); }
            output = new WasapiOut(AudioClientShareMode.Shared, true, 40);
            try
            {
                output.Init(new SampleToWaveProvider(this));
                output.Play(); // Remains running, producing silence when stopped.
            }
            catch { output.Dispose(); throw; }
        }
        public bool Request(MidiPlayer owner, string path, bool loop, int volume)
        {
            if (!files.TryGetValue(Path.GetFullPath(path), out var file)) return false;
            lock (gate)
            {
                if (closed) return false;
                var next = new Command(owner, path, file, loop, Math.Clamp(volume, 0, 100), owner.RecordedFont ?? UseWindowsSoundFont);
                if (requested == next) return true;
                requested = next; version++; return true;
            }
        }
        public void Stop(MidiPlayer owner)
        {
            lock (gate)
            {
                // Hiding/disposing an old window cannot stop its successor.
                if (closed || requested.Owner != owner) return;
                requested = default; version++;
            }
        }
        public void Clear()
        {
            lock (gate) { if (closed) return; requested = default; version++; }
        }
        public int Read(float[] buffer, int offset, int count)
        {
            Command command; long revision;
            lock (gate) { command = requested; revision = version; }
            if (revision != appliedVersion)
            {
                if (windowsFont != command.WindowsFont)
                {
                    sequencer.Stop(); synth.Reset();
                    windowsFont = command.WindowsFont;
                    synth = synths[windowsFont ? 1 : 0]; sequencer = sequencers[windowsFont ? 1 : 0];
                    playing = null;
                }
                if (playing != command.Path || looping != command.Loop)
                {
                    sequencer.Stop(); synth.Reset();
                    playing = command.Path; looping = command.Loop;
                    if (command.File != null) sequencer.Play(command.File, command.Loop);
                }
                synth.MasterVolume = .5f * command.Volume / 100f;
                appliedVersion = revision;
            }
            // Synth/sequencer are touched only by this audio render thread.
            // Control requests contain preloaded data and allocate no samples.
            sequencer.RenderInterleaved(buffer.AsSpan(offset, count));
            return count;
        }
        public void Dispose()
        {
            lock (gate) { if (closed) return; closed = true; }
            output.Stop(); output.Dispose();
        }
    }
}

