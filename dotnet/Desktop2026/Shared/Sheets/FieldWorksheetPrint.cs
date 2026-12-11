namespace Khcm.Desktop;

// Use the workbook rows and spans for printing. Calculation lines occupy the empty cells
// to their right in Excel, and use the same full width on the PDF page.
internal static class FieldWorksheetPrint
{
    internal static IReadOnlyList<SheetBlock> Blocks(SheetTable worksheet, IReadOnlyList<SheetBlock> supplemental)
    {
        var result = new List<SheetBlock>();
        var pending = new List<IReadOnlyList<SheetCell>>();
        var headerRows = 0;
        var printedNotes = new HashSet<string>(StringComparer.Ordinal);
        var pageStarts = supplemental.OfType<SheetHeading>().Where(heading => heading.StartsPdfPage)
            .Select(heading => heading.Text).ToHashSet(StringComparer.Ordinal);
        var keepSections = supplemental.OfType<SheetHeading>().Where(heading => heading.KeepSectionTogether)
            .Select(heading => heading.Text).ToHashSet(StringComparer.Ordinal);
        var notePageStarts = supplemental.OfType<SheetNote>().Where(note => note.StartsPdfPage)
            .Select(note => note.Text).ToHashSet(StringComparer.Ordinal);
        foreach (var row in worksheet.Rows.Skip(2))
        {
            if (row.Count == 0)
            {
                Flush();
                continue;
            }

            if (row is [var single] && single.FieldStyle is FieldSheetStyle.Band or FieldSheetStyle.Result or
                FieldSheetStyle.Subheading or FieldSheetStyle.Note or FieldSheetStyle.IndentedNote or FieldSheetStyle.Equation)
            {
                Flush();
                printedNotes.Add(single.Text);
                result.Add(single.FieldStyle switch
                {
                    FieldSheetStyle.Band => new SheetHeading(single.Text, 0)
                    {
                        StartsPdfPage = pageStarts.Contains(single.Text), KeepSectionTogether = keepSections.Contains(single.Text),
                    },
                    FieldSheetStyle.Result => new SheetResult(single.Text),
                    FieldSheetStyle.Subheading => new SheetHeading(single.Text, 2),
                    _ => new SheetNote(single.Text) { StartsPdfPage = notePageStarts.Contains(single.Text) },
                });
                continue;
            }

            if (row[0].Header)
            {
                Flush();
                headerRows = 1;
            }
            pending.Add(row);
        }
        Flush();
        result.AddRange(supplemental.OfType<SheetNote>().Where(note => !printedNotes.Contains(note.Text)));
        return result;

        void Flush()
        {
            if (pending.Count == 0) return;
            result.Add(new SheetTable(pending.ToArray(), headerRows));
            pending.Clear();
            headerRows = 0;
        }
    }

    internal static bool IsField(SheetCell cell) => cell.FieldStyle is FieldSheetStyle.Label or FieldSheetStyle.Value or
        FieldSheetStyle.Ratio or FieldSheetStyle.FieldDecimal or FieldSheetStyle.FieldHundredths or
        FieldSheetStyle.FieldInteger or FieldSheetStyle.FieldGroupedInteger;
}
