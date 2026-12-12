using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace Khcm.Desktop;

// A one-sheet Excel workbook (Office Open XML, ECMA-376) written directly with System.IO.Compression, so no
// third-party package is needed. Text is stored as inline strings; numbers stay numbers with a display format.
// Printing: A4 landscape, fitted to the page width, the title and page number in the footer.
internal static class XlsxSheetWriter
{
    private const int Title = 1, Subtitle = 2, Band = 3, Section = 4, Item = 5, Header = 6, Label = 7, Text = 8,
        Number0 = 9, Number1 = 10, Number2 = 11, Number3 = 12, Note = 13, Result = 14, FieldLabel = 15, FieldValue = 16, Number4 = 17, Number5 = 18, NumberScientific4 = 19, NumberGrouped = 20, NumberHeader = 21,
        MergedHeader = 22, MergedText = 23;

    internal static void Write(AnalysisSheet sheet, string path)
    {
        // Explicit worksheets already have authored formats. Only the block-based output needs normalization.
        if (sheet.Worksheet is null || sheet.WideSignalReport)
            sheet = FacilityPrintNumbers.Format(sheet);
        var temporary = path + ".tmp";
        using (var file = File.Create(temporary))
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
        {
            var contentTypes = ContentTypes;
            Entry(zip, "_rels/.rels", RootRelations);
            var workbook = sheet.SignalReport || sheet.KhcsExcelPrint ? Workbook.Replace("분석지", "분석결과") : Workbook;
            var relations = WorkbookRelations;
            if (sheet.WideSignalReport)
            {
                contentTypes = contentTypes.Replace("</Types>",
                    """<Override PartName="/xl/worksheets/sheet2.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>""");
                relations = relations.Replace("</Relationships>",
                    """<Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet2.xml"/></Relationships>""");
                workbook = workbook.Replace("</sheets>",
                    """<sheet name="인쇄용" sheetId="2" r:id="rId3"/></sheets>""").Replace("</workbook>",
                    """<definedNames><definedName name="_xlnm.Print_Titles" localSheetId="1">'인쇄용'!$1:$2</definedName></definedNames></workbook>""");
                Entry(zip, "xl/worksheets/sheet2.xml", Worksheet(sheet.ForPrint()));
            }
            Entry(zip, "[Content_Types].xml", contentTypes);
            Entry(zip, "xl/workbook.xml", workbook);
            Entry(zip, "xl/_rels/workbook.xml.rels", relations);
            Entry(zip, "xl/styles.xml", sheet.FieldWorksheet || SignalFieldStyles(sheet) ? FacilityFieldSheetStyles.Xml : sheet.SignalReport ? SignalStyles : sheet.Worksheet is not null ? WorksheetStyles : sheet.GroupNumbers ? (sheet.KhcsExcelPrint ? ReferencePrintStyles : GroupedStyles) : Styles);
            Entry(zip, "xl/worksheets/sheet1.xml", Worksheet(sheet));
        }
        File.Move(temporary, path, overwrite: true);
    }

    private static void Entry(ZipArchive zip, string name, string content)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name, CompressionLevel.Optimal).Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private sealed class Grid(int columns)
    {
        internal int Columns { get; } = columns;
        internal readonly SortedList<int, SortedList<int, (int Style, object? Value)>> Cells = new();
        internal readonly List<string> Merges = [];
        internal readonly Dictionary<int, double> Heights = new();
        internal readonly SortedSet<int> SafeBreaks = new();
        internal int Row = 1;

        internal void Set(int row, int column, int style, object? value = null)
        {
            if (!Cells.TryGetValue(row, out var line)) Cells[row] = line = new();
            line[column] = (style, value);
        }

        // A value across columns [first, last] of the current row, merged and styled throughout.
        internal void Span(int row, int first, int last, int style, object? value, int rows = 1)
        {
            for (var r = row; r < row + rows; r++)
                for (var c = first; c <= last; c++)
                    Set(r, c, style, r == row && c == first ? value : null);
            if (last > first || rows > 1) Merges.Add($"{Reference(row, first)}:{Reference(row + rows - 1, last)}");
        }

        internal void Height(int row, double points) => Heights[row] = Math.Max(Heights.GetValueOrDefault(row), points);
    }

    private static string Worksheet(AnalysisSheet sheet)
    {
        var signalFieldStyles = SignalFieldStyles(sheet);
        var grid = new Grid(sheet.Columns);
        var last = grid.Columns - 1;
        if (sheet.Worksheet is { } worksheet)
        {
            foreach (var placed in worksheet.Placed)
            {
                var row = placed.Row + 1;
                var cell = placed.Cell;
                var style = sheet.FieldWorksheet ? (int)cell.FieldStyle : row switch
                {
                    1 => Title,
                    2 => Subtitle,
                    _ when cell.Header => cell.IsNumber ? NumberHeader : Header,
                    _ when cell.FitText => Subtitle,
                    _ when WorksheetGroupsInteger(cell) => NumberGrouped,
                    _ => StyleFor(cell),
                };
                grid.Span(row, placed.Column, placed.Column + placed.ColumnSpan - 1, style,
                    row == 2 && placed.Column == 0 ? null
                    : cell.IsNumber || cell.Value is SheetFormula ? cell.Value : cell.Text, placed.RowSpan);
                if (cell.Header && placed.ColumnSpan == grid.Columns)
                    grid.Height(row, row == worksheet.RowCount || cell.FieldStyle == FieldSheetStyle.Result ? 27 : 19);
            }
            grid.Row = worksheet.RowCount + 1;
        }
        else
        {
            if (sheet.SignalReport)
            {
                grid.Set(grid.Row++, 0, Title, sheet.Title);
                grid.Set(grid.Row++, 0, Subtitle);
            }
            else
            {
                grid.Span(grid.Row, 0, last, Title, sheet.Title);
                grid.Height(grid.Row++, 24);
                grid.Span(grid.Row++, 0, last, Subtitle, null);
            }
            grid.Row++;
            var followingHeading = false;
            foreach (var block in sheet.Blocks)
            {
                if (sheet.SignalPrintLayout && !followingHeading)
                    grid.SafeBreaks.Add(grid.Row);
                followingHeading = block is SheetHeading;
                switch (block)
                {
                    case SheetHeading { Level: 0 } heading:
                        if (grid.Row > 4) grid.Row++;
                        grid.Span(grid.Row, 0, last, Band, (object?)heading.Formula ?? heading.Text);
                        grid.Height(grid.Row++, sheet.SignalReport ? 19 : 20);
                        break;
                    case SheetHeading heading:
                        if (sheet.SignalReport)
                            grid.Set(grid.Row++, 0, heading.Level == 1 ? Section :
                                signalFieldStyles && heading.PlainCaption ? Note : Item, (object?)heading.Formula ?? heading.Text);
                        else
                            grid.Span(grid.Row++, 0, last, heading.Level == 1 ? Section : Item, (object?)heading.Formula ?? heading.Text);
                        break;
                    case SheetNote { IncludeInExcel: true } note:
                        grid.Span(grid.Row, 0, last, Note, (object?)note.Formula ?? note.Text);
                        grid.Height(grid.Row++, 15 * (1 + note.Text.Count(c => c == '\n')));
                        break;
                    case SheetResult result:
                        if (!sheet.SignalReport && !sheet.CompactWorkbookRows) grid.Row++;
                        grid.Span(grid.Row, 0, last, Result, result.BlankInExcel ? null : (object?)result.Formula ?? result.Text);
                        grid.Height(grid.Row++, sheet.SignalReport ? 27 : 26);
                        break;
                    case SheetFields { SingleColumn: true } fields:
                        foreach (var (label, value) in fields.Items)
                        {
                            grid.Set(grid.Row, 0, FieldLabel, label);
                            grid.Span(grid.Row++, 1, last, FieldValue, value);
                        }
                        break;
                    case SheetFields fields:
                        var middle = Math.Max(2, grid.Columns / 2 - (sheet.SignalReport && grid.Columns % 2 == 0 ? 1 : 0));
                        for (var i = 0; i < fields.Items.Count; i += 2)
                        {
                            grid.Set(grid.Row, 0, FieldLabel, fields.Items[i].Label);
                            var paired = i + 1 < fields.Items.Count;
                            if (sheet.SignalReport && !paired)
                            {
                                var value = fields.Items[i].Value;
                                grid.Span(grid.Row, 1, last, FieldValue,
                                    double.TryParse(value, out var number) ? number : FieldText(value));
                            }
                            else grid.Span(grid.Row, 1, middle - 1, FieldValue, FieldText(fields.Items[i].Value));
                            if (paired)
                            {
                                var labelEnd = Math.Min(last, middle + (sheet.SignalReport ? 1 : 0));
                                grid.Span(grid.Row, middle, labelEnd, FieldLabel, fields.Items[i + 1].Label);
                                if (labelEnd < last) grid.Span(grid.Row, labelEnd + 1, last, FieldValue, FieldText(fields.Items[i + 1].Value));
                            }
                            grid.Row++;
                        }
                        break;
                    case SheetTable table:
                        foreach (var placed in table.Placed)
                        {
                            var blank = placed.Cell.BlankInExcel;
                            var header = placed.Row < table.HeaderRows || placed.Cell.Header;
                            var fitText = sheet.FitNotes && placed.Cell.FitText && placed.Cell.Text.Length > 0;
                            var style = header ? Header : fitText ? Note : !sheet.SignalReport && placed.Column == 0 ? Label : StyleFor(placed.Cell);
                            if (signalFieldStyles) style = -(int)SignalTableStyle(placed, header, style);
                            var row = grid.Row + placed.Row;
                            var from = sheet.GroupNumbers ? placed.Column * grid.Columns / table.Columns : placed.Column;
                            var end = sheet.GroupNumbers ? (placed.Column + placed.ColumnSpan) * grid.Columns / table.Columns
                                : placed.Column + placed.ColumnSpan;
                            grid.Span(row, from, end - 1, style,
                                blank ? null : placed.Cell.IsNumber || placed.Cell.Value is SheetFormula
                                    ? placed.Cell.Value : placed.Cell.Text, placed.RowSpan);
                            if (!sheet.SignalReport && !placed.Cell.IsNumber)
                            {
                                var lines = 1 + placed.Cell.Text.Count(c => c == '\n');
                                if (lines > 1) grid.Height(row, 14.5 * lines / placed.RowSpan + 2);
                            }
                            if ((sheet.SignalPrintLayout || fitText) && !placed.Cell.IsNumber)
                            {
                                var characters = Enumerable.Range(placed.Column + 1, placed.ColumnSpan).Sum(sheet.ColumnWidth) - 1;
                                var wrappedLines = placed.Cell.Text.Split('\n').Sum(line =>
                                    Math.Max(1, Math.Ceiling(line.Sum(character => character > 255 ? 1.8 : 1) / characters)));
                                grid.Height(row, Math.Min(409, 3 + 13 * wrappedLines / placed.RowSpan));
                            }
                        }
                        if (sheet.SignalPrintLayout && Enumerable.Range(grid.Row, table.RowCount)
                            .Sum(row => grid.Heights.GetValueOrDefault(row, 15)) > 460)
                            for (var row = table.HeaderRows + 1; row < table.RowCount; row++)
                                if (table.CanBreakBefore(row)) grid.SafeBreaks.Add(grid.Row + row);
                        grid.Row += table.RowCount + (sheet.SignalReport || sheet.CompactWorkbookRows ? 0 : 1);
                        break;
                }
            }

        }

        var xml = new StringBuilder();
        xml.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
        xml.Append("""<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">""");
        xml.Append(sheet.SignalPrintLayout ? """<sheetPr><pageSetUpPr fitToPage="0"/></sheetPr>"""
            : """<sheetPr><pageSetUpPr fitToPage="1"/></sheetPr>""");
        xml.Append($"""<dimension ref="A1:{Reference(Math.Max(1, grid.Row - 1), last)}"/>""");
        xml.Append("""<sheetViews><sheetView workbookViewId="0" showGridLines="0"/></sheetViews>""");
        xml.Append(!sheet.FieldWorksheet && !signalFieldStyles && (sheet.SignalReport || sheet.Worksheet is not null) ? """<sheetFormatPr defaultColWidth="9.140625" defaultRowHeight="15"/>"""
            : sheet.KhcsExcelPrint || sheet.FieldWorksheet ? """<sheetFormatPr baseColWidth="8" defaultRowHeight="15"/>"""
            : """<sheetFormatPr defaultRowHeight="16.5"/>""");
        if (sheet.SignalReport || sheet.Worksheet is not null || sheet.FitNotes)
        {
            xml.Append("<cols>");
            var columnStyle = sheet.FieldWorksheet ? $" style=\"{(int)FieldSheetStyle.ColumnDefault}\""
                : signalFieldStyles ? $" style=\"{(int)FieldSheetStyle.SignalColumnDefault}\"" : "";
            for (var i = 1; i <= grid.Columns; i++)
            {
                var width = sheet.ColumnWidth(i);
                var first = i;
                while (sheet.FieldWorksheet && i < grid.Columns && sheet.ColumnWidth(i + 1) == width) i++;
                xml.Append(CultureInfo.InvariantCulture, $"""<col min="{first}" max="{i}" width="{width}" customWidth="1"{columnStyle}/>""");
            }
            if (sheet.FieldWorksheet || signalFieldStyles)
                xml.Append($"""<col min="{grid.Columns + 1}" max="16384" width="9.140625" customWidth="1"{columnStyle}/>""");
            xml.Append("</cols>");
        }
        else xml.Append($"""<cols><col min="1" max="1" width="24" customWidth="1"/><col min="2" max="{grid.Columns}" width="9.5" customWidth="1"/></cols>""");
        var columnNames = Enumerable.Range(0, grid.Columns).Select(ColumnName).ToArray();
        xml.Append("<sheetData>");
        foreach (var (row, cells) in grid.Cells)
        {
            var rowName = row.ToString(CultureInfo.InvariantCulture);
            xml.Append($"""<row r="{rowName}" """);
            if (grid.Heights.TryGetValue(row, out var height))
                xml.Append(CultureInfo.InvariantCulture, $"""ht="{height:0.##}" customHeight="1" """);
            xml.Append('>');
            foreach (var (column, (cellStyle, value)) in cells)
            {
                var style = signalFieldStyles ? (int)SignalCellStyle(cellStyle, value) : cellStyle;
                var columnName = columnNames[column];
                switch (value)
                {
                    case double number:
                        xml.Append(CultureInfo.InvariantCulture, $"""<c r="{columnName}{rowName}" s="{style}"><v>{number:R}</v></c>""");
                        break;
                    case int number:
                        xml.Append($"""<c r="{columnName}{rowName}" s="{style}"><v>{number}</v></c>""");
                        break;
                    case SheetFormula formula:
                        xml.Append($"""<c r="{columnName}{rowName}" s="{style}" t="inlineStr"><is>""");
                        foreach (var run in formula.Runs)
                        {
                            var align = run.Script switch
                            {
                                SheetScript.Subscript => "subscript",
                                SheetScript.Superscript => "superscript",
                                _ => "baseline",
                            };
                            var weight = formula.ExplicitNormalWeight ? """<b val="0"/>""" : "";
                            xml.Append($"""<r><rPr>{weight}<rFont val="맑은 고딕"/><family val="2"/><color rgb="FF000000"/><sz val="9"/><vertAlign val="{align}"/></rPr><t xml:space="preserve">{Escape(run.Text)}</t></r>""");
                        }
                        xml.Append("</is></c>");
                        break;
                    case string { Length: > 0 } text:
                        xml.Append($"""<c r="{columnName}{rowName}" s="{style}" t="inlineStr"><is><t xml:space="preserve">{Escape(text)}</t></is></c>""");
                        break;
                    default:
                        xml.Append($"""<c r="{columnName}{rowName}" s="{style}"/>""");
                        break;
                }
            }
            xml.Append("</row>");
        }
        xml.Append("</sheetData>");
        if (grid.Merges.Count > 0)
        {
            xml.Append($"""<mergeCells count="{grid.Merges.Count}">""");
            foreach (var merge in grid.Merges) xml.Append($"""<mergeCell ref="{merge}"/>""");
            xml.Append("</mergeCells>");
        }
        if (sheet.KhcsExcelPrint)
        {
            // Print defaults observed across the 43 KHCS 1.1 reference workbooks.
            xml.Append("""<printOptions horizontalCentered="0" verticalCentered="0" headings="0" gridLines="0"/>""");
            xml.Append("""<pageMargins left="0.75" right="0.75" top="0.75" bottom="0.5" header="0.5" footer="0.75"/>""");
            xml.Append("""<pageSetup paperSize="9" orientation="landscape" fitToHeight="0" pageOrder="downThenOver" blackAndWhite="0" draft="0" errors="displayed"/>""");
        }
        else if (sheet.Worksheet is not null)
        {
            xml.Append("""<pageMargins left="0.75" right="0.75" top="0.75" bottom="0.5" header="0.5" footer="0.75"/>""");
            xml.Append("""<pageSetup paperSize="9" orientation="landscape" fitToWidth="1" fitToHeight="0" pageOrder="downThenOver"/>""");
        }
        else if (sheet.SignalPrintLayout)
        {
            xml.Append("""<pageMargins left="0.4" right="0.4" top="0.5" bottom="0.6" header="0.3" footer="0.3"/>""");
            // Excel ignores manual page breaks in fit-to-page mode. Fit the width at a fixed
            // scale with room for printer rounding, then break where the table can be split.
            var width = Enumerable.Range(1, grid.Columns).Sum(column => (7 * sheet.ColumnWidth(column) + 5) * .75);
            var scale = Math.Clamp((int)(76000 / width), 10, 100);
            xml.Append($"""<pageSetup paperSize="9" orientation="landscape" scale="{scale}" pageOrder="downThenOver"/>""");
            xml.Append("""<headerFooter><oddFooter>&amp;R&amp;8&amp;P / &amp;N</oddFooter></headerFooter>""");
            AppendPrintBreaks(xml, grid, scale);
        }
        else
        {
            if (!sheet.SignalReport) xml.Append("""<printOptions horizontalCentered="1"/>""");
            xml.Append(sheet.SignalReport ? """<pageMargins left="0.75" right="0.75" top="0.75" bottom="0.5" header="0.5" footer="0.75"/>"""
                : """<pageMargins left="0.4" right="0.4" top="0.5" bottom="0.6" header="0.3" footer="0.3"/>""");
            var orientation = sheet.GroupNumbers && !sheet.FacilityLandscape ? "portrait" : "landscape";
            var order = sheet.SignalReport ? " pageOrder=\"downThenOver\"" : "";
            xml.Append($"""<pageSetup paperSize="9" orientation="{orientation}" fitToWidth="1" fitToHeight="0"{order}/>""");
        }
        if (!sheet.SignalReport && sheet.Worksheet is null && !sheet.KhcsExcelPrint)
            xml.Append("""<headerFooter><oddFooter>&amp;R&amp;8&amp;P / &amp;N</oddFooter></headerFooter>""");
        xml.Append("</worksheet>");
        return xml.ToString();

        string FieldText(string value) => sheet.SignalReport && value == "미입력" ? "" : value;
    }

    private static bool SignalFieldStyles(AnalysisSheet sheet) => sheet.SignalReport && sheet.KhcsExcelPrint && !sheet.FieldWorksheet;

    internal static bool WorksheetGroupsInteger(SheetCell cell) => cell.IsNumber && (cell.Format == "#,##0" ||
        cell.Format == "0" && Math.Abs(Convert.ToDouble(cell.Value, CultureInfo.InvariantCulture)) >= 999.5);

    internal static FieldSheetStyle SignalWorksheetStyle(SheetPlacedCell placed, int headerRows)
    {
        var header = placed.Row < headerRows || placed.Cell.Header;
        return SignalTableStyle(placed, header, header ? Header : StyleFor(placed.Cell));
    }

    private static FieldSheetStyle SignalTableStyle(SheetPlacedCell placed, bool header, int style)
    {
        if (placed.Cell.FieldStyle != FieldSheetStyle.Default) return placed.Cell.FieldStyle;
        var merged = placed.ColumnSpan > 1 || placed.RowSpan > 1;
        if (merged && !placed.Cell.IsNumber) style = header ? MergedHeader : MergedText;
        if (!header && placed.Column == 0 && placed.RowSpan > 1)
            style = -(int)FieldSheetStyle.SignalVerticalGroupLabel;
        if (placed.Cell.BlankInExcel && !header && placed.Cell.IsNumber)
            style = merged ? MergedText : Text;
        var resolved = SignalCellStyle(style, placed.Cell.Value);
        return !placed.Cell.EndSignalColumnGroup ? resolved : resolved switch
        {
            FieldSheetStyle.TableCenteredInteger => FieldSheetStyle.SignalGroupInteger,
            FieldSheetStyle.TableCenteredDecimal => FieldSheetStyle.SignalGroupDecimal,
            FieldSheetStyle.SignalCellGroupedDecimal => FieldSheetStyle.SignalGroupGroupedDecimal,
            FieldSheetStyle.TableCenteredHundredths => FieldSheetStyle.SignalGroupHundredths,
            FieldSheetStyle.TableCenteredThousandths => FieldSheetStyle.SignalGroupThousandths,
            _ => resolved,
        };
    }

    private static FieldSheetStyle SignalCellStyle(int style, object? value) => style switch
    {
        < 0 => (FieldSheetStyle)(-style),
        Title => FieldSheetStyle.Title,
        Subtitle => FieldSheetStyle.Subtitle,
        Band => FieldSheetStyle.Band,
        Section => FieldSheetStyle.Subheading,
        Item => FieldSheetStyle.SignalItemCaption,
        Header when value is int or double => FieldSheetStyle.SignalHeaderInteger,
        Header => FieldSheetStyle.TableHeader,
        MergedHeader => FieldSheetStyle.TableMergedHeader,
        MergedText => FieldSheetStyle.SignalMergedText,
        Number0 => FieldSheetStyle.TableCenteredInteger,
        Number1 when value is double number && Math.Abs(number) >= 1000 => FieldSheetStyle.SignalCellGroupedDecimal,
        Number1 => FieldSheetStyle.TableCenteredDecimal,
        Number2 => FieldSheetStyle.TableCenteredHundredths,
        Number3 => FieldSheetStyle.TableCenteredThousandths,
        Number4 => FieldSheetStyle.SignalCellFourDecimals,
        Number5 => FieldSheetStyle.SignalCellFiveDecimals,
        Note => FieldSheetStyle.Note,
        Result => FieldSheetStyle.Result,
        FieldLabel => FieldSheetStyle.Label,
        FieldValue when value is double or int => FieldSheetStyle.FieldInteger,
        FieldValue => FieldSheetStyle.Value,
        _ => FieldSheetStyle.TableStatus,
    };

    private static void AppendPrintBreaks(StringBuilder xml, Grid grid, int scale)
    {
        var offsets = new double[grid.Row + 1];
        for (var row = 1; row < grid.Row; row++)
            offsets[row + 1] = offsets[row] + grid.Heights.GetValueOrDefault(row, 15);
        var available = 50000d / scale;
        var from = 1;
        var breaks = new List<int>();
        while (offsets[grid.Row] - offsets[from] > available)
        {
            var next = grid.SafeBreaks.Where(row => row > from && offsets[row] - offsets[from] <= available).LastOrDefault();
            if (next == 0) break;
            breaks.Add(next - 1);
            from = next;
            available = 50000d / scale - offsets[3];
        }
        AppendRowBreaks(xml, breaks);
    }

    private static void AppendRowBreaks(StringBuilder xml, IReadOnlyList<int> breaks)
    {
        if (breaks.Count == 0) return;
        xml.Append($"""<rowBreaks count="{breaks.Count}" manualBreakCount="{breaks.Count}">""");
        foreach (var row in breaks) xml.Append($"""<brk id="{row}" min="0" max="16383" man="1"/>""");
        xml.Append("</rowBreaks>");
    }

    private static int StyleFor(SheetCell cell) => !cell.IsNumber ? Text : cell.Value is int ? Number0 : cell.Format switch
    {
        "0" => Number0,
        "0.00" => Number2,
        "0.000" => Number3,
        "0.0000" => Number4,
        "0.00000" => Number5,
        "0.0000E+0" => NumberScientific4,
        _ => Number1,
    };

    private static string Escape(string text) => SecurityElement.Escape(text.Replace("\r", ""));

    private static string Reference(int row, int column) => ColumnName(column) + row.ToString(CultureInfo.InvariantCulture);

    private static string ColumnName(int column)
    {
        var name = "";
        for (var n = column + 1; n > 0; n = (n - 1) / 26) name = (char)('A' + (n - 1) % 26) + name;
        return name;
    }

    private const string ContentTypes = """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
        <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
        <Default Extension="xml" ContentType="application/xml"/>
        <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
        <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
        <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
        </Types>
        """;

    private const string RootRelations = """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
        <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
        </Relationships>
        """;

    private const string Workbook = """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
        <sheets><sheet name="분석지" sheetId="1" r:id="rId1"/></sheets>
        </workbook>
        """;

    private const string WorkbookRelations = """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
        <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
        <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
        </Relationships>
        """;

    private static readonly string GroupedStyles = Styles
        .Replace("numFmtId=\"1\"", "numFmtId=\"3\"")
        .Replace("numFmtId=\"2\"", "numFmtId=\"4\"")
        .Replace("formatCode=\"0.", "formatCode=\"#,##0.")
        .Replace("formatCode=\"#,##0.0000E+0\"", "formatCode=\"0.0000E+0\"");

    private static readonly string SignalStyles = Styles
        .Replace("FF1F2430", "FF282D37").Replace("FF6B7280", "FF7C8A9C")
        .Replace("FF4A4F63", "FF78828C").Replace("FFECEBFB", "FFE8F1FA")
        .Replace("FF3C2A8C", "FF1F3864").Replace("FFC9CDD6", "FFCCD5DF")
        .Replace("""<sz val="14"/><color rgb="FF282D37"/>""", """<sz val="10.5"/><color rgb="FF1F3864"/>""")
        .Replace("""<sz val="9"/><color rgb="FF7C8A9C"/>""", """<sz val="8.5"/><color rgb="FF7C8A9C"/>""")
        .Replace("""<sz val="10"/><color rgb="FFFFFFFF"/>""", """<sz val="9.5"/><color rgb="FFFFFFFF"/>""")
        .Replace("""<sz val="12"/><color rgb="FF1F3864"/>""", """<sz val="10.5"/><color rgb="FF1F3864"/>""")
        .Replace("""horizontal="center" vertical="center"/>""", """horizontal="center" vertical="center" shrinkToFit="1"/>""")
        .Replace("formatCode=\"0.0\"", "formatCode=\"#,##0.0\"");

    // Fonts: 0 body, 1 title, 2 subtitle, 3 band, 4 bold, 5 note, 6 result. Fills: 2 band, 3 header, 4 label.
    // Number formats: 1 "0", 2 "0.00", 164 "0.0", 165 "0.000".
    private static readonly string WorksheetStyles = Styles
        // Excel measures column widths against the Normal style's digit width.
        .Replace("<fonts count=\"7\">", "<fonts count=\"8\">", StringComparison.Ordinal)
        .Replace("</fonts>", """<font><sz val="11"/><name val="Calibri"/><family val="2"/></font></fonts>""", StringComparison.Ordinal)
        .Replace("""<cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>""",
            """<cellStyleXfs count="1"><xf numFmtId="0" fontId="7" fillId="0" borderId="0"/></cellStyleXfs>""", StringComparison.Ordinal)
        .Replace("<cellXfs count=\"20\">", "<cellXfs count=\"22\">", StringComparison.Ordinal)
        .Replace("</cellXfs>",
            """
            <xf numFmtId="3" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
            <xf numFmtId="1" fontId="4" fillId="3" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center" wrapText="1"/></xf>
            </cellXfs>
            """,
            StringComparison.Ordinal);

    // Match workbook typography and bands for facility print forms. Keep cell styles and print geometry stable.
    private static string ReferencePrintStyles => GroupedStyles
        .Replace("FF1F2430", "FF282D37", StringComparison.Ordinal)
        .Replace("FF4A4F63", "FF78828C", StringComparison.Ordinal)
        .Replace("FFECEBFB", "FFE8F1FA", StringComparison.Ordinal)
        .Replace("FFF6F7F9", "FFEAF2FB", StringComparison.Ordinal)
        .Replace("FF3C2A8C", "FF1F3864", StringComparison.Ordinal)
        .Replace("FFC9CDD6", "FFCED8E5", StringComparison.Ordinal)
        .Replace("""<bgColor indexed="64"/>""", "", StringComparison.Ordinal)
        .Replace("fillId=\"4\"", "fillId=\"0\"", StringComparison.Ordinal)
        .Replace("<left/><right/><top/><bottom/>", PlainReferenceEdges, StringComparison.Ordinal)
        .Replace("<diagonal/>", """<diagonal><color rgb="FF000000"/></diagonal>""", StringComparison.Ordinal)
        .Replace("""<family val="3"/><charset val="129"/>""", """<family val="2"/><vertAlign val="baseline"/>""", StringComparison.Ordinal)
        .Replace("""<sz val="14"/><color rgb="FF282D37"/>""", """<sz val="10.5"/><color rgb="FF1F3864"/>""", StringComparison.Ordinal)
        .Replace("""<sz val="10"/><color rgb="FFFFFFFF"/>""", """<sz val="9.5"/><color rgb="FFFFFFFF"/>""", StringComparison.Ordinal);

    private const string PlainReferenceEdges = """
        <left><color rgb="FF000000"/></left><right><color rgb="FF000000"/></right><top><color rgb="FF000000"/></top><bottom><color rgb="FF000000"/></bottom>
        """;

    private const string Styles = """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
        <numFmts count="5"><numFmt numFmtId="164" formatCode="0.0"/><numFmt numFmtId="165" formatCode="0.000"/><numFmt numFmtId="166" formatCode="0.0000"/><numFmt numFmtId="167" formatCode="0.00000"/><numFmt numFmtId="168" formatCode="0.0000E+0"/></numFmts>
        <fonts count="7">
        <font><sz val="9"/><color rgb="FF1F2430"/><name val="맑은 고딕"/><family val="3"/><charset val="129"/></font>
        <font><b/><sz val="14"/><color rgb="FF1F2430"/><name val="맑은 고딕"/><family val="3"/><charset val="129"/></font>
        <font><sz val="9"/><color rgb="FF6B7280"/><name val="맑은 고딕"/><family val="3"/><charset val="129"/></font>
        <font><b/><sz val="10"/><color rgb="FFFFFFFF"/><name val="맑은 고딕"/><family val="3"/><charset val="129"/></font>
        <font><b/><sz val="9"/><color rgb="FF1F2430"/><name val="맑은 고딕"/><family val="3"/><charset val="129"/></font>
        <font><sz val="8"/><color rgb="FF6B7280"/><name val="맑은 고딕"/><family val="3"/><charset val="129"/></font>
        <font><b/><sz val="12"/><color rgb="FF3C2A8C"/><name val="맑은 고딕"/><family val="3"/><charset val="129"/></font>
        </fonts>
        <fills count="5">
        <fill><patternFill patternType="none"/></fill>
        <fill><patternFill patternType="gray125"/></fill>
        <fill><patternFill patternType="solid"><fgColor rgb="FF4A4F63"/><bgColor indexed="64"/></patternFill></fill>
        <fill><patternFill patternType="solid"><fgColor rgb="FFECEBFB"/><bgColor indexed="64"/></patternFill></fill>
        <fill><patternFill patternType="solid"><fgColor rgb="FFF6F7F9"/><bgColor indexed="64"/></patternFill></fill>
        </fills>
        <borders count="2">
        <border><left/><right/><top/><bottom/><diagonal/></border>
        <border><left style="thin"><color rgb="FFC9CDD6"/></left><right style="thin"><color rgb="FFC9CDD6"/></right><top style="thin"><color rgb="FFC9CDD6"/></top><bottom style="thin"><color rgb="FFC9CDD6"/></bottom><diagonal/></border>
        </borders>
        <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
        <cellXfs count="20">
        <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
        <xf numFmtId="0" fontId="1" fillId="0" borderId="0" xfId="0" applyFont="1"><alignment vertical="center"/></xf>
        <xf numFmtId="0" fontId="2" fillId="0" borderId="0" xfId="0" applyFont="1"/>
        <xf numFmtId="0" fontId="3" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1" applyAlignment="1"><alignment vertical="center" indent="1"/></xf>
        <xf numFmtId="0" fontId="4" fillId="0" borderId="0" xfId="0" applyFont="1" applyAlignment="1"><alignment vertical="center"/></xf>
        <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="center"/></xf>
        <xf numFmtId="0" fontId="4" fillId="3" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center" wrapText="1"/></xf>
        <xf numFmtId="0" fontId="0" fillId="4" borderId="1" xfId="0" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center" wrapText="1"/></xf>
        <xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center" wrapText="1"/></xf>
        <xf numFmtId="1" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
        <xf numFmtId="164" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
        <xf numFmtId="2" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
        <xf numFmtId="165" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
        <xf numFmtId="0" fontId="5" fillId="0" borderId="0" xfId="0" applyFont="1" applyAlignment="1"><alignment vertical="top" wrapText="1"/></xf>
        <xf numFmtId="0" fontId="6" fillId="3" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
        <xf numFmtId="0" fontId="4" fillId="0" borderId="0" xfId="0" applyFont="1" applyAlignment="1"><alignment vertical="center"/></xf>
        <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="center"/></xf>
        <xf numFmtId="166" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
        <xf numFmtId="167" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
        <xf numFmtId="168" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
        </cellXfs>
        <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
        </styleSheet>
        """;
}
