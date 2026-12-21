using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

// Original schematics drawn in card coordinates. Text stays in device pixels while geometry adapts to the card.
internal sealed class FacilityDiagram(Graphics drawing, Size size, Font font, int dpi)
{
    private int Px(int pixels) => pixels * dpi / 96;
    private int Left => Px(18); // grid-exempt: 시설 도면 내부
    private int Right => Math.Max(Left + 1, size.Width - Px(18)); // grid-exempt: 시설 도면 내부
    private int X(float fraction) => Left + (int)((Right - Left) * fraction);
    private static Color Paving => SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(57, 71, 83);
    private static Color Tone => SystemInformation.HighContrast ? SystemColors.Highlight : Color.FromArgb(17, 106, 117);

    internal void Pedestrian(string kind, double? width, double? obstruction)
    {
        var top = Px(7); // grid-exempt: 시설 도면 내부
        var bottom = Math.Max(top + 3, size.Height - Px(23)); // grid-exempt: 시설 도면 내부
        if (kind == "계단")
        {
            var y = bottom;
            var step = (bottom - top) / 5f;
            for (var i = 0; i < 5; i++)
            {
                var next = bottom - (int)(step * (i + 1));
                Line(X(i / 5f), y, X((i + 1) / 5f), y, Tone);
                Line(X((i + 1) / 5f), y, X((i + 1) / 5f), next, Tone);
                y = next;
            }
            Caption("유효계단폭", Left, bottom + Px(3), Right); // grid-exempt: 시설 도면 내부
        }
        else if (kind == "대기공간")
        {
            Box(Left, top, Right, bottom, Tone);
            for (var i = 0; i < 9; i++)
            {
                var x = X((i + 1) / 10f);
                using var brush = new SolidBrush(Color.White);
                drawing.FillEllipse(brush, x - Px(3), (top + bottom) / 2 - Px(3), Px(6), Px(6)); // grid-exempt: 시설 도면 내부
            }
            Caption("대기공간 면적", Left, bottom + Px(3), Right); // grid-exempt: 시설 도면 내부
        }
        else
        {
            var divider = X(UsableRatio(width, obstruction));
            Box(Left, top, divider, bottom, Paving);
            if (divider < Right) Box(divider, top, Right, bottom, Tone);
            if (divider - Left >= Px(50)) Arrow(Left + Px(14), (top + bottom) / 2, divider - Px(14), Color.White); // grid-exempt: 시설 도면 내부
            Caption("유효폭", Left, bottom + Px(3), divider); // grid-exempt: 시설 도면 내부
            if (divider < Right) Caption("차감폭", divider, bottom + Px(3), Right); // grid-exempt: 시설 도면 내부
        }
    }

    internal void Bicycle(int mode, bool twoWay, bool crossing, double? total, double left, double right)
    {
        var top = Px(7); // grid-exempt: 시설 도면 내부
        var bottom = Math.Max(top + 3, size.Height - Px(23)); // grid-exempt: 시설 도면 내부
        Box(Left, top, Right, bottom, Paving);
        var middle = (top + bottom) / 2;
        if (mode == 0)
        {
            var start = X(1 - UsableRatio(total, left));
            var end = Math.Max(start + 1, X(UsableRatio(total, right)));
            if (start > Left) Box(Left, top, start, bottom, Tone);
            if (end < Right) Box(end, top, Right, bottom, Tone);
            var span = end - start;
            if (twoWay)
            {
                Line(start, middle, end, middle, Color.White, DashStyle.Dash);
                Arrow(start + span * 38 / 100, (top + middle) / 2, start + span * 14 / 100, Color.White);
            }
            Arrow(start + span * 62 / 100, twoWay ? (middle + bottom) / 2 : middle, start + span * 86 / 100, Color.White);
            Caption(twoWay ? "유효폭 · 양방 통행" : "유효폭 · 일방 통행", start, bottom + Px(3), end); // grid-exempt: 시설 도면 내부
            if (start > Left) Caption("차감", Left, bottom + Px(3), start); // grid-exempt: 시설 도면 내부
            if (end < Right) Caption("차감", end, bottom + Px(3), Right); // grid-exempt: 시설 도면 내부
            return;
        }

        var points = mode == 1 ? new[] { .5f } : new[] { .26f, .52f, .77f };
        foreach (var point in points)
        {
            var x = X(point);
            Box(x - Px(8), top, x + Px(8), bottom, Tone);
            if (crossing || mode == 2)
                for (var y = top + Px(4); y < bottom - Px(3); y += Px(7)) // grid-exempt: 시설 도면 내부
                    Line(x - Px(5), y, x + Px(5), y, Color.White); // grid-exempt: 시설 도면 내부
        }
        Arrow(X(.07f), middle, X(mode == 1 ? .37f : .19f), Color.White);
        Caption(mode == 1 ? crossing ? "횡단보도 신호" : "차량 직진신호" : "도시가로 부분 구간 · 교차로", Left, bottom + Px(3), Right); // grid-exempt: 시설 도면 내부
    }

    private static float UsableRatio(double? total, double? removed) =>
        total is > 0 && removed is >= 0 ? (float)Math.Clamp(1 - removed.Value / total.Value, 0, 1) : 1;

    internal void Transit(int stopCount)
    {
        var y = size.Height / 2;
        Line(Left, y, Right, y, Paving);
        var count = Math.Min(stopCount, Math.Max(2, (Right - Left) / Px(86))); // grid-exempt: 시설 도면 내부
        for (var i = 0; i < count; i++)
        {
            var x = X((i + 1f) / (count + 1));
            Box(x - Px(6), y - Px(6), x + Px(6), y + Px(6), Tone); // grid-exempt: 시설 도면 내부
            Caption(i + 1 == count && count < stopCount ? $"… {stopCount}" : $"{i + 1}", x - Px(25), y + Px(12), x + Px(25)); // grid-exempt: 시설 도면 내부
        }
        Caption(stopCount == 0 ? "정류장별 승·하차 입력 후 표시" : $"운행 순서 · 정류장 {stopCount:N0}개",
            Left, Math.Max(0, y - Px(30)), Right); // grid-exempt: 시설 도면 내부
    }

    internal void Diamond(string first, string second, string distance, (float Westbound, float Eastbound) bands)
    {
        var y = Math.Max(Px(26), size.Height / 2); // grid-exempt: 시설 도면 내부
        var x1 = X(.29f);
        var x2 = X(.71f);
        Box(Left, y - Px(6), x1, y + Px(6), Paving); // grid-exempt: 시설 도면 내부
        Box(x2, y - Px(6), Right, y + Px(6), Paving); // grid-exempt: 시설 도면 내부
        using (var pavement = new SolidBrush(Paving))
            drawing.FillRectangle(pavement, x1, y - bands.Westbound * dpi / 96f, x2 - x1,
                (bands.Westbound + bands.Eastbound) * dpi / 96f);
        Box(x1 - Px(6), y - Px(13), x1 + Px(6), y + Px(13), Paving); // grid-exempt: 시설 도면 내부
        Box(x2 - Px(6), y - Px(13), x2 + Px(6), y + Px(13), Paving); // grid-exempt: 시설 도면 내부
        Arrow(x1 + Px(14), y, x2 - Px(14), Color.White); // grid-exempt: 시설 도면 내부
        Caption(first, Left, Math.Max(0, y - Px(34)), X(.48f)); // grid-exempt: 시설 도면 내부
        Caption(second, X(.52f), Math.Max(0, y - Px(34)), Right); // grid-exempt: 시설 도면 내부
        Caption($"내부링크 {distance}", Left, y + Px(14), Right); // grid-exempt: 시설 도면 내부
    }

    private void Caption(string text, int left, int top, int right) =>
        TextRenderer.DrawText(drawing, text, font, new Rectangle(left, top, Math.Max(1, right - left), Px(20)), // grid-exempt: 시설 도면 내부
            SystemInformation.HighContrast ? SystemColors.WindowText : DesktopTheme.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

    private void Box(int left, int top, int right, int bottom, Color color)
    {
        using var brush = new SolidBrush(color);
        drawing.FillRectangle(brush, left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));
    }

    private void Line(int x1, int y1, int x2, int y2, Color color, DashStyle style = DashStyle.Solid)
    {
        using var pen = new Pen(color, Px(2)) { DashStyle = style }; // grid-exempt: 시설 도면 내부
        drawing.DrawLine(pen, x1, y1, x2, y2);
    }

    private void Arrow(int from, int y, int to, Color color)
    {
        using var pen = new Pen(color, Px(2)) { EndCap = LineCap.ArrowAnchor }; // grid-exempt: 시설 도면 내부
        drawing.DrawLine(pen, from, y, to, y);
    }
}
