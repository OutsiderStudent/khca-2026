using System.Diagnostics;
using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureMotionReview(WorkspaceWindow workspace, string folder, StringBuilder log)
    {
        workspace.WindowState = FormWindowState.Normal;
        workspace.Location = Point.Empty;
        workspace.Size = new Size(1280, 800);
        workspace.Activate();
        Cursor.Position = new Point(workspace.Right + 8, workspace.Bottom + 8);
        workspace.SnapshotTargets().Single(target => target.Name == nameof(PedestrianWindow)).Open();
        var active = workspace.ActiveAnalysis ?? throw new InvalidOperationException("보행자시설을 열 수 없습니다.");
        var examples = workspace.SnapshotToolbar()!.Items.OfType<ToolStripDropDownItem>()
            .Single(item => item.Text?.Contains("편람 예제", StringComparison.Ordinal) == true && item.HasDropDownItems);
        var tabs = Member<TabControl>(active, "mainTabs");
        var people = Member<(Label Caption, TextBox Box)>(active, "people").Box;
        var speed = Member<(Label Caption, TextBox Box)>(active, "speed").Box;
        var run = workspace.SnapshotCommand("분석 실행") ?? throw new InvalidOperationException("분석 실행 명령이 없습니다.");
        var previous = AppSettings.ReduceMotion;
        var previousWindowsAnimations = MotionClock.WindowsAnimationsForCheck;
        var previousMotionTime = MotionClock.ElapsedMillisecondsForCheck;
        var systemMotionAtStart = MotionClock.Allowed;
        var details = Member<FacilityDetails>(active, "speedDetails");
        using var frames = File.CreateText(Path.Combine(folder, "frames.tsv"));
        frames.AutoFlush = true;
        frames.WriteLine("파일\t경과 ms\t모션 사용 가능\t고정 모션 시점 ms");
        log.AppendLine($"러너 기본 모션 사용 가능 {systemMotionAtStart}. 캡처에서는 Windows 애니메이션 켜짐을 재현합니다.");
        MotionClock.WindowsAnimationsForCheck = true;
        try
        {
            using (var nativeTip = new ToolTip { ShowAlways = true, UseAnimation = false, UseFading = false })
            {
                // Bind to the same top-level workspace surface used by the native open-file check.
                var target = DesktopTheme.Descendants(workspace).OfType<DocumentTabStrip>().Single();
                await Task.Delay(230);
                nativeTip.SetToolTip(target, "합성 입력 도움말");
                nativeTip.Show("합성 입력 도움말", target, 12, -18, 3000);
                for (var attempt = 0; attempt < 20 && !MotionToolTip.HasVisibleNativeTip(); attempt++)
                    await Task.Delay(25);
                if (!MotionToolTip.HasVisibleNativeTip())
                    throw new InvalidOperationException("전환 전에 네이티브 입력 툴팁이 표시되어야 합니다.");
                workspace.SnapshotTargets().Single(target => target.Name == nameof(WeavingWindow)).Open();
                if (MotionToolTip.HasVisibleNativeTip())
                    throw new InvalidOperationException("분석 탭을 전환한 뒤 이전 입력 툴팁이 남았습니다.");
                workspace.ShowAnalysis(active);
                log.AppendLine("통과 · 분석 탭 전환에서 이전 네이티브 입력 툴팁 숨김");
            }
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                examples.DropDownItems[0].PerformClick();
                var startingVersion = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                run.PerformClick();
                if ((AnalysisPresentation.Get(active)?.ResultVersion ?? 0) <= startingVersion)
                    throw new InvalidOperationException("비교할 보행자시설 결과를 만들지 못했습니다.");
                tabs.SelectedIndex = 0;
                var elapsed = Stopwatch.StartNew();
                var status = DesktopTheme.Descendants(workspace).OfType<StatusStrip>()
                    .Where(strip => strip.Visible).SelectMany(strip => strip.Items.OfType<ToolStripStatusLabel>())
                    .First(item => item.Available && !item.IsLink);
                var originalMessage = status.Text;
                status.Text = "보행자시설 · 입력 확인";
                await Task.Delay(160);
                status.Text = "보행자시설 · 입력 확인 완료";
                elapsed.Restart();
                SaveFrame($"status-{mode}-start", elapsed);
                await Task.Delay(45);
                SaveFrame($"status-{mode}-middle", elapsed);
                await Task.Delay(125);
                SaveFrame($"status-{mode}-end", elapsed);
                status.Text = originalMessage;

                if (!people.Visible) throw new InvalidOperationException("보행량 입력칸이 보이지 않습니다.");
                foreach (var frame in new[] { ("start", 0), ("middle", 48), ("end", 160) })
                {
                    tabs.Focus();
                    await Task.Delay(140);
                    elapsed.Restart();
                    if (!people.Focus()) throw new InvalidOperationException("보행량 입력칸에 초점을 줄 수 없습니다.");
                    if (frame.Item2 > 0) await Task.Delay(frame.Item2);
                    SaveFrame($"focus-{mode}-{frame.Item1}", elapsed);
                }

                if (!details.CanToggle) throw new InvalidOperationException("보행 조건의 세부 조건이 보이지 않습니다.");
                var disclosureHeader = details.Controls.OfType<DisclosureHeader>().Single();
                for (var parent = details.Parent; parent is not null; parent = parent.Parent)
                    if (parent is ScrollableControl { AutoScroll: true } scroll)
                        scroll.ScrollControlIntoView(disclosureHeader);
                disclosureHeader.Focus();
                foreach (var frame in new[] { ("start", 0), ("middle", 82), ("end", 250) })
                {
                    details.SetExpanded(false);
                    await Task.Delay(220);
                    elapsed.Restart();
                    details.SetExpanded(true);
                    if (frame.Item2 > 0) await Task.Delay(frame.Item2);
                    SaveFrame($"disclosure-{mode}-{frame.Item1}", elapsed);
                }
                details.SetExpanded(false);
                await Task.Delay(240);
                var originalSpeed = speed.Text;
                var detailSummary = disclosureHeader.Controls.OfType<Label>().Single();
                var changedSpeed = (originalSpeed == "1.37" ? 1.43 : 1.37).ToString(CultureInfo.CurrentCulture);
                elapsed.Restart();
                speed.Text = changedSpeed;
                if (!detailSummary.Text.StartsWith("변경 1 · ", StringComparison.Ordinal))
                    throw new InvalidOperationException("세부 조건 변경 수가 한 건으로 바로 갱신되지 않았습니다.");
                SaveFrame($"detail-count-{mode}-start", elapsed);
                await Task.Delay(32);
                SaveFrame($"detail-count-{mode}-middle", elapsed);
                await Task.Delay(135);
                SaveFrame($"detail-count-{mode}-end", elapsed);
                speed.Text = originalSpeed;

                var volume = decimal.Parse(people.Text, NumberStyles.Number, CultureInfo.CurrentCulture);
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 36), ("end", 240) })
                {
                    people.Text = "-1";
                    run.PerformClick();
                    if (!FacilityInputError.HasInlineError(people))
                        throw new InvalidOperationException("보행량의 인라인 오류를 표시하지 못했습니다.");
                    elapsed.Restart();
                    if (delay > 0) await Task.Delay(delay);
                    var offset = FacilityInputError.OutlineOffset(people);
                    if (stage == "middle" && !reduced && offset == 0)
                    {
                        while (offset == 0 && elapsed.ElapsedMilliseconds < 80)
                        {
                            await Task.Delay(8);
                            offset = FacilityInputError.OutlineOffset(people);
                        }
                        if (offset == 0)
                            throw new InvalidOperationException("입력 오류의 중간 프레임에 테두리 이동이 없습니다.");
                    }
                    SaveFrame($"input-error-{mode}-{stage}", elapsed, repaint: people.Parent ?? people);
                    people.Text = volume.ToString(CultureInfo.CurrentCulture);
                    await Task.Delay(140);
                }
                if (!people.Focus()) throw new InvalidOperationException("보행량 수정에 포커스를 줄 수 없습니다.");
                people.Text = (volume + 360).ToString(CultureInfo.CurrentCulture);
                if (!Member<ComboBox>(active, "peak").Focus())
                    throw new InvalidOperationException("보행량 수정을 마칠 수 없습니다.");
                var before = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                elapsed.Restart();
                run.PerformClick();
                if ((AnalysisPresentation.Get(active)?.ResultVersion ?? 0) <= before)
                    throw new InvalidOperationException("강조 캡처를 위한 재분석에 실패했습니다.");
                elapsed.Restart();
                SaveFrame($"result-change-{mode}-start", elapsed);
                var figures = DesktopTheme.Descendants(active).OfType<KeyFigures>().Single(figure => figure.Visible);
                var finalFigure = figures.AccessibleName;
                if (string.IsNullOrWhiteSpace(finalFigure) || !finalFigure.Contains("서비스수준", StringComparison.Ordinal))
                    throw new InvalidOperationException("분석 직후 결과 카드에서 최종 수치를 읽을 수 없습니다.");
                SaveFrame($"result-arrival-{mode}-start", elapsed);
                await Task.Delay(46);
                SaveFrame($"result-arrival-{mode}-middle", elapsed);
                await Task.Delay(185);
                if (figures.AccessibleName != finalFigure)
                    throw new InvalidOperationException("결과 카드 전환 중 결과 값이 바뀌었습니다.");
                SaveFrame($"result-arrival-{mode}-end", elapsed);
                await Task.Delay(270);
                SaveFrame($"result-change-{mode}-middle", elapsed);
                await Task.Delay(1100);
                SaveFrame($"result-change-{mode}-end", elapsed);
            }

            workspace.SnapshotTargets().Single(target => target.Name == nameof(UnsignalizedWindow)).Open();
            var unsignalized = workspace.ActiveAnalysis as UnsignalizedWindow
                ?? throw new InvalidOperationException("비신호교차로를 열 수 없습니다.");
            Member<RadioButton>(unsignalized, "twoWayStop").Checked = true;
            var junctionSketch = DesktopTheme.Descendants(unsignalized).OfType<SignalPlanSketch>().Single();
            const System.Reflection.BindingFlags planFlags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var releasePointer = typeof(SignalPlanSketch).GetMethod("OnMouseUp", planFlags)!;
            var displayedAngle = typeof(SignalPlanSketch).GetMethod("MajorAxisAngle", planFlags)!;
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                workspace.Activate();
                junctionSketch.Refresh();
                var from = junctionSketch.DisplayedMajorAxis?.Invoke()
                    ?? throw new InvalidOperationException("주도로 화살표가 표시되지 않습니다.");
                var to = from == MajorAxis.EastWest ? MajorAxis.NorthSouth : MajorAxis.EastWest;
                var center = Point.Round(Member<PointF>(junctionSketch, "planCenter"));
                var timer = Stopwatch.StartNew();
                releasePointer.Invoke(junctionSketch, [new MouseEventArgs(MouseButtons.Left, 1, center.X, center.Y, 0)]);
                if (junctionSketch.DisplayedMajorAxis?.Invoke() != to)
                    throw new InvalidOperationException("주도로 변경이 즉시 적용되지 않았습니다.");
                var mode = reduced ? "reduced" : "default";
                SaveFrame($"major-axis-{mode}-start", timer);
                await Task.Delay(35);
                SaveFrame($"major-axis-{mode}-middle", timer);
                await Task.Delay(210);
                if ((double)displayedAngle.Invoke(junctionSketch, [to])! != (to == MajorAxis.EastWest ? 0 : 90))
                    throw new InvalidOperationException("회전한 주도로 화살표가 정해진 방향에 도달하지 않았습니다.");
                SaveFrame($"major-axis-{mode}-end", timer);
            }

            var stopChoice = Member<RadioButton>(unsignalized, "twoWayStop");
            var uncontrolledChoice = Member<RadioButton>(unsignalized, "uncontrolled");
            var axisOpacity = typeof(SignalPlanSketch).GetMethod("MajorAxisOpacity", planFlags)!;
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                foreach (var stopped in new[] { true, false })
                {
                    var previousChoice = stopped ? uncontrolledChoice : stopChoice;
                    var nextChoice = stopped ? stopChoice : uncontrolledChoice;
                    var transition = stopped ? "show" : "hide";
                    foreach (var (frame, delay) in new[] { ("start", 0), ("middle", 35), ("end", 225) })
                    {
                        previousChoice.Checked = true;
                        await Task.Delay(225);
                        var timer = Stopwatch.StartNew();
                        nextChoice.Checked = true;
                        if ((junctionSketch.DisplayedMajorAxis?.Invoke() is not null) != stopped)
                            throw new InvalidOperationException("운영 유형에 따른 주도로 표시 상태가 즉시 바뀌지 않았습니다.");
                        if (delay > 0) await Task.Delay(delay);
                        var opacity = (double)axisOpacity.Invoke(junctionSketch, null)!;
                        if ((reduced || frame == "end") && opacity != (stopped ? 1 : 0))
                            throw new InvalidOperationException("주도로 화살표 전환이 완료되지 않았습니다.");
                        if (!reduced && frame == "middle" && timer.ElapsedMilliseconds < 175 && (opacity is <= 0 or >= 1))
                            throw new InvalidOperationException("주도로 화살표의 중간 투명도가 표시되지 않았습니다.");
                        CheckChoiceSlide(previousChoice, nextChoice, reduced, frame, timer);
                        nextChoice.Parent!.Refresh();
                        SaveFrame($"control-type-{transition}-{mode}-{frame}", timer, repaint: junctionSketch);
                    }
                }
            }

            var directions = Member<TabControl>(unsignalized, "approachTabs");
            var newApproach = typeof(SignalPlanSketch).GetField("arrivingClock", planFlags)!;
            var oldApproach = typeof(SignalPlanSketch).GetField("approachFrame", planFlags)!;
            stopChoice.Checked = true;
            await Task.Delay(MotionClock.Normal);
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                workspace.Activate();
                var mode = reduced ? "reduced" : "default";
                foreach (var (action, approachCommandText, count) in new[]
                {
                    ("remove", "WB 접근로 삭제", 3), ("restore", "WB 접근로 복원 (4지)", 4),
                })
                {
                    using var menu = new ContextMenuStrip();
                    junctionSketch.EditApproachMenu?.Invoke(menu, SignalDirection.Westbound);
                    var command = menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == approachCommandText);
                    MotionClock.ElapsedMillisecondsForCheck = 8;
                    var timer = Stopwatch.StartNew();
                    command.PerformClick();
                    if (directions.TabCount != count || directions.TabPages.Cast<TabPage>().Any(tab => tab.Text == "WB") != (count == 4))
                        throw new InvalidOperationException("비신호교차로 접근로 탭 변경이 즉시 반영되지 않았습니다.");
                    foreach (var (stage, sample) in new[] { ("start", 8), ("middle", 48), ("end", 240) })
                    {
                        MotionClock.ElapsedMillisecondsForCheck = sample;
                        junctionSketch.Refresh();
                        var moving = newApproach.GetValue(junctionSketch) is not null || oldApproach.GetValue(junctionSketch) is not null;
                        if (moving != (!reduced && stage != "end"))
                            throw new InvalidOperationException($"비신호교차로 접근로 {action}/{mode}/{stage} 전환이 캡처 시점과 다릅니다.");
                        SaveFrame($"unsignalized-approach-{action}-{mode}-{stage}", timer, repaint: junctionSketch);
                    }
                    MotionClock.ElapsedMillisecondsForCheck = null;
                }
            }
            log.AppendLine("통과 · 비신호교차로 4→3→4지 접근로 탭과 도면 전환");

            var loadUnsignalized = typeof(UnsignalizedWindow).GetMethod("LoadInput", planFlags)!;
            var unsignalizedRun = workspace.SnapshotCommand("분석 실행") ??
                throw new InvalidOperationException("비신호교차로 분석 명령이 없습니다.");
            var unsignalizedResults = Member<TableLayoutPanel>(unsignalized, "resultOverview");
            var unsignalizedTabs = Member<TabControl>(unsignalized, "tabs");
            var unsignalizedTraffic = Member<DataGridView>(unsignalized, "traffic");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                loadUnsignalized.Invoke(unsignalized, [UnsignalizedExamples.Load(2), null, false]);
                unsignalizedRun.PerformClick();
                string? previousVolume = UnsignalizedSummary()[0, 0].Value?.ToString();
                unsignalizedTabs.SelectedIndex = 1;
                var turningVolume = unsignalizedTraffic[4, (int)Approach.South];
                turningVolume.Value = Convert.ToInt32(turningVolume.Value, CultureInfo.CurrentCulture) + 15;
                var timer = Stopwatch.StartNew();
                unsignalizedRun.PerformClick();
                var summary = UnsignalizedSummary();
                var changed = Member<Dictionary<(int Row, int Column), string>>(summary, "changed");
                if (summary[0, 0].Value?.ToString() == previousVolume ||
                    !changed.TryGetValue((0, 0), out var previousDisplay) || previousDisplay != previousVolume)
                    throw new InvalidOperationException("비신호교차로 요약의 변경 교통량이 강조되지 않았습니다.");
                var mode = reduced ? "reduced" : "default";
                SaveFrame($"unsignalized-result-changes-{mode}-start", timer, repaint: unsignalizedTabs);
                await Task.Delay(450);
                SaveFrame($"unsignalized-result-changes-{mode}-middle", timer, repaint: unsignalizedTabs);
                var wait = Stopwatch.StartNew();
                while (changed.Count > 0 && wait.ElapsedMilliseconds < 1500) await Task.Delay(25);
                if (changed.Count > 0)
                    throw new InvalidOperationException("비신호교차로 요약에 변경 강조가 남았습니다.");
                SaveFrame($"unsignalized-result-changes-{mode}-end", timer, repaint: unsignalizedTabs);
            }
            log.AppendLine("통과 · 비신호교차로의 새로운 결과표에서 이전 교통량과 달라진 칸을 강조");
            PresentationGrid UnsignalizedSummary() => unsignalizedResults.Controls.OfType<GroupBox>()
                .Single(card => card.Text == "교차로 요약").Controls.OfType<PresentationGrid>().Single();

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
                analyze.PerformClick();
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
                analyze.PerformClick();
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
                SaveFrame($"signal-result-changes-{mode}-start", timer, repaint: optimizedTabs);
                await Task.Delay(450);
                SaveFrame($"signal-result-changes-{mode}-middle", timer, repaint: optimizedTabs);
                var wait = Stopwatch.StartNew();
                while ((labels.Count > 0 || changes.Count > 0) && wait.ElapsedMilliseconds < 1_500)
                    await Task.Delay(25);
                if (labels.Count != 0 || changes.Count != 0)
                    throw new InvalidOperationException("신호 결과의 변경 강조가 시간이 지나도 남았습니다.");
                SaveFrame($"signal-result-changes-{mode}-end", timer, repaint: optimizedTabs);

                PresentationGrid ResultTable(string title) => signalResults.Controls.OfType<GroupBox>().Single(card => card.Text == title)
                    .Controls.OfType<PresentationGrid>().Single();
                static bool TryVolume(string? input, out int value) =>
                    int.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value);
            }
            loadSignal.Invoke(optimizedSignal, [SignalExamples.ManualIntersection(), null]);
            log.AppendLine("통과 · 신호 재분석 후 다시 구성한 요약·접근로 결과의 변경 교통량 강조");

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
                roundExamples.DropDownItems[0].PerformClick();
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
                    CheckChoiceSlide(miniChoice, twoLaneChoice, reduced, stage, timer);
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
                roundExamples.DropDownItems[0].PerformClick();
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
                roundExamples.DropDownItems[0].PerformClick();
                roundRun.PerformClick();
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
                roundRun.PerformClick();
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
                if (fold.Text != "도면 펼치기" || (drawingClip.Height == 0) != reduced)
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
            await CaptureClimbingSection();
            CaptureCorridorRows();
            await CaptureFacilityRows();
            await CaptureHighwayLaneBands();
            await CaptureLaneBands("connector", nameof(ConnectorWindow), "mainLanes", (ConnectorSketch plan) => plan.LaneMotionActive);
            await CaptureLaneBands("weaving", nameof(WeavingWindow), "mainUp", (WeavingSketch plan) => plan.LaneMotionActive);
            CaptureDiamondLinkBands();
            CaptureArterialDetailColumn();
            workspace.ShowAnalysis(roundabout);

            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                roundExamples.DropDownItems[0].PerformClick();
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

            workspace.ShowAnalysis(active);
            var tabStrip = Member<Control>(workspace, "tabStrip");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 37), ("end", 240) })
                {
                    workspace.NewDocument();
                    var closing = workspace.ActiveAnalysis;
                    if (closing is not PedestrianWindow || closing == active)
                        throw new InvalidOperationException("닫기 효과를 캡처할 분석 탭을 추가할 수 없습니다.");
                    workspace.NewDocument();
                    var neighbor = workspace.ActiveAnalysis;
                    if (neighbor is not PedestrianWindow || neighbor == closing)
                        throw new InvalidOperationException("이동을 캡처할 다음 분석 탭을 추가할 수 없습니다.");
                    workspace.ShowAnalysis(closing);
                    await Task.Delay(160);
                    var timer = Stopwatch.StartNew();
                    closing.Close();
                    if (!closing.IsDisposed) throw new InvalidOperationException("새 분석 탭을 닫을 수 없습니다.");
                    if (delay > 0) await Task.Delay(delay);
                    SaveFrame($"tab-close-{mode}-{stage}", timer, repaint: tabStrip);
                    neighbor.Close();
                    workspace.ShowAnalysis(active);
                    await Task.Delay(160);
                }
            }

            workspace.SnapshotTargets().Single(target => target.Name == nameof(SignalWindow)).Open();
            var signal = workspace.ActiveAnalysis as SignalWindow
                ?? throw new InvalidOperationException("PHF 효과를 확인할 신호교차로가 열리지 않았습니다.");
            var signalTabs = Member<TabControl>(signal, "tabs");
            var signalTraffic = Member<TabPage>(signal, "trafficPage");
            signalTabs.SelectedTab = signalTraffic;
            await Task.Delay(150);
            var phf = DesktopTheme.Descendants(signalTraffic).OfType<TextBox>()
                .Single(editor => editor.Visible && editor.AccessibleName == "PHF 일괄 적용");
            var approachPhf = DesktopTheme.Descendants(signalTraffic).OfType<ReferenceField>()
                .Single(field => field.Visible && field.FullLabel == "첨두시간계수 (PHF)").EditorControl;
            var applyPhf = DesktopTheme.Descendants(signalTraffic).OfType<Button>()
                .Single(button => button.Visible && button.Text == "모든 접근로에 적용");
            var undoPhf = DesktopTheme.Descendants(signalTraffic).OfType<Button>()
                .Single(button => button.Visible && button.Text == "일괄 적용 취소");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                var startValue = approachPhf.Text;
                phf.Text = "0.89";
                applyPhf.Focus();
                var timer = Stopwatch.StartNew();
                applyPhf.PerformClick();
                if (approachPhf.Text != "0.89" || !undoPhf.Enabled)
                    throw new InvalidOperationException("PHF 적용 결과와 되돌리기가 표시되지 않았습니다.");
                SaveFrame($"phf-apply-{mode}-start", timer);
                await Task.Delay(68);
                SaveFrame($"phf-apply-{mode}-middle", timer);
                await Task.Delay(210);
                SaveFrame($"phf-apply-{mode}-end", timer);
                var toast = signal.Controls.OfType<AnalysisToast>().Single();
                var undo = DesktopTheme.Descendants(toast).OfType<Button>().Single(button => button.Text == "취소");
                using (var image = new Bitmap(Path.Combine(folder, $"phf-apply-{mode}-end.png")))
                {
                    var corner = undo.PointToScreen(new Point(1, 1));
                    var pixel = image.GetPixel(corner.X - workspace.Left, corner.Y - workspace.Top);
                    if (pixel.R < 30 && pixel.G < 30 && pixel.B < 30)
                        throw new InvalidOperationException("PHF 알림의 취소 버튼 모서리에 검은 바탕이 그려졌습니다.");
                }
                undo.PerformClick();
                if (approachPhf.Text != startValue || !toast.IsDisposed)
                    throw new InvalidOperationException("PHF 변경값을 알림에서 한 번에 되돌리지 못했습니다.");
                await Task.Delay(160);
            }
            signalTabs.SelectedIndex = 0;
            var special = DesktopTheme.Descendants(signalTabs.SelectedTab!).OfType<ToggleSwitch>()
                .Single(toggle => toggle.Text == "녹색신호 도착률");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                for (var parent = special.Parent; parent is not null; parent = parent.Parent)
                    if (parent is ScrollableControl { AutoScroll: true } scroll)
                        scroll.ScrollControlIntoView(special);
                if (!special.Focus()) throw new InvalidOperationException("특수 입력에 포커스를 줄 수 없습니다.");
                var prior = special.Checked;
                var target = prior ? DesktopTheme.Surface : DesktopTheme.AccentTint;
                var timer = Stopwatch.StartNew();
                SendKeys.SendWait(" ");
                if (special.Checked == prior || reduced && special.BackColor != target)
                    throw new InvalidOperationException("특수 입력 상태나 모션 줄이기 색이 즉시 바뀌지 않았습니다.");
                SaveFrame($"special-row-{mode}-start", timer);
                await Task.Delay(32);
                SaveFrame($"special-row-{mode}-middle", timer);
                await Task.Delay(165);
                if (special.BackColor != target)
                    throw new InvalidOperationException("특수 입력의 최종 배경색이 맞지 않습니다.");
                SaveFrame($"special-row-{mode}-end", timer);
                SendKeys.SendWait(" ");
                if (special.Checked != prior) throw new InvalidOperationException("특수 입력을 원래대로 돌리지 못했습니다.");
                await Task.Delay(155);
            }
            workspace.ShowAnalysis(active);

            workspace.SnapshotTargets().Single(target => target.Name == nameof(HighwayWindow)).Open();
            var highway = workspace.ActiveAnalysis ?? throw new InvalidOperationException("고속도로 기본구간을 열 수 없습니다.");
            var laneEditor = Member<NumericUpDown>(highway, "lanes");
            var laneRows = (TableLayoutPanel)laneEditor.Parent!;
            var resetButton = laneRows.Controls.OfType<RoundedButton>().Single(button =>
                laneRows.GetRow(button) == laneRows.GetRow(laneEditor) && laneRows.GetColumn(button) == 2);
            for (var parent = laneEditor.Parent; parent is not null; parent = parent.Parent)
                if (parent is ScrollableControl { AutoScroll: true } scroll)
                    scroll.ScrollControlIntoView(laneEditor);
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                var original = laneEditor.Value;
                var fill = laneEditor.BackColor;
                laneEditor.Value = original < laneEditor.Maximum ? Math.Min(laneEditor.Maximum, original + laneEditor.Increment)
                    : Math.Max(laneEditor.Minimum, original - laneEditor.Increment);
                if (!resetButton.Visible) throw new InvalidOperationException("변경한 숫자에 기본값 복원 버튼이 표시되지 않습니다.");
                var timer = Stopwatch.StartNew();
                resetButton.PerformClick();
                if (laneEditor.Value != original || !laneEditor.ContainsFocus || laneEditor.BackColor == fill)
                    throw new InvalidOperationException("기본값, 포커스 또는 입력 강조가 즉시 적용되지 않았습니다.");
                if (resetButton.Visible == reduced || reduced && resetButton.ImageRotation != 0)
                    throw new InvalidOperationException($"기본값 복원 시작 상태가 기대와 다릅니다. {mode}");
                SaveFrame($"reset-default-{mode}-start", timer);
                await Task.Delay(35);
                if (reduced && (resetButton.Visible || resetButton.ImageRotation != 0))
                    throw new InvalidOperationException("모션 줄이기 상태에서 되돌리기 버튼이 회전했습니다.");
                if (!reduced && resetButton.Visible && resetButton.ImageRotation <= 0 && timer.ElapsedMilliseconds < MotionClock.Normal)
                    throw new InvalidOperationException("기본값 복원 중 표시된 버튼이 회전하지 않았습니다.");
                if (reduced || resetButton.Visible && resetButton.ImageRotation > 0)
                    SaveFrame($"reset-default-{mode}-middle", timer);
                else
                    log.AppendLine($"기본값 복원 · 중간 프레임을 건너뜀 ({timer.ElapsedMilliseconds} ms). 종료 상태를 검사합니다.");
                await Task.Delay(240);
                if (resetButton.Visible || resetButton.ImageRotation != 0 || laneEditor.BackColor != fill)
                    throw new InvalidOperationException("기본값 복원 효과가 끝난 뒤 입력 상태가 정리되지 않았습니다.");
                SaveFrame($"reset-default-{mode}-end", timer);
            }
            workspace.ShowAnalysis(active);

            tabs.SelectedIndex = 0;
            var caption = Member<(Label Caption, TextBox Box)>(active, "people").Caption;
            await Task.Delay(175);
            var originalInk = caption.ForeColor;
            var originalInput = people.Text;
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                workspace.ShowAnalysis(highway);
                await Task.Delay(150);
                var timer = Stopwatch.StartNew();
                workspace.ShowAnalysis(active);
                if (workspace.ActiveAnalysis != active || people.Text != originalInput || !people.Visible ||
                    (caption.ForeColor == originalInk) != reduced)
                    throw new InvalidOperationException("작업 탭 전환 중 입력 상태를 유지하거나 모션 줄이기를 적용하지 못했습니다.");
                SaveFrame($"document-content-{mode}-start", timer);
                await Task.Delay(32);
                SaveFrame($"document-content-{mode}-middle", timer);
                await Task.Delay(135);
                if (caption.ForeColor != originalInk) throw new InvalidOperationException("작업 탭의 글자색이 복구되지 않았습니다.");
                SaveFrame($"document-content-{mode}-end", timer);

                tabs.SelectedIndex = 1;
                await Task.Delay(160);
                timer.Restart();
                tabs.SelectedIndex = 0;
                for (var attempt = 0; !reduced && caption.ForeColor == originalInk && attempt < 3; attempt++)
                    await Task.Delay(10);
                if (!people.Visible || (caption.ForeColor == originalInk) != reduced)
                    throw new InvalidOperationException($"입력 하위 탭의 내용 전환이 기대와 다릅니다. 표시 {people.Visible}, 글자색 {caption.ForeColor}, 기본 {originalInk}, 설정 {mode}.");
                SaveFrame($"inner-tab-content-{mode}-start", timer);
                await Task.Delay(32);
                SaveFrame($"inner-tab-content-{mode}-middle", timer);
                await Task.Delay(135);
                if (caption.ForeColor != originalInk || people.Text != originalInput)
                    throw new InvalidOperationException("입력 탭의 글자색 또는 값이 복구되지 않았습니다.");
                SaveFrame($"inner-tab-content-{mode}-end", timer);

                var documentTimes = new List<double>();
                var innerTimes = new List<double>();
                for (var index = 0; index < 20; index++)
                {
                    var next = index % 2 == 0 ? highway : active;
                    timer.Restart();
                    workspace.ShowAnalysis(next);
                    documentTimes.Add(timer.Elapsed.TotalMilliseconds);
                    if (workspace.ActiveAnalysis != next) throw new InvalidOperationException("연속 전환에서 분석 탭 선택이 누락됐습니다.");
                    await Task.Yield();
                }
                for (var index = 0; index < 20; index++)
                {
                    var next = index % 2 == 0 ? 1 : 0;
                    timer.Restart();
                    tabs.SelectedIndex = next;
                    innerTimes.Add(timer.Elapsed.TotalMilliseconds);
                    if (tabs.SelectedIndex != next) throw new InvalidOperationException("연속 전환에서 입력·분석 결과 선택이 누락됐습니다.");
                    await Task.Yield();
                }
                log.AppendLine(FormattableString.Invariant($"연속 20회 탭 전환 ms · {mode} · 작업 창 합계 {documentTimes.Sum():0.0}, 최대 {documentTimes.Max():0.0} · 내부 탭 합계 {innerTimes.Sum():0.0}, 최대 {innerTimes.Max():0.0}"));
            }

            var selectionTree = Member<TreeView>(workspace, "navigation");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                workspace.ShowAnalysis(active);
                await Task.Delay(250);
                var previousRow = workspace.SnapshotNavigationSelectionBounds;
                var timer = Stopwatch.StartNew();
                workspace.ShowAnalysis(signal);
                var start = workspace.SnapshotNavigationSelectionBounds;
                SaveFrame($"navigation-selection-{mode}-start", timer, repaint: selectionTree);
                await Task.Delay(48);
                SaveFrame($"navigation-selection-{mode}-middle", timer, repaint: selectionTree);
                await Task.Delay(210);
                var end = workspace.SnapshotNavigationSelectionBounds;
                SaveFrame($"navigation-selection-{mode}-end", timer, repaint: selectionTree);
                if (start.IsEmpty || end.IsEmpty || previousRow.IsEmpty || previousRow == end ||
                    (reduced ? start != end : start == end))
                    throw new InvalidOperationException($"도구 선택 배경의 {mode} 시작·종료 위치가 기대와 다릅니다. {start} → {end}");
            }
            workspace.ShowAnalysis(active);

            var help = workspace.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "도움말");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                var timer = Stopwatch.StartNew();
                help.ShowDropDown();
                var opacity = help.DropDown.Opacity;
                SaveFrame($"menu-{mode}-start", timer, includePopups: true);
                await Task.Delay(25);
                SaveFrame($"menu-{mode}-middle", timer, includePopups: true);
                await Task.Delay(140);
                SaveFrame($"menu-{mode}-end", timer, includePopups: true);
                if (!help.DropDown.Visible || Math.Abs(help.DropDown.Opacity - 1) > .01 ||
                    (reduced ? opacity < .99 : opacity >= .99))
                    throw new InvalidOperationException($"도움말의 {mode} 목록 투명도가 기대와 다릅니다. {opacity:F2}");
                help.HideDropDown();
            }

            var movementDirectory = Directory.CreateTempSubdirectory("khca-movement-motion-");
            foreach (var legs in new[] { 4, 6 })
            {
                var fixture = Path.Combine(movementDirectory.FullName, $"합성 {legs}지.khca26");
                var input = legs == 4 ? SignalExamples.ManualIntersection() : SignalFiveLegGeometry.NewSingleApproachPlan(6);
                SignalFiles.Write(fixture, input);
                workspace.ShowAnalysis(signal);
                workspace.NewDocument();
                var movement = workspace.ActiveAnalysis as SignalWindow
                    ?? throw new InvalidOperationException("이동 모션을 확인할 새 신호 문서가 열리지 않았습니다.");
                movement.Open(fixture);
                var phasePage = Member<TabPage>(movement, "phasePage");
                Member<TabControl>(movement, "tabs").SelectedTab = phasePage;
                await Task.Delay(240);

                foreach (var reduced in new[] { false, true })
                {
                    AppSettings.ReduceMotion = reduced;
                    var mode = reduced ? "reduced" : "default";
                    if (legs == 4)
                    {
                        var cards = DesktopTheme.Descendants(phasePage).OfType<PhaseCardStrip>().Single(strip => strip.Visible);
                        var sketch = Member<SignalPlanSketch>(movement, "phaseSketch");
                        cards.FocusTime(0, 0);
                        await Task.Delay(240);
                        var guideTime = Stopwatch.StartNew();
                        cards.FocusTime(1, 0);
                        if (Member<DataGridView>(movement, "phases").CurrentCell?.RowIndex != 1)
                            throw new InvalidOperationException("도면 전환을 검사할 2현시가 선택되지 않았습니다.");
                        for (var parent = sketch.Parent; parent is not null; parent = parent.Parent)
                            if (parent is ScrollableControl { AutoScroll: true } scroll)
                                scroll.ScrollControlIntoView(sketch);
                        var drawing = sketch.RectangleToScreen(sketch.ClientRectangle);
                        if (!workspace.RectangleToScreen(workspace.ClientRectangle).Contains(drawing))
                            throw new InvalidOperationException("현시 화살표의 시작·중간·끝을 찍을 도면이 창 밖입니다.");
                        SaveFrame($"phase-guides-{mode}-start", guideTime);
                        await Task.Delay(42);
                        SaveFrame($"phase-guides-{mode}-middle", guideTime);
                        await Task.Delay(200);
                        SaveFrame($"phase-guides-{mode}-end", guideTime);
                    }
                    var selected = DesktopTheme.Descendants(phasePage).First(control => control.Visible && control.Enabled &&
                        (legs == 4 && control.GetType().Name == "MovementTile" && control.AccessibleName?.EndsWith(" 직진") == true ||
                         legs == 6 && control.GetType().Name == "FiveMovementTile" && control is CheckBox { AutoCheck: true }));
                    var name = selected.AccessibleName;
                    var selectedKind = selected.GetType().Name;
                    string ReadState(Control control) => control is CheckBox box ? box.Checked.ToString() : control.AccessibleDescription ?? "";
                    Control FindTile() => DesktopTheme.Descendants(phasePage).First(control => control.Visible &&
                        control.GetType().Name == selectedKind && control.AccessibleName == name);
                    if (!selected.Focus()) throw new InvalidOperationException($"{legs}지 이동 칸에 포커스를 줄 수 없습니다.");
                    var originalState = ReadState(selected);
                    var timer = Stopwatch.StartNew();
                    SendKeys.SendWait(" ");
                    if (ReadState(FindTile()) == originalState)
                        throw new InvalidOperationException($"{legs}지 이동 칸의 허용·정지 상태가 바뀌지 않았습니다.");
                    SaveFrame($"movement-{legs}-{mode}-start", timer);
                    await Task.Delay(30);
                    SaveFrame($"movement-{legs}-{mode}-middle", timer);
                    await Task.Delay(150);
                    SaveFrame($"movement-{legs}-{mode}-end", timer);
                    FindTile().Focus();
                    SendKeys.SendWait(" ");
                    if (ReadState(FindTile()) != originalState)
                        throw new InvalidOperationException($"{legs}지 이동 칸의 변경을 원래 상태로 되돌리지 못했습니다.");
                    await Task.Delay(180);
                }
            }
            workspace.ShowAnalysis(active);

            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                using var picker = new AnalysisToolDialog(Member<TreeView>(workspace, "navigation").Nodes);
                Exception? pickerError = null;
                picker.Shown += async (_, _) =>
                {
                    try
                    {
                        await Task.Delay(240);
                        var group = DesktopTheme.Descendants(picker).OfType<AnalysisToolDialog.AccordionHeader>().Last();
                        var timer = Stopwatch.StartNew();
                        group.PerformClick();
                        SaveFrame($"tool-picker-{mode}-start", timer, includePopups: true);
                        await Task.Delay(45);
                        SaveFrame($"tool-picker-{mode}-middle", timer, includePopups: true);
                        await Task.Delay(210);
                        SaveFrame($"tool-picker-{mode}-end", timer, includePopups: true);
                        if (!group.Expanded || !DesktopTheme.Descendants(picker).OfType<AnalysisToolDialog.ToolButton>()
                            .Any(button => button.Visible && button.Text.Contains("자전거도로") && button.Text.Contains("검증 전")))
                            throw new InvalidOperationException("분석 도구 선택에서 기타시설과 검증 상태를 열지 못했습니다.");
                    }
                    catch (Exception error) { pickerError = error; }
                    finally { picker.Close(); }
                };
                picker.ShowDialog(workspace);
                if (pickerError is not null) throw new InvalidOperationException("분석 도구 선택 모션 검사 실패", pickerError);
            }

            const int stepIndex = 37;
            var calculationSteps = Enumerable.Range(1, 45).Select(index =>
                new CalculationDialog.Step($"{index}단계 산정 항목", "합성 검토", $"{index} × 2", $"{index * 2} 대/시")).ToArray();
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 48), ("end", 245) })
                {
                    using var calculation = new CalculationDialog(new("긴 계산 과정", "선택 단계 표시 및 키보드 검사",
                        calculationSteps, stepIndex, Facility: true));
                    Exception? calculationError = null;
                    calculation.Shown += async (_, _) =>
                    {
                        try
                        {
                            var timer = Stopwatch.StartNew();
                            if (delay == 0) await Task.Yield();
                            else await Task.Delay(delay);
                            var steps = DesktopTheme.Descendants(calculation).OfType<PresentationGrid>().Single();
                            if (!workspace.Bounds.Contains(calculation.Bounds) || ((reduced || stage == "end") &&
                                (steps.CurrentRow?.Index != stepIndex || !steps.Rows[stepIndex].Displayed)))
                                throw new InvalidOperationException("선택한 단계와 계산 과정 창이 기대한 위치에 없습니다.");
                            if (!reduced && stage == "start" && steps.FirstDisplayedScrollingRowIndex != 0)
                                throw new InvalidOperationException("계산 과정의 일반 모션은 표 위쪽에서 시작해야 합니다.");
                            log.AppendLine($"계산 과정 · {mode}/{stage} · 첫 표시 행 {steps.FirstDisplayedScrollingRowIndex + 1}, 선택 행 {steps.CurrentRow?.Index + 1}");
                            SaveFrame($"calculation-step-{mode}-{stage}", timer, includePopups: true, repaint: calculation);
                        }
                        catch (Exception error) { calculationError = error; }
                        finally { calculation.Close(); }
                    };
                    calculation.ShowDialog(workspace);
                    if (calculationError is not null)
                        throw new InvalidOperationException($"계산 과정 모션 검사 실패 · {mode}/{stage}", calculationError);
                }
            }

            workspace.SnapshotTargets().Single(target => target.Name == nameof(ArterialWindow)).Open();
            var arterial = workspace.ActiveAnalysis as ArterialWindow ??
                throw new InvalidOperationException("간선도로 분석 화면이 열리지 않았습니다.");
            var arterialInput = ArterialExamples.Load(1);
            var arterialFixture = Path.Combine(movementDirectory.FullName, "간선도로 기준 강조.khca26");
            ArterialFiles.Write(arterialFixture, arterialInput);
            arterial.Open(arterialFixture);
            var criteria = Member<PresentationGrid>(arterial, "criteria");
            var grade = ArterialAnalysis.Calculate(arterialInput).Los;
            var runArterial = workspace.SnapshotCommand("분석 실행") ??
                throw new InvalidOperationException("간선도로 분석 실행 명령이 없습니다.");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                var timer = Stopwatch.StartNew();
                runArterial.PerformClick();
                var highlighted = Member<int>(criteria, "linkedRow");
                if (!criteria.Visible || highlighted < 0 || !Equals(criteria.Rows[highlighted].Cells[0].Value, grade))
                    throw new InvalidOperationException("간선도로 결과 등급과 강조 행이 일치해야 합니다.");
                SaveFrame($"arterial-criterion-{mode}-start", timer);
                await Task.Delay(110);
                SaveFrame($"arterial-criterion-{mode}-middle", timer);
                await Task.Delay(1_020);
                if (Member<int>(criteria, "linkedRow") >= 0)
                    throw new InvalidOperationException("간선도로 기준 행 강조가 끝난 뒤 남았습니다.");
                SaveFrame($"arterial-criterion-{mode}-end", timer);
            }
            workspace.ShowAnalysis(active);

            workspace.SnapshotTargets().Single(target => target.Name == nameof(CorridorWindow)).Open();
            var corridor = workspace.ActiveAnalysis as CorridorWindow ??
                throw new InvalidOperationException("고속도로 종합분석 화면이 열리지 않았습니다.");
            var corridorInput = new CorridorInput
            {
                Name = "합성 18개 기본구간",
                Segments = Enumerable.Range(1, 18).Select(index =>
                    new CorridorSegment { Name = $"소구간 {index}", LengthM = 500, Main = 3100 }).ToArray(),
            };
            var corridorFixture = Path.Combine(movementDirectory.FullName, "합성 18개 기본구간.khca26");
            CorridorFiles.Write(corridorFixture, corridorInput);
            var corridorSketch = Member<CorridorSketch>(corridor, "sketch");
            var corridorGrid = Member<PresentationGrid>(corridor, "outputTable");
            var corridorRun = workspace.SnapshotCommand("분석 실행") ??
                throw new InvalidOperationException("고속도로 종합분석 실행 명령이 없습니다.");
            var selectSegment = typeof(CorridorSketch).GetMethod("OnMouseUp", planFlags)!;
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 72), ("end", 340) })
                {
                    corridor.Open(corridorFixture);
                    if (!string.Equals(((IAnalysisDocument)corridor).DocumentPath, corridorFixture, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("고속도로 종합분석의 합성 소구간 파일을 열지 못했습니다.");
                    var ribbonTimer = Stopwatch.StartNew();
                    corridorRun.PerformClick();
                    if (!corridorSketch.Visible || corridorGrid.Rows.Count != corridorInput.Segments.Length)
                        throw new InvalidOperationException($"고속도로 종합분석: 도면 표시 {corridorSketch.Visible}, 결과 {corridorGrid.Rows.Count}행 (기대 {corridorInput.Segments.Length}행).");
                    if (delay > 0) await Task.Delay(delay);
                    SaveFrame($"corridor-ribbon-{mode}-{stage}", ribbonTimer);
                }
                var timer = Stopwatch.StartNew();
                selectSegment.Invoke(corridorSketch,
                    [new MouseEventArgs(MouseButtons.Left, 1, corridorSketch.Width - 20, 49, 0)]);
                var lastRow = corridorInput.Segments.Length - 1;
                if (corridorGrid.CurrentRow?.Index != lastRow || reduced && !corridorGrid.Rows[lastRow].Displayed)
                    throw new InvalidOperationException("도면의 마지막 소구간에서 같은 결과 행으로 이동해야 합니다.");
                SaveFrame($"corridor-linked-row-{mode}-start", timer);
                await Task.Delay(70);
                SaveFrame($"corridor-linked-row-{mode}-middle", timer, repaint: corridorGrid);
                await Task.Delay(160);
                if (!corridorGrid.Rows[lastRow].Displayed)
                    throw new InvalidOperationException("연결된 마지막 결과 행이 표에 보이지 않습니다.");
                SaveFrame($"corridor-linked-row-{mode}-end", timer);
            }
            workspace.ShowAnalysis(active);

            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 45), ("end", 155) })
                {
                    SignalTurn[] markings = [SignalTurn.Left, SignalTurn.Through];
                    using var picker = new LaneMarkingDialog("SB", markings.Length, 0, batch: true,
                        LaneMarkingDialog.StandardChoices, index => markings[index], (index, turn) => markings[index] = turn);
                    Exception? pickerError = null;
                    picker.Shown += async (_, _) =>
                    {
                        try
                        {
                            await Task.Delay(245);
                            var timer = Stopwatch.StartNew();
                            picker.Pick(SignalTurn.Right);
                            if (picker.Lane != 1 || markings[0] != SignalTurn.Right ||
                                !Member<Label>(picker, "heading").Text.Contains("2차로", StringComparison.Ordinal))
                                throw new InvalidOperationException("노면표시 적용과 다음 차로 제목이 즉시 반영되지 않았습니다.");
                            if (delay > 0) await Task.Delay(delay);
                            SaveFrame($"lane-marking-picker-{mode}-{stage}", timer, includePopups: true, repaint: picker);
                        }
                        catch (Exception error) { pickerError = error; }
                        finally { picker.Close(); }
                    };
                    picker.ShowDialog(workspace);
                    if (pickerError is not null)
                        throw new InvalidOperationException($"노면표시 차로 변경 모션 검사 실패 · {mode}/{stage}", pickerError);
                }
            }

            foreach (var (tool, selectorName, label) in new[]
            {
                (nameof(WeavingWindow), "facility", "weaving"),
                (nameof(ConnectorWindow), "type", "connector"),
            })
            {
                workspace.SnapshotTargets().Single(target => target.Name == tool).Open();
                var facility = workspace.ActiveAnalysis ??
                    throw new InvalidOperationException($"{tool} 분석 화면이 열리지 않았습니다.");
                var selector = Member<ComboBox>(facility, selectorName);
                var diagram = Member<Control>(facility, "sketch");
                foreach (var reduced in new[] { false, true })
                {
                    AppSettings.ReduceMotion = reduced;
                    var mode = reduced ? "reduced" : "default";
                    foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 55), ("end", 226) })
                    {
                        selector.SelectedIndex = 0;
                        diagram.Refresh();
                        await Task.Delay(210);
                        var timer = Stopwatch.StartNew();
                        selector.SelectedIndex = 1;
                        var inputLayoutMs = timer.Elapsed.TotalMilliseconds;
                        diagram.Refresh();
                        if (!diagram.Visible || selector.SelectedIndex != 1)
                            throw new InvalidOperationException($"{tool} 선택 변경과 도면이 함께 반영되어야 합니다.");
                        if (stage == "start")
                            log.AppendLine(FormattableString.Invariant(
                                $"{label} · {mode} · 입력 형식 변경 {inputLayoutMs:F1} ms, 도면 새로 그리기까지 {timer.Elapsed.TotalMilliseconds:F1} ms"));
                        if (delay > 0) await Task.Delay(delay);
                        SaveFrame($"{label}-diagram-{mode}-{stage}", timer, repaint: stage == "end" ? null : diagram);
                    }
                }
            }
            workspace.ShowAnalysis(active);

            var threshold = workspace.SnapshotNavigationHeight;
            var layout = Member<SplitContainer>(workspace, "layout");
            var expandedWidth = Member<int>(workspace, "expandedNavigationWidth");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                var size = new Size(1280, threshold + DesktopTheme.Px(workspace, 20));
                var widths = new List<int>();
                // Start the transition separately for each frame. Encoding the preceding PNG can outlast the slide.
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 37), ("end", 240) })
                {
                    var needsIntermediate = stage == "middle" && !reduced;
                    var attempts = needsIntermediate ? 3 : 1;
                    for (var attempt = 1; attempt <= attempts; attempt++)
                    {
                        workspace.Height = threshold - 1;
                        await Task.Delay(240);
                        var compactWidth = layout.SplitterDistance;
                        if (!workspace.SnapshotCompactNavigation) throw new InvalidOperationException("아이콘 모드에 진입하지 못했습니다.");
                        var timer = Stopwatch.StartNew();
                        workspace.Size = size;
                        if (needsIntermediate)
                        {
                            // Sample early on a loaded runner. Painting uses the real motion clock even if WM_TIMER is delayed.
                            workspace.SnapshotUpdateNavigationWidth();
                            var minimumIntermediate = widths[0] + 5;
                            while (layout.SplitterDistance < minimumIntermediate && timer.ElapsedMilliseconds < 120)
                            {
                                await Task.Delay(5);
                                workspace.SnapshotUpdateNavigationWidth();
                            }
                            if (layout.SplitterDistance < minimumIntermediate || layout.SplitterDistance >= expandedWidth)
                            {
                                if (attempt == attempts)
                                    throw new InvalidOperationException("도구 목록 전환 중간 프레임을 세 번의 시도에서 확보하지 못했습니다.");
                                log.AppendLine($"도구 목록 중간 프레임 재촬영 · {timer.ElapsedMilliseconds}ms, {layout.SplitterDistance}px");
                                continue;
                            }
                        }
                        else if (delay > 0) await Task.Delay(delay);
                        widths.Add(layout.SplitterDistance);
                        log.AppendLine($"도구 목록 전환 · {mode} {stage} · 폭 {widths[^1]}px (아이콘 모드 {compactWidth}px)");
                        SaveFrame($"navigation-{mode}-{stage}", timer, size, repaint: layout);
                        break;
                    }
                }
                if (reduced ? widths.Any(width => width != widths[^1]) : widths[0] >= widths[1] || widths[1] >= widths[2])
                    throw new InvalidOperationException($"도구 목록의 {mode} 전환이 기대한 폭과 다릅니다 ({string.Join(", ", widths)}px).");
                workspace.Size = new Size(1280, 800);
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 36), ("end", 150) })
                {
                    workspace.SnapshotLeaveNavigation();
                    await Task.Delay(150);
                    var hoverTimer = Stopwatch.StartNew();
                    var hover = workspace.SnapshotHoverTool(nameof(HighwayWindow));
                    if (delay > 0) await Task.Delay(delay);
                    var amount = hover();
                    var matches = reduced ? amount == 1 : stage switch
                    {
                        "start" => amount < 1,
                        "middle" => amount is > 0 and < 1,
                        _ => amount == 1,
                    };
                    if (!matches)
                        throw new InvalidOperationException($"도구 항목 호버 배경이 기대와 다릅니다. {mode}/{stage} · {amount:0.000} ({hoverTimer.ElapsedMilliseconds} ms)");
                    SaveFrame($"navigation-hover-{mode}-{stage}", hoverTimer, repaint: layout.Panel1);
                    workspace.SnapshotLeaveNavigation();
                    await Task.Delay(150);
                    if (hover() != 0)
                        throw new InvalidOperationException($"포인터가 떠난 도구 항목의 호버 배경이 남았습니다. {mode}");
                }
            }
        }
        finally
        {
            MotionClock.WindowsAnimationsForCheck = previousWindowsAnimations;
            MotionClock.ElapsedMillisecondsForCheck = previousMotionTime;
            AppSettings.ReduceMotion = previous;
        }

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
                        SaveFrame($"{key}-lanes-{name}-{mode}-{stage}", elapsed, repaint: plan);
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
                    SaveFrame($"diamond-link-lanes-{mode}-{stage}", elapsed, repaint: preview);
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
                    SaveFrame($"arterial-detail-column-{mode}-{stage}", elapsed, repaint: grid);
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
                        SaveFrame($"highway-lanes-{operation}-{mode}-{stage}", elapsed, repaint: plan);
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
                        SaveFrame($"{name}-{action}-{mode}-{stage}", timer, repaint: target);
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
                        SaveFrame($"corridor-row-{name}-{mode}-{stage}", timer, repaint: grid);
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
                    SaveFrame($"twolane-climbing-{style}-{stage}", clock);
                }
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
                    examples.DropDownItems[0].PerformClick();
                    workspace.Activate();
                    MotionClock.ElapsedMillisecondsForCheck = 0;
                    var time = Stopwatch.StartNew();
                    runAnalysis.PerformClick();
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
            examples.DropDownItems[0].PerformClick();
            runAnalysis.PerformClick();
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
                        (reduced || stage == "end") && (drawingClip.Visible || drawingClip.Height != 0) ||
                        !reduced && stage == "middle" && clock.ElapsedMilliseconds < 175 &&
                            (drawingClip.Height <= 0 || drawingClip.Height >= plan.Height))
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

        static void CheckChoiceSlide(RadioButton previous, RadioButton next, bool reduced, string stage, Stopwatch timer)
        {
            var selection = ((JunctionInputLayout.ChoiceRadio)next).Selection?.Bounds ?? Rectangle.Empty;
            if (!next.Checked || ((reduced || stage == "end") && selection != next.Bounds))
                throw new InvalidOperationException($"선택 배경이 {next.Text}에 도달하지 않았습니다.");
            if (!reduced && stage == "middle" && timer.ElapsedMilliseconds < 175 &&
                (selection == previous.Bounds || selection == next.Bounds))
                throw new InvalidOperationException($"{previous.Text}에서 {next.Text}로 이동하는 중간 배경이 없습니다.");
        }

        void SaveFrame(string label, Stopwatch time, Size? expected = null, bool includePopups = false, Control? repaint = null)
        {
            var size = expected ?? new Size(1280, 800);
            if (workspace.DeviceDpi != 96 || workspace.Size != size ||
                !Screen.FromControl(workspace).Bounds.Contains(workspace.Bounds))
                throw new InvalidOperationException($"모션 캡처에 96 DPI, {size.Width}×{size.Height} Windows 화면이 필요합니다. {workspace.Bounds}");
            frames.WriteLine(FormattableString.Invariant($"{label}.png\t{time.Elapsed.TotalMilliseconds:0.0}\t{MotionClock.Allowed}\t{MotionClock.ElapsedMillisecondsForCheck}"));
            Save(workspace, folder, label, log, includePopups: includePopups, repaint: repaint);
        }
    }
}
