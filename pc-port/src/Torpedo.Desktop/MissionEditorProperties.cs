using System.ComponentModel;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed record RoutePoint(int Source, int Route, int Index);

internal sealed class SceneProperties(Simulation game, object item)
{
    private Vessel? Ship => item as Vessel;
    private RuntimeEvent? Event => item as RuntimeEvent;
    private RoutePoint? Point => item as RoutePoint;
    private WorldPoint Position
    {
        get => Ship?.Position ?? Event?.Definition.Position ?? (Point is RoutePoint p ? game.State.CustomRoutes[p.Source][p.Route][p.Index] : game.Player.Position);
        set
        {
            if (!double.IsFinite(value.X) || !double.IsFinite(value.Y) || value.X < 0 || value.Y < 0 || value.X >= game.Map.Width || value.Y >= game.Map.Height)
                throw new ArgumentException("坐标必须位于海图内。");
            if (Ship != null) { Ship.Position = value; if (Ship.Id == 0) game.State.ReferenceCenter = null; }
            else if (Event != null) Event.Definition = Event.Definition with { Position = value };
            else if (Point is RoutePoint p) game.State.CustomRoutes[p.Source][p.Route][p.Index] = value;
        }
    }
    [Category("标识"), ReadOnly(true), DisplayName("对象 ID")]
    public string Id => Ship != null ? "船 #" + Ship.Id : Event != null ? "事件 #" + Event.Id : Point?.ToString() ?? "关卡";
    [Category("位置"), DisplayName("世界 X")] public double X { get => Position.X; set => Position = Position with { X = value }; }
    [Category("位置"), DisplayName("世界 Y")] public double Y { get => Position.Y; set => Position = Position with { Y = value }; }
    [Category("关卡"), DisplayName("自定义关卡名称")]
    public string Name { get => game.State.CustomMissionName; set { if (value.Length > 200) throw new ArgumentException("名称最多 200 字符。"); game.State.CustomMissionName = string.IsNullOrWhiteSpace(value) ? "自定义关卡" : value; } }
    [Category("关卡"), DisplayName("任务简介")]
    public string Briefing { get => game.State.CustomBriefing; set { if (value.Length > 20000) throw new ArgumentException("简介最多 20000 字符。"); game.State.CustomBriefing = value; } }
    [Category("关卡"), DisplayName("航母编队刷新配置"), TypeConverter(typeof(ExpandableObjectConverter))]
    public FleetWaveSettings? FleetWaves => game.State.CustomFleetWaves;
    [Category("船只"), DisplayName("船体类型（0–14）")]
    public int VesselType { get => Ship?.Type ?? 0; set { if (value is < 0 or > 14 || Ship?.Id == 0 && value > 2) throw new ArgumentException("船体类型无效。"); if (Ship != null) { Ship.Type = value; if (Ship.Id == 0) { game.State.BoatId = "original-" + value; game.State.BoatName = game.VesselName(value); } } } }
    [Category("船只"), DisplayName("航向（度）")]
    public double Heading { get => Ship?.Heading ?? 0; set { if (!double.IsFinite(value)) throw new ArgumentException("航向无效。"); if (Ship != null) Ship.Heading = Simulation.Normalize(value); } }
    [Category("船只"), DisplayName("耐久")]
    public double Health { get => Ship?.Health ?? 0; set { if (!double.IsFinite(value) || value <= 0) throw new ArgumentException("耐久应大于零。"); if (Ship != null) Ship.Health = value; } }
    [Category("船只"), DisplayName("初始激活")]
    public bool Active { get => Ship?.Active ?? false; set { if (Ship != null) Ship.Active = value; } }
    [Category("船只"), DisplayName("沉没调用事件（-1 无）")]
    public int DeathEvent { get => Ship?.EventId ?? -1; set { if (value != -1 && game.State.Events.All(e => e.Id != value)) throw new ArgumentException("事件不存在。"); if (Ship != null) Ship.EventId = value; } }
    [Category("船只"), DisplayName("任务目标优先级")]
    public int Objective { get => Ship?.Objective ?? 0; set { if (value < 0 || value > 255) throw new ArgumentException("范围 0–255。"); if (Ship != null) Ship.Objective = value; } }
    [Category("航行"), DisplayName("行为（0停、1泊、2航线、4编队）")]
    public int Behavior { get => Ship?.Behavior ?? 0; set { if (value is < 0 or > 13) throw new ArgumentException("行为范围 0–13。"); if (Ship != null) { Ship.Behavior = value; Ship.Anchored = value is 0 or 1; } } }
    [Category("航行"), DisplayName("航线来源关卡索引")]
    public int RouteSource { get => Ship?.RouteSource ?? 0; set { if (!game.State.CustomRoutes.ContainsKey(value)) throw new ArgumentException("航线来源不存在。"); if (Ship != null) { Ship.RouteSource = value; Ship.Route = -1; } } }
    [Category("航行"), DisplayName("航线编号（-1 无）")]
    public int Route { get => Ship?.Route ?? -1; set { if (Ship != null) { if (value < -1 || value >= game.State.CustomRoutes[Ship.RouteSource].Length) throw new ArgumentException("航线不存在。"); Ship.Route = value; Ship.Waypoint = 0; if (value >= 0) { Ship.Behavior = 2; Ship.Anchored = false; } } } }
    [Category("航行"), DisplayName("起始航点")]
    public int Waypoint { get => Ship?.Waypoint ?? 0; set { if (value < 0 || Ship is { Route: >= 0 } s && value >= game.State.CustomRoutes[s.RouteSource][s.Route].Length) throw new ArgumentException("航点不存在。"); if (Ship != null) Ship.Waypoint = value; } }
    [Category("航行"), DisplayName("航线标志（1正向、4到终点退出）")]
    public int RouteFlags { get => Ship?.RouteFlags ?? 1; set { if (value is < 0 or > 7) throw new ArgumentException("范围 0–7。"); if (Ship != null) Ship.RouteFlags = value; } }
    [Category("航行"), DisplayName("编队编号")]
    public int Formation { get => Ship?.Formation ?? 0; set { if (Ship != null) Ship.Formation = Math.Max(0, value); } }
    [Category("航行"), DisplayName("跟随船只 ID（-1 无）")]
    public int Leader { get => Ship?.EscortLeaderId ?? -1; set { if (value != -1 && game.State.Vessels.All(v => v.Id != value)) throw new ArgumentException("船只不存在。"); if (Ship != null) Ship.EscortLeaderId = value; } }
    [Category("事件"), DisplayName("启用")]
    public bool Enabled { get => Event?.Enabled ?? false; set { if (Event != null) { Event.Enabled = value; Event.Definition = Event.Definition with { Active = value }; } } }
    [Category("事件"), DisplayName("类型（0–19）"), Description("0返航 1补给 2交互 3空袭 4雷区 5文字 6移动 7激活 8失败 9成功 10增援 11水雷 12奖励 13计数 14离场 15透传 16条件 17取消 18治疗 19行为")]
    public int EventType { get => Event?.Definition.Type ?? 0; set { if (value is < 0 or > 19) throw new ArgumentException("类型范围 0–19。"); if (Event != null) Event.Definition = Event.Definition with { Type = value }; } }
    [Category("区域"), DisplayName("形状（0圆、1矩形、2仅定义）")]
    public int Shape { get => Event?.Definition.Shape ?? 0; set { if (value is < 0 or > 2) throw new ArgumentException("形状范围 0–2。"); if (Event != null) Event.Definition = Event.Definition with { Shape = value }; } }
    [Category("区域"), DisplayName("半径／矩形宽")]
    public int Width { get => Event?.Definition.Width ?? 0; set { if (value <= 0 || value > 10000) throw new ArgumentException("范围 1–10000。"); if (Event != null) Event.Definition = Event.Definition with { Width = value }; } }
    [Category("区域"), DisplayName("矩形高")]
    public int Height { get => Event?.Definition.Height ?? 0; set { if (value <= 0 || value > 10000) throw new ArgumentException("范围 1–10000。"); if (Event != null) Event.Definition = Event.Definition with { Height = value }; } }
    [Category("事件"), DisplayName("触发标志"), Description("1本艇、2敌舰、4友舰、8自动、16仅链接、32标记；位值相加。")]
    public int Flags { get => Event?.Definition.Flags ?? 0; set { if (value is < 0 or > 63) throw new ArgumentException("范围 0–63。"); if (Event != null) Event.Definition = Event.Definition with { Flags = value }; } }
    [Category("事件"), DisplayName("参数（逗号分隔）"), Description("文字：[高字节,文字ID低字节,优先级]；成功：[优先级]；激活：[船ID-船索引基准]；移动：[船偏移,X/12,Y/12]；计数：[次数]。")]
    public string Parameters { get => string.Join(",", Event?.Definition.Parameters ?? []); set { if (Event != null) Event.Definition = Event.Definition with { Parameters = Parse(value) }; } }
    [Category("事件"), DisplayName("自定义横幅文字"), Description("类型 5 使用此文字；留空则采用原版文字索引。")]
    public string Text { get => Event?.CustomText ?? ""; set { if (value.Length > 20000) throw new ArgumentException("文字过长。"); if (Event != null) Event.CustomText = value; } }
    [Category("事件文字"), DisplayName("原版文字预览"), ReadOnly(true)]
    public string OriginalText => Event is { Definition.Type: 5 } e && e.Definition.Parameters.Length >= 2
        ? Original(e.Definition.Parameters[0] * 256 + e.Definition.Parameters[1]) : "此事件不直接显示文字，可用“文字／原文”查看其他文字事件。";
    [Category("事件文字"), DisplayName("实际触发文字"), ReadOnly(true)]
    public string EffectiveText => Event?.CustomText.Length > 0 ? Event.CustomText : OriginalText;
    private string Original(int index) => index >= 0 && index < game.Content.Chinese.Length ? $"[{index}] " + game.Content.Chinese[index] : "无效文字索引";
    [Category("事件"), DisplayName("船索引基准")]
    public int ShipOffset { get => Event?.ShipOffset ?? 0; set { if (Event != null) Event.ShipOffset = value; } }
    [Category("事件"), DisplayName("计数器剩余次数")]
    public int Counter { get => Event?.Counter ?? 0; set { if (value < 0) throw new ArgumentException("次数不能小于零。"); if (Event != null) Event.Counter = value; } }
    [Category("事件链接"), DisplayName("禁用事件 ID")]
    public string Disable { get => Links(0); set => SetLinks(0, value); }
    [Category("事件链接"), DisplayName("启用事件 ID")]
    public string Enable { get => Links(1); set => SetLinks(1, value); }
    [Category("事件链接"), DisplayName("调用事件 ID")]
    public string Invoke { get => Links(2); set => SetLinks(2, value); }
    [Category("事件链接"), DisplayName("删除事件 ID（不可重新启用）")]
    public string Delete { get => string.Join(",", Event?.DeleteLinks ?? []); set { int[] ids = Parse(value); if (ids.Length > 100 || ids.Any(id => game.State.Events.All(e => e.Id != id))) throw new ArgumentException("删除目标不存在或超过100项。"); if (Event != null) Event.DeleteLinks = ids; } }
    private string Links(int index) => string.Join(",", Event?.Links[index] ?? []);
    private void SetLinks(int index, string value)
    {
        int[] ids = Parse(value);
        if (ids.Length > 100 || ids.Any(id => game.State.Events.All(e => e.Id != id))) throw new ArgumentException("链接中的事件 ID 不存在或数量超过 100。");
        if (Event != null) Event.Links[index] = ids;
    }
    private static int[] Parse(string value) => value.Split([',', '，', ' ', ';'], StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
}
