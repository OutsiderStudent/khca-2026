using System.Drawing.Drawing2D;
using Khcm.Edition2026.GradeSeparation;

namespace Khcm.Desktop;

internal sealed class GradeDiagram : Control
{
    internal Dictionary<Bearing,int> Arms = [];
    internal Action<Bearing,int>? Change, Lane;
    private readonly List<(Rectangle Box,Action Click)> targets = [];
    internal GradeDiagram()
    {
        DoubleBuffered = ResizeRedraw = true;
        Dock = DockStyle.Top;
        Height = DesktopTheme.Px(this, 255);
        AccessibleName = "접근로와 차로 · 방향 선택으로 추가 또는 제외";
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        targets.Clear();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var p = new Point(Width/2, Height/2);
        var h = DesktopTheme.Px(this, 24);
        using var road = new Pen(DesktopTheme.Border, h);
        Point At(Bearing b, double radius)
        {
            var angle = (int)b * Math.PI / 4;
            return new(p.X + (int)(Math.Sin(angle) * Math.Min(Width/2-3*h, 7*h)*radius),
                p.Y - (int)(Math.Cos(angle)*(Height/2-h)*radius));
        }
        foreach (var b in Arms.Keys) g.DrawLine(road, p, At(b, .92));
        void Hit(Point center, string text, int width, Action action)
        {
            var r = new Rectangle(center.X-width/2,center.Y-h/2,width,h);
            DesktopTheme.Round(g, r, 5, DesktopTheme.Surface, DesktopTheme.Border);
            TextRenderer.DrawText(g,text,Font,r,DesktopTheme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            targets.Add((r,action));
        }
        foreach (var b in Enum.GetValues<Bearing>())
        {
            var point = At(b,1);
            if (!Arms.TryGetValue(b,out var count))
            {
                Hit(point,"+"+b,h*3,()=>Change?.Invoke(b,0));
                continue;
            }
            Hit(point,b+" ×",h*3,()=>Change?.Invoke(b,0));
            Hit(new(point.X-2*h,point.Y),"−",h,()=>Change?.Invoke(b,-1));
            Hit(new(point.X+2*h,point.Y),"+",h,()=>Change?.Invoke(b,1));
            var mid = At(b,.53);
            var shown = Math.Min(count,4);
            for (int i=0;i<shown;i++)
            {
                int lane=i;
                Hit(new(mid.X+(2*i+1-shown)*h/2,mid.Y), (lane+1).ToString(),h,()=>Lane?.Invoke(b,lane));
            }
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left)
            targets.LastOrDefault(t=>t.Box.Contains(e.Location)).Click?.Invoke();
    }
}

internal sealed class GradePlot : Control
{
    internal Pair? Pair;
    internal GradePlot()
    {
        DoubleBuffered = ResizeRedraw = true;
        Dock = DockStyle.Left;
        Width = DesktopTheme.Px(this, 268);
        Visible = false;
    }
    internal Bitmap Export()
    {
        if (Pair == null) throw new ArgumentException("도표 판정이 필요합니다.");
        int side = (int)Math.Round(71 * 300 / 25.4);
        var image = new Bitmap(side,side);
        image.SetResolution(300,300);
        using var g = Graphics.FromImage(image);
        Draw(g,side);
        return image;
    }
    protected override void OnPaint(PaintEventArgs e) => Draw(e.Graphics, Math.Min(Math.Min(Width,Height), (int)Math.Round(71*DeviceDpi/25.4)));
    private void Draw(Graphics g, int side)
    {
        if (Pair is not { First: var a, Second: var b } || side < 1) return;
        g.Clear(Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(side/300f,side/300f);
        double maxX = Math.Max(a.C,a.Q)*1.1, maxY = Math.Max(b.C,b.Q)*1.1;
        PointF At(double x,double y) => new(40+(float)(231*x/maxX),258-(float)(221*y/maxY));
        using var font = new Font(Font.FontFamily,13,GraphicsUnit.Pixel);
        g.FillRectangle(Brushes.MistyRose,40,37,231,221);
        var bounds = At(a.C,b.C);
        var state = g.Save();
        g.SetClip(new RectangleF(40,bounds.Y,bounds.X-40,258-bounds.Y));
        g.FillRectangle(Brushes.PeachPuff,40,37,231,221);
        void Boundary(double x, double y, Brush brush)
        {
            var left = At(0,y);
            var right = At(x,0);
            g.FillPolygon(brush, new PointF[] {At(0,0),left,right});
            g.DrawLine(Pens.SlateGray,left,right);
        }
        Boundary(a.PPrime,b.PPrime,Brushes.LightGoldenrodYellow);
        Boundary(a.P,b.P,Brushes.PaleGreen);
        g.Restore(state);
        g.DrawRectangle(Pens.Gray,40,37,231,221);
        var q = At(a.Q,b.Q);
        g.FillEllipse(Brushes.MidnightBlue,q.X-5,q.Y-5,10,10);
        g.DrawString($"{b.Code} ↑  {b.Q:N0}    {a.Code} →  {a.Q:N0}    {Pair.Grade}",font,Brushes.Black,22,10);
        g.DrawString("A · F ≤ 1     B · H ≤ 1",font,Brushes.Black,38,262);
        g.DrawString("C · H > 1     D · q > C",font,Brushes.Black,38,279);
    }
}
