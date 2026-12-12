using System.Buffers.Binary;

namespace Khcm.Desktop;

internal sealed record ReportPdfTypeface(byte[] Regular, byte[] Bold, byte[]? Equation)
{
    internal const string FamilyName = "Malgun Gothic";
    internal const string EquationFamilyName = "Consolas";

    internal static ReportPdfTypeface? Installed => InstalledFaces.Value;
    private static readonly Lazy<ReportPdfTypeface?> InstalledFaces = new(LoadInstalled);

    private static ReportPdfTypeface? LoadInstalled()
    {
        var fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        if (string.IsNullOrEmpty(fonts)) return null;
        try
        {
            // Read only Windows-installed faces. Never include these files in the app package.
            var regular = File.ReadAllBytes(Path.Combine(fonts, "malgun.ttf"));
            var bold = File.ReadAllBytes(Path.Combine(fonts, "malgunbd.ttf"));
            if (!AllowsEditableEmbedding(regular) || !AllowsEditableEmbedding(bold)) return null;
            using var family = new FontFamily(FamilyName);
            return family.IsStyleAvailable(FontStyle.Regular) && family.IsStyleAvailable(FontStyle.Bold)
                ? new(regular, bold, LoadEquation(fonts)) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    private static byte[]? LoadEquation(string fonts)
    {
        try
        {
            var data = File.ReadAllBytes(Path.Combine(fonts, "consola.ttf"));
            if (!AllowsEditableEmbedding(data)) return null;
            using var family = new FontFamily(EquationFamilyName);
            return family.IsStyleAvailable(FontStyle.Regular) ? data : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    // PDFs exported by KHCA are editable. Restricted or print/preview-only embedding is insufficient.
    internal static bool AllowsEditableEmbedding(ReadOnlySpan<byte> font)
    {
        if (font.Length < 12 || BinaryPrimitives.ReadUInt32BigEndian(font) != 0x00010000) return false;
        var directory = BinaryPrimitives.ReadUInt16BigEndian(font[4..]);
        if (directory > (font.Length - 12) / 16) return false;
        for (var i = 0; i < directory; i++)
        {
            var entry = font[(12 + i * 16)..];
            if (!entry[..4].SequenceEqual("OS/2"u8)) continue;
            var offset = BinaryPrimitives.ReadUInt32BigEndian(entry[8..]);
            var length = BinaryPrimitives.ReadUInt32BigEndian(entry[12..]);
            if (length < 10 || offset > font.Length || length > font.Length - offset) return false;
            var flags = BinaryPrimitives.ReadUInt16BigEndian(font[checked((int)offset + 8)..]);
            // Whole TrueType faces are embedded, so the no-subsetting flag is compatible.
            return (flags & ~0x0108) == 0;
        }
        return false;
    }
}
