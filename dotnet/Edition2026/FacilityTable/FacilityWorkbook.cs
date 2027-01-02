using System.IO.Compression;
using System.Xml.Linq;
using static Khcm.Edition2026.SectionWorkbook;

namespace Khcm.Edition2026;

internal sealed record FacilityImport(TableRow[] Rows, string Message);

// Moves an analysis table to and from its Excel form. An empty input keeps the form's own formula,
// which continues the value above by the same rule as the table.
internal static class FacilityWorkbook
{
    internal const int Version = 29;

    internal static Stream Template(FacilityTable table) => typeof(FacilityWorkbook).Assembly.GetManifestResourceStream(table.Form)!;

    private static int SheetRow(FacilityTable table, int block, int line, TableColumn column) =>
        table.FirstRow + block * table.SheetRows + line + column.Offset;

    internal static void Save(string path, params (FacilityTable Table, TableRow[] Rows)[] tables)
    {
        SaveForm(path, () => Template(tables[0].Table), file =>
        {
            file.Position = 0;
            using var zip = new ZipArchive(file, ZipArchiveMode.Update, true);
            foreach (var (table, rows) in tables) Fill(zip, table, rows);
            var shown = tables.FirstOrDefault(item => item.Rows.Any(row => row.Count > 0)).Table ?? tables[0].Table;
            Show(zip, shown.Sheet);
        });
    }

    // A form that several tools share opens at the sheet of this one.
    private static void Show(ZipArchive zip, string name)
    {
        var book = ReadXml(zip, "xl/workbook.xml");
        var sheets = book.Descendants(X + "sheet").Select(sheet => (string)sheet.Attribute("name")!).ToArray();
        if (book.Descendants(X + "workbookView").FirstOrDefault() is not { } view) return;
        int before = (int?)view.Attribute("activeTab") ?? 0, after = Array.IndexOf(sheets, name);
        if (after < 0 || after == before) return;
        view.SetAttributeValue("activeTab", after);
        Write("xl/workbook.xml", book);
        foreach (var index in new[] { before, after })
        {
            var part = SheetPart(zip, book, sheets[index]);
            var sheet = ReadXml(zip, part);
            foreach (var item in sheet.Descendants(X + "sheetView")) item.SetAttributeValue("tabSelected", index == after ? "1" : null);
            Write(part, sheet);
        }

        void Write(string part, XDocument document)
        {
            using var stream = zip.GetEntry(part)!.Open();
            stream.SetLength(0);
            document.Save(stream, SaveOptions.DisableFormatting);
        }
    }

    private static void Fill(ZipArchive zip, FacilityTable table, TableRow[] rows)
    {
        table.Validate(rows);
        var lines = table.Analyze(rows);
        for (var i = 0; i < rows.Length; i++)
            if (table.Columns.FirstOrDefault(column => column.Detail && column.Cell.Length == 0 && rows[i].Has(column.Key)) is { } missing)
                throw new InvalidDataException($"{i / table.Lines + 1}번째 {table.Unit}에 '{missing.Title}' 값이 있습니다. 엑셀 분석시트에는 이 칸이 없어 내려받을 수 없습니다.");
        var part = SheetPart(zip, ReadXml(zip, "xl/workbook.xml"), table.Sheet);
        var sheet = ReadXml(zip, part);
        var cells = Cells(sheet);
        void Write(string column, int row, string value, bool number)
        {
            var cell = cells[column + row];
            cell.SetAttributeValue("t", number ? "n" : "inlineStr");
            cell.ReplaceNodes(number ? new XElement(X + "v", value) : new XElement(X + "is", new XElement(X + "t", value)));
        }
        var order = table.FormOrder(lines);
        for (var block = 0; block < order.Length; block++)
            for (var line = 0; line < table.Lines; line++)
            {
                var index = order[block] * table.Lines + line;
                var source = table.FormRow(lines, rows, index);
                foreach (var column in table.Columns)
                {
                    if (!column.IsInput || column.Cell.Length == 0 || !source.TryGetValue(column.Key, out var value)) continue;
                    Write(column.Cell, SheetRow(table, block, line, column), value, column.Kind == TableCell.Number || column.Key == "minutes");
                }
                foreach (var (column, offset, value) in table.FormExtras(lines[index]))
                    Write(column, table.FirstRow + block * table.SheetRows + line + offset, value, false);
            }
        using var stream = zip.GetEntry(part)!.Open();
        stream.SetLength(0);
        sheet.Save(stream, SaveOptions.DisableFormatting);
    }

    internal static FacilityImport Load(string path, FacilityTable table)
    {
        try { return Open(path, zip => Parse(zip, table)); }
        catch (InvalidDataException error) when (error.Message == WrongForm)
        {
            throw new InvalidDataException($"KHCA {table.Title} 엑셀 분석시트가 아닙니다.", error);
        }
    }

    private static FacilityImport Parse(ZipArchive zip, FacilityTable table)
    {
        var sheet = ReadXml(zip, SheetPart(zip, ReadXml(zip, "xl/workbook.xml"), table.Sheet));
        var cells = Cells(sheet);
        var read = CellReader(zip);
        string Title(string address) => cells.TryGetValue(address, out var cell) ? Compact(read(cell)) : "";
        if (table.OldForm(Title) is { } old) throw new FormMismatchException(old);
        if (table.Marks.Any(mark => Title(mark.Cell) != Compact(mark.Title))) throw new InvalidDataException(WrongForm);

        using var template = new ZipArchive(Template(table), ZipArchiveMode.Read);
        var original = Cells(ReadXml(template, SheetPart(template, ReadXml(template, "xl/workbook.xml"), table.Sheet)));
        // A cell that still holds the formula of the form carries a continued value.
        bool Untouched(string address, XElement cell) => cell.Element(X + "f") is { } formula &&
            original.TryGetValue(address, out var source) && source.Element(X + "f") is { } expected &&
            (formula.Value.Length == 0 || Compact(formula.Value) == Compact(expected.Value));

        var issues = new List<string>();
        var rows = new List<TableRow>();
        var continued = new Dictionary<(TableRow Row, string Key), string>();
        var carried = new TableRow();
        var skipped = 0;
        for (var block = 0; block < table.Limit; block++)
        {
            string CellText(string column, int offset) =>
                cells.TryGetValue($"{column}{table.FirstRow + block * table.SheetRows + offset}", out var cell) ? (read(cell) ?? "").Trim() : "";
            var part = Enumerable.Range(0, table.Lines).Select(_ => new TableRow()).ToArray();
            for (var line = 0; line < table.Lines; line++)
                foreach (var column in table.Columns)
                {
                    if (!column.IsInput || column.Cell.Length == 0 || column.Shared && line > 0) continue;
                    var address = column.Cell + SheetRow(table, block, line, column);
                    if (!cells.TryGetValue(address, out var cell)) continue;
                    var value = read(cell);
                    var normal = column.Normalize(value ?? "", out var text);
                    if (Untouched(address, cell))
                    {
                        if (normal && text.Length > 0) continued[(part[line], column.Key)] = text;
                        continue;
                    }
                    if (value is null || !normal || cell.Element(X + "f") is not null && text.Length == 0)
                    {
                        issues.Add($"엑셀 {address} · " + (string.IsNullOrEmpty(value) ? "수식 오류 또는 계산값 없음" : "입력 범위 또는 형식 오류"));
                        continue;
                    }
                    if (text.Length > 0) part[line][column.Key] = text;
                }
            if (!table.ReadForm(part[0], CellText))
            {
                // Rows of the other facility on the same sheet still name the interchange for the rows below.
                if (part[0].Count > 0) skipped++;
                if (part[0].Has("ic")) carried.Clear();
                foreach (var key in new[] { "ic", "region", "speed" }) if (part[0].TryGetValue(key, out var value)) carried[key] = value;
                continue;
            }
            if (!part[0].Has("ic")) foreach (var (key, value) in carried) if (table.Columns.Any(column => column.Key == key && column.Normalize(value, out _))) part[0].TryAdd(key, value);
            carried.Clear();
            rows.AddRange(part);
        }
        rows = table.ArrangeForm(rows);
        // Keep a continued value that this table would not continue by itself, such as one from a row left out above.
        for (var pass = 0; pass < 3; pass++)
        {
            var lines = table.Analyze(rows);
            var changed = false;
            for (var i = 0; i < rows.Count; i++)
                foreach (var column in table.Columns)
                    if (continued.TryGetValue((rows[i], column.Key), out var value) && !rows[i].Has(column.Key) && lines[i].Applied.Text(column.Key) != value)
                    {
                        rows[i][column.Key] = value;
                        changed = true;
                        break;
                    }
            if (!changed) break;
        }
        var filled = rows.FindLastIndex(row => row.Count > 0);
        var count = filled / table.Lines + (filled < 0 ? 0 : 1);
        var result = rows.Take(count * table.Lines).ToArray();
        var used = result.Chunk(table.Lines).Count(part => part.Any(row => row.Count > 0));
        var message = $"{table.Title} {table.Unit} {used}개를 불러왔습니다.";
        if (skipped > 0) message += $"\n다른 도구의 행 {skipped}개는 제외했습니다.";
        if (FormVersion(zip) > Version) message += "\n프로그램보다 새 양식입니다. 최신 KHCA로 업데이트하세요.";
        if (issues.Count > 0) message += $"\n제외하거나 비운 항목 {issues.Count}건\n" + string.Join("\n", issues.Take(6));
        return new(result, message);
    }
}

// The saved form of one or more analysis tables of a tool.
public sealed record FacilityTableProject(Dictionary<string, TableRow[]> Tables)
{
    // The tool that opens a facility name found in a project file.
    internal static string? Tool(string? facility) => facility switch
    {
        TwoLaneTable.Name => TwoLaneFiles.Facility, ArterialTable.Name => ArterialFiles.Facility, PedestrianTable.Name => PedestrianFiles.Facility,
        BicycleTable.Name => BicycleFiles.Facility, TransitTable.Name => TransitFiles.Facility, ConnectorTable.Name => ConnectorFiles.Facility,
        WeavingTable.Name => WeavingFiles.Facility, CorridorTable.Name => CorridorFiles.Facility, _ => facility,
    };

    public static bool IsTable(string path, FacilityTable table) =>
        HighwayFiles.IsProjectPath(path) && FacilityProject.IsFacility(path, table.Facility);

    public static TableRow[][] Open(string path, params FacilityTable[] tables)
    {
        var project = FacilityProject.Read<FacilityTableProject>(path, tables[0].Facility, tables[0].Title + " 분석표");
        return tables.Select(table =>
        {
            var rows = project.Tables?.GetValueOrDefault(table.Facility) ?? [];
            table.Validate(rows);
            return rows;
        }).ToArray();
    }

    public static void Save(string path, params (FacilityTable Table, TableRow[] Rows)[] tables)
    {
        foreach (var (table, rows) in tables) table.Validate(rows);
        FacilityProject.Write(path, tables[0].Table.Facility,
            new FacilityTableProject(tables.ToDictionary(item => item.Table.Facility, item => item.Rows)));
    }
}
