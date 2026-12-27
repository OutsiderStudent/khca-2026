namespace Khcm.Desktop;

// A table lists its results in the panel of the workspace while it is the visible page.
internal interface IResultTable
{
    bool IsDisposed { get; }
    void ShowPanel(Panel? host);
    // The keys go to the current cell.
    void FocusTable();
}

internal interface ITableDocument
{
    IResultTable? ResultTable { get; }
    void MarkImported(string title);
    AnalysisSheet? SectionSheet();
}

// The analysis tables paint their own cells, so the theme leaves their grids alone.
internal class TableGrid : DataGridView
{
    internal TableGrid()
    {
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        RowHeadersVisible = AllowUserToAddRows = AllowUserToDeleteRows = AllowUserToResizeRows = AllowUserToResizeColumns = false;
        SelectionMode = DataGridViewSelectionMode.CellSelect;
        BackgroundColor = DesktopTheme.Surface;
        BorderStyle = BorderStyle.None;
        GridColor = DesktopTheme.Divider;
        EnableHeadersVisualStyles = false;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        ShowCellToolTips = false;
        EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
        ClipboardCopyMode = DataGridViewClipboardCopyMode.Disable;
    }

    // The grid sees the keys of its children first. Enter, the arrows and 0 typed in a detail strip belong to the strip.
    private bool OwnsKeys => Focused || EditingControl is not null;
    protected override bool ProcessDataGridViewKey(KeyEventArgs e) => OwnsKeys && base.ProcessDataGridViewKey(e);
    protected override bool ProcessDialogKey(Keys keyData) => OwnsKeys && base.ProcessDialogKey(keyData);

    // A sideways swipe on a touchpad, a tilted wheel or Shift with the wheel. The grid itself only scrolls up and down.
    protected override void WndProc(ref Message m)
    {
        const int WmMouseHWheel = 0x020E;
        if (m.Msg != WmMouseHWheel) { base.WndProc(ref m); return; }
        ScrollSideways(unchecked((short)(m.WParam.ToInt64() >> 16)));
        m.Result = 1;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (ModifierKeys == Keys.Shift) ScrollSideways(-e.Delta);
        else base.OnMouseWheel(e);
    }

    internal void ScrollSideways(int delta)
    {
        var hidden = Columns.GetColumnsWidth(DataGridViewElementStates.Visible) - DisplayRectangle.Width;
        if (hidden > 0) HorizontalScrollingOffset = Math.Clamp(HorizontalScrollingOffset + delta * DesktopTheme.Px(this, 72) / 120, 0, hidden);
    }
}
