using Khcm.Calculations;
using Khcm.LegacyFiles;

namespace Khcm.Desktop;

internal sealed class FacilityPanel : UserControl
{
    private readonly DataGridView segments = InputGrid("소구간", "서비스수준");
    private readonly DataGridView periods = InputGrid("지속시간 (시간)", "도착 (승용차/시)", "통과용량 (승용차/시)");
    private readonly NumberInput lanes = new() { Minimum = 1, Maximum = 30, Value = 3, Width = 56 };
    private readonly NumberInput vehicle = new() { Minimum = 1, Maximum = 100, Value = 10, DecimalPlaces = 1, Width = 64 };
    private readonly Label segmentOutput = OutputLabel();
    private readonly Label queueOutput = OutputLabel();
    private bool loading;

    internal event EventHandler? ProjectChanged;

    public FacilityPanel()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(8), ColumnCount = 2, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 136));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var sketch = new AnalysisSketch("고속도로 종합분석", () => "", _ => null) { Dock = DockStyle.Fill };
        layout.Controls.Add(sketch, 0, 0);
        layout.SetColumnSpan(sketch, 2);
        layout.Controls.Add(CreateSegmentsPanel(), 0, 1);
        layout.Controls.Add(CreateQueuePanel(), 1, 1);
        Controls.Add(layout);
        var levels = new DataGridViewComboBoxColumn { HeaderText = "서비스수준", FlatStyle = FlatStyle.Flat };
        levels.Items.AddRange(["A", "B", "C", "D", "E", "F"]);
        segments.Columns.RemoveAt(1);
        segments.Columns.Add(levels);
        segments.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (segments.IsCurrentCellDirty && segments.CurrentCell is DataGridViewComboBoxCell)
                segments.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        foreach (var grid in new[] { segments, periods })
        {
            var output = grid == segments ? segmentOutput : queueOutput;
            grid.CellValueChanged += (_, _) => InputsChanged(output);
            grid.UserDeletedRow += (_, _) => InputsChanged(output);
        }
        lanes.ValueChanged += (_, _) => InputsChanged(queueOutput);
        vehicle.ValueChanged += (_, _) => InputsChanged(queueOutput);
    }

    private void InputsChanged(Label output)
    {
        output.Text = "";
        if (!loading) ProjectChanged?.Invoke(this, EventArgs.Empty);
    }

    private Control CreateSegmentsPanel()
    {
        var grid = segments;
        var output = segmentOutput;
        var calculate = new RoundedButton { Text = "종합 서비스수준 산정", AutoSize = true };
        calculate.Click += (_, _) =>
        {
            try
            {
                var segments = DataRows(grid).Select(row => new SegmentLevel(
                    Convert.ToString(row.Cells[0].Value) ?? "",
                    (Convert.ToString(row.Cells[1].Value) ?? "").Trim().ToUpperInvariant().Single())).ToArray();
                var result = FacilityAnalysis.AssessSegments(segments);
                output.Text = $"전체 {result.Level}  |  병목 {string.Join(", ", result.Bottlenecks)}";
            }
            catch (Exception)
            {
                output.Text = "각 소구간 이름과 A~F 등급을 입력하세요.";
            }
        };
        return Section("구간별 서비스수준 종합", grid, calculate, output);
    }

    private Control CreateQueuePanel()
    {
        var grid = periods;
        var output = queueOutput;
        var action = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        var calculate = new RoundedButton { Text = "대기행렬 산정", AutoSize = true };
        action.Controls.AddRange(new Control[]
        {
            new Label { Text = "대기 차로 수", AutoSize = true }, lanes,
            new Label { Text = "차량 유효 길이(m)", AutoSize = true }, vehicle, calculate,
        });
        calculate.Click += (_, _) =>
        {
            try
            {
                var periods = DataRows(grid).Select(row => new TrafficPeriod(
                    Value(row, 0), Value(row, 1), Value(row, 2))).ToArray();
                var result = FacilityAnalysis.AssessQueue(periods, (int)lanes.Value, vehicle.Value);
                var clearsAt = result.Points.LastOrDefault(point => point.ClearedAtHours.HasValue).ClearedAtHours;
                var cleared = result.Points[^1].Queue == 0 && clearsAt.HasValue
                    ? $"  |  대기행렬 해소 {ResultNumberFormat.Display(clearsAt.Value)}시간"
                    : "";
                output.Text = $"최대 {ResultNumberFormat.Display(result.PeakVehicles)}대  |  길이 {ResultNumberFormat.Display(result.PeakLengthKm * 1000)} m{cleared}";
            }
            catch (Exception)
            {
                output.Text = "구간별 시간, 도착 교통량과 통과용량을 확인하세요.";
            }
        };
        return Section("정체 대기행렬", grid, action, output);
    }

    internal void StartNew()
    {
        loading = true;
        try { ResetInputs(); }
        finally { loading = false; }
    }

    private void ResetInputs()
    {
        segments.Rows.Clear();
        periods.Rows.Clear();
        segmentOutput.Text = queueOutput.Text = "";
        lanes.Value = 3;
        vehicle.Value = 10;
    }

    internal void ValidateProject(FacilityProject project)
    {
        if (project.QueueLanes < lanes.Minimum || project.QueueLanes > lanes.Maximum ||
            project.VehicleLength < vehicle.Minimum || project.VehicleLength > vehicle.Maximum)
            throw new InvalidDataException("종합분석의 대기 차로 수나 차량 유효 길이를 확인하세요.");
        if (project.Segments is null || project.Periods is null ||
            project.Segments.Any(segment => char.ToUpperInvariant(segment.Level) is < 'A' or > 'F'))
            throw new InvalidDataException("종합분석의 소구간 서비스수준은 A~F로 지정하세요.");
    }

    internal void LoadProject(FacilityProject project)
    {
        ValidateProject(project);
        loading = true;
        try
        {
            ResetInputs();
            lanes.Value = project.QueueLanes;
            vehicle.Value = project.VehicleLength;
            foreach (var segment in project.Segments)
                segments.Rows.Add(DisplayText.WithoutLegacyBrand(segment.Name), char.ToUpperInvariant(segment.Level).ToString());
            foreach (var period in project.Periods)
                periods.Rows.Add(period.Hours, period.ArrivalRate, period.Capacity);
        }
        finally { loading = false; }
    }

    internal FacilityProject ReadProject()
    {
        segments.EndEdit();
        periods.EndEdit();
        var segmentInputs = DataRows(segments).Select(row => new SegmentLevel(
            DisplayText.WithoutLegacyBrand(Convert.ToString(row.Cells[0].Value)),
            (Convert.ToString(row.Cells[1].Value) ?? "").Trim().ToUpperInvariant().Single())).ToArray();
        var periodInputs = DataRows(periods).Select(row => new TrafficPeriod(
            Value(row, 0), Value(row, 1), Value(row, 2))).ToArray();
        return new FacilityProject(segmentInputs, periodInputs, (int)lanes.Value, vehicle.Value);
    }

    private static decimal Value(DataGridViewRow row, int index) =>
        decimal.Parse(Convert.ToString(row.Cells[index].Value) ?? "");

    private static IEnumerable<DataGridViewRow> DataRows(DataGridView grid) =>
        grid.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow);

    private static DataGridView InputGrid(params string[] columns)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill, RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True },
        };
        foreach (var column in columns)
        {
            grid.Columns.Add(column, column);
        }
        return grid;
    }

    private static Label OutputLabel() => new() { AutoSize = true, Padding = new Padding(4, 8, 4, 4) };

    private static Control Section(string text, Control grid, Control action, Control output)
    {
        var panel = new RoundedGroupBox { Text = text, Dock = DockStyle.Fill, Padding = new Padding(10) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(grid, 0, 0);
        layout.Controls.Add(action, 0, 1);
        layout.Controls.Add(output, 0, 2);
        panel.Controls.Add(layout);
        return panel;
    }
}
