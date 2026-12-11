using System.Diagnostics;
using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureFacilityMotion(WorkspaceWindow workspace, StringBuilder log,
        Action<string, Stopwatch, Control?> captureFrame)
    {
        await CaptureClimbingSection();
        CaptureCorridorRows();
        await CaptureFacilityRows();
        await CaptureHighwayLaneBands();
        await CaptureLaneBands("connector", nameof(ConnectorWindow), "mainLanes", (ConnectorSketch plan) => plan.LaneMotionActive);
        await CaptureLaneBands("weaving", nameof(WeavingWindow), "mainUp", (WeavingSketch plan) => plan.LaneMotionActive);
        CaptureDiamondLinkBands();
        CaptureArterialDetailColumn();

        async Task CaptureLaneBands<T>(string key, string target, string laneField, Func<T, bool> moving) where T : Control
        {
            workspace.SnapshotTargets().Single(item => item.Name == target).Open();
            var window = workspace.ActiveAnalysis ?? throw new InvalidOperationException($"{target} 도구를 열 수 없습니다.");
            var plan = Member<T>(window, "sketch");
            var lanes = Member<ComboBox>(window, laneField);
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                workspace.Activate();
                lanes.SelectedIndex = 0;
                plan.Refresh();
                await Task.Delay(240);
                var mode = reduced ? "reduced" : "default";
                foreach (var (name, index) in new[] { ("expand", 2), ("collapse", 0) })
                {
                    MotionClock.ElapsedMillisecondsForCheck = 8;
                    var elapsed = Stopwatch.StartNew();
                    lanes.SelectedIndex = index;
                    foreach (var (stage, sample) in new[] { ("start", 8), ("middle", 48), ("end", 240) })
                    {
                        MotionClock.ElapsedMillisecondsForCheck = sample;
                        plan.Refresh();
                        if (lanes.SelectedIndex != index || moving(plan) != (!reduced && stage != "end"))
                            throw new InvalidOperationException($"{target}의 차로 수와 모션의 캡처 시점이 일치하지 않습니다.");
                        captureFrame($"{key}-lanes-{name}-{mode}-{stage}", elapsed, plan);
                    }
                    MotionClock.ElapsedMillisecondsForCheck = null;
                }
            }
            log.AppendLine($"통과 · {target} 본선 2↔4차로 전환, 기본 모션과 모션 줄이기 프레임");
        }

        void CaptureDiamondLinkBands()
        {
            workspace.SnapshotTargets().Single(target => target.Name == nameof(DiamondWindow)).Open();
            var tool = (DiamondWindow)workspace.ActiveAnalysis!;
            var tabs = Member<TabControl>(tool, "tabs");
            var preview = Member<FacilityPreview>(tool, "linkDiagram");
            var lanes = Member<DiamondLinkMotion>(tool, "linkLaneMotion");
            var geometry = Member<DataGridView>(tool, "geometry");
            var load = typeof(DiamondWindow).GetMethod("LoadInput", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)!;
            var example = DiamondExamples.Load(2);
            var input = example with { Approaches = example.Approaches.Select(approach => approach.Leg == DiamondLeg.WestLink
                ? approach with { LeftLanes = 0, ThroughLanes = 2, RightLanes = 0, Enabled = true } : approach).ToArray() };
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                load.Invoke(tool, [input, null]);
                workspace.Activate();
                tabs.SelectedIndex = 0;
                workspace.Refresh();
                tabs.SelectedIndex = 1;
                geometry.Rows[(int)DiamondLeg.WestLink].Cells[3].Value = 4;
                MotionClock.ElapsedMillisecondsForCheck = 8;
                var elapsed = Stopwatch.StartNew();
                tabs.SelectedIndex = 0;
                var mode = reduced ? "reduced" : "default";
                foreach (var (stage, sample) in new[] { ("start", 8), ("middle", 48), ("end", 240) })
                {
                    MotionClock.ElapsedMillisecondsForCheck = sample;
                    preview.Refresh();
                    if (lanes.Active != (!reduced && stage != "end"))
                        throw new InvalidOperationException("결합부 내부링크 폭의 캡처 시점이 일치하지 않습니다.");
                    captureFrame($"diamond-link-lanes-{mode}-{stage}", elapsed, preview);
                }
                MotionClock.ElapsedMillisecondsForCheck = null;
            }
            load.Invoke(tool, [input, null]);
            log.AppendLine("통과 · 결합부 내부링크 차로 수 변경 후 개요 도면 전환");
        }

        void CaptureArterialDetailColumn()
        {
            workspace.SnapshotTargets().Single(target => target.Name == nameof(ArterialWindow)).Open();
            var tool = (ArterialWindow)workspace.ActiveAnalysis!;
            var grid = Member<AnimatedRowGrid>(tool, "segments");
            var section = DesktopTheme.Descendants(tool).OfType<FacilityDetails>()
                .Single(details => details.SectionName == "세부 열 보기");
            workspace.Activate();
            workspace.Refresh();
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                section.SetExpanded(false);
                if (grid.Columns[6].Visible) throw new InvalidOperationException("접힌 세부 열이 표시됩니다.");
                MotionClock.ElapsedMillisecondsForCheck = 8;
                var elapsed = Stopwatch.StartNew();
                section.SetExpanded(true);
                var mode = reduced ? "reduced" : "default";
                foreach (var (stage, sample) in new[] { ("start", 8), ("middle", 34), ("end", 145) })
                {
                    MotionClock.ElapsedMillisecondsForCheck = sample;
                    grid.Refresh();
                    if (!grid.Columns[6].Visible || grid.GridMotionActive != (!reduced && stage != "end"))
                        throw new InvalidOperationException("간선도로 세부 열과 캡처 시점이 일치하지 않습니다.");
                    captureFrame($"arterial-detail-column-{mode}-{stage}", elapsed, grid);
                }
                MotionClock.ElapsedMillisecondsForCheck = null;
            }
            log.AppendLine("통과 · 간선도로 세부 열 가로 펼침과 모션 줄이기");
        }

        async Task CaptureHighwayLaneBands()
        {
            workspace.SnapshotTargets().Single(target => target.Name == nameof(HighwayWindow)).Open();
            var highway = (HighwayWindow)workspace.ActiveAnalysis!;
            var plan = Member<HighwayPlan>(highway, "plan");
            var lanes = Member<NumericUpDown>(highway, "lanes");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                workspace.Activate();
                lanes.Value = 2;
                plan.Refresh();
                await Task.Delay(240);
                var mode = reduced ? "reduced" : "default";
                foreach (var (operation, count) in new[] { ("expand", 4), ("collapse", 2) })
                {
                    MotionClock.ElapsedMillisecondsForCheck = 8;
                    var elapsed = Stopwatch.StartNew();
                    lanes.Value = count;
                    plan.Refresh();
                    if (plan.LaneMotionActive == reduced || lanes.Value != count)
                        throw new InvalidOperationException($"차로 수 {operation}의 입력이나 모션 줄이기 표시가 잘못됐습니다.");
                    foreach (var (stage, sample) in new[] { ("start", 8), ("middle", 48), ("end", 240) })
                    {
                        MotionClock.ElapsedMillisecondsForCheck = sample;
                        plan.Refresh();
                        if (plan.LaneMotionActive != (!reduced && stage != "end"))
                            throw new InvalidOperationException("차로 높이 전환과 캡처 시점이 일치하지 않습니다.");
                        captureFrame($"highway-lanes-{operation}-{mode}-{stage}", elapsed, plan);
                    }
                    MotionClock.ElapsedMillisecondsForCheck = null;
                }
            }
            log.AppendLine("통과 · 고속도로 차로 수 2↔4 변경 즉시 반영과 모션 줄이기 프레임");
        }

        async Task CaptureFacilityRows()
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            workspace.SnapshotTargets().Single(target => target.Name == nameof(TransitWindow)).Open();
            var transit = (TransitWindow)workspace.ActiveAnalysis!;
            var loadTransit = typeof(TransitWindow).GetMethod("LoadInput", flags)!;
            var transitTabs = Member<TabControl>(transit, "tabs");
            await CheckRows("transit-stops", Member<AnimatedRowGrid>(transit, "stops"), "합성 정류장", () =>
            {
                loadTransit.Invoke(transit, [TransitExamples.Load(), null]);
                transitTabs.SelectedIndex = 1;
            });

            workspace.SnapshotTargets().Single(target => target.Name == nameof(BicycleWindow)).Open();
            var bicycle = (BicycleWindow)workspace.ActiveAnalysis!;
            var loadBicycle = typeof(BicycleWindow).GetMethod("LoadInput", flags)!;
            var bicycleTabs = Member<TabControl>(bicycle, "tabs");
            await CheckRows("bicycle-segments", Member<AnimatedRowGrid>(bicycle, "segments"), "0.2", () =>
            {
                loadBicycle.Invoke(bicycle, [BicycleExamples.Load(6), null]);
                bicycleTabs.SelectedTab = Member<TabPage>(bicycle, "urbanPage");
            });
            log.AppendLine("통과 · 기본 표 편집으로 정류장·자전거 부분 구간 추가·삭제 시 데이터와 모션 확인");

            async Task CheckRows(string name, AnimatedRowGrid grid, string input, Action load)
            {
                var delete = typeof(DataGridView).GetMethod("ProcessDataGridViewKey", flags)!;
                foreach (var reduced in new[] { false, true })
                {
                    AppSettings.ReduceMotion = reduced;
                    load();
                    workspace.Activate();
                    workspace.Refresh();
                    var initialCount = grid.Rows.Count;
                    MotionClock.ElapsedMillisecondsForCheck = 8;
                    grid.CurrentCell = grid[0, grid.NewRowIndex];
                    if (!grid.BeginEdit(true) || grid.EditingControl is not TextBox field)
                        throw new InvalidOperationException($"{name}의 새 행을 편집할 수 없습니다.");
                    var row = grid.CurrentRow!;
                    field.Text = input;
                    if (!grid.EndEdit() || grid.Rows.Count != initialCount + 1 || row.IsNewRow)
                        throw new InvalidOperationException($"{name}에 입력한 행이 즉시 반영되지 않았습니다.");
                    if (!reduced)
                    {
                        for (var attempt = 0; attempt < 12 && !grid.GridMotionActive; attempt++)
                            await Task.Delay(16);
                    }
                    else await Task.Yield();
                    var mode = reduced ? "reduced" : "default";
                    CaptureRows("insert", mode, grid, reduced);
                    grid.CurrentCell = grid[0, row.Index];
                    grid.ClearSelection();
                    row.Selected = true;
                    MotionClock.ElapsedMillisecondsForCheck = 8;
                    delete.Invoke(grid, [new KeyEventArgs(Keys.Delete)]);
                    if (grid.Rows.Count != initialCount)
                        throw new InvalidOperationException($"{name}에서 Delete로 지운 행이 남았습니다.");
                    CaptureRows("remove", mode, grid, reduced);
                }
                load();

                void CaptureRows(string action, string mode, AnimatedRowGrid target, bool reduced)
                {
                    if (target.GridMotionActive == reduced)
                        throw new InvalidOperationException($"{name} {action}의 모션 줄이기 표시가 다릅니다. " +
                            $"모션 줄이기 {reduced}, 표 표시 {target.Visible}, 포커스 {target.ContainsFocus}, " +
                            $"선택 행 {target.CurrentCell?.RowIndex}, 첫 표시 행 {target.FirstDisplayedScrollingRowIndex}.");
                    var timer = Stopwatch.StartNew();
                    foreach (var (stage, sample) in new[] { ("start", 8), ("middle", 34), ("end", 145) })
                    {
                        MotionClock.ElapsedMillisecondsForCheck = sample;
                        target.Refresh();
                        if (target.GridMotionActive != (!reduced && stage != "end"))
                            throw new InvalidOperationException($"{name} {action} 표시 전환과 캡처 시점이 일치하지 않습니다.");
                        captureFrame($"{name}-{action}-{mode}-{stage}", timer, target);
                    }
                    MotionClock.ElapsedMillisecondsForCheck = null;
                }
            }
        }

        void CaptureCorridorRows()
        {
            workspace.SnapshotTargets().Single(target => target.Name == nameof(CorridorWindow)).Open();
            var tool = workspace.ActiveAnalysis as CorridorWindow
                ?? throw new InvalidOperationException("고속도로 종합분석을 열 수 없습니다.");
            var grid = Member<AnimatedRowGrid>(tool, "inputTable");
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            var load = typeof(CorridorWindow).GetMethod("LoadInput", flags)!;
            var add = typeof(CorridorWindow).GetMethod("AddSegment", flags)!;
            var swap = typeof(CorridorWindow).GetMethod("MoveSegment", flags)!;
            var remove = typeof(CorridorWindow).GetMethod("RemoveSegment", flags)!;
            var read = typeof(CorridorWindow).GetMethod("ReadInput", flags)!;
            var original = new CorridorInput { Name = "소구간 편집 · 합성", Segments =
                [new CorridorSegment { Name = "상류" }, new CorridorSegment { Name = "하류" }] };
            string[] Names() => grid.Rows.Cast<DataGridViewRow>().Select(row => Convert.ToString(row.Cells[1].Value) ?? "").ToArray();
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                load.Invoke(tool, [original, null]);
                workspace.Activate();
                workspace.Refresh();
                var mode = reduced ? "reduced" : "default";
                Step("insert", () => add.Invoke(tool, [new CorridorSegment { Name = "추가" }]), ["상류", "하류", "추가"]);
                Step("move", () => swap.Invoke(tool, [-1]), ["상류", "추가", "하류"]);
                Step("remove", () => remove.Invoke(tool, null), ["상류", "하류"]);

                void Step(string name, Action edit, string[] expected)
                {
                    MotionClock.ElapsedMillisecondsForCheck = 8;
                    var timer = Stopwatch.StartNew();
                    edit();
                    var input = (CorridorInput)read.Invoke(tool, null)!;
                    if (!Names().SequenceEqual(expected) || !input.Segments.Select(segment => segment.Name).SequenceEqual(expected) ||
                        grid.GridMotionActive == reduced)
                        throw new InvalidOperationException($"소구간 {name}에서 분석 순서나 모션 상태가 잘못됐습니다.");
                    foreach (var (stage, sample) in new[] { ("start", 8), ("middle", 34), ("end", 145) })
                    {
                        MotionClock.ElapsedMillisecondsForCheck = sample;
                        grid.Refresh();
                        if (grid.GridMotionActive != (!reduced && stage != "end"))
                            throw new InvalidOperationException("소구간 모션과 캡처 시점이 일치하지 않습니다.");
                        captureFrame($"corridor-row-{name}-{mode}-{stage}", timer, grid);
                    }
                    MotionClock.ElapsedMillisecondsForCheck = null;
                }
            }
            load.Invoke(tool, [original, null]);
            log.AppendLine("통과 · 소구간 추가·이동·삭제의 즉시 반영 및 기본 모션·모션 줄이기");
        }

        async Task CaptureClimbingSection()
        {
            workspace.SnapshotTargets().Single(target => target.Name == nameof(TwoLaneWindow)).Open();
            var tool = workspace.ActiveAnalysis as TwoLaneWindow
                ?? throw new InvalidOperationException("오르막차로 검토 화면을 열 수 없습니다.");
            var mode = Member<ComboBox>(tool, "mode");
            var section = Member<CollapsibleCard>(tool, "climbingSection");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var style = reduced ? "reduced" : "default";
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 60), ("end", 235) })
                {
                    mode.SelectedIndex = 0;
                    var closeTimer = Stopwatch.StartNew();
                    while (section.Visible && closeTimer.ElapsedMilliseconds < 1500)
                        await Task.Delay(25);
                    if (section.Visible) throw new InvalidOperationException("운영분석에서는 표준트럭 곡선 카드가 접혀야 합니다.");
                    var clock = Stopwatch.StartNew();
                    mode.SelectedIndex = 2;
                    if (delay > 0) await Task.Delay(delay);
                    if (!section.Visible || (reduced || stage == "end") && !section.AutoSize ||
                        !reduced && stage == "middle" && clock.ElapsedMilliseconds < 175 && section.AutoSize)
                        throw new InvalidOperationException($"오르막차로 카드의 펼침 상태가 다릅니다. {style}/{stage}");
                    captureFrame($"twolane-climbing-{style}-{stage}", clock, null);
                }
            }
        }
    }
}
