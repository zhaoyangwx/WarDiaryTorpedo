using System.Drawing.Drawing2D;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class SeaCanvas
{
    private void QueueDetectionRanges()
    {
        if (!game.State.ShowDetectionRanges) return;
        void Ring(WorldPoint p, double radius, Color color, DashStyle dash, string label, int row)
        {
            if (radius <= 0) return;
            float rx = (float)(radius * Camera.Zoom), ry = rx * .75f;
            if (QueueOverlayBoundary(p, rx, ry, true, OverlayPen(Color.FromArgb(200, color), dash)))
                QueueOverlayLabel(label + " " + radius.ToString("0.#"), p.X + rx / 2, p.Y - ry + row * Font.Height, color);
        }
        foreach (var ship in game.State.Vessels.Skip(1).Where(v => v.Active && v.Health > 0 && v.Type is >= 3 and <= 8))
        {
            var p = Camera.WorldToScreen(ship.Position);
            double max = 189 * Camera.Zoom;
            if (p.X + max < 0 || p.X - max > Width || p.Y + max * .75 < 0 || p.Y - max * .75 > Height) continue;
            string id = "#" + ship.Id + " ";
            Ring(p, Simulation.PlayerDetectionRange(ship, Depth.Surface, game.State.Throttle), Color.LimeGreen, DashStyle.Solid, id + "水面发现", 0);
            Ring(p, Simulation.PlayerDetectionRange(ship, Depth.Periscope, game.State.Throttle), Color.DeepSkyBlue, DashStyle.Dash, id + "潜望发现", 1);
            Ring(p, Simulation.PlayerDetectionRange(ship, Depth.Deep, game.State.Throttle), Color.MediumPurple, DashStyle.Dot, id + "深潜发现", 2);
            Ring(p, Simulation.OtherShipDetectionRange(ship), Color.WhiteSmoke, DashStyle.DashDot, id + "友舰发现", 3);
            Ring(p, Simulation.GunRange(ship), Color.Orange, DashStyle.DashDotDot, id + "炮击", 4);
            if (ship.Type <= 5)
                Ring(p, 48, Color.HotPink, DashStyle.Dot, id + "深弹接近（需追踪/正对）", 5);
        }
        if (!game.State.ShowEventBoundaries)
        {
            foreach (var item in game.State.Events.Where(e => e.Exists && e.Enabled && e.Definition.Type == 3))
            {
                var area = item.Definition;
                var p = Camera.WorldToScreen(area.Position);
                if (area.Shape == 0) Ring(p, area.Width, Color.OrangeRed, DashStyle.Dash, "水面空袭触发区", 0);
                else if (area.Shape == 1)
                {
                    float rx = (float)(area.Width * Camera.Zoom / 2), ry = (float)(area.Height * Camera.Zoom * .375);
                    if (QueueOverlayBoundary(p, rx, ry, false, OverlayPen(Color.OrangeRed)))
                        QueueOverlayLabel("水面空袭触发区", p.X - rx, p.Y - ry, Color.OrangeRed);
                }
            }
        }
        // Encounter detection is rectangular in the original. Keep that
        // geometry, separate from every ship's circular sensory ranges.
        double cx = game.OriginalReferenceCenter.X, cy = game.OriginalReferenceCenter.Y;
        QueueOverlayBoundary(Camera.WorldToScreen(new(cx, cy)), (float)(103 * Camera.Zoom), (float)(89.25 * Camera.Zoom),
            false, OverlayPen(Color.Gold));
    }

    private void DrawDetectionLegend(Graphics g)
    {
        if (!game.State.ShowDetectionRanges) return;
        TextRenderer.DrawText(g, "F2 距离圈 · 绿 水面 / 蓝 潜望 / 紫 深潜 / 橙 炮击 / 金框 遇敌\n按当前警戒状态和本艇车钟计算；无圆圈表示该深度发现距离为 0", Font,
            new Rectangle(8, Math.Max(0, Height - Font.Height * 3 - 8), Math.Max(1, Width - 16), Font.Height * 3),
            Color.WhiteSmoke, Color.FromArgb(14, 30, 38), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }
}
