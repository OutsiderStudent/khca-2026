using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private const string ExcelFilter="엑셀 분석시트 (*.xlsx)|*.xlsx";

    private async Task TransferAsync(bool importing)
    {
        if(!commands.Download.Enabled || FindForm() is not Form form || TopLevelControl is not WorkspaceWindow workspace) return;
        commands.Download.Enabled=commands.Upload.Enabled=false;
        try
        {
            if(importing)
            {
                using var dialog=new OpenFileDialog { Filter=ExcelFilter, InitialDirectory=SaveLocation.Folder };
                if(dialog.ShowDialog(workspace)!=DialogResult.OK) return;
                string path=dialog.FileName;
                var data=await Task.Run(()=>SectionWorkbook.Load(path,schema));
                if(IsDisposed || workspace.IsDisposed) return;
                workspace.ImportSections(form,data,Path.GetFileNameWithoutExtension(path));
                var summary = data.Message;
                if (data.Message.Contains('\n'))
                    AppMessage.Show(workspace, summary, "엑셀 분석시트", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    AnalysisToast.Notify(workspace, summary + " .khca26으로 저장하세요.");
            }
            else
            {
                var snapshot=Snapshot().Select(r=>new SectionRow(r)).ToArray();
                string stem=string.Concat(workspace.SectionTitle(form).Split(Path.GetInvalidFileNameChars()));
                using var dialog=SaveLocation.CreateDialog(ExcelFilter,"xlsx",SectionWorkbook.DownloadName(stem));
                if(dialog.ShowDialog(workspace)!=DialogResult.OK) return;
                string path=dialog.FileName;
                if(!Path.GetExtension(path).Equals(".xlsx",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(".xlsx 파일로 저장하세요.");
                await Task.Run(()=>SectionWorkbook.Save(path,snapshot,schema));
                SaveLocation.RememberFile(path);
                if(!workspace.IsDisposed) AnalysisToast.ShowSavedSections(workspace,path);
            }
        }
        catch(Exception error) when(error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            if(!workspace.IsDisposed) AppMessage.Show(workspace,error.Message,"엑셀 분석시트",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
        finally
        {
            if(!IsDisposed)
            {
                commands.Download.Enabled=commands.Upload.Enabled=true;
                if(Visible) grid.Focus();
            }
        }
    }
}
