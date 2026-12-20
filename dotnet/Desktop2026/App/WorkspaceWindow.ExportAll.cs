namespace Khcm.Desktop;

internal sealed partial class WorkspaceWindow
{
    private CancellationTokenSource? exportingAll;

    internal List<(string Name, AnalysisSheet Sheet)> PrepareAllSheets(IEnumerable<Form> tabs, List<string> failures)
    {
        var sheets = new List<(string, AnalysisSheet)>();
        foreach (var form in tabs.ToArray())
        {
            var name = $"{ToolTitle(form.GetType())} - {TabTitle(form)}";
            try
            {
                if (AnalyzeForExport(form, quiet: true) is { } sheet)
                {
                    sheets.Add((name, sheet));
                    continue;
                }
            }
            catch (InvalidDataException error)
            {
                failures.Add($"{name} — {error.Message}");
                continue;
            }
            catch (Exception error) { UnhandledErrors.WriteAppError(error); }
            failures.Add(name);
        }
        return sheets;
    }

    private async Task ExportAllAsync()
    {
        if (exportingAll != null)
        {
            exportingAll.Cancel();
            return;
        }
        using var dialog = SaveLocation.CreateDialog(AnalysisSheetExport.Filter, "xlsx", "분석지");
        dialog.Title = "모두 내보내기 · 파일 이름 뒤에 도구와 탭 이름을 붙입니다";
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        using var stop = new CancellationTokenSource();
        exportingAll = stop;
        sidebar.ExportingAll = true;
        var failures = new List<string>();
        var count = 0;
        string? notice = null;
        try
        {
            var sheets = PrepareAllSheets(documents.Values.SelectMany(list => list), failures);
            var prefix = Path.Combine(Path.GetDirectoryName(dialog.FileName)!, Path.GetFileNameWithoutExtension(dialog.FileName));
            var extension = Path.GetExtension(dialog.FileName);
            foreach (var (name, sheet) in sheets)
            {
                if (stop.IsCancellationRequested || IsDisposed) break;
                try
                {
                    var safe = string.Join("_", name.Split(Path.GetInvalidFileNameChars())).TrimEnd(' ', '.');
                    var stem = $"{prefix} - {safe}";
                    var path = stem + extension;
                    for (var i = 2; File.Exists(path) || File.Exists(AnalysisSheetExport.SupplementPath(path)); i++)
                        path = $"{stem} ({i}){extension}";
                    var fallback = await Task.Run(() => AnalysisSheetExport.WriteCompletedSheet(sheet, path, stop.Token), stop.Token);
                    notice ??= fallback;
                    count++;
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested) { break; }
                catch (Exception error)
                {
                    UnhandledErrors.WriteAppError(error);
                    failures.Add(name);
                }
            }
            if (count > 0) SaveLocation.RememberFile(dialog.FileName);
            var message = $"{count}개 분석지를 저장했습니다.";
            if (stop.IsCancellationRequested) message += "\n내보내기를 중지했습니다.";
            if (failures.Count > 0) message += "\n분석 또는 저장 실패\n" + string.Join("\n", failures);
            if (notice != null) message += "\n" + notice;
            if (!IsDisposed) AppMessage.Show(this, message, "모두 내보내기", MessageBoxButtons.OK,
                failures.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        finally
        {
            exportingAll = null;
            if (!IsDisposed) sidebar.ExportingAll = false;
        }
    }
}
