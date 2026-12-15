using System.ComponentModel;
namespace Torpedo.Core;

public sealed record TubeLayout(int Front = 6, int Rear = 0);
[TypeConverter(typeof(ExpandableObjectConverter))]
public sealed class SubmarineParameters
{
    [DisplayName("最大航速（节）")]
    public double MaximumSpeed { get; set; } = 15;
    [DisplayName("转向速度（原版单位）")]
    public double TurnRate { get; set; } = 120;
    [DisplayName("最大耐久度")]
    public double MaximumHealth { get; set; } = 6;
    [DisplayName("加减速速度")]
    public double Acceleration { get; set; } = 6;
    [DisplayName("潜航速度倍率")]
    public double SubmergedSpeedFactor { get; set; } = .75;
    [DisplayName("发射间隔（秒）")]
    public double LaunchInterval { get; set; } = 1.5;
    [DisplayName("自动模式鱼雷基础伤害")]
    public double AutomaticTorpedoDamage { get; set; } = 5;
    [DisplayName("自动模式鱼雷中心附加伤害")]
    public double AutomaticTorpedoBonusDamage { get; set; } = 6;
    [DisplayName("手动模式鱼雷基础伤害")]
    public double ManualTorpedoDamage { get; set; } = 8;
    [DisplayName("手动模式鱼雷中心附加伤害")]
    public double ManualTorpedoBonusDamage { get; set; } = 8;
    [DisplayName("自动模式鱼雷速度")]
    public double AutomaticTorpedoSpeed { get; set; } = 120;
    [DisplayName("手动模式鱼雷速度")]
    public double ManualTorpedoSpeed { get; set; } = 40;
    [DisplayName("自动模式鱼雷射程")]
    public double AutomaticTorpedoRange { get; set; } = 120 * 4500d / 1024;
    [DisplayName("手动模式鱼雷射程")]
    public double ManualTorpedoRange { get; set; } = 40 * 4500d / 1024;
    [DisplayName("手动瞄准距离"), Description("主场景手动瞄准线及射界的距离，与鱼雷射程分别设置。")]
    public double ManualAimRange { get; set; } = 88;
    [DisplayName("自动瞄准距离"), Description("自动捕捉目标的最大距离，同时用于自动模式瞄准线和射界。")]
    public double AutomaticAimRange { get; set; } = 176;
    [DisplayName("画外单位图标显示距离"), Description("以我方潜艇为中心的世界距离；范围内且完全离开实际视野的友舰、敌舰显示原版边缘图标。0 为关闭，不影响遇敌或 AI 发现距离。")]
    public double OffscreenMarkerRange { get; set; } = 176;
    [DisplayName("自动捕捉半角（度）")]
    public double AutomaticAimAngle { get; set; } = 22;
    [DisplayName("前管射界半角（度）")]
    public double FrontArc { get; set; } = 45;
    [DisplayName("后管射界半角（度）")]
    public double RearArc { get; set; } = 45;
    [DisplayName("到达目标停车半径")]
    public double ArrivalRadius { get; set; } = 6;
    public static SubmarineParameters Original(int boat) => new()
    {
        MaximumSpeed = OriginalTables.Speed[boat], TurnRate = OriginalTables.TurnRate[boat], MaximumHealth = OriginalTables.Health[boat],
        Acceleration = (OriginalTables.Speed[boat] >> 2) * 2
    };
    public bool Valid() => new[] { MaximumSpeed, TurnRate, MaximumHealth, Acceleration, SubmergedSpeedFactor, LaunchInterval,
        AutomaticTorpedoSpeed, ManualTorpedoSpeed, AutomaticTorpedoRange, ManualTorpedoRange, ManualAimRange, AutomaticAimRange, AutomaticAimAngle, FrontArc, RearArc, ArrivalRadius }.All(double.IsFinite) &&
        new[] { AutomaticTorpedoDamage, AutomaticTorpedoBonusDamage, ManualTorpedoDamage, ManualTorpedoBonusDamage }.All(v => double.IsFinite(v) && v is >= 0 and <= 1000000) &&
        MaximumSpeed is >= 0 and <= 10000 && TurnRate is > 0 and <= 10000 && MaximumHealth is > 0 and <= 1000000 &&
        Acceleration is > 0 and <= 10000 && SubmergedSpeedFactor is >= 0 and <= 10 && LaunchInterval is >= .01 and <= 3600 &&
        AutomaticTorpedoSpeed is > 0 and <= 10000 && ManualTorpedoSpeed is > 0 and <= 10000 && AutomaticTorpedoRange is > 0 and <= 1000000 && ManualTorpedoRange is > 0 and <= 1000000 &&
        ManualAimRange is > 0 and <= 1000000 && AutomaticAimRange is > 0 and <= 1000000 &&
        double.IsFinite(OffscreenMarkerRange) && OffscreenMarkerRange is >= 0 and <= 1000000 &&
        AutomaticAimAngle is >= 0 and <= 180 && FrontArc is > 0 and <= 90 && RearArc is > 0 and <= 90 && ArrivalRadius is > 0 and <= 100;
    public static bool ValidTubes(TubeLayout? layout) => layout != null && layout.Front is >= 0 and <= 4096 && layout.Rear is >= 0 and <= 4096;
}

public enum NoticeMode { OriginalPause, Timed }
public enum NoticeAction { None, ReturnToBase }
public sealed record MissionNotice(string Text, NoticeAction Action = NoticeAction.None)
{
    public bool RequiresChoice => Action != NoticeAction.None;
}
