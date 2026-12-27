using Khcm.Edition2026;

namespace Khcm.Desktop;

// The analysis table of the tool. The detail page stays for the conditions that a table does not hold.
internal sealed partial class BicycleWindow
{
    private readonly FacilityTableHost tables = new(("기본구간", new BicycleTable()), ("신호교차로·도시가로", new BicycleStreetTable()));

    IResultTable? ITableDocument.ResultTable => tables.Active;
    FacilityTableHost IFacilityTableDocument.Tables => tables;
    Form IFacilityTableDocument.OpenFresh(WorkspaceWindow workspace) =>
        workspace.GetAnalysis(() => new BicycleWindow(windows), WorkspaceWindow.DocumentReuse.Fresh);

    void ITableDocument.MarkImported(string title)
    {
        path = null;
        tables.ImportedTitle = title;
        edits.MarkChanged();
        status.Text = "엑셀 분석시트 불러오기 완료 · .khca26으로 저장하세요.";
    }

    AnalysisSheet? ITableDocument.SectionSheet() => tables.Sheet((input, result) =>
        OtherFacilityReports.Bicycle((BicycleInput)input, (BicycleResult)result, table: true).Sheet());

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

    private void OpenDetail(BicycleInput input, string? file)
    {
        var rows = BicycleTable.FromDetail(input) ?? BicycleStreetTable.FromDetail(input);
        tables.Load(rows is null ? [] : input.Mode == BicycleMode.Basic ? [rows, []] : [[], rows]);
        tables.ImportedTitle = null;
        LoadInput(input, file, rows is not null);
        if (rows is not null) status.Text = (file is null ? "" : $"{Path.GetFileName(file)} 열기 완료 · ") + "분석표로 열었습니다.";
    }
}
