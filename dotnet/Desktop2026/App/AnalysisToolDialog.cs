namespace Khcm.Desktop;

internal sealed class AnalysisToolDialog : ThemedDialog
{
    private readonly List<(AccordionHeader Header, Panel Body)> sections = [];
    private int expanded = -1;
    private readonly MotionClock accordion;
    private readonly TableLayoutPanel groupList;
    private (Panel Body, int From, int To)[] changing = [];

    internal Action? SelectedTool { get; private set; }

    internal AnalysisToolDialog(TreeNodeCollection groups) : base("분석 도구 선택")
    {
        ShowClose = true;
        accordion = new MotionClock(ApplyAccordion, animateTabs: true, owner: this);
        var list = groupList = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Top, Margin = Padding.Empty };
        list.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (TreeNode group in groups)
        {
            var index = sections.Count;
            var header = new AccordionHeader(group.Text);
            header.Click += (_, _) => Expand(expanded == index ? -1 : index, animate: true);
            var tools = new TableLayoutPanel
            {
                ColumnCount = 1, AutoSize = true, Dock = DockStyle.Top, Margin = Padding.Empty,
                Padding = new Padding(18, 1, 0, 3),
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

    private void Expand(int index, bool animate = false)
    {
        var motion = animate && Visible && MotionClock.Allowed;
        var heights = new List<(Panel Body, int From, int To)>();
        groupList.SuspendLayout();
        try
        {
            expanded = index;
            for (var i = 0; i < sections.Count; i++)
            {
                var (header, body) = sections[i];
                var open = i == expanded;
                header.Expanded = open;
                if (!motion || !open && !body.Visible)
                {
                    body.MaximumSize = Size.Empty;
                    body.Visible = open;
                    continue;
                }
                var start = body.Visible ? body.Height : 0;
                body.MaximumSize = Size.Empty;
                body.Visible = true;
                var width = Math.Max(1, groupList.ClientSize.Width);
                var target = open ? body.GetPreferredSize(new Size(width, 0)).Height : 0;
                heights.Add((body, start, target));
            }
            changing = heights.ToArray();
            if (changing.Length > 0)
            {
                accordion.Start(MotionClock.Normal);
                ApplyAccordion();
            }
        }
        finally { groupList.ResumeLayout(); }
    }

    private void ApplyAccordion()
    {
        var progress = accordion.At(MotionClock.Normal, 0, MotionClock.InOut);
        groupList.SuspendLayout();
        try
        {
            foreach (var (body, from, to) in changing)
            {
                if (progress < 1)
                {
                    var height = Math.Max(1, (int)Math.Round(from + (to - from) * progress));
                    body.MaximumSize = new Size(0, height);
                }
                else
                {
                    body.MaximumSize = Size.Empty;
                    body.Visible = to > 0;
                }
            }
            if (progress >= 1) changing = [];
        }
        finally { groupList.ResumeLayout(); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) accordion.Dispose();
        base.Dispose(disposing);
    }

    internal sealed class AccordionHeader : AccentButton
    {
        private bool expanded;
        private readonly MotionClock chevron;
        private double from;
        internal bool Expanded
        {
            get => expanded;
            set
            {
                if (expanded == value) return;
                from = Turn;
                expanded = value;
                chevron.Start(MotionClock.Normal);
                AccessibleDescription = value ? "펼쳐짐. 누르면 접습니다." : "접힘. 누르면 펼칩니다.";
                Invalidate();
            }
        }

        internal AccordionHeader(string title)
        {
            chevron = new MotionClock(Invalidate, animateTabs: true, owner: this);
            AccessibleDescription = "접힘. 누르면 펼칩니다.";
            Text = title;
            TextAlign = ContentAlignment.MiddleLeft;
            Padding = new Padding(8, 1, 26, 1);
            Dock = DockStyle.Top;
            Height = 36;
            Margin = new Padding(0, 0, 0, 6);
        }

        private double Turn => from + ((expanded ? 1d : 0d) - from) *
            chevron.At(MotionClock.Normal, 0, MotionClock.InOut);

        protected override void Dispose(bool disposing)
        {
            if (disposing) chevron.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var center = new Point(Width - DesktopTheme.Px(this, 18), Height / 2);
            var half = DesktopTheme.Px(this, 4);
            var state = e.Graphics.Save();
            e.Graphics.TranslateTransform(center.X, center.Y);
            e.Graphics.RotateTransform((float)(180 * Turn));
            using var pen = new Pen(DesktopTheme.CustomColors ? Color.White : SystemColors.ControlText,
                Math.Max(1.2f, DesktopTheme.Px(this, 1)));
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
            Padding = new Padding(36, 1, 5, 1);
            Dock = DockStyle.Top;
            Height = 34;
            Margin = new Padding(0, 0, 0, 5);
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

        private void FitPadding() => Padding = new Padding(DesktopTheme.Px(this, 38), 1, DesktopTheme.Px(this, 5), 1);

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
