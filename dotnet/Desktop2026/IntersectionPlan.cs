using Khcm.Edition2026;
using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

internal sealed class IntersectionPlan(Func<Approach?> missing, Func<MajorAxis> axis, Func<bool> stopped) : Control
{
    private readonly Dictionary<Approach, Rectangle> hitAreas = new();
    internal event Action<Approach>? ApproachSelected;
    internal Func<Approach?>? ActiveApproach { get; set; }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        hitAreas.Clear();
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var center = new Point(Width / 2, Height / 2);
        var reach = Math.Min(Width - 145, Height - 50) / 2;
        if (reach < 25) return;
        var endpoints = new Point[]
        {
            new(center.X, center.Y - reach), new(center.X + reach, center.Y),
            new(center.X, center.Y + reach), new(center.X - reach, center.Y),
        };
        using var major = new Pen(Color.FromArgb(38, 91, 107), 25);
        using var minor = new Pen(Color.FromArgb(83, 104, 116), 19);
        using var centerLine = new Pen(Color.Gold, 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        using var selected = new SolidBrush(SystemInformation.HighContrast ? SystemColors.Highlight : Color.FromArgb(29, 103, 133));
        foreach (var approach in Enum.GetValues<Approach>())
        {
            if (approach == missing()) continue;
            var end = endpoints[(int)approach];
            var isMajor = !stopped() || UnsignalizedAnalysis.IsMajor(approach, axis());
            e.Graphics.DrawLine(isMajor ? major : minor, center, end);
            if (isMajor) e.Graphics.DrawLine(centerLine, center, end);
            var box = approach switch
            {
                Approach.North => new Rectangle(end.X - 30, end.Y - 28, 60, 24),
                Approach.South => new Rectangle(end.X - 30, end.Y + 5, 60, 24),
                Approach.East => new Rectangle(end.X + 6, end.Y - 12, 60, 24),
                _ => new Rectangle(end.X - 66, end.Y - 12, 60, 24),
            };
            hitAreas[approach] = Rectangle.Union(box,
                Rectangle.Inflate(Rectangle.FromLTRB(Math.Min(center.X, end.X), Math.Min(center.Y, end.Y),
                    Math.Max(center.X, end.X), Math.Max(center.Y, end.Y)), 12, 12));
            var label = UnsignalizedAnalysis.ApproachName(approach) + (isMajor ? "" : " · 정지");
            if (ActiveApproach?.Invoke() == approach) e.Graphics.FillRectangle(selected, box);
            TextRenderer.DrawText(e.Graphics, label, Font, box,
                ActiveApproach?.Invoke() == approach ? SystemColors.HighlightText : ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = hitAreas.Values.Any(area => area.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        foreach (var (approach, area) in hitAreas)
        {
            if (!area.Contains(e.Location)) continue;
            ApproachSelected?.Invoke(approach);
            break;
        }
    }
}
