using System.Text.Json;
using System.Text.Json.Serialization;
using Khcm.Calculations;

namespace Khcm.LegacyFiles;

public sealed record FacilityProject(SegmentLevel[] Segments, TrafficPeriod[] Periods, int QueueLanes, decimal VehicleLength);

public static class AnalysisProjectFile
{
    public const string Extension = ".khcm";
    public const string Facility = "facility";

    private static readonly JsonSerializerOptions DataOptions = new()
    {
        IncludeFields = true,
        Converters = { new MatrixConverter<int>(), new MatrixConverter<bool>() },
    };

    private sealed record Document(int Version, string AnalysisType, JsonElement Data, JsonElement? Results = null);

    private static Document Parse(string path)
    {
        using var stream = File.OpenRead(path);
        var document = JsonSerializer.Deserialize<Document>(stream);
        if (document is null || document.Version != 1 || document.Data.ValueKind != JsonValueKind.Object ||
            string.IsNullOrWhiteSpace(document.AnalysisType))
        {
            throw new InvalidDataException("지원하지 않는 분석 프로젝트 형식입니다.");
        }

        return document;
    }

    public static bool IsProject(string path) =>
        string.Equals(Path.GetExtension(path), Extension, StringComparison.OrdinalIgnoreCase);

    public static (string AnalysisType, object Data, object? Results) Read(string path)
    {
        var document = Parse(path);
        var type = ProjectType(document.AnalysisType);
        var data = document.Data.Deserialize(type, DataOptions) ??
            throw new InvalidDataException("분석 프로젝트에 입력값이 없습니다.");
        return (document.AnalysisType, data, document.Results?.Deserialize(type, DataOptions));
    }

    public static void Write(string path, string extension, object data, object? results = null)
    {
        var type = ProjectType(extension);
        if (data.GetType() != type)
        {
            throw new ArgumentException("선택한 분석 유형과 저장할 데이터가 일치하지 않습니다.", nameof(data));
        }

        var document = new Document(1, extension, JsonSerializer.SerializeToElement(data, type, DataOptions),
            results is null ? null : JsonSerializer.SerializeToElement(results, type, DataOptions));
        var destination = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = File.Create(temporary))
            {
                JsonSerializer.Serialize(stream, document);
            }
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static Type ProjectType(string extension) =>
        extension == Facility ? typeof(FacilityProject) : LegacyAnalysisFile.AnalysisType(extension);

    public static object Copy(object data)
    {
        var type = data.GetType();
        return JsonSerializer.SerializeToElement(data, type, DataOptions).Deserialize(type, DataOptions)!;
    }

    private sealed class MatrixConverter<T> : JsonConverter<T[,]>
    {
        public override T[,] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var rows = JsonSerializer.Deserialize<T[][]>(ref reader, options) ??
                throw new JsonException("행렬 입력값이 없습니다.");
            var columns = rows.Length == 0 ? 0 : rows[0].Length;
            if (rows.Any(row => row is null || row.Length != columns))
            {
                throw new JsonException("행렬의 열 개수가 다릅니다.");
            }

            var matrix = new T[rows.Length, columns];
            for (var row = 0; row < rows.Length; row++)
            for (var column = 0; column < columns; column++)
            {
                matrix[row, column] = rows[row][column];
            }
            return matrix;
        }

        public override void Write(Utf8JsonWriter writer, T[,] value, JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            for (var row = 0; row < value.GetLength(0); row++)
            {
                writer.WriteStartArray();
                for (var column = 0; column < value.GetLength(1); column++)
                {
                    JsonSerializer.Serialize(writer, value[row, column], options);
                }
                writer.WriteEndArray();
            }
            writer.WriteEndArray();
        }
    }
}
