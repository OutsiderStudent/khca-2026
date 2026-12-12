using System.Globalization;
using System.Text.RegularExpressions;

namespace Khcm.Desktop;

// Presentation only. Fractional values and the precision of ratios, rates and
// other measured quantities are retained.
internal static partial class FacilityResultNumbers
{
    private const string CountUnit = @"(?:대/(?:시|일)(?:/차로)?|승용차/시(?:/차로)?|pcph|인(?:/시|/15분)?|차로(?:/방향)?|좌석|면|개|번)";
    private const string WholeWithDecimals = @"(?<![\d.,])[-−]?[\d,]+\.0+";

    [GeneratedRegex(WholeWithDecimals + @"(?=[ \u00a0]*" + CountUnit + @"(?![\p{L}/]))")]
    private static partial Regex CountWithUnit();

    [GeneratedRegex(@"(?<![\d.,])[-−]?[\d,]+\.0+(?![\d.])")]
    private static partial Regex DecimalInteger();

    [GeneratedRegex(@"(?:^|[\s(])" + CountUnit + @"(?:$|[\s)·])")]
    private static partial Regex CountUnits();

    internal static bool IsCount(string label, string unit = "")
    {
        var name = label.Split(" (", 2, StringSplitOptions.None)[0];
        if (name.Contains("비율") || name.Contains("1인당") || name.Contains("좌석당") ||
            label.Contains("올림 전", StringComparison.Ordinal) || name.Contains("증가율") || name.Contains("초과율") ||
            name.Contains("계수") || name.StartsWith("밀도", StringComparison.Ordinal)) return false;
        return CountUnits().IsMatch(unit) || CountUnits().IsMatch(label) ||
            name.Contains("교통량") || name.EndsWith("교통류율") || name.EndsWith("환산류율") ||
            name.EndsWith("용량") || name.EndsWith("인원") || name.EndsWith("보행량") ||
            name.EndsWith("소요 차로") || name.EndsWith("차로 수") || name.EndsWith("차로수") ||
            name.EndsWith("길이") || name is "제한속도" or "승차" or "하차" or "정차면 수";
    }

    internal static string Display(string label, string text, string unit = "")
    {
        if (IsCount(label, unit) && double.TryParse(text, NumberStyles.Number,
                CultureInfo.CurrentCulture, out var value) && double.IsFinite(value) && value == Math.Truncate(value))
            return value.ToString("N0", CultureInfo.CurrentCulture);
        return IsCount(label, unit) ? DecimalInteger().Replace(text, WholePart) : Inline(text);
    }

    private static string WholePart(Match match) => match.Value[..match.Value.LastIndexOf('.')];

    internal static string Inline(string text) =>
        CountWithUnit().Replace(text, WholePart);

    internal static bool HasDecimalInteger(string label, string text, string unit = "") =>
        CountWithUnit().IsMatch(text) || IsCount(label, unit) && DecimalInteger().IsMatch(text);

    internal static (string Label, string Unit) ColumnContext(string[] headers, object?[] cells, int column)
    {
        if (headers.Length >= 2 && (headers[0] is "산정 항목" or "항목" or "계산 항목") && column == 1)
            return (Convert.ToString(cells[0]) ?? "", cells.Length > 2 ? Convert.ToString(cells[2]) ?? "" : "");
        if (headers.Length == 4 && headers[0] == "단계" && column == 3)
            return (Convert.ToString(cells[0]) ?? "", "");
        return (column < headers.Length ? headers[column] : "", "");
    }
}
