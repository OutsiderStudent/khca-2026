using Khcm.Edition2026;

namespace Khcm.Desktop;

// The table of an analysis tool. The columns, the rules and the results come from its FacilityTable.
// A section with a line for each direction takes two rows of the grid, and its shared cells are drawn over both.
internal sealed partial class FacilityTableView : UserControl, IResultTable
{
    // AutoHideScroll reparents the grid. Its type remains stable when its parent changes.
    private sealed class Grid(FacilityTableView table) : TableGrid
    {
        internal FacilityTableView Table => table;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (!table.RowMouseDown(e)) base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (table.dragging != null) table.DragAt(e.Location, false);
            else base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (table.dragging != null) table.EndDrag(true);
            else base.OnMouseUp(e);
        }

        // Tab comes here from the grid and to the other one from an editor.
        protected override bool ProcessDataGridViewKey(KeyEventArgs e) => TabKey(e.KeyData) || base.ProcessDataGridViewKey(e);
        protected override bool ProcessDialogKey(Keys keyData) => TabKey(keyData) || base.ProcessDialogKey(keyData);

        private bool TabKey(Keys keyData)
        {
            if (keyData == Keys.Tab && Focused && CurrentCell?.ColumnIndex == table.DetailColumn &&
                table.strips.TryGetValue(table.rows[table.Current], out var strip))
                return strip.SelectNextControl(null, true, true, true, false);
            return keyData is Keys.Tab or (Keys.Tab | Keys.Shift) && table.TabPast(keyData == Keys.Tab ? 1 : -1);
        }
    }

    private sealed class Cell : DataGridViewTextBoxCell
    {
        public override Type EditType => typeof(Editor);

        // The box of a shared cell takes the height of both lines.
        public override void PositionEditingControl(bool setLocation, bool setSize, Rectangle cellBounds, Rectangle cellClip,
            DataGridViewCellStyle cellStyle, bool singleVerticalBorderAdded, bool singleHorizontalBorderAdded,
            bool isFirstDisplayedColumn, bool isFirstDisplayedRow)
        {
            if (DataGridView is Grid { Table: { } table })
            {
                var height = table.CellHeight(ColumnIndex, RowIndex);
                cellClip.Height += height - cellBounds.Height;
                cellBounds.Height = height;
            }
            base.PositionEditingControl(setLocation, setSize, cellBounds, cellClip, cellStyle, singleVerticalBorderAdded,
                singleHorizontalBorderAdded, isFirstDisplayedColumn, isFirstDisplayedRow);
        }
    }

    private sealed class Editor : DataGridViewTextBoxEditingControl
    {
        private bool PasteIntoSelection()
        {
            if (EditingControlDataGridView is not Grid { Table: { } table, CurrentCell: { } cell } ||
                Clipboard.GetDataObject() is not { } source) return false;
            table.Paste([cell], source, this);
            return true;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData is (Keys.Control | Keys.V) or (Keys.Shift | Keys.Insert) && PasteIntoSelection()) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void WndProc(ref Message m)
        {
            const int WmPaste = 0x0302; // Native edit context menu
            if (m.Msg == WmPaste && PasteIntoSelection()) return;
            base.WndProc(ref m);
        }
    }

    private readonly FacilityTable table;
    // The columns of the grid after the number column. The detail column comes last and is shown after the first group.
    private readonly TableColumn[] columns;
    private readonly TableColumn[] details;
    private readonly Grid grid;
    private readonly TableCommandBar commands;
    private readonly TableNotices notices = new();
    private readonly Panel legend = new() { Dock = DockStyle.Bottom };
    private readonly ContextMenuStrip choices = MenuRenderer.Context();
    private readonly RowHistory<TableRow, string> history = new();
    private readonly List<TableRow> rows = [];
    private readonly List<int> targets = [];
    private TableLine[] lines = [];
    private Point hoverCell = new(-1, -1), lastCell = new(-1, -1);
    private bool syncing;

    internal event Action? Edited;
    internal event Action<string>? Status;
    internal FacilityTable Table => table;
    internal bool Pending => grid.IsCurrentCellDirty || strips.Values.Any(strip => strip.Pending);
    internal TableLine CurrentLine { get { FinishInput(); return lines[Current]; } }
    internal string CurrentPlace => Place(Current);

    private int Span => table.Lines;
    private int Current => Math.Clamp(grid.CurrentCell?.RowIndex ?? 0, 0, rows.Count - 1);
    private int DetailColumn => details.Length == 0 ? -1 : columns.Length + 1;
    private TableColumn? ColumnAt(int column) => column >= 1 && column <= columns.Length ? columns[column - 1] : null;
    private int First(int row) => row - row % Span;
    // The number and the shared inputs have one cell for every line of a section.
    private bool Merged(int column) => Span > 1 && (column == 0 || ColumnAt(column)?.Shared == true);
    private bool Filled(int section) => Enumerable.Range(section * Span, Span).Any(row => rows[row].Count > 0);
    private string Arrow(int row) => table.LineMarks[row % Span];
    private string Place(int row) => (table.Letters ? table.RowName(row / Span) : $"{row / Span + 1}행") + (table.NamesLines ? " " + Arrow(row) : "");
    internal TableLine[] Lines => lines;
    internal int CurrentRow => Current;
    // Raised after a calculation and when another line is selected.
    internal event Action? Shown;

    internal FacilityTableView(FacilityTable table)
    {
        this.table = table;
        columns = FacilityClipboard.Shown(table);
        details = table.Columns.Where(column => column.Detail).ToArray();
        grid = new Grid(this);
        commands = new TableCommandBar(table.Unit);
        detailPanel = NewPanel();
        Dock = DockStyle.Fill;
        DoubleBuffered = true;
        BackColor = DesktopTheme.Surface;
        Padding = new Padding(1, 4, 1, 4);
        SizeChanged += (_, _) => { FitDrawing(); ClipCard(); notices.Fit(); };
        DpiChangedAfterParent += (_, _) => { ClipCard(); Fit(); };
        VisibleChanged += (_, _) => { if (Visible) Fit(); };
        BuildColumns();
        Controls.AddRange([grid, legend, commands]);
        TablePaint.OutlineOn(this, commands);
        TablePaint.OutlineOn(this, legend);
        legend.Paint += (_, e) => TablePaint.DrawLegend(e.Graphics, legend, Font, italic, details.Length > 0, true, table.Hint);
        commands.Requested += ChangeRows;
        commands.ClearRequested += () => CheckSections([]);
        commands.Download.Click += async (_, _) => await TransferAsync(false);
        commands.Upload.Click += async (_, _) => await TransferAsync(true);
        if (table.Form.Length == 0) commands.LeaveOutExcel();
        notices.Activated += index => { if (index < targets.Count) Go(targets[index]); };
        notices.ActionRequested += index => { if (index < targets.Count) NoticeActivated?.Invoke(targets[index]); };
        InitRows();
        InitRefusals();
        InitGrid();
        Disposed += (_, _) => { choices.Dispose(); italic?.Dispose(); notices.Dispose(); AutoHideScroll.LayoutHost(detailPanel).Dispose(); };
        LoadRows([]);
    }

    internal void Mount(TabPage page)
    {
        page.Controls.AddRange([this, notices]);
        page.ClientSizeChanged += (_, _) => FitDrawing();
    }

    private void BuildColumns()
    {
        void Add(string name, string title, bool readOnly) => grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            CellTemplate = new Cell(), Name = name, HeaderText = title, ReadOnly = readOnly, SortMode = DataGridViewColumnSortMode.NotSortable,
        });
        Add("number", "", true);
        foreach (var column in columns)
        {
            Add(column.Key, column.Label, !column.IsInput);
            grid.Columns[^1].DefaultCellStyle.Alignment = column.Kind switch
            {
                TableCell.Text => DataGridViewContentAlignment.MiddleLeft,
                TableCell.Number => DataGridViewContentAlignment.MiddleRight,
                _ => DataGridViewContentAlignment.MiddleCenter,
            };
        }
        // The names stay in view while the rest scrolls.
        var names = Array.FindLastIndex(columns, table.Groups[0].Count - 1, column => column.Kind is TableCell.Text or TableCell.Fixed);
        for (var i = 0; i <= names + 1; i++) grid.Columns[i].Frozen = true;
        if (details.Length == 0) return;
        Add("details", "상세", true);
        grid.Columns[DetailColumn].DisplayIndex = table.Groups[0].Count + table.Groups[1].Count + 1;
    }

    private void InitGrid()
    {
        grid.CellPainting += PaintCell;
        grid.Paint += PaintGroups;
        grid.Scroll += (_, e) =>
        {
            PinStrips();
            QueuePin();
            // Discard divider pixels copied by native scrolling. A shared cell also spans two rows.
            if (Span > 1 || e.ScrollOrientation == ScrollOrientation.HorizontalScroll) grid.Invalidate();
        };
        grid.HandleDestroyed += (_, _) => pinQueued = false;
        grid.HandleCreated += (_, _) => Fit();
        grid.VisibleChanged += (_, _) => { if (grid.Visible) Fit(); };
        grid.SizeChanged += (_, _) => Fit();
        grid.CurrentCellChanged += (_, _) => FollowCurrent();
        grid.CellBeginEdit += (_, e) =>
        {
            ClearRefusals();
            e.Cancel = ColumnAt(e.ColumnIndex) is not { IsInput: true } column || lines[e.RowIndex].Unused.Contains(column.Key) ||
                Merged(e.ColumnIndex) && e.RowIndex % Span != 0;
        };
        grid.CellEndEdit += (_, e) =>
        {
            if (syncing || ColumnAt(e.ColumnIndex) is not { IsInput: true } column) return;
            FillViewport();
            var typed = grid[e.ColumnIndex, e.RowIndex].Value?.ToString() ?? "";
            var row = rows[e.RowIndex];
            if (typed == row.Text(column.Key)) return;
            if (!column.Normalize(typed, out var value))
            {
                grid[e.ColumnIndex, e.RowIndex].Value = row.Text(column.Key);
                Refuse(e.RowIndex, column, typed);
                return;
            }
            Put(e.RowIndex, column.Key, value);
        };
        grid.CellMouseClick += (_, e) =>
        {
            // A second click on a list cell starts an edit. It opens the list instead.
            if (e.RowIndex < 0 || e.ColumnIndex < 1 || grid.IsCurrentCellInEditMode && ColumnAt(e.ColumnIndex) is not { Kind: TableCell.Choice }) return;
            if (e.ColumnIndex == DetailColumn) ToggleDetails(e.RowIndex);
            else ShowChoices(e.ColumnIndex, e.RowIndex);
        };
        void Hover(int column, int row)
        {
            var before = hoverCell;
            hoverCell = new(column, row);
            foreach (var cell in new[] { before, hoverCell })
                if (cell.X >= 0 && cell.Y >= 0 && cell.Y < grid.RowCount) InvalidateCell(cell.X, cell.Y);
        }
        grid.CellMouseEnter += (_, e) => Hover(e.ColumnIndex, e.RowIndex);
        grid.CellMouseLeave += (_, _) => Hover(-1, -1);
        grid.CurrentCellDirtyStateChanged += (_, _) => { if (!syncing && grid.IsCurrentCellDirty) Edited?.Invoke(); };
        grid.KeyDown += GridKey;
    }

    // The cursor crosses a shared cell in one step.
    private void FollowCurrent()
    {
        if (syncing || rows.Count == 0 || grid.CurrentCell is not { } cell) return;
        var before = lastCell;
        lastCell = grid.CurrentCellAddress;
        if (before.Y >= 0 && before.Y < grid.RowCount) InvalidateSection(before.Y);
        InvalidateSection(cell.RowIndex);
        if (Current != before.Y)
        {
            RefreshDetails();
            if (Grouped(Current) || before.Y >= 0 && before.Y < lines.Length && Grouped(before.Y)) grid.Invalidate();
            Shown?.Invoke();
        }
        if (!Merged(cell.ColumnIndex) || cell.RowIndex % Span == 0 || ModifierKeys.HasFlag(Keys.Shift)) return;
        var down = before == new Point(cell.ColumnIndex, cell.RowIndex - 1) && MouseButtons == MouseButtons.None;
        var next = First(cell.RowIndex) + (down ? Span : 0);
        if (next >= rows.Count) next = First(cell.RowIndex);
        grid.BeginInvoke(() =>
        {
            if (!grid.IsDisposed && grid.CurrentCell == cell && next < grid.RowCount) grid.CurrentCell = grid[cell.ColumnIndex, next];
        });
    }

    // Tab passes the cells that hold nothing of their own: the arrows and, on the second line, the cells of the first.
    private bool TabPast(int step)
    {
        if (grid.CurrentCell is not { } cell || !grid.Focused && !grid.IsCurrentCellInEditMode) return false;
        var order = grid.Columns.Cast<DataGridViewColumn>().Where(column => column.Visible).OrderBy(column => column.DisplayIndex).Select(column => column.Index).ToArray();
        var at = cell.RowIndex * order.Length + Array.IndexOf(order, cell.ColumnIndex);
        var next = at + step;
        bool Passed(int place) => ColumnAt(order[place % order.Length]) is { Kind: TableCell.Fixed } || Merged(order[place % order.Length]) && place / order.Length % Span != 0;
        while (next >= 0 && next < order.Length * grid.RowCount && Passed(next)) next += step;
        if (next == at + step || next < 0 || next >= order.Length * grid.RowCount) return false;
        grid.CurrentCell = grid[order[next % order.Length], next / order.Length];
        return true;
    }

    public void FocusTable()
    {
        if (!grid.CanFocus || grid.ContainsFocus) return;
        if (grid.CurrentCell is null) Go(0);
        else grid.Focus();
    }

    private void InvalidateSection(int row)
    {
        for (var i = First(row); i < First(row) + Span && i < grid.RowCount; i++) grid.InvalidateRow(i);
    }

    private void InvalidateCell(int column, int row)
    {
        if (!Merged(column)) { grid.InvalidateCell(column, row); return; }
        for (var i = First(row); i < First(row) + Span && i < grid.RowCount; i++) grid.InvalidateCell(column, i);
    }

    private void FinishInput()
    {
        grid.EndEdit();
        strips.Values.FirstOrDefault(strip => strip.ContainsFocus)?.Commit();
    }

    // The rows up to the last section that holds a value.
    internal TableRow[] Snapshot()
    {
        FinishInput();
        var last = rows.FindLastIndex(row => row.Count > 0);
        return rows.Take(last < 0 ? 0 : First(last) + Span).Select(row => new TableRow(row)).ToArray();
    }

    internal void LoadRows(IEnumerable<TableRow> source)
    {
        ClearRefusals();
        syncing = true;
        grid.CancelEdit();
        checkedRows.Clear();
        detailPanel.ClearHighlight();
        rows.Clear();
        rows.AddRange(source);
        Refresh(0);
        history.Reset(rows);
    }

    // A table under a drawing starts with a few rows and grows as rows are added, in place of filling the window.
    private int fixedRows;
    internal void StartWith(int sections)
    {
        fixedRows = sections;
        LoadRows([]);
    }

    private void EnsureBlank()
    {
        while (rows.Count / Span < fixedRows) rows.AddRange(FacilityRows.Blank(table));
        if (fixedRows == 0 && rows.Count / Span < table.Limit && (rows.Count == 0 || Filled(rows.Count / Span - 1))) rows.AddRange(FacilityRows.Blank(table));
    }

    // Calculates every line again and shows it. A table holds at most 150 lines.
    private void Refresh(int? focus = null)
    {
        syncing = true;
        EnsureBlank();
        lines = table.Analyze(rows);
        if (grid.RowCount != rows.Count) grid.RowCount = rows.Count;
        for (var i = 0; i < rows.Count; i++)
            for (var c = 0; c < columns.Length; c++)
            {
                if (!columns[c].IsInput) continue;
                var cell = grid[c + 1, i];
                var value = rows[i].Text(columns[c].Key);
                if (cell.Value as string != value) cell.Value = value;
            }
        syncing = false;
        grid.Invalidate();
        if (focus is { } row) Go(Math.Clamp(row, 0, rows.Count - 1));
        RefreshSummary();
    }

    // Records the edit that was just written to the rows.
    private void Accept()
    {
        ClearRefusals();
        Refresh();
        history.Record(rows, Current, Math.Max(1, grid.CurrentCell?.ColumnIndex ?? 1));
        Edited?.Invoke();
    }

    private void Put(int row, string key, string value)
    {
        if (value.Length == 0) rows[row].Remove(key); else rows[row][key] = value;
        Accept();
    }

    internal void Run()
    {
        FinishInput();
        Refresh(Current);
        var first = Array.FindIndex(lines, line => line.Error.Length > 0);
        if (first >= 0) Go(first);
        var results = lines.Where(line => line.Calculated).Select((line, i) => line.Group.Length > 0 ? line.Group : $"\n{i}").Distinct().Count();
        Status?.Invoke($"{table.Graded} {KoreanParticle.Object($"{results}{table.Counter}")} 분석했습니다.");
    }

    // A button beside a notice, such as sending a line to another tool.
    internal Func<TableLine, string>? NoticeAction { get; set; }
    internal event Action<int>? NoticeActivated;

    // Calculates again after a value that the rows share has changed.
    internal void Recalculate()
    {
        FinishInput();
        Refresh();
    }

    internal TableCommandBar CommandBar => commands;
    internal TableRow RowAt(int row) => rows[row];
    internal int RowCount => rows.Count;
    internal void Select(int row) { if (row >= 0 && row < rows.Count) Go(row); }

    // A value typed outside the grid. False leaves the row as it was and says why.
    internal bool Type(int row, string key, string typed, Control? editor = null)
    {
        if (row < 0 || row >= rows.Count) return false;
        var column = table.Column(key);
        if (!column.Normalize(typed, out var value)) { Refuse(row, column, typed, editor); return false; }
        if (rows[row].Text(key) != value) Put(row, key, value);
        return true;
    }

    // Several values at once, as one step to undo.
    internal void Fill(int row, params (string Key, string Text)[] values)
    {
        if (row < 0 || row >= table.Limit * Span) return;
        while (rows.Count <= row) rows.AddRange(FacilityRows.Blank(table));
        foreach (var (key, text) in values) if (table.Column(key).Normalize(text, out var value) && value.Length > 0) rows[row][key] = value;
        Accept();
        Go(row);
    }

    // New lines after the last one, as one step to undo. Returns how many the table had room for.
    internal int Append(IReadOnlyList<(string Key, string Text)[]> added)
    {
        var first = Snapshot().Length;
        var count = Math.Min(added.Count, table.Limit - first / Span);
        if (count <= 0) return 0;
        while (rows.Count < first + count * Span) rows.AddRange(FacilityRows.Blank(table));
        for (var i = 0; i < count; i++)
            foreach (var (key, text) in added[i])
                if (table.Column(key).Normalize(text, out var value) && value.Length > 0) rows[first + i * Span][key] = value;
        Accept();
        Go(first);
        return count;
    }

    // The lines in the order of the drawing, as one step to undo.
    internal void Rearrange(IReadOnlyList<TableRow> source, int select)
    {
        if (source.Count > table.Limit * Span) { Status?.Invoke($"{table.Unit}은 {table.Limit}개까지입니다."); return; }
        checkedRows.Clear();
        rows.Clear();
        rows.AddRange(source);
        Accept();
        Go(select);
    }

    // A new line at a place among the others, as one step to undo. It goes last when it would change what another line continues.
    internal void Insert(int row, params (string Key, string Text)[] values)
    {
        if (row < rows.Count && rows[row * Span].Count > 0 && FacilityRows.Change(table, rows, RowOperation.Add, [row], row, out _) is not null)
            row = Snapshot().Length / Span;
        while (rows.Count / Span > Math.Max(fixedRows, row + 1) && !Filled(rows.Count / Span - 1)) rows.RemoveRange(rows.Count - Span, Span);
        Fill(row * Span, values);
    }

    private void Go(int row)
    {
        var column = Enumerable.Range(1, columns.Length).First(i => columns[i - 1].IsInput && (row % Span == 0 || !columns[i - 1].Shared));
        grid.CurrentCell = grid[column, row];
        if (Visible) grid.Focus();
    }

    // What a line still needs, when it is not an error that the calculation reports itself.
    private string Message(int row) => lines[row].Message is { Length: > 0 } text ? text.Trim()
        : lines[row].Needed.Count == 0 ? ""
        : string.Join(", ", columns.Where(column => lines[row].Needed.Contains(column.Key)).Select(column => column.Caption)) + " 칸을 넣으세요.";

    private void RefreshSummary()
    {
        RefreshChecks();
        commands.Show($"{table.Unit} {Enumerable.Range(0, rows.Count / Span).Count(Filled)}{table.Counter}");
        PositionStrips();
        RefreshGrades();
        targets.Clear();
        // A note about a whole direction is listed once, at its first row.
        var noted = new HashSet<(string, string)>();
        targets.AddRange(Enumerable.Range(0, rows.Count).Where(row => Filled(row / Span) && Message(row).Length > 0 &&
            (lines[row].Error.Length > 0 || lines[row].Calculated || lines[row].Group.Length == 0 || noted.Add((lines[row].Group, Message(row))))));
        notices.Present($"확인할 {(Span > 1 ? "행" : table.Unit)} {targets.Count}{(Span > 1 ? "개" : table.Counter)}", targets.Select(row => new TableNotices.Notice(Place(row), Message(row),
            !lines[row].Calculated ? Color.FromArgb(255, 224, 174) : DesktopTheme.GradeColor(lines[row].Grade) ?? DesktopTheme.DisabledFill,
            NoticeAction?.Invoke(lines[row]) ?? "")).ToArray());
        FillViewport();
        RefreshDetails();
        Shown?.Invoke();
    }

    private void ChangeRows(TableCommand command)
    {
        grid.EndEdit();
        var selected = grid.SelectedCells.Cast<DataGridViewCell>().Select(cell => cell.RowIndex / Span).Distinct().Order().ToArray();
        if (command != TableCommand.Add && checkedRows.Count > 0) selected = CheckedSections();
        if (selected.Length == 0) return;
        ChangeRows(command switch { TableCommand.Delete => RowOperation.Delete, TableCommand.Add => RowOperation.Add, _ => RowOperation.Copy },
            selected, selected[^1] + 1);
    }

    private void ChangeRows(RowOperation operation, int[] sections, int destination)
    {
        if (FacilityRows.Change(table, rows, operation, sections, destination, out var focus) is { } error) { Status?.Invoke(error); return; }
        ClearRefusals();
        Refresh(focus * Span);
        history.Record(rows, Current);
        Edited?.Invoke();
        if (operation == RowOperation.Delete) Status?.Invoke($"{sections.Length}개 {KoreanParticle.Object(table.Unit)} 삭제했습니다. Ctrl+Z로 되돌릴 수 있습니다.");
    }

    internal bool ShowChoices(int index, int row)
    {
        if (row < 0 || ColumnAt(index) is not { Kind: TableCell.Choice } column) return false;
        if (Merged(index)) row = First(row);
        if (lines[row].Unused.Contains(column.Key)) return false;
        grid.EndEdit();
        foreach (var old in choices.Items.Cast<ToolStripItem>().ToArray()) old.Dispose();
        foreach (var label in column.Choices)
            choices.Items.Add(new ToolStripMenuItem(label, null, (_, _) => Put(row, column.Key, label)) { Checked = lines[row].T(column.Key) == label });
        if (rows[row].Has(column.Key))
        {
            choices.Items.Add(new ToolStripSeparator());
            choices.Items.Add(new ToolStripMenuItem("비우기", null, (_, _) => Put(row, column.Key, "")));
        }
        var cell = grid.GetCellDisplayRectangle(index, row, true);
        choices.MinimumSize = new Size(grid.Columns[index].Width, 0);
        choices.Show(grid, cell.Left, cell.Top + CellHeight(index, row));
        choices.Items.OfType<ToolStripMenuItem>().FirstOrDefault(item => item.Checked)?.Select();
        return true;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (grid.Focused && grid.CurrentCell?.ColumnIndex == DetailColumn && keyData is Keys.Enter or Keys.Space)
        {
            ToggleDetails(Current);
            return true;
        }
        if (keyData == Keys.Escape && dragging != null) { EndDrag(false); return true; }
        if (grid.Focused && keyData == (Keys.Alt | Keys.Down) && grid.CurrentCell is { } current && ShowChoices(current.ColumnIndex, current.RowIndex)) return true;
        if (grid.Focused && keyData is (Keys.Alt | Keys.Up) or (Keys.Alt | Keys.Down))
        {
            grid.EndEdit();
            MoveSections(keyData == (Keys.Alt | Keys.Up) ? -1 : 1);
            return true;
        }
        if (keyData is (Keys.Control | Keys.Z) or (Keys.Control | Keys.Y))
        {
            if (grid.IsCurrentCellInEditMode || strips.Values.Any(strip => strip.Editing)) return base.ProcessCmdKey(ref msg, keyData);
            if (history.Restore(rows, keyData == (Keys.Control | Keys.Y), out var focus, out var column))
            {
                ClearRefusals();
                Refresh(focus);
                if (column < grid.ColumnCount) grid.CurrentCell = grid[column, Current];
                Edited?.Invoke();
            }
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void GridKey(object? sender, KeyEventArgs e)
    {
        if (!grid.Focused || grid.CurrentCell == null || grid.IsCurrentCellInEditMode) return;
        if (grid.CurrentCell.ColumnIndex == 0 && e.KeyCode == Keys.Space)
        {
            e.SuppressKeyPress = true;
            ToggleCheck(Current / Span);
            return;
        }
        var cells = grid.SelectedCells.Cast<DataGridViewCell>().Where(cell => ColumnAt(cell.ColumnIndex) != null).ToArray();
        if (cells.Length == 0) return;
        if (e.Control && e.KeyCode == Keys.C)
        {
            e.SuppressKeyPress = true;
            int left = cells.Min(cell => cell.ColumnIndex), right = cells.Max(cell => cell.ColumnIndex);
            var picked = cells.Select(cell => (cell.RowIndex, cell.ColumnIndex)).ToHashSet();
            var data = new DataObject();
            data.SetData(DataFormats.UnicodeText, string.Join("\r\n", picked.Select(cell => cell.RowIndex).Distinct().Order().Select(row =>
                string.Join("\t", Enumerable.Range(left, right - left + 1).Select(column => picked.Contains((row, column)) &&
                    !(Merged(column) && row % Span != 0) ? Display(row, columns[column - 1]) : "")))));
            data.SetData(FacilityClipboard.Format, false, new MemoryStream(FacilityClipboard.Copy(table, rows,
                picked.Select(cell => (cell.RowIndex, cell.ColumnIndex - 1)))));
            Clipboard.SetDataObject(data, true);
            return;
        }
        if (e.KeyCode != Keys.Delete && e.KeyData is not ((Keys.Control | Keys.V) or (Keys.Shift | Keys.Insert))) return;
        e.SuppressKeyPress = true;
        if (e.KeyCode == Keys.Delete) Paste(cells, null, null);
        else if (Clipboard.GetDataObject() is { } source) Paste(cells, source, null);
    }

    // No source clears the cells.
    private void Paste(DataGridViewCell[] cells, IDataObject? source, Editor? editor)
    {
        var stream = source?.GetData(FacilityClipboard.Format, false) as MemoryStream;
        var text = source?.GetData(DataFormats.UnicodeText) as string;
        if (source != null && stream == null && string.IsNullOrEmpty(text)) return;
        if (editor != null)
        {
            if (!SectionClipboard.PasteAsTable(text ?? "", stream != null, out var single))
            {
                editor.SelectedText = single;
                return;
            }
            syncing = true;
            try
            {
                grid.CancelEdit();
                grid.EndEdit();
                grid.Focus();
            }
            finally { syncing = false; }
        }
        var edits = new HashSet<int>();
        var refusedCells = new List<(int Row, string Key)>();
        var rejected = FacilityClipboard.Paste(table, rows, cells.Select(cell => (cell.RowIndex, cell.ColumnIndex - 1)).ToArray(),
            text ?? "", stream?.ToArray(), edits, refusedCells);
        if (edits.Count > 0) Accept();
        if (editor != null)
        {
            // Finish after the native paste message and any queued edit activation.
            var start = cells[0];
            grid.BeginInvoke(() =>
            {
                if (grid.IsDisposed || grid.CurrentCell != start) return;
                if (grid.IsCurrentCellInEditMode && !grid.IsCurrentCellDirty) grid.EndEdit();
                InvalidateCell(start.ColumnIndex, start.RowIndex);
            });
        }
        if (rejected > 0) Status?.Invoke(RefusedPaste(rejected, refusedCells));
    }
}
