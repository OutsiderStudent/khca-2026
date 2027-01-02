using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

// Line pictograms drawn from code on a 24-unit grid (2-unit stroke, round ends), so they stay sharp at
// any DPI and take the theme colour. Used for toolbar and menu commands, the analysis list, key input
// captions and the key result figures (user request 2026-11-29). Decorative only: every place that
// shows one also shows its text.
internal static class Glyphs
{
    private delegate void Shape(GraphicsPath path);

    private static readonly Dictionary<string, Shape> Shapes = new()
    {
        // Commands
        ["new"] = p => { Poly(p, true, 6, 3, 14, 3, 18, 7, 18, 21, 6, 21); Line(p, 12, 10, 12, 16); Line(p, 9, 13, 15, 13); },
        ["open"] = p => Poly(p, true, 3, 6, 9, 6, 11, 8, 21, 8, 21, 19, 3, 19),
        ["save"] = p => { Poly(p, true, 4, 4, 17, 4, 20, 7, 20, 20, 4, 20); Poly(p, false, 8, 4, 8, 9, 15, 9, 15, 4); Poly(p, true, 7, 13, 17, 13, 17, 20, 7, 20); },
        ["saveas"] = p => { Poly(p, false, 14, 20, 4, 20, 4, 4, 17, 4, 20, 7, 20, 12); Poly(p, false, 8, 4, 8, 9, 15, 9, 15, 4); Line(p, 18, 15, 18, 21); Line(p, 15, 18, 21, 18); },
        // Two offset document outlines with an open front area for the play triangle.
        ["batch"] = p =>
        {
            Poly(p, false, 4, 17, 4, 3, 13, 3);
            Poly(p, false, 19, 8, 16, 6, 7, 6, 7, 20, 20, 20);
            Poly(p, true, 12, 9, 20, 14, 12, 18);
        },
        ["run"] = p => Poly(p, true, 8, 5, 19, 12, 8, 19),
        ["example"] = p => { Poly(p, true, 3, 5, 9, 5, 12, 7, 12, 20, 9, 18, 3, 18); Poly(p, true, 21, 5, 15, 5, 12, 7, 12, 20, 15, 18, 21, 18); },
        ["copy"] = p => { Poly(p, true, 8, 8, 20, 8, 20, 21, 8, 21); Poly(p, false, 16, 8, 16, 3, 4, 3, 4, 16, 8, 16); },
        ["export"] = p => { Poly(p, false, 4, 11, 4, 20, 20, 20, 20, 11); Line(p, 12, 3, 12, 14); Poly(p, false, 8, 7, 12, 3, 16, 7); },
        ["table"] = p => { Poly(p, true, 3, 5, 21, 5, 21, 19, 3, 19); Line(p, 3, 10, 21, 10); Line(p, 3, 14.5f, 21, 14.5f); Line(p, 9, 5, 9, 19); },
        ["compare"] = p => { Line(p, 4, 8, 19, 8); Poly(p, false, 16, 5, 19, 8, 16, 11); Line(p, 20, 16, 5, 16); Poly(p, false, 8, 13, 5, 16, 8, 19); },
        ["more"] = p => { Dot(p, 5, 12, 1); Dot(p, 12, 12, 1); Dot(p, 19, 12, 1); },
        ["tune"] = p => { Line(p, 4, 6, 20, 6); Line(p, 4, 12, 20, 12); Line(p, 4, 18, 20, 18); Dot(p, 9, 6, 2); Dot(p, 15, 12, 2); Dot(p, 7, 18, 2); },
        ["refresh"] = p => { p.StartFigure(); p.AddArc(4, 4, 16, 16, 300, 270); Poly(p, false, 20, 4, 20, 9, 15, 9); },
        // Analyses
        // Three-lamp signal head. Its lamps are red, amber and green (Draw), the one pictogram in colour:
        // 신호교차로 is the main analysis (user request 2026-11-30, after the one-colour request earlier that day).
        ["signal"] = p => { p.StartFigure(); p.AddArc(7.5f, 2, 9, 9, 180, 180); p.AddLine(16.5f, 6.5f, 16.5f, 17.5f); p.AddArc(7.5f, 13, 9, 9, 0, 180); p.CloseFigure(); },
        ["stop"] = p => { Poly(p, true, 8, 3, 16, 3, 21, 8, 21, 16, 16, 21, 8, 21, 3, 16, 3, 8); Line(p, 8, 12, 16, 12); },
        ["roundabout"] = p => { Dot(p, 12, 12, 8.5f); Dot(p, 12, 12, 3.5f); },
        ["highway"] = p => { Line(p, 7, 21, 10.5f, 3); Line(p, 17, 21, 13.5f, 3); Line(p, 12, 6, 12, 8.5f); Line(p, 12, 12, 12, 15); Line(p, 12, 18.5f, 12, 21); },
        ["ramp"] = p => { Line(p, 9, 21, 9, 3); p.StartFigure(); p.AddBezier(19, 21, 19, 14, 9, 14, 9, 8); },
        ["weave"] = p => { p.StartFigure(); p.AddBezier(5, 21, 5, 12, 19, 12, 19, 3); p.StartFigure(); p.AddBezier(19, 21, 19, 12, 5, 12, 5, 3); },
        ["corridor"] = p => { Poly(p, false, 3, 18, 9, 10, 15, 14, 21, 6); Dot(p, 9, 10, 1.6f); Dot(p, 15, 14, 1.6f); },
        ["lanes"] = p => { Line(p, 4, 3, 4, 21); Line(p, 20, 3, 20, 21); Dash(p, 9.3f); Dash(p, 14.7f); },
        ["twolane"] = p => { Line(p, 5, 3, 5, 21); Line(p, 19, 3, 19, 21); Dash(p, 12); },
        ["arterial"] = p => { Poly(p, false, 3, 21, 3, 9, 9, 9, 9, 21); Poly(p, false, 9, 21, 9, 4, 16, 4, 16, 21); Poly(p, false, 16, 21, 16, 12, 21, 12, 21, 21); Line(p, 2, 21, 22, 21); },
        ["diamond"] = p => { Poly(p, true, 12, 4, 20, 12, 12, 20, 4, 12); Line(p, 12, 2, 12, 22); },
        ["bus"] = p => { Poly(p, true, 5, 3, 19, 3, 19, 18, 5, 18); Line(p, 5, 10, 19, 10); Dot(p, 8.5f, 20, 1.5f); Dot(p, 15.5f, 20, 1.5f); },
        // A person walking to the right: head, leaning body, swinging arms, one leg forward and one back.
        ["walk"] = p => { Dot(p, 13.5f, 4, 2); Line(p, 12.8f, 7.5f, 11, 13.5f); Poly(p, false, 12.3f, 9, 15.5f, 12); Poly(p, false, 12.3f, 9, 8.8f, 11.5f);
            Poly(p, false, 11, 13.5f, 14, 17, 15.5f, 21); Poly(p, false, 11, 13.5f, 9.5f, 17.5f, 7, 21); },
        ["bike"] = p => { Dot(p, 6, 16, 4); Dot(p, 18, 16, 4); Poly(p, false, 6, 16, 10, 8, 16, 8, 18, 16); Line(p, 10, 8, 12, 16); Line(p, 9, 6, 12, 6); },
        // 교차로 용량 관계 도표: axes, the capacity line and the traffic point.
        ["capacity"] = p => { Poly(p, false, 4, 3, 4, 20, 21, 20); Line(p, 4, 7, 16, 20); Dot(p, 15.5f, 9, 2); },
        // Inputs and results
        ["car"] = p => { Poly(p, true, 3, 13, 6, 7, 18, 7, 21, 13, 21, 17, 3, 17); Line(p, 3, 13, 21, 13); Dot(p, 7.5f, 17, 2); Dot(p, 16.5f, 17, 2); },
        ["speed"] = p => { p.StartFigure(); p.AddArc(4, 6, 16, 16, 180, 180); Line(p, 12, 14, 16, 9); },
        ["delay"] = p => { Line(p, 6, 3, 18, 3); Line(p, 6, 21, 18, 21); Poly(p, false, 7, 3, 17, 21); Poly(p, false, 17, 3, 7, 21); },
        ["clock"] = p => { Dot(p, 12, 12, 9); Poly(p, false, 12, 7, 12, 12, 15.5f, 14); },
        ["calendar"] = p => { Poly(p, true, 4, 5, 20, 5, 20, 20, 4, 20); Line(p, 4, 10, 20, 10); Line(p, 8, 3, 8, 7); Line(p, 16, 3, 16, 7); },
        ["width"] = p => { Line(p, 3, 12, 21, 12); Poly(p, false, 6, 9, 3, 12, 6, 15); Poly(p, false, 18, 9, 21, 12, 18, 15); Line(p, 3, 5, 3, 19); Line(p, 21, 5, 21, 19); },
        ["slope"] = p => Poly(p, true, 3, 19, 21, 19, 21, 8),
        ["percent"] = p => { Dot(p, 7, 7, 2.5f); Dot(p, 17, 17, 2.5f); Line(p, 19, 5, 5, 19); },
        ["level"] = p => { Line(p, 5, 20, 5, 15); Line(p, 10, 20, 10, 11); Line(p, 15, 20, 15, 7); Line(p, 20, 20, 20, 3); },
    };

    private static readonly Dictionary<string, string> Analyses = new()
    {
        [nameof(SignalWindow)] = "signal", [nameof(UnsignalizedWindow)] = "stop", [nameof(RoundaboutWindow)] = "roundabout",
        [nameof(HighwayWindow)] = "highway", [nameof(ConnectorWindow)] = "ramp", [nameof(WeavingWindow)] = "weave",
        [nameof(CorridorWindow)] = "corridor", [nameof(MultilaneWindow)] = "lanes", [nameof(TwoLaneWindow)] = "twolane",
        [nameof(ArterialWindow)] = "arterial", [nameof(DiamondWindow)] = "diamond", [nameof(TransitWindow)] = "bus",
        [nameof(PedestrianWindow)] = "walk", [nameof(BicycleWindow)] = "bike",
        [nameof(GradeWindow)] = "capacity",
    };

    internal static string? ForAnalysis(string typeName) => Analyses.GetValueOrDefault(typeName);

    // Toolbar and menu commands, by their (stable) labels.
    internal static string? ForCommand(string? text) => text switch
    {
        null => null,
        _ when text.StartsWith("새 ", StringComparison.Ordinal) => "new",
        _ when text.Contains("열기") => "open",
        _ when text.Contains("다른 이름으로") => "saveas",
        _ when text == "저장" => "save",
        "일괄 분석" => "batch",
        _ when text.Contains("실행") => "run",
        _ when text.Contains("CSV") => "table",
        _ when text.Contains("예제") => "example",
        _ when text.Contains("내보내기") || text.Contains("KHCS 파일로 변환하기") => "export",
        _ when text.Contains("비교") || text.Contains("대조") => "compare",
        _ when text.Contains("최적화") => "tune",
        _ when text.Contains("갱신") => "refresh",
        _ => null,
    };

    // Key input captions and result labels, matched on the quantity they name. Order matters:
    // "교통량" wins over "시간" in "첨두시간 교통량".
    internal static string? ForQuantity(string? label)
    {
        if (string.IsNullOrEmpty(label)) return null;
        foreach (var (word, glyph) in QuantityWords)
            if (label.Contains(word, StringComparison.Ordinal)) return glyph.Length == 0 ? null : glyph;
        return null;
    }

    private static readonly (string Word, string Glyph)[] QuantityWords =
    [
        // Factors are dimensionless even when their name contains a quantity ("첨두시간계수").
        ("계수", ""), ("PHF", ""),
        ("서비스수준", "level"), ("교통량", "car"), ("보행", "walk"), ("자전거", "bike"), ("버스", "bus"), ("정류장", "bus"),
        ("정차", "bus"), ("탑승", "bus"), ("지체", "delay"), ("속도", "speed"), ("주기", "signal"), ("녹색", "signal"),
        ("황색", "signal"), ("현시", "signal"), ("신호", "signal"), ("조사일시", "calendar"), ("일자", "calendar"), ("시간", "clock"), ("경사", "slope"),
        ("차로 수", "lanes"), ("차로수", "lanes"), ("차로폭", "width"), ("폭", "width"), ("여유", "width"), ("거리", "width"),
        ("길이", "width"), ("구성비", "percent"), ("비율", "percent"), ("(%)", "percent"), ("밀도", "car"),
    ];

    internal static void Draw(Graphics graphics, string name, RectangleF bounds, Color color, bool fillRun = true)
    {
        if (!Shapes.TryGetValue(name, out var shape) || bounds.Width < 4 || bounds.Height < 4) return;
        using var path = new GraphicsPath();
        shape(path);
        var scale = Math.Min(bounds.Width, bounds.Height) / 24f;
        using var matrix = new Matrix();
        matrix.Translate(bounds.X + (bounds.Width - 24 * scale) / 2, bounds.Y + (bounds.Height - 24 * scale) / 2);
        matrix.Scale(scale, scale);
        path.Transform(matrix);
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(color, Math.Max(1.5f, 2f * scale)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        if (name == "run" && fillRun)
        {
            using var brush = new SolidBrush(color);
            graphics.FillPath(brush, path);
        }
        graphics.DrawPath(pen, path);
        if (name == "signal")
        {
            // Lamps: colour fills, except in high contrast where they stay outlines in the given colour.
            (float Y, Color Lamp)[] lamps = [(7, Color.FromArgb(0xE5, 0x3E, 0x3E)), (12, Color.FromArgb(0xF2, 0xB1, 0x1F)), (17, Color.FromArgb(0x1F, 0xA0, 0x5A))];
            var left = bounds.X + (bounds.Width - 24 * scale) / 2;
            var top = bounds.Y + (bounds.Height - 24 * scale) / 2;
            var radius = 2.3f * scale;
            foreach (var (y, lamp) in lamps)
            {
                var box = new RectangleF(left + 12 * scale - radius, top + y * scale - radius, radius * 2, radius * 2);
                if (SystemInformation.HighContrast) { using var outline = new Pen(color, Math.Max(1f, 1.2f * scale)); graphics.DrawEllipse(outline, box); }
                else { using var fill = new SolidBrush(lamp); graphics.FillEllipse(fill, box); }
            }
        }
        graphics.SmoothingMode = smoothing;
    }

    internal static Bitmap Bitmap(string name, int size, Color color)
    {
        var bitmap = new Bitmap(size, size);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        Draw(graphics, name, new RectangleF(0, 0, size, size), color);
        Drawn.Add(bitmap, new(name, color));
        return bitmap;
    }

    private sealed record Source(string Name, Color Color);
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Image, Source> Drawn = new();

    // The same pictogram in the colour of a newly chosen theme, or null for another picture.
    internal static Bitmap? Repaint(Image image, Func<Color, bool, Color> move) =>
        Drawn.TryGetValue(image, out var source) && move(source.Color, true) is var color && color != source.Color
            ? Bitmap(source.Name, image.Width, color) : null;

    private static void Line(GraphicsPath p, float x1, float y1, float x2, float y2)
    {
        p.StartFigure();
        p.AddLine(x1, y1, x2, y2);
    }

    private static void Poly(GraphicsPath p, bool closed, params float[] xy)
    {
        p.StartFigure();
        var points = new PointF[xy.Length / 2];
        for (var i = 0; i < points.Length; i++) points[i] = new PointF(xy[2 * i], xy[2 * i + 1]);
        p.AddLines(points);
        if (closed) p.CloseFigure();
    }

    private static void Dot(GraphicsPath p, float x, float y, float r)
    {
        p.StartFigure();
        p.AddEllipse(x - r, y - r, 2 * r, 2 * r);
    }

    private static void Dash(GraphicsPath p, float x)
    {
        for (var y = 3f; y < 21; y += 6) Line(p, x, y, x, Math.Min(21, y + 3));
    }
}
