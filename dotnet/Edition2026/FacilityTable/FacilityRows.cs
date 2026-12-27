namespace Khcm.Edition2026;

// Adds, copies, deletes and moves whole sections of a table.
internal static class FacilityRows
{
    // Destination is a gap between sections of the original table. Row identity is kept for check marks and editors.
    internal static string? Change(FacilityTable table, List<TableRow> rows, RowOperation action, int[] sections, int destination, out int focus)
    {
        var size = table.Lines;
        focus = sections[0];
        var originals = rows.Zip(table.Analyze(rows)).ToDictionary(pair => pair.First, pair => pair.Second);
        var next = rows.Chunk(size).ToList();
        var block = sections.Select(index => next[index]).ToList();
        if (action is RowOperation.Move or RowOperation.Delete)
        {
            foreach (var index in sections.Order().Reverse()) next.RemoveAt(index);
            destination -= sections.Count(index => index < destination);
        }
        if (action != RowOperation.Delete)
        {
            if (action == RowOperation.Add) block = [Blank(table)];
            if (action == RowOperation.Copy)
                block = block.Select(part => part.Select(row =>
                {
                    var copy = new TableRow(row);
                    originals[copy] = originals[row];
                    return copy;
                }).ToArray()).ToList();
            focus = destination;
            next.InsertRange(destination, block);
            if (next.Count > table.Limit)
            {
                if (destination + block.Count > table.Limit || next.Skip(table.Limit).Any(part => part.Any(row => row.Count > 0)))
                    return $"최대 {table.Limit}개입니다.";
                next.RemoveRange(table.Limit, next.Count - table.Limit);
            }
        }
        // Repair copies first: the table stays as it is when a blank cell would take a new value.
        var result = next.SelectMany(part => part).ToList();
        var repaired = result.Select(row => new TableRow(row)).ToList();
        if (Repair(table, repaired, i => originals.GetValueOrDefault(result[i])) is { } error) return error;
        for (var i = 0; i < result.Count; i++)
            foreach (var (key, value) in repaired[i]) result[i][key] = value;
        rows.Clear();
        rows.AddRange(result);
        return null;
    }

    internal static TableRow[] Blank(FacilityTable table) => Enumerable.Range(0, table.Lines).Select(_ => new TableRow()).ToArray();

    // Writes a continued value into its own cell where the row above no longer gives it.
    private static string? Repair(FacilityTable table, List<TableRow> rows, Func<int, TableLine?> original)
    {
        for (var pass = 0; pass <= rows.Count; pass++)
        {
            var lines = table.Analyze(rows);
            var changed = false;
            for (var i = 0; i < rows.Count && !changed; i++)
            {
                var first = i - i % table.Lines;
                if (original(i) is not { } before || rows.Skip(first).Take(table.Lines).All(row => row.Count == 0)) continue;
                foreach (var column in table.Columns)
                {
                    if (!column.IsInput || column.Shared && i != first || rows[i].Has(column.Key)) continue;
                    var had = before.Inherited.Contains(column.Key) ? before.T(column.Key) : "";
                    var has = lines[i].Inherited.Contains(column.Key) ? lines[i].T(column.Key) : "";
                    if (had == has) continue;
                    if (had.Length == 0) return $"빈 {column.Label} 칸이 새 값을 이어받습니다. 먼저 입력하거나 빈 줄로 구분하세요.";
                    rows[i][column.Key] = had;
                    changed = true;
                }
            }
            if (!changed) return null;
        }
        return null;
    }

    // Copies the detail values of one line to another. Cells the other line does not use are left out.
    internal static bool ApplyDetails(FacilityTable table, TableRow source, TableRow target, TableLine line)
    {
        var changed = false;
        foreach (var column in table.Columns.Where(column => column.Detail && column.Kind != TableCell.Text))
        {
            if (!source.TryGetValue(column.Key, out var value) || line.Unused.Contains(column.Key) || target.Text(column.Key) == value) continue;
            target[column.Key] = value;
            changed = true;
        }
        return changed;
    }
}
