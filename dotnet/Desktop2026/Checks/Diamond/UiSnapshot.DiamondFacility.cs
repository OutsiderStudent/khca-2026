using System.Reflection;
using System.Text;
using System.IO.Compression;
using System.Xml.Linq;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void VerifyDiamondGreenLoss(AnalysisSheet sheet, string mode, string variant, StringBuilder log)
    {
        var book = sheet.Worksheet?.Rows ?? throw new FacilityReviewFailure("결합부 분석지 표가 없습니다.");
        var printed = sheet.ForPrint().Blocks.OfType<SheetNote>().Select(note => note.Text);
        foreach (var content in new[] { book.Select(row => row.FirstOrDefault()?.Text ?? ""), printed })
        {
            var lines = content.ToArray();
            if (!lines.Any(line => line.StartsWith("QL = QV × lQ", StringComparison.Ordinal)) ||
                !lines.Any(line => line.Contains("추가녹색손실시간 없음", StringComparison.Ordinal)) ||
                !lines.Any(line => line.StartsWith("LDS =", StringComparison.Ordinal) && line.Contains("식 9-6", StringComparison.Ordinal)) ||
                (mode == "example-1" && !lines.Any(line => line.Contains("2.60 초      〈식 9-1〉", StringComparison.Ordinal))) ||
                (mode == "example-2" && !lines.Any(line => line.EndsWith("23.96 초      〈식 9-6〉", StringComparison.Ordinal))))
                throw new FacilityReviewFailure($"결합부 {mode} · 분석지 추가녹색손실의 대입·결과 누락");
            if (mode == "example-2" && (!ShowsSharedRight("EB-TR", "122.4", "446.8") ||
                !ShowsSharedRight("WB-TR", "73.8", "355.2")))
                throw new FacilityReviewFailure("결합부 예제 2 · 실질전용 판정에 사용한 VRF·VSTR 값이 다릅니다.");

            bool ShowsSharedRight(string lane, string filtered, string remaining) =>
                lines.Any(line => line.Contains(lane, StringComparison.Ordinal) && line.Contains(filtered, StringComparison.Ordinal) &&
                    line.Contains(remaining, StringComparison.Ordinal) && line.EndsWith("직진-우회전 공용", StringComparison.Ordinal));
        }
        log.AppendLine($"PASS diamond/{mode}/{variant} · 내부링크 대기행렬과 미사용 녹색의 분석지 대입");
    }

    private static void VerifyEmptyDiamondRoutes(Form active, AnalysisSheet sheet, StringBuilder log)
    {
        var example = DiamondAnalysis.Calculate(DiamondExamples.Load(2));
        var zero = example.Routes.Where(route => route.Demand == 0).Select(route => route.Code).ToHashSet();
        var computed = example.Routes.Where(route => route.Demand > 0 && route.Delay.HasValue).ToArray();
        var total = computed.Sum(route => route.Demand);
        var delay = computed.Sum(route => route.Demand * route.Delay!.Value) / total;
        var screen = Member<DataGridView>(active, "routes");
        var table = sheet.Blocks.OfType<SheetTable>().SingleOrDefault(block =>
            block.Rows[0][0].Text == "기종점 이동류") ??
            throw new FacilityReviewFailure("분석지에서 기종점 이동류 표를 찾지 못했습니다.");
        if (!table.Rows.Any(row => row[0].Text == "A  교차로2 남측(NB 유출) 연결로 → 서측 일반도로") ||
            !table.Rows.Any(row => row[0].Text == "E  서측 일반도로 → 교차로2 북측(진출) 연결로"))
            throw new FacilityReviewFailure("기종점 이동류의 연결로 위치와 진출·유출 표기가 다릅니다.");
        static bool ShowsNoDemand(IReadOnlyList<SheetCell> row, string code) =>
            row.Count == 4 && row[0].Text.StartsWith(code + "  ", StringComparison.Ordinal) &&
            row[1].Text == "0" && row[2].Text == "-" && row[3].Text == "-";
        if (zero.Count == 0 || total != example.Demand || Math.Abs(example.Delay - delay) > 1e-8 ||
            !zero.All(code => table.Rows.Any(row => ShowsNoDemand(row, code)) &&
                sheet.Worksheet?.Rows.Any(row => ShowsNoDemand(row, code)) == true &&
                screen.Rows.Cast<DataGridViewRow>().Any(row => Equals(row.Cells[0].Value, code) &&
                    row.Cells.Cast<DataGridViewCell>().Skip(1).Take(3).All(cell => Equals(cell.Value, "—")))))
            throw new FacilityReviewFailure("무수요 기종점 행의 화면·분석지 또는 원래 가중 지체가 다릅니다.");
        log.AppendLine($"다이아몬드 예제 2 · 무수요 {string.Join(" ", zero.Order())} 화면 — · 분석지 0 / - / - · 교통량 {total:F4} · 지체 {delay:F8}");
    }
}
