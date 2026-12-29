using System.Drawing.Drawing2D;
using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class DiamondPairCanvas : Control
{
    // A box that is typed in, or a place that does something. Commit returns the reason of a refusal.
    private sealed record Item(string Key, RectangleF Bounds, string Name, string? Edit, Func<string, string?>? Commit, Action? Click);

    private static readonly Color Asphalt = Color.FromArgb(0x25, 0x37, 0x44), Crossing = Color.FromArgb(0x3B, 0x50, 0x60), Freeway = Color.FromArgb(0xB9, 0xC3, 0xCC), Centre = Color.FromArgb(0xF2, 0xC1, 0x4E), Go = Color.FromArgb(0x12, 0x80, 0x5C), Still = Color.FromArgb(0xC3, 0xCB, 0xD2);
    private static Color Ground => Theme.Tone(Color.FromArgb(0xF0, 0xF6, 0xF8));
    private static Color Street => Theme.Tone(Color.FromArgb(0xE6, 0xEA, 0xEE));
    private static Color Alarm => Theme.Tone(Color.FromArgb(0xFB, 0xE3, 0xE6));
    private static Color AlarmInk => Theme.Tone(Color.FromArgb(0x8A, 0x1F, 0x30));
    private static Color Good => Theme.Tone(Color.FromArgb(0x1D, 0x7A, 0x46));
    private static Color Differs => Theme.Tone(Color.FromArgb(0xB4, 0x54, 0x0A));
    private static Color RampInk => Theme.Tone(Color.FromArgb(0xA4, 0x48, 0x0F));
    private static Color LeftInk => Theme.Tone(Color.FromArgb(0x1F, 0x5F, 0xA8));

    private readonly DiamondPairView view;
    private readonly TextBox editor = new() { BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Center, Visible = false };
    private readonly List<Item> items = [];
    private Item? editing;
    private string focus = "", hover = "";
    private bool closing;
    // Null while the places are measured, the target while they are painted.
    private Graphics? g;
    private Font? italic;

    internal bool Editing => editing is not null;
    private float Scaling => DeviceDpi / 96f;
    private DiamondPairInput Input => view.Input;
    private DiamondPairResult Result => view.Result;

    internal DiamondPairCanvas(DiamondPairView view)
    {
        this.view = view;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        AccessibleName = "결합부 입력";
        AccessibleRole = AccessibleRole.Grouping;
        BackColor = DesktopTheme.Background;
        Controls.Add(editor);
        editor.Leave += (_, _) => Close(true);
        FontChanged += (_, _) => { italic?.Dispose(); italic = null; Fit(); };
        Disposed += (_, _) => italic?.Dispose();
    }

    private bool tight;
    private float Row => tight ? 25 : 30;
    private float VolumeRow => tight ? 34 : 42;

    internal void Fit()
    {
        if (IsDisposed || view.ClientSize.Width <= 0) return;
        var width = view.ClientSize.Width;
        // A window that is a little too low for the page takes lower rows and cards, so that nothing has to be scrolled.
        int Tall() { items.Clear(); return (int)Math.Ceiling(Compose(width / Scaling) * Scaling) + 1; }
        tight = false;
        var height = Tall();
        if (height > view.ClientSize.Height)
        {
            tight = true;
            var lower = Tall();
            if (lower <= view.ClientSize.Height) height = lower;
            else
            {
                tight = false;
                height = Tall();
            }
        }
        if (Size != new Size(width, height)) Size = new(width, height);
        if (Location.X != 0) Left = 0;
        Invalidate();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); Fit(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        g = e.Graphics;
        try
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Compose(Width / Scaling);
            if (Focused && items.FirstOrDefault(item => item.Key == focus) is { } at && at != editing)
                DesktopTheme.FocusRing(g, this, Rectangle.Inflate(Device(at.Bounds), Px(2), Px(2)));
        }
        finally { g = null; }
    }

    private int Px(float value) => (int)Math.Round(value * Scaling);
    private Rectangle Device(RectangleF box) => Rectangle.Round(new RectangleF(box.X * Scaling, box.Y * Scaling, box.Width * Scaling, box.Height * Scaling));
    private float Wide(string text, bool bold = false) => TextRenderer.MeasureText(text, bold ? DesktopTheme.Bold(this) : Font, Size.Empty, TextFormatFlags.NoPadding).Width / Scaling + 2;

    // Parts of the picture. They do nothing while the places are measured.
    private float Write(string text, float x, float y, float width, float height, Color ink, TextFormatFlags align = TextFormatFlags.Left, bool bold = false, bool slanted = false)
    {
        if (g is not null) TablePaint.DrawText(g, text, Device(new(x, y, width, height)), ink, bold ? DesktopTheme.Bold(this) : slanted ? italic ??= new Font(Font, FontStyle.Italic) : Font, align);
        return x + width;
    }

    private void Fill(RectangleF box, Color color, Color? edge = null, float radius = 0, float thickness = 1)
    {
        if (g is null) return;
        if (radius > 0) { DesktopTheme.Round(g, Device(box), Px(radius), color, edge ?? color, thickness); return; }
        using var brush = new SolidBrush(color);
        g.FillRectangle(brush, Device(box));
    }

    private void Rule(float y, float width) => Fill(new(1, y, width - 2, 1), DesktopTheme.Divider);

    // A box to type in. Derived values were not typed here.
    private void Box(string key, RectangleF box, string name, string shown, string edit, Func<string, string?> commit, Color? ink = null, bool missing = false, bool derived = false, bool cell = false)
    {
        if (g is null) { items.Add(new(key, box, name, edit, commit, null)); return; }
        if (editing?.Key == key) missing = false;
        if (cell && missing) Fill(new(box.X + 1, box.Y + 1, box.Width - 1, box.Height - 1), TablePaint.MissingFill);
        if (cell && editing?.Key == key) Fill(box, DesktopTheme.Surface, DesktopTheme.Accent, 4, 2);
        if (!cell) Fill(box, missing ? TablePaint.MissingFill : DesktopTheme.Surface, missing ? TablePaint.MissingEdge : editing?.Key == key ? DesktopTheme.Accent : DesktopTheme.InputBorder, 8);
        Write(shown, box.X + 4, box.Y, box.Width - 8, box.Height, derived ? DesktopTheme.Muted : ink ?? DesktopTheme.Text, TextFormatFlags.HorizontalCenter, bold: !derived && cell, slanted: derived);
    }

    private void Press(string key, RectangleF box, string text, Action click, bool accent = false, bool link = false)
    {
        if (g is null) { items.Add(new(key, box, text, null, null, click)); return; }
        if (!link) Fill(box, hover == key ? DesktopTheme.Hover : DesktopTheme.Surface, DesktopTheme.InputBorder, box.Height / 2);
        Write(text, box.X + 4, box.Y, box.Width - 8, box.Height, accent || link ? DesktopTheme.AccentText : DesktopTheme.Text, link ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter);
    }

    private static string Show(double value, string format = "#,0.#") => value.ToString(format, CultureInfo.InvariantCulture);
    private static bool Read(string text, out double value) => double.TryParse(text.Replace(",", "").Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);

    private float Head(int number, string title, string note, float y, float width, float right = 0)
    {
        Fill(new(16, y + 6, 24, 24), DesktopTheme.Accent, radius: 12);
        Write($"{number}", 16, y + 6, 24, 24, Color.White, TextFormatFlags.HorizontalCenter, bold: true);
        var end = Write(title, 50, y, Wide(title, true) + 4, 36, DesktopTheme.AccentText, bold: true) + 10;
        if (width - right - end - 16 > Math.Min(280, Wide(note))) Write(note, end, y, width - right - end - 16, 36, DesktopTheme.Muted);
        return y + (tight ? 32 : 36);
    }

    private float Compose(float width)
    {
        // The card grows with its parts.
        if (g is not null) Fill(new(0, 0, width - 1, Height / Scaling - 1), DesktopTheme.Surface, DesktopTheme.Divider, 10);
        var y = Junctions(Head(1, "교차로 두 개와 거리", "열려 있는 신호교차로 분석이나 저장한 파일에서 고릅니다. 비신호교차로와 회전교차로는 고를 수 없습니다.", 0, width), width);
        if (Result.Issue is not (DiamondPairIssue.None or DiamondPairIssue.Volume or DiamondPairIssue.Standing)) y = Notice(y, width);
        if (Result.Links.Count > 0) y = Volumes(y, width);
        if (Result.Phases.Count > 0) y = Signals(y, width);
        return y + 8;
    }

    private float Notice(float y, float width)
    {
        var guide = Result.Issue is DiamondPairIssue.Junction or DiamondPairIssue.Distance;
        var lines = SpacedText.Wrap(Result.Message, Font, Px(width - 64));
        var line = SpacedText.LineHeight(this, Font) / Scaling;
        var height = lines.Count * line + 16;
        Fill(new(16, y + 10, width - 32, height), guide ? DesktopTheme.AccentTint : Alarm, radius: 8);
        for (var i = 0; i < lines.Count; i++) Write(lines[i], 32, y + 18 + i * line, width - 64, line, guide ? DesktopTheme.AccentText : AlarmInk);
        return y + height + 20;
    }

    private float Junctions(float y, float width)
    {
        var height = tight ? 172f : 176f;
        float first = width * .35f, second = width * .65f, middle = width / 2, box = Math.Min(330, width * .26f);
        if (g is not null)
        {
            var saved = g.Save();
            g.SetClip(Device(new(1, y, width - 2, height)));
            g.ScaleTransform(Scaling, Scaling);
            g.TranslateTransform(0, y);
            using SolidBrush ground = new(Ground), road = new(Asphalt), freeway = new(Freeway), crossing = new(Crossing);
            using Pen centre = new(Centre, 2), dashes = new(Color.White, 2) { DashPattern = [4, 3.5f] }, span = new(DesktopTheme.Muted, 1.5f), ramp = new(Asphalt, 32);
            g.FillRectangle(ground, 0, 0, width, height);
            g.DrawBezier(ramp, first, 80, first, 40, first + 10, 14, first + 72, -14);
            g.DrawBezier(ramp, second, 104, second, 140, second - 10, 164, second - 72, 190);
            g.FillRectangle(freeway, middle - 35, 0, 70, height);
            g.DrawLine(dashes, middle, 0, middle, height);
            g.FillRectangle(road, 0, 70, width, 44);
            g.DrawLine(centre, 0, 92, width, 92);
            foreach (var x in new[] { first, second }) g.FillRectangle(crossing, x - 24, 66, 48, 52);
            Arrow([new(first + 36, 103), new(second - 42, 103)], Color.White, 2, 7);
            Arrow([new(second - 36, 81), new(first + 42, 81)], Color.White, 2, 7);
            g.DrawLine(span, first, 134, second, 134);
            foreach (var x in new[] { first, second }) g.DrawLine(span, x, 128, x, 140);
            g.Restore(saved);
        }
        for (var side = 0; side < 2; side++)
        {
            var at = side;
            float x = side == 0 ? 24 : width - 24 - box, spot = side == 0 ? first : second;
            Write($"{side + 1}", spot - 24, y + 80, 48, 24, Color.White, TextFormatFlags.HorizontalCenter, bold: true);
            Write($"교차로 {side + 1}", x, y + 6, box, 24, DesktopTheme.Muted);
            var chosen = view.Junction(side);
            var bounds = new RectangleF(x, y + 32, box, 32);
            if (g is null) items.Add(new($"junction{side}", bounds, $"교차로 {side + 1} 고르기", null, null, () => view.ShowChoices(at, new Point(Device(bounds).Left, Device(bounds).Bottom))));
            else
            {
                Fill(bounds, chosen is null ? TablePaint.MissingFill : hover == $"junction{side}" ? DesktopTheme.Hover : DesktopTheme.Surface, chosen is null ? TablePaint.MissingEdge : DesktopTheme.InputBorder, 8);
                Write(chosen is null ? "신호교차로 고르기" : view.JunctionName(side), x + 12, y + 32, box - 40, 32, DesktopTheme.Text, bold: chosen is not null);
                DesktopTheme.Chevron(g, this, Device(new(x + box - 28, y + 38, 20, 20)), ArrowDirection.Down, DesktopTheme.Muted);
            }
            if (chosen is null) continue;
            if (view.IsStale(side)) Press($"again{side}", new(x, y + 122, box, 26), "탭의 값이 바뀌었습니다. 다시 가져오기", () => AppMessage.TryInputAction(view.FindForm()!, () => view.Refresh(at)), link: true);
            else Write($"신호교차로 · 주기 {Show(chosen.Cycle)}초 · {chosen.Stages.Count}현시", x, y + 122, box, 26, DesktopTheme.Muted);
        }
        Box("distance", new(middle - 50, y + 140, 100, 30), "교차로 사이 거리 (m)", Input.Distance > 0 ? Show(Input.Distance) + " m" : "거리 (m)", Input.Distance > 0 ? Show(Input.Distance, "0.##") : "", text =>
        {
            if (!Read(text, out var metres) || metres is <= 0 or > 10000) return "교차로 사이 거리는 0보다 크고 10,000 이하인 값(m)으로 넣으세요.";
            view.SetDistance(metres);
            return null;
        }, missing: Input.Distance <= 0);
        if (second - middle - 60 > 110) Write("교차로 사이 거리", middle + 62, y + 142, second - middle - 66, 26, DesktopTheme.Muted);
        return y + height;
    }

    private void Arrow(PointF[] path, Color color, float width, float head, bool solid = false)
    {
        if (g is null) return;
        using var pen = new Pen(color, width) { LineJoin = LineJoin.Round };
        PointF tip = path[^1], from = path[^2];
        var angle = Math.Atan2(tip.Y - from.Y, tip.X - from.X);
        PointF Turned(double turn, float size) => new((float)(tip.X + size * Math.Cos(angle + turn)), (float)(tip.Y + size * Math.Sin(angle + turn)));
        g.DrawLines(pen, path);
        if (!solid) { g.DrawLines(pen, [Turned(2.5, head), tip, Turned(-2.5, head)]); return; }
        using var brush = new SolidBrush(color);
        g.FillPolygon(brush, [Turned(0, head), Turned(2.4, head), Turned(-2.4, head)]);
    }

    private float Volumes(float y, float width)
    {
        Rule(y, width);
        y = Head(2, "교차로 사이 교통량", "나가는 교통량과 들어오는 교통량이 같아야 계산합니다. 여기서 고친 값은 이 분석에만 쓰고 원래 교차로는 바꾸지 않습니다.", y, width);
        var narrow = width < 900;
        var inline = width >= 1230;
        Fill(new(1, y, width - 2, 24), DesktopTheme.HeaderFill);
        Rule(y, width);
        Write("방향", 16, y, 100, 24, DesktopTheme.Muted);
        Write(narrow ? "나가는 교통량 → 들어오는 교통량 (대/시)" : "앞 교차로에서 나가는 교통량 (대/시)", 126, y, 360, 24, DesktopTheme.Muted);
        if (!narrow) Write("뒤 교차로로 들어오는 교통량 (대/시)", 522, y, 340, 24, DesktopTheme.Muted);
        y += 24;
        foreach (var link in Result.Links)
        {
            Rule(y, width);
            var forward = link.Entered == DiamondLeg.EastLink;
            Write(forward ? $"{view.Forward} 1 → 2" : $"{view.Back} 2 → 1", 16, y, 108, VolumeRow, DesktopTheme.Text, bold: true);
            Sum(link.Parts[0], link.Parts[1], link.Leaving, "연결로 좌회전", 126, y, false);
            if (!narrow) Write("→", 490, y, 24, VolumeRow, DesktopTheme.Text, TextFormatFlags.HorizontalCenter);
            else Write("→", 98, y + VolumeRow, 24, VolumeRow, DesktopTheme.Text, TextFormatFlags.HorizontalCenter);
            Sum(link.Parts[2], link.Parts[3], link.Entering, "좌회전", narrow ? 126 : 522, narrow ? y + VolumeRow : y, !link.Matches);
            if (link.Matches) Write("✓ 같음", width - 116, y, 100, VolumeRow, Good, TextFormatFlags.Right, bold: true);
            var rows = narrow ? 2 * VolumeRow : VolumeRow;
            if (!link.Matches)
            {
                var line = inline ? y : y + rows - 4;
                Write($"{Show(Math.Abs(link.Leaving - link.Entering))}대/시 다름", inline ? 862 : 126, line, inline ? width - 862 - 288 : 120, VolumeRow, Differs, inline ? TextFormatFlags.Right : TextFormatFlags.Left, bold: true);
                for (var side = 0; side < 2; side++)
                {
                    // Junction 1 leaves eastbound and is entered westbound.
                    var keepLeaving = (side == 0) == forward;
                    var place = inline ? width - 280 + side * 134 : 252 + side * 138;
                    Press($"fit{link.Entered}{side}", new(place, line + (VolumeRow - 28) / 2, 128, 28), $"교차로 {side + 1}에 맞추기", () => view.Change(DiamondPair.Balance(Input, link, keepLeaving)), accent: true);
                }
                if (!inline) rows += 38;
            }
            y += rows;
        }
        return y;

        void Sum((DiamondLeg Leg, SignalTurn Turn, double Volume) through, (DiamondLeg Leg, SignalTurn Turn, double Volume) left, double total, string turn, float x, float top, bool alert)
        {
            x = Write("직진", x, top, Wide("직진") + 6, VolumeRow, DesktopTheme.Text);
            Volume(through, "직진", x, 72, alert, null);
            x = Write("+", x + 72, top, 20, VolumeRow, DesktopTheme.Muted, TextFormatFlags.HorizontalCenter);
            x = Write(turn, x, top, Wide(turn) + 6, VolumeRow, DesktopTheme.Text);
            Volume(left, turn, x, 64, false, turn.Length > 3 ? RampInk : LeftInk);
            x = Write("=", x + 64, top, 20, VolumeRow, DesktopTheme.Muted, TextFormatFlags.HorizontalCenter);
            Write(Show(total), x, top, 64, VolumeRow, DesktopTheme.Text, bold: true);

            void Volume((DiamondLeg Leg, SignalTurn Turn, double Volume) part, string name, float at, float size, bool missing, Color? ink) =>
                Box($"volume{part.Leg}{part.Turn}", new(at, top + (VolumeRow - 30) / 2, size, 30), $"교차로 {(DiamondPair.AtFirst(part.Leg) ? 1 : 2)} {name} 교통량", Show(part.Volume), Show(part.Volume, "0.##"), text =>
                {
                    // An empty box goes back to the junction.
                    if (text.Trim().Length > 0 && (!Read(text, out var value) || value > 20000)) return "교통량은 0~20,000대/시로 넣으세요. 비우면 신호교차로의 값으로 돌아갑니다.";
                    view.Change(DiamondPair.With(Input, part.Leg, part.Turn, item => item with { Volume = text.Trim().Length == 0 || !Read(text, out var typed) ? null : typed }));
                    return null;
                }, ink, missing);
        }
    }

    private float Signals(float y, float width)
    {
        Rule(y, width);
        const string late = "교차로 2가 교차로 1보다", start = "초 늦게 시작";
        float right = Wide(late) + Wide(start) + 90;
        Head(3, "함께 켜지는 신호", "두 신호교차로의 현시를 시간 순서로 합쳐 보여줍니다. 녹색 화살표가 그 시간에 가는 방향입니다.", y, width, right);
        var low = width < right + 230;
        if (low) y += 32;
        var x = width - 16 - Wide(start);
        Write(start, x, y, Wide(start), 36, DesktopTheme.Text);
        var cycle = Result.FirstCycle ?? 0;
        Box("offset", new(x - 64, y + 3, 56, 30), "교차로 2가 늦게 시작하는 시간 (초)", Show(Input.Offset), Show(Input.Offset, "0.##"), text =>
        {
            if (!Read(text.Trim().Length == 0 ? "0" : text, out var seconds) || seconds >= cycle) return $"늦게 시작하는 시간은 0 이상, 주기 {Show(cycle)}초 미만으로 넣으세요.";
            view.Change(Input with { Offset = seconds });
            return null;
        });
        Write(late, x - 72 - Wide(late), y, Wide(late), 36, DesktopTheme.Text);
        y += tight ? 34 : 36;
        y = Cards(y, width);
        var both = width >= 1180;
        var each = both ? (width - 48) / 2 : width - 32;
        var top = y + (tight ? 6 : 10);
        var first = Table(16, top, each, 0);
        var second = both ? Table(32 + each, top, each, 1) : Table(16, first + 12, each, 1);
        y = Math.Max(first, second) + (tight ? 2 : 6);
        var note = SpacedText.Wrap("서 있는 차: 녹색이 켜질 때 두 교차로 사이에 서 있는 차의 평균 대수(현장 조사값) · 빈 녹색: 녹색인데 앞 교차로가 막혀 들어오는 차가 없는 시간 · 차로이용률: 기울인 숫자는 차로 수와 교통량으로 정한 기본값", Font, Px(width - 32));
        var line = SpacedText.LineHeight(this, Font) / Scaling;
        for (var i = 0; i < note.Count; i++) Write(note[i], 16, y + 4 + i * line, width - 32, line, DesktopTheme.Muted);
        return y + 4 + note.Count * line;
    }

    private float Cards(float y, float width)
    {
        const float gap = 12;
        float plan = tight ? 100 : 134, height = plan + 70;
        var count = Result.Phases.Count;
        var across = Math.Clamp((int)((width - 32 + gap) / (252 + gap)), 1, Math.Max(1, Math.Min(count, 6)));
        // Six cards stand better as three and three than as five and one.
        var rows = (count + across - 1) / across;
        across = (count + rows - 1) / rows;
        var size = (width - 32 - gap * (across - 1)) / across;
        Fill(new(1, y, width - 2, rows * (height + gap) + 8), DesktopTheme.HeaderFill);
        Rule(y, width);
        for (var i = 0; i < count; i++)
        {
            var phase = Result.Phases[i];
            var box = new RectangleF(16 + i % across * (size + gap), y + 8 + i / across * (height + gap), size, height);
            Fill(box, DesktopTheme.Surface, DesktopTheme.Border, 10);
            Write($"{i + 1}현시", box.X + 10, box.Y + 6, 80, 24, DesktopTheme.Text, bold: true);
            Write($"{Show(phase.Start)}~{Show(phase.End)}초", box.Right - 130, box.Y + 6, 120, 24, DesktopTheme.AccentText, TextFormatFlags.Right, bold: true);
            Plan(new(box.X + 10, box.Y + 32, box.Width - 20, plan), phase);
            if (phase.Empty.Count == 0) continue;
            var names = string.Join("·", phase.Empty.Select(leg => (leg == DiamondLeg.EastLink ? view.Forward : view.Back) + " 직진"));
            Fill(new(box.X + 10, box.Y + plan + 36, box.Width - 20, 26), Alarm, radius: 6);
            Write(size < 330 ? $"{names} 빈 녹색" : $"{names}: 녹색이지만 들어오는 차 없음", box.X + 14, box.Y + plan + 36, box.Width - 28, 26, AlarmInk, TextFormatFlags.HorizontalCenter);
        }
        return y + rows * (height + gap) + 8;
    }

    // Each movement on a plan of 300 by 150: the start, then corners that are rounded, then the tip.
    private static readonly Dictionary<(DiamondLeg, SignalTurn), PointF[]> Paths = new()
    {
        [(DiamondLeg.WestRoad, SignalTurn.Through)] = [new(8, 87), new(130, 87)], [(DiamondLeg.WestRoad, SignalTurn.Right)] = [new(8, 92), new(80, 92), new(80, 134)],
        [(DiamondLeg.WestLink, SignalTurn.Through)] = [new(172, 63), new(60, 63)], [(DiamondLeg.WestLink, SignalTurn.Left)] = [new(172, 70), new(87, 70), new(87, 134)],
        [(DiamondLeg.NorthRamp, SignalTurn.Left)] = [new(88, 12), new(88, 80), new(130, 80)], [(DiamondLeg.NorthRamp, SignalTurn.Through)] = [new(84, 12), new(84, 134)],
        [(DiamondLeg.NorthRamp, SignalTurn.Right)] = [new(81, 12), new(81, 58), new(40, 58)],
        [(DiamondLeg.EastRoad, SignalTurn.Through)] = [new(292, 63), new(170, 63)], [(DiamondLeg.EastRoad, SignalTurn.Right)] = [new(292, 58), new(220, 58), new(220, 16)],
        [(DiamondLeg.EastLink, SignalTurn.Through)] = [new(128, 87), new(240, 87)], [(DiamondLeg.EastLink, SignalTurn.Left)] = [new(128, 80), new(213, 80), new(213, 16)],
        [(DiamondLeg.SouthRamp, SignalTurn.Left)] = [new(212, 138), new(212, 70), new(170, 70)], [(DiamondLeg.SouthRamp, SignalTurn.Through)] = [new(216, 138), new(216, 16)],
        [(DiamondLeg.SouthRamp, SignalTurn.Right)] = [new(219, 138), new(219, 92), new(260, 92)],
    };

    private static PointF[] Rounded(PointF[] path)
    {
        if (path.Length == 2) return path;
        const float cut = 12;
        PointF Near(PointF corner, PointF to)
        {
            var length = MathF.Abs(to.X - corner.X) + MathF.Abs(to.Y - corner.Y);
            return new(corner.X + (to.X - corner.X) / length * cut, corner.Y + (to.Y - corner.Y) / length * cut);
        }
        PointF a = Near(path[1], path[0]), b = path[1], c = Near(path[1], path[2]);
        return [path[0], .. Enumerable.Range(0, 7).Select(i => { float t = i / 6f, s = 1 - t; return new PointF(s * s * a.X + 2 * s * t * b.X + t * t * c.X, s * s * a.Y + 2 * s * t * b.Y + t * t * c.Y); }), path[2]];
    }

    private void Plan(RectangleF box, DiamondPairPhase phase)
    {
        if (g is null) return;
        var saved = g.Save();
        g.ScaleTransform(Scaling, Scaling);
        var scale = Math.Min(box.Width / 300, box.Height / 150);
        g.TranslateTransform(box.X + (box.Width - 300 * scale) / 2, box.Y + (box.Height - 150 * scale) / 2);
        g.ScaleTransform(scale, scale);
        using (var road = new SolidBrush(Street))
        using (var centre = new Pen(Centre, 1.5f))
        {
            foreach (var part in (RectangleF[])[new(0, 54, 300, 42), new(76, 0, 34, 150), new(190, 0, 34, 150)]) g.FillRectangle(road, part);
            g.DrawLine(centre, 0, 75, 74, 75);
            g.DrawLine(centre, 112, 75, 188, 75);
            g.DrawLine(centre, 226, 75, 300, 75);
        }
        // The green ones last, over the others.
        foreach (var row in Result.Greens.OrderBy(row => phase.Green.Contains((row.Leg, row.Turn))))
        {
            var on = phase.Green.Contains((row.Leg, row.Turn));
            Arrow(Rounded(Paths[(row.Leg, row.Turn)]), on ? Go : Still, on ? 4 : 2, on ? 8 : 6, solid: true);
        }
        g.Restore(saved);
        foreach (var (number, x) in new[] { ("1", 98f), ("2", 201f) })
            Write(number, box.X + (box.Width - 300 * scale) / 2 + x * scale - 10, box.Y + (box.Height - 150 * scale) / 2 + 100 * scale, 20, 20, DesktopTheme.Muted, TextFormatFlags.HorizontalCenter);
    }

    private float Table(float x, float y, float width, int side)
    {
        string[] titles = [$"교차로 {side + 1}", "켜지는 시간", "녹색 (초)", "서 있는 차 (대)", "빈 녹색 (초)", "쓰는 녹색 (초)", "차로이용률"];
        float[] parts = [.18f, .17f, .11f, .15f, .13f, .14f, .12f];
        var rows = Result.Greens.Where(row => DiamondPair.AtFirst(row.Leg) == (side == 0)).ToArray();
        var height = Row * (rows.Length + 1);
        Fill(new(x, y, width, height), DesktopTheme.Surface, DesktopTheme.Divider, 10);
        var edges = new float[8];
        for (var i = 0; i < 7; i++) edges[i + 1] = edges[i] + parts[i] * width;
        for (var i = 0; i < 7; i++) Write(titles[i], x + edges[i] + 4, y, parts[i] * width - 8, Row, DesktopTheme.Muted, TextFormatFlags.HorizontalCenter, bold: i == 0);
        var counted = DiamondPair.Counted(Input);
        for (var r = 0; r < rows.Length; r++)
        {
            var row = rows[r];
            var top = y + Row * (r + 1);
            RectangleF Cell(int i) => new(x + edges[i], top, parts[i] * width, Row);
            void Text(int i, string text, bool bold = false) => Write(text, x + edges[i] + 4, top, parts[i] * width - 8, Row, DesktopTheme.Text, TextFormatFlags.HorizontalCenter, bold);
            Fill(new(x + 1, top, width - 2, 1), DesktopTheme.Divider);
            if (view.Marked(row)) Fill(new(x + 1, top + 1, width - 2, Row - 2), DesktopTheme.AccentTint);
            Write(row.Movement, x + 10, top, edges[1] - 12, Row, DesktopTheme.Text);
            Text(1, $"{Show(row.Start)}~{Show(row.End)}초", true);
            Text(2, Show(row.Green));
            var used = row.Counts && row.Volume > 0;
            if (used)
                Box($"standing{row.Leg}{row.Turn}", Cell(3), $"교차로 {side + 1} {row.Movement} 서 있는 차 (대)", counted ? row.Standing is { } cars ? Show(cars, "0.##") : "" : "다시 조사", counted && row.Standing is { } now ? Show(now, "0.##") : "", text =>
                {
                    if (text.Trim().Length > 0 && (!Read(text, out var value) || value > 500)) return "서 있는 차는 0~500대로 넣으세요(없으면 0).";
                    view.Change(DiamondPair.Count(Input, row.Leg, row.Turn, text.Trim().Length == 0 || !Read(text, out var typed) ? null : typed));
                    return null;
                }, missing: !counted || row.Standing is null, derived: !counted, cell: true);
            else Fill(new(x + edges[3] + 1, top + 1, parts[3] * width - 1, Row - 1), DesktopTheme.DisabledFill);
            Text(4, row.Empty > 0 ? Show(row.Empty) : "–");
            Text(5, row.Used is { } green ? ResultNumber.Format(green, 1, ResultMeasure.Supply) : "–");
            if (row.Volume > 0)
            {
                var own = Input.Movements.Any(item => (item.Leg, item.Turn) == (row.Leg, row.Turn) && item.LaneUse is not null);
                Box($"use{row.Leg}{row.Turn}", Cell(6), $"교차로 {side + 1} {row.Movement} 차로이용률계수", Show(row.LaneUse, "0.00#"), own ? Show(row.LaneUse, "0.###") : "", text =>
                {
                    if (text.Trim().Length > 0 && (!Read(text, out var value) || value is < 1 or > 2)) return "차로이용률계수는 1~2로 넣으세요. 비우면 기본값으로 돌아갑니다.";
                    view.Change(DiamondPair.With(Input, row.Leg, row.Turn, item => item with { LaneUse = text.Trim().Length == 0 || !Read(text, out var typed) ? null : typed }));
                    return null;
                }, derived: !own, cell: true);
            }
            else Fill(new(x + edges[6] + 1, top + 1, parts[6] * width - 2, 28), DesktopTheme.DisabledFill);
        }
        for (var i = 1; i < 7; i++) Fill(new(x + edges[i], y + 1, 1, height - 2), DesktopTheme.Divider);
        return y + height;
    }

    private Item? At(Point point) => items.LastOrDefault(item => Device(item.Bounds).Contains(point));

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var at = At(e.Location);
        Cursor = at is null ? Cursors.Default : at.Commit is null ? Cursors.Hand : Cursors.IBeam;
        var key = at is { Commit: null } ? at.Key : "";
        if (key == hover) return;
        hover = key;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (hover.Length == 0) return;
        hover = "";
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (editing is not null && !Close(true)) return;
        if (!Focused) Focus();
        if (e.Button == MouseButtons.Left && At(e.Location) is { } at) Activate(at.Key);
    }

    private void Activate(string key, string? typed = null)
    {
        if (items.FirstOrDefault(item => item.Key == key) is not { } item) return;
        focus = key;
        Reveal(item);
        if (item.Click is { } click) { click(); return; }
        editing = item;
        var bounds = Device(item.Bounds);
        editor.Text = typed ?? item.Edit;
        editor.AccessibleName = item.Name;
        editor.SetBounds(bounds.X + Px(6), bounds.Y + (bounds.Height - editor.PreferredHeight) / 2 + CenteredText.EditShift(this), bounds.Width - Px(12), editor.PreferredHeight);
        editor.Visible = true;
        editor.Focus();
        if (typed is null) editor.SelectAll(); else editor.SelectionStart = editor.TextLength;
        Invalidate();
    }

    internal void Finish() { if (editing is not null && !Close(true)) throw new InvalidDataException("넣고 있는 값을 확인하세요."); }
    internal void Cancel() => Close(false);

    // False keeps the box open with a refused value.
    private bool Close(bool keep)
    {
        if (closing || editing is not { } item) return true;
        closing = true;
        try
        {
            var text = editor.Text;
            var focused = editor.Focused;
            // The box closes first: the value can open a message.
            editing = null;
            editor.Visible = false;
            if (focused) Focus();
            Invalidate();
            if (!keep || text == item.Edit || item.Commit!(text) is not { } reason) return true;
            view.Say(reason);
            closing = false;
            Activate(item.Key, text);
            editor.SelectAll();
            return false;
        }
        finally { closing = false; }
    }

    private void Step(int step)
    {
        if (items.Count == 0) return;
        var at = items.FindIndex(item => item.Key == focus);
        focus = items[at < 0 ? step > 0 ? 0 : items.Count - 1 : Math.Clamp(at + step, 0, items.Count - 1)].Key;
        var item = items.First(item => item.Key == focus);
        AccessibleDescription = item.Name;
        AccessibilityNotifyClients(AccessibleEvents.DescriptionChange, -1);
        Reveal(item);
        Invalidate();
    }

    private void Reveal(Item item)
    {
        var box = Device(item.Bounds);
        int top = -view.AutoScrollPosition.Y, height = view.ClientSize.Height, margin = Px(16);
        var target = box.Top < top + margin ? box.Top - margin : box.Bottom > top + height - margin ? box.Bottom + margin - height : top;
        if (target != top) view.AutoScrollPosition = new Point(0, Math.Max(0, target));
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        if (items.All(item => item.Key != focus) && items.Count > 0) focus = items[0].Key;
        Invalidate();
    }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Enter || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Control || e.Alt) return;
        switch (e.KeyCode)
        {
            case Keys.Left or Keys.Up: Step(-1); break;
            case Keys.Right or Keys.Down: Step(1); break;
            case Keys.Enter or Keys.F2 or Keys.Space: Activate(focus); break;
            case Keys.Delete when items.FirstOrDefault(item => item.Key == focus) is { Commit: { } commit }: commit(""); break;
            default: return;
        }
        e.Handled = e.SuppressKeyPress = true;
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (!char.IsAsciiDigit(e.KeyChar) && e.KeyChar != '.' || items.FirstOrDefault(item => item.Key == focus)?.Commit is null) return;
        Activate(focus, e.KeyChar.ToString());
        e.Handled = true;
    }

    // Tab goes through the boxes, then out of the canvas.
    protected override bool ProcessDialogKey(Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        if ((keyData & (Keys.Control | Keys.Alt)) != 0 || key is not (Keys.Tab or Keys.Enter or Keys.Escape)) return base.ProcessDialogKey(keyData);
        if (key == Keys.Escape) { if (editing is null) return base.ProcessDialogKey(keyData); Close(false); return true; }
        if (key == Keys.Enter && editing is null) return base.ProcessDialogKey(keyData);
        var step = keyData.HasFlag(Keys.Shift) ? -1 : 1;
        if (editing is not null && !Close(true)) return true;
        var at = items.FindIndex(item => item.Key == focus);
        if (key == Keys.Tab && (at + step < 0 || at + step >= items.Count)) return base.ProcessDialogKey(keyData);
        Step(step);
        return true;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (editing is not null) Close(true);
        base.OnMouseWheel(e);
    }
}
