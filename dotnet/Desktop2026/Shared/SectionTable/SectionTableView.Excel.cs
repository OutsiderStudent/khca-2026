using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private readonly ExcelButton download=new(false) { Text="엑셀 내려받기", AutoSize=false };
    private readonly ExcelButton upload=new(true) { Text="엑셀 불러오기", AutoSize=false };
    private const string ExcelFilter="엑셀 분석시트 (*.xlsx)|*.xlsx";

    private async Task TransferAsync(bool importing)
    {
        if(!download.Enabled || FindForm() is not Form form || TopLevelControl is not WorkspaceWindow workspace) return;
        download.Enabled=upload.Enabled=false;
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
                AppMessage.Show(workspace,data.Message,"엑셀 분석시트",MessageBoxButtons.OK,MessageBoxIcon.Information);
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
        finally { if(!IsDisposed) download.Enabled=upload.Enabled=true; }
    }
}
