using System.Drawing.Drawing2D;
using System.Globalization;

namespace Khcm.Desktop;

internal sealed class AnalysisSketch : Control
{
    private static readonly Color Paving = Color.FromArgb(57, 71, 83);
    private static readonly Color Ink = Color.FromArgb(27, 47, 58);
    private static readonly Color Tone = Color.FromArgb(17, 106, 117);
    private static readonly Color Highlight = Color.FromArgb(166, 72, 9);

    private Graphics drawing = null!;
    private readonly string module;
    private readonly Func<string> mode;
    private readonly Func<string, object?> read;
    private readonly List<(RectangleF Box, string Direction)> approachButtons = [];
    internal string? Field { get; set; }
    internal string? FieldValue { get; set; }
    internal string? SelectedApproach { get; set; }
    internal int SelectedRow { get; set; } = -1;
    internal event Action<string>? ApproachSelected;

    internal AnalysisSketch(string module, Func<string> mode, Func<string, object?> read)
    {
        this.module = module;
        this.mode = mode;
        this.read = read;
        DoubleBuffered = true;
        AccessibleName = "분석 조건 삽도";
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Invalidate();
    }

    private float PlanScale => Math.Min(ClientSize.Width / 400f, ClientSize.Height / 216f);
    private PointF Origin => new((ClientSize.Width - 400 * PlanScale) / 2, (ClientSize.Height - 216 * PlanScale) / 2);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        approachButtons.Clear();
        if (PlanScale <= 0) return;
        drawing = e.Graphics;
        drawing.Clear(Color.FromArgb(240, 245, 245));
        drawing.SmoothingMode = SmoothingMode.AntiAlias;
        var start = Origin;
        var transform = drawing.Save();
        drawing.TranslateTransform(start.X, start.Y);
        drawing.ScaleTransform(PlanScale, PlanScale);
        var kind = mode();
        var title = string.IsNullOrEmpty(kind) ? module : kind;
        DrawCaption(title.Replace("도시및교외", "도시 및 교외").Replace("고속도로", "고속도로 "), 12, 8, Ink, true);
        switch (module)
        {
            case "비신호교차로":
            case "회전교차로":
                Intersection(kind);
                break;
            case "고속도로기본구간":
                Basic();
                break;
            case "고속도로엇갈림구간":
                Weaving(kind == "연결로-연결로");
                break;
            case "고속도로연결로접속부":
                Ramp(kind);
                break;
            case "연결로일반도로접속부":
                Connector();
                break;
            case "다차로도로":
            case "도시및교외간선도로":
            case "고속도로 종합분석":
                Corridor();
                break;
            case "이차로도로":
                TwoLane(kind == "2+1차로도로 분석");
                break;
            case "대중교통":
                Transit(kind == "운행시격 및 운행시간 산정");
                break;
            case "보행자시설":
                Pedestrian(kind);
                break;
            case "자전거도로":
                Bicycle(kind);
                break;
        }
        drawing.Restore(transform);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || PlanScale <= 0) return;
        var start = Origin;
        var point = new PointF((e.X - start.X) / PlanScale, (e.Y - start.Y) / PlanScale);
        foreach (var (box, direction) in approachButtons)
            if (box.Contains(point))
            {
                ApproachSelected?.Invoke(direction);
                break;
            }
    }

    private string Value(string key) => Convert.ToString(read(key), CultureInfo.CurrentCulture) ?? "";
    private int Number(string key, int fallback = 1) =>
        int.TryParse(Value(key).Replace("차로", "", StringComparison.Ordinal).Trim(), out var number) && number > 0
            ? number : fallback;

    private void Basic()
    {
        var laneCount = Math.Clamp(Number("v일방향본선차로수", 2), 1, 6);
        const float top = 61, bottom = 151;
        var lane = (bottom - top) / laneCount;
        Box(92, top - 15, 250, bottom - top + 34, Paving);
        Line(92, top, 342, top, Color.Goldenrod, 2);
        for (var i = 1; i < laneCount; i++) Line(92, top + i * lane, 342, top + i * lane, Color.White, 1.5f, true);
        Line(92, bottom, 342, bottom, Color.White, 2);
        for (var i = 0; i < laneCount; i++) Arrow(156, top + lane * (i + .5f), 222, top + lane * (i + .5f), Color.WhiteSmoke);
        Mark("v중앙분리대측방여유폭", 78, top - 15, 78, top, 92, 29);
        Mark("v평균차로폭", 78, top, 78, top + lane, 12, top + 5);
        Mark("v길어깨측방여유폭", 78, bottom, 78, bottom + 19, 92, 184);
    }

    private void Weaving(bool rampsOnly)
    {
        Box(34, 62, 332, 67, Paving);
        Polygon(Paving, new(34, 169), new(115, 115), new(283, 115), new(366, 169), new(309, 169),
            new(271, 144), new(127, 144), new(89, 169));
        Line(34, 62, 366, 62, Color.Goldenrod, 2);
        Line(44, 113, 356, 113, Color.White, 1.5f, true);
        if (!rampsOnly) Arrow(74, 80, 316, 80, Accent("v본선교통량vph", Color.White));
        Arrow(108, 133, 295, 96, Accent("v유입교통량vph", Color.White));
        Arrow(108, 96, 295, 133, Accent("v유출교통량vph", Color.White));
        Arrow(137, 138, 260, 138, Accent("v유입유출교통량vph", Color.White));
        Mark("v엇갈림구간길이", 115, 173, 283, 173, 119, 182);
    }

    private void Ramp(string kind)
    {
        var exit = kind.Contains("분류", StringComparison.Ordinal);
        var upper = kind.Contains("좌측", StringComparison.Ordinal);
        var mainLanes = Math.Clamp(Number("v본선일방향차로수", 2), 2, 6);
        Box(32, 70, 336, 69, Paving);
        for (var i = 1; i < mainLanes; i++)
            Line(32, 70 + 69f * i / mainLanes, 368, 70 + 69f * i / mainLanes, Color.WhiteSmoke, 1.3f, true);
        var edge = upper ? 70 : 139;
        var side = upper ? -1 : 1;
        float Mirror(float x) => exit ? 400 - x : x;
        Polygon(Paving, new(Mirror(73), edge + side * 38), new(Mirror(153), edge),
            new(Mirror(317), edge), new(Mirror(277), edge + side * 16), new(Mirror(172), edge + side * 16),
            new(Mirror(116), edge + side * 38));
        Arrow(65, 104, 310, 104, Accent("v본선교통량_vph", Color.White));
        if (exit) Arrow(Mirror(170), edge + side * 7, Mirror(111), edge + side * 33, Color.White);
        else Arrow(107, edge + side * 33, 176, edge + side * 7, Color.White);
        var y = upper ? 50 : 170;
        var key = exit ? "v감속차로길이" : "v가속차로길이";
        var markedKey = Field is "vL_A1구간" or "vL_A2구간" or "vL_D1구간" or "vL_D2구간" ? Field : key;
        var a = markedKey is "vL_A2구간" or "vL_D2구간" ? 220 : 153;
        var b = markedKey is "vL_A1구간" or "vL_D1구간" ? 220 : 317;
        Mark(markedKey, Mirror(a), y, Mirror(b), y, 120, upper ? 25 : 181);
    }

    private void Connector()
    {
        Box(31, 94, 338, 30, Paving);
        foreach (var x in new[] { 106, 267 })
        {
            Box(x, 54, 27, 109, Paving);
            Line(x + 13, 55, x + 13, 91, Color.Goldenrod, 1);
            Line(x + 13, 127, x + 13, 163, Color.Goldenrod, 1);
            DrawCaption(x == 106 ? "교차로 1" : "교차로 2", x - 10, 30, Ink);
        }
        Arrow(143, 109, 255, 109, Color.White);
        Mark("v교차로사이내부링크길이", 124, 173, 279, 173, 112, 183);
    }

    private void Corridor()
    {
        var total = Number("v소구간수", 3);
        var value = Math.Min(total, 7);
        var first = Math.Clamp(SelectedRow - value / 2, 0, total - value);
        const float start = 36, end = 361, mid = 106;
        Box(start, 87, end - start, 38, Paving);
        var separation = (end - start) / value;
        for (var i = 0; i < value; i++)
        {
            var x = start + i * separation;
            var selected = i + first == SelectedRow;
            if (selected) Box(x, 87, separation, 38, Highlight);
            Line(x, 70, x, 139, Color.FromArgb(153, 175, 177), 1.3f);
            DrawCaption($"{i + first + 1}구간", x + 2, 141, selected ? Highlight : Ink, selected);
            if (module == "도시및교외간선도로") Signal(x + separation - 13, 52);
        }
        Arrow(52, mid, 347, mid, Color.WhiteSmoke);
        if (total > value) DrawCaption($"전체 {total}구간", 12, 178, Ink);
        if (module == "도시및교외간선도로" && read("v중앙버스전용차로유무") is true)
            Line(start, 114, end, 114, Color.DeepSkyBlue, 2, true);
        if (module == "고속도로 종합분석")
        {
            for (var i = 0; i < 5; i++) Box(68 + i * 29, 93, 18, 8, Color.Gold);
            DrawCaption("대기행렬", 68, 61, Ink);
            DrawCaption("통과용량", 267, 61, Ink);
        }
    }

    private void TwoLane(bool passing)
    {
        Box(33, 75, 334, 64, Paving);
        Line(33, 107, 367, 107, Color.Gold, 2, !passing);
        Arrow(230, 90, 165, 90, Color.White);
        Arrow(154, 125, 220, 125, Color.White);
        if (passing)
        {
            Polygon(Paving, new(90, 139), new(128, 161), new(269, 161), new(307, 139));
            Line(120, 140, 280, 140, Color.White, 1.5f, true);
            Mark("v221차로도로상류부길이_L_up_m", 33, 168, 90, 168, 32, 173, "상류부");
            Mark("v221앞지르기차로구간길이_L_pl_m", 90, 168, 307, 168, 147, 173, "앞지르기 구간");
            Mark("v221차로도로하류부길이_L_dn_m", 307, 168, 367, 168, 312, 173, "하류부");
        }
        else
            Mark("v총구간길이", 33, 153, 367, 153, 150, 166, "총 구간 길이");
    }

    private void Transit(bool hours)
    {
        if (hours)
        {
            Line(52, 105, 348, 105, Tone, 3);
            for (var i = 0; i < 5; i++)
            {
                var x = 52 + i * 74;
                Line(x, 94, x, 116, Ink, 2);
            }
            DrawCaption("첫차 " + Value("v운행_첫차시간"), 48, 124, Accent("v운행_첫차시간", Ink));
            DrawCaption("막차 " + Value("v운행_막차시간"), 275, 124, Accent("v운행_막차시간", Ink));
            Mark("v운행_노선평균운행시격", 126, 81, 200, 81, 105, 50, "평균 운행시격");
            return;
        }
        Box(34, 75, 332, 72, Paving);
        Line(34, 111, 366, 111, Color.White, 1.5f, true);
        Arrow(329, 94, 280, 94, Color.WhiteSmoke);
        Arrow(290, 128, 341, 128, Color.WhiteSmoke);
        Box(130, 115, 142, 26, Accent("v정류장길이", Tone));
        Box(152, 119, 94, 11, Color.WhiteSmoke);
        Box(256, 119, 10, 13, Color.WhiteSmoke);
        Line(34, 147, 366, 147, Ink, 2);
        Line(157, 136, 169, 136, Color.WhiteSmoke, 2);
        Line(236, 136, 248, 136, Color.WhiteSmoke, 2);
        DrawCaption("뒷문 하차", 133, 170, Accent("v하차승객_인", Ink), Field == "v하차승객_인");
        DrawCaption("앞문 승차", 220, 170, Accent("v승차승객_인", Ink), Field == "v승차승객_인");
        Arrow(163, 139, 156, 163, Accent("v하차승객_인", Tone));
        Arrow(250, 163, 242, 139, Accent("v승차승객_인", Tone));
        Mark("v정류장길이", 130, 66, 272, 66, 150, 41);
    }

    private void Pedestrian(string kind)
    {
        switch (kind)
        {
            case "대기공간":
                Box(98, 57, 204, 101, Accent("v대기공간_대기공간면적", Tone));
                for (var i = 0; i < 12; i++) Dot(121 + i % 6 * 31, 85 + i / 6 * 43, 4, Color.White);
                DrawCaption("대기공간 면적 (m²)", 119, 175, Accent("v대기공간_대기공간면적", Ink));
                break;
            case "계단":
                var points = new List<PointF> { new(72, 155) };
                for (var i = 0; i < 5; i++) points.AddRange([new(98 + i * 34, 155 - i * 15), new(98 + i * 34, 140 - i * 15)]);
                points.Add(new(304, 80));
                using (var pen = new Pen(Tone, 4)) drawing.DrawLines(pen, points.ToArray());
                Mark("v계단_유효보도폭", 158, 177, 260, 177, 165, 184, "유효 보도폭");
                break;
            case "신호횡단보도":
                Box(73, 64, 249, 94, Paving);
                for (var i = 0; i < 9; i++) Box(95 + i * 22, 79, 12, 62, Color.WhiteSmoke);
                Signal(323, 42);
                Mark("v신호_횡단보도길이", 95, 171, 281, 171, 125, 182);
                Mark("v신호_유효횡단보도폭", 307, 79, 307, 141, 321, 107, "유효폭");
                break;
            default:
                Box(69, 68, 248, 77, Color.FromArgb(157, 195, 196));
                Box(69, 117, 248, 28, Tone);
                for (var i = 0; i < 4; i++) Dot(96 + i * 61, 132, 5, Color.WhiteSmoke);
                Arrow(105, 90, 270, 90, Paving);
                Mark("v보행자_보행자도로폭", 50, 68, 50, 145, 78, 40);
                Mark("v보행자_방해보도폭", 331, 117, 331, 145, 232, 168);
                break;
        }
    }

    private void Bicycle(string kind)
    {
        if (kind == "도시가로상자전거도로")
        {
            var total = Number("v도시가로상_신호교차로수", 3);
            var count = Math.Min(total, 6);
            var first = Math.Clamp(SelectedRow - count / 2, 0, total - count);
            var width = 300f / (count + 1);
            var selectedLink = Field is "v도시가로상_링크길이" or "v도시가로상_자전거순행속도" ? SelectedRow - first : -1;
            Box(50, 92, 300, 26, Tone);
            if (selectedLink >= 0) Box(50 + selectedLink * width, 92, width, 26, Highlight);
            for (var i = 0; i < count; i++)
            {
                var x = 50 + (i + 1) * width;
                Line(x, 78, x, 130, Color.White, 2);
                if (selectedLink < 0 && i + first == SelectedRow) Box(x - 14, 49, 29, 16, Highlight);
                Signal(x - 11, 52);
            }
            for (var i = 0; i <= count; i++) DrawCaption($"{i + first + 1}링크", 51 + i * width, 138, i == selectedLink ? Highlight : Ink);
            if (Field == "v도시가로상_링크길이" && selectedLink >= 0)
                Mark(Field, 50 + selectedLink * width, 163, 50 + (selectedLink + 1) * width, 163, 58, 174);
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
            Signal(280, 42);
            for (var i = 0; i < 9; i++) Box(68 + i * 30, 148, 13, 18, Paving);
        }
        var key = kind switch
        {
            "노상자전거도로 - 양방통행" => "v양방통행_자전거도로폭",
            "노상자전거도로 - 신호교차로" => "v신호교차로_자전거도로폭",
            "자전거보행자겸용도로" => "v보행자_자전거도로폭",
            "노상자전거도로 - 일방통행" => "v일방통행_자전거도로폭",
            _ => "v기본구간_자전거도로폭",
        };
        Mark(key, 45, top, 45, 144, 73, 176, "자전거도로 폭");
    }

    private void Intersection(string kind)
    {
        var round = module == "회전교차로";
        var center = new PointF(202, 120);
        var major = kind == "양방향정지 비신호교차로" ? Value("v주도로선택") : "";
        var entries = new List<(int Index, PointF End, bool Active)>();
        for (var i = 0; i < 8; i++)
        {
            if (!round && i % 2 != 0) continue;
            var direction = SignalTopology.Directions[i];
            var angle = (-90 + i * 45) * MathF.PI / 180;
            var isActive = read($"vd{direction}_접근로활성") is true;
            var end = new PointF(center.X + MathF.Cos(angle) * 130, center.Y + MathF.Sin(angle) * 63);
            entries.Add((i, end, isActive));
            if (!isActive) continue;
            var width = 16 + 5 * Math.Clamp(Number($"v{direction}_{(round ? "진입차로수" : "접근로전체차로수")}"), 1, 7);
            Line(center.X, center.Y, end.X, end.Y, Paving, width);
            if (major.Contains(direction, StringComparison.Ordinal)) Line(center.X, center.Y, end.X, end.Y, Color.Gold, 2, true);
            if (round && read($"v{direction}_우회전전용차로") is true)
                Line((end.X + center.X) / 2, (end.Y + center.Y) / 2 + 7, end.X, end.Y + 7, Color.WhiteSmoke, 1.4f);
        }
        if (round)
        {
            Dot(center.X, center.Y, 33, Paving);
            Dot(center.X, center.Y, Number("v회전차로수") > 1 ? 12 : 17, Color.FromArgb(119, 170, 140));
            Arrow(227, 119, 219, 137, Color.WhiteSmoke);
            Arrow(177, 122, 186, 104, Color.WhiteSmoke);
        }
        else
            Dot(center.X, center.Y, 20, Paving);
        foreach (var (index, end, isActive) in entries)
        {
            var direction = SignalTopology.Directions[index];
            var box = new RectangleF(end.X - 23, end.Y - 10, 46, 20);
            var selected = direction == SelectedApproach;
            RoundedChrome.Draw(drawing, Rectangle.Round(box), (int)Math.Round(DeviceDpi / PlanScale),
                selected ? Tone : isActive ? Color.WhiteSmoke : Color.FromArgb(215, 230, 229), Tone);
            DrawCaption(!isActive ? $"+ {direction}" : direction, box.X + 5, box.Y + 1,
                selected ? Color.White : Ink, isActive);
            approachButtons.Add((box, direction));
        }
        if (!string.IsNullOrEmpty(major))
            DrawCaption($"주도로 {major.Replace("~", "–")}", 12, 187, Accent("v주도로선택", Ink));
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
        var text = label ?? AnalysisInputOptions.Label(key);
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
        using var font = new Font(Font.FontFamily, 11, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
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

    private void Polygon(Color color, params PointF[] points)
    {
        using var brush = new SolidBrush(color);
        drawing.FillPolygon(brush, points);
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
