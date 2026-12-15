namespace Torpedo.Core;

public sealed partial class Simulation
{
    private bool BeginDepthChange(Depth next)
    {
        if (State.PendingDepth != null || next == State.Depth) return false;
        int water = Map.DepthAt(Player.Position.X, Player.Position.Y);
        if (water == 3 || !State.GodMode && (next == Depth.Deep && water > 0 || next == Depth.Periscope && water > 1))
        { State.ForcedSurfaceFlashSeconds = 1.2; Tell("当前水深不足，不能继续下潜。"); return false; }
        State.PendingDepth = next; State.DepthChangeSeconds = .5; return true;
    }
    private void CommitDepth(Depth next)
    {
        State.FireAnimationSeconds = 0;
        State.InstrumentDepthFrom = State.Depth; State.InstrumentDepthTo = next;
        State.DepthAnimationSeconds = .75; State.Depth = next; State.PendingDepth = null; State.DepthChangeSeconds = 0;
        if (next == Depth.Deep && !State.GodMode) { State.AttackMode = false; State.AimOffset = 0; }
    }
    private void UpdateDepthChange(double dt)
    {
        State.DepthAnimationSeconds = Math.Max(0, State.DepthAnimationSeconds - dt);
        if (State.PendingDepth is not Depth next) return;
        State.DepthChangeSeconds -= dt;
        if (State.DepthChangeSeconds > 0) return;
        int water = Map.DepthAt(Player.Position.X, Player.Position.Y);
        if (water == 3 || !State.GodMode && (next == Depth.Deep && water > 0 || next == Depth.Periscope && water > 1))
        { State.ForcedSurfaceFlashSeconds = 1.2; State.PendingDepth = null; State.DepthChangeSeconds = 0; Tell("水深不足，取消下潜。"); return; }
        CommitDepth(next);
    }
}

