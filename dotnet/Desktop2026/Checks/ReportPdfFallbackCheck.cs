namespace Khcm.Desktop;

internal static class ReportPdfFallbackCheck
{
    internal static int Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var log = File.CreateText(Path.Combine(folder, "log.txt"));
        var sheet = new AnalysisSheet("분석지 검증", "", [new SheetNote("PDF 저장 검증")]);
        var path = Path.Combine(folder, "report.pdf");
        var notice = AnalysisSheetExport.WriteCompletedSheet(sheet, path, CancellationToken.None);
        if (notice != "Excel이 없어 프로그램 PDF로 저장했습니다. 양식이 Excel 분석지와 다를 수 있습니다." ||
            !File.ReadAllBytes(path).AsSpan().StartsWith("%PDF-"u8))
        {
            log.WriteLine("Excel 없는 환경에서 자체 PDF 또는 저장 완료 안내를 확인하지 못했습니다.");
            return 1;
        }
        var original = File.ReadAllBytes(path);
        try
        {
            AnalysisSheetExport.WriteCompletedSheet(sheet, path, new CancellationToken(canceled: true));
            log.WriteLine("취소한 내보내기가 계속되었습니다.");
            return 1;
        }
        catch (OperationCanceledException)
        {
            if (!original.AsSpan().SequenceEqual(File.ReadAllBytes(path)) ||
                Directory.EnumerateFiles(folder, ".khca-*").Any())
            {
                log.WriteLine("취소한 내보내기가 PDF 또는 임시 파일을 남겼습니다.");
                return 1;
            }
        }
        log.WriteLine("통과: 자체 PDF 저장, 완료 안내, 취소 후 기존 PDF 보존");
        return 0;
    }
}
