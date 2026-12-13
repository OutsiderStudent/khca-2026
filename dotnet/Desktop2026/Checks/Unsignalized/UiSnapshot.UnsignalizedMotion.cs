using System.Diagnostics;
using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureUnsignalizedMotion(WorkspaceWindow workspace, string folder, StringBuilder log, MotionFrame SaveFrame, System.Reflection.BindingFlags planFlags)
    {
        workspace.SnapshotTargets().Single(target => target.Name == nameof(UnsignalizedWindow)).Open();
        var unsignalized = workspace.ActiveAnalysis as UnsignalizedWindow
            ?? throw new InvalidOperationException("비신호교차로를 열 수 없습니다.");
        Member<RadioButton>(unsignalized, "twoWayStop").Checked = true;
        var junctionSketch = DesktopTheme.Descendants(unsignalized).OfType<SignalPlanSketch>().Single();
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
                    CheckChoice(previousChoice, nextChoice);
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
        var unsignalizedTraffic = Member<DataGridView>(unsignalized, "approachVolumes");
        var unsignalizedInput = unsignalizedTabs.TabPages[0];
        foreach (var reduced in new[] { false, true })
        {
            AppSettings.ReduceMotion = reduced;
            loadUnsignalized.Invoke(unsignalized, [UnsignalizedExamples.Load(2), null, false]);
            await ClickAnalysisCommand(unsignalizedRun);
            var previousVolume = UnsignalizedSummary()[0, 0].Value?.ToString();
            var previousObserved = Member<UnsignalizedResult>(unsignalized, "result").Observed;
            unsignalizedTabs.SelectedTab = unsignalizedInput;
            directions.SelectedTab = directions.TabPages.Cast<TabPage>().Single(page => Equals(page.Tag, Approach.South));
            var turningVolume = unsignalizedTraffic[(int)Turn.Through, 0];
            if (!unsignalizedTraffic.Visible || turningVolume.ReadOnly)
                throw new InvalidOperationException("남향 직진 교통량 편집 칸이 보이고 활성화되어야 합니다.");
            turningVolume.Value = Convert.ToInt32(turningVolume.Value, CultureInfo.CurrentCulture) + 15;
            var timer = Stopwatch.StartNew();
            await ClickAnalysisCommand(unsignalizedRun);
            var summary = UnsignalizedSummary();
            var changed = Member<Dictionary<(int Row, int Column), string>>(summary, "changed");
            var currentObserved = Member<UnsignalizedResult>(unsignalized, "result").Observed;
            if (currentObserved != previousObserved + 15)
                throw new InvalidOperationException($"남향 직진 15대/시를 추가한 분석 교통량이 다릅니다. {previousObserved} → {currentObserved}");
            if (!changed.TryGetValue((0, 0), out var previousDisplay) || previousDisplay != previousVolume)
                throw new InvalidOperationException($"비신호교차로 요약의 변경 교통량 강조가 다릅니다. 모션 줄이기 {reduced}, 표시된 칸 {changed.Count}개");
            var mode = reduced ? "reduced" : "default";
            // The command updates the result and sidebar together. Paint both before capturing.
            SaveFrame($"unsignalized-result-changes-{mode}-start", timer, repaint: workspace);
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
    }
}
