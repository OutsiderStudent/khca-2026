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
            HighlightCaption = grade => $"{grade} {(Span > 1 ? "방향" : table.Unit)} {Enumerable.Range(0, lines.Length).Count(Marked)}개를 표에 표시 중입니다.",
        };
        panel.Selected += row => { if (row < rows.Count) Go(row); };
        panel.HighlightChanged += ShowHighlight;
        return panel;
    }

    public void ShowPanel(Panel? host) => detailPanel.Mount(host);

    private bool Marked(int row) => detailPanel.Highlighted != null && lines[row].Grade == detailPanel.Highlighted;

    private void RefreshGrades() => detailPanel.ShowGrades(grade => lines.Count(line => line.Grade == grade));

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
        detailPanel.Present(Current, NameOf(Current) is { Length: > 0 } name ? $"{Place(Current)[..(Place(Current).IndexOf('행') + 1)]} · {name}" : Place(Current),
            Enumerable.Range(0, rows.Count).Where(row => row == Current || lines[row].Metrics.Count > 0 ||
                rows[row].Count > 0 && Message(row).Length > 0).Select(Card));
    }

    // A name without a place is only its direction.
    private string NameOf(int row) => Filled(row / Span) && lines[row].Name.Any(char.IsLetterOrDigit) ? lines[row].Name : "";

    // The selected card lists every figure; the others keep those that decide the grade.
    private ResultCard Card(int row)
    {
        var line = lines[row];
        var active = row == Current;
        var note = line.Calculated ? "" : active ? Message(row) is { Length: > 0 } message ? message : line.Note is { Length: > 0 } text ? text : "값을 넣으면 결과가 표시됩니다." : "입력 중";
        return new(row, NameOf(row) is { Length: > 0 } name ? name : Place(row), line.Grade, false,
            line.Calculated ? line.Metrics.Take(active ? int.MaxValue : line.KeyMetrics).ToArray() : [], note);
    }
}
