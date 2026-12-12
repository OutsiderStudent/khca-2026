namespace Khcm.Desktop;

internal static class AnalysisBatchCommand
{
    internal static async Task Run<TInput, TResult>(
        Form owner, ToolStripItem command, string tool, string? currentFile, Func<string, IReadOnlyList<string>> find,
        Func<string, IReadOnlyList<string>, Action<int, int, string>, CancellationToken,
            (IReadOnlyList<AnalysisBatch.Item<TInput, TResult>> Items, string Output)> run,
        Action<string> status, Action<IReadOnlyList<AnalysisBatch.Item<TInput, TResult>>> publish)
        where TInput : class where TResult : class
    {
        if (BatchJob.Cancel(command, status)) return;

        using var dialog = new FolderBrowserDialog
        {
            Description = $"분석할 {tool} 파일이 있는 폴더",
            UseDescriptionForTitle = true,
        };
        if (currentFile is not null && Path.GetDirectoryName(currentFile) is { } directory)
            dialog.InitialDirectory = directory;
        if (dialog.ShowDialog(owner) != DialogResult.OK) return;

        if (await BatchJob.Run(owner, command, dialog.SelectedPath, $"이 폴더에 {tool} 파일이 없습니다.",
            find, run, status) is not { } completed) return;
        var (items, output, total) = completed;

        try
        {
            var finished = items.Count == total;
            var failed = items.Where(item => item.Error is not null).ToArray();
            publish(items);
            status($"일괄 분석 {(finished ? "완료" : "중단")} · {items.Count - failed.Length}/{total}");
            var message = finished && failed.Length > 0
                ? $"{items.Count}개 파일 중 {items.Count - failed.Length}개를 분석했습니다."
                : BatchJob.ProgressSummary(items.Count, total);
            message += $"\n결과: {output}";
            if (items.Any(item => item.PdfFallback))
                message += $"\n{AnalysisSheetExport.PdfFallbackNotice}";
            if (failed.Length > 0)
                message += $"\n\n분석하지 못한 파일 {failed.Length}개:\n" +
                    string.Join("\n", failed.Take(8).Select(item => $"· {Path.GetFileName(item.File)}: {item.Error}"));
            if (AppMessage.Show(owner, message + "\n\n결과 폴더를 열까요?", "일괄 분석", MessageBoxButtons.YesNo,
                    failed.Length > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information) == DialogResult.Yes)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(output) { UseShellExecute = true });
        }
        catch (Exception error) when (error is IOException or System.ComponentModel.Win32Exception)
        {
            if (!owner.IsDisposed)
                AppMessage.Show(owner, error.Message, "일괄 분석", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
