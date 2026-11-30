using System.Globalization;
using Khcm.Edition2026;

internal static class SignalThreeMovementChecks
{
    private const SignalDirection Direction = SignalDirection.Southbound;
    private const SignalTurn Shared = SignalTurn.Left | SignalTurn.Through | SignalTurn.Right;
    private static readonly SignalTurn[] Turns = [SignalTurn.Left, SignalTurn.Through, SignalTurn.Right];

    public static void Verify()
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal");
        var folder = Directory.CreateTempSubdirectory("khca-shared-three-");
        try
        {
            foreach (var row in File.ReadLines(Path.Combine(fixtures, "single-left-through-right-beta.csv")).Skip(1))
            {
                var fields = row.Split(',');
                var label = fields[0];
                var input = SignalFiles.Read(Path.Combine(fixtures, label));
                var project = Path.Combine(folder.FullName, "shared.khcm26");
                var exchange = Path.ChangeExtension(project, "khcs");
                SignalFiles.Write(project, input);
                SignalFiles.WriteOfficial(exchange, input);
                foreach (var plan in new[] { input, SignalFiles.Read(project), SignalFiles.Read(exchange) })
                {
                    var entry = plan.Approaches.Single(approach => approach.Direction == Direction);
                    if (entry.Lanes.Single().Turns != Shared || !entry.ProhibitRightOnRed)
                        throw new Exception($"{label}: shared pavement markings and operating mode must survive file exchange.");
                    VerifyManual(plan, entry, label);
                    var beta = SignalAnalysis.CalculateKhcsBetaComparison(plan);
                    Near(beta.Cycle, Read(fields, 1), label + " beta cycle");
                    Near(beta.Delay, Read(fields, 2), label + " beta intersection delay");
                    Near(beta.Approaches.Sum(approach => approach.Demand), Read(fields, 4), label + " beta intersection demand");
                    if (beta.Los != fields[3]) throw new Exception($"{label}: beta service level differs.");
                    var directions = beta.Approaches.Single(approach => approach.Direction == Direction).Directions!;
                    for (var i = 0; i < Turns.Length; i++)
                    {
                        var movement = directions.Single(direction => direction.Turn == Turns[i]);
                        var column = 5 + i * 3;
                        Near(movement.Demand, Read(fields, column), label + " beta movement demand");
                        Near(movement.Capacity, Read(fields, column + 1), label + " beta movement capacity");
                        Near(movement.Delay, Read(fields, column + 2), label + " beta movement delay");
                    }
                }
            }
            foreach (var row in File.ReadLines(Path.Combine(fixtures, "single-left-through-right-rtor-beta.csv")).Skip(1))
            {
                var fields = row.Split(',');
                var name = fields[0];
                var input = SignalFiles.Read(Path.Combine(fixtures, name));
                var project = Path.Combine(folder.FullName, "shared-red.khcm26");
                var exchange = Path.ChangeExtension(project, "khcs");
                SignalFiles.Write(project, input);
                SignalFiles.WriteOfficial(exchange, input);
                var plans = new List<SignalInput> { input, SignalFiles.Read(project), SignalFiles.Read(exchange) };
                var original = input.Approaches.Single(approach => approach.Direction == Direction);
                if (original.GreenArrival.HasValue)
                    plans.Add(SignalFiles.Read(Path.Combine(fixtures, "beta-resaved-" + name)));
                foreach (var plan in plans)
                {
                    var entry = plan.Approaches.Single(approach => approach.Direction == Direction);
                    if (entry.GreenArrival != original.GreenArrival || !entry.Lanes.SequenceEqual(original.Lanes))
                        throw new Exception($"{name}: initial queue and green arrival must survive file exchange.");
                    VerifyManualRtor(plan, name);
                    var beta = SignalAnalysis.CalculateKhcsBetaComparison(plan);
                    Near(beta.Cycle, Read(fields, 1), name + " beta cycle");
                    Near(beta.Delay, Read(fields, 2), name + " beta intersection delay");
                    Near(beta.Approaches.Sum(approach => approach.Demand), Read(fields, 4), name + " beta intersection demand");
                    if (beta.Los != fields[3]) throw new Exception($"{name}: beta service level differs.");
                    var movements = beta.Approaches.Single(approach => approach.Direction == Direction).Groups
                        .Single().RightTurn!.Movements;
                    var ordered = new[] { movements[0], movements[1], movements[^1], movements[2] };
                    for (var i = 0; i < ordered.Length; i++)
                    {
                        var move = ordered[i];
                        var column = 5 + i * 3;
                        Near(move.Demand, Read(fields, column), name + " beta movement demand");
                        Near(move.KhcsDisplayedCapacity ?? move.Capacity, Read(fields, column + 1), name + " beta movement capacity");
                        Near(move.AccessDelay, Read(fields, column + 2), name + " beta movement delay");
                    }
                }
            }
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제8장 좌·직·우 공용 단일차로 · 편람 수계산, 파일 왕복 및 KHCS 베타 6건 대조");
        Console.WriteLine("제8장 좌·직·우 공용 단일차로의 적색 우회전 · 편람 배분, 파일 왕복 및 KHCS 베타 15건 대조");
    }

    private static void VerifyManual(SignalInput input, SignalApproach entry, string label)
    {
        // Tables 8-4, 8-12, 8-13, 8-14 and 8-16, using the tested 2.8 m, 3% grade and 13 m radius.
        const double green = 21.7, nominal = 2200 * .93 * .964, period = .25;
        var left = entry.Left.Total / .95;
        var through = entry.Through.Total / .95;
        var right = entry.Right.Total / .95;
        var demand = left + through + right;
        var saturation = demand > 0 ? nominal * demand / (1.11 * left + through + 1.2 * right) : nominal;
        var capacity = saturation * green / input.Cycle;
        var ratio = demand / capacity;
        var red = input.Cycle - green;
        var uniform = red * red / (2 * (input.Cycle - Math.Min(1, ratio) * green));
        var variation = 1 - .91 * Math.Pow(Math.Min(1, ratio), 2.68);
        var incremental = 900 * period * (ratio - 1 + Math.Sqrt(Math.Pow(ratio - 1, 2) + 4 * variation * ratio / (capacity * period)));
        var queue = entry.Lanes[0].Queue;
        var queueFraction = queue == 0 ? 0 : ratio >= 1 ? 1 : Math.Min(1, queue / (capacity - demand) / period);
        var queueDelay = queue == 0 ? 0 : 1800 * (queue / capacity * queueFraction +
            Math.Max(0, queue / capacity + (ratio - 1) * period));
        var expectedDelay = ratio >= 1 && queue > 0 ? uniform + queueDelay :
            queueFraction * red / 2 + (1 - queueFraction) * (uniform + incremental) + queueDelay;
        var approach = SignalAnalysis.Calculate(input).Approaches.Single(item => item.Direction == Direction);
        var group = approach.Groups.Single();
        Near(approach.Volume, entry.Left.Total + entry.Through.Total + entry.Right.Total, label + " observed volume");
        Near(group.Green, green, label + " effective green");
        Near(group.Demand, demand, label + " group demand");
        Near(group.Capacity, capacity, label + " group capacity");
        Near(group.UniformDelay, uniform, label + " uniform delay");
        Near(group.QueueDelay, queueDelay, label + " queue delay");
        Near(group.Delay, expectedDelay, label + " control delay");
        foreach (var movement in approach.Directions!)
        {
            var flow = entry.Volume(movement.Turn).Total / .95;
            Near(movement.Demand, flow, label + " directional demand");
            Near(movement.Capacity, demand > 0 ? flow / demand * capacity : 0, label + " directional capacity");
            if (flow > 0) Near(movement.Delay, expectedDelay, label + " directional delay");
        }
    }

    private static void VerifyManualRtor(SignalInput input, string label)
    {
        var entry = input.Approaches.Single(approach => approach.Direction == Direction);
        if (entry.ProhibitRightOnRed || entry.RightTiming is not { PedestrianGreenStart: 20, PedestrianGreenDuration: 20 })
            throw new Exception($"{label}: RTOR conditions must survive file exchange.");
        var left = entry.Left.Equivalent(entry.Phf);
        var through = entry.Through.Equivalent(entry.Phf);
        var right = entry.Right.Equivalent(entry.Phf);
        var approach = SignalAnalysis.Calculate(input).Approaches.Single(approach => approach.Direction == Direction);
        var group = approach.Groups.Single();
        var movements = group.RightTurn!.Movements;
        Near(approach.Demand, left + through + right, label + " total demand");
        Near(movements.Sum(move => move.Demand), left + through + right, label + " movement demand");
        Near(approach.Directions!.Sum(move => move.Capacity), group.Capacity, label + " directional capacity");
        if (approach.Demand > 0)
            Near(group.Delay, movements.Sum(move => move.Demand * move.AccessDelay.GetValueOrDefault()) / approach.Demand,
                label + " directional delays weighted by demand");
        if (left + through == 0) return;

        // Eq. 8-33 with one queue for movements using the same green. No storage is specified.
        const double green = 21.7, nominal = 2200 * .93 * .964;
        var rightOnGreen = right * Math.Max(0, 1 - 3600 / input.Cycle / (left + through));
        var idealGreenCapacity = nominal * green / input.Cycle;
        var greenLoad = 1.11 * left + through + 1.2 * rightOnGreen;
        Near(movements[^1].Demand, rightOnGreen, label + " green right demand");
        Near(movements[^1].Capacity, idealGreenCapacity * rightOnGreen / greenLoad, label + " green right capacity");
        Near(approach.Directions!.Single(move => move.Turn == SignalTurn.Left).Capacity,
            idealGreenCapacity * left / greenLoad, label + " left capacity");
        Near(approach.Directions!.Single(move => move.Turn == SignalTurn.Through).Capacity,
            idealGreenCapacity * through / greenLoad, label + " through capacity");
        Near(approach.LaneAllocation!.Single().SharedGreenRight, rightOnGreen, label + " lane allocation green right");
    }

    private static double Read(string[] fields, int index) => double.Parse(fields[index], CultureInfo.InvariantCulture);

    private static void Near(double? actual, double expected, string label)
    {
        if (actual is not double value || !double.IsFinite(value) || Math.Abs(value - expected) > 1e-9)
            throw new Exception($"{label}: expected {expected:R}, received {actual:R}.");
    }
}
