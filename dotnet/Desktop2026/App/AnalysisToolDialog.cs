namespace Khcm.Desktop;

internal sealed class AnalysisToolDialog : ThemedDialog
{
    private readonly List<(AccordionHeader Header, Panel Body)> sections = [];
    private int expanded = -1;
    private readonly TableLayoutPanel groupList;

    internal Action? SelectedTool { get; private set; }

    internal AnalysisToolDialog(TreeNodeCollection groups) : base("분석 도구 선택")
    {
        ShowClose = true;
        var list = groupList = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Top, Margin = Padding.Empty };
        list.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (TreeNode group in groups)
        {
            var index = sections.Count;
            var header = new AccordionHeader(group.Text);
            header.Click += (_, _) => Expand(expanded == index ? -1 : index);
            var tools = new TableLayoutPanel
            {
                ColumnCount = 1, AutoSize = true, Dock = DockStyle.Top, Margin = Padding.Empty,
                Padding = new Padding(16, 0, 0, 4),
            };
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (TreeNode tool in group.Nodes)
            {
                if (tool.Tag is not Action open) continue;
                var button = new ToolButton(tool);
                button.Click += (_, _) =>
                {
                    SelectedTool = open;
                    DialogResult = DialogResult.OK;
                };
                tools.Controls.Add(button);
            }
            var area = new Panel { Dock = DockStyle.Top, AutoSize = true, Visible = false, Margin = Padding.Empty,
                Controls = { tools } };
            sections.Add((header, area));
            list.Controls.Add(header);
            list.Controls.Add(area);
        }
        Body.Controls.Add(list);
        var cancel = DialogButton("취소", DialogResult.Cancel);
        Buttons.Controls.Add(cancel);
        CancelButton = cancel;
    }

    private void Expand(int index)
    {
        groupList.SuspendLayout();
        try
        {
            expanded = index;
            for (var i = 0; i < sections.Count; i++)
            {
                var (header, body) = sections[i];
                header.Expanded = body.Visible = i == expanded;
            }
        }
        finally { groupList.ResumeLayout(); }
    }

    internal sealed class AccordionHeader : AccentButton
    {
        private bool expanded;
        internal bool Expanded
        {
            get => expanded;
            set
            {
                if (expanded == value) return;
                expanded = value;
                AccessibleDescription = value ? "펼쳐짐. 누르면 접습니다." : "접힘. 누르면 펼칩니다.";
                Invalidate();
            }
        }

        internal AccordionHeader(string title)
        {
            AccessibleDescription = "접힘. 누르면 펼칩니다.";
            Text = title;
            TextAlign = ContentAlignment.MiddleLeft;
            Padding = new Padding(8, 0, 32, 0);
            Dock = DockStyle.Top;
            Height = 32;
            Margin = new Padding(0, 0, 0, 8);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var center = new Point(Width - DesktopTheme.Px(this, 18), Height / 2); // grid-exempt: 선·글리프 내부 및 그림자
            var half = DesktopTheme.Px(this, 4);
            var state = e.Graphics.Save();
            e.Graphics.TranslateTransform(center.X, center.Y);
            if (expanded) e.Graphics.RotateTransform(180);
            using var pen = new Pen(DesktopTheme.CustomColors ? Color.White : SystemColors.ControlText,
                Math.Max(1.2f, DesktopTheme.Px(this, 1))); // grid-exempt: 선·글리프 내부 및 그림자
            e.Graphics.DrawLines(pen, new Point[]
            {
                new Point(-half, -half / 2),
                new Point(0, half / 2),
                new Point(half, -half / 2),
            });
            e.Graphics.Restore(state);
        }
    }

    internal sealed class ToolButton : RoundedButton
    {
        internal string? Glyph { get; }

        internal ToolButton(TreeNode tool)
        {
            Glyph = Glyphs.ForAnalysis(tool.Name);
            Text = WorkspaceWindow.ToolSelectionLabel(tool);
            TextAlign = ContentAlignment.MiddleLeft;
            Padding = new Padding(40, 0, 4, 0);
            Dock = DockStyle.Top;
            Height = 32;
            Margin = new Padding(0, 0, 0, 4);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            FitPadding();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            FitPadding();
        }

        private void FitPadding() => Padding = new Padding(DesktopTheme.Px(this, 40), 0, DesktopTheme.Px(this, 4), 0);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Glyph is null) return;
            var size = DesktopTheme.Px(this, 17); // grid-exempt: 선·글리프 내부 및 그림자
            var ink = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.ControlText;
            Glyphs.Draw(e.Graphics, Glyph, new RectangleF(DesktopTheme.Px(this, 15), (Height - size) / 2f, size, size), ink); // grid-exempt: 선·글리프 내부 및 그림자
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var area = Screen.FromControl(Owner ?? this).WorkingArea;
        var width = Math.Min(DesktopTheme.Px(this, 544), area.Width - DesktopTheme.Px(this, 24));
        // Size for the longest section so switching between sections does not move the dialog.
        var longest = Enumerable.Range(0, sections.Count).MaxBy(i => sections[i].Body.Controls[0].Controls.Count);
        Expand(longest);
        FitHeight(width);
        Expand(0);
        var availableHeight = area.Height - DesktopTheme.Px(this, 24);
        if (ClientSize.Height > availableHeight)
        {
            ClientSize = new Size(width, availableHeight);
            Body.AutoSize = false;
            Body.AutoScroll = true;
        }
        ActiveControl = sections[0].Header;
    }
}
