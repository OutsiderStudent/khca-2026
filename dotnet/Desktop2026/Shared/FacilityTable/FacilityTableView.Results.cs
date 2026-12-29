using Khcm.Edition2026;

namespace Khcm.Desktop;

// The result panel lists one card for each line with a value.
internal sealed partial class FacilityTableView
{
    private readonly ResultCardPanel detailPanel;

    private ResultCardPanel NewPanel()
    {
        ResultCardPanel panel = new()
        {
            HighlightCaption = grade => $"{grade} {table.Graded} {Heads().Count(Marked)}개를 표에 표시 중입니다.",
        };
        panel.Selected += row => { if (row < rows.Count) Go(row); };
        panel.HighlightChanged += ShowHighlight;
        return panel;
    }

    public void ShowPanel(Panel? host) => detailPanel.Mount(host);
    IEnumerable<Control> IThemeParts.ThemeParts => [detailPanel];

    private bool Marked(int row) => detailPanel.Highlighted != null && lines[row].Grade == detailPanel.Highlighted;

    // One line of each group stands for its result: one that stops the result, or the first with figures. A line without a group has its own.
    private IEnumerable<int> Heads() => Enumerable.Range(0, lines.Length).Where(row => Head(row) == row);

    private int Head(int row)
    {
        if (lines[row].Group is not { Length: > 0 } group) return row;
        if (row == Current && lines[row].Error.Length > 0) return row;
        int First(Predicate<TableLine> match) => Array.FindIndex(lines, line => line.Group == group && match(line));
        if (lines[Current].Group == group && lines[Current].Error.Length > 0) return Current;
        return First(line => line.Error.Length > 0) is >= 0 and var stopped ? stopped
            : First(line => line.Metrics.Count > 0) is >= 0 and var shown ? shown : First(_ => true);
    }

    private void RefreshGrades() => detailPanel.ShowGrades(grade => Heads().Count(row => lines[row].Grade == grade));

    private void ShowHighlight(string? before)
    {
        if (syncing) return;
        grid.Invalidate();
        var marked = Enumerable.Range(0, Math.Min(lines.Length, grid.RowCount)).Where(Marked).ToArray();
        if (marked.Length > 0 && !marked.Any(row => grid.Rows[row].Displayed)) grid.FirstDisplayedScrollingRowIndex = First(marked[0]);
    }

    private void RefreshDetails()
    {
        if (syncing || Disposing || IsDisposed || rows.Count == 0 || lines.Length != rows.Count) return;
        detailPanel.Present(Head(Current), NameOf(Current) is { Length: > 0 } name ? (table.Letters || lines[Current].Group.Length > 0 && table.NamesLines ? name : $"{Current / Span + 1}행 · {name}") : Place(Current),
            Heads().Where(row => row == Head(Current) || lines[row].Metrics.Count > 0 ||
                rows[row].Count > 0 && Message(row).Length > 0).Select(Card));
    }

    // A name without a place is only its direction.
    private string NameOf(int row) => Filled(row / Span) && lines[row].Name.Any(char.IsLetterOrDigit) ? lines[row].Name : "";

    // The selected card lists every figure; the others keep those that decide the grade.
    private ResultCard Card(int row)
    {
        var line = lines[row];
        var active = row == Head(Current);
        var note = line.Calculated ? "" : active ? Message(row) is { Length: > 0 } message ? message : line.Note is { Length: > 0 } text ? text : "값을 넣으면 결과가 표시됩니다." : "입력 중";
        return new(row, NameOf(row) is { Length: > 0 } name ? name : Place(row), line.Grade, false,
            line.Calculated ? line.Metrics.Take(active ? int.MaxValue : line.KeyMetrics).ToArray() : [], note);
    }
}
