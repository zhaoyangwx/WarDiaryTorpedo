const fs=require('fs');function edit(n,fn){let p='pc-port/src/Torpedo.'+n+'.cs',s=fs.readFileSync(p,'utf8'),cr=s.includes('\r\n');s=s.replaceAll('\r','');fn((a,b)=>{if(!s.includes(a))throw Error(a);s=s.replace(a,()=>b)});fs.writeFileSync(p,cr?s.replaceAll('\n','\r\n'):s)}
edit('Desktop/MainMenu',r=>{
r('var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(Px(16)) }; settings.Controls.Add(panel);',`var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, GrowStyle = TableLayoutPanelGrowStyle.AddRows,
            AutoScroll = true, Padding = new Padding(Px(12))
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.SuspendLayout();
        settings.Controls.Add(panel);`)
for(let w of [540,260,540])r('ComboBoxStyle.DropDownList, Width = '+w+' };','ComboBoxStyle.DropDownList };')
r(`        foreach (Control item in panel.Controls)
        {
            item.Margin = new Padding(Px(3));
            if (!item.AutoSize) item.Width = Px(item.Width);
        }`,`        int contentWidth = 0, contentHeight = panel.Padding.Vertical;
        foreach (Control item in panel.Controls)
        {
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            item.Margin = new Padding(Px(3));
            item.Anchor = AnchorStyles.Left;
            int width;
            if (item is ComboBox combo)
            {
                combo.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                width = combo.Items.Cast<object>().Max(option =>
                    TextRenderer.MeasureText(combo.GetItemText(option), combo.Font).Width) + Px(26);
                combo.DropDownWidth = width;
            }
            else
            {
                if (!item.AutoSize) item.Width = Px(item.Width);
                width = item.AutoSize ? item.GetPreferredSize(Size.Empty).Width : item.Width;
            }
            contentWidth = Math.Max(contentWidth, width + item.Margin.Horizontal);
            contentHeight += item.GetPreferredSize(Size.Empty).Height + item.Margin.Vertical;
        }
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowCount = panel.Controls.Count + 1;`)
r(`        var preferred = panel.GetPreferredSize(Size.Empty);
        settings.ClientSize = new(Math.Min(area.Width * 9 / 10, Math.Max(Px(600), preferred.Width + Px(24))),
            Math.Min(area.Height * 9 / 10, preferred.Height + apply.Height + Px(12)));`,`        int height = contentHeight + apply.Height;
        int scrollbar = height > area.Height * 9 / 10 ? SystemInformation.VerticalScrollBarWidth : 0;
        settings.ClientSize = new(Math.Min(area.Width * 9 / 10, contentWidth + panel.Padding.Horizontal + scrollbar),
            Math.Min(area.Height * 9 / 10, height));
        panel.ResumeLayout(true);`)
r('            snapshot.Save(Path.Combine(directory, "settings.png"));',`            snapshot.Save(Path.Combine(directory, "settings.png"));
            var combos = settings.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<ComboBox>().ToArray();
            int initialWidth = combos.First().Width;
            settings.Width += 120;
            if (combos.Length != 3 || combos.Any(combo => combo.Width != initialWidth + 120))
                throw new InvalidOperationException("设置下拉框未随窗口伸缩");
            settings.Width -= 120;
            if (combos.Any(combo => combo.Width != initialWidth))
                throw new InvalidOperationException("设置下拉框缩窄后宽度错误");`)
})
