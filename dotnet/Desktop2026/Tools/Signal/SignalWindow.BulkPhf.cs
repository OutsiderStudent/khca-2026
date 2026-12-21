using System.Globalization;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private Action? refreshCardinalBulkPhf, refreshFiveBulkPhf;
    private (DataGridViewCell[] Cells, object?[] Before, string Applied)? bulkPhfUndo;

    private Control BuildBulkPhf(Func<DataGridViewCell[]> activeCells, ReferenceField phf, bool five = false)
    {
        var field = new TextBox { AccessibleName = "PHF 일괄 적용", PlaceholderText = "접근로별" };
        var apply = new RoundedButton { Text = "모든 접근로에 적용", AutoSize = true };
        var undo = new RoundedButton { Text = "일괄 적용 취소", AutoSize = true };
        var flow = FieldFlow();
        var input = new ReferenceField("PHF 일괄 적용", field, 0) { Width = DesktopTheme.Px(flow, 152) };
        flow.Controls.AddRange([input, apply, undo]);
        void AlignButtons()
        {
            var frame = field.Parent!;
            var height = DesktopTheme.Px(field, DesktopTheme.ControlHeight);
            var top = input.Margin.Top + frame.Top + Math.Max(0, (frame.Height - height) / 2);
            var margin = new Padding(0, top, DesktopTheme.Px(field, 8), input.Margin.Bottom);
            flow.SuspendLayout();
            try
            {
                foreach (var button in new[] { apply, undo })
                {
                    if (button.Margin != margin) button.Margin = margin;
                    if (button.MinimumSize.Height != height || button.MaximumSize.Height != height)
                    {
                        // Release the previous DPI's constraints before locking the new height.
                        button.MinimumSize = Size.Empty;
                        button.MaximumSize = new Size(0, height);
                        button.MinimumSize = new Size(0, height);
                    }
                    if (button.Height != height) button.Height = height;
                }
            }
            finally { flow.ResumeLayout(true); }
        }
        field.Parent!.SizeChanged += (_, _) => AlignButtons();
        field.Parent.LocationChanged += (_, _) => AlignButtons();
        flow.HandleCreated += (_, _) => AlignButtons();
        flow.DpiChangedAfterParent += (_, _) =>
        {
            if (flow.IsHandleCreated) flow.BeginInvoke(AlignButtons);
        };
        field.DpiChangedAfterParent += (_, _) => AlignButtons();
        AlignButtons();
        var previous = Array.Empty<(DataGridViewCell Cell, string Value)>();

        bool CanUndo(DataGridViewCell[] cells) => bulkPhfUndo is { } edit && edit.Cells.SequenceEqual(cells) &&
            cells.All(cell => Equals(cell.Value, edit.Applied));

        void Refresh()
        {
            var cells = activeCells();
            var snapshot = cells.Select(cell => (Cell: cell, Value: cell.Value?.ToString() ?? "")).ToArray();
            apply.Enabled = cells.Length > 0;
            undo.Enabled = CanUndo(cells);
            if (!undo.Enabled && bulkPhfUndo is { } edit && edit.Cells.SequenceEqual(cells))
                bulkPhfUndo = null;
            if (snapshot.SequenceEqual(previous)) return;
            previous = snapshot;
            field.Text = snapshot.Length > 0 && TryPhf(snapshot[0].Value, out var first) &&
                snapshot.All(item => TryPhf(item.Value, out var next) && next == first) ? DisplayPhf(first) : "";
            field.AccessibleDescription = field.Text.Length == 0 ? "접근로별" : "";
        }

        void Assign(DataGridViewCell[] cells, object?[] values)
        {
            loading = true;
            try
            {
                for (var i = 0; i < cells.Length; i++) cells[i].Value = values[i];
            }
            finally { loading = false; }
            Changed();
            Refresh();
        }

        apply.Click += (_, _) =>
        {
            if (!TryPhf(field.Text, out var value))
            {
                SetStatus("PHF 일괄 적용 값은 0.01~1로 입력하세요.");
                field.Focus();
                return;
            }
            var cells = activeCells();
            var format = F(value);
            if (cells.Length == 0 || cells.All(cell => TryPhf(cell.Value?.ToString(), out var current) && current == value))
                return;
            bulkPhfUndo = (cells, cells.Select(cell => cell.Value).ToArray(), format);
            Assign(cells, Enumerable.Repeat<object?>(format, cells.Length).ToArray());
            phf.PulseOutline();
            var message = $"모든 접근로에 PHF {format}을 적용했습니다.";
            SetStatus(message);
            AnalysisToast.ShowUndo(this, message, undo.PerformClick);
        };
        undo.Click += (_, _) =>
        {
            var cells = activeCells();
            if (!CanUndo(cells) || bulkPhfUndo is not { } edit) return;
            bulkPhfUndo = null;
            Assign(cells, edit.Before);
            SetStatus("PHF 일괄 적용을 취소했습니다.");
            AnalysisToast.Dismiss(this);
        };
        undo.EnabledChanged += (_, _) =>
        {
            if (!undo.Enabled && flow.Visible) AnalysisToast.Dismiss(this);
        };
        field.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            apply.PerformClick();
        };

        if (five) refreshFiveBulkPhf = Refresh;
        else refreshCardinalBulkPhf = Refresh;
        return flow;
    }

    private static string DisplayPhf(double value) =>
        value == Math.Round(value, 2) ? value.ToString("0.00", CultureInfo.CurrentCulture) : F(value);

    private static bool TryPhf(string? text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) && value is >= .01 and <= 1;
}
