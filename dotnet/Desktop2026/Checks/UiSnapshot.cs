using System.Runtime.InteropServices;
using System.Text;

namespace Khcm.Desktop;

// Screen check used by CI (.github/workflows/ui-snapshots.yml): "KHCA-2026.exe --ui-snapshot <folder>"
// opens the start page and every analysis at a wide and a narrow window size, runs each analysis with
// its default input, and saves a PNG of the window after each step. Message boxes that appear are
// answered with Cancel/No/OK and their text is written to log.txt. Not used in normal runs.
internal static partial class UiSnapshot
{
    internal static async Task ClickAnalysisCommand(ToolStripItem command)
    {
        command.PerformClick();
        if (command is not AnalysisRunButton) return;
        var wait = System.Diagnostics.Stopwatch.StartNew();
        while (!command.Enabled && wait.ElapsedMilliseconds < 5_000) await Task.Delay(15);
        if (!command.Enabled) throw new InvalidOperationException("분석 실행 명령이 완료되지 않았습니다.");
    }

    internal static void WaitForAnalysisCommand(ToolStripItem command)
    {
        var wait = System.Diagnostics.Stopwatch.StartNew();
        while (!command.Enabled && wait.ElapsedMilliseconds < 5_000)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        if (!command.Enabled) throw new InvalidOperationException("분석 실행 명령이 완료되지 않았습니다.");
    }

    internal static bool TryRun(string[] args)
    {
        if (args.Length < 2 || args[0] != "--ui-snapshot") return false;
        var folder = Path.GetFullPath(args[1]);
        var tool = args.ElementAtOrDefault(2);
        Directory.CreateDirectory(folder);
        var logPath = Path.Combine(folder, "log.txt");
        using var windows = new AnalysisWindows();
        windows.Start(null);
        var log = new StringBuilder();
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
        using var closer = new System.Windows.Forms.Timer { Interval = 250 };
        closer.Tick += (_, _) => CloseDialogs(log);
        var review = tool == "facility-review";
        // The report files are compared with sheets of the original examples, which the detail page holds.
        SectionTabs.DetailForCheck = review && args.Contains("--reports-only") || tool is "motion-review" or "numeric-inputs" or "repeat-analysis" or "dpi-layout" or "dpi-probe";
        if (!review && tool != "repeat-analysis") closer.Start();
        var workspace = (WorkspaceWindow)windows.MainForm!;
        workspace.Shown += async (_, _) =>
        {
            try
            {
                if (tool == "workspace-performance")
                    await MeasureWorkspace(windows, workspace, folder, args.ElementAtOrDefault(3));
                else if (tool == "workspace-resources")
                    await TraceWorkspaceResources(windows, folder, args.ElementAtOrDefault(3));
                else if (tool == "repeat-analysis")
                    await RepeatAnalysis(workspace, folder, args.ElementAtOrDefault(3));
                else if (tool == "numeric-inputs")
                    await AuditNumericInputs(workspace, folder, args.ElementAtOrDefault(3), args.ElementAtOrDefault(4));
                else if (tool == "local-import-review")
                    await AuditLocalImports(windows, workspace, folder, args.ElementAtOrDefault(3));
                else if (review) await CaptureFacilityReview(workspace, folder, log, args.ElementAtOrDefault(3),
                    args.Contains("--full-review"), args.Contains("--reports-only"));
                else if (tool == "motion-review") await CaptureMotionReview(workspace, folder, log);
                else if (tool == "toolbar-overflow") await CaptureToolbarOverflow(workspace, folder, log);
                else if (tool == "facility-results") await CaptureFacilityResults(workspace, folder, log);
                else if (tool == "full-review") await Capture(workspace, folder, log, null, fullReview: true, dialogCloser: closer);
                else if (tool is "dpi-layout" or "dpi-probe")
                    await CaptureDisplayScale(workspace, folder, log, probe: tool == "dpi-probe",
                        highDpi: args.Contains("--192-dpi") ? 192 : args.Contains("--168-dpi") ? 168 : 144, switchesOnly: args.Contains("--switch-times"));
                else if (tool == "tool-switch") await CaptureToolSwitch(workspace, folder, log);
                else if (tool == "workspace-open") await CaptureWorkspaceOpen(windows, workspace, folder, log);
                else if (tool == "marking-cards") MarkingCardScreenCheck.Capture(workspace, folder);
                else await Capture(workspace, folder, log, tool);
            }
            catch (Exception error)
            {
                log.AppendLine("오류: " + error);
                Environment.ExitCode = 1;
            }
            File.WriteAllText(logPath, log.ToString(), new UTF8Encoding(false));
            closer.Stop();
            if (tool is "dpi-layout" or "dpi-probe")
            {
                // The display has been restored and the captures and log have been closed.
                // Signal the runner before WinForms releases all the native child windows.
                var result = Path.Combine(folder, "dpi-result.txt");
                File.WriteAllText(result + ".pending", Environment.ExitCode == 0 ? "PASS" : "FAIL");
                File.Move(result + ".pending", result, overwrite: true);
                windows.ExitThread();
                return;
            }
            // These documents are synthetic. Close the normal WinForms message loop after the checks.
            AppMessage.Automatic = (_, buttons) => buttons switch
            {
                MessageBoxButtons.YesNoCancel or MessageBoxButtons.YesNo => DialogResult.No,
                _ => DialogResult.OK,
            };
            workspace.Close();
            if (!workspace.IsDisposed)
            {
                Environment.ExitCode = 1;
                File.AppendAllText(logPath, "오류: 검사 뒤 작업 창이 닫히지 않았습니다." + Environment.NewLine);
                workspace.Dispose();
                windows.ExitThread();
            }
        };
        Application.Run(windows);
        return true;
    }

    private static async Task CaptureToolbarOverflow(WorkspaceWindow workspace, string folder, StringBuilder log)
    {
        workspace.WindowState = FormWindowState.Normal;
        workspace.MinimumSize = new Size(600, 680);
        workspace.Location = Screen.FromControl(workspace).WorkingArea.Location;
        var positions = new List<string> { "tool,width,command,glyph,icon_x,text_x" };
        var toolbarBounds = new List<string> { "tool,command,x,y,width,height" };
        foreach (var (title, name, open) in workspace.SnapshotTargets().Where(target =>
                     target.Name is nameof(SignalWindow) or nameof(UnsignalizedWindow) or nameof(RoundaboutWindow)))
        {
            workspace.Size = new Size(1280, 800);
            Cursor.Position = workspace.PointToScreen(new Point(20, workspace.ClientSize.Height - 10));
            open();
            await Task.Delay(300);
            var strip = workspace.SnapshotToolbar()!;
            strip.ShowItemToolTips = false;
            var overflow = strip.OverflowButton;
            var commands = strip.Items.Cast<ToolStripItem>().Where(item => item.Available && item is not ToolStripSeparator).ToArray();
            Check(!overflow.Visible && commands.All(item => item.Placement == ToolStripItemPlacement.Main), "1280px에서 모든 명령 표시");
            SaveDirect($"toolbar-{name}-wide");
            foreach (var item in commands.Where(item => item.Text is "일괄 분석" or "분석지 내보내기"))
            {
                var p = strip.PointToScreen(item.Bounds.Location) - (Size)workspace.Bounds.Location;
                toolbarBounds.Add($"{name},{item.Text},{p.X},{p.Y},{item.Width},{item.Height}");
            }

            workspace.Size = new Size(1024, 720);
            await Task.Delay(200);
            if (overflow.Visible && !commands.Any(item => item.Placement == ToolStripItemPlacement.Overflow && item.Text == "일괄 분석"))
            {
                overflow.ShowDropDown();
                await Task.Delay(150);
                SaveDirect($"toolbar-{name}-1024-menu", includePopups: true);
                overflow.HideDropDown();
            }
            else SaveDirect($"toolbar-{name}-1024");
            for (var width = 1024; width >= 650; width -= 10)
            {
                workspace.Size = new Size(width, 720);
                if (overflow.Visible && commands.Any(item => item.Placement == ToolStripItemPlacement.Overflow && item.Text == "일괄 분석")) break;
            }
            await Task.Delay(250);
            Check(overflow.Visible && overflow.AccessibleName == "더 보기 명령", "넘침 버튼과 접근성 이름");
            var remaining = commands.Where(item => item.Placement == ToolStripItemPlacement.Main).ToArray();
            Check(new[] { "새 분석", "분석 실행", "분석지 내보내기" }.All(
                text => remaining.Any(item => item.Text == text)), "필수 명령 3개 표시");
            Check(commands.All(item => item.Placement != ToolStripItemPlacement.None), "모든 명령을 툴바 또는 넘침 메뉴에 배치");
            var moved = commands.Where(item => item.Placement == ToolStripItemPlacement.Overflow).ToArray();
            var order = new[] { "일괄 분석", "결과 CSV", Program.ConvertKhcsCommand, "편람 예제", "다른 이름으로 저장", "저장", "파일 열기" }
                .Where(text => commands.Any(item => item.Text == text)).ToArray();
            Check(order.TakeWhile(text => moved.Any(item => item.Text == text)).Count() ==
                order.Count(text => moved.Any(item => item.Text == text)), "지정한 우선순위대로 넘김");
            var face = AnalysisToolbarRenderer.OverflowFace(strip);
            var center = overflow.Bounds.Top + face.Top + face.Height / 2f;
            Check(!DesktopTheme.CustomColors || face.Width >= DesktopTheme.Px(strip, 28),
                "넘침 버튼이 아이콘과 좌우 여백을 수용");
            Check(Math.Abs(center - (remaining[0].Bounds.Top + remaining[0].Bounds.Height / 2f)) <= 1,
                "넘침 버튼과 툴바 버튼의 세로 중심 차이 1px 이내");
            var toolbarRenderer = strip.Renderer as AnalysisToolbarRenderer;
            Check(!DesktopTheme.CustomColors || toolbarRenderer is not null &&
                (overflow.DropDown.Renderer == toolbarRenderer || overflow.DropDown.Renderer == toolbarRenderer.OverflowMenu),
                "넘침 메뉴의 공통 테마 렌더러 연결");
            SaveDirect($"toolbar-{name}-narrow");

            var previous = Cursor.Position;
            try
            {
                Cursor.Position = strip.PointToScreen(new Point(overflow.Bounds.Left + face.Left + face.Width / 2,
                    (int)Math.Round(center)));
                await Task.Delay(300);
                SaveDirect($"toolbar-{name}-hover", includePopups: true);
                Cursor.Position = previous;
                await Task.Delay(200);
                var renderer = (strip.Renderer as AnalysisToolbarRenderer)?.OverflowMenu;
                var textPositions = new Dictionary<ToolStripItem, int>();
                if (renderer is not null) renderer.OverflowTextPosition = (item, x) => textPositions[item] = x;
                overflow.ShowDropDown();
                await Task.Delay(250);
                if (renderer is not null)
                {
                    renderer.OverflowTextPosition = null;
                    Check(textPositions.Count == moved.Length && textPositions.Values.Max() - textPositions.Values.Min() <= 1,
                        "넘침 메뉴 항목의 글자 시작 위치 차이 1px 이내");
                    Check(moved.All(item => item.Width >= MenuRenderer.OverflowItemWidth(overflow.DropDown, item)),
                        "넘침 메뉴 아이콘과 명령 이름이 항목 폭 안에 표시");
                    foreach (var (item, textX) in textPositions)
                    {
                        var glyph = Glyphs.ForCommand(item.Text);
                        var iconX = glyph is null ? "" : (item.Bounds.Left + DesktopTheme.Px(strip, 8)).ToString();
                        positions.Add($"{name},{workspace.Width},{item.Text},{glyph},{iconX},{textX}");
                    }
                }
                Check(overflow.DropDown.Visible && moved.All(item => item.GetCurrentParent() == overflow.DropDown) &&
                    moved.Zip(moved.Skip(1)).All(pair => pair.First.Bounds.Top < pair.Second.Bounds.Top),
                    "넘침 메뉴 명령을 원래 순서대로 세로 표시");
                SaveDirect($"toolbar-{name}-menu", includePopups: true);
                if (workspace.Width == 1024) SaveDirect($"toolbar-{name}-1024-menu", includePopups: true);
            }
            finally
            {
                overflow.HideDropDown();
                Cursor.Position = previous;
            }

            void Check(bool condition, string description)
            {
                if (!condition) throw new InvalidOperationException($"{title} {workspace.Width}px · {description}");
                log.AppendLine($"통과: {title} {workspace.Width}px · {description}");
            }
        }

        File.WriteAllLines(Path.Combine(folder, "overflow-text-positions.csv"), positions);
        File.WriteAllLines(Path.Combine(folder, "toolbar-item-bounds.csv"), toolbarBounds);

        void SaveDirect(string name, bool includePopups = false)
        {
            if (!Screen.FromControl(workspace).Bounds.Contains(workspace.Bounds))
                throw new InvalidOperationException($"Windows 직접 캡처 영역 부족: {workspace.Bounds}");
            Save(workspace, folder, name, log, includePopups);
        }
    }

    private static async Task Capture(WorkspaceWindow workspace, string folder, StringBuilder log, string? tool, bool fullReview = false,
        System.Windows.Forms.Timer? dialogCloser = null)
    {
        if (tool is null)
        {
            using var splash = new StartupSplash();
            foreach (var (name, time) in new[]
            {
                ("startup-splash-stagger", StartupSplash.SubtitleDelay / 2),
                ("startup-splash-blur", StartupSplash.SubtitleDelay + StartupSplash.SubtitleDuration / 3),
                ("startup-splash-shine", StartupSplash.ShineDelay + StartupSplash.ShineDuration / 2),
                ("startup-splash", StartupSplash.Duration),
            })
            {
                using var preview = splash.RenderSurface(splash.DeviceDpi, time);
                preview.Save(Path.Combine(folder, name + ".png"));
            }
        }
        var targets = workspace.SnapshotTargets().Where(target => tool is null ? target.Name != nameof(GradeWindow) : target.Name == tool).ToArray(); // 입체화검토는 GradeScreenCheck에서 촬영한다.
        if (targets.Length == 0) throw new ArgumentException($"캡처할 분석 도구를 확인하세요. {tool}");
        log.AppendLine($"DPI {workspace.DeviceDpi}, 화면 {Screen.PrimaryScreen?.Bounds.Size}, 글꼴 {workspace.Font.Name} {workspace.Font.SizeInPoints}pt");
        var index = 0;
        // Capture a full CI screen and the smallest workspace the user can resize to.
        Size[] sizes = fullReview ? [new(1280, 800), new(1024, 720)] : [new(1024, 740), workspace.MinimumSize];
        foreach (var size in sizes)
        {
            workspace.WindowState = FormWindowState.Normal;
            workspace.Location = Point.Empty;
            workspace.Size = size;
            await Task.Delay(1200);
            if (fullReview && (workspace.DeviceDpi != 96 || workspace.Size != size ||
                !Screen.FromControl(workspace).WorkingArea.Contains(workspace.Bounds)))
            {
                log.AppendLine($"미실행 · {size.Width}×{size.Height}의 Windows 실제 창을 확보하지 못했습니다.");
                continue;
            }
            Cursor.Position = new Point(workspace.Right + 6, workspace.Bottom + 6);
            Save(workspace, folder, $"{index++:00}-start-{size.Width}", log);
            if (fullReview && workspace.MainMenuStrip is { } rootMenu)
            {
                foreach (var (text, key) in new[] { ("파일", "file"), ("보기", "view"), ("도움말", "help") })
                {
                    var command = rootMenu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == text);
                    command.ShowDropDown();
                    await Task.Delay(160);
                    Save(workspace, folder, $"workspace-{key}-menu-{size.Width}x{size.Height}", log, includePopups: true);
                    command.HideDropDown();
                }
                CaptureHelpDialogs(rootMenu, folder, log, size);
            }
            foreach (var (title, name, open) in targets)
            {
                open();
                await Task.Delay(1100);
                var workflowTabs = DesktopTheme.Descendants(workspace.ActiveAnalysis!).OfType<TabControl>().First();
                if (workflowTabs.TabPages[workflowTabs.TabCount - 1].Text != "분석 결과")
                    throw new InvalidOperationException($"{title}: 마지막 탭에 분석 결과를 배치해야 합니다.");
                log.AppendLine($"{title}: 마지막 분석 결과 탭 확인");
                Save(workspace, folder, $"{index++:00}-{name}-{size.Width}-input", log);
                if (workspace.ActiveAnalysis is ISectionDocument sections)
                {
                    if (size == sizes[0]) await CheckSectionState(workspace, sections);
                    await CaptureSections(sections, (kind, description) =>
                        Save(workspace, folder, $"{index++:00}-{name}-{size.Width}-{kind}", log, includePopups: kind=="sections-area"));
                }
                if (workspace.ActiveAnalysis is IFacilityTableDocument tables)
                    await CaptureTables(tables, kind => Save(workspace, folder, $"{index++:00}-{name}-{size.Width}-{kind}", log, includePopups: true));
                if (workspace.ActiveAnalysis is DiamondWindow junctions)
                {
                    junctions.ShowPair(Khcm.Edition2026.DiamondPairExamples.Load(2), null);
                    await Task.Delay(300);
                    Save(workspace, folder, $"{index++:00}-{name}-{size.Width}-two-junctions", log);
                }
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
                    OpenDiamondDetail(workspace, 1);
                    await Task.Delay(900);
                }
                if (workspace.SnapshotCommand("분석 실행") is { Enabled: true } run)
                {
                    log.AppendLine($"{title}: 분석 실행");
                    await ClickAnalysisCommand(run);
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
                if (size == sizes[0]) await CheckThemes(workspace, folder, name, log);
                if (fullReview && workspace.ActiveAnalysis is SignalWindow)
                    CaptureNativeFileDialogs(workspace, folder, log, size, dialogCloser);
                if (workspace.ActiveAnalysis is UnsignalizedWindow unsignalized &&
                    workspace.SnapshotCommand("편람 예제") is ToolStripDropDownItem { DropDownItems.Count: > 1 } examples)
                {
                    examples.DropDownItems[1].PerformClick();
                    unsignalized = (UnsignalizedWindow)workspace.ActiveAnalysis!;
                    await ClickAnalysisCommand(workspace.SnapshotCommand("분석 실행")!);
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
                    var surveyTime = inputs.OfType<ComboBox>().Single(control => control.AccessibleName == "분석시간대");
                    surveyTime.Focus();
                    await Task.Delay(200);
                    Save(workspace, folder, $"unsignalized-survey-focus-{size.Width}", log);
                    if (fullReview)
                    {
                        surveyTime.Text = "09:15~10:15";
                        if (!SurveyTimeEditor.TryReadStart(surveyTime.Text, out var direct) || direct != new TimeOnly(9, 15))
                            throw new InvalidOperationException("분석시간대의 직접 입력이 반영되지 않았습니다.");
                        await Task.Delay(150);
                        Save(workspace, folder, $"unsignalized-survey-custom-time-{size.Width}x{size.Height}", log);
                    }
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

                if (fullReview && workspace.ActiveAnalysis is { } finished)
                {
                    var automatic = AppMessage.Automatic;
                    try
                    {
                        AppMessage.Automatic = (text, buttons) =>
                            buttons == MessageBoxButtons.YesNoCancel && text.Contains("변경한 입력값을 저장할까요?", StringComparison.Ordinal)
                                ? DialogResult.No : automatic?.Invoke(text, buttons) ?? DialogResult.Cancel;
                        finished.Close();
                    }
                    finally { AppMessage.Automatic = automatic; }
                    if (workspace.ActiveAnalysis is not null)
                        throw new InvalidOperationException($"{title}: 다음 캡처 전 검사용 분석 탭을 닫지 못했습니다.");
                }
            }
        }
    }

    // An example of the tool opens as two intersections. The result cards and the report of the detail page need its lane groups.
    private static void OpenDiamondDetail(WorkspaceWindow workspace, int number)
    {
        if (workspace.ActiveAnalysis is DiamondWindow diamond) diamond.OpenExample(number, detail: true);
    }

    private static async Task CaptureFacilityResults(WorkspaceWindow workspace, string folder, StringBuilder log)
    {
        var targets = workspace.SnapshotTargets().Where(tool =>
            tool.Name is not (nameof(SignalWindow) or nameof(UnsignalizedWindow) or nameof(RoundaboutWindow) or nameof(GradeWindow))).ToArray();
        if (targets.Length != 11) throw new InvalidOperationException("공용 결과 화면 검사 대상은 11개 도구여야 합니다.");
        var desktop = Screen.PrimaryScreen?.WorkingArea.Size ?? Size.Empty;
        var sizes = desktop.Width >= 1280 && desktop.Height >= 800
            ? new[] { new Size(1280, 800), workspace.MinimumSize } : [workspace.MinimumSize];
        if (sizes.Length == 1) log.AppendLine($"넓은 창 미실행 · 작업 영역 {desktop}");
        log.AppendLine($"공용 결과 카드 · 모션 사용 가능 {MotionClock.Allowed}");
        var temp = Directory.CreateTempSubdirectory("khca-report-check-");
        try
        {
            foreach (var size in sizes)
            {
                workspace.WindowState = FormWindowState.Normal;
                workspace.Location = Point.Empty;
                workspace.Size = size;
                foreach (var (title, name, open) in targets)
                {
                    open();
                    await Task.Delay(200);
                    var toolbar = workspace.SnapshotToolbar() ?? throw new InvalidOperationException(title);
                    if (toolbar.Items.OfType<ToolStripDropDownItem>()
                        .FirstOrDefault(item => item.Text?.Contains("예제", StringComparison.Ordinal) == true && item.HasDropDownItems)
                        is not { } examples || examples.DropDownItems.Count == 0)
                        throw new InvalidOperationException($"{title}: 예제 명령이 없습니다.");
                    examples.DropDownItems[0].PerformClick();
                    OpenDiamondDetail(workspace, 1);
                    if (workspace.SnapshotCommand("분석 실행") is { } run) await ClickAnalysisCommand(run);
                    await Task.Delay(300);
                    var active = workspace.ActiveAnalysis ?? throw new InvalidOperationException(title);
                    if (active is ISectionDocument sections)
                    {
                        // The first example opens as one table row. Its result must be there before the
                        // retained input page is selected to check the shared result view.
                        if (sections.ActiveTable?.CurrentAnalysis is not { Result: not null } row)
                            throw new InvalidOperationException($"{title}: 편람 예제 1이 계산된 분석표로 열리지 않았습니다.");
                        log.AppendLine($"{title}: 편람 예제 1을 분석표로 열기 · 등급 {row.Result!.Los}");
                    }
                    if (active is IFacilityTableDocument { ResultTable: FacilityTableView facility })
                    {
                        if (facility.CurrentLine is not { Calculated: true } line)
                            throw new InvalidOperationException($"{title}: 편람 예제 1이 계산된 분석표로 열리지 않았습니다.");
                        log.AppendLine($"{title}: 편람 예제 1을 분석표로 열기 · 등급 {line.Grade}");
                    }
                    if (active is ITableDocument { ResultTable: not null })
                    {
                        var pages = DesktopTheme.Descendants(active).OfType<SectionTabs>().Single();
                        pages.SelectedTab = pages.TabPages.Cast<TabPage>().Single(page => page.Text == "상세 입력");
                        await ClickAnalysisCommand(workspace.SnapshotCommand("분석 실행")!);
                        await Task.Delay(300);
                    }
                    var view = DesktopTheme.Descendants(active).OfType<FacilityResultView>().Single();
                    var figures = DesktopTheme.Descendants(view).OfType<KeyFigures>().Single();
                    if (!view.Visible || !figures.Visible || figures.Width <= 0 || figures.Height <= 0)
                        throw new InvalidOperationException($"{title}: 핵심 결과 카드가 보이지 않습니다.");
                    var explain = DesktopTheme.Descendants(active).OfType<Button>().Single(button => button.Text == "계산 과정");
                    var navigation = explain.Parent!;
                    if (explain.Bounds.Bottom > navigation.Controls.OfType<TabControl>().Single().DisplayRectangle.Top)
                        throw new InvalidOperationException($"{title}: 계산 과정 버튼이 결과 콘텐츠와 겹쳤습니다.");
                    var seen = new HashSet<Control>();
                    Control? current = null;
                    while (navigation.SelectNextControl(current, true, true, true, false))
                    {
                        var focused = DesktopTheme.Descendants(navigation).FirstOrDefault(control => control.Focused);
                        if (focused is null || !seen.Add(focused)) break;
                        current = focused;
                    }
                    if (!seen.Contains(explain) || !seen.Contains(figures))
                        throw new InvalidOperationException($"{title}: 결과 Tab 순회 {string.Join(", ", seen.Select(control => control.GetType().Name))}");
                    log.AppendLine($"{title}: 계산 과정 버튼·핵심 결과 카드 Tab 접근 확인");
                    if (size == sizes[0])
                    {
                        var sheet = ((IAnalysisSheetSource)active).BuildAnalysisSheet();
                        var xlsx = Path.Combine(temp.FullName, name + ".xlsx");
                        var pdf = Path.Combine(temp.FullName, name + ".pdf");
                        AnalysisSheetExport.Write(sheet, xlsx);
                        AnalysisSheetExport.Write(sheet, pdf);
                        using var zip = System.IO.Compression.ZipFile.OpenRead(xlsx);
                        if (zip.GetEntry("xl/worksheets/sheet1.xml") is null || new FileInfo(pdf).Length == 0)
                            throw new InvalidOperationException($"{title}: Excel/PDF 분석지 생성 실패");
                        log.AppendLine($"{title}: 자체 Excel/PDF 생성 확인");
                    }
                    Save(workspace, folder, $"{name}-{size.Width}x{size.Height}-result", log);
                }
            }
        }
        finally { temp.Delete(true); }
    }

    private static void Save(Form form, string folder, string name, StringBuilder log, bool includePopups = false,
        Control? repaint = null, Form? expectedDialog = null)
    {
        if (!includePopups) form.Activate();
        if (repaint is null)
        {
            form.Refresh();
            Application.DoEvents();
        }
        else repaint.Refresh();
        var bounds = form.Bounds;
        ScreenCaptureGuard.RequireNoUnexpectedDialog(bounds, expectedDialog ?? form);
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
