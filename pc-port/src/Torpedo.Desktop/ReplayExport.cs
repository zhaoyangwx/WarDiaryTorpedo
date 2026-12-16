using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using MeltySynth;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class ReplayWindow
{
    private void Export()
    {
        timer.Stop(); music.Stop();
        double saved = replay.Position;
        try
        {
            using var dialog = new Form { Text = "导出 MP4 · H.264", ClientSize = new(500,320),
                StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false };
            var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), FlowDirection = FlowDirection.TopDown };
            dialog.Controls.Add(panel);
            var area = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 390 };
            area.Items.AddRange([$"游戏画面  {scene.Width} × {scene.Height}", $"整个窗口（含回放栏）  {ClientSize.Width} × {ClientSize.Height}"]);
            area.SelectedIndex = 0;
            var rate = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
            rate.Items.AddRange(["24 FPS","30 FPS","60 FPS","120 FPS"]); rate.SelectedIndex = 2;
            var sound = new CheckBox { Text = "包含录制音色的背景音乐", AutoSize = true, Checked = true };
            var start = new NumericUpDown { DecimalPlaces = 2, Maximum = (decimal)replay.Duration };
            var end = new NumericUpDown { DecimalPlaces = 2, Maximum = (decimal)replay.Duration, Value = (decimal)replay.Duration };
            var range = new FlowLayoutPanel { Width = 450, Height = 36 };
            range.Controls.AddRange([new Label { Text = "起止秒数", AutoSize = true }, start, end]);
            var submit = new Button { Text = "选择文件并导出", Size = new(170,34) };
            var progress = new ProgressBar { Width = 415 };
            panel.Controls.AddRange([new Label { AutoSize = true, Text = $"使用当前镜头模式和 {clock.Rate}× 播放速度" },area,rate,sound,range,progress,submit]);
            bool busy = false, cancel = false;
            dialog.FormClosing += (_,e) => { if (busy) { cancel = true; e.Cancel = true; } };
            submit.Click += async (_,_) =>
            {
                if (busy) { cancel = true; return; }
                if (end.Value <= start.Value) return;
                using var save = new SaveFileDialog { Filter = "MP4 视频|*.mp4", DefaultExt = "mp4", FileName = $"游戏回放_{DateTime.Now:yyyyMMdd_HHmmss}.mp4" };
                if (save.ShowDialog(dialog) != DialogResult.OK) return;
                busy = true; submit.Text = "取消导出";
                try
                {
                    await Encode(save.FileName, area.SelectedIndex == 1, new[] {24,30,60,120}[rate.SelectedIndex],
                        sound.Checked, (double)start.Value, (double)end.Value, () => cancel, value => progress.Value = value);
                }
                catch (OperationCanceledException) { }
                catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "导出失败"); }
                finally { busy = false; dialog.Close(); }
            };
            dialog.ShowDialog(this);
        }
        finally { Seek(saved); watch.Restart(); timer.Start(); }
    }

    private static Process Encoder(params string[] args)
    {
        string local = Path.Combine(AppContext.BaseDirectory,"ffmpeg.exe");
        var info = new ProcessStartInfo(File.Exists(local) ? local : "ffmpeg.exe") { CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (string arg in args) info.ArgumentList.Add(arg);
        try { return Process.Start(info) ?? throw new IOException("无法启动 FFmpeg"); }
        catch (System.ComponentModel.Win32Exception) { throw new IOException("请安装 FFmpeg 或将 ffmpeg.exe 放到程序目录。"); }
    }

    private async Task Encode(string output, bool whole, int fps, bool sound, double from, double to, Func<bool> cancel, Action<int> progress)
    {
        var size = whole ? ClientSize : scene.Size;
        string temp = output + "." + Guid.NewGuid().ToString("N");
        string video = temp + ".mp4", audio = temp + ".pcm", final = temp + ".mux.mp4";
        using var bitmap = new Bitmap(size.Width,size.Height,PixelFormat.Format32bppRgb);
        var pixels = new byte[checked(size.Width * size.Height * 4)];
        timer.Stop();
        clock.Seek(from); clock.Advance(0);
        double wallDuration = (to-from)/clock.Rate + clock.PopupSeconds * replay.Cues.Count(c => c.Popup && c.Time >= from && c.Time <= to);
        long frameCount = Math.Max(1,(long)Math.Ceiling(wallDuration * fps - 1e-7));
        try
        {
            using var process = Encoder("-v","error","-f","rawvideo","-pix_fmt","bgra","-s",$"{size.Width}x{size.Height}",
                "-r",fps.ToString(),"-i","pipe:0","-c:v","libx264","-crf","17","-preset","veryfast","-pix_fmt",
                (size.Width | size.Height) % 2 == 0 ? "yuv420p" : "yuv444p","-movflags","+faststart",video);
            var errors = process.StandardError.ReadToEndAsync();
            using var pcm = sound ? File.Create(audio) : null;
            Synthesizer? synth = null; MidiFileSequencer? seq = null;
            int song = 0; bool windows = false;
            var samples = new float[2 * (44100 / fps + 1)];
            var pump = Stopwatch.StartNew();
            try
            {
                for (long i = 0; i < frameCount; i++)
                {
                    if (cancel()) throw new OperationCanceledException();
                    using (var g = Graphics.FromImage(bitmap))
                    {
                        scene.Render(g);
                        if (whole && tools.Visible)
                        {
                            g.TranslateTransform(0, timeline.Top); DrawTimeline(g); g.ResetTransform();
                            time.Text = $"{TimeSpan.FromSeconds(replay.Position):hh\\:mm\\:ss} / {TimeSpan.FromSeconds(replay.Duration):hh\\:mm\\:ss}";
                        }
                    }
                    if (whole && tools.Visible) tools.DrawToBitmap(bitmap,tools.Bounds);
                    var bits = bitmap.LockBits(new Rectangle(Point.Empty,size),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
                    try { Marshal.Copy(bits.Scan0,pixels,0,pixels.Length); } finally { bitmap.UnlockBits(bits); }
                    await process.StandardInput.BaseStream.WriteAsync(pixels);
                    if (pcm != null)
                    {
                        var state = replay.Game.State;
                        if (synth == null || windows != state.SystemMidi)
                        {
                            windows = state.SystemMidi;
                            synth = new Synthesizer(Path.Combine(replay.Audio,windows ? "WindowsGM.sf2" : "TimGM6mb.sf2"),44100);
                            seq = new MidiFileSequencer(synth); song = 0;
                        }
                        if (replay.View.Music != song)
                        {
                            seq!.Stop(); synth.Reset(); song = replay.View.Music;
                            if (song is >= 26 and <= 30) seq.Play(new MidiFile(replay.Game.Content.AssetPath(replay.Game.Content.Resources[song].File)),song is 28 or 29);
                        }
                        synth.MasterVolume = .5f * state.MusicVolume / 100;
                        int count = (int)(((i+1)*44100/fps - i*44100/fps)*2);
                        seq!.RenderInterleaved(samples.AsSpan(0,count));
                        pcm.Write(MemoryMarshal.AsBytes(samples.AsSpan(0,count)));
                    }
                    if (i + 1 == frameCount) break;
                    clock.Advance(1d/fps);
                    if (pump.ElapsedMilliseconds > 80)
                    {
                        progress(Math.Clamp((int)(100*(replay.Position-from)/(to-from)),0,100));
                        await Task.Delay(1); pump.Restart();
                    }
                }
                process.StandardInput.Close(); await process.WaitForExitAsync();
                if (process.ExitCode != 0) throw new IOException(await errors);
            }
            finally { if (!process.HasExited) { process.Kill(); await process.WaitForExitAsync(); } }
            if (pcm != null)
            {
                pcm.Close();
                using var mux = Encoder("-v","error","-i",video,"-f","f32le","-ar","44100","-ac","2","-i",audio,
                    "-c:v","copy","-c:a","aac","-movflags","+faststart",final);
                var error = mux.StandardError.ReadToEndAsync();
                await mux.WaitForExitAsync();
                if (mux.ExitCode != 0) throw new IOException(await error);
            }
            if (cancel()) throw new OperationCanceledException();
            File.Move(sound ? final : video,output,true);
            progress(100);
        }
        finally { File.Delete(video); File.Delete(audio); File.Delete(final); }
    }
}
