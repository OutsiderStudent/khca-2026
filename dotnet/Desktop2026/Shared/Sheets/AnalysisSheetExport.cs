namespace Khcm.Desktop;

// Writes a sheet, picking Excel or PDF by the file extension.
internal static class AnalysisSheetExport
{
    internal const string Filter = "Excel 통합문서 (*.xlsx)|*.xlsx|PDF 문서 (*.pdf)|*.pdf";
    internal const string PdfFallbackNotice = "Excel이 없어 프로그램 PDF로 저장했습니다. 양식이 Excel 분석지와 다를 수 있습니다.";
    private static readonly Dictionary<ToolStripItem, CancellationTokenSource> Exports = new();

    internal static void Write(AnalysisSheet sheet, string path)
    {
        WriteSingle(sheet, path);
        if (sheet.StopResultsSupplement is { } supplement) WriteSingle(supplement, SupplementPath(path));
    }

    internal static string SupplementPath(string path) =>
        Path.Combine(Path.GetDirectoryName(path) ?? "", Path.GetFileNameWithoutExtension(path) + " 정류장별 결과" + Path.GetExtension(path));

    private static void WriteSingle(AnalysisSheet sheet, string path)
    {
        if (Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase)) PdfSheetWriter.Write(sheet, path);
        else XlsxSheetWriter.Write(sheet, path);
    }

    // The second press requests cancellation. The destination is replaced only after writing succeeds.
    internal static bool Cancel(ToolStripItem command)
    {
        if (!Exports.TryGetValue(command, out var cancellation)) return false;
        cancellation.Cancel();
        return true;
    }

    internal static async Task<string?> SaveAsync(IWin32Window owner, AnalysisSheet sheet, string suggestedName, ToolStripItem command)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = Filter, DefaultExt = "xlsx", AddExtension = true,
            FileName = string.Concat(suggestedName.Split(Path.GetInvalidFileNameChars())) + " 분석지",
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return null;
        var path = dialog.FileName;
        if (Path.GetExtension(path).ToLowerInvariant() is not (".xlsx" or ".pdf"))
            path = Path.ChangeExtension(path, dialog.FilterIndex == 2 ? ".pdf" : ".xlsx");
        if (sheet.StopResultsSupplement is not null && File.Exists(SupplementPath(path)) &&
            AppMessage.Show(owner, $"{Path.GetFileName(SupplementPath(path))} 파일도 바꿀까요?", "정류장별 결과",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return null;
        var label = command.Text;
        var hint = command.ToolTipText;
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        void CancelOnClose(object? sender, EventArgs e) => cancellation.Cancel();
        Exports.Add(command, cancellation);
        command.Disposed += CancelOnClose;
        command.Text = "내보내기 취소";
        command.ToolTipText = "분석지 저장 중 · 누르면 취소합니다.";
        using var activity = new ToolbarActivity(command);
        try
        {
            var notice = await Task.Run(() => WriteCompletedSheet(sheet, path, token), token);
            if (owner is Form form && !command.IsDisposed) AnalysisToast.ShowSavedReport(form, path, notice);
            return path;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { return null; }
        finally
        {
            Exports.Remove(command);
            command.Disposed -= CancelOnClose;
            if (!command.IsDisposed)
            {
                command.Text = label;
                command.ToolTipText = hint;
            }
        }
    }

    internal static string? WriteCompletedSheet(AnalysisSheet sheet, string destination, CancellationToken token,
        string? savedWorkbook = null)
    {
        var folder = Path.GetDirectoryName(destination)!;
        var extension = Path.GetExtension(destination);
        var staged = Path.Combine(folder, $".khca-{Guid.NewGuid():N}{extension}");
        var supplementStaged = SupplementPath(staged);
        try
        {
            var notice = Stage(sheet, staged, token, savedWorkbook);
            if (sheet.StopResultsSupplement is { } supplement)
            {
                notice = Stage(supplement, supplementStaged, token, null) ?? notice;
                token.ThrowIfCancellationRequested();
                PublishPair(staged, destination, supplementStaged, SupplementPath(destination));
            }
            else
            {
                token.ThrowIfCancellationRequested();
                File.Move(staged, destination, overwrite: true);
            }
            return notice;
        }
        finally
        {
            File.Delete(staged);
            File.Delete(staged + ".tmp");
            File.Delete(supplementStaged);
            File.Delete(supplementStaged + ".tmp");
        }
    }

    private static string? Stage(AnalysisSheet sheet, string path, CancellationToken token, string? savedWorkbook)
    {
        token.ThrowIfCancellationRequested();
        if (!Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            XlsxSheetWriter.Write(sheet, path);
            return null;
        }
        if (ExcelReportPdf.TryPrint(sheet, path, token, savedWorkbook)) return null;
        token.ThrowIfCancellationRequested();
        PdfSheetWriter.Write(sheet, path);
        return PdfFallbackNotice;
    }

    private static void PublishPair(string staged, string destination, string supplementStaged, string supplement)
    {
        var backup = supplementStaged + ".backup";
        var existed = File.Exists(supplement);
        if (existed) File.Replace(supplementStaged, supplement, backup);
        else File.Move(supplementStaged, supplement);
        try
        {
            File.Move(staged, destination, overwrite: true);
        }
        catch
        {
            if (existed) File.Move(backup, supplement, overwrite: true);
            else File.Delete(supplement);
            throw;
        }
        File.Delete(backup);
    }
}
