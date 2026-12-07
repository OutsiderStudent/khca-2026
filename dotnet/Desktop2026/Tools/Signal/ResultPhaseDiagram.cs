using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class ResultPhaseDiagram
{
    internal const int LogicalSize = 64;
    internal const string Legend = "실선 보호 · 점선 비보호";

    internal readonly record struct Movement(int From, int To, SignalTurn Turn, bool Permissive = false);

    internal static string Describe(int phase, IReadOnlyList<Movement> movements)
    {
        var labels = movements.GroupBy(move => (move.Turn, move.Permissive))
            .Select(group => string.Join("·", group.Select(move => SignalDrawingMap.LegDirectionLabel(move.From)).Distinct()) +
                " " + (group.Key.Permissive ? "비보호 " : group.Key.Turn is SignalTurn.Left or SignalTurn.Right ? "보호 " : "") +
                TurnLabel(group.Key.Turn));
        return $"{phase}현시: {(movements.Count == 0 ? "표시할 이동 없음" : string.Join(", ", labels))}";
    }

    internal static void Draw(Graphics graphics, RectangleF box, IReadOnlyList<Movement> movements, Color ink, float dpiScale)
    {
        var size = Math.Min(box.Width, box.Height);
        // A 51 logical-pixel opening is enough for the 48px axial span and a 7px tip width at 96 DPI.
        // Scale the layout as necessary but keep the line, dash and gap at their readable minima.
        var unit = size / LogicalSize;
        var width = Math.Max(2 * dpiScale, 2 * unit);
        var head = width * 3.5f;
        var lane = head;
        var radius = size * .36f;
        var center = new PointF(box.Left + box.Width / 2, box.Top + box.Height / 2);
        using var solid = new Pen(ink, width);
        using var dashed = new Pen(ink, width) { DashPattern = [3f, 1.6f] };
        using var fill = new SolidBrush(ink);
        var state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.SetClip(box, CombineMode.Intersect);
        foreach (var movement in movements)
        {
            var source = SignalDrawingMap.Outward(movement.From);
            var forward = new PointF(-source.X, -source.Y);
            var right = RightOf(forward);
            var axis = Move(center, right, lane);
            var start = Move(axis, forward, -radius);
            var outgoing = SignalDrawingMap.Outward(movement.To);
            var pen = movement.Permissive ? dashed : solid;
            using var shaft = new GraphicsPath();
            var tip = movement.Turn switch
            {
                SignalTurn.UTurn => Hook(),
                SignalTurn.Through when (movement.To - movement.From + 12) % 12 == 6 => Straight(),
                SignalTurn.Left or SignalTurn.Right when Math.Abs(forward.X * outgoing.X + forward.Y * outgoing.Y) < .001f => Bend(),
                _ => AngledRoute(),
            };
            graphics.DrawPath(pen, shaft);
            var basePoint = Move(tip, outgoing, -head);
            graphics.FillPolygon(fill, [tip, Move(basePoint, RightOf(outgoing), head / 2), Move(basePoint, RightOf(outgoing), -head / 2)]);

            PointF Straight()
            {
                var end = Move(axis, forward, radius);
                shaft.AddLine(start, Move(end, forward, -head + width * .5f));
                return end;
            }

            PointF Bend()
            {
                // Stop the opposing bends at different offsets along their own incoming axes.
                // A left turn then crosses the opposing through shaft without coinciding with the other turn.
                var left = movement.Turn == SignalTurn.Left;
                var corner = Move(axis, forward, left ? -2.3f * unit : -lane);
                var turnRadius = Math.Min(size * .13f, Math.Max(2 * unit, (radius - head) * .5f));
                var p0 = Move(corner, forward, -turnRadius);
                var p3 = Move(corner, outgoing, turnRadius);
                var end = Move(corner, outgoing, radius + (left ? lane : -lane));
                shaft.AddLine(start, p0);
                shaft.AddBezier(p0, Move(p0, forward, turnRadius * .55228475f),
                    Move(p3, outgoing, -turnRadius * .55228475f), p3);
                shaft.AddLine(p3, Move(end, outgoing, -head + width * .5f));
                return end;
            }

            PointF Hook()
            {
                var left = RightOf(source);
                var bend = Move(axis, forward, 4 * unit);
                var other = Move(bend, left, lane * 2);
                var cap = lane * 4 / 3;
                var end = Move(other, source, radius * .8f);
                shaft.AddLine(start, bend);
                shaft.AddBezier(bend, Move(bend, forward, cap), Move(other, forward, cap), other);
                shaft.AddLine(other, Move(end, source, -head + width * .5f));
                return end;
            }

            PointF AngledRoute()
            {
                var end = Move(Move(center, outgoing, radius), RightOf(outgoing), lane);
                var basePoint = Move(end, outgoing, -head + width * .5f);
                var lead = Math.Min(size * .13f, radius - head);
                var p0 = Move(start, forward, lead);
                var p3 = Move(basePoint, outgoing, -lead / 2);
                shaft.AddLine(start, p0);
                shaft.AddBezier(p0, Move(p0, forward, lead), Move(p3, outgoing, -lead), p3);
                shaft.AddLine(p3, basePoint);
                return end;
            }
        }
        graphics.Restore(state);
    }

    private static string TurnLabel(SignalTurn turn) => turn switch
    {
        SignalTurn.Through => "직진",
        SignalTurn.Left => "좌회전",
        SignalTurn.Right => "우회전",
        _ => "유턴",
    };

    private static PointF RightOf(PointF point) => new(-point.Y, point.X);
    private static PointF Move(PointF point, PointF axis, float distance) =>
        new(point.X + axis.X * distance, point.Y + axis.Y * distance);

    internal sealed class Cell(string description) : DataGridViewTextBoxCell
    {
        protected override AccessibleObject CreateAccessibilityInstance() => new PhaseCellAccessibleObject(this, description);

        private sealed class PhaseCellAccessibleObject(Cell cell, string description) : DataGridViewCellAccessibleObject(cell)
        {
            public override string? Description => description;
        }
    }
}
