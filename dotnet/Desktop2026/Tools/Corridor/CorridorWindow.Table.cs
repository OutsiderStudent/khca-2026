using Khcm.Edition2026;

namespace Khcm.Desktop;

// The analysis table of the tool. The detail page stays for the conditions that a table does not hold.
internal sealed partial class CorridorWindow
{
    private readonly FacilityTableHost tables = new(("고속도로 종합분석", new CorridorTable()));
    private string? TableTitle => tables.Active is null ? null : tables.ImportedTitle ??
        string.Join("·", tables[0].Lines.Select(line => line.Name).Where(name => name.Length > 0).Distinct().Take(2));

    IResultTable? ITableDocument.ResultTable => tables.Active;
    FacilityTableHost IFacilityTableDocument.Tables => tables;
    Form IFacilityTableDocument.OpenFresh(WorkspaceWindow workspace) =>
        workspace.GetAnalysis(() => new CorridorWindow(windows, null), WorkspaceWindow.DocumentReuse.Fresh);

    void ITableDocument.MarkImported(string title)
    {
        path = null;
        tables.ImportedTitle = title;
        dirty = true;
        SetStatus();
    }

    AnalysisSheet? ITableDocument.SectionSheet() => tables.Sheet();

    private void InitTable()
    {
        tables[0].CommandBar.Add("분석한 구간으로 노선 만들기", "노", true, BuildRoute);
        tables.Attach(tabs);
        tables.Edited += () => { dirty = true; SetStatus(); };
        tables.Status += message => AnalysisToast.Notify(this, message);
        tabs.SelectedIndexChanged += (_, _) => export.Available = tables.Active is null;
        export.Available = false;
        tables[0].AddDrawing(new CorridorDrawing(tables[0]));
    }

    private void NewTable()
    {
        tables.Clear();
        tables.ImportedTitle = null;
        LoadInput(new(), null);
        tabs.Present(true);
        SetStatus();
    }

    private void OpenTable(string file)
    {
        tables.Open(file);
        tables.ImportedTitle = null;
        LoadInput(new(), file);
        tabs.Present(true);
    }

    private void OpenExample(int number)
    {
        var example = TableExample.Corridor(number);
        tables.Load(example.Tables);
        tables.ImportedTitle = null;
        LoadInput(CorridorExamples.Load(number), null);
        tabs.Present(true);
        tables.Example.Set(example.Notice);
        SetStatus();
    }

    // A route that the table can hold opens there.
    private void OpenDetail(CorridorInput input, string? file)
    {
        var rows = CorridorTable.FromDetail(input);
        tables.Load(rows is null ? [] : [rows]);
        tables.ImportedTitle = null;
        LoadInput(input, file);
        if (rows is null) return;
        tabs.Present(true);
        SetStatus();
    }

    // The sections that the other open freeway tools have analysed.
    private CorridorSource[] Sources()
    {
        if (TopLevelControl is not WorkspaceWindow workspace) return [];
        return
        [
            .. workspace.Open<HighwayWindow>().SelectMany(form => CorridorSource.Sections(((ISectionDocument)form).ActiveTable?.Analyses() ?? [], CorridorSource.Tab)),
            .. workspace.Open<ConnectorWindow>().SelectMany(form => ((IFacilityTableDocument)form).Tables.Contents[0] is var (table, rows)
                ? CorridorSource.Points(table.Analyze(rows), CorridorSource.Tab) : []),
            .. workspace.Open<WeavingWindow>().SelectMany(form => CorridorSource.Weaving(((IFacilityTableDocument)form).Tables[0].Lines, CorridorSource.Tab)),
        ];
    }

    private void BuildRoute()
    {
        var table = tables[0];
        var above = table.Snapshot();
        var taken = table.Lines.Select(line => line.Group).Where(group => group.Length > 0).ToHashSet(StringComparer.Ordinal);
        var number = 1;
        while (table.Lines.Any(line => line.Applied.Text("route") == $"노선 {number}")) number++;
        using var dialog = new CorridorBuildDialog(Sources(), taken, $"노선 {number}");
        if (dialog.ShowDialog(TopLevelControl) != DialogResult.OK) return;
        var rows = CorridorTable.Continue(above, dialog.Rows);
        if (above.Length + rows.Length > table.Table.Limit)
        {
            AppMessage.Show(TopLevelControl, $"표는 소구간 {table.Table.Limit}개까지입니다. 노선을 넣지 않았습니다.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        table.Append(rows.Select(row => row.Select(cell => (cell.Key, cell.Value)).ToArray()).ToArray());
        AnalysisToast.Notify(this, $"{dialog.RouteName} · 소구간 {rows.Length}개로 노선을 만들었습니다.");
    }
}
