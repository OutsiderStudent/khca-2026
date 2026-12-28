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
        SetStatus("불러오기 완료 · .khca26으로 저장하세요.");
    }

    AnalysisSheet? ITableDocument.SectionSheet() => tables.Sheet();

    private void InitTable()
    {
        tables[0].CommandBar.Add("분석한 구간으로 노선 만들기", "노", true, BuildRoute);
        tables.Attach(tabs);
        tables.Edited += () => { dirty = true; SetStatus("분석표 변경"); };
        tables.Status += message => status.Text = message;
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
        SetStatus("분석표에 값을 입력하세요.");
    }

    private void OpenTable(string file)
    {
        tables.Open(file);
        tables.ImportedTitle = null;
        LoadInput(new(), file);
        tabs.Present(true);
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
        SetStatus("분석표의 한 노선으로 열었습니다.");
    }

    // The sections that the other open freeway tools have analysed.
    private CorridorSource[] Sources()
    {
        var workspace = TopLevelControl as WorkspaceWindow;
        var found = new List<CorridorSource>();
        static string Join(params string[] parts) => string.Join(" ", parts.Where(part => part.Length > 0));
        static string Named(string name) => name.Length > 0 ? name : "이름 없는 구간";
        foreach (var form in workspace?.Open<HighwayWindow>() ?? [])
            foreach (var section in ((ISectionDocument)form).ActiveTable?.Analyses() ?? [])
                if (section.Result is { } result)
                    found.Add(new("기본구간", Named(Join(section.Applied.Text(SectionField.Route), section.Applied.Text(SectionField.Segment))), result.Los, [CorridorTable.FromSection(section)]));
        foreach (var form in workspace?.Open<ConnectorWindow>() ?? [])
        {
            var (table, rows) = ((IFacilityTableDocument)form).Tables.Contents[0];
            foreach (var points in table.Analyze(rows).Where(line => line.Has("type") && line.Calculated).GroupBy(line => (Ic: line.T("ic"), Direction: line.T("direction"))))
                found.Add(new(string.Join("·", points.Select(point => point.T("type") == ConnectorTable.Merge ? CorridorTable.Merge : CorridorTable.Diverge)),
                    Named(Join(points.Key.Ic, points.Key.Direction)), points.Max(point => point.Grade) ?? "", CorridorTable.FromPoints(points.ToArray())));
        }
        foreach (var form in workspace?.Open<WeavingWindow>() ?? [])
            foreach (var line in ((IFacilityTableDocument)form).Tables[0].Lines.Where(line => line.Calculated))
                found.Add(new(line.T("shape") == WeavingTable.RampRamp ? CorridorTable.Side : CorridorTable.Weaving,
                    Named(Join(CorridorTable.Place(line.T("ic"), line.T("point")), line.T("direction"))), line.Grade ?? "", [CorridorTable.FromWeaving(line)]));
        return found.ToArray();
    }

    private void BuildRoute()
    {
        var table = tables[0];
        var above = table.Snapshot();
        var names = table.Lines.Select(line => line.Name).Where(name => name.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var number = 1;
        while (names.Any(name => name == $"노선 {number}" || name.StartsWith($"노선 {number} ", StringComparison.Ordinal))) number++;
        using var dialog = new CorridorBuildDialog(Sources(), names, $"노선 {number}");
        if (dialog.ShowDialog(TopLevelControl) != DialogResult.OK) return;
        var rows = CorridorTable.Continue(above, dialog.Rows);
        if (above.Length + rows.Length > table.Table.Limit)
        {
            AppMessage.Show(TopLevelControl, $"표는 소구간 {table.Table.Limit}개까지입니다. 노선을 넣지 않았습니다.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        table.Append(rows.Select(row => row.Select(cell => (cell.Key, cell.Value)).ToArray()).ToArray());
        status.Text = $"{dialog.RouteName} · 소구간 {rows.Length}개로 노선을 만들었습니다.";
    }
}
