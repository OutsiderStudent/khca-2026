using Khcm.Edition2026;

namespace Khcm.Desktop;

// The analysis table of the tool. The detail page stays for the planning and design conditions that a table does not hold.
internal sealed partial class WeavingWindow
{
    private readonly FacilityTableHost tables = new(("엇갈림구간", new WeavingTable()));
    private string? TableTitle => tables.Active is null ? null : tables.ImportedTitle ?? tables[0].Lines.Select(line => line.Has("ic") ? line.Applied.Text("ic") : "").FirstOrDefault(name => name.Length > 0) ?? "";

    IResultTable? ITableDocument.ResultTable => tables.Active;
    FacilityTableHost IFacilityTableDocument.Tables => tables;
    Form IFacilityTableDocument.OpenFresh(WorkspaceWindow workspace) =>
        workspace.GetAnalysis(() => new WeavingWindow(windows, null), WorkspaceWindow.DocumentReuse.Fresh);

    void ITableDocument.MarkImported(string title)
    {
        path = null;
        tables.ImportedTitle = title;
        dirty = true;
        SetStatus();
    }

    AnalysisSheet? ITableDocument.SectionSheet() => tables.Sheet((_, result) => FacilityAnalysisSheets.Weaving((WeavingResult)result));

    private void InitTable()
    {
        tables.Attach(tabs);
        tables.Edited += () => { dirty = true; SetStatus(); };
        tables.Status += message => AnalysisToast.Notify(this, message);
        tabs.SelectedIndexChanged += (_, _) => export.Available = tables.Active is null;
        export.Available = false;
        tables[0].AddDrawing(new WeavingDrawing(tables[0]));
        tables[0].NoticeAction = line => WeavingTable.Splits(line) ? "연결로 접속부로 보내기" : "";
        tables[0].NoticeActivated += SendToConnector;
    }

    private void NewTable()
    {
        tables.Clear();
        tables.ImportedTitle = null;
        LoadInput(new(), null, showTable: true);
        SetStatus();
    }

    // A handbook example that the table answers by comparing rows, or with the answer already in it.
    private void OpenExample(int number)
    {
        var input = WeavingExamples.Load(number);
        if (TableExample.Weaving(number) is not { } example) { OpenDetail(input, null); return; }
        tables.Load(example.Tables);
        tables.ImportedTitle = null;
        LoadInput(input, null, true);
        tables.Example.Set(example.Notice);
        SetStatus();
    }

    // An input that one point can hold opens in the table.
    private void OpenDetail(WeavingInput input, string? file)
    {
        var rows = WeavingTable.FromDetail(input);
        tables.Load(rows is null ? [] : [rows]);
        tables.ImportedTitle = null;
        LoadInput(input, file, rows is not null);
    }

    // A section over 750 m is a merge and a diverge. The rest of their conditions is typed in the connector tool.
    private void SendToConnector(int row)
    {
        if (TopLevelControl is not WorkspaceWindow workspace) return;
        var rows = WeavingTable.Split(tables[0].Lines[row]);
        var target = (ConnectorWindow)workspace.GetAnalysis(() => new ConnectorWindow(windows, null), WorkspaceWindow.DocumentReuse.Fresh);
        target.Receive(rows);
        workspace.ShowAnalysis(target);
    }
}
