using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class CorridorSketch : Control
{
    private const int Edge = 14, BarTop = 37, BarHeight = 26, LowerBarOffset = 36;
    private readonly Func<IReadOnlyList<CorridorRow>?> read;
    private readonly MotionClock gradeMotion;
    private IReadOnlyList<CorridorRow>? previousRows, displayedRows;
    private bool revealFirst;

    internal event Action<int>? SegmentSelected;

    public CorridorSketch(Func<IReadOnlyList<CorridorRow>?> read)
    {
        this.read = read;
        gradeMotion = new MotionClock(Invalidate, animateTabs: true, owner: this);
        AccessibleName = "노선 순서와 소구간별 서비스수준";
        TabStop = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    internal void ShowGrades(IReadOnlyList<CorridorRow> rows)
    {
        previousRows = displayedRows;
        displayedRows = rows;
        revealFirst = previousRows is null;
        if (revealFirst || previousRows!.Count != rows.Count ||
            !previousRows.Select(row => row.Los).SequenceEqual(rows.Select(row => row.Los)))
            gradeMotion.Start(revealFirst ? MotionClock.Long : MotionClock.Normal);
        Invalidate();
    }

    internal void ResetGrades()
    {
        displayedRows = previousRows = null;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || Width < 250 || read() is not { Count: > 0 } rows) return;
        var scale = ScaleFor(rows);
        var left = (float)Edge;
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var width = (float)((double)row.Segment.LengthM * scale);
            var top = RowTop(row);
            if (new RectangleF(left, top, width, BarHeight).Contains(e.Location))
            {
                SegmentSelected?.Invoke(i);
                return;
            }
            left += width;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) gradeMotion.Dispose();
        base.Dispose(disposing);
    }

    private double ScaleFor(IReadOnlyList<CorridorRow> rows) =>
        (Width - Edge * 2d) / rows.Sum(row => (double)row.Segment.LengthM);
    private static int RowTop(CorridorRow row) => BarTop + (row.Segment.Kind == CorridorKind.RampRamp ? LowerBarOffset : 0);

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
        RoundedChrome.Draw(g, ClientRectangle, DeviceDpi, Theme.Tone(Color.FromArgb(241, 247, 249)), Theme.Tone(Color.FromArgb(204, 219, 226)));
        const int edge = Edge, top = BarTop;
        var scale = ScaleFor(rows);
        using var ink = new SolidBrush(Theme.Tone(Color.FromArgb(29, 59, 76)));
        using var shade = new HatchBrush(HatchStyle.ForwardDiagonal, Color.FromArgb(165, 255, 246, 218), Color.Transparent);
        using var merge = new Pen(Theme.Tone(Color.FromArgb(55, 104, 126)), 2);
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
        var motion = gradeMotion.At(revealFirst ? MotionClock.Long : MotionClock.Normal, 0, MotionClock.Out);
        var revealRight = edge + (float)((Width - edge * 2) * motion);
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var width = (float)((double)row.Segment.LengthM * scale);
            var right = left + width;
            var mid = left + width / 2;
            var sideRoad = row.Segment.Kind == CorridorKind.RampRamp;
            var barTop = RowTop(row);
            if (sideRoad) g.DrawLine(merge, left - 1, top + 13, right, top + 13);
            var color = GradeColor(row.Los);
            if (!revealFirst && motion < 1 && previousRows is { } old && i < old.Count &&
                old[i].Segment.Name == row.Segment.Name && old[i].Segment.Kind == row.Segment.Kind && old[i].Los != row.Los)
                color = DesktopTheme.Blend(GradeColor(old[i].Los), color, motion);
            using var fill = new SolidBrush(color);
            GraphicsState? state = null;
            if (revealFirst && motion < 1)
            {
                state = g.Save();
                g.IntersectClip(new RectangleF(edge, top, Math.Max(0, revealRight - edge), LowerBarOffset + BarHeight));
            }
            g.FillRectangle(fill, left, barTop, Math.Max(1, width - 1), BarHeight);
            if (row.QueueLengthM > 0)
            {
                var queueWidth = (float)(row.QueueLengthM * scale);
                g.FillRectangle(shade, Math.Max(left, right - queueWidth), top, Math.Min(queueWidth, width), BarHeight);
            }
            if (width > 37)
            {
                var text = $"{row.Index} · {(row.Los.Length > 0 ? row.Los : "—")}";
                g.DrawString(text, Font, Brushes.White, mid - g.MeasureString(text, Font).Width / 2, barTop + 5);
            }
            if (state is not null) g.Restore(state);
            if (row.Segment.Kind is CorridorKind.Merge or CorridorKind.Weaving)
                g.DrawLine(merge, Math.Max(edge, mid - 15), top + 48, mid, top + 26);
            if (row.Segment.Kind is CorridorKind.Diverge or CorridorKind.Weaving)
                g.DrawLine(merge, mid, top + 26, Math.Min(Width - edge, mid + 15), top + 48);
            left = right;
        }
    }
}
