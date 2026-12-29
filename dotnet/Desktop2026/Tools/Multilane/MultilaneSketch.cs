using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class MultilaneSketch : Control
{
    private readonly Func<MultilaneInput> read;

    public MultilaneSketch(Func<MultilaneInput> read)
    {
        this.read = read;
        AccessibleName = "다차로도로 소구간과 신호 위치 개념도";
        TabStop = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 350 || Height < 100) return;
        var input = read();
        var design = input.Mode == MultilaneMode.Design;
        var sections = design
            ? new[] { (Length: 1m, Lanes: input.PlanLanes, Signals: input.SignalDensity == 0 ? 0 : 1) }
            : input.Segments.Select(s => (s.LengthKm, s.Lanes, s.Signals)).ToArray();
        if (sections.Length == 0) return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RoundedChrome.Draw(g, ClientRectangle, DeviceDpi, Theme.Tone(Color.FromArgb(242, 247, 250)), Theme.Tone(Color.FromArgb(202, 219, 227)));
        const int edge = 15;
        const int top = 40;
        var x = (float)edge;
        var scale = (Width - edge * 2) / (float)sections.Sum(s => s.Item1);
        using var ink = new SolidBrush(Theme.Tone(Color.FromArgb(28, 55, 71)));
        using var pavement = new SolidBrush(Color.FromArgb(38, 58, 71));
        using var line = new Pen(Color.FromArgb(213, 227, 231)) { DashStyle = DashStyle.Dash };
        using var cap = new AdjustableArrowCap(3, 4);
        using var arrow = new Pen(Color.White, 1.5f) { CustomEndCap = cap };
        using var lamp = new SolidBrush(Color.FromArgb(240, 183, 62));
        g.DrawString(design ? "설계안 · 임계교차로 개념도" : "분석 방향 → · 편도 차로와 신호등 개념도", Font, ink, edge, 9);

        for (var i = 0; i < sections.Length; i++)
        {
            var (length, laneCount, signalCount) = sections[i];
            var span = scale * (float)length;
            var roadHeight = Math.Max(2, laneCount) * 8;
            g.FillRectangle(pavement, x, top, Math.Max(1, span - 1), roadHeight);
            for (var lane = 1; lane < laneCount; lane++)
                g.DrawLine(line, x + 1, top + lane * 8, x + span - 1, top + lane * 8);
            if (span > 75)
            {
                var center = top + roadHeight / 2f;
                g.DrawLine(arrow, x + 9, center, x + Math.Min(span / 2, 52), center);
                var label = laneCount == 0 ? "편도 차로 미지정" : design ? $"편도 {laneCount}차로" : $"{i + 1}구간 · {laneCount}차로";
                g.DrawString(label, Font, ink, x + 1, top + roadHeight + 8);
            }
            var shownSignals = Math.Min(signalCount, Math.Max(0, (int)span / 18));
            for (var j = 0; j < shownSignals; j++)
            {
                var y = x + span * (j + 1) / (shownSignals + 1);
                g.FillEllipse(lamp, y - 4, top - 5, 8, 8);
            }
            x += span;
        }
    }
}
