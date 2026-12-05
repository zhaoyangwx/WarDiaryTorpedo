using Torpedo.Core;

namespace Torpedo.Desktop;

internal static class EventTextDialog
{
    private sealed record Entry(int Id, string Text)
    {
        public override string ToString() => $"[{Id:000}] {Text.Replace("\r", " ").Replace("\n", " ")}";
    }
    public static bool Edit(IWin32Window owner, LegacyContent content, OriginalArt art, RuntimeEvent item)
    {
        using var window = new Form { Icon = GameIcon.Value, Text = $"事件 #{item.Id} · 文字与原版索引", ClientSize = new(1100, 800),
            AutoScaleMode = AutoScaleMode.Dpi, StartPosition = FormStartPosition.CenterParent, Font = new Font("Microsoft YaHei UI", 11) };
        EventSettingsDialog.FitToScreen(window);
        var split = new SplitContainer { Dock = DockStyle.Fill, Size = new(1100, 700), SplitterDistance = 440 };
        var search = new TextBox { Dock = DockStyle.Top, PlaceholderText = "搜索原版文字内容或索引编号" };
        var list = new ListBox { Dock = DockStyle.Fill, HorizontalScrollbar = true, IntegralHeight = false };
        split.Panel1.Controls.Add(list); split.Panel1.Controls.Add(search);
        var right = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 6, ColumnCount = 1, Padding = new Padding(8) };
        right.RowStyles.Add(new(SizeType.AutoSize)); right.RowStyles.Add(new(SizeType.Percent, 45));
        right.RowStyles.Add(new(SizeType.AutoSize)); right.RowStyles.Add(new(SizeType.Percent, 55));
        right.RowStyles.Add(new(SizeType.AutoSize)); right.RowStyles.Add(new(SizeType.AutoSize));
        var original = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
        var custom = new TextBox { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, MaxLength = 20000, Text = item.CustomText };
        var useOriginal = new RadioButton { Text = "沿用左侧选中的原版文字", AutoSize = true, Checked = item.CustomText.Length == 0 };
        var useCustom = new RadioButton { Text = "使用自定义文字（可换行）", AutoSize = true, Checked = item.CustomText.Length > 0 };
        var mode = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true }; mode.Controls.AddRange([useOriginal, useCustom]);
        var copy = new Button { Text = "复制原文到自定义输入框", AutoSize = true };
        copy.Click += (_, _) => { custom.Text = original.Text; useCustom.Checked = true; };
        var priority = new NumericUpDown { Minimum = 0, Maximum = 255, Width = 90, Value = item.Definition.Parameters.Length > 2 ? Math.Clamp(item.Definition.Parameters[2], 0, 255) : 0 };
        var options = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        options.Controls.AddRange([new Label { Text = "目标优先级（0 不更新目标文字）", AutoSize = true }, priority]);
        right.Controls.Add(new Label { Text = $"原版文字全文（{content.Language}，只读）", AutoSize = true }, 0, 0);
        right.Controls.Add(original, 0, 1); right.Controls.Add(mode, 0, 2); right.Controls.Add(custom, 0, 3);
        right.Controls.Add(copy, 0, 4); right.Controls.Add(options, 0, 5); split.Panel2.Controls.Add(right);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        var okay = new OriginalButton(art) { Text = "确认", Size = new(160, 54) };
        var cancel = new OriginalButton(art) { Text = "取消", Size = okay.Size, DialogResult = DialogResult.Cancel };
        buttons.Controls.AddRange([okay, cancel]); window.Controls.Add(split); window.Controls.Add(buttons); window.CancelButton = cancel;
        int initial = item.Definition.Parameters.Length >= 2 ? item.Definition.Parameters[0] * 256 + item.Definition.Parameters[1] : 0;
        var entries = content.Chinese.Select((text, id) => new Entry(id, text)).ToArray();
        list.SelectedIndexChanged += (_, _) => { if (list.SelectedItem is Entry entry) original.Text = entry.Text; };
        void Filter()
        {
            int preferred = list.SelectedItem is Entry current ? current.Id : initial;
            list.BeginUpdate(); list.Items.Clear();
            list.Items.AddRange(entries.Where(e => search.Text.Length == 0 || e.Text.Contains(search.Text, StringComparison.OrdinalIgnoreCase) || e.Id.ToString().Contains(search.Text)).Cast<object>().ToArray());
            int found = list.Items.Cast<Entry>().ToList().FindIndex(e => e.Id == preferred);
            list.SelectedIndex = found >= 0 ? found : list.Items.Count > 0 ? 0 : -1;
            if (list.SelectedIndex < 0) original.Text = "无匹配文字";
            list.EndUpdate();
        }
        search.TextChanged += (_, _) => Filter(); Filter();
        okay.Click += (_, _) =>
        {
            if (list.SelectedItem is not Entry entry) { MessageBox.Show(window, "请选择一条原版文字作为索引。"); return; }
            if (useCustom.Checked && string.IsNullOrWhiteSpace(custom.Text)) { MessageBox.Show(window, "请输入自定义文字，或切换为沿用原文。"); return; }
            item.Definition = item.Definition with { Parameters = [entry.Id / 256, entry.Id % 256, (int)priority.Value] };
            item.CustomText = useCustom.Checked ? custom.Text : ""; window.DialogResult = DialogResult.OK;
        };
        return window.ShowDialog(owner) == DialogResult.OK;
    }
}
