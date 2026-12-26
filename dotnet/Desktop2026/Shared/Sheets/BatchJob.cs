using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class BatchJob
{
    private static readonly Dictionary<ToolStripItem, CancellationTokenSource> Jobs = new();

    internal static bool Cancel(ToolStripItem command, Action<string> status)
    {
        if (!Jobs.TryGetValue(command, out var cancellation)) return false;
        cancellation.Cancel();
        status("일괄 분석 중단 요청 · 현재 파일을 마치는 중");
        return true;
    }

    internal static async Task<(IReadOnlyList<AnalysisBatch.Item<TInput, TResult>> Items, string Output, int Total)?>
        Run<TInput, TResult>(Form owner, ToolStripItem command, string folder, string emptyMessage,
            Func<string, IReadOnlyList<string>> find,
            Func<string, IReadOnlyList<string>, Action<int, int, string>, CancellationToken,
                (IReadOnlyList<AnalysisBatch.Item<TInput, TResult>> Items, string Output)> run, Action<string> status)
        where TInput : class where TResult : class
    {
        var caption = command.Text;
        var hint = command.ToolTipText;
        using var cancellation = new CancellationTokenSource();
        Jobs.Add(command, cancellation);
        owner.Disposed += CancelOnClose;
        command.Text = "일괄 분석 중단";
        command.ToolTipText = "현재 파일을 마친 뒤 일괄 분석을 중단합니다.";
        using var activity = new ToolbarActivity(command);
        try
        {
            status("일괄 분석 · 파일을 찾는 중");
            var (files, excluded) = await Task.Run(() =>
            {
                if (owner is HighwayWindow)
                {
                    var all = find(folder);
                    var basic = all.Where(path => !FreewaySectionProject.IsTable(path)).ToList();
                    return ((IReadOnlyList<string>)basic, all.Count - basic.Count);
                }
                if (owner is not MultilaneWindow) return (find(folder), 0);
                var tables = AnalysisBatch.Files(folder, path => HighwayFiles.IsProjectPath(path) &&
                    FacilityProject.IsFacility(path, SectionProject.Facility));
                return (find(folder), tables.Count);
            });
            if (owner.IsDisposed) return null;
            if (cancellation.IsCancellationRequested)
            {
                status("일괄 분석 중단");
                return null;
            }
            if (excluded > 0)
                AppMessage.Show(owner, $"{(owner is HighwayWindow ? "고속도로 기본구간" : "다차로도로")} 분석표 {excluded}개는 여러 구간을 담고 있어 일괄 분석에서 제외했습니다.",
                    "일괄 분석", MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (files.Count == 0)
            {
                if (excluded > 0) { status($"일괄 분석 · 분석표 {excluded}개 제외"); return null; }
                status("일괄 분석 · 분석할 파일 없음");
                AppMessage.Show(owner, emptyMessage, "일괄 분석", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }
            IProgress<(int Index, int Count, string File)> progress = new Progress<(int Index, int Count, string File)>(current =>
            {
                if (!owner.IsDisposed && !cancellation.IsCancellationRequested &&
                    Jobs.GetValueOrDefault(command) == cancellation)
                    status($"일괄 분석 {current.Index}/{current.Count} · {current.File}");
            });
            var (items, output) = await Task.Run(() => run(folder, files, (i, n, file) => progress.Report((i, n, file)), cancellation.Token));
            return owner.IsDisposed ? null : (items, output, files.Count);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or System.Text.Json.JsonException)
        {
            if (!owner.IsDisposed) AppMessage.Show(owner, error.Message, "일괄 분석", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return null;
        }
        finally
        {
            owner.Disposed -= CancelOnClose;
            Jobs.Remove(command);
            if (!command.IsDisposed)
            {
                command.Text = caption;
                command.ToolTipText = hint;
            }
        }

        void CancelOnClose(object? sender, EventArgs args) => cancellation.Cancel();
    }

    internal static string ProgressSummary(int processed, int total) =>
        processed == total ? $"{processed}개 파일을 분석했습니다." :
        $"일괄 분석을 중단했습니다. 전체 {total}개 중 {processed}개를 처리했습니다.";
}
