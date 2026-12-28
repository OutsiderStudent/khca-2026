using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

[Flags]
public enum SignalTurn { None = 0, Left = 1, Through = 2, Right = 4, UTurn = 8 }
public enum SignalDirection { Northbound, Southbound, Eastbound, Westbound,
    ExitClock1, ExitClock2, ExitClock4, ExitClock5, ExitClock7, ExitClock8, ExitClock10, ExitClock11 }
// Existing projects store the previously combined heavy count in Heavy. New entries use it for trucks.
public sealed record SignalVolume(double Cars = 0, double Heavy = 0, double Buses = 0)
{
    public double Total => Cars + Heavy + Buses;
    public double Equivalent(double phf) => (Cars + 1.8 * (Heavy + Buses)) / phf;
    internal bool ValidCounts() => Cars is >= 0 and <= 20000 && Heavy is >= 0 and <= 20000 && Buses is >= 0 and <= 20000;
    public bool IsEmpty() => Cars == 0 && Heavy == 0 && Buses == 0;
}

public sealed record SignalLane(SignalTurn Turns = SignalTurn.None, double Width = 3, double Queue = 0)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? ThroughQueue { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SignalBranchQueue? BranchQueue { get; init; }
}
public sealed record SignalBranchQueue(double Main, double Left, double Right)
{
    internal double For(SignalThroughRoutes routes) =>
        (routes.HasFlag(SignalThroughRoutes.Main) ? Main : 0) +
        (routes.HasFlag(SignalThroughRoutes.Left) ? Left : 0) +
        (routes.HasFlag(SignalThroughRoutes.Right) ? Right : 0);
}
public sealed record SignalBranchDemand(SignalVolume Left, SignalVolume Right);
public sealed record SignalKhcsOpposingLaneCounts(int Total, int Through)
{
    internal int Effective => Total == 0 ? Math.Max(1, Through) : Total;
}
public sealed record SignalApproach
{
    public SignalDirection Direction { get; init; }
    public string Name { get; init; } = "";
    public double Phf { get; init; } = 1;
    public double Grade { get; init; }
    public double? UpstreamSaturation { get; init; }
    public double? GreenArrival { get; init; }
    public double? UnassignedInitialQueue { get; init; }
    public double LeftRadius { get; init; }
    public int OpposingLanes { get; init; } = 2;
    // The desktop saves the resolved count with the mode so existing files and exchange formats keep their values.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AutomaticOpposingLanes { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SignalKhcsOpposingLaneCounts? KhcsOpposingLaneCounts { get; init; }
    public SignalVolume UTurn { get; init; } = new();
    public SignalUTurnTiming? UTurnTiming { get; init; }
    public bool DedicatedUTurnSignal { get; init; }
    public SignalVolume Left { get; init; } = new();
    public SignalVolume Through { get; init; } = new();
    public SignalBranchDemand? BranchDemand { get; init; }
    public SignalVolume Right { get; init; } = new();
    public SignalRightTiming? RightTiming { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SignalKhcsExclusiveRightStorage? KhcsExclusiveRightStorage { get; init; }
    public bool DedicatedRightSignal { get; init; }
    public bool ProhibitRightOnRed { get; init; }
    public double? KhcsRightSignalGreen { get; init; }
    public bool PermissiveLeft { get; init; }
    public bool CombinedLeft { get; init; }
    public bool LegacyRightBusLane { get; init; }
    public IReadOnlyList<SignalLane> Lanes { get; init; } = [];
    // Plan drawing only; not used by any calculation. Absent in files that never set it, so existing
    // projects read and save unchanged.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SignalApproachDrawing? Drawing { get; init; }
    // Length (m) of the crosswalk across this approach's leg (user request 2026-12-01). Drawn on the plan and used for
    // the estimated pedestrian green of the right turn that crosses it (SignalCrosswalk). Not written when 0.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public double CrosswalkMetres { get; init; }
    // Null retains the interpretation of older files. A boolean explicitly records a physical crossing.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? CrosswalkSignalized { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SignalCrosswalkTiming? SurveyedCrosswalkTiming { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool PedestrianPhasesUnassigned { get; init; }
    public SignalVolume Volume(SignalTurn movement) => movement switch
    {
        SignalTurn.Left => Left, SignalTurn.Through => Through, SignalTurn.Right => Right, SignalTurn.UTurn => UTurn,
        _ => throw new ArgumentOutOfRangeException(nameof(movement)),
    };
}
// Right-turn channelisation (slip lane with island) and the exit acceleration lane of this leg, for the plan.
// DecelerationMetres: deceleration (right-turn) lane drawn on the plan for an exclusive right-turn lane, where the
// 우회전 부가차로 of the analysis does not apply (user request 2026-11-30). Not written when 0, so files saved
// before keep their bytes.
public sealed record SignalApproachDrawing(bool Channelized = false, double AccelerationMetres = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] double DecelerationMetres = 0);
public sealed record SignalPermission(SignalDirection Direction, SignalTurn Turns);
public sealed record SignalBranchWindow(double Start, double Green);
public sealed record SignalStage
{
    public const double DefaultYellowSeconds = 3;
    public double Green { get; init; } = 30;
    public double Yellow { get; init; } = DefaultYellowSeconds;
    public double AllRed { get; init; }
    public double MinimumGreen { get; init; }
    public SignalBranchWindow? ThroughLeftWindow { get; init; }
    public SignalBranchWindow? ThroughRightWindow { get; init; }
    public IReadOnlyList<SignalBranchWindow>? AdditionalThroughLeftWindows { get; init; }
    public IReadOnlyList<SignalBranchWindow>? AdditionalThroughRightWindows { get; init; }
    public IReadOnlyList<SignalBranchWindow>? ConcurrentLeftWindows { get; init; }
    public IReadOnlyList<SignalBranchWindow>? ConcurrentRightWindows { get; init; }
    public IReadOnlyList<SignalPermission> Permissions { get; init; } = [];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<SignalDirection>? RedDuringYellow { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<SignalDirection>? ImplicitCombinedLeft { get; init; }
    public bool ShowsRedDuringYellow(SignalDirection direction) =>
        Yellow > 0 && RedDuringYellow?.Contains(direction) == true;
    // Conditional turns highlighted in the plan. Protected signal permissions are stored separately.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<SignalDirection>? HighlightedConditionalRights { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<SignalDirection>? PedestrianCrossings { get; init; }
    internal bool HasBranchWindows => ThroughLeftWindow is not null || ThroughRightWindow is not null ||
        AdditionalThroughLeftWindows is { Count: > 0 } || AdditionalThroughRightWindows is { Count: > 0 } ||
        ConcurrentLeftWindows is not null || ConcurrentRightWindows is not null;
    internal IEnumerable<SignalBranchWindow> BranchWindows(bool left)
    {
        var first = left ? ThroughLeftWindow : ThroughRightWindow;
        if (first is not null) yield return first;
        var additional = left ? AdditionalThroughLeftWindows : AdditionalThroughRightWindows;
        if (additional is not null)
            foreach (var window in additional) yield return window;
    }
    public SignalTurn For(SignalDirection direction) => Permissions.FirstOrDefault(p => p.Direction == direction)?.Turns ?? SignalTurn.None;
}
public sealed record SignalCrosswalkTiming(double Start, double Duration);
public sealed record SignalSurveyWindow(string Start, string End);
public sealed record SignalInput
{
    internal const double DefaultStartupLoss = 2.3;
    internal const double DefaultExtension = 2;

    public string Name { get; init; } = "";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CrossRoadA { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CrossRoadB { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CrossRoadC { get; init; }
    public string Surveyor { get; init; } = "";
    public string Analyst { get; init; } = "";
    public DateOnly SurveyDate { get; init; } = DateOnly.FromDateTime(DateTime.Today);
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool SurveyDateOmitted { get; init; }
    public DateOnly AnalysisDate { get; init; } = DateOnly.FromDateTime(DateTime.Today);
    public int Hour { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int HourMinute { get; init; }
    public SignalSurveyWindow? SurveyWindow { get; init; }
    public string? SinglePointSurveyTime { get; init; }
    public double StartupLoss { get; init; } = DefaultStartupLoss;
    public double Extension { get; init; } = DefaultExtension;
    // Analysis period T (hours, 표 8-66). Files without it use the handbook default 0.25.
    public double AnalysisPeriod { get; init; } = SignalAnalysis.DefaultAnalysisPeriod;
    // Walking speed (m/s) for estimated pedestrian greens; null is the general 1.0 m/s.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? PedestrianWalkingSpeed { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AutomaticPedestrianGreen { get; init; }
    public IReadOnlyList<SignalApproach> Approaches { get; init; } = [];
    public IReadOnlyList<SignalStage> Stages { get; init; } = [];
    public SignalFiveLegGeometry? FiveLegGeometry { get; init; }
    public double Cycle => Stages.Sum(s => s.Green + s.Yellow + s.AllRed);
}

public sealed record SignalTurnDelay(double? Through, double? Right);
public sealed record SignalDirectionComponents(SignalTurn Turn, double Demand, double Capacity, double UniformDelay,
    double IncrementalDelay, double QueueDelay, double Delay, double ProgressionFactor);

public sealed record SignalLaneGroup(SignalTurn Turns, int[] Lanes, double Volume, double Demand, double Green,
    double SaturationFlow, double Capacity, double Saturation, double UniformDelay, double IncrementalDelay,
    double QueueDelay, double Delay, string? Los, double ProgressionFactor = 1, SignalRightResult? RightTurn = null,
    SignalTurnDelay? SharedDelay = null, IReadOnlyList<SignalUTurnMovement>? UTurnMovements = null,
    SignalSharedUTurnResult? SharedUTurn = null, SignalThroughRoutes ThroughRoutes = SignalThroughRoutes.None)
{
    // The reported delay group may contain several supply rows with different lane assignments.
    public IReadOnlyList<SignalLaneGroup>? SupplyRows { get; init; }
    public IReadOnlyList<SignalDirectionComponents>? DirectionComponents { get; init; }
    internal IReadOnlyDictionary<SignalThroughRoutes, double>? BetaBranchDelays { get; init; }
    internal double? BetaEmptyMainThroughDelay { get; init; }
    internal SignalDirectionResult? MixedThrough { get; init; }
}
public sealed record SignalLaneDemand(int Lane, SignalTurn Turns, double Through, double Right, double? SharedGreenRight,
    bool Auxiliary = false, double Left = 0)
{
    internal bool ExcludedFromDelay { get; init; }
    internal SignalTurn AdditionalCapacity { get; init; }
    internal bool BetaNominalBayGreenOnly { get; init; }
}
public sealed record SignalDirectionResult(SignalTurn Turn, double Demand, double Capacity, double? Delay, double? ProgressionFactor = null);
public sealed record SignalApproachResult(SignalDirection Direction, string Name, double Volume, double Demand, double Capacity,
    double? Delay, string? Los, IReadOnlyList<SignalLaneGroup> Groups, IReadOnlyList<SignalLaneDemand>? LaneAllocation = null,
    IReadOnlyList<SignalDirectionResult>? Directions = null, SignalPermissiveLeftResult? PermissiveLeft = null)
{
    internal SignalFiveLegGeometry.BetaThroughSupply? BetaBranchSupply { get; init; }

    // The delay of the through traffic, weighted by its demand when several lane groups carry it.
    internal double? ThroughDelay()
    {
        if (Directions?.FirstOrDefault(item => item.Turn == SignalTurn.Through)?.Delay is { } direct) return direct;
        var groups = Groups.Where(group => group.Turns.HasFlag(SignalTurn.Through)).Select(group =>
        {
            var part = group.DirectionComponents?.FirstOrDefault(item => item.Turn == SignalTurn.Through);
            return (Demand: part?.Demand ?? group.Demand, Delay: part?.Delay ?? group.SharedDelay?.Through ?? group.Delay);
        }).ToArray();
        var demand = groups.Sum(group => group.Demand);
        return groups.Length == 1 ? groups[0].Delay : demand > 0 ? groups.Sum(group => group.Demand * group.Delay) / demand : null;
    }
    public IReadOnlyList<SignalUTurnMovement>? UngroupedUTurnMovements { get; init; }
    [JsonIgnore]
    public IReadOnlyList<SignalLaneGroup>? ReportDelayGroups { get; init; }
    [JsonIgnore]
    public SignalRightMovement? ReportSharedThrough { get; init; }
}
public readonly record struct SignalMovementDetails(double? PotentialCapacity, double? UniformDelay);

public sealed record SignalFileMovementResult(int ApproachId, string Code, double Demand, double Capacity, double Delay);
public sealed record SignalResult(double Volume, double Cycle, double? Delay, string? Los, IReadOnlyList<SignalApproachResult> Approaches)
{
    public IReadOnlyList<SignalFileMovementResult>? ImportedMovementResults { get; init; }
    // Approaches whose 좌·우 공용차로 was analysed with the 좌·직·우 procedure (편람 확장 적용).
    public IReadOnlyList<SignalDirection> LeftRightLanes { get; init; } = [];
}
public sealed record SignalTimingResult(SignalInput Input, SignalResult Original, SignalResult Candidate)
{
    public bool RequestedCycleFound { get; init; } = true;
    public string? UnavailableReason { get; init; }
}

public sealed record SignalCycleTrial(decimal Cycle, SignalTimingResult Timing);

public static partial class SignalAnalysis
{
    // Analysis period T in hours (표 8-66: 기본값 0.25시간). The delay formulas read it while an input is evaluated.
    public const double DefaultAnalysisPeriod = .25;
    [ThreadStatic] private static double? evaluatedPeriod;
    private static double Period => evaluatedPeriod ?? DefaultAnalysisPeriod;
    private const SignalTurn All = SignalTurn.Left | SignalTurn.Through;
    private const SignalTurn Lanes = All | SignalTurn.Right;
    private const SignalTurn UTurnLeft = SignalTurn.UTurn | SignalTurn.Left;
    private const SignalTurn ThroughRight = SignalTurn.Through | SignalTurn.Right;
    private static readonly SignalTurn[] Movements = [SignalTurn.Left, SignalTurn.Through];

    private static bool HasStraightLanesAndSharedRight(SignalApproach approach) =>
        approach.Lanes.Count >= 4 && approach.Lanes[0].Turns == SignalTurn.Left && approach.Lanes[^1].Turns == ThroughRight &&
        approach.Lanes.Skip(1).SkipLast(1).All(lane => lane.Turns == SignalTurn.Through);

    public static SignalResult Calculate(SignalInput input)
    {
        input = ForUniformCombinedArrival(ResolveRightCrosswalks(SignalCrosswalk.ResolveAssignedGreens(input)));
        var leftRight = LeftRightApproaches(input);
        var leftRightArrowOnly = leftRight.Where(direction => !input.Stages.Any(stage =>
            stage.For(direction).HasFlag(SignalTurn.Through))).ToArray();
        if (leftRight.Count > 0) input = AsThreeMovementLane(input, leftRight);
        Validate(input);
        input.FiveLegGeometry?.ValidateManualConcurrentPhases(input);
        input = input.FiveLegGeometry?.ApplyCommonRecordedBranches(input) ?? input;
        var result = Evaluate(input, leftRightArrowOnly: leftRightArrowOnly);
        result = input.FiveLegGeometry is { } geometry ? result with { ImportedMovementResults = geometry.MovementResults(input, result) } : result;
        return leftRight.Count == 0 ? result : result with
        {
            LeftRightLanes = leftRight,
            Approaches = result.Approaches.Select(approach => !leftRight.Contains(approach.Direction) ? approach : approach with
            {
                Groups = approach.Groups.Select(group => group.Turns == Lanes ? group with { Turns = SignalTurn.Left | SignalTurn.Right } : group).ToArray(),
            }).ToArray(),
        };
    }

    private static SignalInput ResolveRightCrosswalks(SignalInput input)
    {
        var approaches = input.Approaches.Select(approach =>
        {
            if (approach.ProhibitRightOnRed || approach.DedicatedRightSignal ||
                !approach.Lanes.Any(lane => lane.Turns.HasFlag(SignalTurn.Right))) return approach;
            var timing = approach.RightTiming ?? new SignalRightTiming(0, 0);
            if (SignalCrosswalk.HasNoPedestrianSignal(approach))
                return approach with { RightTiming = timing with
                {
                    PedestrianGreenStart = 0, PedestrianGreenDuration = 0, NoPedestrianConflict = true,
                } };
            if (input.AutomaticPedestrianGreen && approach.SurveyedCrosswalkTiming is null &&
                !approach.PedestrianPhasesUnassigned && timing is { PedestrianGreenDuration: 0, NoPedestrianConflict: false } &&
                !input.Stages.Any(stage => stage.PedestrianCrossings?.Contains(approach.Direction) == true) &&
                SignalCrosswalk.EstimatedGreen(input, approach) is { } estimate)
                return approach with { RightTiming = timing with
                {
                    PedestrianGreenStart = estimate.Start, PedestrianGreenDuration = estimate.Duration,
                } };
            return approach;
        }).ToArray();
        return input.Approaches.SequenceEqual(approaches) ? input : input with { Approaches = approaches };
    }

    // 좌·우 공용차로 (편람 확장 적용, user decision 2026-11-30). The handbook has no procedure for it (표 8-15 lists no
    // such lane; 표 8-74 gives the movements of an approach without through traffic), so a one-lane approach with
    // a left-right lane is analysed with the 좌·직·우 공용차로 procedure and no through traffic: the lane becomes
    // 좌·직·우, and every phase that opens the left turn opens the (empty) through movement with it.
    private static IReadOnlyList<SignalDirection> LeftRightApproaches(SignalInput input) => input.Approaches
        .Where(approach => approach.Lanes.Any(lane => lane.Turns == (SignalTurn.Left | SignalTurn.Right)))
        .Select(approach => approach.Direction).ToArray();

    internal static SignalInput ForCardinalExchangeValidation(SignalInput input)
    {
        input = ForUniformCombinedArrival(input);
        var leftRight = LeftRightApproaches(input);
        return leftRight.Count == 0 ? input : AsThreeMovementLane(input, leftRight);
    }

    // Example 2 specifies random arrivals (pG = G/C). A stored value equal to
    // that fraction needs no coordination correction in Appendix D.
    private static SignalInput ForUniformCombinedArrival(SignalInput input)
    {
        bool IsUniform(SignalApproach approach) => approach.CombinedLeft && approach.GreenArrival is double arrival &&
            input.Cycle > 0 && Math.Abs(arrival - DisplayedGreen(input, approach.Direction, SignalTurn.Through) / input.Cycle) <= 1e-9;
        if (!input.Approaches.Any(IsUniform)) return input;
        return input with
        {
            Approaches = input.Approaches.Select(approach => IsUniform(approach) ? approach with { GreenArrival = null } : approach).ToArray(),
        };
    }

    private static SignalInput AsThreeMovementLane(SignalInput input, IReadOnlyList<SignalDirection> directions)
    {
        if (input.FiveLegGeometry is not null)
            throw new InvalidDataException("좌·우 공용차로는 3·4지 교차로에서 분석합니다.");
        foreach (var approach in input.Approaches.Where(approach => directions.Contains(approach.Direction)))
        {
            var name = DirectionName(approach.Direction);
            if (approach.Lanes.Count != 1)
                throw new InvalidDataException($"{name} 좌·우 공용차로는 1차로 접근로에서 분석합니다(좌·직·우 공용차로 계산식에 직진 0대 적용, 편람 확장 적용).");
            if (approach.Through.Total > 0)
                throw new InvalidDataException($"{name} 좌·우 공용차로 접근로에는 직진 교통량을 입력할 수 없습니다.");
        }
        return input with
        {
            Approaches = input.Approaches.Select(approach => !directions.Contains(approach.Direction) ? approach : approach with
            {
                Lanes = approach.Lanes.Select(lane => lane with { Turns = Lanes }).ToArray(),
            }).ToArray(),
            Stages = input.Stages.Select(stage => stage with
            {
                Permissions = stage.Permissions.Select(permission =>
                    directions.Contains(permission.Direction) && permission.Turns.HasFlag(SignalTurn.Left)
                        ? permission with { Turns = permission.Turns | SignalTurn.Through } : permission).ToArray(),
            }).ToArray(),
        };
    }

    public static SignalResult CalculateKhcsBetaComparison(SignalInput input) => CalculateKhcsBetaComparison(input, false);

    private static SignalResult CalculateKhcsBetaComparison(SignalInput input, bool timingDisplay)
    {
        if (input.FiveLegGeometry is { } geometry)
        {
            if (geometry.HasExplicitProtectedPlan)
                throw new InvalidDataException("5·6지의 접근로별 보호 이동 입력은 편람 기준으로 분석하세요. KHCS 베타 비교 범위에 포함되지 않습니다.");
            Validate(input, allowUnassignedQueue: true);
            if (input.Approaches.Any(approach => approach.BranchDemand is not null || approach.UpstreamSaturation.HasValue))
                throw new InvalidDataException("5·6지 KHCS 베타 비교는 집계 교통량을 사용하는 단독현시를 지원합니다. 별도 분기 수요나 상류 포화도 직접 입력은 편람 기준으로 분석하세요.");
            var result = Evaluate(input, compareFiveLegBranchGreens: true);
            if (timingDisplay) result = KhcsTimingApproachSummary(result);
            return result with { ImportedMovementResults = geometry.MovementResults(input, result, compareBranchGreens: true) };
        }
        // A stored zero disables coordination in the 3- and 4-leg beta analysis.
        if (input.Approaches.Any(approach => approach.GreenArrival == 0))
            input = input with
            {
                Approaches = input.Approaches.Select(approach =>
                    approach.GreenArrival == 0 ? approach with { GreenArrival = null } : approach).ToArray(),
            };
        var hasUTurnLanes = input.Approaches.Any(approach => approach.Lanes.Any(lane => lane.Turns.HasFlag(SignalTurn.UTurn)));
        if ((input.Approaches.Count is not (3 or 4) && !hasUTurnLanes) ||
            input.Approaches.Any(approach => approach.UpstreamSaturation.HasValue ||
                approach.Lanes.Any(lane => lane.Turns is not (SignalTurn.Left or SignalTurn.Through or All or SignalTurn.Right or ThroughRight
                    or SignalTurn.UTurn or UTurnLeft or Lanes))))
            throw new InvalidDataException("KHCS 베타 비교에서 지원하는 현시와 차로 구성을 확인하세요. 상류 포화도를 직접 입력한 경우 편람 기준으로 분석하세요.");
        Validate(input, allowUnassignedQueue: input.Approaches.All(approach =>
            !approach.UnassignedInitialQueue.HasValue || SharedPureLeft(approach) || MixedPureLeft(approach) || SharedCombinedLeft(approach) ||
            ExclusiveCombinedLeft(approach) || PermissiveWithSharedRight(approach)), allowExchangeOnlyPlans: true, compareCardinalBeta: true);
        static bool SupportsRightLane(SignalApproach item) => item.ProhibitRightOnRed || item.RightTiming is not null;
        foreach (var approach in input.Approaches.Where(approach => approach.CombinedLeft))
        {
            var opposing = input.Approaches.Single(other => other.Direction == Opposite(approach.Direction));
            bool SupportedLanes(SignalApproach item) => item.Lanes.All(lane =>
                lane.Turns is SignalTurn.Left or SignalTurn.Through || lane.Turns == SignalTurn.Right &&
                (item.DedicatedRightSignal || SupportsRightLane(item)) || lane.Turns == ThroughRight && SupportsRightLane(item));
            if ((!SupportedLanes(approach) && !SharedCombinedLeft(approach) && !ExclusiveCombinedUTurn(approach)) || !SupportedLanes(opposing))
                throw new InvalidDataException("KHCS 베타 비교에서 겸용 좌회전에 사용하는 공용차로와 전용차로의 배치를 확인하세요.");
        }
        foreach (var approach in input.Approaches.Where(approach => approach.PermissiveLeft))
        {
            var opposing = input.Approaches.Single(other => other.Direction == Opposite(approach.Direction));
            var exclusiveLeft = approach.Lanes.All(lane =>
                lane.Turns is SignalTurn.Left or SignalTurn.Through ||
                lane.Turns == SignalTurn.UTurn && !approach.DedicatedUTurnSignal ||
                (lane.Turns is SignalTurn.Right or ThroughRight) && SupportsRightLane(approach));
            if (!PermissiveOnLeftThrough(approach) && !SharedPureLeft(approach) && !MixedPureLeft(approach) && !PermissiveWithSeparateRight(approach) &&
                !PermissiveWithSharedRight(approach) && !exclusiveLeft ||
                opposing.Lanes.Any(lane => lane.Turns is not (SignalTurn.Through or All) &&
                    !(lane.Turns == ThroughRight && SupportsRightLane(opposing))) ||
                input.Stages.Count(stage => stage.For(approach.Direction).HasFlag(SignalTurn.Left)) != 1)
                throw new InvalidDataException("KHCS 베타 비교의 비보호 좌회전은 한 녹색 구간의 전용차로 또는 좌·직 공용차로만으로 구성된 접근로를 지원합니다.");
        }
        foreach (var approach in input.Approaches.Where(approach => approach.GreenArrival.HasValue))
        {
            var throughStages = input.Stages.Where(stage => stage.For(approach.Direction).HasFlag(SignalTurn.Through)).ToArray();
            var leftCount = input.Stages.Count(stage => stage.For(approach.Direction).HasFlag(SignalTurn.Left));
            var overlap = throughStages.Length == 2 && leftCount == 1 &&
                throughStages.Any(stage => stage.For(approach.Direction).HasFlag(SignalTurn.Left)) &&
                Enumerable.Range(0, input.Stages.Count).Any(phase => ThroughGreenContinues(input.Stages, approach.Direction, phase));
            var twoThroughStages = throughStages.Length == 2 && leftCount == 0;
            var rightOnThroughGreen = approach.ProhibitRightOnRed || approach.RightTiming is not null;
            bool ExclusiveLane(SignalLane lane) => lane.Turns is SignalTurn.Left or SignalTurn.Through ||
                lane.Turns == SignalTurn.Right && (approach.DedicatedRightSignal || rightOnThroughGreen);
            var supportedShared = approach.Lanes.Any(lane => lane.Turns == All) &&
                approach.Lanes.All(lane => lane.Turns == All || ExclusiveLane(lane) ||
                    lane.Turns == ThroughRight && rightOnThroughGreen) &&
                leftCount > 0 && throughStages.Length > 0;
            var supportedExclusive = approach.Lanes.All(lane => ExclusiveLane(lane) ||
                    lane.Turns == ThroughRight && rightOnThroughGreen ||
                    lane.Turns == UTurnLeft && (approach.UTurnTiming is not null ||
                        approach.Lanes.Any(other => other.Turns == SignalTurn.Left) && SupportsBetaAdjacentSharedUTurn(approach))) &&
                leftCount <= 1 && (throughStages.Length == 1 || overlap || twoThroughStages);
            var supportedSingleMixedRight = approach.Lanes is [{ Turns: Lanes }] && !approach.ProhibitRightOnRed &&
                throughStages.Length == 1 && leftCount == 1 && throughStages[0].For(approach.Direction).HasFlag(SignalTurn.Left);
            if (!supportedShared && !supportedExclusive && !supportedSingleMixedRight && !AdjacentUTurnAndThrough(approach))
                throw new InvalidDataException("KHCS 베타 비교의 녹색신호 도착률과 현시 구성을 확인하세요. 도착률은 0보다 커야 합니다.");
        }
        return Evaluate(input, compareCardinalBeta: true, timingDisplay: timingDisplay);
    }

    public static SignalResult CalculateKhcsRecordedBranchComparison(SignalInput input) =>
        CalculateKhcsRecordedBranchComparison(input, timingDisplay: false);

    private static SignalResult CalculateKhcsRecordedBranchComparison(SignalInput input, bool timingDisplay)
    {
        if (input.FiveLegGeometry?.HasExplicitProtectedPlan == true)
            throw new InvalidDataException("5·6지의 접근로별 보호 이동 입력은 편람 기준으로 분석하세요. KHCS 베타 비교 범위에 포함되지 않습니다.");
        input = KhcsRecordedDemandInput(input);
        if (input.FiveLegGeometry is not { } geometry || !geometry.HasRecordedDemand(input.Approaches) ||
            input.Approaches.Any(approach => approach.UpstreamSaturation.HasValue))
            throw new InvalidDataException("기종점 반영 비교에는 5·6지 기종점 교통량이 필요합니다. 상류 포화도 직접 입력은 편람 기준으로 분석하세요.");
        Validate(input, requireVolume: false, allowUnassignedQueue: true);
        var marks = geometry.Branches.ToList();
        var split = new Dictionary<SignalDirection, IReadOnlyDictionary<SignalThroughRoutes, SignalVolume>>();
        var closedExits = geometry.Legs.Where(leg => !leg.HasExit).Select(leg => leg.Id).ToHashSet();
        // Newly entered branch rows supplement the aggregate volumes for ordinary movements.
        var branchOnlyRecords = geometry.Movements.All(move => move.Kind is "TL" or "TR");
        var approaches = input.Approaches.Select(approach =>
        {
            var leg = geometry.Legs.Single(item => item.Direction == approach.Direction);
            if (!leg.HasEntry) return approach;
            var closedTurns = geometry.ClosedExitMovements(leg).Ordinary;
            var allRecords = geometry.Movements.Where(move => move.From == leg.Id).ToArray();
            var records = allRecords.Where(move => move.Active && !closedExits.Contains(move.To)).ToArray();
            SignalVolume Recorded(string kind) => new(records.Where(move => move.Kind == kind).Sum(move => move.Cars),
                records.Where(move => move.Kind == kind).Sum(move => move.Heavy));
            SignalVolume Standard(string kind, SignalTurn turn, SignalVolume aggregate)
            {
                if (closedTurns.HasFlag(turn)) return new();
                return allRecords.Any(move => move.Kind == kind)
                    ? Recorded(kind) with { Buses = aggregate.Buses } : aggregate;
            }
            var main = Standard("T", SignalTurn.Through, approach.Through);
            var left = Recorded("TL");
            var right = Recorded("TR");
            if (left.Total + right.Total > 0)
            {
                var lanes = approach.Lanes.Select((lane, index) => (lane, index)).Where(item => item.lane.Turns == SignalTurn.Through).ToArray();
                var (phase, stage) = geometry.Phases.Zip(input.Stages).Single(pair => pair.First.From == leg.Id && pair.First.IsMain);
                var exits = geometry.Exits(leg);
                var flows = new Dictionary<SignalThroughRoutes, SignalVolume>();
                var terminalChanges = geometry.TerminalBranchChanges(phase, stage);
                var foldSeparatedSubphases = geometry.BetaFoldsSeparatedSubphaseBranches(input, approach, leg.Id);
                var keepCommonBranch = (main.IsEmpty() || !approach.ProhibitRightOnRed &&
                        approach.RightTiming?.Geometry is { IslandMetres: > 0, AuxiliaryLaneMetres: null }) &&
                    left.Total > 0 && right.Total > 0 &&
                    !approach.DedicatedRightSignal &&
                    HasStraightLanesAndSharedRight(approach) && (approach.Lanes.Count == 4 || approach.ProhibitRightOnRed) &&
                    geometry.HasSeparateBranchLaneMarkings(leg.Id) &&
                    UsesMainGreen(SignalThroughRoutes.Left) != UsesMainGreen(SignalThroughRoutes.Right);

                bool UsesMainGreen(SignalThroughRoutes route)
                {
                    var green = geometry.ExplicitBranchGreen(input, leg.Id, route);
                    return !terminalChanges.HasFlag(route) && !phase.KhcsUnservedMainBranches.HasFlag(route) &&
                        (green == 0 || Math.Abs(green - stage.Green) < .01 && !geometry.HasBranchOnlyPhase(leg.Id, route));
                }

                bool Prepare(SignalVolume demand, bool isLeft)
                {
                    if (demand.Total == 0) return false;
                    var kind = isLeft ? "TL" : "TR";
                    var exit = isLeft ? exits.ThroughLeft : exits.ThroughRight;
                    var route = isLeft ? SignalThroughRoutes.Left : SignalThroughRoutes.Right;
                    var enabled = branchOnlyRecords || (isLeft ? phase.LeftBranch : phase.RightBranch) ||
                        stage.BranchWindows(isLeft).Any() ||
                        geometry.HasBranchOnlyPhase(leg.Id, route);
                    if (!enabled || !exit.HasValue || records.Any(move => move.Kind == kind && move.Cars + move.Heavy > 0 && move.To != exit))
                        throw new InvalidDataException($"접근로 {leg.Id}의 분기 기종점 기록이 현재 출구와 현시에 맞는지 확인하세요.");
                    if (UsesMainGreen(route) || foldSeparatedSubphases)
                    {
                        if (keepCommonBranch) flows.Add(route, demand);
                        else main = new(main.Cars + demand.Cars, main.Heavy + demand.Heavy, main.Buses);
                        return false;
                    }
                    flows.Add(route, demand);
                    return true;
                }
                var splitLeft = Prepare(left, true);
                var splitRight = Prepare(right, false);
                // The beta enables each recorded positive branch on every through lane.
                foreach (var (_, index) in lanes)
                {
                    var number = index + 1;
                    var existing = marks.SingleOrDefault(mark => mark.From == leg.Id && mark.Lane == number);
                    if (existing is not null) marks.Remove(existing);
                    var markLeft = left.Total > 0 ? splitLeft : existing?.Left == true;
                    var markRight = right.Total > 0 ? splitRight : existing?.Right == true;
                    if (markLeft || markRight) marks.Add(new(leg.Id, number, markLeft, markRight));
                }
                if (flows.Count > 0) split.Add(leg.Direction, flows);
            }
            return approach with
            {
                Left = Standard("L", SignalTurn.Left, approach.Left),
                Through = main,
                Right = Standard("R", SignalTurn.Right, approach.Right),
            };
        }).ToArray();
        var preparedGeometry = geometry with
        {
            Branches = marks,
            Legs = closedExits.Count == 0 ? geometry.Legs : geometry.Legs.Select(leg => leg with
            {
                KhcsFilteredExitTurns = leg.KhcsFilteredExitTurns | geometry.ClosedExitMovements(leg).Ordinary,
            }).ToArray(),
        };
        var prepared = input with { Approaches = approaches, FiveLegGeometry = preparedGeometry };
        Validate(prepared, requireVolume: false, allowUnassignedQueue: true);
        var result = Evaluate(prepared, compareFiveLegBranchGreens: true, recordedBranches: split, timingDisplay: timingDisplay);
        if (timingDisplay) result = KhcsTimingApproachSummary(result);
        return result with { ImportedMovementResults = preparedGeometry.MovementResults(prepared, result, compareBranchGreens: true, recordedBranches: split) };
    }

    private static SignalInput KhcsRecordedDemandInput(SignalInput input) =>
        input.FiveLegGeometry is { } geometry && input.Approaches.Any(approach => approach.BranchDemand is not null)
            ? SignalFiles.ProjectFiveLegExchangeDemand(input, geometry) : input;

    private static SignalResult KhcsTimingApproachSummary(SignalResult result) => result with
    {
        Approaches = result.Approaches.Select(approach => approach.Delay is null
            ? approach with { Delay = 0, Los = Los(0) } : approach).ToArray(),
    };

    // This validates both the plan data and the traffic conditions handled by this implementation.
    internal static void Validate(SignalInput input, bool requireVolume = true, bool allowUnassignedQueue = false,
        bool allowExchangeOnlyPlans = false, bool compareCardinalBeta = false, bool allowUnusableSaturationFactors = false)
    {
        static bool Between(double value, double min, double max) => double.IsFinite(value) && value >= min && value <= max;
        bool CanUseWidth(double width) => allowUnusableSaturationFactors ? double.IsFinite(width) : ValidLaneWidth(width);
        if (input.FiveLegGeometry is { } geometry) geometry.Validate(input);
        else if (input.Approaches.Any(approach => approach.BranchDemand is not null) ||
            input.Stages.Any(stage => stage.HasBranchWindows))
            throw new InvalidDataException("분기 직진 교통량과 녹색시간은 5·6지 교차로에 입력하세요.");
        if (input.Approaches.Count < 1 || input.Approaches.Count > (input.FiveLegGeometry?.Legs.Count ?? 4) || input.Stages.Count is < 1 or > 12 ||
            input.Approaches.Select(a => a.Direction).Distinct().Count() != input.Approaches.Count ||
            input.Hour is < 0 or > 23 || !Between(input.StartupLoss, 0, 10) || !Between(input.Extension, 0, 10))
            throw new InvalidDataException("접근로, 현시 수, 분석시간대와 손실·연장시간을 확인하세요.");
        if (!Between(input.AnalysisPeriod, .05, 4))
            throw new InvalidDataException("분석기간은 0.05~4시간으로 입력하세요(편람 기본값 0.25시간).");
        var leftModes = input.Approaches.ToDictionary(a => a.Direction,
            a => (a.PermissiveLeft, a.CombinedLeft));
        SignalTurn ProtectedVehicle(SignalPermission p)
        {
            var mode = leftModes[p.Direction];
            return p.Turns & (mode.PermissiveLeft || mode.CombinedLeft && p.Turns.HasFlag(SignalTurn.Through)
                ? SignalTurn.Through : All);
        }
        var uTurnDirections = input.Approaches.Where(a => a.Lanes.Any(l => l.Turns.HasFlag(SignalTurn.UTurn)))
            .Select(a => a.Direction).ToHashSet();
        var dedicatedUTurns = input.Approaches.Where(a => a.DedicatedUTurnSignal).Select(a => a.Direction).ToHashSet();
        var pedestrianOnly = input.Approaches.Where(a => a.UTurnTiming is { IncludesProtectedLeft: false }).Select(a => a.Direction).ToHashSet();
        bool UTurnMerge(SignalPermission turning, SignalPermission other) =>
            uTurnDirections.Contains(turning.Direction) && !pedestrianOnly.Contains(turning.Direction) && turning.Turns.HasFlag(SignalTurn.Left) &&
            other.Turns.HasFlag(SignalTurn.Right) && Clockwise(other.Direction) == Opposite(turning.Direction);
        foreach (var stage in input.Stages)
        {
            if (!Between(stage.Green, .1, 600) || !Between(stage.Yellow, 0, 20) || !Between(stage.AllRed, 0, 30) ||
                !Between(stage.MinimumGreen, 0, stage.Green) ||
                stage.Permissions.Select(p => p.Direction).Distinct().Count() != stage.Permissions.Count ||
                stage.Permissions.Any(p => (p.Turns & ~(Lanes | SignalTurn.UTurn)) != 0 || !input.Approaches.Any(a => a.Direction == p.Direction)))
                throw new InvalidDataException("현시의 녹색·황색·전적색 시간, 최소 녹색과 허용 이동을 확인하세요.");
            var moving = stage.Permissions.Where(p => p.Turns != SignalTurn.None).ToArray();
            if (moving.Any(p => p.Turns.HasFlag(SignalTurn.UTurn)))
            {
                if (moving.Length != 1)
                    throw new InvalidDataException("유턴 전용녹색 현시에는 다른 접근로의 차량 이동을 함께 지정할 수 없습니다.");
                var uTurn = moving[0];
                if (!dedicatedUTurns.Contains(uTurn.Direction) || (uTurn.Turns & ~(SignalTurn.UTurn | SignalTurn.Through)) != 0)
                    throw new InvalidDataException("유턴 전용신호를 선택한 접근로에서 ‘유’ 또는 ‘유·직’을 지정하세요.");
            }
            if (input.FiveLegGeometry is not null) continue; // The multi-leg engine checks actual exit paths.
            for (var i = 0; i < moving.Length; i++)
                for (var j = i + 1; j < moving.Length; j++)
                {
                    var first = moving[i];
                    var second = moving[j];
                    var opposing = (first.Direction is SignalDirection.Northbound or SignalDirection.Southbound) ==
                        (second.Direction is SignalDirection.Northbound or SignalDirection.Southbound);
                    var firstVehicle = ProtectedVehicle(first);
                    var secondVehicle = ProtectedVehicle(second);
                    if (firstVehicle != SignalTurn.None && secondVehicle != SignalTurn.None &&
                        (!opposing || firstVehicle != secondVehicle || firstVehicle == All))
                        throw new InvalidDataException($"{DirectionName(first.Direction)}·{DirectionName(second.Direction)}의 동시 이동은 보호신호로 처리할 수 없습니다.");
                    if (RightConflicts(first, second) || RightConflicts(second, first) || UTurnMerge(first, second) || UTurnMerge(second, first))
                        throw new InvalidDataException($"{DirectionName(first.Direction)}·{DirectionName(second.Direction)}의 현시에서 우회전과 다른 이동의 진출 방향이 겹칩니다.");
                }
        }

        foreach (var approach in input.Approaches)
        {
            var description = DirectionName(approach.Direction);
            if (approach.UnassignedInitialQueue is double queue)
            {
                if (!double.IsFinite(queue) || queue <= 0)
                    throw new InvalidDataException($"{description} 접근로의 초기대기 합계를 확인하세요.");
                if (!allowUnassignedQueue)
                    throw new InvalidDataException($"{description} 접근로의 초기대기 합계 {queue:G}를 차로별로 배정하세요.");
            }
            if (!Enum.IsDefined(approach.Direction) || (input.FiveLegGeometry is null && (int)approach.Direction >= 4) ||
                approach.Lanes.Count is < 1 or > 8 ||
                !Between(approach.Phf, .01, 1) || !Between(approach.LeftRadius, 0, 1000) ||
                approach.OpposingLanes is < 1 or > 8 ||
                (approach.UpstreamSaturation is double upstream && !Between(upstream, 0, 1)))
                throw new InvalidDataException($"{description} 접근로의 PHF, 기하구조와 상류 포화도 값을 확인하세요.");
            if (!double.IsFinite(approach.Grade) || (!allowUnusableSaturationFactors && GradeFactor(approach.Grade) <= 0))
                throw new InvalidDataException($"{description} 접근로의 경사는 표 8-4의 보정계수가 0보다 커야 합니다.");
            var groups = approach.Lanes.Select(l => l.Turns).Distinct().ToArray();
            var movementSpecificSharedGreen = UsesUnequalSharedLaneGreens(input, approach);
            if (groups.Contains(Lanes) && (input.FiveLegGeometry is not null || approach.Lanes.Count != 1 ||
                approach.DedicatedRightSignal || approach.PermissiveLeft ||
                approach.CombinedLeft || approach.RightTiming is { StorageMetres: > 0 }))
                throw new InvalidDataException($"{description} 좌·직·우 공용차로는 단일 차로에서 보호 좌·직 동시신호로 입력하세요.");
            var leftLaneTypes = groups.Where(group => group.HasFlag(SignalTurn.Left)).ToArray();
            var adjacentLeftWithUTurn = leftLaneTypes.Length == 2 && leftLaneTypes.Contains(UTurnLeft) &&
                leftLaneTypes.Contains(SignalTurn.Left);
            if (approach.Lanes.Any(l => l.Turns == SignalTurn.None ||
                (l.Turns is not (SignalTurn.UTurn or UTurnLeft) && (l.Turns & ~Lanes) != 0) ||
                !CanUseWidth(l.Width) || !Between(l.Queue, 0, 1000)))
                throw new InvalidDataException($"{description} 접근로의 노면 방향과 초기대기를 확인하세요. 차로폭은 표 8-4의 보정계수가 0보다 커야 합니다.");
            if (approach.Lanes.Any(lane => lane.ThroughQueue is double throughQueue &&
                (lane.Turns != ThroughRight || input.FiveLegGeometry is not null || !Between(throughQueue, 0, lane.Queue))))
                throw new InvalidDataException($"{description} 직진 초기대기는 3·4지 직·우 공용차로에서 0과 초기대기 합계 사이로 입력하세요.");
            if (input.FiveLegGeometry is null && approach.Lanes.Any(lane => lane.BranchQueue is not null))
                throw new InvalidDataException($"{description} 방향별 직진 초기대기는 5·6지 분기 차로에 입력하세요.");
            if (uTurnDirections.Contains(approach.Direction))
            {
                if (!approach.Lanes[0].Turns.HasFlag(SignalTurn.UTurn) ||
                    approach.Lanes.Count(l => l.Turns.HasFlag(SignalTurn.UTurn)) != 1)
                    throw new InvalidDataException($"{description} 유턴은 맨 왼쪽 한 차로에 지정하세요.");
                if (approach.CombinedLeft && !ExclusiveCombinedUTurn(approach) || approach.PermissiveLeft &&
                    (groups.Contains(UTurnLeft) || approach.DedicatedUTurnSignal))
                    throw new InvalidDataException($"{description} 비보호 유턴은 유턴 전용차로와 비보호 좌회전 현시를 함께 지정하세요.");
                if (groups.Contains(UTurnLeft) && leftLaneTypes.Length > 1 &&
                    !AdjacentUTurnAndThrough(approach) &&
                    (!adjacentLeftWithUTurn || compareCardinalBeta && !SupportsBetaAdjacentSharedUTurn(approach) && !SharedRightWithExclusiveTail(approach)))
                    throw new InvalidDataException($"{description} 유·좌 공용차로와 다른 좌회전 차로를 함께 쓰는 배치의 계산은 검증 중입니다.");
                if (!approach.DedicatedUTurnSignal && !pedestrianOnly.Contains(approach.Direction) && !groups.Any(g => g.HasFlag(SignalTurn.Left)))
                    throw new InvalidDataException($"{description} 유턴 전용차로의 녹색을 지정하려면 별도 좌회전 차로가 필요합니다.");
                if (!approach.UTurn.ValidCounts())
                    throw new InvalidDataException($"{description} 유턴 교통량을 확인하세요.");
            }
            else if (!approach.UTurn.IsEmpty() || approach.UTurnTiming is not null || approach.DedicatedUTurnSignal)
                throw new InvalidDataException($"{description} 유턴 교통량에 대응하는 유턴 차로가 없습니다.");
            if (approach.DedicatedUTurnSignal)
            {
                // Table 8-74 puts the dedicated U-turn signal on the no-left-turn approach of a T junction.
                if (input.Approaches.Count != 3 || input.Approaches.Any(a => a.Direction == Clockwise(approach.Direction)) ||
                    groups.Any(g => g.HasFlag(SignalTurn.Left)) || approach.UTurnTiming is not null)
                    throw new InvalidDataException($"{description} 유턴 전용신호는 좌회전이 없는 세갈래 교차로 접근로에 지정하세요.");
                if (!input.Stages.Any(s => s.For(approach.Direction).HasFlag(SignalTurn.UTurn)))
                    throw new InvalidDataException($"{description} 유턴 전용신호의 녹색 현시에 ‘유’ 또는 ‘유·직’을 지정하세요.");
            }
            if (approach.UTurnTiming is { } uTurnTiming)
            {
                if (ExclusiveCombinedUTurn(approach) && !allowExchangeOnlyPlans)
                    throw new InvalidDataException($"{description} 보호·비보호·보행녹색을 모두 사용하는 유턴은 KHCS 베타 비교에서 계산하세요. 편람 부록 C에는 두 유턴 진입구간의 집계식이 있습니다.");
                if (groups.Contains(UTurnLeft) && !uTurnTiming.IncludesProtectedLeft)
                    throw new InvalidDataException($"{description} 유·좌 공용차로의 보행녹색 유턴은 보호 좌회전 녹색과 함께 지정하세요.");
                if (!Between(uTurnTiming.ZoneMetres, 0, 1000) || (uTurnTiming.ZoneMetres > 0 && !groups.Contains(UTurnLeft)))
                    throw new InvalidDataException($"{description} 유턴 허용구간 길이(0~1,000m)는 유·좌 공용차로에 입력하세요.");
                if (!Between(uTurnTiming.AuxiliaryMetres, 0, 1000) || (uTurnTiming.AuxiliaryMetres > 0 && !groups.Contains(UTurnLeft)))
                    throw new InvalidDataException($"{description} 유턴 부가차로 길이(0~1,000m)는 유·좌 공용차로에 입력하세요.");
                // KHCS can extend an Appendix C analysis cycle to the effective green. The exchange must preserve that input.
                _ = PedestrianUTurnWindows(input, approach, allowKhcsCycleAdjustment:
                    allowExchangeOnlyPlans && groups.Contains(UTurnLeft));
            }
            var rightLanes = approach.Lanes.Where(l => l.Turns.HasFlag(SignalTurn.Right)).ToArray();
            var contiguousRightLanes = rightLanes.Length > 1 &&
                approach.Lanes.Skip(approach.Lanes.Count - rightLanes.Length).SequenceEqual(rightLanes) &&
                rightLanes.Skip(1).All(lane => lane.Turns == SignalTurn.Right);
            var exchangeRightLaneCombination = allowExchangeOnlyPlans && input.FiveLegGeometry is null &&
                contiguousRightLanes && (BetaRedRightTailWithoutUTurn(approach) || adjacentLeftWithUTurn &&
                (!compareCardinalBeta || rightLanes[0].Turns == SignalTurn.Right || SharedRightWithExclusiveTail(approach)));
            var greenRightCombination = input.FiveLegGeometry is null && GreenOnlySharedRightTail(approach);
            var supportedRightLaneCombination = exchangeRightLaneCombination || greenRightCombination;
            if (!allowExchangeOnlyPlans && input.FiveLegGeometry is null && contiguousRightLanes &&
                rightLanes[0].Turns == ThroughRight && !approach.ProhibitRightOnRed)
                throw new InvalidDataException($"{description} 편람 2.6.3.3절의 직·우 공용차로와 독립 우회전 전용차로 병설은 적색 우회전 금지 조건에 적용됩니다.");
            var separateRightLanes = contiguousRightLanes && rightLanes[0].Turns == SignalTurn.Right &&
                !approach.PermissiveLeft && !approach.CombinedLeft && !UsesLeftAllocation(approach) &&
                (!uTurnDirections.Contains(approach.Direction) || adjacentLeftWithUTurn && input.FiveLegGeometry is null &&
                    !approach.DedicatedRightSignal && rightLanes.Length == 2 && rightLanes[0].Width == rightLanes[1].Width) &&
                (approach.RightTiming?.StorageMetres ?? 0) == 0 && approach.KhcsExclusiveRightStorage is null;
            if (contiguousRightLanes && adjacentLeftWithUTurn && !separateRightLanes && !supportedRightLaneCombination)
                throw new InvalidDataException($"{description} 유·좌 공용차로와 복수 우회전 차로의 조합은 계산 검증이 필요합니다.");
            if (rightLanes.Length > 1 && !separateRightLanes && !supportedRightLaneCombination ||
                rightLanes.Any(l => l.Turns is not (SignalTurn.Right or ThroughRight or Lanes)) ||
                (rightLanes.Length == 1 && !approach.Lanes[^1].Turns.HasFlag(SignalTurn.Right)))
                throw new InvalidDataException($"{description} 우회전은 가장 오른쪽 우회전 전용 또는 직·우 공용차로 1개만 지원합니다.");
            if (approach.PermissiveLeft || approach.CombinedLeft)
                ValidatePermissiveLeft(input, approach, groups, allowExchangeOnlyPlans);
            if (!allowExchangeOnlyPlans && UsesLeftAllocation(approach) && approach.Lanes.Count(l => l.Turns == All) > 1 &&
                !HasUnequalLeftThroughGreen(input, approach) && !SupportsSharedLaneEquilibrium(input, approach))
                throw new InvalidDataException($"{description} 여러 좌·직 공용차로는 좌·직 동시 보호현시로 지정하세요.");
            var rightPermitted = input.Stages.Any(s => s.For(approach.Direction).HasFlag(SignalTurn.Right));
            if (approach.KhcsRightSignalGreen is double storedRight &&
                (!approach.DedicatedRightSignal || !double.IsFinite(storedRight) || storedRight <= 0))
                throw new InvalidDataException($"{description} KHCS 우회전 녹색에는 전용신호의 양의 녹색시간을 입력하세요.");
            if (approach.DedicatedRightSignal)
            {
                if (!groups.Contains(SignalTurn.Right) || input.FiveLegGeometry is null && approach.RightTiming is not null || approach.ProhibitRightOnRed)
                    throw new InvalidDataException($"{description} 우회전 전용신호는 맨 오른쪽에 분리된 우회전 전용차로가 필요합니다.");
                if (!rightPermitted)
                    throw new InvalidDataException($"{description} 우회전 전용신호의 녹색 현시에 ‘우’를 지정하세요.");
                if (approach.RightTiming is { } crossing && (crossing.PedestrianGreenStart < 0 ||
                    crossing.PedestrianGreenStart >= input.Cycle || !double.IsFinite(crossing.PedestrianGreenStart) ||
                    crossing.PedestrianGreenDuration <= 0 || crossing.PedestrianGreenDuration > input.Cycle ||
                    !double.IsFinite(crossing.PedestrianGreenDuration)))
                    throw new InvalidDataException($"{description} 보행녹색의 시작과 지속시간을 신호 주기 안에 입력하세요.");
            }
            else if (rightPermitted)
                throw new InvalidDataException($"{description} 현시에서 ‘우’를 쓰려면 ‘교통량·기타’에서 우회전 전용신호를 선택하세요.");

            var exchangeRightTiming = allowExchangeOnlyPlans && input.FiveLegGeometry is null &&
                SignalRightTurn.HasSeparateThroughGreens(input, approach);
            if (rightLanes.Length > 0)
            {
                if (!approach.Right.ValidCounts())
                    throw new InvalidDataException($"{description} 우회전 교통량을 확인하세요.");
                if (!approach.DedicatedRightSignal)
                {
                    if (input.FiveLegGeometry is null && approach.ProhibitRightOnRed && !groups.Any(g => g.HasFlag(SignalTurn.Through)))
                        throw new InvalidDataException($"{description} 적색 우회전 차량에 적용할 직진 차로를 지정하세요.");
                    if (!approach.ProhibitRightOnRed && exchangeRightTiming)
                        SignalRightTurn.ValidateSeparateThroughGreens(input, approach);
                    else if (!approach.ProhibitRightOnRed)
                        _ = SignalRightTurn.GetTimes(input, approach);
                    if (approach.RightTiming is { StorageMetres: > 0 } && !groups.Contains(ThroughRight))
                        throw new InvalidDataException($"{description} 도류화 대기공간은 직·우 공용차로에 입력하세요.");
                    if (approach.RightTiming?.Geometry is { } rightGeometry &&
                        (!double.IsFinite(rightGeometry.AuxiliaryMetres) || rightGeometry.AuxiliaryMetres < 0 ||
                         !double.IsFinite(rightGeometry.IslandMetres) || rightGeometry.IslandMetres < 0 ||
                         rightGeometry.AuxiliaryLaneMetres is double length && (!double.IsFinite(length) || length < 0 || rightGeometry.StorageMetres <= 0) ||
                         !Between(rightGeometry.AuxiliaryInitialQueue, 0, 1000) ||
                         rightGeometry.AuxiliaryInitialQueue > 0 && rightGeometry.AuxiliaryLaneMetres is null ||
                         rightGeometry.AuxiliaryLaneWidth is double width && (!CanUseWidth(width) || rightGeometry.AuxiliaryLaneMetres is null) ||
                         rightGeometry.StorageMetres != approach.RightTiming.StorageMetres ||
                         rightGeometry.ThroughMarking && rightGeometry.AuxiliaryLaneMetres is null && rightGeometry.IslandMetres == 0))
                        throw new InvalidDataException($"{description} 우회전 부가차로와 교통섬의 대기공간 길이를 확인하세요.");
                }
            }
            else if (!approach.Right.IsEmpty() || (input.FiveLegGeometry is null &&
                (approach.RightTiming is not null || approach.ProhibitRightOnRed)))
                throw new InvalidDataException($"{description} 우회전 입력에 대응하는 차로가 없습니다.");

            foreach (var turn in Movements)
            {
                var volume = approach.Volume(turn);
                if (!volume.ValidCounts())
                    throw new InvalidDataException($"{description} {TurnName(turn)} 교통량을 확인하세요.");
                var matches = groups.Count(g => g.HasFlag(turn));
                var permitted = input.Stages.Any(s => s.For(approach.Direction).HasFlag(turn));
                if (matches > 1 && !(allowExchangeOnlyPlans && MixedPureLeft(approach)) &&
                    !UsesLeftAllocation(approach) && !(turn == SignalTurn.Through && groups.Contains(ThroughRight)) &&
                    !(turn == SignalTurn.Left && adjacentLeftWithUTurn) && !(turn == SignalTurn.Right && supportedRightLaneCombination))
                    throw new InvalidDataException($"{description} {TurnName(turn)}의 전용·공용 차로 간 선택은 현재 지원 범위를 벗어납니다.");
                if (matches > 0 && !permitted || matches == 0 && (volume.Total > 0 ||
                    permitted && input.FiveLegGeometry is null))
                    throw new InvalidDataException($"{description} {TurnName(turn)}의 교통량, 차로와 허용 현시가 일치하는지 확인하세요.");
            }

            if (approach.GreenArrival is double arrivals &&
                (!Between(arrivals, 0, 1) || !groups.Any(g => g.HasFlag(SignalTurn.Through)) ||
                    (arrivals < 1 && DisplayedGreen(input, approach.Direction, SignalTurn.Through) >= input.Cycle)))
                throw new InvalidDataException($"{description} 녹색신호 도착률(0~1)과 직진 신호를 확인하세요.");
            if (approach.GreenArrival.HasValue && (groups.Contains(SignalTurn.Left) || groups.Contains(UTurnLeft) ||
                (allowExchangeOnlyPlans || movementSpecificSharedGreen) && groups.Contains(All)))
                _ = LeftTiming(input, approach.Direction, beta: allowExchangeOnlyPlans || movementSpecificSharedGreen);

            var splitProtectedAllocation = UsesLeftAllocation(approach) &&
                groups.All(turns => turns is SignalTurn.Left or SignalTurn.Through or All ||
                    turns == SignalTurn.Right && approach.DedicatedRightSignal);
            var splitSharedArrival = approach.GreenArrival.HasValue && SupportsSplitSharedGreen(input, approach);
            foreach (var group in groups.Where(g => (g != SignalTurn.Right || approach.DedicatedRightSignal) &&
                    (g != SignalTurn.UTurn || !pedestrianOnly.Contains(approach.Direction)))
                .Select(g => g.HasFlag(SignalTurn.UTurn) ? (approach.DedicatedUTurnSignal ? SignalTurn.UTurn : SignalTurn.Left) :
                    approach.DedicatedRightSignal ? g : g & All)
                .Where(g => !approach.CombinedLeft || g != SignalTurn.Left && (!allowExchangeOnlyPlans || g != All)))
            {
                var served = input.Stages.Select(s => s.For(approach.Direction) & group).ToArray();
                if (served.Any(m => m != SignalTurn.None && m != group))
                {
                    if ((!allowExchangeOnlyPlans && !movementSpecificSharedGreen) || group != All ||
                        approach.PermissiveLeft || approach.CombinedLeft)
                        throw new InvalidDataException(group == All
                            ? $"{description} 좌·직 공용차로는 편람 표 8-37에 따라 두 이동이 동시에 열려야 계산할 수 있습니다. 현시 입력은 파일에 저장할 수 있습니다."
                            : $"{description} {TurnName(group)} 공용차로의 이동은 모든 허용 현시에서 동시에 열려야 합니다.");
                    // A protected shared lane with separate movement greens needs service for both movements.
                    if (EffectiveGreen(input, approach.Direction, SignalTurn.Left) <= 0 ||
                        EffectiveGreen(input, approach.Direction, SignalTurn.Through) <= 0)
                        throw new InvalidDataException($"{description} 좌·직 공용차로는 두 이동에 각각 양의 유효녹색을 지정하세요.");
                    continue;
                }
                // Consecutive windows can include a continuously green movement while other movements change.
                var multiLegDedicatedRight = input.FiveLegGeometry is not null && group == SignalTurn.Right &&
                    approach.DedicatedRightSignal;
                var windows = Enumerable.Range(0, served.Length).Count(i =>
                {
                    var previous = (i + served.Length - 1) % served.Length;
                    return served[i] != 0 && (served[previous] == 0 ||
                        input.Stages[previous].ShowsRedDuringYellow(approach.Direction) ||
                        (multiLegDedicatedRight && HasRightClearance(input.Stages[previous])));
                });
                var combinedWindows = allowExchangeOnlyPlans &&
                    (AdjacentUTurnAndThrough(approach) && group is SignalTurn.Left or SignalTurn.Through ||
                        approach.CombinedLeft && group == SignalTurn.Through ||
                        group is SignalTurn.Through or SignalTurn.Left && input.Approaches.Any(other => other.CombinedLeft &&
                            other.Direction == Opposite(approach.Direction)));
                var splitThroughArrival = windows > 1 && group == SignalTurn.Through && approach.GreenArrival.HasValue &&
                    (groups.All(turns => IsSplitThroughArrivalLane(approach, turns)) ||
                        exchangeRightTiming && groups.All(turns => turns is SignalTurn.Through or SignalTurn.Right or ThroughRight));
                if (!combinedWindows && windows > 1 && (group is SignalTurn.Through or All ||
                    group == SignalTurn.Right && approach.DedicatedRightSignal ||
                    group == SignalTurn.Left && groups.All(turns => !turns.HasFlag(SignalTurn.UTurn))) &&
                    (input.FiveLegGeometry is null || input.FiveLegGeometry.HasExplicitProtectedPlan || multiLegDedicatedRight) &&
                    !approach.PermissiveLeft && !approach.CombinedLeft &&
                    (!approach.GreenArrival.HasValue || splitThroughArrival || splitSharedArrival) &&
                    (splitProtectedAllocation || exchangeRightTiming && group == SignalTurn.Through ||
                        groups.All(turns => (turns & group) == 0 || turns == group)))
                {
                    var intervals = SplitProtectedIntervals(input, approach.Direction, group)!;
                    if (intervals.Any(interval => interval.Length <= 0) ||
                        Enumerable.Range(0, intervals.Length).Any(i => SignalFiveLegGeometry.GapAfter(intervals, i, input.Cycle) <= 1e-8))
                        throw new InvalidDataException($"{description} {TurnName(group)}의 분리 현시는 각각 유효 녹색과 유효 적색이 필요합니다.");
                }
                else if (windows > 1 && !combinedWindows || (windows == 0 && input.Stages.Count > 1))
                    throw new InvalidDataException($"{description} {TurnName(group)}는 한 주기에 연속된 한 개의 녹색 구간을 사용해야 합니다.");
                for (var i = 0; !combinedWindows && !multiLegDedicatedRight && i < served.Length; i++)
                    if (served[i] != 0 && served[(i + 1) % served.Length] != 0 && served.Length > 1 &&
                        input.Stages[i].AllRed > 0)
                        throw new InvalidDataException($"{description} {TurnName(group)}의 연속 녹색 중간에 전적색이 입력되어 있습니다.");
                if (EffectiveGreen(input, approach.Direction, group, includeContinuingProtected: input.FiveLegGeometry is null) <= 0)
                    throw new InvalidDataException($"{description} {TurnName(group)}의 유효 녹색시간이 0초 이하입니다.");
            }
        }
        var openEntries = input.FiveLegGeometry?.Legs.Where(leg => leg.HasEntry).Select(leg => leg.Direction).ToHashSet();
        if (requireVolume && input.Approaches.Where(a => openEntries?.Contains(a.Direction) != false)
            .All(a => a.Left.Total == 0 && a.Through.Total == 0 && a.Right.Total == 0 &&
            a.UTurn.Total == 0 && (a.BranchDemand is null || a.BranchDemand.Left.Total + a.BranchDemand.Right.Total == 0)))
            throw new InvalidDataException("한 개 이상의 방향에 교통량을 입력하세요.");
    }

    private static bool RightConflicts(SignalPermission right, SignalPermission other)
    {
        if (!right.Turns.HasFlag(SignalTurn.Right)) return false;
        var exit = Clockwise(right.Direction);
        return (other.Turns.HasFlag(SignalTurn.Through) && other.Direction == exit) ||
            (other.Turns.HasFlag(SignalTurn.Left) && Clockwise(exit) == other.Direction);
    }

    internal static SignalDirection Clockwise(SignalDirection direction) => direction switch
    {
        SignalDirection.Northbound => SignalDirection.Eastbound,
        SignalDirection.Eastbound => SignalDirection.Southbound,
        SignalDirection.Southbound => SignalDirection.Westbound,
        _ => SignalDirection.Northbound,
    };

    internal static double DisplayedGreen(SignalInput input, SignalDirection direction, SignalTurn turns, bool includeContinuingProtected = false)
    {
        bool Serves(SignalStage stage) => (stage.For(direction) & turns) == turns;
        var green = input.Stages.Where(Serves).Sum(s => s.Green);
        if (input.FiveLegGeometry?.HasExplicitProtectedPlan == true && turns is SignalTurn.Left or All)
            includeContinuingProtected = true;
        if (turns != SignalTurn.Through &&
            (!includeContinuingProtected || turns is not (SignalTurn.Left or SignalTurn.Right or All))) return green;
        // A continuing movement stays green while movements ending in this phase clear.
        for (var i = 0; i < input.Stages.Count; i++)
        {
            if (GreenContinues(input.Stages, direction, turns, i)) green += input.Stages[i].Yellow;
        }
        return green;
    }

    public static bool ThroughGreenContinues(IReadOnlyList<SignalStage> stages, SignalDirection direction, int phase) =>
        GreenContinues(stages, direction, SignalTurn.Through, phase);

    private static bool GreenContinues(IReadOnlyList<SignalStage> stages, SignalDirection direction, SignalTurn turns, int phase)
    {
        var stage = stages[phase];
        return stages.Count > 1 && stage.AllRed == 0 && !stage.ShowsRedDuringYellow(direction) && (stage.For(direction) & turns) == turns &&
            (stages[(phase + 1) % stages.Count].For(direction) & turns) == turns;
    }

    internal static double EffectiveGreen(SignalInput input, SignalDirection direction, SignalTurn turns, bool includeContinuingProtected = false) =>
        Math.Min(input.Cycle, DisplayedGreen(input, direction, turns, includeContinuingProtected) - input.StartupLoss + input.Extension);


    public static bool HasSplitProtectedGreen(SignalInput input) => input.FiveLegGeometry is null &&
        input.Approaches.Any(approach => SplitProtectedIntervals(input, approach.Direction, SignalTurn.Through) is not null ||
            SplitProtectedIntervals(input, approach.Direction, SignalTurn.Left) is not null ||
            approach.DedicatedRightSignal && SplitProtectedIntervals(input, approach.Direction, SignalTurn.Right) is not null);

    public static bool HasSplitThroughArrival(SignalInput input) => input.FiveLegGeometry is null &&
        input.Approaches.Any(approach => approach.GreenArrival.HasValue &&
            approach.Lanes.All(lane => IsSplitThroughArrivalLane(approach, lane.Turns)) &&
            SplitProtectedIntervals(input, approach.Direction, SignalTurn.Through) is not null);

    private static bool IsSplitThroughArrivalLane(SignalApproach approach, SignalTurn turns) =>
        turns == SignalTurn.Through || turns == SignalTurn.Right && approach.DedicatedRightSignal;

    public static bool HasSplitSharedArrival(SignalInput input) =>
        input.Approaches.Any(approach => approach.GreenArrival.HasValue && SupportsSplitSharedGreen(input, approach));

    private static bool SupportsSplitSharedGreen(SignalInput input, SignalApproach approach) =>
        input.FiveLegGeometry is null && !approach.PermissiveLeft && !approach.CombinedLeft &&
        approach.Lanes.All(lane => lane.Turns is SignalTurn.Left or SignalTurn.Through or All ||
            lane.Turns == SignalTurn.Right && approach.DedicatedRightSignal) &&
        approach.Lanes.Any(lane => lane.Turns == All) && !HasUnequalLeftThroughGreen(input, approach) &&
        SplitProtectedIntervals(input, approach.Direction, All) is not null;

    public static bool HasUnequalLeftThroughGreen(SignalInput input) =>
        input.Approaches.Any(approach => HasUnequalLeftThroughGreen(input, approach));

    private static bool HasUnequalLeftThroughGreen(SignalInput input, SignalApproach approach) =>
        approach.Lanes.Any(lane => lane.Turns == All) &&
        input.Stages.Any(stage => (stage.For(approach.Direction) & All) is SignalTurn.Left or SignalTurn.Through);

    public static bool HasUnsupportedUnequalSharedLaneGreens(SignalInput input) =>
        input.Approaches.Any(approach => HasUnequalLeftThroughGreen(input, approach) && !UsesUnequalSharedLaneGreens(input, approach));

    public static bool UsesUnequalSharedLaneGreens(SignalInput input) =>
        input.Approaches.Any(approach => UsesUnequalSharedLaneGreens(input, approach));

    private static bool UsesUnequalSharedLaneGreens(SignalInput input, SignalApproach approach) =>
        SupportsCardinalMovementMethods(input) && !approach.PermissiveLeft && !approach.CombinedLeft &&
        approach.Lanes.All(lane => lane.Turns is SignalTurn.Left or SignalTurn.Through or All or SignalTurn.Right) &&
        HasUnequalLeftThroughGreen(input, approach);

    public static bool UsesRightDelayBySignal(SignalInput input) =>
        SupportsCardinalMovementMethods(input) && input.Approaches.Any(UsesRightDelayBySignal);

    private static bool SupportsCardinalMovementMethods(SignalInput input) =>
        input.FiveLegGeometry is null && input.Approaches.Count is 3 or 4;

    private static bool UsesRightDelayBySignal(SignalApproach approach) =>
        !approach.ProhibitRightOnRed && !approach.DedicatedRightSignal &&
        approach.RightTiming is { NoPedestrianConflict: true } &&
        approach.Lanes.Where(lane => lane.Turns.HasFlag(SignalTurn.Right)).ToArray() is [{ Turns: SignalTurn.Right }];

    private static double BetaLeftGreen(SignalInput input, SignalDirection direction)
    {
        return Math.Min(input.Cycle, BetaDisplayedLeftGreen(input, direction) - input.StartupLoss + input.Extension);
    }

    private static double BetaDisplayedLeftGreen(SignalInput input, SignalDirection direction) =>
        DisplayedGreen(input, direction, SignalTurn.Left, includeContinuingProtected: true);

    public static bool HasRightOnRedWithSeparateThroughGreens(SignalInput input) =>
        input.FiveLegGeometry is null && input.Approaches.Any(approach => !approach.ProhibitRightOnRed &&
            SignalRightTurn.HasSeparateThroughGreens(input, approach));

    private static bool HasRightClearance(SignalStage stage) => stage.Yellow > 0 || stage.AllRed > 0;

    private static SignalFiveLegGeometry.BranchInterval[]? SplitProtectedIntervals(
        SignalInput input, SignalDirection direction, SignalTurn turns, bool effective = true)
    {
        var intervals = ProtectedIntervals(input, direction, turns, effective, minimumWindows: 2);
        return intervals.Length > 1 ? intervals : null;
    }

    internal static SignalFiveLegGeometry.BranchInterval[] ProtectedIntervals(
        SignalInput input, SignalDirection direction, SignalTurn turns, bool effective = true, int minimumWindows = 1)
    {
        var stages = input.Stages;
        bool Serves(int i) => (stages[i].For(direction) & turns) == turns;
        // The dedicated right indication goes dark in clearance, including at the cycle boundary.
        var splitAtRightClearance = input.FiveLegGeometry is not null && turns == SignalTurn.Right;
        bool ContinuesAfter(int i) => Serves(i) && !stages[i].ShowsRedDuringYellow(direction) &&
            (!splitAtRightClearance || !HasRightClearance(stages[i]));
        var windowCount = 0;
        for (var i = 0; i < stages.Count; i++)
            if (Serves(i) && !ContinuesAfter((i + stages.Count - 1) % stages.Count))
                windowCount++;
        if (windowCount < minimumWindows)
            return minimumWindows == 1 && stages.Count > 0 && Enumerable.Range(0, stages.Count).All(ContinuesAfter)
                ? [new(0, input.Cycle)] : [];
        var starts = new double[stages.Count];
        var cycle = 0d;
        for (var i = 0; i < stages.Count; i++)
        {
            starts[i] = cycle;
            cycle += stages[i].Green + stages[i].Yellow + stages[i].AllRed;
        }
        var intervals = new List<SignalFiveLegGeometry.BranchInterval>(windowCount);
        for (var i = 0; i < stages.Count; i++)
        {
            if (!Serves(i) || ContinuesAfter((i + stages.Count - 1) % stages.Count)) continue;
            var end = starts[i] + stages[i].Green;
            var next = (i + 1) % stages.Count;
            while (Serves(next) && ContinuesAfter((next + stages.Count - 1) % stages.Count))
            {
                var preceding = (next + stages.Count - 1) % stages.Count;
                end += stages[preceding].Yellow + stages[next].Green;
                next = (next + 1) % stages.Count;
            }
            intervals.Add(effective ? new(starts[i] + input.StartupLoss, end + input.Extension) : new(starts[i], end));
        }
        return intervals.ToArray();
    }

    private enum LeftWindow { Concurrent, Leading, Lagging, OverlapLeading, OverlapLagging }

    private static LeftWindow LeftTiming(SignalInput input, SignalDirection direction, bool beta = false)
    {
        var masks = input.Stages.Select(s => s.For(direction)).ToArray();
        var left = Enumerable.Range(0, masks.Length).Where(i => masks[i].HasFlag(SignalTurn.Left)).ToHashSet();
        var through = Enumerable.Range(0, masks.Length).Where(i => masks[i].HasFlag(SignalTurn.Through)).ToHashSet();
        if (beta && left.Count > 0 && through.Count > 0)
            return BetaLeftTiming(masks);
        if (left.Count > 0 && left.SetEquals(through)) return LeftWindow.Concurrent;
        int Next(int i) => (i + 1) % masks.Length;
        int Previous(int i) => (i + masks.Length - 1) % masks.Length;
        if (left.Count > 0 && through.Count > 0)
        {
            if (!left.Overlaps(through))
            {
                var leads = left.Any(i => through.Contains(Next(i)));
                var lags = through.Any(i => left.Contains(Next(i)));
                if (leads && lags) return left.Min() < through.Min() ? LeftWindow.Leading : LeftWindow.Lagging;
                if (leads) return LeftWindow.Leading;
                if (lags) return LeftWindow.Lagging;
            }
            else if (left.IsProperSubsetOf(through))
            {
                if (left.Any(i => !through.Contains(Previous(i)))) return LeftWindow.OverlapLeading;
                if (left.Any(i => !through.Contains(Next(i)))) return LeftWindow.OverlapLagging;
            }
        }
        throw new InvalidDataException($"{DirectionName(direction)}의 연동 보정은 좌회전과 직진이 동시 또는 선행·후행으로 배치된 경우에 적용됩니다.");
    }

    private static LeftWindow BetaLeftTiming(SignalTurn[] phases)
    {
        var masks = phases.Select(turns => turns & All).ToArray();
        var left = Array.IndexOf(masks, SignalTurn.Left);
        if (left < 0) return LeftWindow.Concurrent;
        var target = masks.Contains(All) ? All : SignalTurn.Through;
        int Offset(int index, int offset) => (index + offset + masks.Length) % masks.Length;
        var starts = Enumerable.Range(0, masks.Length).Where(i =>
            masks[i] == SignalTurn.Left && masks[Offset(i, -1)] != SignalTurn.Left).ToArray();
        var targetIndex = Array.IndexOf(masks, target);
        var leading = left < targetIndex;

        // KHCS compares the gaps on either side of a single block of left-only phases.
        // A tie or multiple left-only blocks uses the first listed phase of each movement.
        if (starts.Length == 1)
        {
            var start = starts[0];
            var end = start;
            while (masks[Offset(end, 1)] == SignalTurn.Left) end = Offset(end, 1);
            int Gap(int from, int step)
            {
                for (var distance = 1; distance < masks.Length; distance++)
                {
                    var movement = masks[Offset(from, step * distance)];
                    if (movement != SignalTurn.None) return movement == target ? distance : int.MaxValue;
                }
                return int.MaxValue;
            }
            var forward = Gap(end, 1);
            var backward = Gap(start, -1);
            if (forward != backward) leading = forward < backward;
        }
        return target == All ? leading ? LeftWindow.OverlapLeading : LeftWindow.OverlapLagging
            : leading ? LeftWindow.Leading : LeftWindow.Lagging;
    }

    private static double Progression(SignalInput input, SignalApproach approach, CapacityRow row, double x, double uniform)
    {
        if (approach.GreenArrival is not double arrival || row.Demand <= 0 || uniform <= 0) return 1;
        var cycle = input.Cycle;
        var throughRatio = DisplayedGreen(input, approach.Direction, SignalTurn.Through) / cycle;
        var entryRatio = DisplayedGreen(input, approach.Direction, row.Turns, includeContinuingProtected: input.FiveLegGeometry is null) / cycle;
        if (Math.Abs(arrival - throughRatio) < 1e-12 || entryRatio <= 0 || entryRatio >= 1) return 1;

        // Equations 8-10, 8-13 and table 8-5, with flow and green duration expressed as ratios.
        var movementArrival = arrival;
        var phasePart = 0d;
        if (row.Turns == SignalTurn.Left)
        {
            var pattern = LeftTiming(input, approach.Direction);
            if (pattern != LeftWindow.Concurrent)
            {
                var overlap = pattern is LeftWindow.OverlapLeading or LeftWindow.OverlapLagging;
                var sign = pattern is LeftWindow.Leading or LeftWindow.OverlapLeading ? 1 : -1;
                var greenRate = arrival / throughRatio;
                var redRate = (1 - arrival) / (1 - throughRatio);
                movementArrival = Math.Clamp(entryRatio * (overlap ? greenRate : redRate), 0, 1);
                var areaRatio = overlap ? (throughRatio - entryRatio) * (1 - throughRatio)
                    : throughRatio * (1 - throughRatio - entryRatio);
                phasePart = sign * .5 * (greenRate - redRate) * cycle * areaRatio / uniform;
            }
        }

        var red = 1 - entryRatio;
        var remaining = 1 - movementArrival;
        if (x >= 1) return remaining / red + phasePart;
        var demandPerSaturationFlow = row.Demand / row.Saturation;
        var greenDemand = demandPerSaturationFlow * movementArrival / entryRatio;
        if (greenDemand >= Math.BitDecrement(1d) && row.Turns == SignalTurn.Through)
            throw new InvalidDataException($"{DirectionName(approach.Direction)} 접근로의 직진 차로군은 주기 포화도가 1 미만이지만 " +
                "녹색시간 도착 교통류율이 포화교통류율 이상입니다. 편람 식 8-10으로 연동보정계수를 산정할 수 없습니다. " +
                "현장에서 관측한 녹색신호 도착률, 표시 녹색 및 진입신호연장시간을 확인하세요.");
        if (greenDemand >= 1) return remaining / red + phasePart;
        var numerator = remaining * (red + demandPerSaturationFlow * remaining / (1 - greenDemand));
        var denominator = red * red / (1 - demandPerSaturationFlow);
        return numerator / denominator + phasePart;
    }

    private sealed record CapacityRow(SignalTurn Turns, int[] Lanes, double Volume, double Demand, double Green,
        double Saturation, double Capacity, double Queue, SignalRightResult? Right = null, double LeftDemand = 0, double? Uniform = null,
        double? UniformAtSaturation = null, IReadOnlyList<SignalUTurnMovement>? UTurnMovements = null,
        SharedUTurnCapacity? SharedUTurn = null, SignalThroughRoutes ThroughRoutes = SignalThroughRoutes.None,
        double? LeftCapacity = null, double? SplitProgression = null, double? PreAppendixCapacity = null,
        double? KhcsRightGreenDemand = null, int BetaUTurnIterations = 0);

    private static double BetaProgression(SignalInput input, SignalApproach approach, CapacityRow row, double x, double uniform)
    {
        if (approach.GreenArrival is not double arrival) return 1;
        // Coordination uses displayed green. The beta uses effective green for the saturation test.
        var cycle = input.Cycle;
        var throughRatio = DisplayedGreen(input, approach.Direction, SignalTurn.Through) / cycle;
        if (throughRatio <= 0 || Math.Abs(arrival - throughRatio) <= .001) return 1;
        var ratio = (row.Turns == SignalTurn.Left ? BetaDisplayedLeftGreen(input, approach.Direction)
            : DisplayedGreen(input, approach.Direction, row.Turns)) / cycle;
        if (ratio <= 0 || ratio >= 1) return 1;
        var red = 1 - ratio;
        var movementArrival = arrival;
        var flowOnGreen = row.Demand / ratio * movementArrival;
        var timingAdjustment = 0d;
        var nonconcurrentLeft = false;
        if (row.Turns == SignalTurn.Left && throughRatio < 1)
        {
            var timing = LeftTiming(input, approach.Direction, beta: true);
            if (timing != LeftWindow.Concurrent)
            {
                nonconcurrentLeft = true;
                var overlap = timing is LeftWindow.OverlapLeading or LeftWindow.OverlapLagging;
                var greenRate = arrival / throughRatio;
                var redRate = (1 - arrival) / (1 - throughRatio);
                var rate = overlap ? greenRate : redRate;
                movementArrival = row.Demand > 0 ? ratio * rate : 0;
                flowOnGreen = row.Demand * rate;
                var sign = timing is LeftWindow.Leading or LeftWindow.OverlapLeading ? 1 : -1;
                var areaRatio = overlap ? (throughRatio - ratio) * (1 - throughRatio)
                    : throughRatio * (1 - throughRatio - ratio);
                if (row.Demand > 0 && uniform > .0001)
                    timingAdjustment = sign * .5 * (greenRate - redRate) * cycle * areaRatio / uniform;
            }
        }
        var remaining = 1 - movementArrival;
        if (x >= 1)
        {
            var factorAtSaturation = remaining / red + timingAdjustment;
            return factorAtSaturation >= 0 ? factorAtSaturation : (1 - arrival) / red;
        }
        if (nonconcurrentLeft && row.Capacity > 0 && row.Demand >= row.Capacity)
            return remaining / red + timingAdjustment;
        var spareOnGreen = row.Saturation - flowOnGreen;
        var spareAverage = row.Saturation - row.Demand;
        // A negative but nonzero spare flow still enters the beta's undersaturation formula.
        if (Math.Abs(spareOnGreen) < .0001 || Math.Abs(spareAverage) < .0001) return 1 + timingAdjustment;

        var redSeconds = cycle * red;
        var uniformDenominator = red * (redSeconds + row.Demand * redSeconds / spareAverage);
        if (Math.Abs(uniformDenominator) < .0001) return 1 + timingAdjustment;
        return remaining * (redSeconds + row.Demand * cycle * remaining / spareOnGreen) / uniformDenominator + timingAdjustment;
    }

    private static SignalResult Evaluate(SignalInput input, bool compareCardinalBeta = false, bool compareFiveLegBranchGreens = false,
        IReadOnlyDictionary<SignalDirection, IReadOnlyDictionary<SignalThroughRoutes, SignalVolume>>? recordedBranches = null,
        bool timingDisplay = false, IReadOnlyList<SignalDirection>? leftRightArrowOnly = null)
    {
        var previous = evaluatedPeriod;
        evaluatedPeriod = input.AnalysisPeriod;
        try { return EvaluatePeriod(input, compareCardinalBeta, compareFiveLegBranchGreens, recordedBranches, timingDisplay, leftRightArrowOnly); }
        finally { evaluatedPeriod = previous; }
    }

    private static SignalResult EvaluatePeriod(SignalInput input, bool compareCardinalBeta, bool compareFiveLegBranchGreens,
        IReadOnlyDictionary<SignalDirection, IReadOnlyDictionary<SignalThroughRoutes, SignalVolume>>? recordedBranches,
        bool timingDisplay, IReadOnlyList<SignalDirection>? leftRightArrowOnly)
    {
        var cycle = input.Cycle;
        var approaches = new List<SignalApproachResult>();
        var geometry = input.FiveLegGeometry;
        var closedEntries = geometry?.Legs.Where(leg => !leg.HasEntry).Select(leg => leg.Direction).ToHashSet();
        var manualExitRestrictions = !compareFiveLegBranchGreens && geometry?.Legs.Any(leg => !leg.HasExit) == true;
        foreach (var configuredApproach in input.Approaches)
        {
            var approach = configuredApproach;
            var sharedAll = approach.Lanes is [{ Turns: Lanes }];
            if (compareCardinalBeta && sharedAll && !approach.ProhibitRightOnRed)
            {
                approaches.Add(EvaluateBetaThreeMovementRtor(input, approach));
                continue;
            }
            double? nominalRightTailSaturation = null;
            var betaSharedRightTail = compareCardinalBeta && (SharedRightWithExclusiveTail(approach) ||
                GreenOnlySharedRightTail(approach) || BetaRedRightTailWithoutUTurn(approach));
            var betaSharedRightLane = -1;
            int[] betaExclusiveRightNumbers = [];
            var betaReassignedSharedRight = false;
            if (betaSharedRightTail)
            {
                betaSharedRightLane = approach.Lanes.Count - approach.Lanes.Count(lane => lane.Turns == SignalTurn.Right) - 1;
                betaExclusiveRightNumbers = Enumerable.Range(betaSharedRightLane + 2, approach.Lanes.Count - betaSharedRightLane - 1).ToArray();
                var sharedFlow = BaseSaturation(approach.Lanes[betaSharedRightLane].Width, approach.Grade);
                var throughFlow = ExclusiveThroughSaturation(approach);
                var preliminaryUse = AllocateThroughRight(input, approach, approach.Through.Equivalent(approach.Phf),
                    approach.Right.Equivalent(approach.Phf), sharedFlow, throughFlow, compareKhcsBeta: true).Use;
                if (preliminaryUse == SignalRightTurn.LaneUse.RightOnly)
                {
                    // A shared lane reassigned to right turns joins the exclusive right-turn group.
                    var lanes = approach.Lanes.ToArray();
                    lanes[betaSharedRightLane] = lanes[betaSharedRightLane] with { Turns = SignalTurn.Right };
                    approach = approach with { Lanes = lanes };
                    betaReassignedSharedRight = !approach.ProhibitRightOnRed;
                }
                else
                {
                    nominalRightTailSaturation = ExclusiveRightSaturation(approach);
                    approach = approach with { Lanes = approach.Lanes.Take(betaSharedRightLane + 1).ToArray() };
                }
            }
            if (closedEntries?.Contains(approach.Direction) == true) continue;
            var origin = geometry?.Legs.Single(leg => leg.Direction == approach.Direction);
            var filteredExitTurns = compareFiveLegBranchGreens
                ? geometry!.KhcsExitFilter(origin!, approach) : SignalTurn.None;
            var closedThroughRoutes = SignalThroughRoutes.None;
            if (manualExitRestrictions)
                (filteredExitTurns, closedThroughRoutes) = geometry!.ClosedExitMovements(origin!);
            var betaThroughOnly = compareFiveLegBranchGreens && filteredExitTurns.HasFlag(SignalTurn.Right) &&
                approach.Lanes.Any(lane => lane.Turns == ThroughRight);
            // The beta keeps this lane for straight capacity even when the main straight destination is closed.
            if (betaThroughOnly || manualExitRestrictions && (filteredExitTurns & ThroughRight) != 0 &&
                approach.Lanes.Any(lane => lane.Turns == ThroughRight))
                approach = approach with
                {
                    Lanes = approach.Lanes.Select(lane => lane.Turns == ThroughRight
                        ? lane with { Turns = betaThroughOnly ? SignalTurn.Through : ThroughRight & ~filteredExitTurns } : lane).ToArray(),
                };
            var multiLegSharedRight = geometry is not null && approach.Lanes.Any(lane => lane.Turns == ThroughRight);
            var usesDirectionalThrough = approach.BranchDemand is not null ||
                manualExitRestrictions && geometry!.NeedsDirectionalThroughForClosure(origin!.Id, closedThroughRoutes);
            var separatelyAnalyzedBranches = multiLegSharedRight && !compareFiveLegBranchGreens && usesDirectionalThrough;
            var mainGreenRoutes = SignalThroughRoutes.None;
            (SignalLane Lane, int Number, SignalThroughRoutes Routes)[]? mainGreenLanes = null;
            if (multiLegSharedRight)
            {
                var from = origin!.Id;
                if (separatelyAnalyzedBranches)
                {
                    var lanes = SignalFiveLegGeometry.ThroughLaneSets(approach, geometry!.Branches.Where(mark => mark.From == from))
                        .Select(row => (row.Lane, row.Number, Routes: row.Routes & ~closedThroughRoutes))
                        .Where(row => row.Routes != SignalThroughRoutes.None).ToArray();
                    if (lanes.Any(lane => lane.Routes.HasFlag(SignalThroughRoutes.Main)))
                    {
                        var routes = lanes.Aggregate(SignalThroughRoutes.None, (all, lane) => all | lane.Routes);
                        if (geometry.HasSingleCommonThroughGreen(input, from, routes))
                            mainGreenLanes = lanes;
                        else
                        {
                            var sameGreen = SignalFiveLegGeometry.ThroughMovements.Where(item => routes.HasFlag(item.Route) &&
                                    geometry.HasSingleCommonThroughGreen(input, from, item.Route))
                                .Aggregate(SignalThroughRoutes.Main, (all, item) => all | item.Route);
                            mainGreenLanes = lanes.SelectMany(lane => geometry.ThroughLaneGreenGroups(input, approach, from, lane.Number, lane.Routes, lane.Lane)
                                    .Select(group => (lane.Lane, lane.Number, Routes: group & sameGreen)))
                                .Where(lane => lane.Routes != SignalThroughRoutes.None).ToArray();
                        }
                        mainGreenRoutes = mainGreenLanes.Aggregate(SignalThroughRoutes.Main, (all, lane) => all | lane.Routes);
                    }
                }
                if (!compareFiveLegBranchGreens && !usesDirectionalThrough &&
                    SignalFiveLegGeometry.ThroughMovements.Skip(1).Any(item => geometry!.ExplicitBranchGreen(input, from, item.Route) > 0))
                    throw new InvalidDataException("5·6지 별도 녹색 직진 분기의 편람 분석은 분기별 교통량을 입력하세요.");
            }
            var distributeMainThrough = mainGreenLanes is not null;
            var restrictedThroughLanes = mainGreenLanes?.Any(lane => lane.Routes != mainGreenRoutes) == true ? mainGreenLanes : null;
            bool IsSeparateThroughLane(int index) => separatelyAnalyzedBranches && index < approach.Lanes.Count &&
                approach.Lanes[index].Turns == SignalTurn.Through;
            var arrowOnlySharedLeft = leftRightArrowOnly?.Contains(approach.Direction) == true &&
                !approach.ProhibitRightOnRed && !approach.Left.IsEmpty();
            // Table 8-37 assumes one common green. Where the protected movements have different greens,
            // use the existing movement-specific allocation and delay procedure for this approach.
            var compareKhcsBeta = compareCardinalBeta || compareFiveLegBranchGreens && multiLegSharedRight ||
                UsesUnequalSharedLaneGreens(input, approach);
            if (compareCardinalBeta && AdjacentUTurnAndThrough(approach))
            {
                approaches.Add(EvaluateBetaAdjacentUTurnAndThrough(input, approach));
                continue;
            }
            if (!compareCardinalBeta && geometry is null && AdjacentUTurnAndThrough(approach))
            {
                approaches.Add(EvaluateManualAdjacentUTurnAndThrough(input, approach));
                continue;
            }
            // Table 8-12 and Eq. 8-18 supply the permissive left movement. Reuse the
            // shared-lane allocation and delay path when the marked left/through lane shares straight demand.
            if (geometry is null && PermissiveOnLeftThrough(approach))
            {
                approaches.Add(EvaluateBetaLeftAndThrough(input, approach,
                    withSharedRight: approach.Lanes[^1].Turns == ThroughRight, timingDisplay: timingDisplay,
                    blockUnservedLeft: !compareKhcsBeta));
                continue;
            }
            if (compareKhcsBeta && (SharedPureLeft(approach) || MixedPureLeft(approach) ||
                SharedCombinedLeft(approach) || ExclusiveCombinedLeft(approach)))
            {
                approaches.Add(EvaluateBetaLeftAndThrough(input, approach));
                continue;
            }
            if (compareKhcsBeta && ExclusiveCombinedLeft(approach, includeSeparateRight: true) &&
                approach.Lanes.Count(lane => lane.Turns == SignalTurn.Left) > 1 && approach.Lanes[^1].Turns == SignalTurn.Right)
            {
                var rightGroup = EvaluateBetaPermissiveSeparateRight(input, approach, timingDisplay);
                var straightAndLeft = approach with { Lanes = approach.Lanes.Take(approach.Lanes.Count - 1).ToArray() };
                approaches.Add(EvaluateBetaLeftAndThrough(input, straightAndLeft, rightGroup));
                continue;
            }
            if (compareKhcsBeta && PermissiveWithSeparateRight(approach))
            {
                var rightGroup = EvaluateBetaPermissiveSeparateRight(input, approach, timingDisplay);
                var straightAndLeft = approach with { Lanes = approach.Lanes.Take(approach.Lanes.Count - 1).ToArray() };
                approaches.Add(EvaluateBetaLeftAndThrough(input, straightAndLeft, rightGroup));
                continue;
            }
            if (compareKhcsBeta && PermissiveWithSharedRight(approach))
            {
                approaches.Add(EvaluateBetaLeftAndThrough(input, approach, withSharedRight: true, timingDisplay: timingDisplay));
                continue;
            }
            var branchVolumes = recordedBranches?.GetValueOrDefault(approach.Direction);
            var betaPedestrianOnlyUTurn = compareKhcsBeta && approach.UTurnTiming is { IncludesProtectedLeft: false };
            var branchDemand = branchVolumes?.Values.Sum(volume => volume.Equivalent(approach.Phf)) ?? 0;
            var betaSupply = compareFiveLegBranchGreens ? input.FiveLegGeometry!.GetBetaThroughSupply(input, approach, branchVolumes,
                aggregateFileDemand: recordedBranches is null) : null;
            if (betaThroughOnly && betaSupply is { } supply && branchVolumes is not null)
            {
                // Closing the right exit makes the former shared lane available to each timed straight movement.
                var saturation = configuredApproach.Lanes.Where(lane => lane.Turns == ThroughRight)
                    .Sum(lane => BaseSaturation(lane.Width, approach.Grade));
                betaSupply = supply with
                {
                    Branches = supply.Branches.ToDictionary(pair => pair.Key, pair => branchVolumes.ContainsKey(pair.Key)
                        ? pair.Value with { Capacity = pair.Value.Capacity + saturation * pair.Value.Green / cycle }
                        : pair.Value),
                };
            }
            var branchVolume = branchVolumes?.Values.Sum(volume => volume.Total) ?? 0;
            // The beta falls back to the approach total for the through group when no lane has a queue.
            var betaUnassignedQueue = compareFiveLegBranchGreens && approach.Lanes.All(lane => lane.Queue == 0)
                ? approach.UnassignedInitialQueue.GetValueOrDefault() : 0;
            var analysisLanes = approach.Lanes.ToList();
            var through = approach.Through.Equivalent(approach.Phf);
            var rightDemand = approach.Right.Equivalent(approach.Phf);
            var pooledBranchDemand = SignalFiveLegGeometry.ThroughMovements.Skip(1).Where(item => mainGreenRoutes.HasFlag(item.Route))
                .Sum(item => SignalFiveLegGeometry.ThroughDemand(approach, item.Route).Equivalent(approach.Phf));
            var mainOnReclassifiedThrough = 0d;
            var sharedThroughDemand = through;
            double? manualSharedGreenRight = null;
            var sharedSeparateBranchDemand = 0d;
            SignalRightResult? betaTimedBranchRight = null;
            var sharedThroughVolume = approach.Through.Total;
            var extraThroughSaturation = 0d;
            var betaAuxiliaryLane = compareKhcsBeta && approach.RightTiming is { StorageMetres: > 0 } and
                ({ Geometry: null } or { Geometry.AuxiliaryLaneMetres: not null });
            var auxiliaryWidth = approach.RightTiming?.Geometry?.AuxiliaryLaneWidth ?? approach.Lanes[^1].Width;
            double? betaAuxiliaryFlow = betaAuxiliaryLane ? BaseSaturation(auxiliaryWidth, approach.Grade) : null;
            var betaIsland = compareKhcsBeta && approach.RightTiming?.Geometry is { IslandMetres: > 0, AuxiliaryLaneMetres: null };
            var betaPromotedBay = false;
            var betaUnusedZeroThroughBay = false;
            var betaRedOnly = false;
            var betaTailTakesGreenRight = false;
            var betaEmptySharedRight = false;
            var betaUnusedMultilegRight = false;
            var betaReclassifiedRight = false;
            var betaTimedBranchExclusiveRight = false;
            List<SignalLaneDemand>? laneAllocation = null;
            var sharedLane = analysisLanes.FindIndex(l => l.Turns == ThroughRight);
            var betaUnequalLeft = compareKhcsBeta && HasUnequalLeftThroughGreen(input, approach);
            var sharedCount = approach.Lanes.Count(lane => lane.Turns == All);
            var multipleShared = sharedCount > 1;
            var betaMultipleShared = compareKhcsBeta && multipleShared;
            var betaSharedArrival = compareKhcsBeta && sharedCount > 0 && approach.GreenArrival.HasValue;
            var betaSingleSharedArrival = betaSharedArrival && sharedCount == 1;
            var betaDirectionGreens = betaUnequalLeft || betaMultipleShared || betaSingleSharedArrival;
            var manualMultipleShared = !compareKhcsBeta && multipleShared && SupportsSharedLaneEquilibrium(input, approach);
            var manualSplitShared = !compareKhcsBeta && SupportsSplitSharedGreen(input, approach);
            var betaStoredRight = betaMultipleShared && sharedLane >= 0 && !approach.ProhibitRightOnRed &&
                approach.RightTiming is { StorageMetres: > 0 };
            var betaZeroDemand = betaDirectionGreens && (approach.Left.IsEmpty() || approach.Through.IsEmpty());
            var allocatedLeft = UsesLeftAllocation(approach) || betaDirectionGreens || manualMultipleShared;
            var betaThroughGreen = betaDirectionGreens ? EffectiveGreen(input, approach.Direction, SignalTurn.Through) : 0;
            var betaLeftGreen = betaUnequalLeft ? BetaLeftGreen(input, approach.Direction) : betaThroughGreen;
            var compareRightSignal = (compareKhcsBeta || compareFiveLegBranchGreens) && approach.DedicatedRightSignal;
            var betaFiveLegWithoutThroughLane = compareFiveLegBranchGreens &&
                !approach.Lanes.Any(lane => lane.Turns.HasFlag(SignalTurn.Through));
            if (compareRightSignal)
            {
                var throughGreen = betaFiveLegWithoutThroughLane ? 0 :
                    Math.Max(0, EffectiveGreen(input, approach.Direction, SignalTurn.Through));
                rightDemand = SignalRightTurn.BetaDedicatedDemand(cycle, throughGreen, rightDemand);
            }
            var hasInitialQueue = approach.Lanes.Any(lane => lane.Queue > 0);
            Dictionary<int, double>? observed = null;
            var betaProtectedAdjacent = compareKhcsBeta && approach.UTurnTiming is null && approach.Lanes[0].Turns == UTurnLeft &&
                approach.Lanes.Any(lane => lane.Turns == SignalTurn.Left);
            var betaProtectedLeftAllocation = 0d;
            var betaSharedUTurn = betaProtectedAdjacent ? BetaProtectedAdjacentUTurnCapacity(input, approach, out betaProtectedLeftAllocation) :
                compareKhcsBeta && approach.UTurnTiming is not null && approach.Lanes[0].Turns == UTurnLeft
                ? SharedPedestrianUTurnCapacity(input, approach, approach.Lanes[0], 1, compareKhcsBeta: true) : null;
            var betaProtectedReclassified = betaProtectedAdjacent && betaSharedUTurn is null;
            if (betaProtectedReclassified)
                analysisLanes[0] = analysisLanes[0] with { Turns = SignalTurn.UTurn };
            var betaAdjacentLeft = betaProtectedAdjacent || betaSharedUTurn is not null && approach.Lanes.Any(lane => lane.Turns == SignalTurn.Left);
            var adjacentLeft = !compareKhcsBeta && approach.Lanes[0].Turns == UTurnLeft &&
                approach.Lanes.Any(lane => lane.Turns == SignalTurn.Left);
            var sharedLeft = adjacentLeft ? SharedUTurnLeftFraction(input, approach) : 1;
            if (adjacentLeft && approach.UTurn.IsEmpty())
                analysisLanes[0] = analysisLanes[0] with { Turns = SignalTurn.Left };
            else if (adjacentLeft && sharedLeft == 0)
                analysisLanes[0] = analysisLanes[0] with { Turns = SignalTurn.UTurn };
            var betaStoredRightWithUTurn = betaSharedUTurn is not null && sharedLane >= 0 && !approach.ProhibitRightOnRed &&
                (betaAuxiliaryLane || betaIsland) && !approach.DedicatedRightSignal && approach.BranchDemand is null;
            var betaUnusedCardinalGreenRight = compareKhcsBeta && input.FiveLegGeometry is null &&
                approach.ProhibitRightOnRed && betaSharedUTurn is not null && through > 0 && rightDemand == 0;
            var betaUnusedCardinalBay = compareKhcsBeta && input.FiveLegGeometry is null && !allocatedLeft && sharedLane >= 0 &&
                !approach.ProhibitRightOnRed && betaAuxiliaryLane && (rightDemand == 0 || through == 0 && betaSharedUTurn is null);
            var betaUnusedCardinalIsland = betaIsland && input.FiveLegGeometry is null && !allocatedLeft && sharedLane >= 0 &&
                !approach.ProhibitRightOnRed && !approach.DedicatedRightSignal && betaSharedUTurn is null &&
                !approach.Lanes.Any(lane => lane.Turns == SignalTurn.Right) && (through == 0 || rightDemand == 0);
            var betaUnusedZeroThroughIsland = betaUnusedCardinalIsland && through == 0;
            betaUnusedZeroThroughBay = betaUnusedCardinalBay && through == 0 && betaSharedUTurn is null;
            if (betaUnusedZeroThroughBay || betaUnusedZeroThroughIsland) rightDemand = 0;
            var laneTurns = approach.Lanes.Select(lane => lane.Turns);
            var betaBranchesWithoutMain = compareFiveLegBranchGreens && through == 0 && sharedLane >= 0 &&
                !approach.ProhibitRightOnRed && !approach.DedicatedRightSignal;
            var twoStraightLanes = laneTurns.SequenceEqual([SignalTurn.Left, SignalTurn.Through, SignalTurn.Through, ThroughRight]);
            var multipleStraightLanesForGreenRight = approach.ProhibitRightOnRed && HasStraightLanesAndSharedRight(approach);
            var betaDualTimedIsland = betaIsland && !approach.ProhibitRightOnRed && !approach.DedicatedRightSignal &&
                twoStraightLanes && betaSupply is { Branches.Count: 2, SharedDemand: 0 };
            var betaSingleTimedBranchWithoutMain = betaBranchesWithoutMain && twoStraightLanes &&
                !betaAuxiliaryLane && !betaIsland && betaSupply is { Branches.Count: 1, SharedDemand: 0 } &&
                branchVolumes is { Count: 1 } && branchVolumes.Keys.All(betaSupply.Branches.ContainsKey);
            var betaOnlyTimedBranchesWithoutMain = betaBranchesWithoutMain && betaSupply is { SharedDemand: 0 } &&
                (betaSupply.Branches.Count == 1 && laneTurns.SequenceEqual([SignalTurn.Left, SignalTurn.Through, ThroughRight]) ||
                    betaSupply.Branches.Count == 2 && twoStraightLanes || betaSingleTimedBranchWithoutMain);
            var betaCommonTimedBranchesWithoutMain = betaBranchesWithoutMain && twoStraightLanes &&
                betaSupply?.Branches.Count == 1 && (betaSupply.SharedDemand > 0 || branchVolumes is null &&
                    geometry!.HasSeparateBranchLaneMarkings(origin!.Id));
            var betaInactiveCommonGreenOnly = compareFiveLegBranchGreens && approach.ProhibitRightOnRed && through == 0 &&
                multipleStraightLanesForGreenRight && betaSupply?.Branches.Count == 1 && branchVolumes is null &&
                geometry!.HasSeparateBranchLaneMarkings(origin!.Id);
            var betaShowsIdleCommonBranch = branchVolumes is null && (betaCommonTimedBranchesWithoutMain || betaInactiveCommonGreenOnly);
            var betaBranchRightWithoutMain = betaOnlyTimedBranchesWithoutMain || betaCommonTimedBranchesWithoutMain;
            var evaluatesActiveBay = betaAuxiliaryLane && betaBranchRightWithoutMain;
            var betaMixedTimedIsland = betaIsland && !approach.ProhibitRightOnRed && !approach.DedicatedRightSignal &&
                twoStraightLanes && betaSupply is { Branches.Count: 1, SharedDemand: > 0 };
            var betaTimedIsland = betaIsland && !approach.ProhibitRightOnRed && !approach.DedicatedRightSignal &&
                (betaBranchRightWithoutMain || betaDualTimedIsland || betaMixedTimedIsland || betaSupply is { Branches.Count: 1, SharedDemand: 0 } &&
                    laneTurns.SequenceEqual([SignalTurn.Left, SignalTurn.Through, ThroughRight]));
            var betaTimedIslandRedOnly = false;
            var betaMixedTimedSharedRight = false;
            var betaBranchOnlyGreenRight = false;
            var betaIslandUsesCommonBranch = false;
            if (betaShowsIdleCommonBranch)
            {
                var common = betaSupply!.Branches.Keys.Single() == SignalThroughRoutes.Left
                    ? SignalThroughRoutes.Right : SignalThroughRoutes.Left;
                var green = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                betaSupply = betaSupply with { CommonBranch = new(common, green, BaseSaturation(3, approach.Grade) * green / cycle) };
            }
            var betaExclusiveRightUsesAssignedRed = betaBranchRightWithoutMain && branchDemand == 0 &&
                !betaAuxiliaryLane && !betaIsland && rightDemand > 0;
            // With storage and no through demand, KHCS retains the right-turn input but assigns no right-turn flow.
            if (betaStoredRightWithUTurn && through == 0 ||
                (evaluatesActiveBay || betaTimedIsland && through == 0) && branchDemand == 0)
                rightDemand = 0;
            if (!compareKhcsBeta && geometry is null && GreenOnlySharedRightTail(approach))
            {
                // Footnote 4 (p. 371) applies the left/through shared-lane equilibrium to green-only right turns.
                var (sharedThrough, sharedRight) = BalanceGreenOnlySharedRight(approach, through, rightDemand);
                var throughSaturation = ExclusiveThroughSaturation(approach);
                var rightSaturation = ExclusiveRightSaturation(approach);
                sharedThroughDemand = sharedThrough;
                manualSharedGreenRight = sharedRight;
                sharedThroughVolume = through > 0 ? PartitionVolume(approach.Through.Total, sharedThrough, through) : 0;
                if (sharedRight == 0)
                    analysisLanes[sharedLane] = analysisLanes[sharedLane] with { Turns = SignalTurn.Through };
                else if (sharedThrough == 0)
                    analysisLanes[sharedLane] = analysisLanes[sharedLane] with { Turns = SignalTurn.Right };
                laneAllocation = analysisLanes.Select((lane, index) =>
                {
                    var laneThrough = index == sharedLane ? sharedThrough : lane.Turns == SignalTurn.Through
                        ? (through - sharedThrough) * BaseSaturation(lane.Width, approach.Grade) / throughSaturation : 0;
                    var laneRight = index == sharedLane ? sharedRight : lane.Turns == SignalTurn.Right
                        ? (rightDemand - sharedRight) * BaseSaturation(lane.Width, approach.Grade) / rightSaturation : 0;
                    var laneLeft = !adjacentLeft && lane.Turns == SignalTurn.Left ? approach.Left.Equivalent(approach.Phf) : 0;
                    return new SignalLaneDemand(index + 1, lane.Turns, laneThrough, laneRight,
                        lane.Turns.HasFlag(SignalTurn.Right) ? laneRight : null, Left: laneLeft);
                }).ToList();
                if (analysisLanes[sharedLane].Turns != ThroughRight)
                    sharedThroughVolume = sharedThroughDemand = 0;
            }
            else if (allocatedLeft)
            {
                if (betaMultipleShared)
                    laneAllocation = AllocateBetaMultipleSharedLanes(input, approach);
                else if (betaZeroDemand && approach.Left.IsEmpty() && approach.Through.IsEmpty())
                    // The beta retains both lane markings and their nominal capacities when neither direction has demand.
                    laneAllocation = approach.Lanes.Select((lane, index) => new SignalLaneDemand(index + 1, lane.Turns, 0, 0, null)).ToList();
                else
                    laneAllocation = manualMultipleShared && sharedLane < 0 ? AllocateSharedLaneEquilibrium(approach)
                        : AllocateLeftAndThrough(input, approach, compareKhcsBeta);
                if (compareKhcsBeta && approach.DedicatedRightSignal)
                    laneAllocation[^1] = laneAllocation[^1] with { Right = rightDemand };
                if (compareKhcsBeta && sharedLane >= 0 && approach.ProhibitRightOnRed)
                    betaReclassifiedRight = laneAllocation[sharedLane].Turns == SignalTurn.Right;
                else if (compareKhcsBeta && sharedLane >= 0 && !betaStoredRight)
                {
                    var throughReclassified = laneAllocation.Any(lane => lane.Auxiliary);
                    betaPromotedBay = betaAuxiliaryLane && throughReclassified;
                    betaUnusedZeroThroughBay = betaPromotedBay && through == 0 && rightDemand > 0 &&
                        laneAllocation.Any(lane => lane.Auxiliary && lane.Right == 0);
                    if (betaUnusedZeroThroughBay) rightDemand = 0;
                    betaRedOnly = betaIsland && throughReclassified ||
                        !betaAuxiliaryLane && rightDemand == 0 && laneAllocation[sharedLane].Turns == SignalTurn.Through;
                    betaEmptySharedRight = betaMultipleShared && betaRedOnly && rightDemand == 0 &&
                        approach.RightTiming is { StorageMetres: 0 };
                    betaReclassifiedRight = laneAllocation[sharedLane].Turns == SignalTurn.Right &&
                        (betaAuxiliaryLane || betaIsland || approach.RightTiming!.StorageMetres == 0);
                    if (laneAllocation[sharedLane].Turns != ThroughRight && !betaPromotedBay && !betaRedOnly && !betaReclassifiedRight)
                        throw new InvalidDataException("좌·직 및 직·우 공용차로가 함께 있는 접근로의 우회전 차로 전환은 KHCS 베타 대조가 필요합니다.");
                }
                analysisLanes = laneAllocation.Select(l => l.Auxiliary ? new SignalLane(l.Turns, auxiliaryWidth,
                        approach.RightTiming?.Geometry?.AuxiliaryInitialQueue ?? 0)
                    : approach.Lanes[l.Lane - 1] with { Turns = l.Turns }).ToList();
                observed = ObservedVolumes(approach, laneAllocation);
                sharedThroughDemand = laneAllocation.SingleOrDefault(l => l.Turns == ThroughRight)?.Through ?? 0;
                if (betaRedOnly)
                {
                    if (analysisLanes.Count == approach.Lanes.Count)
                        analysisLanes.Add(new(SignalTurn.Right, approach.Lanes[sharedLane].Width));
                    laneAllocation.RemoveAll(lane => lane.Auxiliary);
                    laneAllocation[sharedLane] = laneAllocation[sharedLane] with { Right = rightDemand };
                }
            }
            else if (sharedLane >= 0)
            {
                var original = analysisLanes[sharedLane];
                var baseFlow = BaseSaturation(original.Width, approach.Grade);
                extraThroughSaturation = mainGreenLanes?.Sum(lane => BaseSaturation(lane.Lane.Width, approach.Grade)) ??
                    analysisLanes.Where((lane, index) => lane.Turns == SignalTurn.Through && !IsSeparateThroughLane(index))
                        .Sum(lane => BaseSaturation(lane.Width, approach.Grade));
                var allocation = restrictedThroughLanes is not null
                    ? AllocateRestrictedThroughRight(input, approach, restrictedThroughLanes, through, rightDemand, baseFlow)
                    : AllocateThroughRight(input, approach, through + pooledBranchDemand + (multiLegSharedRight ? branchDemand : 0),
                        rightDemand, baseFlow, extraThroughSaturation, compareKhcsBeta, distributeMainThrough ? through : double.PositiveInfinity,
                        betaSharedUTurn?.BetaUTurnIterations ?? 0);
                if ((evaluatesActiveBay || betaTimedIsland && through == 0) &&
                    branchDemand > 0 && rightDemand > 0 && allocation.Use == SignalRightTurn.LaneUse.Separate)
                {
                    rightDemand = 0;
                    allocation = (SignalRightTurn.LaneUse.ThroughOnly, branchDemand, 0);
                }
                // The beta keeps iterating the straight/right split until the U-turn allocation also converges.
                if (allocation.Use == SignalRightTurn.LaneUse.Shared && !approach.ProhibitRightOnRed &&
                    extraThroughSaturation > 0 && betaSharedUTurn?.KhcsRightGreenDemand is double jointGreenRight)
                {
                    var weight = extraThroughSaturation / baseFlow;
                    var jointlyAllocatedThrough = (through - weight * 1.2 * jointGreenRight) / (1 + weight);
                    if (jointlyAllocatedThrough > 0)
                        allocation = (allocation.Use, jointlyAllocatedThrough, SignalRightTurn.GreenRightDemand(cycle,
                            jointlyAllocatedThrough, rightDemand, approach.RightTiming!.StorageMetres));
                }
                var use = allocation.Use;
                if (nominalRightTailSaturation.HasValue && rightDemand > 0 && use != SignalRightTurn.LaneUse.Shared)
                    throw new InvalidDataException("직·우 공용차로가 전용으로 바뀌는 경우의 바깥 우회전 전용차로 배정은 추가 검증이 필요합니다.");
                var timedBranchSharesRight = betaBranchRightWithoutMain && branchVolumes is not null &&
                    (approach.RightTiming is { StorageMetres: 0 } || evaluatesActiveBay || betaTimedIsland) &&
                    use == SignalRightTurn.LaneUse.Shared;
                var betaStraightWithRedOnly = compareKhcsBeta && !betaAuxiliaryLane &&
                    use == SignalRightTurn.LaneUse.Shared && allocation.GreenRight <= 0 && rightDemand > 0 && !timedBranchSharesRight;
                betaTailTakesGreenRight = nominalRightTailSaturation.HasValue && betaStraightWithRedOnly;
                betaPromotedBay = betaAuxiliaryLane && use == SignalRightTurn.LaneUse.Separate;
                betaUnusedMultilegRight = compareFiveLegBranchGreens && use == SignalRightTurn.LaneUse.ThroughOnly && rightDemand == 0;
                betaRedOnly = betaIsland && use == SignalRightTurn.LaneUse.Separate ||
                    betaUnusedMultilegRight && !approach.ProhibitRightOnRed ||
                    compareKhcsBeta && !betaUnusedCardinalGreenRight &&
                    (!betaAuxiliaryLane || betaStoredRightWithUTurn || betaUnusedCardinalBay) && rightDemand == 0 &&
                    use == SignalRightTurn.LaneUse.ThroughOnly ||
                    betaStraightWithRedOnly;
                betaReclassifiedRight = compareKhcsBeta && through > 0 && use == SignalRightTurn.LaneUse.RightOnly &&
                    (betaAuxiliaryLane || betaIsland || approach.RightTiming?.StorageMetres is null or 0);
                if (multiLegSharedRight && branchVolumes is not null && betaSupply is not null)
                {
                    var keepsSharedLane = use == SignalRightTurn.LaneUse.Shared && !approach.ProhibitRightOnRed &&
                        !betaStraightWithRedOnly && (through > 0 || timedBranchSharesRight);
                    var keepsGreenOnlyShared = use == SignalRightTurn.LaneUse.Shared && approach.ProhibitRightOnRed && through > 0;
                    double? commonMarkedSaturation = null;
                    if (keepsGreenOnlyShared && betaSupply.SharedDemand == 0 &&
                        branchVolumes.Count == 1 && betaSupply.Branches.Count == 1)
                    {
                        var route = branchVolumes.Keys.Single();
                        var common = route == SignalThroughRoutes.Left ? SignalThroughRoutes.Right : SignalThroughRoutes.Left;
                        var from = origin!.Id;
                        var phase = geometry!.Phases.Single(phase => phase.From == from && phase.IsMain);
                        if ((common == SignalThroughRoutes.Left ? phase.LeftBranch : phase.RightBranch) &&
                            geometry.HasSingleCommonThroughGreen(input, from, common))
                            commonMarkedSaturation = geometry.Branches.Where(mark => mark.From == from && mark.Routes.HasFlag(route | common))
                                .Sum(mark => BaseSaturation(approach.Lanes[mark.Lane - 1].Width, approach.Grade));
                    }
                    var allRecordedBranchesTimed = betaSupply.Branches.Count > 1 && branchVolumes.Keys.All(betaSupply.Branches.ContainsKey);
                    var onlyCommonBranchActive = (multipleStraightLanesForGreenRight ||
                        twoStraightLanes && (rightDemand == 0 || betaStraightWithRedOnly) && !betaAuxiliaryLane && !betaIsland) &&
                        betaSupply is { Branches.Count: 1, SharedDemand: > 0 } &&
                        branchVolumes.Count == 1 && !branchVolumes.Keys.Any(betaSupply.Branches.ContainsKey);
                    var onlyTimedBranchActive = multipleStraightLanesForGreenRight && through == 0 &&
                        betaSupply is { Branches.Count: 1, SharedDemand: 0 } &&
                        branchVolumes.Count == 1 && branchVolumes.Keys.All(betaSupply.Branches.ContainsKey);
                    var singleTimedBranchWithMain = keepsGreenOnlyShared &&
                        laneTurns.SequenceEqual([SignalTurn.Left, SignalTurn.Through, ThroughRight]) &&
                        betaSupply is { Branches.Count: 1, SharedDemand: 0 } &&
                        branchVolumes.Count == 1 && branchVolumes.Keys.All(betaSupply.Branches.ContainsKey);
                    keepsGreenOnlyShared &= betaSupply.SharedDemand > 0 || commonMarkedSaturation > 0 ||
                        allRecordedBranchesTimed || singleTimedBranchWithMain;
                    var betaTimedBranchesAndGreenRight = approach.ProhibitRightOnRed &&
                        through == 0 && !betaAuxiliaryLane &&
                        (betaSupply is { Branches.Count: 1, SharedDemand: 0 } && branchVolumes.Count == 1 &&
                            betaSupply.Branches.ContainsKey(branchVolumes.Keys.Single()) &&
                            laneTurns.SequenceEqual([SignalTurn.Left, SignalTurn.Through, ThroughRight]) ||
                            multipleStraightLanesForGreenRight && (allRecordedBranchesTimed || onlyCommonBranchActive || onlyTimedBranchActive ||
                                betaSupply is { Branches.Count: 1, SharedDemand: > 0 } && branchVolumes.Count == 2));
                    betaBranchOnlyGreenRight = betaTimedBranchesAndGreenRight && use == SignalRightTurn.LaneUse.Shared;
                    var betaExclusiveGreenRight = betaTimedBranchesAndGreenRight && use == SignalRightTurn.LaneUse.RightOnly;
                    var retainsLaneForTimedBranches = betaUnusedMultilegRight && (betaOnlyTimedBranchesWithoutMain && betaAuxiliaryLane || betaDualTimedIsland) &&
                        betaSupply.Branches.Count == 2 && branchVolumes.Keys.All(betaSupply.Branches.ContainsKey);
                    var redistributesEmptyRightLane = betaUnusedMultilegRight &&
                        (allRecordedBranchesTimed || onlyCommonBranchActive) && !retainsLaneForTimedBranches;
                    var redistributesCommonOnly = onlyCommonBranchActive && (redistributesEmptyRightLane || betaStraightWithRedOnly);
                    var redistributesCommonAndTimedThrough = (betaUnusedMultilegRight ||
                        betaStraightWithRedOnly && twoStraightLanes && !betaIsland && branchVolumes.Count == 1) &&
                        betaSupply.Branches.Count == 1 &&
                        branchVolumes.ContainsKey(betaSupply.Branches.Keys.Single());
                    var keepsIslandRedOnly = betaTimedIsland && use == SignalRightTurn.LaneUse.Separate;
                    betaIslandUsesCommonBranch = filteredExitTurns.HasFlag(SignalTurn.Through) &&
                        betaIsland && use == SignalRightTurn.LaneUse.Separate && through == 0 &&
                        betaSupply.Branches.Count == 0 && branchVolumes.Count == 1 && betaSupply.SharedDemand > 0;
                    if (betaIslandUsesCommonBranch)
                    {
                        // When the branch uses the full main green, KHCS retains the nominal main service
                        // as well as the branch capacity and reports the unused green-right capacity.
                        rightDemand = 0;
                        var green = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                        betaSupply = betaSupply with
                        {
                            MainMovementCapacity = extraThroughSaturation * green / cycle,
                            CommonBranch = new(branchVolumes.Keys.Single(), green, (extraThroughSaturation + baseFlow) * green / cycle),
                        };
                    }
                    betaTimedBranchExclusiveRight = betaBranchRightWithoutMain && (!betaIsland || betaTimedIsland) &&
                        (!betaAuxiliaryLane || evaluatesActiveBay) && use == SignalRightTurn.LaneUse.RightOnly;
                    betaReclassifiedRight |= betaTimedBranchExclusiveRight && (betaAuxiliaryLane || betaTimedIsland);
                    betaExclusiveRightUsesAssignedRed |= betaTimedBranchExclusiveRight && !betaAuxiliaryLane && !betaTimedIsland;
                    if (!betaPromotedBay && !betaReclassifiedRight && !keepsSharedLane && !keepsGreenOnlyShared &&
                        !betaBranchOnlyGreenRight && !betaExclusiveGreenRight &&
                        !redistributesEmptyRightLane && !redistributesCommonOnly && !redistributesCommonAndTimedThrough && !betaTimedBranchExclusiveRight &&
                        !retainsLaneForTimedBranches && !keepsIslandRedOnly && !betaIslandUsesCommonBranch)
                        throw new InvalidDataException("별도 녹색 직진 분기와 우회전의 차로 배정은 추가 검증이 필요합니다.");
                    if (betaPromotedBay || retainsLaneForTimedBranches || keepsIslandRedOnly)
                        betaSupply = betaSupply with
                        {
                            Branches = betaSupply.Branches.ToDictionary(pair => pair.Key, pair => pair.Value with
                            {
                                Capacity = pair.Value.Capacity + (betaPromotedBay || branchVolumes.ContainsKey(pair.Key)
                                    ? baseFlow * pair.Value.Green / cycle : 0),
                            }),
                        };
                    var mixedIslandRedOnly = betaMixedTimedIsland && through > 0 && keepsIslandRedOnly;
                    if (redistributesCommonAndTimedThrough || mixedIslandRedOnly)
                        betaSupply = geometry!.GetBetaThroughSupplyForReassignedRightLane(input, approach, betaSupply.Branches.Values.Single(),
                            branchVolumes, baseFlow, extraThroughSaturation,
                            retainsNominalService: betaAuxiliaryLane || betaTimedIsland && through == 0 || mixedIslandRedOnly);
                    var betaCommonBranchGreenRight = betaTimedBranchesAndGreenRight && betaSupply.SharedDemand > 0;
                    if (redistributesCommonOnly)
                    {
                        var common = branchVolumes.Keys.Single();
                        var green = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                        betaSupply = new(1, branchDemand, betaSupply.Branches.ToDictionary(pair => pair.Key,
                            pair => pair.Value with { Capacity = 0 }))
                        {
                            CommonBranch = !approach.ProhibitRightOnRed && through == 0
                                ? new(common, green, (extraThroughSaturation + baseFlow) * green / cycle) : null,
                        };
                    }
                    else if (keepsGreenOnlyShared || redistributesEmptyRightLane || betaBranchOnlyGreenRight ||
                        betaCommonBranchGreenRight && betaExclusiveGreenRight)
                    {
                        var totalThrough = through + branchDemand;
                        if (betaBranchOnlyGreenRight)
                            sharedSeparateBranchDemand = allocation.Through;
                        else if (keepsGreenOnlyShared)
                            sharedSeparateBranchDemand = allocation.Through * branchDemand / totalThrough;
                        var throughGreen = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                        // The beta uses the unweighted turn mix for branches and the full saturation
                        // when the former through/right lane carries straight traffic only.
                        var greenRight = betaBranchOnlyGreenRight ? SignalRightTurn.BetaGreenOnlyDemand(cycle, throughGreen,
                            rightDemand, approach.RightTiming?.StorageMetres ?? 0) : rightDemand;
                        var sharedLaneSaturation = redistributesEmptyRightLane ? baseFlow :
                            baseFlow * allocation.Through / (allocation.Through + greenRight);
                        var retainedBranches = betaSupply.Branches;
                        var proportionalSaturation = allRecordedBranchesTimed || singleTimedBranchWithMain ||
                            betaBranchOnlyGreenRight && !betaCommonBranchGreenRight
                            ? 0 : commonMarkedSaturation ?? extraThroughSaturation;
                        var mainReduction = redistributesEmptyRightLane ? baseFlow / (extraThroughSaturation + baseFlow) :
                            proportionalSaturation / extraThroughSaturation;
                        var mainShare = 1 - mainReduction * branchDemand / totalThrough;
                        var branchCapacities = retainedBranches.ToDictionary(pair => pair.Key, pair => onlyCommonBranchActive
                            ? pair.Value with { Capacity = 0 } : pair.Value);
                        foreach (var (route, volume) in branchVolumes)
                        {
                            var green = retainedBranches.GetValueOrDefault(route)?.Green ?? throughGreen;
                            var share = volume.Equivalent(approach.Phf) / totalThrough;
                            // The separate through lanes retain their nominal timed-branch capacity
                            // unless the beta apportions it between a common and a timed branch.
                            var branchSaturation = extraThroughSaturation - proportionalSaturation +
                                (proportionalSaturation + sharedLaneSaturation) * share;
                            branchCapacities[route] = new(route, green, branchSaturation * green / cycle);
                        }
                        betaSupply = new(mainShare, 0, branchCapacities) { MainMovementCapacity = betaCommonBranchGreenRight ? 0 : null };
                    }
                    var sharedGreenRight = 0d;
                    if (keepsSharedLane)
                    {
                        var sharedFraction = allocation.Through / (through + branchDemand);
                        betaMixedTimedSharedRight = through > 0 && twoStraightLanes && !betaAuxiliaryLane && !betaIsland &&
                            branchVolumes.Count == 1 && betaSupply is { Branches.Count: 1, SharedDemand: 0, MainShare: < 1 };
                        sharedSeparateBranchDemand = timedBranchSharesRight ? allocation.Through : branchDemand * sharedFraction;
                        var greenRight = SignalRightTurn.GreenRightDemand(cycle, through * sharedFraction, rightDemand,
                            approach.RightTiming!.StorageMetres);
                        if (timedBranchSharesRight)
                        {
                            // Recover the converged green-right demand used for the lane split. Red flow
                            // uses the queue-blocking estimate recomputed with that final lane assignment.
                            var weight = extraThroughSaturation / baseFlow;
                            greenRight = (branchDemand - allocation.Through * (1 + weight)) / (1.2 * weight);
                            betaTimedBranchRight = SignalRightTurn.EvaluateBetaTimedBranchSharedRight(cycle,
                                SignalRightTurn.GetTimes(input, approach, compareKhcsBeta), sharedSeparateBranchDemand,
                                rightDemand, greenRight, baseFlow, approach.RightTiming!.StorageMetres, betaAuxiliaryFlow);
                            greenRight = betaTimedBranchRight.Movements[^1].Demand;
                        }
                        sharedGreenRight = greenRight;
                        betaSupply = betaSupply with
                        {
                            Branches = betaSupply.Branches.ToDictionary(pair => pair.Key, pair =>
                            {
                                var flow = branchVolumes.GetValueOrDefault(pair.Key)?.Equivalent(approach.Phf) ?? 0;
                                var fraction = flow * sharedFraction / (allocation.Through + greenRight);
                                var capacity = pair.Value.Capacity;
                                if (betaMixedTimedSharedRight && flow > 0)
                                {
                                    var mainGreen = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                                    var reduction = (1 - betaSupply.MainShare) * extraThroughSaturation;
                                    capacity += reduction * (mainGreen - through / flow * pair.Value.Green) / cycle;
                                }
                                return pair.Value with { Capacity = capacity + baseFlow * pair.Value.Green / cycle * fraction };
                            }),
                        };
                        if (betaTimedIsland && through > 0 && greenRight == 0)
                        {
                            // The combined straight demand is used to split lane capacity. The
                            // main straight share can still leave the right turn entirely on red.
                            var sharedMainShare = through * sharedFraction / allocation.Through;
                            var fullSaturation = extraThroughSaturation + baseFlow;
                            if (betaMixedTimedIsland)
                            {
                                var common = betaSupply.Branches.Keys.Single() == SignalThroughRoutes.Left
                                    ? SignalThroughRoutes.Right : SignalThroughRoutes.Left;
                                var green = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                                var commonShare = betaSupply.SharedDemand / (through + branchDemand);
                                var fullStraightCapacity = fullSaturation * green / cycle;
                                betaSupply = betaSupply with
                                {
                                    MainShare = sharedMainShare + commonShare,
                                    MainMovementCapacity = fullStraightCapacity * sharedMainShare,
                                    CommonBranch = new(common, green, fullStraightCapacity * commonShare),
                                };
                            }
                            else
                                betaSupply = betaSupply with
                                {
                                    MainShare = (extraThroughSaturation + baseFlow * sharedMainShare) / fullSaturation,
                                };
                            betaStraightWithRedOnly = true;
                            betaRedOnly = true;
                            betaTimedIslandRedOnly = true;
                        }
                    }
                    if (onlyTimedBranchActive && (betaBranchOnlyGreenRight || betaExclusiveGreenRight) ||
                        betaSingleTimedBranchWithoutMain && (timedBranchSharesRight || betaTimedBranchExclusiveRight))
                    {
                        var idleMain = geometry!.GetBetaThroughSupplyForReassignedRightLane(input, approach,
                            betaSupply.Branches.Values.Single(), branchVolumes, baseFlow, extraThroughSaturation, retainsNominalService: false);
                        betaSupply = betaSupply with
                        {
                            MainShare = idleMain.MainShare * (extraThroughSaturation + baseFlow) / extraThroughSaturation,
                            MainMovementCapacity = idleMain.MainMovementCapacity,
                        };
                    }
                    if (betaCommonTimedBranchesWithoutMain && betaSupply.SharedDemand > 0 && betaIsland && redistributesCommonAndTimedThrough)
                        betaSupply = betaSupply with { MainMovementCapacity = baseFlow * EffectiveGreen(input, approach.Direction, SignalTurn.Through) / cycle };
                    else if (betaCommonTimedBranchesWithoutMain && betaSupply.SharedDemand > 0 &&
                        !redistributesCommonOnly &&
                        (!betaAuxiliaryLane || timedBranchSharesRight || betaTimedBranchExclusiveRight))
                    {
                        var common = betaSupply.Branches.Keys.Single() == SignalThroughRoutes.Left
                            ? SignalThroughRoutes.Right : SignalThroughRoutes.Left;
                        var green = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                        var straightCapacity = extraThroughSaturation * green / cycle;
                        var commonCapacity = straightCapacity * betaSupply.MainShare;
                        if (timedBranchSharesRight)
                            commonCapacity += baseFlow * green / cycle * (betaSupply.SharedDemand / branchDemand) *
                                allocation.Through / (allocation.Through + sharedGreenRight);
                        betaSupply = betaSupply with
                        {
                            MainShare = commonCapacity / straightCapacity,
                            MainMovementCapacity = 0,
                            CommonBranch = new(common, green, commonCapacity),
                        };
                    }
                }
                if (!approach.ProhibitRightOnRed && compareKhcsBeta && approach.RightTiming is { StorageMetres: > 0 } &&
                    use != SignalRightTurn.LaneUse.Shared && !betaPromotedBay && !betaRedOnly && !betaReclassifiedRight)
                    throw new InvalidDataException("도류화로 직·우 공용차로의 실질적 이용이 바뀌는 조건은 KHCS 베타 대조가 필요합니다.");
                if (use is SignalRightTurn.LaneUse.Separate or SignalRightTurn.LaneUse.ThroughOnly || betaStraightWithRedOnly)
                    analysisLanes[sharedLane] = original with { Turns = SignalTurn.Through };
                if (use == SignalRightTurn.LaneUse.RightOnly)
                    analysisLanes[sharedLane] = original with { Turns = SignalTurn.Right };
                if (use == SignalRightTurn.LaneUse.Separate || betaRedOnly)
                    analysisLanes.Add(new(SignalTurn.Right, use == SignalRightTurn.LaneUse.Separate ? auxiliaryWidth : original.Width,
                        use == SignalRightTurn.LaneUse.Separate ? approach.RightTiming?.Geometry?.AuxiliaryInitialQueue ?? 0 : 0));

                sharedThroughDemand = use == SignalRightTurn.LaneUse.Shared && !betaStraightWithRedOnly
                    ? allocation.Through - sharedSeparateBranchDemand : 0;
                if (distributeMainThrough && use is (SignalRightTurn.LaneUse.Separate or SignalRightTurn.LaneUse.ThroughOnly))
                    mainOnReclassifiedThrough = restrictedThroughLanes is not null ? allocation.Through : Math.Min(through,
                        (through + pooledBranchDemand) * baseFlow / (baseFlow + extraThroughSaturation));
                sharedThroughVolume = through > 0 ? PartitionVolume(approach.Through.Total, sharedThroughDemand, through) : 0;
                var throughFlow = analysisLanes.Where((lane, index) => lane.Turns == SignalTurn.Through && !IsSeparateThroughLane(index))
                    .Sum(lane => BaseSaturation(lane.Width, approach.Grade));
                var exclusiveLeftFlow = (betaUnusedCardinalBay || betaUnusedCardinalIsland) &&
                    !approach.PermissiveLeft && !approach.CombinedLeft
                    ? AdjacentExclusiveLeftSaturation(approach) : 0;
                laneAllocation = new();
                for (var index = 0; index < analysisLanes.Count; index++)
                {
                    if (IsSeparateThroughLane(index) || betaRedOnly && index == approach.Lanes.Count) continue;
                    var lane = analysisLanes[index];
                    if (lane.Turns == SignalTurn.Left)
                    {
                        if (exclusiveLeftFlow > 0)
                        {
                            var flow = BaseSaturation(lane.Width, approach.Grade) / LeftEquivalent(approach, index + 1);
                            laneAllocation.Add(new(index + 1, lane.Turns, 0, 0, null,
                                Left: approach.Left.Equivalent(approach.Phf) * flow / exclusiveLeftFlow));
                        }
                        continue;
                    }
                    var straight = lane.Turns switch
                    {
                        SignalTurn.Through when betaStraightWithRedOnly && index == sharedLane =>
                            allocation.Through - sharedSeparateBranchDemand,
                        SignalTurn.Through when betaStraightWithRedOnly =>
                            (through - allocation.Through + sharedSeparateBranchDemand) *
                                BaseSaturation(lane.Width, approach.Grade) / extraThroughSaturation,
                        SignalTurn.Through when distributeMainThrough => mainOnReclassifiedThrough,
                        SignalTurn.Through => (through - sharedThroughDemand) * BaseSaturation(lane.Width, approach.Grade) / throughFlow,
                        ThroughRight => sharedThroughDemand,
                        _ => 0,
                    };
                    laneAllocation.Add(new(index + 1, lane.Turns, straight,
                        lane.Turns.HasFlag(SignalTurn.Right) || betaRedOnly && index == sharedLane ? rightDemand : 0,
                        lane.Turns == ThroughRight ? allocation.GreenRight : null, index >= approach.Lanes.Count));
                }
            }

            bool IsExcludedFromDelay(int index) => betaMultipleShared && laneAllocation![index - 1].ExcludedFromDelay;
            var manualExclusiveAllocation = !compareKhcsBeta && ExclusiveCombinedLeft(approach, includeSeparateRight: true) &&
                approach.Lanes.Count(lane => lane.Turns == SignalTurn.Left) > 1
                ? AllocateSeparateLanes(approach, approach.Lanes.Select(lane => lane.Turns).ToArray()) : null;
            if (manualExclusiveAllocation is not null && approach.Lanes[^1].Turns == SignalTurn.Right)
                manualExclusiveAllocation[^1] = manualExclusiveAllocation[^1] with { Right = rightDemand };
            var permissive = approach.PermissiveLeft || approach.CombinedLeft
                ? CalculatePermissiveLeft(input, approach, compareKhcsBeta, manualExclusiveAllocation) : null;
            var combinedUTurn = ExclusiveCombinedUTurn(approach);
            var betaThreeUTurnWindows = compareKhcsBeta && combinedUTurn && approach.UTurnTiming is not null;
            var permissiveUTurn = combinedUTurn || approach.PermissiveLeft && approach.Lanes[0].Turns == SignalTurn.UTurn &&
                approach.UTurnTiming is not { IncludesProtectedLeft: false }
                ? CalculatePermissiveLeft(input, approach, compareKhcsBeta, turn: SignalTurn.UTurn) : null;
            var permissivePedestrianUTurn = permissiveUTurn is not null && approach.UTurnTiming is not null;
            if (approach.DedicatedRightSignal && betaSharedUTurn?.KhcsRightGreenDemand is double jointRightDemand)
                rightDemand = jointRightDemand;
            // For progression, KHCS counts a shared lane's full saturation flow in each marked direction.
            var physicalSaturation = betaSharedArrival ? new double[approach.Lanes.Count] : null;
            var betaRetainsUnusedGreenRightCapacity = betaIslandUsesCommonBranch || betaUnusedMultilegRight && through == 0 &&
                (betaAuxiliaryLane || betaTimedIsland || branchDemand == 0);
            var capacities = analysisLanes.Select((l, i) => (Lane: l, Index: i + 1))
                .Where(lane => lane.Lane.Turns != SignalTurn.None && !IsSeparateThroughLane(lane.Index - 1) &&
                    !(betaAdjacentLeft && !betaProtectedReclassified && lane.Lane.Turns == SignalTurn.Left) &&
                    ((lane.Lane.Turns & filteredExitTurns) == 0 ||
                        !manualExitRestrictions && lane.Lane.Turns is not (SignalTurn.Left or SignalTurn.Right)))
                .GroupBy(l => l.Lane.Turns).Select(group =>
            {
                if (group.Key == SignalTurn.UTurn)
                {
                    var lane = group.Single();
                    var uTurnDemand = approach.UTurn.Equivalent(approach.Phf);
                    if (permissiveUTurn is { } permittedUTurn)
                    {
                        if (!compareKhcsBeta && permissivePedestrianUTurn)
                            return PedestrianUTurnCapacity(input, approach, lane.Index, lane.Lane.Queue,
                                BaseSaturation(lane.Lane.Width, approach.Grade) / 1.5, permitted: permittedUTurn);
                        if (combinedUTurn)
                        {
                            if (betaThreeUTurnWindows)
                                return BetaCombinedPedestrianUTurn(input, approach, lane.Lane, lane.Index, permittedUTurn);
                            var windows = CombinedUTurnMovements(input, approach, lane.Lane, uTurnDemand, permittedUTurn, compareKhcsBeta);
                            var totalGreen = windows.Sum(window => window.EffectiveGreen);
                            var totalSupply = windows.Sum(window => window.Capacity);
                            var weightedUniform = uTurnDemand > 0
                                ? windows.Sum(window => window.Demand * window.UniformDelay) / uTurnDemand
                                : windows[0].UniformDelay;
                            return new CapacityRow(group.Key, [lane.Index], approach.UTurn.Total, uTurnDemand,
                                totalGreen, totalSupply * cycle / totalGreen, totalSupply, lane.Lane.Queue,
                                Uniform: weightedUniform, UTurnMovements: windows);
                        }
                        var uTurnEffective = permittedUTurn.EffectiveGreen;
                        var permittedCapacity = permittedUTurn.Capacity;
                        var uniform = UTurnUniform(cycle, uTurnEffective, uTurnDemand > 0 ? uTurnDemand / permittedCapacity : 0);
                        SignalUTurnMovement permissiveMove = new("비보호 유턴", uTurnEffective, cycle, permittedCapacity, uTurnDemand, uniform);
                        var pedestrian = approach.UTurnTiming;
                        var pedestrianGreen = pedestrian is null ? 0 : pedestrian.PedestrianGreenDuration - input.StartupLoss + input.Extension;
                        SignalUTurnMovement[] windowsForDisplay = pedestrian is null ? [permissiveMove] :
                            [permissiveMove, new("보행녹색 유턴", pedestrianGreen, cycle,
                                BaseSaturation(lane.Lane.Width, approach.Grade) / 1.5 * pedestrianGreen / cycle, 0, 0) { ControlDelay = 2 }];
                        return new CapacityRow(group.Key, [lane.Index], approach.UTurn.Total, uTurnDemand,
                            uTurnEffective, permittedUTurn.SaturationFlow, permittedCapacity, compareKhcsBeta && uTurnDemand == 0 ? 0 : lane.Lane.Queue,
                            Uniform: uniform, UTurnMovements: windowsForDisplay);
                    }
                    var uTurnSaturation = BaseSaturation(lane.Lane.Width, approach.Grade) / 1.5;
                    if (approach.UTurnTiming is not null)
                        return PedestrianUTurnCapacity(input, approach, lane.Index, lane.Lane.Queue, uTurnSaturation, betaPedestrianOnlyUTurn);
                    var uTurnGreen = EffectiveGreen(input, approach.Direction, approach.DedicatedUTurnSignal ? SignalTurn.UTurn : SignalTurn.Left);
                    var uTurnCapacity = uTurnSaturation * uTurnGreen / cycle;
                    var movements = approach.DedicatedUTurnSignal
                        ? new[] { new SignalUTurnMovement("유턴 전용신호", uTurnGreen, cycle, uTurnCapacity, uTurnDemand,
                            UTurnUniform(cycle, uTurnGreen, uTurnDemand / uTurnCapacity)) }
                        : null;
                    return new CapacityRow(group.Key, [lane.Index], approach.UTurn.Total, uTurnDemand,
                        uTurnGreen, uTurnSaturation, uTurnCapacity, lane.Lane.Queue, UTurnMovements: movements);
                }
                if (group.Key == UTurnLeft)
                {
                    var lane = group.Single();
                    if (betaSharedUTurn is not null) return betaSharedUTurn;
                    var assignedLeft = new SignalVolume(approach.Left.Cars * sharedLeft, approach.Left.Heavy * sharedLeft,
                        approach.Left.Buses * sharedLeft);
                    if (approach.UTurnTiming is not null && approach.UTurn.Total > 0)
                        return SharedPedestrianUTurnCapacity(input, approach with { Left = assignedLeft }, lane.Lane, lane.Index);
                    var left = assignedLeft.Equivalent(approach.Phf);
                    var uTurn = approach.UTurn.Equivalent(approach.Phf);
                    var equivalentLeft = LeftEquivalent(approach, lane.Index);
                    var mix = left + uTurn > 0 ? (left * equivalentLeft + uTurn * 1.5) / (left + uTurn) : (equivalentLeft + 1.5) / 2;
                    var sharedSaturation = BaseSaturation(lane.Lane.Width, approach.Grade) / mix;
                    var protectedGreen = EffectiveGreen(input, approach.Direction, SignalTurn.Left);
                    return new CapacityRow(UTurnLeft, [lane.Index], assignedLeft.Total + approach.UTurn.Total, left + uTurn,
                        protectedGreen, sharedSaturation, sharedSaturation * protectedGreen / cycle, lane.Lane.Queue, LeftDemand: left);
                }
                if (group.Key == Lanes)
                    return SingleSharedGreenCapacity(input, approach, compareKhcsBeta, arrowOnlySharedLeft);
                if (group.Key.HasFlag(SignalTurn.Right))
                {
                    var lane = group.First();
                    var rightLaneNumbers = group.Select(item => item.Index).ToArray();
                    var compareMultipleRightLanes = (compareKhcsBeta || compareFiveLegBranchGreens) && rightLaneNumbers.Length > 1;
                    var initialRightQueue = compareMultipleRightLanes ? lane.Lane.Queue : group.Sum(item => item.Lane.Queue);
                    var baseFlow = group.Sum(item => BaseSaturation(item.Lane.Width, approach.Grade));
                    if (approach.DedicatedRightSignal)
                    {
                        var rightIntervals = compareRightSignal ? null : SplitProtectedIntervals(input, approach.Direction, SignalTurn.Right);
                        var signalGreen = compareRightSignal && approach.KhcsRightSignalGreen is double retainedGreen
                            ? retainedGreen - input.StartupLoss + input.Extension : rightIntervals?.Sum(window => window.Length) ??
                                EffectiveGreen(input, approach.Direction, SignalTurn.Right,
                                    includeContinuingProtected: !compareRightSignal && input.FiveLegGeometry is null);
                        if (signalGreen <= 0)
                            throw new InvalidDataException($"{DirectionName(approach.Direction)} 우회전 전용신호의 유효녹색은 0초보다 커야 합니다.");
                        var rightSaturation = baseFlow / 1.2;
                        var rightCapacity = rightSaturation * signalGreen / cycle;
                        double? uniform = compareRightSignal ? 4 : rightIntervals is null ? null :
                            BranchUniformDelay(rightIntervals, cycle, Math.Min(rightDemand, rightCapacity), rightSaturation);
                        var rightSignal = SignalRightTurn.EvaluateDedicated(cycle, signalGreen, rightDemand, rightSaturation, uniform);
                        var rightQueue = compareRightSignal && rightDemand == 0 ? 0 : initialRightQueue;
                        return new CapacityRow(group.Key, rightLaneNumbers, approach.Right.Total, rightDemand, signalGreen,
                            rightSaturation, rightSignal.Capacity, rightQueue, rightSignal, Uniform: uniform,
                            UniformAtSaturation: rightIntervals is null || initialRightQueue == 0 ? null :
                                BranchUniformDelay(rightIntervals, cycle, rightCapacity, rightSaturation));
                    }
                    var shared = group.Key == ThroughRight;
                    var throughDemand = shared ? sharedThroughDemand : 0;
                    if (approach.ProhibitRightOnRed)
                    {
                        var compareGreenOnly = compareKhcsBeta || compareFiveLegBranchGreens;
                        var throughGreen = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                        var laneRightDemand = manualSharedGreenRight is double sharedRight
                            ? shared ? sharedRight : rightDemand - (analysisLanes[sharedLane].Turns == ThroughRight ? sharedRight : 0)
                            : rightDemand;
                        var greenRightDemand = compareGreenOnly && (!shared || betaBranchOnlyGreenRight)
                            ? SignalRightTurn.BetaGreenOnlyDemand(cycle, betaFiveLegWithoutThroughLane ? 0 : throughGreen,
                                laneRightDemand, approach.RightTiming?.StorageMetres ?? 0)
                            : laneRightDemand;
                        var greenOnly = SignalRightTurn.EvaluateGreenOnly(cycle, throughGreen, throughDemand, greenRightDemand,
                            baseFlow, through - throughDemand, extraThroughSaturation * throughGreen / cycle *
                                (sharedSeparateBranchDemand > 0 ? betaSupply!.MainShare : 1), betaAuxiliaryFlow, compareGreenOnly,
                            sharedSeparateBranchDemand, betaBranchOnlyGreenRight);
                        if (nominalRightTailSaturation is double nominalFlow && shared)
                            greenOnly = AddNominalRightTail(greenOnly, nominalFlow, cycle);
                        if (betaUnusedMultilegRight && !betaAuxiliaryLane && through + branchDemand > 0)
                            greenOnly = greenOnly with { Movements = greenOnly.Movements.Select(move => move with { Capacity = 0, KhcsDisplayedCapacity = 0 }).ToArray() };
                        var greenOnlyQueue = compareGreenOnly && greenRightDemand == 0 ? 0 : initialRightQueue;
                        var rightVolume = approach.Right.Total;
                        if (manualSharedGreenRight is double allocatedRight && rightDemand > 0 &&
                            analysisLanes[sharedLane].Turns == ThroughRight)
                        {
                            var sharedRightVolume = PartitionVolume(rightVolume, allocatedRight, rightDemand);
                            rightVolume = shared ? sharedRightVolume : rightVolume - sharedRightVolume;
                        }
                        return new CapacityRow(group.Key, rightLaneNumbers,
                            observed?.GetValueOrDefault(lane.Index) ?? (rightVolume + (shared ? sharedThroughVolume : 0)),
                            throughDemand + greenRightDemand, throughGreen, shared ? baseFlow : baseFlow / 1.2,
                            greenOnly.Capacity, greenOnlyQueue, greenOnly);
                    }
                    var times = SignalRightTurn.GetTimes(input, approach, compareKhcsBeta);
                    var betaExclusiveRedLanes = compareMultipleRightLanes;
                    var dampGreenRight = compareFiveLegBranchGreens && !shared &&
                        (approach.KhcsExclusiveRightStorage is { AuxiliaryMetres: > 0 } or { IslandMetres: > 0 });
                    var right = betaTimedBranchRight ?? (shared ? SignalRightTurn.EvaluateShared(cycle, times, throughDemand, rightDemand, baseFlow,
                        approach.RightTiming!.StorageMetres, compareKhcsBeta, through - sharedThroughDemand,
                        extraThroughSaturation * EffectiveGreen(input, approach.Direction, SignalTurn.Through) / cycle *
                            (betaMixedTimedSharedRight ? betaSupply!.MainShare : 1),
                        betaAuxiliaryFlow, sharedSeparateBranchDemand,
                        nominalRightTailSaturation)
                        : betaEmptySharedRight ? SignalRightTurn.EvaluateBetaUnassignedRight(cycle, times, baseFlow)
                        : betaUnusedZeroThroughBay || betaUnusedZeroThroughIsland ? SignalRightTurn.EvaluateBetaUnassignedRight(cycle, times,
                            BaseSaturation(approach.Lanes[sharedLane].Width, approach.Grade), betaAuxiliaryFlow,
                            useAuxiliaryRedCapacity: !allocatedLeft)
                        : betaPromotedBay ? SignalRightTurn.EvaluateBetaPromotedBay(cycle, times, rightDemand, baseFlow,
                            BaseSaturation(approach.Lanes[sharedLane].Width, approach.Grade))
                        : betaTailTakesGreenRight ? SignalRightTurn.EvaluateBetaRedOnlyWithExclusiveTail(cycle, times,
                            rightDemand, baseFlow, nominalRightTailSaturation!.Value)
                        : betaRedOnly ? SignalRightTurn.EvaluateBetaRedOnly(cycle, times, rightDemand, baseFlow,
                            displayUnusedGreen: betaSharedUTurn is not null && through == 0 && rightDemand == 0 ||
                                betaRetainsUnusedGreenRightCapacity,
                            auxiliarySaturation: betaStoredRightWithUTurn || betaUnusedMultilegRight || betaUnusedCardinalBay
                                ? betaAuxiliaryFlow : null,
                            includeUnusedGreenInCapacity: betaRetainsUnusedGreenRightCapacity)
                        : betaReclassifiedRight ? SignalRightTurn.EvaluateBetaReclassifiedRight(cycle, times, rightDemand, baseFlow,
                            betaAuxiliaryFlow, approach.RightTiming!.StorageMetres > 0)
                        : betaExclusiveRedLanes ? SignalRightTurn.EvaluateBetaMultipleExclusiveRight(cycle, times, rightDemand,
                            baseFlow, BaseSaturation(lane.Lane.Width, approach.Grade), rightLaneNumbers.Length, !betaFiveLegWithoutThroughLane)
                        : betaSharedUTurn is not null ? SignalRightTurn.EvaluateBetaExclusiveWithUTurn(cycle, times, rightDemand, baseFlow)
                        : compareKhcsBeta && rightDemand == 0 ? SignalRightTurn.EvaluateBetaEmptyRight(cycle, times, baseFlow)
                        : SignalRightTurn.Evaluate(cycle, times, rightDemand, baseFlow / 2, baseFlow / 1.2, dampGreenRight,
                            // With no through marking the beta assigns free right-turn arrivals entirely to red.
                            allocateFreeRightArrivalsOnRed: betaFiveLegWithoutThroughLane));
                    if (nominalRightTailSaturation is double tailFlow && shared)
                    {
                        if (right.BetaDivertedGreenRightDemand > 0)
                            rightLaneNumbers = [.. rightLaneNumbers, configuredApproach.Lanes.Count];
                        else
                            right = AddNominalRightTail(right, tailFlow, cycle);
                    }
                    var groupGreen = shared ? times.Green : times.Early + times.Late + times.Green;
                    var movementDemand = dampGreenRight || betaTimedBranchRight is not null || betaIsland && betaReclassifiedRight
                        ? right.Movements.Sum(m => m.Demand) : throughDemand + rightDemand;
                    var queueForDelay = (compareKhcsBeta || compareFiveLegBranchGreens) && !shared && movementDemand == 0 ? 0 : initialRightQueue;
                    if (betaTailTakesGreenRight)
                        queueForDelay = configuredApproach.Lanes[^1].Queue;
                    else if (shared && nominalRightTailSaturation.HasValue && right.BetaDivertedGreenRightDemand > 0)
                        queueForDelay += configuredApproach.Lanes[^1].Queue;
                    var rightGroupCapacity = betaUnusedZeroThroughBay && allocatedLeft &&
                        laneAllocation![lane.Index - 1].BetaNominalBayGreenOnly
                        ? baseFlow / 1.2 * times.Green / cycle : right.Capacity;
                    if (betaExclusiveRightUsesAssignedRed)
                    {
                        // The exclusive turn's queue uses the green capacity and the assigned red flow.
                        rightGroupCapacity = right.Movements[^1].Capacity + right.Movements.Take(right.Movements.Count - 1).Sum(move => move.Demand);
                        queueForDelay += betaUnassignedQueue;
                    }
                    return new CapacityRow(group.Key, betaTailTakesGreenRight ? [sharedLane + 1, .. betaExclusiveRightNumbers] :
                        betaRedOnly ? [sharedLane + 1] : rightLaneNumbers,
                        observed?.GetValueOrDefault(lane.Index) ?? (approach.Right.Total + (shared ? sharedThroughVolume : 0)),
                        movementDemand, groupGreen, shared ? baseFlow : baseFlow / 1.2, rightGroupCapacity, queueForDelay, right);
                }
                if (group.Key == SignalTurn.Left && permissive is { } permitted)
                {
                    var combined = permitted.Combined;
                    var initialQueue = compareKhcsBeta && approach.Left.Total == 0 ? 0 : group.Sum(lane => lane.Lane.Queue);
                    return new CapacityRow(group.Key, group.Select(l => l.Index).ToArray(), approach.Left.Total,
                        approach.Left.Equivalent(approach.Phf), combined?.Green ?? permitted.EffectiveGreen,
                        combined?.Saturation(cycle) ?? permitted.SaturationFlow, combined?.Capacity ?? permitted.Capacity,
                        initialQueue, Uniform: combined?.UniformDelay);
                }

                var turns = Movements.Where(t => group.Key.HasFlag(t)).ToArray();
                var volume = turns.Sum(t => approach.Volume(t).Total);
                var demand = turns.Sum(t => approach.Volume(t).Equivalent(approach.Phf));
                var leftDemand = group.Key.HasFlag(SignalTurn.Left) ? approach.Left.Equivalent(approach.Phf) : 0;
                if (allocatedLeft)
                {
                    volume = group.Sum(l => observed![l.Index]);
                    leftDemand = group.Sum(l => laneAllocation![l.Index - 1].Left);
                    demand = leftDemand + group.Sum(l => laneAllocation![l.Index - 1].Through);
                }
                else if (sharedLane >= 0 && group.Key == SignalTurn.Through)
                {
                    demand = distributeMainThrough ? mainOnReclassifiedThrough : demand - sharedThroughDemand;
                    volume = distributeMainThrough && through > 0
                        ? PartitionVolume(approach.Through.Total, demand, through) : volume - sharedThroughVolume;
                }
                else if (adjacentLeft && group.Key == SignalTurn.Left && !approach.UTurn.IsEmpty())
                {
                    volume *= 1 - sharedLeft;
                    demand *= 1 - sharedLeft;
                    leftDemand = demand;
                }
                else if (betaProtectedReclassified && group.Key == SignalTurn.Left)
                {
                    demand -= betaProtectedLeftAllocation;
                    leftDemand = demand;
                }
                var green = betaDirectionGreens ? (group.Key == SignalTurn.Left ? betaLeftGreen : betaThroughGreen)
                    : EffectiveGreen(input, approach.Direction, group.Key,
                        includeContinuingProtected: !compareKhcsBeta && input.FiveLegGeometry is null);
                if (compareKhcsBeta && group.Key == SignalTurn.Left && input.Approaches.Any(other => other.CombinedLeft &&
                        other.Direction == Opposite(approach.Direction)))
                    green = ProtectedLeftDisplay(input, approach.Direction, Enumerable.Range(0, input.Stages.Count)
                        .Where(i => input.Stages[i].For(approach.Direction).HasFlag(SignalTurn.Left))) - input.StartupLoss + input.Extension;
                else if (compareKhcsBeta && group.Key == SignalTurn.Left)
                    green = BetaLeftGreen(input, approach.Direction);
                var saturation = group.Sum(row =>
                {
                    // Tables 8-13/14 and 8-38, protected movements sharing one entry window.
                    var equivalent = LeftEquivalent(approach, row.Index);
                    var lane = allocatedLeft ? laneAllocation![row.Index - 1] : null;
                    var left = lane?.Left ?? leftDemand;
                    var total = lane is null ? demand : lane.Left + lane.Through;
                    var mix = group.Key switch
                    {
                        SignalTurn.Through => 1,
                        SignalTurn.Left => equivalent,
                        _ => total > 0 ? (total + (equivalent - 1) * left) / total : (1 + equivalent) / 2,
                    };
                    var laneSaturation = BaseSaturation(row.Lane.Width, approach.Grade) / mix;
                    if (physicalSaturation is not null) physicalSaturation[row.Index - 1] = laneSaturation;
                    return laneSaturation;
                });
                var queue = group.Where(l => !IsExcludedFromDelay(l.Index)).Sum(l => l.Lane.Queue);
                if (compareKhcsBeta && queue > 0 && demand == 0 && group.Key == SignalTurn.Through &&
                    (betaStoredRightWithUTurn || betaAuxiliaryLane && approach.ProhibitRightOnRed && betaSharedUTurn is not null ||
                        input.Approaches.Any(other => other.Direction == Opposite(approach.Direction) &&
                        (other.PermissiveLeft || other.CombinedLeft))))
                    queue = 0;
                if (compareFiveLegBranchGreens)
                {
                    var unassignedQueueForLeft = approach.Left.Total > 0 && (!evaluatesActiveBay || rightDemand == 0) &&
                        (betaTimedBranchRight is not null && (geometry!.Legs.Count == 5 || betaSupply!.Branches.Count > 1) ||
                            betaBranchRightWithoutMain && (betaAuxiliaryLane || betaTimedIsland && branchVolumes is null) &&
                                (!betaCommonTimedBranchesWithoutMain || branchVolumes is null));
                    if (unassignedQueueForLeft && group.Key == SignalTurn.Left && demand > 0)
                        queue += betaUnassignedQueue;
                    else if (group.Key == SignalTurn.Through && demand + branchDemand > 0)
                    {
                        // Some beta shared groups repeat the approach fallback on each lane.
                        var sharedThroughGroup = betaTimedBranchRight is not null ||
                            multiLegSharedRight && approach.ProhibitRightOnRed && analysisLanes[sharedLane].Turns == ThroughRight;
                        var rightUsesStorage = betaAuxiliaryLane || betaTimedIsland;
                        var queueCopies = sharedThroughGroup ? group.Count() + 1 :
                            betaUnusedMultilegRight || betaTimedBranchExclusiveRight && rightUsesStorage ? group.Count() : 1;
                        if (!unassignedQueueForLeft && !betaTimedIslandRedOnly &&
                            (!betaTimedBranchExclusiveRight || rightUsesStorage))
                            queue += betaUnassignedQueue * queueCopies;
                    }
                    else if (demand == 0)
                        queue = 0;
                }
                var intervals = !compareKhcsBeta && group.Key is SignalTurn.Through or All or SignalTurn.Left &&
                    (input.FiveLegGeometry is null || input.FiveLegGeometry.HasExplicitProtectedPlan)
                    ? SplitProtectedIntervals(input, approach.Direction, group.Key) : null;
                if (intervals is not null) green = intervals.Sum(interval => interval.Length);
                var capacity = saturation * green / cycle * (group.Key == SignalTurn.Through ? betaSupply?.MainShare ?? 1 : 1);
                var cappedDemand = Math.Min(demand, capacity);
                double? splitUniform = intervals is null ? null : BranchUniformDelay(intervals, cycle, cappedDemand, saturation);
                // With only a fallback queue on an otherwise empty approach, the beta reports
                // the saturated uniform component for the unused left lane.
                if (betaBranchRightWithoutMain && betaAuxiliaryLane && group.Key == SignalTurn.Left &&
                    demand == 0 && branchDemand == 0 && betaUnassignedQueue > 0)
                    splitUniform = (cycle - green) / 2;
                double? splitProgression = null;
                if (intervals is not null && (group.Key == SignalTurn.Through || manualSplitShared) &&
                    approach.GreenArrival is double arrival)
                {
                    var displayed = SplitProtectedIntervals(input, approach.Direction, group.Key, effective: false)!;
                    splitProgression = SplitGreenProgression(displayed, intervals, cycle, cappedDemand, saturation, arrival, splitUniform!.Value);
                }
                double? leftCapacity = null;
                if ((betaDirectionGreens || manualMultipleShared) && group.Key == All)
                {
                    var leftSaturation = 0d;
                    var throughSaturation = 0d;
                    foreach (var row in group)
                    {
                        var allocation = laneAllocation![row.Index - 1];
                        var baseFlow = BaseSaturation(row.Lane.Width, approach.Grade);
                        var equivalent = LeftEquivalent(approach, row.Index);
                        var laneDemand = allocation.Left + allocation.Through;
                        if (laneDemand == 0)
                        {
                            leftSaturation += baseFlow / (manualMultipleShared ? 1 + equivalent : equivalent);
                            throughSaturation += manualMultipleShared ? baseFlow / (1 + equivalent) : baseFlow;
                        }
                        else
                        {
                            var equivalentDemand = allocation.Through + equivalent * allocation.Left;
                            leftSaturation += baseFlow * allocation.Left / equivalentDemand;
                            throughSaturation += baseFlow * allocation.Through / equivalentDemand;
                        }
                    }
                    leftCapacity = leftSaturation * (manualMultipleShared ? green : betaLeftGreen) / cycle;
                    capacity = leftCapacity.Value + throughSaturation * (manualMultipleShared ? green : betaThroughGreen) / cycle;
                }
                return new CapacityRow(group.Key, group.Select(l => l.Index).ToArray(), volume, demand, green,
                    saturation, capacity, queue, LeftDemand: leftDemand,
                    Uniform: splitUniform,
                    UniformAtSaturation: intervals is null || !hasInitialQueue ? null : BranchUniformDelay(intervals, cycle, capacity, saturation),
                    LeftCapacity: leftCapacity, SplitProgression: splitProgression);
            }).ToArray();
            if (betaMultipleShared)
                capacities = [.. capacities, .. laneAllocation!.Where(lane => lane.AdditionalCapacity != SignalTurn.None).Select(lane =>
                {
                    var turn = lane.AdditionalCapacity;
                    var saturation = BaseSaturation(approach.Lanes[lane.Lane - 1].Width, approach.Grade);
                    if (turn == SignalTurn.Right)
                    {
                        var right = SignalRightTurn.EvaluateGreenOnly(cycle, betaThroughGreen, 0, 0, saturation, 0, 0,
                            betaAuxiliaryFlow, compareKhcsBeta: true);
                        // The beta includes the unused auxiliary lane in the total approach capacity here.
                        return new CapacityRow(turn, [lane.Lane], 0, 0, betaThroughGreen,
                            (saturation + (betaAuxiliaryFlow ?? 0)) / 1.2,
                            right.Movements[0].KhcsDisplayedCapacity ?? right.Capacity, 0, right);
                    }
                    if (turn == SignalTurn.Left) saturation /= LeftEquivalent(approach, lane.Lane);
                    var green = turn == SignalTurn.Left ? betaLeftGreen : betaThroughGreen;
                    return new CapacityRow(turn, [lane.Lane], 0, 0, green, saturation, saturation * green / cycle, 0);
                })];
            if (betaStoredRight)
            {
                var lane = approach.Lanes[sharedLane];
                var saturation = BaseSaturation(lane.Width, approach.Grade);
                var times = SignalRightTurn.GetTimes(input, approach, compareKhcsBeta);
                var right = SignalRightTurn.EvaluateBetaUnassignedRight(cycle, times, saturation, betaAuxiliaryFlow);
                capacities = [.. capacities, new(SignalTurn.Right, [sharedLane + 1], approach.Right.Total, 0, times.Green,
                    saturation, right.Capacity, 0, right)];
            }
            if (compareKhcsBeta && approach.ProhibitRightOnRed && sharedLane >= 0 && rightDemand == 0 &&
                capacities.All(row => !row.Turns.HasFlag(SignalTurn.Right)))
            {
                var green = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                var saturation = betaAuxiliaryFlow ?? 0;
                // With no straight demand, the beta retains nominal service on both the shared lane and its auxiliary bay.
                var betaIdleCardinalBay = input.FiveLegGeometry is null && betaSharedUTurn is not null && betaAuxiliaryLane;
                if (betaRetainsUnusedGreenRightCapacity || betaIdleCardinalBay && through == 0)
                    saturation += BaseSaturation(approach.Lanes[sharedLane].Width, approach.Grade);
                var capacity = saturation / 1.2 * green / cycle;
                var right = new SignalRightResult(0, [new("녹색 우회전", green, 0, 0, 4, KhcsDisplayedCapacity: capacity)],
                    GreenOnly: true);
                capacities = [.. capacities, new(SignalTurn.Right, [sharedLane + 1], 0, 0, green, 0,
                    betaUnusedMultilegRight || betaIdleCardinalBay ? capacity : 0, 0, right)];
            }
            if (nominalRightTailSaturation is double tailSaturation && rightDemand == 0)
            {
                var markedSaturation = BaseSaturation(approach.Lanes[sharedLane].Width, approach.Grade);
                var redSaturation = markedSaturation + tailSaturation;
                var greenSaturation = through == 0 ? redSaturation : tailSaturation;
                var green = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                var greenCapacity = greenSaturation / 1.2 * green / cycle;
                var right = approach.ProhibitRightOnRed
                    ? new SignalRightResult(0, [new("녹색 우회전", green, greenCapacity, 0, 4)], GreenOnly: true)
                    : SignalRightTurn.EvaluateBetaEmptyRight(cycle, SignalRightTurn.GetTimes(input, approach, true), redSaturation);
                if (!approach.ProhibitRightOnRed && through > 0)
                {
                    // The former shared lane retains a nominal red capacity in the output.
                    // Upstream variation counts its through capacity and the exclusive lane's red capacity.
                    right = right with { Movements = [
                        .. right.Movements.Take(right.Movements.Count - 1).Select(move => move with
                        {
                            Capacity = tailSaturation / 2 * move.EffectiveGreen / cycle,
                            KhcsDisplayedCapacity = move.Capacity,
                        }),
                        right.Movements[^1] with { Capacity = greenCapacity },
                    ] };
                }
                capacities = [.. capacities.Where(row => row.Turns != SignalTurn.Right),
                    new(SignalTurn.Right, betaExclusiveRightNumbers, 0, 0, green, greenSaturation / 1.2, right.Capacity, 0, right)];
            }
            if (usesDirectionalThrough)
                capacities = [.. capacities.Where(row => separatelyAnalyzedBranches || row.Turns != SignalTurn.Through),
                    .. BranchThroughCapacity(input, approach, includeMain: !separatelyAnalyzedBranches || distributeMainThrough,
                        mainFraction: distributeMainThrough && through > 0
                            ? Math.Max(0, through - sharedThroughDemand - mainOnReclassifiedThrough) / through : 1,
                        closedRoutes: closedThroughRoutes)];
            if (compareKhcsBeta && allocatedLeft && sharedLane >= 0 && !betaStoredRight && !betaPromotedBay && !betaRedOnly &&
                !betaReclassifiedRight && (!approach.ProhibitRightOnRed || sharedThroughDemand > 0 && rightDemand > 0))
            {
                var otherThroughCapacity = capacities.Where(row => row.Turns != ThroughRight).SelectMany(row => DirectionFlows(row))
                    .Where(flow => flow.Turn == SignalTurn.Through).Sum(flow => flow.Capacity);
                var sharedRowIndex = Array.FindIndex(capacities, row => row.Turns == ThroughRight);
                var sharedRow = capacities[sharedRowIndex];
                var right = approach.ProhibitRightOnRed
                    ? SignalRightTurn.EvaluateGreenOnly(cycle, sharedRow.Green, sharedThroughDemand, rightDemand, sharedRow.Saturation,
                        through - sharedThroughDemand, otherThroughCapacity, betaAuxiliaryFlow, compareKhcsBeta)
                    : SignalRightTurn.EvaluateShared(cycle, SignalRightTurn.GetTimes(input, approach, compareKhcsBeta),
                        sharedThroughDemand, rightDemand, sharedRow.Saturation, approach.RightTiming!.StorageMetres, compareKhcsBeta,
                        through - sharedThroughDemand, otherThroughCapacity, betaAuxiliaryFlow);
                capacities[sharedRowIndex] = sharedRow with { Right = right };
            }
            var baySharedIndex = compareFiveLegBranchGreens && betaAuxiliaryLane &&
                betaSupply is { Branches.Count: <= 1 } && branchVolumes is { Count: 1 } && through > 0 && branchDemand > 0
                ? Array.FindIndex(capacities, row => row.Turns == ThroughRight &&
                    row.Right is { Condition: 3, GreenOnly: false, KhcsLaneGroupDemand: > 0,
                        Movements: [.., { Demand: > 0, KhcsDisplayedCapacity: > 0 }] }) : -1;
            var auxiliaryOnlyGreenRight = false;
            var sharedRedDemand = 0d;
            var sharedRedCapacity = 0d;
            var straightIndex = baySharedIndex >= 0 ? Array.FindIndex(capacities, row => row.Turns == SignalTurn.Through) : -1;
            if (straightIndex >= 0)
            {
                var sharedRow = capacities[baySharedIndex];
                var straightRow = capacities[straightIndex];
                var sharedRight = sharedRow.Right!;
                var movements = sharedRight.Movements.ToArray();
                var route = branchVolumes!.Keys.Single();
                var branch = betaSupply!.Movement(route) ?? new(route, straightRow.Green, 0);
                var sharedStraight = movements[0];
                sharedRedDemand = movements.Skip(1).SkipLast(1).Sum(move => move.Demand);
                sharedRedCapacity = movements.Skip(1).SkipLast(1).Sum(move => move.Capacity);
                auxiliaryOnlyGreenRight = movements[^1].Capacity == 0;
                if (Math.Abs(branch.Green - straightRow.Green) < 1e-8)
                {
                    // With equal greens, both physical through lanes apportion supply by
                    // main and branch flow. The common lane uses the straight/turn mix
                    // for the main movement and the unweighted mix for the branch.
                    var mainShare = through / (through + branchDemand);
                    var fullStraightCapacity = straightRow.Saturation * straightRow.Green / cycle;
                    var sharedLaneCapacity = sharedRow.Saturation * sharedStraight.EffectiveGreen / cycle;
                    var sharedGreenRight = sharedRight.KhcsLaneGroupDemand!.Value - sharedStraight.Demand - sharedRedDemand;
                    var sharedBranchCapacity = sharedLaneCapacity * sharedSeparateBranchDemand /
                        (sharedStraight.Demand + sharedSeparateBranchDemand + Math.Max(0, sharedGreenRight));
                    straightRow = straightRow with { Capacity = fullStraightCapacity * mainShare };
                    betaSupply = betaSupply with
                    {
                        SharedDemand = 0,
                        Branches = new Dictionary<SignalThroughRoutes, SignalFiveLegGeometry.BetaBranchCapacity>
                        {
                            [branch.Route] = branch with { Capacity = fullStraightCapacity * (1 - mainShare) + sharedBranchCapacity },
                        },
                    };
                    if (!auxiliaryOnlyGreenRight)
                        sharedRight = SignalRightTurn.EvaluateShared(cycle, SignalRightTurn.GetTimes(input, approach, compareKhcsBeta),
                            sharedStraight.Demand, rightDemand, sharedRow.Saturation, approach.RightTiming!.StorageMetres, compareKhcsBeta,
                            through - sharedStraight.Demand, straightRow.Capacity, betaAuxiliaryFlow, sharedSeparateBranchDemand);
                }
                if (auxiliaryOnlyGreenRight)
                {
                    var mainCapacity = straightRow.Capacity + sharedStraight.Capacity;
                    var ratio = sharedStraight.EffectiveGreen / cycle;
                    movements[0] = sharedStraight with
                    {
                        UniformDelay = .5 * cycle * Math.Pow(1 - ratio, 2) / (1 - Math.Min(1, through / mainCapacity) * ratio),
                    };
                    sharedRight = sharedRight with { Movements = movements };
                }
                capacities[straightIndex] = straightRow;
                capacities[baySharedIndex] = sharedRow with { Right = sharedRight, Capacity = sharedRight.Capacity };
            }
            if (physicalSaturation is not null && sharedLane >= 0)
            {
                var sharedRow = capacities.SingleOrDefault(row => row.Turns == ThroughRight);
                if (sharedRow?.Right is { } sharedResult)
                    physicalSaturation[sharedLane] = (sharedResult.Movements.First().Capacity + sharedResult.Movements.Last().Capacity)
                        * cycle / sharedRow.Green;
                else if (betaReclassifiedRight)
                    physicalSaturation[sharedLane] = BaseSaturation(approach.Lanes[sharedLane].Width, approach.Grade) / 1.2;
            }
            var extraBranchCapacity = (betaSupply?.Branches.Values.Sum(branch => branch.Capacity) ?? 0) +
                (betaIslandUsesCommonBranch ? betaSupply!.MainMovementCapacity.GetValueOrDefault() : 0);
            var sharedBranchDemand = betaSupply?.SharedDemand ?? 0;
            var totalDemand = capacities.Sum(row => row.Demand) + branchDemand;
            var totalCapacity = capacities.Sum(row => row.Capacity) + extraBranchCapacity;
            var laneGroupDemand = capacities.Sum(row => row.Right?.KhcsLaneGroupDemand ?? row.Demand) + branchDemand;
            var upstreamDemand = laneGroupDemand;
            var upstreamCapacity = totalCapacity;
            var reassignedRedCapacityReduction = 0d;
            if (betaReassignedSharedRight)
            {
                var right = capacities.Single(row => row.Turns == SignalTurn.Right).Right!;
                var red = right.Movements.Take(right.Movements.Count - 1).ToArray();
                var sharedFlow = BaseSaturation(configuredApproach.Lanes[betaSharedRightLane].Width, approach.Grade);
                // The reassigned lane contributes its red flow to the upstream filter.
                reassignedRedCapacityReduction = red.Sum(move => sharedFlow / 2 * move.EffectiveGreen / cycle - move.Demand / 2);
                upstreamCapacity -= reassignedRedCapacityReduction;
            }
            // The beta includes an idle common-green branch's nominal service in upstream variation.
            if (betaSupply is not null && approach.Through.Total == 0 && capacities.FirstOrDefault(row =>
                    row.Turns is SignalTurn.Through or ThroughRight) is { } throughService)
                upstreamCapacity += betaShowsIdleCommonBranch
                    ? betaSupply.CommonBranch!.Capacity
                    : SignalFiveLegGeometry.ThroughMovements.Skip(1).Sum(item =>
                        geometry!.BetaUnusedCommonBranchCapacity(input, approach, item.Route, branchVolumes, throughService.Green));
            // When a marked straight/right lane serves turns only, KHCS counts the red-turn
            // flow in the upstream ratio and still displays the nominal red-turn capacity.
            if (compareFiveLegBranchGreens && betaSupply?.Branches.Count > 0 && through == 0 &&
                (branchDemand == 0 || betaBranchRightWithoutMain) && !betaExclusiveRightUsesAssignedRed &&
                rightDemand > 0 && sharedLane >= 0 && !approach.ProhibitRightOnRed && !betaAuxiliaryLane && !betaIsland &&
                capacities.SingleOrDefault(row => row.Turns is ThroughRight or SignalTurn.Right)?.Right is { } idleStraightRight &&
                idleStraightRight.Movements.All(move => move.Turn != SignalTurn.Through))
                upstreamCapacity -= idleStraightRight.Movements.SkipLast(1).Sum(move => move.Capacity - move.Demand);
            if (betaProtectedAdjacent && betaSharedUTurn is not null)
                upstreamCapacity += betaSharedUTurn.PreAppendixCapacity!.Value - betaSharedUTurn.Capacity;
            if (compareKhcsBeta && approach.UTurnTiming is { } pedestrianUTurn && !permissivePedestrianUTurn)
            {
                var uTurnLane = capacities.Single(row => row.Turns is SignalTurn.UTurn or UTurnLeft);
                if (uTurnLane.PreAppendixCapacity is double capacity)
                {
                    upstreamCapacity += capacity - uTurnLane.Capacity;
                    // With no blockage, the beta counts the common lane's nominal green supply
                    // again for upstream filtering, while the displayed left group uses it once.
                    if (uTurnLane.SharedUTurn is { BetaNoBlockInSharedLane: true } sharedUTurn)
                        upstreamCapacity += sharedUTurn.LeftSaturation * uTurnLane.Green / cycle;
                    upstreamCapacity += uTurnLane.SharedUTurn?.BetaUnassignedUTurnCapacity ?? 0;
                }
                else
                {
                    upstreamCapacity -= uTurnLane.UTurnMovements![0].Capacity;
                    if (!pedestrianUTurn.IncludesProtectedLeft)
                        upstreamDemand -= uTurnLane.Demand;
                    else if (uTurnLane.Demand > 0)
                        // The beta uses the two red-window fields before Appendix C replaces the U-turn capacities.
                        upstreamCapacity += Math.Max(0, cycle - 2 * pedestrianUTurn.PedestrianGreenDuration) * uTurnLane.Saturation / cycle;
                }
            }
            var upstreamRatio = upstreamCapacity > 0 ? upstreamDemand / upstreamCapacity : 0;
            var upstream = Math.Min(1, approach.UpstreamSaturation ?? upstreamRatio);
            var variation = 1 - .91 * Math.Pow(upstream, 2.68);
            var usesNominalAdditionalCapacity = betaMultipleShared && approach.ProhibitRightOnRed;
            var progressionSaturation = physicalSaturation is null ? null : Movements.ToDictionary(turn => turn,
                turn => approach.Lanes.Select((lane, i) =>
                {
                    if (!lane.Turns.HasFlag(turn)) return 0;
                    if (laneAllocation![i] is { Turns: All, Left: 0, Through: 0 } ||
                        usesNominalAdditionalCapacity && laneAllocation[i].AdditionalCapacity == turn)
                        return BaseSaturation(lane.Width, approach.Grade) /
                            (turn == SignalTurn.Left ? LeftEquivalent(approach, i + 1) : 1);
                    return physicalSaturation[i];
                }).Sum());
            var components = LaneGroups(capacities);
            var groups = new List<SignalLaneGroup>();
            var branchWeightedDelay = 0d;
            var betaUTurnWeightedDelayAdjustment = 0d;
            IReadOnlyList<SignalUTurnMovement>? ungroupedUTurnMovements = null;
            double straightIncremental = 0;
            // KHCS retains the original straight marking in the progression saturation sum after reassigning this lane to right turns.
            var reassignedThroughSaturation = 0d;
            if (compareKhcsBeta && approach.GreenArrival.HasValue)
            {
                if (betaReassignedSharedRight ||
                    betaSharedRightTail && approach.ProhibitRightOnRed && !nominalRightTailSaturation.HasValue)
                    reassignedThroughSaturation = BaseSaturation(approach.Lanes[betaSharedRightLane].Width, approach.Grade) / 1.2;
                else if (betaReclassifiedRight)
                    reassignedThroughSaturation = BaseSaturation(approach.Lanes[sharedLane].Width, approach.Grade) / 1.2;
            }
            var straightForSeparatedRight = compareKhcsBeta &&
                (betaRedOnly || betaPromotedBay || betaUnusedMultilegRight || betaUnusedCardinalGreenRight) &&
                approach.GreenArrival.HasValue &&
                laneAllocation?.Any(lane => lane.Lane == sharedLane + 1 && lane.Through > 0) == true
                ? capacities.Single(row => row.Turns == SignalTurn.Through) : null;
            List<SignalDirectionResult>? directionResults = allocatedLeft || adjacentLeft || betaAdjacentLeft || betaSharedRightTail || sharedAll ? new() : null;
            foreach (var component in components)
            {
                var delayGroup = AggregateCapacity(component);
                var delayLaneCount = delayGroup.Lanes.Count(index => !IsExcludedFromDelay(index));
                if (delayGroup.Capacity == 0 && (permissive is not null && delayGroup.Turns == SignalTurn.Left ||
                    permissiveUTurn is not null && delayGroup.Turns == SignalTurn.UTurn))
                {
                    var blocked = delayGroup.Demand > 0;
                    var halfCycle = cycle / 2;
                    if (compareKhcsBeta)
                    {
                        groups.Add(new(delayGroup.Turns, delayGroup.Lanes, delayGroup.Volume, delayGroup.Demand, delayGroup.Green,
                            delayGroup.Saturation, 0, blocked ? double.PositiveInfinity : 0, halfCycle, 0, 0, halfCycle, Los(halfCycle),
                            UTurnMovements: delayGroup.UTurnMovements?.Select(movement => movement with
                            {
                                ControlDelay = movement.ControlDelay ?? halfCycle,
                            }).ToArray()));
                        continue;
                    }
                    var unserved = blocked ? double.PositiveInfinity : 0;
                    groups.Add(new(delayGroup.Turns, delayGroup.Lanes, delayGroup.Volume, delayGroup.Demand, delayGroup.Green,
                        delayGroup.Saturation, 0, unserved, cycle / 2, unserved, 0, unserved, blocked ? Los(unserved) : null,
                        UTurnMovements: delayGroup.UTurnMovements?.Select(movement => movement with { ControlDelay = unserved }).ToArray()));
                    continue;
                }
                var laneResults = new List<SignalLaneGroup>();
                var directionalFlows = allocatedLeft ? component.SelectMany(r => DirectionFlows(r)).GroupBy(f => f.Turn)
                    .ToDictionary(g => g.Key, g => (Demand: g.Sum(f => f.Demand), Capacity: g.Sum(f => f.Capacity))) : null;
                var mixedThroughCapacity = !allocatedLeft && component.Length > 1 && component.Any(r => r.Turns == ThroughRight)
                    ? component.Where(r => r.Turns == SignalTurn.Through).Sum(r => r.Capacity) +
                        component.Single(r => r.Turns == ThroughRight).Right!.Movements.Single(m => m.Turn == SignalTurn.Through).Capacity
                    : 0;
                var sharedRedRow = compareKhcsBeta && approach.GreenArrival.HasValue
                    ? component.SingleOrDefault(row => row.Turns == ThroughRight && row.Right is { Dedicated: false })
                    : null;
                // KHCS uses the mixed saturation flow of the shared lane, excluding any green-only exclusive tail.
                var sharedRedSaturation = sharedRedRow is null ? 0 : progressionSaturation?.GetValueOrDefault(SignalTurn.Through) ??
                    component.Where(row => row.Turns == SignalTurn.Through).Sum(row => row.Saturation) +
                    sharedRedRow.Right!.Movements.Where(move => move.Turn == SignalTurn.Through)
                        .Concat(sharedRedRow.Right.Movements.TakeLast(1)).Sum(move => move.Capacity) * cycle / sharedRedRow.Green -
                    nominalRightTailSaturation.GetValueOrDefault() / 1.2;
                if (sharedSeparateBranchDemand > 0 && sharedRedRow?.Right?.Movements.FirstOrDefault(
                    movement => movement.Turn == SignalTurn.Through && movement.Demand > 0) is { } sharedMain)
                    sharedRedSaturation += sharedMain.Capacity / sharedMain.Demand * sharedSeparateBranchDemand * cycle / sharedRedRow.Green;
                // A diversion to an auxiliary lane stays in the approach total but leaves the shared delay group.
                var delayGroupDemand = component.Sum(row => row.Right?.KhcsLaneGroupDemand ??
                    row.SharedUTurn?.DemandForDelay ?? row.Demand);
                var sharedUTurnDelayGroup = adjacentLeft && component.Any(row => row.SharedUTurn is not null);
                foreach (var row in component)
                {
                    List<SignalDirectionComponents>? reportDirections = null;
                    var throughGroup = delayGroup.Turns == SignalTurn.Through ||
                        multiLegSharedRight && compareFiveLegBranchGreens && delayGroup.Turns == ThroughRight;
                    var delayDemand = delayGroupDemand + (throughGroup ? branchDemand : 0);
                    var capacity = delayGroup.Capacity + (throughGroup ? extraBranchCapacity : 0);
                    if (auxiliaryOnlyGreenRight && throughGroup)
                    {
                        // The red allocation contributes to the upstream filter. The
                        // straight group uses its green demand and capacity for d2.
                        delayDemand -= sharedRedDemand;
                        capacity -= sharedRedCapacity;
                    }
                    var x = delayDemand == 0 ? 0 : delayDemand / capacity;
                    // The beta uses the approach's straight movement saturation when calculating both straight and shared right uniform delay.
                    var laneX = compareKhcsBeta && mixedThroughCapacity > 0 && row.Turns == SignalTurn.Through
                        ? through / mixedThroughCapacity : (row.Demand + (throughGroup ? sharedBranchDemand : 0)) / row.Capacity;
                    if (row.Turns == SignalTurn.Through && betaSupply?.MainMovementCapacity is double mainCapacity)
                        laneX = row.Demand == 0 ? 0 : row.Demand / mainCapacity;
                    var ratio = row.Green / cycle;
                    var uniform = row.Uniform ?? row.Right?.UniformDelay ??
                        (ratio >= 1 ? 0 : .5 * cycle * Math.Pow(1 - ratio, 2) / (1 - Math.Min(1, laneX) * ratio));
                    var difference = x - 1;
                    var sharedThrough = row.Turns == ThroughRight ? row.Right?.Movements.FirstOrDefault(m => m.Turn == SignalTurn.Through) : null;
                    var exclusiveRtor = row.Right is { Dedicated: false, GreenOnly: false } && sharedThrough is null &&
                        (row.Turns != Lanes || row.LeftDemand == 0 && through == 0);
                    var dedicated = row.Right?.Dedicated == true;
                    var protectedAdjacentTurns = betaProtectedAdjacent && row.Turns == UTurnLeft;
                    // Table 8C-7 uses only oversaturation delay and skips progression adjustment for exclusive U-turns.
                    var oversaturationOnly = exclusiveRtor ||
                        compareRightSignal && dedicated || (compareKhcsBeta || compareFiveLegBranchGreens) &&
                        row.Right is { GreenOnly: true } && sharedThrough is null ||
                        row.Turns == SignalTurn.UTurn && permissiveUTurn is null ||
                        compareKhcsBeta && sharedAll && row.LeftDemand == 0 && through == 0 ||
                        protectedAdjacentTurns && approach.Left.IsEmpty() && !approach.UTurn.IsEmpty() ||
                        (!compareKhcsBeta && row.Turns == UTurnLeft && row.UTurnMovements is not null && row.SharedUTurn is null);
                    var laneVariation = row.SharedUTurn is null && !sharedUTurnDelayGroup ? variation :
                        1 - .91 * Math.Pow(Math.Min(1, approach.UpstreamSaturation ?? x), 2.68);
                    var pedestrianStop = betaPedestrianOnlyUTurn && row.Turns == SignalTurn.UTurn;
                    var incremental = oversaturationOnly ? 1800 * Period * Math.Max(0, difference) : 900 * Period * (difference +
                        Math.Sqrt(difference * difference + 4 * laneVariation * x * delayLaneCount / (capacity * Period)));
                    if (pedestrianStop) incremental = 0;
                    if ((betaPromotedBay || betaRedOnly || betaReclassifiedRight || betaStoredRight || betaTimedBranchExclusiveRight ||
                        betaReassignedSharedRight) && row.Turns.HasFlag(SignalTurn.Through))
                        straightIncremental = incremental;
                    var progressionRow = row.Turns == Lanes ? row with { Turns = SignalTurn.Through } :
                        row.Turns == UTurnLeft ? row with { Turns = SignalTurn.Left } : sharedThrough is null ? row :
                        row with { Turns = SignalTurn.Through, Demand = sharedThrough.Demand };
                    if (row.Turns == Lanes && row.Right is { } sharedTurns && !exclusiveRtor)
                    {
                        var greenMoves = sharedTurns.Movements.Where(move => move.Turn != SignalTurn.Right).Append(sharedTurns.Movements[^1]);
                        progressionRow = progressionRow with { Demand = greenMoves.Sum(move => move.Demand),
                            Saturation = greenMoves.Sum(move => move.Capacity) * cycle / row.Green };
                    }
                    if (mixedThroughCapacity > 0)
                        progressionRow = row with { Turns = SignalTurn.Through, Demand = through, Saturation = mixedThroughCapacity * cycle / row.Green };
                    if (sharedRedRow is not null)
                        progressionRow = row with { Turns = SignalTurn.Through, Demand = through, Saturation = sharedRedSaturation };
                    else if (reassignedThroughSaturation > 0 && row.Turns == SignalTurn.Through)
                        progressionRow = progressionRow with { Saturation = progressionRow.Saturation + reassignedThroughSaturation };
                    var progressionUniform = uniform;
                    if (row.SharedUTurn is { } sharedUTurn)
                    {
                        progressionRow = progressionRow with { Demand = row.LeftDemand, Saturation = sharedUTurn.LeftSaturation };
                        progressionUniform = sharedUTurn.BetaProgressionUniformDelay ??
                            row.UTurnMovements!.Single(m => m.Turn == SignalTurn.Left).UniformDelay;
                    }
                    else if (protectedAdjacentTurns)
                    {
                        var left = row.UTurnMovements![1];
                        progressionRow = progressionRow with { Demand = left.Demand, Capacity = left.Capacity };
                    }
                    else if (betaProtectedReclassified && row.Turns == SignalTurn.Left)
                    {
                        // KHCS retains the former shared lane's saturation in the left progression calculation.
                        var sharedLaneSaturation = BaseSaturation(approach.Lanes[0].Width, approach.Grade) / 1.5;
                        progressionRow = progressionRow with { Saturation = progressionRow.Saturation + sharedLaneSaturation };
                    }
                    var factor = 1d;
                    var adjustProgression = !allocatedLeft && (!oversaturationOnly || protectedAdjacentTurns) && !dedicated &&
                        !(permissive is not null && row.Turns == SignalTurn.Left) &&
                        !(permissiveUTurn is not null && row.Turns == SignalTurn.UTurn) &&
                        !(compareFiveLegBranchGreens && approach.GreenArrival == 0);
                    if (adjustProgression)
                        factor = compareKhcsBeta || compareFiveLegBranchGreens
                            ? row.SharedUTurn?.BetaProgressionFactor ?? BetaProgression(input, approach, progressionRow, x, progressionUniform)
                            : row.SplitProgression ?? Progression(input, approach, progressionRow, x, progressionUniform);
                    var queue = delayGroup.Queue;
                    // KHCS clears queued green arrivals using the same red supply as the upstream filter.
                    var queueCapacity = queue > 0 && betaReassignedSharedRight && row.Turns == SignalTurn.Right
                        ? capacity - reassignedRedCapacityReduction : capacity;
                    var queueX = queueCapacity == capacity ? x : delayDemand / queueCapacity;
                    var queueFraction = queue == 0 ? 0 : queueX < 1 ? Math.Min(1, queue / (queueCapacity - delayDemand) / Period) : 1;
                    var queueDelay = queue == 0 ? 0 : 1800 * (queue / queueCapacity * queueFraction +
                        Math.Max(0, queue / queueCapacity + (queueX - 1) * Period));
                    double AccessDelay(double uniformDelay, double progression, double? fullQueueUniform = null,
                        double? reportedQueueDelay = null)
                    {
                        var adjusted = queueX < 1 ? uniformDelay * progression : uniformDelay * (1 - (1 - progression) * queueX);
                        if (queue == 0) return Math.Max(0, adjusted + incremental);
                        var queueComponent = reportedQueueDelay ?? queueDelay;
                        if (queueX >= 1) return Math.Max(0, adjusted + queueComponent);
                        return Math.Max(0, queueFraction * ((fullQueueUniform ?? row.UniformAtSaturation ?? (cycle - row.Green) / 2) + adjusted - uniformDelay) +
                            (1 - queueFraction) * (adjusted + (oversaturationOnly ? 0 : incremental)) + queueComponent);
                    }
                    // The original plan has no circular green to subtract from C
                    // for the right-turn saturated queue term in Table 8-64.
                    double MovementAccessDelay(SignalRightMovement movement) =>
                        AccessDelay(movement.UniformDelay, factor,
                            arrowOnlySharedLeft && movement.Turn == SignalTurn.Right ? cycle / 2 : null);
                    var delay = pedestrianStop ? 2 : AccessDelay(uniform, factor);
                    SignalUTurnMovement[]? protectedAdjacentMovements = null;
                    if (protectedAdjacentTurns)
                    {
                        var uTurn = row.UTurnMovements![0];
                        var left = row.UTurnMovements[1];
                        var uTurnDelay = uTurn.Demand > 0 ? AccessDelay(uTurn.UniformDelay, 1) : uTurn.UniformDelay;
                        var leftDelay = left.Demand > 0 ? delay : left.UniformDelay * factor;
                        protectedAdjacentMovements = [uTurn with { ControlDelay = uTurnDelay }, left with { ControlDelay = leftDelay }];
                        if (row.Demand > 0) delay = (uTurn.Demand * uTurnDelay + left.Demand * leftDelay) / row.Demand;
                    }
                    if (compareKhcsBeta && row.Turns == SignalTurn.Left && permissive?.Combined is { } combinedLeft)
                    {
                        SignalLeftMovement WithDelay(SignalLeftMovement movement) => movement with
                        {
                            IncrementalDelay = incremental,
                            QueueDelay = queueDelay,
                            ControlDelay = AccessDelay(movement.UniformDelay, 1, (cycle - movement.EffectiveGreen) / 2),
                        };
                        var protectedLeft = WithDelay(combinedLeft.Protected);
                        var permittedLeft = WithDelay(combinedLeft.Permissive);
                        if (row.Demand > 0)
                            delay = (protectedLeft.Demand * protectedLeft.ControlDelay!.Value +
                                permittedLeft.Demand * permittedLeft.ControlDelay!.Value) / row.Demand;
                        permissive = permissive with { Combined = combinedLeft with { Protected = protectedLeft, Permissive = permittedLeft } };
                    }
                    var rightResult = row.Right;
                    var compareRightOnRed = rightResult is { Dedicated: false, GreenOnly: false } &&
                        (compareKhcsBeta || compareFiveLegBranchGreens ||
                            SupportsCardinalMovementMethods(input) && row.Turns == SignalTurn.Right && UsesRightDelayBySignal(approach));
                    if ((compareKhcsBeta || compareFiveLegBranchGreens) && rightResult is { GreenOnly: true })
                    {
                        var greenFactor = (betaUnusedMultilegRight || betaUnusedCardinalGreenRight && row.Demand == 0) &&
                            straightForSeparatedRight is not null
                            ? BetaProgression(input, approach, straightForSeparatedRight,
                                betaUnusedMultilegRight ? 0 : straightForSeparatedRight.Demand / straightForSeparatedRight.Capacity, 0)
                            : sharedRedRow is null ? 1 :
                                allocatedLeft ? BetaProgression(input, approach, progressionRow, x, 0) : factor;
                        rightResult = rightResult with
                        {
                            Movements = rightResult.Movements.Select(movement => movement with
                            {
                                AccessDelay = AccessDelay(movement.UniformDelay, greenFactor, (cycle - movement.EffectiveGreen) / 2),
                                ProgressionFactor = greenFactor,
                            }).ToArray(),
                        };
                    }
                    // The KHCS 1.1 comparison covers only queues that clear within the analysis period.
                    // Retain full dQ when queues persist so red-turn arrivals still receive their queue delay.
                    var applyExclusiveRightQueue = !compareCardinalBeta && !compareFiveLegBranchGreens &&
                        row.Turns == SignalTurn.Right && delayGroup.Turns == SignalTurn.Right &&
                        exclusiveRtor && queue > 0 && row.Demand > 0 && queueX < 1 && queueFraction < 1 &&
                        rightResult!.Movements is [_, _, { Name: "녹색 우회전" }];
                    if (applyExclusiveRightQueue)
                    {
                        // Table 8-45: use the RTOG green for the queue-active part.
                        // Assign dQ to green arrivals only; weighting the three buckets
                        // gives dQ × vRTOG / vRT in the direction total.
                        var green = rightResult!.Movements[^1];
                        var queuedUniform = (cycle - green.EffectiveGreen) / 2;
                        var movements = rightResult.Movements.Select(movement => movement with
                        {
                            AccessDelay = AccessDelay(movement.UniformDelay, 1, queuedUniform,
                                ReferenceEquals(movement, green) ? queueDelay : 0),
                        }).ToArray();
                        rightResult = rightResult with { Movements = movements };
                        delay = movements.Sum(movement => movement.Demand * movement.AccessDelay!.Value) / row.Demand;
                    }
                    else if (compareRightOnRed)
                    {
                        // The beta assigns the initial queue to the movements served on green.
                        // Its red buckets retain the lane's oversaturation component.
                        var green = rightResult!.Movements.Count - 1;
                        var redIncremental = Math.Max(straightIncremental, incremental);
                        var sharedGreenFactor = sharedRedRow is null || betaTimedBranchRight is not null ? 1 :
                            allocatedLeft ? BetaProgression(input, approach, progressionRow, x, 0) : factor;
                        var movements = rightResult.Movements.Select((movement, index) =>
                        {
                            if (auxiliaryOnlyGreenRight && index == green && row.Turns == ThroughRight)
                                return movement with { AccessDelay = movement.UniformDelay };
                            if (exclusiveRtor ? index != green : index is 1 or 2 ||
                                betaTimedBranchRight is not null && index > 0 && index < green)
                                return movement with { AccessDelay = movement.UniformDelay + redIncremental };
                            if (index == green && straightForSeparatedRight is not null)
                            {
                                var straightRatio = betaTailTakesGreenRight
                                    ? straightForSeparatedRight.Demand / straightForSeparatedRight.Capacity
                                    : betaRedOnly ? rightDemand > 0 ? 1 : 0 : x;
                                var greenRightFactor = BetaProgression(input, approach, straightForSeparatedRight, straightRatio, 0);
                                // A recorded green-right movement with no share of the reassigned lane has no queue or incremental delay.
                                return movement with
                                {
                                    AccessDelay = betaRedOnly && !(betaTailTakesGreenRight && queue > 0)
                                        ? Math.Max(0, movement.UniformDelay * greenRightFactor) :
                                        AccessDelay(movement.UniformDelay, greenRightFactor, (cycle - movement.EffectiveGreen) / 2),
                                    ProgressionFactor = greenRightFactor,
                                };
                            }
                            return movement with { AccessDelay = AccessDelay(movement.UniformDelay, sharedGreenFactor, (cycle - movement.EffectiveGreen) / 2),
                                ProgressionFactor = sharedGreenFactor };
                        }).ToArray();
                        rightResult = rightResult with { Movements = movements };
                        if (row.Demand > 0)
                            delay = movements.Sum(movement => movement.Demand * movement.AccessDelay!.Value) / row.Demand;
                        if ((timingDisplay || betaSharedUTurn is not null) && exclusiveRtor && row.Demand > 0 && !betaReassignedSharedRight)
                        {
                            // The direction summary averages the green movement's queue delay over all right turns.
                            var summaryUniform = rightResult.UniformDelay;
                            if ((betaSharedUTurn is not null || compareFiveLegBranchGreens) && betaReclassifiedRight && betaAuxiliaryLane &&
                                rightResult.KhcsLaneGroupDemand is > 0 and var assignedDemand)
                                // The timing summary uses the red arrival split of the main lane; the auxiliary lane has no split.
                                summaryUniform = (movements[0].Demand * movements[0].UniformDelay +
                                    movements[1].Demand * movements[1].UniformDelay + movements[green].Demand * movements[green].UniformDelay) / assignedDemand;
                            delay = AccessDelay(summaryUniform, movements[green].ProgressionFactor,
                                (cycle - movements[green].EffectiveGreen) / 2, queueDelay * movements[green].Demand / row.Demand);
                        }
                    }
                    SignalTurnDelay? directional = null;
                    SignalSharedUTurnResult? sharedUResult = null;
                    if (row.SharedUTurn is { } sharedU)
                    {
                        var movements = row.UTurnMovements!;
                        var left = movements.Single(m => m.Turn == SignalTurn.Left);
                        var uTurns = movements.Where(m => m.Turn == SignalTurn.UTurn).ToArray();
                        var uTurnDemand = uTurns.Sum(m => m.Demand);
                        double? uTurnDelay = uTurnDemand > 0 ? AccessDelay(
                            uTurns.Sum(m => m.Demand * m.UniformDelay) / uTurnDemand, factor) : null;
                        double? leftDelay = left.Demand > 0 || compareKhcsBeta ? AccessDelay(left.UniformDelay, factor) : null;
                        var protectedCapacity = left.Capacity + uTurns[^1].Capacity;
                        var protectedRatio = protectedCapacity > 0
                            ? (row.LeftDemand + uTurns[^1].Demand) / protectedCapacity * row.Green / cycle : 0;
                        sharedUResult = new(sharedU.LimitingFactor, sharedU.LeftStorage,
                            new(SignalTurn.UTurn, uTurnDemand, uTurns.Sum(m => m.Capacity), uTurnDelay),
                            new(SignalTurn.Left, left.Demand, left.Capacity, leftDelay))
                        {
                            KhcsProtectedRatio = compareKhcsBeta ? protectedRatio : null,
                        };
                        if (row.Demand > 0)
                            delay = (uTurnDemand * uTurnDelay.GetValueOrDefault() + left.Demand * leftDelay.GetValueOrDefault()) / row.Demand;
                    }
                    if (!allocatedLeft && sharedThrough is not null && rightResult is { } details)
                    {
                        var rightMovements = details.Movements.Where(m => m.Turn == SignalTurn.Right).ToArray();
                        var directionalRightDemand = rightMovements.Sum(m => m.Demand);
                        double? rightDelay = directionalRightDemand <= 0 ? null : compareRightOnRed
                            ? rightMovements.Sum(m => m.Demand * m.AccessDelay!.Value) / directionalRightDemand
                            : AccessDelay(rightMovements.Sum(m => m.Demand * m.UniformDelay) / directionalRightDemand, factor);
                        if ((timingDisplay || betaSharedUTurn is not null && !betaSharedRightTail) &&
                            compareRightOnRed && directionalRightDemand > 0)
                        {
                            // The beta optimization summary applies the green-right delay factors
                            // to the pooled uniform right-turn delay.
                            var greenRight = rightMovements[^1];
                            var rightUniform = rightMovements.Sum(m => m.Demand * m.UniformDelay) / directionalRightDemand;
                            // In the joint U-turn and auxiliary-lane case only green right turns receive the queue term.
                            var rightQueueDelay = betaSharedUTurn is not null && betaAuxiliaryLane
                                ? queueDelay * greenRight.Demand / directionalRightDemand : queueDelay;
                            rightDelay = auxiliaryOnlyGreenRight ? rightUniform : AccessDelay(rightUniform, greenRight.ProgressionFactor,
                                (cycle - greenRight.EffectiveGreen) / 2, rightQueueDelay);
                        }
                        var throughDelay = details.Movements.First(m => m.Turn == SignalTurn.Through).AccessDelay ??
                            AccessDelay(sharedThrough.UniformDelay, factor);
                        directional = new(throughDelay, rightDelay);
                        delay = (throughDelay * sharedThrough.Demand + rightDelay.GetValueOrDefault() * directionalRightDemand) / row.Demand;
                    }

                    if (allocatedLeft)
                    {
                        var flows = DirectionFlows(row, uniform);
                        double weightedDelay = 0, weightedFactor = 0;
                        foreach (var flow in flows)
                        {
                            var turn = flow.Turn == SignalTurn.Right ? SignalTurn.Through : flow.Turn;
                            var sameTurn = directionalFlows!.GetValueOrDefault(turn);
                            var directionRow = row with { Turns = turn, Demand = sameTurn.Demand,
                                Capacity = sameTurn.Capacity, Saturation = sameTurn.Capacity * cycle / row.Green };
                            var pf = oversaturationOnly || dedicated || compareKhcsBeta ? 1 :
                                row.SplitProgression ?? Progression(input, approach, directionRow, x, flow.Uniform);
                            var flowDelay = compareRightOnRed || applyExclusiveRightQueue ? delay : AccessDelay(flow.Uniform, pf);
                            if (compareKhcsBeta && (sharedLane >= 0 || betaDirectionGreens))
                            {
                                if (rightResult is { Dedicated: false })
                                {
                                    var movements = rightResult.Movements.Where(movement => movement.Turn == flow.Turn).ToArray();
                                    flowDelay = flow.Demand > 0
                                        ? movements.Sum(movement => movement.Demand * movement.AccessDelay.GetValueOrDefault()) / flow.Demand : 0;
                                    if (flow.Turn == SignalTurn.Through)
                                        pf = movements.Single().ProgressionFactor;
                                }
                                else if (rightResult is null && sameTurn.Capacity > 0)
                                {
                                    var movementGreen = betaDirectionGreens && flow.Turn == SignalTurn.Left ? betaLeftGreen : row.Green;
                                    var movementRatio = movementGreen / cycle;
                                    var movementUniform = movementRatio >= 1 ? 0 : .5 * cycle * Math.Pow(1 - movementRatio, 2) /
                                        (1 - Math.Min(1, sameTurn.Demand / sameTurn.Capacity) * movementRatio);
                                    var betaRow = directionRow with { Saturation = progressionSaturation?.GetValueOrDefault(turn) ?? directionRow.Saturation };
                                    pf = BetaProgression(input, approach, betaRow, x, movementUniform);
                                    flowDelay = AccessDelay(movementUniform, pf, (cycle - movementGreen) / 2);
                                }
                            }
                            directionResults!.Add(new(flow.Turn, flow.Demand, flow.Capacity, flowDelay,
                                approach.GreenArrival.HasValue ? pf : null));
                            if (!compareKhcsBeta && !compareRightOnRed)
                                (reportDirections ??= []).Add(new(flow.Turn, flow.Demand, flow.Capacity, flow.Uniform,
                                    incremental, queueDelay, flowDelay, pf));
                            weightedDelay += flow.Demand * flowDelay;
                            weightedFactor += flow.Demand * pf;
                        }
                        if (row.Demand > 0)
                        {
                            delay = weightedDelay / row.Demand;
                            factor = weightedFactor / row.Demand;
                        }
                    }
                    else if (sharedAll)
                    {
                        foreach (var turn in Movements.Append(SignalTurn.Right))
                        {
                            var demand = turn == SignalTurn.Right && row.LeftDemand == 0 && through == 0
                                ? row.Demand : approach.Volume(turn).Equivalent(approach.Phf);
                            var capacityShare = row.Demand > 0 ? row.Capacity * demand / row.Demand : 0;
                            double? movementDelay = demand > 0 ? delay : null;
                            if (rightResult is { } sharedDetails)
                            {
                                var flows = sharedDetails.Movements.Where(move => move.Turn == turn).ToArray();
                                capacityShare = flows.Sum(move => move.Capacity);
                                movementDelay = demand > 0 ? flows.Sum(move => move.Demand * MovementAccessDelay(move)) / demand : null;
                            }
                            if (compareKhcsBeta && row.Demand == 0)
                                capacityShare = row.Capacity / (turn == SignalTurn.Right ? 1.2 : turn == SignalTurn.Left ? LeftEquivalent(approach, 1) : 1);
                            var emptyDelay = turn == SignalTurn.Right ? 4 : .5 * cycle * Math.Pow(1 - ratio, 2);
                            directionResults!.Add(new(turn, demand, capacityShare,
                                movementDelay ?? (compareKhcsBeta ? emptyDelay : null),
                                approach.GreenArrival.HasValue ? factor : null));
                        }
                        if (rightResult is not null && row.Demand > 0)
                            delay = directionResults!.Sum(move => move.Demand * move.Delay.GetValueOrDefault()) / row.Demand;
                    }
                    else if (adjacentLeft || betaAdjacentLeft || betaSharedRightTail)
                    {
                        if (protectedAdjacentMovements is not null)
                            foreach (var movement in protectedAdjacentMovements)
                                directionResults!.Add(new(movement.Turn, movement.Demand, movement.Capacity, movement.ControlDelay,
                                    movement.Turn == SignalTurn.UTurn ? 1 : factor));
                        else if (sharedUResult is not null)
                            directionResults!.AddRange([sharedUResult.Left with { ProgressionFactor = factor },
                                sharedUResult.UTurn with { ProgressionFactor = factor }]);
                        else if (betaAdjacentLeft && row.Turns == UTurnLeft && approach.UTurn.IsEmpty())
                        {
                            directionResults!.Add(new(SignalTurn.Left, row.Demand, row.Capacity, delay, factor));
                            directionResults.Add(new(SignalTurn.UTurn, 0,
                                row.UTurnMovements!.Where(movement => movement.Turn == SignalTurn.UTurn).Sum(movement => movement.Capacity), null, 1));
                        }
                        else if (row.Turns == UTurnLeft)
                        {
                            var leftCapacity = row.Capacity * row.LeftDemand / row.Demand;
                            directionResults!.Add(new(SignalTurn.Left, row.LeftDemand, leftCapacity, delay));
                            directionResults.Add(new(SignalTurn.UTurn, row.Demand - row.LeftDemand, row.Capacity - leftCapacity, delay));
                        }
                        else
                        {
                            foreach (var flow in DirectionFlows(row))
                                directionResults!.Add(new(flow.Turn, flow.Demand, flow.Capacity,
                                    directional is null ? delay : flow.Turn == SignalTurn.Through ? directional.Through : directional.Right,
                                    factor));
                        }
                    }
                    if (rightResult is not null && !compareRightOnRed && !applyExclusiveRightQueue && (!compareKhcsBeta || !rightResult.GreenOnly) &&
                        (compareKhcsBeta || dedicated || exclusiveRtor || rightResult.GreenOnly || sharedThrough is not null || row.Turns == Lanes ||
                            input.FiveLegGeometry is not null && queue > 0))
                        rightResult = rightResult with { Movements = rightResult.Movements
                            .Select(m => m with { AccessDelay = MovementAccessDelay(m), ProgressionFactor = factor }).ToArray() };
                    // Branches share the through group's queue and incremental delay, with their own green for uniform delay.
                    var betaBranchDelays = compareFiveLegBranchGreens && row.Turns == SignalTurn.Through
                        ? SignalFiveLegGeometry.ThroughMovements.Skip(1).ToDictionary(item => item.Route, item =>
                        {
                            var branch = betaSupply!.Movement(item.Route);
                            var green = branch?.Green ?? row.Green;
                            var demand = branchVolumes?.GetValueOrDefault(item.Route)?.Equivalent(approach.Phf) ?? 0;
                            var load = branch is null || demand == 0 ? 0 : Math.Min(1, demand / branch.Capacity);
                            var uniformDelay = .5 * cycle * Math.Pow(1 - green / cycle, 2) / (1 - load * green / cycle);
                            var branchDelay = branch is null && demand > 0 ? delay : AccessDelay(uniformDelay, 1, (cycle - green) / 2);
                            branchWeightedDelay += demand * branchDelay;
                            return branchDelay;
                        }) : null;
                    // The main movement keeps its own zero-demand uniform delay even when a branch uses its lane capacity.
                    double? emptyMainDelay = betaBranchDelays is not null && row.Demand == 0 && sharedBranchDemand > 0
                        ? AccessDelay(.5 * cycle * Math.Pow(1 - ratio, 2), factor) : null;
                    var uTurnWindows = protectedAdjacentMovements ?? row.UTurnMovements;
                    if (betaThreeUTurnWindows && row.Turns == SignalTurn.UTurn && uTurnWindows is not null)
                    {
                        var permitted = uTurnWindows[2];
                        uTurnWindows = [uTurnWindows[0], uTurnWindows[1],
                            permitted with { ControlDelay = AccessDelay(permitted.UniformDelay, 1, (cycle - permitted.EffectiveGreen) / 2) }];
                        if (row.Demand > 0)
                            delay = uTurnWindows.Sum(window => window.Demand * window.ControlDelay.GetValueOrDefault()) / row.Demand;
                    }
                    else if (permissivePedestrianUTurn && row.Turns == SignalTurn.UTurn && uTurnWindows is not null)
                        uTurnWindows = uTurnWindows.Select(window => window with
                        {
                            ControlDelay = compareKhcsBeta ? window.ControlDelay ?? delay :
                                window.Demand > 0 ? AccessDelay(window.UniformDelay, 1) : null,
                        }).ToArray();
                    else if (combinedUTurn && row.Turns == SignalTurn.UTurn && uTurnWindows is not null)
                    {
                        uTurnWindows = uTurnWindows.Select(window => window with
                        {
                            ControlDelay = compareKhcsBeta
                                ? AccessDelay(window.UniformDelay, 1, (cycle - window.EffectiveGreen) / 2)
                                : window.Demand > 0 ? AccessDelay(window.UniformDelay, 1) : null,
                        }).ToArray();
                        if (compareKhcsBeta && row.Demand > 0)
                            delay = uTurnWindows.Sum(window => window.Demand * window.ControlDelay!.Value) / row.Demand;
                    }
                    else if ((compareKhcsBeta || permissiveUTurn is not null) && uTurnWindows is not null && protectedAdjacentMovements is null)
                        uTurnWindows = uTurnWindows.Select(window => window.Demand <= 0 && sharedUResult is null &&
                            !(betaAdjacentLeft && window.Turn == SignalTurn.Left) ? window : window with
                        {
                            ControlDelay = sharedUResult is null ? delay :
                                window.Turn == SignalTurn.Left ? sharedUResult.Left.Delay : sharedUResult.UTurn.Delay,
                        }).ToArray();
                    if (applyExclusiveRightQueue)
                    {
                        var greenDemand = rightResult!.Movements[^1].Demand;
                        reportDirections = [new(SignalTurn.Right, row.Demand, row.Capacity, uniform, incremental,
                            queueDelay * greenDemand / row.Demand, delay, 1)];
                    }
                    laneResults.Add(new SignalLaneGroup(row.Turns, row.Lanes, row.Volume, row.Demand, row.Green, row.Saturation, row.Capacity, x,
                        uniform, incremental, queueDelay, delay, row.Demand > 0 || compareKhcsBeta && approach.GreenArrival.HasValue
                            ? Los(delay) : null, factor, rightResult, directional,
                        uTurnWindows, sharedUResult, row.ThroughRoutes)
                        { BetaBranchDelays = betaBranchDelays, BetaEmptyMainThroughDelay = emptyMainDelay,
                            DirectionComponents = reportDirections });
                }
                var representative = laneResults.FirstOrDefault(g => g.RightTurn is not null) ?? laneResults[0];
                var groupDelay = Weighted(laneResults, g => g.Delay);
                if (delayGroup.SharedUTurn?.BetaSeparateUTurnGroup is { } separateUTurn)
                {
                    // Keep the preliminary lane groups and Appendix C movement results in their respective outputs.
                    var turns = representative.SharedUTurn!;
                    var leftDemand = delayGroup.Demand - separateUTurn.ProtectedDemand;
                    var leftCapacity = delayGroup.PreAppendixCapacity!.Value - separateUTurn.ProtectedCapacity;
                    var leftRatio = leftDemand / leftCapacity;
                    var leftDifference = leftRatio - 1;
                    var leftLanes = approach.Lanes.Select((lane, index) => (lane, index))
                        .Where(item => item.lane.Turns == SignalTurn.Left).ToArray();
                    var leftQueue = leftLanes.Sum(item => item.lane.Queue);
                    var queueFraction = leftQueue == 0 ? 0 : leftRatio < 1
                        ? Math.Min(1, leftQueue / (leftCapacity - leftDemand) / Period) : 1;
                    var uTurnDelay = turns.UTurn.Delay.GetValueOrDefault();
                    var leftDelay = turns.Left.Delay.GetValueOrDefault();
                    groups.Add(representative with
                    {
                        Turns = SignalTurn.UTurn, Volume = approach.UTurn.Total, Demand = separateUTurn.ProtectedDemand,
                        Capacity = separateUTurn.ProtectedCapacity, Saturation = separateUTurn.ProtectedDemand / separateUTurn.ProtectedCapacity,
                        IncrementalDelay = 1800 * Period * Math.Max(0, separateUTurn.ProtectedDemand / separateUTurn.ProtectedCapacity - 1),
                        QueueDelay = 0, Delay = uTurnDelay, Los = Los(uTurnDelay),
                    });
                    groups.Add(representative with
                    {
                        Turns = SignalTurn.Left, Lanes = leftLanes.Select(item => item.index + 1).ToArray(),
                        Volume = approach.Left.Total, Demand = leftDemand, Capacity = leftCapacity, Saturation = leftRatio,
                        SaturationFlow = AdjacentExclusiveLeftSaturation(approach), UTurnMovements = null, SharedUTurn = null,
                        IncrementalDelay = 900 * Period * (leftDifference + Math.Sqrt(leftDifference * leftDifference +
                            4 * variation * leftRatio * leftLanes.Length / (leftCapacity * Period))),
                        QueueDelay = leftQueue == 0 ? 0 : 1800 * (leftQueue / leftCapacity * queueFraction +
                            Math.Max(0, leftQueue / leftCapacity + leftDifference * Period)),
                        Delay = leftDelay, Los = Los(leftDelay),
                    });
                    betaUTurnWeightedDelayAdjustment = (turns.UTurn.Demand - separateUTurn.ProtectedDemand) * (uTurnDelay - leftDelay);
                    continue;
                }
                if (betaAdjacentLeft && delayGroup.Turns == UTurnLeft &&
                    (delayGroup.Demand == 0 || approach.Left.IsEmpty() && approach.UTurnTiming is { AuxiliaryMetres: > 0 }))
                {
                    betaUTurnWeightedDelayAdjustment = delayGroup.Demand * groupDelay;
                    ungroupedUTurnMovements = representative.UTurnMovements;
                    continue;
                }
                if (betaZeroDemand && delayGroup is { Demand: 0, Right: null }) continue;
                SignalDirectionResult? mixedThrough = null;
                var groupBranchDelays = representative.BetaBranchDelays;
                if (multiLegSharedRight && laneResults.Count > 1 &&
                    representative.RightTurn?.Movements.SingleOrDefault(move => move.Turn == SignalTurn.Through) is { } sharedStraight)
                {
                    var dedicated = laneResults.Single(g => g.Turns == SignalTurn.Through);
                    var demand = dedicated.Demand + sharedStraight.Demand;
                    var sharedDelay = sharedStraight.AccessDelay ?? sharedStraight.UniformDelay + representative.IncrementalDelay;
                    var delay = demand > 0 ? (dedicated.Delay * dedicated.Demand + sharedDelay * sharedStraight.Demand) / demand :
                        dedicated.BetaEmptyMainThroughDelay ?? dedicated.Delay;
                    mixedThrough = new(SignalTurn.Through, demand, dedicated.Capacity + sharedStraight.Capacity, delay);
                    groupBranchDelays = dedicated.BetaBranchDelays;
                }
                groups.Add(representative with
                {
                    Turns = delayGroup.Turns, Lanes = delayGroup.Lanes, Volume = delayGroup.Volume, Demand = delayGroup.Demand,
                    Capacity = delayGroup.Capacity, SaturationFlow = delayGroup.Saturation,
                    UniformDelay = Weighted(laneResults, g => g.UniformDelay), Delay = groupDelay,
                    ProgressionFactor = allocatedLeft ? Weighted(laneResults, g => g.ProgressionFactor) : representative.ProgressionFactor,
                    Los = delayGroup.Demand > 0 || compareKhcsBeta && approach.GreenArrival.HasValue ? Los(groupDelay) : null,
                    MixedThrough = mixedThrough,
                    BetaBranchDelays = groupBranchDelays,
                    SupplyRows = !compareKhcsBeta && laneResults.Count > 1 ? laneResults.ToArray() : null,
                });
                if (betaProtectedAdjacent && delayGroup.Turns == UTurnLeft)
                    groups[^1] = groups[^1] with { Turns = approach.Left.IsEmpty() ? SignalTurn.UTurn :
                        approach.UTurn.IsEmpty() ? SignalTurn.Left : UTurnLeft };
                else if (betaAdjacentLeft && delayGroup.Turns == UTurnLeft)
                {
                    if (approach.Left.IsEmpty())
                    {
                        var greenCapacity = delayGroup.Saturation * delayGroup.Green / cycle;
                        var preliminaryGreen = greenCapacity + AdjacentExclusiveLeftSaturation(approach) * delayGroup.Green / cycle +
                            delayGroup.Demand - delayGroup.PreAppendixCapacity!.Value;
                        betaUTurnWeightedDelayAdjustment = (delayGroup.Demand - preliminaryGreen) * groupDelay;
                        groups[^1] = groups[^1] with { Turns = SignalTurn.UTurn, Demand = preliminaryGreen, Capacity = greenCapacity,
                            Saturation = preliminaryGreen / greenCapacity, IncrementalDelay = 0, QueueDelay = 0 };
                        continue;
                    }
                    var preliminaryCapacity = approach.UTurn.IsEmpty() ? delayGroup.Capacity : delayGroup.PreAppendixCapacity!.Value;
                    var preliminaryRatio = delayGroup.Demand / preliminaryCapacity;
                    var difference = preliminaryRatio - 1;
                    var uTurnOnlyWithAuxiliary = delayGroup.SharedUTurn is { BetaUnassignedUTurnCapacity: > 0 };
                    var leftLanes = approach.Lanes.Select((lane, index) => (lane, index))
                        .Where(item => uTurnOnlyWithAuxiliary ? item.lane.Turns == SignalTurn.Left : item.lane.Turns.HasFlag(SignalTurn.Left))
                        .ToArray();
                    var initialQueue = leftLanes.Sum(item => item.lane.Queue);
                    var queueFraction = initialQueue == 0 ? 0 : preliminaryRatio < 1
                        ? Math.Min(1, initialQueue / (preliminaryCapacity - delayGroup.Demand) / Period) : 1;
                    groups[^1] = groups[^1] with
                    {
                        Turns = approach.UTurn.IsEmpty() || uTurnOnlyWithAuxiliary || delayGroup.SharedUTurn?.BetaNoBlockInSharedLane == true
                            ? SignalTurn.Left : UTurnLeft,
                        Lanes = leftLanes.Select(item => item.index + 1).ToArray(),
                        Capacity = preliminaryCapacity,
                        Saturation = preliminaryRatio,
                        IncrementalDelay = 900 * Period * (difference + Math.Sqrt(difference * difference +
                            4 * variation * preliminaryRatio * leftLanes.Length / (preliminaryCapacity * Period))),
                        QueueDelay = initialQueue == 0 ? 0 : 1800 * (initialQueue / preliminaryCapacity * queueFraction +
                            Math.Max(0, initialQueue / preliminaryCapacity + difference * Period)),
                    };
                }
            }
            if (betaZeroDemand && directionResults is { } zeroDemandDirections)
                foreach (var turn in Movements)
                    if (!zeroDemandDirections.Any(result => result.Turn == turn))
                        zeroDemandDirections.Add(new(turn, 0, 0, null));
            var directions = directionResults?.GroupBy(d => d.Turn).OrderBy(g => g.Key).Select(g =>
            {
                var demand = g.Sum(d => d.Demand);
                var capacity = g.Sum(d => d.Capacity);
                if (demand > 0)
                    return new SignalDirectionResult(g.Key, demand, capacity,
                        g.Sum(d => d.Demand * d.Delay.GetValueOrDefault()) / demand,
                        approach.GreenArrival.HasValue ? g.Sum(d => d.Demand * d.ProgressionFactor.GetValueOrDefault(1)) / demand : null);
                if (compareKhcsBeta && approach.DedicatedRightSignal && g.Key == SignalTurn.Right)
                    return new SignalDirectionResult(g.Key, demand, capacity, g.First().Delay, g.First().ProgressionFactor);
                if (sharedAll && compareKhcsBeta) return g.First();
                if (betaSharedRightTail && !betaAdjacentLeft && g.Key == SignalTurn.Right)
                {
                    var idleRight = groups.SelectMany(group => group.RightTurn?.Movements ?? [])
                        .Last(move => move.Turn == SignalTurn.Right);
                    return new SignalDirectionResult(g.Key, demand, capacity, idleRight.AccessDelay ?? idleRight.UniformDelay);
                }
                if (betaAdjacentLeft && (approach.GreenArrival.HasValue || betaSharedRightTail) ||
                    betaSharedRightTail && g.Key == SignalTurn.Through)
                    return new SignalDirectionResult(g.Key, demand, capacity, g.First().Delay, g.First().ProgressionFactor);
                if (!betaZeroDemand && (betaReclassifiedRight || betaUnusedZeroThroughBay) &&
                    g.Key == SignalTurn.Through && capacity > 0)
                    return new SignalDirectionResult(g.Key, demand, capacity, g.First().Delay, g.First().ProgressionFactor);
                if (!betaZeroDemand || g.Key is not (SignalTurn.Left or SignalTurn.Through))
                    return new SignalDirectionResult(g.Key, demand, capacity, null);

                var green = g.Key == SignalTurn.Left ? betaLeftGreen : betaThroughGreen;
                var uniform = .5 * cycle * Math.Pow(1 - green / cycle, 2);
                var saturation = progressionSaturation?.GetValueOrDefault(g.Key) ?? capacity * cycle / green;
                var empty = new CapacityRow(g.Key, [], 0, 0, green, saturation, capacity, 0);
                var factor = BetaProgression(input, approach, empty, 0, uniform);
                return new SignalDirectionResult(g.Key, demand, capacity, uniform * factor, approach.GreenArrival.HasValue ? factor : null);
            }).ToArray();
            if (compareKhcsBeta && betaSharedUTurn is not null && sharedLane >= 0 &&
                approach.ProhibitRightOnRed && through == 0 && rightDemand > 0 &&
                groups.All(group => !group.Turns.HasFlag(SignalTurn.Through)) &&
                (directions is null || directions.All(direction => direction.Turn != SignalTurn.Through)))
            {
                // KHCS reports a nominal straight delay after the shared lane is reassigned to right turns.
                var green = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                var uniform = .5 * cycle * Math.Pow(1 - green / cycle, 2);
                var saturation = BaseSaturation(approach.Lanes[sharedLane].Width, approach.Grade);
                var idle = new CapacityRow(SignalTurn.Through, [], 0, 0, green, saturation, 0, 0);
                var factor = BetaProgression(input, approach, idle, 0, uniform);
                directions = [.. directions ?? [], new(SignalTurn.Through, 0, 0, uniform * factor,
                    approach.GreenArrival.HasValue ? factor : null)];
            }
            double? average = totalDemand > 0 ? (groups.Sum(g => g.Delay * g.Demand) + branchWeightedDelay +
                betaUTurnWeightedDelayAdjustment) / totalDemand : compareKhcsBeta ? 0 : null;
            var uTurnOnlyWithBay = betaSharedUTurn?.SharedUTurn is { BetaUnassignedUTurnCapacity: > 0 };
            var displayedLanes = betaAdjacentLeft ? BetaAdjacentSharedUTurnLaneAllocation(approach,
                uTurnOnlyWithBay || betaSharedUTurn?.SharedUTurn?.BetaSeparateUTurnGroup is not null ? 0 :
                    betaSharedUTurn?.LeftDemand ?? betaProtectedLeftAllocation, uTurnOnlyWithBay, laneAllocation, rightDemand) :
                (laneAllocation ?? manualExclusiveAllocation)?.Where(l => !l.Turns.HasFlag(SignalTurn.UTurn)).ToArray();
            if (manualSharedGreenRight.HasValue && adjacentLeft)
            {
                var sharedLeftDemand = approach.Left.Equivalent(approach.Phf) * sharedLeft;
                laneAllocation![0] = laneAllocation[0] with { Left = sharedLeftDemand };
                laneAllocation[1] = laneAllocation[1] with { Left = approach.Left.Equivalent(approach.Phf) - sharedLeftDemand };
                displayedLanes = laneAllocation.ToArray();
            }
            if (sharedAll)
            {
                var row = capacities.Single();
                var right = row.LeftDemand == 0 && through == 0 ? row.Demand : rightDemand;
                displayedLanes = [new(1, Lanes, through, right, row.Right?.Movements[^1].Demand ?? right, Left: row.LeftDemand)];
            }
            if (betaAdjacentLeft && !betaTailTakesGreenRight && capacities.FirstOrDefault(row => row.Turns == SignalTurn.Right &&
                row.Lanes.Length > 1 && row.Right is not null) is { Right: { } combinedRight } multipleRight)
            {
                // KHCS assigns green arrivals to the first lane and divides red arrivals across the exclusive lanes.
                var greenRight = combinedRight.Movements.Single(move => move.Name == "녹색 우회전").Demand;
                var redPerLane = (combinedRight.Movements.Sum(move => move.Demand) - greenRight) / multipleRight.Lanes.Length;
                displayedLanes = displayedLanes!.Select(lane => lane.Turns == SignalTurn.Right
                    ? lane with { Right = redPerLane + (lane.Lane == multipleRight.Lanes[0] ? greenRight : 0),
                        SharedGreenRight = lane.Lane == multipleRight.Lanes[0] ? greenRight : 0 }
                    : lane).ToArray();
            }
            if (nominalRightTailSaturation.HasValue)
            {
                var tailDemand = 0d;
                var rightSource = betaTailTakesGreenRight ? SignalTurn.Right : ThroughRight;
                if (capacities.SingleOrDefault(row => row.Turns == rightSource)?.Right is
                    { BetaDivertedGreenRightDemand: > 0 } overflow)
                {
                    tailDemand = overflow.BetaDivertedGreenRightDemand;
                    var sharedAllocationIndex = Array.FindIndex(displayedLanes!, lane => lane.Lane == sharedLane + 1);
                    displayedLanes![sharedAllocationIndex] = displayedLanes[sharedAllocationIndex] with
                    {
                        Right = rightDemand - tailDemand,
                        SharedGreenRight = overflow.Movements[^1].Demand - tailDemand,
                    };
                }
                displayedLanes = [.. displayedLanes!,
                    .. betaExclusiveRightNumbers.Select(number =>
                    {
                        var laneDemand = number == configuredApproach.Lanes.Count ? tailDemand : 0;
                        return new SignalLaneDemand(number, SignalTurn.Right, 0, laneDemand, laneDemand);
                    })];
            }
            if (betaSharedRightTail && !betaAdjacentLeft)
            {
                if (displayedLanes is null)
                {
                    var sharedLaneNumber = betaSharedRightLane + 1;
                    var rightMovements = groups.Single(group => group.Turns == SignalTurn.Right).RightTurn!.Movements;
                    var greenRight = rightMovements[^1].Demand;
                    var redPerLane = betaReassignedSharedRight
                        ? rightMovements.Take(rightMovements.Count - 1).Sum(move => move.Demand) / (betaExclusiveRightNumbers.Length + 1) : 0;
                    var throughSaturation = ExclusiveThroughSaturation(configuredApproach);
                    displayedLanes =
                    [
                        .. configuredApproach.Lanes.Select((lane, index) => (Lane: lane, Number: index + 1))
                            .Where(item => item.Lane.Turns == SignalTurn.Through)
                            .Select(item => new SignalLaneDemand(item.Number, SignalTurn.Through,
                                through * BaseSaturation(item.Lane.Width, approach.Grade) / throughSaturation, 0, null)),
                        new(sharedLaneNumber, SignalTurn.Right, 0, greenRight + redPerLane, greenRight),
                        .. betaExclusiveRightNumbers.Select(number => new SignalLaneDemand(number, SignalTurn.Right, 0, redPerLane, 0)),
                    ];
                }
                if (configuredApproach.Lanes[0].Turns == SignalTurn.Left)
                    displayedLanes = [new(1, SignalTurn.Left, 0, 0, null, Left: approach.Left.Equivalent(approach.Phf)), .. displayedLanes];
            }
            approaches.Add(new(approach.Direction, approach.Name, capacities.Sum(g => g.Volume) + branchVolume, totalDemand,
                betaAdjacentLeft ? upstreamCapacity : totalCapacity,
                average, average is double value ? Los(value) : null, groups,
                displayedLanes, directions, permissive)
                { BetaBranchSupply = (betaThroughOnly || multiLegSharedRight && (branchVolumes is not null || betaShowsIdleCommonBranch))
                    ? betaSupply : null,
                    UngroupedUTurnMovements = ungroupedUTurnMovements });
        }
        var total = approaches.Sum(a => a.Demand);
        var delayTotal = approaches.Sum(a => a.Delay.GetValueOrDefault() * a.Demand) / total;
        return new(approaches.Sum(a => a.Volume), cycle, delayTotal, Los(delayTotal), approaches);
    }

    private static CapacityRow SingleSharedGreenCapacity(SignalInput input, SignalApproach approach, bool compareKhcsBeta,
        bool arrowOnlySharedLeft)
    {
        // Tables 8-12, 8-13 and 8-16: all three movements use the same green on one lane.
        var left = approach.Left.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        var right = approach.Right.Equivalent(approach.Phf);
        var green = EffectiveGreen(input, approach.Direction, All, includeContinuingProtected: true);
        var betaRightOnly = compareKhcsBeta && left == 0 && through == 0 && right > 0;
        if (betaRightOnly)
            right = SignalRightTurn.BetaGreenOnlyDemand(input.Cycle, green, right, 0);
        var demand = left + through + right;
        var equivalentLoad = left * LeftEquivalent(approach, 1) + through + 1.2 * right;
        var lane = approach.Lanes[0];
        var saturation = BaseSaturation(lane.Width, approach.Grade);
        var volume = approach.Left.Total + approach.Through.Total + approach.Right.Total;
        if (!approach.ProhibitRightOnRed)
        {
            var times = SignalRightTurn.GetTimes(input, approach);
            var rightResult = SignalRightTurn.EvaluateShared(input.Cycle, times, through, right, saturation, 0,
                left: left, leftEquivalent: LeftEquivalent(approach, 1), arrowOnlySharedLeft: arrowOnlySharedLeft);
            var service = left + through > 0 ? times.Green : times.Early + times.Late + times.Green;
            return new(Lanes, [1], volume, demand, service, saturation, rightResult.Capacity,
                lane.Queue, rightResult, LeftDemand: left);
        }
        if (demand > 0) saturation *= demand / equivalentLoad;
        return new(Lanes, [1], volume, demand, green, saturation, saturation * green / input.Cycle, lane.Queue, LeftDemand: left,
            Uniform: betaRightOnly ? 4 : null);
    }

    private static bool SharedRightWithExclusiveTail(SignalApproach approach) =>
        CanBalanceSharedRightTail(approach) &&
        approach.UTurnTiming is { IncludesProtectedLeft: true } &&
        approach.Lanes is [{ Turns: UTurnLeft }, { Turns: SignalTurn.Left }, { Turns: SignalTurn.Through },
            { Turns: ThroughRight }, { Turns: SignalTurn.Right }];

    private static bool BetaRedRightTailWithoutUTurn(SignalApproach approach) =>
        !approach.ProhibitRightOnRed && !approach.PermissiveLeft && !approach.CombinedLeft &&
        CanBalanceSharedRightTail(approach) &&
        approach.Lanes is [{ Turns: SignalTurn.Through }, { Turns: ThroughRight }, { Turns: SignalTurn.Right }]
            or [{ Turns: SignalTurn.Left }, { Turns: SignalTurn.Through }, { Turns: ThroughRight }, { Turns: SignalTurn.Right }];

    private static bool CanBalanceSharedRightTail(SignalApproach approach) =>
        !approach.DedicatedRightSignal && approach.KhcsExclusiveRightStorage is null &&
        approach.RightTiming is null or { StorageMetres: 0 };

    private static bool GreenOnlySharedRightTail(SignalApproach approach)
    {
        if (!approach.ProhibitRightOnRed) return false;
        if (SharedRightWithExclusiveTail(approach)) return true;
        if (approach.PermissiveLeft || approach.CombinedLeft || !CanBalanceSharedRightTail(approach)) return false;
        var firstThrough = approach.Lanes.FirstOrDefault()?.Turns == SignalTurn.Left ? 1 : 0;
        if (approach.Lanes.Count < firstThrough + 3 || approach.Lanes[firstThrough].Turns != SignalTurn.Through) return false;
        var rightTail = approach.Lanes.Skip(firstThrough).SkipWhile(lane => lane.Turns == SignalTurn.Through).ToArray();
        return rightTail is [{ Turns: ThroughRight }, .., { Turns: SignalTurn.Right }] &&
            rightTail.Skip(1).All(lane => lane.Turns == SignalTurn.Right);
    }

    private static double ExclusiveThroughSaturation(SignalApproach approach) =>
        approach.Lanes.Where(lane => lane.Turns == SignalTurn.Through)
            .Sum(lane => BaseSaturation(lane.Width, approach.Grade));

    private static double ExclusiveRightSaturation(SignalApproach approach) =>
        approach.Lanes.Where(lane => lane.Turns == SignalTurn.Right)
            .Sum(lane => BaseSaturation(lane.Width, approach.Grade));

    private static (double Through, double Right) BalanceGreenOnlySharedRight(SignalApproach approach, double through, double right)
    {
        const double rightEquivalent = 1.2;
        var throughSaturation = ExclusiveThroughSaturation(approach);
        var sharedSaturation = BaseSaturation(approach.Lanes.Single(lane => lane.Turns == ThroughRight).Width, approach.Grade);
        var rightSaturation = ExclusiveRightSaturation(approach);
        var load = (through + rightEquivalent * right) / (throughSaturation + sharedSaturation + rightSaturation);
        var sharedThrough = through - load * throughSaturation;
        var sharedRight = right - load * rightSaturation / rightEquivalent;
        // Treat roundoff at the zero-flow boundary as zero before classifying the shared lane.
        if (sharedThrough <= 4 * (Math.BitIncrement(through) - through))
            return (0, right * sharedSaturation / (sharedSaturation + rightSaturation));
        if (sharedRight <= 4 * (Math.BitIncrement(right) - right))
            return (through * sharedSaturation / (throughSaturation + sharedSaturation), 0);
        return (sharedThrough, sharedRight);
    }

    private static SignalRightResult AddNominalRightTail(SignalRightResult result, double saturation, double cycle)
    {
        return result with
        {
            Movements = result.Movements.Select((move, index) =>
            {
                if (move.Turn != SignalTurn.Right) return move;
                // The unused exclusive lane adds capacity to both right-turn intervals without taking demand.
                var added = saturation / (index == result.Movements.Count - 1 ? 1.2 : 2) * move.EffectiveGreen / cycle;
                return move with { Capacity = move.Capacity + added,
                    KhcsDisplayedCapacity = (move.KhcsDisplayedCapacity ?? move.Capacity) + added };
            }).ToArray(),
        };
    }

    private static double Weighted(List<SignalLaneGroup> rows, Func<SignalLaneGroup, double> value)
    {
        var demand = rows.Sum(r => r.Demand);
        return demand > 0 ? rows.Sum(r => value(r) * r.Demand) / demand : value(rows[0]);
    }

    // For the analysis sheet: the left-turn through-equivalent factor E_L (표 8-6) the calculation uses for a lane.
    // Report values already calculated by the engine. A shared group without a directional uniform delay
    // cannot be split using demand ratios: its group delay is not a movement delay.
    public static SignalMovementDetails ReadMovementDetails(SignalApproachResult approach, SignalTurn turn)
    {
        var potential = turn == SignalTurn.Left ? approach.PermissiveLeft?.PotentialCapacity : null;
        var parts = new List<(double Demand, double Delay)>();
        foreach (var group in approach.Groups.Where(item => item.Turns.HasFlag(turn)))
        {
            var right = (group.RightTurn?.Movements ?? []).Where(item => item.Turn == turn).ToArray();
            var uTurns = (group.UTurnMovements ?? []).Where(item => item.Turn == turn).ToArray();
            if (right.Length > 0) parts.AddRange(right.Select(item => (item.Demand, item.UniformDelay)));
            else if (uTurns.Length > 0) parts.AddRange(uTurns.Select(item => (item.Demand, item.UniformDelay)));
            else if (group.Turns == turn) parts.Add((group.Demand, group.UniformDelay));
            else if (group.Demand > 0) return new(potential, null);
        }
        if (turn == SignalTurn.UTurn && parts.Count == 0)
            parts.AddRange((approach.UngroupedUTurnMovements ?? []).Where(item => item.Turn == turn)
                .Select(item => (item.Demand, item.UniformDelay)));
        var demand = parts.Sum(item => item.Demand);
        return new(potential, demand > 0 ? parts.Sum(item => item.Demand * item.Delay) / demand :
            parts.Count == 1 ? parts[0].Delay : null);
    }

    public static double LeftTurnEquivalent(SignalApproach approach, int laneIndex) => LeftEquivalent(approach, laneIndex);
    public static double SaturationWidthFactor(double width) => LaneWidthFactor(width);
    public static double SaturationGradeFactor(double grade) => GradeFactor(grade);
    public static double ThroughLaneBaseSaturation(double width, double grade) => BaseSaturation(width, grade);
    public static double RightTurnStorageVehicles(double metres) => SignalRightTurn.StorageVehicles(metres);

    private static double LeftEquivalent(SignalApproach approach, int laneIndex) =>
        approach.LeftRadius > 0 ? approach.LeftRadius switch { <= 13 => 1.11, <= 16 => 1.08, <= 19 => 1.05, _ => 1 }
            : (approach.OpposingLanes + laneIndex) switch { <= 2 => 1.11, 3 => 1.08, 4 => 1.05, _ => 1 };

    private static double LaneWidthFactor(double width) => Math.Min(1, 1 - .35 * (3 - width));

    // Table 8-4 gives a nonpositive width factor at or below 1/7 metre.
    private static bool ValidLaneWidth(double width) => double.IsFinite(width) && width > 1d / 7 && LaneWidthFactor(width) > 0;

    private static double GradeFactor(double grade) => Math.Min(1, 1 - .012 * grade);

    internal static double BaseSaturation(double width, double grade) =>
        2200 * LaneWidthFactor(width) * GradeFactor(grade);

    public static SignalTimingResult Optimize(SignalInput input) => Optimize(input, null);

    public static SignalTimingResult Optimize(SignalInput input, double? maxApproachIncrease) =>
        Optimize(input, maxApproachIncrease, null);

    public static SignalTimingResult Optimize(SignalInput input, double? maxApproachIncrease,
        IReadOnlyDictionary<SignalDirection, double>? individualLimits) => Optimize(input, maxApproachIncrease, individualLimits, null);

    public static SignalTimingResult Optimize(SignalInput input, double? maxApproachIncrease,
        IReadOnlyDictionary<SignalDirection, double>? individualLimits, double? requestedCycle)
    {
        var resolved = ResolveRightCrosswalks(SignalCrosswalk.ResolveAssignedGreens(input));
        var (original, approachLimits) = PrepareOptimization(resolved, maxApproachIncrease, individualLimits);
        var timing = OptimizePrepared(resolved, original, approachLimits, requestedCycle, default);
        return timing.RequestedCycleFound ? timing : timing with { Input = input };
    }

    public static IReadOnlyList<SignalCycleTrial> OptimizeRange(SignalInput input, decimal first, decimal last,
        decimal interval, double? maxApproachIncrease = null, IReadOnlyDictionary<SignalDirection, double>? individualLimits = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (interval <= 0 || first > last)
            throw new InvalidDataException("시작 주기는 끝 주기 이하여야 하며, 검색 간격은 0보다 커야 합니다.");
        ValidateRequestedCycle(input, (double)first);
        ValidateRequestedCycle(input, (double)last);
        var cycles = new List<decimal> { first };
        while (cycles[^1] < last)
        {
            if (cycles.Count == 120)
                throw new InvalidDataException("한 번에 120개 주기까지 검색할 수 있습니다. 범위를 줄이거나 간격을 늘려 주세요.");
            var current = cycles[^1];
            var next = last - current <= interval ? last : current + interval;
            if (next <= current)
                throw new InvalidDataException("검색 간격을 더 크게 입력하세요.");
            cycles.Add(next);
        }

        input = ResolveRightCrosswalks(SignalCrosswalk.ResolveAssignedGreens(input));
        var (original, approachLimits) = PrepareOptimization(input, maxApproachIncrease, individualLimits);
        return cycles.Select(cycle => new SignalCycleTrial(cycle,
            OptimizePrepared(input, original, approachLimits, (double)cycle, cancellationToken))).ToArray();
    }

    private static (SignalResult Original, double[]? ApproachLimits) PrepareOptimization(SignalInput input,
        double? maxApproachIncrease, IReadOnlyDictionary<SignalDirection, double>? individualLimits)
    {
        static bool ValidLimit(double limit) => double.IsFinite(limit) && limit >= 0;
        if ((maxApproachIncrease is double maximum && !ValidLimit(maximum)) ||
            (individualLimits is not null && individualLimits.Values.Any(limit => !ValidLimit(limit))))
            throw new InvalidDataException("접근로별 지체 증가 한도는 0 이상의 값으로 입력하세요.");
        var original = Calculate(input);
        if (individualLimits is not null && individualLimits.Keys.Any(d => original.Approaches.All(a => a.Direction != d)))
            throw new InvalidDataException("개별 한도를 설정한 접근로가 현재 분석에 없습니다.");
        if (input.Approaches.Any(a => a.GreenArrival.HasValue))
            throw new InvalidDataException("현재 녹색신호 도착률은 조사한 현시에 해당합니다. 현시 최적화는 도착률을 비워 둔 균일도착 조건에서 실행하세요.");
        if (input.Stages.Count < 2 || input.Stages.Any(s => s.MinimumGreen <= 0))
            throw new InvalidDataException("최적화하려면 2개 이상의 현시와 현시별 최소 녹색시간을 입력하세요.");
        // Evaluate preserves input approach order and uses the original plan as the fixed reference for every exchange.
        var hasLimits = maxApproachIncrease.HasValue || individualLimits is { Count: > 0 };
        var approachLimits = hasLimits ? original.Approaches.Select(a =>
        {
            double? cap = individualLimits is not null && individualLimits.TryGetValue(a.Direction, out var limit)
                ? limit : maxApproachIncrease;
            return a.Delay + cap ?? double.PositiveInfinity;
        }).ToArray() : null;
        return (original, approachLimits);
    }

    private static SignalTimingResult OptimizePrepared(SignalInput input, SignalResult original,
        double[]? approachLimits, double? requestedCycle, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var changeCycle = requestedCycle is double cycle &&
            (!double.IsFinite(cycle) || Math.Abs(cycle - input.Cycle) > 1e-8);
        var minimumGreen = OptimizationMinimumGreens(input);
        var validateCandidates = input.FiveLegGeometry is not null || HasSplitProtectedGreen(input) ||
            input.Approaches.Any(HasPedestrianTiming);
        var bestInput = input;
        var best = original;
        if (changeCycle)
        {
            try
            {
                bestInput = ResizeCycle(input, requestedCycle!.Value, minimumGreen);
                best = Calculate(bestInput);
            }
            catch (InvalidDataException error) when (validateCandidates)
            {
                var alternative = TryResizeValidCycle(input, original, requestedCycle!.Value, minimumGreen, cancellationToken);
                if (alternative is null)
                    return new(input, original, original) { RequestedCycleFound = false, UnavailableReason = error.Message };
                (bestInput, best) = alternative.Value;
            }
        }
        double ExcessDelay(SignalResult result)
        {
            if (approachLimits is null) return 0;
            var excess = 0d;
            for (var i = 0; i < approachLimits.Length; i++)
                if (result.Approaches[i].Delay is double delay && delay > approachLimits[i] + 1e-8)
                    excess += delay - approachLimits[i];
            return excess;
        }
        var bestExcess = ExcessDelay(best);
        // Fixed-cycle local search. Capacity and delay are recalculated for each feasible exchange.
        foreach (var step in new[] { 4d, 1d })
        {
            for (var pass = 0; pass < 35; pass++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var previous = bestInput;
                for (var from = 0; from < previous.Stages.Count; from++)
                {
                    if (previous.Stages[from].Green - step < minimumGreen[from] ||
                        previous.Stages[from].Green - step <= input.StartupLoss - input.Extension) continue;
                    for (var to = 0; to < previous.Stages.Count; to++)
                    {
                        if (from == to || previous.Stages[to].Green + step > 600) continue;
                        var stages = previous.Stages.ToArray();
                        stages[from] = stages[from] with { Green = stages[from].Green - step };
                        stages[to] = stages[to] with { Green = stages[to].Green + step };
                        SignalInput candidate;
                        SignalResult value;
                        try
                        {
                            candidate = WithOptimizationStages(input, stages);
                            value = validateCandidates ? Calculate(candidate) : Evaluate(candidate);
                        }
                        catch (InvalidDataException) when (validateCandidates) { continue; }
                        if (value.Delay is not double delay || double.IsNaN(delay)) continue;
                        var improvesDelay = delay < best.Delay - 1e-8;
                        if (bestExcess == 0 && !improvesDelay) continue;
                        var excess = ExcessDelay(value);
                        // When the resized seed violates a limit, prefer reducing the excess until a feasible plan is reached.
                        if (excess > bestExcess || (excess == bestExcess && !improvesDelay)) continue;
                        bestInput = candidate;
                        best = value;
                        bestExcess = excess;
                    }
                }
                if (ReferenceEquals(previous, bestInput)) break;
            }
        }
        if (changeCycle && bestExcess > 0) return new(input, original, original) { RequestedCycleFound = false };
        if (changeCycle) Validate(bestInput);
        return new(bestInput, original, best);
    }

    private static (SignalInput Input, SignalResult Result)? TryResizeValidCycle(SignalInput input, SignalResult original,
        double desired, double[] minimumGreen, CancellationToken cancellationToken) =>
        // A phase stopped by a pedestrian green gets a whole second when the plan allows it, not the last decimals of the search.
        TryResizeValidCycle(input, original, desired, minimumGreen, wholeSeconds: true, cancellationToken) ??
        TryResizeValidCycle(input, original, desired, minimumGreen, wholeSeconds: false, cancellationToken);

    private static (SignalInput Input, SignalResult Result)? TryResizeValidCycle(SignalInput input, SignalResult original,
        double desired, double[] minimumGreen, bool wholeSeconds, CancellationToken cancellationToken)
    {
        const double tolerance = 1e-8;
        var direction = Math.Sign(desired - input.Cycle);
        var current = input;
        var result = original;
        var indices = Enumerable.Range(0, input.Stages.Count).OrderByDescending(Room);
        foreach (var index in indices)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var remaining = Math.Abs(desired - current.Cycle);
            if (remaining <= tolerance) break;
            var limit = Math.Min(remaining, Room(index));
            if (limit <= tolerance) continue;
            var start = current;
            // Keep every accepted exchange feasible. Find the largest valid adjustment at this phase
            // if assigning the whole remaining difference to it would introduce a conflict.
            if (TryMove(limit)) continue;
            var low = 0d;
            var high = limit;
            while (high - low > tolerance)
            {
                var size = (low + high) / 2;
                if (TryMove(size)) low = size;
                else high = size;
            }
            if (wholeSeconds)
            {
                var whole = Math.Floor(low + 1e-6);
                if (!TryMove(whole) && (whole < 1 || !TryMove(whole - 1))) return null;
            }

            bool TryMove(double size)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var stages = start.Stages.ToArray();
                stages[index] = stages[index] with { Green = stages[index].Green + direction * size };
                try
                {
                    var trial = WithOptimizationStages(input, stages);
                    result = Calculate(trial);
                    current = trial;
                    return true;
                }
                catch (InvalidDataException) { return false; }
            }
        }
        return Math.Abs(desired - current.Cycle) <= tolerance ? (current, result) : null;

        double Room(int index) => direction > 0 ? 600 - input.Stages[index].Green : input.Stages[index].Green - minimumGreen[index];
    }

    // Pedestrian green of a right-turn crossing after the phases change. While only times change it keeps its
    // offset from the start of the phase it began in (user decision 2026-12-27). When phases are added, removed or
    // reordered, or it would no longer fit in the red, it keeps its offset from the end of the approach's through
    // green (green + yellow + all-red of the last through phase; user request 2026-11-30), shortened to that end
    // when it would not fit before the next through green. Null when the approach has no through green in one of
    // the plans or green for the whole cycle (nothing to move).
    public static double? MovePedestrianGreen(IReadOnlyList<SignalStage> before, IReadOnlyList<SignalStage> after,
        SignalDirection direction, double start, double duration)
    {
        static (double End, double NextStart, double Cycle)? ThroughRed(IReadOnlyList<SignalStage> stages, SignalDirection direction)
        {
            var count = stages.Count;
            bool Through(int i) => stages[i].For(direction).HasFlag(SignalTurn.Through);
            if (count == 0 || Enumerable.Range(0, count).All(Through) || !Enumerable.Range(0, count).Any(Through)) return null;
            var times = new double[count + 1];
            for (var i = 0; i < count; i++) times[i + 1] = times[i] + stages[i].Green + stages[i].Yellow + stages[i].AllRed;
            var cycle = times[count];
            var first = Enumerable.Range(0, count).First(i => Through(i) && !Through((i + count - 1) % count));
            var last = first;
            while (Through((last + 1) % count)) last = (last + 1) % count;
            var next = Enumerable.Range(1, count).Select(k => (last + k) % count).First(Through);
            var end = times[last + 1] % cycle;
            var nextStart = times[next] < end ? times[next] + cycle : times[next];
            return (end, nextStart, cycle);
        }
        if (!double.IsFinite(start) || !double.IsFinite(duration) || duration <= 0 ||
            ThroughRed(before, direction) is not { } old || ThroughRed(after, direction) is not { } now) return null;
        if (before.Count == after.Count && Enumerable.Range(0, before.Count).All(i =>
                before[i].For(direction).HasFlag(SignalTurn.Through) == after[i].For(direction).HasFlag(SignalTurn.Through)))
        {
            double from = 0, to = 0;
            for (var i = 0; i < before.Count; i++)
            {
                var length = before[i].Green + before[i].Yellow + before[i].AllRed;
                var changed = after[i].Green + after[i].Yellow + after[i].AllRed;
                var inside = Math.Max(0, start - from);
                if (start < from + length - 1e-6)
                {
                    var next = (to + Math.Min(inside, changed)) % now.Cycle;
                    var wait = ((next - now.End) % now.Cycle + now.Cycle) % now.Cycle;
                    if (now.Cycle - wait < 1e-6) wait = 0;
                    if (wait + duration <= now.NextStart - now.End + 1e-6) return next;
                    break;
                }
                from += length;
                to += changed;
            }
        }
        var offset = ((start - old.End) % old.Cycle + old.Cycle) % old.Cycle;
        if (offset + duration > now.NextStart - now.End) offset = 0;
        return (now.End + offset) % now.Cycle;
    }

    private static bool HasPedestrianTiming(SignalApproach approach) =>
        approach.RightTiming is { NoPedestrianConflict: false } || approach.UTurnTiming is not null ||
        approach.SurveyedCrosswalkTiming is not null;

    private static SignalInput WithOptimizationStages(SignalInput input, IReadOnlyList<SignalStage> stages)
    {
        var candidate = input with { Stages = stages };
        if (!input.Approaches.Any(HasPedestrianTiming)) return candidate;

        var originalParts = SignalPartBoundaries(input.Stages);
        var candidateParts = SignalPartBoundaries(stages);
        return candidate with { Approaches = input.Approaches.Select(RetimeCrosswalk).ToArray() };

        SignalApproach RetimeCrosswalk(SignalApproach approach)
        {
            if (!HasPedestrianTiming(approach)) return approach;
            var right = approach.RightTiming;
            var uTurn = approach.UTurnTiming;
            var surveyed = approach.SurveyedCrosswalkTiming;
            var phaseTiming = SignalCrosswalk.AssignedGreen(candidate, approach);
            if (phaseTiming is null && input.AutomaticPedestrianGreen && surveyed is null && approach.CrosswalkMetres > 0 &&
                approach.CrosswalkSignalized != false && !approach.PedestrianPhasesUnassigned)
            {
                var estimate = SignalCrosswalk.EstimatedGreen(candidate, approach);
                if (estimate is { } window) phaseTiming = new(window.Start, window.Duration);
            }
            return approach with
            {
                RightTiming = right is null || right.NoPedestrianConflict ? right : right with
                {
                    PedestrianGreenStart = phaseTiming?.Start ?? RetimeStart(right.PedestrianGreenStart, right.PedestrianGreenDuration),
                    PedestrianGreenDuration = phaseTiming?.Duration ?? right.PedestrianGreenDuration,
                },
                UTurnTiming = uTurn is null ? null : uTurn with
                {
                    PedestrianGreenStart = phaseTiming?.Start ?? RetimeStart(uTurn.PedestrianGreenStart, uTurn.PedestrianGreenDuration),
                    PedestrianGreenDuration = phaseTiming?.Duration ?? uTurn.PedestrianGreenDuration,
                },
                SurveyedCrosswalkTiming = surveyed is null ? null : surveyed with
                    { Start = RetimeStart(surveyed.Start, surveyed.Duration) },
            };

            double RetimeStart(double originalStart, double duration)
            {
                var startPart = Array.FindLastIndex(originalParts, time => time <= originalStart);
                if (startPart < 0 || startPart >= stages.Count * 3 || duration <= 0 || duration > candidateParts[^1])
                    throw CrossingError();
                var start = candidateParts[startPart] + (originalStart - originalParts[startPart]);
                if (start >= candidateParts[startPart + 1] || Enumerable.Range(0, originalParts.Length - 1).Any(part =>
                    Occupies(originalParts, part, originalStart, duration) != Occupies(candidateParts, part, start, duration)))
                    throw CrossingError();
                return start;
            }

            static bool Occupies(double[] boundaries, int part, double start, double duration)
            {
                const double tolerance = 1e-8;
                var first = boundaries[part];
                var last = boundaries[part + 1];
                var cycle = boundaries[^1];
                return Overlap(start, start + duration) || Overlap(start - cycle, start - cycle + duration);

                bool Overlap(double from, double to) => Math.Min(last, to) - Math.Max(first, from) > tolerance;
            }

            InvalidDataException CrossingError() =>
                new($"{DirectionName(approach.Direction)} 보행녹색의 지속시간과 함께 운영되는 현시 구간을 유지할 수 없습니다.");
        }

        static double[] SignalPartBoundaries(IReadOnlyList<SignalStage> stages)
        {
            var boundaries = new double[stages.Count * 3 + 1];
            for (var phase = 0; phase < stages.Count; phase++)
            {
                var stage = stages[phase];
                var greenStart = phase * 3;
                boundaries[greenStart + 1] = boundaries[greenStart] + stage.Green;
                boundaries[greenStart + 2] = boundaries[greenStart + 1] + stage.Yellow;
                boundaries[greenStart + 3] = boundaries[greenStart + 2] + stage.AllRed;
            }
            return boundaries;
        }
    }

    private static double[] OptimizationMinimumGreens(SignalInput input)
    {
        return input.Stages.Select((stage, index) =>
        {
            var minimum = Math.Max(.1, Math.Max(stage.MinimumGreen, input.StartupLoss - input.Extension + 1e-6));
            if (input.FiveLegGeometry is { } geometry)
            {
                var end = stage.BranchWindows(true).Concat(stage.BranchWindows(false))
                    .Concat(stage.ConcurrentLeftWindows ?? []).Concat(stage.ConcurrentRightWindows ?? [])
                    .Concat(geometry.Phases[index].AdditionalBranchWindows())
                    .Select(window => window.Start + window.Green).DefaultIfEmpty(0).Max();
                minimum = Math.Max(minimum, end);
            }
            return Math.Min(stage.Green, minimum);
        }).ToArray();
    }

    public static (double Minimum, double Maximum) OptimizationCycleBounds(SignalInput input)
    {
        var clearance = input.Stages.Sum(stage => stage.Yellow + stage.AllRed);
        return (clearance + OptimizationMinimumGreens(input).Sum(),
            clearance + input.Stages.Count * 600d);
    }

    private static double ValidateRequestedCycle(SignalInput input, double requestedCycle)
    {
        var (lowerCycle, upperCycle) = OptimizationCycleBounds(input);
        if (!double.IsFinite(requestedCycle) || requestedCycle < lowerCycle - 1e-8 || requestedCycle > upperCycle + 1e-8)
            throw new InvalidDataException($"검토 주기는 최소 녹색·황색·전적색을 반영해 {lowerCycle:0.######}~{upperCycle:0.######}초로 입력하세요.");
        return Math.Clamp(requestedCycle, lowerCycle, upperCycle);
    }

    private static SignalInput ResizeCycle(SignalInput input, double requestedCycle, double[] lower)
    {
        var desired = ValidateRequestedCycle(input, requestedCycle);
        var difference = desired - input.Cycle;
        if (Math.Abs(difference) < 1e-8) return input;
        var rooms = input.Stages.Select((stage, i) => difference > 0 ? 600 - stage.Green : stage.Green - lower[i]).ToArray();
        var totalRoom = rooms.Sum();
        var greens = input.Stages.Select((stage, i) => Math.Clamp(stage.Green + difference * rooms[i] / totalRoom, lower[i], 600)).ToArray();
        WholeSeconds(greens, lower);
        return WithOptimizationStages(input, input.Stages.Select((stage, i) => stage with { Green = greens[i] }).ToArray());
    }

    // Signal controllers take whole seconds. The shares keep their total; the seconds left over go to the largest fractions,
    // and only a total that is not whole leaves a fraction, on the longest green.
    private static void WholeSeconds(double[] greens, double[] lower)
    {
        var whole = greens.Select((green, i) => Math.Max(Math.Floor(green + 1e-9), Math.Ceiling(lower[i] - 1e-9))).ToArray();
        var left = greens.Sum() - whole.Sum();
        if (left < -1e-9) return;
        foreach (var index in Enumerable.Range(0, greens.Length).OrderByDescending(i => greens[i] - whole[i]).ToArray())
        {
            if (left < 1 - 1e-9) break;
            whole[index]++;
            left--;
        }
        left = Math.Round(left, 6);
        if (left >= 1 || whole.Any(green => green > 599)) return;
        whole[Array.IndexOf(whole, whole.Max())] += left;
        whole.CopyTo(greens, 0);
    }

    public static string Los(double delay) => ResultNumber.Judgment(delay) switch
    {
        <= 15 => "A", <= 30 => "B", <= 50 => "C", <= 70 => "D", <= 100 => "E", <= 220 => "F", _ => "FF",
    };
    public static string TurnName(SignalTurn turns) => turns switch
    {
        UTurnLeft => "유·좌", SignalTurn.UTurn | SignalTurn.Through => "유·직",
        SignalTurn.UTurn => "유", SignalTurn.Left => "좌", SignalTurn.Through => "직", SignalTurn.Right => "우", All => "좌·직", ThroughRight => "직·우", (SignalTurn.Left | SignalTurn.Right) => "좌·우", Lanes => "좌·직·우", _ => "—",
    };
    public static string DirectionName(SignalDirection direction) => direction switch
    {
        SignalDirection.Northbound => "북향", SignalDirection.Southbound => "남향",
        SignalDirection.Eastbound => "동향", SignalDirection.Westbound => "서향", _ => "접근로",
    };
}

public static class SignalExamples
{
    // Worked-example approach excerpts isolate calculations that do not depend on RTOR.
    public static SignalInput ManualApproach(bool shared)
    {
        var direction = shared ? SignalDirection.Southbound : SignalDirection.Eastbound;
        SignalStage Stage(double green, double yellow, SignalTurn turns) => new()
        {
            Green = green, Yellow = yellow, Permissions = turns == 0 ? [] : [new(direction, turns)],
        };
        SignalStage[] stages = shared
            ? [Stage(22, 3, SignalTurn.Left | SignalTurn.Through), Stage(72, 3, 0)]
            : [Stage(17, 3, SignalTurn.Left), Stage(27, 3, SignalTurn.Through), Stage(47, 3, 0)];
        return new()
        {
            Name = shared ? "편람 예제 1 · 남향 좌·직 공용차로 발췌" : "편람 예제 1 · 동향 보호좌회전·직진 발췌",
            Approaches = [new()
            {
                Direction = direction, Left = new(150, 25), Through = new(250, 50),
                Lanes = shared ? [new(SignalTurn.Left | SignalTurn.Through)] : [new(SignalTurn.Left), new(SignalTurn.Through)],
                UpstreamSaturation = shared ? 789d / 1503 : 789d / 2003.4,
            }],
            Stages = stages,
        };
    }

    public static SignalInput Coordinated()
    {
        var east = ManualApproach(false);
        var west = east.Approaches.Single() with { Direction = SignalDirection.Westbound, GreenArrival = .40 };
        return east with
        {
            Name = "편람 예제 1 · 동향·서향 연동 보정 비교",
            Approaches = [east.Approaches.Single(), west],
            Stages = east.Stages.Select(stage => stage with
            {
                Permissions = stage.Permissions.SelectMany(p => new[] { p, p with { Direction = west.Direction } }).ToArray(),
            }).ToArray(),
        };
    }

    public static SignalInput ExclusiveRight()
    {
        var example = Coordinated();
        return example with
        {
            Name = "편람 예제 1 · 동향·서향 우회전 전용차로",
            Approaches = example.Approaches.Select(a => a with
            {
                Lanes = [.. a.Lanes, new(SignalTurn.Right)],
                Right = new(200, 30),
                RightTiming = new(a.Direction == SignalDirection.Eastbound ? 75 : 50, 20),
                UpstreamSaturation = null,
            }).ToArray(),
        };
    }

    public static SignalInput SharedRight()
    {
        const SignalDirection approach = SignalDirection.Northbound;
        return new()
        {
            Name = "편람 예제 1 · 북향 직·우 공용차로",
            Approaches =
            [
                new()
                {
                    Direction = approach, Left = new(150, 25), Through = new(250, 50), Right = new(200, 30),
                    RightTiming = new(20, 20),
                    Lanes = [new(SignalTurn.Left), new(SignalTurn.Through | SignalTurn.Right, Queue: 12)],
                },
            ],
            Stages =
            [
                new() { Green = 17 }, new() { Green = 27 },
                new() { Green = 22, Permissions = [new(approach, SignalTurn.Left | SignalTurn.Through)] },
                new() { Green = 22 },
            ],
        };
    }

    public static SignalInput ManualCombinedLeft(bool full = false)
    {
        var example = ExclusiveRight();
        var eastWest = example with
        {
            Name = "편람 예제 2 · 동향·서향 보호·비보호 좌회전",
            Approaches = example.Approaches.Select(a => a with
            {
                Left = new(200, 50), Through = new(200, 50), Right = new(200, 50), GreenArrival = null,
                CombinedLeft = a.Direction == SignalDirection.Westbound,
            }).ToArray(),
            Stages = example.Stages.Select((stage, i) => i == 1 ? stage with
            {
                Permissions = stage.Permissions.Select(p => p.Direction == SignalDirection.Westbound
                    ? p with { Turns = p.Turns | SignalTurn.Left } : p).ToArray(),
            } : stage).ToArray(),
        };
        if (!full) return eastWest;
        var layout = new SignalLane[] { new(SignalTurn.Left), new(SignalTurn.Left | SignalTurn.Through),
            new(SignalTurn.Through), new(SignalTurn.Right) };
        var north = new SignalApproach
        {
            Direction = SignalDirection.Northbound, OpposingLanes = 3, Lanes = layout,
            Left = new(180, 30), Through = new(500, 110), Right = new(250, 60), RightTiming = new(20, 20),
        };
        var south = north with
        {
            Direction = SignalDirection.Southbound, Left = new(280, 50), Through = new(400, 90),
        };
        var both = SignalTurn.Left | SignalTurn.Through;
        return eastWest with
        {
            Name = "편람 예제 2 · 네갈래 교차로 · 서향 보호·비보호 겸용",
            Approaches = [.. eastWest.Approaches, north, south],
            Stages = [eastWest.Stages[0], eastWest.Stages[1],
                new() { Green = 22, Permissions = [new(north.Direction, both)] },
                new() { Green = 22, Permissions = [new(south.Direction, both)] }],
        };
    }

    public static SignalInput SharedUTurn()
    {
        var example = ManualApproach(false);
        var approach = example.Approaches.Single();
        return example with
        {
            Name = "유·좌 공용차로 · 보호 좌회전 녹색 유턴",
            Approaches = [approach with { UTurn = new(60, 10),
                Lanes = [new(SignalTurn.Left | SignalTurn.UTurn), new(SignalTurn.Through)], UpstreamSaturation = null }],
        };
    }

    public static SignalInput ExclusiveUTurn()
    {
        var example = SharedUTurn();
        return example with
        {
            Name = "유턴 전용차로 · 보호 좌회전 녹색 유턴",
            Approaches = [example.Approaches.Single() with
                { Lanes = [new(SignalTurn.UTurn), new(SignalTurn.Left), new(SignalTurn.Through)] }],
        };
    }

    public static SignalInput PedestrianUTurn()
    {
        var example = ExclusiveUTurn();
        return example with
        {
            Name = "유턴 전용차로 · 보행녹색과 보호 좌회전",
            Approaches = [example.Approaches.Single() with { UTurnTiming = new(50, 25) }],
        };
    }

    public static SignalInput SharedPedestrianUTurn()
    {
        var example = SharedUTurn();
        return example with
        {
            Name = "유·좌 공용차로 · 보행녹색 유턴과 대기행렬",
            Approaches = [example.Approaches.Single() with { UTurnTiming = new(50, 25, ZoneMetres: 14) }],
        };
    }

    public static SignalInput AuxiliaryUTurnLane()
    {
        var example = SharedPedestrianUTurn();
        var approach = example.Approaches.Single();
        return example with
        {
            Name = "유턴 부가차로 · 보행녹색과 보호 좌회전",
            Approaches = [approach with { UTurnTiming = approach.UTurnTiming! with { AuxiliaryMetres = 21 } }],
        };
    }

    public static SignalInput DedicatedUTurn()
    {
        var east = new SignalApproach { Direction = SignalDirection.Eastbound, DedicatedUTurnSignal = true,
            UTurn = new(60, 10), Through = new(250, 50), Lanes = [new(SignalTurn.UTurn), new(SignalTurn.Through)] };
        var west = new SignalApproach { Direction = SignalDirection.Westbound, Through = new(200, 10), Lanes = [new(SignalTurn.Through)] };
        var north = new SignalApproach { Direction = SignalDirection.Northbound, Left = new(90, 5), Lanes = [new(SignalTurn.Left)] };
        return new()
        {
            Name = "세갈래 교차로 · 유턴 전용신호",
            Approaches = [east, west, north],
            Stages =
            [
                new() { Green = 17, MinimumGreen = 10, Permissions = [new(east.Direction, SignalTurn.UTurn)] },
                new() { Green = 42, MinimumGreen = 25, Permissions = [new(east.Direction, SignalTurn.Through), new(west.Direction, SignalTurn.Through)] },
                new() { Green = 32, MinimumGreen = 15, Permissions = [new(north.Direction, SignalTurn.Left)] },
            ],
        };
    }

    public static SignalInput DedicatedUTurnWithThrough()
    {
        var example = DedicatedUTurn();
        var first = example.Stages[0];
        return example with
        {
            Name = "세갈래 교차로 · 전용신호 유턴과 같은 접근로 직진",
            Stages = [first with { Permissions = [new(SignalDirection.Eastbound, SignalTurn.UTurn | SignalTurn.Through)] },
                .. example.Stages.Skip(1)],
        };
    }

    public static SignalInput LaggingCombinedLeft(int left = 140)
    {
        var reference = ManualCombinedLeft();
        return reference with
        {
            Name = left == 140 ? "후행 보호·비보호 겸용 좌회전 · 부록 D 검증" : "후행 보호·비보호 겸용 좌회전 · 비보호 용량 초과",
            Approaches = reference.Approaches.Select(a => a with
            {
                Lanes = a.Lanes.Where(l => l.Turns != SignalTurn.Right).ToArray(), Right = new(), RightTiming = null,
                Left = a.CombinedLeft ? new(left) : a.Left,
            }).ToArray(),
            Stages = [reference.Stages[1], reference.Stages[0], reference.Stages[2]],
        };
    }

    public static SignalInput PermissiveLeft(int opposingThrough = 200)
    {
        const SignalDirection west = SignalDirection.Westbound;
        const SignalDirection east = SignalDirection.Eastbound;
        return new()
        {
            Name = opposingThrough == 200 ? "비보호 좌회전 · 대향 직진 교통류 검증" : "비보호 좌회전 · 대향 대기행렬 미해소",
            Approaches = [
                new() { Direction = west, PermissiveLeft = true, Left = new(140), Through = new(200, 50),
                    Lanes = [new(SignalTurn.Left), new(SignalTurn.Through)] },
                new() { Direction = east, Through = new(opposingThrough, 50), Lanes = [new(SignalTurn.Through)] },
            ],
            Stages = [
                new() { Green = 27, Permissions = [new(west, SignalTurn.Left | SignalTurn.Through), new(east, SignalTurn.Through)] },
                new() { Green = 67 },
            ],
        };
    }

    public static SignalInput DedicatedRight()
    {
        const SignalDirection direction = SignalDirection.Northbound;
        return new()
        {
            Name = "우회전 전용신호 · 독립 녹색 현시 검증",
            Approaches = [new()
            {
                Direction = direction, Through = new(450), Right = new(180), DedicatedRightSignal = true,
                Lanes = [new(SignalTurn.Through), new(SignalTurn.Right)],
            }],
            Stages = [
                new() { Green = 35, MinimumGreen = 20, Permissions = [new(direction, SignalTurn.Through)] },
                new() { Green = 20, MinimumGreen = 10, Permissions = [new(direction, SignalTurn.Right)] },
                new() { Green = 36, MinimumGreen = 25 },
            ],
        };
    }

    public static SignalInput SharedRightStorage(int subcondition = 1)
    {
        var input = SharedRight();
        var (through, right) = subcondition switch
        {
            1 => (90, 200), 2 => (110, 770), 3 => (120, 1200),
            _ => throw new ArgumentOutOfRangeException(nameof(subcondition)),
        };
        return input with
        {
            Name = $"직·우 공용차로 · 도류화 대기공간 7 m · 조건 3-{subcondition}",
            Approaches = [input.Approaches.Single() with
            {
                Through = new(through), Right = new(right, 30), RightTiming = new(20, 20, 7),
                Lanes = [new(SignalTurn.Left), new(SignalTurn.Through | SignalTurn.Right)],
            }],
        };
    }

    public static SignalInput ManualMixedLanes(bool improved = true)
    {
        const SignalDirection direction = SignalDirection.Northbound;
        return new()
        {
            Name = $"편람 예제 3 · 북향 {(improved ? "개선안" : "기존안")} · 좌·직·우 차로 배분",
            Approaches = [new()
            {
                Direction = direction, OpposingLanes = 3, Left = new(306, 51), Through = new(750, 165), Right = new(250, 60),
                RightTiming = new(70, 20, improved ? 35 : 0),
                Lanes = [new(SignalTurn.Left), new(SignalTurn.Left | SignalTurn.Through),
                    new(SignalTurn.Through), new(improved ? SignalTurn.Through | SignalTurn.Right : SignalTurn.Right)],
            }],
            Stages = [new() { Green = 22, Permissions = [new(direction, SignalTurn.Left | SignalTurn.Through)] },
                new() { Green = 72 }],
        };
    }

    public static SignalInput LaneAllocation(double storageMetres = 7, int right = 300)
    {
        const SignalDirection direction = SignalDirection.Northbound;
        return new()
        {
            Name = $"편람 표 8-25·8-26 · 직·우 차로 배분 · 대기공간 {storageMetres} m · 우회전 {right}대/시",
            Approaches = [new()
            {
                Direction = direction, Left = new(300), Through = new(1000), Right = new(right),
                RightTiming = new(50, 20, storageMetres),
                Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right)],
            }],
            Stages = [new() { Green = 35, Yellow = 0, Permissions = [new(direction, SignalTurn.Left | SignalTurn.Through)] },
                new() { Green = 85, Yellow = 0 }],
        };
    }

    // 편람 예제 3 as a whole intersection: Example 2 with the northbound approach of the 장래 수요, existing or
    // with the 35 m right-turn bay. The northbound pedestrian green keeps the start of Example 2.
    public static SignalInput ManualExample3(bool improved)
    {
        var example2 = ManualCombinedLeft(true);
        var north = ManualMixedLanes(improved).Approaches.Single();
        return example2 with
        {
            Name = improved ? "편람 예제 3 · 개선안 (북향 우회전 부가차로 35m)" : "편람 예제 3 · 기존안 (북향 수요 증가)",
            Approaches = example2.Approaches.Select(approach => approach.Direction == north.Direction
                ? north with { RightTiming = north.RightTiming! with { PedestrianGreenStart = approach.RightTiming!.PedestrianGreenStart } }
                : approach).ToArray(),
        };
    }

    public static SignalInput ManualIntersection()
    {
        var eastWest = ExclusiveRight();
        var north = SharedRight().Approaches.Single();
        var south = ManualApproach(true).Approaches.Single() with
        {
            Lanes = [new(SignalTurn.Left | SignalTurn.Through), new(SignalTurn.Right)],
            Right = new(200, 30),
            RightTiming = new(20, 20),
            UpstreamSaturation = null,
        };
        var simultaneous = SignalTurn.Left | SignalTurn.Through;
        return eastWest with
        {
            Name = "편람 예제 1 · 네갈래 신호교차로",
            Approaches = [.. eastWest.Approaches, north, south],
            Stages =
            [
                eastWest.Stages[0], eastWest.Stages[1],
                new() { Green = 22, Permissions = [new(north.Direction, simultaneous)] },
                new() { Green = 22, Permissions = [new(south.Direction, simultaneous)] },
            ],
        };
    }

    // New analysis: an empty four-leg intersection, every approach with a left-turn, a through and a
    // through-right lane, and one phase per approach (방향별 분리신호, 녹색 30초·황색 3초). Volumes are left at zero.
    // Right turns on red (표 8-40) need a pedestrian green on the approach's red: it starts with the next phase
    // and lasts 15 seconds, so a new analysis runs once volumes are entered (the user checks these values).
    // lanes: false is the program's new analysis (user decision 2026-12-01): four legs without lanes, added on the plan.
    public static SignalInput FourLegBlank(bool lanes = true)
    {
        SignalDirection[] order = [SignalDirection.Eastbound, SignalDirection.Westbound, SignalDirection.Southbound, SignalDirection.Northbound];
        const double phase = 30 + 3;
        SignalApproach Approach(SignalDirection direction, int index) => new()
        {
            Direction = direction,
            Lanes = lanes ? [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right)] : [],
            RightTiming = new((index + 1) % order.Length * phase, 15),
        };
        var approaches = order.Select(Approach).ToArray();
        return new()
        {
            Name = "",
            Approaches = approaches,
            Stages = approaches.Select(approach => new SignalStage
            {
                MinimumGreen = 12, Permissions = [new(approach.Direction, SignalTurn.Left | SignalTurn.Through)],
            }).ToArray(),
        };
    }

    public static SignalInput Protected(bool asExample = true)
    {
        var first = new SignalApproach { Direction = SignalDirection.Eastbound, Lanes = [new(SignalTurn.Through)],
            Through = new(asExample ? 670 : 0, asExample ? 45 : 0) };
        var second = new SignalApproach { Direction = SignalDirection.Northbound, Lanes = [new(SignalTurn.Left | SignalTurn.Through)],
            Left = new(asExample ? 90 : 0), Through = new(asExample ? 160 : 0) };
        return new()
        {
            Name = asExample ? "보호신호 교차로 · 두 현시 검토" : "",
            Approaches = [first, second],
            Stages =
            [
                new() { MinimumGreen = 12, Permissions = [new(first.Direction, SignalTurn.Through)] },
                new() { MinimumGreen = 12, Permissions = [new(second.Direction, SignalTurn.Left | SignalTurn.Through)] },
            ],
        };
    }
}
