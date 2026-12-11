using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class RoundaboutBatch
{
    internal static IReadOnlyList<string> Files(string folder) => AnalysisBatch.Files(folder, RoundaboutFiles.IsRoundabout);

    internal static (IReadOnlyList<AnalysisBatch.Item<RoundaboutInput, RoundaboutResult>> Items, string Output) Run(
        string folder, IReadOnlyList<string> files, Action<int, int, string>? progress = null, CancellationToken cancellation = default) =>
        AnalysisBatch.Run(folder, files, RoundaboutFiles.Read, RoundaboutAnalysis.Calculate,
            (input, result) => RoundaboutAnalysisSheet.Build(input, result, DateTime.Now), Summary,
            progress: progress, cancellation: cancellation);

    private static AnalysisSheet Summary(string folder,
        IReadOnlyList<AnalysisBatch.Item<RoundaboutInput, RoundaboutResult>> items)
    {
        var betaNotices = items.Select(item => item.Input is { } input
            ? RoundaboutFiles.KhcsDisabledBypassNotice(input, "베타 비교를") : null).ToArray();
        var showBetaColumn = betaNotices.Any(notice => notice is not null);
        List<IReadOnlyList<SheetCell>> rows =
        [
            ["파일", "교차로", "회전교차로 유형", "교통량 (대/시)", "평균제어지체 (초/대)", "서비스수준", "비고"],
        ];
        if (showBetaColumn) rows[0] = [..rows[0], "KHCS 베타 비교"];
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var file = Path.GetFileName(item.File);
            if (item.Result is not { } result || item.Input is not { } input)
            {
                rows.Add([file, "", "", new(null), new(null), "", new(item.Error ?? "분석 실패") { FitText = true }]);
            }
            else
            {
                var type = input.Form switch { RoundaboutForm.Mini => "소형", RoundaboutForm.OneLane => "1차로형", _ => "2차로형" };
                rows.Add([file, input.Name, type, new(result.Volume, Format: "0"), new(result.Delay, Format: "0.00"),
                    RoundaboutAnalysis.LosText(result), new(string.Join(Environment.NewLine,
                        result.CalculationNotices.Select(notice => notice.Detail))) { FitText = true }]);
            }
            if (showBetaColumn) rows[^1] = [..rows[^1], new(betaNotices[i] ?? "") { FitText = true }];
        }
        return new("회전교차로 일괄 분석 요약", $"2026 도로용량편람 제11장 · {folder}", [new SheetTable(rows, 1)])
        {
            FitNotes = true,
            ColumnWidths = showBetaColumn ? [24, 22, 15, 15, 20, 13, 58, 58] : [24, 22, 15, 15, 20, 13, 58],
        };
    }
}
