using System.Globalization;

namespace Khcm.Desktop;

internal sealed class FacilityReport(string title, string name)
{
    private readonly List<SheetBlock> blocks =
    [
        new SheetHeading("일반사항", 0),
        new SheetFields([("분석 대상", name), ("기준", "2026 도로용량편람")]),
    ];
    private readonly List<CalculationDialog.Step> steps = [];
    private string? result;
    private string? notice;

    internal void Section(string title, params (string Label, double? Value, string Unit, string Format)[] rows)
    {
        blocks.Add(new SheetHeading(title, 0));
        var cells = new List<IReadOnlyList<SheetCell>> { new SheetCell[] { "항목", "값", "단위" } };
        foreach (var (label, value, unit, format) in rows)
            cells.Add([label, new(value, Format: format), unit]);
        blocks.Add(new SheetTable(cells, 1));
    }

    internal void Table(string title, IReadOnlyList<IReadOnlyList<SheetCell>> rows)
    {
        blocks.Add(new SheetHeading(title, 0));
        blocks.Add(new SheetTable(rows, 1));
    }

    internal void Step(string label, string basis, string substitution, string value) =>
        steps.Add(new(label, basis, substitution, value));

    internal void Finish(string summary, string? notes = null)
    {
        result = summary;
        notice = notes;
    }

    internal AnalysisSheet Sheet()
    {
        var content = new List<SheetBlock>(blocks)
        {
            new SheetHeading("계산 근거", 0),
            new SheetTable([
                new SheetCell[] { "항목", "근거", "대입", "결과" },
                ..steps.Select(step => (IReadOnlyList<SheetCell>)[step.Quantity, step.Basis,
                    new SheetCell(step.Substitution) { FitText = true }, step.Result]),
            ], 1),
        };
        if (!string.IsNullOrWhiteSpace(notice)) content.Add(new SheetNote(notice));
        if (result is not null) content.Add(new SheetResult(result));
        return new AnalysisSheet(title, name, content) { FitNotes = true };
    }

    internal CalculationDialog.Explanation Explain() => new(title, name, steps, Note: notice);

    internal static string Value(double? value, string format = "0.00") =>
        value?.ToString(format, CultureInfo.CurrentCulture) ?? "—";
}
