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
            var title = Columns[e.ColumnIndex].HeaderText;
            var metric = Columns[0].HeaderText is "산정 항목" or "항목" or "계산 항목" && e.ColumnIndex == 1;
            var label = metric ? Convert.ToString(Rows[e.RowIndex].Cells[0].Value) ?? "" : title;
            var unit = metric && ColumnCount > 2 ? Convert.ToString(Rows[e.RowIndex].Cells[2].Value) ?? "" : "";
            var raw = Convert.ToString(e.Value) ?? "";
            var formatted = FacilityResultNumbers.Display(label, raw, unit);
            if (formatted != raw)
            {
                e.Value = formatted;
                e.FormattingApplied = true;
            }
            style.Alignment = GradeCell(e.RowIndex, e.ColumnIndex) || title == "판정" ? DataGridViewContentAlignment.MiddleCenter
                : double.TryParse(formatted, out _) ? DataGridViewContentAlignment.MiddleRight : DataGridViewContentAlignment.MiddleLeft;
        }
        var normal = style.BackColor.IsEmpty ? DefaultCellStyle.BackColor : style.BackColor;
        if (DesktopTheme.CustomColors && e.RowIndex == hoveredRow && normal == DesktopTheme.Surface)
            style.BackColor = DesktopTheme.Hover;
        style.SelectionBackColor = style.BackColor.IsEmpty ? normal : style.BackColor;
        style.SelectionForeColor = style.ForeColor;
    }

    private bool GradeCell(int row, int column)
    {
        var header = Columns[column].HeaderText;
        return header.Contains("서비스수준", StringComparison.Ordinal) || header is "LOS" or "등급" ||
            header.EndsWith(" LOS", StringComparison.Ordinal) ||
            column == 1 && Rows[row].Cells[0].Value is string label && label.Contains("서비스수준", StringComparison.Ordinal);
    }

    protected override void OnCellPainting(DataGridViewCellPaintingEventArgs e)
    {
        base.OnCellPainting(e);
        if (e.Handled || !FacilityResults || !DesktopTheme.CustomColors || e.RowIndex < 0 || e.ColumnIndex < 0 ||
            e.FormattedValue is not string grade || !GradeCell(e.RowIndex, e.ColumnIndex) ||
            DesktopTheme.GradeColor(grade) is not { } color || e.Graphics is not { } graphics) return;

        e.Paint(e.ClipBounds, e.PaintParts & ~DataGridViewPaintParts.ContentForeground);
        const TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
        var font = e.CellStyle?.Font ?? Font;
        var size = TextRenderer.MeasureText(graphics, grade, font, Size.Empty, flags);
        var width = Math.Min(e.CellBounds.Width - 4, size.Width + DesktopTheme.Px(this, 12));
        var height = Math.Min(e.CellBounds.Height - 4, size.Height + DesktopTheme.Px(this, 3));
        if (width > 0 && height > 0)
        {
            var chip = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - width) / 2,
                e.CellBounds.Y + (e.CellBounds.Height - height) / 2, width, height);
            DesktopTheme.Round(graphics, chip, DesktopTheme.Px(this, DesktopTheme.Radius), color, color);
            TextRenderer.DrawText(graphics, grade, font, chip, DesktopTheme.Text, flags);
        }
        e.Handled = true;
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
