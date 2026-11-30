namespace Khcm.Edition2026;

public static partial class SignalAnalysis
{
    private static SignalApproachResult EvaluateBetaThreeMovementRtor(SignalInput input, SignalApproach approach)
    {
        var cycle = input.Cycle;
        var times = SignalRightTurn.GetTimes(input, approach, compareKhcsBeta: true);
        var left = approach.Left.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        var right = approach.Right.Equivalent(approach.Phf);
        var leftEquivalent = LeftEquivalent(approach, 1);
        var lane = approach.Lanes[0];
        var nominal = BaseSaturation(lane.Width, approach.Grade);
        var redSaturation = nominal / 2;
        var greenFraction = times.Green / cycle;
        var emptyUniform = .5 * cycle * Math.Pow(1 - greenFraction, 2);
        // KHCS treats the marked lane as right-turn led if blocking predicts less
        // green-right flow than independent right-turn arrivals. No second lane takes the through flow.
        if (through > 0 && right > 0 &&
            SignalRightTurn.GreenRightDemand(cycle, through, right, 0) <= right * greenFraction)
            through = 0;
        var demand = left + through + right;
        var rightResult = through > 0
            ? SignalRightTurn.EvaluateShared(cycle, times, through, right, nominal, 0, compareKhcsBeta: true,
                left: left, leftEquivalent: leftEquivalent)
            : SignalRightTurn.Evaluate(cycle, times, right, redSaturation, nominal / 1.2);

        // When straight demand is zero, red arrivals are split as on an exclusive right lane.
        // The concurrently served left and green right movements still share the same green service.
        var movements = rightResult.Movements.ToList();
        if (through == 0 && left > 0)
        {
            var greenRight = movements[^1];
            var mixedRate = nominal * greenFraction / (left * leftEquivalent + 1.2 * greenRight.Demand);
            var leftCap = mixedRate * left;
            var leftUniform = emptyUniform / (1 - Math.Min(1, left / leftCap) * greenFraction);
            movements.Insert(0, new("녹색 좌회전", times.Green, leftCap, left, leftUniform, SignalTurn.Left));
            movements[^1] = greenRight with { Capacity = nominal / 1.2 * greenFraction * greenRight.Demand / (left + greenRight.Demand) };
        }
        if (left == 0)
            movements.Insert(0, new("녹색 좌회전", times.Green, demand == 0 ? nominal / leftEquivalent * greenFraction : 0,
                0, emptyUniform, SignalTurn.Left));
        if (through == 0)
            movements.Insert(1, new("녹색 직진", times.Green, demand == 0 ? nominal * greenFraction : 0,
                0, emptyUniform, SignalTurn.Through));
        if (movements[^1].Demand == 0)
            movements[^1] = movements[^1] with { UniformDelay = 4 };

        if (through == 0 && left > 0)
        {
            // The beta advertises nominal red service but allocates just the
            // red arrivals when an active left movement shares the lane.
            for (var i = 2; i < movements.Count - 1; i++)
                movements[i] = movements[i] with { Capacity = movements[i].Demand };
        }
        var capacity = movements.Sum(move => move.Capacity);
        var load = demand / capacity;
        var turnOnly = left + through == 0;
        var excess = load - 1;
        var variation = 1 - .91 * Math.Pow(Math.Min(1, load), 2.68);
        var incremental = turnOnly ? 1800 * Period * Math.Max(0, excess) :
            900 * Period * (excess + Math.Sqrt(excess * excess + 4 * variation * load / (capacity * Period)));
        var queue = demand == 0 ? 0 : lane.Queue;
        var queueTerms = InitialQueueTerms(demand, capacity, queue);
        var greenDemand = left + through + movements[^1].Demand;
        var greenLoad = left * leftEquivalent + through + 1.2 * movements[^1].Demand;
        var greenSaturation = greenLoad > 0 ? nominal * greenDemand / greenLoad : nominal;
        double ProgressionFor(SignalTurn turn, double flow, double uniform)
        {
            var row = new CapacityRow(turn, [1], flow, flow, times.Green, greenSaturation,
                greenSaturation * greenFraction, queue);
            return BetaProgression(input, approach, row, flow == 0 ? 0 : load, uniform);
        }
        for (var i = 0; i < movements.Count; i++)
        {
            var move = movements[i];
            var red = move.Turn == SignalTurn.Right && i != movements.Count - 1;
            var uniform = red && move.Demand == 0 ? 5 : move.UniformDelay;
            var progression = red || move.Turn == SignalTurn.Right && through == 0 ? 1 :
                move.Turn == SignalTurn.Right ? ProgressionFor(SignalTurn.Through, through, movements[1].UniformDelay) :
                ProgressionFor(move.Turn, move.Demand, uniform);
            var delay = red ? uniform + incremental : move.Demand == 0 ? uniform * progression :
                QueueAdjustedDelay(cycle, times.Green, queueTerms, uniform, incremental, progression);
            movements[i] = move with { UniformDelay = uniform, AccessDelay = delay, ProgressionFactor = progression };
        }

        // KHCS displays the two red periods as one movement, with nominal saturation capacity.
        var green = movements[^1];
        var redMoves = movements.Skip(2).SkipLast(1).ToArray();
        var redDemand = redMoves.Sum(move => move.Demand);
        var redDelay = redDemand > 0 ? redMoves.Sum(move => move.Demand * move.AccessDelay!.Value) / redDemand : 5 + incremental;
        var redMovement = new SignalRightMovement("적색 우회전", times.Early + times.Late, redMoves.Sum(move => move.Capacity),
            redDemand, redDelay - incremental, AccessDelay: redDelay,
            KhcsDisplayedCapacity: redSaturation * (times.Early + times.Late) / cycle);
        var details = rightResult with { Movements = [movements[0], movements[1], redMovement, green] };
        var delayTotal = demand > 0 ? details.Movements.Sum(move => move.Demand * move.AccessDelay!.Value) / demand : 0;
        var volume = approach.Left.Total + approach.Through.Total + approach.Right.Total;
        var group = new SignalLaneGroup(Lanes, [1], volume, demand, times.Green, capacity / greenFraction, capacity, load,
            details.UniformDelay, incremental, queueTerms.Delay, delayTotal, demand > 0 ? Los(delayTotal) : null, RightTurn: details);
        var directions = new[]
        {
            new SignalDirectionResult(SignalTurn.Left, left, movements[0].Capacity, movements[0].AccessDelay,
                approach.GreenArrival.HasValue ? movements[0].ProgressionFactor : null),
            new SignalDirectionResult(SignalTurn.Through, through, movements[1].Capacity, movements[1].AccessDelay,
                approach.GreenArrival.HasValue ? movements[1].ProgressionFactor : null),
            new SignalDirectionResult(SignalTurn.Right, right, redMovement.KhcsDisplayedCapacity!.Value + green.Capacity,
                right > 0 ? (redDemand * redDelay + green.Demand * green.AccessDelay!.Value) / right : 4),
        };
        return new(approach.Direction, approach.Name, volume, demand, capacity, delayTotal, demand > 0 ? Los(delayTotal) : null,
            [group], [new(1, Lanes, through, right, green.Demand, Left: left)], directions);
    }
}
