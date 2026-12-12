using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// 분석지 (analysis sheet, user request 2026-11-30 #33): the steps of a tool's analysis as titled tables, written to
// Excel (XlsxSheetWriter) and PDF (PdfSheetWriter) from the same blocks. The order of the blocks follows the
// handbook's 분석 과정; tools build them from their own results (e.g. SignalAnalysisSheet).
internal sealed record AnalysisSheet(string Title, string Subtitle, IReadOnlyList<SheetBlock> Blocks)
{
    internal bool SignalReport { get; init; }
    internal bool SignalPrintLayout { get; init; }
    internal bool FitNotes { get; init; }
    internal bool GroupNumbers { get; init; }
    internal bool FacilityLandscape { get; init; }
    internal bool KhcsExcelPrint { get; init; }
    internal bool CompactPdfTables { get; init; }
    internal bool CompactPdfSections { get; init; }
    internal bool CompactWorkbookRows { get; init; }
    internal float? FieldPdfSideMargin { get; init; }
    internal float? FieldPdfTopMargin { get; init; }
    internal float? FieldPdfSectionGap { get; init; }
    internal (float Left, float Right) FieldPdfTableInsets { get; init; }
    internal IReadOnlyList<float>? FieldPdfColumnFractions { get; init; }
    internal IReadOnlyList<float>? FieldPdfInfoColumnFractions { get; init; }
    internal float? FieldPdfBodySize { get; init; }
    internal bool FieldPdfHandbookFooter { get; init; }
    internal SheetTable? Worksheet { get; init; }
    internal bool FieldWorksheet { get; init; }
    internal AnalysisSheet? StopResultsSupplement { get; init; }
    internal string? Timestamp { get; init; }
    internal IReadOnlyList<double>? ColumnWidths { get; init; }
    // Grid columns used by the widest table (column 0 is the row label column).
    internal int Columns => Math.Max(ColumnWidths?.Count ?? 2,
        Blocks.OfType<SheetTable>().Select(table => table.Columns).DefaultIfEmpty(2).Max());
    internal bool WideSignalReport => SignalReport && Columns > 32;
    internal double ColumnWidth(int column) => ColumnWidths is { } widths && column <= widths.Count ? widths[column - 1] : 9.5;

    internal AnalysisSheet ForPrint()
    {
        if (FieldWorksheet && Worksheet is { } fieldGrid)
            return this with { Blocks = FieldWorksheetPrint.Blocks(fieldGrid, Blocks) };
        if (!WideSignalReport) return this;
        var blocks = new List<SheetBlock>();
        string? tableTitle = null;
        foreach (var block in Blocks)
        {
            if (block is SheetHeading heading) tableTitle = heading.Text;
            if (block is not SheetTable table || table.Columns <= 22)
            {
                blocks.Add(block);
                continue;
            }
            var headers = table.Placed.Where(cell => cell.Row == 0).ToArray();
            var rows = table.Placed.ToLookup(cell => cell.Row);
            var labelColumns = headers[0].ColumnSpan;
            var first = labelColumns;
            var last = first;
            foreach (var group in headers.Skip(1))
            {
                var end = group.Column + group.ColumnSpan;
                if (last > first && end - first > 18)
                {
                    AddPanel(first, last);
                    first = last;
                }
                last = end;
            }
            AddPanel(first, last);

            void AddPanel(int from, int to)
            {
                var panel = Enumerable.Range(0, table.RowCount).Select(row =>
                    (IReadOnlyList<SheetCell>)rows[row]
                    .Select(cell =>
                    {
                        var end = cell.Column + cell.ColumnSpan;
                        var labels = Math.Max(0, Math.Min(labelColumns, end) - cell.Column);
                        var data = Math.Max(0, Math.Min(to, end) - Math.Max(from, cell.Column));
                        return cell.Cell with { ColumnSpan = labels + data };
                    }).Where(cell => cell.ColumnSpan > 0).ToArray()).ToArray();
                var names = string.Join(" · ", headers.Where(cell => cell.Column >= from && cell.Column < to)
                    .Select(cell => cell.Cell.Text));
                blocks.Add(new SheetHeading(names, 2));
                blocks.Add(new SheetTable(panel, table.HeaderRows)
                {
                    ContinuationTitle = tableTitle is null ? names : $"{tableTitle} · {names}",
                });
            }
        }
        var columns = blocks.OfType<SheetTable>().Max(table => table.Columns);
        return this with { Blocks = blocks, SignalPrintLayout = true,
            ColumnWidths = Enumerable.Range(1, columns).Select(column => column == 1 ? 23d : 8d).ToArray() };
    }
}

internal abstract record SheetBlock;
internal sealed record SheetPageBreak : SheetBlock;
// Level 0: step band ("[1단계] 입력자료 보정"), 1: section ("1.1 교통량 보정"), 2: item ("○ 차로군 용량").
internal sealed record SheetHeading(string Text, int Level) : SheetBlock
{
    internal bool StartsPdfPage { get; init; }
    internal bool KeepSectionTogether { get; init; }
    internal bool PlainCaption { get; init; }
    internal FieldSheetStyle? FieldStyle { get; init; }
    internal SheetFormula? Formula { get; init; }
}
internal sealed record SheetNote(string Text, bool IncludeInExcel = true) : SheetBlock
{
    internal bool StartsPdfPage { get; init; }
    internal FieldSheetStyle? FieldStyle { get; init; }
    internal SheetFormula? Formula { get; init; }
}
internal sealed record SheetResult(string Text) : SheetBlock
{
    internal bool BlankInExcel { get; init; }
    internal SheetFormula? Formula { get; init; }
}
// Label/value pairs, two per line (일반사항).
internal sealed record SheetFields(IReadOnlyList<(string Label, string Value)> Items) : SheetBlock
{
    internal bool SingleColumn { get; init; }
}
internal sealed record SheetTable(IReadOnlyList<IReadOnlyList<SheetCell>> Rows, int HeaderRows) : SheetBlock
{
    internal IReadOnlyList<SheetPlacedCell> Placed { get; } = SheetLayout.Place(Rows);
    internal int Columns => Placed.Count == 0 ? 1 : Placed.Max(cell => cell.Column + cell.ColumnSpan);
    internal int RowCount => Rows.Count;
    internal string? ContinuationTitle { get; init; }
    internal bool CanBreakBefore(int row) => row > HeaderRows &&
        !Placed.Any(cell => cell.Row < row && cell.Row + cell.RowSpan > row);
}

internal enum FieldSheetStyle
{
    Default, Title, Subtitle, Band, Label, Value, Equation, Note, Result, Ratio, ColumnDefault,
    TableHeader, TableText, TableInteger, TableDecimal, TableHundredths, TableThousandths, TableOptionalDecimals,
    TableGroup, TableMissing, TableGroupedInteger,
    Subheading, FieldDecimal, FieldHundredths, TableRowTitle, TableStatus, TableCenteredInteger,
    TableCenteredDecimal, TableCenteredGroupedInteger,
    TableCenteredHundredths, TableCenteredThousandths, TableMergedHeader, TableMergedInteger, TableMergedGroupedInteger,
    TableSelectedStatus, TableSelectedInteger, TableSelectedGroupedInteger, TableSelectedHundredths,
    TableSelectedThousandths, TableSelectedMergedInteger, TableSelectedMergedGroupedInteger,
    TableMergedLabel, TableMergedThousandths, IndentedNote, FieldInteger, FieldGroupedInteger,
    TableMeasureLabel, TableMeasureText, TableMeasureInteger, TableMeasureGroupedInteger, TableMeasureDecimal,
    TableMeasureHundredths, TableMergedStep, TableCenteredLabel,
    TableMergedNumberText, TableSelectedMergedNumberText,
    TableGroupBottomBorder, TableGroupRightBottomBorder, TableGroupRightBorder,
    TableRightMergedInteger, TableRightMergedGroupedInteger, TableRightMergedDecimal,
    TableMergedText, TableSelectedMergedHundredths, TableSelectedDecimal, TableMergedScientific,
    SignalHeaderInteger, SignalCellGroupedDecimal, SignalCellFourDecimals, SignalCellFiveDecimals, SignalColumnDefault,
    SignalMergedText, SignalItemCaption, SignalVerticalGroupLabel,
    SignalGroupDecimal, SignalGroupGroupedDecimal, SignalGroupHundredths, SignalGroupThousandths,
    SignalGroupDemandDecimal, SignalGroupDemandGroupedDecimal,
    TableGroupedDecimal, TableMeasureGroupedDecimal, TableRightMergedHundredths, SignalGroupInteger,
    FieldFourDecimals, TableMergedStatus, TableSelectedMergedStatus, RoundaboutFieldLabel,
}

// A cell: text or a number shown with Format ("0", "0.0", "0.00", "0.000"). Spans merge to the right and down.
internal sealed record SheetCell(object? Value, int ColumnSpan = 1, int RowSpan = 1, string Format = "0.0", bool Header = false)
{
    internal FieldSheetStyle FieldStyle { get; init; }
    internal bool FitText { get; init; }
    internal bool BlankInExcel { get; init; }
    internal bool EndSignalColumnGroup { get; init; }
    internal string Text => Value switch
    {
        null => "",
        double n when double.IsPositiveInfinity(n) => "처리 불가",
        double n when double.IsNaN(n) => "",
        double n => n.ToString(Format, CultureInfo.InvariantCulture),
        int n => n.ToString(CultureInfo.InvariantCulture),
        _ => Value.ToString() ?? "",
    };
    internal SheetCell AsResult(ResultMeasure measure)
    {
        if (Value is not double value || !double.IsFinite(value)) return this;
        var separator = Format.IndexOf('.');
        var digits = separator < 0 ? 0 : Format.Length - separator - 1;
        return this with { Value = ResultNumber.Quantize(value, digits, measure) };
    }

    internal string DisplayText(bool grouped) => grouped ? Value switch
    {
        int number => number.ToString("N0", CultureInfo.InvariantCulture),
        double number when double.IsFinite(number) && Format.StartsWith('0') && !Format.Contains('E') =>
            number.ToString("#,##" + Format, CultureInfo.InvariantCulture),
        _ => Text,
    } : Text;

    internal bool IsNumber => Value is double n && double.IsFinite(n) || Value is int;

    // The cast picks the value constructor: with a plain string the record's copy constructor would be the better
    // match (through this conversion) and call it again without end.
    public static implicit operator SheetCell(string text) => new((object)text);
}

internal sealed record SheetPlacedCell(SheetCell Cell, int Row, int Column, int RowSpan, int ColumnSpan);

internal enum SheetScript { Baseline, Subscript, Superscript }

internal sealed record SheetTextRun(string Text, SheetScript Script = SheetScript.Baseline);

internal sealed record SheetFormula(IReadOnlyList<SheetTextRun> Runs)
{
    internal bool ExplicitNormalWeight { get; init; }

    private static readonly System.Text.RegularExpressions.Regex Scripts = new(@"([_^])\{([^{}]+)\}");

    // Report captions use _{...} and ^{...} to place only the characters inside braces off the baseline.
    internal static object WithScripts(string text)
    {
        var matches = Scripts.Matches(text);
        if (matches.Count == 0) return text;
        var runs = new List<SheetTextRun>();
        var end = 0;
        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            if (match.Index > end) runs.Add(new(text[end..match.Index]));
            runs.Add(new(match.Groups[2].Value, match.Groups[1].Value == "_" ? SheetScript.Subscript : SheetScript.Superscript));
            end = match.Index + match.Length;
        }
        if (end < text.Length) runs.Add(new(text[end..]));
        return new SheetFormula(runs);
    }

    public override string ToString() => string.Concat(Runs.Select(run => run.Text));
}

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
