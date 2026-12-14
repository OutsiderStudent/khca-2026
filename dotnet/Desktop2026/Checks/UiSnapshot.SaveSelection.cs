using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void CheckSaveSelection(WorkspaceWindow workspace, int dpi, string folder, StringBuilder log)
    {
        foreach (var count in new[] { 1, 2, 5 })
        {
            using var selection = new WorkspaceSaveSelection(Enumerable.Range(1, count).Select(index => $"신호교차로 · 변경안 {index}").ToArray());
            var wanted = count == 1 ? Array.Empty<int>() : new[] { 0 };
            Require(Modal<WorkspaceSaveSelection>(() => selection.ShowDialog(workspace), dialog =>
            {
                var list = DesktopTheme.Descendants(dialog).OfType<CheckedListBox>().Single();
                var all = DesktopTheme.Descendants(dialog).OfType<CheckBox>().Single(check => check.Text == "전체 선택");
                var confirm = (Button)dialog.AcceptButton!;
                Require(dialog.DeviceDpi == dpi && all.CheckState == CheckState.Checked && list.CheckedItems.Count == count,
                    "The grouped save opens at the workspace DPI with every tab checked");
                Require(confirm.Text == $"{count}개 저장 후 닫기", "The save button shows the number of checked tabs");
                all.Focus();
                SendKeys.SendWait(" ");
                Require(list.CheckedItems.Count == 0 && confirm.Text == "저장하지 않고 닫기",
                    "Space on the master checkbox clears the selection");
                list.SelectedIndex = 0;
                list.Focus();
                SendKeys.SendWait("^a");
                Require(list.CheckedItems.Count == count && all.CheckState == CheckState.Checked,
                    "Ctrl+A checks all of the tabs");
                for (var index = count - 1; index >= wanted.Length; index--)
                {
                    list.SelectedIndex = index;
                    SendKeys.SendWait(" ");
                }
                Require(dialog.SelectedIndices.SequenceEqual(wanted) &&
                    all.CheckState == (count == 1 ? CheckState.Unchecked : CheckState.Indeterminate),
                    "Space changes the selected row and updates the master checkbox");
                list.TopIndex = 0;
                Save(dialog, folder, $"save-selection-{dpi}-{count}", log, includePopups: true);
                var row = list.GetItemRectangle(0);
                Require(row.Height == list.LogicalToDeviceUnits(32),
                    $"Save choices at {dpi} dpi ({count} tabs): row {row.Height}, expected {list.LogicalToDeviceUnits(32)}, view {list.ClientSize.Height}");
            }, DialogResult.OK), "The grouped save dialog appeared");
            Require(selection.DialogResult == DialogResult.OK && selection.SelectedIndices.SequenceEqual(wanted),
                "The save dialog returns only the tab indices approved for saving");
        }
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }

    private static async Task CheckWorkspaceSaveResults(string folder, StringBuilder log)
    {
        var inputs = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"KHCA-SaveChoices-{Guid.NewGuid():N}"));
        var originalChoice = AppMessage.Automatic;
        var example = SignalExamples.ManualIntersection();
        try
        {
            foreach (var count in new[] { 1, 2, 5 })
            {
                using var windows = new AnalysisWindows();
                windows.Start(null);
                using var workspace = (WorkspaceWindow)windows.MainForm!;
                workspace.Show();
                var group = inputs.CreateSubdirectory(count.ToString());
                var files = Enumerable.Range(0, count).Select(index =>
                    Path.Combine(group.FullName, $"원본 {index}.khca26")).ToArray();
                foreach (var file in files) SignalFiles.Write(file, example with { Name = "저장 이전" });
                await windows.OpenSelectedProjects(workspace, files, _ => { }, CancellationToken.None);
                for (var i = 0; i < files.Length; i++)
                {
                    var document = workspace.FindDocument(files[i]) ?? throw new InvalidOperationException(files[i]);
                    Member<TextBox>(document, "name").Text = $"변경안 {i}";
                }
                await Task.Yield(); // Drain the native tab layout message before closing its window.
                var expected = count switch { 1 => new[] { 0 }, 2 => Array.Empty<int>(), _ => new[] { 0, 3 } };
                if (count == 1)
                {
                    AppMessage.Automatic = (_, _) => DialogResult.Yes;
                    workspace.Close();
                }
                else
                {
                    if (!Modal<WorkspaceSaveSelection>(workspace.Close, _ => { }) || workspace.IsDisposed)
                        throw new InvalidOperationException("Cancelling the grouped dialog must keep the workspace open");
                    if (files.Any(file => SignalFiles.ReadForAnalysis(file).Name != "저장 이전"))
                        throw new InvalidOperationException("Cancelling must leave all files untouched");
                    if (!Modal<WorkspaceSaveSelection>(workspace.Close, dialog =>
                    {
                        var list = DesktopTheme.Descendants(dialog).OfType<CheckedListBox>().Single();
                        // Map the displayed row titles to the file whose input will be checked after closing.
                        for (var index = 0; index < list.Items.Count; index++)
                            list.SetItemChecked(index, expected.Any(file => list.Items[index]!.ToString()!.Contains($"변경안 {file}",
                                StringComparison.Ordinal)));
                    }, DialogResult.OK)) throw new InvalidOperationException("The grouped save dialog did not open");
                }
                if (!workspace.IsDisposed) throw new InvalidOperationException("The approved close did not finish");
                for (var i = 0; i < files.Length; i++)
                {
                    // Changing the intersection name writes a file beside the original.
                    var saved = Path.Combine(group.FullName, $"변경안 {i}.khca26");
                    if (File.Exists(saved) != expected.Contains(i) ||
                        File.Exists(saved) && SignalFiles.ReadForAnalysis(saved).Name != $"변경안 {i}" ||
                        SignalFiles.ReadForAnalysis(files[i]).Name != "저장 이전")
                        throw new InvalidOperationException($"Unexpected saved input for {count} tabs, file {i}");
                }
                log.AppendLine($"통과 · 변경 {count}개, 저장 {expected.Length}개와 나머지 원본 보존");
            }
        }
        finally
        {
            AppMessage.Automatic = originalChoice;
            inputs.Delete(recursive: true);
            File.WriteAllText(Path.Combine(folder, "log.txt"), log.ToString());
        }
    }

}
