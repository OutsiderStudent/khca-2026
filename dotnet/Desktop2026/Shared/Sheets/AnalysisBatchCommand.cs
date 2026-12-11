namespace Khcm.Desktop;

internal static class AnalysisBatchCommand
{
    private static readonly Dictionary<ToolStripItem, CancellationTokenSource> Active = new();

    internal static async Task Run<TInput, TResult>(
        Form owner, ToolStripItem command, string tool, string? currentFile, Func<string, IReadOnlyList<string>> find,
        Func<string, IReadOnlyList<string>, Action<int, int, string>, CancellationToken,
            (IReadOnlyList<AnalysisBatch.Item<TInput, TResult>> Items, string Output)> run,
        Action<string> status, Action<IReadOnlyList<AnalysisBatch.Item<TInput, TResult>>> publish)
        where TInput : class where TResult : class
    {
        if (Active.TryGetValue(command, out var pending))
        {
            pending.Cancel();
            status("일괄 분석 중단 요청 · 현재 파일을 마치는 중");
            return;
        }

        using var dialog = new FolderBrowserDialog
        {
            Description = $"분석할 {tool} 파일이 있는 폴더",
            UseDescriptionForTitle = true,
        };
        if (currentFile is not null && Path.GetDirectoryName(currentFile) is { } directory)
            dialog.InitialDirectory = directory;
        if (dialog.ShowDialog(owner) != DialogResult.OK) return;

        var folder = dialog.SelectedPath;
        var caption = command.Text;
        var hint = command.ToolTipText;
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        Active.Add(command, cancellation);
        owner.Disposed += CancelOnClose;
        command.Text = "일괄 분석 중단";
        command.ToolTipText = "현재 파일을 마친 뒤 일괄 분석을 중단합니다.";

        try
        {
            status("일괄 분석 · 파일을 찾는 중");
            var files = await Task.Run(() => find(folder));
            if (owner.IsDisposed || token.IsCancellationRequested)
            {
                if (!owner.IsDisposed) status("일괄 분석 중단");
                return;
            }
            if (files.Count == 0)
            {
                status("일괄 분석 · 분석할 파일 없음");
                AppMessage.Show(owner, $"이 폴더에 {tool} 파일이 없습니다.", "일괄 분석",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            IProgress<(int, int, string)> progress = new Progress<(int Index, int Total, string File)>(step =>
            {
                if (!owner.IsDisposed && Active.GetValueOrDefault(command) == cancellation && !token.IsCancellationRequested)
                    status($"일괄 분석 {step.Index}/{step.Total} · {step.File}");
            });
            var (items, output) = await Task.Run(() => run(folder, files,
                (i, total, file) => progress.Report((i, total, file)), token));
            if (owner.IsDisposed) return;
            var finished = items.Count == files.Count;
            var failed = items.Where(item => item.Error is not null).ToArray();
            publish(items);
            status($"일괄 분석 {(finished ? "완료" : "중단")} · {items.Count - failed.Length}/{files.Count}");
            var message = finished ? $"{items.Count}개 파일 중 {items.Count - failed.Length}개를 분석했습니다."
                : $"일괄 분석을 중단했습니다. 전체 {files.Count}개 중 {items.Count}개를 처리했습니다.";
            message += $"\n결과: {output}";
            if (failed.Length > 0)
                message += $"\n\n분석하지 못한 파일 {failed.Length}개:\n" +
                    string.Join("\n", failed.Take(8).Select(item => $"· {Path.GetFileName(item.File)}: {item.Error}"));
            if (AppMessage.Show(owner, message + "\n\n결과 폴더를 열까요?", "일괄 분석", MessageBoxButtons.YesNo,
                    failed.Length > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information) == DialogResult.Yes)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(output) { UseShellExecute = true });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException
            or System.ComponentModel.Win32Exception or System.Text.Json.JsonException)
        {
            if (!owner.IsDisposed)
                AppMessage.Show(owner, error.Message, "일괄 분석", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            owner.Disposed -= CancelOnClose;
            Active.Remove(command);
            if (!command.IsDisposed)
            {
                command.Text = caption;
                command.ToolTipText = hint;
            }
        }

        void CancelOnClose(object? sender, EventArgs args) => cancellation.Cancel();
    }
}
