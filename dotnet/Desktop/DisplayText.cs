using System.Text.RegularExpressions;

namespace Khcm.Desktop;

internal static partial class DisplayText
{
    [GeneratedRegex(
        @"네오[\s._-]*티시스|neot[\s._-]*sys|korea\s+highway\s+capacity\s+manual\s*2020|khcm[\s._-]*(2019|2020)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LegacyBrand();

    internal static string WithoutLegacyBrand(string? text) =>
        text is null ? "" : LegacyBrand().IsMatch(text) ? LegacyBrand().Replace(text, "").Trim() : text;
}
