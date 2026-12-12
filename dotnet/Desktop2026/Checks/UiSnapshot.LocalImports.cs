using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    // Run locally with the supplied comparison files. This check never uploads or screenshots them.
    private static async Task AuditLocalImports(AnalysisWindows windows, WorkspaceWindow workspace,
        string output, string? sourceDirectory)
    {
        if (sourceDirectory == "--synthetic")
        {
            sourceDirectory = Directory.CreateTempSubdirectory("KHCA-Import-").FullName;
            SignalFiles.WriteOfficial(Path.Combine(sourceDirectory, "합성 신호 ~교차로.khcs"),
                SignalExamples.ManualIntersection() with { Name = "합성 신호교차로" });
        }
        if (sourceDirectory is null || !Directory.Exists(sourceDirectory))
            throw new DirectoryNotFoundException("로컬 KHCS 비교 폴더를 지정하세요.");
        string[] files = Directory.GetFiles(sourceDirectory, "*.khcs", SearchOption.AllDirectories)
            .OrderBy(file => file, StringComparer.Ordinal).ToArray();
        if (files.Length == 0) throw new InvalidOperationException("로컬 비교 폴더에 KHCS 파일이 없습니다.");
        using var stream = File.CreateText(Path.Combine(output, "local-import-review.tsv"));
        stream.WriteLine("번호\t도구\t열림\t검증 전 안내\t입력 및 호환 안내");
        var original = AppMessage.Automatic;
        var missed = 0;
        try
        {
            for (var index = 0; index < files.Length; index++)
            {
                var validation = 0;
                var notices = 0;
                AppMessage.Automatic = (text, buttons) =>
                {
                    if (text.Contains("검증이 끝나지 않았습니다", StringComparison.Ordinal))
                        validation++;
                    else notices++;
                    return buttons is MessageBoxButtons.YesNo or MessageBoxButtons.YesNoCancel
                        ? DialogResult.No : DialogResult.OK;
                };
                var prior = workspace.ActiveAnalysis;
                windows.Start(files[index]);
                await Task.Yield();
                var analysis = workspace.ActiveAnalysis;
                var opened = analysis is not null && analysis != prior;
                if (!opened) missed++;
                stream.WriteLine($"{index + 1:D3}\t{(opened ? analysis!.GetType().Name : "-")}\t{opened}\t{validation}\t{notices}");
                if (opened) analysis!.Close();
            }
        }
        finally { AppMessage.Automatic = original; }
        stream.WriteLine($"합계\t{files.Length}\t{files.Length - missed}");
        if (missed > 0) throw new InvalidOperationException($"열리지 않은 분석 {missed}개. 번호는 점검 TSV 참조.");
    }
}
