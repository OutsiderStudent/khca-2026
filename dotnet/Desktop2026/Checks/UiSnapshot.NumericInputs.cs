using System.Globalization;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task AuditNumericInputs(WorkspaceWindow workspace, string folder, string? toolName)
    {
        var target = workspace.SnapshotTargets().Single(item => item.Name == toolName);
        workspace.Size = new Size(1280, 800);
        target.Open();
        await Task.Yield();
        using var log = File.CreateText(Path.Combine(folder, "numeric-inputs.tsv"));
        log.AutoFlush = true;
        log.WriteLine("도구\t예제\t입력\t검사값\t입력 중 창\t분석 시 창\t인라인\t입력으로 포커스\t수정 후 재분석\t결과");
        string[] cases = ["0", "", "-1", "99999999", "1,2.3", "잘못된 입력"];
        var examples = workspace.SnapshotToolbar()?.Items.OfType<ToolStripDropDownItem>()
            .Single(item => item.Text?.Contains("편람 예제", StringComparison.Ordinal) == true && item.HasDropDownItems)
            ?? throw new InvalidOperationException("편람 예제 메뉴가 없습니다.");
        var previous = AppMessage.Automatic;
        var messages = new List<string>();
        AppMessage.Automatic = (text, buttons) =>
        {
            messages.Add(Clean(text));
            return buttons == MessageBoxButtons.OK ? DialogResult.OK : DialogResult.Cancel;
        };
        var failures = 0;
        try
        {
            foreach (var example in examples.DropDownItems.OfType<ToolStripMenuItem>().Where(item => item.Enabled))
            {
                example.PerformClick();
                var active = workspace.ActiveAnalysis ?? throw new InvalidOperationException("분석 탭이 열리지 않았습니다.");
                var run = workspace.SnapshotCommand("분석 실행") ?? throw new InvalidOperationException("분석 실행 명령이 없습니다.");
                var baseline = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                messages.Clear();
                run.PerformClick();
                if ((AnalysisPresentation.Get(active)?.ResultVersion ?? 0) <= baseline)
                {
                    log.WriteLine($"{target.Title}\t{example.Text}\t기준 입력\t\t\t{string.Join(" / ", messages)}\t\t\t\t기준 분석 실패");
                    failures++;
                    continue;
                }
                foreach (var detail in DesktopTheme.Descendants(active).OfType<FacilityDetails>()) detail.Expand();
                var editors = DesktopTheme.Descendants(active).Where(control => control is NumericUpDown ||
                    control is TextBox { ReadOnly: false } text && text.Parent is not NumericUpDown && IsNumeric(text)).ToArray();
                var grids = DesktopTheme.Descendants(active).OfType<DataGridView>().Where(grid => !grid.ReadOnly).ToArray();

                foreach (var editor in editors)
                {
                    Reveal(editor);
                    if (!editor.Visible || !editor.Enabled) continue;
                    var original = editor.Text;
                    var originalNumber = (editor as NumericUpDown)?.Value;
                    foreach (var sample in cases)
                        Probe(editor, editor.AccessibleName ?? editor.Name, sample, value => editor.Text = value,
                            () => { if (editor is NumericUpDown number) number.Value = originalNumber!.Value; editor.Text = original; });
                }
                foreach (var grid in grids)
                {
                    Reveal(grid);
                    if (!grid.Visible || !grid.Enabled) continue;
                    var numericCells = grid.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow)
                        .SelectMany(row => row.Cells.Cast<DataGridViewCell>())
                        .Where(cell => cell is DataGridViewTextBoxCell && !cell.ReadOnly && cell.Visible && IsNumericCell(cell)).ToArray();
                    foreach (var cell in numericCells)
                    {
                        if (cell.DataGridView != grid) continue;
                        var original = cell.Value;
                        foreach (var sample in cases)
                        {
                            if (cell.DataGridView != grid) break;
                            Probe(grid, $"{cell.RowIndex + 1}행 {cell.OwningColumn.HeaderText}", sample, value =>
                            {
                                grid.CurrentCell = cell;
                                cell.Value = value;
                            }, () => { if (cell.DataGridView == grid) cell.Value = original; }, cell);
                        }
                    }
                }

                void Probe(Control editor, string label, string sample, Action<string> set, Action restore, DataGridViewCell? cell = null)
                {
                    Reveal(editor);
                    messages.Clear();
                    editor.Focus();
                    var before = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                    set(sample);
                    var entry = string.Join(" / ", messages);
                    messages.Clear();
                    run.PerformClick();
                    var validation = string.Join(" / ", messages);
                    var after = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                    var inline = cell?.ErrorText ?? DesktopTheme.Descendants(active).OfType<Label>()
                        .FirstOrDefault(hint => hint.Visible && hint.AccessibleRole == AccessibleRole.Alert)?.Text ?? "";
                    var focused = editor.ContainsFocus;
                    Reveal(editor);
                    restore();
                    messages.Clear();
                    run.PerformClick();
                    var recovered = (AnalysisPresentation.Get(active)?.ResultVersion ?? 0) > after;
                    if (!recovered) failures++;
                    var result = after > before ? "계산" : validation.Length > 0 || inline.Length > 0 ? "안내" : "안내 없이 중단";
                    log.WriteLine(string.Join('\t', new[] { target.Title, example.Text ?? "", label, sample, entry, validation,
                        Clean(inline), focused ? "예" : "아니오", recovered ? "예" : "아니오", result }.Select(Clean)));
                }
            }
        }
        finally { AppMessage.Automatic = previous; }
        if (failures > 0) throw new InvalidOperationException($"입력 복구 후 재분석 실패 {failures}건");

        static void Reveal(Control control)
        {
            var pages = new Stack<TabPage>();
            for (var parent = control.Parent; parent is not null; parent = parent.Parent)
                if (parent is TabPage page) pages.Push(page);
            foreach (var page in pages)
                if (page.Parent is TabControl tabs && tabs.SelectedTab != page) tabs.SelectedTab = page;
        }

        static bool IsNumeric(TextBox editor) => decimal.TryParse(editor.Text, CultureInfo.CurrentCulture, out _) ||
            IsNumericLabel(editor.AccessibleName ?? "");
        static bool IsNumericCell(DataGridViewCell cell) => cell.Value is byte or short or int or long or decimal or double or float ||
            decimal.TryParse(Convert.ToString(cell.Value, CultureInfo.CurrentCulture), CultureInfo.CurrentCulture, out _) ||
            IsNumericLabel(cell.OwningColumn.HeaderText);
        static bool IsNumericLabel(string label) => new[] { "(m)", "(km)", "(%)", "(초)", "(km/h)", "교통량", "포화", "차로 수", "계수", "인원" }
            .Any(part => label.Contains(part, StringComparison.Ordinal));
    }
}
