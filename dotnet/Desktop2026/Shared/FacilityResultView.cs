namespace Khcm.Desktop;

internal sealed class FacilityResultView : Panel
{
    private readonly Button explanationButton = new()
    {
        Text = "계산 과정", AutoSize = true, Dock = DockStyle.Right, Enabled = false, TabIndex = 0,
    };
    private readonly Panel heading = new() { Dock = DockStyle.Top, AutoSize = true, TabIndex = 0 };
    private KeyFigures? summary;
    private CalculationDialog.Explanation? explanation;

    internal FacilityResultView(Control body)
    {
        Dock = DockStyle.Fill;
        body.TabIndex = 1;
        var commands = new Panel { Dock = DockStyle.Top, Height = 36, TabIndex = 0 };
        commands.Controls.Add(explanationButton);
        heading.Controls.Add(commands);
        Controls.Add(body);
        Controls.Add(heading);
        explanationButton.Click += (_, _) => Open();
    }

    internal void Present(CalculationDialog.Explanation details, params (string Label, string Value)[] figures)
    {
        Clear();
        explanation = details;
        summary = new KeyFigures(figures) { TabIndex = 1, OpenCalculation = _ => Open() };
        summary.EnableKeyboardCalculation();
        DesktopTheme.Apply(summary);
        heading.Controls.Add(summary);
        summary.BringToFront();
        explanationButton.Enabled = true;
    }

    internal void Clear()
    {
        summary?.Dispose();
        summary = null;
        explanation = null;
        explanationButton.Enabled = false;
    }

    private void Open()
    {
        if (explanation is { } details) CalculationDialog.Show(this, details with { Facility = true });
    }
}
