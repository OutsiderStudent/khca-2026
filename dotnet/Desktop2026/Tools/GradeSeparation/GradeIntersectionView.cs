using System.Drawing.Drawing2D;
using Khcm.Edition2026.GradeSeparation;

namespace Khcm.Desktop;

// K-GSS dcaa0be app.py IntersectionPreview. The vector points toward the approach origin.
internal sealed class GradeIntersectionView : Control
{
    private static readonly Dictionary<Bearing, PointF> Vectors = new()
    {
        [Bearing.SB] = new(0,-1), [Bearing.NB] = new(0,1), [Bearing.WB] = new(1,0), [Bearing.EB] = new(-1,0),
        [Bearing.SEB] = new(-.707f,-.707f), [Bearing.SWB] = new(.707f,-.707f),
        [Bearing.NWB] = new(.707f,.707f), [Bearing.NEB] = new(-.707f,.707f)
    };

    internal static Bearing[] Defaults(int count) => count switch
    {
        3 => [Bearing.NB,Bearing.WB,Bearing.EB],
        4 => [Bearing.SB,Bearing.NB,Bearing.WB,Bearing.EB],
        5 => [Bearing.SB,Bearing.NB,Bearing.WB,Bearing.EB,Bearing.SEB],
        6 => [Bearing.SB,Bearing.NB,Bearing.WB,Bearing.EB,Bearing.SEB,Bearing.NWB],
        _ => throw new ArgumentOutOfRangeException(nameof(count))
    };

    internal Dictionary<Bearing,int> Arms = [];
    internal Action<Bearing,int>? Change;
    internal HashSet<Bearing> Highlight = [];

    internal GradeIntersectionView()
    {
        DoubleBuffered = ResizeRedraw = true;
        Dock = DockStyle.Top;
        Height = DesktopTheme.Px(this,255);
        DpiChangedAfterParent += (_,_) => { if (Dock == DockStyle.Top) Height = Px(255); };
        TabStop = false;
        AccessibleName = "교차로 접근로 구성";
    }
    private int Px(int n) => DesktopTheme.Px(this,n);
    private (PointF Center,float Radius) Geometry()
    {
        var side = Math.Min(Width,Height);
        return (new(Width/2f,Height/2f),Math.Max(Px(30),(side-Px(side<Px(240) ? 70 : 90))/2f));
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || Change == null) return;
        var (center,radius) = Geometry();
        var dx = e.X-center.X;
        var dy = e.Y-center.Y;
        double best = double.MaxValue;
        Bearing? target = null;
        foreach (var (code,v) in Vectors)
        {
            var d = Math.Clamp(dx*v.X+dy*v.Y,Px(30),radius+Px(28));
            var distance = Math.Sqrt(Math.Pow(dx-d*v.X,2)+Math.Pow(dy-d*v.Y,2));
            if (distance < best) { best=distance; target=code; }
        }
        if (target is { } arm && best <= Px(34)) Change(arm,0);
    }

    internal IEnumerable<(Bearing Code,Rectangle Bounds)> Labels()
    {
        var (center,radius) = Geometry();
        var distance = radius + Px(radius<Px(80) ? 18 : 27);
        foreach (var (code,v) in Vectors)
            yield return (code,new((int)Math.Round(center.X+distance*v.X)-Px(35),
                (int)Math.Round(center.Y+distance*v.Y)-Px(14),Px(70),Px(28)));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.Clear(DesktopTheme.Background);
        using var font = new Font(Font.FontFamily,10,FontStyle.Bold);
        var (center,radius)=Geometry();
        const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
        foreach (var (code,box) in Labels())
        {
            if (Change == null && !Arms.ContainsKey(code)) continue;
            var v=Vectors[code];
            var outer=new PointF(center.X+v.X*radius,center.Y+v.Y*radius);
            bool active=Arms.TryGetValue(code,out int count);
            bool marked=Highlight.Count==0 || Highlight.Contains(code);
            int lanes=Math.Clamp(active ? count : 2,1,6);
            var width=Math.Min(Px(Math.Max(22,7*lanes)),Math.Clamp(radius*.8f,Px(24),Px(70)));
            if (!marked) width=Math.Min(width,Px(18));
            using var road=new Pen(active && marked ? DesktopTheme.Text : DesktopTheme.Divider,width);
            g.DrawLine(road,center,outer);
            using var line=new Pen(active && marked ? DesktopTheme.Surface : DesktopTheme.Background,Px(3)/2f) { DashStyle=DashStyle.Dash };
            for (int i=1; marked && i<lanes; i++)
            {
                float t=width*i/lanes-width/2;
                g.DrawLine(line,center.X-v.Y*t,center.Y+v.X*t,outer.X-v.Y*t,outer.Y+v.X*t);
            }
            TextRenderer.DrawText(g,code.ToString(),font,box,active && marked ? DesktopTheme.Accent : DesktopTheme.Muted,flags);
        }
        int r=(int)Math.Round(Math.Clamp(radius*.45f,Px(17),Px(36)));
        var hub=new Rectangle((int)center.X-r,(int)center.Y-r,2*r,2*r);
        using var fill=new SolidBrush(DesktopTheme.Surface);
        g.FillEllipse(fill,hub);
        TextRenderer.DrawText(g,$"{Arms.Count}지",font,hub,DesktopTheme.Accent,flags);
    }
}
