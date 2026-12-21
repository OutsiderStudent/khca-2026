namespace Khcm.Desktop;

internal static class AnalysisResultTable
{
    internal static DataGridView Grid(string[] headers, string[][] rows, bool hoverOnly = false)
    {
        var grid = new PresentationGrid
        {
            HoverOnly = hoverOnly, Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, MultiSelect = false,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize, ReadOnly = true,
            ColumnHeadersDefaultCellStyle = new() { WrapMode = DataGridViewTriState.True }, BackgroundColor = SystemColors.Window,
        };
        foreach (var text in headers)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = text, SortMode = DataGridViewColumnSortMode.NotSortable });
        // A second line in a cell is a small, muted note under the value (보정교통량 under 교통량, user request 2026-11-30).
        if (rows.Any(row => row.Any(cell => cell.Contains('\n'))))
        {
            void FitLines()
            {
                grid.RowTemplate.Height = Math.Max(grid.RowTemplate.MinimumHeight, grid.Font.Height * 2 + DesktopTheme.Px(grid, 16));
                foreach (DataGridViewRow row in grid.Rows) row.Height = grid.RowTemplate.Height;
            }
            FitLines();
            grid.FontChanged += (_, _) => FitLines();
            grid.DpiChangedAfterParent += (_, _) => FitLines();
            grid.CellPainting += (_, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics is null || e.FormattedValue is not string text || !text.Contains('\n')) return;
                e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
                var lines = text.Split('\n', 2);
                var selected = (e.State & DataGridViewElementStates.Selected) != 0;
                var font = e.CellStyle?.Font ?? grid.Font;
                using var small = new Font(font.FontFamily, font.Size * .82f);
                var gap = DesktopTheme.Px(grid, 4);
                var y = e.CellBounds.Top + (e.CellBounds.Height - font.Height - small.Height - gap) / 2;
                var top = new Rectangle(e.CellBounds.X + 2, y, e.CellBounds.Width - 4, font.Height);
                var bottom = new Rectangle(top.Left, top.Bottom + gap, top.Width, small.Height);
                TextRenderer.DrawText(e.Graphics, lines[0], font, top, selected ? e.CellStyle!.SelectionForeColor : e.CellStyle?.ForeColor ?? grid.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, lines[1], small, bottom, selected ? e.CellStyle!.SelectionForeColor : DesktopTheme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
                e.Handled = true;
            };
        }
        foreach (var row in rows) grid.Rows.Add(row);
        return grid;
    }

    internal static DataGridView StackedGrid(bool hoverOnly = false)
    {
        var grid = Grid([], [], hoverOnly);
        grid.Dock = DockStyle.Top;
        grid.ScrollBars = ScrollBars.None;
        return grid;
    }

    internal static GroupBox Card(string title, string[] headers, string[][] rows, int? wrapColumn = null, bool facility = false, bool hideIdleSelection = false)
    {
        var grid = (PresentationGrid)Grid(headers, rows, hoverOnly: facility);
        grid.FacilityResults = facility;
        grid.HideIdleSelection = hideIdleSelection;
        grid.Dock = DockStyle.Top;
        grid.ScrollBars = ScrollBars.Horizontal;
        grid.BorderStyle = BorderStyle.None;
        void Fit() => grid.Height = grid.ColumnHeadersHeight + grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 3 +
            (grid.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) > grid.ClientSize.Width ? SystemInformation.HorizontalScrollBarHeight : 0);
        grid.SizeChanged += (_, _) => Fit();
        grid.ColumnWidthChanged += (_, _) => Fit();
        grid.ColumnHeadersHeightChanged += (_, _) => Fit();
        if (wrapColumn is int column)
        {
            grid.Columns[column].FillWeight = 160;
            grid.Columns[column].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            grid.RowHeightChanged += (_, _) => Fit();
        }
        Fit();
        var group = new RoundedGroupBox { Text = title, AutoSize = true, Dock = DockStyle.Top, Controls = { grid } };
        // Result tables are made after the window was themed: centred cells, unit lines under headings.
        DesktopTheme.Apply(group);
        return group;
    }
}
