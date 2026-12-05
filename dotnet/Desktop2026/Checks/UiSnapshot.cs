using System.Runtime.InteropServices;
using System.Text;

namespace Khcm.Desktop;

// Screen check used by CI (.github/workflows/ui-snapshots.yml): "KHCA-2026.exe --ui-snapshot <folder>"
// opens the start page and every analysis at a wide and a narrow window size, runs each analysis with
// its default input, and saves a PNG of the window after each step. Message boxes that appear are
// answered with Cancel/No/OK and their text is written to log.txt. Not used in normal runs.
internal static class UiSnapshot
{
    internal static bool TryRun(string[] args)
    {
        if (args.Length < 2 || args[0] != "--ui-snapshot") return false;
        var folder = Path.GetFullPath(args[1]);
        var tool = args.ElementAtOrDefault(2);
        Directory.CreateDirectory(folder);
        var logPath = Path.Combine(folder, "log.txt");
        // An unhandled UI exception would open a dialog this run cannot close; record it and carry on.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        using var windows = new AnalysisWindows();
        windows.Start(null);
        var log = new StringBuilder();
        Application.ThreadException += (_, e) =>
        {
            log.AppendLine("예외: " + e.Exception);
            File.WriteAllText(logPath, log.ToString(), new UTF8Encoding(false));
        };
        // Program message windows (AppMessage) answer at once, the way a closed Windows message box would.
        AppMessage.Automatic = (text, buttons) =>
        {
            log.AppendLine("대화상자: " + text.Replace('\n', ' '));
            return buttons switch
            {
                MessageBoxButtons.YesNoCancel or MessageBoxButtons.OKCancel or MessageBoxButtons.RetryCancel => DialogResult.Cancel,
                MessageBoxButtons.YesNo => DialogResult.No,
                _ => DialogResult.OK,
            };
        };
        var closer = new System.Windows.Forms.Timer { Interval = 250 };
        closer.Tick += (_, _) => CloseDialogs(log);
        closer.Start();
        var workspace = (WorkspaceWindow)windows.MainForm!;
        workspace.Shown += async (_, _) =>
        {
            try
            {
                if (tool == "toolbar-overflow") await CaptureToolbarBaseline(workspace, folder, log);
                else await Capture(workspace, folder, log, tool);
            }
            catch (Exception error)
            {
                log.AppendLine("오류: " + error);
                if (tool == "toolbar-overflow")
                {
                    File.WriteAllText(logPath, log.ToString(), new UTF8Encoding(false));
                    Environment.Exit(1);
                }
            }
            File.WriteAllText(Path.Combine(folder, "log.txt"), log.ToString(), new UTF8Encoding(false));
            // Unsaved-input prompts would keep the window open, so leave without closing it.
            Environment.Exit(0);
        };
        Application.Run(windows);
        return true;
    }

    private static async Task CaptureToolbarBaseline(WorkspaceWindow workspace, string folder, StringBuilder log)
    {
        workspace.WindowState = FormWindowState.Normal;
        workspace.Location = Screen.FromControl(workspace).WorkingArea.Location;
        foreach (var (title, name, open) in workspace.SnapshotTargets().Where(target =>
                     target.Name is nameof(SignalWindow) or nameof(UnsignalizedWindow) or nameof(RoundaboutWindow)))
        {
            workspace.Size = new Size(1280, 800);
            open();
            await Task.Delay(300);
            var strip = workspace.SnapshotToolbar()!;
            if (!Screen.FromControl(workspace).Bounds.Contains(workspace.Bounds))
                throw new InvalidOperationException($"Windows 직접 캡처 영역 부족: {workspace.Bounds}");
            if (strip.OverflowButton.Visible)
                throw new InvalidOperationException($"{title}: 1280px 기준 화면에서 넘침");
            Save(workspace, folder, $"toolbar-{name}-wide", log);
        }
    }

    private static async Task Capture(WorkspaceWindow workspace, string folder, StringBuilder log, string? tool)
    {
        if (tool is null)
        {
            using var splash = new StartupSplash();
            using var preview = new Bitmap(splash.ClientSize.Width, splash.ClientSize.Height);
            using var frame = Graphics.FromImage(preview);
            foreach (var (name, time) in new[]
            {
                ("startup-splash-stagger", StartupSplash.SubtitleDelay / 2),
                ("startup-splash-blur", StartupSplash.SubtitleDelay + StartupSplash.SubtitleDuration / 3),
                ("startup-splash-shine", StartupSplash.ShineDelay + StartupSplash.ShineDuration / 2),
                ("startup-splash", StartupSplash.Duration),
            })
            {
                splash.DrawFrame(frame, time);
                preview.Save(Path.Combine(folder, name + ".png"));
            }
        }
        var targets = workspace.SnapshotTargets().Where(target => tool is null || target.Name == tool).ToArray();
        if (targets.Length == 0) throw new ArgumentException($"캡처할 분석 도구를 확인하세요. {tool}");
        log.AppendLine($"DPI {workspace.DeviceDpi}, 화면 {Screen.PrimaryScreen?.Bounds.Size}, 글꼴 {workspace.Font.Name} {workspace.Font.SizeInPoints}pt");
        var index = 0;
        // Capture a full CI screen and the smallest workspace the user can resize to.
        Size[] sizes = [new(1024, 740), workspace.MinimumSize];
        foreach (var size in sizes)
        {
            workspace.WindowState = FormWindowState.Normal;
            workspace.Location = Point.Empty;
            workspace.Size = size;
            await Task.Delay(1200);
            Save(workspace, folder, $"{index++:00}-start-{size.Width}", log);
            foreach (var (title, name, open) in targets)
            {
                open();
                await Task.Delay(1100);
                var workflowTabs = DesktopTheme.Descendants(workspace.ActiveAnalysis!).OfType<TabControl>().First();
                if (workflowTabs.TabPages[workflowTabs.TabCount - 1].Text != "분석 결과")
                    throw new InvalidOperationException($"{title}: 마지막 탭에 분석 결과를 배치해야 합니다.");
                log.AppendLine($"{title}: 마지막 분석 결과 탭 확인");
                Save(workspace, folder, $"{index++:00}-{name}-{size.Width}-input", log);
                // One open drop-down list per analysis at the wide size, to check the list rows.
                if (size == sizes[0] && workspace.ActiveAnalysis is { } active &&
                    DesktopTheme.Descendants(active).OfType<ComboBox>().FirstOrDefault(box => box.Visible && box.Enabled && box.Items.Count > 1) is { } combo)
                {
                    combo.Focus();
                    combo.DroppedDown = true;
                    await Task.Delay(500);
                    Save(workspace, folder, $"{index++:00}-{name}-{size.Width}-dropdown", log, includePopups: true);
                    combo.DroppedDown = false;
                    await Task.Delay(200);
                }
                // Load the first handbook or verification example so the result tab has content.
                if (workspace.SnapshotToolbar()?.Items.Cast<ToolStripItem>().FirstOrDefault(item =>
                        item.Available && item.Enabled && (item.Text ?? "").Contains("예제")) is { } example)
                {
                    var first = example is ToolStripDropDownItem { HasDropDownItems: true } menu
                        ? menu.DropDownItems.Cast<ToolStripItem>().FirstOrDefault(item => item is not ToolStripSeparator && item.Enabled)
                        : example;
                    if (size == sizes[0] && example is ToolStripDropDownItem { Text: "편람 예제" } handbook)
                    {
                        if (DesktopTheme.CustomColors && handbook.DropDown.Renderer is not MenuRenderer)
                            throw new InvalidOperationException($"{title}: 편람 예제 메뉴 디자인");
                        log.AppendLine($"{title}: 편람 예제 메뉴 디자인 확인");
                        if (handbook.Placement == ToolStripItemPlacement.Main && workspace.ActiveAnalysis is SignalWindow or UnsignalizedWindow)
                        {
                            handbook.ShowDropDown();
                            await Task.Delay(200);
                            Save(workspace, folder, $"handbook-menu-{name}", log, includePopups: true);
                            handbook.HideDropDown();
                        }
                    }
                    log.AppendLine($"{title}: {first?.Text} 불러오기");
                    first?.PerformClick();
                    await Task.Delay(900);
                }
                if (workspace.SnapshotCommand("분석 실행") is { Enabled: true } run)
                {
                    log.AppendLine($"{title}: 분석 실행");
                    run.PerformClick();
                    await Task.Delay(1500);
                    Save(workspace, folder, $"{index++:00}-{name}-{size.Width}-result", log);
                    // The right result panel shows only on wide screens (not this 1024px runner): log what it
                    // holds and draw it on its own at the wide size.
                    if (workspace.ActiveAnalysis is { } analysis && AnalysisPresentation.Get(analysis) is { } state)
                    {
                        log.AppendLine($"{title}: 오른쪽 결과 · {state.Basis ?? "기준 없음"} · 등급 {state.Grade ?? "없음"} · " +
                            string.Join(", ", state.Metrics.Select(metric => $"{metric.Label} {metric.Value}")));
                        if (size == sizes[0])
                        {
                            using var panel = new ResultSidebar { Size = new Size(DesktopTheme.Px(workspace, DesktopTheme.SummaryWidth), 620) };
                            panel.CreateControl();
                            panel.Update(state, true, true);
                            panel.PerformLayout();
                            using var bitmap = new Bitmap(panel.Width, panel.Height);
                            panel.DrawToBitmap(bitmap, new Rectangle(Point.Empty, panel.Size));
                            bitmap.Save(Path.Combine(folder, $"sidebar-{name}.png"));
                        }
                    }
                    else log.AppendLine($"{title}: 오른쪽 결과 없음");
                }
                else log.AppendLine($"{title}: 분석 실행 버튼 없음 또는 비활성");
                if (workspace.ActiveAnalysis is UnsignalizedWindow unsignalized &&
                    workspace.SnapshotCommand("편람 예제") is ToolStripDropDownItem { DropDownItems.Count: > 1 } examples)
                {
                    examples.DropDownItems[1].PerformClick();
                    await Task.Delay(350);
                    Save(workspace, folder, $"unsignalized-result-summary-{size.Width}", log);
                    var details = DesktopTheme.Descendants(unsignalized).OfType<RoundedGroupBox>()
                        .Single(card => card.Text == "이동류 상세");
                    DesktopTheme.Descendants(unsignalized).OfType<Panel>()
                        .Single(control => control.AutoScroll && control.Contains(details)).ScrollControlIntoView(details);
                    await Task.Delay(150);
                    Save(workspace, folder, $"unsignalized-result-movements-{size.Width}", log);
                    var editors = DesktopTheme.Descendants(unsignalized).OfType<TabControl>().ToArray();
                    var main = editors.Single(tab => tab.TabCount > 0 && tab.TabPages[0].Text == "입력");
                    main.SelectedIndex = 0;
                    var directions = editors.Single(tab => tab.AccessibleName == "교통량 입력 접근로");
                    directions.SelectedTab = directions.TabPages.Cast<TabPage>().Single(tab => tab.Text == "WB");
                    var inputs = DesktopTheme.Descendants(main.TabPages[0]).ToArray();
                    var grid = inputs.OfType<DataGridView>().Single(control => control.AccessibleName == "접근로별 첨두 교통량 입력표");
                    var scroll = inputs.OfType<ScrollableControl>().First(control => control.AutoScroll && control.Contains(grid));
                    scroll.AutoScrollPosition = Point.Empty;
                    await Task.Delay(350);
                    Save(workspace, folder, $"unsignalized-approaches-{size.Width}", log);
                    var surveyTime = inputs.OfType<ComboBox>().Single(control => control.AccessibleName == "조사시간대");
                    surveyTime.Focus();
                    await Task.Delay(200);
                    Save(workspace, folder, $"unsignalized-survey-focus-{size.Width}", log);
                    var specialInputs = inputs.OfType<RoundedGroupBox>().Single(card => card.Text == "특수 입력");
                    scroll.ScrollControlIntoView(specialInputs);
                    await Task.Delay(150);
                    Save(workspace, folder, $"unsignalized-special-input-{size.Width}", log);
                    scroll.ScrollControlIntoView(grid);
                    grid.CurrentCell = grid[2, 0];
                    grid.Focus();
                    await Task.Delay(150);
                    Save(workspace, folder, $"unsignalized-approaches-editor-{size.Width}", log);
                    var geometry = inputs.OfType<RoundedGroupBox>().Single(card => card.Text == "도로 제원");
                    scroll.ScrollControlIntoView(geometry);
                    await Task.Delay(150);
                    Save(workspace, folder, $"unsignalized-road-geometry-{size.Width}", log);
                    if (size == sizes[0])
                    {
                        var normalItemSize = directions.ItemSize;
                        workspace.WindowState = FormWindowState.Maximized;
                        directions.ItemSize = new Size(normalItemSize.Width, (int)Math.Round(normalItemSize.Height * 1.5));
                        directions.PerformLayout();
                        scroll.ScrollControlIntoView(directions);
                        await Task.Delay(150);
                        Save(workspace, folder, "unsignalized-tabs-maximized-enlarged", log);
                        directions.ItemSize = normalItemSize;
                        directions.PerformLayout();
                        workspace.WindowState = FormWindowState.Normal;
                        workspace.Location = Point.Empty;
                        workspace.Size = size;
                    }
                }

            }
        }
    }

    private static void Save(Form form, string folder, string name, StringBuilder log, bool includePopups = false)
    {
        if (!includePopups) form.Activate();
        form.Refresh();
        Application.DoEvents();
        var bounds = form.Bounds;
        using var bitmap = new Bitmap(bounds.Width, bounds.Height);
        var screen = Screen.FromControl(form).Bounds;
        if (screen.Contains(bounds))
        {
            using var graphics = Graphics.FromImage(bitmap);
            graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        }
        else
        {
            // Larger than the CI screen: let the controls paint themselves instead.
            form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bounds.Size));
            name += "-drawn";
        }
        bitmap.Save(Path.Combine(folder, name + ".png"), System.Drawing.Imaging.ImageFormat.Png);
        log.AppendLine("저장 " + name);
        // Keep the log on disk as it grows, so a hang still leaves a record of how far it got.
        File.WriteAllText(Path.Combine(folder, "log.txt"), log.ToString(), new UTF8Encoding(false));
    }

    private static void CloseDialogs(StringBuilder log)
    {
        EnumThreadWindows(GetCurrentThreadId(), (window, _) =>
        {
            var type = new StringBuilder(64);
            GetClassName(window, type, type.Capacity);
            if (type.ToString() != "#32770" || !IsWindowVisible(window)) return true;
            var text = new StringBuilder();
            EnumChildWindows(window, (child, _) =>
            {
                var childType = new StringBuilder(64);
                GetClassName(child, childType, childType.Capacity);
                if (childType.ToString() == "Static")
                {
                    var line = new StringBuilder(1024);
                    GetWindowText(child, line, line.Capacity);
                    if (line.Length > 0) text.Append(line).Append(' ');
                }
                return true;
            }, IntPtr.Zero);
            log.AppendLine("대화상자: " + text.ToString().Trim().Replace('\n', ' '));
            foreach (var command in new[] { 2, 7, 1 }) // IDCANCEL, IDNO, IDOK
                SendMessage(window, 0x0111, command, IntPtr.Zero);
            return true;
        }, IntPtr.Zero);
    }

    private delegate bool EnumProc(IntPtr window, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint thread, EnumProc callback, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr parent, EnumProc callback, IntPtr parameter);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder text, int size);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window, int message, int wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
}
