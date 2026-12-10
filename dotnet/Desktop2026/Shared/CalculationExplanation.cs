namespace Khcm.Desktop;

internal sealed partial class CalculationDialog
{
    internal sealed record Step(string Quantity, string Basis, string Substitution, string Result, Func<CalculationDialog.Explanation>? Detail = null);
    internal sealed record Explanation(string Title, string Subtitle, IReadOnlyList<Step> Steps, int Highlight = -1, string? Note = null, bool Facility = false);
}
