namespace Khcm.Desktop;

// A table lists its results in the panel of the workspace while it is the visible page.
internal interface IResultTable
{
    bool IsDisposed { get; }
    void ShowPanel(Panel? host);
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
}
