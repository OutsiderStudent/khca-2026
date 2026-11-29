using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

internal sealed class RoundaboutPlan(Func<string[]> names, Func<int> laneCount, Func<int?> selected) : Control
{
    private readonly List<(int Index, Point Point)> approaches = [];
    internal event Action<int>? ApproachSelected;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        approaches.Clear();
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rows = names();
        if (rows.Length == 0 || Width < 240 || Height < 120) return;
        var contrast = SystemInformation.HighContrast;
        RoundedChrome.Draw(g, ClientRectangle, DeviceDpi, contrast ? SystemColors.Window : Color.FromArgb(240, 246, 247),
            contrast ? SystemColors.WindowFrame : Color.FromArgb(208, 224, 225));
        var asphalt = contrast ? SystemColors.WindowText : Color.FromArgb(57, 71, 83);
        var paint = contrast ? SystemColors.Window : Color.WhiteSmoke;
        var focus = contrast ? SystemColors.Highlight : Color.FromArgb(26, 108, 124);
        var center = new PointF(Width / 2f, Height / 2f + 7);
        var reach = Math.Min(Height / 2f - 32, Width / 2f - 80);
        const float ring = 35;
        using var approach = new Pen(asphalt, 24);
        using var active = new Pen(focus, 27);
        using var marking = new Pen(paint, 1) { DashStyle = DashStyle.Dash };
        for (var i = 0; i < rows.Length; i++)
        {
            var angle = -MathF.PI / 2 + MathF.Tau * i / rows.Length;
            var forward = new PointF(MathF.Cos(angle), MathF.Sin(angle));
            PointF At(float distance) => new(center.X + distance * forward.X, center.Y + distance * forward.Y);
            var end = At(reach);
            g.DrawLine(selected() == i ? active : approach, At(ring - 6), end);
            g.DrawLine(marking, At(ring + 1), end);
            var label = Point.Round(At(reach + 9));
            approaches.Add((i, label));
            var text = new Rectangle(label.X - 56, label.Y - 9, 112, 18);
            TextRenderer.DrawText(g, rows[i], Font, text, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        using var ringBrush = new SolidBrush(asphalt);
        using var island = new SolidBrush(contrast ? SystemColors.Window : Color.FromArgb(135, 183, 150));
        g.FillEllipse(ringBrush, center.X - ring, center.Y - ring, ring * 2, ring * 2);
        var inner = laneCount() == 2 ? 14 : 19;
        g.FillEllipse(island, center.X - inner, center.Y - inner, inner * 2, inner * 2);
        if (laneCount() == 2) g.DrawEllipse(marking, center.X - 24, center.Y - 24, 48, 48);
        FacilityPreview.Arrow(g, paint, center.X + 12, center.Y - 28, center.X - 11, center.Y - 28);
        FacilityPreview.Arrow(g, paint, center.X - 12, center.Y + 28, center.X + 11, center.Y + 28);
        TextRenderer.DrawText(g, "접근로를 클릭하면 입력표로 이동", Font, new Point(12, 8), ForeColor);
    }

    private int? ApproachAt(Point point)
    {
        return approaches.Where(item => Math.Abs(point.X - item.Point.X) <= 36 && Math.Abs(point.Y - item.Point.Y) <= 13)
            .OrderBy(item => Math.Abs(point.X - item.Point.X) + Math.Abs(point.Y - item.Point.Y))
            .Select(item => (int?)item.Index).FirstOrDefault();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = ApproachAt(e.Location) is null ? Cursors.Default : Cursors.Hand;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && ApproachAt(e.Location) is int index) ApproachSelected?.Invoke(index);
    }
}
