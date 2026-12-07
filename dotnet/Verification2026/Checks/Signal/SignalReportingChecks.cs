using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalReporting()
    {
        var reportFixtureRoot = Path.Combine(AppContext.BaseDirectory, "Fixtures");
        var reportFivePath = Path.Combine(reportFixtureRoot, "FiveLeg", "ArrivalEndpoints", "five-unset.khcs");
        var reportFive = SignalFiles.ReadForAnalysis(reportFivePath);
        var reportFiveResult = SignalAnalysis.Calculate(reportFive);
        Near(reportFiveResult.Approaches.Sum(approach => approach.Demand), 2966, 1e-9, "분석지 5지 공통 녹색 기종점 수요");
        Near(reportFiveResult.Approaches.Single(approach => approach.Direction == SignalDirection.Southbound)
            .Groups.Single(group => group.Turns == SignalTurn.Through).Demand, 588, 1e-9, "별도 녹색의 분기를 주 직진에 합산하지 않음");
        Near(SignalAnalysis.Calculate(SignalFiles.Read(reportFivePath)).Approaches.Sum(approach => approach.Demand),
            2539, 1e-9, "기존 5지 파일의 집계 수요 보존");

        var reportFolder = Directory.CreateTempSubdirectory("khcm26-report-");
        try
        {
            var project = Path.Combine(reportFolder.FullName, "report.khcm26");
            SignalFiles.Write(project, reportFive);
            Near(SignalAnalysis.Calculate(SignalFiles.Read(project)).Delay, reportFiveResult.Delay!.Value, 1e-9, "분기 수요 저장 후 분석");
            var reportThree = SignalFiles.Read(Path.Combine(reportFixtureRoot, "Cardinal", "three-separate.khcs"));
            var withoutCrossing = reportThree with
            {
                CrossRoadA = "검증대로",
                CrossRoadB = "교차로길",
                Approaches = reportThree.Approaches.Select(approach => approach.Direction != SignalDirection.Eastbound ? approach : approach with
                {
                    CrosswalkMetres = 0,
                    RightTiming = new SignalRightTiming(0, 0) { NoPedestrianConflict = true },
                }).ToArray(),
            };
            var right = SignalAnalysis.Calculate(withoutCrossing).Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound)
                .Groups.Single(group => group.RightTurn is not null).RightTurn!;
            Near(right.Movements.Where(move => move.Name.Contains("적색", StringComparison.Ordinal)).Sum(move => move.EffectiveGreen),
                withoutCrossing.Cycle - right.Movements.Single(move => move.Name == "녹색 우회전").EffectiveGreen,
                1e-9, "횡단보도가 없는 우회전 적색 구간");
            var queuedRightWithoutCrossing = withoutCrossing with
            {
                Approaches = withoutCrossing.Approaches.Select(approach => approach.Direction != SignalDirection.Eastbound ? approach : approach with
                {
                    Lanes = approach.Lanes.Select(lane => lane.Turns == SignalTurn.Right ? lane with { Queue = 7 } : lane).ToArray(),
                }).ToArray(),
            };
            SignalLaneGroup EastRight(SignalResult result) => result.Approaches.Single(a => a.Direction == SignalDirection.Eastbound)
                .Groups.Single(group => group.Turns == SignalTurn.Right);
            var bySignal = EastRight(SignalAnalysis.Calculate(queuedRightWithoutCrossing));
            var exchangeRight = EastRight(SignalAnalysis.CalculateKhcsBetaComparison(queuedRightWithoutCrossing));
            var moves = bySignal.RightTurn!.Movements;
            var green = moves[^1];
            var queueFraction = 7 / ((bySignal.Capacity - bySignal.Demand) * queuedRightWithoutCrossing.AnalysisPeriod);
            Near(bySignal.Delay, (1 - queueFraction) * bySignal.UniformDelay +
                queueFraction * (queuedRightWithoutCrossing.Cycle - green.EffectiveGreen) / 2 +
                bySignal.QueueDelay * green.Demand / bySignal.Demand, 1e-9,
                "보행녹색 차단 없는 전용 우회전의 RTOG 기준 초기대기 보정");
            Near(exchangeRight.Delay, 4.915793306939152, 1e-9, "기존 KHCS 베타 대조 지체 보존");
            Check(moves.Where(move => move.Demand > 0).All(move => move.AccessDelay.HasValue),
                "녹색·적색 우회전의 상세 접근지체 보존");
            var withoutPedestrianSignal = withoutCrossing with
            {
                Approaches = withoutCrossing.Approaches.Select(approach => approach.Direction == SignalDirection.Eastbound
                    ? approach with { CrosswalkMetres = 24, CrosswalkSignalized = false } : approach).ToArray(),
            };
            SignalFiles.Write(project, withoutPedestrianSignal);
            var savedUnsignalized = SignalFiles.Read(project);
            Check(savedUnsignalized.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound)
                is { CrosswalkMetres: 24, CrosswalkSignalized: false, RightTiming.NoPedestrianConflict: true },
                "무신호 횡단보도 길이와 토글 자체 파일 왕복");
            Near(EastRight(SignalAnalysis.Calculate(savedUnsignalized)).Delay,
                EastRight(SignalAnalysis.Calculate(withoutCrossing)).Delay, 1e-9, "3지 무신호 횡단보도는 보행녹색 차단 없이 분석");
            SignalFiles.Write(project, withoutCrossing);
            var exchange = Path.Combine(reportFolder.FullName, "report.khcs");
            SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
            var roundTrip = SignalFiles.Read(exchange);
            Check(roundTrip.CrossRoadA == withoutCrossing.CrossRoadA && roundTrip.CrossRoadB == withoutCrossing.CrossRoadB &&
                roundTrip.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound).RightTiming?.NoPedestrianConflict == true,
                "교차로도로명과 횡단보도 없는 우회전의 파일 왕복");
        }
        finally { reportFolder.Delete(true); }
        Console.WriteLine("신호교차로 분석지 · 5지 기종점 수요와 3지 횡단보도 없는 우회전·교차로도로명 왕복");
    }
}
