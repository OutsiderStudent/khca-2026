using Khcm.Edition2026;

internal static class SignalVehicleClassChecks
{
    public static void Verify()
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");
        var folder = Directory.CreateTempSubdirectory("khcm26-signal-vehicles-");
        try
        {
            foreach (var (file, expectedDelay, fractionalDelay, roundedDelay) in new[]
            {
                (Path.Combine(fixtures, "Cardinal", "four-separate.khcs"), 56.571914759179954, 56.581695822148554, 56.582088106738645),
                (Path.Combine(fixtures, "FiveLeg", "six.khcs"), 70.07039816743071, 70.073445606537959, 70.073568144449709),
            })
            {
                var baseline = SignalFiles.Read(file);
                var first = baseline.Approaches[0];
                static SignalVolume Split(SignalVolume volume) => volume with { Heavy = volume.Heavy - 2, Buses = 2 };
                var mixed = baseline with { Approaches = [first with { Left = Split(first.Left), Through = Split(first.Through) },
                    .. baseline.Approaches.Skip(1)] };
                var local = Path.Combine(folder.FullName, "vehicle-classes.khcm26");
                SignalFiles.Write(local, mixed);
                var native = SignalFiles.Read(local);
                var exchange = Path.ChangeExtension(local, "khcs");
                SignalFiles.WriteOfficial(exchange, native);
                var reopened = SignalFiles.Read(exchange);
                foreach (var project in new[] { native, reopened })
                {
                    var recorded = project.Approaches.Single(a => a.Direction == first.Direction);
                    if (recorded.Left != mixed.Approaches[0].Left || recorded.Through != mixed.Approaches[0].Through)
                        throw new InvalidOperationException("제8장 자체·KHCS 교환 파일의 화물차·버스 대수 보존");
                    var result = SignalAnalysis.Calculate(project);
                    if (result.Volume != SignalAnalysis.Calculate(baseline).Volume || result.Delay is not double delay ||
                        Math.Abs(delay - expectedDelay) > 1e-8)
                        throw new InvalidOperationException("제8장 화물차·버스의 편람 환산 및 베타 접근지체 대조");
                }
                foreach (var (increment, delay) in new[] { (.125, fractionalDelay), (.13, roundedDelay) })
                {
                    var approach = mixed.Approaches[0];
                    var left = new SignalVolume(approach.Left.Cars + increment, approach.Left.Heavy + increment, approach.Left.Buses + increment);
                    var fractional = mixed with { Approaches = [approach with { Left = left }, .. mixed.Approaches.Skip(1)] };
                    SignalFiles.Write(local, fractional);
                    SignalFiles.WriteOfficial(exchange, SignalFiles.Read(local));
                    var reopenedFractional = SignalFiles.Read(exchange);
                    var result = SignalAnalysis.Calculate(reopenedFractional);
                    if (reopenedFractional.Approaches[0].Left != left ||
                        SignalFiles.KhcsRoundsTrafficVolume(reopenedFractional) != (increment == .125) ||
                        Math.Abs(result.Volume - SignalAnalysis.Calculate(baseline).Volume - 3 * increment) > 1e-8 ||
                        result.Delay is not double actual || Math.Abs(actual - delay) > 1e-8)
                        throw new InvalidOperationException("제8장 소수 교통량과 베타 재저장 정밀도");
                }
            }
            var shared = SignalExamples.LaneAllocation();
            var sharedApproach = shared.Approaches.Single();
            var edited = shared with { Approaches = [sharedApproach with { Through = sharedApproach.Through with
                { Cars = sharedApproach.Through.Cars + .125 } }] };
            if (Math.Abs(SignalAnalysis.Calculate(edited).Volume - SignalAnalysis.Calculate(shared).Volume - .125) > 1e-8)
                throw new InvalidOperationException("제8장 공용차로 배분 후 소수 교통량 보존");
            var busesOnly = new SignalVolume(Buses: 10);
            if (busesOnly.Total != 10 || busesOnly.Equivalent(.9) != 20 || busesOnly.IsEmpty())
                throw new InvalidOperationException("제8장 버스 단독 이동류의 실교통량과 승용차환산 교통량");
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제8장 차종별 교통량 · 4·6지 자체/KHCS 파일 대수 및 베타 분석 결과 대조");
    }
}
