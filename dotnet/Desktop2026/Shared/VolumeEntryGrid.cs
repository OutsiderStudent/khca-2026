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
