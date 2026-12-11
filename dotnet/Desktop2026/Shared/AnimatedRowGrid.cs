using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Khcm.Desktop;

internal sealed class AnimatedRowGrid : DataGridView
{
    private readonly MotionClock motion;
    private Bitmap? frame;
    private Rectangle[] rows = [];
    private Rectangle viewport;
    private RowMotion effect;
    private enum RowMotion { Insert, Remove, Swap }

    internal AnimatedRowGrid()
    {
        DoubleBuffered = true;
        motion = new MotionClock(Invalidate, animateTabs: true, owner: this);
    }

    private bool CanAnimate => Visible && IsHandleCreated && MotionClock.Allowed && MotionClock.IsOwnerActive(this);
    internal bool HasRowMotion => frame is not null;

    internal void InsertedRow(int index) => Start(RowMotion.Insert, [DisplayedRow(index)]);

    internal void RemoveRow(int index, Action remove)
    {
        var previous = DisplayedRow(index);
        var before = CaptureRows([previous]);
        try
        {
            remove();
            if (before is not null) Start(RowMotion.Remove, [previous], before);
            before = null;
        }
        finally { before?.Dispose(); }
    }

    internal void SwappedRows(int index, int destination) =>
        Start(RowMotion.Swap, [DisplayedRow(index), DisplayedRow(destination)]);

    private Rectangle DisplayedRow(int index) => index >= 0 && index < RowCount
        ? GetRowDisplayRectangle(index, cutOverflow: true) : Rectangle.Empty;

    private Bitmap? CaptureRows(Rectangle[] bounds)
    {
        ClearFrame();
        if (!CanAnimate || bounds.Any(row => row.Width <= 0 || row.Height <= 0)) return null;
        var bitmap = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        try
        {
            bitmap.SetResolution(DeviceDpi, DeviceDpi);
            DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    private void Start(RowMotion transition, Rectangle[] bounds, Bitmap? preceding = null)
    {
        frame = preceding ?? CaptureRows(bounds);
        if (frame is null) return;
        rows = bounds;
        viewport = ClientRectangle;
        effect = transition;
        motion.Start(MotionClock.Short);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (frame is not { } image) return;
        var fraction = (float)motion.At(MotionClock.Short, 0, MotionClock.Out);
        if (fraction >= 1 || viewport != ClientRectangle)
        {
            ClearFrame();
            return;
        }

        var state = e.Graphics.Save();
        try
        {
            var affected = rows.Aggregate(Rectangle.Union);
            e.Graphics.SetClip(affected, CombineMode.Intersect);
            if (effect != RowMotion.Remove)
            {
                using var background = new SolidBrush(BackgroundColor);
                e.Graphics.FillRectangle(background, affected);
            }

            for (var index = 0; index < rows.Length; index++)
            {
                var source = rows[index];
                var target = new RectangleF(source.X, source.Y, source.Width, source.Height);
                var opacity = 1f;
                switch (effect)
                {
                    case RowMotion.Insert:
                        target.Height *= fraction;
                        opacity = fraction;
                        break;
                    case RowMotion.Remove:
                        target.Height *= 1 - fraction;
                        opacity = 1 - fraction;
                        break;
                    case RowMotion.Swap:
                        target.Y += (rows[1 - index].Y - source.Y) * (1 - fraction);
                        break;
                }
                if (target.Height <= 0) continue;
                using var colors = new ImageAttributes();
                colors.SetColorMatrix(new ColorMatrix { Matrix33 = opacity });
                e.Graphics.DrawImage(image, [new PointF(target.Left, target.Top), new PointF(target.Right, target.Top),
                    new PointF(target.Left, target.Bottom)], source, GraphicsUnit.Pixel, colors);
            }
        }
        finally { e.Graphics.Restore(state); }
    }

    protected override void OnScroll(ScrollEventArgs e)
    {
        ClearFrame();
        base.OnScroll(e);
        Invalidate();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        if (!Visible) ClearFrame();
        base.OnVisibleChanged(e);
    }

    private void ClearFrame()
    {
        frame?.Dispose();
        frame = null;
        rows = [];
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ClearFrame();
            motion.Dispose();
        }
        base.Dispose(disposing);
    }
}
