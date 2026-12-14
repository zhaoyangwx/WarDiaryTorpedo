using System.Drawing.Drawing2D;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class SeaCanvas
{
    private void QueueEventBoundaries()
    {
        void Boundary(WorldPoint center, int shape, double width, double height, Color color, string text)
        {
            var p = Camera.WorldToScreen(center);
            float rx = (float)((shape == 0 ? width : width / 2) * Camera.Zoom);
            float ry = (float)((shape == 0 ? width : height / 2) * Camera.Zoom * .75);
            if (QueueOverlayBoundary(p, rx, ry, shape == 0, OverlayPen(color)))
                QueueOverlayLabel(text, p.X - rx, p.Y - ry, color);
        }
        VisitEventBoundaries(game, Boundary);
    }
}

internal abstract partial class SeaCanvasBase
{
    protected void VisitEventBoundaries(Simulation game, Action<WorldPoint, int, double, double, Color, string> Boundary)
    {
        if (!game.State.ShowEventBoundaries) return;
        foreach (var item in game.State.Events.Where(e => EditorMode || e.Exists && e.Enabled))
        {
            var e = item.Definition;
            if (!EditorMode && ((e.Flags & 7) == 0 && e.Type != 4 || (e.Flags & 16) != 0 && e.Type != 4)) continue;
            if (e.Shape is < 0 or > 2) continue;
            var at = Camera.WorldToScreen(e.Position);
            double reach = (e.Type == 4 && !item.Generated ? 208 + Math.Max(e.Width, e.Height) / 2d :
                Math.Max(e.Width, e.Height)) * Camera.Zoom;
            if (at.X + reach < 0 || at.X - reach > Width || at.Y + reach * .75 < 0 || at.Y - reach * .75 > Height) continue;
            string label = e.Type switch
            {
                0 => "返航", 1 => "补给", 2 => "交互", 3 => "空袭（需水面）", 4 => "固定雷区", 5 => "任务提示",
                8 => "失败", 9 => "任务目标", 11 => "水雷", 16 => "状态条件", _ => "事件"
            };
            string actors = (e.Flags & 7) switch { 1 => "本艇", 2 => "敌舰", 4 => "友舰", _ => "多种单位" };
            Color color = e.Type switch { 0 or 1 => Color.Cyan, 3 or 11 => Color.OrangeRed, 4 => Color.Yellow, 16 => Color.HotPink, _ => Color.LightGreen };
            if (item.Cooldown > 0) label += $" · 冷却 {item.Cooldown:0.0}s";
            if (EditorMode && !item.Enabled) label += " [未启用]";
            if (EditorMode && (e.Flags & 16) != 0) label += " [仅链接]";
            else if (EditorMode && (e.Flags & 8) != 0) label += " [自动]";
            // Type 4 has a mine distribution shape, and a separate recovered
            // proximity radius that causes the field to be generated.
            Boundary(e.Position, e.Shape, e.Width, e.Height, color, $"#{item.Id} {label} · {actors}");
            if (e.Type == 4 && !item.Generated)
                Boundary(e.Position, 0, 208 + Math.Max(e.Width, e.Height) / 2d, 0, Color.FromArgb(180, Color.Yellow), $"#{item.Id} 雷区生成触发范围");
        }
        if (game.State.RadioTask is RadioTask task && task.MineIds.Count == 0 && task.Kind != 14)
        {
            bool recovery = task.ShipId < 0;
            double radius = recovery ? 10 : task.Kind >= 18 ? 88 : 30;
            string label = recovery ? "回收任务（需水面）" : task.Kind < 14 ? "维修任务（无深度限制）" : "目标识别任务";
            Boundary(task.Position, 0, radius, radius, Color.Aquamarine, label);
        }
    }

}

internal sealed partial class SeaCanvas
{
    private void DrawEventLegend(Graphics g)
    {
        if (!game.State.ShowEventBoundaries) return;
        int top = game.State.ShowDetectionRanges ? Height - Font.Height * 5 - 10 : Height - Font.Height * 2 - 8;
        TextRenderer.DrawText(g, EditorMode ? "编辑：显示含未激活事件的定义区域；仅链接/自动事件的区域不作触发条件" : "F3 事件边界 · 仅显示当前有效、具有空间条件的事件；移动目标区域随目标移动", Font,
            new Rectangle(8, Math.Max(0, top), Math.Max(1, Width - 16), Font.Height * 2), Color.WhiteSmoke,
            Color.FromArgb(14, 30, 38), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }
}
