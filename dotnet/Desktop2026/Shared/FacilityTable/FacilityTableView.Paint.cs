using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class FacilityTableView
{
    private const int NumberWidth = 66, DetailWidth = 38;
    private Font? italic;
    private bool fitting, narrow, fillQueued;

    private int Px(int value) => DesktopTheme.Px(this, value);
    // Two lines of a section stand a little closer than two sections of a single line.
    private int LineHeight => Px(Span > 1 ? 36 : 40);

    private int CellHeight(int column, int row) =>
        Merged(column) && row % Span == 0 && row + 1 < rows.Count && !strips.ContainsKey(rows[row]) ? LineHeight * Span : LineHeight;

    private void ClipCard()
    {
        if (Width < 2 || Height < 2) return;
        using var path = DesktopTheme.RoundedPath(ClientRectangle, Px(10));
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(DesktopTheme.Background);
        TablePaint.Outline(e.Graphics, this);
    }

    // Blank sections fill the height of the window.
    private void FillViewport()
    {
        if (fixedRows > 0 || fillQueued || !grid.IsHandleCreated || grid.IsDisposed) return;
        fillQueued = true;
        grid.BeginInvoke(() =>
        {
            fillQueued = false;
            if (grid.IsDisposed || syncing || grid.IsCurrentCellInEditMode) return;
            var available = grid.ClientSize.Height - Px(68) - (narrow ? SystemInformation.HorizontalScrollBarHeight : 0);
            var target = Math.Clamp(available / (LineHeight * Span), 1, table.Limit) * Span;
            if (target <= rows.Count) return;
            syncing = true;
            while (rows.Count < target) rows.AddRange(FacilityRows.Blank(table));
            history.IncludeBlankRows(rows);
            lines = table.Analyze(rows);
            grid.RowCount = target;
            syncing = false;
        });
    }

    private void Fit()
    {
        if (fitting || rows.Count == 0) return;
        fitting = true;
        try
        {
            grid.ColumnHeadersHeight = Px(68);
            grid.RowTemplate.MinimumHeight = LineHeight;
            grid.RowTemplate.Height = LineHeight;
            foreach (DataGridViewRow row in grid.Rows)
                if (row.MinimumHeight != LineHeight) row.MinimumHeight = LineHeight;
            PositionStrips();
            var detailWidth = details.Length > 0 ? Px(DetailWidth) : 0;
            if (details.Length > 0) grid.Columns[DetailColumn].Width = detailWidth;
            // A narrow window first takes a little from the names, then scrolls. A wide one shares out the rest.
            var available = StripWidth - 2 - detailWidth;
            var widths = columns.Select(column => column.Width).Prepend(NumberWidth).ToArray();
            var names = Enumerable.Range(1, columns.Length).Where(i => columns[i - 1].Kind == TableCell.Text).ToArray();
            var original = widths.Sum();
            var width = available < Px(original - 20 * names.Length) ? Px(original) : available;
            int basis = Math.Max(Px(original), width), extra = width - basis, sum = 0;
            for (var i = 0; i < widths.Length; i++)
            {
                var size = (sum + widths[i]) * basis / original - sum * basis / original;
                if (Array.IndexOf(names, i) is >= 0 and var name) size += extra * (name + 1) / names.Length - extra * name / names.Length;
                if (grid.Columns[i].Width != size) grid.Columns[i].Width = size;
                sum += widths[i];
            }
            narrow = available < width;
            FillViewport();
            commands.Fit();
            notices.Fit();
            legend.Height = Px(40);
            italic?.Dispose();
            italic = new Font(grid.Font, FontStyle.Italic);
        }
        finally { fitting = false; }
    }

    private string Display(int row, TableColumn column)
    {
        var line = lines[row];
        if (column.Kind == TableCell.Fixed) return line.Results.TryGetValue(column.Key, out var name) ? name : Span > 1 ? Arrow(row) : "";
        if (!Filled(row / Span) || line.Unused.Contains(column.Key)) return "";
        if (column.Kind == TableCell.Result || !rows[row].Has(column.Key) && line.Results.ContainsKey(column.Key))
            return line.Results.GetValueOrDefault(column.Key, "");
        return column.Display(line.T(column.Key));
    }

    private int GroupIndex(int column)
    {
        if (column == DetailColumn) return 1;
        var rest = column - 1;
        for (var i = 0; i < table.Groups.Count; i++)
        {
            if (rest < table.Groups[i].Count) return i;
            rest -= table.Groups[i].Count;
        }
        return table.Groups.Count - 1;
    }

    private void PaintGroups(object? sender, PaintEventArgs e)
    {
        TablePaint.DrawGroups(e.Graphics, grid, GroupIndex, index => table.Groups[index].Title);
        if (gap < 0 || dragging == null) return;
        using var veil = new SolidBrush(Color.FromArgb(155, DesktopTheme.Surface));
        foreach (var row in dragging.SelectMany(section => Enumerable.Range(section * Span, Span)))
            if (grid.Rows[row].Displayed) e.Graphics.FillRectangle(veil, grid.GetRowDisplayRectangle(row, true));
        using var line = new SolidBrush(DesktopTheme.Accent);
        e.Graphics.FillRectangle(line, 0, GapY() - Px(1), grid.Width, Px(3));
    }

    private void PaintCell(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        int row = e.RowIndex, index = e.ColumnIndex;
        if (index < 0 || row >= lines.Length || syncing) return;
        e.Handled = true;
        var g = e.Graphics!;
        if (row < 0) { PaintHeader(g, e.CellBounds, index); return; }
        var bounds = e.CellBounds;
        if (bounds.Height > LineHeight)
        {
            using var strip = new SolidBrush(TablePaint.OptionFill);
            g.FillRectangle(strip, bounds.X, bounds.Y + LineHeight, bounds.Width, bounds.Height - LineHeight);
            bounds.Height = LineHeight;
        }
        if (!Merged(index)) { PaintBody(g, bounds, row, index, true); return; }
        // Each line draws its own part of the shared cell. An open detail strip between them keeps the text in the first line.
        var first = First(row);
        var state = g.Save();
        g.SetClip(bounds, CombineMode.Intersect);
        if (strips.ContainsKey(rows[first])) PaintBody(g, bounds, first, index, row == first);
        else PaintBody(g, new Rectangle(bounds.X, bounds.Y - (row - first) * LineHeight, bounds.Width, LineHeight * Span), first, index, true);
        g.Restore(state);
    }

    private void PaintHeader(Graphics g, Rectangle rect, int index)
    {
        using (var brush = new SolidBrush(GroupIndex(index) % 2 == 1 ? TablePaint.DarkHeader : DesktopTheme.HeaderFill)) g.FillRectangle(brush, rect);
        using var pen = new Pen(TablePaint.CellLine);
        g.DrawLine(pen, rect.Left, rect.Bottom - 1, rect.Right - 1, rect.Bottom - 1);
        var heading = ColumnAt(index)?.Heading ?? "";
        // One heading over neighbouring columns, each drawing its own part.
        if (heading.Length > 0)
        {
            int from = index, to = index;
            while (ColumnAt(from - 1)?.Heading == heading) from--;
            while (ColumnAt(to + 1)?.Heading == heading) to++;
            var state = g.Save();
            g.SetClip(rect, CombineMode.Intersect);
            if (index == to) g.DrawLine(pen, rect.Right - 1, rect.Top, rect.Right - 1, rect.Bottom - 1);
            var left = rect.X - Enumerable.Range(from, index - from).Sum(i => grid.Columns[i].Width);
            TablePaint.DrawText(g, heading, new Rectangle(left, rect.Y + Px(28), Enumerable.Range(from, to - from + 1).Sum(i => grid.Columns[i].Width),
                rect.Height - Px(28)), DesktopTheme.Muted, grid.Font, TextFormatFlags.HorizontalCenter);
            g.Restore(state);
            return;
        }
        g.DrawLine(pen, rect.Right - 1, rect.Top, rect.Right - 1, rect.Bottom - 1);
        rect = Rectangle.FromLTRB(rect.Left, rect.Top + Px(28), rect.Right, rect.Bottom);
        if (index == 0) { PaintNumber(g, rect, -1); return; }
        TablePaint.DrawText(g, index == DetailColumn ? "상세" : columns[index - 1].Title, Rectangle.Inflate(rect, -Px(2), 0),
            DesktopTheme.Muted, grid.Font, TextFormatFlags.HorizontalCenter);
    }

    private void PaintBody(Graphics g, Rectangle rect, int row, int index, bool text)
    {
        var line = lines[row];
        var column = ColumnAt(index);
        var key = column?.Key ?? "";
        var merged = Merged(index);
        var filled = Filled(row / Span);
        var address = grid.CurrentCellAddress;
        var focus = address.X == index && (merged ? address.Y >= 0 && First(address.Y) == row : address.Y == row) && index > 0;
        var missing = filled && line.Needed.Contains(key);
        var unused = column != null && filled && line.Unused.Contains(key);
        var own = rows[row].Has(key);
        var calculated = column != null && (column.Kind == TableCell.Result || !own && line.Results.ContainsKey(key));
        var marked = detailPanel.Highlighted != null && (merged ? Range(row, true).Any(Marked) : Marked(row));
        var active = Range(row, merged).Any(i => i == Current || Grouped(i) && lines[i].Group == lines[Current].Group);
        var selected = Range(row, merged).Any(i => grid[index, i].Selected);
        var fill = unused ? DesktopTheme.DisabledFill : missing ? TablePaint.MissingFill : focus ? DesktopTheme.Surface
            : active || selected ? DesktopTheme.AccentTint : marked ? TablePaint.HighlightFill(detailPanel.Highlighted!)
            : calculated ? DesktopTheme.HeaderFill : DesktopTheme.Surface;
        using (var brush = new SolidBrush(fill)) g.FillRectangle(brush, rect);
        var wrong = refused.Contains((rows[row], key));
        using (var pen = new Pen(wrong ? Theme.Alert : focus ? DesktopTheme.Accent : missing ? TablePaint.MissingEdge : TablePaint.CellLine,
            focus || wrong ? Px(2) : 1) { Alignment = PenAlignment.Inset })
        {
            if (focus || missing || wrong) g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
            else
            {
                g.DrawLine(pen, rect.Right - 1, rect.Top, rect.Right - 1, rect.Bottom - 1);
                using var bottom = new Pen(Span > 1 && (merged || row % Span == Span - 1) ? SectionLine : TablePaint.CellLine);
                g.DrawLine(bottom, rect.Left, rect.Bottom - 1, rect.Right - 1, rect.Bottom - 1);
            }
        }
        if (marked && index == 0)
        {
            using var bar = new SolidBrush(TablePaint.HighlightBar(detailPanel.Highlighted!));
            g.FillRectangle(bar, rect.Left, rect.Top, Px(4), rect.Height);
        }
        if (!text) return;
        if (index == 0) PaintNumber(g, rect, row);
        else if (index == DetailColumn) PaintSwitch(g, rect, row);
        else PaintValue(g, rect, row, index, column!, fill, focus, own);
    }

    private IEnumerable<int> Range(int row, bool section) => Enumerable.Range(row, section ? Span : 1);
    // Every line of a route is shown together with its result.
    private bool Grouped(int row) => Span > 1 && lines[row].Group.Length > 0;

    private static Color SectionLine => Theme.Tone(Color.FromArgb(190, 197, 209));

    private void PaintValue(Graphics g, Rectangle cell, int row, int index, TableColumn column, Color fill, bool focus, bool own)
    {
        var line = lines[row];
        var value = Display(row, column);
        var rect = Rectangle.Inflate(cell, -Px(6), 0);
        if (column.IsGrade && DesktopTheme.GradeColor(value) is { } color)
        {
            var chip = Rectangle.Inflate(rect, -Px(4), -(rect.Height - Px(24)) / 2);
            DesktopTheme.Round(g, chip, Px(6), color, color);
        }
        bool inherited = !own && line.Inherited.Contains(column.Key), fallback = !own && line.Defaults.Contains(column.Key);
        var ink = fallback ? TablePaint.DefaultInk : inherited || column.Kind == TableCell.Fixed && !Filled(row / Span) ? DesktopTheme.Muted : DesktopTheme.Text;
        var align = column.Kind switch
        {
            TableCell.Text => TextFormatFlags.Left,
            TableCell.Choice or TableCell.Fixed => TextFormatFlags.HorizontalCenter,
            TableCell.Result when column.Centered => TextFormatFlags.HorizontalCenter,
            _ => TextFormatFlags.Right,
        };
        if (column.Kind == TableCell.Choice && !line.Unused.Contains(column.Key) &&
            (focus || Filled(row / Span) && hoverCell.X == index && (Merged(index) ? First(Math.Max(0, hoverCell.Y)) == row : hoverCell.Y == row)))
        {
            TablePaint.DrawChoiceArrow(g, this, cell, rect.Top + rect.Height / 2, focus);
            rect.X = cell.Left + Px(2);
            rect.Width = cell.Right - Px(13) - rect.X;
        }
        if (inherited && italic != null)
        {
            var state = g.Save();
            g.SetClip(Rectangle.Inflate(cell, -1, -1), CombineMode.Intersect);
            if (align == TextFormatFlags.Right) rect.Offset(-Px(3), 0);
            if (column.Kind == TableCell.Text) TablePaint.DrawName(g, this, value, rect, ink, italic);
            else TablePaint.DrawText(g, value, rect, ink, italic, align | TextFormatFlags.NoClipping);
            g.Restore(state);
        }
        else if (column.Kind == TableCell.Text) TablePaint.DrawName(g, this, value, rect, ink, grid.Font);
        else TablePaint.DrawText(g, value, rect, ink, grid.Font, align);
    }

    private void PaintSwitch(Graphics g, Rectangle rect, int row)
    {
        var shown = strips.ContainsKey(rows[row]);
        var box = new Rectangle(rect.X + (rect.Width - Px(20)) / 2, rect.Y + (rect.Height - Px(20)) / 2, Px(20), Px(20));
        DesktopTheme.Round(g, box, Px(6), shown ? DesktopTheme.Accent : DesktopTheme.Surface, DesktopTheme.InputBorder);
        DesktopTheme.Sign(g, this, box, !shown, shown ? Color.White : DesktopTheme.AccentText);
        if (!details.Any(column => rows[row].Has(column.Key))) return;
        using var dot = new SolidBrush(DesktopTheme.Accent);
        g.FillEllipse(dot, box.Right - Px(6), box.Top - Px(2), Px(8), Px(8));
    }

    // A row below zero is the heading, whose check mark covers every section.
    private void PaintNumber(Graphics g, Rectangle box, int row)
    {
        var header = row < 0;
        if (!header) TablePaint.DrawGrip(g, this, box);
        var filled = header ? Enumerable.Range(0, rows.Count / Span).Where(Filled).ToArray() : [];
        var selected = filled.Count(section => checkedRows.Contains(rows[section * Span]));
        TablePaint.DrawCheck(g, this, box, header ? selected > 0 : checkedRows.Contains(rows[row]), header && selected != filled.Length);
        // One step lower for the row number: its line then matches the values of the row.
        var lower = header ? 0 : Px(1);
        TablePaint.DrawText(g, header ? "선택" : table.RowName(row / Span), Rectangle.FromLTRB(box.Left + Px(34), box.Top + lower, box.Right - 1, box.Bottom + lower),
            !header && row == First(Current) ? DesktopTheme.AccentText : DesktopTheme.Muted, grid.Font, TextFormatFlags.HorizontalCenter);
    }
}
