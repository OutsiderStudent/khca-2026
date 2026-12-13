using System.Globalization;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task AuditNumericInputs(WorkspaceWindow workspace, string folder, string? toolName, string? examplePrefix)
    {
        var target = workspace.SnapshotTargets().Single(item => item.Name == toolName);
        workspace.Size = new Size(1280, 800);
        target.Open();
        await Task.Yield();
        using var log = File.CreateText(Path.Combine(folder, "numeric-inputs.tsv"));
        log.AutoFlush = true;
        log.WriteLine("도구\t예제\t입력\t검사값\t입력 중 창\t분석 시 창\t인라인\t입력으로 포커스\t수정 후 재분석\t결과\t확정 뒤 값\t입력 중 인라인\t오류 항목으로 포커스");
        string[] cases = ["0", "", "-1", "99999999", "1,2.3", "잘못된 입력"];
        var examples = workspace.SnapshotToolbar()?.Items.OfType<ToolStripDropDownItem>()
            .Single(item => item.Text?.Contains("편람 예제", StringComparison.Ordinal) == true && item.HasDropDownItems)
            ?? throw new InvalidOperationException("편람 예제 메뉴가 없습니다.");
        var selectedExamples = examples.DropDownItems.OfType<ToolStripMenuItem>()
            .Where(item => item.Enabled && (string.IsNullOrEmpty(examplePrefix) ||
                item.Text?.StartsWith(examplePrefix, StringComparison.Ordinal) == true)).ToArray();
        if (selectedExamples.Length == 0)
            throw new InvalidOperationException("숫자 입력 검사 범위에 해당하는 편람 예제가 없습니다.");
        var previous = AppMessage.Automatic;
        var messages = new List<string>();
        var loadingExample = false;
        var savePrompts = 0;
        AppMessage.Automatic = (text, buttons) =>
        {
            if (loadingExample && buttons == MessageBoxButtons.YesNoCancel && text == "변경한 입력값을 저장할까요?")
            {
                savePrompts++;
                return DialogResult.No;
            }
            messages.Add(Clean(text));
            return buttons == MessageBoxButtons.OK ? DialogResult.OK : DialogResult.Cancel;
        };
        var failures = 0;
        var unexpectedEntryDialogs = 0;
        var silentFailures = 0;
        var invalidErrorFocus = 0;
        try
        {
            foreach (var example in selectedExamples)
            {
                var previousAnalysis = workspace.ActiveAnalysis;
                var baseline = previousAnalysis is null ? 0 : AnalysisPresentation.Get(previousAnalysis)?.ResultVersion ?? 0;
                messages.Clear();
                savePrompts = 0;
                loadingExample = true;
                try
                {
                    var current = (ToolStripDropDownItem)workspace.SnapshotCommand("편람 예제")!;
                    current.DropDownItems[examples.DropDownItems.IndexOf(example)].PerformClick();
                }
                finally { loadingExample = false; }
                if (savePrompts > 1) throw new InvalidOperationException("다음 편람 예제를 여는 동안 저장 확인이 반복됐습니다.");
                var active = workspace.ActiveAnalysis ?? throw new InvalidOperationException("분석 탭이 열리지 않았습니다.");
                var run = workspace.SnapshotCommand("분석 실행") ?? throw new InvalidOperationException("분석 실행 명령이 없습니다.");
                if (active != previousAnalysis) baseline = 0;
                if (!PublishedSince(baseline)) AnalysisRunButton.RunImmediately(run);
                if (!PublishedSince(baseline))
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

                if (active is CorridorWindow)
                    ProbeSegments<CorridorSegmentDialog>(Member<DataGridView>(active, "inputTable"), dialog =>
                        Member<Dictionary<string, TextBox>>(dialog, "fields")
                            .Where(pair => pair.Key is not ("name" or "los")).Select(pair => (Control)pair.Value));
                if (active is MultilaneWindow)
                    ProbeSegments<MultilaneSegmentDialog>(Member<DataGridView>(active, "segmentGrid"), dialog =>
                        DesktopTheme.Descendants(dialog).Where(control => control is NumericUpDown ||
                            control is TextBox { ReadOnly: false } text && text.Parent is not NumericUpDown && IsNumeric(text)));

                void ProbeSegments<T>(DataGridView grid, Func<T, IEnumerable<Control>> fields) where T : Form
                {
                    Reveal(grid);
                    if (!grid.Visible || grid.Rows.Count == 0) return;
                    var edit = DesktopTheme.Descendants(active).OfType<Button>().Single(button => button.Visible && button.Text == "조건 편집");
                    foreach (var row in grid.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).ToArray())
                    {
                        grid.CurrentCell = row.Cells[0];
                        var results = new List<(string[] Fields, bool InputRecovered)>();
                        if (!Modal<T>(edit.PerformClick, dialog =>
                        {
                            var oldAutomatic = AppMessage.Automatic;
                            AppMessage.Automatic = (text, _) => { messages.Add(Clean(text)); return DialogResult.OK; };
                            try
                            {
                                foreach (var detail in DesktopTheme.Descendants(dialog).OfType<FacilityDetails>()) detail.Expand();
                                var apply = dialog.AcceptButton ?? throw new InvalidOperationException("소구간 적용 명령이 없습니다.");
                                foreach (var editor in fields(dialog).Where(field => field.Visible && field.Enabled).ToArray())
                                {
                                    var original = editor.Text;
                                    var originalNumber = (editor as NumericUpDown)?.Value;
                                    foreach (var sample in cases)
                                    {
                                        messages.Clear();
                                        editor.Focus();
                                        editor.Text = sample;
                                        var during = string.Join(" / ", messages);
                                        if (messages.Count > 0) unexpectedEntryDialogs++;
                                        var duringInline = VisibleInputAlert(dialog);
                                        messages.Clear();
                                        apply.PerformClick();
                                        var accepted = dialog.DialogResult == DialogResult.OK;
                                        dialog.DialogResult = DialogResult.None;
                                        var validation = string.Join(" / ", messages);
                                        var inline = VisibleInputAlert(dialog);
                                        var committed = editor.Text;
                                        var focus = editor.ContainsFocus;
                                        if (editor is NumericUpDown number) number.Value = originalNumber!.Value;
                                        editor.Text = original;
                                        messages.Clear();
                                        apply.PerformClick();
                                        var restored = dialog.DialogResult == DialogResult.OK;
                                        dialog.DialogResult = DialogResult.None;
                                        var label = $"소구간 {row.Index + 1} · {editor.AccessibleName ?? editor.Name}";
                                        if (!accepted && validation.Length == 0 && inline.Length == 0) silentFailures++;
                                        results.Add(([target.Title, example.Text ?? "", label, sample, during, validation,
                                            inline, focus ? "예" : "아니오", "", accepted ? "입력 적용" :
                                                validation.Length > 0 || inline.Length > 0 ? "안내" : "안내 없이 중단", committed, duringInline], restored));
                                    }
                                }
                            }
                            finally { AppMessage.Automatic = oldAutomatic; }
                        }))
                            throw new InvalidOperationException("소구간 편집 창이 열리지 않았습니다.");
                        var version = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                        AnalysisRunButton.RunImmediately(run);
                        var reanalyzed = (AnalysisPresentation.Get(active)?.ResultVersion ?? 0) > version;
                        foreach (var (record, restored) in results)
                        {
                            record[8] = restored && reanalyzed ? "예" : "아니오";
                            if (!restored || !reanalyzed) failures++;
                            log.WriteLine(string.Join('	', record.Select(Clean)));
                        }
                        Reveal(grid);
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
                    if (messages.Count > 0) unexpectedEntryDialogs++;
                    var entryInline = VisibleInputAlert(active, cell);
                    messages.Clear();
                    AnalysisRunButton.RunImmediately(run);
                    var validation = string.Join(" / ", messages);
                    var after = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                    var calculated = PublishedSince(before) || CachedSignalResultVisible();
                    var inline = VisibleInputAlert(active, cell);
                    var focused = editor.ContainsFocus;
                    var errorFocus = "";
                    if (active is WeavingWindow && !focused &&
                        validation.Contains("경사구간 길이 (m)는 0보다 커야 합니다.", StringComparison.Ordinal))
                    {
                        var lengthEditor = Member<NumericUpDown>(active, "gradeLength");
                        errorFocus = lengthEditor.ContainsFocus && inline.Contains(validation, StringComparison.Ordinal) ? "예" : "아니오";
                    }
                    else if (active is TwoLaneWindow && validation.Length > 0 && example.Text?.Contains("오르막차로", StringComparison.Ordinal) == true &&
                        label is "경사 끝 속도 (km/h)" or "차로 시점 (m)" or "차로 종점 (m)" or "경사 길이 (m)")
                        errorFocus = focused && inline.Length > 0 ? "예" : "아니오";
                    if (errorFocus == "아니오") invalidErrorFocus++;
                    var committed = cell is null || cell.DataGridView is null ? editor.Text : Convert.ToString(cell.Value) ?? "";
                    Reveal(editor);
                    restore();
                    messages.Clear();
                    AnalysisRunButton.RunImmediately(run);
                    var recovered = PublishedSince(after) || CachedSignalResultVisible();
                    if (!recovered) failures++;
                    var result = calculated ? "계산" : validation.Length > 0 || inline.Length > 0 ? "안내" : "안내 없이 중단";
                    if (result == "안내 없이 중단") silentFailures++;
                    log.WriteLine(string.Join('\t', new[] { target.Title, example.Text ?? "", label, sample, entry, validation,
                        inline, focused ? "예" : "아니오", recovered ? "예" : "아니오", result, committed, entryInline, errorFocus }.Select(Clean)));
                }

                bool PublishedSince(int version) => AnalysisPresentation.Get(active) is { Basis: not null } result && result.ResultVersion > version;

                bool CachedSignalResultVisible() => active is SignalWindow && messages.Count == 0 &&
                    AnalysisPresentation.Get(active) is { Basis: not null } &&
                    Member<TabControl>(active, "tabs").SelectedTab == Member<TabPage>(active, "resultPage") &&
                    Member<ToolStripButton>(active, "export").Enabled;
            }
        }
        finally { AppMessage.Automatic = previous; }
        if (failures + unexpectedEntryDialogs + silentFailures + invalidErrorFocus > 0)
            throw new InvalidOperationException(
                $"입력 복구 후 재분석 실패 {failures}건 · 입력 중 대화상자 {unexpectedEntryDialogs}건 · 안내 없이 분석 중단 {silentFailures}건 · 오류 입력 포커스 실패 {invalidErrorFocus}건");

        static string VisibleInputAlert(Control view, DataGridViewCell? gridCell = null) =>
            gridCell?.ErrorText is { Length: > 0 } cellMessage ? cellMessage : string.Join(" / ", DesktopTheme.Descendants(view)
                .OfType<Label>().Where(hint => hint.Visible && hint.AccessibleRole == AccessibleRole.Alert)
                .Select(hint => hint.Text).Where(text => text.Length > 0).Distinct());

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
