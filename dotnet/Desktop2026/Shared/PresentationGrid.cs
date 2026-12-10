namespace Khcm.Desktop;

// Keep the current cell for keyboard navigation and calculation links.
internal sealed class PresentationGrid : DataGridView
{
    private int hoveredRow = -1;
    internal bool HoverOnly { get; set; } = true;
    internal bool FacilityResults { get; set; }

    protected override void OnCellMouseEnter(DataGridViewCellEventArgs e)
    {
        base.OnCellMouseEnter(e);
        SetHover(e.RowIndex);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHover(-1);
    }

    protected override void OnCellFormatting(DataGridViewCellFormattingEventArgs e)
    {
        base.OnCellFormatting(e);
        if (!HoverOnly || e.CellStyle is not { } style) return;
        if (FacilityResults)
        {
            style.Alignment = double.TryParse(Convert.ToString(e.Value), out _)
                ? DataGridViewContentAlignment.MiddleRight : DataGridViewContentAlignment.MiddleLeft;
            var gradeColumn = Columns[e.ColumnIndex].HeaderText is "LOS" or "서비스수준";
            var gradeRow = e.ColumnIndex == 1 && Rows[e.RowIndex].Cells[0].Value is string label &&
                label.Contains("서비스수준", StringComparison.Ordinal);
            if (DesktopTheme.CustomColors && (gradeColumn || gradeRow) && e.Value is string grade &&
                DesktopTheme.GradeColor(grade) is { } color)
                style.BackColor = color;
        }
        var normal = style.BackColor.IsEmpty ? DefaultCellStyle.BackColor : style.BackColor;
        if (DesktopTheme.CustomColors && e.RowIndex == hoveredRow && normal == DesktopTheme.Surface)
            style.BackColor = DesktopTheme.Hover;
        style.SelectionBackColor = style.BackColor.IsEmpty ? normal : style.BackColor;
        style.SelectionForeColor = style.ForeColor;
    }

    private void SetHover(int row)
    {
        if (row == hoveredRow) return;
        var previous = hoveredRow;
        hoveredRow = row;
        if (previous >= 0 && previous < Rows.Count) InvalidateRow(previous);
        if (row >= 0) InvalidateRow(row);
    }
}
