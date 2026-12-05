using System.Reflection;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class RoundaboutScreenCheck
{
    private static void ClickAccordion(Control root, string accessibleName) =>
        DesktopTheme.Descendants(root).OfType<RoundedButton>().Single(button => button.AccessibleName == accessibleName).PerformClick();

    private static void CheckCaptureScreens(AnalysisWindows context, string folder, TextWriter log, Action<bool, string> require)
    {
        var inputs = new[]
        {
            ("example-1", RoundaboutExamples.Load(1)),
            ("example-2", RoundaboutExamples.Load(2)),
            ("six-leg", new RoundaboutInput
            {
                Name = "6지 회전교차로 합성 검증",
                Form = RoundaboutForm.TwoLanes, Diameter = 45,
                Approaches = Enumerable.Range(0, 6).Select(i => new RoundaboutApproach(
                    $"접근로 {i + 1}", 2, 2, 0, RoundaboutBypass.None,
                    [new((i + 3) % 6, 90, 10), new((i + 5) % 6, 55, 5)])).ToArray(),
            }),
        };
        var workspace = (WorkspaceWindow)context.MainForm!;
        var area = Screen.FromControl(workspace).WorkingArea;
        log.WriteLine($"Windows 바탕화면 {Screen.FromControl(workspace).Bounds.Size}, 작업 영역 {area.Size}, DPI {workspace.DeviceDpi}");
        foreach (var size in new[] { new Size(1024, 720), new Size(1280, 800) })
        {
            var canCapture = area.Width >= size.Width && area.Height >= size.Height;
            if (!canCapture) log.WriteLine($"미실행: {size.Width}×{size.Height} 실제 데스크톱 캡처 (작업 영역 부족)");
            foreach (var (name, input) in inputs)
            {
                var file = Path.Combine(folder, $"{name}-{size.Width}-review.khcm26");
                var surveyDate = new DateOnly(2026, 12, 5);
                var surveyClock = new TimeOnly(9, 15);
                RoundaboutFiles.Write(file, input with { SurveyDate = surveyDate, SurveyTime = surveyClock });
                context.ShowRoundabout(file);
                var junction = (RoundaboutWindow)workspace.ActiveAnalysis!;
                workspace.WindowState = FormWindowState.Normal;
                workspace.Bounds = new Rectangle(area.Location, new Size(Math.Min(area.Width, size.Width), Math.Min(area.Height, size.Height)));
                workspace.Activate();
                Application.DoEvents();

                var tabs = DesktopTheme.Descendants(junction).OfType<TabControl>().First();
                var page = tabs.TabPages[0];
                var split = DesktopTheme.Descendants(page).OfType<RoundaboutSplit>().Single();
                var scroll = DesktopTheme.Descendants(page).OfType<Panel>().Single(panel => panel.Name == "roundaboutInputScroll");
                var card = DesktopTheme.Descendants(page).OfType<TabControl>().Single();
                var sketch = DesktopTheme.Descendants(page).OfType<RoundaboutPlan>().Single();
                var traffic = DesktopTheme.Descendants(scroll).OfType<DataGridView>().Single(grid => grid.AccessibleName == "기종점 교통량");
                var laneGrid = DesktopTheme.Descendants(scroll).OfType<DataGridView>().Single(grid => grid.AccessibleName == "차로별 허용 이동");
                var fold = DesktopTheme.Descendants(page).OfType<RoundedButton>().Single(button => button.AccessibleName == "입력 도면 접기");

                void Capture(string state)
                {
                    if (!canCapture) return;
                    for (var i = 0; i < 5; i++) { Application.DoEvents(); Thread.Sleep(25); }
                    var bounds = workspace.Bounds;
                    require(bounds.Size == size && area.Contains(bounds), $"{name} {size} 실제 창 캡처 범위");
                    var destination = Path.Combine(folder, "windows-desktop", $"{size.Width}x{size.Height}", name);
                    Directory.CreateDirectory(destination);
                    using var bitmap = new Bitmap(bounds.Width, bounds.Height);
                    using var graphics = Graphics.FromImage(bitmap);
                    graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                    bitmap.Save(Path.Combine(destination, state + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                }

                workspace.SnapshotCommand("저장")!.PerformClick();
                junction.Open(file);
                Application.DoEvents();
                var dateEditor = DesktopTheme.Descendants(page).OfType<SurveyDateEditor>().Single();
                var surveyTime = DesktopTheme.Descendants(page).OfType<ComboBox>().Single(box => box.AccessibleName == "조사시간대");
                require(dateEditor.TryGetDate(out var restoredDate) && restoredDate == surveyDate && surveyTime.Text == "09:15",
                    $"{name} 조사일시 입력 파일을 저장하고 다시 열기");
                Capture("01-input");
                var onKey = typeof(RoundaboutPlan).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!;
                sketch.Focus();
                onKey.Invoke(sketch, [new KeyEventArgs(Keys.Enter)]);
                Capture("04-approach-menu");
                foreach (var menu in Application.OpenForms.Cast<Form>().SelectMany(form =>
                    DesktopTheme.Descendants(form).Select(control => control.ContextMenuStrip)).Where(menu => menu is { Visible: true }))
                    menu!.Close();
                // The diagram handles Enter with a transient context menu, which closes on Escape.
                SendKeys.SendWait("{ESC}");
                Application.DoEvents();

                if (!split.IsSplit) fold.PerformClick();
                ClickAccordion(scroll, "분석 계수");
                var phf = DesktopTheme.Descendants(scroll).OfType<TextBox>().Single(field => field.AccessibleName == "PHF");
                scroll.ScrollControlIntoView(phf);
                Capture("05a-coefficients");
                ClickAccordion(scroll, "추가 제원");
                var roadWidth = DesktopTheme.Descendants(scroll).OfType<TextBox>().Single(field => field.AccessibleName == "접근로 폭 (m)");
                scroll.ScrollControlIntoView(roadWidth);
                Capture("05b-extra-geometry");
                ClickAccordion(scroll, "분석 계수");
                ClickAccordion(scroll, "추가 제원");
                if (!split.IsSplit) fold.PerformClick();

                card.SelectedIndex = 1;
                require(traffic.Rows.Count >= input.Approaches.Count, $"{name} 접힌 개요와 독립적인 기본 출발 접근로");
                var picker = DesktopTheme.Descendants(page).OfType<ComboBox>().Single(box => box.AccessibleName == "선택 접근로");
                require(picker.SelectedIndex == 0 && sketch.TabStop && picker.TabStop && traffic.TabStop,
                    $"{name} 도면·접근로 카드·교통량으로 키보드 진입 가능");
                if (name == "example-1") CheckTabOrder(page, sketch, picker, card, traffic, log, require);
                traffic.CurrentCell = traffic.Rows[Math.Min(3, traffic.Rows.Count - 1)].Cells[1];
                traffic.Focus();
                traffic.BeginEdit(false);
                scroll.ScrollControlIntoView(traffic);
                var planBounds = sketch.RectangleToScreen(sketch.ClientRectangle);
                require(workspace.ClientRectangle.Contains(workspace.RectangleToClient(planBounds)) &&
                    sketch.TrafficMovement?.Invoke() is not null, $"{name} 교통량 셀 편집 중 도면과 경로");
                Capture("02-traffic");
                traffic.EndEdit();
                card.SelectedIndex = 2;
                scroll.ScrollControlIntoView(laneGrid);
                require(laneGrid.Rows.GetRowCount(DataGridViewElementStates.Visible) == input.Approaches[0].EntryLanes &&
                    !scroll.HorizontalScroll.Visible, $"{name} 선택 접근로 차로만 표시하고 가로 스크롤 없음");
                Capture("03-lanes");
                ClickAccordion(scroll, "전체 접근로 보기");
                var overview = DesktopTheme.Descendants(scroll).OfType<DataGridView>().Single(grid => grid.AccessibleName == "전체 접근로");
                scroll.AutoScrollPosition = new Point(0, int.MaxValue);
                Application.DoEvents();
                var viewport = AutoHideScroll.LayoutHost(scroll);
                require(picker.Visible && picker.Bottom > 0 &&
                    picker.RectangleToScreen(picker.ClientRectangle).Bottom <= viewport.RectangleToScreen(viewport.ClientRectangle).Top &&
                    overview.RectangleToScreen(overview.ClientRectangle).Bottom <= viewport.RectangleToScreen(viewport.ClientRectangle).Bottom,
                    $"{name} 차로 탭 맨 아래에서 고정 머리글과 개요 표 끝 표시");
                Capture("08-lanes-bottom");
                ClickAccordion(scroll, "전체 접근로 보기");
                if (name == "six-leg")
                {
                    var before = junction.Bounds;
                    try
                    {
                        junction.Width += 850 - split.Width;
                        Application.DoEvents();
                        var tableWidth = laneGrid.Columns.GetColumnsWidth(DataGridViewElementStates.Visible);
                        require(split.IsSplit && tableWidth <= laneGrid.ClientSize.Width &&
                            laneGrid.Columns.Cast<DataGridViewColumn>().Count(column =>
                                column.Index >= 4 && column.Visible && column.ToolTipText.Length > 0) == 5 && !laneGrid.Columns[4].Visible,
                            $"850px 분할에서 유턴과 나머지 5개 진출 열 수용 · 열 {tableWidth}px, 표 {laneGrid.ClientSize.Width}px");
                    }
                    finally { junction.Bounds = before; }
                }
                workspace.SnapshotCommand("분석 실행")!.PerformClick();
                var resultPage = tabs.TabPages[1];
                var resultLayout = DesktopTheme.Descendants(resultPage).OfType<RoundaboutSplit>().Single();
                var output = DesktopTheme.Descendants(resultPage).OfType<DataGridView>().Single();
                var resultsPlan = DesktopTheme.Descendants(resultPage).OfType<RoundaboutPlan>().Single();
                require(resultLayout.IsSplit || !resultsPlan.Visible, $"{name} 좁은 결과 도면의 기본 접힘");
                if (size.Width == 1280 && canCapture)
                {
                    var grade = output.GetColumnDisplayRectangle(7, cutOverflow: false);
                    require(resultLayout.IsSplit && grade.Right <= output.ClientSize.Width &&
                        output.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) <= output.ClientSize.Width,
                        $"{name} 1280×800 서비스수준 끝 {grade.Right}px, 결과 표 {output.ClientSize.Width}px");
                }
                Capture("06-result");
                ClickAccordion(resultPage, "상세 열 보기");
                require(output.Columns[3].Visible && output.Columns[9].Visible, "상세 결과 열 펼치기");
                Capture("09-result-details");
                ClickAccordion(resultPage, "상세 열 보기");
                surveyTime.Text = "10:20";
                Capture("07-stale-result");
            }
        }
    }
    private static void CheckTabOrder(Control page, RoundaboutPlan plan, ComboBox picker, TabControl segments,
        DataGridView traffic, TextWriter log, Action<bool, string> require)
    {
        var command = DesktopTheme.Descendants(page).OfType<RoundedButton>()
            .First(button => button.AccessibleName == "접근로 추가" && button.Enabled);
        var expected = new Control[] { command, plan, picker, segments, traffic };
        require(command.Focus(), "도면 명령에 키보드 포커스");
        var index = 1;
        var observed = new List<string> { command.AccessibleName! };
        for (var press = 0; press < 35 && index < expected.Length; press++)
        {
            SendKeys.SendWait("{TAB}");
            Application.DoEvents();
            if (!expected[index].Focused) continue;
            observed.Add(expected[index].AccessibleName ?? expected[index].Name);
            index++;
        }
        log.WriteLine($"Tab 실제 순회: {string.Join(" → ", observed)}");
        require(index == expected.Length, "도면 명령 → 도면 → 고정 머리글 → 세그먼트 → 편집 칸 Tab 순회");
    }

}
