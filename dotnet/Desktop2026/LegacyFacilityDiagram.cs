using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

// Artwork coordinates, palette, and symbols ported from Desktop/AnalysisSketch.cs.
internal sealed class LegacyFacilityDiagram(Graphics drawing, FontFamily fontFamily, string? Field, string? FieldValue)
{
    internal const int Width = 400;
    internal const int Height = 216;
    internal static readonly Color Background = Color.FromArgb(240, 245, 245);
    private static readonly Color Paving = Color.FromArgb(57, 71, 83);
    private static readonly Color Ink = Color.FromArgb(27, 47, 58);
    private static readonly Color Tone = Color.FromArgb(17, 106, 117);
    private static readonly Color Highlight = Color.FromArgb(166, 72, 9);

    internal void Title(string text) => DrawCaption(text, 12, 8, Ink, true);

    internal void TransitSchedule(string first, string last)
    {
        Line(52, 105, 348, 105, Tone, 3);
        for (var i = 0; i < 5; i++)
        {
            var x = 52 + i * 74;
            Line(x, 94, x, 116, Ink, 2);
        }
        DrawCaption("첫차 " + first, 48, 124, Accent("first", Ink));
        DrawCaption("막차 " + last, 275, 124, Accent("last", Ink));
        Mark("headway", 126, 81, 200, 81, 105, 50, "평균 운행시격");
    }

    internal void Transit()
    {
        Box(34, 75, 332, 72, Paving);
        Line(34, 111, 366, 111, Color.White, 1.5f, true);
        Arrow(329, 94, 280, 94, Color.WhiteSmoke);
        Arrow(290, 128, 341, 128, Color.WhiteSmoke);
        Box(130, 115, 142, 26, Accent("stopLength", Tone));
        Box(152, 119, 94, 11, Color.WhiteSmoke);
        Box(256, 119, 10, 13, Color.WhiteSmoke);
        Line(34, 147, 366, 147, Ink, 2);
        Line(157, 136, 169, 136, Color.WhiteSmoke, 2);
        Line(236, 136, 248, 136, Color.WhiteSmoke, 2);
        DrawCaption("뒷문 하차", 133, 170, Accent("alight", Ink), Field == "alight");
        DrawCaption("앞문 승차", 220, 170, Accent("board", Ink), Field == "board");
        Arrow(163, 139, 156, 163, Accent("alight", Tone));
        Arrow(250, 163, 242, 139, Accent("board", Tone));
        Mark("stopLength", 130, 66, 272, 66, 150, 41, "정류장 길이 (m)");
    }

    internal void Pedestrian(string kind)
    {
        switch (kind)
        {
            case "대기공간":
                Box(98, 57, 204, 101, Accent("width", Tone));
                for (var i = 0; i < 12; i++) Dot(121 + i % 6 * 31, 85 + i / 6 * 43, 4, Color.White);
                DrawCaption("대기공간 면적 (m²)", 119, 175, Accent("width", Ink));
                break;
            case "계단":
                var points = new List<PointF> { new(72, 155) };
                for (var i = 0; i < 5; i++) points.AddRange([new(98 + i * 34, 155 - i * 15), new(98 + i * 34, 140 - i * 15)]);
                points.Add(new(304, 80));
                using (var pen = new Pen(Tone, 4)) drawing.DrawLines(pen, points.ToArray());
                Mark("width", 158, 177, 260, 177, 165, 184, "유효 보도폭");
                break;
            default:
                Box(69, 68, 248, 77, Color.FromArgb(157, 195, 196));
                Box(69, 117, 248, 28, Tone);
                for (var i = 0; i < 4; i++) Dot(96 + i * 61, 132, 5, Color.WhiteSmoke);
                Arrow(105, 90, 270, 90, Paving);
                Mark("width", 50, 68, 50, 145, 78, 40, "보행자도로 폭 (m)");
                Mark("obstruction", 331, 117, 331, 145, 232, 168, "방해 폭 (m)");
                break;
        }
    }

    internal void Bicycle(string kind, int signalCount, int selectedRow)
    {
        if (kind == "도시가로상자전거도로")
        {
            var total = Math.Max(1, signalCount);
            var count = Math.Min(total, 6);
            var first = Math.Clamp(selectedRow - count / 2, 0, total - count);
            var width = 300f / (count + 1);
            var selectedLink = Field == "segment" && selectedRow >= 0 ? selectedRow - first : -1;
            Box(50, 92, 300, 26, Tone);
            if (selectedLink >= 0) Box(50 + selectedLink * width, 92, width, 26, Highlight);
            for (var i = 0; i < count; i++)
            {
                var x = 50 + (i + 1) * width;
                Line(x, 78, x, 130, Color.White, 2);
                if (selectedLink < 0 && i + first == selectedRow) Box(x - 14, 49, 29, 16, Highlight);
                Signal(x - 11, 52);
            }
            for (var i = 0; i <= count; i++) DrawCaption($"{i + first + 1}링크", 51 + i * width, 138, i == selectedLink ? Highlight : Ink);
            if (Field == "segment" && selectedLink >= 0)
                Mark(Field, 50 + selectedLink * width, 163, 50 + (selectedLink + 1) * width, 163, 58, 174, "길이 (km)");
            if (total > count) DrawCaption($"전체 {total}교차로", 12, 194, Ink);
            return;
        }
        var cross = kind.Contains("신호교차로", StringComparison.Ordinal);
        var twoWay = kind.Contains("양방", StringComparison.Ordinal) || kind.Contains("겸용", StringComparison.Ordinal);
        var baseRoad = kind.Contains("기본구간", StringComparison.Ordinal);
        var top = baseRoad ? 100 : 69;
        if (baseRoad) Box(63, 48, 276, 52, Paving);
        Box(63, top, 276, 144 - top, Tone);
        if (twoWay)
        {
            Line(64, 106, 338, 106, Color.White, 1.4f, true);
            Arrow(280, 87, 139, 87, Color.White);
            Arrow(135, 125, 279, 125, Color.White);
        }
        else Arrow(130, (top + 144) / 2f, 277, (top + 144) / 2f, Color.White);
        if (cross)
        {
            if (Field is "green" or "cycle") Box(277, 39, 29, 16, Highlight);
            Signal(280, 42);
            for (var i = 0; i < 9; i++) Box(68 + i * 30, 148, 13, 18, Paving);
        }
        const string key = "width";
        Mark(key, 45, top, 45, 144, 73, 176, "자전거도로 폭");
    }

    private Color Accent(string key, Color normal) => key == Field ? Highlight : normal;

    private void Mark(string key, float x1, float y1, float x2, float y2, float captionX, float captionY, string? label = null)
    {
        var brush = Accent(key, Tone);
        Line(x1, y1, x2, y2, brush, key == Field ? 3 : 1.4f);
        if (x1 == x2)
        {
            Line(x1 - 4, y1, x1 + 4, y1, brush, 1.4f);
            Line(x2 - 4, y2, x2 + 4, y2, brush, 1.4f);
        }
        else
        {
            Line(x1, y1 - 4, x1, y1 + 4, brush, 1.4f);
            Line(x2, y2 - 4, x2, y2 + 4, brush, 1.4f);
        }
        var text = label ?? key;
        var value = FieldValue;
        if (key == Field && !string.IsNullOrWhiteSpace(value)) text += $"  {value}";
        DrawCaption(text, captionX, captionY, brush, key == Field);
    }

    private void Signal(float x, float y)
    {
        Box(x, y, 23, 10, Paving);
        Dot(x + 5, y + 5, 2, Color.OrangeRed);
        Dot(x + 11, y + 5, 2, Color.Gold);
        Dot(x + 17, y + 5, 2, Color.LightGreen);
    }

    private void DrawCaption(string text, float x, float y, Color color, bool bold = false)
    {
        using var font = new Font(fontFamily, 11, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color);
        drawing.DrawString(text, font, brush, x, y);
    }

    private void Box(float x, float y, float width, float height, Color color)
    {
        using var brush = new SolidBrush(color);
        drawing.FillRectangle(brush, x, y, width, height);
    }

    private void Dot(float x, float y, float radius, Color color)
    {
        using var brush = new SolidBrush(color);
        drawing.FillEllipse(brush, x - radius, y - radius, 2 * radius, 2 * radius);
    }

    private void Line(float x1, float y1, float x2, float y2, Color color, float width, bool dashed = false)
    {
        using var pen = new Pen(color, width) { DashStyle = dashed ? DashStyle.Dash : DashStyle.Solid };
        drawing.DrawLine(pen, x1, y1, x2, y2);
    }

    private void Arrow(float x1, float y1, float x2, float y2, Color color)
    {
        using var pen = new Pen(color, 2.7f) { EndCap = LineCap.ArrowAnchor };
        drawing.DrawLine(pen, x1, y1, x2, y2);
    }
}
