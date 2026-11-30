namespace Khcm.Edition2026;

public static partial class SignalAnalysis
{
    private static bool UsesLeftAllocation(SignalApproach approach) => approach.Lanes.Any(l => l.Turns == All) &&
        approach.Lanes.Any(l => l.Turns is SignalTurn.Left or SignalTurn.Through or ThroughRight);

    private static bool SupportsSharedLaneEquilibrium(SignalInput input, SignalApproach approach) =>
        input.FiveLegGeometry is null && !approach.PermissiveLeft && !approach.CombinedLeft &&
        !approach.UpstreamSaturation.HasValue &&
        approach.Lanes.Count(lane => lane.Turns == All) > 1 &&
        approach.Lanes.All(lane => lane.Turns is SignalTurn.Left or SignalTurn.Through or All or SignalTurn.Right or ThroughRight) &&
        !HasUnequalLeftThroughGreen(input, approach) &&
        (SplitProtectedIntervals(input, approach.Direction, All) is null || SupportsSplitSharedGreen(input, approach));

    private static List<SignalLaneDemand> AllocateSharedLaneEquilibrium(SignalApproach approach)
    {
        var left = approach.Left.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        var right = approach.Right.Equivalent(approach.Phf);
        if (left == 0 && through == 0)
            return approach.Lanes.Select((lane, index) =>
                new SignalLaneDemand(index + 1, lane.Turns, 0, lane.Turns == SignalTurn.Right ? right : 0, null)).ToList();

        var lanes = approach.Lanes.Select((lane, index) =>
        {
            var capacity = BaseSaturation(lane.Width, approach.Grade);
            return (lane.Turns, Left: capacity / LeftEquivalent(approach, index + 1), Through: capacity);
        }).ToArray();
        var leftOnly = lanes.Where(lane => lane.Turns == SignalTurn.Left).Sum(lane => lane.Left);
        var throughOnly = lanes.Where(lane => lane.Turns == SignalTurn.Through).Sum(lane => lane.Through);
        var leftShared = lanes.Where(lane => lane.Turns == All).Sum(lane => lane.Left);
        var throughShared = lanes.Where(lane => lane.Turns == All).Sum(lane => lane.Through);

        // Conservation and equal load on lanes serving the same movement follow Tables 8-19 through 8-21.
        // Several shared lanes leave a free split; use the same share of equivalent left load on each.
        var commonLoad = (left / leftShared + through / throughShared) /
            (1 + leftOnly / leftShared + throughOnly / throughShared);
        var leftShare = Math.Clamp((left - commonLoad * leftOnly) / (commonLoad * leftShared), 0, 1);
        var leftLoad = left == 0 ? 0 : left / (leftOnly + leftShare * leftShared);
        var throughLoad = through == 0 ? 0 : through / (throughOnly + (1 - leftShare) * throughShared);

        return lanes.Select((lane, index) =>
        {
            var laneLeft = lane.Turns switch
            {
                SignalTurn.Left => leftLoad * lane.Left,
                All => leftShare * leftLoad * lane.Left,
                _ => 0,
            };
            var laneThrough = lane.Turns switch
            {
                SignalTurn.Through => throughLoad * lane.Through,
                All => (1 - leftShare) * throughLoad * lane.Through,
                _ => 0,
            };
            var use = lane.Turns == All && laneLeft == 0 ? SignalTurn.Through :
                lane.Turns == All && laneThrough == 0 ? SignalTurn.Left : lane.Turns;
            return new SignalLaneDemand(index + 1, use, laneThrough, lane.Turns == SignalTurn.Right ? right : 0, null, Left: laneLeft);
        }).ToList();
    }

    private static List<SignalLaneDemand> AllocateBetaMultipleSharedLanes(SignalInput input, SignalApproach approach)
    {
        const double zero = 1e-7;
        const string unsupported = "여러 좌·직 공용차로의 이 배치와 수요 조합은 KHCS 베타와 추가 대조해야 합니다.";
        var lanes = approach.Lanes;
        var markings = lanes.Select(lane => lane.Turns).ToArray();
        var lastMarking = markings[^1];
        if (approach.ProhibitRightOnRed && approach.RightTiming is { StorageMetres: 0 } &&
            (markings is [All, All, ThroughRight] or [All, All, SignalTurn.Through, ThroughRight]) &&
            AllocateBetaGreenOnlyAfterTwoShared(input, approach) is { } greenOnly)
            return greenOnly;
        if (approach.ProhibitRightOnRed && approach.Right.IsEmpty() &&
            markings is [All, All, All, ThroughRight] && !approach.Left.IsEmpty() && !approach.Through.IsEmpty())
        {
            var zeroRight = AllocateSeparateLanes(approach,
                [SignalTurn.Through, SignalTurn.Left, SignalTurn.Left, SignalTurn.Through], inactive: [3]);
            zeroRight[^1] = zeroRight[^1] with { AdditionalCapacity = SignalTurn.Right };
            return zeroRight;
        }
        if (approach.ProhibitRightOnRed && markings is [All, All, All, ThroughRight] &&
            !approach.Left.IsEmpty() && !approach.Through.IsEmpty() && !approach.Right.IsEmpty())
            return AllocateBetaGreenOnlyAfterThreeShared(input, approach);
        if (approach.ProhibitRightOnRed && markings is [SignalTurn.Left, All, All, ThroughRight] &&
            !approach.Left.IsEmpty() && !approach.Through.IsEmpty() && !approach.Right.IsEmpty())
        {
            var separated = AllocateSeparateLanes(approach,
                [SignalTurn.Left, SignalTurn.Through, SignalTurn.Left, SignalTurn.Right], inactive: [2]);
            separated[^1] = separated[^1] with { Right = approach.Right.Equivalent(approach.Phf) };
            return separated;
        }
        if (lastMarking == ThroughRight && approach.RightTiming is { StorageMetres: > 0 } && !approach.ProhibitRightOnRed &&
            (!approach.Left.IsEmpty() || !approach.Through.IsEmpty()))
        {
            // The stored right movement contributes capacity but receives no flow in these lane configurations.
            var assigned = markings switch
            {
                [All, All, ThroughRight] => AllocateSeparateLanes(approach,
                    [SignalTurn.Through, SignalTurn.Left, SignalTurn.Through], inactive: [2]),
                [All, All, SignalTurn.Through, ThroughRight] => AllocateSeparateLanes(approach,
                    [SignalTurn.Through, SignalTurn.Left, SignalTurn.Through, SignalTurn.Through], inactive: [2, 3]),
                [All, All, All, ThroughRight] => AllocateSeparateLanes(approach,
                    [SignalTurn.Through, SignalTurn.Left, SignalTurn.Left, SignalTurn.Through], inactive: [3]),
                [SignalTurn.Left, All, All, ThroughRight] => AllocateSeparateLanes(approach,
                    [SignalTurn.Left, SignalTurn.Through, SignalTurn.Left, SignalTurn.Through], inactive: [2, 3]),
                _ => throw new InvalidDataException(unsupported),
            };
            for (var i = 0; i < assigned.Count; i++)
            {
                var lane = assigned[i];
                if (markings[i] == All && approach.Volume(lane.Turns).IsEmpty())
                    assigned[i] = lane with { ExcludedFromDelay = true,
                        AdditionalCapacity = lane.Turns == SignalTurn.Left ? SignalTurn.Through : SignalTurn.Left };
            }
            return assigned;
        }

        var noRightStorage = lastMarking == ThroughRight && approach.RightTiming is { StorageMetres: 0 };
        var twoSharedBesideLeft = noRightStorage && markings is [SignalTurn.Left, All, All, ThroughRight];
        if (twoSharedBesideLeft && approach.Right.IsEmpty() && !approach.Through.IsEmpty() && !approach.Left.IsEmpty())
        {
            // The unused right-marked lane keeps straight capacity. The second shared lane keeps both capacities.
            return AllocateSeparateLanes(approach, [SignalTurn.Left, SignalTurn.Through, SignalTurn.Left, SignalTurn.Through],
                inactive: [2, 3]);
        }
        // In these configurations the beta assigns only right turns to the final shared lane when there is no storage.
        var rightOnly = (noRightStorage || approach.ProhibitRightOnRed && lastMarking == ThroughRight) && !approach.Right.IsEmpty() &&
            (twoSharedBesideLeft || !approach.Through.IsEmpty() && !approach.Left.IsEmpty());
        if (lastMarking == SignalTurn.Right || rightOnly)
        {
            var leftAndStraight = approach with { Lanes = lanes.Take(lanes.Count - 1).ToArray() };
            var allocation = markings[..^1] switch
            {
                [All, All, All] => AllocateSeparateLanes(leftAndStraight, [SignalTurn.Through, SignalTurn.Left, SignalTurn.Left]),
                [All, All, SignalTurn.Through] => AllocateSeparateLanes(leftAndStraight,
                    [SignalTurn.Through, SignalTurn.Left, SignalTurn.Through], inactive: [2]),
                [All, All] or [SignalTurn.Left, All, All] => AllocateBetaMultipleSharedLanes(input, leftAndStraight),
                _ => throw new InvalidDataException(unsupported),
            };
            allocation.Add(new(lanes.Count, SignalTurn.Right, 0, approach.Right.Equivalent(approach.Phf), null));
            return allocation;
        }
        var shared = Enumerable.Range(0, lanes.Count).Where(i => markings[i] == All).ToArray();

        if (approach.Through.IsEmpty())
        {
            if (markings.Any(turns => turns is not (SignalTurn.Left or SignalTurn.Through or All)))
                throw new InvalidDataException(unsupported);
            if (approach.Left.IsEmpty())
                return markings.Select((turns, i) => new SignalLaneDemand(i + 1, turns, 0, 0, null)
                    { ExcludedFromDelay = true }).ToList();

            if (markings.All(turns => turns == All) ||
                markings is [All, All, SignalTurn.Left] or [All, All, SignalTurn.Left, SignalTurn.Through])
            {
                // When the first two shared lanes take all left turns, the beta keeps capacity on the remaining lanes.
                return AllocateSeparateLanes(approach, markings.Select(turns => turns == All ? SignalTurn.Left : turns).ToArray(),
                    inactive: Enumerable.Range(2, lanes.Count - 2).ToArray());
            }

            if (markings is [All, SignalTurn.Through, All])
                return AllocateSeparateLanes(approach, [SignalTurn.Left, SignalTurn.Through, SignalTurn.Left], inactive: [2]);

            if (markings.All(turns => turns is All or SignalTurn.Through) ||
                markings is [SignalTurn.Left, All, All] or [SignalTurn.Left, All, All, SignalTurn.Through] or
                [All, SignalTurn.Left, All] or [SignalTurn.Through, SignalTurn.Left, All, All] or
                [SignalTurn.Through, All, SignalTurn.Left, All])
                return AllocateSeparateLanes(approach, markings.Select(turns => turns == All ? SignalTurn.Left : turns).ToArray());

            throw new InvalidDataException(unsupported);
        }

        if (approach.Left.IsEmpty())
        {
            if (markings is [All, All, SignalTurn.Through] && AllocateZeroLeftWithStraightLane(approach) is { } allocation)
                return allocation;
            if (markings is [All, SignalTurn.Left, All])
                return AllocateSeparateLanes(approach, [SignalTurn.Through, SignalTurn.Left, SignalTurn.Left], inactive: [2]);
            if (markings is [SignalTurn.Through, SignalTurn.Left, All, All])
                return AllocateSeparateLanes(approach, [SignalTurn.Through, SignalTurn.Left, SignalTurn.Left, SignalTurn.Left], inactive: [2, 3]);
            if (markings is [SignalTurn.Through, All, SignalTurn.Left, All])
                return AllocateSeparateLanes(approach, [SignalTurn.Through, SignalTurn.Through, SignalTurn.Left, SignalTurn.Left], inactive: [3]);
        }

        if (markings is [SignalTurn.Left, All, All] or [SignalTurn.Left, All, All, SignalTurn.Through])
        {
            var left = approach.Left.Equivalent(approach.Phf);
            var through = approach.Through.Equivalent(approach.Phf);
            var throughLoad = through / BaseSaturation(lanes[1].Width, approach.Grade);
            var leftAtThroughLoad = throughLoad * (BaseSaturation(lanes[0].Width, approach.Grade) / LeftEquivalent(approach, 1) +
                BaseSaturation(lanes[2].Width, approach.Grade) / LeftEquivalent(approach, 3));
            if (left > leftAtThroughLoad)
                return Allocate(1, 2);
            if (markings.Length == 4)
                return AllocateSeparateLanes(approach, [SignalTurn.Left, SignalTurn.Through, SignalTurn.Through, SignalTurn.Through]);

            var trial = approach with { Lanes = [lanes[0], lanes[1] with { Turns = SignalTurn.Through }, lanes[2]] };
            var allocation = AllocateLeftAndThrough(input, trial, compareKhcsBeta: true, unassignedLeftLane: 0);
            if (allocation[2].Through > zero) return allocation;

            return AllocateLeftBesideThrough(approach);
        }

        if (markings is [All, All, SignalTurn.Left] ||
            markings is [All, All, SignalTurn.Left, SignalTurn.Through])
        {
            return Allocate(1, 1)[1].Through > zero ? Allocate(1, 2) : Allocate(0, 1);
        }

        if (markings is [All, SignalTurn.Left, All])
        {
            var trial = Allocate(0);
            return trial[0].Left > zero ? trial
                : AllocateSeparateLanes(approach, [SignalTurn.Through, SignalTurn.Left, SignalTurn.Left]);
        }
        if (markings is [SignalTurn.Through, SignalTurn.Left, All, All])
            return AllocateSeparateLanes(approach, [SignalTurn.Through, SignalTurn.Left, SignalTurn.Left, SignalTurn.Left]);
        if (markings is [SignalTurn.Through, All, SignalTurn.Left, All])
            return Allocate(1);

        if (markings.Any(turns => turns is not (All or SignalTurn.Through)))
            throw new InvalidDataException(unsupported);

        List<SignalLaneDemand> Allocate(int pivot, int? lastAssignedLane = null)
        {
            var trial = approach with { Lanes = approach.Lanes.Select((lane, i) => lane.Turns != All || i == pivot
                ? lane : lane with { Turns = i < pivot ? SignalTurn.Through : SignalTurn.Left }).ToArray() };
            if (lastAssignedLane is null)
                return AllocateLeftAndThrough(input, trial, compareKhcsBeta: true);

            // The beta's fallback balances only the first lanes and keeps capacity on the unused shared lanes.
            var assigned = AllocateLeftAndThrough(input, trial with { Lanes = trial.Lanes.Take(lastAssignedLane.Value + 1).ToArray() },
                compareKhcsBeta: true);
            for (var index = lastAssignedLane.Value + 1; index < lanes.Count; index++)
                assigned.Add(new(index + 1, markings[index], 0, 0, null) { ExcludedFromDelay = true });
            return assigned;
        }

        var last = Allocate(shared[^1]);
        if (last[shared[^1]].Through > zero) return last;
        if (markings is [All, All, SignalTurn.Through])
            return Allocate(1, 1)[1].Through > zero
                ? AllocateSeparateLanes(approach, [SignalTurn.Through, SignalTurn.Left, SignalTurn.Through], inactive: [2])
                : Allocate(0, 1);
        if (markings is [All, SignalTurn.Through, All])
        {
            var first = Allocate(0);
            if (first[0].Through > zero) return first;

            return AllocateLeftBesideThrough(approach);
        }
        if (shared.Length == 2) return Allocate(shared[0]);
        if (shared.Length != approach.Lanes.Count)
            throw new InvalidDataException(unsupported);

        // Find the last lane that can still carry both movements before reserving the next lane for left turns.
        for (var pivot = shared.Length - 2; pivot > 0; pivot--)
        {
            var trial = Allocate(pivot, pivot);
            if (trial[pivot].Through > zero)
                return Allocate(pivot, pivot + 1);
        }
        return Allocate(0, 1);
    }

    private static List<SignalLaneDemand>? AllocateBetaGreenOnlyAfterTwoShared(SignalInput input, SignalApproach approach)
    {
        var lanes = approach.Lanes;
        var saturation = lanes.Select(lane => BaseSaturation(lane.Width, approach.Grade)).ToArray();
        var left = approach.Left.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        var right = approach.Right.Equivalent(approach.Phf);
        if (right == 0)
        {
            // The unused lanes retain capacity, but only the assigned lanes contribute queues and delay counts.
            var zeroRight = new List<SignalLaneDemand>
            {
                new(1, SignalTurn.Through, through, 0, null)
                {
                    ExcludedFromDelay = through == 0,
                    AdditionalCapacity = through == 0 ? SignalTurn.Left : SignalTurn.None,
                },
                new(2, SignalTurn.Left, 0, 0, null, Left: left)
                {
                    ExcludedFromDelay = left == 0,
                    AdditionalCapacity = left == 0 ? SignalTurn.Through : SignalTurn.None,
                },
            };
            if (lanes.Count == 4)
                zeroRight.Add(new(3, SignalTurn.Through, 0, 0, null) { ExcludedFromDelay = true });
            zeroRight.Add(new(lanes.Count, SignalTurn.Through, 0, 0, null)
            {
                ExcludedFromDelay = true,
                AdditionalCapacity = SignalTurn.Right,
            });
            return zeroRight;
        }
        if (left == 0 || through == 0) return null;

        var green = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
        var rightEquivalent = 1.2 * SignalRightTurn.BetaGreenOnlyDemand(input.Cycle, green, right, 0);
        var saturationWithoutRight = saturation.Sum() - saturation[^1];
        var firstEquivalent = LeftEquivalent(approach, 1);
        var secondEquivalent = LeftEquivalent(approach, 2);
        // The two possible shared-lane left equivalents bracket the transition between assignments.
        var lower = (through + left * Math.Min(firstEquivalent, secondEquivalent)) / saturationWithoutRight;
        var upper = (through + left * Math.Max(firstEquivalent, secondEquivalent)) / saturationWithoutRight;
        var rightLoad = rightEquivalent / saturation[^1];
        if (rightLoad <= lower)
        {
            var result = new List<SignalLaneDemand>();
            var straightOnThird = lanes.Count == 4 ? Math.Min(through, rightLoad * saturation[2]) : 0;
            result.Add(new(1, SignalTurn.Through, through - straightOnThird, 0, null));
            result.Add(new(2, SignalTurn.Left, 0, 0, null, Left: left));
            if (lanes.Count == 4)
                result.Add(new(3, SignalTurn.Through, straightOnThird, 0, null));
            result.Add(new(lanes.Count, SignalTurn.Right, 0, right, null));
            return result;
        }
        if (rightLoad < upper)
        {
            if (lanes.Count != 3) return null;
            // Balance both shared lanes against the right-turn load when all in-lane flows stay positive.
            var firstLoad = rightLoad * saturation[0];
            var secondLoad = rightLoad * saturation[1];
            var leftOnFirst = (firstLoad + secondLoad - through - secondEquivalent * left) /
                (firstEquivalent - secondEquivalent);
            var throughOnFirst = firstLoad - firstEquivalent * leftOnFirst;
            if (throughOnFirst <= 0 && firstEquivalent > secondEquivalent)
            {
                // The beta removes the negative straight assignment and balances the two remaining lanes.
                var effectiveSaturation = saturation[0] * secondEquivalent / firstEquivalent + saturation[1];
                var equivalentDemand = through + secondEquivalent * left;
                var residual = (rightLoad * effectiveSaturation - equivalentDemand) * saturation[^1] /
                    (effectiveSaturation + saturation[^1]);
                // The beta keeps a straight-demand residual of up to half a passenger car per hour.
                var retained = residual is >= 0 and <= .5 ? residual : 0;
                var balancedLoad = (equivalentDemand + retained) / effectiveSaturation;
                var firstLeft = balancedLoad * saturation[0] / firstEquivalent;
                if (firstLeft > 0 && firstLeft < left)
                    return [new(1, SignalTurn.Left, 0, 0, null, Left: firstLeft),
                        new(2, All, through + retained, 0, null, Left: left - firstLeft),
                        new(3, SignalTurn.Right, 0, right, null)];
            }
            if (leftOnFirst <= 0 || leftOnFirst >= left || throughOnFirst <= 0 || throughOnFirst >= through)
                return null;
            return [new(1, All, throughOnFirst, 0, null, Left: leftOnFirst),
                new(2, All, through - throughOnFirst, 0, null, Left: left - leftOnFirst),
                new(3, SignalTurn.Right, 0, right, null)];
        }

        return AllocateBetaGreenOnlyWithLeftFirst(input, approach, saturation, left, through, right, green);
    }

    private static List<SignalLaneDemand> AllocateBetaGreenOnlyWithLeftFirst(SignalInput input, SignalApproach approach,
        double[] saturation, double left, double through, double right, double green)
    {
        var lanes = approach.Lanes;
        var storage = approach.RightTiming?.StorageMetres ?? 0;
        var otherThroughSaturation = saturation.Skip(1).SkipLast(1).Sum();
        var allocation = SignalRightTurn.AllocateGreenOnly(input.Cycle, green, through, right,
            saturation[^1], otherThroughSaturation, storage, compareKhcsBeta: true);
        var flows = new List<SignalLaneDemand> { new(1, SignalTurn.Left, 0, 0, null, Left: left) };
        for (var i = 1; i < lanes.Count - 1; i++)
            flows.Add(new(i + 1, SignalTurn.Through,
                (through - allocation.Through) * saturation[i] / otherThroughSaturation, 0, null));
        flows.Add(new(lanes.Count, allocation.Use == SignalRightTurn.LaneUse.Shared ? ThroughRight : SignalTurn.Right,
            allocation.Through, right, allocation.Use == SignalRightTurn.LaneUse.Shared ? right : null));
        return flows;
    }

    private static List<SignalLaneDemand> AllocateBetaGreenOnlyAfterThreeShared(SignalInput input, SignalApproach approach)
    {
        const double negativeTolerance = .5;
        const int rightLane = 3;
        var marks = new[] { All, All, All, SignalTurn.Through };
        var widthFactors = approach.Lanes.Select(lane => LaneWidthFactor(lane.Width)).ToArray();
        var left = approach.Left.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        var right = approach.Right.Equivalent(approach.Phf);
        var green = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
        var storage = approach.RightTiming?.StorageMetres ?? 0;
        var greenRight = SignalRightTurn.BetaGreenOnlyDemand(input.Cycle, green, right, storage);
        var leftFactors = Enumerable.Range(0, rightLane).Select(i => LeftEquivalent(approach, i + 1) / widthFactors[i]).ToArray();
        var straightFactors = widthFactors.Select(width => 1 / width).ToArray();

        // Keep lane order in the equilibrium equations. The beta fixes the trailing variables at zero
        // when the adjacent-lane balances leave more unknowns than equations.
        while (true)
        {
            var variables = marks.SelectMany((turns, lane) => Movements.Where(turn => turns.HasFlag(turn))
                .Select(turn => (Lane: lane, Turn: turn))).ToArray();
            var count = variables.Length;
            List<double[]> equations =
            [
                [.. variables.Select(variable => variable.Turn == SignalTurn.Left ? 1d : 0d), left],
                [.. variables.Select(variable => variable.Turn == SignalTurn.Through ? 1d : 0d), through],
            ];
            for (var lane = 0; lane < rightLane; lane++)
            {
                if ((marks[lane] & marks[lane + 1]) == SignalTurn.None) continue;
                var equation = new double[count + 1];
                for (var column = 0; column < count; column++)
                {
                    var variable = variables[column];
                    var factor = variable.Turn == SignalTurn.Left ? leftFactors[variable.Lane] : straightFactors[variable.Lane];
                    if (variable.Lane == lane) equation[column] = factor;
                    if (variable.Lane == lane + 1) equation[column] = -factor;
                }
                if (lane + 1 == rightLane) equation[count] = 1.2 * greenRight / widthFactors[rightLane];
                equations.Add(equation);
            }
            for (var row = equations.Count; row < count; row++)
            {
                var zero = new double[count + 1];
                zero[row] = 1;
                equations.Add(zero);
            }

            var flows = SolveOrderedLaneEquations(equations.Take(count).ToArray());
            var reformed = false;
            for (var column = 0; column < count; column++)
            {
                if (flows[column] >= -negativeTolerance) continue;
                var variable = variables[column];
                marks[variable.Lane] &= ~variable.Turn;
                reformed = true;
            }
            if (reformed) continue;

            var laneFlows = variables.Select((variable, column) => (variable, flow: Math.Max(0, flows[column])))
                .ToDictionary(item => item.variable, item => item.flow);
            var result = new List<SignalLaneDemand>(marks.Length);
            for (var lane = 0; lane < rightLane; lane++)
            {
                var assignedLeft = laneFlows.GetValueOrDefault((lane, SignalTurn.Left));
                var assignedStraight = laneFlows.GetValueOrDefault((lane, SignalTurn.Through));
                if (assignedLeft == 0 && assignedStraight == 0)
                {
                    result.Add(new(lane + 1, SignalTurn.Through, 0, 0, null)
                    {
                        AdditionalCapacity = SignalTurn.Left,
                        ExcludedFromDelay = true,
                    });
                }
                else
                {
                    var turns = assignedLeft == 0 ? SignalTurn.Through : assignedStraight == 0 ? SignalTurn.Left : All;
                    result.Add(new(lane + 1, turns, assignedStraight, 0, null, Left: assignedLeft));
                }
            }
            var sharedStraight = laneFlows.GetValueOrDefault((rightLane, SignalTurn.Through));
            result.Add(new(rightLane + 1, sharedStraight > 0 ? ThroughRight : SignalTurn.Right,
                sharedStraight, right, sharedStraight > 0 ? right : null));
            return result;
        }
    }

    private static List<SignalLaneDemand> AllocateLeftBesideThrough(SignalApproach approach)
    {
        var through = approach.Through.Equivalent(approach.Phf);
        var left = approach.Left.Equivalent(approach.Phf);
        var throughLoad = through / BaseSaturation(approach.Lanes[1].Width, approach.Grade);
        var outerLeftCapacity = BaseSaturation(approach.Lanes[2].Width, approach.Grade) / LeftEquivalent(approach, 3);
        var outerLeftDemand = Math.Min(left, throughLoad * outerLeftCapacity);
        return [new(1, SignalTurn.Left, 0, 0, null, Left: left - outerLeftDemand),
            new(2, SignalTurn.Through, through, 0, null), new(3, SignalTurn.Left, 0, 0, null, Left: outerLeftDemand)];
    }

    private static List<SignalLaneDemand>? AllocateZeroLeftWithStraightLane(SignalApproach approach)
    {
        // Balance equivalent lane loads under the two movement conservation equations.
        // Use the ordered system for this comparison because a positive rounding residual can enter the beta's delay calculation.
        double Width(int index) => LaneWidthFactor(approach.Lanes[index].Width);
        var first = 1 / Width(0);
        var shared = 1 / Width(1);
        var last = 1 / Width(2);
        var left = LeftEquivalent(approach, 2) / Width(1);
        var volume = approach.Through;
        var heavyFraction = (volume.Heavy + volume.Buses) / volume.Total;
        var straightDemand = volume.Total / approach.Phf * (1 + heavyFraction * .8);
        double[][] equations =
        [
            [0, 1, 0, 0, 0],
            [1, 0, 1, 1, straightDemand],
            [first, -left, -shared, 0, 0],
            [0, left, shared, -last, 0],
        ];

        var flows = SolveOrderedLaneEquations(equations);
        return flows[1] > 0
            ? [new(1, SignalTurn.Through, flows[0], 0, null),
                new(2, All, flows[2], 0, null, Left: flows[1]),
                new(3, SignalTurn.Through, flows[3], 0, null)]
            : null;
    }

    private static double[] SolveOrderedLaneEquations(double[][] equations)
    {
        const double minimumPivot = 1e-12;
        var unknowns = equations.Length;
        for (var column = 0; column < unknowns; column++)
        {
            var pivot = column;
            for (var candidate = column + 1; candidate < unknowns; candidate++)
                if (Math.Abs(equations[candidate][column]) > Math.Abs(equations[pivot][column])) pivot = candidate;
            if (Math.Abs(equations[pivot][column]) < minimumPivot) continue;
            (equations[column], equations[pivot]) = (equations[pivot], equations[column]);

            var reference = equations[column];
            for (var row = 0; row < unknowns; row++)
            {
                if (row == column) continue;
                var equation = equations[row];
                var factor = equation[column] / reference[column];
                for (var entry = column; entry <= unknowns; entry++)
                    equation[entry] -= factor * reference[entry];
            }
        }

        return equations.Select((row, index) => Math.Abs(row[index]) < minimumPivot ? 0 : row[unknowns] / row[index]).ToArray();
    }

    private static List<SignalLaneDemand> AllocateSeparateLanes(SignalApproach approach, SignalTurn[] assignments, int[]? inactive = null)
    {
        var saturation = approach.Lanes.Select((lane, i) => inactive?.Contains(i) == true ? 0 :
            BaseSaturation(lane.Width, approach.Grade) /
            (assignments[i] == SignalTurn.Left ? LeftEquivalent(approach, i + 1) : 1)).ToArray();
        var leftSaturation = saturation.Where((_, i) => assignments[i] == SignalTurn.Left).Sum();
        var throughSaturation = saturation.Where((_, i) => assignments[i] == SignalTurn.Through).Sum();
        var left = approach.Left.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        return assignments.Select((turn, i) => new SignalLaneDemand(i + 1, turn,
            turn == SignalTurn.Through && through > 0 ? through * saturation[i] / throughSaturation : 0, 0, null,
            Left: turn == SignalTurn.Left && left > 0 ? left * saturation[i] / leftSaturation : 0)
        {
            ExcludedFromDelay = inactive?.Contains(i) == true,
            AdditionalCapacity = inactive?.Contains(i) == true && approach.Lanes[i].Turns == All
                ? SignalTurn.Through : SignalTurn.None,
        }).ToList();
    }

    private static List<SignalLaneDemand> AllocateLeftAndThrough(SignalInput input, SignalApproach approach,
        bool compareKhcsBeta = false, int? unassignedLeftLane = null)
    {
        const double zero = 1e-7;
        var left = approach.Left.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        var right = approach.Right.Equivalent(approach.Phf);
        var lanes = approach.Lanes;
        var saturation = lanes.Select(l => BaseSaturation(l.Width, approach.Grade)).ToArray();
        var leftOnly = lanes.Select((l, i) => l.Turns == SignalTurn.Left && i != unassignedLeftLane ? saturation[i] / LeftEquivalent(approach, i + 1) : 0).Sum();
        var throughOnly = lanes.Select((l, i) => l.Turns == SignalTurn.Through ? saturation[i] : 0).Sum();
        var leftLanes = Enumerable.Range(0, lanes.Count).Where(i => lanes[i].Turns == All).ToArray();
        var rightLane = Enumerable.Range(0, lanes.Count).FirstOrDefault(i => lanes[i].Turns == ThroughRight, -1);
        var leftSharedSaturation = leftLanes.Sum(i => saturation[i] / LeftEquivalent(approach, i + 1));
        var throughSharedSaturation = leftLanes.Sum(i => saturation[i]);
        var leftEquivalent = leftLanes.Length == 1 ? LeftEquivalent(approach, leftLanes[0] + 1) : throughSharedSaturation / leftSharedSaturation;
        var demandThreshold = leftLanes.Length == 1 ? zero : 0;
        var leftShareWithoutThrough = left * leftSharedSaturation / (leftOnly + leftSharedSaturation);
        var rightSaturation = rightLane >= 0 ? saturation[rightLane] : 0;

        // Tables 8-19 and 8-23. Use the same share of equivalent left load on each shared
        // left/through lane. That makes their combined balance depend on a single load.
        var betaLeftOnly = false;
        double LeftOnShared(double load) => betaLeftOnly ? 0 : Math.Clamp(left - load * leftOnly, 0, leftShareWithoutThrough);
        double ThroughOnLeft(double load) => Math.Max(0, load * throughSharedSaturation - leftEquivalent * LeftOnShared(load));

        double SolveLoad(Func<double, double> rightThrough)
        {
            if (through <= demandThreshold) return 0;
            var low = 0d;
            var high = 1d;
            double Total(double load) => load * throughOnly + ThroughOnLeft(load) + rightThrough(load);
            while (Total(high) < through) high *= 2;
            for (var iteration = 0; iteration < 56; iteration++)
            {
                var middle = (low + high) / 2;
                if (Total(middle) < through) low = middle;
                else high = middle;
            }
            return (low + high) / 2;
        }

        var use = SignalRightTurn.LaneUse.RightOnly;
        var betaNominalBayGreenOnly = false;
        var cycle = input.Cycle;
        var storage = approach.RightTiming?.StorageMetres ?? 0;
        var storageRate = 3600 * (storage / 7 + 1) / cycle;
        double EquilibriumRightThrough(double load)
        {
            var available = load * rightSaturation;
            if (available <= storageRate) return available;
            // Invert qTH + 1.2 qRT,green = available for the shared lane.
            var linear = 1.2 * right - available;
            var product = 1.2 * right * storageRate;
            var discriminant = Math.Sqrt(linear * linear + 4 * product);
            return linear >= 0 ? 2 * product / (discriminant + linear) : (discriminant - linear) / 2;
        }

        Func<double, double> rightThrough = EquilibriumRightThrough;
        var load = 0d;
        if (rightLane >= 0 && approach.ProhibitRightOnRed && through > demandThreshold && right > demandThreshold)
        {
            var rightForBalance = compareKhcsBeta ? SignalRightTurn.BetaGreenOnlyDemand(cycle,
                EffectiveGreen(input, approach.Direction, SignalTurn.Through), right, storage) : right;
            if (compareKhcsBeta && leftLanes.Length == 1 && leftOnly > 0)
            {
                // The beta removes both negative entries in the same pass before recalculating the lane balance.
                var unconstrained = (through + leftEquivalent * left + 1.2 * rightForBalance) /
                    (throughOnly + throughSharedSaturation + rightSaturation + leftEquivalent * leftOnly);
                betaLeftOnly = left - unconstrained * leftOnly < -.5 &&
                    unconstrained * rightSaturation - 1.2 * rightForBalance < -.5;
            }
            rightThrough = demand => Math.Max(0, demand * rightSaturation - 1.2 * rightForBalance);
            load = SolveLoad(rightThrough);
            if (rightThrough(load) > demandThreshold) use = SignalRightTurn.LaneUse.Shared;
        }
        else if (rightLane >= 0 && through > demandThreshold && right > demandThreshold)
        {
            var times = SignalRightTurn.GetTimes(input, approach, compareKhcsBeta);
            var baselineGreenRight = storage > 0 ? 0 : right * times.Green / cycle;
            double AvailableThrough(double demand, double green) => Math.Max(0, demand * rightSaturation - 1.2 * green);
            double ThroughAt(double green)
            {
                double Available(double demand) => AvailableThrough(demand, green);
                return Available(SolveLoad(Available));
            }
            var initialThrough = ThroughAt(baselineGreenRight);
            var firstGreenRight = SignalRightTurn.GreenRightDemand(cycle, initialThrough, right, storage);
            var noInitialThrough = compareKhcsBeta ? initialThrough <= zero : leftLanes.Length > 1 && initialThrough == 0;
            if (SignalRightTurn.IsUnblocked(cycle, times, initialThrough, firstGreenRight, right, rightSaturation, storage))
                use = SignalRightTurn.LaneUse.Separate;
            else if (noInitialThrough ||
                SignalRightTurn.GreenRightDemand(cycle, ThroughAt(firstGreenRight), right, storage) <= baselineGreenRight)
                use = SignalRightTurn.LaneUse.RightOnly;
            else
            {
                if (compareKhcsBeta)
                {
                    var estimate = baselineGreenRight;
                    var predicted = firstGreenRight;
                    for (var count = 1; count < 60; count++)
                    {
                        var previous = estimate;
                        estimate = (estimate + predicted) / 2;
                        var currentThrough = ThroughAt(estimate);
                        predicted = SignalRightTurn.BetaGreenRightEstimate(cycle, times, currentThrough, right, storage);
                        if (SignalRightTurn.IsUnblocked(cycle, times, currentThrough, predicted, right, rightSaturation, storage) ||
                            Math.Abs(estimate - previous) <= .001 && Math.Abs(predicted - estimate) <= .001)
                            break;
                    }
                    var finalGreen = (estimate + predicted) / 2;
                    rightThrough = demand => AvailableThrough(demand, finalGreen);
                }
                load = SolveLoad(rightThrough);
                var straight = rightThrough(load);
                var green = SignalRightTurn.GreenRightDemand(cycle, straight, right, storage);
                if (compareKhcsBeta && straight <= zero)
                    use = SignalRightTurn.LaneUse.RightOnly;
                else
                    use = SignalRightTurn.IsUnblocked(cycle, times, straight, green, right, rightSaturation, storage)
                        ? SignalRightTurn.LaneUse.Separate : SignalRightTurn.LaneUse.Shared;
            }
        }
        else if (rightLane >= 0 && right == 0)
            use = SignalRightTurn.LaneUse.ThroughOnly;
        else if (compareKhcsBeta && through == 0 && rightLane >= 0 && right > 0 && left > 0 &&
            leftLanes.Length == 1 && leftOnly > 0 && throughOnly > 0 && !approach.ProhibitRightOnRed &&
            approach.RightTiming is { StorageMetres: > 0 } and ({ Geometry: null } or { Geometry.AuxiliaryLaneMetres: not null }))
        {
            var times = SignalRightTurn.GetTimes(input, approach, compareKhcsBeta: true);
            if (times.Early == 0)
            {
                // The preliminary lane balance permits signed straight allocations before dropping unused movements.
                var equivalentLeftSupply = throughSharedSaturation + leftEquivalent * leftOnly;
                var preliminary = SignalRightTurn.Allocate(cycle, times, leftEquivalent * left, right,
                    rightSaturation, throughOnly + equivalentLeftSupply, storage, compareKhcsBeta: true);
                if (preliminary.Use != SignalRightTurn.LaneUse.RightOnly)
                {
                    // With zero straight demand, the solver removes the negative straight assignment
                    // from the left/through lane after the preliminary balance.
                    use = SignalRightTurn.LaneUse.Separate;
                    right = 0;
                    betaNominalBayGreenOnly = preliminary.Use == SignalRightTurn.LaneUse.Shared;
                }
            }
        }

        var straightInRight = use is SignalRightTurn.LaneUse.Separate or SignalRightTurn.LaneUse.ThroughOnly;
        if (use != SignalRightTurn.LaneUse.Shared)
            load = SolveLoad(value => straightInRight ? value * rightSaturation : 0);

        var leftOnShared = through <= demandThreshold ? leftShareWithoutThrough : LeftOnShared(load);
        var throughOnLeft = ThroughOnLeft(load);
        var remainingLeft = left - leftOnShared;
        var result = new List<SignalLaneDemand>();
        for (var index = 0; index < lanes.Count; index++)
        {
            var number = index + 1;
            var type = lanes[index].Turns;
            if (type == All)
            {
                var useLeft = throughOnLeft <= demandThreshold && leftOnShared > demandThreshold;
                var useThrough = leftOnShared <= demandThreshold && (leftLanes.Length == 1 || throughOnLeft > demandThreshold);
                var assignedLeft = leftLanes.Length == 1 ? leftOnShared :
                    leftOnShared * (saturation[index] / LeftEquivalent(approach, number)) / leftSharedSaturation;
                var assignedThrough = leftLanes.Length == 1 ? throughOnLeft : throughOnLeft * saturation[index] / throughSharedSaturation;
                result.Add(new(number, useThrough ? SignalTurn.Through : useLeft ? SignalTurn.Left : All,
                    useLeft ? 0 : assignedThrough, 0, null, Left: useThrough ? 0 : assignedLeft));
            }
            else if (index == rightLane)
            {
                var assigned = straightInRight ? load * rightSaturation : use == SignalRightTurn.LaneUse.Shared ? rightThrough(load) : 0;
                var green = use == SignalRightTurn.LaneUse.Shared
                    ? approach.ProhibitRightOnRed ? right : SignalRightTurn.GreenRightDemand(cycle, assigned, right, storage)
                    : (double?)null;
                var turns = straightInRight ? SignalTurn.Through : use == SignalRightTurn.LaneUse.Shared ? ThroughRight : SignalTurn.Right;
                result.Add(new(number, turns, assigned, straightInRight ? 0 : right, green));
            }
            else
            {
                var straight = type == SignalTurn.Through ? load * saturation[index] : 0;
                var turning = type == SignalTurn.Left && index != unassignedLeftLane
                    ? remainingLeft * saturation[index] / LeftEquivalent(approach, number) / leftOnly : 0;
                result.Add(new(number, type, straight, type == SignalTurn.Right ? right : 0, null, Left: turning)
                { ExcludedFromDelay = index == unassignedLeftLane });
            }
        }
        if (use == SignalRightTurn.LaneUse.Separate)
            result.Add(new(lanes.Count + 1, SignalTurn.Right, 0, right, null, Auxiliary: true)
            { BetaNominalBayGreenOnly = betaNominalBayGreenOnly });
        return result;
    }

    private static double PartitionVolume(double total, double part, double whole)
    {
        var assigned = total * part / whole;
        return total == Math.Truncate(total) ? Math.Round(assigned) : assigned;
    }

    private static Dictionary<int, double> ObservedVolumes(SignalApproach approach, List<SignalLaneDemand> lanes)
    {
        var counts = lanes.ToDictionary(l => l.Lane, _ => 0d);
        void Distribute(SignalVolume volume, Func<SignalLaneDemand, double> demand)
        {
            if (volume.Total == 0) return;
            var total = lanes.Sum(demand);
            if (total == 0) return;
            double accumulated = 0;
            var previous = 0d;
            foreach (var lane in lanes)
            {
                accumulated += demand(lane);
                var count = PartitionVolume(volume.Total, accumulated, total);
                counts[lane.Lane] += count - previous;
                previous = count;
            }
        }
        Distribute(approach.Left, l => l.Left);
        Distribute(approach.Through, l => l.Through);
        Distribute(approach.Right, l => l.Right);
        return counts;
    }

    // Table 8-28 connects lane types when they share any effective travel direction.
    private static List<CapacityRow[]> LaneGroups(CapacityRow[] rows)
    {
        var groups = new List<CapacityRow[]>();
        var remaining = rows.Where(row => row.ThroughRoutes == SignalThroughRoutes.None).ToList();
        groups.AddRange(rows.Where(row => row.ThroughRoutes != SignalThroughRoutes.None).Select(row => new[] { row }));
        while (remaining.Count > 0)
        {
            var turns = remaining[0].Turns;
            SignalTurn previous;
            do
            {
                previous = turns;
                foreach (var row in remaining)
                    if ((row.Turns & turns) != 0) turns |= row.Turns;
            } while (turns != previous);
            groups.Add(remaining.Where(r => (r.Turns & turns) != 0).ToArray());
            remaining.RemoveAll(r => (r.Turns & turns) != 0);
        }
        return groups;
    }

    private static CapacityRow AggregateCapacity(CapacityRow[] rows) => rows.Length == 1 ? rows[0] : rows[0] with
    {
        Turns = rows.Aggregate(SignalTurn.None, (turns, row) => turns | row.Turns),
        Lanes = rows.SelectMany(r => r.Lanes).Order().ToArray(),
        Volume = rows.Sum(r => r.Volume), Demand = rows.Sum(r => r.Demand),
        Queue = rows.Sum(r => r.Queue), Capacity = rows.Sum(r => r.Capacity), Saturation = rows.Sum(r => r.Saturation),
    };

    private sealed record DirectionFlow(SignalTurn Turn, double Demand, double Capacity, double Uniform);

    private static IEnumerable<DirectionFlow> DirectionFlows(CapacityRow row, double uniform = 0)
    {
        if (row.Turns == SignalTurn.UTurn)
        {
            yield return new(SignalTurn.UTurn, row.Demand, row.Capacity, uniform);
            yield break;
        }
        if (row.Right is not null)
        {
            foreach (var movements in row.Right.Movements.GroupBy(m => m.Turn))
            {
                var demand = movements.Sum(m => m.Demand);
                yield return new(movements.Key, demand, movements.Sum(m => m.Capacity),
                    demand > 0 ? movements.Sum(m => m.Demand * m.UniformDelay) / demand :
                    row.Right.Dedicated ? movements.Single().UniformDelay : 0);
            }
            yield break;
        }

        var leftFraction = row.Turns == SignalTurn.Left ? 1 : row.Demand > 0 ? row.LeftDemand / row.Demand : 0;
        var leftCapacity = row.LeftCapacity ?? row.Capacity * leftFraction;
        if (row.Turns.HasFlag(SignalTurn.Left))
            yield return new(SignalTurn.Left, row.LeftDemand, leftCapacity, uniform);
        if (row.Turns.HasFlag(SignalTurn.Through))
            yield return new(SignalTurn.Through, row.Demand - row.LeftDemand,
                row.LeftCapacity.HasValue ? row.Capacity - leftCapacity : row.Capacity * (1 - leftFraction), uniform);
    }
}
