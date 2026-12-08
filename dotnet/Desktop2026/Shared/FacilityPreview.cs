using System.Drawing.Drawing2D;
using System.Globalization;

namespace Khcm.Desktop;

internal sealed class FacilityPreview : UserControl
{
    private readonly Label title = new() { Dock = DockStyle.Top, Height = 29, AutoEllipsis = true };
    private readonly Label detail = new() { Dock = DockStyle.Fill, AutoEllipsis = true };
    private readonly Diagram diagram;
    private readonly Font? koreanFont;
    private readonly Font headingFont;

    internal FacilityPreview(Action<FacilityDiagram> draw)
    {
        Dock = DockStyle.Top;
        Height = 264;
        BackColor = SystemColors.Window;
        Padding = new Padding(10, 6, 10, 6);
        if (Program.UiFontFamily is { } family && Font.Name != family.Name)
        {
            koreanFont = new Font(family, Font.Size);
            Font = koreanFont;
        }
        headingFont = new Font(Font, FontStyle.Bold);
        title.Font = headingFont;
        diagram = new Diagram(draw) { Dock = DockStyle.Fill };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detail.AutoEllipsis = false;
        detail.AutoSize = true;
        foreach (var control in new Control[] { title, diagram, detail })
        {
            control.Dock = DockStyle.Fill;
            layout.Controls.Add(control);
        }
        Controls.Add(layout);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        headingFont.Dispose();
        koreanFont?.Dispose();
    }

    internal void UpdatePreview(string caption, string explanation)
    {
        title.Text = caption;
        detail.Text = explanation;
        diagram.AccessibleName = $"{caption}. {explanation}";
        diagram.Invalidate();
    }

    internal static double? Number(object? value) =>
        double.TryParse(Convert.ToString(value, CultureInfo.CurrentCulture), NumberStyles.Float | NumberStyles.AllowThousands,
            CultureInfo.CurrentCulture, out var number) && double.IsFinite(number) && number >= 0 ? number : null;

    internal static string Display(double? value, string unit) =>
        value is double number ? $"{number:0.##}{unit}" : "미입력";

    private sealed class Diagram(Action<FacilityDiagram> draw) : Control
    {
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(FacilityDiagram.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var width = FacilityDiagram.Width;
            var height = FacilityDiagram.Height;
            var scale = Math.Min((float)ClientSize.Width / width, (float)ClientSize.Height / height);
            if (scale <= 0) return;
            var saved = g.Save();
            g.TranslateTransform((Width - scale * width) / 2, (Height - scale * height) / 2);
            g.ScaleTransform(scale, scale);
            draw(new FacilityDiagram(g, Font.FontFamily, null, null));
            g.Restore(saved);
        }
    }

    internal static void Arrow(Graphics g, Color color, float x, float y, float endX, float endY)
    {
        using var pen = new Pen(color, 2.5f) { EndCap = LineCap.ArrowAnchor };
        g.DrawLine(pen, x, y, endX, endY);
    }

}
