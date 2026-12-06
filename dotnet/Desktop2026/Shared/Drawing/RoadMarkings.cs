using System.Drawing.Drawing2D;
using System.Text.Json;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal enum RoadMarkingStyle { General, Roundabout }

internal static class RoadMarkings
{
    private sealed record ShapeData(float HeadShortSide, float[][][] Contours);
    private sealed record Shape(PointF[][] Contours, RectangleF Bounds, float HeadShortSide);
    private static readonly Lazy<Dictionary<string, Dictionary<SignalTurn, Shape>>> Shapes = new(LoadShapes);
    internal const float MinimumPlanHead = 3f;
    private const float NominalLaneWidthCm = 350f;

    private static Dictionary<string, Dictionary<SignalTurn, Shape>> LoadShapes()
    {
        using var stream = typeof(RoadMarkings).Assembly.GetManifestResourceStream("RoadMarkingGeometry.json")
            ?? throw new InvalidOperationException("Road marking resource is missing.");
        var data = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, ShapeData>>>(stream)
            ?? throw new InvalidOperationException("Road marking resource is empty.");
        return data.ToDictionary(style => style.Key, style => style.Value.ToDictionary(
            item => (SignalTurn)int.Parse(item.Key, System.Globalization.CultureInfo.InvariantCulture),
            item =>
            {
                var contours = item.Value.Contours.Select(ring => ring.Select(point => new PointF(point[0], point[1])).ToArray()).ToArray();
                if (style.Key == nameof(RoadMarkingStyle.Roundabout) && item.Key == ((int)SignalTurn.Through).ToString())
                    contours = [[new(-52, 220), new(-14, 220), new(-14, 500), new(14, 500),
                        new(14, 220), new(52, 220), new(0, 0)]];
                var points = contours.SelectMany(ring => ring).ToArray();
                var bounds = RectangleF.FromLTRB(points.Min(p => p.X), points.Min(p => p.Y), points.Max(p => p.X), points.Max(p => p.Y));
                return new Shape(contours, bounds, item.Value.HeadShortSide);
            }));
    }

    // The overview uses a nominal 3.5 m lane. Place the nearest tip 2.5 m before the line.
    internal static float ApproachClearance(float laneWidth) => laneWidth * (250f / NominalLaneWidthCm);

    internal static RectangleF PlanBox(float center, float upstreamEnd, float line, float laneWidth, float clearance)
    {
        var width = laneWidth * .8f;
        var height = Math.Clamp(line - clearance - upstreamEnd, 0, laneWidth * 2.1f);
        return new RectangleF(center - width / 2, line - clearance - height, width, height);
    }

    // Lane-local coordinates face down. Rotate the source half a turn and preserve its aspect ratio.
    // Return true only when a direction is drawn. An omitted direction remains available to the hover tip.
    internal static bool Draw(Graphics graphics, SignalTurn turns, RectangleF box,
        RoadMarkingStyle style = RoadMarkingStyle.General, bool plan = false)
    {
        if (style == RoadMarkingStyle.Roundabout && !plan)
        {
            if (turns == (SignalTurn.Through | SignalTurn.UTurn)) style = RoadMarkingStyle.General;
        }
        if (turns == SignalTurn.None || box.Width <= 0 || box.Height <= 0) return false;
        if (!Shapes.Value[style.ToString()].TryGetValue(turns, out var shape)) return false;
        var b = shape.Bounds;
        var scale = Math.Min(box.Width / b.Width, box.Height / b.Height);
        if (plan && shape.HeadShortSide * scale < MinimumPlanHead) return false;

        var center = box.X + box.Width / 2;
        var midX = b.X + b.Width / 2;
        using var path = new GraphicsPath(FillMode.Alternate);
        foreach (var ring in shape.Contours)
            path.AddPolygon(ring.Select(p => new PointF(center + (midX - p.X) * scale,
                box.Bottom + (b.Top - p.Y) * scale)).ToArray());
        var state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.FillPath(Brushes.White, path);
        graphics.Restore(state);
        return true;
    }

    internal static float MeasureHead(SignalTurn turns, RectangleF box, RoadMarkingStyle style)
    {
        if (box.Width <= 0 || box.Height <= 0 ||
            !Shapes.Value[style.ToString()].TryGetValue(turns, out var shape)) return float.NaN;
        return shape.HeadShortSide * Math.Min(box.Width / shape.Bounds.Width, box.Height / shape.Bounds.Height);
    }

    internal static void DrawStopLine(Graphics graphics, float left, float right, float at, float laneWidth)
    {
        var thickness = laneWidth * (45f / NominalLaneWidthCm);
        graphics.FillRectangle(Brushes.White, left, at - thickness / 2, right - left, thickness);
    }

    internal static void DrawYieldLine(Graphics graphics, PointF first, PointF last, float laneWidth)
    {
        var cm = laneWidth / NominalLaneWidthCm;
        var width = 50 * cm;
        if (width <= 0) return;
        var dx = last.X - first.X;
        var dy = last.Y - first.Y;
        var length = MathF.Sqrt(dx * dx + dy * dy);
        var count = (int)((length + width) / (2 * width));
        if (count <= 0) return;
        var depth = 30 * cm;
        var offset = (length - (count * 2 - 1) * width) / 2;
        var state = graphics.Save();
        graphics.TranslateTransform(first.X, first.Y);
        graphics.RotateTransform(MathF.Atan2(dy, dx) * 180 / MathF.PI);
        for (var i = 0; i < count; i++)
            graphics.FillRectangle(Brushes.White, offset + i * 2 * width, -depth / 2, width, depth);
        graphics.Restore(state);
    }

    internal static void DrawYieldTriangle(Graphics graphics, PointF baseCenter, PointF apexDirection, float laneWidth)
    {
        var cm = laneWidth / NominalLaneWidthCm;
        var angle = MathF.Atan2(apexDirection.Y, apexDirection.X) * 180 / MathF.PI - 90;
        var state = graphics.Save();
        graphics.TranslateTransform(baseCenter.X, baseCenter.Y);
        graphics.RotateTransform(angle);
        graphics.ScaleTransform(cm, cm);
        const float inset = 25.344845f;
        using var triangle = new GraphicsPath(FillMode.Alternate);
        triangle.AddPolygon((PointF[]) [new(-75, 0), new(75, 0), new(0, 450)]);
        triangle.AddPolygon((PointF[]) [new(-67.5f + inset, 45), new(67.5f - inset, 45), new(0, 450 - 6 * inset)]);
        graphics.FillPath(Brushes.White, triangle);
        graphics.Restore(state);
    }

    internal static string Directions(SignalTurn turns)
    {
        List<string> labels = [];
        if (turns.HasFlag(SignalTurn.Left)) labels.Add("좌");
        if (turns.HasFlag(SignalTurn.Through)) labels.Add("직");
        if (turns.HasFlag(SignalTurn.Right)) labels.Add("우");
        if (turns.HasFlag(SignalTurn.UTurn)) labels.Add("유턴");
        return string.Join("·", labels);
    }
}

internal sealed class PlanMarkingHints : IDisposable
{
    private readonly ToolTip tip = new();
    private readonly List<(RoadArm Arm, RectangleF Area, string Text)> hints = [];

    internal void Clear() => hints.Clear();

    internal void Add(RoadArm arm, RectangleF area, SignalTurn turns)
    {
        if (turns != SignalTurn.None) hints.Add((arm, area, RoadMarkings.Directions(turns)));
    }

    internal void Update(Control owner, Point point)
    {
        var text = "";
        foreach (var (arm, area, directions) in hints)
        {
            var (across, distance) = arm.Unmap(point);
            if (!area.Contains(across, -distance)) continue;
            text = directions;
            break;
        }
        if (tip.GetToolTip(owner) == text) return;
        tip.SetToolTip(owner, text);
    }

    public void Dispose() => tip.Dispose();
}
