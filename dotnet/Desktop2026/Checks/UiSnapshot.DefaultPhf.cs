using System.Globalization;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    internal static bool HasDefaultMark(Control editor, out Label? inlineMark)
    {
        var text = editor is NumericUpDown number ? number.Controls.OfType<TextBox>().Single() : (TextBox)editor;
        var mark = editor.Parent?.Controls.OfType<Label>().FirstOrDefault(label => label.Name == "phfDefaultMark");
        inlineMark = mark;
        return
            (mark is { Visible: true, Text: "(기본값)" } && mark.Parent!.ClientRectangle.Contains(mark.Bounds) &&
                !mark.Parent.Controls.OfType<RoundedButton>().Any(button => button.Visible && button.Bounds.IntersectsWith(mark.Bounds))) ||
            text.Controls.OfType<Label>().Any(label => label.Visible && label.Text == "(기본값)") ||
            (editor.Parent is TableLayoutPanel rows &&
                rows.GetControlFromPosition(0, rows.GetRow(editor)) is Label caption && caption.Visible &&
                caption.Text.Contains("(기본값)", StringComparison.Ordinal)) ||
            (editor.Parent?.Parent is ReferenceField frame &&
                frame.Controls.OfType<Label>().Any(label => label.Visible && label.Text == "(기본값)"));
    }

    private static async Task CaptureDefaultPhf(WorkspaceWindow workspace, int dpi, int width, Func<string, Task> capture, List<string> errors)
    {
        var tools = new[]
        {
            nameof(RoundaboutWindow), nameof(HighwayWindow), nameof(ConnectorWindow),
            nameof(WeavingWindow), nameof(MultilaneWindow), nameof(DiamondWindow),
        };
        var expected = 1m.ToString("0.00", CultureInfo.CurrentCulture);
        foreach (var tool in tools)
        {
            try
            {
                workspace.SnapshotTargets().Single(target => target.Name == tool).Open();
                var active = workspace.ActiveAnalysis!;
                var editor = DesktopTheme.Descendants(active).Single(control =>
                    control is NumericUpDown or TextBox && control.AccessibleName is "PHF" or "첨두시간계수 (PHF)" or "첨두시간계수 PHF");

                // Select the tab ancestors in outer-to-inner order, then bring the field into view.
                var pages = new Stack<TabPage>();
                for (var parent = editor.Parent; parent is not null; parent = parent.Parent)
                    if (parent is TabPage page && page.Parent is TabControl) pages.Push(page);
                foreach (var page in pages) ((TabControl)page.Parent!).SelectedTab = page;
                for (var parent = editor.Parent; parent is not null; parent = parent.Parent)
                    if (parent is ScrollableControl { AutoScroll: true } scroll) scroll.ScrollControlIntoView(editor);
                await Task.Delay(140);
                var text = editor is NumericUpDown number ? number.Controls.OfType<TextBox>().Single() : (TextBox)editor;
                var hasMark = HasDefaultMark(editor, out var inlineMark);
                if (!editor.Visible || text.Text != expected || !hasMark)
                {
                    var mark = inlineMark ?? text.Controls.OfType<Label>().FirstOrDefault(label => label.Text == "(기본값)");
                    throw new InvalidOperationException($"{tool} {dpi} DPI {width}px · 새 PHF {text.Text} 및 기본값 표시를 확인하세요. " +
                        $"라벨 Visible={mark?.Visible}, Bounds={mark?.Bounds}, 부모={mark?.Parent?.GetType().Name ?? "없음"}");
                }

                await capture($"phf-default-{dpi}-{width}-{tool}");
                if (editor is NumericUpDown numeric) numeric.Value = .91m;
                else editor.Text = .91m.ToString(CultureInfo.CurrentCulture);
                var reset = DesktopTheme.Descendants(active).OfType<RoundedButton>()
                    .Single(button => button.AccessibleName == $"{editor.AccessibleName} 기본값으로");
                if (!reset.Visible || !reset.Enabled)
                    throw new InvalidOperationException($"{tool} · PHF를 바꾼 뒤 기본값 되돌리기 버튼을 확인하세요.");
                reset.PerformClick();
                if (text.Text != expected)
                    throw new InvalidOperationException($"{tool} · PHF 되돌리기 결과는 {text.Text}입니다.");
            }
            catch (InvalidOperationException error)
            {
                errors.Add($"{tool} · {error.Message}");
            }
        }
    }
}
