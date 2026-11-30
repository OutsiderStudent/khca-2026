using System.Globalization;
using Khcm.Edition2026;

internal static class SignalSeparatedOverlapChecks
{
    public static void Verify(string folder)
    {
        var records = File.ReadLines(Path.Combine(folder, "beta.csv")).Skip(1).Select(line => line.Split(',')).ToArray();
        var temp = Directory.CreateTempSubdirectory("khca-separated-overlap-");
        try
        {
            foreach (var file in new[] { "five.khcs", "six.khcs" })
            {
                var input = SignalFiles.Read(Path.Combine(folder, file));
                var geometry = input.FiveLegGeometry!;
                var six = geometry.Legs.Count == 6;
                var approach = input.Approaches[0];
                SignalVolume Demand(string kind) => geometry.Movements.Where(move => move.From == 1 && move.Kind == kind && move.Active)
                    .Aggregate(new SignalVolume(), (sum, move) => new(sum.Cars + move.Cars, sum.Heavy + move.Heavy));
                var withDemand = input with
                {
                    Approaches = [approach with { BranchDemand = new(Demand("TL"), Demand("TR")) }, .. input.Approaches.Skip(1)],
                };
                var guides = geometry.GuideMovements(withDemand).Where(move => move.From == 1 && move.Kind is "T" or "TL" or "TR")
                    .Select(move => new SignalGuidePath(move, 1, [])).ToArray();
                var manual = withDemand with { FiveLegGeometry = geometry with { GuidePaths = guides } };
                var project = Path.Combine(temp.FullName, "separated.khcm26");
                SignalFiles.Write(project, manual);
                var reopened = SignalFiles.Read(project);
                if (!reopened.FiveLegGeometry!.GuidePaths!.Select(path => path.Movement).SequenceEqual(guides.Select(path => path.Movement)) ||
                    reopened.Approaches[0].BranchDemand != withDemand.Approaches[0].BranchDemand)
                    throw new Exception($"{file}: the lane guides and directional demand must survive a KHCA project round trip.");
                var manualResult = SignalAnalysis.Calculate(reopened);
                CheckGroup(SignalThroughRoutes.Main, six ? 3 : 2, 29.7, approach.Through.Equivalent(approach.Phf));
                if (six) CheckGroup(SignalThroughRoutes.Left, 2, 17.7, 59);
                CheckGroup(SignalThroughRoutes.Right, six ? 4 : 3, six ? 17.7 : 11.7, six ? 75 : 55);

                var sharedMarks = six
                    ? new SignalFileBranch[] { new(1, 2, true, true), new(1, 4, false, true) }
                    : [new(1, 2, false, true, Main: true)];
                try
                {
                    _ = SignalAnalysis.Calculate(withDemand with { FiveLegGeometry = geometry with { Branches = sharedMarks } });
                    throw new Exception($"{file}: distinct overlapping greens on one lane need a different procedure.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("접근로 1번의 2차로") &&
                    error.Message.Contains("서로 다른 유효녹색이 겹칩니다") && error.Message.Contains("직진(우)"))
                {
                }

                var exchange = Path.Combine(temp.FullName, file);
                SignalFiles.WriteOfficial(exchange, withDemand);
                var exchanged = SignalFiles.Read(exchange);
                if (!exchanged.FiveLegGeometry!.Branches.SequenceEqual(geometry.Branches) ||
                    exchanged.Stages[0].ThroughLeftWindow != input.Stages[0].ThroughLeftWindow ||
                    exchanged.Stages[0].ThroughRightWindow != input.Stages[0].ThroughRightWindow ||
                    exchanged.Approaches[0].BranchDemand is not null)
                    throw new Exception($"{file}: the KHCS copy must preserve markings and independent greens with archived OD demand.");
                var betaSaved = SignalFiles.Read(Path.Combine(folder, "beta", file));
                if (!betaSaved.FiveLegGeometry!.Branches.SequenceEqual(geometry.Branches) ||
                    betaSaved.Stages[0].ThroughLeftWindow is not null || betaSaved.Stages[0].ThroughRightWindow is not null)
                    throw new Exception($"{file}: the beta re-save must retain lane markings and reproduce the recorded loss of the subphase windows.");
                foreach (var plan in new[] { input, exchanged, betaSaved })
                {
                    CheckBeta(SignalAnalysis.CalculateKhcsBetaComparison(plan), "open");
                    CheckBeta(SignalAnalysis.CalculateKhcsRecordedBranchComparison(plan), "recorded");
                }

                void CheckGroup(SignalThroughRoutes route, int lane, double green, double demand)
                {
                    var result = manualResult.Approaches[0].Groups.Single(group => group.ThroughRoutes == route);
                    var saturation = 2200 * Math.Min(1, 1 - .35 * (3 - approach.Lanes[lane - 1].Width));
                    if (!result.Lanes.SequenceEqual(new[] { lane }))
                        throw new Exception($"{file}: {route} must use lane {lane}.");
                    Near(result.Green, green, file + " manual green");
                    Near(result.Capacity, saturation * green / manualResult.Cycle, file + " manual capacity");
                    Near(result.Demand, demand, file + " manual demand");
                }

                void CheckBeta(SignalResult result, string mode)
                {
                    var expected = records.Where(row => row[0] == file && row[1] == mode).ToArray();
                    var actual = result.ImportedMovementResults!;
                    if (actual.Count != expected.Length || result.Los != expected[0][9])
                        throw new Exception($"{file} {mode}: beta result rows or service level differ.");
                    Near(result.Cycle, Number(expected[0][7]), file + " beta cycle");
                    Near(result.Delay, Number(expected[0][8]), file + " beta junction delay");
                    Near(result.Approaches.Sum(item => item.Demand), Number(expected[0][10]), file + " beta junction demand");
                    foreach (var row in expected)
                    {
                        var movement = actual.Single(item => item.ApproachId == int.Parse(row[2], CultureInfo.InvariantCulture) && item.Code == row[3]);
                        Near(movement.Demand, Number(row[4]), file + " beta movement demand");
                        Near(movement.Capacity, Number(row[5]), file + " beta movement capacity");
                        Near(movement.Delay, Number(row[6]), file + " beta movement delay");
                    }
                }
            }
        }
        finally { temp.Delete(true); }
        Console.WriteLine("제8장 5·6지 중첩 녹색의 방향별 전용차로 · 편람 수계산, 차로 유도선 왕복 및 KHCS 이동류 81행 대조");
    }

    private static double Number(string cell) => double.Parse(cell, CultureInfo.InvariantCulture);

    private static void Near(double? actual, double expected, string label)
    {
        if (actual is not double value || !double.IsFinite(value) || Math.Abs(value - expected) > 1e-9)
            throw new Exception($"{label}: expected {expected:R}, received {actual:R}.");
    }
}
