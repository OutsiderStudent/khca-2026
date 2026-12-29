using System.Drawing.Imaging;

namespace Khcm.Desktop;

internal sealed class DiagramCrossfade<TInput, TKind> : IDisposable where TInput : class
{
    private readonly Control owner;
    private readonly MotionClock motion;
    private TInput? previousInput;
    private TKind? previousKind;
    private Size previousSize;
    private int previousDpi;
    private Bitmap? previousImage;
    private Bitmap? still;
    private Color background;
    private ThemeName theme;
    private Font? font;

    internal DiagramCrossfade(Control owner, bool sampleInCapture = false)
    {
        this.owner = owner;
        motion = new MotionClock(owner.Invalidate, animateTabs: true, owner: owner, sampleInCapture: sampleInCapture);
        owner.VisibleChanged += VisibleChanged;
    }

    internal void Draw(Graphics graphics, TInput input, TKind kind, Action<Graphics, TInput> paint, bool stable = false)
    {
        var size = owner.ClientSize;
        if (still != null && stable && previousSize == size && previousDpi == owner.DeviceDpi &&
            background == owner.BackColor && theme == Theme.Current && font == owner.Font && Equals(input, previousInput) && Equals(kind, previousKind))
        {
            graphics.DrawImageUnscaled(still, 0, 0);
            return;
        }
        still?.Dispose();
        still = null;
        if (previousSize != size || previousDpi != owner.DeviceDpi) ReleaseImage();
        else if (previousInput is { } previous && !EqualityComparer<TKind>.Default.Equals(previousKind!, kind))
        {
            ReleaseImage();
            if (MotionClock.Allowed)
            {
                var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
                try
                {
                    bitmap.SetResolution(owner.DeviceDpi, owner.DeviceDpi);
                    using var snapshot = Graphics.FromImage(bitmap);
                    snapshot.Clear(owner.BackColor);
                    paint(snapshot, previous);
                    previousImage = bitmap;
                }
                catch
                {
                    bitmap.Dispose();
                    throw;
                }
                motion.Start(MotionClock.Normal);
            }
        }
        previousKind = kind;
        previousInput = input;
        previousSize = size;
        previousDpi = owner.DeviceDpi;

        if (stable && previousImage == null && size.Width > 0 && size.Height > 0)
        {
            var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
            try
            {
                font = owner.Font;
                background = owner.BackColor;
                theme = Theme.Current;
                bitmap.SetResolution(owner.DeviceDpi, owner.DeviceDpi);
                using (var canvas = Graphics.FromImage(bitmap))
                {
                    canvas.Clear(background);
                    paint(canvas, input);
                }
                graphics.DrawImageUnscaled(bitmap, 0, 0);
                still = bitmap;
            }
            catch { bitmap.Dispose(); throw; }
            return;
        }
        paint(graphics, input);
        if (previousImage is not { } image) return;
        var progress = motion.At(MotionClock.Normal, 0, MotionClock.Out);
        if (progress >= 1)
        {
            ReleaseImage();
            return;
        }
        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix { Matrix33 = (float)(1 - progress) });
        graphics.DrawImage(image, new Rectangle(Point.Empty, size), 0, 0,
            image.Width, image.Height, GraphicsUnit.Pixel, attributes);
    }

    private void ReleaseImage()
    {
        previousImage?.Dispose();
        previousImage = null;
    }

    private void VisibleChanged(object? sender, EventArgs e)
    {
        if (!owner.Visible) ReleaseImage();
    }

    public void Dispose()
    {
        owner.VisibleChanged -= VisibleChanged;
        still?.Dispose();
        motion.Dispose();
        ReleaseImage();
    }
}
