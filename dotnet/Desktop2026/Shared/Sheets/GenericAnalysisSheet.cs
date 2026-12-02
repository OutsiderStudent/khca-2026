namespace Khcm.Desktop;

// 분석지 for the tools that have no sheet of their own (user decision 2026-12-01: results go out as 분석지 xlsx·pdf
// instead of 결과 CSV). The sheet follows the window: each tab of the tool becomes a step band, each titled group a
// section, its fields label/value pairs and its tables the tables shown. Values are the ones on screen; nothing is
// calculated again.
internal static class GenericAnalysisSheet
{
    internal static AnalysisSheet Build(Form form, string tool, string name)
    {
        var blocks = new List<SheetBlock>();
        var main = DesktopTheme.Descendants(form).OfType<TabControl>().FirstOrDefault();
        if (main is null) Collect(form, blocks);
        else ForEachPage(main, page =>
        {
            blocks.Add(new SheetHeading(page.Text, 0));
            Collect(page, blocks);
        });
        if (AnalysisPresentation.Get(form) is { Metrics.Length: > 0 } state)
        {
            blocks.Add(new SheetHeading("분석 결과 요약", 0));
            blocks.Add(new SheetFields(state.Metrics));
            blocks.Add(new SheetResult(state.Grade is { } grade ? $"서비스수준 (LOS) {grade}" : state.Basis ?? "2026 도로용량편람"));
        }
        return new AnalysisSheet($"{tool} 분석", $"2026 도로용량편람  ·  {Program.ProductName}  ·  {(name.Length > 0 ? name + "  ·  " : "")}출력 {DateTime.Now:yyyy-MM-dd HH:mm}",
            blocks);
    }

    // Control.Visible is inherited from the parent, so it is false even for visible fields on an unselected page.
    // The .NET 8 WinForms local visibility flag lets us inspect those pages without firing selection or layout events.
    private static readonly Func<Control, bool> LocallyVisible =
        typeof(Control).GetProperty("DesiredVisibility", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.GetMethod?.CreateDelegate<Func<Control, bool>>()
        ?? throw new PlatformNotSupportedException("분석지의 입력 항목 표시 상태를 읽을 수 없습니다.");

    private static void ForEachPage(TabControl tabs, Action<TabPage> visit)
    {
        foreach (TabPage page in tabs.TabPages) visit(page);
    }

    private static void Collect(Control parent, List<SheetBlock> blocks)
    {
        var fields = new List<(string Label, string Value)>();
        void Flush()
        {
            if (fields.Count == 0) return;
            blocks.Add(new SheetFields(fields.ToArray()));
            fields.Clear();
        }
        foreach (Control control in parent.Controls.Cast<Control>().OrderBy(control => Order(parent, control)))
        {
            if (!LocallyVisible(control) || control is ToolStrip or ScrollBar) continue;
            switch (control)
            {
                case ReferenceField field when field.FullLabel.Length > 0:
                    fields.Add((field.FullLabel, Value(field.EditorControl)));
                    break;
                case DataGridView grid:
                    Flush();
                    if (Table(grid) is { } table) blocks.Add(table);
                    break;
                case TabControl tabs:
                    Flush();
                    ForEachPage(tabs, page =>
                    {
                        blocks.Add(new SheetHeading(page.Text, 2));
                        Collect(page, blocks);
                    });
                    break;
                case GroupBox group when group.Text.Length > 0:
                    Flush();
                    blocks.Add(new SheetHeading(group.Text, 1));
                    Collect(group, blocks);
                    break;
                case CheckBox check when check.Text.Length > 0:
                    fields.Add((check.Text, check.Checked ? "예" : "아니오"));
                    break;
                default:
                    Collect(control, blocks);
                    break;
            }
        }
        Flush();
    }

    // Controls in reading order: table cells by row and column, docked or placed controls top to bottom.
    private static int Order(Control parent, Control control) => parent is TableLayoutPanel table
        ? table.GetRow(control) * 1000 + table.GetColumn(control)
        : control.Top * 10 + control.Left / 100;

    private static string Value(Control editor) => editor switch
    {
        CheckBox check => check.Checked ? "예" : "아니오",
        NumericUpDown number => number.Value.ToString(System.Globalization.CultureInfo.CurrentCulture),
        _ => editor.Text.Trim(),
    };

    private static SheetTable? Table(DataGridView grid)
    {
        var columns = grid.Columns.Cast<DataGridViewColumn>().Where(column => column.Visible).OrderBy(column => column.DisplayIndex).ToArray();
        var rows = grid.Rows.Cast<DataGridViewRow>().Where(row => row.Visible && !row.IsNewRow).ToArray();
        if (columns.Length == 0 || rows.Length == 0) return null;
        var header = new List<SheetCell>();
        if (grid.RowHeadersVisible) header.Add("");
        header.AddRange(columns.Select(column => (SheetCell)column.HeaderText));
        var table = new List<IReadOnlyList<SheetCell>> { header };
        foreach (var row in rows)
        {
            var cells = new List<SheetCell>();
            if (grid.RowHeadersVisible) cells.Add(Convert.ToString(row.HeaderCell.Value) ?? "");
            cells.AddRange(columns.Select(column => (SheetCell)(Convert.ToString(row.Cells[column.Index].FormattedValue) ?? "")));
            table.Add(cells);
        }
        return new SheetTable(table, 1);
    }
}
