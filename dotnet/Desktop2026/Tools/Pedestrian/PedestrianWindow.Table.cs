using Khcm.Edition2026;

namespace Khcm.Desktop;

// The analysis table of the tool. The detail page stays for the conditions that a table does not hold.
internal sealed partial class PedestrianWindow
{
    private readonly FacilityTableHost tables = new(("보행자시설", new PedestrianTable()));

    IResultTable? ITableDocument.ResultTable => tables.Active;
    FacilityTableHost IFacilityTableDocument.Tables => tables;
    Form IFacilityTableDocument.OpenFresh(WorkspaceWindow workspace) =>
        workspace.GetAnalysis(() => new PedestrianWindow(windows), WorkspaceWindow.DocumentReuse.Fresh);

    void ITableDocument.MarkImported(string title)
    {
        path = null;
        tables.ImportedTitle = title;
        edits.MarkChanged();
        status.Text = "엑셀 분석시트 불러오기 완료 · .khca26으로 저장하세요.";
    }

    AnalysisSheet? ITableDocument.SectionSheet() => tables.Sheet((input, result) =>
        FacilityAnalysisSheets.Pedestrian((PedestrianInput)input, (PedestrianResult)result));

    private void InitTable()
    {
        tables[0].DetailAction = ("방해시설 더하기", AddObstacleWidth);
        edits.Pending = () => tables.Pending;
        tables.Edited += edits.MarkChanged;
        tables.Status += message => status.Text = message;
    }

    // Each choice adds the width of the handbook to the obstruction of the row.
    private void AddObstacleWidth(int row, Button button)
    {
        var table = tables[0];
        if (row < 0) return;
        if (table.Lines[row].Unused.Contains("obstruction")) { status.Text = "대기공간은 방해폭원을 쓰지 않습니다."; return; }
        var menu = MenuRenderer.Context();
        var sum = new ToolStripMenuItem($"시설 방해폭원 {table.RowAt(row).Value("obstruction"):0.##} m") { Enabled = false };
        menu.Items.AddRange([sum, new ToolStripSeparator()]);
        foreach (var item in PedestrianObstacleCatalog.Entries)
            menu.Items.Add(new ToolStripMenuItem($"{item.Name} +{item.Width:0.##} m", null, (_, _) =>
            {
                var width = Math.Round(table.RowAt(row).Value("obstruction") + (double)item.Width, 4);
                if (!table.Type(row, "obstruction", width.ToString(System.Globalization.CultureInfo.InvariantCulture))) return;
                sum.Text = $"시설 방해폭원 {width:0.##} m";
                status.Text = $"{item.Name} {item.Width:0.##} m를 더해 시설 방해폭원이 {width:0.##} m가 되었습니다.";
            }));
        // The menu stays open so that several facilities can be added.
        menu.Closing += (_, e) => e.Cancel = e.CloseReason == ToolStripDropDownCloseReason.ItemClicked;
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(button, 0, button.Height);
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

    // A handbook example that the table answers by comparing rows, or with the answer already in it.
    private void OpenExample(int number)
    {
        var input = PedestrianExamples.Load(number);
        if (TableExample.Pedestrian(number) is not { } example) { OpenDetail(input, null); return; }
        tables.Load(example.Tables);
        tables.ImportedTitle = null;
        LoadInput(input, null, true);
        status.Text = example.Notice;
    }

    private void OpenDetail(PedestrianInput input, string? file)
    {
        var rows = PedestrianTable.FromDetail(input);
        tables.Load(rows is null ? [] : [rows]);
        tables.ImportedTitle = null;
        LoadInput(input, file, rows is not null);
        if (rows is not null) status.Text = (file is null ? "" : $"{Path.GetFileName(file)} 열기 완료 · ") + "분석표의 한 시설로 열었습니다.";
    }
}
