using System.Drawing.Drawing2D;
using System.Globalization;

namespace Khcm.Desktop;

internal sealed class FacilityPreview : UserControl
{
    private readonly Label detail = new() { Dock = DockStyle.Bottom, Height = 21, AutoEllipsis = true, UseMnemonic = false };
    private readonly Diagram diagram;
    private readonly Font? koreanFont;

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
        diagram = new Diagram(draw) { Dock = DockStyle.Fill };
        Controls.Add(diagram);
        Controls.Add(detail);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        koreanFont?.Dispose();
    }

    internal void UpdatePreview(string caption, string explanation)
    {
        detail.Text = explanation.Replace("\n", " · ");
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
            g.Clear(SystemColors.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (ClientSize.Width < 45 || ClientSize.Height < 25) return;
            using var caption = new Font(Font.FontFamily, Math.Max(12f * DeviceDpi / 96, Font.SizeInPoints * DeviceDpi / 72), GraphicsUnit.Pixel);
            draw(new FacilityDiagram(g, ClientSize, caption, DeviceDpi));
        }
    }
}
