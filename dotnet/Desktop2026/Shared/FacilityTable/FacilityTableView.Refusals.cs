using Khcm.Edition2026;

namespace Khcm.Desktop;

// Entries the table could not take: say which cell and why where it happened, and keep the cell outlined
// until the next edit.
internal sealed partial class FacilityTableView
{
    private readonly HashSet<(TableRow Row, string Key)> refused = [];
    private readonly MotionToolTip refusalTip = new(), nameTip = new();
    private Control? refusalOwner;

    private void InitRefusals()
    {
        Disposed += (_, _) => { refusalTip.Dispose(); nameTip.Dispose(); };
        grid.CellMouseEnter += (_, e) =>
        {
            string? name = null;
            if (e.RowIndex >= 0 && e.RowIndex < lines.Length && ColumnAt(e.ColumnIndex) is { Kind: TableCell.Text } column)
            {
                name = Display(Merged(e.ColumnIndex) ? First(e.RowIndex) : e.RowIndex, column);
                if (SpacedText.Wrap(name, grid.Font, Math.Max(1, grid.Columns[e.ColumnIndex].Width - Px(12))).Count <= 2) name = null;
            }
            nameTip.SetToolTip(grid, name);
        };
        grid.CellMouseLeave += (_, _) => nameTip.SetToolTip(grid, null);
    }

    private void Refuse(int row, TableColumn column, string text, Control? editor = null)
    {
        ClearRefusals();
        refused.Add((rows[row], column.Key));
        InvalidateSection(row);
        text = text.Trim();
        if (text.Length > 12) text = text[..12] + "…";
        var message = $"{Place(row)} {column.Caption}에 '{text}'은(는) 넣을 수 없어 이전 값을 유지했습니다.\n입력 범위 {column.Accepted}";
        refusalOwner = editor ?? grid;
        var box = editor?.ClientRectangle ?? (columns.Contains(column) ? grid.GetCellDisplayRectangle(Array.IndexOf(columns, column) + 1, row, true) : Rectangle.Empty);
        if (!box.IsEmpty) refusalTip.Show(message, refusalOwner, box.Left, editor == null ? box.Top + LineHeight + Px(2) : box.Bottom + Px(8), 6000);
        else Status?.Invoke(message);
    }

    private void RefusedPaste(int count, List<(int Row, string Key)> cells)
    {
        foreach (var (row, key) in cells)
            if (row < rows.Count) refused.Add((rows[row], key));
        grid.Invalidate();
        if (cells.Count == 0)
        {
            Status?.Invoke($"{count}개 칸을 넣지 못했습니다. 입력 범위와 형식을 확인하세요.");
            return;
        }
        var places = string.Join(", ", cells.Take(3).Select(cell => $"{Place(cell.Row)} {table.Column(cell.Key).Caption}")) + (count > 3 ? " 등" : "");
        var message = $"{places} {count}개 칸을 넣지 못했습니다. 빨간 테두리로 표시했습니다.";
        refusalOwner = grid;
        if (grid.IsHandleCreated) refusalTip.Show(message, grid, Px(16), grid.ColumnHeadersHeight + Px(8), 6000);
    }

    private void ClearRefusals()
    {
        if (refused.Count == 0) return;
        refused.Clear();
        if (refusalOwner is { IsDisposed: false } owner) refusalTip.Hide(owner);
        refusalOwner = null;
        grid.Invalidate();
    }
}
