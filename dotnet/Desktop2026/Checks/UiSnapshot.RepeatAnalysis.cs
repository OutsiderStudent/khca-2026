using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task RepeatAnalysis(WorkspaceWindow workspace, string output, string? only)
    {
        workspace.Size = new Size(1280, 800);
        using var report = File.CreateText(Path.Combine(output, "repeat-analysis.tsv"));
        report.AutoFlush = true;
        report.WriteLine("도구\t입력 항목\t명령 클릭\t키 조합\t편집 입력\t시간(ms)\t결과");
        var scratch = Directory.CreateTempSubdirectory("khca-repeat-");
        var targets = workspace.SnapshotTargets().Where(target => only is null ? target.Name != nameof(GradeWindow) : target.Name == only).ToArray();
        if (targets.Length == 0) throw new ArgumentException("반복 분석 검사 도구를 찾을 수 없습니다.");
        var failures = new List<string>();
        foreach (var target in targets)
        {
            var extension = HighwayFiles.IsProjectPath("합성.khca26") ? "khca26" : "khcm26";
            var project = Path.Combine(scratch.FullName, $"합성 ~ {target.Name}.{extension}");
            var export = Path.Combine(scratch.FullName, $"재분석 {target.Name}.xlsx");
            var timer = new Stopwatch();
            var clicks = 0;
            var keystrokes = 0;
            var edits = 0;
            var label = "";
            try
            {
                target.Open();
                await Task.Delay(100);
                var examples = workspace.SnapshotToolbar()?.Items.OfType<ToolStripDropDownItem>()
                    .Single(item => item.Text?.Contains("편람 예제", StringComparison.Ordinal) == true && item.HasDropDownItems)
                    ?? throw new InvalidOperationException("편람 예제 메뉴를 찾을 수 없습니다.");
                examples.DropDownItems.OfType<ToolStripMenuItem>().First(item => item.Enabled).PerformClick();
                FileCommand(Command("저장").PerformClick, project, KeysToDialog);
                if (!File.Exists(project)) throw new IOException("검사용 파일이 저장되지 않았습니다.");
                workspace.ActiveAnalysis!.Close();

                clicks = keystrokes = 0;
                timer.Start();
                FileCommand(workspace.OpenDocument, project, KeysToDialog);
                clicks++;
                var openTimeout = Stopwatch.StartNew();
                while (workspace.ProjectOpenPending && openTimeout.Elapsed < TimeSpan.FromSeconds(10))
                    await Task.Delay(10);
                if (workspace.ProjectOpenPending) throw new InvalidOperationException("파일 열기가 10초 안에 완료되지 않았습니다.");
                var active = workspace.ActiveAnalysis;
                if (active?.GetType().Name != target.Name)
                    throw new InvalidDataException("파일이 지정한 도구에서 열리지 않았습니다.");
                await Task.Yield();

                switch (active)
                {
                    case CorridorWindow:
                        EditSegment<CorridorSegmentDialog>(Member<DataGridView>(active, "inputTable"),
                            dialog => Member<Dictionary<string, TextBox>>(dialog, "fields")["main"], "본선 진입 교통량");
                        break;
                    case MultilaneWindow:
                        EditSegment<MultilaneSegmentDialog>(Member<DataGridView>(active, "segmentGrid"),
                            dialog => Member<NumericUpDown>(dialog, "volume"), "소구간 교통량");
                        break;
                    default:
                        var (editor, cell, fieldLabel) = RepeatInput(active);
                        label = fieldLabel;
                        EditValue(editor, cell);
                        break;
                }
                edits++;

                var before = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                var analyze = Command("분석 실행");
                if (analyze is not AnalysisRunButton) throw new InvalidOperationException("공용 분석 실행 명령이 연결되지 않았습니다.");
                await ClickAnalysisCommand(analyze);
                clicks++;
                if (AnalysisPresentation.Get(active) is not { Basis: not null } result || result.ResultVersion <= before)
                    throw new InvalidOperationException("교통량 수정 뒤 새 결과가 생성되지 않았습니다.");
                FileCommand(Command("분석지 내보내기").PerformClick, export, KeysToDialog);
                clicks++;
                var exportTimeout = Stopwatch.StartNew();
                while (!File.Exists(export) && exportTimeout.Elapsed < TimeSpan.FromSeconds(10))
                    await Task.Delay(30);
                if (!File.Exists(export) || new FileInfo(export).Length == 0)
                    throw new IOException("분석지가 생성되지 않았습니다.");
                timer.Stop();
                var toast = DesktopTheme.Descendants(workspace).OfType<AnalysisToast>()
                    .FirstOrDefault(notice => notice.Visible && notice.AccessibleName == "분석지를 저장했습니다.");
                for (var attempt = 0; toast is null && attempt < 30; attempt++)
                {
                    await Task.Delay(30);
                    toast = DesktopTheme.Descendants(workspace).OfType<AnalysisToast>()
                        .FirstOrDefault(notice => notice.Visible && notice.AccessibleName == "분석지를 저장했습니다.");
                }
                if (toast is null || !DesktopTheme.Descendants(toast).OfType<Button>().Select(button => button.Text)
                    .SequenceEqual(new[] { "열기", "폴더 열기" }))
                    throw new InvalidOperationException("분석지 저장 알림에 열기와 폴더 열기가 있어야 합니다.");
                toast.Dispose();
                Write("통과");
            }
            catch (Exception error) when (error is IOException or InvalidDataException or InvalidOperationException or ArgumentException)
            {
                failures.Add(target.Title);
                Write(error.Message);
            }

            void Press(string keys) { SendKeys.SendWait(keys); keystrokes++; }
            void Reveal(Control editor)
            {
                var pages = new Stack<TabPage>();
                for (var current = editor.Parent; current is not null; current = current.Parent)
                    if (current is TabPage page) pages.Push(page);
                foreach (var page in pages)
                {
                    if (page.Parent is not TabControl tabs || tabs.SelectedTab == page) continue;
                    tabs.SelectedTab = page;
                    clicks++;
                }
            }
            void EditValue(Control editor, DataGridViewCell? cell)
            {
                Reveal(editor);
                if (!editor.Focus()) throw new InvalidOperationException($"{label}에 포커스를 줄 수 없습니다.");
                clicks++;
                var previous = editor is NumericUpDown number ? number.Value.ToString(CultureInfo.CurrentCulture)
                    : Convert.ToString(cell?.Value ?? editor.Text, CultureInfo.CurrentCulture) ?? "";
                if (cell is not null)
                {
                    var grid = cell.DataGridView!;
                    grid.CurrentCell = cell;
                    if (!grid.BeginEdit(selectAll: true)) throw new InvalidOperationException("표 입력 칸을 편집할 수 없습니다.");
                }
                if (!decimal.TryParse(previous, NumberStyles.Number, CultureInfo.CurrentCulture, out var parsed))
                    parsed = 0;
                Paste((parsed + 1).ToString(CultureInfo.CurrentCulture));
                if (cell is not null && !cell.DataGridView!.EndEdit())
                    throw new InvalidOperationException("표 입력 변경이 반영되지 않았습니다.");
            }
            void EditSegment<T>(DataGridView grid, Func<T, Control> editor, string description) where T : Form
            {
                label = description;
                Reveal(grid);
                if (grid.Rows.Count == 0) throw new InvalidOperationException("편집할 소구간이 없습니다.");
                grid.CurrentCell = grid[0, 0];
                clicks++;
                var edit = DesktopTheme.Descendants(grid.FindForm()!).OfType<Button>()
                    .Single(button => button.Visible && button.Text == "조건 편집");
                clicks++;
                if (!Modal<T>(edit.PerformClick, dialog =>
                {
                    EditValue(editor(dialog), null);
                    dialog.AcceptButton!.PerformClick();
                    clicks++;
                    if (dialog.DialogResult != DialogResult.OK)
                        throw new InvalidOperationException("소구간 교통량 변경이 적용되지 않았습니다.");
                }, DialogResult.OK)) throw new InvalidOperationException("소구간 편집 창이 열리지 않았습니다.");
            }
            void Paste(string text)
            {
                Clipboard.SetText(text);
                Press("^a");
                Press("^v");
            }
            void KeysToDialog(string path)
            {
                Press("%n");
                Paste(path);
                Press("{ENTER}");
            }
            void Write(string result) => report.WriteLine(FormattableString.Invariant(
                $"{target.Title}\t{label}\t{clicks}\t{keystrokes}\t{edits}\t{timer.Elapsed.TotalMilliseconds:0.0}\t{Clean(result)}"));
        }
        if (only is null || only == nameof(SignalWindow)) VerifyLongProjectPaths(scratch.FullName, output);
        if (failures.Count > 0) throw new InvalidOperationException($"반복 분석 실패: {string.Join(", ", failures)}");

        ToolStripItem Command(string text) => workspace.SnapshotCommand(text) ??
            throw new InvalidOperationException($"{text} 명령이 없습니다.");
    }

    private static void VerifyLongProjectPaths(string scratch, string output)
    {
        var directory = scratch;
        while (directory.Length < 300)
            directory = Path.Combine(directory, "합성 대안 ~ " + new string('가', 38));
        Directory.CreateDirectory(directory);
        using var report = File.CreateText(Path.Combine(output, "project-path-roundtrip.tsv"));
        report.AutoFlush = true;
        report.WriteLine("입력 확장자\t경로 길이\t저장 확장자\t입력 같음\t계산 같음");
        var example = SignalExamples.ManualIntersection() with { Name = "합성 4지 긴 경로" };
        var supportsNewExtension = HighwayFiles.IsProjectPath("합성.khca26");
        var nativeExtension = supportsNewExtension ? "khca26" : "khcm26";
        var extensions = supportsNewExtension ? new[] { "khcm26", "khca26", "khcs" } : new[] { "khcm26", "khcs" };
        var json = new JsonSerializerOptions { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };
        var failures = new List<string>();
        foreach (var extension in extensions)
        {
            var source = Path.Combine(directory, $"합성 ~ 다시 열기.{extension}");
            var native = Path.Combine(directory, $"합성 ~ 보존 {extension}.{nativeExtension}");
            if (extension == "khcs") SignalFiles.WriteOfficial(source, example);
            else SignalFiles.Write(source, example);
            var input = SignalFiles.ReadForAnalysis(source);
            var previous = SignalAnalysis.Calculate(input);
            SignalFiles.Write(native, input);
            var reopened = SignalFiles.ReadForAnalysis(native);
            var sameInput = JsonSerializer.Serialize(input, json) == JsonSerializer.Serialize(reopened, json);
            var sameResult = JsonSerializer.Serialize(previous, json) == JsonSerializer.Serialize(SignalAnalysis.Calculate(reopened), json);
            report.WriteLine($"{extension}\t{source.Length}\t{Path.GetExtension(native)}\t{sameInput}\t{sameResult}");
            if (!sameInput || !sameResult) failures.Add(extension);
        }
        if (failures.Count > 0)
            throw new InvalidOperationException($"긴 합성 경로의 입력 또는 분석 결과를 보존하지 못했습니다. {string.Join(", ", failures)}");
    }

    private static void FileCommand(Action command, string path, Action<string> enterPath)
    {
        using var watcher = new System.Windows.Forms.Timer { Interval = 150 };
        var entered = false;
        var ticks = 0;
        watcher.Tick += (_, _) =>
        {
            ticks++;
            var window = GetForegroundWindow();
            GetWindowThreadProcessId(window, out var process);
            var name = new StringBuilder(32);
            GetClassName(window, name, name.Capacity);
            if (process != Environment.ProcessId || name.ToString() != "#32770") return;
            if (!entered)
            {
                entered = true;
                enterPath(path);
            }
            else if (ticks >= 40)
            {
                watcher.Stop();
                SendKeys.SendWait("{ESC}");
            }
        };
        watcher.Start();
        command();
        watcher.Stop();
        if (!entered) throw new InvalidOperationException("파일 대화상자가 열리지 않았습니다.");
    }

    private static (Control Editor, DataGridViewCell? Cell, string Label) RepeatInput(Form analysis) => analysis switch
    {
        HighwayWindow or TwoLaneWindow => Field(Member<NumericUpDown>(analysis, "volume"), "교통량"),
        WeavingWindow => Field(Member<NumericUpDown>(analysis, "through"), "본선 직진 교통량"),
        ConnectorWindow => Field(Member<NumericUpDown[][]>(analysis, "traffic")[0][0], "본선 교통량"),
        DiamondWindow => Column(Member<DataGridView>(analysis, "traffic"), 2, "직진 교통량"),
        ArterialWindow => Column(Member<DataGridView>(analysis, "samples"), 1, "조사 통행시간 · 교통량 입력 없음"),
        BicycleWindow => Column(Member<DataGridView>(analysis, "traffic"), 3, "방향·수단별 교통량"),
        PedestrianWindow => Field(Member<(Label Caption, TextBox Box)>(analysis, "people").Box, "보행량"),
        TransitWindow => Column(Member<DataGridView>(analysis, "stops"), 1, "승차 인원"),
        SignalWindow => Column(Member<TrafficVolumeGrid>(analysis, "volumeMatrix"), 2, "접근로 직진 교통량"),
        UnsignalizedWindow => Column(Member<DataGridView>(analysis, "approachVolumes"), 1, "접근로 직진 교통량"),
        RoundaboutWindow => Column(Member<DataGridView>(analysis, "traffic"), 0, "접근로 교통량"),
        _ => throw new ArgumentException("측정 대상 입력을 찾을 수 없습니다."),
    };

    private static (Control, DataGridViewCell?, string) Field(Control editor, string label) => (editor, null, label);

    private static (Control, DataGridViewCell?, string) Column(DataGridView grid, int preferred, string label)
    {
        var cells = grid.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow)
            .SelectMany(row => row.Cells.Cast<DataGridViewCell>())
            .Where(cell => cell.Visible && !cell.ReadOnly && cell is DataGridViewTextBoxCell).ToArray();
        var cell = cells.FirstOrDefault(cell => cell.ColumnIndex == preferred) ??
            throw new InvalidOperationException($"{label} 열에 편집할 수 있는 행이 없습니다.");
        return (grid, cell, label);
    }

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out int processId);
}
