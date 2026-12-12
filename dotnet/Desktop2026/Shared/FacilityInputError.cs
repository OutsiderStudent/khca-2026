using System.Runtime.CompilerServices;

namespace Khcm.Desktop;

internal sealed class FacilityInputError(string message, Control field, DataGridViewCell? cell = null) : ArgumentException(message)
{
    private static readonly ConditionalWeakTable<Control, Label> Hints = new();
    private static readonly ConditionalWeakTable<Control, ErrorPresentation> HighlightedFields = new();

    private sealed class InlineHint : Label
    {
        private readonly MotionClock reveal;

        internal InlineHint()
        {
            reveal = new MotionClock(Invalidate, animateTabs: true, owner: this, sampleInCapture: true);
        }

        internal double Progress => reveal.At(MotionClock.Short, 0, MotionClock.Out);
        internal void Start() => reveal.Start(MotionClock.Short);

        protected override void OnPaint(PaintEventArgs e)
        {
            var progress = Progress;
            if (progress >= 1)
            {
                base.OnPaint(e);
                return;
            }

            var bounds = ClientRectangle;
            bounds.Y -= (int)Math.Round(DesktopTheme.Px(this, 4) * (1 - progress));
            var color = DesktopTheme.Blend(Parent?.BackColor ?? DesktopTheme.Surface, ForeColor, progress);
            TextRenderer.DrawText(e.Graphics, Text, Font, bounds, color, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) reveal.Dispose();
            base.Dispose(disposing);
        }
    }

    private sealed class ErrorPresentation(Control field) : IDisposable
    {
        private readonly MotionClock shake = new(() =>
        {
            field.Invalidate();
            field.Parent?.Invalidate();
        }, animateTabs: true, owner: field);

        internal void Start() => shake.Start(MotionClock.Normal);

        internal int Offset(Control editor)
        {
            var t = shake.At(MotionClock.Normal, 0, new MotionClock.Curve(0, 0, 1, 1));
            return (int)Math.Round(DesktopTheme.Px(editor, 4) * Math.Sin(2 * Math.PI * t));
        }

        public void Dispose() => shake.Dispose();
    }

    private sealed class ErrorScroll : IDisposable
    {
        private readonly ScrollableControl pane;
        private readonly Control field;
        private readonly Point start;
        private readonly Point destination;
        private readonly MotionClock motion;
        private Point last;

        internal ErrorScroll(ScrollableControl pane, Control field, Point start, Point destination)
        {
            this.pane = pane;
            this.field = field;
            this.start = start;
            this.destination = destination;
            motion = new MotionClock(Draw, animateTabs: true, owner: field, sampleInCapture: true);
            motion.Start(MotionClock.Normal);
            if (motion.At(MotionClock.Normal, 0, MotionClock.Out) >= 1)
            {
                motion.Dispose();
                return;
            }

            pane.AutoScrollPosition = new Point(-start.X, -start.Y);
            last = pane.AutoScrollPosition;
            field.KeyDown += FinishWithInput;
            field.Disposed += Cleanup;
            pane.Disposed += Cleanup;
        }

        private void Draw()
        {
            if (!field.ContainsFocus || pane.AutoScrollPosition != last)
            {
                Dispose();
                return;
            }

            var progress = motion.At(MotionClock.Normal, 0, MotionClock.Out);
            pane.AutoScrollPosition = new Point(
                (int)Math.Round(-start.X + (start.X - destination.X) * progress),
                (int)Math.Round(-start.Y + (start.Y - destination.Y) * progress));
            last = pane.AutoScrollPosition;
            if (progress >= 1) Dispose();
        }

        private void FinishWithInput(object? sender, KeyEventArgs e)
        {
            pane.AutoScrollPosition = new Point(-destination.X, -destination.Y);
            Dispose();
        }

        private void Cleanup(object? sender, EventArgs e) => Dispose();

        public void Dispose()
        {
            field.KeyDown -= FinishWithInput;
            field.Disposed -= Cleanup;
            pane.Disposed -= Cleanup;
            motion.Dispose();
        }
    }

    internal FacilityInputError(string message, DataGridViewCell cell) : this(message, cell.DataGridView!, cell) { }

    internal static bool HasInlineError(Control editor) => HighlightedFields.TryGetValue(editor, out _);

    internal static int OutlineOffset(Control editor) => HighlightedFields.TryGetValue(editor, out var appearance)
        ? appearance.Offset(editor) : 0;

    internal static double? HintProgress(Control field)
        => Hints.TryGetValue((Control?)field.FindForm() ?? field, out var hint) && hint is InlineHint inline ? inline.Progress : null;

    internal void FocusField()
    {
        var pages = new Stack<TabPage>();
        var disclosures = new Stack<FacilityDetails>();
        for (var parent = field.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is TabPage page) pages.Push(page);
            if (parent is FacilityDetails details) disclosures.Push(details);
        }
        foreach (var page in pages)
            if (page.Parent is TabControl tabs && page.Enabled) tabs.SelectedTab = page;
        foreach (var details in disclosures) details.Expand();

        var scope = (Control?)field.FindForm() ?? field;
        if (Hints.TryGetValue(scope, out var previous)) previous.Dispose();
        Hints.Remove(scope);
        var host = AutoHideScroll.LayoutHost(field);
        InlineHint? addedHint = null;
        if (host.Parent is { } parentControl)
        {
            var hint = addedHint = new InlineHint
            {
                Text = Message, AutoSize = true, ForeColor = DesktopTheme.CustomColors ? Color.Firebrick : SystemColors.WindowText,
                MaximumSize = new Size(Math.Max(100, parentControl.ClientSize.Width - 20), 0),
                Margin = new Padding(5, 2, 5, 6), AccessibleName = Message, AccessibleRole = AccessibleRole.Alert,
                UseMnemonic = false,
            };
            Hints.Add(scope, hint);
            var appearance = new ErrorPresentation(field);
            HighlightedFields.Remove(field);
            HighlightedFields.Add(field, appearance);
            field.Invalidate();
            field.Parent?.Invalidate();
            hint.Disposed += (_, _) =>
            {
                HighlightedFields.Remove(field);
                appearance.Dispose();
                if (!field.IsDisposed) field.Invalidate();
                field.Parent?.Invalidate();
            };
            if (parentControl is TableLayoutPanel table && table.GetRow(host) >= 0)
            {
                var row = table.GetRow(host) + 1;
                table.SuspendLayout();
                foreach (Control control in table.Controls)
                    if (table.GetRow(control) >= row) table.SetRow(control, table.GetRow(control) + 1);
                table.Controls.Add(hint, 0, row);
                table.SetColumnSpan(hint, table.ColumnCount);
                table.ResumeLayout();
                hint.Disposed += (_, _) =>
                {
                    if (table.Disposing || table.IsDisposed) return;
                    foreach (Control control in table.Controls)
                        if (control != hint && table.GetRow(control) > row) table.SetRow(control, table.GetRow(control) - 1);
                };
            }
            else
            {
                hint.Dock = DockStyle.Bottom;
                parentControl.Controls.Add(hint);
                hint.SendToBack();
            }

            void Dismiss()
            {
                Hints.Remove(scope);
                hint.Dispose();
            }
            if (field is TextBoxBase text)
            {
                void Changed(object? sender, EventArgs e) => Dismiss();
                text.TextChanged += Changed;
                hint.Disposed += (_, _) => text.TextChanged -= Changed;
            }
            if (field is NumericUpDown number)
            {
                void Changed(object? sender, EventArgs e) => Dismiss();
                number.ValueChanged += Changed;
                hint.Disposed += (_, _) => number.ValueChanged -= Changed;
            }
            if (field is DataGridView grid)
            {
                void Changed(object? sender, DataGridViewCellEventArgs e) => Dismiss();
                void Added(object? sender, DataGridViewRowsAddedEventArgs e) => Dismiss();
                grid.CellValueChanged += Changed;
                grid.RowsAdded += Added;
                hint.Disposed += (_, _) =>
                {
                    grid.CellValueChanged -= Changed;
                    grid.RowsAdded -= Added;
                    if (cell is not null && !grid.Disposing && !grid.IsDisposed) cell.ErrorText = "";
                };
            }
        }

        if (cell?.DataGridView is { } owner && cell.Visible)
        {
            cell.ErrorText = Message;
            owner.CurrentCell = cell;
        }
        ScrollableControl? nearest = null;
        var previousScroll = Point.Empty;
        for (var parent = host.Parent; parent is not null; parent = parent.Parent)
            if (parent is ScrollableControl { AutoScroll: true } scrolling)
            {
                var before = scrolling.AutoScrollPosition;
                scrolling.ScrollControlIntoView(host);
                if (nearest is null && scrolling.AutoScrollPosition != before)
                {
                    nearest = scrolling;
                    previousScroll = before;
                }
            }
        field.Focus();
        if (nearest is not null && field.ContainsFocus && MotionClock.Allowed && nearest.AutoScrollPosition != previousScroll)
            _ = new ErrorScroll(nearest, field, previousScroll, nearest.AutoScrollPosition);
        addedHint?.Start();
        if (HighlightedFields.TryGetValue(field, out var motion)) motion.Start();
    }
}
