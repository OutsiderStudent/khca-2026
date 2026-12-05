using System.Reflection;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class RoundaboutScreenCheck
{
    private static void ClickAccordion(Control root, string name) =>
        DesktopTheme.Descendants(root).OfType<RoundaboutDisclosure>().Single(button => button.AccessibleName == name)
            .AccessibilityObject.DoDefaultAction();

    private static void CheckCaptureScreens(AnalysisWindows context, string folder, TextWriter log, Action<bool, string> require)
    {
        var inputs = new[]
        {
            ("example-1", RoundaboutExamples.Load(1)),
            ("example-2", RoundaboutExamples.Load(2)),
            ("six-leg", new RoundaboutInput
            {
                Name = "6지 회전교차로 합성 검증", Form = RoundaboutForm.TwoLanes, Diameter = 45,
                Approaches = Enumerable.Range(0, 6).Select(i => new RoundaboutApproach(
                    $"접근로 {i + 1}", 2, 2, 0, i == 0 ? RoundaboutBypass.Yield : RoundaboutBypass.None,
                    i == 0 ? [new(3, 90, 10), new(5, 55, 5), new(5, 20, 5, true)] :
                        [new((i + 3) % 6, 90, 10), new((i + 5) % 6, 55, 5)])).ToArray(),
            }),
        };
        using (var fresh = new RoundaboutWindow(context))
            require(DesktopTheme.Descendants(fresh).OfType<TabControl>().Single(tab =>
                tab.AccessibleName == "선택 접근로 편집").SelectedIndex == 0, "새 분석은 교차로 세그먼트에서 시작");
        var workspace = (WorkspaceWindow)context.MainForm!;
        var area = Screen.FromControl(workspace).WorkingArea;
        log.WriteLine($"Windows 작업 영역 {area.Size}, DPI {workspace.DeviceDpi}");
        foreach (var size in new[] { new Size(1024, 720), new Size(1280, 800) })
        {
            var canCapture = area.Width >= size.Width && area.Height >= size.Height;
            if (!canCapture) log.WriteLine($"미실행: {size.Width}×{size.Height} 실제 데스크톱 캡처 (작업 영역 부족)");
            foreach (var (name, input) in inputs)
            {
                var file = Path.Combine(folder, $"{name}-{size.Width}-review.khcm26");
                var day = new DateOnly(2026, 12, 5);
                var time = new TimeOnly(9, 15);
                RoundaboutFiles.Write(file, input with { SurveyDate = day, SurveyTime = time });
                context.ShowRoundabout(file);
                var junction = (RoundaboutWindow)workspace.ActiveAnalysis!;
                workspace.WindowState = FormWindowState.Normal;
                workspace.Bounds = new Rectangle(area.Location, new Size(Math.Min(area.Width, size.Width), Math.Min(area.Height, size.Height)));
                workspace.Activate();
                Application.DoEvents();

                var tabs = DesktopTheme.Descendants(junction).OfType<TabControl>().First();
                require(tabs.Parent!.Controls.OfType<Label>().Count(label =>
                    label.Text == "회전교차로 · 2026 도로용량편람 제11장" && label.Bottom <= tabs.Top) == 1,
                    "공통 페이지 제목이 입력·분석 결과 탭 위에 위치");
                var page = tabs.TabPages[0];
                var scroll = DesktopTheme.Descendants(page).OfType<Panel>().Single(panel => panel.Name == "roundaboutInputScroll");
                var card = DesktopTheme.Descendants(page).OfType<TabControl>().Single();
                var sketch = DesktopTheme.Descendants(page).OfType<RoundaboutPlan>().Single();
                var traffic = DesktopTheme.Descendants(scroll).OfType<DataGridView>().Single(grid => grid.AccessibleName == "기종점 교통량");
                var laneGrid = DesktopTheme.Descendants(scroll).OfType<DataGridView>().Single(grid => grid.AccessibleName == "차로별 허용 이동");
                var picker = DesktopTheme.Descendants(page).OfType<ComboBox>().Single(box => box.AccessibleName == "선택 접근로");
                var strip = DesktopTheme.Descendants(page).OfType<LaneRoadStrip>().Single();
                var surveyTime = DesktopTheme.Descendants(page).OfType<ComboBox>().Single(box => box.AccessibleName == "조사시간대");

                void Capture(string state) => CaptureDesktop(workspace, folder, size, name, state, canCapture);
                void ScrollTo(Control control, bool top = false)
                {
                    Application.DoEvents();
                    scroll.ScrollControlIntoView(control);
                    if (top)
                    {
                        var delta = control.RectangleToScreen(control.ClientRectangle).Top - scroll.RectangleToScreen(scroll.ClientRectangle).Top;
                        scroll.AutoScrollPosition = new Point(0, Math.Max(0, delta - scroll.AutoScrollPosition.Y));
                    }
                }

                require(card.SelectedIndex == 1 && card.TabPages.Cast<TabPage>().Select(tab => tab.Text)
                    .SequenceEqual(["교차로", "도로 조건", "기종점 교통량", "차로 구성"]), $"{name} 파일 시작은 도로 조건, 세그먼트 4개");
                workspace.SnapshotCommand("저장")!.PerformClick();
                junction.Open(file);
                var restored = RoundaboutFiles.Read(file);
                require(restored.SurveyDate == day && restored.SurveyTime == time && surveyTime.Text == "09:15",
                    $"{name} 조사일시 저장·재열기");
                card.SelectedIndex = 0;
                require(!picker.Visible, "교차로 세그먼트에서 접근로 머리글 숨김");
                Capture("01-intersection");
                ClickAccordion(scroll, "분석 계수");
                Capture("01b-coefficients");
                ClickAccordion(scroll, "분석 계수");
                card.SelectedIndex = 1;
                Capture("02-road");
                card.SelectedIndex = 2;
                require(picker.Visible && traffic.Rows.Count >= input.Approaches.Count, "기종점의 고정 출발 접근로");
                if (name == "example-1") CheckTabOrder(page, sketch, picker, card, traffic, log, require);
                traffic.CurrentCell = traffic[1, Math.Min(3, traffic.Rows.Count - 1)];
                traffic.Focus();
                traffic.BeginEdit(false);
                Capture("03-traffic");
                traffic.EndEdit();
                card.SelectedIndex = 3;
                Capture("04-lanes");
                ClickAccordion(scroll, "진출로별 상세");
                ScrollTo(laneGrid);
                Capture("04b-lane-destination");

                if (name == "six-leg")
                {
                    var oldConfirmation = AppMessage.Automatic;
                    AppMessage.Automatic = (_, buttons) => buttons == MessageBoxButtons.YesNo ? DialogResult.Yes : DialogResult.OK;
                    try
                    {
                        var minus = DesktopTheme.Descendants(scroll).OfType<RoundedButton>().Single(button => button.AccessibleName == "차로 수 줄이기");
                        var plus = DesktopTheme.Descendants(scroll).OfType<RoundedButton>().Single(button => button.AccessibleName == "차로 수 늘리기");
                        minus.PerformClick();
                        card.SelectedIndex = 1;
                        var count = DesktopTheme.Descendants(scroll).OfType<ComboBox>().Single(box => box.AccessibleName == "진입 차로 수");
                        require(count.SelectedIndex == 0, "차로 수 줄이기와 도로 조건 동기화");
                        card.SelectedIndex = 3;
                        plus.PerformClick();
                        require(count.SelectedIndex == 1, "차로 수 늘리기와 도로 조건 동기화");
                        WithDialog<LaneMarkingDialog>(() => Fire(strip, "OnMouseClick",
                            new MouseEventArgs(MouseButtons.Left, 1, 20, 20, 0)), dialog => { dialog.Pick(SignalTurn.Through); return true; });
                        var row = laneGrid.Rows.Cast<DataGridViewRow>().First(candidate => candidate.Visible);
                        require(row.Cells[4 + 3].Value is true, "차로 클릭·노면표시가 상세 진출로에 반영");
                        var sameTurn = Enumerable.Range(1, 5).GroupBy(exit => RoundaboutPlan.TurnForExit(0, exit, 6))
                            .First(group => group.Count() > 1).ToArray();
                        row.Cells[4 + sameTurn[0]].Value = true;
                        row.Cells[4 + sameTurn[1]].Value = false;
                        require(strip.Details[0] is not null, "6지 복수 진출방위 중 일부를 고르면 상세 표식");
                        Capture("04c-lane-detail");
                        workspace.SnapshotCommand("저장")!.PerformClick();
                        junction.Open(file);
                        require(RoundaboutFiles.Read(file).Approaches[0].Lanes![0].Destinations.Contains(3),
                            "노면표시 저장·다시 열기");
                    }
                    finally { AppMessage.Automatic = oldConfirmation; }
                    RoundaboutFiles.Write(file, input with { SurveyDate = day, SurveyTime = time });
                    junction.Open(file);
                }

                var bypassApproach = input.Approaches.Select((road, i) => (road, i))
                    .FirstOrDefault(item => item.road.Bypass != RoundaboutBypass.None).i;
                picker.SelectedIndex = bypassApproach;
                card.SelectedIndex = 3;
                scroll.AutoScrollPosition = Point.Empty;
                var toggle = DesktopTheme.Descendants(scroll).OfType<ToggleSwitch>().Single(button => button.AccessibleName == "차로 구성 우회전 우회로");
                var type = DesktopTheme.Descendants(scroll).OfType<ComboBox>().Single(box => box.AccessibleName == "차로 구성 우회전 우회로 형식");
                var old = AppMessage.Automatic;
                var offWarning = false;
                if (name == "example-2") CheckBypassLaneChoice();
                AppMessage.Automatic = (message, buttons) =>
                {
                    if (buttons is MessageBoxButtons.YesNo or MessageBoxButtons.YesNoCancel &&
                        message.Contains("합산", StringComparison.Ordinal))
                        offWarning = true;
                    return buttons switch
                    {
                        MessageBoxButtons.YesNo => DialogResult.Yes,
                        MessageBoxButtons.YesNoCancel => DialogResult.No,
                        _ => DialogResult.OK,
                    };
                };
                try
                {
                    toggle.Checked = false;
                    Capture("05-bypass-off");
                    toggle.Checked = true;
                    require(type.SelectedIndex == 0, "우회로를 켜면 양보형");
                    require(toggle.Parent?.Parent == strip && Math.Abs(toggle.Top - type.Top) < toggle.Height,
                        "우회로 토글과 형식 선택을 도로 그림의 폭 입력 줄에 배치");
                    Capture("06-bypass-yield");
                    type.SelectedIndex = 1;
                    Fire(type, "OnSelectionChangeCommitted", EventArgs.Empty);
                    Capture("07-bypass-free");
                    toggle.Checked = false;
                    workspace.SnapshotCommand("저장")!.PerformClick();
                    var disabledInput = RoundaboutFiles.Read(file);
                    var disabled = disabledInput.Approaches[bypassApproach];
                    var savedMoves = input.Approaches[bypassApproach].Movements.Where(move => move.Bypass).ToArray();
                    require(disabled.Bypass == RoundaboutBypass.None &&
                        disabled.Movements.Where(move => move.Bypass).SequenceEqual(savedMoves) && (savedMoves.Length == 0 || offWarning),
                        "우회로를 꺼도 교통량 보존 및 회전부 합산 안내");
                    junction.Open(file);
                    workspace.SnapshotCommand("분석 실행")!.PerformClick();
                    require(tabs.SelectedTab == tabs.TabPages[1] && AnalysisPresentation.Get(junction)?.Grade ==
                        RoundaboutAnalysis.Calculate(disabledInput).Los, "저장한 우회로 교통량이 있는 상태에서 우회로를 끄고 분석");
                    var resultsWhileOff = DesktopTheme.Descendants(tabs.TabPages[1]).ToArray();
                    var info = resultsWhileOff.OfType<Label>().Single(label => label.AccessibleName == "계산 조건 안내");
                    var notes = resultsWhileOff.OfType<Label>().Single(label => label.AccessibleName == "계산 조건 상세 주석");
                    require(info.Visible && info.Text.Contains("우회로 교통량 합산", StringComparison.Ordinal) &&
                        notes.Text.Contains("에 우회로 교통량이 있어 KHCS 베타 비교를 할 수 없습니다.", StringComparison.Ordinal),
                        "요약 정보 띠와 KHCS 베타 비교 불가 상세 안내");
                    Capture("05b-bypass-off-result");
                    resultsWhileOff.OfType<RoundedButton>().Single(button => button.Text == "자세히").PerformClick();
                    var scrollWhileOff = resultsWhileOff.OfType<Panel>().Single(panel => panel.AutoScroll);
                    require(scrollWhileOff.RectangleToScreen(scrollWhileOff.ClientRectangle).IntersectsWith(
                        notes.RectangleToScreen(notes.ClientRectangle)), "자세히 버튼으로 계산 조건 상세 주석에 이동");
                    Capture("05c-bypass-off-notes");
                    tabs.SelectedTab = tabs.TabPages[0];
                    picker.SelectedIndex = bypassApproach;
                    card.SelectedIndex = 3;
                    toggle.Checked = true;
                    workspace.SnapshotCommand("저장")!.PerformClick();
                    junction.Open(file);
                    var enabled = RoundaboutFiles.Read(file).Approaches[bypassApproach];
                    require(enabled.Bypass == RoundaboutBypass.Yield && enabled.Movements.Where(move => move.Bypass).SequenceEqual(savedMoves),
                        "우회로를 다시 켜고 저장·열기 후 교통량 보존");
                }
                finally { AppMessage.Automatic = old; }

                void CheckBypassLaneChoice()
                {
                    const int east = 1;
                    var warning = DesktopTheme.Descendants(scroll).OfType<Label>().Single(label => label.AccessibleName == "허용 진입 차로 없음");
                    DataGridViewCell EastOnLane(int lane) => laneGrid.Rows.Cast<DataGridViewRow>()
                        .Single(row => row.Tag is (DataGridViewRow road, int number) && road.Index == bypassApproach && number == lane).Cells[4 + east];
                    var inputFold = DesktopTheme.Descendants(page).OfType<RoundedButton>()
                        .Single(button => button.AccessibleName == "입력 도면 접기");
                    if (inputFold.Visible && inputFold.Text == "도면 접기") inputFold.PerformClick();
                    try
                    {
                        AppMessage.Automatic = (_, _) => DialogResult.Cancel;
                        toggle.Checked = false;
                        require(toggle.Checked && EastOnLane(1).Value is false, "우회로 전환 취소 시 설정 보존");

                        AppMessage.Automatic = null;
                        WithDialog<AppMessage.MessageDialog>(() => toggle.Checked = false, dialog =>
                        {
                            var controls = DesktopTheme.Descendants(dialog).ToArray();
                            var choices = controls.OfType<Button>().ToArray();
                            require(choices.Any(button => button.Text == "가장 바깥 차로에 우회전 추가(권장)") &&
                                choices.Any(button => button.Text == "차로 설정 그대로 두기") && choices.Any(button => button.Text == "취소") &&
                                controls.OfType<Label>().Any(label => label.Text.Contains("다시 켜도 유지됩니다", StringComparison.Ordinal)),
                                "우회로 해제의 세 가지 선택과 차로 설정 유지 안내");
                            Capture("20-bypass-lane-confirmation");
                            choices.Single(button => button.DialogResult == DialogResult.No).PerformClick();
                            return true;
                        });
                        require(!toggle.Checked && EastOnLane(1).Value is false && warning.Visible &&
                            warning.Text.Contains("동 · 접근로 2로 가는 교통량 200대/시를 받을 차로가 없습니다", StringComparison.Ordinal),
                            "차로 설정 그대로 두기와 미지정 교통량 경고");
                        Capture("21-unassigned-lane-warning");
                        workspace.SnapshotCommand("분석 실행")!.PerformClick();
                        Label ResultInfo() => DesktopTheme.Descendants(tabs.TabPages[1]).OfType<Label>()
                            .Single(label => label.AccessibleName == "계산 조건 안내");
                        require(ResultInfo().Text.Contains("기본 차로 배분(남→동)", StringComparison.Ordinal) &&
                            DesktopTheme.Descendants(tabs.TabPages[1]).OfType<Label>().Any(label =>
                                label.AccessibleName == "계산 조건 상세 주석" &&
                                label.Text.Contains("남 · 접근로 3 → 동 · 접근로 2", StringComparison.Ordinal)),
                            "결과 정보 띠에 미지정 이동의 방위, 주석에 화면 접근로명 표시");
                        Capture("22-unassigned-result-notice");

                        tabs.SelectedTab = tabs.TabPages[0];
                        toggle.Checked = true;
                        AppMessage.Automatic = (_, buttons) => buttons == MessageBoxButtons.YesNoCancel ? DialogResult.Yes : DialogResult.OK;
                        toggle.Checked = false;
                        require(!toggle.Checked && EastOnLane(1).Value is true && EastOnLane(0).Value is false && !warning.Visible,
                            "권장 선택 후 남측 2차로 동쪽 진출 반영과 차로 경고 제거");
                        workspace.SnapshotCommand("분석 실행")!.PerformClick();
                        require(!ResultInfo().Text.Contains("기본 차로 배분", StringComparison.Ordinal), "다시 분석하면 기본 차로 배분 안내 제거");

                        tabs.SelectedTab = tabs.TabPages[0];
                        toggle.Checked = true;
                        require(EastOnLane(1).Value is true, "우회로를 다시 켜도 자동으로 추가한 진출 방향 보존");
                        RoundaboutFiles.Write(file, input with { SurveyDate = day, SurveyTime = time });
                        junction.Open(file);
                        picker.SelectedIndex = bypassApproach;
                        card.SelectedIndex = 3;
                        if (inputFold.Visible && inputFold.Text == "도면 펼치기") inputFold.PerformClick();
                    }
                    finally { AppMessage.Automatic = old; }
                }

                RoundaboutFiles.Write(file, input with { SurveyDate = day, SurveyTime = time });
                junction.Open(file);
                workspace.SnapshotCommand("분석 실행")!.PerformClick();
                require(tabs.SelectedTab == tabs.TabPages[1] && AnalysisPresentation.Get(junction)?.Grade ==
                    RoundaboutAnalysis.Calculate(input).Los, "원래 편람·합성 입력 결과 복원");
                var results = tabs.TabPages[1];
                var resultScroll = DesktopTheme.Descendants(results).OfType<Panel>().Single(panel => panel.AutoScroll);
                var resultGrids = DesktopTheme.Descendants(results).OfType<DataGridView>().ToArray();
                Capture("08-result-top");
                resultScroll.ScrollControlIntoView(resultGrids.Single(grid => grid.AccessibleName == "접근로별 결과"));
                Capture("09-result-middle");
                resultScroll.AutoScrollPosition = new Point(0, int.MaxValue);
                Capture("10-result-bottom");
                void ExplanationCapture(string gridName, int column, string state)
                {
                    var grid = resultGrids.Single(item => item.AccessibleName == gridName);
                    resultScroll.ScrollControlIntoView(grid);
                    grid.CurrentCell = grid[column, 0];
                    WithDialog<CalculationDialog>(() => Fire(grid, "OnKeyDown", new KeyEventArgs(Keys.Enter)),
                        _ => { Capture(state); return true; });
                }
                ExplanationCapture("상충교통류·용량 상세", 4, "12-calc-pedestrian");
                ExplanationCapture("교차로 요약", 1, "13-calc-delay");
                resultScroll.AutoScrollPosition = Point.Empty;
                surveyTime.Text = "10:20";
                Capture("11-result-stale");
            }
            if (canCapture)
                CaptureComparison(workspace, folder, size);
        }
    }

    private static void CaptureComparison(WorkspaceWindow workspace, string folder, Size size)
    {
        foreach (var (_, name, open) in workspace.SnapshotTargets().Where(target =>
            target.Name is nameof(SignalWindow) or nameof(UnsignalizedWindow)))
        {
            open();
            Application.DoEvents();
            workspace.Activate();
            CaptureDesktop(workspace, folder, size, name, "input-after-shared-move", true);
            var example = workspace.SnapshotToolbar()?.Items.OfType<ToolStripDropDownItem>()
                .FirstOrDefault(item => item.Text == "편람 예제")?.DropDownItems.OfType<ToolStripMenuItem>().FirstOrDefault();
            example?.PerformClick();
            workspace.SnapshotCommand("분석 실행")?.PerformClick();
            Application.DoEvents();
            CaptureDesktop(workspace, folder, size, name, "result-comparison", true);
        }
    }

    private static void Fire(Control control, string method, EventArgs e) =>
        control.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(control, [e]);

    private static void WithDialog<T>(Action open, Func<T, bool> use) where T : Form
    {
        var found = false;
        using var timer = new System.Windows.Forms.Timer { Interval = 100 };
        timer.Tick += (_, _) =>
        {
            if (Application.OpenForms.OfType<T>().FirstOrDefault() is not { } dialog) return;
            timer.Stop();
            try { found = use(dialog); }
            finally { dialog.Close(); }
        };
        timer.Start();
        open();
        if (!found) throw new InvalidOperationException($"대화상자를 확인하지 못했습니다: {typeof(T).Name}");
    }

    private static void CaptureDesktop(Form workspace, string folder, Size size, string name, string state, bool enabled)
    {
        if (!enabled) return;
        for (var i = 0; i < 4; i++) { Application.DoEvents(); Thread.Sleep(24); }
        var bounds = workspace.Bounds;
        if (bounds.Size != size || !Screen.FromControl(workspace).WorkingArea.Contains(bounds))
            throw new InvalidOperationException($"캡처 범위: {bounds} / {size}");
        var destination = Path.Combine(folder, "windows-desktop", $"{size.Width}x{size.Height}", name);
        Directory.CreateDirectory(destination);
        using var bitmap = new Bitmap(bounds.Width, bounds.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        bitmap.Save(Path.Combine(destination, state + ".png"), System.Drawing.Imaging.ImageFormat.Png);
    }

    private static void CheckTabOrder(Control page, RoundaboutPlan plan, ComboBox picker, TabControl segments,
        DataGridView traffic, TextWriter log, Action<bool, string> require)
    {
        var command = DesktopTheme.Descendants(page).OfType<RoundedButton>()
            .First(button => button.AccessibleName == "접근로 추가" && button.Enabled);
        var expected = new Control[] { command, plan, segments, picker, traffic };
        require(command.Focus(), "도면 명령에 키보드 포커스");
        var index = 1;
        var observed = new List<string> { command.AccessibleName! };
        for (var press = 0; press < 42 && index < expected.Length; press++)
        {
            SendKeys.SendWait("{TAB}");
            Application.DoEvents();
            if (!expected[index].Focused) continue;
            observed.Add(expected[index].AccessibleName ?? expected[index].Name);
            index++;
        }
        log.WriteLine($"Tab 실제 순회: {string.Join(" → ", observed)}");
        require(index == expected.Length, "도면 명령 → 도면 → 세그먼트 → 접근로 선택 → 편집 칸 Tab 순회");
    }
}
