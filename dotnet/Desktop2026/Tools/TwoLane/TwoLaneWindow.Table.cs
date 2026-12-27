using Khcm.Edition2026;

namespace Khcm.Desktop;

// The analysis table of the tool. The detail page stays for the planning and climbing lane conditions that a table does not hold.
internal sealed partial class TwoLaneWindow
{
    private readonly FacilityTableView sections = new(new TwoLaneTable());
    private readonly TabPage tablePage = new("← 분석표");
    private string? importedTitle;

    private FacilityTableView? ActiveTable => pages.SelectedTab == tablePage ? sections : null;
    IResultTable? ITableDocument.ResultTable => ActiveTable;
    IReadOnlyList<FacilityTableView> IFacilityTableDocument.Tables => [sections];
    Form IFacilityTableDocument.OpenFresh(WorkspaceWindow workspace) =>
        workspace.GetAnalysis(() => new TwoLaneWindow(windows, null), WorkspaceWindow.DocumentReuse.Fresh);

    void ITableDocument.MarkImported(string title)
    {
        path = null;
        importedTitle = title;
        dirty = true;
        SetStatus("엑셀 분석시트 불러오기 완료 · .khca26으로 저장하세요.");
    }

    private void InitTable()
    {
        sections.Mount(tablePage);
        tablePage.Padding = new Padding(16);
        sections.Edited += () => { dirty = true; SetStatus("분석표 변경"); };
        sections.Status += message => status.Text = message;
        pages.SelectedIndexChanged += (_, _) => export.Available = ActiveTable is null;
        export.Available = false;
    }

    private void NewTable()
    {
        sections.LoadRows([]);
        LoadInput(new(), null, showTable: true);
    }

    private void OpenTable(string file)
    {
        var rows = FacilityTableProject.Open(file, sections.Table)[0];
        sections.LoadRows(rows);
        LoadInput(new(), file, showTable: true);
    }

    // An input that one section can hold opens in the table.
    private void OpenDetail(TwoLaneInput input, string? file)
    {
        var imported = file is not null && !HighwayFiles.IsProjectPath(file);
        var rows = TwoLaneTable.FromDetail(input);
        sections.LoadRows(rows ?? []);
        LoadInput(input, imported ? null : file, rows is not null);
        var notice = imported ? $"{Path.GetFileName(file)} 입력값 가져오기 완료 · .khca26으로 저장할 수 있습니다." : "";
        if (rows is not null) notice = (notice + " 분석표 한 구간으로 열었습니다.").Trim();
        if (notice.Length > 0) SetStatus(notice);
    }

    private (TwoLaneInput Input, TwoLaneResult Result) TableDetail() => TwoLaneTable.Detail(sections.CurrentLine) ??
        throw new InvalidDataException(sections.CurrentLine.Message is { Length: > 0 } message ? message : "교통량과 도로 조건을 입력한 방향을 선택하세요.");

    AnalysisSheet? ITableDocument.SectionSheet()
    {
        var (input, result) = TableDetail();
        return GeneralRoadReports.TwoLane(input, result).Sheet();
    }
}
