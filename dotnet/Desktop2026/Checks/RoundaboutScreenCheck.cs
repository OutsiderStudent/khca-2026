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
                        "분석 실행", Program.ConvertKhcsCommand, "분석지 내보내기" })
                        Require(workspace.SnapshotCommand(caption) is { Enabled: true }, $"{width}px {caption} 명령");
                    tabs.SelectedIndex = 0;
                    var sketch = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<RoundaboutPlan>().Single();
                    var surveyDate = DesktopTheme.Descendants(junction).OfType<SurveyDateEditor>().Single();
                    var surveyTime = DesktopTheme.Descendants(junction).OfType<ComboBox>().Single(box => box.AccessibleName == "조사시간대");
                    surveyDate.SetDate(new DateOnly(2026, 12, 5));
                    surveyTime.Text = "09:15";
                    foreach (var scale in new[] { 1d, 1.25, 1.5 })
                    {
                        // Shrink the logical viewport to exercise the space available after DPI scaling.
                        workspace.Size = new Size((int)Math.Round(width / scale), (int)Math.Round(740 / scale));
                        Application.DoEvents();
                        Require(sketch.RectangleToScreen(sketch.ClientRectangle).Left < surveyDate.PointToScreen(Point.Empty).X,
                            $"{width}px {scale:P0} 모의 배율의 도면 왼쪽 배치");
                    }
                    workspace.Size = new Size(width, 740);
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
                var report = workspace.AnalyzeForExport(junction);
                Require(report?.Blocks.OfType<SheetResult>().Any() == true, $"예제 {number} 분석지 자동 계산");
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
                if (example1)
                    Require(Value("E62") is not null && Value("F62") is null,
                        "예제 1 우회 교통류율의 실제 접근로 열");
                Require(PdfSheetWriter.PageCount(report!) == (example1 ? 5 : 6) && new FileInfo(pdf).Length > 0,
                    $"예제 {number} PDF 쪽수");
                using var bitmap = new Bitmap(workspace.Width, workspace.Height);
                workspace.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(folder, $"roundabout-{number}.png"));
            }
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
}
