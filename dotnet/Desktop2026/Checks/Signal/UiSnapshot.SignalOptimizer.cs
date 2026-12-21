using System.Reflection;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void CheckSignalOptimizer(WorkspaceWindow workspace, SignalWindow signal, int dpi, int width,
        string folder, StringBuilder log)
    {
        var input = SignalExamples.Protected();
        var build = typeof(SignalWindow).GetMethod("BuildTimingComparison", BindingFlags.Instance | BindingFlags.NonPublic)!;
        using var comparison = (Form)build.Invoke(signal, [input, SignalAnalysis.Optimize(input)])!;
        DesktopTheme.Apply(comparison);
        var reduced = AppSettings.ReduceMotion;
        try
        {
            AppSettings.ReduceMotion = width == 1024;
            Require(Modal<Form>(() => comparison.ShowDialog(workspace), dialog =>
            {
                dialog.ClientSize = new Size(dialog.LogicalToDeviceUnits(width == 1280 ? 870 : 730),
                    Math.Min(dialog.ClientSize.Height, dialog.LogicalToDeviceUnits(width == 1280 ? 640 : 500)));
                Require(dialog.DeviceDpi == dpi && !DesktopTheme.Descendants(dialog).OfType<TabControl>().Any(),
                    "The comparison uses the active DPI and has no phase tabs");
                if (dpi == 144) CheckDialogControls(dialog, message => Require(false, message));
                var cycle = (NumericUpDown)dialog.Controls.Find("requestedCycle", true).Single();
                var limit = (NumericUpDown)dialog.Controls.Find("maxApproachDelayIncrease", true).Single();
                Require(cycle.Parent!.Left == limit.Parent!.Left && !cycle.Enabled && !limit.Enabled, "The two disabled numeric editors align");
                Require(cycle.Controls.OfType<TextBoxBase>().All(child => child.BackColor == cycle.BackColor) &&
                    (!DesktopTheme.CustomColors || !cycle.Visible),
                    "Disabled native editor is hidden and the frame owns the entire fill");
                if (dpi == 144)
                    Require(cycle.Parent.Width >= TextRenderer.MeasureText("100.0", cycle.Font).Width + dialog.LogicalToDeviceUnits(16),
                        "검토 주기 100.0과 양쪽 여백 확보");
                var toggle = (ToggleSwitch)dialog.Controls.Find("changeCycle", true).Single();
                Require(toggle.Boxed && toggle.Focus(), "상자형 검토 주기 지정 토글에 포커스 이동");
                SendKeys.SendWait(" ");
                Require(toggle.Checked && cycle.Enabled, "Space로 검토 주기 입력 활성화");
                SendKeys.SendWait("{TAB}");
                Require(cycle.Enabled && cycle.ContainsFocus, "Space enables the editor and Tab moves into it");
                Save(dialog, folder, $"optimizer-comparison-{dpi}-{width}", log, includePopups: true);
                var search = DesktopTheme.Descendants(dialog).OfType<Button>().Single(button => button.Text == "주기 범위 검색");
                Require(Modal<Form>(search.PerformClick, range =>
                {
                    range.ClientSize = new Size(range.LogicalToDeviceUnits(width == 1280 ? 820 : 710),
                        Math.Min(range.ClientSize.Height, range.LogicalToDeviceUnits(width == 1280 ? 550 : 460)));
                    var grid = (DataGridView)range.Controls.Find("cycleTrials", true).Single();
                    Require(range.DeviceDpi == dpi && grid.RowCount == 0 && grid.Columns[4].AutoSizeMode == DataGridViewAutoSizeColumnMode.Fill,
                        "The empty trial grid uses the full width at the active DPI");
                    Require(DesktopTheme.Descendants(range).OfType<Label>().Any(label => label.Visible &&
                        label.Text == "주기 범위를 정하고 검색을 누르세요."), "The range dialog explains its initial state");
                    var close = (Button)range.CancelButton!;
                    var searchButton = DesktopTheme.Descendants(range).OfType<Button>().Single(button => button.Text == "검색");
                    var field = (NumericUpDown)range.Controls.Find("firstCycle", true).Single();
                    field.Focus();
                    foreach (var nextName in new[] { "lastCycle", "cycleInterval" })
                    {
                        SendKeys.SendWait("{TAB}");
                        Require(range.Controls.Find(nextName, true).Single().ContainsFocus,
                            $"Tab reaches {nextName} in the search dialog");
                    }
                    SendKeys.SendWait("{TAB}");
                    Require(searchButton.Focused, "Tab reaches Search after the three number fields");
                    Require(Math.Abs(field.Parent!.Height - searchButton.Height) <= range.LogicalToDeviceUnits(2),
                        "The numeric fields and search buttons have the same height");
                    if (dpi == 144)
                    {
                        CheckDialogControls(range, message => Require(false, message));
                        foreach (var name in new[] { "firstCycle", "lastCycle", "cycleInterval" })
                        {
                            var number = (NumericUpDown)range.Controls.Find(name, true).Single();
                            Require(number.Controls.OfType<TextBoxBase>().Single().ClientSize.Width >= TextRenderer.MeasureText("115.0", number.Font).Width,
                                $"{name}에 115.0 전체 표시");
                        }
                        var footer = range.Controls.Find("cycleFooter", true).Single();
                        var buttons = DesktopTheme.Descendants(footer).OfType<Button>().ToArray();
                        Require(buttons.Length == 4 && buttons.All(button => button.Visible &&
                            range.ClientRectangle.Contains(range.RectangleToClient(button.RectangleToScreen(button.ClientRectangle)))),
                            "주기 검색 하단 버튼 네 개가 창 안에 표시됨");
                    }
                    var closeBounds = range.RectangleToClient(close.RectangleToScreen(close.ClientRectangle));
                    var gridBounds = range.RectangleToClient(grid.RectangleToScreen(grid.ClientRectangle));
                    Require(close.Visible && close.Width > 0 && close.Height > 0 && range.ClientRectangle.Contains(closeBounds) &&
                        gridBounds.Bottom <= closeBounds.Top,
                        $"The close button remains visible below the grid inside the narrow dialog · " +
                        $"ClientRectangle={range.ClientRectangle}, MinimumSize={range.MinimumSize}, " +
                        $"close.Visible={close.Visible}, closeBounds={closeBounds}, cycleTrials gridBounds={gridBounds}, " +
                        $"footer.Bounds={close.Parent?.Bounds}, details.Bounds={range.Controls.Find("cycleDetails", true).FirstOrDefault()?.Bounds}");
                    var approaches = (DataGridView)range.Controls.Find("cycleApproaches", true).Single();
                    Require(approaches.ScrollBars is ScrollBars.Both or ScrollBars.Vertical,
                        "주기별 접근로 표에서 마지막 행까지 세로 스크롤 가능");
                    Save(range, folder, $"optimizer-range-{dpi}-{width}", log, includePopups: true);
                }), "The range search is available from comparison");
            }), "Signal timing comparison opens");
        }
        finally { AppSettings.ReduceMotion = reduced; }
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
