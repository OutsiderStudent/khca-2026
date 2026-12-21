namespace Khcm.Desktop;

internal sealed class FacilityResultView : Panel
{
    private readonly Button explanationButton = new()
    {
        Text = "계산 과정", AutoSize = false, Enabled = false, TabIndex = 0,
    };
    private readonly Panel heading = new() { Dock = DockStyle.Top, AutoSize = true, TabIndex = 0 };
    private KeyFigures? summary;
    private Panel? indicators;
    private readonly Label waiting = new()
    {
        Text = "분석 실행(F5) 후 결과를 확인할 수 있습니다.", AutoSize = true, Dock = DockStyle.Top,
        Margin = new Padding(0, 8, 0, 8),
    };
    private CalculationDialog.Explanation? explanation;

    private Func<Control>? pending;

    internal FacilityResultView(Func<Control> build, params Control[] detached)
    {
        Dock = DockStyle.Fill;
        pending = build;
        // Until the first result these controls have no parent to dispose them.
        Disposed += (_, _) =>
        {
            if (pending == null) return;
            foreach (var child in detached) child.Dispose();
            heading.Dispose();
            waiting.Dispose();
        };
        VisibleChanged += (_, _) => { if (Visible) EnsureBody(); };
    }

    internal void EnsureBody()
    {
        if (pending is not { } create) return;
        pending = null;
        var body = create();
        body.TabIndex = 1;
        foreach (var grid in DesktopTheme.Descendants(body).Prepend(body).OfType<PresentationGrid>())
            grid.FacilityResults = true;
        heading.Controls.Add(waiting);
        Controls.Add(body);
        Controls.Add(heading);
        explanationButton.Click += (_, _) => Open();
    }

    internal Control WithTabCommand(TabControl tabs)
    {
        tabs.Dock = DockStyle.Fill;
        tabs.TabIndex = 1;
        var host = new Panel { Dock = DockStyle.Fill, Controls = { tabs, explanationButton } };
        explanationButton.BringToFront();
        void Fit()
        {
            // Asking a detached TabControl for its display rectangle creates all
            // native windows before the strip style and its final DPI are known.
            if (!tabs.IsHandleCreated) return;
            var width = DesktopTheme.Px(host, 104);
            var height = Math.Max(DesktopTheme.Px(host, 24), tabs.DisplayRectangle.Top - DesktopTheme.Px(host, 4));
            explanationButton.SetBounds(Math.Max(0, host.ClientSize.Width - width - DesktopTheme.Px(host, 4)),
                DesktopTheme.Px(host, 4), width, height);
            explanationButton.Visible = tabs.SelectedTab?.Contains(this) == true;
        }
        tabs.HandleCreated += (_, _) => Fit();
        host.Layout += (_, _) => Fit();
        tabs.SelectedIndexChanged += (_, _) => Fit();
        tabs.DpiChangedAfterParent += (_, _) => Fit();
        return host;
    }

    internal void Present(CalculationDialog.Explanation details, params (string Label, string Value)[] figures)
    {
        EnsureBody();
        Clear();
        figures = figures.Select(figure => (figure.Label, FacilityResultNumbers.Display(figure.Label, figure.Value))).ToArray();
        explanation = details;
        var gradeIndex = Array.FindIndex(figures, figure => figure.Label.Contains("서비스수준", StringComparison.Ordinal));
        var grade = gradeIndex < 0 ? ("서비스수준", AnalysisResultDisplay.NotApplicable) : figures[gradeIndex];
        var measures = figures.Where((_, index) => index != gradeIndex).ToArray();
        var main = measures.Take(2).ToList();
        if (main.Count < 2) main.Add(("효과척도", "—"));
        if (main.Count < 2) main.Insert(0, ("주요 입력", "—"));
        main.Add(grade);
        summary = new KeyFigures(main.ToArray()) { TabIndex = 1, KeepThreeColumns = true, OpenCalculation = _ => Open() };
        summary.EnableKeyboardCalculation();
        DesktopTheme.Apply(summary);
        if (measures.Length > 2)
        {
            SetIndicators(measures.Skip(2).ToArray());
        }
        heading.Controls.Add(summary);
        summary.BringToFront();
        waiting.Visible = false;
        explanationButton.Enabled = true;
    }

    internal void SetIndicators(params (string Label, string Value)[] values)
    {
        indicators?.Dispose();
        indicators = null;
        if (values.Length == 0) return;
        const int columns = 3;
        var rows = (values.Length + columns - 1) / columns;
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom, ColumnCount = 5, RowCount = rows, Height = DesktopTheme.Px(this, 72 * rows),
            Padding = new Padding(0, 4, 0, 4), AccessibleName = "보조 지표",
        };
        for (var column = 0; column < 5; column++)
            row.ColumnStyles.Add(column % 2 == 0
                ? new ColumnStyle(SizeType.Percent, 100f / columns)
                : new ColumnStyle(SizeType.Absolute, KeyFigures.Gap(row)));
        for (var index = 0; index < rows; index++)
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));
        for (var index = 0; index < values.Length; index++)
        {
            var (label, raw) = values[index];
            var value = FacilityResultNumbers.Display(label, raw);
            var card = new RoundedGroupBox
            {
                Text = label, AccessibleName = $"{label} {value}", Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 4),
                Margin = new Padding(0, 4, 0, 4),
                Controls = { new Label { Text = value, Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft } },
            };
            row.Controls.Add(card, (index % columns) * 2, index / columns);
        }
        indicators = row;
        heading.Controls.Add(row);
        DesktopTheme.Apply(row);
    }

    internal void Clear()
    {
        summary?.Dispose();
        summary = null;
        indicators?.Dispose();
        indicators = null;
        waiting.Visible = true;
        explanation = null;
        explanationButton.Enabled = false;
    }

    private void Open()
    {
        if (explanation is { } details) CalculationDialog.Show(this, details with { Facility = true });
    }
}
