using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Khcm.Edition2026;

internal static class FacilityProject
{
    private sealed record Project<T>(int StandardEdition, int Version, string Facility, T Input);
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public static bool IsFacility(string path, string facility) => ReadFacility(path) == facility;

    internal static string? ReadFacility(string path)
    {
        using var stream = File.OpenRead(path);
        using var document = JsonDocument.Parse(stream);
        return document.RootElement.ValueKind == JsonValueKind.Object &&
            document.RootElement.TryGetProperty("facility", out var type) && type.ValueKind == JsonValueKind.String
            ? type.GetString() : null;
    }

    internal static JsonSerializerOptions WithFileDefaults<T>(Func<T> createInput, JsonSerializerOptions? options = null)
        where T : class
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(type =>
        {
            if (type.Type == typeof(T)) type.CreateObject = createInput;
        });
        return new JsonSerializerOptions(options ?? Options) { TypeInfoResolver = resolver };
    }

    public static T Read<T>(string path, string facility, string name, JsonSerializerOptions? fileOptions = null) where T : class
    {
        using var stream = File.OpenRead(path);
        var project = JsonSerializer.Deserialize<Project<T>>(stream, fileOptions ?? Options);
        return project is { StandardEdition: 2026, Version: 1, Input: not null } && project.Facility == facility
            ? project.Input : throw new InvalidDataException($"2026 {name} 프로젝트인지 확인하세요.");
    }

    public static void Write<T>(string path, string facility, T input)
    {
        if (!HighwayFiles.IsProjectPath(path)) throw new InvalidDataException(".khcm26 확장자로 저장하세요.");
        var destination = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = File.Create(temporary))
                JsonSerializer.Serialize(stream, new Project<T>(2026, 1, facility, input), Options);
            File.Move(temporary, destination, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    public static void WriteOfficial(string path, string header, IEnumerable<KeyValuePair<string, string>> fields) =>
        WriteOfficial(path, new[] { header }.Concat(fields.Select(field => $"{field.Key}={field.Value}")));

    // The beta's numeric text boxes discard exponent notation on open. Call with a validated nonnegative value.
    public static string KhcsDecimal(double value)
    {
        var text = value == 0 ? "0" : value.ToString("R", CultureInfo.InvariantCulture);
        var exponentStart = text.IndexOf('E');
        if (exponentStart < 0) return text;
        var exponent = int.Parse(text.AsSpan(exponentStart + 1), CultureInfo.InvariantCulture);
        var mantissa = text[..exponentStart];
        var point = mantissa.IndexOf('.');
        var digits = point < 0 ? mantissa : mantissa.Remove(point, 1);
        var decimalPosition = (point < 0 ? mantissa.Length : point) + exponent;
        if (decimalPosition <= 0) return "0." + new string('0', -decimalPosition) + digits;
        if (decimalPosition >= digits.Length) return digits.PadRight(decimalPosition, '0');
        return digits.Insert(decimalPosition, ".");
    }

    public static void WriteOfficial(string path, IEnumerable<string> lines)
    {
        if (!Path.GetExtension(path).Equals(".khcs", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(".khcs 확장자로 저장하세요.");
        var destination = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var writer = new StreamWriter(temporary, append: false, new UTF8Encoding(true)) { NewLine = "\r\n" })
            {
                foreach (var line in lines)
                {
                    if (line.Contains('\r') || line.Contains('\n'))
                        throw new InvalidDataException("입력값의 줄바꿈을 제거하세요.");
                    writer.WriteLine(line);
                }
            }
            File.Move(temporary, destination, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }
}
