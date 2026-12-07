using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunFacilityExchange(string? selected, PedestrianResult[]? pedestrianCases, string[] args)
    {
        var formatFolder = Directory.CreateTempSubdirectory("khcm26-format-");
        try
        {
            if (selected is null or "arterial")
            {
                var arterialFile = Path.Combine(formatFolder.FullName, "arterial-endpoints.khcs");
                for (var i = 1; i <= 3; i++)
                {
                    var arterial = ArterialExamples.Load(i) with { StartPoint = "서쪽 시작점", EndPoint = "동쪽 종점" };
                    ArterialFiles.WriteOfficial(arterialFile, arterial);
                    var reopened = ArterialFiles.Read(arterialFile);
                    Check(reopened.StartPoint == arterial.StartPoint && reopened.EndPoint == arterial.EndPoint &&
                        reopened.Segments.SequenceEqual(arterial.Segments) && reopened.Samples.SequenceEqual(arterial.Samples),
                        "간선도로 KHCS 시종점·구간·통행시간 저장·재열기");
                    Near(ArterialAnalysis.Calculate(reopened).Speed, ArterialAnalysis.Calculate(arterial).Speed, 1e-9, "간선도로 KHCS 형식 왕복");
                    if (i == 3)
                    {
                        var result = ArterialAnalysis.Calculate(reopened);
                        Near(result.Speed, 26.329787234042552, 1e-9, "제12장 시종점 교환 파일 베타 평균통행속도");
                        Near(result.Delay, 137, 1e-9, "제12장 시종점 교환 파일 베타 총지체");
                        Check(result.Los == "C", "제12장 시종점 교환 파일 베타 서비스수준");
                    }
                }
            }
            if (selected is null or "pedestrian")
            {
                var pedestrianFile = Path.Combine(formatFolder.FullName, "pedestrian-obstacles.khcs");
                var pedestrian = PedestrianExamples.Load(1) with
                {
                    Obstacles = [new("벤치", PedestrianObstacleSide.Left, .7, 21), new("실측", PedestrianObstacleSide.Unspecified, .2)],
                };
                PedestrianFiles.WriteOfficial(pedestrianFile, pedestrian);
                var imported = PedestrianFiles.Read(pedestrianFile);
                Check(imported.Obstacles!.SequenceEqual(pedestrian.Obstacles!), "공식 보행지장시설의 이름·위치·폭원");
                Near(PedestrianAnalysis.Calculate(imported).EffectiveWidth, 3.4, 1e-9, "보행지장시설 폭원 합산 우선");
                var walkwayResult = PedestrianAnalysis.Calculate(imported);
                Near(walkwayResult.Flow, 35.8235294117647, 1e-9, "제13장 지장시설 교환 파일 베타 보행교통류율");
                Check(walkwayResult.Los == "D", "제13장 지장시설 교환 파일 베타 서비스수준");
                var localProject = Path.ChangeExtension(pedestrianFile, "khcm26");
                PedestrianFiles.Write(localProject, imported);
                Check(PedestrianFiles.Read(localProject).Obstacles!.SequenceEqual(pedestrian.Obstacles!), "지장시설 프로젝트 저장·재열기");
                var fractionalObstacle = pedestrian with
                {
                    People = 2132, Obstacles = [new("실측", PedestrianObstacleSide.Unspecified, .237)],
                };
                PedestrianFiles.WriteOfficial(pedestrianFile, fractionalObstacle);
                var fractionalImported = PedestrianFiles.Read(pedestrianFile);
                Near(fractionalImported.Obstacles!.Single().Width, .237, 1e-12, "KHCS 내보내기 원본 방해폭원 정밀도");
                Check(PedestrianAnalysis.Calculate(fractionalImported).Los == "C" &&
                    PedestrianFiles.KhcsObstaclePrecisionNotice(fractionalImported)!.Contains("C → D"), "KHCS 재저장 정밀도에 의한 서비스수준 변경");
                PedestrianFiles.Write(localProject, fractionalImported);
                Check(PedestrianFiles.Read(localProject).Obstacles!.SequenceEqual(fractionalObstacle.Obstacles!), "자체 프로젝트 0.237m 보존");
                var exactWidth = fractionalObstacle with
                {
                    Width = 1.13, People = 588, Obstacles = [new("실측", PedestrianObstacleSide.Unspecified, .01)],
                };
                Check(PedestrianFiles.KhcsObstaclePrecisionNotice(exactWidth) is null &&
                    PedestrianAnalysis.Calculate(exactWidth).Los == "C", "식 13-8 유효폭 1.12m, 정확히 35인/분/m의 경계");
                Check(PedestrianAnalysis.Calculate(exactWidth with { People = 588.000001 }).Los == "D",
                    "실제로 기준 교통류율을 초과하면 다음 등급");
                foreach (var (narrowPedestrian, limit, grade, higherGrade) in new (PedestrianInput, double, string, string)[]
                {
                    (new() { Width = 1.2, Obstacles = [new("실측", PedestrianObstacleSide.Unspecified, 1.1)], People = 75 }, 50, "D", "E"),
                    (new() { Width = 4.1, Obstacles = [new("실측 1", PedestrianObstacleSide.Left, 2.1),
                        new("실측 2", PedestrianObstacleSide.Right, 1.9)], People = 50, PeakMinutes = 10 }, 50, "D", "E"),
                    (new() { Facility = PedestrianFacility.Stairway, Width = 1.2, Obstruction = 1.1, People = 45 }, 30, "C", "D"),
                })
                {
                    PedestrianFiles.Write(localProject, narrowPedestrian);
                    var reopenedNarrow = PedestrianFiles.Read(localProject);
                    var result = PedestrianAnalysis.Calculate(reopenedNarrow);
                    Near(result.EffectiveWidth, .1, 1e-15, "차감 후 유효폭 0.1m");
                    Near(result.Flow, limit, 1e-12, "유효폭 경계의 보행교통류율");
                    Check(result.Los == grade && PedestrianAnalysis.Calculate(reopenedNarrow with { People = narrowPedestrian.People - .000001 }).Los == grade &&
                        PedestrianAnalysis.Calculate(reopenedNarrow with { People = narrowPedestrian.People + .000001 }).Los == higherGrade,
                        "유효폭 차감 뒤 표 13-1·13-2의 LOS 경계와 전후 판정");
                }
                var shortPeakWalkway = new PedestrianInput { Width = 2, PeakMinutes = 5, People = 350, WalkingSpeed = 70 };
                var shortPeakStairs = new PedestrianInput
                    { Facility = PedestrianFacility.Stairway, Direct = true, Width = 2, PeakMinutes = 10, People = 420 };
                foreach (var (survey, expectedFlow, equivalentCount) in new[]
                {
                    (shortPeakWalkway, 35d, 1050d), (shortPeakStairs, 21d, 630d),
                })
                {
                    var result = PedestrianAnalysis.Calculate(survey);
                    Near(result.Flow, expectedFlow, 1e-10, "제13장 단시간 관측 보행교통류율");
                    Check(result.Los == (survey.Facility == PedestrianFacility.Walkway ? "C" : "B"), "제13장 단시간 관측 LOS 경계");
                    PedestrianFiles.Write(localProject, survey);
                    Check(PedestrianFiles.Read(localProject) == survey, "제13장 관측 시간·원본 인원 보존");
                    PedestrianFiles.WriteOfficial(pedestrianFile, survey);
                    var exchanged = PedestrianFiles.Read(pedestrianFile);
                    Check(exchanged is { PeakMinutes: 15 } && exchanged.People == equivalentCount &&
                        PedestrianAnalysis.Calculate(exchanged) == result, "제13장 KHCS 15분 환산 파일 재계산");
                }
                var oddTenMinuteCount = shortPeakWalkway with { People = 701, PeakMinutes = 10 };
                Check(PedestrianAnalysis.Calculate(oddTenMinuteCount).Los == "D", "제13장 홀수 관측 인원 계산");
                try
                {
                    PedestrianFiles.WriteOfficial(pedestrianFile, oddTenMinuteCount);
                    throw new InvalidOperationException("제13장 베타에서 소수 보행량이 누락되는 파일을 내보낼 수 없음");
                }
                catch (InvalidDataException error) { Check(error.Message.Contains("정수"), "제13장 KHCS 환산 인원 정수 제약 안내"); }
                foreach (var invalidCount in new[]
                {
                    PedestrianExamples.Load(3) with { People = 30.25 }, PedestrianExamples.Load(6) with { People = 61.25 },
                    PedestrianExamples.Load(4) with { People = 1575.01 }, PedestrianExamples.Load(5) with { People = 2580.25 },
                })
                {
                    PedestrianFiles.Write(localProject, invalidCount);
                    Check(PedestrianFiles.Read(localProject) == invalidCount, "제13장 자체 파일에 소수 인원 보존");
                    var existing = File.ReadAllBytes(pedestrianFile);
                    try
                    {
                        PedestrianFiles.WriteOfficial(pedestrianFile, invalidCount);
                        throw new InvalidOperationException("제13장 KHCS 정수 입력란의 소수 인원 손실 차단");
                    }
                    catch (InvalidDataException error) { Check(error.Message.Contains("정수"), "제13장 KHCS 인원 정수 제약 안내"); }
                    Check(File.ReadAllBytes(pedestrianFile).SequenceEqual(existing), "제13장 거부 시 기존 KHCS 파일 보존");
                }
                foreach (var (sample, key, value, field) in new[]
                {
                    (PedestrianExamples.Load(4), "V15est", 2147483648d, "2147483648"),
                    (PedestrianExamples.Load(6), "N", 1e17, "100000000000000000"),
                    (PedestrianExamples.Load(4) with { Direct = true }, "VDirect", 105.01, "105.01"),
                    (PedestrianExamples.Load(5) with { Direct = true }, "VDirect", 1e17, "100000000000000000"),
                    (PedestrianExamples.Load(4) with { Direct = true }, "VDirect", 1e-8, "0.00000001"),
                })
                {
                    PedestrianFiles.WriteOfficial(pedestrianFile, sample with { People = value });
                    Check(File.ReadLines(pedestrianFile).Contains($"IN.{key}={field}") && PedestrianFiles.Read(pedestrianFile).People == value,
                        "제13장 KHCS 인원 및 분당 보행량의 유효 숫자 표기");
                }
                var designWidth = PedestrianExamples.Load(4) with { Direct = true };
                foreach (var (rate, expectedWidth) in new[] { (1e-8, .1), (104.999999999, 3d), (105d, 3d), (105.000000001, 3.1) })
                    Near(PedestrianAnalysis.Calculate(designWidth with { People = rate }).RequiredWidth, expectedWidth, 1e-12,
                        "제13장 보도 설계 최소폭의 0.1m 올림 경계");
                var designArea = PedestrianExamples.Load(6);
                Near(PedestrianAnalysis.Calculate(designArea with { People = 5 }).RecommendedArea, 2.4, 1e-12,
                    "제13장 대기공간 0.1㎡의 정확한 경계");
                Near(PedestrianAnalysis.Calculate(designArea with { People = 5.000000001 }).RecommendedArea, 2.5, 1e-12,
                    "제13장 양의 면적 초과분을 다음 0.1㎡로 올림");
                for (var i = 1; i <= 6; i++)
                {
                    PedestrianFiles.WriteOfficial(pedestrianFile, PedestrianExamples.Load(i));
                    Check(PedestrianAnalysis.Calculate(PedestrianFiles.Read(pedestrianFile)) == pedestrianCases![i - 1],
                        $"보행자시설 KHCS 내보내기·다시 열기 예제 {i}");
                }
                PedestrianFiles.WriteOfficial(pedestrianFile, pedestrian);
            }
            if (selected is null or "bicycle")
            {
                var bicycleFile = Path.Combine(formatFolder.FullName, "bicycle-crosswalk.khcs");
                for (var i = 1; i <= 6; i++)
                {
                    var example = BicycleExamples.Load(i);
                    BicycleFiles.WriteOfficial(bicycleFile, example);
                    var reopenedResult = BicycleAnalysis.Calculate(BicycleFiles.Read(bicycleFile));
                    var expectedResult = BicycleAnalysis.Calculate(example);
                    Check(reopenedResult.Los == expectedResult.Los && reopenedResult.Speed == expectedResult.Speed &&
                        reopenedResult.TravelTime == expectedResult.TravelTime &&
                        (reopenedResult.Signals ?? []).SequenceEqual(expectedResult.Signals ?? []), $"자전거도로 KHCS 내보내기·다시 열기 예제 {i}");
                }
                File.WriteAllLines(bicycleFile, ["2026KHCS-BIKE|v2", "Mode=3", "FacilityName=도시가로", "SegmentName=동쪽 구간",
                    "Manager=김조사", "SurveyDate=2026-11-27", "TimePeriod=2", "BikeType=1", "InstallType=1", "Direction=0",
                    "U_Width=2", "U_Vol1=200", "U_Vol2=0", "ISX0=횡단보도신호 이용|25|100|15|||", "SEG0=250|14", "SEG1=300|14"], new UTF8Encoding(true));
                var bicycle = BicycleFiles.Read(bicycleFile);
                Check(bicycle.Signals.Single().Pedestrian && bicycle.Segments.Select(s => s.Length).SequenceEqual([.25, .3]),
                    "KHCS 자전거도시가로 횡단보도 신호와 이전 형식 구간길이 단위");
                var bicycleProject = Path.ChangeExtension(bicycleFile, "khcm26");
                BicycleFiles.Write(bicycleProject, bicycle);
                var reopenedBicycle = BicycleFiles.Read(bicycleProject);
                Check(reopenedBicycle is { SegmentName: "동쪽 구간", Manager: "김조사", SurveyDate: "2026-11-27",
                    TimePeriod: 2, BikeType: 1, InstallType: 1, TwoWay: false }, "자전거도로 기본 정보 저장·재열기");
                BicycleFiles.WriteOfficial(bicycleFile, reopenedBicycle);
                Check(BicycleFiles.Read(bicycleFile).Signals.Single().Pedestrian, "내보낸 도시가로 파일의 횡단보도 신호");
                var urbanBicycle = BicycleAnalysis.Calculate(BicycleFiles.Read(bicycleFile));
                Near(urbanBicycle.Speed, 11.242484951703696, 1e-9, "제14장 횡단보도 교환 파일 베타 평균통행속도");
                Check(urbanBicycle.Los == "B", "제14장 횡단보도 교환 파일 베타 서비스수준");
                if (args.Length == 1)
                {
                    File.Copy(Path.Combine(formatFolder.FullName, "arterial-endpoints.khcs"), Path.Combine(args[0], "arterial-endpoints.khcs"), true);
                    File.Copy(Path.Combine(formatFolder.FullName, "pedestrian-obstacles.khcs"), Path.Combine(args[0], "pedestrian-obstacles.khcs"), true);
                    File.Copy(bicycleFile, Path.Combine(args[0], Path.GetFileName(bicycleFile)), true);
                }
            }
        }
        finally { formatFolder.Delete(true); }
        Console.WriteLine("제13·14장 KHCS 형식 왕복 · 지장시설 개별 정보 · 자전거 기본 정보·횡단보도 신호·길이 단위");
    }
}
