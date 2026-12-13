using System.Drawing.Drawing2D;
using Khcm.Edition2026.GradeSeparation;

namespace Khcm.Desktop;

// K-GSS dcaa0be chart.py render_pair_chart. Report inks do not follow the window palette.
internal sealed class GradeChart : Control
{
    private Pair? pair;
    private Bitmap? preview;
    internal Pair? Pair
    {
        get => pair;
        set { pair = value; ResetImage(); }
    }

    internal GradeChart()
    {
        DoubleBuffered = ResizeRedraw = true;
        BackColor = Color.White;
        Width = DesktopTheme.Px(this, 300);
        TabStop = false;
        FontChanged += (_, _) => ResetImage();
    }

    private void ResetImage()
    {
        preview?.Dispose();
        preview = null;
        Invalidate();
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) preview?.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Pair == null) return;
        int side = Math.Min(Width, Height);
        if (side <= 0) return;
        preview ??= Export();
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.DrawImage(preview, (Width-side)/2, (Height-side)/2, side, side);
    }

    internal Bitmap Export(bool detailed = false)
    {
        var data = Pair ?? throw new ArgumentException("도표 판정이 필요합니다.");
        var model = new GradeDrawing(data, detailed);
        int size = detailed ? GradeDrawing.DetailSide : GradeDrawing.PrintSide;
        var bitmap = new Bitmap(size, size);
        try
        {
            bitmap.SetResolution(300,300);
            using var g = Graphics.FromImage(bitmap);
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PageUnit = GraphicsUnit.Pixel;
            var scale = size / 839f;
            g.ScaleTransform(scale, scale);
            Draw(g, model, data);
            return bitmap;
        }
        catch { bitmap.Dispose(); throw; }
    }

    private void Draw(Graphics g, GradeDrawing model, Pair data)
    {
        var plot = model.Plot;
        static Color Ink(string hex) => ColorTranslator.FromHtml("#"+hex);
        void Area(PointF[] points, string color, HatchStyle style, Color pattern)
        {
            using var fill = new SolidBrush(Ink(color));
            using var hatch = new HatchBrush(style, pattern, Color.Transparent);
            g.FillPolygon(fill, points);
            g.FillPolygon(hatch, points);
        }
        using (var shape = new GraphicsPath())
        {
            shape.AddArc(plot.Left, plot.Top, 12,12,180,90);
            shape.AddArc(plot.Right-12,plot.Top,12,12,270,90);
            shape.AddArc(plot.Right-12,plot.Bottom-12,12,12,0,90);
            shape.AddArc(plot.Left,plot.Bottom-12,12,12,90,90);
            shape.CloseFigure();
            using var fill = new SolidBrush(Ink("FFE0E3"));
            using var hatch = new HatchBrush(HatchStyle.DiagonalCross,Color.FromArgb(28,70,78,92),Color.Transparent);
            g.FillPath(fill, shape);
            g.FillPath(hatch, shape);
        }
        Area(model.Capacity,"FFE5C2",HatchStyle.BackwardDiagonal,Color.FromArgb(28,90,75,40));
        var saved = g.Save();
        g.SetClip(RectangleF.FromLTRB(plot.Left,model.Capacity[2].Y,model.Capacity[2].X,plot.Bottom));
        Area(model.Improved,"D7E8FF",HatchStyle.Vertical,Color.FromArgb(26,44,84,138));
        Area(model.Basic,"C9F2DD",HatchStyle.Horizontal,Color.FromArgb(25,34,110,74));
        g.Restore(saved);

        var letterBounds = new List<RectangleF>();
        void TextBox(string text, RectangleF box, int pixels, string color, bool bold = false,
            StringAlignment align = StringAlignment.Center)
        {
            using var brush = new SolidBrush(Ink(color));
            using var format = new StringFormat(StringFormat.GenericTypographic)
            {
                Alignment = align, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap
            };
            for (int height = pixels; height >= 9; height--)
            {
                using var font = new Font(Font.FontFamily,height,bold ? FontStyle.Bold : FontStyle.Regular,GraphicsUnit.Pixel);
                var extent = g.MeasureString(text,font,10000,format);
                if (extent.Width > box.Width || extent.Height > box.Height) continue;
                float left = align switch
                {
                    StringAlignment.Near => box.Left,
                    StringAlignment.Far => box.Right - extent.Width,
                    _ => box.Left + (box.Width - extent.Width) / 2
                };
                var bounds = new RectangleF(left,box.Top + (box.Height - extent.Height) / 2,extent.Width,extent.Height);
                if (color == "C9363E" && (bounds.Left < 0 || bounds.Right > GradeDrawing.PrintSide)) continue;
                if (color == "4A5565") letterBounds.Add(bounds);
                if (color == "C9363E" && height > 9 && letterBounds.Any(r => r.IntersectsWith(bounds))) continue;
                g.DrawString(text,font,brush,box,format);
                return;
            }
            throw new ArgumentException("도표에 표시할 숫자나 이름이 너무 깁니다.");
        }
        using var grid = new Pen(Ink("D9E0EA"),1) { DashStyle = DashStyle.Dash };
        using var blue = new Pen(Ink("2375E8"),2) { DashStyle = DashStyle.Dash };
        using var green = new Pen(Ink("15935B"),2);
        using var axis = new Pen(Ink("1E2A3A"),2);
        for (int i=0; i<=5; i++)
        {
            float x = plot.Left + plot.Width*i/5, y = plot.Bottom - plot.Height*i/5;
            g.DrawLine(grid,x,plot.Top,x,plot.Bottom);
            g.DrawLine(grid,plot.Left,y,plot.Right,y);
        }
        g.DrawLine(blue,model.Improved[2],model.Improved[1]);
        g.DrawLine(green,model.Basic[2],model.Basic[1]);
        g.DrawLine(axis,plot.Left,plot.Bottom,plot.Right,plot.Bottom);
        g.DrawLine(axis,plot.Left,plot.Bottom,plot.Left,plot.Top);
        for (int i=0; i<=5; i++)
        {
            var tick = model.Tick(i).ToString("N0");
            TextBox(tick,new(plot.Left+plot.Width*i/5-50,plot.Bottom+3,100,38),25,"1E2A3A");
            TextBox(tick,new(3,plot.Bottom-plot.Height*i/5-14,plot.Left-17,28),25,"1E2A3A",false,StringAlignment.Far);
        }
        for (int i=0; i<4; i++)
        {
            var p = model.Letters[i];
            TextBox("ABCD"[i].ToString(),new(p.X-32,p.Y-28,64,56),43,"4A5565",true);
        }
        var q = model.Demand;
        using var dot = new SolidBrush(Ink("E5484D"));
        using var border = new Pen(Color.White,4);
        g.FillEllipse(dot,q.X-16,q.Y-16,32,32);
        g.DrawEllipse(border,q.X-16,q.Y-16,32,32);
        var a = data.First;
        var b = data.Second;
        var (dx, align) = b.Q < model.Maximum*.2 ? (20,StringAlignment.Near) :
            b.Q > model.Maximum*.8 ? (-240,StringAlignment.Far) : (-110,StringAlignment.Center);
        TextBox($"({b.Q:N0}, {a.Q:N0})",new(q.X+dx,q.Y-48,220,32),28,"C9363E",true,align);
        TextBox($"{a.Code}–{b.Code}  ·  영역 {data.Grade}",new(30,12,779,42),39,"172033",true);
        TextBox("교차로 교통 처리 능력  |  단위: 대/시",new(30,53,779,29),25,"596579");
        TextBox($"② {b.Code} 교통량",new(plot.Left,plot.Bottom+42,plot.Width,30),25,"596579");
        saved = g.Save();
        g.TranslateTransform(25,plot.Top+plot.Height/2);
        g.RotateTransform(-90);
        TextBox($"① {a.Code} 교통량",new(-plot.Height/2,-14,plot.Height,28),25,"596579");
        g.Restore(saved);
        TextBox($"P  {a.DisplayP}/{b.DisplayP}   P′  {Math.Floor(a.PPrime):N0}/{Math.Floor(b.PPrime):N0}   C  {a.C:N0}/{b.C:N0}",
            new(20,791,799,26),24,"354052",true);
    }
}
