using System.Reflection;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureSignalInput(WorkspaceWindow workspace, int dpi, int width, Func<string, Task> capture)
    {
        const BindingFlags instancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
        var reduceMotion = AppSettings.ReduceMotion;
        try
        {
            AppSettings.ReduceMotion = width == 1024;
            workspace.SnapshotTargets().Single(target => target.Name == nameof(SignalWindow)).Open();
            workspace.Activate();
            var tool = (SignalWindow)workspace.ActiveAnalysis!;
            var tabs = Member<TabControl>(tool, "tabs");
            var blank = SignalExamples.FourLegBlank();
            foreach (var (legCount, source) in new[]
            {
                (3, blank with { Approaches = blank.Approaches.Take(3).ToArray() }),
                (4, SignalExamples.ManualIntersection()),
                (5, SignalFiveLegGeometry.NewSingleApproachPlan()),
            })
            {
                var input = source with
                {
                    Name = $"합성 {legCount}지 조사값",
                    Approaches = source.Approaches.Select(approach => approach with
                        { Phf = 1, LeftRadius = 15, AutomaticOpposingLanes = true, GreenArrival = .4, UpstreamSaturation = .7 }).ToArray(),
                };
                typeof(SignalWindow).GetMethod("ApplyInput", instancePrivate)!.Invoke(tool, [input, null, tabs.TabPages[0]]);
                await Task.Delay(70);
                var prefix = $"signal-input-{dpi}-{width}-{legCount}leg";
                var time = Field(tabs.SelectedTab!, "분석시간대");
                var walk = Field(tabs.SelectedTab!, "보행속도");
                Require(time.EditorControl.Parent!.Height == walk.EditorControl.Parent!.Height, "분석시간대와 보행속도의 입력 높이");
                await capture(prefix + "-basic");

                tabs.SelectedTab = Member<TabPage>(tool, "lanePage");
                await Task.Delay(65);
                var lanePage = tabs.SelectedTab;
                var laneTabs = Member<TabControl>(tool, legCount == 5 ? "fiveLegTabs" : "laneDirections");
                var approachIndex = laneTabs.SelectedIndex;
                var radius = Field(lanePage, legCount == 5 ? "좌회전 곡선반경 (m)" : "대향진출로 곡선반경 (m)");
                var count = Field(lanePage, "대향진출로 차로 수 (차로)");
                var channel = Field(lanePage, legCount == 5 ? "교통섬" : "우회전 도류화");
                var channelTop = channel.Top;
                var countCombo = (ComboBox)count.EditorControl;
                var radiusOption = Option("곡선반경");
                var countOption = Option("대향진출로 차로 수 (기본)");
                var initial = (SignalInput)typeof(SignalWindow).GetMethod("ReadInput", instancePrivate)!.Invoke(tool, null)!;
                var direction = legCount == 5
                    ? initial.FiveLegGeometry!.Legs.Single(leg => Equals(leg.Id, laneTabs.SelectedTab!.Tag)).Direction
                    : (SignalDirection)laneTabs.SelectedTab!.Tag!;
                SignalApproach ReadApproach() => ((SignalInput)typeof(SignalWindow).GetMethod("ReadInput", instancePrivate)!
                    .Invoke(tool, null)!).Approaches.Single(approach => approach.Direction == direction);

                Require(radiusOption.Checked && radius.EditorControl.Enabled && radius.EditorControl.Text == "15" &&
                    !countCombo.Enabled && countCombo.Text.StartsWith("자동 (", StringComparison.Ordinal) &&
                    HasHint(lanePage, "곡선반경 적용 중"),
                    $"파일의 양수 반경으로 환산 기준 선택 · 반경 {radiusOption.Checked}/{radius.EditorControl.Enabled}/{radius.EditorControl.Text}, " +
                    $"차로 {countCombo.Enabled}/{countCombo.Text}, 안내 {HasHint(lanePage, "곡선반경 적용 중")}");
                TabReaches(radiusOption, radius.EditorControl, countCombo);
                CheckUnitBoundary();
                ScrollTo(radius);
                await capture(prefix + "-lane");

                Choose(countOption);
                Require(channel.Top == channelTop, "좌회전 환산 기준을 변경해도 도류화 줄 위치 유지");
                Require(countOption.Checked && countCombo.Enabled && !radius.EditorControl.Enabled &&
                    radius.EditorControl.Text == "15" && HasHint(lanePage, "대향진출로 차로 수 적용 중") &&
                    ReadApproach().LeftRadius == 0, "차로 수 기준에서 반경 입력과 분석값 분리");
                TabReaches(countOption, countCombo, radius.EditorControl);
                countCombo.SelectedItem = "4";
                Require(ReadApproach().OpposingLanes == 4, "차로 수 입력을 분석에 반영");
                CheckUnitBoundary();
                await capture(prefix + "-lane-count");

                laneTabs.SelectedIndex = (approachIndex + 1) % laneTabs.TabCount;
                await Task.Delay(65);
                Require(radiusOption.Checked && radius.EditorControl.Enabled && !countCombo.Enabled &&
                    countCombo.Text.StartsWith("자동 (", StringComparison.Ordinal), "다른 접근로에서 곡선반경 기준과 자동 차로 수 적용");
                laneTabs.SelectedIndex = approachIndex;
                await Task.Delay(65);
                Require(countOption.Checked && countCombo.Enabled && countCombo.Text == "4" &&
                    !radius.EditorControl.Enabled && radius.EditorControl.Text == "15", "접근로 복귀 시 선택한 기준과 두 값 복원");

                Choose(radiusOption);
                Require(radiusOption.Checked && radius.EditorControl.Enabled && !countCombo.Enabled &&
                    radius.EditorControl.Text == "15" && countCombo.Text == "4" &&
                    ReadApproach() is { LeftRadius: 15, OpposingLanes: 4, AutomaticOpposingLanes: false },
                    "반경 기준에서 비활성 대향 차로 수를 파일 입력에 보존");

                RadioButton Option(string text) => DesktopTheme.Descendants(lanePage).OfType<RadioButton>()
                    .Single(option => option.Visible && option.Text == text);

                void Choose(RadioButton option)
                {
                    ScrollTo(option);
                    option.Focus();
                    SendKeys.SendWait(" ");
                }

                void TabReaches(RadioButton option, Control active, Control inactive)
                {
                    ScrollTo(option);
                    Require(option.Focus(), "환산 기준 선택에 포커스");
                    SendKeys.SendWait("{TAB}");
                    Require(active.ContainsFocus && !inactive.CanSelect, "Tab으로 비활성 입력칸을 건너뜀");
                }

                void CheckUnitBoundary()
                {
                    var frame = countCombo.Parent!;
                    var unit = frame.Controls.OfType<Label>().Single(label => label.Text == "차로");
                    Require(unit.Visible && frame.ClientRectangle.Contains(unit.Bounds) &&
                        countCombo.Bounds.Right < unit.Bounds.Left,
                        $"드롭다운 화살표와 차로 단위 경계 분리 · 입력 {countCombo.Bounds}, 단위 {unit.Bounds}");
                }

                tabs.SelectedTab = Member<TabPage>(tool, "trafficPage");
                await Task.Delay(65);
                var traffic = tabs.SelectedTab;
                var header = DesktopTheme.Descendants(traffic).OfType<DisclosureHeader>()
                    .Single(button => button.Visible && button.AccessibleName == "추가 조사값");
                var arrival = Field(traffic, "녹색신호 도착률").EditorControl;
                var bulk = Field(traffic, "PHF 일괄 적용").EditorControl;
                var phf = Field(traffic, "첨두시간계수 (PHF)").EditorControl;
                Require(bulk.Text == "1.00" && bulk.Text == phf.Text, "교통 조건과 일괄 적용 PHF 표기 일치");
                var actions = DesktopTheme.Descendants(traffic).OfType<RoundedButton>()
                    .Where(button => button.Visible && button.Text is "모든 접근로에 적용" or "일괄 적용 취소").ToArray();
                Require(actions.Length == 2 && actions.All(button => button.Height == DesktopTheme.Px(bulk, DesktopTheme.ControlHeight)), "PHF 일괄 입력과 버튼 높이");
                Require(arrival.Visible && arrival.Text == "0.4", "불러온 추가 조사값 펼침");
                ScrollTo(ReferenceField.Of(arrival));
                await capture(prefix + "-traffic");
                ScrollTo(header);
                header.Focus();
                SendKeys.SendWait(" ");
                Require(!arrival.Visible, "Space로 추가 조사값 접기");
                SendKeys.SendWait(" {TAB}");
                Require(arrival.Visible && arrival.Focused && arrival.Text == "0.4", "Space로 다시 펼친 뒤 Tab으로 기존 값 편집");

                void Require(bool condition, string message)
                {
                    if (!condition) throw new InvalidOperationException($"{prefix} · {message}");
                }
            }
        }
        finally { AppSettings.ReduceMotion = reduceMotion; }

        static bool HasHint(Control page, string text) =>
            DesktopTheme.Descendants(page).OfType<Label>().Any(label =>
                label.Visible && label.AccessibleName == "좌회전 환산 기준 안내" && label.Text == text);

        static ReferenceField Field(Control parent, string label) =>
            DesktopTheme.Descendants(parent).OfType<ReferenceField>().Single(field => field.Visible && field.FullLabel == label);
        static void ScrollTo(Control control)
        {
            for (var parent = control.Parent; parent is not null; parent = parent.Parent)
                if (parent is ScrollableControl { AutoScroll: true } scroll) scroll.ScrollControlIntoView(control);
        }
    }
}
