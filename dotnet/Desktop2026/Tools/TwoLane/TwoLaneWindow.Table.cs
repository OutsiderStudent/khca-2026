using Khcm.Edition2026;

namespace Khcm.Desktop;

// The analysis table of the tool. The detail page stays for the planning and climbing lane conditions that a table does not hold.
internal sealed partial class TwoLaneWindow
{
    private readonly FacilityTableHost tables = new(("2차로도로", new TwoLaneTable()));

    IResultTable? ITableDocument.ResultTable => tables.Active;
    FacilityTableHost IFacilityTableDocument.Tables => tables;
    Form IFacilityTableDocument.OpenFresh(WorkspaceWindow workspace) =>
        workspace.GetAnalysis(() => new TwoLaneWindow(windows, null), WorkspaceWindow.DocumentReuse.Fresh);

    void ITableDocument.MarkImported(string title)
    {
        path = null;
        tables.ImportedTitle = title;
        dirty = true;
        SetStatus("엑셀 분석시트 불러오기 완료 · .khca26으로 저장하세요.");
    }

    AnalysisSheet? ITableDocument.SectionSheet() => tables.Sheet((input, result) =>
        GeneralRoadReports.TwoLane((TwoLaneInput)input, (TwoLaneResult)result, table: true).Sheet());

    private void InitTable()
    {
        tables.Attach(pages);
        tables.Edited += () => { dirty = true; SetStatus("분석표 변경"); };
        tables.Status += message => status.Text = message;
        pages.SelectedIndexChanged += (_, _) => export.Available = tables.Active is null;
        export.Available = false;
    }

    private void NewTable()
    {
        tables.Clear();
        LoadInput(new(), null, showTable: true);
    }

    // A handbook example that the table answers by comparing rows, or with the answer already in it.
    private void OpenExample(int number)
    {
        var input = TwoLaneExamples.Load(number);
        if (TableExample.TwoLane(number) is not { } example) { OpenDetail(input, null); return; }
        tables.Load(example.Tables);
        tables.ImportedTitle = null;
        LoadInput(input, null, true);
        SetStatus(example.Notice);
    }

    // An input that one section can hold opens in the table.
    private void OpenDetail(TwoLaneInput input, string? file)
    {
        var imported = file is not null && !HighwayFiles.IsProjectPath(file);
        var rows = TwoLaneTable.FromDetail(input);
        tables.Load(rows is null ? [] : [rows]);
        LoadInput(input, imported ? null : file, rows is not null);
        var notice = imported ? $"{Path.GetFileName(file)} 입력값 가져오기 완료 · .khca26으로 저장할 수 있습니다." : "";
        if (rows is not null) notice = (notice + " 분석표 한 구간으로 열었습니다.").Trim();
        if (notice.Length > 0) SetStatus(notice);
    }
}
