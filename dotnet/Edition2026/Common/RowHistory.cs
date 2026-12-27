namespace Khcm.Edition2026;

// Retain identities across an undo so view-only state can follow the same row.
internal class RowHistory<TRow, TKey> where TRow : Dictionary<TKey, string>, new() where TKey : notnull
{
    private sealed record Entry(TRow Row, KeyValuePair<TKey, string>[] Values);
    private sealed record Step(Entry[] Rows, int Focus, int Column);
    private readonly List<Step> steps = [];
    private int position = -1;

    internal void Reset(List<TRow> rows)
    {
        steps.Clear();
        position = -1;
        Record(rows, 0);
    }

    // Viewport filler rows are editable, but showing them is not an undo step.
    internal void IncludeBlankRows(List<TRow> rows)
    {
        if (position < 0) return;
        var current = steps[position];
        steps[position] = current with { Rows = [.. current.Rows, .. rows.Skip(current.Rows.Length).Select(row => new Entry(row, []))] };
    }

    internal void Record(List<TRow> rows, int focus, int column = 1)
    {
        if (position >= 0)
        {
            var last = steps[position].Rows;
            if (last.Length == rows.Count && rows.Select((row, i) => row == last[i].Row && row.Count == last[i].Values.Length &&
                last[i].Values.All(pair => row.TryGetValue(pair.Key, out var value) && value == pair.Value)).All(same => same)) return;
        }
        steps.RemoveRange(position + 1, steps.Count - position - 1);
        steps.Add(new Step(rows.Select(row => new Entry(row, row.ToArray())).ToArray(), focus, column));
        if (steps.Count > 51) steps.RemoveAt(0);
        position = steps.Count - 1;
    }

    internal bool Restore(List<TRow> rows, bool redo, out int focus) => Restore(rows, redo, out focus, out _);

    // The cursor returns to the edit that was undone or repeated, not to the one before it.
    internal bool Restore(List<TRow> rows, bool redo, out int focus, out int column)
    {
        focus = 0;
        column = 1;
        var target = position + (redo ? 1 : -1);
        if (target < 0 || target >= steps.Count) return false;
        var edit = steps[redo ? target : position];
        var step = steps[position = target];
        rows.Clear();
        foreach (var entry in step.Rows)
        {
            entry.Row.Clear();
            foreach (var pair in entry.Values) entry.Row.Add(pair.Key, pair.Value);
            rows.Add(entry.Row);
        }
        focus = edit.Focus;
        column = edit.Column;
        return true;
    }
}
