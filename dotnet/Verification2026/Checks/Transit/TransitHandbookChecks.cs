using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunTransitHandbookChecks(string[] args)
    {
        FacilityTableChecks.Run(new TransitTable(), new TransitStopTable());
        RunTransitCardChecks();
        TransitChecks.Verify(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Transit"));
        var busInput = TransitExamples.Load();
        var busResult = TransitAnalysis.Calculate(busInput);
        Check(busResult.Stops.Count == 15 && busResult.TargetStop == 10 && busResult.Load.Persons == 63 && busResult.Load.Los == "F",
            "제15장 예제 1·2 정류장별 승하차와 최대부하");
        Near(busResult.Stops[0].Dwell, 19.7, 1e-9, "제15장 첫 정류장 정차시간");
        Near(busResult.EffectiveHeadway, 20 / 6d, 1e-9, "제15장 예제 3 배차간격");
        Near(busResult.Hours, 17 + 50 / 60d, 1e-9, "제15장 예제 3 운행시간");
        Check(busResult.HeadwayLos == "B" && busResult.HoursLos == "C", "제15장 예제 3 배차·운행 서비스수준");
        Near(busResult.Dwell, 46.4, 1e-9, "제15장 예제 4 부록 A 정차시간");
        Near(busResult.BerthCapacity, .55 * 3600 * .91 / (16 + 46.4 * .55), 1e-9, "제15장 식 15-2");
        Check(busResult.Berths == 4 && busResult.Efficiency == 2.55, "제15장 예제 5 정차면 수·이용효율");
        Near(busResult.PersonCapacity, busResult.BerthCapacity!.Value * 2.55 * 55, 1e-8, "제15장 예제 6 사람용량");
        Near(busResult.Stops[6].Dwell, 63.76, 1e-9, "제15장 예제 1 7번 정류장 승차요율 및 베타 대조");
        Near(busResult.Stops[9].Dwell, 72.44, 1e-9, "제15장 예제 1 10번 정류장 승차요율 및 베타 대조");
        Near(busResult.Stops[11].Dwell, 25.5, 1e-9, "제15장 예제 1 12번 정류장 하차시간 및 베타 대조");
        var peakTransit = new TransitInput
        {
            DwellMode = TransitDwell.PeakAverage, PeakBoarding = 10, PeakAlighting = 5,
            Seats = 31, Onboard = 32, GreenRatio = 0, PassengersPerBus = 55,
        };
        var noGreenTransit = TransitAnalysis.Calculate(peakTransit);
        Near(noGreenTransit.Dwell, 36.4, 1e-9, "정류장 없는 직접 최대부하에 대한 베타의 첨두 자동 입석 판정");
        Check(noGreenTransit.Notices.Any(note => note.Contains("첨두 입석 자동 판정")), "정류장 자료 없는 첨두 입석 안내");
        Check(noGreenTransit is { BerthCapacity: 0, StopCapacity: 0, PersonCapacity: 0 } &&
            noGreenTransit.Notices.Any(note => note.Contains("유효녹색시간이 0")), "식 15-2·15-4·15-6 유효녹색 0 경계");
        Near(TransitAnalysis.Calculate(peakTransit with { Onboard = 31 }).Dwell, 36.4, 1e-9, "좌석 수와 탑승인원이 같을 때의 첨두 자동 판정");
        Near(TransitAnalysis.Calculate(peakTransit with { Standees = TransitStandee.Absent }).Dwell, 36.4, 1e-9, "첨두 입석 없음 직접 입력 우선");
        Near(TransitAnalysis.Calculate(peakTransit with { Onboard = 0, Standees = TransitStandee.Present }).Dwell, 46.4, 1e-9,
            "첨두 입석 있음 직접 입력 우선");
        Check(TransitAnalysis.Calculate(peakTransit with { Interrupted = false }).BerthCapacity > 0, "연속류에서 신호 녹색비 미적용");
        var noPassengers = TransitAnalysis.Calculate(peakTransit with
        {
            Bus = TransitBus.Seated, DwellMode = TransitDwell.FromStops, Onboard = 0,
            Stops = [new("무수요", 0, 0)], GreenRatio = 1,
        });
        Check(noPassengers.Load is { Persons: 0, PersonsPerSeat: null, AreaPerPerson: null, Los: null } &&
            noPassengers.Stops[0].Dwell == peakTransit.DoorTime, "좌석형 무수요 부하 및 문 개폐시간");
        var emptyPeak = TransitAnalysis.Calculate(peakTransit with { PeakBoarding = 0, PeakAlighting = 0, GreenRatio = 1 });
        Near(emptyPeak.Dwell, peakTransit.DoorTime, 1e-9, "첨두 평균에서 승하차가 없을 때");
        var emptyObserved = TransitAnalysis.Calculate(peakTransit with { DwellMode = TransitDwell.Observed, ObservedDwell = 0, Onboard = 0, GreenRatio = 1 });
        Check(emptyObserved.Dwell == 0 && emptyObserved.BerthCapacity > 0, "정차시간 관측값 0과 양의 소거시간");
        var maximumTransit = TransitAnalysis.Calculate(peakTransit with
        {
            PeakBoarding = int.MaxValue, PeakAlighting = int.MaxValue, GreenRatio = 1, Berths = int.MaxValue,
            Stops = Enumerable.Range(1, 60).Select(i => new TransitStop(i.ToString(),
                i % 2 == 1 ? int.MaxValue : 0, i % 2 == 0 ? int.MaxValue : 0)).ToArray(),
        });
        Check(maximumTransit is { Efficiency: 2.65, Load.Persons: int.MaxValue, Stops.Count: 60 } &&
            double.IsFinite(maximumTransit.Dwell) && maximumTransit.StopCapacity > 0, "60개 정류장·Int32 인원 경계 및 표 15-10 효율");
        try
        {
            TransitAnalysis.Calculate(peakTransit with { Stops = [new("앞", int.MaxValue, 0), new("뒤", 1, 0)] });
            throw new Exception("정류장 승차 합계 범위 초과를 허용함");
        }
        catch (InvalidDataException error) { Check(error.Message.Contains("탑승 인원 합계"), "정류장 탑승 인원 범위 초과 안내"); }

        var transitExchangeFolder = Directory.CreateTempSubdirectory("khcm26-transit-");
        try
        {
            var exchange = Path.Combine(transitExchangeFolder.FullName, "transit-export.khcs");
            var custom = new TransitInput
            {
                Name = "검증 노선", Bus = TransitBus.Circular, Metro = false, Interrupted = false,
                Seats = 24, Area = 16.05, StandingArea = 3.65, FirstBus = "22:30", LastBus = "01:15",
                Headway = 10, DwellMode = TransitDwell.Observed, ObservedDwell = 38, TargetStop = 3,
                BusBay = true, Berths = 2, PassengersPerBus = 30,
                Stops = [new("학교, 정문", 4, 0) { AlightingBlank = true }, new("자료 미입력", 0, 0, Included: false),
                    new("구청", 1, 2)],
            };
            TransitFiles.WriteOfficial(exchange, custom);
            Check(TransitFiles.IsTransit(exchange) && File.ReadLines(exchange).Contains("DwellMode=D"), "대중교통 KHCS 분석 종류와 직접 정차시간");
            var imported = TransitFiles.Read(exchange);
            var local = Path.ChangeExtension(exchange, ".khca26");
            TransitFiles.Write(local, imported);
            var reopened = TransitFiles.Read(local);
            Check(reopened with { Stops = custom.Stops } == custom && reopened.Stops.SequenceEqual(custom.Stops),
                "대중교통 파일 왕복에서 입석 면적, 대상 정류장, 정류장별 미입력 보존");
            var customResult = TransitAnalysis.Calculate(reopened);
            Check(customResult.Stops.Select(s => s.Number).SequenceEqual([1, 3]) && customResult.TargetStop == 3 &&
                customResult.HeadwayLos == "A", "빈 정류장 번호와 중소도시 10분 경계");
            Near(customResult.Hours, 2.75, 1e-9, "대중교통 자정을 넘는 운행시간");
            Near(customResult.BerthCapacity, 3600 * .81 / (16.5 + 38), 1e-9, "제15장 식 15-1 연속류 정차면 용량");
            Near(customResult.PersonCapacity, 3600 * .81 * 1.75 * 30 / (16.5 + 38), 1e-9, "제15장 식 15-5 연속류 사람용량");
            Check(TransitAnalysis.Calculate(reopened with { Headway = 10.01 }).HeadwayLos == "B", "중소도시 10분 초과 경계");
            Check(TransitAnalysis.Calculate(reopened with { LastBus = "", FirstBus = "", OperatingHours = 20 }).HoursLos == "B" &&
                TransitAnalysis.Calculate(reopened with { LastBus = "", FirstBus = "", OperatingHours = 20.01 }).HoursLos == "A",
                "제15장 표 15-6 운행시간 20시간 경계");
            var seatVehicle = TransitAnalysis.StandardVehicle(TransitBus.Seated);
            var seated = custom with
            {
                Bus = TransitBus.Seated, Seats = seatVehicle.Seats, Area = seatVehicle.Area, StandingArea = seatVehicle.StandingArea,
                DoorTime = seatVehicle.DoorTime, DwellMode = TransitDwell.FromStops, TargetStop = 1,
                FirstBus = "", LastBus = "", OperatingHours = 14, QueuePercentage = 30, Berths = 1,
                Stops = [new("출발", 24, 0), new("도착", 0, 24)],
            };
            var seatResult = TransitAnalysis.Calculate(seated);
            Check(seatResult.Load.Persons == 24 && seatResult.Load.Los == "B" && seatResult.HoursLos == "E",
                "제15장 좌석형·정류장 자료 산정 베타 서비스수준");
            Near(seatResult.Dwell, 83.36, 1e-9, "제15장 좌석형 정류장 자료 산정 베타 정차시간");
            Near(seatResult.Clearance, 16, 1e-9, "제15장 표 15-8 좌석형 버스베이 소거시간");
            Near(seatResult.BerthCapacity, 3600 * .91 / (16 + 83.36), 1e-9, "제15장 좌석형 연속류 식 15-1");
            if (args.Length == 1)
            {
                File.Copy(exchange, Path.Combine(args[0], Path.GetFileName(exchange)), overwrite: true);
                TransitFiles.WriteOfficial(Path.Combine(args[0], "transit-manual-export.khcs"), busInput);
            }
        }
        finally { transitExchangeFolder.Delete(true); }
        if (args.Length == 1)
        {
            var file = Path.Combine(args[0], "transit-example.khca26");
            TransitFiles.Write(file, busInput);
            Check(TransitFiles.IsTransit(file), "제15장 프로젝트 형식");
            Near(TransitAnalysis.Calculate(TransitFiles.Read(file)).PersonCapacity, busResult.PersonCapacity!.Value, 1e-9, "제15장 저장 및 재열기");
        }
        Console.WriteLine($"제15장 예제 1~6 · 최대부하 {busResult.Load.Persons}인 · 정차 {busResult.Dwell:F2}초 · 정류장 {busResult.StopCapacity:F4}대/시");
    }
}
