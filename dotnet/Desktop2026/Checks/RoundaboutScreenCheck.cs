using System.Globalization;
using System.Xml.Linq;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class RoundaboutScreenCheck
{
    internal static void CheckBypassEnds(Action<bool, string> require, Control? host = null)
    {
        foreach (var lanes in new[] { 1, 2 })
        foreach (var kind in new[] { RoundaboutBypass.Yield, RoundaboutBypass.Free })
        foreach (var count in new[] { 1, 4 })
        foreach (var input in new[] { true, false })
        {
            var legs = RoundaboutPlan.DefaultBearings(4).Select((bearing, i) =>
                new RoundaboutPlan.Leg(new[] { "SB", "WB", "NB", "EB" }[i], lanes, lanes,
                    i == 3 || count == 4 ? kind : RoundaboutBypass.None, true, [], bearing)).ToArray();
            using var plan = new RoundaboutPlan(() => legs, () => lanes, () => false, () => null)
                { Size = input ? new Size(480, 400) : new Size(960, 320) };
            if (input) plan.CanChangeLanes = (_, _) => true;
            else plan.BadgeValue = _ => "A";
            if (host != null)
            {
                plan.Visible = false;
                host.Controls.Add(plan);
                plan.Size = host.LogicalToDeviceUnits(plan.Size);
                _ = plan.Handle;
            }
            using var bitmap = new Bitmap(plan.Width, plan.Height);
            plan.DrawToBitmap(bitmap, plan.ClientRectangle);
            require(plan.ApproachEndsClear && (host == null || host.DeviceDpi == plan.DeviceDpi),
                $"{plan.DeviceDpi} DPI {lanes}차로형 {kind} {count}개 입력={input} 접근로와 이름표·버튼 겹침 없음");
            require(plan.PaintFailures == 0 && plan.BypassEndErrors.Count == count &&
                plan.BypassEndErrors.All(error => error <= 1),
                $"{lanes}차로형 {kind} {count}개 {(input ? "입력" : "결과")} 우회로 끝과 진출로 끝 차이 1px 이하");
        }
    }

    private static void CheckDiagramMarkings(Action<bool, string> require)
    {
        var otherDirections = new[]
        {
            SignalTurn.Left, SignalTurn.Through, SignalTurn.Right,
            SignalTurn.Left | SignalTurn.Through, SignalTurn.Left | SignalTurn.Right,
            SignalTurn.Through | SignalTurn.Right, SignalTurn.Left | SignalTurn.Through | SignalTurn.Right,
        };
        foreach (var directions in otherDirections)
        {
            require(RoundaboutPlan.DiagramMarking(directions | SignalTurn.UTurn) == directions,
                $"회전교차로 도면의 공용 차로 유턴 갈고리 생략 · {RoadMarkings.Directions(directions)}");
            require(RoundaboutPlan.DiagramMarking(directions) == directions,
                $"회전교차로 도면의 일반 방향 유지 · {RoadMarkings.Directions(directions)}");
        }
        require(RoundaboutPlan.DiagramMarking(SignalTurn.UTurn) == SignalTurn.None, "회전교차로 도면의 유턴 단독 생략");
        require(RoundaboutPlan.DiagramMarking(SignalTurn.None) == SignalTurn.None, "회전교차로 도면의 미지정 차로 유지");
    }

    internal static int Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, "log.txt")) { AutoFlush = true };
        var previous = AppMessage.Automatic;
        AppMessage.Automatic = (text, buttons) =>
        {
            log.WriteLine(text);
            return buttons == MessageBoxButtons.YesNoCancel ? DialogResult.No : DialogResult.OK;
        };
        try
        {
            CheckDiagramMarkings(Require);
            CheckBypassEnds(Require);
            CheckVerifiedEntryPoints(folder, Require);
            CheckBatch(folder, Require);
            using var context = new AnalysisWindows();
            for (var number = 1; number <= 2; number++)
            {
                var input = RoundaboutExamples.Load(number);
                var project = Path.Combine(folder, $"example-{number}.khca26");
                RoundaboutFiles.Write(project, input);
                context.ShowRoundabout(project);
                var workspace = (WorkspaceWindow)context.MainForm!;
                var junction = (RoundaboutWindow)workspace.ActiveAnalysis!;
                var tabs = DesktopTheme.Descendants(junction).OfType<TabControl>().First();
                log.WriteLine($"Windows DPI {workspace.DeviceDpi}");
                Require(((IAnalysisDocument)junction).DocumentName == input.Name, $"예제 {number} 문서 이름");
                using (var savedExport = Program.CreateKhcsExportDialog(junction, project))
                    Require(savedExport.FileName == $"example-{number}.khcs", $"예제 {number} KHCS 저장창의 프로젝트 파일명");
                Require(tabs.TabPages.Cast<TabPage>().Select(page => page.Text).SequenceEqual(["입력", "분석 결과"]),
                    "회전교차로 상단 입력·분석 결과 2탭");
                foreach (var width in new[] { 1024, 1200 })
                {
                    workspace.WindowState = FormWindowState.Normal;
                    workspace.Size = new Size(width, 740);
                    Application.DoEvents();
                    foreach (var caption in new[] { "새 분석", "파일 열기", "저장", "다른 이름으로 저장", "편람 예제",
                        "분석 실행", Program.ConvertKhcsCommand, "분석지 내보내기", "일괄 분석" })
                        Require(workspace.SnapshotCommand(caption) is { Enabled: true }, $"{width}px {caption} 명령");
                    var toolbar = workspace.SnapshotToolbar()!;
                    var reportCommand = workspace.SnapshotCommand("분석지 내보내기")!;
                    var batchCommand = workspace.SnapshotCommand("일괄 분석")!;
                    Require(reportCommand.Placement == ToolStripItemPlacement.Main &&
                        workspace.SnapshotCommand("분석 실행")?.Placement == ToolStripItemPlacement.Main &&
                        toolbar.Items.IndexOf(reportCommand) < toolbar.Items.IndexOf(batchCommand),
                        $"{width}px 분석 실행·분석지 내보내기 표시 및 일괄 분석 순서");
                    tabs.SelectedIndex = 0;
                    var sketch = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<RoundaboutPlan>().Single();
                    var circulation = DesktopTheme.Descendants(junction).OfType<ComboBox>()
                        .Single(box => box.AccessibleName == "회전차로 수 (기록)");
                    var circulationLabel = ReferenceField.Of(circulation).Controls.OfType<Label>().Single();
                    var available = circulationLabel.Width - circulationLabel.Padding.Horizontal;
                    var captionSize = TextRenderer.MeasureText(circulationLabel.Text, circulationLabel.Font,
                        new Size(available, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                    Require(circulationLabel.Visible && circulationLabel.Text == "회전차로 수 (기록)" &&
                        captionSize.Height <= circulationLabel.ClientSize.Height &&
                        captionSize.Height <= circulationLabel.Font.Height * (width == 1024 ? 2 : 1),
                        $"{width}px 회전차로 수와 기록 괄호의 줄 배치");
                    var surveyDate = DesktopTheme.Descendants(junction).OfType<SurveyDateEditor>().Single();
                    var surveyTime = DesktopTheme.Descendants(junction).OfType<ComboBox>().Single(box => box.AccessibleName == "분석시간대");
                    var scroll = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<Panel>()
                        .Single(panel => panel.Name == "roundaboutInputScroll");
                    var grids = DesktopTheme.Descendants(scroll).OfType<DataGridView>().ToArray();
                    Require(grids.All(grid => grid.AccessibleName != "전체 접근로") &&
                        !DesktopTheme.Descendants(scroll).Any(control => control.AccessibleName == "전체 접근로 보기"),
                        "전체 접근로 표 없음");
                    Require(!DesktopTheme.Descendants(scroll).OfType<TextBox>().Any(editor =>
                        editor.AccessibleName is "접근로 폭 (m)" or "차로폭 (m)" ||
                        editor.AccessibleName?.EndsWith("차로 폭 (m)", StringComparison.Ordinal) == true),
                        "차로폭 입력 행 없음");
                    var cardTabs = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<TabControl>().Single();
                    cardTabs.SelectedIndex = 0;
                    Application.DoEvents();
                    var dateSpace = surveyDate.Height - surveyDate.TextInput.Height;
                    var expectedDateTop = Math.Min(dateSpace, dateSpace / 2 + DesktopTheme.Px(surveyDate, 2));
                    var expectedTimeTop = (surveyTime.Parent!.Height - surveyTime.PreferredHeight) / 2 + DesktopTheme.Px(surveyTime.Parent, 2);
                    Require(surveyDate.Visible && surveyTime.Visible &&
                        Math.Abs(surveyDate.TextInput.Top - expectedDateTop) <= 1 &&
                        (!DesktopTheme.CustomColors || Math.Abs(surveyTime.Top - expectedTimeTop) <= 1),
                        $"{width}px 조사일자와 조사시간대 입력값의 세로 정렬 · 날짜 {surveyDate.TextInput.Top}/{expectedDateTop}, 시간 {surveyTime.Top}/{expectedTimeTop}");
                    Require(grids.Select(grid => grid.AccessibleName).Where(name => !string.IsNullOrEmpty(name)).ToHashSet()
                        .SetEquals(["접근로별 첨두 교통량 입력표", "차로별 허용 이동"]), "교통량 표와 저장용 입력 데이터");
                    var flows = grids.Single(grid => grid.AccessibleName == "접근로별 첨두 교통량 입력표");
                    Require(cardTabs.TabPages.Cast<TabPage>().Select(page => page.Text).SequenceEqual(["SB", "WB", "NB", "EB"]),
                        "4지 방위와 접근로 탭");
                    var key = typeof(RoundaboutPlan).GetMethod("OnKeyDown",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                    cardTabs.SelectedIndex = 0;
                    sketch.Refresh();
                    key.Invoke(sketch, [new KeyEventArgs(Keys.Right)]);
                    Require(cardTabs.SelectedIndex == 1, $"{width}px 도면 방향키·접근로 선택 연동");
                    cardTabs.SelectedIndex = 2;
                    Require(cardTabs.SelectedTab?.ToolTipText.Contains("NB", StringComparison.Ordinal) == true,
                        "출발 접근로 탭에서 북향 선택");
                    var ordinary = flows.Columns.Cast<DataGridViewColumn>().Single(column => Equals(column.Tag, (1, false)));
                    var bypass = flows.Columns.Cast<DataGridViewColumn>().Single(column => Equals(column.Tag, (1, true)));
                    Require(ordinary.Index != bypass.Index && flows.Rows.Count == 2, $"{width}px 일반·우회 교통량 분리");
                    var oldPassenger = flows[ordinary.Index, 0].Value;
                    flows[ordinary.Index, 0].Value = 47;
                    flows.CurrentCell = flows[ordinary.Index, 0];
                    scroll.ScrollControlIntoView(flows);
                    flows.Focus();
                    Require(sketch.TrafficMovement?.Invoke() is { Origin: 2, Destination: 1, Bypass: false, Volume: >= 47 },
                        $"{width}px 선택 이동과 교통량이 도면에 전달");
                    flows[ordinary.Index, 0].Value = oldPassenger;
                    cardTabs.SelectedIndex = 0;
                    surveyDate.SetDate(new DateOnly(2026, 12, 5));
                    surveyTime.Text = "09:15";
                    var originalBounds = junction.Bounds;
                    var nominalWidth = originalBounds.Width + width - workspace.Width;
                    var nominalHeight = originalBounds.Height + 740 - workspace.Height;
                    try
                    {
                        foreach (var scale in new[] { 1d, 1.25, 1.5 })
                        {
                            var viewport = new Size((int)Math.Round(nominalWidth / scale), (int)Math.Round(nominalHeight / scale));
                            junction.Size = viewport;
                            scroll.AutoScrollPosition = Point.Empty;
                            Application.DoEvents();
                            var planArea = sketch.RectangleToScreen(sketch.ClientRectangle);
                            var fields = DesktopTheme.Descendants(scroll).Single(control => control.AccessibleName == "회전교차로 기본 정보");
                            var fieldArea = fields.RectangleToScreen(fields.ClientRectangle);
                            Require(junction.Size == viewport && fieldArea.Left < planArea.Left &&
                                !scroll.HorizontalScroll.Visible, $"{width}px {scale:P0} 기본 정보·도면 좌우 배치");
                            scroll.AutoScrollPosition = new Point(0, int.MaxValue);
                            Application.DoEvents();
                            var view = scroll.RectangleToScreen(scroll.ClientRectangle);
                            var road = DesktopTheme.Descendants(scroll).OfType<RoundedGroupBox>().Single(card => card.Text == "도로 조건");
                            var lastCard = road.RectangleToScreen(road.ClientRectangle);
                            var settledPlanTop = sketch.RectangleToScreen(sketch.ClientRectangle).Top;
                            Require(view.Bottom >= lastCard.Bottom && settledPlanTop < planArea.Top,
                                $"{width}px {scale:P0} 입력 페이지 전체 스크롤 · " +
                                $"보기 {view.Bottom}, 카드 {lastCard.Bottom}, 도면 {planArea.Top}→{settledPlanTop}, 위치 {scroll.AutoScrollPosition.Y}");
                            scroll.AutoScrollPosition = Point.Empty;
                        }
                    }
                    finally { junction.Bounds = originalBounds; }
                    Application.DoEvents();
                    workspace.SnapshotCommand("저장")!.PerformClick();
                    var saved = RoundaboutFiles.Read(project);
                    Require(saved.SurveyDate == new DateOnly(2026, 12, 5) && saved.SurveyTime == new TimeOnly(9, 15),
                        $"예제 {number} 조사일시 자체 파일 왕복");
                    Require(saved.Approaches.Zip(input.Approaches).All(pair => pair.First.Movements.SequenceEqual(pair.Second.Movements)),
                        $"예제 {number} 일반·우회, 빈 이동류와 명시적 0의 자체 파일 왕복");
                    var file = workspace.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "파일");
                    file.ShowDropDown();
                    Require(file.DropDownItems.OfType<ToolStripMenuItem>()
                        .Any(item => item.Text == Program.ConvertKhcsCommand), $"{width}px 파일 메뉴 KHCS 변환");
                    file.HideDropDown();
                    workspace.SnapshotCommand("분석 실행")!.PerformClick();
                    UiSnapshot.WaitForAnalysisCommand(workspace.SnapshotCommand("분석 실행")!);
                    Require(tabs.SelectedTab?.Text == "분석 결과" &&
                        AnalysisPresentation.Get(junction)?.Grade == (number == 1 ? "F" : "C"),
                        $"{width}px 예제 {number} 분석 결과");
                    var mode = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<ComboBox>()
                        .Single(box => box.AccessibleName == "도면 결과 표시");
                    var resultSketch = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<RoundaboutPlan>().Single();
                    using var csv = new StringWriter();
                    junction.WriteResultCsv(csv);
                    var csvText = csv.ToString();
                    var sectionOrder = new[] { "교차로 요약", "접근로별 결과", "차로별 결과", "상충교통류·용량 상세" }
                        .Select(section => csvText.IndexOf(section, StringComparison.Ordinal)).ToArray();
                    Require(sectionOrder[0] >= 0 && sectionOrder.SequenceEqual(sectionOrder.Order()) &&
                        workspace.SnapshotCommand("결과 CSV") is { Enabled: true }, "결과 CSV 활성화와 표 순서");
                    var grade = RoundaboutAnalysis.Calculate(input).Approaches[0].Los;
                    Require(mode.SelectedIndex == 0 && resultSketch.Visible && resultSketch.BadgeValue?.Invoke(0) == grade,
                        $"{width}px 서비스수준 기본 보기");
                    mode.SelectedIndex = 1;
                    Require(resultSketch.BadgeFill?.Invoke(0) is null, $"{width}px 지체 보기에서 등급 색 제외");
                    mode.SelectedIndex = 0;
                    var highlights = junction.ResultHighlights().ToArray();
                    Require(highlights.Length == 21 && highlights.All(item => item.Key == item.SelectedStep), "결과 카드 전체 열의 지표 키 강조");
                    foreach (var (table, metric, step) in highlights) log.WriteLine($"{table} | {metric} | {step}");
                    var versionBeforeEdit = AnalysisPresentation.Get(junction)!.ResultVersion;
                    surveyTime.Text = "10:23";
                    Application.DoEvents();
                    Require(AnalysisPresentation.Get(junction) is { Basis: null, Grade: null, Metrics.Length: 0 }, "입력 변경 후 오른쪽 카드 분석 실행 전");
                    Require(resultSketch.Stale && resultSketch.BadgeValue?.Invoke(0) is null &&
                        DesktopTheme.Descendants(tabs.SelectedTab!).Any(control => control.AccessibleName == "결과 갱신 안내" && control.Visible) &&
                        DesktopTheme.Descendants(tabs.SelectedTab!).OfType<KeyFigures>().Single().PreviousResult,
                        $"{width}px 입력 변경 후 재분석 안내와 흐린 도면");
                    CheckGradeColors(tabs.SelectedTab!, stale: true, Require);
                    surveyTime.Text = "09:15";
                    DesktopTheme.Descendants(tabs.SelectedTab!).OfType<RoundedButton>()
                        .Single(button => button.AccessibleName == "다시 분석 (F5)").PerformClick();
                    UiSnapshot.WaitForAnalysisCommand(junction.AnalysisCommand);
                    Require(AnalysisPresentation.Get(junction) is { Basis: not null, Metrics.Length: > 0 } refreshed &&
                        refreshed.ResultVersion > versionBeforeEdit, "재분석 후 오른쪽 카드 새 결과");
                    Require(!resultSketch.Stale && !DesktopTheme.Descendants(tabs.SelectedTab!).Any(control =>
                        control.AccessibleName == "결과 갱신 안내" && control.Visible), "안내 띠에서 다시 분석하면 현재 결과로 복원");
                    CheckGradeColors(tabs.SelectedTab!, stale: false, Require);
                }
                var baseline = RoundaboutAnalysis.Calculate(input);
                var explanation = RoundaboutWindow.Explain(input, baseline, 0, baseline.Approaches[0].Lanes[0], "용량");
                Require(explanation.Steps.Any(step => step.Basis.StartsWith("식 11-2", StringComparison.Ordinal)) &&
                    explanation.Steps.Any(step => step.Quantity == "용량에 적용한 상충량"),
                    $"예제 {number} 초기 상충량과 최종 적용값의 계산 과정");
                if (number == 1)
                    Require(Math.Abs(baseline.Approaches[0].InitialConflict - 676.842105263) < 1e-6 &&
                        Math.Abs(baseline.Approaches[0].CapacityConflict!.Value - 602.3589) < 0.001,
                        "예제 1 제한 전 상충량 및 실제 적용값");
                var overall = RoundaboutWindow.Explain(input, baseline, null, null, "상충교통류율 반복");
                Require(overall.Steps.Any(step => step.Quantity == "상충교통류율 반복" &&
                    step.Substitution.Contains(RoundaboutAnalysisSheet.IterationPassNotice(baseline), StringComparison.Ordinal)),
                    $"예제 {number} 편람 충족과 잔차 종료 계산 과정 안내");
                var report = workspace.AnalyzeForExport(junction);
                Require(report?.Blocks.OfType<SheetResult>().Any() == true, $"예제 {number} 분석지 자동 계산");
                Require(report!.Blocks.OfType<SheetNote>().Count() == 4 &&
                    report.Worksheet!.Placed.Any(cell => cell.Cell.Text.StartsWith("[참고] 적용 회귀식", StringComparison.Ordinal)) &&
                    report.Worksheet.Placed.All(cell => !cell.Cell.Text.Contains("최대 진입량 잔차", StringComparison.Ordinal)),
                    $"예제 {number} 참조 부록과 산출 원칙을 유지하고 추가 분석 안내는 제외");
                var xlsx = Path.Combine(folder, $"roundabout-example-{number}.xlsx");
                var pdf = Path.Combine(folder, $"roundabout-example-{number}.pdf");
                AnalysisSheetExport.Write(report!, xlsx);
                AnalysisSheetExport.Write(report!, pdf);
                using var workbook = System.IO.Compression.ZipFile.OpenRead(xlsx);
                using var worksheet = workbook.GetEntry("xl/worksheets/sheet1.xml")!.Open();
                var xml = XDocument.Load(worksheet);
                var ns = xml.Root!.Name.Namespace;
                var cells = xml.Descendants(ns + "c").ToDictionary(cell => (string)cell.Attribute("r")!);
                string? Value(string address) => cells[address].Element(ns + "v")?.Value;
                var example1 = number == 1;
                var delayCell = example1 ? "C95" : "C102";
                var delay = double.Parse(Value(delayCell)!, CultureInfo.InvariantCulture);
                Require((string?)xml.Root.Element(ns + "dimension")?.Attribute("ref") == (example1 ? "A1:F122" : "A1:F134") &&
                    xml.Descendants(ns + "mergeCell").Count() == 76 &&
                    delay == (example1 ? 59.03 : 17.46) &&
                    Value("C17") == "0" && Value("C23") is null,
                    $"예제 {number} Excel 범위·병합, 표시 규칙을 적용한 최종 지체 숫자, 실제 0과 미산정 빈칸");
                var print = xml.Root.Element(ns + "pageSetup");
                Require((string?)print?.Attribute("orientation") == "landscape" &&
                    (string?)print.Attribute("paperSize") == "9" &&
                    print.Attribute("fitToWidth") is null &&
                    (string?)print.Attribute("fitToHeight") == "0" &&
                    (string?)xml.Root.Element(ns + "sheetPr")?.Element(ns + "pageSetUpPr")?.Attribute("fitToPage") == "1" &&
                    xml.Root.Element(ns + "rowBreaks") is null &&
                    xml.Root.Element(ns + "headerFooter") is null,
                    $"예제 {number} Excel 참조와 같은 A4 가로 인쇄 설정");
                using var styles = workbook.GetEntry("xl/styles.xml")!.Open();
                var styleRoot = XDocument.Load(styles).Root!;
                var normalFontIndex = (int)styleRoot.Element(ns + "cellStyleXfs")!.Element(ns + "xf")!.Attribute("fontId")!;
                var normalFont = styleRoot.Element(ns + "fonts")!.Elements(ns + "font").ElementAt(normalFontIndex);
                Require((string?)normalFont.Element(ns + "name")?.Attribute("val") == "Calibri" &&
                    (string?)normalFont.Element(ns + "sz")?.Attribute("val") == "11",
                    $"예제 {number} Excel 열 너비의 기본 글꼴");
                if (example1)
                    Require(Value("E62") is not null && Value("F62") is null,
                        "예제 1 우회 교통류율의 실제 접근로 열");
                var pageCount = PdfSheetWriter.PageCount(report!);
                var sections = report.Blocks.OfType<SheetPageBreak>().Count() + 1;
                var pdfStructure = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(pdf));
                Require(sections == 5 && pageCount >= sections &&
                    pdfStructure.Contains($"/Type /Pages /Count {pageCount} /Kids ", StringComparison.Ordinal),
                    $"예제 {number} PDF {pageCount}쪽 · 분석 구역 {sections}개와 파일 페이지 트리 확인");
            }
            Require(KoreanParticle.Direction("접근로 6") == "접근로 6으로" &&
                KoreanParticle.Direction("접근로 7") == "접근로 7로" &&
                KoreanParticle.Direction("서울") == "서울로" && KoreanParticle.Direction("북") == "북으로",
                "진출 방향 조사 · 숫자·받침·ㄹ 예외");
            CheckSheetWarnings(Require);
            foreach (var count in new[] { 5, 6 })
            {
                var input = RoundaboutExamples.Blank();
                input = input with
                {
                    Approaches = Enumerable.Range(0, count).Select(index => input.Approaches[index % 4] with
                    {
                        Name = $"접근로 {index + 1}",
                        Movements = [new RoundaboutMovement((index + count - 1) % count, 55, 5)],
                    }).ToArray(),
                };
                var sheet = RoundaboutAnalysisSheet.Build(input, RoundaboutAnalysis.Calculate(input), DateTime.Now);
                var appendix = sheet.Worksheet!.Rows.SkipWhile(row => row.Count == 0 ||
                    !row[0].Text.StartsWith("[참고] 적용 회귀식", StringComparison.Ordinal)).Take(5).ToArray();
                Require(sheet.Worksheet.Columns == count + 2 && appendix.Length == 5 &&
                    appendix[1].Count == count + 1 && appendix[2].Skip(1).All(cell => cell.Text.Length > 0),
                    $"{count}지 Excel의 회귀식 부록에 모든 접근로의 열과 계산 결과를 유지");
            }
            CheckExchangeNotice(context, folder, Require);
            CheckCaptureScreens(context, folder, log, Require);
            return 0;
        }
        catch (Exception error)
        {
            log.WriteLine(error);
            return 1;
        }
        finally { AppMessage.Automatic = previous; }

        void Require(bool passed, string label)
        {
            if (!passed) throw new InvalidOperationException(label);
            log.WriteLine($"통과: {label}");
        }
    }

    private static void CheckSheetWarnings(Action<bool, string> require)
    {
        var empty = RoundaboutExamples.Blank();
        var namedRoads = empty.Approaches.ToArray();
        namedRoads[0] = namedRoads[0] with { Name = "AP1" };
        namedRoads[1] = namedRoads[1] with { Name = "AP2", FromName = "시청", ToName = "역" };
        empty = empty with { Approaches = namedRoads };
        var zero = RoundaboutAnalysis.Calculate(empty);
        var zeroSheet = RoundaboutAnalysisSheet.Build(empty, zero, DateTime.Now);
        var firstTable = zeroSheet.Worksheet!.Placed;
        require(zero.Volume == 0 &&
            firstTable.Single(cell => cell.Row == 8 && cell.Column == 2).Cell.Text == "AP1" &&
            firstTable.Single(cell => cell.Row == 8 && cell.Column == 3).Cell.Text == "시청 → 역" &&
            !firstTable.Any(cell => cell.Cell.Text.StartsWith("　└ 우회로", StringComparison.Ordinal)) &&
            zeroSheet.Blocks.OfType<SheetNote>().Count() == 4 &&
            RoundaboutWindow.TrafficNotices(empty, zero).Any(note => note.Contains("교통량이 0대/시", StringComparison.Ordinal)),
            "우회로 없는 분석지의 접근지명과 결과 화면의 교통량 0 안내");

        var example = RoundaboutExamples.Load(1);
        var roads = example.Approaches.ToArray();
        roads[2] = roads[2] with
        {
            Movements = roads[2].Movements.Where(move => move.Destination != 1 || move.Bypass)
                .Append(new RoundaboutMovement(1, 42, 0)).ToArray(),
        };
        example = example with { Approaches = roads };
        var split = RoundaboutAnalysis.Calculate(example);
        var splitSheet = RoundaboutAnalysisSheet.Build(example, split, DateTime.Now);
        require(RoundaboutWindow.TrafficNotices(example, split).Any(note => note.Contains("회전부 42대/시", StringComparison.Ordinal)) &&
            splitSheet.Blocks.OfType<SheetNote>().Count() == 4 &&
            !splitSheet.Worksheet!.Placed.Any(cell => cell.Cell.Text.Contains("두 경로를 각각 분석", StringComparison.Ordinal)),
            "우회로·회전부 동일 진출 안내는 결과 화면에 표시");
    }

    private static void CheckExchangeNotice(AnalysisWindows context, string folder, Action<bool, string> require)
    {
        var input = RoundaboutExamples.Load(2);
        var approaches = input.Approaches.ToArray();
        var lanes = (approaches[0].Lanes ?? RoundaboutFiles.DefaultLanes(0, approaches.Length, approaches[0])).ToArray();
        lanes[0] = lanes[0] with { Width = 3.25 };
        lanes[1] = lanes[1] with { Width = 3.55 };
        approaches[0] = approaches[0] with
        {
            Lanes = lanes, Operation = RoundaboutApproachOperation.EntryOnly, ConflictLanes = 1,
            FromName = "시청", ToName = "역", ApproachWidth = 3.725, HasSplitterIsland = false,
        };
        input = input with { Approaches = approaches, CirculatingLanes = 1, PeakHourFactor = .87, HeavyEquivalent = 2.1, Period = .5 };
        var file = Path.Combine(folder, "exchange-notices.khca26");
        RoundaboutFiles.Write(file, input);
        context.ShowRoundabout(file);
        var workspace = (WorkspaceWindow)context.MainForm!;
        var junction = (RoundaboutWindow)workspace.ActiveAnalysis!;
        var controls = DesktopTheme.Descendants(junction).ToArray();
        var phfEditor = controls.OfType<TextBox>().Single(editor => editor.AccessibleName == "PHF");
        require(phfEditor.Visible && phfEditor.Text == "0.87", "분석 계수에 기존 PHF 표시");
        workspace.SnapshotCommand("저장")!.PerformClick();
        var saved = RoundaboutFiles.Read(file);
        require(saved.Approaches[0].Lanes?.Select(lane => lane.Width).SequenceEqual(new[] { 3.25, 3.55 }) == true,
            "편집칸을 제거한 뒤에도 차로별 폭 저장값 유지");
        var exchange = Path.Combine(folder, "exchange-notices.khcs");
        RoundaboutFiles.WriteOfficial(exchange, saved);
        foreach (var reopened in new[] { saved, RoundaboutFiles.Read(exchange) })
            require(reopened.CirculatingLanes == 1 && reopened.PeakHourFactor == .87 &&
                reopened.HeavyEquivalent == 2.1 && reopened.Period == .5 &&
                reopened.Approaches[0] is { ConflictLanes: 1, FromName: "시청", ToName: "역", ApproachWidth: 3.725, HasSplitterIsland: false },
                "접힌 상세 입력의 자체·KHCS 파일 왕복 값 보존");
        foreach (var width in new[] { 1024, 1200 })
        {
            workspace.Size = new Size(width, 740);
            Application.DoEvents();
            var previous = AppMessage.Automatic;
            string? notice = null;
            AppMessage.Automatic = (text, _) =>
            {
                notice = text;
                return DialogResult.Cancel;
            };
            try { workspace.SnapshotCommand(Program.ConvertKhcsCommand)!.PerformClick(); }
            finally { AppMessage.Automatic = previous; }
            require(notice?.Contains("AP1 1차로  3.25 → 3.30 m", StringComparison.Ordinal) == true &&
                notice.Contains("AP1 2차로  3.55 → 3.60 m", StringComparison.Ordinal),
                $"{width}px KHCS 변환 확인 대화상자의 차로폭 변경 목록과 취소");
        }

        var invalidPhf = saved with { PeakHourFactor = .24 };
        var blockedPath = Path.Combine(folder, "phf-out-of-range.khcs");
        var blocked = false;
        try { RoundaboutFiles.WriteOfficial(blockedPath, invalidPhf); }
        catch (InvalidDataException error) { blocked = error.Message == RoundaboutFiles.KhcsPhfNotice(invalidPhf); }
        require(blocked && !File.Exists(blockedPath) && RoundaboutFiles.KhcsPhfNotice(saved with { PeakHourFactor = .25 }) is null,
            "KHCS 변환은 PHF 0.24에서 값 안내 후 차단, 경계 0.25 허용");

        var shortcut = typeof(RoundaboutWindow).GetMethod("ProcessCmdKey",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        require(shortcut.Invoke(junction, [default(Message), Keys.F5]) is true, "F5로 회전교차로 분석 실행");
        UiSnapshot.WaitForAnalysisCommand(junction.AnalysisCommand);
        CheckInvalidVolume(junction, require);
        var noticeLabel = DesktopTheme.Descendants(junction).OfType<Label>()
            .SingleOrDefault(label => label.Text.Contains(RoundaboutAnalysisSheet.KhcsOperationNotice, StringComparison.Ordinal));
        var sheet = ((IAnalysisSheetSource)junction).BuildAnalysisSheet();
        require(noticeLabel is { Visible: true } &&
            !sheet.Blocks.OfType<SheetNote>().Any(note => note.Text == RoundaboutAnalysisSheet.KhcsOperationNotice),
            "진입·진출 전용의 KHCS 적용 범위 안내는 결과 화면에 표시");
    }

    // Text in a volume cell must stop the analysis, and must not hold the focus: a grid that refuses to lose the focus
    // froze the program as soon as another document was used.
    private static void CheckInvalidVolume(RoundaboutWindow junction, Action<bool, string> require)
    {
        var volumes = DesktopTheme.Descendants(junction).OfType<DataGridView>().Single(grid => grid.AccessibleName == "접근로별 첨두 교통량 입력표");
        var read = typeof(RoundaboutWindow).GetMethod("ReadInput", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var column = volumes.Columns.Cast<DataGridViewColumn>().First(item => !item.ReadOnly).Index;
        var cell = volumes[column, 0];
        var kept = cell.Value;
        cell.Value = "abc";
        volumes.CurrentCell = cell;
        var refusal = "";
        try { read.Invoke(junction, null); }
        catch (System.Reflection.TargetInvocationException error) when (error.InnerException is InvalidDataException reason) { refusal = reason.Message; }
        require(refusal.Contains("0 이상의 숫자", StringComparison.Ordinal) && volumes[column, 0].ErrorText.Length > 0,
            $"회전교차로 교통량의 글자는 분석하지 않고 위치를 안내 · {refusal}");
        require(junction.ValidateChildren(), "잘못된 교통량이 있어도 다른 입력과 탭으로 이동");
        volumes[column, 0].Value = kept;
        read.Invoke(junction, null);
        require(volumes[column, 0].ErrorText.Length == 0, "교통량을 고치면 오류 표시 해제");
    }

    private static void CheckGradeColors(Control page, bool stale, Action<bool, string> require)
    {
        if (!DesktopTheme.CustomColors) return;
        var tables = DesktopTheme.Descendants(page).OfType<DataGridView>().ToArray();
        var grades = tables
            .SelectMany(grid => grid.Columns.Cast<DataGridViewColumn>()
                .Where(column => column.HeaderText == "서비스수준").Select(column => (Grid: grid, Column: column))).ToArray();
        require(grades.Length == 3, "교차로 요약·접근로별·차로별 결과의 서비스수준 열 확인");
        foreach (var (grid, column) in grades)
        {
            DataGridViewCellStyle? style = null;
            void Observe(object? sender, DataGridViewCellFormattingEventArgs e)
            {
                if (e.ColumnIndex == column.Index) style = e.CellStyle?.Clone();
            }
            grid.CellFormatting += Observe;
            try
            {
                foreach (DataGridViewRow row in grid.Rows)
                {
                    var value = row.Cells[column.Index].FormattedValue as string;
                    require(style is not null && (stale
                        ? style.BackColor == DesktopTheme.DisabledFill && style.SelectionBackColor == DesktopTheme.Divider
                        : style.BackColor == DesktopTheme.GradeColor(value)),
                        $"{grid.AccessibleName} 서비스수준 {row.Index + 1}행 {(stale ? "이전 결과 회색" : "현재 결과 등급색")}");
                }
            }
            finally { grid.CellFormatting -= Observe; }
        }
        if (!stale) return;
        foreach (var grid in tables)
        {
            Color selection = Color.Empty;
            void ObserveSelection(object? sender, DataGridViewCellFormattingEventArgs e) =>
                selection = e.CellStyle?.SelectionBackColor ?? Color.Empty;
            grid.CellFormatting += ObserveSelection;
            try
            {
                _ = grid[0, 0].FormattedValue;
                require(selection == DesktopTheme.Divider, $"{grid.AccessibleName} 이전 결과 선택 강조 회색");
            }
            finally { grid.CellFormatting -= ObserveSelection; }
        }
    }

    private static void CheckBatch(string folder, Action<bool, string> require)
    {
        var mixed = Path.Combine(folder, "roundabout-batch-input");
        Directory.CreateDirectory(mixed);
        RoundaboutFiles.Write(Path.Combine(mixed, "예제.khca26"), RoundaboutExamples.Load(1));
        RoundaboutFiles.WriteOfficial(Path.Combine(mixed, "예제.khcs"), RoundaboutExamples.Load(2));
        File.WriteAllText(Path.Combine(mixed, "입력오류.khcs"), "2026KHCS-ROUNDABOUT|v1");
        UnsignalizedFiles.Write(Path.Combine(mixed, "다른도구.khca26"), UnsignalizedExamples.Load(1));
        var invalid = RoundaboutExamples.Load(1) with { PeakHourFactor = 0 };
        RoundaboutFiles.Write(Path.Combine(mixed, "PHF오류.khca26"), invalid);
        var disabled = RoundaboutExamples.Load(1);
        disabled = disabled with { Approaches = disabled.Approaches.Select(road => road with { Bypass = RoundaboutBypass.None }).ToArray() };
        const string disabledName = "우회로끔.khca26";
        RoundaboutFiles.Write(Path.Combine(mixed, disabledName), disabled);
        var (items, output) = RoundaboutBatch.Run(mixed, RoundaboutBatch.Files(mixed));
        var failures = items.Where(item => item.Error is not null).ToArray();
        require(items.Count == 5 && failures.Length == 2 &&
            items.Where(item => item.Result is not null && Path.GetFileName(item.File) != disabledName)
                .Select(item => item.Result!.Los).Order().SequenceEqual(["C", "F"]) &&
            Directory.GetFiles(output, "*.xlsx").Length == 4 && Directory.GetFiles(output, "*.pdf").Length == 3 &&
            File.Exists(Path.Combine(output, "예제.khca26 분석지.xlsx")) &&
            File.Exists(Path.Combine(output, "예제.khcs 분석지.xlsx")),
            "혼합 폴더 두 형식 일괄 분석, 파일명 충돌 방지 및 입력 오류 분리");
        using (var cancellation = new CancellationTokenSource())
        {
            var valid = items.Where(item => item.Result is not null).Select(item => item.File).ToArray();
            var (completed, partialOutput) = RoundaboutBatch.Run(mixed, valid,
                progress: (_, _, _) => cancellation.Cancel(), cancellation: cancellation.Token);
            require(completed.Count == 1 && completed[0].Result is not null && partialOutput != output &&
                Directory.GetFiles(partialOutput, "*.xlsx").Length == 2 && Directory.GetFiles(partialOutput, "*.pdf").Length == 1 &&
                Directory.GetFiles(output, "*.xlsx").Length == 4,
                "회전교차로 일괄 분석 중단은 현재 파일의 분석지와 요약을 남기며 앞선 분석을 덮어쓰지 않음");
        }
        using var workbook = System.IO.Compression.ZipFile.OpenRead(Path.Combine(output, "일괄분석_요약.xlsx"));
        using var sheet = workbook.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var xml = XDocument.Load(sheet);
        var ns = xml.Root!.Name.Namespace;
        var rows = xml.Descendants(ns + "row").ToArray();
        foreach (var failure in failures)
        {
            var row = rows.Single(element => element.Elements().Any(cell => cell.Value == Path.GetFileName(failure.File)));
            require(row.Elements().Any(cell => ((string?)cell.Attribute("r"))?.StartsWith("G", StringComparison.Ordinal) == true &&
                cell.Value == failure.Error), "일괄 분석 요약표에 해당 파일의 실패 사유 기록");
        }
        var disabledResult = items.Single(item => Path.GetFileName(item.File) == disabledName).Result!;
        var calculationNotice = disabledResult.CalculationNotices.Single(notice => notice.Summary == "우회로 교통량 합산").Detail;
        var betaNotice = RoundaboutFiles.KhcsDisabledBypassNotice(disabled, "베타 비교를");
        var disabledRow = rows.Single(row => row.Elements().Any(cell => cell.Value == disabledName));
        require(disabledRow.Elements().Any(cell => ((string?)cell.Attribute("r"))?.StartsWith("G", StringComparison.Ordinal) == true &&
            cell.Value.Contains(calculationNotice, StringComparison.Ordinal)) &&
            disabledRow.Elements().Any(cell => ((string?)cell.Attribute("r"))?.StartsWith("H", StringComparison.Ordinal) == true &&
                cell.Value == betaNotice), "일괄 분석에 합산 안내와 별도 베타 비교 불가 사유 기록");
        var disabledReport = Path.Combine(output, Path.GetFileNameWithoutExtension(disabledName) + " 분석지");
        using var disabledWorkbook = System.IO.Compression.ZipFile.OpenRead(disabledReport + ".xlsx");
        using var disabledSheet = disabledWorkbook.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var exportedText = XDocument.Load(disabledSheet).Root!.Value;
        var sharedNotes = RoundaboutAnalysisSheet.Build(disabled, disabledResult, DateTime.Now).Blocks.OfType<SheetNote>()
            .Select(note => note.Text).ToArray();
        require(!exportedText.Contains(calculationNotice, StringComparison.Ordinal) &&
            !exportedText.Contains(betaNotice!, StringComparison.Ordinal) &&
            !sharedNotes.Contains(calculationNotice) && !sharedNotes.Contains(betaNotice!) &&
            new FileInfo(disabledReport + ".pdf").Length > 0,
            "합산 안내와 베타 비교 불가 사유는 일괄 분석 요약에 남기고 개별 분석지에서 제외");
    }

}
