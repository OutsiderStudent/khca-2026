using System.Diagnostics;
using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    // Motion samples repeatedly reset the same editor instances while watching their paint events.
    private static void ResetMotionFixture(ToolStripDropDownItem examples)
    {
        var item = examples.DropDownItems[0];
        (item.Tag as ToolStripMenuItem ?? item).PerformClick();
    }

    private delegate void MotionFrame(string label, Stopwatch time, Size? expected = null,
        bool includePopups = false, Control? repaint = null, Form? expectedDialog = null);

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
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                var timer = Stopwatch.StartNew();
                MotionClock.ElapsedMillisecondsForCheck = 0;
                workspace.SnapshotTargets().Single(target => target.Name == nameof(BicycleWindow)).Open();
                var firstBicycle = workspace.ActiveAnalysis as BicycleWindow ?? throw new InvalidOperationException("자전거 탭 없음");
                CheckBadgeFrames("badge-appearance", 1, reduced ? 1 : .6, reduced ? 1 : null, 1);

                MotionClock.ElapsedMillisecondsForCheck = 0;
                workspace.NewDocument();
                var secondBicycle = workspace.ActiveAnalysis as BicycleWindow ?? throw new InvalidOperationException("두 번째 자전거 탭 없음");
                CheckBadgeFrames("badge-number", 2, 1, reduced ? 1 : null, 2);

                MotionClock.ElapsedMillisecondsForCheck = 0;
                secondBicycle.Close();
                firstBicycle.Close();
                CheckBadgeFrames("badge-disappearance", reduced ? 0 : 1, 1, reduced ? 1 : null, 0);
                MotionClock.ElapsedMillisecondsForCheck = null;
                workspace.ShowAnalysis(active);

                void CheckBadgeFrames(string scene, int startingCount, double startingScale, double? middleScale, int endingCount)
                {
                    foreach (var (stage, sample, expectedCount) in new[] { ("start", 0, startingCount), ("middle", 35, startingCount), ("end", 120, endingCount) })
                    {
                        MotionClock.ElapsedMillisecondsForCheck = sample;
                        var (count, scale) = workspace.SnapshotBadgeFrame<BicycleWindow>();
                        var exactScale = stage == "start" ? startingScale : stage == "end" ? 1 : middleScale;
                        if (count != expectedCount || (exactScale is double exact ? Math.Abs(scale - exact) > .001 :
                            scene == "badge-number" ? scale <= 1 : scale <= 0 || scale >= 1))
                            throw new InvalidOperationException($"{scene}/{mode}/{stage} · 배지 {count}개, 배율 {scale:0.000}");
                        SaveFrame($"{scene}-{mode}-{stage}", timer, repaint: workspace);
                    }
                }
            }
            log.AppendLine("통과 · 배지의 등장·숫자 변경·사라짐과 모션 줄이기 즉시 반영");

            var documentTabs = DesktopTheme.Descendants(workspace).OfType<DocumentTabStrip>().Single();
            var projectName = Member<TextBox>(active, "name");
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                ResetMotionFixture(examples);
                var document = (IAnalysisDocument)active;
                if (document.IsDirty) throw new InvalidOperationException("편람 예제의 시작 탭에 저장 표시가 없어야 합니다.");
                await WaitForTabMark(false);
                MotionClock.ElapsedMillisecondsForCheck = 0;
                var timer = Stopwatch.StartNew();
                projectName.Text = "보행자시설 · 합성 변경안";
                await WaitForTabMark(true);
                foreach (var (stage, sample) in new[] { ("start", 0), ("middle", 35), ("end", 120) })
                {
                    MotionClock.ElapsedMillisecondsForCheck = sample;
                    var opacity = documentTabs.SnapshotDirtyMarkOpacity(active);
                    var valid = reduced || stage == "end" ? opacity == 1 : stage == "start" ? opacity == 0 : opacity is > 0 and < 1;
                    if (!document.IsDirty || !valid) throw new InvalidOperationException($"변경 탭 표시 {stage} 배율 {opacity:0.00}");
                    SaveFrame($"tab-dirty-{(reduced ? "reduced" : "default")}-{stage}", timer, repaint: workspace);
                }
                MotionClock.ElapsedMillisecondsForCheck = null;
            }
            ResetMotionFixture(examples);
            log.AppendLine("통과 · 변경 탭 별표 페이드와 모션 줄이기 즉시 표시");

            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                var timer = Stopwatch.StartNew();
                using var activity = new ToolbarActivity(run, "분석 중");
                if (ToolbarActivity.Snapshot(run) != default)
                    throw new InvalidOperationException("300ms 전에 도구 모음 진행 표시가 나타났습니다.");
                SaveFrame($"toolbar-progress-{mode}-start", timer, repaint: workspace);
                while (ToolbarActivity.Snapshot(run).Opacity == 0 && timer.ElapsedMilliseconds < 1000)
                    await Task.Delay(15);
                if (ToolbarActivity.Snapshot(run) != (1d, !reduced) || timer.ElapsedMilliseconds < 300 ||
                    ToolbarActivity.StillCaption(run) != (reduced ? "분석 중" : null))
                    throw new InvalidOperationException($"도구 모음 진행 표시의 지연 또는 대체 표시 오류 · {mode}");
                SaveFrame($"toolbar-progress-{mode}-middle", timer, repaint: workspace);
                MotionClock.ElapsedMillisecondsForCheck = 35;
                activity.Dispose();
                if (!reduced)
                {
                    var until = timer.ElapsedMilliseconds + 500;
                    while (ToolbarActivity.Snapshot(run).Opacity == 1 && timer.ElapsedMilliseconds < until)
                        await Task.Delay(15);
                    if (ToolbarActivity.Snapshot(run).Opacity is <= 0 or >= 1)
                        throw new InvalidOperationException("도구 모음 진행 표시의 닫기 중간 프레임이 없습니다.");
                    SaveFrame("toolbar-progress-fade-default-middle", timer, repaint: workspace);
                    MotionClock.ElapsedMillisecondsForCheck = MotionClock.Short;
                    while (ToolbarActivity.Snapshot(run).Opacity != 0 && timer.ElapsedMilliseconds < until)
                        await Task.Delay(15);
                }
                MotionClock.ElapsedMillisecondsForCheck = null;
                if (ToolbarActivity.Snapshot(run) != default)
                    throw new InvalidOperationException($"도구 모음 진행 표시가 작업 완료 후에도 남았습니다 · {mode}");
                SaveFrame($"toolbar-progress-{mode}-end", timer, repaint: workspace);
            }
            log.AppendLine("통과 · 300ms 진행 표시, 완료 페이드와 모션 줄이기의 고정 표시");

            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                await Task.Delay(MotionClock.Normal + 30);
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

            async Task WaitForTabMark(bool expected)
            {
                var wait = Stopwatch.StartNew();
                while (documentTabs.SnapshotLabels().Any(label => label.EndsWith(" *", StringComparison.Ordinal)) != expected)
                {
                    if (wait.ElapsedMilliseconds > 2_000) throw new InvalidOperationException("변경 탭의 별표 표시가 갱신되지 않았습니다.");
                    await Task.Delay(25);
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
                ResetMotionFixture(examples);
                var startingVersion = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                await ClickAnalysisCommand(run);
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
                    MotionClock.ElapsedMillisecondsForCheck = delay;
                    people.Text = "-1";
                    await ClickAnalysisCommand(run);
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
                    var hint = FacilityInputError.HintProgress(people);
                    var correctHint = reduced || stage == "end" ? hint == 1 : stage == "start" ? hint == 0 : hint is > 0 and < 1;
                    if (!correctHint) throw new InvalidOperationException($"인라인 오류 문구 {mode}/{stage} 진행률 {hint:0.00}");
                    SaveFrame($"input-error-{mode}-{stage}", elapsed, repaint: people.Parent ?? people);
                    people.Text = volume.ToString(CultureInfo.CurrentCulture);
                    MotionClock.ElapsedMillisecondsForCheck = null;
                    await Task.Delay(140);
                }
                if (!people.Focus()) throw new InvalidOperationException("보행량 수정에 포커스를 줄 수 없습니다.");
                people.Text = (volume + 360).ToString(CultureInfo.CurrentCulture);
                if (!Member<ComboBox>(active, "peak").Focus())
                    throw new InvalidOperationException("보행량 수정을 마칠 수 없습니다.");
                var before = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                elapsed.Restart();
                await ClickAnalysisCommand(run);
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

            const System.Reflection.BindingFlags planFlags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            await CaptureUnsignalizedMotion(workspace, folder, log, SaveFrame, planFlags);
            await CaptureSignalTimingMotion(workspace, folder, log, SaveFrame, planFlags);
            await CaptureRoundaboutMotion(workspace, folder, log, SaveFrame, planFlags);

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
            await Task.Delay(MotionClock.Normal + 35);
            var startupLoss = Member<TextBox>(signal, "loss");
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
            var date = Member<DateTimePicker>(signal, "analysisDate");
            var timeList = DesktopTheme.Descendants(signalTabs.SelectedTab!).OfType<ComboBox>()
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
            var specialInput = SignalExamples.ManualIntersection();
            var loadSignal = typeof(SignalWindow).GetMethod("LoadInput", planFlags)!;
            loadSignal.Invoke(signal, [specialInput with
            {
                Approaches = specialInput.Approaches.Select(approach => approach with { GreenArrival = null }).ToArray(),
            }, null]);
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
                if (special.Checked)
                    throw new InvalidOperationException("특수 입력 모션용 합성 파일의 녹색신호 도착률 설정은 꺼져 있어야 합니다.");
                var timer = Stopwatch.StartNew();
                SendKeys.SendWait(" ");
                if (!special.Checked || reduced && special.BackColor != DesktopTheme.AccentTint)
                    throw new InvalidOperationException("특수 입력 상태나 모션 줄이기 색이 즉시 바뀌지 않았습니다.");
                SaveFrame($"special-row-{mode}-start", timer);
                await Task.Delay(32);
                SaveFrame($"special-row-{mode}-middle", timer);
                await Task.Delay(165);
                if (special.BackColor != DesktopTheme.AccentTint)
                    throw new InvalidOperationException("특수 입력의 최종 배경색이 맞지 않습니다.");
                SaveFrame($"special-row-{mode}-end", timer);
                SendKeys.SendWait(" ");
                if (special.Checked) throw new InvalidOperationException("특수 입력을 원래대로 돌리지 못했습니다.");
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
                CheckInstantInput("작업 탭");
                SaveFrame($"document-content-{mode}-instant", timer);

                tabs.SelectedIndex = 1;
                timer.Restart();
                tabs.SelectedIndex = 0;
                CheckInstantInput("입력 하위 탭");
                SaveFrame($"inner-tab-content-{mode}-instant", timer);
                await Task.Delay(MotionClock.Normal);
                CheckInstantInput("탭 전환 완료");

                void CheckInstantInput(string scene)
                {
                    if (workspace.ActiveAnalysis != active || people.Text != originalInput ||
                        !people.Visible || caption.ForeColor != originalInk)
                        throw new InvalidOperationException($"{scene}/{mode}에서 입력과 글자색이 즉시 표시되지 않았습니다.");
                }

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
                    start != end)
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
                await ClickAnalysisCommand(runArterial);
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
                    await ClickAnalysisCommand(corridorRun);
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
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                var size = new Size(1280, threshold + DesktopTheme.Px(workspace, 20));
                workspace.Height = threshold - 1;
                if (!workspace.SnapshotCompactNavigation) throw new InvalidOperationException("아이콘 모드에 진입하지 못했습니다.");
                var compactWidth = layout.SplitterDistance;
                var timer = Stopwatch.StartNew();
                workspace.Size = size;
                if (workspace.SnapshotCompactNavigation || layout.SplitterDistance <= compactWidth)
                    throw new InvalidOperationException("도구 목록이 즉시 펼쳐지지 않았습니다.");
                log.AppendLine($"도구 목록 전환 · {mode} · 폭 {compactWidth}px → {layout.SplitterDistance}px");
                SaveFrame($"navigation-{mode}-expanded", timer, size, repaint: layout);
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

        void SaveFrame(string label, Stopwatch time, Size? expected = null, bool includePopups = false, Control? repaint = null,
            Form? expectedDialog = null)
        {
            var size = expected ?? new Size(1280, 800);
            if (workspace.DeviceDpi != 96 || workspace.Size != size ||
                !Screen.FromControl(workspace).Bounds.Contains(workspace.Bounds))
                throw new InvalidOperationException($"모션 캡처에 96 DPI, {size.Width}×{size.Height} Windows 화면이 필요합니다. {workspace.Bounds}");
            frames.WriteLine(FormattableString.Invariant($"{label}.png\t{time.Elapsed.TotalMilliseconds:0.0}\t{MotionClock.Allowed}\t{MotionClock.ElapsedMillisecondsForCheck}"));
            Save(workspace, folder, label, log, includePopups: includePopups, repaint: repaint, expectedDialog: expectedDialog);
        }
    }
    private static void CheckChoice(RadioButton previous, RadioButton next)
    {
        if (previous.Checked || !next.Checked)
            throw new InvalidOperationException($"선택이 {previous.Text}에서 {next.Text}로 즉시 바뀌지 않았습니다.");
        foreach (var button in new[] { previous, next })
        {
            using var frame = new Bitmap(button.Width, button.Height);
            button.DrawToBitmap(frame, button.ClientRectangle);
            if (frame.GetPixel(0, 0).ToArgb() != button.Parent!.BackColor.ToArgb())
                throw new InvalidOperationException($"선택 버튼 {button.Text}의 모서리 배경이 남았습니다.");
        }
    }
}
