using KHCM2019.신호교차로;

namespace Khcm.Desktop;

internal sealed class SignalLayoutEditor : UserControl
{
    private readonly 신호교차로데이터처리 signal;
    private readonly ApproachPlan approaches;
    private readonly SignalPhaseTiming timing;
    private readonly PhaseMovementPlan phases;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage phaseTab = new("현시 시간·이동");

    internal SignalLayoutEditor(신호교차로데이터처리 signal)
    {
        this.signal = signal;
        approaches = new ApproachPlan(signal) { Dock = DockStyle.Fill };
        phases = new PhaseMovementPlan(GeneralMatrices(signal), BusMatrices(signal), approaches.IsActive, approaches.IsLeftTurn) { Dock = DockStyle.Fill };
        timing = new SignalPhaseTiming(signal);
        timing.PhaseChanged += phases.SelectPhase;
        phases.SelectPhase(timing.SelectedIndex);
        approaches.TopologyChanged += (_, _) => phases.RefreshTopology();
        var laneTab = new TabPage("접근로·차로 설정");
        laneTab.Controls.Add(approaches);
        tabs.TabPages.Add(laneTab);
        approaches.LaneValidationFailed += (_, _) => tabs.SelectedTab = laneTab;
        var inputTab = new TabPage("교통량·기타 입력");
        inputTab.Controls.Add(approaches.InputsView);
        tabs.TabPages.Add(inputTab);
        approaches.InputValidationFailed += (_, _) => tabs.SelectedTab = inputTab;

        var phaseLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        phaseLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        phaseLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 91));
        phaseLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        phaseLayout.Controls.Add(timing, 0, 0);
        phaseLayout.Controls.Add(new SignalPhaseOverview(timing, phases) { Margin = Padding.Empty }, 0, 1);
        phaseLayout.Controls.Add(phases, 0, 2);
        phaseTab.Controls.Add(phaseLayout);
        tabs.TabPages.Add(phaseTab);
        Controls.Add(tabs);
    }

    internal static bool Handles(object owner, string field) =>
        owner is 접근로데이터
            ? field is "v접근로전체차로수" or "v차로활성" or "v차로유형" or "v우회전도류화여부" or "v감속차로길이" or "v가속차로길이"
            : owner is 신호교차로데이터처리 &&
              (field is "접근로" or "v접근로활성" or "v현시수" or "v현시수활성" or "v주기" or
                   "v녹색시간" or "v황색시간" or "vAllRed" or "v최소녹색시간" ||
               field.StartsWith("v일반현시", StringComparison.Ordinal) ||
               field.StartsWith("v버스현시", StringComparison.Ordinal));

    internal void Apply()
    {
        SignalPhaseTiming.Duration[] durations;
        try { durations = timing.ReadDurations(); }
        catch (InvalidDataException)
        {
            tabs.SelectedTab = phaseTab;
            throw;
        }
        if (!durations.Any(item => item.Enabled && item.Green > 0))
        {
            tabs.SelectedTab = phaseTab;
            throw new InvalidDataException("현시 사용 여부와 신호 시간을 확인하세요.");
        }

        var phaseCount = durations.Count(item => item.Enabled);
        if (durations.Take(phaseCount).Any(item => !item.Enabled))
        {
            tabs.SelectedTab = phaseTab;
            throw new InvalidDataException("사용할 현시는 1번부터 순서대로 선택하세요.");
        }

        for (var phase = 0; phase < phaseCount; phase++)
        for (var source = 0; source < 8; source++)
        for (var destination = 0; destination < 8; destination++)
        {
            if (source == destination || !approaches.IsActive(source) || !approaches.IsActive(destination) ||
                phases.General[phase][source, destination] != SignalTopology.PermissiveLeft)
                continue;

            if (!approaches.IsLeftTurn(source, destination) || !approaches.HasGeneralLeftTurnLane(source))
            {
                throw new InvalidDataException($"{phase + 1}번 현시의 {SignalTopology.Directions[source]} → " +
                    $"{SignalTopology.Directions[destination]}에 비보호 좌회전을 적용하려면 " +
                    "좌회전 이동류와 일반차량 좌회전 가능 차로를 설정하세요.");
            }
        }

        var general = GeneralMatrices(signal);
        var previouslyPermissive = SignalTopology.PermissiveLeftApproaches(signal, general);
        approaches.Apply(signal);
        var transit = BusMatrices(signal);
        for (var i = 0; i < durations.Length; i++)
        {
            var duration = durations[i];
            signal.v현시수활성[i] = duration.Enabled;
            signal.v녹색시간[i] = duration.Green;
            signal.v황색시간[i] = duration.Amber;
            signal.vAllRed[i] = duration.Red;
            signal.v최소녹색시간[i] = duration.Minimum;
            for (var row = 0; row < 8; row++)
            {
                for (var col = 0; col < 8; col++)
                    general[i][row, col] = row != col && approaches.IsActive(row) && approaches.IsActive(col)
                        ? phases.General[i][row, col] : 0;
                for (var col = 0; col < 4; col++)
                    transit[i][row, col] = duration.Enabled && approaches.IsActive(row) &&
                        approaches.IsActive(SignalTopology.BusDestination(row, col)) && phases.Bus[i][row, col];
            }
        }
        signal.v현시수 = phaseCount;
        SignalTopology.ApplyPermissiveLeftFlags(signal, general, previouslyPermissive);
        signal.v주기 = durations.Where(item => item.Enabled).Sum(item => item.Total);
    }

    private static int[][,] GeneralMatrices(신호교차로데이터처리 data) =>
        [data.v일반현시1, data.v일반현시2, data.v일반현시3, data.v일반현시4, data.v일반현시5, data.v일반현시6, data.v일반현시7];

    private static bool[][,] BusMatrices(신호교차로데이터처리 data) =>
        [data.v버스현시1, data.v버스현시2, data.v버스현시3, data.v버스현시4, data.v버스현시5, data.v버스현시6, data.v버스현시7];

}
