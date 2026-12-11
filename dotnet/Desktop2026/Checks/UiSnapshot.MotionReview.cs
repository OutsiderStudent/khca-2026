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
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                var elapsed = new Stopwatch();
                Exception? dialogError = null;
                var closeEvents = 0;
                var middleCaptured = false;
                using var dialog = new AppMessage.MessageDialog("변경한 입력값을 저장할까요?", "저장 확인",
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
                dialog.FormClosing += (_, _) => closeEvents++;
                dialog.Shown += async (_, _) =>
                {
                    try
                    {
                        await Task.Yield();
                        elapsed.Start();
                        foreach (var (stage, sample) in new[] { ("start", 0), ("middle", 35), ("end", MotionClock.Normal) })
                        {
                            MotionClock.ElapsedMillisecondsForCheck = sample;
                            bool ValidFrame() => reduced || stage == "end" ?
                                dialog.SnapshotEntranceScale is null && dialog.Opacity == 1 :
                                stage == "start" ? dialog.SnapshotEntranceScale == .96 :
                                dialog.SnapshotEntranceScale is > .96 and < 1;
                            for (var attempt = 0; !ValidFrame() && attempt < 20; attempt++) await Task.Delay(16);
                            if (!ValidFrame() || Form.ActiveForm != dialog ||
                                dialog.AcceptButton is not Control { Focused: true })
                                throw new InvalidOperationException($"저장 확인창 열기 검사 · {mode}/{stage} · 배율 {dialog.SnapshotEntranceScale:0.000}, 활성 {Form.ActiveForm == dialog}");
                            SaveFrame($"confirmation-open-{mode}-{stage}", elapsed, includePopups: true, repaint: dialog, expectedDialog: dialog);
                        }
                        SaveFrame($"confirmation-close-{mode}-start", elapsed, includePopups: true, repaint: dialog, expectedDialog: dialog);
                        MotionClock.ElapsedMillisecondsForCheck = 0;
                        DesktopTheme.Descendants(dialog).OfType<Button>()
                            .Single(button => button.DialogResult == DialogResult.No).PerformClick();
                        if (reduced) return;
                        for (var attempt = 0; closeEvents == 0 && attempt < 20; attempt++) await Task.Delay(15);
                        MotionClock.ElapsedMillisecondsForCheck = 35;
                        for (var attempt = 0; dialog.Opacity == 1 && attempt < 20; attempt++) await Task.Delay(15);
                        if (!dialog.Visible || dialog.Opacity is <= 0 or >= 1)
                            throw new InvalidOperationException("저장 확인창 닫기 중간 프레임이 없습니다.");
                        SaveFrame($"confirmation-close-{mode}-middle", elapsed, includePopups: true, repaint: dialog, expectedDialog: dialog);
                        middleCaptured = true;
                    }
                    catch (Exception error) { dialogError = error; }
                    finally
                    {
                        MotionClock.ElapsedMillisecondsForCheck = MotionClock.Short;
                        if (dialogError is not null && closeEvents == 0) dialog.Close();
                    }
                };
                MotionClock.ElapsedMillisecondsForCheck = 0;
                var answer = dialog.ShowDialog(workspace);
                MotionClock.ElapsedMillisecondsForCheck = null;
                if (dialogError is not null || answer != DialogResult.No || closeEvents != 1 || !reduced && !middleCaptured)
                    throw new InvalidOperationException($"저장 확인창 닫기 검사 · {mode} · {answer} · 닫기 {closeEvents}회", dialogError);
                if (reduced) SaveFrame($"confirmation-close-{mode}-middle", elapsed, repaint: workspace);
                SaveFrame($"confirmation-close-{mode}-end", elapsed, repaint: workspace);
            }
            log.AppendLine("통과 · 저장 안 함 선택 유지, 닫기 통지 1회, 모션 줄이기 적용");

            using (var scrollCard = new Panel
            {
                AutoScroll = true, AutoScrollMinSize = new Size(390, 610),
                BackColor = DesktopTheme.Surface, Bounds = new Rectangle(350, 255, 420, 220),
            })
            {
                using var top = new Button { Text = "접근로 교통 입력", Location = new Point(12, 15), Size = new Size(145, 34) };
                using var bottom = new TextBox { Text = "-1", AccessibleName = "보행량", Location = new Point(14, 550), Width = 170 };
                scrollCard.Controls.Add(top);
                scrollCard.Controls.Add(bottom);
                workspace.Controls.Add(scrollCard);
                scrollCard.BringToFront();
                foreach (var reduced in new[] { false, true })
                {
                    AppSettings.ReduceMotion = reduced;
                    var mode = reduced ? "reduced" : "default";
                    top.Focus();
                    scrollCard.AutoScrollPosition = Point.Empty;
                    MotionClock.ElapsedMillisecondsForCheck = 0;
                    var elapsed = Stopwatch.StartNew();
                    new FacilityInputError("보행량은 0 이상이어야 합니다.", bottom).FocusField();
                    var initialY = scrollCard.AutoScrollPosition.Y;
                    if (bottom.Focused == false || (reduced ? initialY >= 0 : initialY != 0))
                        throw new InvalidOperationException($"오류 칸 스크롤 시작 · {mode} · 초점 {bottom.Focused}, 위치 {initialY}");
                    SaveFrame($"error-reveal-scroll-{mode}-start", elapsed, repaint: scrollCard);
                    MotionClock.ElapsedMillisecondsForCheck = 45;
                    for (var attempt = 0; !reduced && scrollCard.AutoScrollPosition.Y == initialY && attempt < 20; attempt++)
                        await Task.Delay(16);
                    var middleY = scrollCard.AutoScrollPosition.Y;
                    SaveFrame($"error-reveal-scroll-{mode}-middle", elapsed, repaint: scrollCard);
                    MotionClock.ElapsedMillisecondsForCheck = MotionClock.Normal;
                    for (var attempt = 0; !reduced && scrollCard.AutoScrollPosition.Y == middleY && attempt < 20; attempt++)
                        await Task.Delay(16);
                    var finalY = scrollCard.AutoScrollPosition.Y;
                    if ((reduced ? initialY != finalY : !(initialY > middleY && middleY > finalY)) ||
                        !bottom.Focused || !scrollCard.ClientRectangle.Contains(scrollCard.RectangleToClient(bottom.RectangleToScreen(bottom.ClientRectangle))))
                        throw new InvalidOperationException($"오류 칸 스크롤 완료 · {mode} · 위치 {initialY}/{middleY}/{finalY}");
                    SaveFrame($"error-reveal-scroll-{mode}-end", elapsed, repaint: scrollCard);
                    MotionClock.ElapsedMillisecondsForCheck = null;
                    bottom.Text = bottom.Text == "-1" ? "-2" : "-1";
                }
            }
            log.AppendLine("통과 · 오류 칸 포커스를 유지하면서 스크롤, 모션 줄이기는 즉시 이동");

            const int stepIndex = 37;
            var calculationSteps = Enumerable.Range(1, 45).Select(index =>
                new CalculationDialog.Step($"{index}단계 산정 항목", "합성 검토", $"{index} × 2", $"{index * 2} 대/시")).ToArray();
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                foreach (var stage in new[] { "start", "middle", "end" })
                {
                    using var calculation = new CalculationDialog(new("긴 계산 과정", "선택 단계 표시 및 키보드 검사",
                        calculationSteps, stepIndex, Facility: true));
                    Exception? calculationError = null;
                    calculation.Shown += async (_, _) =>
                    {
                        try
                        {
                            var timer = Stopwatch.StartNew();
                            await Task.Yield();
                            var steps = DesktopTheme.Descendants(calculation).OfType<PresentationGrid>().Single();
                            bool StepSelected() => steps.CurrentRow?.Index == stepIndex && steps.Rows[stepIndex].Displayed;
                            if (!reduced && stage == "middle")
                            {
                                while (steps.FirstDisplayedScrollingRowIndex == 0 && timer.ElapsedMilliseconds < 1000)
                                    await Task.Delay(15);
                                if (steps.FirstDisplayedScrollingRowIndex == 0 || StepSelected() || calculation.SnapshotEntranceScale is not null)
                                    throw new InvalidOperationException("계산 과정에서 실제 표가 움직이는 중간 프레임을 찾지 못했습니다.");
                            }
                            if (stage == "end")
                                while (!StepSelected() && timer.ElapsedMilliseconds < 1000) await Task.Delay(15);
                            if (!workspace.Bounds.Contains(calculation.Bounds))
                                throw new InvalidOperationException($"계산 과정 창 {calculation.Bounds}이 작업 창 {workspace.Bounds}을 벗어났습니다.");
                            if ((reduced || stage == "end") && !StepSelected())
                                throw new InvalidOperationException($"계산 과정에서 단계 {stepIndex + 1} 표시 실패 · 선택 행 {steps.CurrentRow?.Index + 1}, " +
                                    $"첫 표시 행 {steps.FirstDisplayedScrollingRowIndex + 1}, 경과 {timer.ElapsedMilliseconds}ms.");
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

                var volume = decimal.Parse(people.Text, NumberStyles.Number, CultureInfo.CurrentCulture);
                people.Text = (volume + 360).ToString(CultureInfo.CurrentCulture);
                var before = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                elapsed.Restart();
                run.PerformClick();
                if ((AnalysisPresentation.Get(active)?.ResultVersion ?? 0) <= before)
                    throw new InvalidOperationException("강조 캡처를 위한 재분석에 실패했습니다.");
                elapsed.Restart();
                SaveFrame($"result-change-{mode}-start", elapsed);
                await Task.Delay(500);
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
                foreach (var (action, caption, count) in new[]
                {
                    ("remove", "WB 접근로 삭제", 3), ("restore", "WB 접근로 복원 (4지)", 4),
                })
                {
                    using var menu = new ContextMenuStrip();
                    junctionSketch.EditApproachMenu?.Invoke(menu, SignalDirection.Westbound);
                    var command = menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == caption);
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
            var unsignalizedTraffic = Member<DataGridView>(unsignalized, "approachVolumes");
            var unsignalizedInput = unsignalizedTabs.TabPages[0];
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                loadUnsignalized.Invoke(unsignalized, [UnsignalizedExamples.Load(2), null, false]);
                unsignalizedRun.PerformClick();
                var previousVolume = UnsignalizedSummary()[0, 0].Value?.ToString();
                var previousObserved = Member<UnsignalizedResult>(unsignalized, "result").Observed;
                unsignalizedTabs.SelectedTab = unsignalizedInput;
                directions.SelectedTab = directions.TabPages.Cast<TabPage>().Single(page => Equals(page.Tag, Approach.South));
                var turningVolume = unsignalizedTraffic[(int)Turn.Through, 0];
                if (!unsignalizedTraffic.Visible || turningVolume.ReadOnly)
                    throw new InvalidOperationException("남향 직진 교통량 편집 칸이 보이고 활성화되어야 합니다.");
                turningVolume.Value = Convert.ToInt32(turningVolume.Value, CultureInfo.CurrentCulture) + 15;
                var timer = Stopwatch.StartNew();
                unsignalizedRun.PerformClick();
                var summary = UnsignalizedSummary();
                var changed = Member<Dictionary<(int Row, int Column), string>>(summary, "changed");
                var currentObserved = Member<UnsignalizedResult>(unsignalized, "result").Observed;
                if (currentObserved != previousObserved + 15)
                    throw new InvalidOperationException($"남향 직진 15대/시를 추가한 분석 교통량이 다릅니다. {previousObserved} → {currentObserved}");
                if (!changed.TryGetValue((0, 0), out var previousDisplay) || previousDisplay != previousVolume)
                    throw new InvalidOperationException($"비신호교차로 요약의 변경 교통량 강조가 다릅니다. 모션 줄이기 {reduced}, 표시된 칸 {changed.Count}개");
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
            optimizedTabs.SelectedIndex = 0;
            await Task.Delay(MotionClock.Normal + 35);
            var startupLoss = Member<TextBox>(optimizedSignal, "loss");
            var defaultHint = startupLoss.Controls.OfType<Label>().Single(label => label.Text == "(기본값)");
            for (var parent = startupLoss.Parent; parent is not null; parent = parent.Parent)
                if (parent is ScrollableControl { AutoScroll: true } scroll)
                    scroll.ScrollControlIntoView(startupLoss);
            workspace.Activate();
            if (!startupLoss.Focus() || !defaultHint.Visible)
                throw new InvalidOperationException("출발손실시간 입력 또는 기본값 표시를 확인할 수 없습니다.");
            var startupValue = startupLoss.Text;
            var changedStartupValue = (decimal.Parse(startupValue, CultureInfo.CurrentCulture) + .1m).ToString(CultureInfo.CurrentCulture);
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                foreach (var (scene, nextValue, shown) in new[]
                {
                    ("default-hint-hide", changedStartupValue, false),
                    ("default-hint-show", startupValue, true),
                })
                {
                    MotionClock.ElapsedMillisecondsForCheck = 0;
                    var timer = Stopwatch.StartNew();
                    startupLoss.Text = nextValue;
                    foreach (var (stage, sample) in new[] { ("start", 0), ("middle", 25), ("end", 120) })
                    {
                        MotionClock.ElapsedMillisecondsForCheck = sample;
                        if (sample > 0) await Task.Delay(45);
                        var expectedFinal = reduced || stage == "end";
                        if (!expectedFinal && stage == "middle")
                            for (var attempt = 0; attempt < 12 &&
                                (defaultHint.ForeColor == defaultHint.BackColor || defaultHint.ForeColor == DesktopTheme.Muted); attempt++)
                                await Task.Delay(16);
                        SaveFrame($"{scene}-{mode}-{stage}", timer, repaint: startupLoss);
                        if (expectedFinal ? defaultHint.Visible != shown :
                            stage == "middle" && (defaultHint.ForeColor == defaultHint.BackColor || defaultHint.ForeColor == DesktopTheme.Muted))
                            throw new InvalidOperationException(
                                $"기본값 보조 표시 · {scene}/{mode}/{stage} · 보임 {defaultHint.Visible}, 활성 {MotionClock.IsOwnerActive(startupLoss)}, " +
                                $"글자 {defaultHint.ForeColor.ToArgb():X8}, 배경 {defaultHint.BackColor.ToArgb():X8}, 입력 폭 {startupLoss.ClientSize.Width}");
                    }
                }
                MotionClock.ElapsedMillisecondsForCheck = null;
            }
            log.AppendLine("통과 · 출발손실시간 기본값 보조 표시와 모션 줄이기");
            var date = Member<DateTimePicker>(optimizedSignal, "analysisDate");
            var timeList = DesktopTheme.Descendants(optimizedTabs.SelectedTab!).OfType<ComboBox>()
                .First(box => box.Visible && box.Enabled && box.Items.Count > 1);
            foreach (var (label, editor) in new (string, Control)[] { ("input-combo", timeList), ("input-calendar", date) })
            {
                for (var parent = editor.Parent; parent is not null; parent = parent.Parent)
                    if (parent is ScrollableControl { AutoScroll: true } scroll)
                        scroll.ScrollControlIntoView(editor);
                if (!editor.Focus()) throw new InvalidOperationException($"{label}를 열 입력칸으로 이동하지 못했습니다.");
                foreach (var reduced in new[] { false, true })
                {
                    AppSettings.ReduceMotion = reduced;
                    var mode = reduced ? "reduced" : "default";
                    MotionClock.ElapsedMillisecondsForCheck = 0;
                    var timer = Stopwatch.StartNew();
                    if (editor is ComboBox box) box.DroppedDown = true;
                    else SendKeys.SendWait("%{DOWN}");
                    var positions = new List<int>();
                    var popupBounds = Rectangle.Empty;
                    try
                    {
                        foreach (var (stage, sample) in new[] { ("start", 0), ("middle", 25), ("end", 120) })
                        {
                            MotionClock.ElapsedMillisecondsForCheck = sample;
                            await Task.Delay(65);
                            var (bounds, alpha) = NativeChrome.SnapshotPopup(editor)
                                ?? throw new InvalidOperationException($"{label} {mode}/{stage} 팝업이 열리지 않았습니다.");
                            positions.Add(bounds.Top);
                            bounds.Offset(-workspace.Left, -workspace.Top);
                            popupBounds = popupBounds.IsEmpty ? bounds : Rectangle.Union(popupBounds, bounds);
                            var valid = reduced || stage == "end" ? alpha == 255 : stage == "start" ? alpha == 153 : alpha is > 153 and < 255;
                            if (!valid) throw new InvalidOperationException($"{label} {mode}/{stage} 팝업 투명도 {alpha}");
                            SaveFrame($"{label}-{mode}-{stage}", timer, includePopups: true, repaint: editor);
                        }
                        if (positions[2] - positions[0] != (reduced ? 0 : 4) || positions[1] < positions[0] || positions[1] > positions[2])
                            throw new InvalidOperationException($"{label} {mode} 팝업 위치 {string.Join(", ", positions)}");
                        using var start = new Bitmap(Path.Combine(folder, $"{label}-{mode}-start.png"));
                        using var end = new Bitmap(Path.Combine(folder, $"{label}-{mode}-end.png"));
                        popupBounds = Rectangle.Intersect(popupBounds, new Rectangle(Point.Empty, end.Size));
                        var darkPixels = 0;
                        var changedPixels = 0;
                        for (var y = popupBounds.Top + 4; y < popupBounds.Bottom - 4; y += 2)
                        for (var x = popupBounds.Left + 4; x < popupBounds.Right - 4; x += 2)
                        {
                            var pixel = end.GetPixel(x, y);
                            if (pixel.R < 128 && pixel.G < 128 && pixel.B < 128) darkPixels++;
                            if (pixel != start.GetPixel(x, y)) changedPixels++;
                        }
                        var minimumInk = editor is DateTimePicker ? 40 : 10;
                        if (darkPixels < minimumInk || !reduced && changedPixels < 25)
                            throw new InvalidOperationException($"{label} {mode} 캡처의 항목이 비었거나 전환이 없습니다. 글자 픽셀 {darkPixels}, 바뀐 픽셀 {changedPixels}");
                    }
                    finally
                    {
                        if (editor is ComboBox combo) combo.DroppedDown = false;
                        else SendKeys.SendWait("{ESC}");
                        MotionClock.ElapsedMillisecondsForCheck = null;
                    }
                    if (NativeChrome.SnapshotPopup(editor) is not null)
                        throw new InvalidOperationException($"{label}가 닫힌 뒤에도 열려 있습니다.");
                }
            }
            log.AppendLine("통과 · Windows 콤보와 날짜 팝업의 페이드·4px 이동, 모션 줄이기와 닫기");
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
                var layout = Member<TableLayoutPanel>(optimizedSignal, "resultLayout");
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

                PresentationGrid ResultTable(string title) => layout.Controls.OfType<GroupBox>().Single(card => card.Text == title)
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
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 80), ("end", 250) })
                {
                    var timer = Stopwatch.StartNew();
                    cell.Value = (initial + 10).ToString(CultureInfo.CurrentCulture);
                    if (delay > 0) await Task.Delay(delay);
                    SaveFrame($"stale-result-{mode}-{stage}", timer);
                    cell.Value = initial.ToString(CultureInfo.CurrentCulture);
                    roundRun.PerformClick();
                    await Task.Delay(220);
                }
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
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                foreach (var (stage, delay) in new[] { ("start", 0), ("middle", 54), ("end", 180) })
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
                    SaveFrame($"tab-close-{mode}-{stage}", timer);
                    neighbor.Close();
                    workspace.ShowAnalysis(active);
                }
            }

            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                workspace.ShowAnalysis(active);
                await Task.Delay(250);
                var previousRow = workspace.SnapshotNavigationSelectionBounds;
                workspace.ShowAnalysis(optimizedSignal);
                var firstFrame = workspace.SnapshotNavigationSelectionBounds;
                await Task.Delay(250);
                var lastFrame = workspace.SnapshotNavigationSelectionBounds;
                if (previousRow.IsEmpty || lastFrame.IsEmpty || previousRow == lastFrame ||
                    (reduced ? firstFrame != lastFrame : firstFrame == lastFrame))
                    throw new InvalidOperationException($"도구 선택 배경 위치가 기대와 다릅니다. {(reduced ? "모션 줄이기" : "일반")} {firstFrame} → {lastFrame}");

                var mode = reduced ? "reduced" : "normal";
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
                    SaveFrame($"navigation-hover-{mode}-{stage}", hoverTimer);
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

        void SaveFrame(string label, Stopwatch time, Control? repaint = null, bool includePopups = false, Form? expectedDialog = null)
        {
            frames.WriteLine(FormattableString.Invariant($"{label}.png\t{time.Elapsed.TotalMilliseconds:0.0}\t{MotionClock.Allowed}\t{MotionClock.ElapsedMillisecondsForCheck}"));
            Save(workspace, folder, label, log, includePopups: includePopups, repaint: repaint, expectedDialog: expectedDialog);
        }
    }
}
