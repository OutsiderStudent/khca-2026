using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

// Original schematics drawn in card coordinates. Text stays in device pixels while geometry adapts to the card.
internal sealed class FacilityDiagram(Graphics drawing, Size size, Font font, int dpi)
{
    private int Px(int pixels) => pixels * dpi / 96;
    private int Left => Px(18);
    private int Right => Math.Max(Left + 1, size.Width - Px(18));
    private int X(float fraction) => Left + (int)((Right - Left) * fraction);
    private static Color Paving => SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(57, 71, 83);
    private static Color Tone => SystemInformation.HighContrast ? SystemColors.Highlight : Color.FromArgb(17, 106, 117);

    internal void Pedestrian(string kind)
    {
        var top = Px(7);
        var bottom = Math.Max(top + 3, size.Height - Px(23));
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
            Caption("유효계단폭", Left, bottom + Px(3), Right);
        }
        else if (kind == "대기공간")
        {
            Box(Left, top, Right, bottom, Tone);
            for (var i = 0; i < 9; i++)
            {
                var x = X((i + 1) / 10f);
                using var brush = new SolidBrush(Color.White);
                drawing.FillEllipse(brush, x - Px(3), (top + bottom) / 2 - Px(3), Px(6), Px(6));
            }
            Caption("대기공간 면적", Left, bottom + Px(3), Right);
        }
        else
        {
            var divider = bottom - (bottom - top) / 3;
            Box(Left, top, Right, divider, Paving);
            Box(Left, divider, Right, bottom, Tone);
            Arrow(X(.15f), (top + divider) / 2, X(.85f), Color.White);
            Caption("보행자도로 폭", Left, bottom + Px(3), X(.55f));
            Caption("방해폭", X(.55f), bottom + Px(3), Right);
        }
    }

    internal void Bicycle(int mode, bool twoWay, bool crossing)
    {
        var top = Px(7);
        var bottom = Math.Max(top + 3, size.Height - Px(23));
        Box(Left, top, Right, bottom, Paving);
        var middle = (top + bottom) / 2;
        if (mode == 0)
        {
            if (twoWay)
            {
                Line(Left, middle, Right, middle, Color.White, DashStyle.Dash);
                Arrow(X(.38f), (top + middle) / 2, X(.14f), Color.White);
            }
            Arrow(X(.62f), twoWay ? (middle + bottom) / 2 : middle, X(.86f), Color.White);
            Caption("주행 가능 노면폭", Left, bottom + Px(3), X(.56f));
            Caption(twoWay ? "양방 통행" : "일방 통행", X(.56f), bottom + Px(3), Right);
            return;
        }

        var points = mode == 1 ? new[] { .5f } : new[] { .26f, .52f, .77f };
        foreach (var point in points)
        {
            var x = X(point);
            Box(x - Px(8), top, x + Px(8), bottom, Tone);
            if (crossing || mode == 2)
                for (var y = top + Px(4); y < bottom - Px(3); y += Px(7))
                    Line(x - Px(5), y, x + Px(5), y, Color.White);
        }
        Arrow(X(.07f), middle, X(mode == 1 ? .37f : .19f), Color.White);
        Caption(mode == 1 ? crossing ? "횡단보도 신호" : "차량 직진신호" : "도시가로 부분 구간 · 교차로", Left, bottom + Px(3), Right);
    }

    internal void Diamond(string first, string second, string distance, (float Westbound, float Eastbound) bands)
    {
        var y = Math.Max(Px(26), size.Height / 2);
        var x1 = X(.29f);
        var x2 = X(.71f);
        Box(Left, y - Px(6), x1, y + Px(6), Paving);
        Box(x2, y - Px(6), Right, y + Px(6), Paving);
        using (var pavement = new SolidBrush(Paving))
            drawing.FillRectangle(pavement, x1, y - bands.Westbound * dpi / 96f, x2 - x1,
                (bands.Westbound + bands.Eastbound) * dpi / 96f);
        Box(x1 - Px(6), y - Px(13), x1 + Px(6), y + Px(13), Paving);
        Box(x2 - Px(6), y - Px(13), x2 + Px(6), y + Px(13), Paving);
        Arrow(x1 + Px(14), y, x2 - Px(14), Color.White);
        Caption(first, Left, Math.Max(0, y - Px(34)), X(.48f));
        Caption(second, X(.52f), Math.Max(0, y - Px(34)), Right);
        Caption($"내부링크 {distance}", Left, y + Px(14), Right);
    }

    private void Caption(string text, int left, int top, int right) =>
        TextRenderer.DrawText(drawing, text, font, new Rectangle(left, top, Math.Max(1, right - left), Px(20)),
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
        using var pen = new Pen(color, Px(2)) { DashStyle = style };
        drawing.DrawLine(pen, x1, y1, x2, y2);
    }

    private void Arrow(int from, int y, int to, Color color)
    {
        using var pen = new Pen(color, Px(2)) { EndCap = LineCap.ArrowAnchor };
        drawing.DrawLine(pen, from, y, to, y);
    }
}
