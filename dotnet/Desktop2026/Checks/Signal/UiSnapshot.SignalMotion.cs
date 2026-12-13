using System.Diagnostics;
using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureSignalTimingMotion(WorkspaceWindow workspace, string folder, StringBuilder log, MotionFrame SaveFrame, System.Reflection.BindingFlags planFlags)
    {
        workspace.SnapshotTargets().Single(target => target.Name == nameof(SignalWindow)).Open();
        var optimizedSignal = workspace.ActiveAnalysis as SignalWindow
            ?? throw new InvalidOperationException("신호교차로를 열 수 없습니다.");
        var optimizedTabs = Member<TabControl>(optimizedSignal, "tabs");
        var signalPhases = Member<TabPage>(optimizedSignal, "phasePage");
        var signalResult = Member<TabPage>(optimizedSignal, "resultPage");
        var phaseCards = Member<PhaseCardStrip>(optimizedSignal, "phaseCards");
        var loadSignal = typeof(SignalWindow).GetMethod("LoadInput", planFlags)!;
        var commitTiming = typeof(SignalWindow).GetMethod("CommitOptimizedTiming", planFlags)!;
        var timingOpacity = typeof(PhaseCardStrip).GetProperty("TimingHighlightOpacity", planFlags)!;
        var originalTiming = SignalExamples.Protected() with { Name = "두 현시 변경 · 합성" };
        var changedTiming = originalTiming with
        {
            Stages = [originalTiming.Stages[0] with { Green = originalTiming.Stages[0].Green + 2 }, .. originalTiming.Stages.Skip(1)],
        };
        var changedResult = SignalAnalysis.Calculate(changedTiming);
        foreach (var reduced in new[] { false, true })
        {
            AppSettings.ReduceMotion = reduced;
            loadSignal.Invoke(optimizedSignal, [originalTiming, null]);
            optimizedTabs.SelectedTab = signalPhases;
            workspace.Activate();
            commitTiming.Invoke(optimizedSignal, [originalTiming, changedTiming, changedResult]);
            if (optimizedTabs.SelectedTab != signalResult ||
                !Member<int[]>(phaseCards, "optimizedGreens").SequenceEqual([0]) ||
                !Member<bool>(phaseCards, "optimizedCycle") || !Member<bool>(phaseCards, "timingHighlightPending"))
                throw new InvalidOperationException("적용한 녹색시간과 주기만 강조 대상으로 두고 결과 탭을 여는 동작이 필요합니다.");
            optimizedTabs.SelectedTab = signalPhases;
            var clock = Stopwatch.StartNew();
            var mode = reduced ? "reduced" : "default";
            SaveFrame($"signal-timing-applied-{mode}-start", clock);
            await Task.Delay(520);
            var middle = (double)timingOpacity.GetValue(phaseCards)!;
            if (reduced ? middle != 1 : middle is <= 0 or >= .9)
                throw new InvalidOperationException("적용한 현시값의 모션 줄이기 또는 점진적 강조 표시를 확인할 수 없습니다.");
            SaveFrame($"signal-timing-applied-{mode}-middle", clock);
            await Task.Delay(1150);
            if ((double)timingOpacity.GetValue(phaseCards)! != 0 || Member<int[]>(phaseCards, "optimizedGreens").Length != 0)
                throw new InvalidOperationException("적용한 현시값의 강조 표시가 종료되지 않았습니다.");
            SaveFrame($"signal-timing-applied-{mode}-end", clock);
        }
        log.AppendLine("통과 · 최적화 적용 뒤 결과 탭을 유지하고 바뀐 녹색과 주기만 현시 탭에서 강조");
        var topologyInput = SignalExamples.FourLegBlank() with { Name = "신호 접근로 전환 · 합성" };
        var lanePage = Member<TabPage>(optimizedSignal, "lanePage");
        var cardinalPlan = Member<SignalPlanSketch>(optimizedSignal, "sketch");
        var addDiagonal = typeof(SignalWindow).GetMethod("AddDiagonalLeg", planFlags)!;
        var addSixth = typeof(SignalWindow).GetMethod("AddFiveLegDiagonal", planFlags)!;
        var removeDiagonal = typeof(SignalWindow).GetMethod("RemoveFiveLegApproach", planFlags)!;
        var pendingArrival = typeof(SignalPlanSketch).GetField("arrivingClock", planFlags)!;
        var movingApproach = typeof(SignalPlanSketch).GetField("approachFrame", planFlags)!;
        var topology = typeof(SignalWindow).GetField("fiveLegTemplate", planFlags)!;
        foreach (var reduced in new[] { false, true })
        {
            AppSettings.ReduceMotion = reduced;
            loadSignal.Invoke(optimizedSignal, [topologyInput, null]);
            optimizedTabs.SelectedTab = lanePage;
            workspace.Activate();
            cardinalPlan.Refresh();
            var mode = reduced ? "reduced" : "default";
            foreach (var (action, input, expected, name) in new[]
            {
                (addDiagonal, (object)2, 5, "add-5"),
                (addSixth, (object)4, 6, "add-6"),
                (removeDiagonal, (object)SignalFiveLegGeometry.DirectionAt(4), 5, "remove-6"),
                (removeDiagonal, (object)SignalFiveLegGeometry.DirectionAt(2), 4, "remove-5"),
            })
            {
                MotionClock.ElapsedMillisecondsForCheck = 8;
                var timer = Stopwatch.StartNew();
                action.Invoke(optimizedSignal, [input]);
                var count = (topology.GetValue(optimizedSignal) as SignalInput)?.FiveLegGeometry?.Legs.Count ?? 4;
                if (count != expected) throw new InvalidOperationException("도면 전환과 접근로 수가 일치하지 않습니다.");
                var plan = count == 4 ? cardinalPlan : Member<SignalPlanSketch>(optimizedSignal, "fiveSketch");
                bool Moving() => pendingArrival.GetValue(plan) is not null || movingApproach.GetValue(plan) is not null;
                if (Moving() == reduced) throw new InvalidOperationException("접근로 모션 줄이기 대체 표시가 올바르지 않습니다.");
                foreach (var (stage, sample) in new[] { ("start", 8), ("middle", 48), ("end", 240) })
                {
                    MotionClock.ElapsedMillisecondsForCheck = sample;
                    plan.Refresh();
                    if (Moving() != (!reduced && stage != "end"))
                        throw new InvalidOperationException("접근로 표시 전환과 캡처 시점이 일치하지 않습니다.");
                    SaveFrame($"signal-approach-{name}-{mode}-{stage}", timer, repaint: plan);
                }
                MotionClock.ElapsedMillisecondsForCheck = null;
            }
        }
        log.AppendLine("통과 · 신호 4→5→6→5→4지를 즉시 적용하고 접근로 추가·삭제의 기본·모션 줄이기 캡처");

        foreach (var reduced in new[] { false, true })
        {
            AppSettings.ReduceMotion = reduced;
            loadSignal.Invoke(optimizedSignal, [SignalExamples.ManualIntersection(), null]);
            var analyze = workspace.SnapshotCommand("분석 실행") ??
                throw new InvalidOperationException("신호교차로 분석 명령이 없습니다.");
            await RunSignal();
            var signalResults = Member<TableLayoutPanel>(optimizedSignal, "resultLayout");
            var original = ResultTable("교차로 요약")[0, 0].Value?.ToString();
            var originalApproaches = ResultTable("접근로별 결과").Rows.Cast<DataGridViewRow>()
                .Select(row => row.Cells[1].Value?.ToString()).ToArray();
            optimizedTabs.SelectedTab = Member<TabPage>(optimizedSignal, "trafficPage");
            var laneVolume = Member<TrafficVolumeGrid>(optimizedSignal, "volumeMatrix")[2, 0];
            if (laneVolume.ReadOnly || !TryVolume(laneVolume.Value?.ToString(), out var volume))
                throw new InvalidOperationException("신호 접근로 직진 교통량을 읽지 못했습니다.");
            laneVolume.Value = (volume + 123).ToString(CultureInfo.InvariantCulture);
            var timer = Stopwatch.StartNew();
            await RunSignal();
            var summary = ResultTable("교차로 요약");
            var approaches = ResultTable("접근로별 결과");
            var labels = Member<Dictionary<(int Row, int Column), string>>(summary, "changed");
            var changes = Member<Dictionary<(int Row, int Column), string>>(approaches, "changed");
            var updated = approaches.Rows.Cast<DataGridViewRow>()
                .Select(row => row.Cells[1].Value?.ToString()).ToArray();
            var changedVolumes = originalApproaches.Zip(updated).Count(pair => pair.First != pair.Second);
            if (summary[0, 0].Value?.ToString() == original || !labels.TryGetValue((0, 0), out var previousTotalDisplay) ||
                previousTotalDisplay != original || changedVolumes != 1 || changes.Keys.Count(cell => cell.Column == 1) != changedVolumes)
                throw new InvalidOperationException("신호 결과를 다시 그린 뒤 변경된 교통량 강조가 올바르지 않습니다.");
            var mode = reduced ? "reduced" : "default";
            SaveFrame($"signal-result-changes-{mode}-start", timer, repaint: workspace);
            await Task.Delay(450);
            SaveFrame($"signal-result-changes-{mode}-middle", timer, repaint: optimizedTabs);
            var wait = Stopwatch.StartNew();
            while ((labels.Count > 0 || changes.Count > 0) && wait.ElapsedMilliseconds < 1_500)
                await Task.Delay(25);
            if (labels.Count != 0 || changes.Count != 0)
                throw new InvalidOperationException("신호 결과의 변경 강조가 시간이 지나도 남았습니다.");
            SaveFrame($"signal-result-changes-{mode}-end", timer, repaint: optimizedTabs);

            async Task RunSignal()
            {
                var version = AnalysisPresentation.Get(optimizedSignal)?.ResultVersion ?? 0;
                await ClickAnalysisCommand(analyze);
                if ((AnalysisPresentation.Get(optimizedSignal)?.ResultVersion ?? 0) <= version)
                    throw new InvalidOperationException("신호교차로 분석 실행 버튼으로 새 결과를 내지 못했습니다.");
            }

            PresentationGrid ResultTable(string title) => signalResults.Controls.OfType<GroupBox>().Single(card => card.Text == title)
                .Controls.OfType<PresentationGrid>().Single();
            static bool TryVolume(string? input, out int value) =>
                int.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value);
        }
        loadSignal.Invoke(optimizedSignal, [SignalExamples.ManualIntersection(), null]);
        log.AppendLine("통과 · 신호 재분석 후 다시 구성한 요약·접근로 결과의 변경 교통량 강조");

        if (workspace.SnapshotCommand("분석 실행") is not AnalysisRunButton signalRun)
            throw new InvalidOperationException("신호교차로 비동기 분석 명령이 없습니다.");
        foreach (var reduced in new[] { false, true })
        {
            AppSettings.ReduceMotion = reduced;
            var mode = reduced ? "reduced" : "default";
            loadSignal.Invoke(optimizedSignal, [SignalExamples.ManualIntersection(), null]);
            using var releaseCalculation = new ManualResetEventSlim();
            var elapsed = Stopwatch.StartNew();
            var oldVersion = AnalysisPresentation.Get(optimizedSignal)?.ResultVersion ?? 0;
            var pending = optimizedSignal.RunInteractive(signalRun, input =>
            {
                if (!releaseCalculation.Wait(TimeSpan.FromSeconds(5)))
                    throw new InvalidOperationException("신호교차로 합성 계산 대기 시간 초과");
                return SignalAnalysis.Calculate(input);
            });
            try
            {
                SaveFrame($"signal-analysis-progress-{mode}-start", elapsed, repaint: workspace);
                while (ToolbarActivity.Snapshot(signalRun).Opacity == 0 && elapsed.ElapsedMilliseconds < 1000)
                    await Task.Delay(15);
                if (signalRun.Enabled || pending.IsCompleted || ToolbarActivity.Snapshot(signalRun) != (1d, !reduced) ||
                    ToolbarActivity.StillCaption(signalRun) != (reduced ? "분석 중" : null))
                    throw new InvalidOperationException($"신호교차로의 진행 상태를 표시하지 못했습니다 · {mode}");
                SaveFrame($"signal-analysis-progress-{mode}-middle", elapsed, repaint: workspace);
                Member<TextBox>(optimizedSignal, "name").Text = "합성 · 계산 중 입력 변경";
            }
            finally
            {
                releaseCalculation.Set();
                await pending;
            }
            if (!signalRun.Enabled || AnalysisPresentation.Get(optimizedSignal)?.Basis is not null ||
                (AnalysisPresentation.Get(optimizedSignal)?.ResultVersion ?? 0) != oldVersion)
                throw new InvalidOperationException("변경 전 입력으로 계산한 결과가 나중에 표시됐습니다.");
            var endTime = elapsed.ElapsedMilliseconds + 500;
            while (ToolbarActivity.Snapshot(signalRun).Opacity != 0 && elapsed.ElapsedMilliseconds < endTime) await Task.Delay(15);
            if (ToolbarActivity.Snapshot(signalRun) != default)
                throw new InvalidOperationException($"신호교차로의 진행 표시가 완료 후에도 남았습니다 · {mode}");
            SaveFrame($"signal-analysis-progress-{mode}-end", elapsed, repaint: workspace);
        }
        loadSignal.Invoke(optimizedSignal, [SignalExamples.ManualIntersection(), null]);
        log.AppendLine("통과 · 신호 계산 중 입력이 바뀌면 이전 입력의 결과를 표시하지 않음");
    }
}
