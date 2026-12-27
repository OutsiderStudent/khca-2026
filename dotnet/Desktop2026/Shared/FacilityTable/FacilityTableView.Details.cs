using Khcm.Edition2026;

namespace Khcm.Desktop;

// The strips with the detail values under a line.
internal sealed partial class FacilityTableView
{
    private readonly Dictionary<TableRow, TableDetailStrip> strips = [];
    private bool placing, pinQueued;

    // The host clips the native bar, so its width is the visible width with and without the bar.
    private int StripWidth => Math.Max(1, AutoHideScroll.LayoutHost(grid) is var host && host != grid ? host.ClientSize.Width
        : grid.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);

    private sealed class DetailLine(FacilityTableView view, TableRow row) : IDetailLine
    {
        private TableLine Line => view.lines[view.rows.IndexOf(row)];
        public string Own(string key) => row.Text(key);
        // A share of vehicles that is left out counts as none.
        public string Applied(string key) => Line.T(key) is { Length: 0 } && key is "light" or "heavy" ? "0" : Line.T(key);
        public bool Uses(string key) => !Line.Unused.Contains(key);
        public void ApplyToChecked() => view.ApplyDetails(row);
        public void Leave() => view.grid.Focus();

        public void Commit(string key, Control editor, string text)
        {
            var index = view.rows.IndexOf(row);
            if (view.syncing || view.placing || index < 0 || view.Disposing || view.IsDisposed) return;
            var column = view.table.Column(key);
            if (!column.Normalize(text, out var value))
            {
                editor.Text = row.Text(key);
                view.Refuse(index, column, text, editor);
            }
            else if (row.Text(key) != value) view.Put(index, key, value);
        }

        public void Reset()
        {
            if (!view.rows.Contains(row)) return;
            foreach (var column in view.details.Where(column => column.Kind != TableCell.Text)) row.Remove(column.Key);
            view.Accept();
        }
    }

    private DetailField[] StripFields() => details.Select(column =>
    {
        var unit = System.Text.RegularExpressions.Regex.Match(column.Label, @"^(.*?) \(([^)]*)\)$");
        return new DetailField(column.Key, unit.Success ? unit.Groups[1].Value : column.Label, unit.Success ? unit.Groups[2].Value : "",
            column.Kind == TableCell.Text ? "가나다라마바사아" : column.Max >= 1000 ? "00000" : "0.00", column.Choices, false);
    }).ToArray();

    // A button in every detail strip. It gets the row of the strip.
    internal (string Text, Action<int, Button> Chosen)? DetailAction { get; set; }

    // Opens the detail values of a row at one of them.
    internal void EditDetail(int row, string key)
    {
        Select(row);
        if (!strips.ContainsKey(rows[row])) ToggleDetails(row);
        if (strips.TryGetValue(rows[row], out var strip)) strip.FocusField(key);
    }

    internal void ToggleDetails(int row)
    {
        if (row < 0 || row >= rows.Count || details.Length == 0) return;
        grid.EndEdit();
        if (strips.Remove(rows[row], out var open)) open.Dispose();
        else
        {
            var strip = new TableDetailStrip(new DetailLine(this, rows[row]), StripFields(), table.Unit);
            if (DetailAction is { } offer)
            {
                var opened = rows[row];
                strip.Offer(offer.Text, button => offer.Chosen(rows.IndexOf(opened), button));
            }
            strips.Add(rows[row], strip);
            grid.Controls.Add(strip);
            strip.BringToFront();
        }
        PositionStrips();
        if (strips.ContainsKey(rows[row]) && grid.Rows[row].Displayed)
        {
            var bottom = grid.ClientSize.Height - (narrow ? SystemInformation.HorizontalScrollBarHeight : 0);
            var first = grid.FirstDisplayedScrollingRowIndex;
            var excess = grid.GetRowDisplayRectangle(row, false).Bottom - bottom;
            var next = first;
            while (excess > 0 && next >= 0 && next < row) excess -= grid.Rows[next++].Height;
            if (next > first) grid.FirstDisplayedScrollingRowIndex = next;
            PinStrips();
        }
        InvalidateSection(row);
        FillViewport();
    }

    private void PositionStrips()
    {
        if (syncing || placing || grid.IsDisposed || grid.RowCount != rows.Count || lines.Length != rows.Count) return;
        placing = true;
        try
        {
            foreach (var (row, strip) in strips.ToArray())
                if (!rows.Contains(row))
                {
                    strips.Remove(row);
                    strip.Dispose();
                }
            for (var i = 0; i < rows.Count; i++)
            {
                var height = LineHeight;
                if (strips.TryGetValue(rows[i], out var strip)) height += strip.Arrange(StripWidth, CheckedSections().Any(section => Filled(section) && section != i / Span));
                var line = grid.Rows[i];
                if (line.Height != height) line.Height = height;
                var padding = new Padding(0, 0, 0, height - LineHeight);
                if (line.DefaultCellStyle.Padding != padding) line.DefaultCellStyle.Padding = padding;
            }
            PinStrips();
            QueuePin();
        }
        finally { placing = false; }
    }

    // Scrolling and restoring a cached tool can finish moving child windows after Scroll.
    private void QueuePin()
    {
        if (pinQueued || strips.Count == 0 || !grid.IsHandleCreated || grid.IsDisposed) return;
        pinQueued = true;
        grid.BeginInvoke(() =>
        {
            pinQueued = false;
            if (grid.IsDisposed || !grid.Visible) return;
            PinStrips();
            foreach (var strip in strips.Values)
                if (strip.Visible) strip.Invalidate(true);
        });
    }

    private void PinStrips()
    {
        if (syncing || !grid.IsHandleCreated) return;
        foreach (var (row, strip) in strips)
        {
            var i = rows.IndexOf(row);
            if (i < 0 || i >= grid.RowCount || !grid.Rows[i].Displayed) { strip.Visible = false; continue; }
            var y = grid.GetRowDisplayRectangle(i, false).Y + LineHeight;
            var bottom = grid.ClientSize.Height - (grid.Controls.OfType<HScrollBar>().FirstOrDefault(bar => bar.Visible)?.Height ?? 0);
            var height = Math.Min(grid.Rows[i].Height - LineHeight, bottom - y);
            if (height > 0) strip.SetBounds(0, y, StripWidth, height);
            strip.Visible = y >= grid.ColumnHeadersHeight && height > 0;
        }
    }

    // The checked sections take the detail values, each line from the same direction.
    private void ApplyDetails(TableRow source)
    {
        var index = rows.IndexOf(source);
        var changed = false;
        foreach (var row in CheckedSections().Where(Filled).Select(section => section * Span + index % Span))
            if (rows[row] != source && rows[row].Count > 0) changed |= FacilityRows.ApplyDetails(table, source, rows[row], lines[row]);
        if (changed) Accept();
    }
}
