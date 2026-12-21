using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

// Order of the analysis steps as boxes joined by arrows (user request 2026-11-30: 기본 정보 탭의 분석 순서 흐름도).
// The boxes share the width; in a narrow window they wrap to two rows.
internal sealed class AnalysisFlowChart : Control
{
    private const int BoxHeight = 96, RowHeight = 112;
    private readonly (string Title, string Detail)[] steps;

    internal AnalysisFlowChart(params (string Title, string Detail)[] steps)
    {
        this.steps = steps;
        DoubleBuffered = true;
        Dock = DockStyle.Top;
        AccessibleRole = AccessibleRole.Diagram;
        AccessibleName = "분석 순서: " + string.Join(" → ", steps.Select(step => step.Title));
        ResizeRedraw = true;
        Height = Measure(DesktopTheme.Px(this, 900)); // grid-exempt: 순서도 내부
    }

    private int PerRow(int width) => width < DesktopTheme.Px(this, 760) ? (steps.Length + 1) / 2 : steps.Length;

    private int Measure(int width) => (steps.Length + PerRow(width) - 1) / PerRow(width) * DesktopTheme.Px(this, RowHeight) + DesktopTheme.Px(this, 8);

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        var height = Measure(Width);
        if (Height != height) Height = height;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var perRow = PerRow(Width);
        var gap = DesktopTheme.Px(this, 26); // grid-exempt: 순서도 내부
        var rowHeight = DesktopTheme.Px(this, RowHeight);
        var boxWidth = (Width - DesktopTheme.Px(this, 4) - gap * (perRow - 1)) / (float)perRow;
        var boxHeight = DesktopTheme.Px(this, BoxHeight);
        var accent = DesktopTheme.CustomColors ? DesktopTheme.Accent : SystemColors.Highlight;
        var fill = DesktopTheme.CustomColors ? DesktopTheme.AccentTint : SystemColors.Window;
        var text = DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText;
        var muted = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.GrayText;
        using var bold = new Font(Font, FontStyle.Bold);
        using var small = new Font(Font.FontFamily, Font.Size * .9f);
        using var outline = new Pen(accent, DesktopTheme.Px(this, 1)); // grid-exempt: 순서도 내부
        using var arrow = new Pen(accent, DesktopTheme.Px(this, 2)) { CustomEndCap = new AdjustableArrowCap(4, 4) }; // grid-exempt: 순서도 내부
        using var brush = new SolidBrush(fill);
        for (var i = 0; i < steps.Length; i++)
        {
            var row = i / perRow;
            var column = i % perRow;
            var box = new RectangleF(DesktopTheme.Px(this, 2) + column * (boxWidth + gap), DesktopTheme.Px(this, 4) + row * rowHeight, boxWidth, boxHeight); // grid-exempt: 순서도 내부
            using (var path = Rounded(box, DesktopTheme.Px(this, 8)))
            {
                g.FillPath(brush, path);
                g.DrawPath(outline, path);
            }
            var inset = DesktopTheme.Px(this, DesktopTheme.CardPadding);
            var inner = RectangleF.Inflate(box, -Math.Min(inset, Math.Max(0, (box.Width - 1) / 2)), -inset);
            TextRenderer.DrawText(g, $"{i + 1}. {steps[i].Title}", bold, Rectangle.Round(new RectangleF(inner.X, inner.Y, inner.Width, inner.Height * .4f)),
                text, TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, steps[i].Detail, small, Rectangle.Round(new RectangleF(inner.X, inner.Y + inner.Height * .45f, inner.Width, inner.Height * .55f)),
                muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
            if (i == steps.Length - 1) continue;
            if (column < perRow - 1)
                g.DrawLine(arrow, box.Right + DesktopTheme.Px(this, 3), box.Top + box.Height / 2, box.Right + gap - DesktopTheme.Px(this, 3), box.Top + box.Height / 2); // grid-exempt: 순서도 내부
            else
            {
                // To the first box of the next row: down, across to the left, down.
                var first = DesktopTheme.Px(this, 2) + boxWidth / 2; // grid-exempt: 순서도 내부
                var middle = box.Bottom + (rowHeight - boxHeight) / 2f;
                using var link = new Pen(accent, DesktopTheme.Px(this, 2)); // grid-exempt: 순서도 내부
                g.DrawLines(link, [new PointF(box.Left + box.Width / 2, box.Bottom + 1), new PointF(box.Left + box.Width / 2, middle), new PointF(first, middle)]);
                g.DrawLine(arrow, first, middle, first, box.Bottom + rowHeight - boxHeight - 1);
            }
        }
    }

    private static GraphicsPath Rounded(RectangleF box, float radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(box.Left, box.Top, d, d, 180, 90);
        path.AddArc(box.Right - d, box.Top, d, d, 270, 90);
        path.AddArc(box.Right - d, box.Bottom - d, d, d, 0, 90);
        path.AddArc(box.Left, box.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
