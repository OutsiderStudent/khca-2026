using System.Text.Json;

namespace Khcm.Edition2026;

// Cells of an analysis table on the clipboard. Null is an unselected cell. An empty string clears a selected input.
// Details holds the detail values of a line whose inputs were all copied.
public sealed record FacilityClipboard(string Facility, int First, string?[][] Cells, TableRow?[] Details)
{
    public const string Format = "KHCA.FacilityTable.v1";

    internal static TableColumn[] Shown(FacilityTable table) => table.Columns.Where(column => !column.Detail && !column.Hidden).ToArray();

    public static byte[] Copy(FacilityTable table, IReadOnlyList<TableRow> rows, IEnumerable<(int Row, int Column)> selection)
    {
        var columns = Shown(table);
        var cells = selection.ToHashSet();
        int first = cells.Min(cell => cell.Column), last = cells.Max(cell => cell.Column);
        var lines = cells.Select(cell => cell.Row).Distinct().Order().ToArray();
        return JsonSerializer.SerializeToUtf8Bytes(new FacilityClipboard(table.Facility, first,
            lines.Select(row => Enumerable.Range(first, last - first + 1)
                .Select(column => cells.Contains((row, column)) ? rows[row].Text(columns[column].Key) : null).ToArray()).ToArray(),
            lines.Select(row => Enumerable.Range(0, columns.Length).All(column => !columns[column].IsInput ||
                    columns[column].Shared && row % table.Lines != 0 || cells.Contains((row, column)))
                ? new TableRow(rows[row].Where(cell => table.Column(cell.Key).Detail).ToDictionary()) : null).ToArray()));
    }

    // Returns the number of values that were refused. Rows are added in whole sections.
    public static int Paste(FacilityTable table, List<TableRow> rows, (int Row, int Column)[] targets, string text, byte[]? data,
        HashSet<int> edits, ICollection<(int Row, string Key)>? refused = null)
    {
        if (targets.Length == 0) return 0;
        var columns = Shown(table);
        FacilityClipboard? clip = null;
        if (data != null)
        {
            try { clip = JsonSerializer.Deserialize<FacilityClipboard>(data); }
            catch (JsonException) { return 1; }
            if (clip?.Cells is not { Length: > 0 } cells || clip.Details?.Length != cells.Length || clip.First < 0 ||
                cells.Any(line => line is null || line.Length == 0)) return 1;
        }
        var rejected = 0;
        void Write(int row, TableColumn column, string value)
        {
            // The merged cell of a section belongs to its first line.
            if (!column.IsInput || column.Shared && row % table.Lines != 0) return;
            if (!column.Normalize(value, out var normal)) { rejected++; refused?.Add((row, column.Key)); return; }
            if (normal.Length == 0) rows[row].Remove(column.Key); else rows[row][column.Key] = normal;
            edits.Add(row);
        }
        bool Reach(int row)
        {
            if (row >= table.Limit * table.Lines) return false;
            while (rows.Count <= row) rows.AddRange(FacilityRows.Blank(table));
            return true;
        }
        text = text.ReplaceLineEndings("\n").TrimEnd('\n');
        var single = clip is null ? text.IndexOfAny(['\t', '\n']) < 0 : targets.Length > 1 && clip.Cells is [[not null]];
        if (single)
        {
            var value = clip?.Cells[0][0] ?? text;
            var unused = table.Analyze(rows);
            foreach (var (row, column) in targets)
                if (!unused[row].Unused.Contains(columns[column].Key)) Write(row, columns[column], value);
            return rejected;
        }
        int start = targets.Min(cell => cell.Row), left = targets.Min(cell => cell.Column);
        var lines = clip?.Cells ?? text.Split('\n').Select(line => line.Split('\t')).ToArray();
        if (clip is null && left == 0 && table.Form.Length > 0 && table.SheetRows == table.Lines && SheetWidth(table) is var width && lines.All(line => line.Length >= width))
            return PasteSheet(table, rows, lines!, start - start % table.Lines, edits, refused);
        for (var n = 0; n < lines.Length; n++)
        {
            var row = start + n;
            if (!Reach(row)) { rejected += lines[n].Count(value => !string.IsNullOrWhiteSpace(value)); continue; }
            var whole = clip?.Facility == table.Facility && clip.Details[n] is not null;
            var from = whole ? clip!.First : left;
            for (var j = 0; j < lines[n].Length && from + j < columns.Length; j++)
                if (lines[n][j] is { } value) Write(row, columns[from + j], value);
            if (!whole) continue;
            foreach (var column in table.Columns.Where(column => column.Detail)) Write(row, column, clip!.Details[n]!.Text(column.Key));
        }
        return rejected;
    }

    private static int Index(string letters) => letters.Aggregate(0, (sum, letter) => sum * 26 + letter - 'A' + 1) - 1;
    // Whole rows of the Excel form reach at least the last input that the table shows.
    private static int SheetWidth(FacilityTable table) =>
        table.Columns.Where(column => column.IsInput && !column.Detail && column.Cell.Length > 0).Max(column => Index(column.Cell)) + 1;

    // Rows copied from the Excel form follow the columns of the form. A value the table continues or calculates stays empty.
    private static int PasteSheet(FacilityTable table, List<TableRow> rows, string[][] lines, int start, HashSet<int> edits,
        ICollection<(int Row, string Key)>? refused)
    {
        var rejected = 0;
        for (var n = 0; n < lines.Length; n++)
        {
            var row = start + n;
            if (row >= table.Limit * table.Lines) { rejected += lines[n].Any(value => value.Trim().Length > 0) ? 1 : 0; continue; }
            while (rows.Count <= row) rows.AddRange(FacilityRows.Blank(table));
            rows[row].Clear();
            edits.Add(row);
            foreach (var column in table.Columns)
            {
                if (!column.IsInput || column.Cell.Length == 0 || column.Shared && row % table.Lines != 0 ||
                    n + column.Offset >= lines.Length || Index(column.Cell) is var index && index >= lines[n + column.Offset].Length) continue;
                if (!column.Normalize(lines[n + column.Offset][index], out var value)) { rejected++; refused?.Add((row, column.Key)); }
                else if (value.Length > 0) rows[row][column.Key] = value;
            }
            foreach (var (key, value) in rows[row].ToArray())
            {
                rows[row].Remove(key);
                var line = table.Analyze(rows.Take(row - row % table.Lines + table.Lines).ToList())[row];
                var shown = line.Results.TryGetValue(key, out var result) ? result.Replace(",", "")
                    : line.Inherited.Contains(key) || line.Defaults.Contains(key) ? line.T(key) : "";
                if (shown != value) rows[row][key] = value;
            }
        }
        return rejected;
    }
}
