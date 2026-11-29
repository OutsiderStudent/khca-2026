using System.Collections;
using System.Formats.Nrbf;
using System.Reflection;

namespace Khcm.LegacyFiles;

public static class LegacyAnalysisFile
{
    private static readonly IReadOnlyDictionary<string, string> Modules =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".nkf"] = "고속도로기본구간",
            [".nkw"] = "고속도로엇갈림구간",
            [".nkr"] = "고속도로연결로접속부",
            [".nkm"] = "다차로도로",
            [".nkt"] = "대중교통",
            [".nka"] = "도시및교외간선도로",
            [".nkp"] = "보행자시설",
            [".nku"] = "비신호교차로",
            [".nks"] = "신호교차로",
            [".nkc"] = "연결로_일반도로접속부",
            [".nk2"] = "이차로도로",
            [".nkb"] = "자전거도로",
            [".raa"] = "회전교차로",
        };

    private static readonly Assembly CalculationAssembly = typeof(Calculations.AnalysisRunner).Assembly;

    public static bool IsSupported(string path) => Modules.ContainsKey(Path.GetExtension(path));

    public static object Read(string path)
    {
        var type = AnalysisType(Path.GetExtension(path));
        using var stream = File.OpenRead(path);
        var record = NrbfDecoder.DecodeClassRecord(stream);
        return ReadObject(record, type);
    }

    internal static Type AnalysisType(string extension)
    {
        if (!Modules.TryGetValue(extension, out var module))
        {
            throw new ArgumentException("지원하지 않는 KHCM 파일 확장자입니다.", nameof(extension));
        }

        var calculationName = module == "연결로_일반도로접속부" ? "연결로일반도로접속부" : module;
        return CalculationAssembly.GetType($"KHCM2019.{module}.{calculationName}데이터처리", throwOnError: true)!;
    }

    private static object ReadObject(ClassRecord record, Type expectedType)
    {
        if (expectedType.Assembly != CalculationAssembly || !record.TypeNameMatches(expectedType))
        {
            throw new InvalidDataException($"KHCM 파일의 레코드 형식을 확인하세요. {expectedType.Name}");
        }

        var result = Activator.CreateInstance(expectedType)!;
        foreach (var field in expectedType.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (record.HasMember(field.Name))
            {
                var raw = record.GetRawValue(field.Name);
                field.SetValue(result, ReadValue(raw, field.FieldType));
            }
        }

        return result;
    }

    private static object? ReadValue(object? raw, Type expectedType)
    {
        if (raw is null || expectedType.IsInstanceOfType(raw) && expectedType != typeof(object))
        {
            return raw;
        }

        if (raw is ArrayRecord array && expectedType.IsArray)
        {
            var materialized = array.GetArray(expectedType);
            if (expectedType.IsInstanceOfType(materialized))
            {
                return materialized;
            }

            var elementType = expectedType.GetElementType()!;
            if (array.Rank != 1)
            {
                throw new InvalidDataException("지원하지 않는 객체 배열 형태입니다.");
            }

            var result = Array.CreateInstance(elementType, materialized.Length);
            for (var i = 0; i < materialized.Length; i++)
            {
                result.SetValue(ReadValue(materialized.GetValue(i), elementType), i);
            }
            return result;
        }

        if (raw is ClassRecord collection && expectedType.IsGenericType &&
            expectedType.GetGenericTypeDefinition() == typeof(List<>))
        {
            var elementType = expectedType.GetGenericArguments()[0];
            var storage = (Array)ReadValue(collection.GetRawValue("_items"), elementType.MakeArrayType())!;
            var count = collection.GetInt32("_size");
            if (count < 0 || count > storage.Length)
            {
                throw new InvalidDataException("KHCM 파일의 목록 길이가 올바르지 않습니다.");
            }

            var list = (IList)Activator.CreateInstance(expectedType)!;
            for (var i = 0; i < count; i++)
            {
                list.Add(storage.GetValue(i));
            }
            return list;
        }

        if (raw is ClassRecord entry && expectedType.Assembly == CalculationAssembly)
        {
            return expectedType.IsEnum
                ? Enum.ToObject(expectedType, entry.GetRawValue("value__")!)
                : ReadObject(entry, expectedType);
        }

        // Legacy drawings are not calculation inputs. Keep only scalar object values in the engine.
        if (expectedType == typeof(object))
        {
            return raw is SerializationRecord ? null : raw;
        }

        throw new InvalidDataException($"KHCM 입력값 형식이 올바르지 않습니다. {expectedType.Name}");
    }
}
