namespace Khcm.Desktop;

internal static class FacilityPrintNumbers
{
    internal static AnalysisSheet Format(AnalysisSheet sheet) =>
        sheet.GroupNumbers ? sheet with { Blocks = sheet.Blocks.Select(FormatBlock).ToArray() } : sheet;

    private static SheetBlock FormatBlock(SheetBlock block) => block switch
    {
        SheetResult result => result with { Text = FacilityResultNumbers.Inline(result.Text) },
        SheetTable { HeaderRows: 1 } table => FormatTable(table),
        _ => block,
    };

    private static SheetTable FormatTable(SheetTable table)
    {
        var headers = table.Rows[0].Select(cell => cell.Text).ToArray();
        if (headers.LastOrDefault() == "기본값") return table;
        var changed = table.Rows.Skip(1).Select(row =>
        {
            var cells = row.Select(cell => cell.Value).ToArray();
            return (IReadOnlyList<SheetCell>)row.Select((cell, column) =>
            {
                var (label, unit) = FacilityResultNumbers.ColumnContext(headers, cells, column);
                if (cell.Value is double && cell.IsNumber && FacilityResultNumbers.IsCount(label, unit) &&
                    FacilityResultNumbers.HasDecimalInteger(label, cell.DisplayText(grouped: true), unit))
                    return cell with { Format = "0" };
                return cell.Value is string text ? cell with { Value = FacilityResultNumbers.Display(label, text, unit) } : cell;
            }).ToArray();
        });
        return new SheetTable([table.Rows[0], .. changed], table.HeaderRows) { ContinuationTitle = table.ContinuationTitle };
    }
}
