namespace Khcm.Desktop;

internal sealed class AnalysisToolDialog : ThemedDialog
{
    private readonly RoundedButton? firstTool;

    internal Action? SelectedTool { get; private set; }

    internal AnalysisToolDialog(TreeNodeCollection groups) : base("분석 도구 선택")
    {
        ShowClose = true;
        var grid = new TableLayoutPanel
        {
            ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Margin = Padding.Empty,
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (var i = 0; i < groups.Count; i++)
        {
            var group = groups[i];
            var list = new TableLayoutPanel
            {
                ColumnCount = 1, AutoSize = true, Dock = DockStyle.Top, Margin = Padding.Empty,
            };
            list.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (TreeNode tool in group.Nodes)
            {
                if (tool.Tag is not Action open) continue;
                var button = new ToolButton(tool);
                button.Click += (_, _) =>
                {
                    SelectedTool = open;
                    DialogResult = DialogResult.OK;
                };
                firstTool ??= button;
                list.Controls.Add(button);
            }
            grid.Controls.Add(new RoundedGroupBox
            {
                Text = group.Text, Dock = DockStyle.Fill, AutoSize = true,
                Margin = new Padding(i % 2 == 0 ? 0 : 6, 0, i % 2 == 0 ? 6 : 0, 8),
                Controls = { list },
            }, i % 2, i / 2);
        }
        Body.Controls.Add(grid);
        var cancel = DialogButton("취소", DialogResult.Cancel);
        Buttons.Controls.Add(cancel);
        CancelButton = cancel;
    }

    internal sealed class ToolButton : RoundedButton
    {
        internal string? Glyph { get; }

        internal ToolButton(TreeNode tool)
        {
            Glyph = Glyphs.ForAnalysis(tool.Name);
            Text = tool.Text;
            TextAlign = ContentAlignment.MiddleLeft;
            Padding = new Padding(36, 1, 5, 1);
            Dock = DockStyle.Top;
            Height = 34;
            Margin = new Padding(0, 0, 0, 5);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Glyph is null) return;
            var size = DesktopTheme.Px(this, 17);
            var ink = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.ControlText;
            Glyphs.Draw(e.Graphics, Glyph, new RectangleF(DesktopTheme.Px(this, 15), (Height - size) / 2f, size, size), ink);
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var area = Screen.FromControl(Owner ?? this).WorkingArea;
        var width = Math.Min(DesktopTheme.Px(this, 540), area.Width - DesktopTheme.Px(this, 24));
        FitHeight(width);
        var availableHeight = area.Height - DesktopTheme.Px(this, 24);
        if (ClientSize.Height > availableHeight)
        {
            ClientSize = new Size(width, availableHeight);
            Body.AutoSize = false;
            Body.AutoScroll = true;
        }
        ActiveControl = firstTool;
    }
}
