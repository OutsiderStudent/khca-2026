using Khcm.Edition2026;

// Moving, copying and pasting must not change what any other line of a table means.
internal static partial class FacilityTableChecks
{
    private static string Meaning(FacilityTable table, TableLine line) => string.Join("|", table.Columns
        .Where(column => column.IsInput).Select(column => line.Defaults.Contains(column.Key) ? "" : line.Applied.Text(column.Key)));

    private static void CheckEditing(FacilityTable table, TableRow[] source)
    {
        var size = table.Lines;
        // Two copies of the case leave a table with room for more sections.
        var original = source.Take(Math.Min(source.Length, 8 * size)).Select(row => new TableRow(row)).ToArray();
        var sections = original.Length / size;
        List<TableRow> Fresh() => original.Select(row => new TableRow(row)).ToList();
        foreach (var operation in new[] { RowOperation.Move, RowOperation.Copy, RowOperation.Delete, RowOperation.Add })
            for (var section = 0; section < sections; section++)
                for (var destination = 0; destination <= sections; destination++)
                {
                    if (operation == RowOperation.Delete && destination > 0) break;
                    var rows = Fresh();
                    var identity = rows.ToArray();
                    var before = rows.Zip(table.Analyze(rows)).ToDictionary(pair => pair.First, pair => Meaning(table, pair.Second));
                    var error = FacilityRows.Change(table, rows, operation, [section], destination, out _);
                    if (error != null)
                    {
                        Require(rows.SequenceEqual(identity) && rows.Zip(original).All(pair => pair.First.OrderBy(cell => cell.Key).SequenceEqual(pair.Second.OrderBy(cell => cell.Key))),
                            table, "거절한 줄 바꾸기는 표를 그대로 둠");
                        continue;
                    }
                    Require(rows.Count == size * (sections + operation switch { RowOperation.Move => 0, RowOperation.Delete => -1, _ => 1 }), table, "줄 수");
                    var lines = table.Analyze(rows);
                    for (var i = 0; i < rows.Count; i++)
                        if (rows.Skip(i - i % size).Take(size).Any(row => row.Count > 0) && before.TryGetValue(rows[i], out var meaning))
                            Require(Meaning(table, lines[i]) == meaning, table, $"{operation} {section + 1}→{destination + 1} 뒤 {i + 1}줄 값 유지");
                }

        var columns = FacilityClipboard.Shown(table);
        // A copied section keeps its own values and its detail values.
        for (var section = 0; section < sections; section++)
        {
            var rows = Fresh();
            var cells = Enumerable.Range(section * size, size).SelectMany(row => Enumerable.Range(0, columns.Length).Select(column => (row, column))).ToArray();
            var data = FacilityClipboard.Copy(table, rows, cells);
            var edits = new HashSet<int>();
            Require(FacilityClipboard.Paste(table, rows, [(sections * size, 0)], "", data, edits) == 0 && rows.Count == (sections + 1) * size, table, "구간 붙여넣기");
            for (var line = 0; line < size; line++)
                Require(rows[sections * size + line].OrderBy(cell => cell.Key).SequenceEqual(original[section * size + line].OrderBy(cell => cell.Key)), table, "붙여넣은 구간의 값");
        }

        // One value fills the selected inputs and leaves the unused cells alone.
        {
            var rows = Fresh();
            var number = Array.FindIndex(columns, column => column.Kind == TableCell.Number && !column.Shared);
            var unused = table.Analyze(rows).Select(line => line.Unused.Contains(columns[number].Key)).ToArray();
            var value = columns[number].Max.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var refused = new List<(int, string)>();
            FacilityClipboard.Paste(table, rows, Enumerable.Range(0, rows.Count).Select(row => (row, number)).ToArray(), value, null, [], refused);
            Require(refused.Count == 0 && rows.Select((row, i) => unused[i] ? row.Text(columns[number].Key) == original[i].Text(columns[number].Key)
                : row.Text(columns[number].Key) == value).All(same => same), table, "한 값을 여러 칸에 넣기");
            var kept = rows[0].Text(columns[number].Key);
            Require(FacilityClipboard.Paste(table, rows, [(0, number)], "오류\t", null, [], refused) == 1 && refused is [(0, var key)] && key == columns[number].Key &&
                rows[0].Text(key) == kept, table, "잘못된 값 거절");
        }

        // Rows copied from the Excel form.
        if (table.Form.Length > 0 && table.SheetRows == table.Lines)
        {
            var lines = table.Analyze(original);
            int Index(string letters) => letters.Aggregate(0, (sum, letter) => sum * 26 + letter - 'A' + 1) - 1;
            var inputs = table.Columns.Where(column => column.IsInput && column.Cell.Length > 0).ToArray();
            var width = inputs.Max(column => Index(column.Cell)) + 1;
            var cells = original.Select(_ => Enumerable.Repeat("", width).ToArray()).ToArray();
            for (var i = 0; i < original.Length; i++)
                foreach (var column in inputs)
                    if (!(column.Shared && i % size != 0) && !lines[i].Defaults.Contains(column.Key))
                        cells[i + column.Offset][Index(column.Cell)] = lines[i].Applied.Text(column.Key);
            var rows = new List<TableRow>();
            Require(FacilityClipboard.Paste(table, rows, [(0, 0)], string.Join("\r\n", cells.Select(line => string.Join('\t', line))), null, []) == 0, table, "엑셀 줄 붙여넣기");
            var pasted = table.Analyze(rows);
            for (var i = 0; i < original.Length; i++)
                if (original.Skip(i - i % size).Take(size).Any(row => row.Count > 0))
                    Require(Signature(pasted[i]) == Signature(lines[i]) && rows[i].Count <= original[i].Count, table, $"엑셀에서 붙여넣은 {i + 1}줄");
        }

        // Undo returns the same rows.
        {
            var rows = Fresh();
            var history = new RowHistory<TableRow, string>();
            history.Reset(rows);
            var first = rows[0];
            FacilityRows.Change(table, rows, RowOperation.Delete, [0], 0, out _);
            history.Record(rows, 0);
            Require(history.Restore(rows, false, out _) && rows[0] == first && rows.Count == original.Length &&
                rows.Zip(original).All(pair => pair.First.OrderBy(cell => cell.Key).SequenceEqual(pair.Second.OrderBy(cell => cell.Key))) &&
                history.Restore(rows, true, out _) && rows.Count == original.Length - size, table, "되돌리기와 다시 하기");
        }
    }

    private static void CheckTwoLaneDetail()
    {
        var table = new TwoLaneTable();
        var held = Enumerable.Range(1, 7).Where(n => TwoLaneTable.FromDetail(TwoLaneExamples.Load(n)) is { } rows &&
            table.Analyze(rows)[0].Grade == TwoLaneAnalysis.Calculate(TwoLaneExamples.Load(n)).Los).ToArray();
        Require(held.SequenceEqual([2, 4]), table, "편람 예제를 한 구간으로 열기");
        Require(TwoLaneTable.FromDetail(TwoLaneExamples.Load(4) with { Slope = 1 }) is null, table, "표의 경사 기준 2%보다 낮은 경사지는 상세 입력에 둠");
    }

    // The handbook examples that a table can hold open in it with the same result.
    private static void CheckExamples(FacilityTable table)
    {
        (int[] Held, int Count, Func<int, TableRow[]?> Open) check = table switch
        {
            ArterialTable => ([1, 2, 3], 3, n => ArterialTable.FromDetail(ArterialExamples.Load(n))),
            PedestrianTable => ([1, 2, 3], 6, n => PedestrianTable.FromDetail(PedestrianExamples.Load(n))),
            BicycleTable => ([1, 2, 3], 6, n => BicycleTable.FromDetail(BicycleExamples.Load(n))),
            BicycleStreetTable => ([4, 5, 6], 6, n => BicycleStreetTable.FromDetail(BicycleExamples.Load(n))),
            ConnectorTable => ([1, 2, 3, 4], 5, n => ConnectorTable.FromDetail(ConnectorExamples.Load(n))),
            WeavingTable => ([2, 3], 3, n => WeavingTable.FromDetail(WeavingExamples.Load(n))),
            _ => ([], 0, _ => null),
        };
        var held = Enumerable.Range(1, check.Count).Where(n => check.Open(n) is not null).ToArray();
        Require(held.SequenceEqual(check.Held), table, $"표로 여는 편람 예제 {string.Join(",", held)}");
    }

    // The analysis sheet of the detail page is used only where its engine gives the figures of the table.
    private static void CheckDetail(FacilityTable table, TableRow[] rows)
    {
        if (table is ArterialTable)
            foreach (var approach in SignalAnalysis.Calculate(SignalExamples.ManualIntersection()).Approaches)
                Require(approach.ThroughDelay() is > 0 and var delay && approach.Groups.Where(group => group.Turns.HasFlag(SignalTurn.Through)) is var through &&
                    delay >= through.Min(group => group.SharedDelay?.Through ?? group.Delay) - 1e-9 && delay <= through.Max(group => group.SharedDelay?.Through ?? group.Delay) + 1e-9,
                    table, $"{approach.Name} 직진 지체");
        if (table is ConnectorTable) CheckInterchange(table, rows);
        if (table is WeavingTable) CheckSplit(table);
        if (table is TransitTable or TransitStopTable) return;
        var lines = table.Analyze(rows).Where(line => line.Calculated && line.Grade is not null).ToArray();
        Require(lines.Length == 0 || lines.Any(line => table.Detail(line) is not null), table, "상세 입력과 같은 줄 없음");
    }

    // The connector window shows one interchange and keeps its name, region and speed beside the rows. The figures are those of the whole list.
    private static void CheckInterchange(FacilityTable whole, TableRow[] rows)
    {
        var expected = whole.Analyze(rows);
        for (var start = 0; start < rows.Length;)
        {
            var end = start + 1;
            while (end < rows.Length && !rows[end].Has("ic")) end++;
            var shared = new TableRow();
            foreach (var key in new[] { "ic", "region", "speed" }) if (rows[start].TryGetValue(key, out var value)) shared[key] = value;
            var part = rows[start..end].Select(row => new TableRow(row)).ToArray();
            foreach (var key in shared.Keys) part[0].Remove(key);
            var single = new ConnectorTable(shared).Analyze(part);
            for (var i = 0; i < part.Length; i++)
                Require(single[i].Grade == expected[start + i].Grade && single[i].Error == expected[start + i].Error &&
                    single[i].Results.OrderBy(item => item.Key).SequenceEqual(expected[start + i].Results.OrderBy(item => item.Key)), whole, $"{start + i + 1}행 IC 한 곳 표의 결과");
            start = end;
        }
    }

    // A section over 750 m goes to the connector table with every vehicle of both ramps.
    private static void CheckSplit(FacilityTable table)
    {
        var row = new TableRow
        {
            ["ic"] = "가IC", ["direction"] = "→", ["region"] = "지방", ["shape"] = WeavingTable.MainRamp, ["up"] = "3", ["down"] = "3", ["rampIn"] = "1", ["rampOut"] = "1",
            ["speed"] = "100", ["length"] = "900", ["main"] = "2000", ["exit"] = "300", ["entry"] = "250", ["through"] = "40", ["middle"] = "8",
        };
        var line = table.Analyze([row])[0];
        Require(WeavingTable.Splits(line), table, "750m 초과 구간 보내기");
        var points = WeavingTable.Split(line);
        foreach (var point in points) { point["rampSpeed"] = "50"; point["length"] = "200"; }
        var sent = new ConnectorTable().Analyze(points);
        Require(sent[0].Calculated && sent[1].Calculated && sent[0].Applied.Text("main") == "2300" && sent[0].Applied.Text("ramp") == "290" &&
            sent[1].Applied.Text("main") == "2590" && sent[1].Applied.Text("ramp") == "340" && sent[1].Applied.Text("lanes") == "3", table, "보낸 유입·유출 교통량");
    }
}
