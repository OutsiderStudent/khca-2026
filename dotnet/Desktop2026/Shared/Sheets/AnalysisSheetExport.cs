namespace Khcm.Desktop;

// Writes a sheet, picking Excel or PDF by the file extension.
internal static class AnalysisSheetExport
{
    internal const string Filter = "Excel 통합문서 (*.xlsx)|*.xlsx|PDF 문서 (*.pdf)|*.pdf";

    internal static void Write(AnalysisSheet sheet, string path)
    {
        if (Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase)) PdfSheetWriter.Write(sheet, path);
        else XlsxSheetWriter.Write(sheet, path);
    }

    // Asks for the file and writes it. Returns the path written, or null if cancelled.
    internal static string? Save(IWin32Window owner, AnalysisSheet sheet, string suggestedName)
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
        Write(sheet, path);
        return path;
    }
}
