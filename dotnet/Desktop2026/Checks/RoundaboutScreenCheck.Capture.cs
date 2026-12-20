using System.Reflection;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class RoundaboutScreenCheck
{
    private static void CheckAddedApproachMappings(RoundaboutInput original,
        RoundaboutInput expanded, Action<bool, string> require)
    {
        var bearings = RoundaboutPlan.DefaultBearings(original.Approaches.Count);
        var byBearing = expanded.Approaches.ToDictionary(road => road.Bearing!.Value);
        for (var i = 0; i < bearings.Length; i++)
        {
            var old = original.Approaches[i];
            var current = byBearing[bearings[i]];
            var expected = old.Lanes ?? RoundaboutFiles.DefaultLanes(i, bearings.Length, old);
            var actual = current.Lanes!;
            require(expected.Count == actual.Count && expected.Zip(actual).All(pair =>
                pair.First.Width == pair.Second.Width && pair.First.UTurn == pair.Second.UTurn &&
                pair.First.Destinations.Select(exit => bearings[exit]).ToHashSet()
                    .SetEquals(pair.Second.Destinations.Select(exit => expanded.Approaches[exit].Bearing!.Value))),
                $"기존 {bearings[i]} 차로별 진출 방위와 유턴 저장값 보존");
            require(old.Movements.Select(move => (bearings[move.Destination], move.Passenger, move.Heavy, move.Bypass))
                .SequenceEqual(current.Movements.Select(move => (expanded.Approaches[move.Destination].Bearing!.Value,
                    move.Passenger, move.Heavy, move.Bypass))),
                $"기존 {bearings[i]} 기종점 교통량과 우회로 저장값 보존");
        }
        foreach (var added in expanded.Approaches.Where(road => !bearings.Contains(road.Bearing!.Value)))
        {
            var lane = added.Lanes!.Single();
            require(added.Movements.Count == 0 && !lane.UTurn && lane.Destinations.Count >= expanded.Approaches.Count - 2,
                $"새 {added.Bearing} 접근로는 교통량 0·유턴 제외·진출로 기본값 사용");
        }
    }

    private static void CheckCaptureScreens(AnalysisWindows context, string folder, TextWriter log, Action<bool, string> require)
    {
        var inputs = new[]
        {
            ("example-1", RoundaboutExamples.Load(1)),
            ("example-2", RoundaboutExamples.Load(2)),
            ("six-leg", new RoundaboutInput
            {
                Name = "6지 회전교차로 합성 검증", Form = RoundaboutForm.TwoLanes, Diameter = 45, PeakHourFactor = .95,
                Approaches = Enumerable.Range(0, 6).Select(i => new RoundaboutApproach(
                    $"접근로 {i + 1}", 2, 2, 0, i == 0 ? RoundaboutBypass.Yield : RoundaboutBypass.None,
                    i == 0 ? [new(3, 90, 10), new(5, 55, 5), new(5, 20, 5, true)] :
                        [new((i + 3) % 6, 90, 10), new((i + 5) % 6, 55, 5)])).ToArray(),
            }),
        };
        bool freshPhfDefault;
        using (var fresh = new RoundaboutWindow(context))
        {
            fresh.Show();
            fresh.PerformLayout();
            var freshControls = DesktopTheme.Descendants(fresh).ToArray();
            var freshPhf = freshControls.OfType<TextBox>().Single(box => box.AccessibleName == "PHF");
            freshPhfDefault = decimal.TryParse(freshPhf.Text, out var phfValue) && phfValue == 1 &&
                UiSnapshot.HasDefaultMark(freshPhf, out _);
            require(freshControls.OfType<TabControl>().Single(tab =>
                tab.AccessibleName == "교통량 입력 접근로").SelectedIndex == 0, "새 분석은 첫 접근로에서 시작");
            var freshInput = (RoundaboutInput)typeof(RoundaboutWindow).GetMethod("ReadInput",
                BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(fresh, null)!;
            require(freshInput.Approaches.Count > 0 && freshInput.Approaches.All(road => road.ApproachWidth == 3.5),
                "새 분석의 접근로 폭 저장값 3.5m 유지");
        }
        var workspace = (WorkspaceWindow)context.MainForm!;
        var area = Screen.FromControl(workspace).WorkingArea;
        log.WriteLine($"Windows 작업 영역 {area.Size}, DPI {workspace.DeviceDpi}");
        foreach (var size in new[] { new Size(1024, 720), new Size(1280, 800) })
        {
            var canCapture = area.Width >= size.Width && area.Height >= size.Height;
            if (!canCapture) log.WriteLine($"미실행: {size.Width}×{size.Height} 실제 데스크톱 캡처 (작업 영역 부족)");
            foreach (var (name, input) in inputs)
            {
                var file = Path.Combine(folder, $"{name}-{size.Width}-review.khca26");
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
                var traffic = DesktopTheme.Descendants(scroll).OfType<DataGridView>().Single(grid => grid.AccessibleName == "접근로별 첨두 교통량 입력표");
                require(FacilityInputLayout.IsInputGrid(traffic) && !traffic.ContainsFocus, "교통량 첫 표시 선택 강조 없음");
                var laneGrid = DesktopTheme.Descendants(scroll).OfType<DataGridView>().Single(grid => grid.AccessibleName == "차로별 허용 이동");
                var strip = DesktopTheme.Descendants(page).OfType<LaneRoadStrip>().Single();
                var surveyTime = DesktopTheme.Descendants(page).OfType<ComboBox>().Single(box => box.AccessibleName == "분석시간대");

                void Capture(string state, Form? expectedDialog = null) => CaptureDesktop(workspace, folder, size, name, state, canCapture, expectedDialog);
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

                require(card.SelectedIndex == 0 && card.TabCount == input.Approaches.Count, $"{name} 접근로 탭 개수");
                workspace.SnapshotCommand("저장")!.PerformClick();
                junction.Open(file);
                var restored = RoundaboutFiles.Read(file);
                require(restored.SurveyDate == day && restored.SurveyTime == time && surveyTime.Text == "09:15~10:15",
                    $"{name} 조사일시 저장·재열기");
                var coefficientFields = DesktopTheme.Descendants(page).OfType<RoundedGroupBox>().Single(group => group.Text == "분석 계수");
                require(DesktopTheme.Descendants(coefficientFields).OfType<ReferenceField>().Count(field => field.MinimumSize.Width > 0 && field.Width >= field.MinimumSize.Width) == 3, $"{size.Width}px 분석 계수 입력칸 최소 폭");
                var phf = DesktopTheme.Descendants(coefficientFields).OfType<TextBox>().Single(box => box.AccessibleName == "PHF");
                require(freshPhfDefault && UiSnapshot.HasDefaultMark(phf, out _) == (input.PeakHourFactor == 1), $"{name} · PHF 1.00일 때만 기본값을 표시");
                Capture("01-intersection");
                if (input.Approaches.Count == 4)
                {
                    var previousAnswer = AppMessage.Automatic;
                    AppMessage.Automatic = (_, buttons) => buttons == MessageBoxButtons.OKCancel ? DialogResult.OK : DialogResult.Yes;
                    try
                    {
                        void Add(RoundaboutBearing bearing)
                        {
                            sketch.Refresh();
                            var bounds = ApproachPlanButtons.DiagonalBounds(sketch, (int)bearing, $"+ {RoundaboutPlan.DirectionLabel(bearing)}");
                            Fire(sketch, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1,
                                (int)(bounds.X + bounds.Width / 2), (int)(bounds.Y + bounds.Height / 2), 0));
                        }
                        void Save() => workspace.SnapshotCommand("저장")!.PerformClick();
                        Add(RoundaboutBearing.Northeast);
                        require(card.TabCount == 5, "도면 대각선 추가로 4지에서 5지");
                        Capture("14-five-leg");
                        Add(RoundaboutBearing.Southwest);
                        require(card.TabCount == 6, "도면 대각선 추가로 5지에서 6지");
                        Capture("15-six-leg");
                        Save();
                        var expanded = RoundaboutFiles.Read(file);
                        require(expanded.Approaches.Select(road => road.Bearing).SequenceEqual(
                            RoundaboutPlan.DefaultBearings(6).Select(bearing => (RoundaboutBearing?)bearing)),
                            "방위가 추가 순서와 무관하게 시계 방향으로 저장");
                        CheckAddedApproachMappings(input, expanded, require);
                        var baseline = RoundaboutAnalysis.Calculate(input);
                        var computed = RoundaboutAnalysis.Calculate(expanded);
                        require(Math.Abs(computed.Delay - baseline.Delay) < 1e-7 && computed.Los == baseline.Los,
                            $"대각선 추가 후 교차로 지체·LOS 보존 · {computed.Delay:F4} {computed.Los}");
                        int[] originals = [0, 2, 3, 5];
                        require(originals.Select(index => computed.Approaches[index]).Zip(baseline.Approaches).All(pair =>
                            Math.Abs(pair.First.Conflict - pair.Second.Conflict) < 1e-7 &&
                            Math.Abs(pair.First.Delay - pair.Second.Delay) < 1e-7 &&
                            pair.First.Los == pair.Second.Los &&
                            pair.First.Lanes.Select(lane => lane.CapacityVehicles).Zip(pair.Second.Lanes.Select(lane => lane.CapacityVehicles))
                                .All(values => Math.Abs(values.First - values.Second) < 1e-7)),
                            "교통량이 없는 대각선을 추가해도 기존 갈래 상충량·용량·지체·LOS 보존");
                        var remove = typeof(RoundaboutWindow).GetMethod("RemoveApproach", BindingFlags.Instance | BindingFlags.NonPublic)!;
                        var restore = typeof(RoundaboutWindow).GetMethod("RestoreApproach", BindingFlags.Instance | BindingFlags.NonPublic)!;
                        var accept = AppMessage.Automatic;
                        AppMessage.Automatic = (_, _) => DialogResult.Cancel;
                        remove.Invoke(junction, [4]);
                        require(card.TabCount == 6, "접근로 삭제 취소 시 6지 입력 유지");
                        AppMessage.Automatic = accept;
                        remove.Invoke(junction, [4]);
                        remove.Invoke(junction, [1]);
                        Save();
                        var back = RoundaboutFiles.Read(file);
                        require(back.Approaches.Zip(input.Approaches).All(pair => pair.First.Movements.SequenceEqual(pair.Second.Movements)),
                            "추가 갈래를 삭제하면 기존 기종점 교통량 복원");
                        remove.Invoke(junction, [3]);
                        require(card.TabCount == 3, "4지에서 3지로 삭제");
                        Capture("16-three-leg");
                        restore.Invoke(junction, null);
                        require(card.TabCount == 4, "삭제된 접근로를 제 방위로 복원");
                    }
                    finally
                    {
                        AppMessage.Automatic = previousAnswer;
                        RoundaboutFiles.Write(file, input with { SurveyDate = day, SurveyTime = time });
                        junction.Open(file);
                    }
                }
                if (name == "example-1") CheckTabOrder(page, sketch, card, traffic, log, require);
                if (canCapture)
                {
                    sketch.Refresh();
                    Fire(sketch, "OnMouseUp", new MouseEventArgs(MouseButtons.Right, 1, sketch.Width / 2, sketch.Height / 2, 0));
                    Capture("17-plan-menu");
                    var menu = (ContextMenuStrip)typeof(RoundaboutWindow).GetField("planMenu",
                        BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(junction)!;
                    menu.Close();
                }
                ScrollTo(traffic, top: true);
                traffic.CurrentCell = traffic[Math.Min(3, traffic.Columns.Count - 1), 0];
                traffic.Focus();
                traffic.BeginEdit(false);
                Capture("03-traffic");
                traffic.EndEdit();
                ScrollTo(strip, top: true);
                Capture("04-lanes");
                ScrollTo(DesktopTheme.Descendants(scroll).OfType<RoundedGroupBox>().Single(group => group.Text == "도로 조건"));
                Capture("02-road");

                if (name == "six-leg")
                {
                    ScrollTo(card, top: true);
                    Capture("18-all-approaches");
                }

                if (name == "six-leg")
                {
                    var oldConfirmation = AppMessage.Automatic;
                    AppMessage.Automatic = (_, buttons) => buttons == MessageBoxButtons.YesNo ? DialogResult.Yes : DialogResult.OK;
                    try
                    {
                        var minus = DesktopTheme.Descendants(scroll).OfType<RoundedButton>().Single(button => button.AccessibleName == "차로 수 줄이기");
                        var plus = DesktopTheme.Descendants(scroll).OfType<RoundedButton>().Single(button => button.AccessibleName == "차로 수 늘리기");
                        minus.PerformClick();
                        require(strip.Details.Count == 1, "차로 수 줄이기");
                        plus.PerformClick();
                        require(strip.Details.Count == 2, "차로 수 늘리기");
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
                card.SelectedIndex = bypassApproach;
                scroll.AutoScrollPosition = Point.Empty;
                var toggle = DesktopTheme.Descendants(scroll).OfType<ToggleSwitch>().Single(control => control.Text == "우회로");
                var types = DesktopTheme.Descendants(scroll).Single(control => control.AccessibleName == "우회로 형식");
                var buttons = types.Controls.OfType<ButtonBase>().ToDictionary(button => button.Text);
                bool IsChecked(ButtonBase button) => button is RadioButton { Checked: true } or CheckBox { Checked: true };
                RoundaboutBypass SelectedBypass() => !toggle.Checked ? RoundaboutBypass.None :
                    IsChecked(buttons["비양보형"]) ? RoundaboutBypass.Free : RoundaboutBypass.Yield;
                void SelectBypass(RoundaboutBypass bypass)
                {
                    toggle.Checked = bypass != RoundaboutBypass.None;
                    if (bypass != RoundaboutBypass.None)
                        Fire(buttons[bypass == RoundaboutBypass.Yield ? "양보형" : "비양보형"], "OnClick", EventArgs.Empty);
                }
                var old = AppMessage.Automatic;
                var offWarning = false;
                if (name == "example-2")
                {
                    CheckBypassLaneChoice();
                    CheckLegacyMarkingChoices();
                }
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
                    SelectBypass(RoundaboutBypass.None);
                    Capture("05-bypass-off");
                    SelectBypass(RoundaboutBypass.Yield);
                    require(SelectedBypass() == RoundaboutBypass.Yield && IsChecked(buttons["양보형"]), "우회로 양보형 선택 반영");
                    Application.DoEvents();
                    Capture("06-bypass-yield");
                    sketch.Refresh();
                    var yieldBounds = sketch.BypassBounds;
                    var viewport = (Panel)strip.Parent!;
                    var laneCard = DesktopTheme.Descendants(scroll).OfType<RoundedGroupBox>()
                        .Single(group => group.AccessibleName == "차로 구성");
                    var trafficCard = (RoundedGroupBox)traffic.Parent!;
                    var cardArea = laneCard.RectangleToScreen(laneCard.ClientRectangle);
                    var trafficArea = trafficCard.RectangleToScreen(trafficCard.ClientRectangle);
                    var titleLabel = laneCard.Controls.OfType<Label>().Single(label => label.Name == "laneCardTitle");
                    var laneTitleTop = titleLabel.PointToScreen(Point.Empty).Y;
                    var trafficTitleTop = trafficCard.PointToScreen(new Point(0, DesktopTheme.GroupTitleTop(trafficCard))).Y;
                    var sideBySide = laneCard.Parent == trafficCard.Parent && Math.Abs(cardArea.Top - trafficArea.Top) <= 1;
                    log.WriteLine($"{size.Width}px 차로 구성·교통량 위쪽={cardArea.Top}/{trafficArea.Top}, 제목 위쪽={laneTitleTop}/{trafficTitleTop}, 나란함={sideBySide}");
                    require(titleLabel.Visible && titleLabel.Text == "차로 구성" && Math.Abs(laneTitleTop - trafficTitleTop) <= 1, $"{size.Width}px 차로 구성과 교통량 제목 위치 일치");
                    var toggleArea = toggle.RectangleToScreen(toggle.ClientRectangle);
                    var typesArea = types.RectangleToScreen(types.ClientRectangle);
                    require(viewport.ClientSize.Width >= strip.Width && !viewport.HorizontalScroll.Visible &&
                        types.Visible && toggle.Visible && cardArea.Contains(typesArea) && cardArea.Contains(toggleArea),
                        $"{size.Width}px 차로 구성 가로 스크롤 없음·우회로 선택 전체 표시 · " +
                        $"보기 {viewport.ClientSize.Width}, 가로 스크롤 {viewport.HorizontalScroll.Visible}, " +
                        $"카드 {cardArea}, 토글 {toggleArea}, 선택 {typesArea}");
                    SelectBypass(RoundaboutBypass.Free);
                    Capture("07-bypass-free");
                    sketch.Refresh();
                    require(!yieldBounds.IsEmpty && !sketch.BypassBounds.IsEmpty && ((RectangleF)sketch.ClientRectangle).Contains(yieldBounds) && ((RectangleF)sketch.ClientRectangle).Contains(sketch.BypassBounds), $"{size.Width}px 양보형·비양보형 우회로가 도면 안에 표시");
                    SelectBypass(RoundaboutBypass.None);
                    workspace.SnapshotCommand("저장")!.PerformClick();
                    var disabledInput = RoundaboutFiles.Read(file);
                    var disabled = disabledInput.Approaches[bypassApproach];
                    var expected = name switch
                    {
                        "example-1" => (1820d, 63.38119383405792, "F"),
                        "example-2" => (2903d, 23.761781383207865, "C"),
                        _ => (985d, 4.099597274579138, "A"),
                    };
                    var applied = RoundaboutAnalysis.Calculate(disabledInput);
                    require(applied.Volume == expected.Item1 && Math.Abs(applied.Delay - expected.Item2) < 1e-9 &&
                        applied.Los == expected.Item3, FormattableString.Invariant(
                        $"우회로 끔 beta.49 기준 · {name} · {applied.Volume}대/시 · {applied.Delay:F10}초/대 {applied.Los}"));
                    var savedMoves = input.Approaches[bypassApproach].Movements.Where(move => move.Bypass).ToArray();
                    var original = input.Approaches[bypassApproach].Movements;
                    var exit = (bypassApproach + input.Approaches.Count() - 1) % input.Approaches.Count();
                    IEnumerable<RoundaboutMovement> Expected(bool on) => original.Select(move =>
                        move.Destination == exit && original.Count(m => m.Destination == exit) == 1
                            ? move with { Bypass = on } : move);
                    require(disabled.Bypass == RoundaboutBypass.None &&
                        disabled.Movements.SequenceEqual(Expected(false)) && (savedMoves.Length == 0 || offWarning),
                        "우회로를 꺼도 교통량 보존 및 회전부 합산 안내");
                    junction.Open(file);
                    workspace.SnapshotCommand("분석 실행")!.PerformClick();
                    UiSnapshot.WaitForAnalysisCommand(workspace.SnapshotCommand("분석 실행")!);
                    require(tabs.SelectedTab == tabs.TabPages[1] && AnalysisPresentation.Get(junction)?.Grade ==
                        RoundaboutAnalysis.Calculate(disabledInput).Los, "저장한 우회로 교통량이 있는 상태에서 우회로를 끄고 분석");
                    var resultsWhileOff = DesktopTheme.Descendants(tabs.TabPages[1]).ToArray();
                    var info = resultsWhileOff.OfType<Label>().Single(label => label.AccessibleName == "계산 조건 안내");
                    var notes = resultsWhileOff.OfType<Label>().Single(label => label.AccessibleName == "계산 조건 상세 주석");
                    if (disabled.Movements.Any(move => move.Bypass))
                    {
                        require(info.Visible && info.Text.Contains("우회로 교통량 합산", StringComparison.Ordinal) &&
                            notes.Text.Contains("에 우회로 교통량이 있어 KHCS 베타 비교를 할 수 없습니다.", StringComparison.Ordinal),
                            "요약 정보 띠와 KHCS 베타 비교 불가 상세 안내");
                        Capture("05b-bypass-off-result");
                        resultsWhileOff.OfType<RoundedButton>().Single(button => button.Text == "자세히").PerformClick();
                        var scrollWhileOff = resultsWhileOff.OfType<Panel>().Single(panel => panel.AutoScroll);
                        require(scrollWhileOff.RectangleToScreen(scrollWhileOff.ClientRectangle).IntersectsWith(
                            notes.RectangleToScreen(notes.ClientRectangle)), "자세히 버튼으로 계산 조건 상세 주석에 이동");
                        Capture("05c-bypass-off-notes");
                    }
                    else require(!info.Text.Contains("우회로 교통량 합산", StringComparison.Ordinal), "단일 경로 이동 후 중복 합산 없음");
                    tabs.SelectedTab = tabs.TabPages[0];
                    card.SelectedIndex = bypassApproach;
                    SelectBypass(RoundaboutBypass.Yield);
                    workspace.SnapshotCommand("저장")!.PerformClick();
                    junction.Open(file);
                    var enabled = RoundaboutFiles.Read(file).Approaches[bypassApproach];
                    require(enabled.Bypass == RoundaboutBypass.Yield && enabled.Movements.SequenceEqual(Expected(true)),
                        "우회로를 다시 켜고 저장·열기 후 교통량 보존");
                }
                finally { AppMessage.Automatic = old; }

                void CheckLegacyMarkingChoices()
                {
                    const SignalTurn selected = SignalTurn.UTurn;
                    const SignalTurn custom = SignalTurn.Through | SignalTurn.UTurn;
                    SignalTurn applied = SignalTurn.None;
                    SignalTurn[] standard = [SignalTurn.UTurn | SignalTurn.Left, SignalTurn.UTurn,
                        ..LaneMarkingDialog.StandardChoices];
                    foreach (var state in new[] { selected, custom })
                    {
                        using var picker = new LaneMarkingDialog("SB", 1, 0, false, standard, _ => state,
                            (_, turns) => applied = turns, style: RoadMarkingStyle.Roundabout);
                        WithDialog<LaneMarkingDialog>(() => picker.ShowDialog(junction), dialog =>
                        {
                            var controls = DesktopTheme.Descendants(dialog).ToArray();
                            var labels = controls.OfType<Label>().Select(label => label.Text).ToArray();
                            require(labels.Any(text => text.Contains("직·유턴 (직접 지정)", StringComparison.Ordinal)) == (state == custom),
                                "카드에 없는 직진·유턴 조합은 직접 지정으로 표시");
                            var cards = controls.Where(control => control.Parent is FlowLayoutPanel &&
                                control.AccessibleRole == AccessibleRole.PushButton && control.Visible).ToArray();
                            require(cards.Count(card => card.AccessibleName?.StartsWith("0.", StringComparison.Ordinal) == true) == 1 &&
                                cards.Count(card => card.AccessibleName?.StartsWith("9.", StringComparison.Ordinal) == true) == 1 &&
                                cards.All(card => card.AccessibleName?.Contains("직·유턴", StringComparison.Ordinal) != true),
                                "beta.49 카드와 숫자 키 유지");
                            Capture(state == custom ? "31-marking-custom" : "30-marking-uturn-selected");
                            if (state == selected)
                            {
                                Fire(dialog, "OnKeyDown", new KeyEventArgs(Keys.D5));
                                require(applied == SignalTurn.Right, "숫자 키 5로 우회전 선택");
                            }
                            return true;
                        });
                    }
                }

                void CheckBypassLaneChoice()
                {
                    const int east = 1;
                    var warning = DesktopTheme.Descendants(scroll).OfType<Label>().Single(label => label.AccessibleName == "허용 진입 차로 없음");
                    DataGridViewCell EastOnLane(int lane) => laneGrid.Rows.Cast<DataGridViewRow>()
                        .Single(row => row.Tag is (DataGridViewRow road, int number) && road.Index == bypassApproach && number == lane).Cells[4 + east];
                    ScrollTo(toggle);
                    var originalSelection = SelectedBypass();
                    try
                    {
                        AppMessage.Automatic = null;
                        WithDialog<AppMessage.MessageDialog>(() => SelectBypass(RoundaboutBypass.None), dialog =>
                        {
                            PressDialogKey(dialog, Keys.Escape);
                            return dialog.DialogResult == DialogResult.Cancel;
                        });
                        require(SelectedBypass() == originalSelection && EastOnLane(1).Value is false, "우회로 전환 취소 시 설정 보존");

                        AppMessage.Automatic = null;
                        WithDialog<AppMessage.MessageDialog>(() => SelectBypass(RoundaboutBypass.None), dialog =>
                        {
                            var controls = DesktopTheme.Descendants(dialog).ToArray();
                            var choices = controls.OfType<Button>().ToArray();
                            require(choices.Any(button => button.Text == "2차로에 WB 진출 추가(권장)") &&
                                choices.Any(button => button.Text == "차로 설정 그대로 두기") && choices.Any(button => button.Text == "취소") &&
                                controls.OfType<Label>().Any(label => label.Text.ReplaceLineEndings(" ").Contains("다시 켜도 유지됩니다", StringComparison.Ordinal)),
                                "우회로 해제의 세 가지 선택과 차로 설정 유지 안내");
                            var recommended = choices.Single(button => button.DialogResult == DialogResult.Yes);
                            var unchanged = choices.Single(button => button.DialogResult == DialogResult.No);
                            var cancel = choices.Single(button => button.DialogResult == DialogResult.Cancel);
                            require(recommended is AccentButton && dialog.AcceptButton == recommended && dialog.CancelButton == cancel &&
                                recommended.TabIndex < unchanged.TabIndex && unchanged.TabIndex < cancel.TabIndex,
                                "권장 강조 및 Enter·Esc 기본 대상과 Tab 순서");
                            recommended.Focus();
                            PressDialogKey(dialog, Keys.Tab);
                            require(unchanged.Focused, "권장 선택 다음 Tab은 차로 설정 그대로 두기");
                            PressDialogKey(dialog, Keys.Tab);
                            require(cancel.Focused, "두 번째 Tab은 취소");
                            recommended.Focus();
                            Capture("20-bypass-lane-confirmation", dialog);
                            if (size.Width == 1024 && canCapture)
                            {
                                var minimum = new Size(workspace.MinimumSize.Width, workspace.MinimumSize.Height);
                                var bounds = workspace.Bounds;
                                try
                                {
                                    workspace.Size = minimum;
                                    require(workspace.Bounds.Contains(dialog.Bounds), "최소 창에서 확인창이 프로그램 영역 안에 표시");
                                    CaptureDesktop(workspace, folder, minimum, name, "20-bypass-lane-confirmation-minimum", true, dialog);
                                }
                                finally { workspace.Bounds = bounds; }
                            }
                            unchanged.PerformClick();
                            return true;
                        });
                        log.WriteLine($"우회로 해제 후 선택={SelectedBypass()}, 2차로 동쪽 진출={EastOnLane(1).Value}, 경고 표시={warning.Visible}, 문구={warning.Text}");
                        require(SelectedBypass() == RoundaboutBypass.None && EastOnLane(1).Value is false && warning.Visible &&
                            warning.Text.Contains("WB · 접근로 2로 가는 교통량 200대/시를 받을 차로가 없습니다", StringComparison.Ordinal),
                            "차로 설정 그대로 두기와 미지정 교통량 경고");
                        Capture("21-unassigned-lane-warning");
                        workspace.SnapshotCommand("분석 실행")!.PerformClick();
                        UiSnapshot.WaitForAnalysisCommand(workspace.SnapshotCommand("분석 실행")!);
                        Label ResultInfo() => DesktopTheme.Descendants(tabs.TabPages[1]).OfType<Label>()
                            .Single(label => label.AccessibleName == "계산 조건 안내");
                        require(ResultInfo().Text.Contains("기본 차로 배분(NB→WB)", StringComparison.Ordinal) &&
                            DesktopTheme.Descendants(tabs.TabPages[1]).OfType<Label>().Any(label =>
                                label.AccessibleName == "계산 조건 상세 주석" &&
                                label.Text.Contains("NB · 접근로 3 → WB · 접근로 2", StringComparison.Ordinal)),
                            "결과 정보 띠에 미지정 이동의 방위, 주석에 화면 접근로명 표시");
                        Capture("22-unassigned-result-notice");

                        tabs.SelectedTab = tabs.TabPages[0];
                        SelectBypass(RoundaboutBypass.Yield);
                        WithDialog<AppMessage.MessageDialog>(() => SelectBypass(RoundaboutBypass.None), dialog =>
                        {
                            PressDialogKey(dialog, Keys.Enter);
                            return dialog.DialogResult == DialogResult.Yes;
                        });
                        log.WriteLine($"우회로 해제 권장 선택 후 선택={SelectedBypass()}, 1차로 동쪽 진출={EastOnLane(0).Value}, 2차로 동쪽 진출={EastOnLane(1).Value}, 경고 표시={warning.Visible}, 문구={warning.Text}");
                        require(SelectedBypass() == RoundaboutBypass.None && EastOnLane(1).Value is true && EastOnLane(0).Value is false &&
                            warning.Visible && warning.Text.Contains("식 11-13·11-17", StringComparison.Ordinal) &&
                            !warning.Text.Contains("받을 차로가 없습니다", StringComparison.Ordinal),
                            "권장 선택 후 남측 2차로 동쪽 진출 반영, 차로 경고 해제와 복수 경로 안내 유지");
                        workspace.SnapshotCommand("분석 실행")!.PerformClick();
                        UiSnapshot.WaitForAnalysisCommand(workspace.SnapshotCommand("분석 실행")!);
                        require(!ResultInfo().Text.Contains("기본 차로 배분", StringComparison.Ordinal), "다시 분석하면 기본 차로 배분 안내 제거");

                        tabs.SelectedTab = tabs.TabPages[0];
                        SelectBypass(RoundaboutBypass.Yield);
                        require(EastOnLane(1).Value is true, "우회로를 다시 켜도 자동으로 추가한 진출 방향 보존");
                        RoundaboutFiles.Write(file, input with { SurveyDate = day, SurveyTime = time });
                        junction.Open(file);
                        card.SelectedIndex = bypassApproach;
                            }
                    finally { AppMessage.Automatic = old; }
                }

                RoundaboutFiles.Write(file, input with { SurveyDate = day, SurveyTime = time });
                junction.Open(file);
                workspace.SnapshotCommand("분석 실행")!.PerformClick();
                UiSnapshot.WaitForAnalysisCommand(workspace.SnapshotCommand("분석 실행")!);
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
                if (name == "example-2" && size.Width == 1280)
                {
                    junction.Open(file);
                    tabs.SelectedTab = page;
                    card.SelectedIndex = 0;
                    ScrollTo(strip);
                    void OpenFirstLane() => Fire(strip, "OnMouseClick", new MouseEventArgs(MouseButtons.Left, 1, 20, 20, 0));
                    WithDialog<LaneMarkingDialog>(OpenFirstLane, dialog =>
                    {
                        dialog.Pick(SignalTurn.Right);
                        return true;
                    });
                    Capture("32-right-marking-lane-and-plan");
                    WithDialog<LaneMarkingDialog>(OpenFirstLane, _ =>
                    {
                        Capture("33-right-marking-picker");
                        return true;
                    });
                }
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
            if (workspace.SnapshotCommand("분석 실행") is { } analyze)
            {
                analyze.PerformClick();
                UiSnapshot.WaitForAnalysisCommand(analyze);
            }
            Application.DoEvents();
            CaptureDesktop(workspace, folder, size, name, "result-comparison", true);
        }
    }

    private static void PressDialogKey(Form dialog, Keys key) =>
        typeof(Form).GetMethod("ProcessDialogKey", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(dialog, [key]);

    private static void Fire(Control control, string method, EventArgs e) =>
        control.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(control, [e]);

    private static void WithDialog<T>(Action open, Func<T, bool> use) where T : Form
    {
        var found = false;
        Exception? failure = null;
        using var timer = new System.Windows.Forms.Timer { Interval = 100 };
        timer.Tick += (_, _) =>
        {
            if (Application.OpenForms.OfType<T>().FirstOrDefault() is not { } dialog) return;
            timer.Stop();
            try { found = use(dialog); }
            catch (Exception error) { failure = error; }
            finally { if (dialog.DialogResult == DialogResult.None) dialog.Close(); }
        };
        timer.Start();
        open();
        if (failure is not null) throw new InvalidOperationException($"대화상자 검증 실패: {typeof(T).Name}", failure);
        if (!found) throw new InvalidOperationException($"대화상자를 확인하지 못했습니다: {typeof(T).Name}");
    }

    private static void CaptureDesktop(Form workspace, string folder, Size size, string name, string state, bool enabled, Form? expectedDialog = null)
    {
        if (!enabled) return;
        using var trace = new StreamWriter(Path.Combine(folder, "capture-progress.txt"), append: true) { AutoFlush = true };
        trace.WriteLine($"{DateTime.UtcNow:O} {name}/{state} 대기");
        for (var i = 0; i < 4; i++) { Application.DoEvents(); Thread.Sleep(24); }
        trace.WriteLine($"{DateTime.UtcNow:O} {name}/{state} 창 확인");
        var bounds = workspace.Bounds;
        if (bounds.Size != size || !Screen.FromControl(workspace).WorkingArea.Contains(bounds))
            throw new InvalidOperationException($"캡처 범위: {bounds} / {size}");
        var destination = Path.Combine(folder, "windows-desktop", $"{size.Width}x{size.Height}", name);
        Directory.CreateDirectory(destination);
        using var bitmap = new Bitmap(bounds.Width, bounds.Height);
        using var graphics = Graphics.FromImage(bitmap);
        ScreenCaptureGuard.RequireNoUnexpectedDialog(bounds, expectedDialog);
        trace.WriteLine($"{DateTime.UtcNow:O} {name}/{state} 픽셀 복사");
        graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        bitmap.Save(Path.Combine(destination, state + ".png"), System.Drawing.Imaging.ImageFormat.Png);
    }

    private static void CheckTabOrder(Control page, RoundaboutPlan plan, TabControl approaches,
        DataGridView traffic, TextWriter log, Action<bool, string> require)
    {
        var focusable = new List<Control>();
        Control? current = null;
        while ((current = page.GetNextControl(current, true)) is not null)
            if (current.TabStop && current.CanSelect) focusable.Add(current);
        require(focusable.IndexOf(plan) >= 0 && focusable.IndexOf(approaches) > focusable.IndexOf(plan) &&
            focusable.IndexOf(traffic) > focusable.IndexOf(approaches), "도면 → 접근로 탭 → 교통량 행렬 탭 순서");
        log.WriteLine(string.Join(" → ", focusable.Select(control => control.AccessibleName ?? control.GetType().Name)));
    }
}
