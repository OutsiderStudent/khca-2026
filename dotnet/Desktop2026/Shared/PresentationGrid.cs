namespace Khcm.Desktop;

// Keep the current cell for keyboard navigation and calculation links.
internal sealed class PresentationGrid : VolumeEntryGrid
{
    private const int ChangeHighlightMilliseconds = 1500;
    private const int LinkedRowHighlightMilliseconds = 1000;
    private int hoveredRow = -1;
    private string[][]? previousResult;
    private string[]? previousColumns;
    private readonly Dictionary<(int Row, int Column), string> changed = [];
    private System.Windows.Forms.Timer? changeTimer;
    private long changeStarted;
    private bool fadeChanges;
    private int linkedRow = -1;
    private long linkedAt;
    private System.Windows.Forms.Timer? linkedTimer;
    private MotionClock? linkedScroll;
    private int linkedScrollFrom, linkedScrollTo;
    private bool revealingLink, settingLinkedScroll;
    internal bool HoverOnly { get; set; } = true;
    internal bool HideIdleSelection { get; set; }
    internal bool ShowSelection => !HideIdleSelection || ContainsFocus;

    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        if (HideIdleSelection) Invalidate();
    }

    protected override void OnLeave(EventArgs e)
    {
        base.OnLeave(e);
        if (HideIdleSelection) Invalidate();
    }

    internal Func<int>? MinimumResultRowHeight { get; set; }
    internal bool FacilityResults { get; set; }
    internal bool KeepCompactColumns { get; set; }

    internal void TrackRebuiltRows(string[] columns, string[][] rows, int keyColumns)
    {
        previousColumns = columns;
        previousResult = rows;
        TrackResultChanges(hasResult: true, hasPriorResult: true, keyColumns);
    }

    internal void TrackResultChanges(bool hasResult, bool hasPriorResult, int keyColumns = 1)
    {
        changed.Clear();
        changeTimer?.Stop();
        if (!hasResult)
        {
            // Input edits invalidate the current result, but the next run still compares with the last completed rows.
            Invalidate();
            return;
        }

        var rows = Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow)
            .Select(row => row.Cells.Cast<DataGridViewCell>().Select(cell => Convert.ToString(cell.Value) ?? "").ToArray()).ToArray();
        var columns = Columns.Cast<DataGridViewColumn>().Select(column => column.HeaderText).ToArray();
        if (hasPriorResult && DesktopTheme.CustomColors && previousResult is { } previous && previousColumns!.SequenceEqual(columns))
            for (var row = 0; row < Math.Min(rows.Length, previous.Length); row++)
            {
                var columnsToCompare = Math.Min(rows[row].Length, previous[row].Length);
                if (columnsToCompare <= keyColumns || !rows[row].AsSpan(0, keyColumns).SequenceEqual(previous[row].AsSpan(0, keyColumns)))
                    continue;
                for (var column = keyColumns; column < columnsToCompare; column++)
                    if (rows[row][column] != previous[row][column]) changed[(row, column)] = previous[row][column];
            }
        previousResult = rows;
        previousColumns = columns;
        if (changed.Count > 0)
        {
            changeStarted = Environment.TickCount64;
            changeTimer ??= MakeChangeTimer();
            fadeChanges = MotionClock.Allowed;
            changeTimer.Interval = fadeChanges ? 16 : ChangeHighlightMilliseconds;
            changeTimer.Start();
        }
        Invalidate();
    }

    private System.Windows.Forms.Timer MakeChangeTimer()
    {
        var timer = new System.Windows.Forms.Timer();
        timer.Tick += (_, _) =>
        {
            if (Environment.TickCount64 - changeStarted >= ChangeHighlightMilliseconds || !Visible || !MotionClock.IsOwnerActive(this))
            {
                changed.Clear();
                timer.Stop();
            }
            Invalidate();
        };
        return timer;
    }

    internal void RevealLinkedRow(int row)
    {
        if (row < 0 || row >= Rows.Count || !Rows[row].Visible) return;
        revealingLink = false;
        var first = FirstDisplayedScrollingRowIndex;
        CurrentCell = Rows[row].Cells.Cast<DataGridViewCell>().First(cell => cell.Visible);
        Focus();
        linkedScrollFrom = first;
        linkedScrollTo = FirstDisplayedScrollingRowIndex;
        if (MotionClock.Allowed && first >= 0 && linkedScrollTo >= 0 && first != linkedScrollTo)
        {
            linkedScroll ??= new MotionClock(RevealFrame, animateTabs: true, owner: this);
            linkedScroll.Start(MotionClock.Normal);
            revealingLink = true;
            RevealFrame();
        }
        HighlightLinkedRow(row);
    }

    private void RevealFrame()
    {
        if (!revealingLink || linkedScroll is null) return;
        if (!Visible || Math.Max(linkedScrollFrom, linkedScrollTo) >= Rows.Count)
        {
            revealingLink = false;
            return;
        }
        var progress = linkedScroll.At(MotionClock.Normal, 0, MotionClock.Out);
        var position = linkedScrollFrom + (int)Math.Round((linkedScrollTo - linkedScrollFrom) * progress);
        if (Rows[position].Visible)
        {
            settingLinkedScroll = true;
            try { FirstDisplayedScrollingRowIndex = position; }
            finally { settingLinkedScroll = false; }
        }
        revealingLink = progress < 1;
    }

    protected override void OnScroll(ScrollEventArgs e)
    {
        if (!settingLinkedScroll) revealingLink = false;
        base.OnScroll(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        revealingLink = false;
        base.OnKeyDown(e);
    }

    internal void HighlightLinkedRow(int row)
    {
        if (!DesktopTheme.CustomColors || row < 0 || row >= Rows.Count) return;
        var prior = linkedRow;
        linkedRow = row;
        linkedAt = Environment.TickCount64;
        linkedTimer ??= MakeLinkedTimer();
        linkedTimer.Interval = MotionClock.Allowed ? 16 : LinkedRowHighlightMilliseconds;
        linkedTimer.Start();
        if (prior >= 0 && prior != row && prior < Rows.Count) InvalidateRow(prior);
        InvalidateRow(row);
    }

    private System.Windows.Forms.Timer MakeLinkedTimer()
    {
        var timer = new System.Windows.Forms.Timer();
        timer.Tick += (_, _) =>
        {
            var row = linkedRow;
            if (Environment.TickCount64 - linkedAt >= LinkedRowHighlightMilliseconds || !Visible ||
                TopLevelControl is Form { WindowState: FormWindowState.Minimized } || Form.ActiveForm != TopLevelControl)
            {
                linkedRow = -1;
                timer.Stop();
            }
            if (row >= 0 && row < Rows.Count) InvalidateRow(row);
        };
        return timer;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            changeTimer?.Dispose();
            linkedTimer?.Dispose();
            linkedScroll?.Dispose();
        }
        base.Dispose(disposing);
    }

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
        var resultChanged = changed.ContainsKey((e.RowIndex, e.ColumnIndex));
        if (e.CellStyle is not { } style) return;
        if (!ShowSelection)
        {
            style.SelectionBackColor = style.BackColor;
            style.SelectionForeColor = style.ForeColor;
        }
        if (!HoverOnly && e.RowIndex != linkedRow && !resultChanged) return;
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
            style.Alignment = title == "값" || metric
                ? DataGridViewContentAlignment.MiddleRight
                : GradeCell(e.RowIndex, e.ColumnIndex) || title == "판정"
                    ? DataGridViewContentAlignment.MiddleCenter
                    : double.TryParse(formatted, out _) || formatted == "—"
                        ? DataGridViewContentAlignment.MiddleRight
                        : DataGridViewContentAlignment.MiddleLeft;
        }
        var normal = style.BackColor.IsEmpty ? DefaultCellStyle.BackColor : style.BackColor;
        if (DesktopTheme.CustomColors && e.RowIndex == linkedRow)
        {
            var elapsed = Environment.TickCount64 - linkedAt;
            var pulse = MotionClock.Allowed ? .65 + .35 * Math.Sin(Math.PI * Math.Clamp(elapsed / (double)MotionClock.Normal, 0, 1)) : 1;
            style.BackColor = DesktopTheme.Blend(normal, DesktopTheme.AccentTint, pulse);
        }
        else if (DesktopTheme.CustomColors && resultChanged)
        {
            var elapsed = Environment.TickCount64 - changeStarted;
            var highlight = fadeChanges ? 1d - Math.Clamp(elapsed / (double)ChangeHighlightMilliseconds, 0d, 1d) : 1d;
            style.BackColor = DesktopTheme.Blend(normal, DesktopTheme.AccentTint, highlight);
        }
        else if (DesktopTheme.CustomColors && e.RowIndex == hoveredRow && normal == DesktopTheme.Surface)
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
        var scale = 1d;
        if (fadeChanges && changed.TryGetValue((e.RowIndex, e.ColumnIndex), out var oldGrade) &&
            DesktopTheme.GradeColor(oldGrade) is { } oldColor)
        {
            var progress = (Environment.TickCount64 - changeStarted) / (double)MotionClock.Normal;
            if (progress is >= 0 and < 1)
            {
                color = DesktopTheme.Blend(oldColor, color, MotionClock.Out.At(progress));
                scale += .12 * Math.Sin(Math.PI * progress);
            }
        }
        var width = Math.Min(e.CellBounds.Width - 4, (int)Math.Round((size.Width + DesktopTheme.Px(this, 16)) * scale));
        var height = Math.Min(e.CellBounds.Height - 4, (int)Math.Round((size.Height + DesktopTheme.Px(this, 4)) * scale));
        if (width > 0 && height > 0)
        {
            var left = e.CellStyle?.Alignment == DataGridViewContentAlignment.MiddleRight
                ? e.CellBounds.Right - width - DesktopTheme.Px(this, 4)
                : e.CellBounds.X + (e.CellBounds.Width - width) / 2;
            var chip = new Rectangle(left, e.CellBounds.Y + (e.CellBounds.Height - height) / 2, width, height);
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
