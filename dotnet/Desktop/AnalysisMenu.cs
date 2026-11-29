using Khcm.LegacyFiles;

namespace Khcm.Desktop;

internal sealed record AnalysisMenu(string Group, string Title, string? Extension)
{
    internal static IReadOnlyList<AnalysisMenu> Items { get; } =
    [
        new("교차로", "신호교차로", ".nks"),
        new("교차로", "비신호교차로", ".nku"),
        new("교차로", "회전교차로", ".raa"),
        new("고속도로", "고속도로 기본구간", ".nkf"),
        new("고속도로", "고속도로 엇갈림구간", ".nkw"),
        new("고속도로", "고속도로 연결로 접속부", ".nkr"),
        new("고속도로", "고속도로 종합분석", null),
        new("일반도로", "다차로도로", ".nkm"),
        new("일반도로", "이차로도로", ".nk2"),
        new("일반도로", "도시 및 교외 간선도로", ".nka"),
        new("일반도로", "연결로–일반도로 결합부", ".nkc"),
        new("기타시설", "대중교통", ".nkt"),
        new("기타시설", "보행자시설", ".nkp"),
        new("기타시설", "자전거도로", ".nkb"),
    ];

    internal static AnalysisMenu? ForFile(string path) =>
        LegacyAnalysisFile.IsSupported(path) ? ForExtension(Path.GetExtension(path)) : null;

    internal static AnalysisMenu? ForExtension(string extension) =>
        Items.SingleOrDefault(item => string.Equals(item.Extension, extension, StringComparison.OrdinalIgnoreCase));

}
