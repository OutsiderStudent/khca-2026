using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class FacilityReport(string title, string name)
{
    private readonly List<SheetBlock> blocks =
    [
        new SheetHeading("일반사항", 0),
        new SheetFields([("분석 대상", name), ("기준", "2026 도로용량편람")]) { SingleColumn = true },
    ];
    private readonly List<CalculationDialog.Step> steps = [];
    private string? result;
    private bool landscape;
    private string? notice;
    internal Func<AnalysisSheet>? SheetLayout { get; set; }

    internal void UseLandscape() => landscape = true;

    internal void Section(string title, params (string Label, double? Value, string Unit, string Format)[] rows) =>
        Measures(title, rows.Select(row => (row.Label, row.Value, row.Unit, row.Format, (ResultMeasure?)null)).ToArray());

    internal void ApplicableMeasures(string title, params (string Label, double? Value, string Unit, string Format, ResultMeasure? Measure)[] rows) =>
        Measures(title, rows.Where(row => row.Value.HasValue).ToArray());

    internal void Table(string title, IReadOnlyList<IReadOnlyList<SheetCell>> rows)
    {
        blocks.Add(new SheetHeading(title, 0));
        blocks.Add(new SheetTable(rows, 1));
    }

    internal void Note(string text) => blocks.Add(new SheetNote(text));

    internal void Step(string label, string basis, string substitution, string value) =>
        steps.Add(new(label, basis, substitution, value));

    internal void Finish(string summary, string? notes = null)
    {
        result = summary;
        notice = notes;
    }

    internal AnalysisSheet Sheet()
    {
        if (SheetLayout is not null) return SheetLayout();
        var content = new List<SheetBlock>();
        if (result is not null) content.Add(new SheetResult($"결과 요약 · {result}"));
        content.AddRange(blocks);
        content.AddRange([
            new SheetHeading("계산 근거", 0),
            new SheetTable([
                new SheetCell[] { "단계", "식·표 번호", "대입", "결과·단위" },
                ..steps.Select(step => (IReadOnlyList<SheetCell>)[step.Quantity, step.Basis,
                    new SheetCell(step.Substitution) { FitText = true }, step.Result]),
            ], 1),
        ]);
        if (!string.IsNullOrWhiteSpace(notice)) content.Add(new SheetNote(notice));
        return new AnalysisSheet(title, name, content) { FitNotes = true, GroupNumbers = true, FacilityLandscape = landscape, KhcsExcelPrint = true };
    }

    internal void Measures(string title, params (string Label, double? Value, string Unit, string Format, ResultMeasure? Measure)[] rows)
    {
        blocks.Add(new SheetHeading(title, 0));
        var hasBasis = rows.Any(row => !string.IsNullOrWhiteSpace(row.Unit));
        var cells = new List<IReadOnlyList<SheetCell>> { hasBasis ? ["산정 항목", "값", "단위·근거"] : ["산정 항목", "값"] };
        foreach (var (label, value, unit, format, measure) in rows)
        {
            var cell = new SheetCell(value, Format: format);
            if (measure is { } rule) cell = cell.AsResult(rule);
            cells.Add(hasBasis ? [label, cell, unit] : [label, cell]);
        }
        blocks.Add(new SheetTable(cells, 1));
    }

    internal CalculationDialog.Explanation Explain() => new(title, name, steps, Note: notice);

    internal static string Measure(double? value, int digits, ResultMeasure measure) =>
        ResultNumber.Format(value, digits, measure);

    internal static string Value(double? value, string format = "0.00") =>
        value?.ToString(format.StartsWith('0') ? "#,##" + format : format, CultureInfo.CurrentCulture) ?? "—";
}
