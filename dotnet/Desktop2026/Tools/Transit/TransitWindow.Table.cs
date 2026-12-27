using Khcm.Edition2026;

namespace Khcm.Desktop;

// The analysis table of the tool. The detail page stays for the conditions that a table does not hold.
internal sealed partial class TransitWindow
{
    private readonly FacilityTableHost tables = new(("차내·운행 서비스수준", new TransitTable()), ("정류장 용량", new TransitStopTable()));

    IResultTable? ITableDocument.ResultTable => tables.Active;
    FacilityTableHost IFacilityTableDocument.Tables => tables;
    Form IFacilityTableDocument.OpenFresh(WorkspaceWindow workspace) =>
        workspace.GetAnalysis(() => new TransitWindow(windows), WorkspaceWindow.DocumentReuse.Fresh);

    void ITableDocument.MarkImported(string title)
    {
        path = null;
        tables.ImportedTitle = title;
        edits.MarkChanged();
        status.Text = "엑셀 분석시트 불러오기 완료 · .khca26으로 저장하세요.";
    }

    AnalysisSheet? ITableDocument.SectionSheet() => tables.Sheet();

    private void InitTable()
    {
        edits.Pending = () => tables.Pending;
        tables.Edited += edits.MarkChanged;
        tables.Status += message => status.Text = message;
    }

    private void NewTable()
    {
        tables.Clear();
        tables.ImportedTitle = null;
        LoadInput(new(), showTable: true);
        status.Text = "분석표에 값을 입력하세요.";
    }

    private void OpenTable(string file)
    {
        tables.Open(file);
        tables.ImportedTitle = null;
        LoadInput(new(), file, showTable: true);
    }

    private void OpenDetail(TransitInput input, string? file)
    {
        tables.Clear();
        tables.ImportedTitle = null;
        LoadInput(input, file);
    }
}
