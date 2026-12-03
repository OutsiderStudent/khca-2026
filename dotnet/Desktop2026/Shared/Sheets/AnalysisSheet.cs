using System.Globalization;

namespace Khcm.Desktop;

// 분석지 (analysis sheet, user request 2026-11-30 #33): the steps of a tool's analysis as titled tables, written to
// Excel (XlsxSheetWriter) and PDF (PdfSheetWriter) from the same blocks. The order of the blocks follows the
// handbook's 분석 과정; tools build them from their own results (e.g. SignalAnalysisSheet).
internal sealed record AnalysisSheet(string Title, string Subtitle, IReadOnlyList<SheetBlock> Blocks)
{
    internal bool SignalReport { get; init; }
    internal string? Timestamp { get; init; }
    internal IReadOnlyList<double>? ColumnWidths { get; init; }
    // Grid columns used by the widest table (column 0 is the row label column).
    internal int Columns => Math.Max(ColumnWidths?.Count ?? 2,
        Blocks.OfType<SheetTable>().Select(table => table.Columns).DefaultIfEmpty(2).Max());
    internal bool WideSignalReport => SignalReport && Columns > 32;
    internal double ColumnWidth(int column) => ColumnWidths is { } widths && column <= widths.Count ? widths[column - 1] : 9.5;
}

internal abstract record SheetBlock;
// Level 0: step band ("[1단계] 입력자료 보정"), 1: section ("1.1 교통량 보정"), 2: item ("○ 차로군 용량").
internal sealed record SheetHeading(string Text, int Level) : SheetBlock;
internal sealed record SheetNote(string Text) : SheetBlock;
internal sealed record SheetResult(string Text) : SheetBlock;
// Label/value pairs, two per line (일반사항).
internal sealed record SheetFields(IReadOnlyList<(string Label, string Value)> Items) : SheetBlock;
internal sealed record SheetTable(IReadOnlyList<IReadOnlyList<SheetCell>> Rows, int HeaderRows) : SheetBlock
{
    internal IReadOnlyList<SheetPlacedCell> Placed { get; } = SheetLayout.Place(Rows);
    internal int Columns => Placed.Count == 0 ? 1 : Placed.Max(cell => cell.Column + cell.ColumnSpan);
    internal int RowCount => Rows.Count;
    internal bool CanBreakBefore(int row) => row > HeaderRows &&
        !Placed.Any(cell => cell.Row < row && cell.Row + cell.RowSpan > row);
}

// A cell: text or a number shown with Format ("0", "0.0", "0.00", "0.000"). Spans merge to the right and down.
internal sealed record SheetCell(object? Value, int ColumnSpan = 1, int RowSpan = 1, string Format = "0.0", bool Header = false)
{
    internal bool FitText { get; init; }
    internal string Text => Value switch
    {
        null => "",
        double n when double.IsPositiveInfinity(n) => "처리 불가",
        double n when double.IsNaN(n) => "",
        double n => n.ToString(Format, CultureInfo.InvariantCulture),
        int n => n.ToString(CultureInfo.InvariantCulture),
        _ => Value.ToString() ?? "",
    };
    internal bool IsNumber => Value is double n && double.IsFinite(n) || Value is int;

    // The cast picks the value constructor: with a plain string the record's copy constructor would be the better
    // match (through this conversion) and call it again without end.
    public static implicit operator SheetCell(string text) => new((object)text);
}

internal sealed record SheetPlacedCell(SheetCell Cell, int Row, int Column, int RowSpan, int ColumnSpan);

internal static class SheetLayout
{
    // HTML-table placement: each cell goes to the next column not covered by a row span from above.
    internal static IReadOnlyList<SheetPlacedCell> Place(IReadOnlyList<IReadOnlyList<SheetCell>> rows)
    {
        var covered = new HashSet<(int, int)>();
        var placed = new List<SheetPlacedCell>();
        for (var r = 0; r < rows.Count; r++)
        {
            var column = 0;
            foreach (var cell in rows[r])
            {
                while (covered.Contains((r, column))) column++;
                var rowSpan = Math.Max(1, Math.Min(cell.RowSpan, rows.Count - r));
                var columnSpan = Math.Max(1, cell.ColumnSpan);
                placed.Add(new(cell, r, column, rowSpan, columnSpan));
                for (var dr = 0; dr < rowSpan; dr++)
                    for (var dc = 0; dc < columnSpan; dc++)
                        covered.Add((r + dr, column + dc));
                column += columnSpan;
            }
        }
        return placed;
    }
}

// Writes a sheet, picking Excel or PDF by the file extension.
internal static class AnalysisSheetExport
{
    internal const string Filter = "Excel 통합문서 (*.xlsx)|*.xlsx|PDF 문서 (*.pdf)|*.pdf";

    internal static void Write(AnalysisSheet sheet, string path)
    {
        if (Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase)) PdfSheetWriter.Write(sheet, path);
        else XlsxSheetWriter.Write(sheet, path);
    }

    // Asks for the file and writes it. Returns the path written, or null if cancelled.
    internal static string? Save(IWin32Window owner, AnalysisSheet sheet, string suggestedName)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = Filter, DefaultExt = "xlsx", AddExtension = true,
            FileName = string.Concat(suggestedName.Split(Path.GetInvalidFileNameChars())) + " 분석지",
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return null;
        var path = dialog.FileName;
        if (Path.GetExtension(path).ToLowerInvariant() is not (".xlsx" or ".pdf"))
            path = Path.ChangeExtension(path, dialog.FilterIndex == 2 ? ".pdf" : ".xlsx");
        Write(sheet, path);
        return path;
    }
}
