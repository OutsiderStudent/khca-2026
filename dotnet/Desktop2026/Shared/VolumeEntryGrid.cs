using System.Globalization;

namespace Khcm.Desktop;

// Keep the native editor and the approach model in sync before focus or ownership changes.
internal class VolumeEntryGrid : DataGridView
{
    protected override void OnEditingControlShowing(DataGridViewEditingControlShowingEventArgs e)
    {
        base.OnEditingControlShowing(e);
        if (!IsVolumeEntry || e.Control is not TextBox editor) return;
        editor.MouseClick -= SelectVolume;
        editor.MouseClick += SelectVolume;
        editor.SelectAll();
    }

    private static void SelectVolume(object? sender, MouseEventArgs e) => ((TextBox)sender!).SelectAll();

    private Form? owner;
    private readonly List<TabControl> parents = [];
    private bool ending;
    internal bool IsVolumeEntry { get; set; }

    internal static string? Problem(string? text) => string.IsNullOrWhiteSpace(text) ||
        double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var volume) &&
        double.IsFinite(volume) && volume >= 0 ? null : "0 이상의 숫자를 입력하세요.";

    protected virtual bool ChecksVolume(DataGridViewCell cell) => !cell.ReadOnly;

    // Mark a value that cannot be a volume where it was typed. The analysis refuses it with the approach and movement.
    protected override void OnCellValueChanged(DataGridViewCellEventArgs e)
    {
        if (IsVolumeEntry && e.RowIndex >= 0 && e.ColumnIndex >= 0 && this[e.ColumnIndex, e.RowIndex] is var cell && ChecksVolume(cell))
            cell.ErrorText = Problem(Convert.ToString(cell.Value)) ?? "";
        base.OnCellValueChanged(e);
    }

    internal bool FinishVolume()
    {
        if (ending) return false;
        if (!IsCurrentCellInEditMode && !IsCurrentCellDirty) return true;
        ending = true;
        try
        {
            if (EditingControl is TextBox text && CurrentCell is { } cell &&
                text.Text != Convert.ToString(cell.FormattedValue)) NotifyCurrentCellDirty(true);
            return EndEdit();
        }
        finally { ending = false; }
    }

    internal bool CommitLastColumnOnEnter { get; set; }

    private bool ShouldFinishVolume(Keys key) =>
        IsVolumeEntry && key == Keys.Enter && CurrentCell is { } cell &&
        (cell.RowIndex == RowCount - 1 || CommitLastColumnOnEnter && cell.ColumnIndex == ColumnCount - 1) && (IsCurrentCellInEditMode || IsCurrentCellDirty);

    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (!ShouldFinishVolume(keyData)) return base.ProcessDialogKey(keyData);
        FinishVolume();
        return true;
    }

    protected override bool ProcessDataGridViewKey(KeyEventArgs e)
    {
        if (!ShouldFinishVolume(e.KeyData)) return base.ProcessDataGridViewKey(e);
        FinishVolume();
        return true;
    }

    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        if (!IsVolumeEntry || owner != null) return;
        owner = TopLevelControl as Form;
        if (owner != null) owner.Deactivate += CommitOnDeactivate;
        for (var node = Parent; node != null; node = node.Parent)
            if (node is TabControl tabs)
            {
                parents.Add(tabs);
                tabs.Deselecting += CommitOnTabChange;
            }
    }

    private void CommitOnTabChange(object? sender, TabControlCancelEventArgs e) => e.Cancel |= !FinishVolume();

    private void CommitOnDeactivate(object? sender, EventArgs e) => FinishVolume();

    protected override void OnLeave(EventArgs e)
    {
        DetachOwner();
        if (IsVolumeEntry && !Disposing && !IsDisposed) FinishVolume();
        base.OnLeave(e);
    }

    private void DetachOwner()
    {
        if (owner != null) owner.Deactivate -= CommitOnDeactivate;
        owner = null;
        foreach (var tabs in parents) tabs.Deselecting -= CommitOnTabChange;
        parents.Clear();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) DetachOwner();
        base.Dispose(disposing);
    }
}
