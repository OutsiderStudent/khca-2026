using System.Diagnostics;
using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureRoundaboutMotion(WorkspaceWindow workspace, string folder, StringBuilder log, MotionFrame SaveFrame, System.Reflection.BindingFlags planFlags)
    {
        workspace.SnapshotTargets().Single(target => target.Name == nameof(RoundaboutWindow)).Open();
        var roundabout = workspace.ActiveAnalysis as RoundaboutWindow
            ?? throw new InvalidOperationException("회전교차로를 열 수 없습니다.");
        var roundExamples = workspace.SnapshotCommand("편람 예제") as ToolStripDropDownItem
            ?? throw new InvalidOperationException("회전교차로 편람 예제가 없습니다.");
        var roundRun = workspace.SnapshotCommand("분석 실행")
            ?? throw new InvalidOperationException("회전교차로 분석 명령이 없습니다.");
        var traffic = Member<DataGridView>(roundabout, "traffic");
        var roundPlan = Member<RoundaboutPlan>(roundabout, "InputPlan");
        var roundTabs = Member<TabControl>(roundabout, "tabs");
        var form = Member<ComboBox>(roundabout, "kind");
        var geometry = Member<DataGridView>(roundabout, "geometry");
        var formChoices = DesktopTheme.Descendants(roundabout).OfType<JunctionInputLayout.ChoiceRadio>().ToArray();
        var miniChoice = formChoices.Single(choice => choice.Text == "소형");
        var twoLaneChoice = formChoices.Single(choice => choice.Text == "2차로형");
        var addRoundApproach = typeof(RoundaboutWindow).GetMethod("AddApproach", planFlags)!;
        var enteringRoundApproach = typeof(RoundaboutPlan).GetField("enteringApproach", planFlags)!;
        foreach (var reduced in new[] { false, true })
        {
            AppSettings.ReduceMotion = reduced;
            var mode = reduced ? "reduced" : "default";
            ResetMotionFixture(roundExamples);
            roundTabs.SelectedIndex = 0;
            foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 55), ("end", 240) })
            {
                form.SelectedIndex = (int)RoundaboutForm.Mini;
                roundPlan.Refresh();
                await Task.Delay(210);
                var timer = Stopwatch.StartNew();
                form.SelectedIndex = (int)RoundaboutForm.TwoLanes;
                roundPlan.Refresh();
                if (delay > 0) await Task.Delay(delay);
                CheckChoice(miniChoice, twoLaneChoice);
                SaveFrame($"roundabout-form-{mode}-{stage}", timer);

                var bypass = geometry[4, 0];
                bypass.Value = "없음";
                roundPlan.Refresh();
                await Task.Delay(210);
                timer.Restart();
                bypass.Value = "양보형";
                roundPlan.Refresh();
                if (delay > 0) await Task.Delay(delay);
                SaveFrame($"roundabout-bypass-{mode}-{stage}", timer);
            }
            ResetMotionFixture(roundExamples);
            foreach (DataGridViewRow row in geometry.Rows) row.Cells[4].Value = "없음";
            roundPlan.Refresh();
            while (geometry.Rows.Count < 6)
            {
                MotionClock.ElapsedMillisecondsForCheck = 8;
                var bearing = roundPlan.AddableBearings!().First();
                var expectedCount = geometry.Rows.Count + 1;
                var timer = Stopwatch.StartNew();
                addRoundApproach.Invoke(roundabout, [bearing]);
                if (!reduced && !Equals(enteringRoundApproach.GetValue(roundPlan), bearing))
                    throw new InvalidOperationException("새 접근로의 방위에 슬라이드를 적용하지 않았습니다.");
                roundPlan.Refresh();
                if (geometry.Rows.Count != expectedCount)
                    throw new InvalidOperationException("도면 전환 중 접근로 수가 즉시 반영되지 않았습니다.");
                foreach (var (stage, sample) in new[] { ("start", 8), ("middle", 48), ("end", 240) })
                {
                    MotionClock.ElapsedMillisecondsForCheck = sample;
                    roundPlan.Refresh();
                    if ((enteringRoundApproach.GetValue(roundPlan) is not null) != (!reduced && stage != "end"))
                        throw new InvalidOperationException("접근로 슬라이드와 캡처 시점이 일치하지 않습니다.");
                    SaveFrame($"roundabout-add-{expectedCount}-{mode}-{stage}", timer, repaint: roundPlan);
                }
                MotionClock.ElapsedMillisecondsForCheck = null;
            }
        }
        log.AppendLine("통과 · 5·6지 접근로 추가 즉시 반영, 기본 모션과 모션 줄이기 프레임");
        foreach (var reduced in new[] { false, true })
        {
            AppSettings.ReduceMotion = reduced;
            var mode = reduced ? "reduced" : "default";
            ResetMotionFixture(roundExamples);
            await ClickAnalysisCommand(roundRun);
            var cell = traffic.Rows.Cast<DataGridViewRow>().SelectMany(row => row.Cells.Cast<DataGridViewCell>())
                .First(item => !item.ReadOnly && int.TryParse(Convert.ToString(item.Value), out var volume) && volume > 0);
            var initial = Convert.ToInt32(cell.Value, CultureInfo.CurrentCulture);
            workspace.Activate();
            await Task.Delay(160);
            if (!Member<bool>(roundabout, "resultPlanCurrent"))
                throw new InvalidOperationException("오래된 결과 효과를 확인할 최신 해석 결과가 없습니다.");
            var timer = Stopwatch.StartNew();
            cell.Value = (initial + 10).ToString(CultureInfo.CurrentCulture);
            if (Member<bool>(roundabout, "resultPlanCurrent"))
                throw new InvalidOperationException("교통량 변경이 기존 결과에 표시되지 않았습니다.");
            SaveFrame($"stale-result-{mode}-start", timer);
            await Task.Delay(70);
            SaveFrame($"stale-result-{mode}-middle", timer);
            await Task.Delay(180);
            SaveFrame($"stale-result-{mode}-end", timer);
            cell.Value = initial.ToString(CultureInfo.CurrentCulture);
            await ClickAnalysisCommand(roundRun);
            await Task.Delay(220);

            var resultPlan = Member<RoundaboutPlan>(roundabout, "resultPlan");
            var linkedTable = Member<DataGridView>(roundabout, "approachResults");
            var scrollHost = Member<Panel>(roundabout, "resultScroll");
            if (!resultPlan.Focus()) throw new InvalidOperationException("서비스수준 도면에 포커스를 줄 수 없습니다.");
            scrollHost.AutoScrollPosition = Point.Empty;
            var startRow = linkedTable.CurrentRow?.Index ?? 0;
            var expectedRow = (startRow + 1) % linkedTable.Rows.Count;
            timer.Restart();
            SendKeys.SendWait("{RIGHT}");
            if (linkedTable.CurrentRow?.Index != expectedRow || !linkedTable.ContainsFocus || Member<int>(linkedTable, "linkedRow") != expectedRow)
                throw new InvalidOperationException("도면에서 접근로 결과 행을 열거나 강조하지 못했습니다.");
            var initialScroll = scrollHost.AutoScrollPosition.Y;
            SaveFrame($"result-plan-link-{mode}-start", timer);
            await Task.Delay(43);
            SaveFrame($"result-plan-link-{mode}-middle", timer);
            await Task.Delay(210);
            if (reduced && scrollHost.AutoScrollPosition.Y != initialScroll)
                throw new InvalidOperationException("모션 줄이기에서 접근로 결과로 즉시 이동하지 않았습니다.");
            SaveFrame($"result-plan-link-{mode}-end", timer);

            var metric = DesktopTheme.Descendants(roundabout).OfType<ComboBox>()
                .Single(combo => combo.AccessibleName == "도면 결과 표시");
            metric.SelectedIndex = 0;
            scrollHost.ScrollControlIntoView(resultPlan);
            await Task.Delay(150);
            timer.Restart();
            metric.SelectedIndex = 1;
            if (resultPlan.BadgeValue?.Invoke(expectedRow)?.EndsWith("초/대", StringComparison.Ordinal) != true)
                throw new InvalidOperationException("도면 표시 항목을 바꾸면 각 접근로의 평균제어지체를 바로 읽을 수 있어야 합니다.");
            SaveFrame($"result-plan-metric-{mode}-start", timer);
            await Task.Delay(33);
            SaveFrame($"result-plan-metric-{mode}-middle", timer);
            await Task.Delay(125);
            SaveFrame($"result-plan-metric-{mode}-end", timer);

            var fold = DesktopTheme.Descendants(roundabout).OfType<RoundedButton>()
                .Single(button => button.Text == "도면 접기");
            var drawingClip = resultPlan.Parent!;
            timer.Restart();
            fold.PerformClick();
            if (fold.Text != "도면 펼치기" || drawingClip.Height != 0)
                throw new InvalidOperationException("도면 접기의 제목 또는 모션 줄이기 높이가 맞지 않습니다.");
            SaveFrame($"result-plan-fold-{mode}-start", timer);
            await Task.Delay(42);
            SaveFrame($"result-plan-fold-{mode}-middle", timer);
            await Task.Delay(210);
            if (drawingClip.Height != 0 || drawingClip.Visible)
                throw new InvalidOperationException("도면을 접은 뒤 빈 높이가 남아 있습니다.");
            SaveFrame($"result-plan-fold-{mode}-end", timer);
            fold.PerformClick();
            var reopenTimer = Stopwatch.StartNew();
            while ((!drawingClip.Visible || drawingClip.Height != resultPlan.Height) &&
                reopenTimer.ElapsedMilliseconds < 1_000)
                await Task.Delay(20);
            if (fold.Text != "도면 접기" || !drawingClip.Visible || drawingClip.Height != resultPlan.Height)
                throw new InvalidOperationException(
                    $"도면을 다시 펼친 뒤 높이가 맞지 않습니다. {mode}: {fold.Text}, 표시 {drawingClip.Visible}, " +
                    $"틀 {drawingClip.Height}px, 도면 {resultPlan.Height}px.");
        }

        CaptureResultSummary(roundabout, roundExamples, roundRun);
        await CaptureResultPlanMotion(roundabout, roundExamples, roundRun);
        await CaptureFacilityMotion(workspace, log, (label, time, repaint) => SaveFrame(label, time, repaint: repaint));
        workspace.ShowAnalysis(roundabout);

        foreach (var reduced in new[] { false, true })
        {
            AppSettings.ReduceMotion = reduced;
            var mode = reduced ? "reduced" : "default";
            ResetMotionFixture(roundExamples);
            roundTabs.SelectedIndex = 0;
            Member<TabControl>(roundabout, "approachTabs").SelectedIndex = 0;
            var warning = DesktopTheme.Descendants(roundabout).OfType<Label>()
                .Single(label => label.AccessibleName == "허용 진입 차로 없음");
            var lanes = Member<DataGridView>(roundabout, "lanes");
            var allowed = lanes.Rows.Cast<DataGridViewRow>()
                .Where(row => row.Tag is (DataGridViewRow source, int _) && source.Index == 0)
                .SelectMany(row => row.Cells.Cast<DataGridViewCell>().Skip(3)).Where(cell => cell.Value is true).ToArray();
            if (allowed.Length == 0) throw new InvalidOperationException("회전교차로 경고 캡처에서 진입 차로를 찾지 못했습니다.");
            var card = warning.Parent!;
            for (var parent = card.Parent; parent is not null; parent = parent.Parent)
                if (parent is ScrollableControl { AutoScroll: true } scroll) scroll.ScrollControlIntoView(card);
            await Task.Delay(220);
            var height = DesktopTheme.Px(warning, 28);
            foreach (var show in new[] { true, false })
            foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 42), ("end", 240) })
            {
                foreach (var cell in allowed) cell.Value = show;
                await Task.Delay(220);
                var direction = show ? "open" : "close";
                var timer = Stopwatch.StartNew();
                foreach (var cell in allowed) cell.Value = !show;
                if (show && !warning.Text.Contains("받을 차로가 없습니다", StringComparison.Ordinal))
                    throw new InvalidOperationException("허용 차로를 제거한 이동류의 경고가 나타나지 않았습니다.");
                if (delay > 0) await Task.Delay(delay);
                if ((reduced || stage == "end") && (warning.Height != (show ? height : 0) || warning.Visible != show))
                    throw new InvalidOperationException($"차로 미배정 경고의 높이 또는 표시 상태가 다릅니다. {mode}/{direction}/{stage}");
                if (reduced || stage != "middle" || warning.Height > 0 && warning.Height < height)
                {
                    var frame = $"roundabout-lane-warning-{direction}-{mode}-{stage}";
                    var expectedHeight = warning.Height;
                    var origin = warning.PointToScreen(new(0, 0));
                    var sampleX = origin.X - workspace.Left + warning.Width - 8;
                    var sampleY = origin.Y - workspace.Top;
                    log.AppendLine($"차로 미배정 경고 · {mode}/{direction}/{stage} · {expectedHeight}px");
                    SaveFrame(frame, timer, repaint: card);
                    if (stage == "middle" && !reduced)
                    {
                        using var screenshot = new Bitmap(Path.Combine(folder, frame + ".png"));
                        var paintedHeight = Enumerable.Range(sampleY, height)
                            .Count(y => screenshot.GetPixel(sampleX, y).ToArgb() == warning.BackColor.ToArgb());
                        if (Math.Abs(paintedHeight - expectedHeight) > 1)
                            throw new InvalidOperationException(
                                $"차로 미배정 경고의 중간 캡처 높이가 다릅니다. {direction}: {paintedHeight}/{expectedHeight}px");
                    }
                }
                else
                    log.AppendLine($"차로 미배정 경고 · {direction} 중간 프레임을 건너뜀 ({timer.ElapsedMilliseconds} ms)");
            }
        }


        void CaptureResultSummary(RoundaboutWindow tool, ToolStripDropDownItem examples, ToolStripItem runAnalysis)
        {
            var wasReduced = AppSettings.ReduceMotion;
            try
            {
                foreach (var reduced in new[] { false, true })
                {
                    AppSettings.ReduceMotion = reduced;
                    ResetMotionFixture(examples);
                    workspace.Activate();
                    MotionClock.ElapsedMillisecondsForCheck = 0;
                    var time = Stopwatch.StartNew();
                    AnalysisRunButton.RunImmediately(runAnalysis);
                    workspace.Activate();
                    var summary = Member<KeyFigures>(tool, "keyFigures");
                    var motion = Member<MotionClock>(summary, "motion");
                    var summaryText = summary.AccessibleName;
                    if (!summary.Visible || summaryText is null || !summaryText.Contains("서비스수준", StringComparison.Ordinal))
                        throw new InvalidOperationException("결과 요약에 최종값이 바로 표시되지 않았습니다.");
                    var bounds = summary.Bounds;
                    var mode = reduced ? "reduced" : "default";
                    foreach (var (stage, sample) in new[] { ("start", 8), ("middle", 55), ("end", 230) })
                    {
                        MotionClock.ElapsedMillisecondsForCheck = sample;
                        summary.Refresh();
                        var appearance = motion.At(MotionClock.Normal, 0, MotionClock.Out);
                        if ((appearance < 1) != (!reduced && stage != "end") ||
                            summary.Bounds != bounds || summary.AccessibleName != summaryText)
                            throw new InvalidOperationException($"결과 요약 카드의 배경 전환 또는 값이 다릅니다. {mode}/{stage}, 진행 {appearance:0.000}, 창 활성 {MotionClock.IsOwnerActive(summary)}, 카드 위치 유지 {summary.Bounds == bounds}.");
                        SaveFrame($"result-summary-{mode}-{stage}", time, repaint: summary);
                    }
                }
            }
            finally
            {
                MotionClock.ElapsedMillisecondsForCheck = null;
                AppSettings.ReduceMotion = wasReduced;
            }
            log.AppendLine("통과 · 결과 요약 카드 배경 페이드와 즉시 표시되는 최종값");
        }

        async Task CaptureResultPlanMotion(RoundaboutWindow tool, ToolStripDropDownItem examples, ToolStripItem runAnalysis)
        {
            ResetMotionFixture(examples);
            AnalysisRunButton.RunImmediately(runAnalysis);
            var plan = Member<RoundaboutPlan>(tool, "resultPlan");
            var drawingClip = plan.Parent!;
            var card = drawingClip.Parent!;
            var metric = DesktopTheme.Descendants(card).OfType<ComboBox>().Single(box => box.AccessibleName == "도면 결과 표시");
            var fold = DesktopTheme.Descendants(card).OfType<Button>().Single(button => button.Text == "도면 접기");
            var previousLabels = typeof(RoundaboutPlan).GetField("precedingBadges",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            for (var ancestor = card.Parent; ancestor is not null; ancestor = ancestor.Parent)
                if (ancestor is ScrollableControl { AutoScroll: true } scroll) scroll.ScrollControlIntoView(card);
            workspace.Refresh();
            if (!plan.Visible || plan.BadgeValue?.Invoke(0) is not { Length: > 0 })
                throw new InvalidOperationException("회전교차로 결과 도면에 표시할 결과가 없습니다.");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 40), ("end", 150) })
                {
                    metric.SelectedIndex = 0;
                    await Task.Delay(145);
                    var clock = Stopwatch.StartNew();
                    metric.SelectedIndex = 1;
                    if (delay > 0) await Task.Delay(delay);
                    plan.Refresh();
                    if (plan.BadgeValue?.Invoke(0)?.EndsWith("초/대", StringComparison.Ordinal) != true)
                        throw new InvalidOperationException("도면 표시 항목이 바로 바뀌지 않았습니다.");
                    var hasOldLabels = previousLabels.GetValue(plan) is not null;
                    if ((reduced || stage == "end") && hasOldLabels ||
                        !reduced && stage == "middle" && clock.ElapsedMilliseconds < 100 && !hasOldLabels)
                        throw new InvalidOperationException($"도면 라벨 전환의 이전 라벨 상태가 다릅니다. {mode}/{stage}");
                    SaveFrame($"result-plan-metric-{mode}-{stage}", clock, repaint: card);
                }
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 55), ("end", 235) })
                {
                    var clock = Stopwatch.StartNew();
                    fold.PerformClick();
                    if (delay > 0) await Task.Delay(delay);
                    if (stage == "end" && !reduced)
                    {
                        var wait = Stopwatch.StartNew();
                        while ((drawingClip.Visible || drawingClip.Height != 0) && wait.ElapsedMilliseconds < 1_000)
                            await Task.Delay(16);
                    }
                    if (fold.Text != "도면 펼치기" ||
                        drawingClip.Visible || drawingClip.Height != 0)
                        throw new InvalidOperationException($"도면 접기 상태가 다릅니다. {mode}/{stage}, 높이 {drawingClip.Height}px, 표시 {drawingClip.Visible}.");
                    SaveFrame($"result-plan-fold-checkpoint-{mode}-{stage}", clock, repaint: card);
                    fold.PerformClick();
                    var reopening = Stopwatch.StartNew();
                    while ((!drawingClip.Visible || drawingClip.Height != plan.Height) && reopening.ElapsedMilliseconds < 1_000)
                        await Task.Delay(16);
                    if (!drawingClip.Visible || drawingClip.Height != plan.Height)
                        throw new InvalidOperationException("도면 펼치기 후 전체 높이가 복원되지 않았습니다.");
                }
            }
        }
    }
}
