using Khcm.Edition2026;

namespace Khcm.Desktop;

// The analysis table of the tool. The detail page stays for the planning and design conditions that a table does not hold.
internal sealed partial class ConnectorWindow
{
    private readonly InterchangeTables tables = new();
    private string? TableTitle => tables.Active is null ? null : tables.ImportedTitle ?? tables.Title;

    IResultTable? ITableDocument.ResultTable => tables.Active;
    FacilityTableHost IFacilityTableDocument.Tables => tables;
    Form IFacilityTableDocument.OpenFresh(WorkspaceWindow workspace) =>
        workspace.GetAnalysis(() => new ConnectorWindow(windows, null), WorkspaceWindow.DocumentReuse.Fresh);

    void ITableDocument.MarkImported(string title)
    {
        path = null;
        tables.ImportedTitle = title;
        dirty = true;
        SetStatus("엑셀 분석시트 불러오기 완료 · .khca26으로 저장하세요.");
    }

    AnalysisSheet? ITableDocument.SectionSheet() => tables.Sheet((_, result) => FacilityAnalysisSheets.Connector((ConnectorResult)result));

    private void InitTable()
    {
        tables.Attach(tabs);
        tables.Edited += () => { dirty = true; SetStatus("분석표 변경"); };
        tables.Status += message => status.Text = message;
        tabs.SelectedIndexChanged += (_, _) => export.Available = tables.Active is null;
        export.Available = false;
    }

    private void NewTable()
    {
        tables.Clear();
        tables.ImportedTitle = null;
        LoadInput(new(), null, showTable: true);
        SetStatus("분석표에 값을 입력하세요.");
    }

    // A handbook example that the table answers by comparing rows, or with the answer already in it.
    private void OpenExample(int number)
    {
        var input = ConnectorExamples.Load(number);
        if (TableExample.Connector(number) is not { } example) { OpenDetail(input, null); return; }
        tables.Load(example.Tables);
        tables.ImportedTitle = null;
        LoadInput(input, null, true);
        SetStatus(example.Notice);
    }

    // An input that one point can hold opens in the table.
    private void OpenDetail(ConnectorInput input, string? file)
    {
        var rows = ConnectorTable.FromDetail(input);
        tables.Load(rows is null ? [] : [rows]);
        tables.ImportedTitle = null;
        LoadInput(input, file, rows is not null);
        if (rows is not null) SetStatus("분석표의 한 지점으로 열었습니다.");
    }

    // Points that another tool sends to a new document.
    internal void Receive(TableRow[] rows)
    {
        tables.Load([rows]);
        dirty = true;
        SetStatus("엇갈림구간의 교통량과 차로수를 옮겼습니다. 연결로 속도와 가·감속차로 길이를 넣으세요.");
    }
}
