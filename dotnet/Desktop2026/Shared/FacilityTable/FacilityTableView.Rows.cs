using Khcm.Edition2026;

namespace Khcm.Desktop;

// Check marks and the order of the sections. A section is known by its first row.
internal sealed partial class FacilityTableView
{
    private readonly HashSet<TableRow> checkedRows = [];
    private readonly System.Windows.Forms.Timer edgeScroll = new() { Interval = 120 };
    private int[]? dragging;
    private int gap = -1;
    private Point dragStart;

    private int[] CheckedSections() => Enumerable.Range(0, rows.Count / Span).Where(section => checkedRows.Contains(rows[section * Span])).ToArray();

    private void InitRows()
    {
        edgeScroll.Tick += (_, _) => DragAt(grid.PointToClient(Cursor.Position), true);
        grid.MouseCaptureChanged += (_, _) => { if (!grid.Capture) EndDrag(false); };
        Disposed += (_, _) => edgeScroll.Dispose();
    }

    internal void CheckSections(int[] sections)
    {
        foreach (var section in CheckedSections().Union(sections)) InvalidateSection(section * Span);
        checkedRows.Clear();
        foreach (var section in sections) checkedRows.Add(rows[section * Span]);
        RefreshChecks();
        PositionStrips();
    }

    private void ToggleCheck(int section) =>
        CheckSections(checkedRows.Contains(rows[section * Span]) ? CheckedSections().Except([section]).ToArray() : [.. CheckedSections(), section]);

    private void RefreshChecks()
    {
        checkedRows.RemoveWhere(row => rows.IndexOf(row) is var index && (index < 0 || index % Span != 0));
        commands.ShowChecks(checkedRows.Count);
        if (grid.IsHandleCreated) grid.InvalidateCell(0, -1);
    }

    private bool RowMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return false;
        var hit = grid.HitTest(e.X, e.Y);
        if (hit.ColumnIndex != 0) return false;
        var row = hit.RowIndex;
        if (row < 0 && e.Y < Px(28) || row >= 0 && e.X > Px(36)) return false;
        if (!grid.EndEdit()) return true;
        grid.Focus();
        if (row < 0)
        {
            var filled = Enumerable.Range(0, rows.Count / Span).Where(Filled).ToArray();
            CheckSections(filled.All(section => checkedRows.Contains(rows[section * Span])) ? [] : filled);
        }
        else if (e.X >= Px(14)) ToggleCheck(row / Span);
        else
        {
            dragging = checkedRows.Contains(rows[First(row)]) ? CheckedSections() : [row / Span];
            dragStart = e.Location;
            grid.Capture = true;
        }
        return true;
    }

    private void DragAt(Point point, bool scroll)
    {
        if (dragging == null || gap < 0 && Math.Abs(point.Y - dragStart.Y) < Px(4)) return;
        var direction = point.Y < grid.ColumnHeadersHeight + Px(20) ? -1 : point.Y > grid.Height - Px(36) ? 1 : 0;
        edgeScroll.Enabled = direction != 0;
        if (scroll && direction != 0)
            grid.FirstDisplayedScrollingRowIndex = Math.Clamp(grid.FirstDisplayedScrollingRowIndex + direction, 0, rows.Count - 1);
        // The middle of a section decides between the gap above it and the one below.
        var next = 0;
        for (var section = Math.Max(0, grid.FirstDisplayedScrollingRowIndex) / Span; section < rows.Count / Span; section++)
        {
            var shown = Enumerable.Range(section * Span, Span).Where(row => grid.Rows[row].Displayed).ToArray();
            if (shown.Length == 0) break;
            int top = grid.GetRowDisplayRectangle(shown[0], false).Top, bottom = grid.GetRowDisplayRectangle(shown[^1], false).Bottom;
            next = section;
            if (point.Y < (top + bottom) / 2) break;
            next = section + 1;
        }
        if (gap == next) return;
        gap = next;
        grid.Invalidate();
    }

    private int GapY() => gap * Span < rows.Count ? grid.GetRowDisplayRectangle(gap * Span, false).Top : grid.GetRowDisplayRectangle(rows.Count - 1, false).Bottom;

    private void EndDrag(bool drop)
    {
        if (dragging is not { } sections) return;
        var destination = gap;
        edgeScroll.Stop();
        gap = -1;
        dragging = null;
        grid.Capture = false;
        grid.Invalidate();
        if (drop && destination >= 0) ChangeRows(RowOperation.Move, sections, destination);
    }

    private void MoveSections(int step)
    {
        var sections = CheckedSections();
        if (sections.Length == 0) sections = [Current / Span];
        var destination = step < 0 ? sections[0] - 1 : sections[^1] + 2;
        if (destination >= 0 && destination <= rows.Count / Span) ChangeRows(RowOperation.Move, sections, destination);
    }
}
