using System.Globalization;

namespace Khcm.Desktop;

internal static class ResultNumberFormat
{
    internal static string Display(object? value)
    {
        var culture = CultureInfo.CurrentCulture;
        return value switch
        {
            decimal number => decimal.Round(number, 1, MidpointRounding.ToNegativeInfinity).ToString("N1", culture),
            double number => Math.Round(number, 1, MidpointRounding.ToNegativeInfinity).ToString("N1", culture),
            float number => MathF.Round(number, 1, MidpointRounding.ToNegativeInfinity).ToString("N1", culture),
            int number => number.ToString("N0", culture),
            _ => DisplayText.WithoutLegacyBrand(Convert.ToString(value, culture)),
        };
    }
}
