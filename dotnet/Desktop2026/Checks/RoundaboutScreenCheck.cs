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
                var report = workspace.AnalyzeForExport(junction);
                Require(report?.Blocks.OfType<SheetResult>().Any() == true, $"예제 {number} 분석지 자동 계산");
                var xlsx = Path.Combine(folder, $"roundabout-example-{number}.xlsx");
                var pdf = Path.Combine(folder, $"roundabout-example-{number}.pdf");
                AnalysisSheetExport.Write(report!, xlsx);
                AnalysisSheetExport.Write(report!, pdf);
                using var workbook = System.IO.Compression.ZipFile.OpenRead(xlsx);
                Require(workbook.GetEntry("xl/worksheets/sheet1.xml") is not null && new FileInfo(pdf).Length > 0,
                    $"예제 {number} 분석지 Excel·PDF 생성");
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
