using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Khcm.Desktop;

internal sealed partial class SignalPlanSketch
{
    private MotionClock? approachMotion;
    private ApproachFrame? approachFrame;
    private int? arrivingClock;

    internal sealed record ApproachFrame(Bitmap Image, RoadArm Arm) : IDisposable
    {
        public void Dispose() => Image.Dispose();
    }

    internal ApproachFrame? CaptureDepartingApproach(int clock)
    {
        if (!CanAnimateApproaches) return null;
        return CaptureApproachFrame(clock);
    }

    internal void DisplayApproachChange(int clock, bool added, ApproachFrame? departure = null)
    {
        ClearApproachFrame();
        if (!CanAnimateApproaches || (!added && departure is null)) return;
        if (added) arrivingClock = clock;
        else if (departure is not null) approachFrame = departure with { Image = (Bitmap)departure.Image.Clone() };
        approachMotion ??= new MotionClock(Invalidate, animateTabs: true, owner: this, sampleInCapture: true);
        approachMotion.Start(MotionClock.Normal);
        Invalidate();
    }

    private bool CanAnimateApproaches => Visible && IsHandleCreated && ClientSize.Width > 0 && ClientSize.Height > 0
        && MotionClock.Allowed && MotionClock.IsOwnerActive(this);

    private ApproachFrame? CaptureApproachFrame(int clock)
    {
        var bitmap = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        try
        {
            bitmap.SetResolution(DeviceDpi, DeviceDpi);
            using var graphics = Graphics.FromImage(bitmap);
            graphics.Clear(BackColor);
            PaintPlan(graphics);
            if (legs.FirstOrDefault(leg => leg.Clock == clock) is { } approach) return new(bitmap, approach.Arm);
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
        bitmap.Dispose();
        return null;
    }

    private void PaintApproachTransition(Graphics graphics)
    {
        if (arrivingClock is null && approachFrame is null) return;
        var progress = (float)(approachMotion?.At(MotionClock.Normal, 0, MotionClock.Out) ?? 1);
        if (progress >= 1)
        {
            ClearApproachFrame();
            return;
        }
        var isArrival = arrivingClock is int;
        if (arrivingClock is int clock) approachFrame ??= CaptureApproachFrame(clock);
        if (approachFrame is not { } frame || (isArrival && frame.Image.Size != ClientSize))
        {
            ClearApproachFrame();
            return;
        }

        // Keep the junction and adjacent approaches fixed. The moving strip starts
        // outside the junction and includes the road edge and its lane markings.
        var shift = new PointF((ClientSize.Width - frame.Image.Width) / 2f, (ClientSize.Height - frame.Image.Height) / 2f);
        var arm = frame.Arm with { Center = new(frame.Arm.Center.X + shift.X, frame.Arm.Center.Y + shift.Y) };
        var left = -arm.InboundWidth - arm.LaneWidth * .4f;
        var right = arm.OutboundWidth + arm.LaneWidth * .4f;
        var near = arm.Junction + .5f;
        var far = arm.End + 2f;
        var slide = Math.Max(0, far - near) * (isArrival ? 1 - progress : progress);
        using var clip = new GraphicsPath();
        clip.AddPolygon([arm.Map(left, near), arm.Map(right, near), arm.Map(right, far), arm.Map(left, far)]);
        var state = graphics.Save();
        try
        {
            graphics.SetClip(clip, CombineMode.Intersect);
            if (isArrival)
            {
                using var background = new SolidBrush(BackColor);
                graphics.FillPath(background, clip);
            }
            using var move = new Matrix();
            var x = -arm.Outward.X * slide;
            var y = -arm.Outward.Y * slide;
            move.Translate(x, y);
            clip.Transform(move);
            graphics.SetClip(clip, CombineMode.Intersect);
            using var opacity = new ImageAttributes();
            opacity.SetColorMatrix(new ColorMatrix { Matrix33 = isArrival ? progress : 1 - progress });
            x += shift.X;
            y += shift.Y;
            graphics.DrawImage(frame.Image, [new PointF(x, y), new PointF(x + frame.Image.Width, y), new PointF(x, y + frame.Image.Height)],
                new RectangleF(PointF.Empty, frame.Image.Size), GraphicsUnit.Pixel, opacity);
        }
        finally { graphics.Restore(state); }
    }

    private void ClearApproachFrame()
    {
        arrivingClock = null;
        approachFrame?.Dispose();
        approachFrame = null;
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) ClearApproachFrame();
    }
}
