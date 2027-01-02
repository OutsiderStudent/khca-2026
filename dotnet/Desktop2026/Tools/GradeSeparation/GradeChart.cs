using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// 교차로 용량 관계 도표 (교차로 설계 지침 그림 1-2의 형식을 직접 그린 것). 보고서에 붙이는 그림이라
// 화면 테마와 관계없이 항상 흰 바탕과 같은 색으로 그린다. 좌표는 420×420 기준이다.
internal sealed class GradeChart : Control
{
    private const float Side = 420, PlotLeft = 66, PlotBottom = 356, Plot = 326;
    private const int ExportPixels = 839, ExportDpi = 300; // 71mm
    private GradePair? pair;

    internal GradeChart()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.Chart;
        AccessibleName = "교차로 용량 관계 도표";
        TabStop = false;
    }

    internal GradePair? Pair
    {
        get => pair;
        set
        {
            pair = value;
            AccessibleName = value is null ? "교차로 용량 관계 도표"
                : $"{value.Name} 교차로 용량 관계, 영역 {value.Area}, 교통량 {value.First.Volume:N0}, {value.Second.Volume:N0}대/시";
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);
        var side = Math.Min(Width, Height);
        if (pair is null || side < 40) return;
        Draw(e.Graphics, new RectangleF((Width - side) / 2f, (Height - side) / 2f, side, side), pair);
    }

    internal static Bitmap Export(GradePair pair)
    {
        var bitmap = new Bitmap(ExportPixels, ExportPixels, PixelFormat.Format24bppRgb);
        bitmap.SetResolution(ExportDpi, ExportDpi);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.White);
        Draw(graphics, new RectangleF(0, 0, ExportPixels, ExportPixels), pair);
        return bitmap;
    }

    internal static int AxisMaximum(GradePair pair)
    {
        var value = 1.15 * new[] { pair.First.Volume, pair.Second.Volume, pair.First.Segment, pair.Second.Segment,
            pair.First.WithTurnLanes, pair.Second.WithTurnLanes }.Max();
        var step = value <= 5000 ? 500 : 1000;
        return (int)Math.Ceiling(value / step) * step;
    }

    internal static void Draw(Graphics graphics, RectangleF area, GradePair pair)
    {
        var state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        graphics.TranslateTransform(area.X, area.Y);
        graphics.ScaleTransform(area.Width / Side, area.Height / Side);
        try { Draw(graphics, pair); }
        finally { graphics.Restore(state); }
    }

    private static Color Rgb(int value) => Color.FromArgb(unchecked((int)0xFF000000) | value);

    private static void Draw(Graphics graphics, GradePair pair)
    {
        double q1 = pair.First.Volume, q2 = pair.Second.Volume, c1 = pair.First.Segment, c2 = pair.Second.Segment,
            p1 = pair.First.Entry, p2 = pair.Second.Entry, t1 = pair.First.WithTurnLanes, t2 = pair.Second.WithTurnLanes;
        var maximum = AxisMaximum(pair);
        var unit = Plot / maximum;
        float X(double value) => PlotLeft + (float)value * unit;
        float Y(double value) => PlotBottom - (float)value * unit;
        PointF At(double x, double y) => new(X(x), Y(y));
        var family = Program.UiFontFamily ?? FontFamily.GenericSansSerif;
        void Text(float x, float baseline, string text, float size, StringAlignment align = StringAlignment.Center, bool bold = false, int color = 0x1B2430)
        {
            using var font = new Font(family, size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            using var brush = new SolidBrush(Rgb(color));
            using var format = new StringFormat(StringFormat.GenericTypographic) { Alignment = align };
            var ascent = size * family.GetCellAscent(font.Style) / family.GetEmHeight(font.Style);
            graphics.DrawString(text, font, brush, x, baseline - ascent, format);
        }
        void Fill(int color, params PointF[] points)
        {
            using var brush = new SolidBrush(Rgb(color));
            graphics.FillPolygon(brush, points);
        }

        using (var white = new SolidBrush(Color.White)) graphics.FillRectangle(white, 0, 0, Side, Side);
        Fill(0xF8D9D7, At(0, 0), At(0, maximum), At(maximum, maximum), At(maximum, 0));
        Fill(0xFBE3BC, At(0, 0), At(0, c1), At(c2, c1), At(c2, 0));
        // 영역 A·B는 C1, C2 안쪽만 칠하고 P′ 선은 축까지 그린다.
        PointF[] Under(double first, double second)
        {
            var points = new List<PointF> { At(0, 0), At(0, Math.Min(first, c1)) };
            if (first > c1) points.Add(At(Math.Min(c2, second * (1 - c1 / first)), c1));
            if (second > c2) points.Add(At(c2, Math.Min(c1, first * (1 - c2 / second))));
            points.Add(At(Math.Min(second, c2), 0));
            return points.ToArray();
        }
        Fill(0xD3E3FB, Under(t1, t2));
        Fill(0xCDEBD6, Under(p1, p2));
        var tick = maximum > 10000 ? 2000 : 1000;
        using (var grid = new Pen(Color.FromArgb(178, 255, 255, 255)))
            for (var value = tick; value <= maximum; value += tick)
            {
                graphics.DrawLine(grid, X(value), PlotBottom, X(value), Y(maximum));
                graphics.DrawLine(grid, PlotLeft, Y(value), X(maximum), Y(value));
            }
        using (var turn = new Pen(Rgb(0x2F6BC6), 1.5f) { DashPattern = [3.4f, 2f] }) graphics.DrawLine(turn, At(0, t1), At(t2, 0));
        using (var entry = new Pen(Rgb(0x1B7F4F), 1.5f)) graphics.DrawLine(entry, At(0, p1), At(p2, 0));
        using (var axis = new Pen(Rgb(0x1B2430))) graphics.DrawLines(axis, [At(0, maximum), At(0, 0), At(maximum, 0)]);
        for (var value = 0; value <= maximum; value += tick)
        {
            Text(PlotLeft - 7, Y(value) + 4, value.ToString("N0"), 12, StringAlignment.Far);
            Text(X(value), PlotBottom + 17, value.ToString("N0"), 12);
        }

        // 영역 글자는 대각선 위에 두고 점, 점선, 좌표값과 겹치면 비껴 놓는다.
        bool Hit(double x, double y)
        {
            static bool Near(double low, double high, double value, double room) => value >= low - room && value <= high + room;
            return Math.Sqrt((x - q2) * (x - q2) + (y - q1) * (y - q1)) * unit < 30 ||
                Math.Abs(x - q2) * unit < 11 && Near(0, q1, y, 11 / unit) || Math.Abs(y - q1) * unit < 12 && Near(0, q2, x, 10 / unit) ||
                Math.Abs(x - q2) * unit < 62 && Near(q1 + 10 / unit, q1 + 27 / unit, y, 10 / unit);
        }
        double sa = 1 / (c1 / p1 + c2 / p2), sb = 1 / (c1 / t1 + c2 / t2);
        foreach (var (letter, x, y, color) in new[] { ("A", sa * .67 * c2, sa * .67 * c1, 0x5E9E76), ("B", (sa + sb) / 2 * c2, (sa + sb) / 2 * c1, 0x6C93CF),
            ("C", (sb + 1) / 2 * c2, (sb + 1) / 2 * c1, 0xC98F35), ("D", (c2 + maximum) / 2, (c1 + maximum) / 2, 0xCF7F7A) })
        {
            double[] shifts = [0, .03, -.03, .06, -.06, .09, -.09, .12, -.12, .15, -.15];
            var shift = shifts.FirstOrDefault(value => !Hit(x + value * maximum, y - value * maximum * c1 / c2));
            Text(X(x + shift * maximum), Y(y - shift * maximum * c1 / c2) + 7, letter, 21, bold: true, color: color);
        }

        using (var guide = new Pen(Rgb(0xA12622)) { DashPattern = [3, 3] }) graphics.DrawLines(guide, [At(0, q1), At(q2, q1), At(q2, 0)]);
        var point = At(q2, q1);
        using (var dot = new SolidBrush(Rgb(0xC9302C))) graphics.FillEllipse(dot, point.X - 6.5f, point.Y - 6.5f, 13, 13);
        using (var ring = new Pen(Color.White, 2)) graphics.DrawEllipse(ring, point.X - 6.5f, point.Y - 6.5f, 13, 13);
        Text(Math.Clamp(point.X, PlotLeft + 46, PlotLeft + Plot - 30), point.Y - 13, $"({q2:N0}, {q1:N0})", 13, bold: true, color: 0x8F1D1A);

        static string Hundreds(double value) => (Math.Floor(value / 100 + .5) * 100).ToString("N0");
        Text(Side / 2, 19, $"{pair.Name} · 영역 {pair.Area}", 14, bold: true);
        Text(X(maximum / 2.0), PlotBottom + 35, $"② {pair.Second.Direction} 교통량 (대/시)", 12);
        var turned = graphics.Save();
        graphics.TranslateTransform(15, Y(maximum / 2.0));
        graphics.RotateTransform(-90);
        Text(0, 0, $"① {pair.First.Direction} 교통량 (대/시)", 12);
        graphics.Restore(turned);
        Text(Side / 2, Side - 9, $"P {Hundreds(p1)}/{Hundreds(p2)} · P′ {Hundreds(t1)}/{Hundreds(t2)} · C {c1:N0}/{c2:N0}", 12, bold: true);
    }
}
