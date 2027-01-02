using Khcm.Edition2026;

namespace Khcm.Desktop;

internal interface IFacilityTableDocument : ITableDocument
{
    FacilityTableHost Tables { get; }
    Form OpenFresh(WorkspaceWindow workspace);
}

internal sealed partial class FacilityTableView
{
    private const string ExcelFilter = "엑셀 분석시트 (*.xlsx)|*.xlsx";

    private async Task TransferAsync(bool importing)
    {
        if (!commands.Download.Enabled || FindForm() is not Form form || form is not IFacilityTableDocument document ||
            TopLevelControl is not WorkspaceWindow workspace) return;
        commands.Download.Enabled = commands.Upload.Enabled = false;
        try
        {
            if (importing)
            {
                using var dialog = new OpenFileDialog { Filter = ExcelFilter, InitialDirectory = SaveLocation.Folder };
                if (dialog.ShowDialog(workspace) != DialogResult.OK) return;
                var path = dialog.FileName;
                var tables = document.Tables.Contents.Select(item => item.Table).ToArray();
                var data = await Task.Run(() => tables.Select(item => FacilityWorkbook.Load(path, item)).ToArray());
                if (IsDisposed || workspace.IsDisposed) return;
                workspace.ImportTables(form, data, Path.GetFileNameWithoutExtension(path));
                var summary = string.Join("\n", data.Select(item => item.Message));
                if (data.Any(item => item.Message.Contains('\n')))
                    AppMessage.Show(workspace, summary, "엑셀 분석시트", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    AnalysisToast.Notify(workspace, summary + " .khca26으로 저장하세요.");
            }
            else
            {
                var snapshot = document.Tables.Contents;
                var stem = string.Concat(workspace.SectionTitle(form).Split(Path.GetInvalidFileNameChars()));
                using var dialog = SaveLocation.CreateDialog(ExcelFilter, "xlsx", SectionWorkbook.DownloadName(stem));
                if (dialog.ShowDialog(workspace) != DialogResult.OK) return;
                var path = dialog.FileName;
                if (!Path.GetExtension(path).Equals(".xlsx", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(".xlsx 파일로 저장하세요.");
                await Task.Run(() => FacilityWorkbook.Save(path, snapshot));
                SaveLocation.RememberFile(path);
                if (!workspace.IsDisposed) AnalysisToast.ShowSavedSections(workspace, path);
            }
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            if (!workspace.IsDisposed) AppMessage.Show(workspace, error.Message, "엑셀 분석시트", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (!IsDisposed)
            {
                commands.Download.Enabled = commands.Upload.Enabled = true;
                // The button that was pressed lost the focus while it was off.
                if (Visible) FocusTable();
            }
        }
    }
}
