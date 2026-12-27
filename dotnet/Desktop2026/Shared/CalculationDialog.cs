namespace Khcm.Desktop;

// How a result number was obtained (user request 2026-11-30: 결과 숫자를 누르면 계산 과정): the steps from the
// inputs to the number, each with its quantity, the handbook formula or table, the values put in and the result.
// The step of the number that was clicked is highlighted. A step may open the steps of one of its terms.
internal sealed partial class CalculationDialog : ThemedDialog
{
    private readonly PresentationGrid grid = new()
    {
        Dock = DockStyle.Top, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect, ScrollBars = ScrollBars.Both,
        AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells, BackgroundColor = SystemColors.Window,
        DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True },
    };
    private readonly Explanation explanation;
    private MotionClock? rowScroll;
    private bool scrollToStep;
    private int targetFirstRow;

    internal CalculationDialog(Explanation explanation) : base(explanation.Title.EndsWith(" · 이전 결과", StringComparison.Ordinal) ? "계산 과정 · 이전 결과" : "계산 과정")
    {
        this.explanation = explanation;
        grid.HoverOnly = true;
        ShowClose = true;
        Body.Controls.Add(new Label { Text = explanation.Title, AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(0, 0, 0, 4) });
        Body.Controls.Add(new Label { Text = explanation.Subtitle, AutoSize = true, ForeColor = DesktopTheme.Muted, Margin = new Padding(0, 0, 0, 8) });
        var headers = explanation.Facility
            ? new[] { ("단계", 22f), ("식·표 번호", 21f), ("대입", 37f), ("결과·단위", 20f) }
            : new[] { ("항목", 22f), ("식·근거", 26f), ("대입", 34f), ("결과", 18f) };
        foreach (var (title, weight) in headers)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, FillWeight = weight, SortMode = DataGridViewColumnSortMode.NotSortable });
        grid.Columns[3].DefaultCellStyle.Font = new Font(Font, FontStyle.Bold);
        foreach (var step in explanation.Steps)
        {
            var substitution = explanation.Facility ? FacilityResultNumbers.Inline(step.Substitution) : step.Substitution;
            var result = explanation.Facility ? FacilityResultNumbers.Display(step.Quantity, step.Result) : step.Result;
            var index = grid.Rows.Add(step.Quantity, step.Basis, substitution, step.Detail is null ? result : result + "  ▸");
            if (step.Detail is not null) grid.Rows[index].Cells[3].ToolTipText = "눌러서 이 값의 계산 과정을 봅니다";
        }
        grid.CellDoubleClick += (_, e) => OpenDetail(e.RowIndex);
        grid.CellClick += (_, e) => { if (e.ColumnIndex == 3) OpenDetail(e.RowIndex); };
        grid.KeyDown += (_, e) =>
        {
            var finish = scrollToStep && e.KeyCode == Keys.Enter;
            scrollToStep = false;
            if (finish) SelectStep();
            if (e.KeyCode != Keys.Enter || grid.CurrentRow is null) return;
            OpenDetail(grid.CurrentRow.Index);
            e.Handled = true;
        };
        grid.MouseDown += (_, _) => scrollToStep = false;
        grid.MouseWheel += (_, _) => scrollToStep = false;
        // Showing or painting the dialog can also raise Grid.Scroll as WinForms lays out rows.
        // Only direct input should interrupt the move to the requested calculation step.
        foreach (var scrollbar in grid.Controls.OfType<ScrollBar>())
            scrollbar.MouseDown += (_, _) => scrollToStep = false;
        Disposed += (_, _) => rowScroll?.Dispose();
        Body.Controls.Add(grid);
        if (explanation.Note is { Length: > 0 } note)
            Body.Controls.Add(new SpacedLabel { Text = note, AutoSize = true, MaximumSize = new Size(DesktopTheme.Px(this, 720), 0), ForeColor = DesktopTheme.Muted, Margin = new Padding(0, 8, 0, 0) });
        var close = DialogButton("닫기", DialogResult.Cancel, main: true);
        Buttons.Controls.Add(close);
        CancelButton = close;
        AcceptButton = close;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        grid.Height = Math.Min(DesktopTheme.Px(this, 464), grid.ColumnHeadersHeight + grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 4);
        if (!MotionClock.Allowed) SelectStep();
        var available = Screen.FromControl(Owner ?? this).WorkingArea.Size;
        if (Owner is { } owner) available = new Size(Math.Min(available.Width, owner.Width), Math.Min(available.Height, owner.Height));
        grid.Height = Math.Min(grid.Height, Math.Max(DesktopTheme.Px(this, 120), available.Height - DesktopTheme.Px(this, 208)));
        var preferred = explanation.Facility && explanation.Steps.All(step => step.Substitution.Length <= 36) ? 696 : 824;
        var width = Math.Min(DesktopTheme.Px(this, preferred), available.Width - DesktopTheme.Px(this, 24));
        foreach (var label in Body.Controls.OfType<Label>())
            label.MaximumSize = new Size(Math.Max(1, width - Padding.Horizontal - Body.Padding.Horizontal - label.Margin.Horizontal), 0);
        FitHeight(width);
        if (explanation.Facility)
        {
            grid.Height = Math.Min(grid.Height,
                grid.ColumnHeadersHeight + grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 4);
            FitHeight(width);
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (explanation.Highlight < 0 || explanation.Highlight >= grid.Rows.Count) return;
        if (!MotionClock.Allowed || grid.Rows[explanation.Highlight].Displayed)
        {
            SelectStep();
            return;
        }
        targetFirstRow = Math.Max(0, explanation.Highlight - Math.Max(1, grid.DisplayedRowCount(includePartialRow: false)) + 1);
        scrollToStep = true;
        if (SnapshotEntranceScale is null) StartStepScroll();
    }

    protected override void OnEntrancePreviewCompleted()
    {
        if (scrollToStep) StartStepScroll();
    }

    private void StartStepScroll()
    {
        rowScroll = new MotionClock(ScrollStep, animateTabs: true, owner: this);
        rowScroll.Start(MotionClock.Normal);
        ScrollStep();
    }

    private void ScrollStep()
    {
        if (!scrollToStep || rowScroll is null) return;
        var position = rowScroll.At(MotionClock.Normal, 0, MotionClock.Out);
        var row = (int)Math.Round(targetFirstRow * position);
        if (grid.FirstDisplayedScrollingRowIndex != row)
            grid.FirstDisplayedScrollingRowIndex = row;
        scrollToStep = position < 1;
        if (!scrollToStep) SelectStep();
    }

    private void SelectStep()
    {
        var step = explanation.Highlight;
        if (step < 0 || step >= grid.Rows.Count) return;
        grid.CurrentCell = grid[0, step];
        grid.Rows[step].Selected = true;
        if (Visible) grid.HighlightLinkedRow(step);
    }

    // A detail replaces the current dialog. Closing it returns to its parent step.
    private Explanation? nextDetail;
    [ThreadStatic] private static CalculationDialog? active;

    private void OpenDetail(int row)
    {
        if (row < 0 || row >= explanation.Steps.Count || explanation.Steps[row].Detail is not { } detail) return;
        if (nextDetail != null) return;
        nextDetail = detail();
        DialogResult = DialogResult.OK;
    }

    internal static void Bind(DataGridView grid, Action<int, string> open)
    {
        grid.Cursor = Cursors.Hand;
        var tip = new MotionToolTip();
        tip.SetToolTip(grid, "값을 누르거나 Enter를 눌러 계산 과정을 봅니다.");
        grid.Disposed += (_, _) => tip.Dispose();
        grid.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            // The modal window must receive its first mouse-up, not the underlying grid.
            if (grid.Capture) grid.Capture = false;
            open(e.RowIndex, grid.Columns[e.ColumnIndex].HeaderText);
        };
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || grid.CurrentCell is not { } cell) return;
            e.Handled = e.SuppressKeyPress = true;
            open(cell.RowIndex, grid.Columns[cell.ColumnIndex].HeaderText);
        };
    }

    internal static void Show(IWin32Window owner, Explanation explanation)
    {
        if (active is { } current)
        {
            current.Activate();
            return;
        }
        var history = new Stack<Explanation>();
        history.Push(explanation);
        try
        {
            while (history.TryPeek(out var page))
            {
                using var dialog = new CalculationDialog(page);
                active = dialog;
                dialog.ShowDialog(TopLevelOwner(owner));
                if (dialog.nextDetail is { } child) history.Push(child);
                else history.Pop();
            }
        }
        finally { active = null; }
    }
}

// Mouse focus on a large result grid must not scroll the clicked value away before MouseUp.
internal sealed class ResultScrollPanel : Panel
{
    protected override Point ScrollToControl(Control activeControl) =>
        (MouseButtons & MouseButtons.Left) != 0 ? AutoScrollPosition : base.ScrollToControl(activeControl);
}
