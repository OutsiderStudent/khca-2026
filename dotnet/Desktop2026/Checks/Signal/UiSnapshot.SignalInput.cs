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
                        { LeftRadius = 15, GreenArrival = .4, UpstreamSaturation = .7 }).ToArray(),
                };
                typeof(SignalWindow).GetMethod("ApplyInput", instancePrivate)!.Invoke(tool, [input, null, tabs.TabPages[0]]);
                await Task.Delay(70);
                var prefix = $"signal-input-{dpi}-{width}-{legCount}leg";
                var start = Field(tabs.SelectedTab!, "조사시간 시작");
                var end = Field(tabs.SelectedTab!, "조사시간 종료");
                var walk = Field(tabs.SelectedTab!, "보행속도");
                Require(start.EditorControl.Parent!.Height == walk.EditorControl.Parent!.Height &&
                    end.EditorControl.Parent!.Height == walk.EditorControl.Parent!.Height, "조사시간 입력 높이");
                await capture(prefix + "-basic");

                tabs.SelectedTab = Member<TabPage>(tool, "lanePage");
                await Task.Delay(65);
                var radius = Field(tabs.SelectedTab, legCount == 5 ? "좌회전 곡선반경 (m)" : "대향진출로 곡선반경 (m)");
                var count = Field(tabs.SelectedTab, "대향진출로 차로 수 (차로)");
                Require(radius.EditorControl.Enabled && radius.EditorControl.Text == "15" && !count.EditorControl.Enabled,
                    "파일의 양수 반경으로 환산 기준 선택");
                ScrollTo(radius);
                await capture(prefix + "-lane");
                var countOption = DesktopTheme.Descendants(tabs.SelectedTab).OfType<RadioButton>()
                    .Single(option => option.Visible && option.Text == "대향진출로 차로 수 (기본)");
                ScrollTo(countOption);
                countOption.Focus();
                SendKeys.SendWait(" ");
                Require(countOption.Checked && count.EditorControl.Enabled && !radius.EditorControl.Enabled &&
                    radius.EditorControl.Text == "0", "키보드로 대향진출로 차로 수 선택");

                tabs.SelectedTab = Member<TabPage>(tool, "trafficPage");
                await Task.Delay(65);
                var traffic = tabs.SelectedTab;
                var header = DesktopTheme.Descendants(traffic).OfType<RoundedButton>()
                    .Single(button => button.Visible && button.AccessibleName == "추가 조사값");
                var arrival = Field(traffic, "녹색신호 도착률").EditorControl;
                var bulk = Field(traffic, "PHF 일괄 적용").EditorControl.Parent!;
                var actions = DesktopTheme.Descendants(traffic).OfType<RoundedButton>()
                    .Where(button => button.Visible && button.Text is "모든 접근로에 적용" or "일괄 적용 취소").ToArray();
                Require(actions.Length == 2 && actions.All(button => button.Height == bulk.Height), "PHF 일괄 입력과 버튼 높이");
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

        static ReferenceField Field(Control parent, string label) =>
            DesktopTheme.Descendants(parent).OfType<ReferenceField>().Single(field => field.Visible && field.FullLabel == label);
        static void ScrollTo(Control control)
        {
            for (var parent = control.Parent; parent is not null; parent = parent.Parent)
                if (parent is ScrollableControl { AutoScroll: true } scroll) scroll.ScrollControlIntoView(control);
        }
    }
}
