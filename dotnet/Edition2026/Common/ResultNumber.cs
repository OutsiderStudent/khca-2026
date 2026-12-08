using System.Globalization;

namespace Khcm.Edition2026;

/// <summary>The comparison used by the displayed measure, or a supply limit that must not be overstated.</summary>
public enum ResultMeasure
{
    LowerInclusive, LowerExclusive, HigherInclusive, HigherExclusive, Supply,
}

public static class ResultNumber
{
    public static double Judgment(double value) =>
        double.IsFinite(value) && Math.Abs(value) < 1e7
            ? (double)decimal.Round((decimal)value, 9, MidpointRounding.ToEven)
            : value;

    public static int Band(double value, IReadOnlyList<double> boundaries, ResultMeasure measure)
    {
        var judged = Judgment(value);
        for (var index = 0; index < boundaries.Count; index++)
        {
            var boundary = Judgment(boundaries[index]);
            if (measure switch
            {
                ResultMeasure.LowerInclusive => judged <= boundary,
                ResultMeasure.LowerExclusive => judged < boundary,
                ResultMeasure.HigherInclusive => judged >= boundary,
                ResultMeasure.HigherExclusive => judged > boundary,
                _ => throw new ArgumentOutOfRangeException(nameof(measure)),
            }) return index;
        }
        return boundaries.Count;
    }

    public static (double Value, int Digits) PreserveBand(double value, int digits,
        IReadOnlyList<double> boundaries, ResultMeasure measure)
    {
        var band = Band(value, boundaries, measure);
        var maxDigits = Math.Max(3, digits);
        for (var places = digits; places <= maxDigits; places++)
        {
            var candidate = Quantize(value, places, measure);
            if (Band(candidate, boundaries, measure) == band) return (candidate, places);
        }

        // Use the opposite direction at the precision limit if it still represents the same band.
        var opposite = RoundsUp(measure) ? ResultMeasure.Supply : ResultMeasure.LowerInclusive;
        var alternate = Quantize(value, maxDigits, opposite);
        // A sub-thousandth interval may contain no printable value.
        return Band(alternate, boundaries, measure) == band ? (alternate, maxDigits) : (double.NaN, maxDigits);
    }

    public static string FormatBand(double value, int digits, IReadOnlyList<double> boundaries, ResultMeasure measure,
        bool grouped = true)
    {
        var display = PreserveBand(value, digits, boundaries, measure);
        return double.IsFinite(display.Value)
            ? display.Value.ToString($"{(grouped ? 'N' : 'F')}{display.Digits}", CultureInfo.CurrentCulture)
            : "—";
    }

    public static double Quantize(double value, int digits, ResultMeasure measure)
    {
        if (digits is < 0 or > 12) throw new ArgumentOutOfRangeException(nameof(digits));
        if (!double.IsFinite(value) || Math.Abs(value) >= 1e15) return value;

        var scale = (decimal)Math.Pow(10, digits);
        var scaled = (decimal)Judgment(value) * scale;
        // Snap representation noise on the output grid before selecting the display direction.
        var grid = decimal.Round(scaled, 0, MidpointRounding.ToEven);
        if (Math.Abs(scaled - grid) <= 0.000000000001m) scaled = grid;
        return (double)((RoundsUp(measure) ? decimal.Ceiling(scaled) : decimal.Floor(scaled)) / scale);
    }

    public static string Format(double? value, int digits, ResultMeasure measure, bool grouped = true, string missing = "—") =>
        value switch
        {
            double.PositiveInfinity => "처리 불가",
            double number when double.IsFinite(number) => Quantize(number, digits, measure)
                .ToString($"{(grouped ? 'N' : 'F')}{digits}", CultureInfo.CurrentCulture),
            _ => missing,
        };

    private static bool RoundsUp(ResultMeasure measure) => measure switch
    {
        ResultMeasure.LowerInclusive or ResultMeasure.HigherExclusive => true,
        ResultMeasure.LowerExclusive or ResultMeasure.HigherInclusive or ResultMeasure.Supply => false,
        _ => throw new ArgumentOutOfRangeException(nameof(measure)),
    };
}
