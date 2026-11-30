namespace Khcm.Edition2026;

internal static class AnalysisMath
{
    internal static double CompensatedSum<T>(IEnumerable<T> values, Func<T, double> select)
    {
        // Retain rounding corrections when accumulating observations, lengths, or times.
        var sum = 0d;
        var correction = 0d;
        foreach (var value in values)
        {
            var increment = select(value) - correction;
            var next = sum + increment;
            correction = (next - sum) - increment;
            sum = next;
        }
        return sum;
    }
}
