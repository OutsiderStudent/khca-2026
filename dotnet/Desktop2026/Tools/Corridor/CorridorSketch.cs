using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class CorridorSketch : Control
{
    private readonly Func<IReadOnlyList<CorridorRow>?> read;

    public CorridorSketch(Func<IReadOnlyList<CorridorRow>?> read)
    {
        this.read = read;
        AccessibleName = "노선 순서와 소구간별 서비스수준";
        TabStop = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public static Color GradeColor(string los) => los switch
    {
        "A" => Color.FromArgb(26, 105, 72),
        "B" => Color.FromArgb(41, 113, 94),
        "C" => Color.FromArgb(32, 102, 145),
        "D" => Color.FromArgb(124, 96, 35),
        "E" => Color.FromArgb(158, 71, 30),
        "" => Color.FromArgb(91, 102, 114),
        _ => Color.FromArgb(164, 47, 49),
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var rows = read();
        if (Width < 250 || Height < 80 || rows is null || rows.Count == 0) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RoundedChrome.Draw(g, ClientRectangle, DeviceDpi, Color.FromArgb(241, 247, 249), Color.FromArgb(204, 219, 226));
        const int edge = 14;
        const int top = 37;
        var scale = (Width - edge * 2d) / rows.Sum(row => (double)row.Segment.LengthM);
        using var ink = new SolidBrush(Color.FromArgb(29, 59, 76));
        using var shade = new HatchBrush(HatchStyle.ForwardDiagonal, Color.FromArgb(165, 255, 246, 218), Color.Transparent);
        using var merge = new Pen(Color.FromArgb(55, 104, 126), 2);
        g.DrawString("상류 → 하류 · 길이 비례", Font, ink, edge, 9);
        if (rows.Any(row => row.Segment.Kind == CorridorKind.RampRamp))
        {
            const string legend = "아래쪽 띠 · 측도 또는 연결로 엇갈림";
            g.DrawString(legend, Font, ink, Width - edge - g.MeasureString(legend, Font).Width, 9);
        }
        var hasQueue = rows.Any(row => row.QueueLengthM > 0);
        if (hasQueue)
        {
            const string legend = "빗금 · 15분 종료 시 대기행렬";
            g.DrawString(legend, Font, ink, Width - edge - g.MeasureString(legend, Font).Width, 9);
        }

        var left = (float)edge;
        foreach (var row in rows)
        {
            var width = (float)((double)row.Segment.LengthM * scale);
            var right = left + width;
            var mid = left + width / 2;
            using var fill = new SolidBrush(GradeColor(row.Los));
            var sideRoad = row.Segment.Kind == CorridorKind.RampRamp;
            var barTop = sideRoad ? top + 36 : top;
            if (sideRoad) g.DrawLine(merge, left - 1, top + 13, right, top + 13);
            g.FillRectangle(fill, left, barTop, Math.Max(1, width - 1), 26);
            if (row.QueueLengthM > 0)
            {
                var queueWidth = (float)(row.QueueLengthM * scale);
                g.FillRectangle(shade, Math.Max(left, right - queueWidth), top, Math.Min(queueWidth, width), 26);
            }
            if (width > 37)
            {
                var text = $"{row.Index} · {(row.Los.Length > 0 ? row.Los : "—")}";
                g.DrawString(text, Font, Brushes.White, mid - g.MeasureString(text, Font).Width / 2, barTop + 5);
            }
            if (row.Segment.Kind is CorridorKind.Merge or CorridorKind.Weaving)
                g.DrawLine(merge, Math.Max(edge, mid - 15), top + 48, mid, top + 26);
            if (row.Segment.Kind is CorridorKind.Diverge or CorridorKind.Weaving)
                g.DrawLine(merge, mid, top + 26, Math.Min(Width - edge, mid + 15), top + 48);
            left = right;
        }
    }
}
