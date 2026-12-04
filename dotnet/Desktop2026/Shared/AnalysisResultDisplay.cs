namespace Khcm.Desktop;

internal static class AnalysisResultDisplay
{
    internal const string NotApplicable = "해당 없음";
    internal const string NotCalculated = "미산정";
    internal const string Unserviceable = "처리 불가";

    internal static double RoundDown(double value, int digits) =>
        Math.Round(value, digits, MidpointRounding.ToNegativeInfinity);

    internal static string Number(double? value, string missing = NotCalculated) => value switch
    {
        double number when double.IsFinite(number) => RoundDown(number, 1).ToString("N1"),
        double.PositiveInfinity => Unserviceable,
        _ => missing,
    };
}
