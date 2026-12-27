using Khcm.Edition2026;

namespace Khcm.Desktop;

// An analysis sheet of the figures that the table shows: the conditions with where each came from, and the results.
internal static class FacilityTableReport
{
    internal static FacilityReport Build(FacilityTable table, TableLine[] lines, TableLine line)
    {
        var report = new FacilityReport($"{table.Title} 분석", line.Name);
        var group = line.Group.Length == 0 ? [line] : lines.Where(other => other.Group == line.Group && other.Calculated).ToArray();
        var inputs = table.Columns.Where(column => column.IsInput).ToArray();
        string Value(TableLine from, TableColumn column) =>
            from.Results.TryGetValue(column.Key, out var result) && (column.Kind == TableCell.Result || !from.Has(column.Key)) ? result
                : from.Unused.Contains(column.Key) ? "" : column.Display(from.T(column.Key));
        if (group.Length == 1)
        {
            var rows = new List<IReadOnlyList<SheetCell>> { new SheetCell[] { "입력 항목", "값", "구분" } };
            foreach (var column in inputs)
                if (Value(line, column) is { Length: > 0 } text)
                    rows.Add([column.Label, text, line.Results.ContainsKey(column.Key) && !line.Has(column.Key) ? "계산"
                        : line.Defaults.Contains(column.Key) ? "편람 기본값" : line.Inherited.Contains(column.Key) ? "윗줄에서 이어짐" : "입력"]);
            report.Table("입력 조건", rows);
        }
        else
        {
            // One row for each section of the route. Columns that no section uses are left out.
            var shown = table.Columns.Where(column => !column.Detail && !column.Hidden && column.Key is not ("route" or "routeSpeed" or "los") &&
                column.Kind != TableCell.Fixed && group.Any(other => Value(other, column).Length > 0)).ToArray();
            report.UseLandscape();
            report.Table("구간별 조건과 결과", [shown.Select(column => (SheetCell)column.Label).ToArray(),
                .. group.Select(other => (IReadOnlyList<SheetCell>)shown.Select(column => (SheetCell)Value(other, column)).ToArray())]);
        }
        var results = new List<IReadOnlyList<SheetCell>> { new SheetCell[] { "산정 항목", "값" } };
        foreach (var (label, value) in line.Metrics) results.Add([label, value]);
        if (group.Length == 1)
            foreach (var column in table.Columns.Where(column => column.Kind == TableCell.Result && column.Key != "los"))
                if (line.Results.GetValueOrDefault(column.Key) is { Length: > 0 } text && text != "–" && !line.Metrics.Any(metric => metric.Value.StartsWith(text, StringComparison.Ordinal)))
                    results.Add([column.Label, text]);
        report.Table("분석 결과", results);
        report.Finish(line.Grade is { } grade ? $"{line.Metrics[0].Label} {line.Metrics[0].Value} · 서비스수준 {grade}" : $"{line.Metrics[0].Label} {line.Metrics[0].Value}");
        if (line.Note.Length > 0) report.Table("참고", [[line.Note]]);
        return report;
    }
}
