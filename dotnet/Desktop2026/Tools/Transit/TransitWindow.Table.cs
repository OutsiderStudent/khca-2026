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
        tables[0].CommandBar.Add("교통카드 자료 가져오기", "카", true, ImportCard);
        edits.Pending = () => tables.Pending;
        tables.Edited += edits.MarkChanged;
        tables.Status += message => status.Text = message;
    }

    private void ImportCard()
    {
        using var dialog = new TransitCardDialog();
        if (dialog.ShowDialog(TopLevelControl) != DialogResult.OK) return;
        var count = tables[0].Append(dialog.Rows);
        status.Text = $"교통카드 자료 {count}건을 넣었습니다." +
            (count < dialog.Rows.Length ? $" 표는 {tables[0].Table.Limit}건까지여서 {dialog.Rows.Length - count}건은 넣지 못했습니다." : "") +
            (dialog.WithoutPassengers ? " 승차·하차를 0으로 넣어 정차시간은 맞지 않습니다." : "");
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

    private void OpenExample()
    {
        var example = TableExample.Transit();
        tables.Load(example.Tables);
        tables.ImportedTitle = null;
        LoadInput(TransitExamples.Load(), showTable: true);
        status.Text = example.Notice;
    }

    private void OpenDetail(TransitInput input, string? file)
    {
        tables.Clear();
        tables.ImportedTitle = null;
        LoadInput(input, file);
    }
}
