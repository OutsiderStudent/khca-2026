using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class PlanMarking
{
    internal enum Renderer { Standard, Compact, Minimum }
    internal readonly record struct Lane(SignalTurn Turns, RectangleF Box, RectangleF Surface);
    internal readonly record struct Choice(Renderer Renderer, string Reason);

    // Device coordinates include the world transform, page units, and device DPI.
    internal static float DeviceScale(Graphics graphics)
    {
        PointF[] axes = [PointF.Empty, new(1, 0), new(0, 1)];
        graphics.TransformPoints(CoordinateSpace.Device, CoordinateSpace.World, axes);
        var x = new PointF(axes[1].X - axes[0].X, axes[1].Y - axes[0].Y);
        var y = new PointF(axes[2].X - axes[0].X, axes[2].Y - axes[0].Y);
        var xx = x.X * x.X + x.Y * x.Y;
        var yy = y.X * y.X + y.Y * y.Y;
        var xy = x.X * y.X + x.Y * y.Y;
        return MathF.Sqrt(Math.Max(0, (xx + yy - MathF.Sqrt((xx - yy) * (xx - yy) + 4 * xy * xy)) / 2));
    }

    internal static Choice Choose(IReadOnlyList<Lane> lanes, RoadMarkingStyle style, float scale)
    {
        var reason = "none";
        var minimum = false;
        foreach (var lane in lanes)
        {
            if (lane.Turns == SignalTurn.None) continue;
            var standard = RoadMarkings.MeasureHead(lane.Turns, lane.Box, style) * scale;
            if (float.IsNaN(standard)) reason = "no_fit";
            else if (standard < RoadMarkings.MinimumPlanHead && reason == "none") reason = "standard_too_small";
            var compact = CompactMarking.HeadSize(lane.Turns, lane.Box) * scale;
            minimum |= !float.IsFinite(compact) || compact < RoadMarkings.MinimumPlanHead;
        }
        return reason == "none" ? new(Renderer.Standard, reason) :
            minimum ? new(Renderer.Minimum, reason) : new(Renderer.Compact, reason);
    }

    internal static (bool Drawn, float Head) Draw(Graphics graphics, Lane lane, RoadMarkingStyle style, float scale, Choice choice)
    {
        if (lane.Turns == SignalTurn.None) return (false, 0);
        if (choice.Renderer == Renderer.Standard)
            return (RoadMarkings.Draw(graphics, lane.Turns, lane.Box, style),
                RoadMarkings.MeasureHead(lane.Turns, lane.Box, style) * scale);
        if (choice.Renderer == Renderer.Compact)
            return (CompactMarking.Draw(graphics, lane.Turns, lane.Box), CompactMarking.HeadSize(lane.Turns, lane.Box) * scale);

        // The stem conveys travel direction at tiny sizes. The tooltip retains the actual stored movements.
        var surface = lane.Surface;
        if (scale <= 0 || surface.Width <= 0 || surface.Height <= 0) return (false, 0);
        var head = Math.Min(Math.Min(surface.Width, surface.Height), Math.Max(RoadMarkings.MinimumPlanHead / scale,
            Math.Min(lane.Box.Width, lane.Box.Height) * .35f));
        var length = Math.Min(surface.Height, head * 2.65f);
        var tip = Math.Clamp(lane.Box.Bottom, Math.Min(surface.Top + length, surface.Bottom), surface.Bottom);
        var x = surface.Left + surface.Width / 2;
        var state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.FillRectangle(Brushes.White, x - head / 7, tip - length, head * 2 / 7, length - head * .85f);
        graphics.FillPolygon(Brushes.White, [new PointF(x, tip), new(x - head / 2, tip - head), new(x + head / 2, tip - head)]);
        graphics.Restore(state);
        return (true, head * scale);
    }
}
