using System.Globalization;

namespace Khcm.Desktop;

// Topology blocks new values. A value loaded from an older file remains visible and can be corrected to zero.
internal sealed class TrafficVolumeGrid : VolumeEntryGrid
{
    private readonly MotionToolTip explanations = new();
    private (int Row, int Column) tooltipCell = (-2, -2);
    private const string EmptyMovement = "—";

    internal TrafficVolumeGrid()
    {
        IsVolumeEntry = true;
        AllowUserToAddRows = AllowUserToDeleteRows = AllowUserToResizeRows = MultiSelect = false;
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        BackgroundColor = SystemColors.Window;
        // The system's automatic cell-content popups can float over the guide plan after editing.
        // Keep topology explanations, with no automatic numeric tooltip for ordinary cells.
        ShowCellToolTips = false;
    }

    internal static bool HasStoredVolume(string? text) => !string.IsNullOrWhiteSpace(text) &&
        (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var value) || value != 0);

    internal void ShowVolume(int column, int row, string? stored, string? missing)
    {
        var cell = this[column, row];
        if (cell.IsInEditMode) return;
        var invalid = missing is not null && HasStoredVolume(stored);
        cell.Tag = missing;
        cell.ReadOnly = missing is not null && !invalid;
        cell.ErrorText = invalid ? missing + " 기존 값을 0으로 수정하세요." : missing is null ? Problem(stored) ?? "" : "";
        cell.Style.BackColor = missing is null ? SystemColors.Window : DesktopTheme.CustomColors ? DesktopTheme.DisabledFill : SystemColors.Control;
        cell.Style.ForeColor = cell.ReadOnly ? DesktopTheme.DisabledText : SystemColors.WindowText;
        var value = cell.ReadOnly ? EmptyMovement : stored ?? "";
        if (!Equals(cell.Value, value)) cell.Value = value;
    }

    protected override bool ChecksVolume(DataGridViewCell cell) => cell.Tag is null && base.ChecksVolume(cell);

    internal void ResetBlockedSelection()
    {
        if (CurrentCell is not { ReadOnly: true }) return;
        CurrentCell = TabCells().FirstOrDefault();
    }

    protected override void OnCellValidating(DataGridViewCellValidatingEventArgs e)
    {
        base.OnCellValidating(e);
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        var cell = this[e.ColumnIndex, e.RowIndex];
        if (cell.Tag is string missing && IsCurrentCellInEditMode && HasStoredVolume(Convert.ToString(e.FormattedValue)) &&
            !Equals(e.FormattedValue, cell.Value))
        {
            cell.ErrorText = missing + " 기존 값을 0으로 수정하세요.";
            e.Cancel = true;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        var hit = HitTest(e.X, e.Y);
        if (hit.Type == DataGridViewHitTestType.Cell && this[hit.ColumnIndex, hit.RowIndex].ReadOnly) return;
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = HitTest(e.X, e.Y);
        var position = (hit.RowIndex, hit.ColumnIndex);
        if (tooltipCell == position) return;
        tooltipCell = position;
        var message = hit.ColumnIndex < 0 ? "" : hit.Type switch
        {
            DataGridViewHitTestType.ColumnHeader => Columns[hit.ColumnIndex].HeaderCell.ToolTipText,
            DataGridViewHitTestType.Cell => this[hit.ColumnIndex, hit.RowIndex].ErrorText,
            _ => "",
        };
        explanations.SetToolTip(this, message);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        explanations.Hide(this);
        explanations.SetToolTip(this, null);
        tooltipCell = (-2, -2);
        base.OnMouseLeave(e);
    }

    protected override bool ProcessDialogKey(Keys keyData) =>
        IsTab(keyData) && MoveTab(keyData) || base.ProcessDialogKey(keyData);

    protected override bool ProcessDataGridViewKey(KeyEventArgs e)
    {
        if (IsTab(e.KeyData)) return MoveTab(e.KeyData) || base.ProcessDataGridViewKey(e);
        if (CurrentCell is { ReadOnly: true } && (e.KeyData is (Keys.Control | Keys.V) or (Keys.Shift | Keys.Insert))) return true;
        if (CurrentCell is not { } current) return base.ProcessDataGridViewKey(e);
        var (dx, dy) = e.KeyData switch { Keys.Left => (-1, 0), Keys.Right => (1, 0), Keys.Up => (0, -1), Keys.Down => (0, 1), _ => (0, 0) };
        if (dx == 0 && dy == 0) return base.ProcessDataGridViewKey(e);
        for (var (x, y) = (current.ColumnIndex + dx, current.RowIndex + dy);
            x >= 0 && x < ColumnCount && y >= 0 && y < RowCount; x += dx, y += dy)
        {
            var next = this[x, y];
            if (!next.Visible || next.ReadOnly) continue;
            if (EndEdit()) CurrentCell = next;
            return true;
        }
        return true;
    }

    private static bool IsTab(Keys key) => key is Keys.Tab or (Keys.Tab | Keys.Shift);

    private IEnumerable<DataGridViewCell> TabCells() => Rows.Cast<DataGridViewRow>().Where(row => row.Visible)
        .SelectMany(row => row.Cells.Cast<DataGridViewCell>().Where(cell => cell.Visible && !cell.ReadOnly).OrderBy(cell => cell.OwningColumn.DisplayIndex));

    private bool MoveTab(Keys key)
    {
        if (!EndEdit()) return true;
        var cells = TabCells().ToArray();
        var back = key.HasFlag(Keys.Shift);
        var index = Array.IndexOf(cells, CurrentCell);
        var next = back ? (index < 0 ? cells.Length - 1 : index - 1) : index + 1;
        if (next >= 0 && next < cells.Length)
        {
            CurrentCell = cells[next];
            return true;
        }
        return FindForm()?.SelectNextControl(this, !back, true, true, true) == true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) explanations.Dispose();
        base.Dispose(disposing);
    }
}
