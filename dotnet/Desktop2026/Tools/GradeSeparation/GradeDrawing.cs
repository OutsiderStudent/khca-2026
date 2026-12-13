using Khcm.Edition2026.GradeSeparation;

namespace Khcm.Desktop;

// Logical chart coordinates. The viewport and both export sizes use this same projection.
internal sealed class GradeDrawing
{
    internal const int PrintSide = 839, DetailSide = 1800;
    internal readonly RectangleF Plot;
    internal readonly int Maximum;
    internal readonly PointF[] Capacity, Improved, Basic, Letters;
    internal readonly PointF Demand;
    internal int Tick(int index) => Maximum * index / 5;

    internal GradeDrawing(Pair pair, bool detailed)
    {
        var a = pair.First;
        var b = pair.Second;
        var limit = Math.Max(1000, 1.15 * new[] { a.Q, b.Q, a.C, b.C, a.PPrime, b.PPrime }.Max());
        var step = limit <= 5000 ? 500 : 1000;
        Maximum = checked((int)Math.Floor((limit + step - 1) / step) * step);
        Plot = RectangleF.FromLTRB(138, detailed ? 112 : 96, 797, detailed ? 697 : 709);
        PointF At(double x, double y) => new((float)(Plot.Left + x / Maximum * Plot.Width),
            (float)(Plot.Bottom - y / Maximum * Plot.Height));
        var origin = At(0,0);
        Capacity = [origin, At(b.C,0), At(b.C,a.C), At(0,a.C)];
        Improved = [origin, At(b.PPrime,0), At(0,a.PPrime)];
        Basic = [origin, At(b.P,0), At(0,a.P)];
        Demand = At(b.Q,a.Q);
        Letters = [At(b.P*.23,a.P*.23), At(b.PPrime*.30,a.PPrime*.45), At(b.C*.74,a.C*.66), At(Maximum*.91,Maximum*.91)];
        for (int i = 0; i < Letters.Length; i++)
        {
            var p = Letters[i];
            if (Math.Pow(p.X - Demand.X, 2) + Math.Pow(p.Y - Demand.Y, 2) < 72*72)
                Letters[i] = new(Math.Min(Plot.Right - 34,p.X + 78), Math.Max(Plot.Top + 30,p.Y - 48));
        }
    }

    internal IEnumerable<double> Coordinates(int side)
    {
        yield return Maximum;
        foreach (var p in Capacity.Concat(Improved).Concat(Basic).Append(Demand).Concat(Letters))
        {
            yield return p.X * side / (double)PrintSide;
            yield return p.Y * side / (double)PrintSide;
        }
    }
}
