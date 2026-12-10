using System.Globalization;
using Khcm.Desktop;

internal static partial class VerificationRunner
{
    private static void RunFacilityIntegerDisplayChecks()
    {
        (string Tool, string Label, string Unit)[] cases =
        [
            ("highway", "차로당 기본 용량", "승용차/시/차로 · 표 2-7"),
            ("connector", "접속부 통과 교통량 (대/시)", ""),
            ("weaving", "보정교통량 (pcph)", ""),
            ("diamond", "포화교통류율", "대/시"),
            ("corridor", "최대 소구간 수요 (승용차/시)", ""),
            ("multilane", "단로부 용량", "대/시"),
            ("twolane", "편도 소요 차로", "차로/방향"),
            ("arterial", "기본차로 수", "차로"),
            ("pedestrian", "보행 인원 (인)", ""),
            ("bicycle", "교차로 수요 (대/시)", ""),
            ("transit", "탑승 인원", "인"),
        ];
        var whole = 3900d.ToString("N1", CultureInfo.CurrentCulture);
        var expected = 3900d.ToString("N0", CultureInfo.CurrentCulture);
        foreach (var (tool, label, unit) in cases)
        {
            Check(FacilityResultNumbers.HasDecimalInteger(label, whole, unit), $"{tool} 소수점 회귀 감지");
            var text = FacilityResultNumbers.Display(label, whole, unit);
            Check(text == expected && !FacilityResultNumbers.HasDecimalInteger(label, text, unit), $"{tool} 정수 표시: {text}");
        }
        Check(FacilityResultNumbers.Inline("3,900.0 대/시 · 2,200.0 승용차/시/차로") == "3,900 대/시 · 2,200 승용차/시/차로", "대입식 계수와 단위");
        foreach (var (label, text, unit) in new[] {
            ("밀도", "20.0", "승용차/km/차로"), ("속도", "100.0", "km/h"),
            ("산정 차로 수 (올림 전)", "3.0", "차로"), ("좌석당 탑승인원", "1.0", "인/좌석"), ("중차량 보정계수", "1.000", "") })
            Check(FacilityResultNumbers.Display(label, text, unit) == text, $"{label} 표시 정밀도 유지");
        Console.WriteLine($"시설 도구 정수 결과 표시 · {cases.Length}개 도구 통과");
    }
}
