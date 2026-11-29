using System.Globalization;
using Khcm.Calculations;
using Khcm.LegacyFiles;

if (args.Length != 2)
{
    Console.Error.WriteLine("사용법: Verification <예제 폴더> <KHCM2019.db>");
    return 2;
}

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ko-KR");
AnalysisStandards.UseDatabase(args[1]);
var congregated = FacilityAnalysis.AssessSegments("BCCECCB"
    .Select((grade, index) => new SegmentLevel((index + 1).ToString(), grade)).ToArray());
var queue = FacilityAnalysis.AssessQueue(new[]
{
    new TrafficPeriod(0.25m, 5500m, 3000m),
    new TrafficPeriod(0.75m, 5500m, 4500m),
    new TrafficPeriod(1m, 4500m, 4500m),
    new TrafficPeriod(1m, 3000m, 4500m),
}, 3, 10m);
if (congregated.Level != 'E' || !congregated.Bottlenecks.SequenceEqual(new[] { "4" }) ||
    queue.PeakVehicles != 1375m || Math.Round(queue.PeakLengthKm, 3) != 4.583m ||
    Math.Round(queue.Points[^1].ClearedAtHours.GetValueOrDefault(), 2) != 2.92m)
{
    Console.Error.WriteLine("2013 편람 제5장 검증 실패");
    return 1;
}
Console.WriteLine("2013 편람 제5장 검증 완료");
var count = 0;
var completed = 0;
var matching = 0;
var differed = 0;
var noGrade = 0;

foreach (var path in Directory.EnumerateFiles(args[0], "*", SearchOption.AllDirectories)
    .Where(LegacyAnalysisFile.IsSupported).Order(StringComparer.Ordinal))
{
    count++;
    var name = Path.GetFileName(path);
    try
    {
        var input = LegacyAnalysisFile.Read(path);
        var fields = input.GetType().GetFields().Where(field =>
            field.FieldType == typeof(string) &&
            (field.Name.Contains("서비스수준") || field.Name.StartsWith("v최종")));
        var grades = fields.Select(field => (Field: field, Before: (string?)field.GetValue(input))).ToArray();
        AnalysisRunner.Calculate(input);
        completed++;
        var differences = new List<string>();
        var noStoredGrade = true;
        var results = new List<string>();
        foreach (var (field, before) in grades)
        {
            var after = (string?)field.GetValue(input);
            if (!string.IsNullOrWhiteSpace(after))
            {
                results.Add($"{field.Name}={after}");
            }
            if (string.IsNullOrWhiteSpace(before))
            {
                continue;
            }
            noStoredGrade = false;
            if (after != before)
            {
                differences.Add($"{field.Name} {before}→{after}");
            }
        }

        if (differences.Count == 0)
        {
            if (noStoredGrade)
            {
                noGrade++;
            }
            else
            {
                matching++;
            }
            Console.WriteLine($"{name}: {(noStoredGrade ? "계산 완료" : "저장 등급 일치")} [{string.Join(' ', results.Take(8))}]");
        }
        else
        {
            differed++;
            Console.WriteLine($"{name}: 결과 차이 [{string.Join("; ", differences)}]");
        }
    }
    catch (Exception error)
    {
        Console.WriteLine($"{name}: {error.GetType().Name}: {error.Message}");
    }
}
Console.WriteLine($"예제 {count}건 | 계산 완료 {completed}건 | 저장 등급 일치 {matching}건 | 차이 {differed}건 | 저장 등급 없음 {noGrade}건");
return completed == count && differed == 0 && count > 0 ? 0 : 1;
