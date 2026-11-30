using System.Globalization;
using Khcm.Edition2026;

internal static class SignalPermissiveUTurnChecks
{
    public static void Verify()
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal");
        var folder = Directory.CreateTempSubdirectory("khca-permissive-uturn-");
        try
        {
            foreach (var row in File.ReadLines(Path.Combine(fixtures, "permissive-uturn-beta.csv")).Skip(1))
            {
                var fields = row.Split(',');
                var file = fields[0];
                var input = SignalFiles.Read(Path.Combine(fixtures, file));
                var own = Path.Combine(folder.FullName, "input.khcm26");
                var official = Path.ChangeExtension(own, "khcs");
                SignalFiles.Write(own, input);
                SignalFiles.WriteOfficial(official, input);
                foreach (var plan in new[] { input, SignalFiles.Read(own), SignalFiles.Read(official) })
                {
                    var source = Approach(plan, SignalDirection.Westbound);
                    if (!source.PermissiveLeft || source.DedicatedUTurnSignal || source.UTurnTiming is not null ||
                        source.Lanes[0].Turns != SignalTurn.UTurn || source.Lanes[0].Queue != Approach(input, source.Direction).Lanes[0].Queue)
                        throw new Exception($"{file}: the permitted U-turn lane, signal, and queue must survive file exchange.");

                    var manualResult = SignalAnalysis.Calculate(plan);
                    var manual = UTurn(manualResult);
                    var opposite = Approach(plan, SignalDirection.Eastbound);
                    var conflicting = opposite.Through.Equivalent(opposite.Phf);
                    var discharge = 2200 * opposite.Lanes.Count;
                    var opposingQueueTime = conflicting * (100 - 26.7) / (discharge - conflicting);
                    var green = Math.Max(0, 27 - opposingQueueTime);
                    var criticalGap = opposite.Lanes.Count == 1 ? 4.2 : 4.9;
                    var gapRate = conflicting == 0 ? 2200 / 1.53 :
                        conflicting * Math.Exp(-conflicting * criticalGap / 3600) / (1 - Math.Exp(-conflicting * 2.5 / 3600));
                    var lane = source.Lanes[0];
                    var capacity = gapRate * Math.Min(1, 1 - .35 * (3 - lane.Width)) *
                        Math.Min(1, 1 - .012 * source.Grade) * green / 100;
                    Near(manual.Green, green, file + " manual green");
                    Near(manual.Capacity, capacity, file + " manual capacity");
                    Near(manual.Demand, source.UTurn.Equivalent(source.Phf), file + " manual demand");
                    if (capacity == 0)
                    {
                        if (!double.IsPositiveInfinity(manual.Delay) || manual.Los != "FF")
                            throw new Exception($"{file}: the manual analysis must report an unserved movement.");
                    }
                    else
                    {
                        var ratio = green / 100;
                        var uniform = 50 * Math.Pow(1 - ratio, 2) / (1 - Math.Min(1, manual.Demand / capacity) * ratio);
                        Near(manual.UniformDelay, uniform, file + " manual uniform delay");
                    }

                    var beta = SignalAnalysis.CalculateKhcsBetaComparison(plan);
                    Near(beta.Cycle, Read(1), file + " beta cycle");
                    Near(beta.Delay, Read(2), file + " beta junction delay");
                    if (beta.Los != fields[3]) throw new Exception($"{file}: beta service level differs.");
                    Near(beta.Approaches.Sum(approach => approach.Demand), Read(4), file + " beta junction demand");
                    var group = UTurn(beta);
                    Near(group.Demand, Read(5), file + " beta U-turn demand");
                    Near(group.Capacity, Read(6), file + " beta capacity");
                    Near(group.Delay, Read(7), file + " beta control delay");
                    Near(group.Green, Read(8), file + " beta green");
                    Near(group.UniformDelay, Read(9), file + " beta uniform delay");
                    Near(group.IncrementalDelay, Read(10), file + " beta incremental delay");
                    Near(group.QueueDelay, Read(11), file + " beta initial queue delay");
                }
                double Read(int index) => double.Parse(fields[index], CultureInfo.InvariantCulture);
            }
            VerifyCombined(fixtures, folder.FullName);
            VerifyPedestrian(fixtures, folder.FullName);
            VerifyThreeWindows(fixtures, folder.FullName);
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제8장 비보호 유턴 전용차로 · 편람 검산, 파일 왕복 및 KHCS 베타 6건 대조");
        Console.WriteLine("제8장 보호·비보호 겸용 유턴 전용차로 · 편람 검산, 파일 왕복 및 KHCS 베타 6건 대조");
        Console.WriteLine("제8장 비보호·보행녹색 유턴 전용차로 · 편람 검산, 파일 왕복 및 KHCS 베타 6건 대조");
        Console.WriteLine("제8장 유턴 전용차로의 보호·비보호·보행녹색 · 편람 적용 범위, 파일 왕복 및 KHCS 베타 10건 대조");
    }

    private static void VerifyThreeWindows(string fixtures, string folder)
    {
        foreach (var row in File.ReadLines(Path.Combine(fixtures, "three-window-uturn-beta.csv")).Skip(1))
        {
            var fields = row.Split(',');
            var file = fields[0];
            var input = SignalFiles.Read(Path.Combine(fixtures, file));
            var own = Path.Combine(folder, "three-windows.khcm26");
            var official = Path.ChangeExtension(own, "khcs");
            SignalFiles.Write(own, input);
            SignalFiles.WriteOfficial(official, input);
            foreach (var plan in new[] { input, SignalFiles.Read(own), SignalFiles.Read(official) })
            {
                var west = Approach(plan, SignalDirection.Westbound);
                if (!west.CombinedLeft || west.Lanes[0].Turns != SignalTurn.UTurn ||
                    west.UTurnTiming is not { IncludesProtectedLeft: true } ||
                    west.UTurnTiming != Approach(input, west.Direction).UTurnTiming)
                    throw new Exception($"{file}: the three U-turn windows must survive file exchange.");

                try
                {
                    _ = SignalAnalysis.Calculate(plan);
                    throw new Exception($"{file}: the manual has no three-window aggregation formula.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("편람 부록 C에는 두 유턴 진입구간"))
                {
                }

                var beta = SignalAnalysis.CalculateKhcsBetaComparison(plan);
                Near(beta.Cycle, Read(1), file + " beta cycle");
                Near(beta.Delay, Read(2), file + " beta junction delay");
                if (beta.Los != fields[3]) throw new Exception($"{file}: beta service level differs.");
                Near(beta.Approaches.Sum(approach => approach.Demand), Read(4), file + " beta junction demand");
                var group = UTurn(beta);
                for (var index = 0; index < 3; index++)
                {
                    var movement = group.UTurnMovements![index];
                    var column = 5 + index * 7;
                    Near(movement.Demand, Read(column), file + " beta window demand");
                    Near(movement.Capacity, Read(column + 1), file + " beta window capacity");
                    Near(movement.ControlDelay, Read(column + 2), file + " beta window control delay");
                    Near(movement.EffectiveGreen, Read(column + 3), file + " beta window green");
                    Near(movement.UniformDelay, Read(column + 4), file + " beta window uniform delay");
                }
                Near(group.IncrementalDelay, Read(24), file + " beta lane-group incremental delay");
                Near(group.QueueDelay, Read(25), file + " beta lane-group initial queue delay");
            }
            double Read(int index) => double.Parse(fields[index], CultureInfo.InvariantCulture);
        }
    }

    private static void VerifyPedestrian(string fixtures, string folder)
    {
        foreach (var row in File.ReadLines(Path.Combine(fixtures, "permissive-ped-uturn-beta.csv")).Skip(1))
        {
            var fields = row.Split(',');
            var file = fields[0];
            var input = SignalFiles.Read(Path.Combine(fixtures, file));
            var own = Path.Combine(folder, "pedestrian.khcm26");
            var official = Path.ChangeExtension(own, "khcs");
            SignalFiles.Write(own, input);
            SignalFiles.WriteOfficial(official, input);
            foreach (var plan in new[] { input, SignalFiles.Read(own), SignalFiles.Read(official) })
            {
                var west = Approach(plan, SignalDirection.Westbound);
                var timing = west.UTurnTiming;
                if (!west.PermissiveLeft || west.Lanes[0].Turns != SignalTurn.UTurn ||
                    timing is not { IncludesProtectedLeft: true } || timing != Approach(input, west.Direction).UTurnTiming)
                    throw new Exception($"{file}: pedestrian and permissive windows must survive file exchange.");
                var lane = west.Lanes[0];
                var pedestrianCapacity = 2200 / 1.5 * Math.Min(1, 1 - .35 * (3 - lane.Width)) *
                    Math.Min(1, 1 - .012 * west.Grade) * (timing.PedestrianGreenDuration - .3) / 100;
                // Opposing geometry/queues in these files leave the same gap capacity in both modes.
                var permittedCapacity = Read(6);
                var demand = west.UTurn.Equivalent(west.Phf);
                var pedCycle = timing.PedestrianGreenStart + timing.PedestrianGreenDuration - 27;
                var permittedCycle = 100 - pedCycle;
                var pedestrianDemand = permittedCapacity == 0 ? demand :
                    pedestrianCapacity / pedCycle <= permittedCapacity / permittedCycle
                        ? Math.Min(pedestrianCapacity, demand * pedCycle / 100)
                        : demand - Math.Min(permittedCapacity, demand * permittedCycle / 100);
                var group = UTurn(SignalAnalysis.Calculate(plan));
                var manual = group.UTurnMovements!;
                Near(manual[0].Capacity, pedestrianCapacity, file + " manual pedestrian capacity");
                Near(manual[1].Capacity, permittedCapacity, file + " manual permitted capacity");
                Near(manual[0].Demand, pedestrianDemand, file + " manual pedestrian demand");
                Near(manual[1].Demand, demand - pedestrianDemand, file + " manual permitted demand");
                if (demand > 0)
                    Near(group.Delay, manual.Sum(window => window.Demand * window.ControlDelay.GetValueOrDefault()) / demand,
                        file + " manual weighted window delay");

                var beta = SignalAnalysis.CalculateKhcsBetaComparison(plan);
                Near(beta.Cycle, Read(1), file + " beta cycle");
                Near(beta.Delay, Read(2), file + " beta junction delay");
                if (beta.Los != fields[3]) throw new Exception($"{file}: beta service level differs.");
                Near(beta.Approaches.Sum(approach => approach.Demand), Read(4), file + " beta junction demand");
                var betaGroup = UTurn(beta);
                for (var index = 0; index < 2; index++)
                {
                    var movement = betaGroup.UTurnMovements![index];
                    var column = 5 + index * 7;
                    Near(movement.Demand, Read(column), file + " beta window demand");
                    Near(movement.Capacity, Read(column + 1), file + " beta window capacity");
                    Near(movement.ControlDelay, Read(column + 2), file + " beta window control delay");
                    Near(movement.EffectiveGreen, Read(column + 3), file + " beta window green");
                    Near(movement.UniformDelay, Read(column + 4), file + " beta window uniform delay");
                }
                Near(betaGroup.IncrementalDelay, Read(10), file + " beta incremental delay");
                Near(betaGroup.QueueDelay, Read(11), file + " beta initial queue delay");
            }
            double Read(int index) => double.Parse(fields[index], CultureInfo.InvariantCulture);
        }
    }

    private static void VerifyCombined(string fixtures, string folder)
    {
        foreach (var row in File.ReadLines(Path.Combine(fixtures, "combined-uturn-beta.csv")).Skip(1))
        {
            var fields = row.Split(',');
            var file = fields[0];
            var input = SignalFiles.Read(Path.Combine(fixtures, file));
            var own = Path.Combine(folder, "combined.khcm26");
            var official = Path.ChangeExtension(own, "khcs");
            SignalFiles.Write(own, input);
            SignalFiles.WriteOfficial(official, input);
            foreach (var plan in new[] { input, SignalFiles.Read(own), SignalFiles.Read(official) })
            {
                var west = Approach(plan, SignalDirection.Westbound);
                var east = Approach(plan, SignalDirection.Eastbound);
                if (!west.CombinedLeft || west.Lanes[0].Turns != SignalTurn.UTurn || west.UTurnTiming is not null)
                    throw new Exception($"{file}: both U-turn windows must survive file exchange.");
                var lane = west.Lanes[0];
                var combined = UTurn(SignalAnalysis.Calculate(plan));
                var actual = combined.UTurnMovements!;
                var eastThrough = east.Through.Equivalent(east.Phf);
                var opposingDischarge = 2200 * Math.Min(1, 1 - .012 * east.Grade) *
                    east.Lanes.Where(item => item.Turns == SignalTurn.Through).Sum(item => Math.Min(1, 1 - .35 * (3 - item.Width)));
                var eastQueue = east.Lanes.Where(item => item.Turns == SignalTurn.Through).Sum(item => item.Queue);
                var opposingClearance = eastThrough >= opposingDischarge ? double.PositiveInfinity :
                    (eastThrough * 73.3 + 3600 * eastQueue) / (opposingDischarge - eastThrough);
                var availableGreen = Math.Max(0, 27 - opposingClearance);
                var gapRate = eastThrough == 0 ? 2200 / 1.53 :
                    eastThrough * Math.Exp(-eastThrough * 4.2 / 3600) / (1 - Math.Exp(-eastThrough * 2.5 / 3600));
                var adjustment = Math.Min(1, 1 - .35 * (3 - lane.Width)) * Math.Min(1, 1 - .012 * west.Grade);
                var protectedCapacity = adjustment * 2200 / 1.5 * .167;
                var permittedCapacity = adjustment * gapRate * availableGreen / 100;
                var permittedCycle = plan.Stages[0].For(west.Direction).HasFlag(SignalTurn.Through) ? 78 : 28;
                var demand = west.UTurn.Equivalent(west.Phf);
                var permittedDemand = Math.Min(demand * permittedCycle / 100, permittedCapacity);
                Near(actual[0].Capacity, protectedCapacity, file + " manual protected capacity");
                Near(actual[0].Demand, demand - permittedDemand, file + " manual protected demand");
                Near(actual[1].EffectiveGreen, availableGreen, file + " manual permitted green");
                Near(actual[1].Capacity, permittedCapacity, file + " manual permitted capacity");
                Near(actual[1].Demand, permittedDemand, file + " manual permitted demand");
                Near(combined.Delay, actual.Sum(window => window.Demand * window.ControlDelay.GetValueOrDefault()) / demand,
                    file + " manual weighted window delay");

                var beta = SignalAnalysis.CalculateKhcsBetaComparison(plan);
                Near(beta.Cycle, Read(1), file + " beta cycle");
                Near(beta.Delay, Read(2), file + " beta junction delay");
                if (beta.Los != fields[3]) throw new Exception($"{file}: beta service level differs.");
                Near(beta.Approaches.Sum(approach => approach.Demand), Read(4), file + " beta junction demand");
                var group = UTurn(beta);
                for (var index = 0; index < 2; index++)
                {
                    var movement = group.UTurnMovements![index];
                    var column = 5 + index * 7;
                    Near(movement.Demand, Read(column), file + " beta window demand");
                    Near(movement.Capacity, Read(column + 1), file + " beta window capacity");
                    Near(movement.ControlDelay, Read(column + 2), file + " beta window control delay");
                    Near(movement.EffectiveGreen, Read(column + 3), file + " beta window green");
                    Near(movement.UniformDelay, Read(column + 4), file + " beta window uniform delay");
                    Near(group.IncrementalDelay, Read(column + 5), file + " beta incremental delay");
                    Near(group.QueueDelay, Read(column + 6), file + " beta initial queue delay");
                }
            }
            double Read(int index) => double.Parse(fields[index], CultureInfo.InvariantCulture);
        }
    }

    private static SignalApproach Approach(SignalInput input, SignalDirection direction) =>
        input.Approaches.Single(approach => approach.Direction == direction);

    private static SignalLaneGroup UTurn(SignalResult result) =>
        result.Approaches.Single(approach => approach.Direction == SignalDirection.Westbound)
            .Groups.Single(group => group.Turns == SignalTurn.UTurn);

    private static void Near(double? actual, double expected, string label)
    {
        if (actual is not double value || !double.IsFinite(value) || Math.Abs(value - expected) > 1e-9)
            throw new Exception($"{label}: expected {expected:R}, received {actual:R}.");
    }
}
