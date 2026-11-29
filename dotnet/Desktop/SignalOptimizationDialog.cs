using KHCM2019.신호교차로;

namespace Khcm.Desktop;

internal sealed class SignalOptimizationDialog : Form
{
    private readonly 신호교차로데이터처리 input;
    private readonly NumberInput minimum = new() { Minimum = 1, Maximum = 9999, DecimalPlaces = 1, Width = 76 };
    private readonly NumberInput maximum = new() { Minimum = 1, Maximum = 9999, DecimalPlaces = 1, Width = 76 };
    private readonly NumberInput step = new() { Minimum = 1, Maximum = 120, Value = 5, Width = 55 };
    private readonly RoundedButton run = new() { Text = "최적화 실행", AutoSize = true };
    private readonly RoundedButton apply = new() { Text = "신호 현시 적용", AutoSize = true, Enabled = false };
    private readonly RoundedButton close = new() { Text = "닫기", AutoSize = true };
    private readonly Label status = new() { Dock = DockStyle.Fill, AutoSize = true };
    private readonly DataGridView phases = Grid();
    private readonly DataGridView comparison = Grid();
    private CancellationTokenSource? search;

    internal SignalTimingOptimizer.SearchResult? Result { get; private set; }

    internal SignalOptimizationDialog(신호교차로데이터처리 input)
    {
        this.input = input;
        var count = SignalTimingOptimizer.PhaseCount(input);
        Text = "신호 최적화";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(810, 510);
        MinimumSize = new Size(650, 470);
        minimum.Value = Math.Clamp(Math.Min(input.v주기, 90), minimum.Minimum, minimum.Maximum);
        maximum.Value = Math.Clamp(Math.Max(input.v주기, 180), maximum.Minimum, maximum.Maximum);

        var schedule = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        schedule.Controls.AddRange([LabelFor("최소 주기 (초)", minimum), minimum, LabelFor("최대 주기 (초)", maximum), maximum,
            LabelFor("주기 간격 (초)", step), step, run]);
        var explanation = new Label { Text = "현시 구성과 황색·전적색을 유지하며 교차로 평균 제어지체가 낮은 조합을 탐색합니다.", AutoSize = true, Margin = new Padding(3, 2, 3, 10) };
        foreach (var heading in new[] { "현시", "현재 녹색 (초)", "탐색 최소 녹색 (초)", "황색 (초)", "전적색 (초)", "탐색안 녹색 (초)" })
            phases.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = heading, ReadOnly = phases.Columns.Count != 2, SortMode = DataGridViewColumnSortMode.NotSortable,
            });
        phases.Columns[2].DefaultCellStyle.BackColor = Color.FromArgb(237, 246, 254);
        for (var index = 0; index < count; index++)
        {
            var floor = input.v최소녹색시간[index];
            if (floor <= 0) floor = Math.Clamp(input.v녹색시간[index], 1, 5);
            phases.Rows.Add(index + 1, input.v녹색시간[index], floor, input.v황색시간[index], input.vAllRed[index], "—");
        }
        comparison.ReadOnly = true;
        foreach (var heading in new[] { "비교 항목", "현재", "탐색안" })
            comparison.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = heading, SortMode = DataGridViewColumnSortMode.NotSortable });
        comparison.Columns[0].FillWeight = 170;
        comparison.Rows.Add("주기 (초)", input.v주기, "—");
        comparison.Rows.Add("평균 제어지체 (초/대)", "—", "—");
        comparison.Rows.Add("서비스수준", "—", "—");
        status.Text = "탐색 최소 녹색시간을 확인한 뒤 최적화를 실행하세요.";

        var commands = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        commands.Controls.AddRange([close, apply]);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 1, RowCount = 6 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 107));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(schedule, 0, 0);
        layout.Controls.Add(explanation, 0, 1);
        layout.Controls.Add(phases, 0, 2);
        layout.Controls.Add(comparison, 0, 3);
        layout.Controls.Add(status, 0, 4);
        layout.Controls.Add(commands, 0, 5);
        Controls.Add(layout);

        run.Click += async (_, _) => await RunAsync();
        apply.Click += (_, _) => DialogResult = DialogResult.OK;
        close.Click += (_, _) =>
        {
            if (search is not null) CancelSearch();
            else DialogResult = DialogResult.Cancel;
        };
        FormClosing += (_, args) =>
        {
            if (search is null) return;
            CancelSearch();
            args.Cancel = true;
        };
        CancelButton = close;
        minimum.ValueChanged += (_, _) => InvalidateResult();
        maximum.ValueChanged += (_, _) => InvalidateResult();
        step.ValueChanged += (_, _) => InvalidateResult();
        phases.CellBeginEdit += (_, args) =>
        {
            if (args.ColumnIndex == 2) InvalidateResult();
        };
    }

    private static Label LabelFor(string text, Control input)
    {
        input.AccessibleName = text;
        return new Label { Text = text, AutoSize = true, Margin = new Padding(6, 7, 2, 3) };
    }

    private static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, RowHeadersVisible = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, MultiSelect = false,
        BackgroundColor = SystemColors.Window,
    };

    private async Task RunAsync()
    {
        if (!phases.EndEdit() || search is not null) return;
        InvalidateResult();
        var floors = new decimal[phases.Rows.Count];
        for (var index = 0; index < floors.Length; index++)
        {
            var cell = phases.Rows[index].Cells[2];
            if (ApproachQuickInputs.TryReadNonnegative(Convert.ToString(cell.Value), out floors[index]) &&
                floors[index] > 0 && floors[index] >= input.v최소녹색시간[index]) continue;
            phases.CurrentCell = cell;
            status.Text = $"{index + 1}현시의 탐색 최소 녹색시간을 확인하세요.";
            return;
        }

        var min = minimum.Value;
        var max = maximum.Value;
        var interval = (int)step.Value;
        using var source = new CancellationTokenSource();
        search = source;
        run.Enabled = minimum.Enabled = maximum.Enabled = step.Enabled = phases.Enabled = false;
        close.Text = "탐색 취소";
        status.Text = "주기와 녹색시간 조합을 계산하고 있습니다…";
        try
        {
            var result = await Task.Run(() => SignalTimingOptimizer.Search(input, min, max, interval, floors, source.Token), source.Token);
            source.Token.ThrowIfCancellationRequested();
            Result = result;
            ShowComparison(result);
        }
        catch (OperationCanceledException)
        {
            status.Text = "탐색을 취소했습니다.";
        }
        catch (Exception error)
        {
            status.Text = DisplayText.WithoutLegacyBrand(error.Message);
        }
        finally
        {
            search = null;
            run.Enabled = minimum.Enabled = maximum.Enabled = step.Enabled = phases.Enabled = true;
            close.Text = "닫기";
            close.Enabled = true;
        }
    }

    private void ShowComparison(SignalTimingOptimizer.SearchResult result)
    {
        var current = result.Current;
        var candidate = result.Candidate;
        for (var index = 0; index < candidate.Green.Length; index++)
            phases.Rows[index].Cells[5].Value = candidate.Green[index].ToString("0.##");
        comparison.Rows[0].Cells[2].Value = candidate.Cycle.ToString("0.##");
        comparison.Rows[1].Cells[1].Value = ResultNumberFormat.Display(current.Results.v교차로평균제어지체);
        comparison.Rows[1].Cells[2].Value = ResultNumberFormat.Display(candidate.Results.v교차로평균제어지체);
        comparison.Rows[2].Cells[1].Value = current.Results.v교차로서비스수준;
        comparison.Rows[2].Cells[2].Value = candidate.Results.v교차로서비스수준;
        apply.Enabled = candidate.Cycle != current.Cycle || !candidate.Green.SequenceEqual(current.Green);
        var difference = candidate.Results.v교차로평균제어지체 - current.Results.v교차로평균제어지체;
        var amount = Math.Abs(difference) < 0.1m ? "0.1초/대 미만" : $"{ResultNumberFormat.Display(Math.Abs(difference))}초/대";
        var outcome = difference < 0 ? $"평균 지체 {amount} 감소"
            : difference > 0 ? $"평균 지체 {amount} 증가" : "평균 지체 변화 없음";
        if (!apply.Enabled) outcome = "현재 신호안과 동일";
        status.Text = $"{outcome} · 비교 {result.Evaluated}개 안 · 계산 제외 {result.Rejected}개";
    }

    private void CancelSearch()
    {
        search?.Cancel();
        close.Enabled = false;
        status.Text = "탐색 취소 중…";
    }

    private void InvalidateResult()
    {
        if (Result is null) return;
        Result = null;
        apply.Enabled = false;
        foreach (DataGridViewRow row in phases.Rows) row.Cells[5].Value = "—";
        foreach (DataGridViewRow row in comparison.Rows) row.Cells[2].Value = "—";
        status.Text = "변경한 조건으로 다시 최적화를 실행하세요.";
    }
}
