using Khcm.Edition2026;

namespace Khcm.Desktop;

// 일괄 분석 (user request 2026-12-01): every signal file in a folder (.khcm26, .khcs) analysed in one go, without opening
// each. Writes a summary workbook (one row per file and approach) and, per file, its 분석지 (xlsx·pdf) to an output folder
// beside the inputs. Survey data stays on the computer. Also run as KHCA-2026.exe --batch-signal <folder> [output].
internal static class SignalBatch
{
    internal static IReadOnlyList<string> Files(string folder) => AnalysisBatch.Files(folder, SignalFiles.IsSignal);

    internal static (IReadOnlyList<AnalysisBatch.Item<SignalInput, SignalResult>> Items, string Output) Run(
        string folder, string? output = null, bool pdf = true, Action<int, int, string>? progress = null,
        IReadOnlyList<string>? files = null, CancellationToken cancellation = default) =>
        AnalysisBatch.Run(folder, files ?? Files(folder), SignalFiles.ReadForAnalysis, SignalAnalysis.Calculate,
            (input, result) => SignalAnalysisSheet.Build(input, result), Summary, output, pdf, progress, cancellation);

    private static AnalysisSheet Summary(string folder, IReadOnlyList<AnalysisBatch.Item<SignalInput, SignalResult>> items)
    {
        static SheetCell N(double? value, string format = "0.0") => value is double n && double.IsFinite(n)
            ? new SheetCell(format == "0" ? Math.Round(n) : Math.Floor(Math.Round(n * 10, 9)) / 10, Format: format) : "—";
        var intersection = new List<IReadOnlyList<SheetCell>>
        {
            new List<SheetCell> { "파일", "교차로", "주기 (초)", "교통량 (대/시)", "승용차환산 교통량 (승용차/시)", "평균접근지체 (초/대)", "서비스수준", "비고" },
        };
        var approaches = new List<IReadOnlyList<SheetCell>>
        {
            new List<SheetCell> { "파일", "접근로", "교통량 (대/시)", "승용차환산 교통량 (승용차/시)", "용량 (승용차/시)", "평균접근지체 (초/대)", "서비스수준" },
        };
        foreach (var item in items)
        {
            var file = Path.GetFileNameWithoutExtension(item.File);
            if (item.Result is not { } result || item.Input is not { } input)
            {
                intersection.Add([file, "", "", "", "", "", "", item.Error ?? "분석 실패"]);
                continue;
            }
            intersection.Add([file, input.Name, N(result.Cycle), N(result.Volume, "0"), N(result.Approaches.Sum(a => a.Demand)),
                ResultNumber.Format(result.Delay, 1, ResultMeasure.LowerInclusive), result.Los ?? "—", string.Join(" · ", new[]
                {
                    result.LeftRightLanes.Count > 0 ? "편람 확장 적용 포함" : null,
                    SignalCrosswalk.Shortfalls(input).Count is var shortfalls and > 0 ? $"보행시간 부족 {shortfalls}곳" : null,
                }.OfType<string>())]);
            foreach (var approach in result.Approaches.OrderBy(a => Array.IndexOf(SignalWindow.ApproachOrder.ToArray(), a.Direction) is var i and >= 0 ? i : 99))
                approaches.Add([file, SignalWindow.ApproachLabel(approach), N(approach.Volume, "0"), N(approach.Demand), N(approach.Capacity),
                    ResultNumber.Format(approach.Delay, 1, ResultMeasure.LowerInclusive), approach.Los ?? "—"]);
        }
        var failed = items.Count(item => item.Error is not null);
        return new AnalysisSheet("신호교차로 일괄 분석 요약",
            $"2026 도로용량편람 제8장 신호교차로  ·  {Program.ProductName}  ·  {folder}  ·  {items.Count}개 파일{(failed > 0 ? $" (실패 {failed})" : "")}  ·  출력 {DateTime.Now:yyyy-MM-dd HH:mm}",
            [
                new SheetHeading("교차로별 결과", 0), new SheetTable(intersection, 1),
                new SheetHeading("접근로별 결과", 0), new SheetTable(approaches, 1),
                new SheetNote("각 파일의 분석 과정은 같은 폴더의 ‘파일명 분석지’에 있습니다. 결과는 분석 결과 탭과 같은 서비스수준 표시 규칙을 적용합니다."),
            ]);
    }

    // KHCA-2026.exe --batch-signal <folder> [output]: writes the outputs and batch-log.txt; exit code 1 if any file failed.
    internal static int RunCommand(string folder, string? output)
    {
        var (items, written) = Run(folder, output);
        var lines = items.Select(item => item.Error is null
            ? $"완료\t{Path.GetFileName(item.File)}\t{ResultNumber.Format(item.Result!.Delay, 1, ResultMeasure.LowerInclusive, grouped: false)}\t{item.Result.Los}"
            : $"실패\t{Path.GetFileName(item.File)}\t{item.Error}");
        File.WriteAllLines(Path.Combine(written, "batch-log.txt"), lines.Prepend($"출력 폴더\t{written}"));
        return items.Any(item => item.Error is not null) ? 1 : 0;
    }
}
