using System.Globalization;
using System.Xml.Linq;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class RoundaboutScreenCheck
{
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
            CheckBatch(folder, Require);
            using var context = new AnalysisWindows();
            for (var number = 1; number <= 2; number++)
            {
                var input = RoundaboutExamples.Load(number);
                var project = Path.Combine(folder, $"example-{number}.khcm26");
                RoundaboutFiles.Write(project, input);
                context.ShowRoundabout(project);
                var workspace = (WorkspaceWindow)context.MainForm!;
                var junction = (RoundaboutWindow)workspace.ActiveAnalysis!;
                var tabs = DesktopTheme.Descendants(junction).OfType<TabControl>().First();
                log.WriteLine($"Windows DPI {workspace.DeviceDpi}");
                Require(((IAnalysisDocument)junction).DocumentName == input.Name, $"예제 {number} 문서 이름");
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
                    Require(reportCommand.Placement == ToolStripItemPlacement.Main && batchCommand.Placement == ToolStripItemPlacement.Main &&
                        toolbar.Items.IndexOf(reportCommand) < toolbar.Items.IndexOf(batchCommand),
                        $"{width}px 분석지 내보내기와 일괄 분석 표시 및 순서");
                    tabs.SelectedIndex = 0;
                    var sketch = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<RoundaboutPlan>().Single();
                    var surveyDate = DesktopTheme.Descendants(junction).OfType<SurveyDateEditor>().Single();
                    var surveyTime = DesktopTheme.Descendants(junction).OfType<ComboBox>().Single(box => box.AccessibleName == "조사시간대");
                    var dateSpace = surveyDate.Height - surveyDate.TextInput.Height;
                    var expectedDateTop = Math.Min(dateSpace, dateSpace / 2 + DesktopTheme.Px(surveyDate, 2));
                    var expectedTimeTop = (surveyTime.Parent!.Height - surveyTime.PreferredHeight) / 2 + DesktopTheme.Px(surveyTime.Parent, 2);
                    Require(Math.Abs(surveyDate.TextInput.Top - expectedDateTop) <= 1 &&
                        (!DesktopTheme.CustomColors || Math.Abs(surveyTime.Top - expectedTimeTop) <= 1),
                        $"{width}px 조사일자와 조사시간대 입력값의 세로 정렬 · 날짜 {surveyDate.TextInput.Top}/{expectedDateTop}, 시간 {surveyTime.Top}/{expectedTimeTop}");
                    surveyDate.SetDate(new DateOnly(2026, 12, 5));
                    surveyTime.Text = "09:15";
                    var originalBounds = junction.Bounds;
                    // The runner can clamp top-level windows to its desktop. Test the effective
                    // document viewport in the embedded form, including any clamped space.
                    var nominalWidth = originalBounds.Width + width - workspace.Width;
                    var nominalHeight = originalBounds.Height + 740 - workspace.Height;
                    try
                    {
                        foreach (var scale in new[] { 1d, 1.25, 1.5 })
                        {
                            var viewport = new Size((int)Math.Round(nominalWidth / scale), (int)Math.Round(nominalHeight / scale));
                            junction.Size = viewport;
                            Application.DoEvents();
                            Require(junction.Size == viewport &&
                                sketch.RectangleToScreen(sketch.ClientRectangle).Left < surveyDate.PointToScreen(Point.Empty).X,
                                $"{width}px {scale:P0} 모의 배율의 도면 왼쪽 배치 ({junction.Size}, 기대 {viewport})");
                        }
                    }
                    finally { junction.Bounds = originalBounds; }
                    Application.DoEvents();
                    workspace.SnapshotCommand("저장")!.PerformClick();
                    var saved = RoundaboutFiles.Read(project);
                    Require(saved.SurveyDate == new DateOnly(2026, 12, 5) && saved.SurveyTime == new TimeOnly(9, 15),
                        $"예제 {number} 조사일시 자체 파일 왕복");
                    var file = workspace.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "파일");
                    file.ShowDropDown();
                    Require(file.DropDownItems.OfType<ToolStripMenuItem>()
                        .Any(item => item.Text == Program.ConvertKhcsCommand), $"{width}px 파일 메뉴 KHCS 변환");
                    file.HideDropDown();
                    workspace.SnapshotCommand("분석 실행")!.PerformClick();
                    Require(tabs.SelectedTab?.Text == "분석 결과" &&
                        AnalysisPresentation.Get(junction)?.Grade == (number == 1 ? "F" : "C"),
                        $"{width}px 예제 {number} 분석 결과");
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
                Require(report!.Blocks.OfType<SheetNote>().Any(note => note.Text == RoundaboutAnalysisSheet.IterationPassNotice(baseline)),
                    $"예제 {number} 편람 충족과 잔차 종료 분석지 안내");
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
                    Math.Abs(delay - baseline.Delay) < 1e-8 &&
                    Value("C17") == "0" && Value("C23") is null,
                    $"예제 {number} Excel 범위·병합, 최종 지체 숫자, 실제 0과 미산정 빈칸");
                var print = xml.Root.Element(ns + "pageSetup");
                Require((string?)print?.Attribute("orientation") == "landscape" &&
                    (string?)print.Attribute("paperSize") == "9" &&
                    (string?)print.Attribute("fitToWidth") == "1" &&
                    xml.Root.Element(ns + "rowBreaks") is null &&
                    xml.Root.Element(ns + "headerFooter") is null,
                    $"예제 {number} Excel 가로 한 쪽 맞춤 인쇄 설정");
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
                Require(PdfSheetWriter.PageCount(report!) == (example1 ? 5 : 6) && new FileInfo(pdf).Length > 0,
                    $"예제 {number} PDF 쪽수");
                using var bitmap = new Bitmap(workspace.Width, workspace.Height);
                workspace.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(folder, $"roundabout-{number}.png"));
            }
            CheckSheetWarnings(Require);
            CheckExchangeNotice(context, folder, Require);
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
        var zero = RoundaboutAnalysisSheet.Build(empty, RoundaboutAnalysis.Calculate(empty), DateTime.Now);
        var grid = zero.Worksheet!;
        var firstTable = grid.Placed;
        require(grid.RowCount == 117 &&
            firstTable.Count(cell => cell.ColumnSpan > 1 || cell.RowSpan > 1) == 70 &&
            firstTable.Single(cell => cell.Row == 8 && cell.Column == 2).Cell.Text == "AP1" &&
            firstTable.Single(cell => cell.Row == 8 && cell.Column == 3).Cell.Text == "시청 → 역" &&
            !firstTable.Any(cell => cell.Cell.Text.StartsWith("　└ 우회로", StringComparison.Ordinal)) &&
            zero.Blocks.OfType<SheetNote>().Any(note => note.Text.StartsWith("⚠ 분석에 적용된 교통량", StringComparison.Ordinal)),
            "우회로 없는 분석지 행·병합과 접근지명, 교통량 0 안내");

        var example = RoundaboutExamples.Load(1);
        var roads = example.Approaches.ToArray();
        roads[2] = roads[2] with
        {
            Movements = roads[2].Movements.Where(move => move.Destination != 1 || move.Bypass)
                .Append(new RoundaboutMovement(1, 42, 0)).ToArray(),
        };
        example = example with { Approaches = roads };
        var split = RoundaboutAnalysisSheet.Build(example, RoundaboutAnalysis.Calculate(example), DateTime.Now);
        var placed = split.Worksheet!.Placed;
        var warning = placed.Single(cell => cell.Cell.Text.StartsWith("⚠ 접근로", StringComparison.Ordinal));
        var result = placed.Single(cell => cell.Cell.Text == "결과");
        require(warning.Row + 2 == result.Row &&
            warning.Cell.Text.Contains("회전부 42대/시", StringComparison.Ordinal) &&
            split.Blocks.OfType<SheetNote>().Any(note => note.Text == warning.Cell.Text),
            "우회로·회전부 동일 진출의 경고 위치와 PDF 공통 표시");
    }

    private static void CheckExchangeNotice(AnalysisWindows context, string folder, Action<bool, string> require)
    {
        var input = RoundaboutExamples.Load(2);
        var approaches = input.Approaches.ToArray();
        var lanes = (approaches[0].Lanes ?? RoundaboutFiles.DefaultLanes(0, approaches.Length, approaches[0])).ToArray();
        lanes[0] = lanes[0] with { Width = 3.25 };
        lanes[1] = lanes[1] with { Width = 3.55 };
        approaches[0] = approaches[0] with { Lanes = lanes, Operation = RoundaboutApproachOperation.EntryOnly };
        input = input with { Approaches = approaches };
        var file = Path.Combine(folder, "exchange-notices.khcm26");
        RoundaboutFiles.Write(file, input);
        context.ShowRoundabout(file);
        var workspace = (WorkspaceWindow)context.MainForm!;
        var junction = (RoundaboutWindow)workspace.ActiveAnalysis!;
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

        var shortcut = typeof(RoundaboutWindow).GetMethod("ProcessCmdKey",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        require(shortcut.Invoke(junction, [default(Message), Keys.F5]) is true, "F5로 회전교차로 분석 실행");
        var noticeLabel = DesktopTheme.Descendants(junction).OfType<Label>()
            .SingleOrDefault(label => label.Text == RoundaboutAnalysisSheet.KhcsOperationNotice);
        var sheet = ((IAnalysisSheetSource)junction).BuildAnalysisSheet();
        require(noticeLabel is { Visible: true } &&
            sheet.Blocks.OfType<SheetNote>().Any(note => note.Text == RoundaboutAnalysisSheet.KhcsOperationNotice),
            "진입·진출 전용의 KHCS 적용 범위 안내와 분석지 주석");
    }

    private static void CheckBatch(string folder, Action<bool, string> require)
    {
        var mixed = Path.Combine(folder, "roundabout-batch-input");
        Directory.CreateDirectory(mixed);
        RoundaboutFiles.Write(Path.Combine(mixed, "예제.khcm26"), RoundaboutExamples.Load(1));
        RoundaboutFiles.WriteOfficial(Path.Combine(mixed, "예제.khcs"), RoundaboutExamples.Load(2));
        File.WriteAllText(Path.Combine(mixed, "입력오류.khcs"), "2026KHCS-ROUNDABOUT|v1");
        UnsignalizedFiles.Write(Path.Combine(mixed, "다른도구.khcm26"), UnsignalizedExamples.Load(1));
        var invalid = RoundaboutExamples.Load(1) with { PeakHourFactor = 0 };
        RoundaboutFiles.Write(Path.Combine(mixed, "PHF오류.khcm26"), invalid);
        var (items, output) = RoundaboutBatch.Run(mixed, RoundaboutBatch.Files(mixed));
        var failures = items.Where(item => item.Error is not null).ToArray();
        require(items.Count == 4 && failures.Length == 2 &&
            items.Where(item => item.Result is not null).Select(item => item.Result!.Los).Order().SequenceEqual(["C", "F"]) &&
            Directory.GetFiles(output, "*.xlsx").Length == 3 && Directory.GetFiles(output, "*.pdf").Length == 2 &&
            File.Exists(Path.Combine(output, "예제.khcm26 분석지.xlsx")) &&
            File.Exists(Path.Combine(output, "예제.khcs 분석지.xlsx")),
            "혼합 폴더 두 형식 일괄 분석, 파일명 충돌 방지 및 입력 오류 분리");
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
    }

}
