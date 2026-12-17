using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class MainForm
{
    private BattleRecorder? recorder;
    private readonly CheckBox recording = new() { Text = "启用录制 Ctrl+R", ForeColor = Ink };
    private RecordedView CurrentView() => new(originalView?.Canvas.Camera.Center ?? SeaCamera.Center,
        originalView != null ? 1 : SeaCamera.IsFit ? 0 : SeaCamera.Zoom,
        !game.State.MusicEnabled ? 0 : game.State.Failed ? 30 : game.State.Completed ? 26 : game.Encounter ? 29 : 28,
        (originalView?.Canvas.navigationRipples ?? gdiSea?.navigationRipples ?? d2dSea!.navigationRipples).ToArray());
    private void ToggleRecording()
    {
        game.RecordingEnabled = recording.Checked;
        Guard(() => game.SavePreferences(Path.Combine(Path.GetDirectoryName(savePath)!, "设置.json")));
        if (recording.Checked) RecordFrame(true); else FinishRecording();
    }
    private void FinishRecording()
    {
        var old = recorder;
        recorder = null;
        if (old == null) return;
        try
        {
            if (old.Matches(game)) old.Capture(0, CurrentView());
        }
        catch (Exception ex) { game.Tell("录像采集失败：" + ex.Message); }
        try { old.Dispose(); }
        catch (Exception ex) { MessageBox.Show("录像保存失败：" + ex.Message); }
        recording.Text = "启用录制 Ctrl+R"; recording.ForeColor = Ink;
    }
    private void RecordFrame(bool initial = false)
    {
        if (editorPreview || !game.RecordingEnabled) return;
        try
        {
            if (recorder != null && !recorder.Matches(game)) FinishRecording();
            if (recorder == null)
            {
                string mission = game.State.CustomMissionName.Length > 0 ? game.State.CustomMissionName : MissionChoice.Name(content, game.State.MissionIndex);
                recorder = new BattleRecorder(game, Path.Combine(Path.GetDirectoryName(savePath)!, "录像"),
                    Path.Combine(AppContext.BaseDirectory, "audio"),
                    new(Program.Version, mission, game.PlayerName, content.Language, DateTime.Now), CurrentView());
            }
            else if (!initial && game.LastStepSeconds > 0) recorder.Capture(game.LastStepSeconds, CurrentView());
            string caption = game.State.Paused || game.NoticePaused ? "Ⅱ 录制暂停 Ctrl+R" :
                $"● {TimeSpan.FromSeconds(recorder.Time):hh\\:mm\\:ss} Ctrl+R";
            if (recording.Text != caption) recording.Text = caption;
            recording.ForeColor = Color.Salmon;
        }
        catch (Exception ex)
        {
            recording.Checked = false;
            game.Tell("录像已停止：" + ex.Message);
        }
    }
}
