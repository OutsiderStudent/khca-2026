using System.Globalization;
using KHCM2019.신호교차로;

namespace Khcm.Desktop;

internal sealed class SignalPhaseTiming : FlowLayoutPanel
{
    private static readonly string[] Labels = ["녹색", "황색", "전적색", "최소 녹색"];
    private readonly ComboBox phase = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 90 };
    private readonly NumberInput phaseCount = new() { Minimum = 1, Width = 62 };
    private readonly Label summary = new() { AutoSize = true, Margin = new Padding(10, 24, 3, 3) };
    private readonly TextBox[] inputs = new TextBox[Labels.Length];
    private readonly string[][] times;
    private readonly bool[] used;
    private bool loading;

    internal event Action<int>? PhaseChanged;
    internal event EventHandler? TimingChanged;

    internal readonly record struct Duration(bool Enabled, decimal Green, decimal Amber, decimal Red, decimal Minimum)
    {
        internal decimal Total => Green + Amber + Red;
    }

    internal SignalPhaseTiming(신호교차로데이터처리 signal)
    {
        Dock = DockStyle.Fill;
        AutoSize = true;
        Padding = new Padding(4, 3, 4, 3);
        used = signal.v현시수활성.Take(7).ToArray();
        times = Enumerable.Range(0, used.Length).Select(index => new[]
        {
            signal.v녹색시간[index], signal.v황색시간[index], signal.vAllRed[index], signal.v최소녹색시간[index],
        }.Select(value => value.ToString(CultureInfo.CurrentCulture)).ToArray()).ToArray();
        phaseCount.Maximum = used.Length;
        phaseCount.Value = Math.Max(1, used.Count(value => value));
        Controls.Add(LabeledInput("사용 현시 수", phaseCount));
        phase.Items.AddRange(Enumerable.Range(1, used.Length).Select(index => (object)$"{index}현시").ToArray());
        Controls.Add(LabeledInput("편집할 현시", phase));
        for (var field = 0; field < inputs.Length; field++)
        {
            var index = field;
            var input = inputs[index] = new TextBox { Width = 76, TextAlign = HorizontalAlignment.Right };
            input.TextChanged += (_, _) =>
            {
                if (loading) return;
                times[phase.SelectedIndex][index] = input.Text;
                UpdateSummary();
                TimingChanged?.Invoke(this, EventArgs.Empty);
            };
            Controls.Add(LabeledInput(Labels[index] + " (초)", input));
        }
        Controls.Add(summary);
        phaseCount.ValueChanged += (_, _) =>
        {
            var count = (int)phaseCount.Value;
            for (var index = 0; index < used.Length; index++) used[index] = index < count;
            if (phase.SelectedIndex >= count) phase.SelectedIndex = count - 1;
            UpdateSummary();
            TimingChanged?.Invoke(this, EventArgs.Empty);
        };
        phase.SelectedIndexChanged += (_, _) => LoadPhase();
        phase.SelectedIndex = Math.Max(0, Array.IndexOf(used, true));
    }

    internal int SelectedIndex => phase.SelectedIndex;
    internal bool IsUsed(int index) => used[index];
    internal void SelectPhase(int index) => phase.SelectedIndex = index;
    internal string PreviewTime(int phaseIndex, int field) =>
        ApproachQuickInputs.TryReadNonnegative(times[phaseIndex][field], out var time) ? time.ToString("0.##") : "–";

    private static Control LabeledInput(string title, Control input)
    {
        var field = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, RowCount = 2, Margin = new Padding(2, 0, 4, 0) };
        field.Controls.Add(new Label { Text = title, AutoSize = true }, 0, 0);
        input.AccessibleName = title;
        field.Controls.Add(input, 0, 1);
        return field;
    }

    private void LoadPhase()
    {
        var index = phase.SelectedIndex;
        if (index < 0) return;
        loading = true;
        for (var field = 0; field < inputs.Length; field++)
            inputs[field].Text = times[index][field];
        loading = false;
        UpdateSummary();
        PhaseChanged?.Invoke(index);
    }

    private void UpdateSummary()
    {
        decimal cycle = 0;
        for (var index = 0; index < used.Length; index++)
        {
            if (!used[index]) continue;
            for (var field = 0; field < 3; field++)
            {
                if (!ApproachQuickInputs.TryReadNonnegative(times[index][field], out var duration) ||
                    duration > decimal.MaxValue - cycle)
                {
                    summary.Text = "전체 주기 —";
                    return;
                }
                cycle += duration;
            }
        }
        summary.Text = $"사용 {used.Count(value => value)}현시 · 전체 주기 {cycle:0.##}초";
    }

    internal Duration[] ReadDurations()
    {
        var durations = new Duration[used.Length];
        decimal cycle = 0;
        var values = new decimal[Labels.Length];
        for (var index = 0; index < used.Length; index++)
        {
            for (var field = 0; field < values.Length; field++)
            {
                if (!ApproachQuickInputs.TryReadNonnegative(times[index][field], out values[field]))
                {
                    phase.SelectedIndex = index;
                    inputs[field].Focus();
                    throw new InvalidDataException($"{index + 1}현시의 {Labels[field]} 시간에 0 이상의 숫자를 입력하세요.");
                }
                if (used[index] && field < 3)
                {
                    if (values[field] > decimal.MaxValue - cycle)
                        throw new InvalidDataException("전체 신호 주기를 확인하세요.");
                    cycle += values[field];
                }
            }
            durations[index] = new Duration(used[index], values[0], values[1], values[2], values[3]);
        }
        return durations;
    }
}
