using System.Globalization;
using System.Text.Json;
using Khcm.Edition2026;

// Analysis tables of the remaining facilities. The fixture holds made-up rows and the values
// that the Excel forms (v28, and v29 for two-lane and interchange) gave for them in LibreOffice. A difference stops the run; success adds no output.
internal static partial class FacilityTableChecks
{
    private sealed record Case(string Facility, Dictionary<string, string>[] Rows, Dictionary<string, string>?[] Excel);

    internal static void Run(params FacilityTable[] tables)
    {
        var cases = JsonSerializer.Deserialize<Case[]>(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "FacilityTable", "excel-forms.json")))!;
        var folder = Directory.CreateTempSubdirectory("khca-facility-table-");
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            foreach (var table in tables)
            {
                var own = cases.Where(item => item.Facility == table.Facility).ToArray();
                Require(own.Length > 0, table, "대조 자료 없음");
                foreach (var item in own)
                {
                    var rows = item.Rows.Select(row => new TableRow(row)).ToArray();
                    CompareExcel(table, rows, item.Excel);
                    RoundTrip(table, rows, folder.FullName);
                    CheckEditing(table, rows);
                    CheckDetail(table, rows);
                }
                Require(table.Groups.Sum(group => group.Count) == table.Columns.Count(column => !column.Detail), table, "묶음 열 수");
                Require(table.Columns.Select(column => column.Key).Distinct().Count() == table.Columns.Count, table, "열 이름 중복");
                CheckLimits(table);
                CheckRegion(table);
                if (table is TwoLaneTable) CheckTwoLaneDetail();
                CheckExamples(table);
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            folder.Delete(true);
        }
    }

    private static void Require(bool pass, FacilityTable table, string message)
    {
        if (!pass) throw new InvalidDataException($"{table.Title} 분석표 · {message}");
    }

    private static string Plain(string text)
    {
        text = text.Replace(",", "");
        return text is "–" or "-" ? "" : double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value.ToString("0.######", CultureInfo.InvariantCulture) : text;
    }

    private static void CompareExcel(FacilityTable table, TableRow[] rows, Dictionary<string, string>?[] excel)
    {
        var lines = table.Analyze(rows);
        for (var i = 0; i < lines.Length; i++)
        {
            // The opposing direction of a basic bicycle section belongs to the line above.
            if (table is BicycleTable && i % 2 == 1) continue;
            // Empty rows of an interchange are left out of its form.
            if (excel[i] is not { } expected) continue;
            Require(expected.ContainsKey("!") == lines[i].Error.Length > 0, table, $"{i + 1}줄 안내 {lines[i].Error}");
            if (lines[i].Error.Length > 0) continue;
            foreach (var (key, value) in expected)
            {
                var shown = lines[i].Results.GetValueOrDefault(key) ?? (lines[i].Calculated ? lines[i].Applied.Text(key) : "");
                Require(Plain(value) == Plain(shown), table, $"{i + 1}줄 {key} 엑셀 {value} / 프로그램 {shown}");
            }
        }
    }

    private static string Signature(TableLine line) => string.Join("|", line.Applied.OrderBy(cell => cell.Key, StringComparer.Ordinal)
        .Select(cell => cell.Key + "=" + cell.Value)) + "|" + line.Grade + "|" + line.Message;

    private static void RoundTrip(FacilityTable table, TableRow[] rows, string folder)
    {
        var project = Path.Combine(folder, "table.khca26");
        FacilityTableProject.Save(project, (table, rows));
        Require(FacilityTableProject.IsTable(project, table), table, "저장 파일 종류");
        var opened = FacilityTableProject.Open(project, table)[0];
        Require(opened.Length == rows.Length && opened.Zip(rows).All(pair =>
            pair.First.OrderBy(cell => cell.Key, StringComparer.Ordinal).SequenceEqual(pair.Second.OrderBy(cell => cell.Key, StringComparer.Ordinal))), table, "저장 후 열기");

        var book = Path.Combine(folder, "table.xlsx");
        FacilityWorkbook.Save(book, (table, rows));
        var read = FacilityWorkbook.Load(book, table);
        Require(!read.Message.Contains("비운", StringComparison.Ordinal), table, read.Message);
        // Rows without a type have no place on the interchange form, and its points come back in letter order.
        var typed = table switch { ConnectorTable => "type", WeavingTable => "shape", _ => null };
        if (typed is null)
            Require(read.Rows.Zip(rows).All(pair => pair.First.OrderBy(cell => cell.Key, StringComparer.Ordinal).SequenceEqual(pair.Second.OrderBy(cell => cell.Key, StringComparer.Ordinal))) &&
                rows.Skip(read.Rows.Length).All(row => row.Count == 0), table, "엑셀 저장 후 열기");
        else if (rows.All(row => row.Count == 0 || row.Has(typed)))
            Require(table.Analyze(read.Rows).Where(line => line.Has(typed)).Select(Signature).Order(StringComparer.Ordinal).SequenceEqual(
                table.Analyze(rows).Where(line => line.Has(typed)).Select(Signature).Order(StringComparer.Ordinal)), table, "엑셀 저장 후 열기");
    }

    // Documented values of the v29 forms: the region is needed only where a handbook value depends on it.
    private static void CheckRegion(FacilityTable table)
    {
        void Case(string expected, string result, params (string Key, string Value)[] cells)
        {
            var row = new TableRow(cells.ToDictionary(cell => cell.Key, cell => cell.Value));
            var rows = table.Lines == 2 ? new[] { row, new TableRow() } : [row];
            var line = table.Analyze(rows)[0];
            var actual = line.Error.Length > 0 ? line.Error
                : string.Join("|", result.Split(' ').Select(key => Plain(line.Results.GetValueOrDefault(key) ?? "")));
            Require(actual == expected, table, $"지역 조건 기대 {expected} / 실제 {actual}");
        }
        const string Choose = "지역(도시·지방·관광)을 고르세요.";
        if (table is TwoLaneTable)
        {
            (string, string)[] road = [("passing", "40"), ("middle", "6")];
            const string shown = "peak capacity ratio delayed los";
            Case("373|1603|0.24|48.9|B", shown, [.. road, ("hour", "320")]);
            Case("373|1603|0.24|48.9|B", shown, [.. road, ("hour", "320"), ("daily", "6000")]);
            Case("679|1603|0.43|70.6|C", shown, [.. road, ("daily", "6000"), ("k", "0.16"), ("d", "0.65")]);
            Case("640|1603|0.4|68.5|C", shown, [.. road, ("daily", "6000"), ("region", "지방")]);
            Case(Choose, shown, [.. road, ("daily", "6000"), ("k", "0.16")]);
            Case(Choose, shown, [.. road, ("daily", "6000")]);
        }
        else if (table is ConnectorTable or WeavingTable)
        {
            (string, string)[] volumes = [("ic", "가IC"), ("speed", "100"), ("middle", "10"), ("main", "2000")];
            void Both(string expected, string shown, (string, string)[] cells)
            {
                Case(expected, shown, [.. cells, ("phf", "0.95")]);
                Case(expected, shown, [.. cells, ("region", "지방")]);
                Case(Choose, shown, cells);
            }
            if (table is WeavingTable)
                Both("0.55|94.7|10.7|B", "ratio meanSpeed density los", [.. volumes, ("up", "2"), ("down", "2"), ("rampIn", "1"), ("rampOut", "1"),
                    ("length", "400"), ("exit", "400"), ("entry", "300"), ("through", "50")]);
            else
                foreach (var (type, expected) in new[] { (ConnectorTable.Merge, "0.61|14.7|C"), (ConnectorTable.Diverge, "0.51|12.7|C") })
                    Both(expected, "mainRatio density los", [.. volumes, ("type", type), ("direction", "→"), ("lanes", "2"), ("rampLanes", "1"),
                        ("rampSpeed", "50"), ("length", "200"), ("ramp", "400")]);
        }
    }

    private static void CheckLimits(FacilityTable table)
    {
        foreach (var column in table.Columns.Where(column => column.Kind == TableCell.Number))
        {
            string Text(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);
            Require(column.Normalize(Text(column.Min), out _) && column.Normalize(Text(column.Max), out _) &&
                !column.Normalize(Text(column.Max + 1), out _) && !column.Normalize(Text(column.Min - 1), out _) && !column.Normalize("가", out _),
                table, "입력 범위 " + column.Label);
        }
        var rows = Enumerable.Range(0, (table.Limit + 1) * table.Lines).Select(_ => new TableRow()).ToArray();
        var refused = false;
        try { table.Validate(rows); }
        catch (InvalidDataException) { refused = true; }
        Require(refused, table, "행 수 제한");
        Require(table.Analyze(rows[..^table.Lines]).All(line => !line.Calculated && line.Message.Length == 0), table, "빈 표");
    }
}
