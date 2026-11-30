using System.Runtime.CompilerServices;

namespace Khcm.Desktop;

internal sealed class AnalysisPresentation
{
    private static readonly ConditionalWeakTable<Form, AnalysisPresentation> Presentations = new();
    internal static AnalysisPresentation? Get(Form form) => Presentations.TryGetValue(form, out var state) ? state : null;
    // Every analysis tool has the result panel at the right of the workspace (as 신호교차로 has had).
    internal static void Ensure(Form form) => Presentations.GetOrCreateValue(form);

    internal static void Clear(Form form) => Set(form, null, null);

    // Key results of a tool: the grade is the value of the first "서비스수준" figure when it is A–F.
    internal static void Publish(Form form, string basis, params (string Label, string Value)[] metrics)
    {
        var grade = metrics.Where(metric => metric.Label.Contains("서비스수준", StringComparison.Ordinal))
            .Select(metric => metric.Value.Trim()).FirstOrDefault(value => value is "A" or "B" or "C" or "D" or "E" or "F");
        Set(form, grade, basis, metrics);
    }

    // The first rows of a "항목 | 값 | 단위" result table (보행자, 자전거).
    internal static void Publish(Form form, string basis, DataGridView grid, int count = 5) =>
        Publish(form, basis, grid.Rows.Cast<DataGridViewRow>()
            .Where(row => !row.IsNewRow && Convert.ToString(row.Cells[0].Value) != "계산 기준").Take(count).Select(row =>
        {
            string Text(int column) => column < row.Cells.Count ? Convert.ToString(row.Cells[column].Value) ?? "" : "";
            var unit = Text(2);
            return (unit.Length == 0 ? Text(0) : $"{Text(0)} ({unit})", Text(1));
        }).Where(metric => metric.Item1.Length > 0).ToArray());

    internal static void Set(Form form, string? grade, string? basis, params (string Label, string Value)[] metrics)
    {
        var state = Presentations.GetOrCreateValue(form);
        state.Grade = grade;
        state.Basis = basis;
        state.Metrics = metrics;
        (form.Parent?.FindForm() as WorkspaceWindow)?.PresentationChanged(form);
    }

    internal string? Grade { get; private set; }
    internal string? Basis { get; private set; }
    internal (string Label, string Value)[] Metrics { get; private set; } = [];

    internal static Control Cards(params (string Label, string Value)[] metrics)
    {
        var layout = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = true,
            Margin = new Padding(0, 0, 0, 12), AccessibleName = "분석 요약", AccessibleRole = AccessibleRole.Grouping };
        for (var i = 0; i < metrics.Length; i++)
        {
            var (label, value) = metrics[i];
            layout.Controls.Add(new ResultCard(label, value, i * DesktopTheme.Stagger));
        }
        return layout;
    }

    internal sealed class ResultCard : Control
    {
        private readonly string label, value;
        private readonly int delay;
        private readonly MotionClock motion;
        private readonly Font valueFont;
        private bool shown;

        internal ResultCard(string label, string value, int delay)
        {
            this.label = label;
            this.value = value;
            this.delay = delay;
            Size = new Size(212, 82);
            Margin = new Padding(0, 0, 12, 9);
            AccessibleName = $"{label}, {value}";
            AccessibleRole = AccessibleRole.StaticText;
            TabStop = false;
            valueFont = new Font(Font.FontFamily, 18, FontStyle.Bold);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            motion = new MotionClock(Invalidate);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible || shown || motion is null || FindForm()?.Visible != true) return;
            shown = true;
            motion.Start(600 + delay);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var progress = motion.At(600, delay, MotionClock.Spring);
            var background = DesktopTheme.CustomColors ? DesktopTheme.Background : SystemColors.Control;
            var surface = DesktopTheme.CustomColors ? DesktopTheme.GradeColor(value) ?? DesktopTheme.Surface : SystemColors.Window;
            var ink = DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText;
            var border = DesktopTheme.CustomColors ? DesktopTheme.Border : SystemColors.WindowText;
            var bounds = ClientRectangle;
            if (DesktopTheme.CustomColors)
            {
                var gutter = DesktopTheme.Px(this, 5);
                bounds = Rectangle.FromLTRB(gutter, gutter, Width - gutter, Height - gutter - DesktopTheme.Px(this, 2));
            }
            bounds.Inflate(-(int)(Width * .03 * (1 - progress)), -(int)(Height * .03 * (1 - progress)));
            bounds.Offset(0, (int)(DesktopTheme.Px(this, 16) * (1 - progress)));
            var radius = DesktopTheme.Px(this, DesktopTheme.Radius);
            // Light shadow under the card, as in the layout reference.
            DesktopTheme.DrawShadow(e.Graphics, bounds, radius, DesktopTheme.Px(this, 5), DesktopTheme.Px(this, 2),
                DesktopTheme.Text, (int)(30 * Math.Clamp(progress, 0, 1)));
            DesktopTheme.Round(e.Graphics, bounds, radius,
                DesktopTheme.Blend(background, surface, progress), DesktopTheme.Blend(background, border, progress));
            var inset = DesktopTheme.Px(this, 12);
            var heading = new Rectangle(bounds.X + inset, bounds.Y + 7, Math.Max(1, bounds.Width - inset * 2), bounds.Height / 2);
            var number = new Rectangle(heading.X, heading.Bottom - 2, heading.Width, Math.Max(1, bounds.Height / 2 - 8));
            TextRenderer.DrawText(e.Graphics, label, Font, heading, DesktopTheme.Blend(background, ink, progress),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            // Key values are emphasised in the accent; a value on a grade colour keeps the dark ink.
            var valueInk = DesktopTheme.CustomColors && DesktopTheme.GradeColor(value) is null ? DesktopTheme.AccentText : ink;
            TextRenderer.DrawText(e.Graphics, value, valueFont, number, DesktopTheme.Blend(background, valueInk, progress),
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { motion.Dispose(); valueFont.Dispose(); }
            base.Dispose(disposing);
        }
    }
}

internal sealed class ResultSidebar : Panel
{
    private readonly TableLayoutPanel body = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
    private readonly Label title = new() { Dock = DockStyle.Top, AutoSize = true, Text = "분석 결과" };
    private readonly Label status = new() { Dock = DockStyle.Top, AutoSize = true };
    private readonly LosBadge badge = new();
    private readonly FlowLayoutPanel grades = new() { Dock = DockStyle.Top, AutoSize = true, WrapContents = false };
    private readonly TableLayoutPanel metrics = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
    private readonly RoundedButton export = new() { Text = "결과 CSV 내보내기", AutoSize = true };
    private readonly MotionClock motion;
    private (string Label, string Value)[]? lastMetrics;
    private Font? headingFont;
    private bool shown;
    internal event EventHandler? ExportRequested;

    internal ResultSidebar()
    {
        if (DesktopTheme.CustomColors) BackColor = DesktopTheme.Surface;
        AccessibleName = "분석 결과 및 내보내기";
        AccessibleRole = AccessibleRole.Grouping;
        AutoScroll = true;
        Padding = new Padding(20);
        headingFont = new Font(Font, FontStyle.Bold);
        title.Font = headingFont;
        status.Margin = new Padding(0, 7, 0, 13);
        export.Margin = new Padding(0, 13, 0, 0);
        export.Click += (_, _) => ExportRequested?.Invoke(this, EventArgs.Empty);
        metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        foreach (var control in new Control[] { title, status, badge, grades, metrics, export }) body.Controls.Add(control);
        Controls.Add(body);
        motion = new MotionClock(Animate);
    }

    internal void Present()
    {
        if (shown) return;
        shown = true;
        motion.Start(650);
        Animate();
    }

    private void Animate()
    {
        var inset = DesktopTheme.Px(this, 20);
        var offset = (int)(DesktopTheme.Px(this, 32) * (1 - motion.At(500, 150, MotionClock.Sheet)));
        Padding = new Padding(inset + offset, inset, inset, inset);
    }

    internal void Update(AnalysisPresentation state, bool resultsTab, bool canExport)
    {
        title.Text = resultsTab && canExport ? "결과 및 내보내기" : "분석 결과";
        status.Text = state.Basis ?? "분석 실행 후 결과가 표시됩니다.";
        badge.UpdateGrade(state.Grade);
        var hasGrade = !string.IsNullOrEmpty(state.Grade);
        grades.Visible = badge.Visible = hasGrade;
        if (!ReferenceEquals(state.Metrics, lastMetrics))
        {
            lastMetrics = state.Metrics;
            body.SuspendLayout();
            foreach (Control child in metrics.Controls.Cast<Control>().Concat(grades.Controls.Cast<Control>()).ToArray())
                child.Dispose();
            metrics.RowCount = 0;
            if (hasGrade)
            {
                foreach (var value in new[] { "A", "B", "C", "D", "E", "F" })
                {
                    var selected = value == state.Grade;
                    grades.Controls.Add(new Label
                    {
                        Text = selected ? $"[{value}]" : value, Width = DesktopTheme.Px(this, 41), Height = DesktopTheme.Px(this, 27),
                        TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(0, 0, 3, 10),
                        BackColor = DesktopTheme.CustomColors ? DesktopTheme.GradeColor(value)!.Value : SystemColors.Window,
                        ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText,
                        AccessibleName = selected ? $"선택된 서비스수준 {value}" : $"서비스수준 {value}",
                    });
                }
            }
            foreach (var (label, value) in state.Metrics)
            {
                var row = metrics.RowCount++;
                metrics.Controls.Add(new Label { Text = label, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 6, 10, 6) }, 0, row);
                metrics.Controls.Add(new Label { Text = value, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 6, 0, 6),
                    TextAlign = ContentAlignment.MiddleRight }, 1, row);
            }
            body.ResumeLayout();
        }
        export.Visible = resultsTab && canExport;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { motion.Dispose(); headingFont?.Dispose(); }
        base.Dispose(disposing);
    }

    private sealed class LosBadge : Control
    {
        private readonly MotionClock motion;
        private readonly Font gradeFont;
        private string? grade;

        internal LosBadge()
        {
            Size = new Size(88, 88);
            Margin = new Padding(0, 0, 0, 12);
            AccessibleRole = AccessibleRole.StaticText;
            TabStop = false;
            gradeFont = new Font(Font.FontFamily, 39, FontStyle.Bold);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            motion = new MotionClock(Invalidate);
        }

        internal void UpdateGrade(string? value)
        {
            if (grade == value) return;
            grade = value;
            AccessibleName = $"서비스수준 {value}";
            if (value is not null) motion.Start(1000);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (grade is null) return;
            var progress = motion.At(700, 300, MotionClock.Spring);
            var ink = DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText;
            var fill = DesktopTheme.CustomColors ? DesktopTheme.GradeColor(grade) ?? DesktopTheme.Surface : SystemColors.Window;
            var background = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window;
            var bounds = ClientRectangle;
            bounds.Inflate(-(int)(Width * .03 * (1 - progress)), -(int)(Height * .03 * (1 - progress)));
            bounds.Offset(0, (int)(DesktopTheme.Px(this, 16) * (1 - progress)));
            var outline = DesktopTheme.Blend(background, ink, progress);
            DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(this, DesktopTheme.Radius),
                DesktopTheme.Blend(background, fill, progress), outline, DesktopTheme.Px(this, 3));
            TextRenderer.DrawText(e.Graphics, grade, gradeFont, bounds, outline,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { motion.Dispose(); gradeFont.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
