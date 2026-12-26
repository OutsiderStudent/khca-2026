using System.Diagnostics;
using System.Reflection;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureWorkspaceOpen(AnalysisWindows windows, WorkspaceWindow workspace, string folder, StringBuilder log)
    {
        Require(workspace.DeviceDpi == 96, "Windows 96 DPI");
        workspace.WindowState = FormWindowState.Normal;
        workspace.Location = Screen.FromControl(workspace).WorkingArea.Location;
        workspace.Size = new Size(1280, 800);
        var inputs = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"KHCA-Workspace-{Guid.NewGuid():N}"));
        var fallbackFile = Path.Combine(inputs.FullName, "통신 실패 합성.khcm26");
        var first = Path.Combine(inputs.FullName, "~ 첫 교차로.khcm26");
        var second = Path.Combine(inputs.FullName, "둘째 교차로.khcs");
        var third = Path.Combine(inputs.FullName, "셋째 교차로.khcm26");
        var example = SignalExamples.ManualIntersection();
        SignalFiles.Write(fallbackFile, example with { Name = "통신 실패 합성" });
        ProjectOpenInstance? unavailable = new();
        using (var fallback = StartNewProcess(fallbackFile))
        {
            try
            {
                // The test owns the instance mutex but has not started its listener.
                await WaitForFallback(fallback, "통신 실패 합성", freezeUi: false);
                Require(workspace.FindDocument(fallbackFile) is null, "Fallback did not open a second copy in the primary");
                log.AppendLine("통과 · 기존 창 통신 실패 시 다른 창에서 합성 파일 열기");
                unavailable.Dispose();
                unavailable = null;
                using var elected = new ProjectOpenInstance();
                Require(elected.Primary && !fallback.HasExited, "A living fallback does not retain primary ownership");
                log.AppendLine("통과 · 별도 창이 열린 채 원래 대표 창 종료 후 대표 창 재선출");
            }
            finally
            {
                unavailable?.Dispose();
                if (!fallback.HasExited && fallback.CloseMainWindow())
                    await Task.WhenAny(fallback.WaitForExitAsync(), Task.Delay(2000));
                if (!fallback.HasExited) fallback.Kill();
            }
        }
        using var instance = new ProjectOpenInstance();
        Require(instance.Primary, "Primary activation listener");
        instance.Listen(workspace, files => windows.OpenProjects(files, foreground: true));
        workspace.Activate();
        SignalFiles.Write(first, example with { Name = "합성 첫 교차로" });
        SignalFiles.WriteOfficial(second, example with { Name = "합성 둘째 교차로" });
        SignalFiles.Write(third, example with { Name = "합성 셋째 교차로" });
        RecentFiles.Add(first);
        await Task.Delay(200);
        var recent = DesktopTheme.Descendants(workspace).OfType<Button>()
            .Single(button => button.AccessibleName == $"최근 파일 {Path.GetFileName(first)}");
        var tips = Member<ToolTip>(workspace, "workspaceTips");
        Save(workspace, folder, "workspace-recent-files-1280x800", log);
        foreach (var menuName in new[] { "파일", "도움말" })
        {
            tips.Show(first, recent, 12, recent.Height, 2000);
            await WaitUntil(HasVisibleToolTip, "The synthetic recent project displays a native path tooltip");
            var menu = workspace.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == menuName);
            menu.ShowDropDown();
            await WaitUntil(() => !HasVisibleToolTip(), "Opening a menu hides the recent-project tooltip");
            menu.HideDropDown();
        }
        tips.Show(first, recent, 12, recent.Height, 2000);
        await WaitUntil(HasVisibleToolTip, "The path tooltip can be shown again");
        var origin = workspace.Location;
        workspace.Location = new Point(origin.X + 1, origin.Y);
        await WaitUntil(() => !HasVisibleToolTip(), "Moving the workspace hides the tooltip");
        workspace.Location = origin;
        tips.Show(first, recent, 12, recent.Height, 2000);
        await WaitUntil(HasVisibleToolTip, "The recent file tooltip is visible before clicking");
        recent.PerformClick();
        await WaitUntil(() => !HasVisibleToolTip() && workspace.FindDocument(first) is { } opened && opened == workspace.ActiveAnalysis,
            "Opening the recent file removes the tooltip from the analysis tab");
        log.AppendLine("통과 · 시작 화면 경로 툴팁은 메뉴·창 이동·최근 파일 열기에서 숨김");
        await Task.Delay(200);
        Control? focused = workspace.ActiveControl;
        while (focused is ContainerControl { ActiveControl: { } child }) focused = child;
        Require(focused is not SplitContainer && !DesktopTheme.Descendants(workspace).OfType<SplitContainer>().Any(split => split.Focused),
            "파일 열기 후 구분선에 포커스가 남지 않음");
        var strip = DesktopTheme.Descendants(workspace).OfType<DocumentTabStrip>().Single();
        using (var inputTip = new MotionToolTip())
        {
            inputTip.Show("합성 입력 도움말", strip, 12, -18, 2000);
            await WaitUntil(HasVisibleToolTip, "An analysis-content tooltip is visible before a click");
            var click = Message.Create(strip.Handle, 0x0201, IntPtr.Zero, IntPtr.Zero);
            Require(!((IMessageFilter)workspace).PreFilterMessage(ref click), "Dismissing the tooltip leaves the click for the control");
            await WaitUntil(() => !HasVisibleToolTip(), "Clicking in the analysis workspace hides its tooltip");
        }
        log.AppendLine("통과 · 분석 화면을 누르면 입력 툴팁을 숨기고 클릭을 전달");
        Require(strip.SnapshotLabels().SequenceEqual(new[] { "합성 첫 교차로" }), "Single tab shows the whole intersection name");
        Save(workspace, folder, "workspace-open-initial-1280x800", log);
        workspace.Size = new Size(1024, 720);
        await Task.Delay(160);
        Require(strip.SnapshotLabels().SequenceEqual(new[] { "합성 첫 교차로" }), "Single tab stays readable in the narrow workspace");
        Save(workspace, folder, "workspace-open-initial-1024x720", log);
        workspace.Size = new Size(1280, 800);

        workspace.WindowState = FormWindowState.Minimized;
        await Launch(second, third);
        await Task.Delay(350);
        Require(workspace.WindowState != FormWindowState.Minimized && workspace.SnapshotBadgeCounts<SignalWindow>() == (3, 1) &&
            workspace.ActiveAnalysis == workspace.FindDocument(third), "Secondary process restored existing window and left one unread tab");
        Require(workspace.FindDocument(second) is not null, "KHCS source retained for duplicate detection");
        workspace.WindowState = FormWindowState.Normal;
        workspace.Size = new Size(1280, 800);
        await Task.Delay(160);

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var file = Path.Combine(inputs.FullName, $"합성 대안 {attempt}.khcm26");
            SignalFiles.Write(file, example with { Name = $"합성 대안 {attempt}" });
            windows.OpenProjects([file, third]);
        }
        Require(workspace.SnapshotBadgeCounts<SignalWindow>() == (13, 11), "Badge supports two-digit tab counts");
        Require(Enumerable.Range(0, 10).All(number => strip.SnapshotLabels().Any(label => label.EndsWith($"대안 {number}", StringComparison.Ordinal))),
            "All alternatives preserve their distinguishing numbers");
        void CaptureOverflowPlus(string size)
        {
            var viewport = Member<Rectangle>(strip, "viewport");
            var add = Member<Rectangle>(strip, "plus");
            var menu = Member<Rectangle>(strip, "listButton");
            log.AppendLine($"탭 너비 {strip.ClientSize.Width}, 표시 영역 {viewport}, 목록 {menu}, 추가 {add}");
            Require(add.Left >= viewport.Right && add.Right <= strip.ClientSize.Width &&
                !menu.IsEmpty && menu.Right <= add.Left,
                "The add-tab button fits beyond the tab text and overflow controls");
            Save(workspace, folder, $"workspace-tab-overflow-plus-{size}", log);
        }
        CaptureOverflowPlus("1280x800");
        Save(workspace, folder, "workspace-badge-unread-1280x800", log);
        workspace.SetSnapshotBadgeMotion(true);
        Save(workspace, folder, "workspace-badge-bounce-start-1280x800", log);
        await WaitUntil(() => workspace.SnapshotBadgeOffset > 2, "An unread badge bounces with UI animation enabled");
        Save(workspace, folder, "workspace-badge-bounce-1280x800", log);
        await WaitUntil(() => workspace.SnapshotBadgeOffset == 0, "The badge returns to its resting position");
        Save(workspace, folder, "workspace-badge-bounce-end-1280x800", log);
        workspace.SetSnapshotBadgeMotion(false);
        Save(workspace, folder, "workspace-badge-reduced-1280x800", log);
        log.AppendLine("통과 · 확인하지 않은 탭 배지 바운스의 시작·중간·끝과 모션 줄이기 강조색");
        workspace.SetSnapshotBadgeMotion(true);

        var priorWindowsAnimations = MotionClock.WindowsAnimationsForCheck;
        var priorReducedMotion = AppSettings.ReduceMotion;
        try
        {
            MotionClock.WindowsAnimationsForCheck = true;
            AppSettings.ReduceMotion = false;
            var originalScroll = Member<int>(strip, "scroll");
            var click = typeof(DocumentTabStrip).GetMethod("OnMouseUp", BindingFlags.Instance | BindingFlags.NonPublic)!;
            void Arrow(string field)
            {
                var arrow = Member<Rectangle>(strip, field);
                Require(!arrow.IsEmpty, "Tab overflow arrows are available");
                click.Invoke(strip, [new MouseEventArgs(MouseButtons.Left, 1, arrow.Left + 6, arrow.Top + 6, 0)]);
            }
            Arrow("nextButton");
            var startScroll = Member<int>(strip, "scroll");
            var targetScroll = Member<int>(strip, "scrollTo");
            Require(originalScroll <= startScroll && startScroll < targetScroll, "Tab overflow begins moving toward its target");
            Save(workspace, folder, "workspace-tab-scroll-default-start-1280x800", log);
            await Task.Delay(45);
            Save(workspace, folder, "workspace-tab-scroll-default-middle-1280x800", log);
            await Task.Delay(205);
            Require(Member<int>(strip, "scroll") == targetScroll, "Tab overflow reaches its target");
            Save(workspace, folder, "workspace-tab-scroll-default-end-1280x800", log);
            AppSettings.ReduceMotion = true;
            Arrow("previousButton");
            Require(Member<int>(strip, "scroll") == Member<int>(strip, "scrollTo") && Member<int>(strip, "scroll") < targetScroll,
                "Reduced-motion tab overflow moves immediately");
            Save(workspace, folder, "workspace-tab-scroll-reduced-1280x800", log);
        }
        finally
        {
            MotionClock.WindowsAnimationsForCheck = priorWindowsAnimations;
            AppSettings.ReduceMotion = priorReducedMotion;
        }
        log.AppendLine("통과 · 탭 넘침 화살표 스크롤과 모션 줄이기 즉시 이동");

        var toolList = DesktopTheme.Descendants(workspace).OfType<TreeView>().Single(tree => tree.Nodes.Count == 4);
        var groups = toolList.Nodes.Cast<TreeNode>().ToArray();
        var toolRows = groups.SelectMany(group => group.Nodes.Cast<TreeNode>()).ToArray();
        foreach (var group in groups.Skip(1))
            ((Action)group.FirstNode!.Tag!)();
        workspace.Size = new Size(1024, 720);
        await Task.Delay(280);
        Require(workspace.SnapshotCompactNavigation && workspace.SnapshotBadgeCounts<SignalWindow>().Open == 13 &&
            groups.All(group => group.IsExpanded && group.FirstNode?.Text.Contains("열린 탭", StringComparison.Ordinal) == true),
            "Icon mode shows all four groups with an open analysis per group");
        Require(toolRows.Length == 14 && toolList.TopNode == groups[0] &&
            toolRows.All(row => row.Bounds.Top >= 0 && row.Bounds.Bottom <= toolList.ClientSize.Height),
            "All 14 icons fit without scrolling at 1024×720");
        Require(toolRows.Count(row => row.ToolTipText.Contains("(검증 전)", StringComparison.Ordinal)) == 10,
            "Unverified tool names are available in the native tooltips");
        var (icon, badge) = workspace.SnapshotCompactBadgeBounds("99+");
        Require(badge.Left >= icon.Right && badge.Right <= toolList.ClientSize.Width && badge.Top >= 0,
            "The 99+ badge fits above and to the right of an icon during a bounce");
        workspace.SetSnapshotBadgeMotion(true);
        Require(workspace.SnapshotBadgeAnimation, "An unread icon-mode badge animates when motion is enabled");
        Save(workspace, folder, "workspace-icons-four-groups-1024x720", log);
        windows.OpenProjects([third]);
        Require(workspace.ActiveAnalysis == workspace.FindDocument(third), "The crowded signal tab strip is active");
        CaptureOverflowPlus("1024x720");

        workspace.SetSnapshotBadgeMotion(false);
        Require(!workspace.SnapshotBadgeAnimation, "Reduced motion stops bounce timer");
        Save(workspace, folder, "workspace-badge-reduced-1024x720", log);

        var threshold = workspace.SnapshotNavigationHeight;
        workspace.Size = new Size(1024, threshold + 20);
        await Task.Delay(280);
        Require(!workspace.SnapshotCompactNavigation, "The list expands above its hysteresis boundary");
        workspace.Height = threshold + 1;
        await Task.Delay(280);
        Require(!workspace.SnapshotCompactNavigation && toolRows[^1].Bounds.Bottom <= toolList.ClientSize.Height,
            "Expanded list shows the bicycle tool just above the height threshold");
        Save(workspace, folder, "workspace-navigation-above-height-threshold", log);
        workspace.Height = threshold - 1;
        await Task.Delay(280);
        Require(workspace.SnapshotCompactNavigation, "The list changes to icons once the names no longer fit");
        Save(workspace, folder, "workspace-navigation-below-height-threshold", log);
        workspace.Height = threshold + 1;
        Require(workspace.SnapshotCompactNavigation, "One extra pixel does not reopen the list");
        workspace.Size = new Size(950, threshold + 20);
        await Task.Delay(280);
        Require(workspace.SnapshotCompactNavigation, "The 950px width uses icon mode even at a sufficient height");
        workspace.Size = new Size(1280, 800);
        await Task.Delay(280);
        Require(!workspace.SnapshotCompactNavigation && toolRows[^1].Bounds.Bottom <= toolList.ClientSize.Height,
            $"The wide workspace restores the complete named tool list (compact={workspace.SnapshotCompactNavigation}, " +
            $"height={workspace.Height}, fit={workspace.SnapshotNavigationHeight}, " +
            $"last={toolRows[^1].Bounds.Bottom}, available={toolList.ClientSize.Height})");
        var navigationPanel = DesktopTheme.Descendants(workspace).OfType<SplitContainer>().First(split => split.Panel1.Contains(toolList));
        Require(navigationPanel.SplitterDistance == DesktopTheme.Px(workspace, DesktopTheme.NavigationWidth),
            $"Repeated workspace resizing restores the original named list width (actual={navigationPanel.SplitterDistance})");
        Save(workspace, folder, "workspace-tool-list-1280x800", log);
        log.AppendLine("통과 · 아이콘 14개, 창 전환 기준과 여유값, 99+ 배지 위치");

        await Launch(second);
        Require(workspace.SnapshotBadgeCounts<SignalWindow>() == (13, 10) &&
            workspace.ActiveAnalysis == workspace.FindDocument(second), "Reopening KHCS selects existing tab and clears unread state");
        workspace.SetSnapshotBadgeMotion(true);
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var path = Path.Combine(inputs.FullName, $"합성 대안 {attempt}.khcm26");
            workspace.ShowAnalysis(workspace.FindDocument(path) ?? throw new InvalidOperationException("열린 합성 대안 탭 없음"));
        }
        workspace.ShowAnalysis(workspace.FindDocument(third) ?? throw new InvalidOperationException("열린 합성 비교 탭 없음"));
        await Task.Delay(200);
        Require(workspace.SnapshotBadgeCounts<SignalWindow>() == (13, 0) && !workspace.SnapshotBadgeAnimation,
            "Visiting all pending tabs keeps the count and stops the badge animation");
        Save(workspace, folder, "workspace-badge-confirmed-1280x800", log);
        workspace.Size = new Size(1024, 720);
        await Task.Delay(280);
        Require(workspace.SnapshotCompactNavigation && !workspace.SnapshotBadgeAnimation,
            "A confirmed icon-mode badge stays still");
        Save(workspace, folder, "workspace-badge-confirmed-1024x720", log);
        workspace.Size = new Size(1280, 800);
        await Task.Delay(280);
        log.AppendLine("통과 · 미확인 탭을 모두 확인하면 배지 숫자는 그대로이고 바운스가 멈춤");
        workspace.ShowAnalysis(workspace.FindDocument(second) ?? throw new InvalidOperationException("열린 KHCS 합성 탭 없음"));
        workspace.SetSnapshotBadgeMotion(false);
        workspace.ActiveAnalysis!.Close();
        Require(workspace.SnapshotBadgeCounts<SignalWindow>().Open == 12, "Closing updates badge");
        var singlePoint = Path.Combine(inputs.FullName, "합성 1점 교차형.khcs");
        File.WriteAllLines(singlePoint, ["2026KHCS-DIAMOND|v3", "Kind=1", "Name=합성 1점 교차형", "SurveyTime=07:00~08:00"]);
        var beforeDraft = workspace.SnapshotBadgeCounts<SignalWindow>().Open;
        windows.OpenProjects([singlePoint]);
        var draft = workspace.FindDocument(singlePoint);
        windows.OpenProjects([singlePoint]);
        Require(draft is SignalWindow && workspace.ActiveAnalysis == draft &&
            workspace.SnapshotBadgeCounts<SignalWindow>().Open == beforeDraft + 1,
            "Opening the same single-point KHCS draft activates the existing signal tab");
        log.AppendLine("통과 · 1점 교차형 KHCS 합성 초안의 중복 열기");
        var duplicates = new[] { "남측 대안", "북측 대안" }.Select(name =>
            Path.Combine(Directory.CreateDirectory(Path.Combine(inputs.FullName, name)).FullName, "교차로.khcm26")).ToArray();
        foreach (var file in duplicates) SignalFiles.Write(file, example with { Name = "같은 이름의 합성 교차로" });
        windows.OpenProjects(duplicates);
        log.AppendLine($"중복 이름 캡션 · {strip.AccessibleDescription}");
        Require(duplicates.All(file => workspace.FindDocument(file) is SignalWindow) &&
            strip.AccessibleDescription is { } titles && titles.Contains("교차로.khcm26 · 남측 대안 #", StringComparison.Ordinal) &&
            titles.Contains("교차로.khcm26 · 북측 대안 #", StringComparison.Ordinal),
            "Same title and file name disambiguate by folder without replacing either tab");
        Save(workspace, folder, "workspace-same-file-names-1280x800", log);
        log.AppendLine("통과 · 같은 이름·파일명인 탭에 폴더와 순번 표시");
        var original = File.ReadAllBytes(duplicates[1]);
        var migrated = Path.ChangeExtension(duplicates[1], HighwayFiles.ProjectExtension);
        var save = workspace.SnapshotCommand("저장") ?? throw new InvalidOperationException("저장 명령 없음");
        Require(RecentFiles.Items.Contains(duplicates[1]), "Legacy documents remain in the recent list");
        save.PerformClick();
        Require(File.Exists(migrated) && File.ReadAllBytes(duplicates[1]).SequenceEqual(original) &&
            workspace.FindDocument(migrated) == workspace.ActiveAnalysis &&
            RecentFiles.Items.Contains(migrated),
            "Saving a legacy project creates a new project with the same format and leaves the original untouched");
        var oldResult = SignalAnalysis.Calculate(SignalFiles.ReadForAnalysis(duplicates[1]));
        var migratedResult = SignalAnalysis.Calculate(SignalFiles.ReadForAnalysis(migrated));
        Require((oldResult.Volume, oldResult.Cycle, oldResult.Delay, oldResult.Los) ==
            (migratedResult.Volume, migratedResult.Cycle, migratedResult.Delay, migratedResult.Los),
            "Legacy migration preserves calculated totals and LOS");
        Save(workspace, folder, "workspace-project-migration-1280x800", log);
        windows.OpenProjects([duplicates[1]]);
        var confirmations = 0;
        var automatic = AppMessage.Automatic;
        try
        {
            AppMessage.Automatic = (text, _) =>
            {
                Require(text.Contains(migrated, StringComparison.Ordinal), "The confirmation names the migrated file");
                confirmations++;
                return DialogResult.Cancel;
            };
            (workspace.SnapshotCommand("저장") ?? throw new InvalidOperationException("저장 명령 없음")).PerformClick();
        }
        finally { AppMessage.Automatic = automatic; }
        Require(confirmations == 1 && workspace.FindDocument(duplicates[1]) == workspace.ActiveAnalysis &&
            File.ReadAllBytes(duplicates[1]).SequenceEqual(original),
            "Declining a collision keeps the legacy file and tab");
        log.AppendLine("통과 · 이전 파일에서 새 확장자로 저장, 최근 파일 및 덮어쓰기 취소");

        var dropped = Path.Combine(inputs.FullName, "끌어 놓기 합성.khcm26");
        SignalFiles.Write(dropped, example with { Name = "끌어 놓기 합성" });
        var dropData = new DataObject(DataFormats.FileDrop, new[] { dropped });
        var drop = new DragEventArgs(dropData, 0, 0, 0, DragDropEffects.Copy, DragDropEffects.None);
        typeof(Control).GetMethod("OnDragEnter", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(workspace, [drop]);
        Require(drop.Effect == DragDropEffects.Copy, "The workspace accepts a native file-drop payload");
        var onDrop = typeof(Control).GetMethod("OnDragDrop", BindingFlags.Instance | BindingFlags.NonPublic)!;
        onDrop.Invoke(workspace, [drop]);
        Require(workspace.ProjectOpenPending && workspace.FindDocument(dropped) is null,
            "Reading the dropped file yields before opening its tab");
        var openProgress = DesktopTheme.Descendants(workspace).OfType<ProgressBar>()
            .Single(bar => bar.AccessibleName == "파일 열기 진행률");
        Require(!openProgress.Visible && openProgress.Maximum == 1 && openProgress.Value == 0,
            "The asynchronous file open starts with a hidden, empty progress bar");
        DesktopTheme.Descendants(workspace).OfType<Button>().Single(button => button.Text == "파일 열기 취소").PerformClick();
        await WaitUntil(() => !workspace.ProjectOpenPending, "The dropped file read can be cancelled");
        Require(openProgress.IsDisposed && workspace.FindDocument(dropped) is null,
            "Cancelling the read removes the progress bar and does not open a tab");
        onDrop.Invoke(workspace, [drop]);
        await WaitUntil(() => !workspace.ProjectOpenPending, "The dropped file read completes");
        Require(workspace.FindDocument(dropped) is SignalWindow droppedDocument && workspace.ActiveAnalysis == droppedDocument,
            "The drop handler opens the project as the active tab");
        log.AppendLine("통과 · 파일 끌어 놓기 이벤트로 현재 창의 새 탭 열기");

        var stalled = Path.Combine(inputs.FullName, "대표 창 응답 지연 합성.khcm26");
        SignalFiles.Write(stalled, example with { Name = "대표 창 응답 지연 합성" });
        using (var fallback = StartNewProcess(stalled))
        {
            try
            {
                // Keep the established listener alive and deliberately stop pumping the workspace's UI queue.
                await WaitForFallback(fallback, "대표 창 응답 지연 합성", freezeUi: true);
                Require(workspace.FindDocument(stalled) is null, "The expired request does not open again after the UI resumes");
                log.AppendLine("통과 · 대표 창 UI 응답 정지 시 별도 창 열기, 응답 복구 뒤 중복 열기 없음");
            }
            finally
            {
                if (!fallback.HasExited && fallback.CloseMainWindow())
                    await Task.WhenAny(fallback.WaitForExitAsync(), Task.Delay(2000));
                if (!fallback.HasExited) fallback.Kill();
            }
        }
        var shellFile = Path.Combine(inputs.FullName, "파일 연결 합성.khca26");
        SignalFiles.Write(shellFile, example with { Name = "파일 연결 합성" });
        using (StartNewProcess(shellFile))
        {
            await WaitUntil(() => workspace.FindDocument(shellFile) is SignalWindow linked && linked == workspace.ActiveAnalysis,
                "Opening a current-format file activates it in the existing workspace");
        }
        log.AppendLine("통과 · 현재 형식의 파일 열기 명령이 기존 창 탭으로 전달");

        var batchCommand = workspace.SnapshotCommand("일괄 분석")
            ?? throw new InvalidOperationException("신호 일괄 분석 명령이 없습니다.");
        var firstFileStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var batchOutput = Path.Combine(inputs.FullName, "일괄 분석 중단");
        var batch = BatchJob.Run(workspace, batchCommand, inputs.FullName, "합성 파일이 없습니다.",
            _ => [first, third], (directory, files, progress, token) => SignalBatch.Run(directory, output: batchOutput,
                files: files, cancellation: token, progress: (index, total, name) =>
                {
                    progress(index, total, name);
                    firstFileStarted.TrySetResult();
                    token.WaitHandle.WaitOne(TimeSpan.FromSeconds(4));
                }), message => log.AppendLine(message));
        await firstFileStarted.Task.WaitAsync(TimeSpan.FromSeconds(8));
        Require(batchCommand.Text == "일괄 분석 중단", "The running batch exposes a cancel command");
        using (var indicator = new Bitmap(16, 16))
        using (var canvas = Graphics.FromImage(indicator))
        {
            bool DrawIndicator()
            {
                canvas.Clear(Color.Transparent);
                return ToolbarActivity.Paint(batchCommand, canvas, new Rectangle(Point.Empty, indicator.Size), Color.Black);
            }
            workspace.Activate();
            await WaitUntil(DrawIndicator, "A long-running batch draws a toolbar activity indicator");
            var reduced = AppSettings.ReduceMotion;
            try
            {
                AppSettings.ReduceMotion = true;
                Require(DrawIndicator() && indicator.GetPixel(8, 8).A == 255,
                    "Reduce motion turns the toolbar activity indicator into a stationary mark");
            }
            finally { AppSettings.ReduceMotion = reduced; }
        }
        Save(workspace, folder, "workspace-batch-progress-1280x800", log);
        Require(BatchJob.Cancel(batchCommand, message => log.AppendLine(message)), "Cancelling the batch queues a stop after the current file");
        var partial = await batch;
        Require(partial is { Total: 2 } checkedBatch && checkedBatch.Items.Count == 1 &&
            checkedBatch.Items[0].Result is not null && File.Exists(Path.Combine(batchOutput, "일괄분석_요약.xlsx")),
            "Batch cancellation keeps one completed result and writes its summary");
        log.AppendLine("통과 · 일괄 분석 중단 후 완료한 결과와 요약 유지");

        foreach (var (file, name) in new[] { (first, "합성 첫 교차로 · 변경안 A"), (dropped, "끌어 놓기 합성 · 변경안 B") })
        {
            var document = workspace.FindDocument(file) ?? throw new InvalidOperationException("저장 확인용 파일을 찾을 수 없습니다.");
            Member<TextBox>(document, "name").Text = name;
        }
        var changedTabCount = DesktopTheme.Descendants(workspace).OfType<IAnalysisDocument>().Count(document => document.IsDirty);
        Require(changedTabCount >= 2, "The capture has multiple changed analysis tabs");
        foreach (var size in new[] { new Size(1280, 800), new Size(1024, 720) })
        {
            workspace.Size = size;
            await Task.Delay(220);
            Require(Modal<WorkspaceSaveSelection>(workspace.Close, dialog =>
            {
                var list = DesktopTheme.Descendants(dialog).OfType<CheckedListBox>().Single();
                Require(list.Items.Count == changedTabCount && list.CheckedItems.Count == changedTabCount, "Only changed work tabs are offered for saving");
                Require(list.Items.Cast<string>().Any(item => item.Contains("변경안 A", StringComparison.Ordinal)) &&
                    list.Items.Cast<string>().Any(item => item.Contains("변경안 B", StringComparison.Ordinal)), "Both changed names appear");
                Save(dialog, folder, $"workspace-close-many-{size.Width}x{size.Height}", log, includePopups: true);
            }), "Attempting to close the workspace opens the grouped save dialog");
            Require(!workspace.IsDisposed, "Cancelling keeps the workspace and both changed tabs");
        }
        log.AppendLine("통과 · 여러 탭 저장 확인의 이름·선택 항목 및 취소");

        log.AppendLine("통과 · 배지·파일 연결 Windows 검사");

        var retired = Path.Combine(inputs.FullName, "beta65-compat.khca26");
        var supported = Path.Combine(inputs.FullName, "signal-compat.khca26");
        var roundtrip = Path.Combine(inputs.FullName, "signal-compat-roundtrip.khca26");
        File.WriteAllText(retired, """{"standardEdition":2026,"version":1,"facility":"grade-separation","input":{}}""");
        SignalFiles.Write(supported, example);
        int retiredNotices = 0;
        var oldAutomatic = AppMessage.Automatic;
        try
        {
            AppMessage.Automatic = (text, _) =>
            {
                Require(text == AnalysisWindows.RetiredProjectMessage, "Expected K-GSS compatibility notice only");
                retiredNotices++;
                return DialogResult.OK;
            };
            await windows.OpenSelectedProjects(workspace, [retired, supported], _ => { }, CancellationToken.None);
        }
        finally { AppMessage.Automatic = oldAutomatic; }
        Require(retiredNotices == 1 && workspace.FindDocument(retired) is null &&
            workspace.FindDocument(supported) is SignalWindow, "Retired project skipped and signal project opened");
        SignalFiles.Write(roundtrip, SignalFiles.ReadForAnalysis(supported));
        Require(File.ReadAllText(roundtrip) == File.ReadAllText(supported), "Signal project survives mixed-open native roundtrip");
        log.AppendLine("통과 · 입체화검토 파일 안내 후 건너뛰기와 신호 파일 왕복 1건");
        await CheckWorkspaceSaveResults(folder, log);

        static void Require(bool result, string scenario)
        {
            if (!result) throw new InvalidOperationException(scenario);
        }

        static bool HasVisibleToolTip()
        {
            var found = false;
            EnumThreadWindows(GetCurrentThreadId(), (window, _) =>
            {
                if (!IsWindowVisible(window)) return true;
                var kind = new StringBuilder(128);
                GetClassName(window, kind, kind.Capacity);
                found = kind.ToString().Contains("tooltips_class32", StringComparison.OrdinalIgnoreCase);
                return !found;
            }, IntPtr.Zero);
            return found;
        }

        static async Task WaitForFallback(Process process, string project, bool freezeUi)
        {
            var elapsed = Stopwatch.StartNew();
            while (elapsed.Elapsed < TimeSpan.FromSeconds(25))
            {
                process.Refresh();
                if (process.HasExited)
                    throw new InvalidOperationException($"별도 창에서 {project}을 열기 전에 프로세스가 종료됐습니다. 종료 코드 {process.ExitCode}.");
                if (process.MainWindowTitle.Contains(project, StringComparison.Ordinal)) return;
                // A slow child process may only send its request after a fixed delay would have ended.
                // Keep the primary UI stalled until the child has actually opened its own file.
                if (freezeUi) Thread.Sleep(40);
                else await Task.Delay(40);
            }
            throw new InvalidOperationException($"25초 안에 별도 창에서 {project}을 열지 못했습니다. 마지막 제목: {process.MainWindowTitle}");
        }

        static async Task WaitUntil(Func<bool> predicate, string scenario)
        {
            var elapsed = Stopwatch.StartNew();
            while (!predicate())
            {
                if (elapsed.Elapsed > TimeSpan.FromSeconds(15)) throw new InvalidOperationException(scenario);
                await Task.Delay(30);
            }
        }

        static Process StartNewProcess(params string[] paths)
        {
            var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
            foreach (var path in paths) start.ArgumentList.Add(path);
            return Process.Start(start) ?? throw new InvalidOperationException("Start KHCA");
        }

        static async Task Launch(params string[] paths)
        {
            using var process = StartNewProcess(paths);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            try { await process.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException) { if (!process.HasExited) process.Kill(); throw; }
            Require(process.ExitCode == 0, "Secondary activation process exited normally");
        }
    }
}
