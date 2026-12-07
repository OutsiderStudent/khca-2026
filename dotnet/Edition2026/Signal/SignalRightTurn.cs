namespace Khcm.Edition2026;

public sealed record SignalRightGeometry(double AuxiliaryMetres, double IslandMetres, double? AuxiliaryLaneMetres,
    bool ThroughMarking = false, double AuxiliaryInitialQueue = 0, double? AuxiliaryLaneWidth = null)
{
    public double StorageMetres => Math.Max(AuxiliaryMetres, IslandMetres);
}

public sealed record SignalRightTiming(double PedestrianGreenStart, double PedestrianGreenDuration, double StorageMetres = 0,
    SignalRightGeometry? Geometry = null)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool NoPedestrianConflict { get; init; }
}
public sealed record SignalKhcsExclusiveRightStorage(double AuxiliaryMetres, double IslandMetres, bool HasIsland);
public sealed record SignalRightMovement(string Name, double EffectiveGreen, double Capacity, double Demand, double UniformDelay,
    SignalTurn Turn = SignalTurn.Right, double? AccessDelay = null, double? KhcsDisplayedCapacity = null,
    double ProgressionFactor = 1)
{
    public double? PotentialCapacity { get; init; }
    public double? AnalysisWindow { get; init; }
    public double? NominalSaturationFlow { get; init; }
}
public sealed record SignalRightDelayComponents(double EffectiveGreen, double UniformDelay, double IncrementalDelay, double QueueDelay);
public sealed record SignalRightResult(int Condition, IReadOnlyList<SignalRightMovement> Movements, int? Subcondition = null,
    bool Dedicated = false, double? KhcsLaneGroupDemand = null, bool GreenOnly = false)
{
    public SignalRightDelayComponents? KhcsGreenDelay { get; init; }
    public SignalRightDelayComponents? KhcsRedDelay { get; init; }
    internal double BetaDivertedGreenRightDemand { get; init; }
    public double Capacity => Movements.Sum(m => m.Capacity);
    public string ConditionLabel => Dedicated ? "전용신호" : GreenOnly ? "적색 우회전 금지" :
        Subcondition is int sub ? $"{Condition}-{sub}" : Condition.ToString();
    public double UniformDelay
    {
        get
        {
            var demand = Movements.Sum(m => m.Demand);
            return demand > 0 ? Movements.Sum(m => m.Demand * m.UniformDelay) / demand : 0;
        }
    }
}

internal static class SignalRightTurn
{
    internal sealed record Times(double Early, double Late, double Green, double Pedestrian);

    internal static bool HasSeparateThroughGreens(SignalInput input, SignalApproach approach) =>
        approach.RightTiming is not null && ThroughGreenStarts(input, approach.Direction).Skip(1).Any();

    private static IEnumerable<int> ThroughGreenStarts(SignalInput input, SignalDirection direction)
    {
        var stages = input.Stages;
        for (var i = 0; i < stages.Count; i++)
            if (stages[i].For(direction).HasFlag(SignalTurn.Through) &&
                !SignalAnalysis.ThroughGreenContinues(stages, direction, (i + stages.Count - 1) % stages.Count))
                yield return i;
    }

    internal static void ValidateSeparateThroughGreens(SignalInput input, SignalApproach approach)
    {
        var cycle = input.Cycle;
        var timing = approach.RightTiming!;
        if (!double.IsFinite(timing.StorageMetres) || timing.StorageMetres < 0 ||
            !double.IsFinite(timing.PedestrianGreenStart) || timing.PedestrianGreenStart < 0 ||
            timing.PedestrianGreenStart >= cycle || !double.IsFinite(timing.PedestrianGreenDuration) ||
            timing.PedestrianGreenDuration <= 0 || timing.PedestrianGreenDuration >= cycle)
            throw new InvalidDataException($"{SignalAnalysis.DirectionName(approach.Direction)} 우회전의 대기공간과 주기 내 보행녹색을 확인하세요.");

        var start = 0d;
        foreach (var stage in input.Stages)
        {
            if (stage.For(approach.Direction).HasFlag(SignalTurn.Through))
            {
                var pedestrianStart = (timing.PedestrianGreenStart - start + cycle) % cycle;
                var clearanceEnd = stage.Green + Math.Max(stage.Yellow, input.Extension);
                if (pedestrianStart + 1e-8 < clearanceEnd || pedestrianStart + timing.PedestrianGreenDuration > cycle + 1e-8)
                    throw new InvalidDataException($"{SignalAnalysis.DirectionName(approach.Direction)} 우회전의 보행녹색이 직진 녹색 또는 황색과 겹칩니다.");
            }
            start += stage.Green + stage.Yellow + stage.AllRed;
        }
    }

    internal static Times GetTimes(SignalInput input, SignalApproach approach, bool compareKhcsBeta = false)
    {
        var cycle = input.Cycle;
        var direction = approach.Direction;
        var timing = approach.RightTiming ?? throw Error("보행녹색 시작과 지속시간을 입력하세요.");
        if (SignalCrosswalk.AssignedGreen(input, approach) is not null &&
            input.Stages.Any(stage => stage.PedestrianCrossings?.Contains(direction) == true &&
                stage.For(direction).HasFlag(SignalTurn.Through)))
            throw Error("선택한 보행 현시가 같은 접근로의 직진 녹색과 겹칩니다.");
        var starts = ThroughGreenStarts(input, direction).Take(2).ToArray();
        var separateGreens = starts.Length > 1;
        if (separateGreens && !compareKhcsBeta)
            throw Error("편람 표 8-40의 적색 우회전 산정은 직진 녹색 한 구간을 전제로 합니다. 현시는 저장·교환할 수 있습니다.");
        if (!double.IsFinite(timing.StorageMetres) || timing.StorageMetres < 0)
            throw Error("도류화 대기공간은 0 이상의 길이(m)를 입력하세요.");
        if (timing.NoPedestrianConflict)
        {
            // Older project files may retain crosswalk geometry and an explicit no-conflict
            // setting together. The explicit right-turn setting takes precedence.
            if (timing.PedestrianGreenDuration != 0)
                throw Error("보행녹색 차단이 없는 우회전에는 보행녹색 지속시간을 입력할 수 없습니다.");
            // Without a pedestrian signal the model uses one continuous red window.
            var greenWithoutCrosswalk = starts.Length > 0
                ? SignalAnalysis.EffectiveGreen(input, direction, SignalTurn.Through) : 0;
            return new(0, Math.Max(0, cycle - greenWithoutCrosswalk), greenWithoutCrosswalk, 0);
        }
        if (!double.IsFinite(timing.PedestrianGreenStart) || timing.PedestrianGreenStart < 0 ||
            timing.PedestrianGreenStart >= cycle || !double.IsFinite(timing.PedestrianGreenDuration) ||
            timing.PedestrianGreenDuration <= 0)
            throw Error("보행녹색 시작은 주기 안의 초, 지속시간은 0보다 큰 값으로 입력하세요.");
        if (starts.Length == 0)
        {
            if (approach.Lanes.Any(lane => lane.Turns.HasFlag(SignalTurn.Through)) ||
                timing.PedestrianGreenStart + timing.PedestrianGreenDuration > cycle + 1e-8)
                throw Error("직진 녹색 또는 주기 내 보행녹색을 확인하세요.");
            // With no vehicle green the pedestrian service and the available red window
            // are the only two intervals. Apply the same start boundary correction.
            return new(0, Math.Min(cycle, cycle - timing.PedestrianGreenDuration + input.StartupLoss),
                0, timing.PedestrianGreenDuration);
        }
        var stages = input.Stages;
        var last = starts[0];
        var displayedGreen = stages[last].Green;
        while (SignalAnalysis.ThroughGreenContinues(stages, direction, last))
        {
            displayedGreen += stages[last].Yellow;
            last = (last + 1) % stages.Count;
            displayedGreen += stages[last].Green;
        }
        var greenEnd = (stages.Take(starts[0]).Sum(s => s.Green + s.Yellow + s.AllRed) + displayedGreen) % cycle;
        if (separateGreens)
        {
            // The beta collapses separate greens and measures from the last
            // through phase in stored order, including after a cycle-origin change.
            last = Enumerable.Range(0, stages.Count).Last(i => stages[i].For(direction).HasFlag(SignalTurn.Through));
            displayedGreen = SignalAnalysis.DisplayedGreen(input, direction, SignalTurn.Through);
            greenEnd = stages.Take(last).Sum(stage => stage.Green + stage.Yellow + stage.AllRed) + stages[last].Green;
        }
        var beforePedestrian = (timing.PedestrianGreenStart - greenEnd + cycle) % cycle;
        if (separateGreens)
            beforePedestrian = Math.Min(beforePedestrian, cycle - displayedGreen - timing.PedestrianGreenDuration);
        var remainingRed = cycle - displayedGreen - beforePedestrian - timing.PedestrianGreenDuration;
        if ((!separateGreens && beforePedestrian + 1e-8 < Math.Max(stages[last].Yellow, input.Extension)) ||
            beforePedestrian < 0 || remainingRed < -1e-8)
            throw Error("보행녹색은 직진 현시의 황색 종료 뒤부터 다음 녹색 시작 전까지에 배치하세요.");
        var green = displayedGreen - input.StartupLoss + input.Extension;
        if (green <= 0) throw Error("유효 녹색시간이 0초 이하입니다.");
        return new(Math.Max(0, beforePedestrian - input.Extension), Math.Max(0, remainingRed) + input.StartupLoss,
            green, timing.PedestrianGreenDuration);

        InvalidDataException Error(string message) =>
            new($"{SignalAnalysis.DirectionName(direction)} 우회전 차로 · {message}");
    }

    internal static double BetaDedicatedDemand(double cycle, double throughGreen, double demand)
    {
        // The dedicated signal has no red turns. The beta still starts its lane iteration at the through-green share.
        return BetaGreenOnlyDemand(cycle, throughGreen, demand, 0);
    }

    internal static (double First, double Second) BetaDampedDemand(double assigned, double target,
        double otherAssigned = 0, double otherTarget = 0, Func<double, double>? predictOther = null)
        => BetaDampedDemand(assigned, target, out _, 0, otherAssigned, otherTarget, predictOther);

    internal static (double First, double Second) BetaDampedDemand(double assigned, double target,
        out int iterations, int minimumIterations, double otherAssigned = 0, double otherTarget = 0,
        Func<double, double>? predictOther = null)
    {
        const double convergence = .001;
        iterations = 0;
        for (var step = 1; step < 60; step++)
        {
            iterations = step;
            var previous = assigned;
            var otherPrevious = otherAssigned;
            assigned = (previous + target) / 2;
            otherAssigned = (otherPrevious + otherTarget) / 2;
            otherTarget = predictOther?.Invoke(otherAssigned) ?? otherTarget;
            if (step >= minimumIterations && Math.Abs(assigned - previous) <= convergence && Math.Abs(target - assigned) <= convergence &&
                Math.Abs(otherAssigned - otherPrevious) <= convergence && Math.Abs(otherTarget - otherAssigned) <= convergence) break;
        }
        return ((assigned + target) / 2, (otherAssigned + otherTarget) / 2);
    }

    // KHCM 2026 §3.4.2.1 and Table 8-12 give one entry window for the right arrow.
    // Equation 8-5 uses the full cycle to account for waiting outside that window.
    internal static SignalRightResult EvaluateDedicated(double cycle, double green, double demand, double saturation, double? uniformDelay = null)
    {
        var capacity = saturation * green / cycle;
        return new(0, [new SignalRightMovement("전용신호 녹색 우회전", green, capacity, demand, uniformDelay ?? Uniform(cycle, green, demand / capacity))
            { PotentialCapacity = capacity, AnalysisWindow = cycle, NominalSaturationFlow = saturation }],
            Dedicated: true);
    }

    // KHCM 2026 tables 8-41 to 8-44. Volumes are expressed at the full-cycle hourly rate.
    internal static SignalRightResult Evaluate(double cycle, Times times, double demand, double redSaturation, double greenSaturation,
        bool dampGreenDemand = false, bool allocateFreeRightArrivalsOnRed = false)
    {
        if (times.Green == 0)
        {
            var capacity = redSaturation * times.Late / cycle;
            var delay = 5 + Uniform(cycle, times.Late, demand / capacity);
            return new(demand <= capacity ? 1 : 3,
                [new("후행 적색 우회전", times.Late, capacity, demand, delay)
                { PotentialCapacity = capacity, AnalysisWindow = cycle, NominalSaturationFlow = redSaturation }]);
        }
        var earlyCapacity = redSaturation * times.Early / cycle;
        var lateCapacity = redSaturation * times.Late / cycle;
        var greenCapacity = greenSaturation * times.Green / cycle;
        var condition = demand <= redSaturation * times.Late / (times.Pedestrian + times.Late)
            ? 1 : demand <= redSaturation ? 2 : 3;
        var earlyDemand = Math.Min(earlyCapacity, demand * times.Early / cycle);
        var lateDemand = condition != 1 ? lateCapacity : allocateFreeRightArrivalsOnRed
            ? demand - earlyDemand : demand * (times.Pedestrian + times.Late) / cycle;
        var greenDemand = Math.Max(0, demand - earlyDemand - lateDemand);
        if (dampGreenDemand)
            // KHCS iterates the through-green share and adds green demand carried over from red.
            greenDemand = BetaDampedDemand(greenDemand - demand * times.Green / cycle, greenDemand).First;
        const double redDeceleration = 5;
        const double greenDeceleration = 4;
        var earlyDelay = redDeceleration;
        var greenDelay = greenDeceleration;
        double lateDelay;
        if (condition == 1)
        {
            var adjusted = times.Pedestrian + times.Late - redDeceleration;
            lateDelay = times.Late > 0 ? redDeceleration + Uniform(adjusted, times.Late, demand * adjusted / (times.Late * redSaturation)) : 0;
        }
        else
        {
            var adjusted = cycle * greenDemand / demand;
            var earlySpillTime = condition == 3 ? Math.Max(0, times.Early - cycle * earlyDemand / demand) : 0;
            earlyDelay = (redDeceleration + Math.Max(redDeceleration, earlySpillTime)) / 2;
            lateDelay = Math.Max(0, .5 * (earlySpillTime + times.Pedestrian + adjusted - times.Green));
            greenDelay = Uniform(adjusted, times.Green, greenDemand / greenCapacity);
        }

        return new(condition,
        [
            new SignalRightMovement("선행 적색 우회전", times.Early, earlyCapacity, earlyDemand, earlyDelay)
                { PotentialCapacity = earlyCapacity, AnalysisWindow = times.Early, NominalSaturationFlow = redSaturation },
            new SignalRightMovement("후행 적색 우회전", times.Late, lateCapacity, lateDemand, lateDelay)
                { PotentialCapacity = lateCapacity, AnalysisWindow = times.Pedestrian + times.Late, NominalSaturationFlow = redSaturation },
            new SignalRightMovement("녹색 우회전", times.Green, greenCapacity, greenDemand, greenDelay)
                { PotentialCapacity = greenCapacity, AnalysisWindow = times.Green, NominalSaturationFlow = greenSaturation },
        ]);
    }

    internal static SignalRightResult EvaluateBetaMultipleExclusiveRight(double cycle, Times times, double demand,
        double totalSaturation, double firstLaneSaturation, int laneCount, bool hasThroughLane)
    {
        const double stopDelay = 5;
        // KHCS uses the first red-turn lane's rate for allocation on every lane.
        // It displays the combined capacity using each lane's own saturation flow.
        var allocationSaturation = firstLaneSaturation / 2 * laneCount;
        var freeArrival = demand <= allocationSaturation * times.Late / (times.Pedestrian + times.Late);
        var earlyRate = Math.Min(demand, allocationSaturation) * laneCount;
        if (freeArrival) earlyRate = Math.Min(earlyRate, allocationSaturation);
        var greenCapacity = totalSaturation / 1.2 * times.Green / cycle;
        var green = hasThroughLane
            ? demand * times.Green / (times.Green + laneCount * (cycle - times.Green)) : 0;
        // The beta reserves the green share before allocating the remaining arrivals on red.
        var early = Math.Min(demand - green, earlyRate * times.Early / cycle);
        var adjusted = times.Pedestrian + times.Late - stopDelay;
        var arrivalGreen = demand > 0 ? cycle * green / demand : 0;
        var earlySpill = demand > allocationSaturation ? Math.Max(0, times.Early - cycle * early / (laneCount * demand)) : 0;
        var late = demand - green - early;
        var earlyDelay = late > 0 ? .5 * (stopDelay + Math.Max(stopDelay, earlySpill)) : stopDelay;
        var lateDelay = freeArrival && times.Late > 0
            ? stopDelay + Uniform(adjusted, times.Late, demand * adjusted / (times.Late * allocationSaturation))
            : Math.Max(0, .5 * (earlySpill + times.Pedestrian + arrivalGreen - times.Green));
        var greenDelay = freeArrival || green == 0 ? 4 : Uniform(arrivalGreen, times.Green, green / greenCapacity);
        return new(freeArrival ? 1 : 2,
        [
            new("선행 적색 우회전", times.Early, totalSaturation / 2 * times.Early / cycle, early, earlyDelay),
            new("후행 적색 우회전", times.Late, totalSaturation / 2 * times.Late / cycle, late, lateDelay),
            new("녹색 우회전", times.Green, greenCapacity, green, greenDelay),
        ], KhcsLaneGroupDemand: green + (demand - green) / laneCount);
    }

    internal static SignalRightResult EvaluateBetaExclusiveWithUTurn(double cycle, Times times, double demand, double baseFlow)
    {
        const double redStop = 5, greenStop = 4;
        var redSaturation = baseFlow / 2;
        var greenCapacity = baseFlow / 1.2 * times.Green / cycle;
        var condition = demand > redSaturation ? 3 :
            demand > redSaturation * times.Late / (times.Pedestrian + times.Late) ? 2 : 1;
        // The exclusive lane starts with the straight-green fraction and sends red overflow back to green.
        var redDemand = demand - demand * times.Green / cycle;
        var earlyWindow = times.Early > 0 ? times.Early : Math.Max(0, cycle - times.Green - times.Pedestrian);
        var earlyArrivals = Math.Min(demand, redSaturation) * earlyWindow / cycle;
        if (condition >= 2) redDemand = Math.Min(redDemand, earlyArrivals + redSaturation * times.Late / cycle);
        var earlyDemand = Math.Min(redDemand, earlyArrivals);
        var lateDemand = redDemand - earlyDemand;
        var greenDemand = demand - redDemand;
        var adjustedGreenCycle = demand > 0 ? cycle * greenDemand / demand : 0;
        var greenDelay = condition == 1 || greenDemand == 0 ? greenStop :
            Uniform(adjustedGreenCycle, times.Green, greenDemand / greenCapacity);
        var earlyDelay = redStop;
        var lateDelay = redStop;
        if (lateDemand > 0)
        {
            if (condition == 1)
            {
                var adjusted = times.Pedestrian + times.Late - redStop;
                if (times.Late > 0 && adjusted > 0)
                    lateDelay += Uniform(adjusted, times.Late, demand * adjusted / (times.Late * redSaturation));
            }
            else
            {
                var overflow = condition == 3 ? times.Early - cycle * earlyDemand / demand : 0;
                earlyDelay = .5 * (redStop + Math.Max(redStop, overflow));
                lateDelay = Math.Max(0, .5 * (overflow + times.Pedestrian + adjustedGreenCycle - times.Green));
            }
        }
        return new(condition,
        [
            new("선행 적색 우회전", times.Early, redSaturation * times.Early / cycle, earlyDemand, earlyDelay),
            new("후행 적색 우회전", times.Late, redSaturation * times.Late / cycle, lateDemand, lateDelay),
            new("녹색 우회전", times.Green, greenCapacity, greenDemand, greenDelay),
        ]);
    }

    internal static SignalRightResult EvaluateBetaPromotedBay(double cycle, Times times, double demand, double laneSaturation,
        double adjacentSaturation)
    {
        var redSaturation = laneSaturation / 2;
        // KHCS divides demand using both red entry lanes, but computes the bay's delay
        // group capacity using one red entry lane.
        var exclusive = Evaluate(cycle, times, demand, 2 * redSaturation, laneSaturation / 1.2);
        var early = exclusive.Movements[0];
        var late = exclusive.Movements[1];
        var displayedScale = (laneSaturation + adjacentSaturation) / (2 * laneSaturation);
        // The beta uses the adjacent lane's red discharge rate to evaluate late arrivals
        // in conditions 1 and 2, even though it allocates flow using the bay's rate.
        var lateDelay = exclusive.Condition switch
        {
            1 => SharedLateDelay(cycle, times, demand, adjacentSaturation / 2, late.Demand).Delay,
            2 => times.Pedestrian + .5 * cycle * late.Demand * (2 / adjacentSaturation - 1 / demand),
            _ => late.UniformDelay,
        };
        return exclusive with
        {
            Movements =
            [
                early with { Capacity = early.Capacity / 2, KhcsDisplayedCapacity = early.Capacity * displayedScale },
                late with { Capacity = late.Capacity / 2, UniformDelay = lateDelay, KhcsDisplayedCapacity = late.Capacity * displayedScale },
                exclusive.Movements[2],
            ],
        };
    }

    internal static SignalRightResult EvaluateBetaRedOnly(double cycle, Times times, double demand, double laneSaturation,
        bool displayUnusedGreen = false, double? auxiliarySaturation = null, bool includeUnusedGreenInCapacity = false)
    {
        const double stopDelay = 5;
        var redSaturation = laneSaturation / 2;
        var early = Math.Min(demand, redSaturation) * times.Early / cycle;
        var late = demand - early;
        var adjusted = times.Pedestrian + times.Late - stopDelay;
        var freeRedArrival = demand <= redSaturation * times.Late / (times.Pedestrian + times.Late);
        var spill = demand > redSaturation ? Math.Max(0, times.Early - cycle * early / demand) : 0;
        var earlyDelay = (stopDelay + Math.Max(stopDelay, spill)) / 2;
        var lateDelay = demand == 0 ? stopDelay : freeRedArrival
            ? stopDelay + Uniform(adjusted, times.Late, demand * adjusted / (times.Late * redSaturation))
            : Math.Max(0, .5 * (spill + times.Pedestrian - times.Green));
        var displayRedSaturation = redSaturation + (auxiliarySaturation ?? 0) / 2;
        var displayGreenSaturation = (displayUnusedGreen ? laneSaturation : 0) + (auxiliarySaturation ?? 0);
        // An empty auxiliary lane contributes its nominal capacity to the upstream saturation estimate.
        var auxiliaryRedFlow = (auxiliarySaturation ?? 0) / 2;
        var greenCapacity = (includeUnusedGreenInCapacity ? displayGreenSaturation : auxiliarySaturation ?? 0) / 1.2 * times.Green / cycle;
        return new(3,
        [
            new("선행 적색 우회전", times.Early, early + auxiliaryRedFlow * times.Early / cycle, early, earlyDelay,
                KhcsDisplayedCapacity: displayRedSaturation * times.Early / cycle),
            new("후행 적색 우회전", times.Late, late + auxiliaryRedFlow * times.Late / cycle, late, lateDelay,
                KhcsDisplayedCapacity: displayRedSaturation * times.Late / cycle),
            new("녹색 우회전", times.Green, greenCapacity, 0, 4,
                KhcsDisplayedCapacity: displayGreenSaturation > 0 ? displayGreenSaturation / 1.2 * times.Green / cycle : null),
        ], freeRedArrival ? 1 : demand <= redSaturation ? 2 : 3);
    }

    internal static SignalRightResult EvaluateBetaRedOnlyWithExclusiveTail(double cycle, Times times, double demand,
        double sharedSaturation, double tailSaturation)
    {
        const double stopDelay = 5;
        var sharedRed = sharedSaturation / 2;
        var tailRed = tailSaturation / 2;
        var early = Math.Min(demand, sharedRed) * times.Early / cycle;
        var red = (demand * times.Early + Math.Min(demand * (times.Pedestrian + times.Late), sharedRed * times.Late)) / cycle;
        var late = red - early;
        var green = demand - red;
        var adjusted = times.Pedestrian + times.Late - stopDelay;
        var totalRedSaturation = sharedRed + tailRed;
        var freeArrival = demand <= totalRedSaturation * times.Late / (times.Pedestrian + times.Late);
        var spill = demand > totalRedSaturation ? Math.Max(0, times.Early - cycle * early / demand) : 0;
        var earlyDelay = .5 * (stopDelay + Math.Max(stopDelay, spill));
        var lateDelay = freeArrival && times.Late > 0
            ? stopDelay + Uniform(adjusted, times.Late, demand * adjusted / (times.Late * totalRedSaturation))
            : Math.Max(0, .5 * (times.Pedestrian + spill + cycle * green / demand - times.Green));
        return new(3,
        [
            new("선행 적색 우회전", times.Early, early + tailRed * times.Early / cycle, early, earlyDelay,
                KhcsDisplayedCapacity: totalRedSaturation * times.Early / cycle),
            new("후행 적색 우회전", times.Late, late + tailRed * times.Late / cycle, late, lateDelay,
                KhcsDisplayedCapacity: totalRedSaturation * times.Late / cycle),
            new("녹색 우회전", times.Green, tailSaturation / 1.2 * times.Green / cycle, green, 4),
        ]) { BetaDivertedGreenRightDemand = green };
    }

    internal static SignalRightResult EvaluateBetaEmptyRight(double cycle, Times times, double laneSaturation)
    {
        var result = Evaluate(cycle, times, 0, laneSaturation / 2, laneSaturation / 1.2);
        return result with { Movements = [result.Movements[0], result.Movements[1] with { UniformDelay = 5 }, result.Movements[2]] };
    }

    internal static SignalRightResult EvaluateBetaUnassignedRight(double cycle, Times times, double saturation,
        double? auxiliarySaturation = null, bool useAuxiliaryRedCapacity = false)
    {
        var red = times.Early + times.Late;
        var redCapacity = auxiliarySaturation is double baySaturation
            ? (useAuxiliaryRedCapacity ? baySaturation : saturation) / 2 * red / cycle : 0;
        var displayedRedCapacity = ((saturation + (auxiliarySaturation ?? 0)) / 2) * red / cycle;
        var greenCapacity = (saturation + (auxiliarySaturation ?? 0)) / 1.2 * times.Green / cycle;
        return new(0,
        [
            new("적색 우회전", red, redCapacity, 0, 5, KhcsDisplayedCapacity: displayedRedCapacity),
            new("녹색 우회전", times.Green, greenCapacity, 0, 4, KhcsDisplayedCapacity: greenCapacity),
        ]);
    }

    internal static SignalRightResult EvaluateBetaReclassifiedRight(double cycle, Times times, double demand, double laneSaturation,
        double? auxiliarySaturation, bool hasStorage)
    {
        var redSaturation = laneSaturation / 2;
        if (times.Late <= 0)
            throw new InvalidDataException("우회전 전용으로 바뀐 공용차로의 적색 대기수요 조건은 KHCS 베타 대조가 필요합니다.");

        // With straight flow removed, the beta iterates toward the unblocked green share,
        // then normalizes it together with the red share when that share is assigned to two lanes.
        var unblockedGreen = demand * times.Green / cycle;
        var estimatedGreen = hasStorage ? 0 : unblockedGreen;
        for (var count = 1; count < 60; count++)
        {
            estimatedGreen = (estimatedGreen + unblockedGreen) / 2;
            if (unblockedGreen - estimatedGreen <= .001) break;
        }
        estimatedGreen = (estimatedGreen + unblockedGreen) / 2;
        var unblockedRed = demand - unblockedGreen;
        var auxiliaryLane = auxiliarySaturation.HasValue;
        var redLaneCount = auxiliaryLane ? 2 : 1;
        var normalization = auxiliaryLane ? demand / (estimatedGreen + 2 * unblockedRed) : 1;
        var greenDemand = estimatedGreen * normalization;
        var redPerLane = unblockedRed * normalization;
        var availableRedSaturation = redLaneCount * redSaturation;
        var condition = demand <= availableRedSaturation * times.Late / (times.Pedestrian + times.Late)
            ? 1 : demand <= availableRedSaturation ? 2 : 3;
        var earlySaturation = condition == 1 ? redSaturation : availableRedSaturation;
        // At zero early red, the beta uses the remaining vehicle-red window to allocate
        // the first red bucket. Its displayed effective times still retain the zero.
        var earlyAllocationTime = times.Early == 0 ? cycle - times.Green - times.Pedestrian : times.Early;
        var earlyDemand = Math.Min(redPerLane, Math.Min(demand, earlySaturation) * earlyAllocationTime / cycle);
        var lateDemand = redPerLane - earlyDemand;
        var carryover = condition > 1 ? Math.Max(0, lateDemand - availableRedSaturation * times.Late / cycle) : 0;
        lateDemand -= carryover;
        greenDemand += carryover;
        const double redDeceleration = 5;
        var greenCapacity = laneSaturation / 1.2 * times.Green / cycle;
        // After carryover the auxiliary lane has the greatest reported red demand.
        // The beta uses its unclassified delay case while retaining the main lane's red time split.
        var useBasicDelay = condition == 1 || (auxiliaryLane && carryover > 0);
        var spillTime = !useBasicDelay && condition == 3 ? times.Early - cycle * earlyDemand / demand : 0;
        if (times.Early > 0) spillTime = Math.Max(0, spillTime);
        var earlyDelay = (redDeceleration + Math.Max(redDeceleration, spillTime)) / 2;
        var adjustedGreenWindow = cycle * greenDemand / demand;
        var adjustedRedWindow = times.Pedestrian + times.Late - redDeceleration;
        var lateDelay = useBasicDelay
            ? redDeceleration + Uniform(adjustedRedWindow, times.Late, demand * adjustedRedWindow / (times.Late * availableRedSaturation))
            : Math.Max(0, .5 * (times.Pedestrian + spillTime + adjustedGreenWindow - times.Green));
        var mainRedDemand = earlyDemand + lateDemand;
        var addedRedDelay = (earlyDelay * earlyDemand + lateDelay * lateDemand) / mainRedDemand;
        var greenDelay = useBasicDelay ? 4 : Uniform(adjustedGreenWindow, times.Green, greenDemand / (redLaneCount * greenCapacity));
        return new(condition,
        [
            new("선행 적색 우회전", times.Early, earlyDemand, earlyDemand, earlyDelay,
                KhcsDisplayedCapacity: redSaturation * times.Early / cycle),
            new("후행 적색 우회전", times.Late, lateDemand, lateDemand, lateDelay,
                KhcsDisplayedCapacity: redSaturation * times.Late / cycle),
            .. (auxiliaryLane ? new[] { new SignalRightMovement("부가차로 적색 우회전", times.Early + times.Late, 0, redPerLane, addedRedDelay,
                KhcsDisplayedCapacity: auxiliarySaturation!.Value / 2 * (times.Early + times.Late) / cycle) } : []),
            new("녹색 우회전", times.Green, greenCapacity, greenDemand, greenDelay,
                KhcsDisplayedCapacity: greenCapacity + (auxiliarySaturation ?? 0) / 1.2 * times.Green / cycle),
        ], KhcsLaneGroupDemand: greenDemand + mainRedDemand);
    }

    internal enum LaneUse { Shared, ThroughOnly, RightOnly, Separate }

    internal static (LaneUse Use, double Through, double GreenRight) AllocateGreenOnly(double cycle, double green,
        double through, double right, double sharedSaturation, double extraThroughSaturation, double storage, bool compareKhcsBeta,
        int minimumIterations = 0)
    {
        if (right == 0) return (LaneUse.ThroughOnly, through, 0);
        var rightForBalance = compareKhcsBeta ? BetaGreenOnlyDemand(cycle, green, right, storage, out _, minimumIterations) : right;
        var weight = extraThroughSaturation / sharedSaturation;
        var remaining = through - weight * 1.2 * rightForBalance;
        // A rounded residual at exact equilibrium is zero demand, so the lane has no opposing through stream.
        var tolerance = compareKhcsBeta ? 0 : 4 * (Math.BitIncrement(through) - through);
        return remaining > tolerance ? (LaneUse.Shared, remaining / (1 + weight), right) : (LaneUse.RightOnly, 0, 0);
    }

    internal static double BetaGreenOnlyDemand(double cycle, double green, double right, double storage) =>
        BetaGreenOnlyDemand(cycle, green, right, storage, out _);

    internal static double BetaGreenOnlyDemand(double cycle, double green, double right, double storage,
        out int iterations, int minimumIterations = 0)
    {
        var initial = storage > 0 ? 0 : right * green / cycle;
        return BetaDampedDemand(initial, right, out iterations, minimumIterations).First;
    }

    internal static SignalRightResult EvaluateGreenOnly(double cycle, double green, double through, double right,
        double saturation, double otherThrough, double otherThroughCapacity, double? auxiliarySaturation, bool compareKhcsBeta,
        double sharedBranches = 0, bool betaBranchOnly = false)
    {
        if (betaBranchOnly)
        {
            // The branch uses its own green. The beta applies the unweighted
            // right-turn share to the exclusive right-turn saturation flow.
            var capacity = saturation / 1.2 * green / cycle * right / (sharedBranches + right);
            return new(0, [
                new("녹색 직진", green, 0, 0, 0, SignalTurn.Through),
                new("녹색 우회전", green, capacity, right, 4),
            ], GreenOnly: true);
        }
        if (through == 0)
        {
            var capacity = saturation / 1.2 * green / cycle;
            var uniform = compareKhcsBeta ? 4 : Uniform(cycle, green, right / capacity);
            return new(0, [new("녹색 우회전", green, capacity, right, uniform,
                KhcsDisplayedCapacity: capacity + (auxiliarySaturation ?? 0) / 1.2 * green / cycle)], GreenOnly: true);
        }
        var capacityPerDemand = saturation * green / cycle / (through + sharedBranches + 1.2 * right);
        var throughCapacity = through * capacityPerDemand;
        var rightCapacity = right * capacityPerDemand;
        var load = compareKhcsBeta ? (through + otherThrough) / (throughCapacity + otherThroughCapacity) :
            (through + right) / (throughCapacity + rightCapacity);
        var delay = Uniform(cycle, green, load);
        return new(0, [
            new("녹색 직진", green, throughCapacity, through, delay, SignalTurn.Through),
            new("녹색 우회전", green, rightCapacity, right, delay,
                KhcsDisplayedCapacity: rightCapacity + (auxiliarySaturation ?? 0) / 1.2 * green / cycle),
        ], GreenOnly: true);
    }

    internal static (LaneUse Use, double Through, double GreenRight) Allocate(double cycle, Times times,
        double through, double right, double sharedSaturation, double extraThroughSaturation, double storageMetres,
        bool compareKhcsBeta = false, double maximumSharedThrough = double.PositiveInfinity) =>
        Allocate(cycle, times, through, right, sharedSaturation, extraThroughSaturation, storageMetres,
            compareKhcsBeta, maximumSharedThrough, out _);

    internal static (LaneUse Use, double Through, double GreenRight) Allocate(double cycle, Times times,
        double through, double right, double sharedSaturation, double extraThroughSaturation, double storageMetres,
        bool compareKhcsBeta, double maximumSharedThrough, out int iterations, int minimumIterations = 0)
    {
        iterations = 0;
        if (right == 0) return (LaneUse.ThroughOnly, through, 0);
        if (through == 0 || maximumSharedThrough == 0) return (LaneUse.RightOnly, 0, 0);

        var weight = extraThroughSaturation / sharedSaturation;
        // Branches in the separate through lanes cannot enter the shared through/right lane.
        double SharedThrough(double greenRight) =>
            Math.Min(maximumSharedThrough, (through - weight * 1.2 * greenRight) / (1 + weight));

        // Table 8-24 checks the initial lane choice before solving the equilibrium.
        var initialGreenRight = storageMetres > 0 ? 0 : right * times.Green / cycle;
        var initialThrough = SharedThrough(initialGreenRight);
        var firstGreenRight = compareKhcsBeta && initialThrough > 0
            ? BetaGreenRightEstimate(cycle, times, initialThrough, right, storageMetres)
            : GreenRightDemand(cycle, initialThrough, right, storageMetres);
        if (IsUnblocked(cycle, times, initialThrough, firstGreenRight, right, sharedSaturation, storageMetres)) return (LaneUse.Separate, 0, 0);
        if (weight == 0) return (LaneUse.Shared, through, firstGreenRight);
        if ((compareKhcsBeta && initialThrough <= 0) || SharedThrough(firstGreenRight) <= 0 ||
            GreenRightDemand(cycle, SharedThrough(firstGreenRight), right, storageMetres) <= initialGreenRight)
            return (LaneUse.RightOnly, 0, 0);

        if (compareKhcsBeta)
        {
            // KHCS Beta averages each estimate with the flow it predicts before reallocating lanes.
            const double convergence = .001;
            const int maximumEstimates = 60;
            var estimate = initialGreenRight;
            var predicted = firstGreenRight;
            for (var count = 1; count < maximumEstimates; count++)
            {
                iterations = count;
                var previous = estimate;
                estimate = (estimate + predicted) / 2;
                var currentThrough = SharedThrough(estimate);
                predicted = BetaGreenRightEstimate(cycle, times, currentThrough, right, storageMetres);
                if (IsUnblocked(cycle, times, currentThrough, predicted, right, sharedSaturation, storageMetres))
                    return (LaneUse.Separate, 0, 0);
                if (count >= minimumIterations && Math.Abs(estimate - previous) <= convergence && Math.Abs(predicted - estimate) <= convergence)
                    break;
            }
            var betaThrough = SharedThrough((estimate + predicted) / 2);
            if (betaThrough <= 0) return (LaneUse.RightOnly, 0, 0);
            return (LaneUse.Shared, betaThrough, GreenRightDemand(cycle, betaThrough, right, storageMetres));
        }

        // The shared straight flow increases with total equivalent lane load, allowing a bounded solve.
        var low = 0d;
        var high = SharedThrough(0);
        while (high - low > 1e-8)
        {
            var middle = (low + high) / 2;
            var greenRight = GreenRightDemand(cycle, middle, right, storageMetres);
            if (middle > SharedThrough(greenRight)) high = middle;
            else low = middle;
        }
        var straight = (low + high) / 2;
        var green = GreenRightDemand(cycle, straight, right, storageMetres);
        return IsUnblocked(cycle, times, straight, green, right, sharedSaturation, storageMetres) ? (LaneUse.Separate, 0, 0) : (LaneUse.Shared, straight, green);
    }

    internal static bool IsUnblocked(double cycle, Times times, double straight, double greenRight, double right,
        double saturation, double storageMetres) => straight > 0 && storageMetres > 0 && straight < saturation &&
        greenRight <= right * (1 - (cycle - times.Green) / (cycle * (1 - straight / saturation))) + 1e-8;

    internal static double StorageVehicles(double metres) => metres / 7;

    internal static double GreenRightDemand(double cycle, double through, double right, double storageMetres) =>
        through <= 0 ? 0 : right * Math.Max(0, 1 - 3600 * (StorageVehicles(storageMetres) + 1) / (cycle * through));

    internal static double BetaGreenRightEstimate(double cycle, Times times, double through, double right, double storageMetres)
    {
        if (through <= 1e-12) return right * times.Green / cycle;
        // Keep vehicles per cycle and the red-to-green flow complement in the beta's iteration.
        // Near a non-convergent split, algebraic rearrangements change the last estimates.
        var arrivalsPerCycle = cycle / 3600 * through;
        var green = right * Math.Max(0, 1 - (StorageVehicles(storageMetres) + 1) / arrivalsPerCycle);
        var red = right - green;
        return right - red;
    }

    // KHCM 2026 table 8-22 and tables 8-47 to 8-62. Storage represents the effective queue space.
    internal static SignalRightResult EvaluateShared(double cycle, Times times, double through, double right,
        double baseSaturation, double storageMetres, bool compareKhcsBeta = false, double otherThroughDemand = 0,
        double otherThroughCapacity = 0, double? betaAuxiliarySaturation = null, double branchThroughDemand = 0,
        double? betaExclusiveTailSaturation = null, double left = 0, double leftEquivalent = 1,
        bool arrowOnlySharedLeft = false)
    {
        var redSaturation = baseSaturation / 2;
        var blocking = through + (compareKhcsBeta ? 0 : left);
        if (blocking <= 0) return Evaluate(cycle, times, right, redSaturation, baseSaturation / 1.2);

        const double stopDelay = 5;
        const double bypassDeceleration = 4;
        var green = GreenRightDemand(cycle, blocking, right, storageMetres);
        var beforeBlock = right - green;

        var earlyLimit = Math.Min(right, redSaturation) * times.Early / cycle;
        var lateCapacity = redSaturation * times.Late / cycle;
        var lateDemand = right * (times.Pedestrian + times.Late) / cycle;
        var lateLimit = Math.Min(lateDemand, lateCapacity);
        var early = Math.Min(earlyLimit, beforeBlock);
        var late = Math.Min(lateLimit, Math.Max(0, beforeBlock - early));
        var bypass = Math.Max(0, beforeBlock - early - late);
        if (compareKhcsBeta && bypass > 1e-8 && (storageMetres > 0 || betaExclusiveTailSaturation.HasValue))
        {
            var overflow = EvaluateBetaSharedOverflow(cycle, times, through, right, baseSaturation,
                otherThroughDemand, otherThroughCapacity, green, early, betaExclusiveTailSaturation ?? betaAuxiliarySaturation,
                branchThroughDemand);
            if (betaExclusiveTailSaturation is not double exclusiveSaturation) return overflow;
            if (overflow.Condition == 3)
            {
                // A marked exclusive lane contributes its green and red capacity to the delay group.
                // The original shared lane contributes the allocated red flow before blocking.
                var greenRight = overflow.Movements[^1];
                return overflow with
                {
                    Movements = [overflow.Movements[0],
                        .. overflow.Movements.Skip(1).SkipLast(1).Select(move => move with
                        { Capacity = move.Capacity + exclusiveSaturation / 2 * move.EffectiveGreen / cycle }),
                        greenRight with { Capacity = greenRight.KhcsDisplayedCapacity!.Value }],
                    KhcsLaneGroupDemand = null,
                    BetaDivertedGreenRightDemand = greenRight.Demand - green,
                };
            }
        }
        var earlyDelay = stopDelay;
        var lateDelay = 0d;
        var bypassDelay = 0d;
        var condition = 1;
        int? subcondition = null;
        if (bypass > 1e-8)
        {
            condition = 3;
            subcondition = lateDemand <= lateCapacity ? 1 : right <= redSaturation ? 2 : 3;
            var earlySpill = Math.Max(0, times.Early - cycle * early / right);
            earlyDelay = (stopDelay + Math.Max(stopDelay, earlySpill)) / 2;
            if (subcondition == 1)
            {
                var adjusted = times.Pedestrian + times.Late - stopDelay;
                lateDelay = times.Late > 0 ? stopDelay + Uniform(adjusted, times.Late,
                    right * adjusted / (times.Late * redSaturation)) : 0;
                bypassDelay = bypassDeceleration;
            }
            else
            {
                var waitUntilGreen = Math.Max(0, cycle - times.Green - cycle * (early + late) / right);
                lateDelay = .5 * ((subcondition == 3 ? earlySpill : 0) + times.Pedestrian + waitUntilGreen);
                bypassDelay = .5 * (waitUntilGreen + bypassDeceleration);
            }
        }
        else if (late > 1e-8)
        {
            condition = 2;
            earlyDelay = (stopDelay + Math.Max(stopDelay, times.Early - cycle * early / right)) / 2;
            (lateDelay, subcondition) = SharedLateDelay(cycle, times, right, redSaturation, late);
        }

        var equivalentBlocking = through + left * leftEquivalent;
        var greenTotal = left + through + green;
        var greenCapacity = baseSaturation * times.Green / cycle * (greenTotal / (equivalentBlocking + branchThroughDemand + 1.2 * green));
        var sharedGreenRightCapacity = greenCapacity * green / greenTotal;
        var greenSaturation = compareKhcsBeta
            ? (through + otherThroughDemand) / (greenCapacity * through / greenTotal + otherThroughCapacity)
            : greenTotal / greenCapacity;
        var greenArrivalWindow = right > 0 ? cycle * green / right : 0;
        var dischargeLoad = compareKhcsBeta ? through : equivalentBlocking;
        var queueDischarge = right > 0 ? cycle / baseSaturation * (1 - green / right) * dischargeLoad : 0;
        // In a left/right lane with arrow-only green, the left queue blocks the
        // right turn during that green. The left arrow still serves the left
        // movement and supplies the shared capacity and arrival split.
        var adjustedGreen = arrowOnlySharedLeft ? 0 : Math.Max(0, times.Green - queueDischarge);
        var greenDelay = Uniform(greenArrivalWindow, adjustedGreen, greenSaturation);
        var greenDelayAtThroughTime = Uniform(greenArrivalWindow, times.Green, greenSaturation);
        var sharedUniform = Uniform(cycle, times.Green, greenSaturation);
        var throughDelay = arrowOnlySharedLeft ? sharedUniform :
            Math.Max(0, sharedUniform - (greenDelay - greenDelayAtThroughTime) * green / blocking);
        var displayedRedSaturation = redSaturation + (betaAuxiliarySaturation ?? 0) / 2;

        // Tables 8-47, 8-51, 8-55, 8-57 and 8-59 set each red capacity to its
        // allocated flow before blocking. Elapsed red time alone gives the separate-lane capacity.
        return new(condition,
        [
            .. (left > 0 ? new[] { new SignalRightMovement("녹색 좌회전", times.Green, greenCapacity * left / greenTotal,
                left, compareKhcsBeta ? Uniform(cycle, times.Green, greenSaturation) : throughDelay, SignalTurn.Left) } : []),
            new SignalRightMovement("녹색 직진", times.Green, greenCapacity * through / greenTotal, through, throughDelay, SignalTurn.Through)
                { PotentialCapacity = greenCapacity * through / greenTotal, AnalysisWindow = cycle },
            new SignalRightMovement("선행 적색 우회전", times.Early, early, early, earlyDelay,
                KhcsDisplayedCapacity: compareKhcsBeta ? displayedRedSaturation * times.Early / cycle : null)
                { PotentialCapacity = redSaturation * times.Early / cycle, AnalysisWindow = times.Early, NominalSaturationFlow = redSaturation },
            new SignalRightMovement("후행 적색 우회전", times.Late, late, late, lateDelay,
                KhcsDisplayedCapacity: compareKhcsBeta ? displayedRedSaturation * times.Late / cycle : null)
                { PotentialCapacity = lateCapacity, AnalysisWindow = times.Pedestrian + times.Late, NominalSaturationFlow = redSaturation },
            .. (condition == 3 ? new[] { new SignalRightMovement("도류화 녹색 우회전", times.Green, bypass, bypass, bypassDelay) } : []),
            new SignalRightMovement("녹색 우회전", times.Green, sharedGreenRightCapacity, green, greenDelay,
                KhcsDisplayedCapacity: betaAuxiliarySaturation is double auxiliaryFlow
                    ? sharedGreenRightCapacity + auxiliaryFlow / 1.2 * times.Green / cycle : null)
                { PotentialCapacity = sharedGreenRightCapacity, AnalysisWindow = times.Green, NominalSaturationFlow = baseSaturation / 1.2 },
        ], subcondition);
    }

    internal static SignalRightResult EvaluateBetaTimedBranchSharedRight(double cycle, Times times, double branch,
        double right, double greenRight, double baseSaturation, double storageMetres, double? auxiliarySaturation)
    {
        var redSaturation = baseSaturation / 2;
        var auxiliaryRedSaturation = (auxiliarySaturation ?? 0) / 2;
        var redLaneCount = auxiliarySaturation.HasValue ? 2 : 1;
        var estimate = Evaluate(cycle, times, right, redLaneCount * redSaturation, baseSaturation / 1.2);
        var redRight = right - GreenRightDemand(cycle, branch, right, storageMetres);
        // KHCS rescales both movements when the last two estimates leave more than half a vehicle per hour unbalanced.
        if (Math.Abs(greenRight + redLaneCount * redRight - right) > .5)
        {
            var scale = right / (greenRight + redLaneCount * redRight);
            greenRight *= scale;
            redRight *= scale;
        }
        var earlySaturation = estimate.Condition == 1 ? redSaturation : redLaneCount * redSaturation;
        var early = Math.Min(redRight, Math.Min(right, earlySaturation) * times.Early / cycle);
        var late = redRight - early;
        var rightCapacity = baseSaturation / 1.2 * times.Green / cycle * greenRight / (branch + greenRight);
        var greenWindow = cycle * greenRight / right;
        var earlySpill = estimate.Condition == 3 ? Math.Max(0, times.Early - cycle * early / right) : 0;
        var lateDelay = estimate.Condition == 1 ? estimate.Movements[1].UniformDelay :
            Math.Max(0, .5 * (times.Pedestrian + earlySpill + greenWindow - times.Green));
        var greenDelay = estimate.Condition == 1 ? 4 : Uniform(greenWindow, times.Green, greenRight / rightCapacity);
        var auxiliary = auxiliarySaturation.HasValue
            ? new SignalRightMovement("부가차로 적색 우회전", times.Early + times.Late, 0, redRight,
                redRight > 0 ? (early * estimate.Movements[0].UniformDelay + late * lateDelay) / redRight : 5,
                KhcsDisplayedCapacity: auxiliaryRedSaturation * (times.Early + times.Late) / cycle)
            : null;
        return estimate with
        {
            Movements =
            [
                new("녹색 직진", times.Green, 0, 0, Uniform(cycle, times.Green, 0), SignalTurn.Through),
                estimate.Movements[0] with { Demand = early, Capacity = early, KhcsDisplayedCapacity = redSaturation * times.Early / cycle },
                estimate.Movements[1] with { Demand = late, Capacity = late, UniformDelay = lateDelay,
                    KhcsDisplayedCapacity = redSaturation * times.Late / cycle },
                .. (auxiliary is null ? [] : new[] { auxiliary }),
                estimate.Movements[2] with { Demand = greenRight, Capacity = rightCapacity, UniformDelay = greenDelay,
                    KhcsDisplayedCapacity = rightCapacity + (auxiliarySaturation ?? 0) / 1.2 * times.Green / cycle },
            ],
            KhcsLaneGroupDemand = auxiliary is null ? null : greenRight + redRight,
        };
    }

    private static SignalRightResult EvaluateBetaSharedOverflow(double cycle, Times times, double through, double right,
        double saturation, double otherThrough, double otherThroughCapacity, double sharedGreenRight,
        double early, double? auxiliarySaturation, double branchThroughDemand = 0)
    {
        const double redStop = 5;
        const double greenStop = 4;
        var redSaturation = saturation / 2;
        var auxiliary = auxiliarySaturation.HasValue;
        var redSaturationForDelay = auxiliary ? 2 * redSaturation : redSaturation;
        var displayedRedSaturation = redSaturation + (auxiliarySaturation ?? 0) / 2;
        var beforeBlock = right - sharedGreenRight;
        // KHCS uses uncapped arrivals during early red to determine how much flow can divert.
        var redThreshold = Math.Min(right * (times.Early + times.Pedestrian + times.Late) / cycle,
            (redSaturation * times.Late + right * times.Early) / cycle);
        var diverted = auxiliary ? Math.Max(0, beforeBlock - redThreshold) : 0;
        var late = Math.Max(0, beforeBlock - diverted - early);
        var condition = beforeBlock > redThreshold ? 3 : 2;
        var minorRedSaturated = right > redSaturationForDelay * times.Late / (times.Pedestrian + times.Late);
        var redOversaturated = right > redSaturationForDelay;
        var spill = Math.Max(0, times.Early - cycle * early / right);
        var wait = cycle - times.Green - cycle * (early + late) / right;
        var earlyDelay = condition == 3 && !redOversaturated ? redStop : (redStop + Math.Max(redStop, spill)) / 2;
        var adjustedRed = times.Pedestrian + times.Late - redStop;
        var lateDelay = condition == 2 ? SharedLateDelay(cycle, times, right, redSaturation, late).Delay :
            !minorRedSaturated ? redStop + Uniform(adjustedRed, times.Late, right * adjustedRed / (times.Late * redSaturationForDelay)) :
            Math.Max(0, .5 * (times.Pedestrian + wait + (redOversaturated ? spill : 0)));

        var saturationPerWeightedDemand = saturation / (through + branchThroughDemand + 1.2 * sharedGreenRight);
        var throughCapacity = saturationPerWeightedDemand * times.Green / cycle * through;
        var sharedRightCapacity = saturationPerWeightedDemand * times.Green / cycle * sharedGreenRight;
        var auxiliaryCapacity = (auxiliarySaturation ?? 0) / 1.2 * times.Green / cycle;
        var throughX = (through + otherThrough) / (throughCapacity + otherThroughCapacity);
        var greenRight = sharedGreenRight + diverted;
        var arrivalWindow = cycle * greenRight / right;
        var discharge = cycle / saturation * (1 - greenRight / right) * through;
        var greenRightUniform = Uniform(arrivalWindow, Math.Max(0, times.Green - discharge), throughX);
        var throughUniform = Uniform(cycle, times.Green, throughX) -
            (greenRightUniform - Uniform(arrivalWindow, times.Green, throughX)) * greenRight / through;
        var divertedDelay = right <= redSaturation * times.Late / (times.Pedestrian + times.Late)
            ? greenStop : Math.Max(0, .5 * (wait + greenStop));
        var pooledGreenUniform = greenRight > 0
            ? (sharedGreenRight * greenRightUniform + diverted * divertedDelay) / greenRight : 0;

        return new(condition,
        [
            new("녹색 직진", times.Green, throughCapacity, through, throughUniform, SignalTurn.Through),
            new("선행 적색 우회전", times.Early, early, early, earlyDelay,
                KhcsDisplayedCapacity: displayedRedSaturation * times.Early / cycle),
            new("후행 적색 우회전", times.Late, late, late, lateDelay,
                KhcsDisplayedCapacity: displayedRedSaturation * times.Late / cycle),
            new("녹색 우회전", times.Green, sharedRightCapacity, greenRight, pooledGreenUniform,
                KhcsDisplayedCapacity: sharedRightCapacity + auxiliaryCapacity),
        ], condition == 3 ? (!minorRedSaturated ? 1 : redOversaturated ? 3 : 2) : null,
            KhcsLaneGroupDemand: through + sharedGreenRight + early + late);
    }

    private static (double Delay, int Subcondition) SharedLateDelay(double cycle, Times times, double demand,
        double redSaturation, double lateDemand)
    {
        const double stopDelay = 5;
        if (lateDemand <= 0) return (stopDelay, 1);
        var arrival = cycle * lateDemand / demand;
        var release = cycle * lateDemand / redSaturation;
        return times.Pedestrian + release <= arrival
            ? (stopDelay + Uniform(arrival - stopDelay, Math.Max(0, arrival - times.Pedestrian),
                demand * (times.Pedestrian + release - stopDelay) / (redSaturation * release)), 1)
            : (.5 * (times.Pedestrian + Math.Max(stopDelay, times.Pedestrian + release - arrival)), 2);
    }

    private static double Uniform(double period, double green, double saturation)
    {
        if (period <= green) return 0;
        var ratio = green / period;
        return .5 * period * (1 - ratio) * (1 - ratio) / (1 - Math.Min(1, saturation) * ratio);
    }
}
