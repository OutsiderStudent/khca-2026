namespace Khcm.Desktop;

internal static class KoreanParticle
{
    // 을 after a final consonant, 를 after a vowel.
    internal static string Object(string name) => name + (name.Length > 0 && name[^1] is >= '가' and <= '힣' and var last && (last - '가') % 28 != 0 ? "을" : "를");

    internal static string Direction(string name)
    {
        var end = name.TrimEnd();
        while (end.Length > 0 && char.IsPunctuation(end[^1]))
            end = end[..^1].TrimEnd();
        var last = end.Length == 0 ? '\0' : end[^1];
        // ‘ㄹ’ takes ‘로’, as in 일·칠·팔. 영·삼·육 take ‘으로’.
        var final = last is >= '가' and <= '힣' ? (last - '가') % 28 : 0;
        return name + (final != 0 && final != 8 || last is '0' or '3' or '6' ? "으로" : "로");
    }
}
