using Khcm.Edition2026;
namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private async void RunBatch(ToolStripItem command)
    {
        if (BatchJob.Cancel(command, message => status.Text = message)) return;
        using var dialog = new FolderBrowserDialog
        {
            Description = "분석할 회전교차로 파일(.khca26, .khcm26, .khcs)이 있는 폴더",
            UseDescriptionForTitle = true,
        };
        if (path is { } current && Path.GetDirectoryName(current) is { } directory) dialog.InitialDirectory = directory;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        if (await BatchJob.Run(this, command, dialog.SelectedPath,
            "이 폴더에 회전교차로 파일(.khca26, .khcm26, .khcs)이 없습니다.", RoundaboutBatch.Files,
            (folder, files, progress, token) => RoundaboutBatch.Run(folder, files, progress, token),
            message => status.Text = message) is not { } completed) return;
        var (items, resultFolder, total) = completed;
        var failures = items.Where(item => item.Error is not null).ToArray();
        (Parent?.FindForm() as WorkspaceWindow)?.SetBatchResults(this,
            items.Where(item => item.Result is not null && item.Input is not null).Select(item =>
            {
                var result = item.Result!;
                var title = string.IsNullOrWhiteSpace(item.Input!.Name)
                    ? Path.GetFileNameWithoutExtension(item.File) : item.Input.Name;
                return (item.File, title, (string?)RoundaboutAnalysis.LosText(result), new[]
                {
                    ("교통량 (대/시)", Show(result.Volume)),
                    ("평균제어지체 (초/대)", Delay(result.Delay)),
                });
            }));
        status.Text = $"일괄 분석 {(items.Count == total ? "완료" : "중단")} · {items.Count - failures.Length}/{total}";
        var message = (items.Count == total ? $"{total}개 파일 중 {total - failures.Length}개를 분석했습니다." :
            BatchJob.ProgressSummary(items.Count, total)) + $"\n결과: {resultFolder}";
        if (failures.Length > 0)
            message += $"\n\n분석하지 못한 파일 {failures.Length}개:\n" +
                string.Join("\n", failures.Take(8).Select(item => $"· {Path.GetFileName(item.File)}: {item.Error}"));
        if (AppMessage.Show(this, message + "\n\n결과 폴더를 열까요?", "일괄 분석", MessageBoxButtons.YesNo,
                failures.Length > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information) == DialogResult.Yes)
            Guard(() => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(resultFolder) { UseShellExecute = true }));
    }
}
