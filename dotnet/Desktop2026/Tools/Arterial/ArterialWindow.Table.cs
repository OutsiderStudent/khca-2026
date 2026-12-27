using Khcm.Edition2026;

namespace Khcm.Desktop;

// The analysis table of the tool. The detail page stays for the conditions that a table does not hold.
internal sealed partial class ArterialWindow
{
    private readonly FacilityTableHost tables = new(("도시부 간선도로", new ArterialTable()));

    IResultTable? ITableDocument.ResultTable => tables.Active;
    FacilityTableHost IFacilityTableDocument.Tables => tables;
    Form IFacilityTableDocument.OpenFresh(WorkspaceWindow workspace) =>
        workspace.GetAnalysis(() => new ArterialWindow(windows), WorkspaceWindow.DocumentReuse.Fresh);

    void ITableDocument.MarkImported(string title)
    {
        path = null;
        tables.ImportedTitle = title;
        edits.MarkChanged();
        status.Text = "엑셀 분석시트 불러오기 완료 · .khca26으로 저장하세요.";
    }

    AnalysisSheet? ITableDocument.SectionSheet() => tables.Sheet((input, result) =>
        GeneralRoadReports.Arterial((ArterialInput)input, (ArterialResult)result).Sheet());

    private void InitTable()
    {
        var commands = tables[0].CommandBar;
        Button? import = null;
        import = commands.Add("신호교차로 지체 가져오기", "신", true, () => ChooseDelay(import!));
        commands.Add("조사 통행시간 넣기", "조", false, EnterSurvey);
        edits.Pending = () => tables.Pending;
        tables.Edited += edits.MarkChanged;
        tables.Status += message => status.Text = message;
    }

    // The through delay of an analysed approach goes to the line that is selected.
    private void ChooseDelay(Button button)
    {
        var line = tables[0].CurrentLine;
        var row = tables[0].CurrentRow;
        var menu = MenuRenderer.Context();
        foreach (var signal in (TopLevelControl as WorkspaceWindow)?.Open<SignalWindow>() ?? [])
        {
            var delays = signal.ThroughDelays();
            if (delays.Count == 0) continue;
            if (menu.Items.Count > 0) menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem(((IAnalysisDocument)signal).DocumentName is { Length: > 0 } title ? title : "이름 없는 신호교차로") { Enabled = false });
            foreach (var (approach, delay) in delays)
                menu.Items.Add(new ToolStripMenuItem($"{approach} 직진 {delay:0.0}초/대", null, (_, _) =>
                {
                    if (!tables[0].Type(row, "delay", delay.ToString("0.0###", System.Globalization.CultureInfo.InvariantCulture))) return;
                    status.Text = $"{tables[0].CurrentPlace} 직진 지체에 {approach} 직진 {delay:0.0}초/대를 넣었습니다.";
                }));
        }
        if (menu.Items.Count == 0 || line.Unused.Contains("delay"))
        {
            menu.Dispose();
            status.Text = line.Unused.Contains("delay") ? "이 줄은 직진 지체를 쓰지 않습니다." : "분석을 마친 신호교차로 탭이 없습니다. 신호교차로를 먼저 분석하세요.";
            return;
        }
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(button, 0, button.Height);
    }

    // The survey covers the whole route in one direction, so it belongs to the first section.
    private void EnterSurvey()
    {
        var table = tables[0];
        var group = table.CurrentLine.Group;
        var first = group.Length == 0 ? table.CurrentRow : Array.FindIndex(table.Lines, line => line.Group == group);
        table.EditDetail(first, "survey");
        status.Text = "노선 전체를 지나는 데 걸린 평균 통행시간을 첫 구간의 조사 통행시간에 넣으세요.";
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

    private void OpenDetail(ArterialInput input, string? file)
    {
        var rows = ArterialTable.FromDetail(input);
        tables.Load(rows is null ? [] : [rows]);
        tables.ImportedTitle = null;
        LoadInput(input, file, rows is not null);
        if (rows is not null) status.Text = (file is null ? "" : $"{Path.GetFileName(file)} 열기 완료 · ") + "분석표의 한 노선으로 열었습니다.";
    }
}
