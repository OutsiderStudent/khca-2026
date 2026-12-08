namespace Khcm.Desktop;

// Keep the current cell for keyboard navigation and calculation links.
internal sealed class PresentationGrid : DataGridView
{
    private int hoveredRow = -1;
    internal bool HoverOnly { get; set; } = true;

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
        if (e.Value is IConvertible)
        {
            var value = Convert.ToString(e.Value);
            style.Alignment = double.TryParse(value, out _) ? DataGridViewContentAlignment.MiddleRight : DataGridViewContentAlignment.MiddleLeft;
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
