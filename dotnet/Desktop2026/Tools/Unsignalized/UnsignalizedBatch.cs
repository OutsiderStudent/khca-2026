using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class UnsignalizedBatch
{
    internal static IReadOnlyList<string> Files(string folder) => AnalysisBatch.Files(folder, UnsignalizedFiles.IsUnsignalized);

    internal static (IReadOnlyList<AnalysisBatch.Item<UnsignalizedInput, UnsignalizedResult>> Items, string Output) Run(
        string folder, string? output = null, Action<int, int, string>? progress = null,
        IReadOnlyList<string>? files = null, CancellationToken cancellation = default) =>
        AnalysisBatch.Run(folder, files ?? Files(folder), UnsignalizedFiles.Read, UnsignalizedAnalysis.Calculate,
            (input, result) => UnsignalizedAnalysisSheet.Build(input, result, DateTime.Now), Summary, output,
            progress: progress, cancellation: cancellation);

    private static AnalysisSheet Summary(string folder, IReadOnlyList<AnalysisBatch.Item<UnsignalizedInput, UnsignalizedResult>> items)
    {
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            new SheetCell[] { "파일", "교차로", "운영 유형", "교통량 (대/시)", "보정교통량 (pcph)",
                "평균운영지체 d (초/대)", "상충횟수 (회/시)", "서비스수준", "비고" },
        };
        foreach (var item in items)
        {
            var file = Path.GetFileName(item.File);
            if (item.Result is not { } result || item.Input is not { } input)
            {
                rows.Add([file, "", "", "", "", "", "", "", item.Error ?? "분석 실패"]);
                continue;
            }
            var stop = input.Control == ControlType.TwoWayStop;
            rows.Add([file, input.Name, stop ? "양방향정지" : "무통제", new SheetCell((double)result.Observed, Format: "0"),
                new SheetCell(result.Adjusted), result.WorstDelay is double delay && double.IsFinite(delay)
                    ? new SheetCell(delay) : stop && result.Grade == "F" ? "산정 불가" : new SheetCell(null),
                new SheetCell(result.Conflicts), result.Grade ?? "", ""]);
        }
        return new("비신호교차로 일괄 분석 요약", $"2026 도로용량편람 제10장 · {folder}",
            [new SheetTable(rows, 1)]);
    }
}
