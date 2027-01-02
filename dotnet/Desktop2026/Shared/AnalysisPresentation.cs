using Khcm.Edition2026;
using System.Runtime.CompilerServices;

namespace Khcm.Desktop;

internal sealed class AnalysisPresentation
{
    private static readonly ConditionalWeakTable<Form, AnalysisPresentation> Presentations = new();
    internal static AnalysisPresentation? Get(Form form) => Presentations.TryGetValue(form, out var state) ? state : null;
    // Every analysis tool has the result panel at the right of the workspace (as 신호교차로 has had).
    internal static void Ensure(Form form) => Presentations.GetOrCreateValue(form);

    internal static void Clear(Form form) => Set(form, null, null);

    // Key results of a tool: the grade is the value of the first "서비스수준" figure including oversaturated grades.
    internal static void Publish(Form form, string basis, params (string Label, string Value)[] metrics)
    {
        var grade = metrics.Where(metric => metric.Label.Contains("서비스수준", StringComparison.Ordinal))
            .Select(metric => metric.Value.Trim()).FirstOrDefault(value => value is "A" or "B" or "C" or "D" or "E" or "F" or "FF" or "FFF");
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
        // Clearing an already empty presentation does not require rebuilding the sidebar.
        if (basis is null && grade is null && metrics.Length == 0 &&
            state.Basis is null && state.Grade is null && state.Metrics.Length == 0)
            return;
        var wasAnalyzed = state.ResultVersion > 0;
        state.Grade = grade;
        state.Basis = basis;
        state.Metrics = form is SignalWindow or UnsignalizedWindow or RoundaboutWindow or GradeWindow ? metrics
            : metrics.Select(metric => (metric.Label, FacilityResultNumbers.Display(metric.Label, metric.Value))).ToArray();
        if (basis is not null) state.ResultVersion++;
        foreach (var grid in DesktopTheme.Descendants(form).OfType<PresentationGrid>().Where(grid => grid.ReadOnly))
            grid.TrackResultChanges(basis is not null, wasAnalyzed);
        (form.Parent?.FindForm() as WorkspaceWindow)?.PresentationChanged(form);
    }

    internal int ResultVersion { get; private set; }
    internal string? Grade { get; private set; }
    internal string? Basis { get; private set; }
    internal (string Label, string Value)[] Metrics { get; private set; } = [];

    internal static Control Cards(params (string Label, string Value)[] metrics)
    {
        var layout = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = true,
            Margin = new Padding(0, 0, 0, 16), AccessibleName = "분석 요약", AccessibleRole = AccessibleRole.Grouping };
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
            Size = new Size(216, 88);
            Margin = new Padding(0, 0, 16, 8);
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
                var gutter = DesktopTheme.Px(this, 5); // grid-exempt: 선·글리프 내부 및 그림자
                bounds = Rectangle.FromLTRB(gutter, gutter, Width - gutter, Height - gutter - DesktopTheme.Px(this, 2)); // grid-exempt: 선·글리프 내부 및 그림자
            }
            bounds.Inflate(-(int)(Width * .03 * (1 - progress)), -(int)(Height * .03 * (1 - progress)));
            bounds.Offset(0, (int)(DesktopTheme.Px(this, 16) * (1 - progress)));
            var radius = DesktopTheme.Px(this, DesktopTheme.Radius);
            // Light shadow under the card, as in the layout reference.
            DesktopTheme.DrawShadow(e.Graphics, bounds, radius, DesktopTheme.Px(this, 5), DesktopTheme.Px(this, 2), // grid-exempt: 선·글리프 내부 및 그림자
                DesktopTheme.Text, (int)(30 * Math.Clamp(progress, 0, 1)));
            DesktopTheme.Round(e.Graphics, bounds, radius,
                DesktopTheme.Blend(background, surface, progress), DesktopTheme.Blend(background, border, progress));
            var inset = DesktopTheme.Px(this, 16);
            var heading = new Rectangle(bounds.X + inset, bounds.Y + 7, Math.Max(1, bounds.Width - inset * 2), bounds.Height / 2);
            var number = new Rectangle(heading.X, heading.Bottom - 2, heading.Width, Math.Max(1, bounds.Height / 2 - 8));
            CenteredText.Draw(e.Graphics, label, Font, heading, DesktopTheme.Blend(background, ink, progress),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            // Key values are emphasised in the accent; a value on a grade colour keeps the dark ink.
            var valueInk = DesktopTheme.CustomColors && DesktopTheme.GradeColor(value) is null ? DesktopTheme.AccentText : ink;
            CenteredText.Draw(e.Graphics, value, valueFont, number, DesktopTheme.Blend(background, valueInk, progress),
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { motion.Dispose(); valueFont.Dispose(); }
            base.Dispose(disposing);
        }
    }
}

// A tool that keeps its copy and save buttons in the result panel, or in its own page while the panel is hidden.
internal interface IResultActions
{
    bool HasResult { get; }
    void ShowActions(Control? host);
}

internal sealed class ResultSidebar : Panel
{
    private readonly BufferedLayout body = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
    private readonly Label title = new() { Anchor = AnchorStyles.Left, AutoSize = true, Margin = Padding.Empty, Text = "분석 결과" };
    internal bool AlignedHeader => !status.Visible || Math.Abs(title.PointToScreen(Point.Empty).X - status.PointToScreen(Point.Empty).X) <= 1;
    private readonly Label status = new() { Dock = DockStyle.Top, AutoSize = true };
    private readonly LosBadge badge = new();
    private readonly FlowLayoutPanel grades = new() { Dock = DockStyle.Top, AutoSize = true, WrapContents = false };
    private readonly TableLayoutPanel metrics = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
    private readonly RoundedButton export = new()
    {
        Text = "모두 내보내기", AccessibleName = "모두 내보내기",
        AccessibleDescription = "열린 분석의 분석지를 한 번에 내보냅니다.",
        AutoSize = true, Anchor = AnchorStyles.Right, Visible = false,
    };
    // One card per open analysis of the tool, in tab order (user decision 2026-12-01), then the files of a batch run.
    private readonly FlowLayoutPanel list = new() { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
    private readonly List<ResultCard> cards = [];
    private bool hasGradeState;
    private static int ScrollbarGutter => SystemInformation.VerticalScrollBarWidth;
    private int ResultCardWidth => Math.Max(DesktopTheme.Px(this, 184), ClientSize.Width - Padding.Horizontal - ScrollbarGutter);
    internal sealed record Entry(object Key, string Title, string? Grade, (string Label, string Value)[] Metrics, bool Active, bool Batch = false, bool Completed = false);
    internal Func<IReadOnlyList<Entry>>? Source { get; set; }
    internal event Action<object>? EntryClicked;
    private readonly MotionClock motion;
    private (string Label, string Value)[]? lastMetrics;
    private Font? headingFont;
    private bool shown;
    internal event EventHandler? ExportRequested;
    internal bool ExportingAll
    {
        set => export.Text = export.AccessibleName = value ? "내보내기 중지" : "모두 내보내기";
    }

    internal ResultSidebar()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        if (DesktopTheme.CustomColors) BackColor = DesktopTheme.Surface;
        AccessibleName = "분석 결과 및 내보내기";
        AccessibleRole = AccessibleRole.Grouping;
        AutoScroll = true;
        Padding = new Padding(16);
        headingFont = new Font(Font, FontStyle.Bold);
        title.Font = headingFont;
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 1,
            Margin = new Padding(0, 0, ScrollbarGutter, 0),
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        export.Margin = new Padding(8, 0, 0, 0);
        header.Controls.Add(title, 0, 0);
        header.Controls.Add(export, 1, 0);
        status.Margin = new Padding(0, 8, 0, 16);
        var exportTip = new MotionToolTip();
        exportTip.SetToolTip(export, export.AccessibleDescription);
        Disposed += (_, _) => exportTip.Dispose();
        export.Click += (_, _) => ExportRequested?.Invoke(this, EventArgs.Empty);
        metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        foreach (var control in new Control[] { header, status, list, actionHost, badge, grades, metrics }) body.Controls.Add(control);
        list.Margin = new Padding(0, 0, 0, 8);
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
        var inset = DesktopTheme.Px(this, 16);
        var offset = (int)(DesktopTheme.Px(this, 32) * (1 - motion.At(500, 150, MotionClock.Sheet)));
        Padding = new Padding(inset + offset, inset, inset, inset);
        ResizeCards();
    }

    private static readonly AnalysisPresentation Empty = new();

    internal void ClearCurrentResult()
    {
        // RefreshList still owns any batch entries belonging to the selected tool.
        Update(Empty, resultsTab: false, canExport: false);
        lastMetrics = null;
    }

    internal bool IsResultEmpty => !hasGradeState && lastMetrics is null && !badge.Visible &&
        grades.Controls.Count == 0 && metrics.Controls.Count == 0 && !export.Visible &&
        status.Text == "분석 실행 후 결과가 표시됩니다.";

    internal (bool HasGrade, bool SameMetrics, int Rows, bool MatchingCard, string Details)
        InspectResult(AnalysisPresentation state) =>
        (hasGradeState, ReferenceEquals(lastMetrics, state.Metrics), metrics.RowCount,
            cards.Any(card => card.MatchesResult(state)),
            string.Join(" / ", cards.Select(card => card.DescribeMatch(state))));

    internal void Update(AnalysisPresentation state, bool resultsTab, bool canExport)
    {
        title.Text = resultsTab && canExport ? "결과 및 내보내기" : "분석 결과";
        status.Text = state.Basis ?? "분석 실행 후 결과가 표시됩니다.";
        badge.UpdateGrade(state.Grade);
        var hasGrade = hasGradeState = !string.IsNullOrEmpty(state.Grade);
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
                        Text = selected ? $"[{value}]" : value, Width = DesktopTheme.Px(this, 40), Height = DesktopTheme.Px(this, 32),
                        TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(0, 0, 4, 8),
                        BackColor = DesktopTheme.CustomColors ? DesktopTheme.GradeColor(value)!.Value : SystemColors.Window,
                        ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText,
                        AccessibleName = selected ? $"선택된 서비스수준 {value}" : $"서비스수준 {value}",
                    });
                }
            }
            foreach (var (label, value) in state.Metrics)
            {
                var row = metrics.RowCount++;
                metrics.Controls.Add(new Label { Text = label, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 8, 8, 8) }, 0, row);
                metrics.Controls.Add(new Label { Text = value, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 8),
                    TextAlign = ContentAlignment.MiddleRight }, 1, row);
            }
            body.ResumeLayout();
        }
        export.Visible = resultsTab && canExport;
        RefreshList();
    }

    // Buttons of a tool that exports its result from the panel (입체화검토).
    private readonly Panel actionHost = new() { Dock = DockStyle.Top, Visible = false, Margin = new Padding(0, 0, ScrollbarGutter, 8) };
    private IResultActions? actions;

    internal void MountActions(IResultActions? source, bool visible)
    {
        actions = visible ? source : null;
        actionHost.Visible = actions is not null;
        actionHost.Width = ResultCardWidth;
        source?.ShowActions(actions is null ? null : actionHost);
        if (actions is null) actionHost.Controls.Clear();
        else if (actions.HasResult) title.Text = "결과 및 내보내기";
    }

    // The list replaces the single result (badge and figures) once there is something to list.
    internal void RefreshList()
    {
        var entries = Source?.Invoke() ?? [];
        if (entries.Count == cards.Count && cards.Select((card, index) => card.Matches(entries[index])).All(matches => matches))
        {
            ApplyListVisibility(entries.Count > 0);
            for (var index = 0; index < cards.Count; index++) cards[index].Update(entries[index]);
            return;
        }
        using var redraw = new RedrawScope(this);
        body.SuspendLayout();
        list.SuspendLayout();
        try
        {
            foreach (Control old in list.Controls.Cast<Control>().ToArray()) old.Dispose();
            cards.Clear();
            var width = ResultCardWidth;
            var batchHeading = false;
            foreach (var entry in entries)
            {
                if (entry.Batch && !batchHeading)
                {
                    batchHeading = true;
                    list.Controls.Add(new Label { Text = "일괄 분석", AutoSize = true, Margin = new Padding(0, 8, 0, 4),
                        ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.GrayText });
                }
                var card = new ResultCard(entry) { Width = width, Margin = new Padding(0, 0, 0, DesktopTheme.Px(this, 8)) };
                card.Click += (_, _) => EntryClicked?.Invoke(entry.Key);
                cards.Add(card);
                list.Controls.Add(card);
            }
            ApplyListVisibility(entries.Count > 0);
        }
        finally
        {
            list.ResumeLayout();
            body.ResumeLayout();
        }
    }

    private void ApplyListVisibility(bool listed)
    {
        list.Visible = listed;
        badge.Visible = grades.Visible = !listed && hasGradeState;
        metrics.Visible = !listed && metrics.RowCount > 0;
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        ResizeCards();
    }

    private void ResizeCards()
    {
        var width = ResultCardWidth;
        foreach (var card in cards) card.Width = width;
    }

    private sealed class BufferedLayout : TableLayoutPanel
    {
        internal BufferedLayout() => SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
    }

    // Every document card shows traffic volume, delay, and level of service when available.
    private sealed class ResultCard : Control
    {
        private Entry entry;
        private (string Label, string Value)[] shown;
        private bool hover;

        internal ResultCard(Entry entry)
        {
            this.entry = entry;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            shown = VisibleMetrics(entry);
            UpdateAccessibleName();
            FitHeight();
        }

        internal string DescribeMatch(AnalysisPresentation state) =>
            $"Active={entry.Active}, Grade={entry.Grade} 일치={entry.Grade == state.Grade}, Metrics 일치={entry.Metrics.AsSpan().SequenceEqual(state.Metrics)}";

        internal bool MatchesResult(AnalysisPresentation state) => entry.Active && entry.Grade == state.Grade &&
            entry.Metrics.AsSpan().SequenceEqual(state.Metrics);

        internal bool Matches(Entry next) => Equals(entry.Key, next.Key) && entry.Batch == next.Batch;

        internal void Update(Entry next)
        {
            var metricsChanged = !entry.Metrics.AsSpan().SequenceEqual(next.Metrics);
            var gradeChanged = entry.Grade != next.Grade;
            var activeChanged = entry.Active != next.Active;
            var titleChanged = entry.Title != next.Title;
            var completedChanged = entry.Completed != next.Completed;
            if (!metricsChanged && !gradeChanged && !activeChanged && !titleChanged && !completedChanged) return;
            entry = next;
            if (metricsChanged)
            {
                var visible = VisibleMetrics(entry);
                var heightChanged = visible.Length != shown.Length;
                shown = visible;
                if (heightChanged) FitHeight();
            }
            if (metricsChanged || gradeChanged || titleChanged) UpdateAccessibleName();
            if (metricsChanged || gradeChanged || activeChanged || completedChanged) Invalidate();
            else Invalidate(TitleBounds());
        }

        private static (string Label, string Value)[] VisibleMetrics(Entry entry)
        {
            if (entry.Key is GradeWindow) return entry.Metrics;
            var observed = entry.Metrics.Where(metric => metric.Label.Contains("교통량", StringComparison.Ordinal))
                .OrderBy(metric => metric.Label.Contains("보정", StringComparison.Ordinal)).Take(1);
            var intersectionMetrics = observed.Concat(entry.Metrics.Where(metric => metric.Label.Contains("지체", StringComparison.Ordinal)).Take(1));
            if (entry.Key is SignalWindow or RoundaboutWindow or UnsignalizedWindow || entry.Batch)
                return intersectionMetrics.Concat(entry.Metrics.Where(metric => metric.Label == "서비스수준" && metric.Value == "미산정")).ToArray();
            return intersectionMetrics.Concat(entry.Metrics.Where(metric =>
                !metric.Label.Contains("서비스수준", StringComparison.Ordinal) &&
                !metric.Label.Contains("계산 기준", StringComparison.Ordinal) && metric.Value.Length > 0))
                .Distinct().Take(2).ToArray();
        }

        private void UpdateAccessibleName() => AccessibleName = $"{entry.Title}, {(entry.Key is GradeWindow ? "영역" : "서비스수준")} {entry.Grade ?? "없음"}, " +
            string.Join(", ", shown.Select(metric => $"{metric.Label} {metric.Value}"));

        private Rectangle TitleBounds()
        {
            var pad = DesktopTheme.Px(this, 8);
            return new(pad, pad, Width - 3 * pad - (entry.Grade is { Length: > 0 } ? DesktopTheme.Px(this, 32) : 0), HeaderHeight);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            FitHeight();
        }

        private int HeaderHeight => Math.Max(Font.Height + DesktopTheme.Px(this, 4), DesktopTheme.Px(this, 32));
        private int MetricHeight => Font.Height + DesktopTheme.Px(this, 4);
        private void FitHeight() => Height = 2 * DesktopTheme.Px(this, 8) + HeaderHeight +
            DesktopTheme.Px(this, 4) + Math.Max(1, shown?.Length ?? 0) * MetricHeight;

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            FitHeight();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Enter or Keys.Space) OnClick(EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var surface = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window;
            g.Clear(Parent?.BackColor ?? surface);
            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            var fill = entry.Active ? DesktopTheme.CustomColors ? DesktopTheme.AccentTint : SystemColors.Highlight
                : hover ? DesktopTheme.CustomColors ? DesktopTheme.Hover : SystemColors.ControlLight : surface;
            var edge = entry.Active ? DesktopTheme.CustomColors ? DesktopTheme.Accent : SystemColors.Highlight
                : DesktopTheme.CustomColors ? DesktopTheme.Border : SystemColors.ControlDark;
            DesktopTheme.Round(g, bounds, DesktopTheme.Px(this, DesktopTheme.Radius), fill, edge, Focused ? 2 : 1);
            var pad = DesktopTheme.Px(this, 8);
            var chip = DesktopTheme.Px(this, 32);
            var ink = DesktopTheme.CustomColors ? DesktopTheme.Text : entry.Active ? SystemColors.HighlightText : SystemColors.WindowText;
            var muted = DesktopTheme.CustomColors ? DesktopTheme.Muted : ink;
            if (entry.Grade is { Length: > 0 } grade)
            {
                var chipBounds = new Rectangle(Width - pad - chip, pad + (HeaderHeight - chip) / 2, chip, chip);
                // The A-D of 입체화검토 is an area of the capacity chart, not a level of service, so it has no grade colour.
                var area = entry.Key is GradeWindow;
                var color = DesktopTheme.GradeColor(grade) ?? surface;
                if (area) CenteredText.Draw(g, grade, GradeUi.Font(this, 1.5f, bold: true), chipBounds,
                    DesktopTheme.CustomColors ? DesktopTheme.AccentText : ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                else DesktopTheme.Round(g, chipBounds, DesktopTheme.Px(this, 5), color, DesktopTheme.Blend(color, Color.Black, .25f)); // grid-exempt: 선·글리프 내부 및 그림자
                using var letters = new System.Drawing.Drawing2D.GraphicsPath();
                using var format = StringFormat.GenericTypographic;
                letters.AddString(grade, Font.FontFamily, (int)FontStyle.Bold, Font.SizeInPoints * g.DpiY / 72f, PointF.Empty, format);
                var visible = letters.GetBounds();
                using var center = new System.Drawing.Drawing2D.Matrix();
                center.Translate(chipBounds.X + (chipBounds.Width - visible.Width) / 2f - visible.X,
                    chipBounds.Y + (chipBounds.Height - visible.Height) / 2f - visible.Y);
                letters.Transform(center);
                using var fillLetter = new SolidBrush(DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText);
                if (!area) g.FillPath(fillLetter, letters);
            }
            using (var heading = new Font(Font, FontStyle.Bold))
                CenteredText.Draw(g, entry.Title, heading, TitleBounds(), ink,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            var y = pad + HeaderHeight + DesktopTheme.Px(this, 4);
            if (shown.Length == 0)
                TextRenderer.DrawText(g, entry.Completed || entry.Batch ? "분석 완료" : "분석 실행 전", Font, new Point(pad, y), muted, TextFormatFlags.NoPrefix);
            foreach (var (label, value) in shown)
            {
                var row = new Rectangle(pad, y, Width - 2 * pad, Font.Height + 2);
                CenteredText.Draw(g, label, Font, row, muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                CenteredText.Draw(g, value, Font, row, ink, TextFormatFlags.Right | TextFormatFlags.NoPrefix);
                y += MetricHeight;
            }
        }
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
        private string? grade, priorGrade;

        internal LosBadge()
        {
            Size = new Size(88, 88);
            Margin = new Padding(0, 0, 0, 16);
            AccessibleRole = AccessibleRole.StaticText;
            TabStop = false;
            gradeFont = new Font(Font.FontFamily, 39, FontStyle.Bold);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            motion = new MotionClock(Invalidate, animateTabs: true, owner: this);
        }

        internal void UpdateGrade(string? value)
        {
            if (grade == value) return;
            priorGrade = grade;
            grade = value;
            AccessibleName = $"서비스수준 {value}";
            if (grade is not null && priorGrade is not null) motion.Start(MotionClock.Normal);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (grade is null) return;
            var progress = motion.At(MotionClock.Normal, 0, MotionClock.Out);
            var ink = DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText;
            var fill = DesktopTheme.CustomColors ? DesktopTheme.GradeColor(grade) ?? DesktopTheme.Surface : SystemColors.Window;
            if (priorGrade is not null && progress < 1 && DesktopTheme.GradeColor(priorGrade) is { } previous)
                fill = DesktopTheme.Blend(previous, fill, progress);
            var bounds = ClientRectangle;
            var pulse = (float)Math.Sin(Math.PI * progress);
            using var raised = pulse > .01f ? new Font(gradeFont.FontFamily, gradeFont.Size * (1 + .08f * pulse), gradeFont.Style) : null;
            DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(this, DesktopTheme.Radius),
                fill, ink, DesktopTheme.Px(this, 3)); // grid-exempt: 선·글리프 내부 및 그림자
            CenteredText.Draw(e.Graphics, grade, raised ?? gradeFont, bounds, ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { motion.Dispose(); gradeFont.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
