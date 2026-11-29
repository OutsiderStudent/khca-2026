using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

internal sealed class IntersectionDrawing : Control
{
    private static readonly Color Asphalt = Color.FromArgb(52, 63, 72);
    private static readonly Color SelectedRoad = Color.FromArgb(65, 82, 94);
    private static readonly Color EdgeStrip = Color.FromArgb(127, 142, 146);
    private static readonly Image?[] Markings = LoadMarkings();
    private readonly bool[] active;
    private readonly int[] counts;
    private readonly int[][] arrows;
    private readonly Func<int, int, RoadMovement> movement;
    private readonly bool[] channelized;
    private readonly decimal[] deceleration;
    private readonly decimal[] acceleration;

    internal int Selected { get; set; }
    internal event Action<int>? ApproachClicked;
    internal event Action<int, int, Point>? LaneClicked;

    internal IntersectionDrawing(bool[] active, int[] counts, int[][] arrows, Func<int, int, RoadMovement> movement,
        bool[] channelized, decimal[] deceleration, decimal[] acceleration)
    {
        this.active = active;
        this.counts = counts;
        this.arrows = arrows;
        this.movement = movement;
        this.channelized = channelized;
        this.deceleration = deceleration;
        this.acceleration = acceleration;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(233, 239, 235);
        AccessibleName = "신호교차로 접근로 도면";
        AccessibleDescription = "+ 표시가 있는 접근로를 누르면 활성화됩니다. 사용 중인 접근로 이름을 누르면 해당 탭이 열립니다.";
    }

    internal int[] ReceivingLaneCounts() => RoadLaneRules.ReceivingLaneCounts(active, counts, arrows, movement);

    internal static Image? ArrowImage(int type) => type >= 0 && type < Markings.Length ? Markings[type] : null;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        var geometry = RoadPlanGeometry.Layout(ClientSize, active, counts, ReceivingLaneCounts());
        var roads = geometry.Where(arm => arm.LaneCount > 0).ToArray();
        if (roads.Length > 0)
        {
            var entryJoins = new float?[geometry.Length];
            var exitJoins = new float?[geometry.Length];
            var turns = new List<(int Source, ChannelizedTurn Plan)>();
            foreach (var arm in roads)
            {
                if (!channelized[arm.Index] ||
                    RoadLaneRules.RightTurnDestination(arm.Index, active, movement) is not int destination ||
                    geometry[destination].LaneCount == 0 || arm.LaneWidth < 1)
                    continue;
                var plan = RoadPlanGeometry.RightTurn(arm, geometry[destination], deceleration[arm.Index], acceleration[destination]);
                entryJoins[arm.Index] = plan.EntryJoin;
                exitJoins[destination] = Math.Max(exitJoins[destination] ?? 0, plan.ExitJoin);
                turns.Add((arm.Index, plan));
            }
            if (roads[0].LaneWidth >= 1)
            {
                // The pavement painted next covers the inside half of the strip.
                using var strip = new Pen(EdgeStrip, Math.Max(3.4f, roads[0].LaneWidth * 0.31f)) { LineJoin = LineJoin.Round };
                foreach (var arm in roads)
                {
                    graphics.DrawLines(strip, RoadPlanGeometry.OutermostLaneEdge(arm, true, deceleration[arm.Index], entryJoins[arm.Index]));
                    graphics.DrawLines(strip, RoadPlanGeometry.OutermostLaneEdge(arm, false, acceleration[arm.Index], exitJoins[arm.Index]));
                }
                foreach (var (_, plan) in turns)
                    graphics.DrawLines(strip, plan.OuterKerb);
            }
            var widenedMouths = new List<PointF>();
            foreach (var arm in roads)
            {
                if (deceleration[arm.Index] > 0 && !entryJoins[arm.Index].HasValue)
                    widenedMouths.Add(arm.Map(-arm.InboundWidth - arm.LaneWidth, arm.Junction));
                if (acceleration[arm.Index] > 0 && !exitJoins[arm.Index].HasValue)
                    widenedMouths.Add(arm.Map(arm.OutboundWidth + arm.LaneWidth, arm.Junction));
            }
            var junction = RoadPlanGeometry.JunctionOutline(roads, widenedMouths);
            using var paving = new SolidBrush(Asphalt);
            if (junction.Length >= 3)
                graphics.FillPolygon(paving, junction);
            foreach (var arm in roads)
            {
                DrawAuxiliaryLane(graphics, arm, true, deceleration[arm.Index], entryJoins[arm.Index]);
                DrawAuxiliaryLane(graphics, arm, false, acceleration[arm.Index], exitJoins[arm.Index]);
            }
            foreach (var (source, plan) in turns)
                DrawChannelizedTurn(graphics, plan, source == Selected);
            foreach (var arm in roads)
                DrawRoad(graphics, arm, entryJoins[arm.Index], exitJoins[arm.Index]);
            DrawAtGradeTurns(graphics, roads, geometry, entryJoins, exitJoins);
        }

        foreach (var arm in geometry)
            DrawBadge(graphics, arm);
    }

    private void DrawAtGradeTurns(Graphics graphics, RoadArm[] roads, RoadArm[] geometry, float?[] entryJoins, float?[] exitJoins)
    {
        using var guide = new Pen(Color.FromArgb(195, 218, 227), 1.25f) { DashStyle = DashStyle.Dash };
        foreach (var arm in roads)
        {
            if (arm.LaneWidth < 1 || entryJoins[arm.Index].HasValue ||
                RoadLaneRules.RightTurnDestination(arm.Index, active, movement) is not int destination ||
                exitJoins[destination].HasValue)
                continue;

            var withDeceleration = deceleration[arm.Index] > 0;
            var withAcceleration = acceleration[destination] > 0;
            if (!withDeceleration && !withAcceleration) continue;
            var curve = RoadPlanGeometry.AtGradeRightTurn(arm, geometry[destination], withDeceleration, withAcceleration);
            graphics.DrawBezier(guide, curve[0], curve[1], curve[2], curve[3]);
        }
    }

    private void DrawAuxiliaryLane(Graphics graphics, RoadArm arm, bool entering, decimal length, float? join)
    {
        if (length <= 0 || arm.LaneWidth < 1) return;
        var outline = RoadPlanGeometry.AuxiliaryLaneOutline(arm, entering, length, join);
        using var pavement = new SolidBrush(arm.Index == Selected ? SelectedRoad : Asphalt);
        graphics.FillPolygon(pavement, outline);
        using var kerb = new Pen(arm.Index == Selected ? Color.LightSkyBlue : Color.WhiteSmoke, 1.2f);
        graphics.DrawLines(kerb, outline[1..]);
        var centre = (entering ? -arm.InboundWidth : arm.OutboundWidth) + (entering ? -0.5f : 0.5f) * arm.LaneWidth;
        var laneStart = join ?? arm.Junction;
        var usableLength = arm.Unmap(outline[2]).Distance - laneStart;
        if (entering && !join.HasValue)
        {
            var stop = arm.Junction + Math.Max(2, arm.LaneWidth * 0.3f);
            using var stopLine = new Pen(Color.WhiteSmoke, Math.Max(1.4f, arm.LaneWidth * 0.17f));
            graphics.DrawLine(stopLine, arm.Map(-arm.InboundWidth - arm.LaneWidth, stop), arm.Map(-arm.InboundWidth, stop));
        }
        if (usableLength < 7) return;
        using var arrow = new Pen(Color.WhiteSmoke, 1.15f) { EndCap = LineCap.ArrowAnchor };
        var start = arm.Map(centre, laneStart + usableLength * 0.24f);
        var end = arm.Map(centre, laneStart + usableLength * 0.85f);
        if (entering) graphics.DrawLine(arrow, end, start);
        else graphics.DrawLine(arrow, start, end);
    }

    private static void DrawChannelizedTurn(Graphics graphics, ChannelizedTurn plan, bool selected)
    {
        using var pavement = new SolidBrush(selected ? SelectedRoad : Asphalt);
        graphics.FillPolygon(pavement, [.. plan.OuterKerb, .. plan.InnerKerb.Reverse()]);
        using var edge = new Pen(selected ? Color.LightSkyBlue : Color.WhiteSmoke, 1.2f) { LineJoin = LineJoin.Round };
        graphics.DrawLines(edge, plan.OuterKerb);
        graphics.DrawLines(edge, plan.InnerKerb);
        using var islandFill = new SolidBrush(Color.FromArgb(162, 182, 158));
        using var kerb = new Pen(Color.WhiteSmoke, 1.15f);
        graphics.FillPolygon(islandFill, plan.Island);
        // The curved side already shares the slip lane's inner kerb.
        graphics.DrawLines(kerb, [plan.Island[^2], plan.Island[^1], plan.Island[0]]);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        var geometry = RoadPlanGeometry.Layout(ClientSize, active, counts, ReceivingLaneCounts());
        foreach (var arm in geometry)
        {
            if (BadgeBounds(arm).Contains(e.Location))
            {
                ApproachClicked?.Invoke(arm.Index);
                return;
            }
        }
        foreach (var arm in geometry.Where(arm => arm.LaneCount > 0))
        {
            if (arm.LaneAt(e.Location) is { } lane)
            {
                LaneClicked?.Invoke(arm.Index, lane, e.Location);
                return;
            }
            if (arm.ContainsRoad(e.Location))
            {
                ApproachClicked?.Invoke(arm.Index);
                return;
            }
        }
    }

    private void DrawRoad(Graphics graphics, RoadArm arm, float? entryJoin, float? exitJoin)
    {
        if (arm.LaneWidth < 1) return;
        var far = -arm.End;
        var near = -arm.Junction;
        var left = -arm.InboundWidth;
        var roadState = graphics.Save();
        using var transform = new Matrix(-arm.Outward.Y, arm.Outward.X, -arm.Outward.X, -arm.Outward.Y,
            arm.Center.X, arm.Center.Y);
        graphics.MultiplyTransform(transform);
        using var background = new SolidBrush(arm.Index == Selected ? SelectedRoad : Asphalt);
        graphics.FillRectangle(background, left, far, arm.InboundWidth + arm.OutboundWidth, near - far + 0.5f);
        using var edge = new Pen(arm.Index == Selected ? Color.LightSkyBlue : Color.FromArgb(222, 227, 231), 1.2f);
        DrawRoadEdge(left, deceleration[arm.Index], entryJoin);
        DrawRoadEdge(arm.OutboundWidth, acceleration[arm.Index], exitJoin);
        void DrawRoadEdge(float across, decimal length, float? join)
        {
            var laneStart = join ?? arm.Junction;
            if (length <= 0)
            {
                graphics.DrawLine(edge, across, far, across, -laneStart);
                return;
            }
            var boundary = -RoadPlanGeometry.AuxiliaryLaneEnd(arm, length, laneStart);
            graphics.DrawLine(edge, across, far, across, boundary);
            using var separator = new Pen(Color.WhiteSmoke, 1.05f) { DashStyle = DashStyle.Dash };
            graphics.DrawLine(separator, across, boundary, across, -laneStart);
            if (join.HasValue)
                graphics.DrawLine(edge, across, -laneStart, across, near);
        }
        var stop = near - Math.Max(2, arm.LaneWidth * 0.3f);
        using var centerline = new Pen(Color.FromArgb(245, 192, 54), 1.35f);
        graphics.DrawLine(centerline, 0, far, 0, stop);
        using var stopLine = new Pen(Color.WhiteSmoke, Math.Max(1.4f, arm.LaneWidth * 0.17f));
        graphics.DrawLine(stopLine, left, stop, 0, stop);
        using var dashed = new Pen(Color.WhiteSmoke, 1) { DashStyle = DashStyle.Dash, DashPattern = [5, 4] };
        for (var lane = 1; lane < arm.OutboundLaneCount; lane++)
        {
            var boundary = lane * arm.LaneWidth;
            graphics.DrawLine(dashed, boundary, far, boundary, near);
        }
        using var busLine = new Pen(Color.FromArgb(78, 151, 212), 1.6f) { DashStyle = DashStyle.Dash };
        for (var lane = 0; lane < arm.LaneCount; lane++)
        {
            var laneLeft = -arm.LaneWidth * (lane + 1);
            var type = arrows[arm.Index][lane];
            if (lane < arm.LaneCount - 1)
            {
                var border = type is 1 or 2 || arrows[arm.Index][lane + 1] is 1 or 2 ? busLine : dashed;
                graphics.DrawLine(border, laneLeft, far, laneLeft, stop);
            }

            var symbol = ArrowImage(type);
            if (symbol is not null)
            {
                var width = arm.LaneWidth * 0.87f;
                var height = Math.Min((stop - far) * 0.58f, arm.LaneWidth * 1.95f);
                var arrowX = laneLeft + (arm.LaneWidth - width) / 2;
                var arrowY = stop - arm.LaneWidth * 0.4f - height;
                graphics.DrawImage(symbol,
                    [
                        new PointF(arrowX + width, arrowY + height),
                        new PointF(arrowX, arrowY + height),
                        new PointF(arrowX + width, arrowY),
                    ]);
            }
        }
        graphics.Restore(roadState);
    }

    private void DrawBadge(Graphics graphics, RoadArm arm)
    {
        var bounds = Rectangle.Round(BadgeBounds(arm));
        var isActive = active[arm.Index];
        var fill = arm.Index == Selected ? Color.FromArgb(29, 83, 114)
            : isActive ? Color.White : Color.FromArgb(219, 225, 222);
        RoundedChrome.Draw(graphics, bounds, DeviceDpi, fill, Color.FromArgb(115, 134, 127));
        var caption = isActive ? SignalTopology.Directions[arm.Index] : $"+ {SignalTopology.Directions[arm.Index]}";
        TextRenderer.DrawText(graphics, caption, Font, bounds,
            arm.Index == Selected ? Color.White : Color.FromArgb(35, 56, 58),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private RectangleF BadgeBounds(RoadArm arm)
    {
        var point = arm.Map(0, arm.End + arm.LaneWidth * 1.8f);
        var caption = active[arm.Index] ? SignalTopology.Directions[arm.Index] : $"+ {SignalTopology.Directions[arm.Index]}";
        var width = Math.Max(Math.Clamp(arm.LaneWidth * 3.1f, 22, 42),
            TextRenderer.MeasureText(caption, Font, Size.Empty, TextFormatFlags.NoPadding).Width + 8);
        var height = Math.Clamp(arm.LaneWidth * 1.5f, 17, 24);
        var left = Math.Clamp(point.X - width / 2, 0, Math.Max(0, ClientSize.Width - width));
        var top = Math.Clamp(point.Y - height / 2, 0, Math.Max(0, ClientSize.Height - height));
        return new RectangleF(left, top, width, height);
    }

    private static Image?[] LoadMarkings()
    {
        var result = new Image?[12];
        var assembly = typeof(IntersectionDrawing).Assembly;
        var resources = assembly.GetManifestResourceNames();
        for (var type = 3; type < result.Length; type++)
        {
            var name = resources.Single(entry => entry.EndsWith($".RoadMarkings.arrow{type}.png", StringComparison.Ordinal));
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var bitmap = new Bitmap(stream);
            result[type] = new Bitmap(bitmap);
        }
        result[1] = result[5];
        result[2] = result[6];
        return result;
    }
}
