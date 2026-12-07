using Khcm.Edition2026;

namespace Khcm.Desktop;

// Special inputs are enabled by switches on the basic tab. Turning off a special input returns its values to
// the defaults after confirmation. A file or example turns on the special inputs it uses.
internal sealed partial class SignalWindow
{
    private sealed record Special(string Input, string When, string[] Fields, Func<SignalApproach, bool> Used);

    internal const string DetailedQueueInput = "초기대기 상세 입력";
    private const string AuxiliaryQueueLabel = "우회전 부가차로 초기대기 (대)";

    private static readonly Special[] Specials =
    [
        new("보행녹색 시작·지속시간 (우회전·유턴)", "우회전·유턴 분석에 조사한 보행신호 시간을 사용할 때 켜세요. 시작·지속시간은 현시 시간·이동 → 현시 카드의 보행녹색에서 편집합니다. 이 옵션을 끄더라도 현시 카드에서 지정한 조사값은 사용할 수 있습니다.",
            ["우회전 보행녹색 시작 (초)", "우회전 보행녹색 지속시간 (초)", "유턴 보행녹색 시작 (초)", "유턴 보행녹색 지속시간 (초)"], _ => false),
        new("우회전 전용신호·적색 우회전 금지", "현시 시간·이동에서 적신호시 우회전 금지를 설정하고, 전용신호는 해당 현시의 이동 칸에 ‘우’를 지정합니다. 이 특수 입력을 켜면 전용신호 녹색 조사값을 입력할 수 있습니다.",
            [RightSignalGreenLabel], a => a.DedicatedRightSignal || a.ProhibitRightOnRed),
        new("유턴 교통량·허용 신호", "3·4지에서 유턴을 허용하는 접근로가 있을 때 켜세요. 1차로를 ‘유’ 또는 ‘유·좌’로 지정하고 유턴 교통량, 허용 신호와 허용구간 길이를 입력합니다.",
            ["유턴 허용 신호", "유턴 허용구간 길이 (m)", "유턴 부가차로 길이 (m)"],
            a => a.UTurnTiming is not null || a.DedicatedUTurnSignal),
        new("비보호·보호·비보호 겸용 좌회전", "3·4지에서 비보호 좌회전을 허용하는 접근로가 있을 때 켜세요. 현시 시간·이동의 비보호 좌회전 설정이나 좌회전 이동 칸 메뉴에서 정합니다.",
            ["좌회전 운영"], a => a.PermissiveLeft || a.CombinedLeft),
        new("녹색신호 도착률", "신호 연동 등으로 차량 도착이 한쪽 시간대에 몰리고, 녹색 중 도착 비율을 조사했을 때 켜세요. 비율은 0~1로 입력하며 공란이면 균일도착으로 계산합니다.",
            ["녹색신호 도착률"], a => a.GreenArrival.HasValue),
        new("상류 포화도", "상류 교차로의 포화도를 알고 있고, 그 영향으로 주기마다 달라지는 수요를 반영할 때 켜세요. 0~1로 입력하며 공란이면 분석 접근로의 포화도를 사용합니다.",
            ["상류 포화도"], a => a.UpstreamSaturation.HasValue),
        new("좌회전 곡선반경", "조사한 좌회전 곡선반경을 반영할 때 켜세요. 반경을 0으로 두면 대향진출로 차로 수를 적용합니다.",
            ["대향진출로 곡선반경 (m)", "좌회전 곡선반경 (m)"], a => a.LeftRadius > 0),
        new(DetailedQueueInput, "직·우 공용차로의 직진 대기나 우회전 부가차로의 초기대기를 따로 조사했을 때 켜세요. 끄면 입력칸을 숨기며 조사값은 유지합니다.",
            [], a => a.Lanes.Any(lane => lane.ThroughQueue.HasValue) || a.RightTiming?.Geometry is { AuxiliaryInitialQueue: > 0 }),
    ];

    private readonly Dictionary<string, CheckBox> specialChecks = [];
    private bool settingSpecials;

    private bool ShowDetailedQueues => specialChecks.GetValueOrDefault(DetailedQueueInput)?.Checked == true;

    private bool SpecialAllows(string field) =>
        Specials.FirstOrDefault(s => s.Fields.Contains(field)) is not { } special ||
        specialChecks.GetValueOrDefault(special.Input)?.Checked != false;

    // After a file, an example or a new analysis is loaded: check the special inputs it uses.
    private void LoadSpecials(SignalInput input)
    {
        settingSpecials = true;
        try
        {
            var blank = input.Approaches.All(a => a.Lanes.Count == 0);
            foreach (var special in Specials)
                if (specialChecks.TryGetValue(special.Input, out var check))
                    // The pedestrian greens of a file or example are its own; a new analysis takes them from the phases.
                    check.Checked = !blank && (special == Specials[0]
                        ? !input.AutomaticPedestrianGreen && input.Approaches.Any(a => a.RightTiming is { PedestrianGreenDuration: > 0 } && !a.DedicatedRightSignal || a.UTurnTiming is not null)
                        : input.Approaches.Any(special.Used));
        }
        finally { settingSpecials = false; }
        RefreshSpecialFields();
        if (fiveLegTemplate is null) phaseCards.RefreshCards();
        else fiveCards?.RefreshCards();
    }

    private void SpecialToggled(Special special, CheckBox check)
    {
        if (settingSpecials) return;
        if (!check.Checked && !ResetSpecial(special))
        {
            settingSpecials = true;
            check.Checked = true;
            settingSpecials = false;
            return;
        }
        RefreshSpecialFields();
        // Unchecking the pedestrian greens recomputes them from the crosswalks.
        if (!check.Checked && special == Specials[0])
        {
            Changed();
        }
        if (special == Specials[0])
        {
            phaseCards.RefreshCards();
            fiveCards?.RefreshCards();
        }
        SetStatus(check.Checked ? $"{special.Input} 입력을 켰습니다." : $"{special.Input} 입력을 껐습니다.");
    }

    private void RefreshSpecialFields()
    {
        if (fiveLegTemplate is not null)
        {
            refreshFiveTabs?.Invoke();
            fiveLanes?.Invalidate();
            return;
        }
        if (LaneTabDirection is { } lane) RefreshBoundFields(lane, lanePage: true);
        if (TrafficTabDirection is { } traffic) RefreshBoundFields(traffic, lanePage: false);
        lanes.Invalidate();
        RefreshLaneStrip();
    }

    // Puts the values of an unchecked special input back to the defaults. Returns false if the user keeps them.
    private bool ResetSpecial(Special special)
    {
        if (special == Specials[0] || special.Input == DetailedQueueInput) return true;
        if (fiveLegTemplate is not null) return ResetFiveSpecial(special);
        var cells = new List<(DataGridViewCell Cell, object? Default)>();
        foreach (var direction in Directions)
        {
            var index = (int)direction;
            switch (special.Input)
            {
                case "우회전 전용신호·적색 우회전 금지":
                    if (Cell(rightTraffic.Rows[index], RightModeColumn) != RedRightWithoutCrosswalk)
                        cells.Add((rightTraffic[RightModeColumn, index], RedRight));
                    cells.Add((rightTraffic[KhcsRightGreenColumn, index], ""));
                    break;
                case "유턴 교통량·허용 신호":
                    cells.Add((uTurnTraffic[UTurnModeColumn, index], UTurnLeftGreen));
                    foreach (var column in new[] { UTurnZoneColumn, UTurnAuxColumn }) cells.Add((uTurnTraffic[column, index], ""));
                    break;
                case "비보호·보호·비보호 겸용 좌회전":
                    cells.Add((traffic[LeftModeColumn, index], ProtectedLeft));
                    break;
                case "녹색신호 도착률":
                    cells.Add((traffic[11, index], ""));
                    break;
                case "상류 포화도":
                    cells.Add((traffic[10, index], ""));
                    break;
                case "좌회전 곡선반경":
                    cells.Add((traffic[8, index], "0"));
                    break;
            }
        }
        static string Text(object? value) => Convert.ToString(value, System.Globalization.CultureInfo.CurrentCulture) ?? "";
        static bool Same(string a, string b) => a == b ||
            double.TryParse(a, out var x) && double.TryParse(b, out var y) && x == y || a.Length == 0 && b == "0" || a == "0" && b.Length == 0;
        var changed = cells.Where(item => !Same(Text(item.Cell.Value), Text(item.Default))).ToArray();
        if (changed.Length == 0) return true;
        if (AppMessage.Show(this, $"‘{special.Input}’에 입력한 값 {changed.Length}개를 기본값으로 되돌립니다.", "특수 입력 끄기",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return false;
        foreach (var (cell, value) in changed) cell.Value = value;
        Changed();
        return true;
    }

    // 5·6 legs: the same reset on the road rows.
    private bool ResetFiveSpecial(Special special)
    {
        var cells = new List<(DataGridViewCell Cell, object? Default)>();
        foreach (DataGridViewRow row in fiveRoads.Rows)
        {
            switch (special.Input)
            {
                case "우회전 전용신호·적색 우회전 금지":
                    if (Cell(row, FiveRightModeColumn) != RedRightWithoutCrosswalk)
                        cells.Add((row.Cells[FiveRightModeColumn], FiveRedRight));
                    cells.Add((row.Cells[12], ""));
                    break;
                case "녹색신호 도착률": cells.Add((row.Cells[9], "")); break;
                case "상류 포화도": cells.Add((row.Cells[10], "")); break;
                case "좌회전 곡선반경":
                    cells.Add((row.Cells[5], "0"));
                    break;
            }
        }
        static string Text(object? value) => Convert.ToString(value, System.Globalization.CultureInfo.CurrentCulture) ?? "";
        static bool Same(string a, string b) => a == b || a.Equals(b, StringComparison.OrdinalIgnoreCase) ||
            double.TryParse(a, out var x) && double.TryParse(b, out var y) && x == y || a.Length == 0 && b == "0" || a == "0" && b.Length == 0;
        var changed = cells.Where(item => !item.Cell.ReadOnly && !Same(Text(item.Cell.Value), Text(item.Default))).ToArray();
        if (changed.Length == 0) return true;
        if (AppMessage.Show(this, $"‘{special.Input}’에 입력한 값 {changed.Length}개를 기본값으로 되돌립니다.", "특수 입력 끄기",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return false;
        foreach (var (cell, value) in changed) cell.Value = value;
        return true;
    }
}
