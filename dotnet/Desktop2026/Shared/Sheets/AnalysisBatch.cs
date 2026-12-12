namespace Khcm.Desktop;

internal static class AnalysisBatch
{
    private static readonly object OutputSelection = new();

    internal sealed record Item<TInput, TResult>(string File, TInput? Input, TResult? Result, string? Error, bool PdfFallback = false)
        where TInput : class where TResult : class;

    internal static IReadOnlyList<string> Files(string folder, Func<string, bool> matches) => Directory.EnumerateFiles(folder)
        .Where(path => Path.GetExtension(path).ToLowerInvariant() is ".khca26" or ".khcm26" or ".khcs")
        .Where(path =>
        {
            try { return matches(path); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { return false; }
        })
        .Order(StringComparer.CurrentCulture).ToArray();

    internal static (IReadOnlyList<Item<TInput, TResult>> Items, string Output) Run<TInput, TResult>(
        string folder, IReadOnlyList<string> files, Func<string, TInput> read, Func<TInput, TResult> calculate,
        Func<TInput, TResult, AnalysisSheet> report, Func<string, IReadOnlyList<Item<TInput, TResult>>, AnalysisSheet> summary,
        string? output = null, bool pdf = true, Action<int, int, string>? progress = null, CancellationToken cancellation = default)
        where TInput : class where TResult : class
    {
        output ??= CreateDefaultOutput(folder);
        Directory.CreateDirectory(output);
        var items = new List<Item<TInput, TResult>>();
        var stems = files.ToLookup(file => Path.GetFileNameWithoutExtension(file), StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < files.Count; i++)
        {
            // Finish the current file and summarize the completed files when the user requests cancellation.
            if (cancellation.IsCancellationRequested) break;
            var file = files[i];
            progress?.Invoke(i + 1, files.Count, Path.GetFileName(file));
            try
            {
                var input = read(file);
                var result = calculate(input);
                var sheet = report(input, result);
                var name = Path.GetFileNameWithoutExtension(file);
                if (stems[name].Count() > 1) name = Path.GetFileName(file);
                var workbook = Path.Combine(output, name + " 분석지.xlsx");
                AnalysisSheetExport.WriteCompletedSheet(sheet, workbook, CancellationToken.None);
                var fallback = false;
                if (pdf)
                {
                    var destination = Path.ChangeExtension(workbook, ".pdf");
                    try
                    {
                        fallback = AnalysisSheetExport.WriteCompletedSheet(sheet, destination, cancellation, workbook) is not null;
                    }
                    catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
                    {
                        // Preserve the current file when stopping a batch, without waiting for Excel.
                        AnalysisSheetExport.Write(sheet, destination);
                        fallback = true;
                    }
                }
                items.Add(new(file, input, result, null, fallback));
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or
                ArgumentException or InvalidOperationException or System.Text.Json.JsonException or NotSupportedException)
            {
                items.Add(new(file, null, null, error.Message));
            }
        }
        XlsxSheetWriter.Write(summary(folder, items), Path.Combine(output, "일괄분석_요약.xlsx"));
        return (items, output);
    }

    private static string CreateDefaultOutput(string folder)
    {
        var prefix = Path.Combine(folder, $"일괄분석_{DateTime.Now:yyyyMMdd_HHmm}");
        lock (OutputSelection)
        {
            var output = prefix;
            for (var suffix = 2; Path.Exists(output); suffix++)
                output = $"{prefix}-{suffix}";
            Directory.CreateDirectory(output);
            return output;
        }
    }
}
