using System.Collections;
using System.Globalization;
using KHCM2019.신호교차로;

namespace Khcm.Desktop;

internal sealed class AnalysisResultsView : UserControl
{
    private readonly TableLayoutPanel content = new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1,
        Padding = new Padding(8),
    };
    private readonly Panel scroll = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
    private readonly Font metricFont;
    internal event EventHandler? EditRequested;
    internal event EventHandler? CalculateRequested;

    internal AnalysisResultsView()
    {
        Dock = DockStyle.Fill;
        metricFont = new Font(Font.FontFamily, 15, FontStyle.Bold);
        scroll.Controls.Add(content);
        Controls.Add(scroll);
    }

    internal void ShowResult(object? data, object? input = null, bool calculating = false)
    {
        SuspendLayout();
        content.SuspendLayout();
        try
        {
            while (content.Controls.Count > 0) content.Controls[0].Dispose();
            content.RowStyles.Clear();
            content.RowCount = 0;
            if (data is null)
            {
                ShowInputState(input, calculating);
                return;
            }

            switch (data)
            {
                case 신호교차로데이터처리 signal:
                    Signal(signal);
                    break;
                default:
                    Other(data, data.GetType().Name.Replace("데이터처리", "", StringComparison.Ordinal));
                    break;
            }
        }
        finally
        {
            content.ResumeLayout();
            ResumeLayout();
            scroll.AutoScrollPosition = Point.Empty;
        }
    }

    private void ShowInputState(object? input, bool calculating)
    {
        var message = input is null ? "왼쪽에서 분석 유형을 선택한 뒤 ‘새 분석’ 또는 ‘파일 열기’를 누르세요."
            : calculating ? "분석을 계산하고 있습니다…" : "조건을 확인하거나 ‘분석 실행’을 눌러 결과를 확인하세요.";
        var introduction = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false,
        };
        introduction.Controls.Add(new Label
        {
            AutoSize = true, Text = message, Margin = new Padding(5, 2, 5, 10),
        });
        if (input is not null)
        {
            var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty, Enabled = !calculating };
            var edit = new RoundedButton { Text = "조건 편집", AutoSize = true };
            var run = new RoundedButton { Text = "분석 실행 (F5)", AutoSize = true };
            edit.Click += (_, _) => EditRequested?.Invoke(this, EventArgs.Empty);
            run.Click += (_, _) => CalculateRequested?.Invoke(this, EventArgs.Empty);
            actions.Controls.AddRange([edit, run]);
            introduction.Controls.Add(actions);
        }
        AddSection(input is null ? "분석을 시작하세요" : "입력값을 불러왔습니다", introduction);
        if (input is null) return;

        var rows = new (string Label, string Field)[]
        {
            ("교차로명", "v교차로명"), ("도로명", "v도로명"), ("가로명", "v가로명"),
            ("조사자", "v조사자명"), ("조사일자", "v조사일자"), ("분석자", "v분석자명"), ("분석일자", "v분석일자"),
            ("분석 시간대", "v분석시간대"),
        };
        Table("기본 정보", ["항목", "입력값"], rows.Select(row =>
        {
            var text = Convert.ToString(Value(input, row.Field), CultureInfo.CurrentCulture);
            if (row.Field is "v조사일자" or "v분석일자" && DateTime.TryParse(text, out var date))
                text = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (row.Field == "v분석시간대" && int.TryParse(text, out var hour) && hour is >= 0 and < 24)
                text = $"{hour:00}:00~{(hour + 1) % 24:00}:00";
            return new object?[] { row.Label, DisplayText.WithoutLegacyBrand(text) };
        }).Where(row => row[1] is string value && !string.IsNullOrWhiteSpace(value)));
    }

    private void Signal(신호교차로데이터처리 signal)
    {
        var indices = Enumerable.Range(0, signal.v접근로활성.Length).Where(index => signal.v접근로활성[index]).ToArray();
        AddSummary([("전체 교통량 (대/시)", indices.Sum(ApproachVolume)), ("평균 제어지체 (초/대)", signal.v교차로평균제어지체),
            ("서비스수준", signal.v교차로서비스수준)]);
        Table("접근로별 결과", ["접근로", "교통량 (대/시)", "평균 제어지체 (초/대)", "서비스수준"], indices.Select(index =>
        {
            var result = signal.접근로결과[index];
            return new object?[] { SignalTopology.Directions[index], ApproachVolume(index),
                result.v접근로평균제어지체, result.v접근로서비스수준 };
        }));
        var laneGroups = indices.SelectMany(index =>
        {
            var result = signal.접근로결과[index];
            return Enumerable.Range(1, 3).Where(slot => Value(result, $"v접근로구분{slot}") is string { Length: > 0 })
                .Select(slot => new object?[] { SignalTopology.Directions[index], Value(result, $"v접근로구분{slot}"),
                    Value(result, $"v차로군교통량{slot}"), Value(result, $"v포화교통량{slot}"), Value(result, $"v차로군용량{slot}"),
                    Value(result, $"v차로군포화도{slot}"), Value(result, $"v차로군차량당평균제어지체{slot}"),
                    Value(result, $"v차로군서비스수준{slot}") });
        });
        Table("일반차량 차로군별 결과", ["접근로", "차로군", "보정교통량 (pcph)", "포화교통량", "용량", "포화도", "평균 제어지체 (초/대)", "서비스수준"], laneGroups);
        Table("중앙버스 접근로별 결과", ["접근로", "버스 교통량 (대/시)", "평균 제어지체 (초/대)", "서비스수준"],
            indices.Where(index => BusVolume(index) > 0).Select(index =>
            {
                var result = signal.접근로결과[index];
                return new object?[] { SignalTopology.Directions[index], BusVolume(index),
                    result.v접근로버스평균제어지체, result.v접근로버스서비스수준 };
            }));

        decimal ApproachVolume(int index)
        {
            var approach = signal.접근로[index];
            return approach.v좌회전교통량 + approach.v직진교통량 + approach.v우회전교통량 + approach.v유턴교통량 + BusVolume(index);
        }

        decimal BusVolume(int index) =>
            signal.접근로[index].v중앙버스전용좌회전교통량 + signal.접근로[index].v중앙버스전용직진교통량;
    }

    private void Other(object data, string module)
    {
        var modeField = AnalysisInputOptions.ModeField(module);
        var mode = modeField is null ? "" : Convert.ToString(Value(data, modeField)) ?? "";
        switch (module)
        {
            case "비신호교차로":
                var stopped = mode == "양방향정지 비신호교차로";
                string[] turns = ["LT", "TH", "RT"];
                decimal TurnVolume(string direction, string turn) =>
                    Number(data, $"v{direction}_{turn}_소형교통량") + Number(data, $"v{direction}_{turn}_대형교통량");
                decimal ApproachVolume(string direction) => turns.Sum(turn => TurnVolume(direction, turn));
                AddSummary([("전체 교통량 (대/시)", ActiveDirections(data).Sum(ApproachVolume)),
                    stopped ? ("교차로 지체 (초/대)", Value(data, "v교차로지체")) : ("상충횟수 (회/시)", Value(data, "v상충횟수")),
                    ("서비스수준", Value(data, "v서비스수준"))]);
                if (stopped)
                {
                    Directions(data, ["접근로", "교통량 (대/시)", "운영지체 (초/대)", "서비스수준"],
                        ApproachVolume, ["접근로운영지체", "접근로서비스수준"]);
                    Table("이동류별 결과", ["접근로", "이동류", "교통량 (대/시)", "운영지체 (초/대)", "서비스수준"],
                        ActiveDirections(data).SelectMany(direction => turns.Select(turn => new object?[]
                        {
                            direction, turn, TurnVolume(direction, turn),
                            Value(data, $"v{direction}_{turn}_차로군운영지체"), Value(data, $"v{direction}_{turn}_차로군서비스수준"),
                        })));
                }
                else
                    Table("접근로별 교통량", ["접근로", "전체 (대/시)", "좌회전 (대/시)", "직진 (대/시)", "우회전 (대/시)"],
                        ActiveDirections(data).Select(direction => new object?[] { direction, ApproachVolume(direction),
                            TurnVolume(direction, "LT"), TurnVolume(direction, "TH"), TurnVolume(direction, "RT") }));
                break;
            case "회전교차로":
                var active = ActiveDirections(data).ToArray();
                decimal EntryVolume(string source) => active.Sum(destination => Number(data, $"v{source}_{destination}"));
                AddSummary([("전체 교통량 (대/시)", active.Sum(EntryVolume)), ("교차로 지체 (초/대)", Value(data, "v교차로지체")),
                    ("서비스수준", Value(data, "v서비스수준"))]);
                Directions(data, ["접근로", "진입교통량 (대/시)", "진입용량 (pcph)", "교통량/용량", "평균지체 (초/대)", "서비스수준"],
                    EntryVolume, ["진입용량Pcph", "교통량대용량비", "접근로평균지체", "접근로서비스수준"]);
                break;
            case "고속도로기본구간":
                Summary(data, [("교통량 (대/시)", "v교통량vph"), ("밀도", "v밀도"), ("용량", "v용량"),
                    ("교통량/용량", "v교통량대용량비"), ("서비스수준", "v서비스수준")]);
                break;
            case "고속도로엇갈림구간":
                var rampsOnly = mode == "연결로-연결로";
                var weavingVolume = Number(data, "v유입교통량vph") + Number(data, "v유입유출교통량vph")
                    + Number(data, rampsOnly ? "v유출교통량vph" : "v본선교통량vph");
                AddSummary([("구간 교통량 (대/시)", weavingVolume), ("평균밀도", Value(data, "v엇갈림구간평균밀도")),
                    ("평균속도 (km/h)", Value(data, rampsOnly ? "v공간평균속도" : "v엇갈림구간평균속도")),
                    ("서비스수준", Value(data, "v서비스수준"))]);
                break;
            case "고속도로연결로접속부":
                Summary(data, [("본선 교통량 (대/시)", "v본선교통량_vph"), ("연결로 교통량 (대/시)", "v연결로접속부교통량vph"),
                    ("영향권 평균밀도", "v영향권평균밀도"), ("용량 점검", "v용량확인"), ("서비스수준", "v서비스수준")]);
                break;
            case "다차로도로":
                Summary(data, [("평균 통행속도 (km/h)", "v전체구간평균통행속도"), ("전체 서비스수준", "v전체구간서비스수준")]);
                ArrayTable(data, "소구간별 결과", "구간", "v소구간수", [
                    ("교통량 (대/시)", "v구간교통량"), ("평균 통행속도 (km/h)", "v구간별평균통행속도"), ("서비스수준", "v구간별서비스수준")]);
                break;
            case "도시및교외간선도로":
                Summary(data, [("전체 길이 (km)", "v구간길이합계"), ("통행속도 (km/h)", "v전체구간통행속도"),
                    ("전체 서비스수준", "v전체구간서비스수준")]);
                if (Value(data, "m구간데이터_lt") is IList segments)
                    Table("소구간별 결과", ["구간", "길이 (km)", "통행속도 (km/h)", "서비스수준"],
                        segments.Cast<object>().Select(segment => new[] { Value(segment, "v구간코드"), Value(segment, "v구간길이"),
                            Value(segment, "v구간평균통행속도"), Value(segment, "v구간서비스수준") }));
                break;
            case "연결로일반도로접속부":
                Summary(data, [("기종점 전체 교통량 (대/시)", "v전체기종점교통량"), ("결합부 지체 (초/대)", "v연결로일반도로결합부지체"),
                    ("결합부 서비스수준", "v연결로일반도로결합부서비스수준")]);
                Table("기종점별 결과", ["기종점", "교통량 (대/시)", "평균 제어지체 (초/대)", "서비스수준"],
                    "ABCDEFGHIJKLMN".Select(id => new[] { id.ToString(), Value(data, $"v{id}_교통량"),
                        Value(data, $"v{id}_평균제어지체"), Value(data, $"v{id}_서비스수준") }));
                break;
            case "이차로도로":
                Summary(data, mode == "2+1차로도로 분석"
                    ? [("양방향 교통량 (대/시)", "v2양방향첨두시간교통량"), ("총지체율 (%)", "v221차로도로전체구간총지체율"),
                        ("평균 통행속도 (km/h)", "v221차로도로전체구간통행속도"), ("총지체율 서비스수준", "v221차로도로총지체율서비스수준"),
                        ("속도 서비스수준", "v221차로도로평균통행속도서비스수준")]
                    : [("양방향 교통량 (대/시)", "v양방향첨두시간교통량"), ("총지체율 (%)", "v총지체율_전체구간"),
                        ("평균 통행속도 (km/h)", "v평균통행속도_전체구간"), ("총지체율 서비스수준", "v총지체율서비스수준"),
                        ("속도 서비스수준", "v평균통행속도서비스수준")]);
                break;
            case "보행자시설":
                Summary(data, mode switch
                {
                    "대기공간" => [("최대 관측 보행자 수", "v대기공간_최대관측보행자수"), ("1인당 점유공간 (m²/인)", "v대기공간_보행자점유공간"),
                        ("서비스수준", "v서비스수준")],
                    "계단" => [("첨두 15분 보행자 수", "v계단_첨두15분보행자교통량"), ("첨두 보행교통류율", "v계단_첨두보행교통류율"),
                        ("서비스수준", "v서비스수준")],
                    "신호횡단보도" when Equals(Value(data, "v신호_분석유형"), "평균보행자지체") =>
                        [("평균 보행자 지체 (초/인)", "v신호_평균보행자지체"), ("서비스수준", "v서비스수준")],
                    "신호횡단보도" => [("진입 보행자 수 (15분)", "v신호_첨두15분횡단보행자수_진입"),
                        ("진출 보행자 수 (15분)", "v신호_첨두15분횡단보행자수_진출"),
                        ("1인당 횡단보도 점유공간 (m²/인)", "v신호_보행자당횡단보도점유공간"), ("서비스수준", "v서비스수준")],
                    _ => [("첨두 15분 보행자 수", "v보행자_첨두15분보행자교통량"), ("첨두 보행교통류율", "v보행자_첨두보행교통류율"),
                        ("유효 보도폭 (m)", "v보행자_보행자도로유효보도폭"), ("서비스수준", "v서비스수준")],
                });
                break;
            case "대중교통":
                if (mode == "운행시격 및 운행시간 산정")
                    Summary(data, [("평균 운행시격 (분)", "v운행_버스평균운행시격"), ("일 운행시간 (시간)", "v운행_버스일운행시간"),
                        ("운행시격 서비스수준", "v운행_운행시격서비스수준"), ("운행시간 서비스수준", "v운행_운행시간서비스수준")]);
                else
                {
                    var columns = new List<(string, string)> { ("승차 인원", "v승차승객_인"), ("하차 인원", "v하차승객_인"),
                        ("정차시간 (초)", "v정차시간") };
                    if (mode != "정차시간 및 차내용량 산정") columns.Add(("정차면 용량 (대/시)", "v버스정차면용량"));
                    if (mode is "버스정류장 용량 산정" or "버스승객 용량 산정") columns.Add(("정류장 용량 (대/시)", "v버스정류장용량"));
                    if (mode == "버스승객 용량 산정") columns.Add(("승객 용량 (인/시)", "v버스승객용량"));
                    if (mode == "정차시간 및 차내용량 산정")
                    {
                        var seated = Equals(Value(data, "v버스유형"), "좌석형 버스");
                        columns.Add(seated ? ("좌석당 승객 수 (인/석)", "v좌석형버스_좌석당승객수")
                            : ("1인당 점유면적 (m²/인)", "v입석형버스_차내승객1인당점유면적"));
                        columns.Add(("서비스수준", seated ? "v좌석형버스_서비스수준" : "v입석형버스_서비스수준"));
                    }
                    ArrayTable(data, "정류장별 결과", "정류장", "v정류장수", columns.ToArray());
                }
                break;
            case "자전거도로":
                Summary(data, mode switch
                {
                    "노상자전거도로 - 양방통행" => [("양방향 교통량", "v양방통행_양방향첨두자전거교통량"),
                        ("상향 상충횟수", "v양방통행_상향자전거상충횟수"), ("하향 상충횟수", "v양방통행_하향자전거상충횟수"),
                        ("상향 서비스수준", "v양방통행_상향서비스수준"), ("하향 서비스수준", "v양방통행_하향서비스수준")],
                    "자전거보행자겸용도로" => [("자전거 첨두 교통량", "v보행자_자전거첨두교통량"),
                        ("상향 상충횟수", "v보행자_상향상충횟수"), ("하향 상충횟수", "v보행자_하향상충횟수"),
                        ("상향 서비스수준", "v보행자_상향서비스수준"), ("하향 서비스수준", "v보행자_하향서비스수준")],
                    "도시가로상자전거도로" => [("평균 통행속도 (km/h)", "v도시가로상_평균통행속도"), ("서비스수준", "v서비스수준")],
                    "노상자전거도로 - 신호교차로" => [("첨두 교통량", "v신호교차로_첨두자전거교통량"), ("자전거도로 용량", "v신호교차로_자전거도로용량"),
                        ("교차로 정지지체", "v신호교차로_교차로정지지체"), ("서비스수준", "v서비스수준")],
                    "노상자전거도로 - 일방통행" => [("첨두 교통량", "v일방통행_일방향첨두자전거교통량"),
                        ("자전거 상충횟수", "v일방통행_자전거상충횟수"), ("서비스수준", "v서비스수준")],
                    _ => [("첨두 교통량", "v기본구간_첨두자전거교통량"), ("자전거 상충횟수", "v기본구간_자전거상충횟수"), ("서비스수준", "v서비스수준")],
                });
                if (mode == "도시가로상자전거도로")
                    ArrayTable(data, "신호교차로별 결과", "교차로", "v도시가로상_신호교차로수", [
                        ("첨두 교통량", "v도시가로상_신호교차로_첨두자전거교통량"),
                        ("자전거도로 용량", "v도시가로상_자전거도로용량"), ("정지지체", "v도시가로상_교차로정지지체")]);
                break;
        }
    }

    private void Directions(object data, string[] headers, Func<string, decimal> volume, string[] fields) =>
        Table("접근로별 결과", headers, ActiveDirections(data).Select(direction =>
            new object?[] { direction, volume(direction) }.Concat(fields.Select(field => Value(data, $"v{direction}_{field}"))).ToArray()));

    private static IEnumerable<string> ActiveDirections(object data) =>
        SignalTopology.Directions.Where(direction => Value(data, $"vd{direction}_접근로활성") is true);

    private void ArrayTable(object data, string title, string rowLabel, string countKey, (string Label, string Field)[] columns)
    {
        var arrays = columns.Select(column => Value(data, column.Field) as IList).ToArray();
        var count = Math.Clamp(Convert.ToInt32(Value(data, countKey), CultureInfo.CurrentCulture), 0, 100);
        Table(title, [rowLabel, .. columns.Select(column => column.Label)],
            Enumerable.Range(0, count).Select(index => new object?[] { index + 1 }
                .Concat(arrays.Select(values => values is not null && index < values.Count ? values[index] : null)).ToArray()));
    }

    private void Summary(object data, (string Label, string Field)[] metrics) =>
        AddSummary(metrics.Select(metric => (metric.Label, Value(data, metric.Field))).ToArray());

    private void AddSummary((string Label, object? Value)[] metrics)
    {
        var cards = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = metrics.Length, RowCount = 1 };
        for (var index = 0; index < metrics.Length; index++)
        {
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / metrics.Length));
            var metric = metrics[index];
            var group = new RoundedGroupBox { Text = metric.Label, Dock = DockStyle.Fill, Height = 67, Padding = new Padding(8), ForeColor = Color.FromArgb(34, 71, 106) };
            group.Controls.Add(new Label { Text = Show(metric.Value), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                Font = metricFont, ForeColor = Color.FromArgb(30, 54, 76) });
            cards.Controls.Add(group, index, 0);
        }
        AddSection("분석 요약", cards);
    }

    private void Table(string title, string[] headers, IEnumerable<object?[]> values)
    {
        var rows = values.ToArray();
        if (rows.Length == 0) return;
        var grid = new DataGridView
        {
            Dock = DockStyle.Top, ScrollBars = ScrollBars.None,
            ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
            DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True, Padding = new Padding(3, 2, 3, 2) },
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize, BackgroundColor = Color.White, EnableHeadersVisualStyles = false,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(229, 238, 246), WrapMode = DataGridViewTriState.True },
        };
        foreach (var header in headers)
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = header, HeaderText = header, SortMode = DataGridViewColumnSortMode.NotSortable });
        foreach (var row in rows)
            grid.Rows.Add(row.Select(value => (object)Show(value)).ToArray());
        var fitPending = false;
        grid.ColumnHeadersHeightChanged += (_, _) => QueueFit();
        grid.RowHeightChanged += (_, _) => QueueFit();
        grid.HandleCreated += (_, _) => QueueFit();
        FitRows();
        grid.ClearSelection();
        AddSection(title, grid);

        void QueueFit()
        {
            if (fitPending || !grid.IsHandleCreated) return;
            fitPending = true;
            grid.BeginInvoke(() =>
            {
                fitPending = false;
                if (!grid.IsDisposed) FitRows();
            });
        }

        void FitRows()
        {
            var height = grid.ColumnHeadersHeight + grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) +
                2 * SystemInformation.BorderSize.Height + 2;
            if (grid.Height != height) grid.Height = height;
        }
    }

    private void AddSection(string heading, Control control)
    {
        var label = new Label { Text = heading, Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(5, 5, 0, 5),
            ForeColor = Color.FromArgb(34, 71, 106) };
        content.Controls.Add(label, 0, content.RowCount++);
        content.Controls.Add(control, 0, content.RowCount++);
    }

    private static object? Value(object data, string field) => data.GetType().GetField(field)?.GetValue(data);
    private static decimal Number(object data, string field) => Convert.ToDecimal(Value(data, field), CultureInfo.CurrentCulture);

    protected override void Dispose(bool disposing)
    {
        if (disposing) metricFont.Dispose();
        base.Dispose(disposing);
    }

    private static string Show(object? value) => value switch
    {
        null or "" => "—",
        _ => ResultNumberFormat.Display(value),
    };
}
