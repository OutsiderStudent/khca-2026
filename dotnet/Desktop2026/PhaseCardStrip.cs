using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

// All phases at a glance, after the KHCM 2013 phase overview (dotnet/Desktop/SignalPhaseOverview.cs): one card
// per phase in a single row at the top of the phase page with the phase number, the permitted movements as
// arrows and the green, yellow, all-red and minimum green times. As in 2013 the cards share the width of the
// row; when they would be narrower than a card can be read, the row scrolls sideways. There is no fixed number
// of phases (2013 had 7). Clicking a card, or the arrow keys on a focused card, selects that phase.
internal sealed class PhaseCardStrip : FlowLayoutPanel
{
    internal sealed record Content(string Title, string Times, string Limits, Action<Graphics, RectangleF>? Diagram, bool Valid);

    private readonly Func<int> count;
    private readonly Func<int, Content> content;
    private readonly Func<int> selected;
    internal event Action<int>? PhaseSelected;

    internal PhaseCardStrip(Func<int> count, Func<int, Content> content, Func<int> selected)
    {
        this.count = count;
        this.content = content;
        this.selected = selected;
        WrapContents = false;
        AutoScroll = true;
        FlowDirection = FlowDirection.LeftToRight;
        Height = 136;
        Padding = new Padding(0, 2, 0, 0);
        AccessibleName = "현시 카드";
        AccessibleRole = AccessibleRole.List;
    }

    internal void RefreshCards()
    {
        var wanted = Math.Max(0, count());
        SuspendLayout();
        while (Controls.Count > wanted) Controls[^1].Dispose();
        while (Controls.Count < wanted)
        {
            var card = new Card(this, Controls.Count);
            Controls.Add(card);
        }
        FitCards();
        ResumeLayout();
        foreach (Control card in Controls) card.Invalidate();
        var current = selected();
        if (current >= 0 && current < Controls.Count) ScrollControlIntoView(Controls[current]);
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        FitCards();
    }

    // Cards share the width (2013 overview), between a readable minimum and a maximum, scaled to the screen DPI.
    private void FitCards()
    {
        if (Controls.Count == 0) return;
        var gap = LogicalToDeviceUnits(8);
        var minimum = LogicalToDeviceUnits(128);
        var maximum = LogicalToDeviceUnits(260);
        var width = (ClientSize.Width - Padding.Horizontal - gap * (Controls.Count - 1)) / Controls.Count;
        width = Math.Clamp(width, minimum, maximum);
        var height = LogicalToDeviceUnits(118);
        foreach (Control card in Controls)
        {
            card.Size = new Size(width, height);
            card.Margin = new Padding(0, 0, card == Controls[^1] ? 0 : gap, 2);
        }
    }

    private sealed class Card : Control
    {
        private readonly PhaseCardStrip strip;
        private readonly int index;
        private bool hovered;

        internal Card(PhaseCardStrip strip, int index)
        {
            this.strip = strip;
            this.index = index;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            Size = new Size(strip.LogicalToDeviceUnits(128), strip.LogicalToDeviceUnits(118));
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.ListItem;
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Focus();
            strip.PhaseSelected?.Invoke(index);
        }

        protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            var target = e.KeyCode switch { Keys.Left => index - 1, Keys.Right => index + 1, Keys.Space or Keys.Enter => index, _ => -2 };
            if (target < 0 || target >= strip.Controls.Count) return;
            strip.Controls[target].Focus();
            strip.PhaseSelected?.Invoke(target);
            e.Handled = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Parent?.BackColor ?? SystemColors.Control);
            var data = strip.content(index);
            AccessibleName = $"{data.Title} · {data.Times} · {data.Limits}";
            var picked = strip.selected() == index;
            var contrast = SystemInformation.HighContrast;
            var fill = contrast ? SystemColors.Window : picked ? Color.FromArgb(0xEF, 0xEA, 0xFD) : hovered ? Color.FromArgb(0xF8, 0xF7, 0xFD) : Color.White;
            var border = contrast ? (picked ? SystemColors.Highlight : SystemColors.WindowText)
                : picked ? Color.FromArgb(0x6C, 0x47, 0xE8) : !data.Valid ? Color.FromArgb(0xC2, 0x2B, 0x36) : Color.FromArgb(0xD5, 0xD9, 0xE0);
            RoundedChrome.Draw(graphics, new Rectangle(0, 0, Width - 1, Height - 1), DeviceDpi, fill, border);
            if (picked && !contrast)
            {
                using var accent = new Pen(border, 2);
                graphics.DrawPath(accent, Rounded(new RectangleF(1, 1, Width - 3, Height - 3), LogicalToDeviceUnits(10)));
            }
            var ink = contrast ? SystemColors.WindowText : Color.FromArgb(0x1B, 0x24, 0x30);
            var muted = contrast ? SystemColors.WindowText : Color.FromArgb(0x5B, 0x66, 0x75);
            using var bold = new Font(Font, FontStyle.Bold);
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
            var line = Font.Height + 1;
            TextRenderer.DrawText(graphics, data.Title, bold, new Rectangle(4, 4, Width - 8, line),
                picked && !contrast ? Color.FromArgb(0x4B, 0x2F, 0xB8) : ink, flags);
            var diagramTop = 6 + line;
            var diagramHeight = Height - diagramTop - 2 * line - 8;
            if (diagramHeight > 12 && data.Diagram is { } diagram)
            {
                var side = Math.Min(Width - 16, diagramHeight);
                diagram(graphics, new RectangleF((Width - side) / 2f, diagramTop, side, side));
            }
            TextRenderer.DrawText(graphics, data.Times, Font, new Rectangle(3, Height - 2 * line - 5, Width - 6, line),
                data.Valid ? ink : Color.FromArgb(0xC2, 0x2B, 0x36), flags);
            TextRenderer.DrawText(graphics, data.Limits, Font, new Rectangle(3, Height - line - 5, Width - 6, line), muted, flags);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(graphics, Rectangle.Inflate(ClientRectangle, -4, -4));
        }

        private static GraphicsPath Rounded(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            var d = radius * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
