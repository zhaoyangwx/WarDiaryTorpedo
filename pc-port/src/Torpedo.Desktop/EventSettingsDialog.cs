using Torpedo.Core;

namespace Torpedo.Desktop;

internal static class EventSettingsDialog
{
    internal static void FitToScreen(Form window)
    {
        window.AutoScaleDimensions = new SizeF(96, 96);
        window.Shown += (_, _) =>
        {
            var area = System.Windows.Forms.Screen.FromControl(window).WorkingArea;
            window.Size = new(Math.Min(window.Width, area.Width), Math.Min(window.Height, area.Height));
            window.Location = new(Math.Clamp(window.Left, area.Left, area.Right - window.Width), Math.Clamp(window.Top, area.Top, area.Bottom - window.Height));
        };
    }
    internal static readonly string[] Names = ["返航", "补给", "交互／回收", "空袭", "固定雷区", "横幅文字", "命令移动", "激活船只", "任务失败", "任务成功", "随机增援", "水雷", "奖励", "计数器", "离场", "透传", "状态条件", "取消无线电任务", "恢复耐久", "改变行为"];
    private sealed record ShipChoice(int Id, string Name) { public override string ToString() => Name; }
    internal static string Label(RuntimeEvent e) => $"#{e.Id} {Names[Math.Clamp(e.Definition.Type, 0, 19)]}";
    public static bool Edit(IWin32Window owner, Simulation scene, OriginalArt art, RuntimeEvent draft)
    {
        using var window = new Form { Icon = GameIcon.Value, Text = "事件设置 · " + Label(draft), ClientSize = new(1060, 850),
            AutoScaleMode = AutoScaleMode.Dpi, StartPosition = FormStartPosition.CenterParent, Font = new Font("Microsoft YaHei UI", 11) };
        FitToScreen(window);
        var split = new SplitContainer { Dock = DockStyle.Fill, Size = new(1060, 760), SplitterDistance = 550 };
        var form = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(12) };
        split.Panel1.Controls.Add(form);
        var type = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 470 };
        type.Items.AddRange(Names.Cast<object>().ToArray()); type.SelectedIndex = draft.Definition.Type;
        var enabled = new CheckBox { Text = "初始启用", Checked = draft.Enabled, AutoSize = true };
        var flags = new CheckedListBox { Width = 470, Height = 150, CheckOnClick = true };
        string[] flagNames = ["本艇进入区域", "敌舰进入区域", "友舰进入区域", "自动执行", "仅由其他事件调用", "画面目标标记"];
        for (int i = 0; i < flagNames.Length; i++) flags.Items.Add(flagNames[i], (draft.Definition.Flags & (1 << i)) != 0);
        form.Controls.AddRange([new Label { Text = "事件类型", AutoSize = true }, type, enabled, flags]);
        var fields = new FlowLayoutPanel { Width = 485, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        form.Controls.Add(fields);
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var lists = new CheckedListBox[4];
        string[] linkNames = ["禁用这些事件", "启用这些事件", "直接调用这些事件", "删除这些事件"];
        var targets = scene.State.Events.OrderBy(e => e.Id).ToArray();
        for (int i = 0; i < 4; i++)
        {
            var tab = new TabPage(linkNames[i]); lists[i] = new() { Dock = DockStyle.Fill, CheckOnClick = true, HorizontalScrollbar = true };
            foreach (var target in targets) lists[i].Items.Add(Label(target), (i == 3 ? draft.DeleteLinks : draft.Links[i]).Contains(target.Id));
            tab.Controls.Add(lists[i]); tabs.TabPages.Add(tab);
        }
        split.Panel2.Controls.Add(tabs);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8), FlowDirection = FlowDirection.RightToLeft };
        var okay = new OriginalButton(art) { Text = "确认", Size = new(160, 54) };
        var cancel = new OriginalButton(art) { Text = "取消", Size = okay.Size, DialogResult = DialogResult.Cancel };
        buttons.Controls.AddRange([okay, cancel]); window.Controls.Add(split); window.Controls.Add(buttons); window.CancelButton = cancel;
        Action apply = () => { };
        int interaction = draft.Definition.Type == 2 ? draft.Definition.Parameters.FirstOrDefault() : 0;
        int Arg(int index, int fallback = 0) => index < draft.Definition.Parameters.Length ? draft.Definition.Parameters[index] : fallback;
        NumericUpDown Number(string name, int initial, int min = 0, int max = 255)
        {
            fields.Controls.Add(new Label { Text = name, AutoSize = true, MaximumSize = new(460, 0) });
            var input = new NumericUpDown { Minimum = min, Maximum = max, Value = Math.Clamp(initial, min, max), Width = 440 };
            fields.Controls.Add(input); return input;
        }
        ComboBox Ship(int parameter)
        {
            fields.Controls.Add(new Label { Text = "目标船只", AutoSize = true });
            var input = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 440 };
            input.Items.Add(new ShipChoice(-1, "触发此事件的单位"));
            foreach (var ship in scene.State.Vessels.OrderBy(s => s.Id)) input.Items.Add(new ShipChoice(ship.Id, $"#{ship.Id} {scene.VesselName(ship.Type)} ({ship.Position.X:0},{ship.Position.Y:0})"));
            int id = Arg(parameter) == 255 ? -1 : draft.ShipOffset + Arg(parameter);
            input.SelectedIndex = Math.Max(0, input.Items.Cast<ShipChoice>().ToList().FindIndex(s => s.Id == id)); fields.Controls.Add(input); return input;
        }
        int Target(ComboBox input)
        {
            int id = ((ShipChoice)input.SelectedItem!).Id;
            if (id < 0) return 255;
            draft.ShipOffset = id; return 0;
        }
        void Parameters(params int[] values) => draft.Definition = draft.Definition with { Parameters = values };
        void Build()
        {
            fields.SuspendLayout(); fields.Controls.Clear(); int kind = type.SelectedIndex; apply = () => Parameters();
            switch (kind)
            {
                case 1:
                    var supply = Number("补给保留参数", Arg(0)); apply = () => Parameters((int)supply.Value); break;
                case 2:
                    var mode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 440 };
                    mode.Items.AddRange(["区域交互", "接近指定船只", "回收地图物品", "指定船只经过区域"]); mode.SelectedIndex = Math.Clamp(interaction, 0, 3);
                    fields.Controls.Add(new Label { Text = "交互方式", AutoSize = true }); fields.Controls.Add(mode);
                    var rank = Number("目标优先级（0 不作为雷达目标）", draft.Definition.Type == 2 ? draft.Definition.Parameters.LastOrDefault() : 0);
                    if (interaction is 1 or 3)
                    { var ship = Ship(1); apply = () => Parameters(interaction, Target(ship), (int)rank.Value); }
                    else if (interaction == 2)
                    {
                        var sprite = Number("原版物品图像编号", Arg(1) * 256 + Arg(2), 0, 906);
                        apply = () => Parameters(2, (int)sprite.Value / 256, (int)sprite.Value % 256, (int)rank.Value);
                    }
                    else apply = () => Parameters(0, (int)rank.Value);
                    mode.SelectedIndexChanged += (_, _) => { interaction = mode.SelectedIndex; Build(); }; break;
                case 4:
                    var mines = Number("水雷数量（原版最多 15）", Arg(0, 6), 1, 15); apply = () => Parameters((int)mines.Value); break;
                case 5:
                    var editText = new Button { Text = "查看原文／编辑横幅文字…", AutoSize = true };
                    var preview = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Width = 440, Height = 180 };
                    void Preview()
                    {
                        int id = Arg(0) * 256 + Arg(1);
                        preview.Text = draft.CustomText.Length > 0 ? "自定义：\r\n" + draft.CustomText : $"原文 [{id}]：\r\n" + (id < scene.Content.Chinese.Length && id >= 0 ? scene.Content.Chinese[id] : "尚未选择原文");
                    }
                    Preview(); editText.Click += (_, _) => { if (EventTextDialog.Edit(window, scene.Content, art, draft)) Preview(); };
                    fields.Controls.Add(editText); fields.Controls.Add(preview);
                    apply = () => { if (draft.Definition.Parameters.Length < 3) Parameters(0, 0, 0); }; break;
                case 6:
                    var move = Ship(0); var x = Number("移动目的地 X（世界坐标，12 单位网格）", Arg(1) * 12, 0, 3060);
                    var y = Number("移动目的地 Y（世界坐标，12 单位网格）", Arg(2) * 12, 0, 3060);
                    apply = () => Parameters(Target(move), (int)x.Value / 12, (int)y.Value / 12); break;
                case 7: case 14:
                    var active = Ship(0); apply = () => Parameters(Target(active)); break;
                case 9:
                    var priority = Number("成功区域目标优先级", Arg(0)); apply = () => Parameters((int)priority.Value); break;
                case 10:
                    var chance = Number("每次刷新概率（%）", Arg(0, 50), 0, 100); var interval = Number("刷新间隔（秒）", Arg(1, 10), 1);
                    apply = () => Parameters((int)chance.Value, (int)interval.Value); break;
                case 13:
                    var count = Number("需要触发的次数", draft.Definition.Type == 13 ? draft.Counter : 1, 1);
                    apply = () => { draft.Counter = (int)count.Value; Parameters(draft.Counter); }; break;
                case 16:
                    var state = Number("所需状态（5水面、6潜望、7深潜；其他单位使用行为编号）", Arg(0, 5), 0, 13);
                    var inverse = new CheckBox { Text = "反向：状态相同时触发", AutoSize = true, Checked = Arg(1) != 0 };
                    var pass = new CheckBox { Text = "只调用后续事件，不阻挡通过", AutoSize = true, Checked = Arg(2) != 0 };
                    fields.Controls.AddRange([inverse, pass]); apply = () => Parameters((int)state.Value, inverse.Checked ? 1 : 0, pass.Checked ? 1 : 0); break;
                case 18:
                    var healed = Ship(0); var percent = Number("恢复到最大耐久的百分比", Arg(1, 100)); apply = () => Parameters(Target(healed), (int)percent.Value); break;
                case 19:
                    var changed = Ship(1); var behavior = Number("新行为（0停止、1停泊、2巡逻、3进港、4编队、9追击、10前往目的地）", Arg(0), 0, 13);
                    apply = () => Parameters((int)behavior.Value, Target(changed)); break;
                default:
                    fields.Controls.Add(new Label { Text = kind == 3 ? "仅在水面生成空袭；所有深度均执行链接。" : "此类型无需额外参数，通过右侧勾选后续事件。", AutoSize = true, MaximumSize = new(450, 0) }); break;
            }
            fields.ResumeLayout(true);
        }
        type.SelectedIndexChanged += (_, _) => Build(); Build();
        okay.Click += (_, _) =>
        {
            apply(); int bits = 0; for (int i = 0; i < flags.Items.Count; i++) if (flags.GetItemChecked(i)) bits |= 1 << i;
            draft.Definition = draft.Definition with { Type = type.SelectedIndex, Active = enabled.Checked, Flags = bits };
            draft.Enabled = enabled.Checked;
            for (int i = 0; i < 3; i++) draft.Links[i] = lists[i].CheckedIndices.Cast<int>().Select(index => targets[index].Id).ToArray();
            draft.DeleteLinks = lists[3].CheckedIndices.Cast<int>().Select(index => targets[index].Id).ToArray();
            window.DialogResult = DialogResult.OK;
        };
        return window.ShowDialog(owner) == DialogResult.OK;
    }
}
