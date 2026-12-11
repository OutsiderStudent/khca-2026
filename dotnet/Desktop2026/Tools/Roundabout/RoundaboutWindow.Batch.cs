using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private Task RunBatch(ToolStripItem command) => AnalysisBatchCommand.Run<RoundaboutInput, RoundaboutResult>(
        this, command, "회전교차로", path, RoundaboutBatch.Files,
        (folder, files, progress, cancellation) => RoundaboutBatch.Run(folder, files, progress, cancellation),
        text => status.Text = text,
        items => (Parent?.FindForm() as WorkspaceWindow)?.SetBatchResults(this,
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
            })));
}
