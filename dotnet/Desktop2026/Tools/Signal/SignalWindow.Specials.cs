using Khcm.Edition2026;

namespace Khcm.Desktop;

// 특수 입력 (user request 2026-12-01): the inputs most analyses leave at their defaults are switched on with a check
// box on the basic tab. While unchecked their fields stay read-only. Unchecking a special input that holds values puts
// them back to the defaults (after asking), so what is read-only is also what the analysis uses. A file or example
// that uses a special input opens with it checked. The 5·6-leg screens are not gated.
internal sealed partial class SignalWindow
{
    private sealed record Special(string Input, string When, string[] Fields, int[] LaneColumns, Func<SignalApproach, bool> Used);

    private static readonly Special[] Specials =
    [
        new("보행녹색 시작·지속시간 (우회전·유턴)", "접근로 횡단보도의 보행녹색. 적색 우회전은 보행녹색 전·후 적색시간에만, 적색 유턴은 보행녹색에 진입합니다(표 8-10). 조사값이 없어 체크하지 않으면 횡단보도 길이로 7초 + 길이/보행속도를 적용하고, 교차 방향 직진 녹색과 함께 시작합니다.",
            ["보행녹색 시작 (초)", "보행녹색 지속시간 (초)", "우회전 보행녹색 시작 (초)", "우회전 보행녹색 지속시간 (초)", "유턴 보행녹색 시작 (초)", "유턴 보행녹색 지속시간 (초)"], [], _ => false),
        new("우회전 전용신호·적색 우회전 금지", "우회전 신호등이 있거나 적색 우회전이 금지된 접근로. ‘우회전 운영’을 고르고, 전용신호는 현시에서 우회전 녹색에 ‘우’를 지정합니다.",
            ["우회전 운영", "KHCS 우회전 녹색 (초)", "우회전 통행 방법"], [], a => a.DedicatedRightSignal || a.ProhibitRightOnRed),
        new("유턴 교통량·허용 신호", "1차로를 ‘유’ 또는 ‘유·좌’로 지정한 접근로. 좌회전시·보행신호시 유턴 허용과 유턴구간 길이를 입력합니다(부록 C).",
            ["유턴 허용 신호", "유턴 허용구간 길이 (m)", "유턴 부가차로 길이 (m)"], [],
            a => a.UTurnTiming is not null || a.DedicatedUTurnSignal),
        new("비보호·보호·비보호 겸용 좌회전", "비보호 좌회전 허용 표지가 있는 접근로. 겸용은 보호 좌회전 녹색 뒤 비보호로 진행합니다(부록 D).",
            ["좌회전 운영"], [], a => a.PermissiveLeft || a.CombinedLeft),
        new("초기대기행렬", "분석기간 시작 때 정지선에 대기행렬이 남아 있는 차로. 차로별 승용차 환산 대수를 입력합니다.",
            ["우회전 부가차로 초기대기 (대)"], [4, ThroughQueueColumn],
            a => a.Lanes.Any(lane => lane.Queue > 0 || lane.ThroughQueue is not null) || a.RightTiming?.Geometry?.AuxiliaryInitialQueue > 0),
        new("녹색신호 도착률", "연동 등으로 도착이 균일하지 않은 접근로. 관측한 녹색신호 중 도착 비율(0~1)을 입력하고, 공란이면 균일도착입니다.",
            ["녹색신호 도착률"], [], a => a.GreenArrival.HasValue),
        new("상류 포화도", "상류 교차로의 포화도로 주기간 수요변동을 반영할 때(0~1). 공란이면 접근로 포화도를 씁니다.",
            ["상류 포화도"], [], a => a.UpstreamSaturation.HasValue),
        new("대향진출로 곡선반경·차로 수", "좌회전 곡선반경이 작아 좌회전 포화차두시간이 커지는 접근로. 반경 0이면 대향진출로 차로 수를 적용합니다.",
            ["대향진출로 곡선반경 (m)", "대향진출로 차로 수 (차로)", "좌회전 곡선반경 (m)", "대향 차로 수 (차로)"], [], a => a.LeftRadius > 0 || a.OpposingLanes != 2),
        new("우회전 부가차로·교통섬 대기공간", "직·우 공용차로 우측에 도류화시설이 있는 접근로(표 8-22).",
            ["우회전 부가차로 길이 (m)", "우회전 부가차로 폭 (m)", "교통섬 대기공간 길이 (m)", "우회전 대기공간 (m)", "교통섬", "교통섬 대기공간 (m)"], [],
            a => a.RightTiming?.Geometry is { } g && (g.AuxiliaryMetres > 0 || g.IslandMetres > 0) || a.RightTiming?.StorageMetres > 0),
    ];

    private readonly Dictionary<string, CheckBox> specialChecks = [];
    private bool settingSpecials;

    private bool SpecialAllows(string field) =>
        Specials.FirstOrDefault(s => s.Fields.Contains(field)) is not { } special ||
        specialChecks.GetValueOrDefault(special.Input)?.Checked != false;

    private bool SpecialAllowsLaneColumn(int column) =>
        Specials.FirstOrDefault(s => s.LaneColumns.Contains(column)) is not { } special ||
        specialChecks.GetValueOrDefault(special.Input)?.Checked != false;

    // 5·6 legs: the lane queue columns belong to 초기대기행렬.
    private bool SpecialAllowsFiveLaneColumn(int column) =>
        column is not (FiveLaneQueueColumn or FiveBranchQueueColumn) || specialChecks.GetValueOrDefault("초기대기행렬")?.Checked != false;

    private bool specialLaneColumnsHooked;

    // Lane table columns of a special input (초기대기행렬): no editing and grey text while unchecked.
    private DataGridView? hookedFiveLanes;

    private void HookSpecialLaneColumns()
    {
        HookFiveSpecialLaneColumns();
        if (specialLaneColumnsHooked) return;
        specialLaneColumnsHooked = true;
        lanes.CellBeginEdit += (_, e) =>
        {
            if (SpecialAllowsLaneColumn(e.ColumnIndex)) return;
            e.Cancel = true;
            SetStatus("초기대기행렬은 기본 정보의 특수 입력에서 체크한 뒤 입력하세요.");
        };
        lanes.CellFormatting += (_, e) =>
        {
            if (e.CellStyle is not null && !SpecialAllowsLaneColumn(e.ColumnIndex)) e.CellStyle.ForeColor = SystemColors.GrayText;
        };
    }

    // The 5·6-leg lane grid is built with the 5·6-leg screens: hooked once per grid.
    private void HookFiveSpecialLaneColumns()
    {
        if (fiveLanes is null || ReferenceEquals(hookedFiveLanes, fiveLanes)) return;
        hookedFiveLanes = fiveLanes;
        fiveLanes.CellBeginEdit += (_, e) =>
        {
            if (SpecialAllowsFiveLaneColumn(e.ColumnIndex)) return;
            e.Cancel = true;
            SetStatus("초기대기행렬은 기본 정보의 특수 입력에서 체크한 뒤 입력하세요.");
        };
        fiveLanes.CellFormatting += (_, e) =>
        {
            if (e.CellStyle is not null && !SpecialAllowsFiveLaneColumn(e.ColumnIndex)) e.CellStyle.ForeColor = SystemColors.GrayText;
        };
    }

    // After a file, an example or a new analysis is loaded: check the special inputs it uses.
    private void LoadSpecials(SignalInput input)
    {
        HookSpecialLaneColumns();
        settingSpecials = true;
        try
        {
            var blank = input.Approaches.All(a => a.Lanes.Count == 0);
            foreach (var special in Specials)
                if (specialChecks.TryGetValue(special.Input, out var check))
                    // The pedestrian greens of a file or example are its own; a new analysis takes them from the phases.
                    check.Checked = !blank && (special == Specials[0]
                        ? input.Approaches.Any(a => a.RightTiming is { PedestrianGreenDuration: > 0 } && !a.DedicatedRightSignal || a.UTurnTiming is not null)
                        : input.Approaches.Any(special.Used));
        }
        finally { settingSpecials = false; }
        RefreshSpecialFields();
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
            if (fiveLegTemplate is null) Changed();
            else EstimateFiveCrossingGreens();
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
    }

    // Puts the values of an unchecked special input back to the defaults. Returns false if the user keeps them.
    private bool ResetSpecial(Special special)
    {
        if (special == Specials[0]) return true;
        if (fiveLegTemplate is not null) return ResetFiveSpecial(special);
        var cells = new List<(DataGridViewCell Cell, object? Default)>();
        foreach (var direction in Directions)
        {
            var index = (int)direction;
            switch (special.Input)
            {
                case "우회전 전용신호·적색 우회전 금지":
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
                case "초기대기행렬":
                    cells.Add((rightTraffic[RightAuxiliaryQueueColumn, index], ""));
                    break;
                case "녹색신호 도착률":
                    cells.Add((traffic[11, index], ""));
                    break;
                case "상류 포화도":
                    cells.Add((traffic[10, index], ""));
                    break;
                case "대향진출로 곡선반경·차로 수":
                    cells.Add((traffic[8, index], "0"));
                    cells.Add((traffic[9, index], 2));
                    break;
                case "우회전 부가차로·교통섬 대기공간":
                    foreach (var column in new[] { 5, RightAuxiliaryWidthColumn, RightIslandColumn }) cells.Add((rightTraffic[column, index], ""));
                    break;
            }
        }
        foreach (DataGridViewRow row in lanes.Rows)
            foreach (var column in special.LaneColumns)
                cells.Add((row.Cells[column], column == 4 ? "0" : ""));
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

    // 5·6 legs: the same reset on the road and lane rows.
    private bool ResetFiveSpecial(Special special)
    {
        var cells = new List<(DataGridViewCell Cell, object? Default)>();
        foreach (DataGridViewRow row in fiveRoads.Rows)
        {
            switch (special.Input)
            {
                case "우회전 전용신호·적색 우회전 금지":
                    cells.Add((row.Cells[11], "적색 우회전 허용"));
                    cells.Add((row.Cells[12], ""));
                    break;
                case "녹색신호 도착률": cells.Add((row.Cells[9], "")); break;
                case "상류 포화도": cells.Add((row.Cells[10], "")); break;
                case "대향진출로 곡선반경·차로 수":
                    cells.Add((row.Cells[5], "0"));
                    cells.Add((row.Cells[6], 2));
                    break;
                case "우회전 부가차로·교통섬 대기공간":
                    foreach (var column in new[] { 13, 14, 16, 17 }) cells.Add((row.Cells[column], column is 13 or 14 ? "0" : ""));
                    cells.Add((row.Cells[15], false));
                    break;
                case "초기대기행렬": cells.Add((row.Cells[18], "")); break;
            }
        }
        if (special.Input == "초기대기행렬")
            foreach (DataGridViewRow row in fiveLanes.Rows) cells.Add((row.Cells[FiveLaneQueueColumn], "0"));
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
