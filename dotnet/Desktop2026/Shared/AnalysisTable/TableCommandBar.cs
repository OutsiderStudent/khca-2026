using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

internal enum TableCommand { Add, Copy, Delete }

// The row above an analysis table: the number of sections, the row commands and the Excel buttons.
internal sealed class TableCommandBar : Panel
{
    internal readonly Button Download = new ExcelButton(false) { Text = "엑셀 내려받기", AutoSize = false };
    internal readonly Button Upload = new ExcelButton(true) { Text = "엑셀 불러오기", AutoSize = false };
    private readonly Label count = new() { TextAlign = ContentAlignment.MiddleLeft, ForeColor = DesktopTheme.Text };
    private readonly Label selectionCount = new() { TextAlign = ContentAlignment.MiddleCenter, ForeColor = DesktopTheme.AccentText, Visible = false };
    private readonly RowButton clearChecks = new(null) { Text = "선택 해제", Visible = false };
    private readonly MotionToolTip tips = new();
    private bool fitting;
    private int selected;

    internal event Action<TableCommand>? Requested;
    internal event Action? ClearRequested;

    internal TableCommandBar(string unit)
    {
        Dock = DockStyle.Top;
        Height = 48;
        TablePaint.SetBold(count, 16);
        Controls.Add(count);
        foreach (var (command, name) in new[] { (TableCommand.Add, "추가"), (TableCommand.Copy, "복사"), (TableCommand.Delete, "삭제") })
        {
            var button = new RowButton(command) { Text = $"{unit} {name}", AutoSize = false };
            button.Click += (_, _) => Requested?.Invoke(command);
            Controls.Add(button);
        }
        clearChecks.Click += (_, _) => ClearRequested?.Invoke();
        Controls.AddRange([selectionCount, clearChecks, Download, Upload]);
        foreach (var button in Controls.OfType<Button>())
        {
            button.AccessibleName = button.Text;
            tips.SetToolTip(button, button.Text);
        }
        ClientSizeChanged += (_, _) => Fit();
        VisibleChanged += (_, _) => { if (Visible) Fit(); };
        HandleCreated += (_, _) => Fit();
        Disposed += (_, _) => tips.Dispose();
    }

    // A command of one tool, after the row commands. A narrow bar shows its symbol.
    internal Button Add(string text, string symbol, bool accent, Action action)
    {
        var button = new RowButton(null) { Text = text, AutoSize = false, AccessibleName = text, Symbol = symbol };
        if (accent) button.ForeColor = DesktopTheme.AccentText;
        button.Click += (_, _) => action();
        Controls.Add(button);
        Controls.SetChildIndex(button, Controls.GetChildIndex(selectionCount));
        tips.SetToolTip(button, text);
        Fit();
        return button;
    }

    // A table without an Excel form.
    internal void LeaveOutExcel()
    {
        Controls.Remove(Download);
        Controls.Remove(Upload);
        Disposed += (_, _) => { Download.Dispose(); Upload.Dispose(); };
        Fit();
    }

    internal void Show(string total)
    {
        count.Text = total;
        Fit();
    }

    internal void ShowChecks(int value)
    {
        selected = value;
        selectionCount.Visible = clearChecks.Visible = value > 0;
        selectionCount.Text = $"{value}개 선택";
        Fit();
    }

    // A control before the row commands, in place of the count. It takes a row of its own when the commands need the room.
    private Control? lead;

    internal void Lead(Control control)
    {
        lead = control;
        count.Visible = false;
        Controls.Add(control);
        Fit();
    }

    // Long captions, then the verb only, then symbols. A leading control moves to a row of its own before the symbols.
    internal void Fit()
    {
        if (fitting || IsDisposed || ClientSize.Width <= 0) return;
        fitting = true;
        SuspendLayout();
        try
        {
            int Px(int value) => DesktopTheme.Px(this, value);
            var items = Controls.Cast<Control>().Where(c => c != lead && (c != count || lead is null) && (selected > 0 || c != selectionCount && c != clearChecks)).ToArray();
            var width = ClientSize.Width;
            int Measure(Control c, string text) => TextRenderer.MeasureText(text,
                c is ExcelButton ? DesktopTheme.Bold(c) : c.Font, Size.Empty, TextFormatFlags.SingleLine).Width;
            string Caption(Control c, int mode)
            {
                if (c is not Button) return c.Text;
                var full = c.AccessibleName ?? c.Text;
                return mode switch { 0 => full, 1 => full[(full.IndexOf(' ') + 1)..], _ => "" };
            }
            int Desired(Control c, int mode)
            {
                if (c is not Button) return Measure(c, c.Text) + Px(4);
                if (mode == 2) return Px(32);
                return Measure(c, Caption(c, mode)) + Px(c is ExcelButton ? 52 : 28);
            }
            var leading = lead is null ? 0 : lead.GetPreferredSize(new Size(width - Px(32), Px(32))).Width + Px(24);
            var top = leading > 0 && leading + items.Sum(c => Desired(c, 1)) + Px(32 + 8 * (items.Length - 1)) > width ? Px(48) : 0;
            Height = Px(48) + top;
            lead?.SetBounds(Px(16), Px(8), top > 0 ? width - Px(32) : leading - Px(24), Px(32));
            if (top > 0) leading = 0;
            width -= leading;
            var mode = 0;
            while (mode < 2 && items.Sum(c => Desired(c, mode)) + Px(32 + 8 * (items.Length - 1)) > width) mode++;
            int gap = Px(mode == 2 ? 4 : 8), inset = Px(mode == 2 ? 4 : 16);
            var x = leading + inset;
            width += leading;
            foreach (var item in items)
            {
                if (item == Download) x = width - inset - Desired(Download, mode) - gap - Desired(Upload, mode);
                if (item is Button) item.Text = Caption(item, mode);
                var w = Desired(item, mode);
                item.SetBounds(x, top + Px(8), w, Px(32));
                x += w + gap;
            }
        }
        finally
        {
            ResumeLayout(false);
            fitting = false;
        }
    }

    private sealed class RowButton(TableCommand? command) : RoundedButton
    {
        internal string Symbol { get; init; } = "";

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Text.Length != 0) return;
            var g = e.Graphics;
            if (Symbol.Length > 0) { TablePaint.DrawText(g, Symbol, ClientRectangle, ForeColor, Font, TextFormatFlags.HorizontalCenter); return; }
            var saved = g.Save();
            g.TranslateTransform(Width / 2f, Height / 2f);
            g.ScaleTransform(DeviceDpi / 96f, DeviceDpi / 96f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(SystemInformation.HighContrast ? SystemColors.ControlText : DesktopTheme.Text, 1.5f);
            switch (command)
            {
                case TableCommand.Add: g.DrawLine(pen, -6, 0, 6, 0); g.DrawLine(pen, 0, -6, 0, 6); break;
                case TableCommand.Copy: g.DrawRectangle(pen, -3, -3, 9, 10); g.DrawLines(pen, new Point[] { new(-6, 3), new(-6, -6), new(3, -6), new(3, -4) }); break;
                case TableCommand.Delete: g.DrawLine(pen, -6, 0, 6, 0); break;
                default: g.DrawLine(pen, -5, -5, 5, 5); g.DrawLine(pen, -5, 5, 5, -5); break;
            }
            g.Restore(saved);
        }
    }

    private sealed class ExcelButton(bool importing) : RoundedButton
    {
        private int Px(int value) => DesktopTheme.Px(this, value);
        private int TextWidth => TextRenderer.MeasureText(Text, DesktopTheme.Bold(this), Size.Empty,
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;

        protected override void OnPaint(PaintEventArgs e)
        {
            if (SystemInformation.HighContrast && Text.Length > 0) { base.OnPaint(e); return; }
            var g = e.Graphics;
            g.Clear(DesktopTheme.Surface);
            var fill = !Enabled ? Color.FromArgb(139, 161, 150) : Pressed ? Color.FromArgb(15, 80, 44) :
                Hovered ? Color.FromArgb(22, 105, 58) : Color.FromArgb(29, 122, 70);
            if (SystemInformation.HighContrast) fill = SystemColors.Highlight;
            var box = new Rectangle(0, 0, Width - 1, Height - 1);
            DesktopTheme.Round(g, box, Height / 2, fill, fill);
            if (Focused && ShowFocusCues)
                DesktopTheme.Round(g, Rectangle.Inflate(box, -Px(3), -Px(3)), Height / 2, Color.Transparent, Color.White);
            var x = Text.Length == 0 ? (Width - Px(16)) / 2 : (Width - TextWidth - Px(24)) / 2;
            TextRenderer.DrawText(g, Text, DesktopTheme.Bold(this), new Rectangle(x + Px(24), 0, TextWidth, Height),
                Color.White, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(x, (Height - Px(16)) / 2f);
            g.ScaleTransform(DeviceDpi / 96f, DeviceDpi / 96f);
            using var pen = new Pen(SystemInformation.HighContrast ? SystemColors.HighlightText : Color.White, 1.3f) { LineJoin = LineJoin.Round };
            g.DrawLines(pen, new PointF[] { new(8, 14), new(2.5f, 14), new(2.5f, 2), new(13.5f, 2), new(13.5f, 7) });
            g.DrawLine(pen, 2.5f, 6, 13.5f, 6);
            g.DrawLine(pen, 2.5f, 10, 8, 10);
            g.DrawLine(pen, 6.5f, 2, 6.5f, 14);
            g.DrawLine(pen, 12, 8, 12, 15);
            float tip = importing ? 8 : 15, tail = importing ? 11 : 12;
            g.DrawLines(pen, new PointF[] { new(9, tail), new(12, tip), new(15, tail) });
            g.Restore(state);
        }
    }
}
