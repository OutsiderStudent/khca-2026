using System.Drawing.Text;

namespace Khcm.Desktop;

internal sealed class PulseValueLabel : Label
{
    private MotionClock? pulse;

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        if (!Visible || !IsHandleCreated || !MotionClock.Allowed) return;
        pulse ??= new MotionClock(Invalidate, animateTabs: true, owner: this);
        pulse.Start(MotionClock.Short);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var progress = pulse?.At(MotionClock.Short, 0, MotionClock.InOut) ?? 1;
        if (progress is <= 0 or >= 1)
        {
            base.OnPaint(e);
            return;
        }

        using var font = new Font(Font.FontFamily, Font.SizeInPoints * (1 + .08f * (float)Math.Sin(Math.PI * progress)),
            Font.Style, GraphicsUnit.Point);
        using var ink = new SolidBrush(ForeColor);
        using var format = new StringFormat(StringFormatFlags.NoClip)
            { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        var graphics = e.Graphics;
        var textRendering = graphics.TextRenderingHint;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.DrawString(Text, font, ink, ClientRectangle, format);
        graphics.TextRenderingHint = textRendering;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) pulse?.Dispose();
        base.Dispose(disposing);
    }
}
