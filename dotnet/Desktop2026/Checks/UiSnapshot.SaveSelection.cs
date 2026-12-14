using System.Text;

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
                Require(list.GetItemRectangle(0).Height == list.LogicalToDeviceUnits(32), "Save choices use the common row height");
                Save(dialog, folder, $"save-selection-{dpi}-{count}", log, includePopups: true);
            }, DialogResult.OK), "The grouped save dialog appeared");
            Require(selection.DialogResult == DialogResult.OK && selection.SelectedIndices.SequenceEqual(wanted),
                "The save dialog returns only the tab indices approved for saving");
        }
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
