using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed record MissionChoice(int Index, string Label)
{
    public override string ToString() => Label;

    public static string Name(LegacyContent content, int index)
    {
        if (index == 0) return "自由巡航";
        if (index is 1 or 2) return "任务 01 · 教学（" + (index == 1 ? "真实" : "街机") + "）";
        // Original m.r selects the resource, m.var_short_arr_m selects its
        // briefing, and a.var_byte_a + 1 is the displayed career number.
        // The two PC tutorial entries represent the same first career stage.
        string briefing = content.Missions[index].Briefing;
        int dateEnd = briefing.IndexOf(' ');
        string date = dateEnd > 0 && char.IsDigit(briefing[0]) ? " · " + briefing[..dateEnd] : "";
        return $"任务 {index - 1:00}{date}";
    }

    public static MissionChoice[] Ordered(LegacyContent content, bool includeFree = true)
        => content.Missions.Select((mission, index) => new { mission, index })
            .Where(item => includeFree || item.index != 0)
            // Content order already follows the recovered original m.r table.
            // Never sort resource filenames or change the persisted indices.
            .OrderBy(item => item.index)
            .Select(item => new MissionChoice(item.index, Name(content, item.index))).ToArray();
}
