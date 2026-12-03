using System.Globalization;
using System.Numerics;

namespace Khcm.Edition2026;

public sealed record SignalFileLeg(int Id, int Clock, SignalDirection Direction)
{
    public bool HasEntry { get; init; } = true;
    public bool HasExit { get; init; } = true;
    public SignalTurn KhcsFilteredExitTurns { get; init; }
}
public sealed record SignalFileMovement(int From, int To, string Kind, bool Active, double Cars, double Heavy);
[Flags]
public enum SignalThroughRoutes { None = 0, Main = 1, Left = 2, Right = 4 }

public sealed record SignalFileBranch(int From, int Lane, bool Left, bool Right, bool Main = false)
{
    internal SignalThroughRoutes Routes => (Left ? SignalThroughRoutes.Left : SignalThroughRoutes.None) |
        (Right ? SignalThroughRoutes.Right : SignalThroughRoutes.None) |
        (Main ? SignalThroughRoutes.Main : SignalThroughRoutes.None);
}
public sealed record SignalBranchPhasePermission(int From, SignalThroughRoutes Routes)
{
    public IReadOnlyList<SignalBranchWindow>? LeftWindows { get; init; }
    public IReadOnlyList<SignalBranchWindow>? RightWindows { get; init; }
}
public sealed record SignalFilePhase(int Number, int From, bool LeftBranch, bool RightBranch,
    SignalThroughRoutes BranchOnly = SignalThroughRoutes.None, SignalBranchPhasePermission? ConcurrentBranch = null)
{
    public bool RightOnly { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ExplicitProtected { get; init; }
    public SignalThroughRoutes KhcsFilteredBranchSummary { get; init; }
    public SignalThroughRoutes KhcsUnservedMainBranches { get; init; }
    internal bool IsMain => BranchOnly == SignalThroughRoutes.None && !RightOnly;
    public IReadOnlyList<SignalBranchPhasePermission>? AdditionalConcurrentBranches { get; init; }

    internal IEnumerable<SignalBranchWindow> AdditionalBranchWindows() => (AdditionalConcurrentBranches ?? [])
        .SelectMany(branch => (branch.LeftWindows ?? []).Concat(branch.RightWindows ?? []));

    internal IEnumerable<SignalBranchPhasePermission> ConcurrentBranches()
    {
        if (ConcurrentBranch is { } first) yield return first;
        if (AdditionalConcurrentBranches is not null)
            foreach (var branch in AdditionalConcurrentBranches) yield return branch;
    }
}

public sealed partial record SignalFiveLegGeometry(IReadOnlyList<SignalFileLeg> Legs, IReadOnlyList<SignalFileMovement> Movements,
    IReadOnlyList<SignalFileBranch> Branches, IReadOnlyList<SignalFilePhase> Phases)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasExplicitProtectedPlan => Phases.Any(phase => phase.ExplicitProtected);
    public double? KhcsDefaultStartupLossMarker { get; init; }
    public double? KhcsDefaultExtensionMarker { get; init; }

    internal sealed record BranchInterval(double Start, double End)
    {
        internal double Length => End - Start;
    }

    internal static readonly (SignalThroughRoutes Route, string Code)[] ThroughMovements =
        [(SignalThroughRoutes.Main, "THOG"), (SignalThroughRoutes.Left, "THLOG"), (SignalThroughRoutes.Right, "THROG")];

    internal static SignalVolume ThroughDemand(SignalApproach approach, SignalThroughRoutes route) => route switch
    {
        SignalThroughRoutes.Left => approach.BranchDemand?.Left ?? new(),
        SignalThroughRoutes.Right => approach.BranchDemand?.Right ?? new(),
        _ => approach.Through,
    };

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool IncludeCommonRecordedBranches { get; init; }

    // A legacy file can keep TL/TR outside the aggregate T count. Pool those flows only
    // when they are additional arrivals on exactly the same lanes and signal window.
    internal SignalInput ApplyCommonRecordedBranches(SignalInput input)
    {
        if (!IncludeCommonRecordedBranches || HasExplicitProtectedPlan) return input;
        return input with { Approaches = input.Approaches.Select(IncludeBranches).ToArray() };

        SignalApproach IncludeBranches(SignalApproach approach)
        {
            if (approach.BranchDemand is not null) return approach;
            var leg = Legs.Single(item => item.Direction == approach.Direction);
            if (!leg.HasEntry) return approach;
            var records = Movements.Where(move => move.From == leg.Id && move.Active && !IsClosedExit(move.To)).ToArray();
            if (records.Where(move => move.Kind == "T").Sum(move => move.Cars) != approach.Through.Cars ||
                records.Where(move => move.Kind == "T").Sum(move => move.Heavy) != approach.Through.Heavy) return approach;
            var main = BranchIntervals(input, leg.Id, SignalThroughRoutes.Main);
            if (main.Length != 1 || approach.Lanes.All(lane => lane.Turns != SignalTurn.Through) ||
                approach.Lanes.Any(lane => lane.Turns != SignalTurn.Through && lane.Turns.HasFlag(SignalTurn.Through))) return approach;
            var eligible = records.Where(move => move.Kind is "TL" or "TR" && CanPool(move)).ToArray();
            if (eligible.Length == 0) return approach;
            return approach with { Through = approach.Through with
            {
                Cars = approach.Through.Cars + eligible.Sum(move => move.Cars),
                Heavy = approach.Through.Heavy + eligible.Sum(move => move.Heavy),
            } };

            bool CanPool(SignalFileMovement move)
            {
                var left = move.Kind == "TL";
                var route = left ? SignalThroughRoutes.Left : SignalThroughRoutes.Right;
                var owner = Phases.Single(phase => phase.IsMain && phase.From == leg.Id);
                if (!(left ? owner.LeftBranch : owner.RightBranch) || owner.KhcsUnservedMainBranches.HasFlag(route))
                    return false;
                var windows = BranchIntervals(input, leg.Id, route);
                if (windows.Length > 0 && !windows.SequenceEqual(main)) return false;
                var marked = Branches.Where(mark => mark.From == leg.Id).ToArray();
                return marked.Length == 0 || approach.Lanes.Select((lane, i) => (lane, Number: i + 1))
                    .Where(item => item.lane.Turns == SignalTurn.Through)
                    .All(item => marked.Any(mark => mark.Lane == item.Number && mark.Routes.HasFlag(route)));
            }
        }
    }

    public bool HasRecordedBranchDemand() => Movements.Any(move =>
        move.Active && move.Kind is "TL" or "TR" && (move.Cars > 0 || move.Heavy > 0));

    public bool HasRecordedDemand(IReadOnlyList<SignalApproach> approaches) => HasRecordedBranchDemand() || Legs.Any(leg =>
    {
        var approach = approaches.Single(item => item.Direction == leg.Direction);
        // Explicit zero OD demand still uses the recorded plan's closed-exit filtering.
        return Differs("L", approach.Left) || Differs("T", approach.Through) || Differs("R", approach.Right) ||
            Movements.Any(move => leg.HasEntry && move.From == leg.Id && move.Active && IsClosedExit(move.To));

        bool Differs(string kind, SignalVolume volume) => Movements.Any(move =>
            move.From == leg.Id && move.Kind == kind &&
            ((move.Active ? move.Cars : 0) != volume.Cars || (move.Active ? move.Heavy : 0) != volume.Heavy));
    });

    public IEnumerable<SignalFileMovement> BranchMovementRows()
    {
        foreach (var leg in Legs)
        {
            var exits = Exits(leg);
            if (exits.ThroughLeft is int left) yield return new(leg.Id, left, "TL", true, 0, 0);
            if (exits.ThroughRight is int right) yield return new(leg.Id, right, "TR", true, 0, 0);
        }
    }

    public static SignalInput NewSingleApproachPlan(int legCount = 5) => NewSingleApproachPlan(legCount switch
    {
        5 => [0, 2, 5, 7, 10],
        6 => [0, 2, 4, 6, 8, 10],
        _ => throw new ArgumentOutOfRangeException(nameof(legCount)),
    });

    // A single-approach-phase plan with legs at the given clock positions (5 or 6 distinct clocks, 0–11).
    public static SignalInput NewSingleApproachPlan(IReadOnlyList<int> clocks)
    {
        if (clocks.Count is not (5 or 6) || clocks.Distinct().Count() != clocks.Count || clocks.Any(clock => clock is < 0 or > 11))
            throw new ArgumentOutOfRangeException(nameof(clocks));
        var legCount = clocks.Count;
        var legs = clocks.Select((clock, index) => new SignalFileLeg(index + 1, clock, DirectionAt(clock))).ToArray();
        const double green = 30, yellow = 3;
        var approaches = legs.Select((leg, index) => new SignalApproach
        {
            Direction = leg.Direction, Name = $"접근로 {leg.Id}", OpposingLanes = 1, LeftRadius = legCount == 6 ? 20 : 0,
            Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Right)],
            RightTiming = new((index + 1) % legs.Length * (green + yellow), 15),
        }).ToArray();
        return new SignalInput
        {
            Approaches = approaches,
            Stages = legs.Select(leg => new SignalStage
                { Green = green, Yellow = yellow, Permissions = [new(leg.Direction, SignalTurn.Left | SignalTurn.Through)] }).ToArray(),
            FiveLegGeometry = new(legs, [], [], legs.Select((leg, index) => new SignalFilePhase(index, leg.Id, false, false)).ToArray()),
        };
    }

    internal void Validate(SignalInput input)
    {
        var explicitProtected = HasExplicitProtectedPlan;
        if (Legs.Count is not (5 or 6) || Legs.Any(leg => leg.Id < 1 || leg.Clock is < 0 or > 11 || leg.Direction != DirectionAt(leg.Clock)) ||
            Legs.Select(leg => leg.Id).Distinct().Count() != Legs.Count ||
            Legs.Select(leg => leg.Clock).Distinct().Count() != Legs.Count ||
            !Legs.Select(leg => leg.Direction).ToHashSet().SetEquals(input.Approaches.Select(approach => approach.Direction)) ||
            input.Approaches.Count != Legs.Count || Phases.Count != input.Stages.Count ||
            Phases.Select(phase => phase.Number).Distinct().Count() != Phases.Count ||
            input.Approaches.Any(approach => approach.PermissiveLeft || approach.CombinedLeft || approach.UTurn.Total != 0 ||
                !approach.DedicatedRightSignal && !approach.ProhibitRightOnRed && approach.RightTiming is null ||
                approach.RightTiming is { StorageMetres: > 0 } &&
                    (approach.RightTiming.Geometry is null || approach.Lanes.LastOrDefault()?.Turns != (SignalTurn.Through | SignalTurn.Right)) ||
                approach.Lanes.Any(lane => lane.Turns is not (SignalTurn.Left or SignalTurn.Through or SignalTurn.Right or (SignalTurn.Through | SignalTurn.Right))) ||
                (!explicitProtected && input.Stages.Count(stage => stage.For(approach.Direction).HasFlag(SignalTurn.Through)) != 1)))
            throw new InvalidDataException("5·6지 교차로의 보호현시와 좌회전·직진·우회전 차로를 확인하세요.");
        if (input.Approaches.Any(approach => approach.KhcsExclusiveRightStorage is { } storage &&
            (approach.DedicatedRightSignal || approach.ProhibitRightOnRed ||
                !double.IsFinite(storage.AuxiliaryMetres) || storage.AuxiliaryMetres < 0 ||
                !double.IsFinite(storage.IslandMetres) || storage.IslandMetres < 0)))
            throw new InvalidDataException("5·6지 우회전 전용차로의 대기공간은 적색 우회전 허용과 0m 이상의 길이를 입력하세요.");
        var byId = Legs.ToDictionary(leg => leg.Id, leg => leg.Direction);
        var dedicatedRightLegs = Legs.Where(leg => input.Approaches.Single(a => a.Direction == leg.Direction).DedicatedRightSignal)
            .Select(leg => leg.Id).ToHashSet();
        var entries = Legs.Where(leg => leg.HasEntry).ToDictionary(leg => leg.Direction);
        const SignalTurn protectedTurns = SignalTurn.Left | SignalTurn.Through | SignalTurn.Right;
        const SignalThroughRoutes branches = SignalThroughRoutes.Left | SignalThroughRoutes.Right;
        foreach (var (phase, stage) in Phases.Zip(input.Stages))
        {
            CheckConcurrentWindows(stage.ConcurrentLeftWindows, phase, stage, phase.ConcurrentBranch, SignalThroughRoutes.Left);
            CheckConcurrentWindows(stage.ConcurrentRightWindows, phase, stage, phase.ConcurrentBranch, SignalThroughRoutes.Right);
            var correctPermissions = phase.ExplicitProtected
                ? phase.IsMain && byId.ContainsKey(phase.From) && stage.Permissions.Count > 0 &&
                    stage.Permissions.Select(permission => permission.Direction).Distinct().Count() == stage.Permissions.Count &&
                    stage.Permissions.All(permission => entries.TryGetValue(permission.Direction, out var entry) &&
                        permission.Turns != SignalTurn.None && (permission.Turns & ~protectedTurns) == 0 &&
                        (!permission.Turns.HasFlag(SignalTurn.Right) || dedicatedRightLegs.Contains(entry.Id)))
                : phase.RightOnly
                ? phase.BranchOnly == SignalThroughRoutes.None && !phase.LeftBranch && !phase.RightBranch &&
                    !phase.ConcurrentBranches().Any() && !stage.HasBranchWindows && dedicatedRightLegs.Contains(phase.From) &&
                    byId.TryGetValue(phase.From, out var rightDirection) && stage.Permissions is [var rightPermission] &&
                    rightPermission.Turns == SignalTurn.Right && rightPermission.Direction == rightDirection
                : phase.IsMain
                ? stage.Permissions is [var permission] &&
                    (permission.Turns == (SignalTurn.Left | SignalTurn.Through) || dedicatedRightLegs.Contains(phase.From) &&
                        permission.Turns == (SignalTurn.Left | SignalTurn.Through | SignalTurn.Right)) &&
                    byId.TryGetValue(phase.From, out var direction) && permission.Direction == direction
                : stage.Permissions.Count == 0 && byId.ContainsKey(phase.From) &&
                    (phase.BranchOnly & ~branches) == 0;
            if (!correctPermissions)
                throw new InvalidDataException("5·6지 교차로의 현시와 접근로 연결을 확인하세요.");
            if (phase.BranchOnly != SignalThroughRoutes.None)
            {
                var exit = Exits(Legs.Single(leg => leg.Id == phase.From));
                if (phase.BranchOnly.HasFlag(SignalThroughRoutes.Left) && !exit.ThroughLeft.HasValue ||
                    phase.BranchOnly.HasFlag(SignalThroughRoutes.Right) && !exit.ThroughRight.HasValue)
                    throw new InvalidDataException($"접근로 {phase.From}의 분기 전용 현시에 해당하는 진출로를 확인하세요.");
            }
            var concurrentOrigins = new HashSet<int> { phase.From };
            foreach (var concurrent in phase.ConcurrentBranches())
            {
                if (concurrent is null || !concurrentOrigins.Add(concurrent.From) || !byId.ContainsKey(concurrent.From) ||
                    concurrent.Routes == SignalThroughRoutes.None || (concurrent.Routes & ~branches) != 0)
                    throw new InvalidDataException("동시 분기에는 다른 접근로와 직진 분기를 지정하세요.");
                var exit = Exits(Legs.Single(leg => leg.Id == concurrent.From));
                if (concurrent.Routes.HasFlag(SignalThroughRoutes.Left) && !exit.ThroughLeft.HasValue ||
                    concurrent.Routes.HasFlag(SignalThroughRoutes.Right) && !exit.ThroughRight.HasValue)
                    throw new InvalidDataException($"접근로 {concurrent.From}의 동시 분기 진출로를 확인하세요.");
                CheckConcurrentWindows(concurrent.LeftWindows, phase, stage, concurrent, SignalThroughRoutes.Left);
                CheckConcurrentWindows(concurrent.RightWindows, phase, stage, concurrent, SignalThroughRoutes.Right);
            }
            if (phase.ConcurrentBranch is { LeftWindows: not null } or { RightWindows: not null })
                throw new InvalidDataException("첫 동시 분기의 녹색은 현시의 동시 분기 시간에 입력하세요.");
        }
        static void CheckConcurrentWindows(IReadOnlyList<SignalBranchWindow>? windows, SignalFilePhase phase, SignalStage stage,
            SignalBranchPhasePermission? concurrent, SignalThroughRoutes route)
        {
            if (windows is null) return;
            if (concurrent?.Routes.HasFlag(route) != true || windows.Count == 0)
                throw new InvalidDataException("동시 분기 녹색 구간에는 동시 분기 접근로와 해당 이동을 지정하세요.");
            var end = -1d;
            foreach (var window in windows)
            {
                if (window is null || !double.IsFinite(window.Start) || !double.IsFinite(window.Green) ||
                    window.Start < 0 || window.Green < .1 || window.Start <= end + 1e-8 || window.Start + window.Green > stage.Green + 1e-8)
                    throw new InvalidDataException($"{phase.Number}현시의 동시 분기 녹색을 시작 순서대로 입력하고 본 현시의 녹색 범위를 확인하세요.");
                end = window.Start + window.Green;
            }
        }
        if (Movements.Any(move => !byId.ContainsKey(move.From) || !byId.ContainsKey(move.To) ||
            move.Kind is not ("L" or "T" or "R" or "TL" or "TR" or "U") ||
            !double.IsFinite(move.Cars) || move.Cars < 0 || !double.IsFinite(move.Heavy) || move.Heavy < 0) ||
            Movements.Where(move => move.Kind == "T").GroupBy(move => move.From).Any(group => group.Count() > 1) ||
            Branches.Any(branch => !byId.TryGetValue(branch.From, out var direction) || branch.Lane < 1 ||
                branch.Lane > input.Approaches.Single(approach => approach.Direction == direction).Lanes.Count))
            throw new InvalidDataException("5·6지 교차로의 이동류와 차로 자료를 확인하세요.");
        if (Branches.Any(mark => mark.Main && input.Approaches.Single(a => a.Direction == byId[mark.From]).BranchDemand is null))
            throw new InvalidDataException("공용 직진 차로를 지정한 접근로에서 분기별 분석을 선택하세요.");
        foreach (var approach in input.Approaches)
        {
            var from = Legs.Single(leg => leg.Direction == approach.Direction).Id;
            for (var i = 0; i < approach.Lanes.Count; i++)
            {
                var lane = approach.Lanes[i];
                if (lane.BranchQueue is not { } queue) continue;
                var mark = Branches.FirstOrDefault(item => item.From == from && item.Lane == i + 1);
                if (approach.BranchDemand is null || mark is null || lane.Turns != SignalTurn.Through)
                    throw new InvalidDataException($"접근로 {from}의 {i + 1}차로에서 방향별 초기대기를 쓰려면 분기별 분석과 차로 방향을 지정하세요.");
                if (queue.Main is not (>= 0 and <= 1000) || queue.Left is not (>= 0 and <= 1000) || queue.Right is not (>= 0 and <= 1000) ||
                    (!mark.Main && queue.Main != 0) || (!mark.Left && queue.Left != 0) || (!mark.Right && queue.Right != 0) ||
                    lane.Queue is not (>= 0 and <= 1000) || Math.Abs(queue.For(mark.Routes) - lane.Queue) > 1e-8)
                    throw new InvalidDataException($"접근로 {from}의 {i + 1}차로에서 허용 방향별 초기대기와 차로 전체 대기량의 합계를 확인하세요.");
            }
        }
        ValidateGuidePaths(input);
        var timedRoutes = new HashSet<(int From, SignalThroughRoutes Route)>();
        foreach (var (phase, stage) in Phases.Zip(input.Stages).Where(pair => pair.First.BranchOnly != SignalThroughRoutes.None))
        {
            if (stage.Green - input.StartupLoss + input.Extension <= 0)
                throw new InvalidDataException($"접근로 {phase.From} 분기 전용 현시에는 0초보다 긴 유효 녹색을 지정하세요.");
            foreach (var (route, _) in ThroughMovements.Where(item => phase.BranchOnly.HasFlag(item.Route)))
                timedRoutes.Add((phase.From, route));
            foreach (var concurrent in phase.ConcurrentBranches())
                foreach (var (route, _) in ThroughMovements.Where(item => concurrent.Routes.HasFlag(item.Route)))
                    timedRoutes.Add((concurrent.From, route));
        }
        foreach (var (phase, stage) in Phases.Zip(input.Stages))
        {
            if (!stage.HasBranchWindows) continue;
            var exits = Exits(Legs.Single(leg => leg.Id == phase.From));
            var separateDemand = input.Approaches.Single(a => a.Direction == byId[phase.From]).BranchDemand is not null;
            CheckWindows(SignalThroughRoutes.Left, "직진(좌)");
            CheckWindows(SignalThroughRoutes.Right, "직진(우)");

            void CheckWindows(SignalThroughRoutes route, string name)
            {
                var left = route == SignalThroughRoutes.Left;
                var destination = left ? exits.ThroughLeft : exits.ThroughRight;
                var previousEnd = -1d;
                foreach (var window in stage.BranchWindows(left))
                {
                    if (window is null || !double.IsFinite(window.Start) || !double.IsFinite(window.Green) ||
                        destination is null || phase.BranchOnly != SignalThroughRoutes.None && !phase.BranchOnly.HasFlag(route) ||
                        window.Start < 0 || window.Green < .1 ||
                        window.Start + window.Green > stage.Green + 1e-8 ||
                        separateDemand && window.Green - input.StartupLoss + input.Extension <= 0)
                        throw new InvalidDataException($"접근로 {phase.From}의 {name} 허용 이동, 출구와 현시 안의 녹색시간을 확인하세요. 분기별 계산에는 0초보다 긴 유효녹색이 필요합니다.");
                    if (window.Start <= previousEnd + 1e-8)
                        throw new InvalidDataException($"접근로 {phase.From}의 {name} 녹색 구간을 시작 순서대로 입력하고 사이에 적색시간을 두세요.");
                    previousEnd = window.Start + window.Green;
                }
                if (separateDemand && previousEnd >= 0) timedRoutes.Add((phase.From, route));
            }
        }

        foreach (var (from, route) in timedRoutes)
        {
            var windows = BranchIntervals(input, from, route);
            var approach = input.Approaches.Single(a => a.Direction == byId[from]);
            if (approach.BranchDemand is not null)
            {
                CheckTimedLanes(approach, from, route);
                if (windows.Any(window => window.Length <= 0))
                    throw new InvalidDataException($"접근로 {from}의 분기별 분석에는 각 구간의 유효 녹색이 0초보다 길어야 합니다.");
            }
            var mixed = Phases.Any(phase => phase.IsMain &&
                phase.ConcurrentBranches().Any(concurrent => concurrent.From == from && concurrent.Routes.HasFlag(route)));
            if (windows.Length > 1 && Enumerable.Range(0, windows.Length).Any(index =>
            {
                var gap = GapAfter(windows, index, input.Cycle);
                var displayedGap = gap + input.Extension - input.StartupLoss;
                // Mixed phases can carry a continuous arrow across a phase boundary in KHCS.
                // The manual calculation separately checks the conflicting movements in these plans.
                if (mixed && Math.Abs(displayedGap) <= 1e-8) return false;
                return !double.IsFinite(gap) || gap <= 1e-8 || displayedGap <= 1e-8;
            }))
                throw new InvalidDataException($"접근로 {from}의 분기 녹색 사이에 분리 시간이 필요합니다. 진입연장을 포함한 유효녹색도 겹칠 수 없습니다.");
        }

        void CheckTimedLanes(SignalApproach approach, int from, SignalThroughRoutes route)
        {
            var markedLanes = Branches.Where(mark => mark.From == from && mark.Routes.HasFlag(route)).ToArray();
            if (markedLanes.Length == 0 || approach.GreenArrival.HasValue)
                throw new InvalidDataException($"접근로 {from}의 별도 녹색에는 분기별 분석과 이용 차로를 지정하고 녹색 도착률 보정을 해제하세요.");
        }
        foreach (var approach in input.Approaches.Where(a => a.BranchDemand is not null))
        {
            var demand = approach.BranchDemand!;
            var leg = Legs.Single(l => l.Direction == approach.Direction);
            var exits = Exits(leg);
            var marks = Branches.Where(b => b.From == leg.Id).ToArray();
            static bool Valid(SignalVolume? volume) => volume?.ValidCounts() == true;
            if (!Valid(demand.Left) || !Valid(demand.Right) || marks.Select(b => b.Lane).Distinct().Count() != marks.Length ||
                marks.Any(b => (!b.Left && !b.Right) || approach.Lanes[b.Lane - 1].Turns != SignalTurn.Through ||
                    (b.Left && !exits.ThroughLeft.HasValue) || (b.Right && !exits.ThroughRight.HasValue)))
                throw new InvalidDataException($"접근로 {leg.Id}의 분기별 진출로, 교통량과 차로를 확인하세요.");
            var allowed = ThroughLaneSets(approach, marks)
                .Aggregate(SignalThroughRoutes.None, (all, lane) => all | lane.Routes);
            if (approach.Lanes.Any(lane => lane.Turns == (SignalTurn.Through | SignalTurn.Right)))
                allowed |= SignalThroughRoutes.Main;
            if (ThroughMovements.Any(item => ThroughDemand(approach, item.Route).Total > 0 && !allowed.HasFlag(item.Route)))
                throw new InvalidDataException($"접근로 {leg.Id}에서 수요가 있는 모든 직진 방향에 차로를 지정하세요.");
        }
    }

    internal (SignalTurn Ordinary, SignalThroughRoutes Through) ClosedExitMovements(SignalFileLeg origin)
    {
        var exits = Exits(origin);
        var ordinary = SignalTurn.None;
        var through = SignalThroughRoutes.None;
        if (IsClosedExit(exits.Left)) ordinary |= SignalTurn.Left;
        if (IsClosedExit(exits.Through))
        {
            ordinary |= SignalTurn.Through;
            through |= SignalThroughRoutes.Main;
        }
        if (IsClosedExit(exits.Right)) ordinary |= SignalTurn.Right;
        if (IsClosedExit(exits.ThroughLeft)) through |= SignalThroughRoutes.Left;
        if (IsClosedExit(exits.ThroughRight)) through |= SignalThroughRoutes.Right;
        return (ordinary, through);
    }

    internal bool NeedsDirectionalThroughForClosure(int from, SignalThroughRoutes closedRoutes) =>
        closedRoutes != SignalThroughRoutes.None && Branches.Any(mark => mark.From == from &&
            (closedRoutes.HasFlag(SignalThroughRoutes.Main) || (mark.Routes & closedRoutes) != 0));

    private void ValidateManualExitDemand(SignalInput input)
    {
        foreach (var origin in Legs.Where(leg => leg.HasEntry))
        {
            var approach = input.Approaches.Single(item => item.Direction == origin.Direction);
            var exits = Exits(origin);
            var (ordinary, through) = ClosedExitMovements(origin);
            CheckDemand(exits.Left, "좌회전", approach.Left);
            CheckDemand(exits.Through, "직진", approach.Through);
            CheckDemand(exits.Right, "우회전", approach.Right);
            CheckDemand(exits.ThroughLeft, "직진(좌)", approach.BranchDemand?.Left);
            CheckDemand(exits.ThroughRight, "직진(우)", approach.BranchDemand?.Right);
            var marks = Branches.Where(mark => mark.From == origin.Id).ToDictionary(mark => mark.Lane);
            if (approach.BranchDemand is null && approach.Through.Total > 0 &&
                NeedsDirectionalThroughForClosure(origin.Id, through))
                throw new InvalidDataException($"접근로 {origin.Id}에 진출이 금지된 직진 분기가 있습니다. 통행할 수 있는 방향별 교통량을 입력하세요.");
            foreach (var (lane, index) in approach.Lanes.Select((item, index) => (item, index + 1)).Where(row => row.item.Queue > 0))
            {
                var routes = marks.GetValueOrDefault(index)?.Routes ?? SignalThroughRoutes.Main;
                var hasClosedMovement = (lane.Turns & ordinary & ~SignalTurn.Through) != 0 ||
                    lane.Turns.HasFlag(SignalTurn.Through) && (routes & through) != 0;
                if (hasClosedMovement && (lane.BranchQueue is null || lane.BranchQueue.For(routes & through) > 0))
                    throw new InvalidDataException($"접근로 {origin.Id}의 {index}차로에 진출이 금지된 이동의 초기대기가 포함돼 있습니다. 통행할 수 있는 방향별 자료를 확인하세요.");
            }

            void CheckDemand(int? exit, string movement, SignalVolume? demand)
            {
                if (demand is { Total: > 0 } && IsClosedExit(exit))
                    throw new InvalidDataException($"접근로 {origin.Id}의 {movement}은 갈래 {exit}로 진출이 금지되어 있지만 교통량이 입력돼 있습니다. 관측한 통행 방향의 교통량을 확인하세요.");
            }
        }
    }

    private enum ConcurrentPathConflict { None, Crossing, SharedExit, SharedEntryAndExit, DrawnConflict }

    internal void ValidateManualConcurrentPhases(SignalInput input)
    {
        if (Legs.Any(leg => !leg.HasExit)) ValidateManualExitDemand(input);
        foreach (var phase in Phases.Where(phase => phase.KhcsUnservedMainBranches != SignalThroughRoutes.None))
        {
            var origin = Legs.Single(leg => leg.Id == phase.From);
            if (origin.HasEntry && (phase.KhcsUnservedMainBranches & ~ClosedExitMovements(origin).Through) != SignalThroughRoutes.None)
                throw new InvalidDataException($"{phase.Number}현시의 직진 분기에 진입 녹색이 없습니다. 편람 기준 계산에 사용할 분기 녹색을 지정하세요.");
        }
        var guidePaths = GuidePaths?.ToLookup(path => (path.Movement.From, path.Movement.To, path.Movement.Kind));
        var guideChoices = guidePaths is not null && GuidePaths!.Count > 0
            ? GuideMovements(input).ToLookup(move => (move.From, move.To, move.Kind)) : null;
        var paths = new List<(SignalFileLeg Origin, int Exit, int ExitClock, string Name, int Phase, BranchInterval Window)>();
        var protectedPaths = new List<(SignalFileLeg Origin, int Exit, int ExitClock, string Name, int Phase, BranchInterval Window)>();
        var laneRoutes = Branches.GroupBy(mark => mark.From).ToDictionary(group => group.Key,
            group => group.Aggregate(SignalThroughRoutes.None, (routes, mark) => routes | mark.Routes));
        var closedEntries = Legs.Where(leg => !leg.HasEntry).Select(leg => leg.Id).ToHashSet();
        var approachesById = Legs.ToDictionary(leg => leg.Id,
            leg => input.Approaches.Single(approach => approach.Direction == leg.Direction));
        var mainLaneTurns = approachesById.ToDictionary(pair => pair.Key, pair => pair.Value.Lanes
            .Aggregate(SignalTurn.None, (turns, lane) => turns | lane.Turns));
        foreach (var (from, approach) in approachesById)
        {
            if (approach.BranchDemand is null ||
                approach.Lanes.Any(lane => lane.Turns == (SignalTurn.Through | SignalTurn.Right)) ||
                ThroughLaneSets(approach, Branches.Where(mark => mark.From == from))
                    .Any(lane => lane.Routes.HasFlag(SignalThroughRoutes.Main)))
                continue;
            mainLaneTurns[from] &= ~SignalTurn.Through;
        }
        var rightOnRedPaths = new List<(SignalFileLeg Origin, int Exit, int ExitClock, string Name, int Phase, BranchInterval Window)>();
        var dedicatedCrossings = input.Approaches.Where(approach => approach.DedicatedRightSignal && approach.RightTiming is not null)
            .ToDictionary(approach => approach.Direction, approach => approach.RightTiming!);
        var cycle = input.Cycle;
        var explicitProtected = HasExplicitProtectedPlan;
        var phaseStart = 0d;
        foreach (var (phase, stage) in Phases.Zip(input.Stages))
        {
            var protectedGreen = new BranchInterval(phaseStart, phaseStart + stage.Green + input.Extension);
            foreach (var permission in stage.Permissions)
            {
                var origin = Legs.Single(leg => leg.Direction == permission.Direction);
                if (closedEntries.Contains(origin.Id)) continue;
                var exits = Exits(origin);
                // A main phase lists both left and through even when a lane cannot serve one of them.
                var markedPermission = permission.Turns & mainLaneTurns[origin.Id];
                if (markedPermission.HasFlag(SignalTurn.Left)) AddProtectedPath(exits.Left, "보호 좌회전");
                if (markedPermission.HasFlag(SignalTurn.Through)) AddProtectedPath(exits.Through, "직진");
                if (markedPermission.HasFlag(SignalTurn.Right)) AddProtectedPath(exits.Right, "우회전 전용신호");
                // Green-only right turns also take part in clearance across phase boundaries.
                else if (phase.IsMain && (!explicitProtected || permission.Turns.HasFlag(SignalTurn.Through)) &&
                    mainLaneTurns[origin.Id].HasFlag(SignalTurn.Right) &&
                    approachesById[origin.Id].ProhibitRightOnRed)
                    AddProtectedPath(exits.Right, "녹색 우회전");

                void AddProtectedPath(int destination, string name)
                {
                    if (!IsClosedExit(destination))
                        protectedPaths.Add((origin, destination, Legs.Single(leg => leg.Id == destination).Clock, name, phase.Number, protectedGreen));
                }

                if (!markedPermission.HasFlag(SignalTurn.Right) || IsClosedExit(exits.Right) || !dedicatedCrossings.TryGetValue(permission.Direction, out var crossing)) continue;
                var pedestrian = new BranchInterval(crossing.PedestrianGreenStart, crossing.PedestrianGreenStart + crossing.PedestrianGreenDuration);
                if (OverlapsCycle(protectedGreen, pedestrian))
                    throw new InvalidDataException($"접근로 {phase.From}의 우회전 전용신호와 보행녹색이 겹칩니다.");
            }
            AddPaths(phase.From, phase.IsMain ? SignalThroughRoutes.Left | SignalThroughRoutes.Right : phase.BranchOnly);
            if (explicitProtected && phase.IsMain)
                foreach (var permission in stage.Permissions.Where(permission => permission.Turns.HasFlag(SignalTurn.Through)))
                {
                    var from = Legs.Single(leg => leg.Direction == permission.Direction).Id;
                    if (from != phase.From && !phase.ConcurrentBranches().Any(branch => branch.From == from))
                        AddPaths(from, SignalThroughRoutes.Left | SignalThroughRoutes.Right);
                }
            var mixedOrigins = new HashSet<int>();
            foreach (var branch in phase.ConcurrentBranches())
            {
                var pathCount = paths.Count;
                AddPaths(branch.From, branch.Routes);
                if (phase.IsMain && !closedEntries.Contains(phase.From) && paths.Count > pathCount)
                    mixedOrigins.Add(branch.From);
            }
            if (mixedOrigins.Count > 0)
            {
                mixedOrigins.Add(phase.From);
                foreach (var from in mixedOrigins) AddRightOnRedPaths(from);
            }

            void AddRightOnRedPaths(int from)
            {
                var approach = approachesById[from];
                if (!mainLaneTurns[from].HasFlag(SignalTurn.Right) || approach.ProhibitRightOnRed ||
                    approach.DedicatedRightSignal || approach.RightTiming is not { } pedestrian) return;
                var origin = Legs.Single(leg => leg.Id == from);
                var exit = Exits(origin).Right;
                if (IsClosedExit(exit)) return;
                var exitClock = Legs.Single(leg => leg.Id == exit).Clock;
                // Green and both red entry periods form the interval between pedestrian greens.
                foreach (var offset in new[] { -cycle, 0, cycle })
                {
                    var start = Math.Max(protectedGreen.Start, pedestrian.PedestrianGreenStart + pedestrian.PedestrianGreenDuration + offset);
                    var end = Math.Min(protectedGreen.End, pedestrian.PedestrianGreenStart + cycle + offset);
                    if (end - start > 1e-8)
                        rightOnRedPaths.Add((origin, exit, exitClock, "우회전", phase.Number, new(start, end)));
                }
            }

            void AddPaths(int from, SignalThroughRoutes routes)
            {
                if (closedEntries.Contains(from) ||
                    !approachesById[from].Lanes.Any(lane => lane.Turns.HasFlag(SignalTurn.Through))) return;
                var origin = Legs.Single(leg => leg.Id == from);
                var exits = Exits(origin);
                foreach (var (route, _) in ThroughMovements.Where(item => routes.HasFlag(item.Route)))
                {
                    var windows = DisplayedWindows(phase, stage, from, route);
                    if (windows.Count == 0 && phase.IsMain &&
                        (explicitProtected ? stage.For(origin.Direction).HasFlag(SignalTurn.Through) : phase.From == from) &&
                        laneRoutes.GetValueOrDefault(from).HasFlag(route) && !HasBranchOnlyPhase(from, route))
                        windows = [new SignalBranchWindow(0, stage.Green)];
                    if (windows.Count == 0) continue;
                    var exit = route == SignalThroughRoutes.Left ? exits.ThroughLeft : exits.ThroughRight;
                    if (exit is not int id)
                        throw new InvalidDataException($"접근로 {from}에 지정한 동시 분기의 진출로가 없습니다.");
                    if (IsClosedExit(id)) continue;
                    var exitClock = Legs.Single(leg => leg.Id == id).Clock;
                    var name = route == SignalThroughRoutes.Left ? "직진(좌)" : "직진(우)";
                    foreach (var window in windows)
                        // Vehicles can enter from the start of displayed green.
                        paths.Add((origin, id, exitClock, name, phase.Number, new(phaseStart + window.Start,
                            phaseStart + window.Start + window.Green + input.Extension)));
                }
            }

            phaseStart += stage.Green + stage.Yellow + stage.AllRed;
        }

        if (explicitProtected)
            for (var i = 0; i < protectedPaths.Count; i++)
                for (var j = 0; j < i; j++)
                {
                    var first = protectedPaths[j];
                    var second = protectedPaths[i];
                    if (first.Origin.Id == second.Origin.Id || !OverlapsCycle(first.Window, second.Window)) continue;
                    var conflict = ResolvePathConflict(first, second);
                    if (conflict == ConcurrentPathConflict.None) continue;
                    var firstRow = Phases.ToList().FindIndex(phase => phase.Number == first.Phase) + 1;
                    var secondRow = Phases.ToList().FindIndex(phase => phase.Number == second.Phase) + 1;
                    throw new InvalidDataException($"{firstRow}현시 접근로 {first.Origin.Id} {first.Name}과 " +
                        $"{secondRow}현시 접근로 {second.Origin.Id} {second.Name}의 보호 이동이 {Describe(conflict)}. {Review(conflict, first.Exit)}");
                }

        if (guideChoices is not null)
        {
            var phaseRows = Phases.Select((phase, index) => (phase.Number, Row: index + 1)).ToDictionary(phase => phase.Number, phase => phase.Row);
            var guidesByEntry = protectedPaths.Concat(paths)
                .SelectMany(path => guidePaths![(path.Origin.Id, path.Exit, GuideKind(path.Name))]
                    .Select(guide => (TimedPath: path, Guide: guide)))
                .GroupBy(item => item.TimedPath.Origin.Id);
            foreach (var entry in guidesByEntry)
            {
                var connections = entry.ToArray();
                for (var i = 0; i < connections.Length; i++)
                    for (var j = 0; j < i; j++)
                    {
                        var (first, firstGuide) = connections[j];
                        var (second, secondGuide) = connections[i];
                        if (firstGuide.Movement.FromLane == secondGuide.Movement.FromLane ||
                            !OverlapsCycle(first.Window, second.Window) || !GuidePathsIntersect(firstGuide, secondGuide)) continue;
                        throw new InvalidDataException($"접근로 {entry.Key}번의 {firstGuide.Movement.FromLane}차로 " +
                            $"{first.Name}({phaseRows[first.Phase]}현시)와 {secondGuide.Movement.FromLane}차로 " +
                            $"{second.Name}({phaseRows[second.Phase]}현시)가 {Describe(ConcurrentPathConflict.DrawnConflict)}. " +
                            "진출 차로와 유도선을 확인하세요.");
                    }
            }

            var guidedProtected = protectedPaths.Where(path =>
                guidePaths!.Contains((path.Origin.Id, path.Exit, GuideKind(path.Name)))).ToArray();
            for (var i = 0; i < guidedProtected.Length; i++)
                for (var j = 0; j < i; j++)
                {
                    var first = guidedProtected[j];
                    var second = guidedProtected[i];
                    if (first.Origin.Id == second.Origin.Id || !OverlapsCycle(first.Window, second.Window) ||
                        ResolvePathConflict(first, second) != ConcurrentPathConflict.DrawnConflict) continue;
                    throw new InvalidDataException($"{phaseRows[first.Phase]}현시 보호 이동 {first.Name}({first.Origin.Id}→{first.Exit})와 " +
                        $"{phaseRows[second.Phase]}현시 보호 이동 {second.Name}({second.Origin.Id}→{second.Exit})가 " +
                        $"{Describe(ConcurrentPathConflict.DrawnConflict)}. 두 이동의 녹색과 진입연장 구간을 확인하세요.");
                }
        }

        foreach (var branch in paths)
            foreach (var movement in protectedPaths)
            {
                if (branch.Origin.Id == movement.Origin.Id || !OverlapsCycle(branch.Window, movement.Window)) continue;
                var conflict = ResolvePathConflict(movement, branch);
                if (conflict == ConcurrentPathConflict.None) continue;
                if (branch.Phase == movement.Phase)
                    throw new InvalidDataException($"접근로 {movement.Origin.Id}의 본 현시 {movement.Name}({movement.Origin.Id}→{movement.Exit})와 " +
                        $"접근로 {branch.Origin.Id}의 {branch.Name}({branch.Origin.Id}→{branch.Exit})가 {Describe(conflict)}. " +
                        Review(conflict, movement.Exit));
                throw new InvalidDataException($"접근로 {branch.Origin.Id}의 분기와 접근로 {movement.Origin.Id}의 " +
                    $"{movement.Name}({movement.Origin.Id}→{movement.Exit})가 현시 경계에서 {Describe(conflict)}. " +
                    $"진입연장과 황색·전적색을 확인하세요. {Review(conflict, movement.Exit)}");
            }

        for (var i = 0; i < paths.Count; i++)
            for (var j = 0; j < i; j++)
            {
                var first = paths[j];
                var second = paths[i];
                if (first.Origin.Id == second.Origin.Id || !OverlapsCycle(first.Window, second.Window)) continue;
                var conflict = ResolvePathConflict(first, second);
                if (conflict != ConcurrentPathConflict.None)
                    throw new InvalidDataException($"{first.Phase}현시 {first.Name}({first.Origin.Id}→{first.Exit})와 " +
                        $"{second.Phase}현시 {second.Name}({second.Origin.Id}→{second.Exit})의 분기 경로가 {Describe(conflict)}. " +
                        Review(conflict, first.Exit));
            }

        for (var index = 0; index < rightOnRedPaths.Count; index++)
        {
            var right = rightOnRedPaths[index];
            foreach (var movement in protectedPaths.Concat(paths).Concat(rightOnRedPaths.Take(index)))
            {
                if (right.Phase != movement.Phase || right.Origin.Id == movement.Origin.Id ||
                    !OverlapsCycle(right.Window, movement.Window)) continue;
                var conflict = ResolvePathConflict(right, movement);
                if (conflict != ConcurrentPathConflict.None)
                    throw new InvalidDataException($"적색 우회전이 허용된 접근로 {right.Origin.Id}의 우회전({right.Origin.Id}→{right.Exit})과 " +
                        $"접근로 {movement.Origin.Id}의 {movement.Name}({movement.Origin.Id}→{movement.Exit})가 {Describe(conflict)}. " +
                        $"보행녹색을 확인하세요. {Review(conflict, right.Exit)}");
            }
        }

        bool OverlapsCycle(BranchInterval first, BranchInterval second) =>
            Overlaps(first, second, 0) || Overlaps(first, second, cycle) || Overlaps(first, second, -cycle);

        ConcurrentPathConflict ResolvePathConflict(
            (SignalFileLeg Origin, int Exit, int ExitClock, string Name, int Phase, BranchInterval Window) first,
            (SignalFileLeg Origin, int Exit, int ExitClock, string Name, int Phase, BranchInterval Window) second)
        {
            // Reciprocal main straight movements use opposite halves of the same two-way road.
            var reciprocalThrough = explicitProtected && first.Name == "직진" && second.Name == "직진" &&
                first.Origin.Id == second.Exit && second.Origin.Id == first.Exit;
            var fallback = reciprocalThrough ? ConcurrentPathConflict.None :
                PathConflict(first.Origin.Clock, first.ExitClock, second.Origin.Clock, second.ExitClock);
            if (guideChoices is null) return fallback;
            var firstKey = (first.Origin.Id, first.Exit, GuideKind(first.Name));
            var secondKey = (second.Origin.Id, second.Exit, GuideKind(second.Name));
            var firstPaths = guidePaths![firstKey].ToArray();
            var secondPaths = guidePaths[secondKey].ToArray();
            if (firstPaths.Any(a => secondPaths.Any(b => GuidePathsIntersect(a, b))))
                return ConcurrentPathConflict.DrawnConflict;

            bool Complete((int, int, string) key, SignalGuidePath[] definitions) =>
                definitions.Length > 0 && guideChoices[key].All(choice => definitions.Any(path => path.Movement == choice));

            // Chords with alternating ends must intersect. Explicit lane paths can resolve an ambiguous shared leg.
            return fallback != ConcurrentPathConflict.Crossing && Complete(firstKey, firstPaths) && Complete(secondKey, secondPaths)
                ? ConcurrentPathConflict.None : fallback;
        }

        static string GuideKind(string name) => name switch
        {
            "보호 좌회전" => "L", "직진" => "T", "직진(좌)" => "TL", "직진(우)" => "TR", _ => "R",
        };

        static ConcurrentPathConflict PathConflict(int origin, int exit, int otherOrigin, int otherExit)
        {
            if (exit == otherExit) return ConcurrentPathConflict.SharedExit;
            if (exit == otherOrigin || otherExit == origin) return ConcurrentPathConflict.SharedEntryAndExit;
            return Between(otherOrigin, origin, exit) != Between(otherExit, origin, exit)
                ? ConcurrentPathConflict.Crossing : ConcurrentPathConflict.None;
        }

        static string Describe(ConcurrentPathConflict conflict) =>
            conflict switch
            {
                ConcurrentPathConflict.Crossing => "교차합니다",
                ConcurrentPathConflict.DrawnConflict => "입력한 유도선에서 교차하거나 같은 진출 차로로 합류합니다",
                _ => "갈래를 공유합니다",
            };

        static string Review(ConcurrentPathConflict conflict, int exit) => conflict switch
        {
            ConcurrentPathConflict.SharedExit => $"두 이동의 진출로는 {exit}번입니다. ‘차로별 유도선’에서 두 이동의 진입·진출 차로와 내부 경로를 지정하세요.",
            ConcurrentPathConflict.SharedEntryAndExit => "같은 갈래를 진입과 진출에 사용합니다. 진입·진출 차로의 분리와 경로를 확인하세요.",
            _ => "두 이동의 녹색과 진입연장 구간이 겹칩니다.",
        };

        static bool Between(int point, int start, int end) =>
            (point - start + 12) % 12 < (end - start + 12) % 12;

        static bool Overlaps(BranchInterval first, BranchInterval second, double offset) =>
            Math.Min(first.End, second.End + offset) - Math.Max(first.Start, second.Start + offset) > 1e-8;
    }

    internal static IEnumerable<(SignalLane Lane, int Number, SignalThroughRoutes Routes)> ThroughLaneSets(
        SignalApproach approach, IEnumerable<SignalFileBranch> marks)
    {
        var byLane = marks.ToDictionary(mark => mark.Lane);
        return approach.Lanes.Select((lane, index) => (Lane: lane, Number: index + 1,
            Routes: byLane.GetValueOrDefault(index + 1)?.Routes ?? SignalThroughRoutes.Main))
            .Where(row => row.Lane.Turns == SignalTurn.Through);
    }

    internal BranchInterval[] BranchIntervals(SignalInput input, int from, SignalThroughRoutes route)
    {
        if (route == SignalThroughRoutes.Main && HasExplicitProtectedPlan)
            return SignalAnalysis.ProtectedIntervals(input, Legs.Single(leg => leg.Id == from).Direction, SignalTurn.Through);
        var start = 0d;
        var windows = new List<BranchInterval>();
        foreach (var (phase, stage) in Phases.Zip(input.Stages))
        {
            foreach (var window in DisplayedWindows(phase, stage, from, route))
                windows.Add(new(start + window.Start + input.StartupLoss, start + window.Start + window.Green + input.Extension));
            start += stage.Green + stage.Yellow + stage.AllRed;
        }
        return windows.ToArray();
    }

    internal bool CrossingFitsProtectedPhase(SignalStage stage, int phaseIndex, SignalDirection crosswalk)
    {
        var phase = Phases[phaseIndex];
        var crosswalkLeg = Legs.Single(leg => leg.Direction == crosswalk);
        if (stage.For(crosswalk) != SignalTurn.None) return false;
        var through = false;
        foreach (var permission in stage.Permissions)
        {
            var origin = Legs.Single(leg => leg.Direction == permission.Direction);
            foreach (var movement in GuideDestinations(origin.Id, 1))
            {
                var turn = movement.Kind switch { "L" => SignalTurn.Left, "T" => SignalTurn.Through, "R" => SignalTurn.Right, _ => SignalTurn.None };
                if (turn == SignalTurn.None || !permission.Turns.HasFlag(turn)) continue;
                if (movement.To == crosswalkLeg.Id) return false;
                through |= turn == SignalTurn.Through;
            }
        }
        foreach (var origin in Legs.Where(leg => leg.HasEntry))
            foreach (var route in new[] { SignalThroughRoutes.Left, SignalThroughRoutes.Right })
            {
                var explicitGreen = DisplayedWindows(phase, stage, origin.Id, route).Count > 0;
                var withMain = stage.For(origin.Direction).HasFlag(SignalTurn.Through) &&
                    Branches.Any(mark => mark.From == origin.Id && mark.Routes.HasFlag(route)) && !HasBranchOnlyPhase(origin.Id, route);
                if (!explicitGreen && !withMain) continue;
                var exits = Exits(origin);
                var to = route == SignalThroughRoutes.Left ? exits.ThroughLeft : exits.ThroughRight;
                if (origin.Id == crosswalkLeg.Id || to == crosswalkLeg.Id) return false;
                through = true;
            }
        return through;
    }

    private static IReadOnlyList<SignalBranchWindow> DisplayedWindows(SignalFilePhase phase, SignalStage stage,
        int from, SignalThroughRoutes route)
    {
        if (phase.ConcurrentBranch is { } concurrent && concurrent.From == from && concurrent.Routes.HasFlag(route))
            return (route == SignalThroughRoutes.Left ? stage.ConcurrentLeftWindows : stage.ConcurrentRightWindows) ??
                [new SignalBranchWindow(0, stage.Green)];
        if (phase.AdditionalConcurrentBranches?.FirstOrDefault(extra => extra.From == from && extra.Routes.HasFlag(route)) is { } added)
            return (route == SignalThroughRoutes.Left ? added.LeftWindows : added.RightWindows) ?? [new SignalBranchWindow(0, stage.Green)];
        if (phase.From != from || phase.RightOnly) return [];
        if (phase.IsMain && route == SignalThroughRoutes.Main)
            return [new SignalBranchWindow(0, stage.Green)];
        if (phase.BranchOnly != SignalThroughRoutes.None && !phase.BranchOnly.HasFlag(route)) return [];
        var windows = stage.BranchWindows(route == SignalThroughRoutes.Left).ToArray();
        return windows.Length == 0 && phase.BranchOnly.HasFlag(route) ? [new SignalBranchWindow(0, stage.Green)] : windows;
    }

    private BranchInterval[] ThroughIntervals(SignalInput input, int from, SignalThroughRoutes route)
    {
        var windows = BranchIntervals(input, from, route);
        return windows.Length > 0 || route == SignalThroughRoutes.Main ? windows : BranchIntervals(input, from, SignalThroughRoutes.Main);
    }

    internal bool HasSingleCommonThroughGreen(SignalInput input, int from, SignalThroughRoutes routes)
    {
        var main = ThroughIntervals(input, from, SignalThroughRoutes.Main);
        return main.Length == 1 && ThroughMovements.Skip(1).Where(item => routes.HasFlag(item.Route))
            .All(item => main.SequenceEqual(ThroughIntervals(input, from, item.Route)));
    }

    private SignalThroughRoutes EffectiveThroughRoutes(SignalInput input, SignalApproach approach, int from, SignalThroughRoutes routes,
        SignalLane lane)
    {
        if (BitOperations.PopCount((uint)routes) <= 1 || lane.Queue > 0 && lane.BranchQueue is null) return routes;
        var allowed = ThroughMovements.Where(item => routes.HasFlag(item.Route)).Select(item => item.Route).ToArray();
        var active = allowed.Where(route => ThroughDemand(approach, route).Total > 0 || lane.BranchQueue?.For(route) > 0)
            .Aggregate(SignalThroughRoutes.None, (all, route) => all | route);
        if (active == SignalThroughRoutes.None || active == routes) return routes;
        var first = ThroughIntervals(input, from, allowed[0]);
        // An unused turn cannot block a vehicle that is using its own green on this lane.
        return allowed.Skip(1).All(route => first.SequenceEqual(ThroughIntervals(input, from, route))) ? routes : active;
    }

    internal IReadOnlyList<SignalThroughRoutes> ThroughLaneGreenGroups(SignalInput input, SignalApproach approach,
        int from, int laneNumber, SignalThroughRoutes permissions, SignalLane lane)
    {
        // This check applies to the manual capacity calculation. A valid signal plan can still be stored and exchanged.
        var routes = EffectiveThroughRoutes(input, approach, from, permissions, lane);
        if (BitOperations.PopCount((uint)routes) <= 1) return [routes];
        var groups = new List<(SignalThroughRoutes Routes, BranchInterval[] Windows)>();
        foreach (var (route, _) in ThroughMovements.Where(item => routes.HasFlag(item.Route)))
        {
            var windows = ThroughIntervals(input, from, route);
            var existing = groups.FindIndex(group => group.Windows.SequenceEqual(windows));
            if (existing >= 0)
                groups[existing] = (groups[existing].Routes | route, windows);
            else
                groups.Add((route, windows));
        }

        var unassignedQueue = lane.Queue > 0 && lane.BranchQueue is null;
        var confirmedRoutes = routes;
        if (unassignedQueue)
            foreach (var (route, _) in ThroughMovements)
                if (ThroughDemand(approach, route).Total == 0)
                    confirmedRoutes &= ~route;
        var confirmedGroups = groups.Where(group => (group.Routes & confirmedRoutes) != SignalThroughRoutes.None).ToArray();
        for (var i = 0; i < confirmedGroups.Length; i++)
            for (var j = 0; j < i; j++)
            {
                if (!confirmedGroups[j].Windows.Any(first => confirmedGroups[i].Windows.Any(second =>
                    Overlaps(first, second, 0) || Overlaps(first, second, input.Cycle) || Overlaps(first, second, -input.Cycle))))
                    continue;
                if (lane.Queue == 0 && ThroughMovements.All(item =>
                    !routes.HasFlag(item.Route) || ThroughDemand(approach, item.Route).Total == 0))
                    return [];
                var firstRoutes = Names(confirmedGroups[j].Routes & confirmedRoutes);
                var secondRoutes = Names(confirmedGroups[i].Routes & confirmedRoutes);
                throw new InvalidDataException($"접근로 {from}번의 {laneNumber}차로에서 {firstRoutes}와 {secondRoutes}의 서로 다른 유효녹색이 겹칩니다. " +
                    "편람 기본 분석을 사용하려면 ‘차로 구성’에서 현장의 방향별 이용 차로를 확인하세요. " +
                    "같은 차로를 쓰는 경우 이 조건의 결과는 ‘KHCS 베타 비교’에서 확인할 수 있습니다.");
            }
        if (groups.Count > 1 && unassignedQueue)
            throw new InvalidDataException($"접근로 {from}번의 {laneNumber}차로에 초기대기가 있습니다. " +
                "‘방향별 초기대기 편집’에서 관측한 이동 방향별 초기대기를 입력하세요.");
        return groups.Select(group => group.Routes).ToArray();

        static string Names(SignalThroughRoutes selected) => string.Join("·", ThroughMovements
            .Where(item => selected.HasFlag(item.Route)).Select(item => item.Route switch
            {
                SignalThroughRoutes.Left => "직진(좌)",
                SignalThroughRoutes.Right => "직진(우)",
                _ => "주 직진",
            }));

        static bool Overlaps(BranchInterval a, BranchInterval b, double offset) =>
            Math.Min(a.End, b.End + offset) - Math.Max(a.Start, b.Start + offset) > 1e-8;
    }

    internal static double GapAfter(BranchInterval[] windows, int index, double cycle) =>
        (index + 1 == windows.Length ? windows[0].Start + cycle : windows[index + 1].Start) - windows[index].End;

    internal sealed record BetaBranchCapacity(SignalThroughRoutes Route, double Green, double Capacity);
    internal sealed record BetaThroughSupply(double MainShare, double SharedDemand, IReadOnlyDictionary<SignalThroughRoutes, BetaBranchCapacity> Branches)
    {
        public double? MainMovementCapacity { get; init; }
        public BetaBranchCapacity? CommonBranch { get; init; }

        public BetaBranchCapacity? Movement(SignalThroughRoutes route) =>
            Branches.GetValueOrDefault(route) ?? (CommonBranch?.Route == route ? CommonBranch : null);
    }

    internal BetaThroughSupply GetBetaThroughSupply(SignalInput input, SignalApproach approach,
        IReadOnlyDictionary<SignalThroughRoutes, SignalVolume>? recorded, bool aggregateFileDemand)
    {
        var from = Legs.Single(leg => leg.Direction == approach.Direction).Id;
        if (aggregateFileDemand && BetaFoldsSeparatedSubphaseBranches(input, approach, from))
            return new(1, 0, new Dictionary<SignalThroughRoutes, BetaBranchCapacity>());
        var branches = BetaBranchCapacities(input, approach).ToDictionary(branch => branch.Route);
        if (approach.Through.Total > 0 && branches.Count == 1)
        {
            var (phase, stage) = Phases.Zip(input.Stages).Single(pair => pair.First.From == from && pair.First.IsMain);
            var branch = branches.Values.Single();
            var commonRoute = branch.Route == SignalThroughRoutes.Left ? SignalThroughRoutes.Right : SignalThroughRoutes.Left;
            var commonEnabled = commonRoute == SignalThroughRoutes.Left ? phase.LeftBranch : phase.RightBranch;
            var displayedCommonGreen = ExplicitBranchGreen(input, from, commonRoute);
            if (commonEnabled && (displayedCommonGreen == 0 || Math.Abs(displayedCommonGreen - stage.Green) < .01))
            {
                // In the aggregate calculation the main flow consumes the share of a lane
                // with a common-green branch. The separate branch keeps its own green for delay.
                var sharedSaturation = Branches.Where(mark => mark.From == from && mark.Routes.HasFlag(branch.Route | commonRoute))
                    .Sum(mark => SignalAnalysis.BaseSaturation(approach.Lanes[mark.Lane - 1].Width, approach.Grade));
                if (recorded is null)
                    branches[branch.Route] = branch with
                    {
                        Capacity = Math.Max(0, branch.Capacity - sharedSaturation * branch.Green / input.Cycle),
                    };
                else if (sharedSaturation > 0 && recorded.Count == 1 && recorded.TryGetValue(branch.Route, out var volume))
                {
                    // An unused common-green branch retains its marking on the shared lane when OD is applied.
                    var throughDemand = approach.Through.Equivalent(approach.Phf);
                    var separateDemand = volume.Equivalent(approach.Phf);
                    var mainSaturation = approach.Lanes.Where(lane => lane.Turns == SignalTurn.Through)
                        .Sum(lane => SignalAnalysis.BaseSaturation(lane.Width, approach.Grade));
                    var separateShare = separateDemand / (throughDemand + separateDemand);
                    var sharedReduction = sharedSaturation * separateShare;
                    var mainGreen = SignalAnalysis.EffectiveGreen(input, approach.Direction, SignalTurn.Through);
                    branches[branch.Route] = branch with
                    {
                        Capacity = Math.Max(0, branch.Capacity - sharedReduction * mainGreen / input.Cycle),
                    };
                    return new(1 - sharedReduction / mainSaturation, 0, branches);
                }
            }
        }
        var shared = recorded?.Where(pair => !branches.ContainsKey(pair.Key)).Sum(pair => pair.Value.Equivalent(approach.Phf)) ?? 0;
        if (shared == 0 || branches.Count == 0) return new(1, shared, branches);

        // When a branch has the same green duration as the main movement, the beta apportions the
        // through-lane capacity across the through movements according to their recorded demands.
        var mainDemand = approach.Through.Equivalent(approach.Phf) + shared;
        var total = approach.Through.Equivalent(approach.Phf) + recorded!.Values.Sum(volume => volume.Equivalent(approach.Phf));
        return new(mainDemand / total, shared, branches.ToDictionary(pair => pair.Key, pair =>
            pair.Value with { Capacity = pair.Value.Capacity * (recorded.GetValueOrDefault(pair.Key)?.Equivalent(approach.Phf) ?? 0) / total }));
    }

    internal bool BetaFoldsSeparatedSubphaseBranches(SignalInput input, SignalApproach approach, int from)
    {
        if (approach.Lanes.Any(lane => lane.Turns is not (SignalTurn.Left or SignalTurn.Through or SignalTurn.Right)))
            return false;
        var marks = Branches.Where(mark => mark.From == from).ToArray();
        if (marks.Length == 0 || marks.Any(mark => mark.Routes is not (SignalThroughRoutes.Left or SignalThroughRoutes.Right)) ||
            approach.Lanes.Count(lane => lane.Turns == SignalTurn.Through) <= marks.Length)
            return false;
        var (main, stage) = Phases.Zip(input.Stages).Single(pair => pair.First.From == from && pair.First.IsMain);
        var markedRoutes = marks.Aggregate(SignalThroughRoutes.None, (routes, mark) => routes | mark.Routes);
        if (main.LeftBranch != markedRoutes.HasFlag(SignalThroughRoutes.Left) ||
            main.RightBranch != markedRoutes.HasFlag(SignalThroughRoutes.Right))
            return false;
        return marks.Select(mark => mark.Routes).Distinct().All(route =>
                BranchIntervals(input, from, route).Length == 1 &&
                stage.BranchWindows(route == SignalThroughRoutes.Left).Any(window => window.Start > 0 && window.Start + window.Green < stage.Green));
    }

    internal BetaThroughSupply GetBetaThroughSupplyForReassignedRightLane(SignalInput input, SignalApproach approach,
        BetaBranchCapacity timed, IReadOnlyDictionary<SignalThroughRoutes, SignalVolume> recorded,
        double reassignedSaturation, double otherSaturation, bool retainsNominalService)
    {
        var common = timed.Route == SignalThroughRoutes.Left ? SignalThroughRoutes.Right : SignalThroughRoutes.Left;
        var mainDemand = approach.Through.Equivalent(approach.Phf);
        var timedDemand = recorded[timed.Route].Equivalent(approach.Phf);
        var commonDemand = recorded.GetValueOrDefault(common)?.Equivalent(approach.Phf) ?? 0;
        var totalDemand = mainDemand + commonDemand + timedDemand;
        var mainGreen = SignalAnalysis.EffectiveGreen(input, approach.Direction, SignalTurn.Through);
        // With an auxiliary lane or the applicable island assignment, the reassigned lane
        // retains nominal service for each active movement. Otherwise it divides service by demand.
        var from = Legs.Single(leg => leg.Direction == approach.Direction).Id;
        var sharedSaturation = commonDemand > 0 ? otherSaturation : MarkedThroughSaturation(approach, from, common);
        if (!retainsNominalService) sharedSaturation += reassignedSaturation;
        var totalSaturation = reassignedSaturation + otherSaturation;
        var unsharedSaturation = totalSaturation - sharedSaturation;
        var mainCapacity = (unsharedSaturation + sharedSaturation * mainDemand / totalDemand) * mainGreen / input.Cycle;
        var commonCapacity = commonDemand > 0
            ? ((retainsNominalService ? reassignedSaturation : 0) + sharedSaturation * commonDemand / totalDemand) * mainGreen / input.Cycle : 0;
        var timedCapacity = (unsharedSaturation + sharedSaturation * timedDemand / totalDemand) * timed.Green / input.Cycle;
        return new((mainCapacity + commonCapacity) * input.Cycle / (totalSaturation * mainGreen), commonDemand,
            new Dictionary<SignalThroughRoutes, BetaBranchCapacity> { [timed.Route] = timed with { Capacity = timedCapacity } })
        {
            MainMovementCapacity = mainCapacity,
            CommonBranch = commonDemand > 0 ? new(common, mainGreen, commonCapacity) : null,
        };
    }

    internal bool HasBranchOnlyPhase(int from, SignalThroughRoutes route) =>
        Phases.Any(phase => BranchOnlyPhaseIncludes(phase, from, route));

    internal static bool BranchOnlyPhaseIncludes(SignalFilePhase phase, int from, SignalThroughRoutes route) =>
        phase.From == from && phase.BranchOnly.HasFlag(route) ||
        phase.ConcurrentBranches().Any(concurrent => concurrent.From == from && concurrent.Routes.HasFlag(route));

    internal SignalThroughRoutes TerminalBranchChanges(SignalFilePhase phase, SignalStage stage)
    {
        if (!phase.IsMain) return SignalThroughRoutes.None;
        var routes = SignalThroughRoutes.None;
        foreach (var (route, _) in ThroughMovements.Skip(1))
        {
            // A full-length explicit window denotes a change at the end of green.
            // Ordinary common green is represented by an implicit window.
            var windows = stage.BranchWindows(route == SignalThroughRoutes.Left).ToArray();
            if (windows is [{ Start: 0 } window] && Math.Abs(window.Green - stage.Green) < 1e-8 &&
                !HasBranchOnlyPhase(phase.From, route))
                routes |= route;
        }
        return routes;
    }

    internal double ExplicitBranchGreen(SignalInput input, int from, SignalThroughRoutes route)
    {
        var intervals = Phases.Zip(input.Stages, (phase, stage) => DisplayedWindows(phase, stage, from, route)).ToArray();
        var totalGreen = intervals.Sum(windows => windows.Sum(window => window.Green));
        for (var index = 0; index < intervals.Length; index++)
        {
            var current = intervals[index].LastOrDefault();
            var next = intervals[(index + 1) % intervals.Length].FirstOrDefault();
            var stage = input.Stages[index];
            // A positive all-red interval breaks continuity in the KHCS branch calculation.
            if (stage.AllRed <= .0001 && current is not null && next is { Start: 0 } &&
                Math.Abs(current.Start + current.Green - stage.Green) < 1e-8)
                totalGreen += stage.Yellow;
        }
        return totalGreen;
    }

    internal IEnumerable<BetaBranchCapacity> BetaBranchCapacities(SignalInput input, SignalApproach approach)
    {
        var from = Legs.Single(leg => leg.Direction == approach.Direction).Id;
        var (phase, stage) = Phases.Zip(input.Stages).Single(pair => pair.First.From == from && pair.First.IsMain);
        foreach (var (route, _) in ThroughMovements.Skip(1))
        {
            var displayed = ExplicitBranchGreen(input, from, route);
            if (displayed == 0 && phase.KhcsUnservedMainBranches.HasFlag(route))
            {
                yield return new(route, 0, 0);
                continue;
            }
            if (displayed == 0 || Math.Abs(displayed - stage.Green) < .01) continue;
            var green = Math.Max(0, displayed - input.StartupLoss + input.Extension);
            var saturation = MarkedThroughSaturation(approach, from, route);
            if (green > 0 && saturation > 0)
                yield return new(route, green, saturation * green / input.Cycle);
        }
    }

    internal double BetaUnusedCommonBranchCapacity(SignalInput input, SignalApproach approach, SignalThroughRoutes route,
        IReadOnlyDictionary<SignalThroughRoutes, SignalVolume>? recorded, double mainGreen)
    {
        if (recorded?.Values.Any(volume => volume.Total > 0) == true) return 0;
        var leg = Legs.Single(item => item.Direction == approach.Direction);
        var phase = Phases.Single(item => item.From == leg.Id && item.IsMain);
        var commonEnabled = route == SignalThroughRoutes.Left ? phase.LeftBranch : phase.RightBranch;
        return commonEnabled && !phase.KhcsUnservedMainBranches.HasFlag(route) && ExplicitBranchGreen(input, leg.Id, route) == 0
            ? MarkedThroughSaturation(approach, leg.Id, route) * mainGreen / input.Cycle : 0;
    }

    private double MarkedThroughSaturation(SignalApproach approach, int from, SignalThroughRoutes route) =>
        Branches.Where(mark => mark.From == from && mark.Routes.HasFlag(route))
            .Sum(mark => SignalAnalysis.BaseSaturation(approach.Lanes[mark.Lane - 1].Width, approach.Grade));

    internal bool HasSeparateBranchLaneMarkings(int from) =>
        Branches.Count(mark => mark.From == from) == 2 &&
        Branches.Any(mark => mark.From == from && mark.Routes == SignalThroughRoutes.Left) &&
        Branches.Any(mark => mark.From == from && mark.Routes == SignalThroughRoutes.Right);

    internal IReadOnlyList<SignalFileMovementResult> MovementResults(SignalInput input, SignalResult result, bool compareBranchGreens = false,
        IReadOnlyDictionary<SignalDirection, IReadOnlyDictionary<SignalThroughRoutes, SignalVolume>>? recordedBranches = null)
    {
        var rows = new List<SignalFileMovementResult>();
        var manualExitRestrictions = !compareBranchGreens && Legs.Any(leg => !leg.HasExit);
        foreach (var approach in result.Approaches)
        {
            var leg = Legs.Single(leg => leg.Direction == approach.Direction);
            var left = approach.Groups.SingleOrDefault(group => group.Turns == SignalTurn.Left);
            var through = approach.Groups.SingleOrDefault(group => group.Turns == SignalTurn.Through && group.ThroughRoutes == SignalThroughRoutes.None);
            var right = approach.Groups.SingleOrDefault(group => group.RightTurn is not null);
            var inputs = input.Approaches.Single(a => a.Direction == approach.Direction);
            var recorded = recordedBranches?.GetValueOrDefault(inputs.Direction);
            var beta = compareBranchGreens ? approach.BetaBranchSupply ??
                GetBetaThroughSupply(input, inputs, recorded, aggregateFileDemand: recordedBranches is null) : null;
            var sharedDemand = beta?.SharedDemand ?? 0;
            if (left is not null) rows.Add(new(leg.Id, "LTOG", left.Demand, left.Capacity, left.Delay));
            SignalFileMovementResult? primaryThrough = null;
            if (through is not null)
                primaryThrough = new(leg.Id, "THOG", through.Demand, beta?.MainMovementCapacity ?? (sharedDemand > 0
                    ? through.Capacity * through.Demand / (through.Demand + sharedDemand) : through.Capacity),
                    through.BetaEmptyMainThroughDelay ?? through.Delay);
            else if (right?.MixedThrough is { } mixedThrough)
                primaryThrough = new(leg.Id, "THOG", mixedThrough.Demand, beta?.MainMovementCapacity ?? mixedThrough.Capacity,
                    mixedThrough.Delay.GetValueOrDefault());
            else if (right?.RightTurn?.Movements.SingleOrDefault(move => move.Turn == SignalTurn.Through) is { } sharedThrough)
                primaryThrough = new(leg.Id, "THOG", sharedThrough.Demand, sharedThrough.Capacity,
                    sharedThrough.AccessDelay ?? sharedThrough.UniformDelay + right.IncrementalDelay);
            var primaryIndex = rows.Count;
            if (primaryThrough is not null) rows.Add(primaryThrough);
            var closedRoutes = manualExitRestrictions ? ClosedExitMovements(leg).Through : SignalThroughRoutes.None;
            if (inputs.BranchDemand is not null || NeedsDirectionalThroughForClosure(leg.Id, closedRoutes))
            {
                var allowed = ThroughLaneSets(inputs, Branches.Where(mark => mark.From == leg.Id))
                    .Aggregate(SignalThroughRoutes.None, (all, lane) => all | lane.Routes);
                var throughGroups = approach.Groups.Where(group => group.ThroughRoutes != SignalThroughRoutes.None).ToArray();
                if (manualExitRestrictions)
                    allowed = throughGroups.Aggregate(allowed & ~closedRoutes, (all, group) => all | group.ThroughRoutes);
                foreach (var (route, code) in ThroughMovements.Where(item => allowed.HasFlag(item.Route)))
                {
                    var primary = route == SignalThroughRoutes.Main ? primaryThrough : null;
                    var flow = Math.Max(0, ThroughDemand(inputs, route).Equivalent(inputs.Phf) - (primary?.Demand ?? 0));
                    var capacity = 0d;
                    var weightedDelay = 0d;
                    foreach (var group in throughGroups.Where(group => group.ThroughRoutes.HasFlag(route)))
                    {
                        // Table 8-38 apportions a common-green capacity by flow. Without demand the
                        // direction shares of an unused lane group are displayed equally.
                        var share = group.Demand > 0 ? flow / group.Demand : 1d / BitOperations.PopCount((uint)group.ThroughRoutes);
                        var supplied = group.Capacity * share;
                        capacity += supplied;
                        weightedDelay += supplied * group.Delay;
                    }
                    var delay = capacity > 0 ? weightedDelay / capacity : 0;
                    if (primary is null)
                        rows.Add(new(leg.Id, code, flow, capacity, delay));
                    else
                    {
                        var total = primary.Demand + flow;
                        rows[primaryIndex] = new(leg.Id, code, total, primary.Capacity + capacity,
                            total > 0 ? (primary.Demand * primary.Delay + flow * delay) / total : primary.Delay);
                    }
                }
            }
            var throughGroup = through ?? (right?.MixedThrough is not null ? right : null);
            if (throughGroup is not null && inputs.BranchDemand is null)
            {
                // A beta file can retain branch indicators with no calculated branch flow or capacity.
                var rawThrough = Movements.SingleOrDefault(move => move.From == leg.Id && move.Kind == "T");
                var secondary = rawThrough is not null ? SecondaryExit(leg, rawThrough.To) : null;
                foreach (var (route, code) in ThroughMovements.Skip(1))
                {
                    var kind = route == SignalThroughRoutes.Left ? "TL" : "TR";
                    if (secondary != kind && !Branches.Any(branch => branch.From == leg.Id && branch.Routes.HasFlag(route))) continue;
                    var branch = beta?.Movement(route);
                    var branchGreen = branch?.Green ?? throughGroup.Green;
                    var delay = throughGroup.BetaBranchDelays?.GetValueOrDefault(route) ??
                        (.5 * result.Cycle * Math.Pow(1 - branchGreen / result.Cycle, 2) + throughGroup.IncrementalDelay);
                    var branchDemand = recorded?.GetValueOrDefault(route)?.Equivalent(inputs.Phf) ?? 0;
                    var throughDemand = through?.Demand ?? throughGroup.MixedThrough!.Demand;
                    var throughCapacity = through?.Capacity ?? throughGroup.MixedThrough!.Capacity;
                    var capacity = branch?.Capacity ?? (branchDemand > 0 ? throughCapacity * branchDemand / (throughDemand + sharedDemand) : 0);
                    if (compareBranchGreens && branch is null && throughDemand == 0)
                        capacity = Math.Max(capacity, BetaUnusedCommonBranchCapacity(input, inputs, route, recorded, throughGroup.Green));
                    rows.Add(new(leg.Id, code, branchDemand, capacity, delay));
                }
            }
            if (right is null) continue;
            var movements = right.RightTurn!.Movements;
            var green = movements[^1];
            double MovementDelay(SignalRightMovement move) => move.AccessDelay ?? move.UniformDelay + right.IncrementalDelay;
            rows.Add(new(leg.Id, "RTOG", green.Demand, compareBranchGreens ? green.KhcsDisplayedCapacity ?? green.Capacity : green.Capacity, MovementDelay(green)));
            if (right.RightTurn is { GreenOnly: true } or { Dedicated: true }) continue;
            var red = movements.Take(movements.Count - 1).Where(move => move.Turn == SignalTurn.Right).ToArray();
            var demand = red.Sum(move => move.Demand);
            var redDelay = demand > 0 ? red.Sum(move => move.Demand * MovementDelay(move)) / demand
                : compareBranchGreens ? MovementDelay(red[0]) : right.IncrementalDelay;
            rows.Add(new(leg.Id, "RTOR", demand, red.Sum(move => compareBranchGreens ? move.KhcsDisplayedCapacity ?? move.Capacity : move.Capacity), redDelay));
        }
        return rows;
    }

    private string? SecondaryExit(SignalFileLeg origin, int to)
    {
        var (_, _, _, left, right) = Exits(origin);
        return left == to ? "TL" : right == to ? "TR" : null;
    }

    internal SignalTurn KhcsExitFilter(SignalFileLeg origin, SignalApproach approach)
    {
        if (origin.KhcsFilteredExitTurns == SignalTurn.None) return SignalTurn.None;
        var exits = Exits(origin);
        var filter = SignalTurn.None;
        if (approach.Left.IsEmpty() && IsClosedExit(exits.Left)) filter |= SignalTurn.Left;
        if (approach.Through.IsEmpty() && IsClosedExit(exits.Through)) filter |= SignalTurn.Through;
        if (approach.Right.IsEmpty() && IsClosedExit(exits.Right)) filter |= SignalTurn.Right;
        return filter & origin.KhcsFilteredExitTurns;
    }

    internal SignalThroughRoutes KhcsBranchSummaryFilter(SignalFilePhase phase)
    {
        if (phase.KhcsFilteredBranchSummary == SignalThroughRoutes.None) return SignalThroughRoutes.None;
        var exits = Exits(Legs.Single(leg => leg.Id == phase.From));
        var filter = SignalThroughRoutes.None;
        if (IsClosedExit(exits.ThroughLeft)) filter |= SignalThroughRoutes.Left;
        if (IsClosedExit(exits.ThroughRight)) filter |= SignalThroughRoutes.Right;
        return filter & phase.KhcsFilteredBranchSummary;
    }

    private bool IsClosedExit(int? id) => Legs.Any(leg => leg.Id == id && !leg.HasExit);

    internal (int Left, int Through, int Right, int? ThroughLeft, int? ThroughRight) Exits(SignalFileLeg origin) => Exits(Legs, origin);

    internal static (int Left, int Through, int Right, int? ThroughLeft, int? ThroughRight) Exits(
        IReadOnlyList<SignalFileLeg> legs, SignalFileLeg origin)
    {
        var exits = legs.Where(leg => leg.Id != origin.Id)
            .Select(leg => (leg.Id, Angle: (leg.Clock - origin.Clock + 12) % 12 - 6))
            .OrderBy(exit => exit.Angle).ToArray();
        if (exits.Length == 5)
            return (exits[0].Id, exits[2].Id, exits[4].Id, exits[1].Id, exits[3].Id);
        var middle = exits[1..^1];
        var direct = middle.MinBy(exit => Math.Abs(exit.Angle));
        var branch = middle.Single(exit => exit.Id != direct.Id);
        return (exits[0].Id, direct.Id, exits[^1].Id, branch.Angle < direct.Angle ? branch.Id : null,
            branch.Angle > direct.Angle ? branch.Id : null);
    }

    public static SignalDirection DirectionAt(int clock) => clock switch
    {
        0 => SignalDirection.Southbound, 1 => SignalDirection.ExitClock1, 2 => SignalDirection.ExitClock2,
        3 => SignalDirection.Westbound, 4 => SignalDirection.ExitClock4, 5 => SignalDirection.ExitClock5,
        6 => SignalDirection.Northbound, 7 => SignalDirection.ExitClock7, 8 => SignalDirection.ExitClock8,
        9 => SignalDirection.Eastbound, 10 => SignalDirection.ExitClock10, 11 => SignalDirection.ExitClock11,
        _ => throw new InvalidDataException("5·6지 교차로의 접근로 방위를 확인하세요."),
    };
}

public static partial class SignalAnalysis
{
    private sealed record ThroughLaneSupply(int Number, SignalThroughRoutes Allowed, double Saturation, double Green,
        double Capacity, double Queue);
    private sealed record ThroughRouteDemand(SignalThroughRoutes Route, double Volume, double Equivalent);

    private static (SignalRightTurn.LaneUse Use, double Through, double GreenRight) AllocateRestrictedThroughRight(
        SignalInput input, SignalApproach approach, (SignalLane Lane, int Number, SignalThroughRoutes Routes)[] throughLanes,
        double main, double right, double sharedSaturation)
    {
        var availableRoutes = throughLanes.Aggregate(SignalThroughRoutes.Main, (routes, lane) => routes | lane.Routes);
        var demands = SignalFiveLegGeometry.ThroughMovements.Where(item => availableRoutes.HasFlag(item.Route))
            .Select(item => (item.Route, Demand: SignalFiveLegGeometry.ThroughDemand(approach, item.Route).Equivalent(approach.Phf))).ToArray();
        var activeRoutes = demands.Where(item => item.Demand > 0).Aggregate(0u, (routes, item) => routes | (uint)item.Route);
        var laneSupply = throughLanes.Select(lane => (lane.Routes, Saturation: BaseSaturation(lane.Lane.Width, approach.Grade))).ToArray();
        if (right == 0) return (SignalRightTurn.LaneUse.ThroughOnly, SharedThrough(0), 0);
        if (main == 0) return (SignalRightTurn.LaneUse.RightOnly, 0, 0);
        if (approach.ProhibitRightOnRed)
        {
            var onShared = SharedThrough(right);
            return onShared > 1e-9 ? (SignalRightTurn.LaneUse.Shared, onShared, right) : (SignalRightTurn.LaneUse.RightOnly, 0, 0);
        }

        var cycle = input.Cycle;
        var times = SignalRightTurn.GetTimes(input, approach);
        var storage = approach.RightTiming!.StorageMetres;
        double GreenRight(double through) => SignalRightTurn.GreenRightDemand(cycle, through, right, storage);
        bool IsUnblocked(double through, double greenRight) =>
            SignalRightTurn.IsUnblocked(cycle, times, through, greenRight, right, sharedSaturation, storage);

        var high = SharedThrough(0);
        var initialGreen = GreenRight(high);
        if (IsUnblocked(high, initialGreen)) return (SignalRightTurn.LaneUse.Separate, high, 0);
        if (SharedThrough(initialGreen) == high) return (SignalRightTurn.LaneUse.Shared, high, initialGreen);

        // Green right-turn demand rises as the shared through queue reaches the storage limit.
        // The through assignment decreases with that demand, so there is one fixed point.
        var low = 0d;
        for (var step = 0; step < 64 && high - low > 1e-8; step++)
        {
            var middle = low + (high - low) / 2;
            if (middle > SharedThrough(GreenRight(middle))) high = middle;
            else low = middle;
        }
        var straight = low + (high - low) / 2;
        var green = GreenRight(straight);
        return IsUnblocked(straight, green) ? (SignalRightTurn.LaneUse.Separate, SharedThrough(0), 0) :
            (SignalRightTurn.LaneUse.Shared, straight, green);

        double SharedThrough(double greenRight)
        {
            var active = activeRoutes;
            var lanes = laneSupply.ToList();
            var rightLoad = 1.2 * greenRight;

            // Fix the most heavily loaded branch group before balancing the remaining lanes.
            while ((active & (uint)SignalThroughRoutes.Main) != 0)
            {
                var fixedBranches = SignalThroughRoutes.None;
                var mainLoad = rightLoad / sharedSaturation;
                var branchLoad = 0d;
                for (var subset = active; subset != 0; subset = (subset - 1) & active)
                {
                    var routes = (SignalThroughRoutes)subset;
                    var load = demands.Where(item => routes.HasFlag(item.Route)).Sum(item => item.Demand);
                    var saturation = lanes.Where(lane => (lane.Routes & routes) != 0).Sum(lane => lane.Saturation);
                    if (routes.HasFlag(SignalThroughRoutes.Main))
                        mainLoad = Math.Max(mainLoad, (load + rightLoad) / (saturation + sharedSaturation));
                    else if (load / saturation > branchLoad)
                    {
                        branchLoad = load / saturation;
                        fixedBranches = routes;
                    }
                }
                if (branchLoad <= mainLoad)
                {
                    var onShared = Math.Clamp(mainLoad * sharedSaturation - rightLoad, 0, main);
                    return main - onShared <= 1e-12 * main ? main : onShared;
                }
                active &= ~(uint)fixedBranches;
                lanes.RemoveAll(lane => (lane.Routes & fixedBranches) != 0);
            }
            return 0;
        }
    }

    private static IEnumerable<CapacityRow> BranchThroughCapacity(SignalInput input, SignalApproach approach, bool includeMain = true,
        double mainFraction = 1, SignalThroughRoutes closedRoutes = SignalThroughRoutes.None)
    {
        var geometry = input.FiveLegGeometry!;
        var origin = geometry.Legs.Single(leg => leg.Direction == approach.Direction).Id;
        var marks = geometry.Branches.Where(branch => branch.From == origin);
        var green = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
        var intervals = new[] { SignalThroughRoutes.Left, SignalThroughRoutes.Right }
            .ToDictionary(route => route, route => geometry.BranchIntervals(input, origin, route));
        SignalFiveLegGeometry.BranchInterval[]? LaneIntervals(SignalThroughRoutes routes) => routes switch
        {
            SignalThroughRoutes.Left | SignalThroughRoutes.Right => intervals[SignalThroughRoutes.Left],
            _ => intervals.GetValueOrDefault(routes),
        };
        double LaneGreen(SignalThroughRoutes routes) => LaneIntervals(routes) is { Length: > 0 } windows
            ? windows.Sum(window => window.Length) : green;
        var lanes = SignalFiveLegGeometry.ThroughLaneSets(approach, marks)
            .Select(row => (row.Lane, row.Number, Routes: row.Routes & ~closedRoutes))
            .Where(row => row.Routes != SignalThroughRoutes.None)
            .SelectMany(row =>
            {
                var saturation = BaseSaturation(row.Lane.Width, approach.Grade);
                return geometry.ThroughLaneGreenGroups(input, approach, origin, row.Number, row.Routes, row.Lane).Select(routes =>
                {
                    var laneGreen = LaneGreen(routes);
                    return new ThroughLaneSupply(row.Number, routes, saturation, laneGreen,
                        saturation * laneGreen / input.Cycle, row.Lane.BranchQueue?.For(routes) ?? row.Lane.Queue);
                });
            }).ToList();
        var demands = SignalFiveLegGeometry.ThroughMovements.Where(item => includeMain || item.Route != SignalThroughRoutes.Main).Select(item =>
        {
            var volume = SignalFiveLegGeometry.ThroughDemand(approach, item.Route);
            var fraction = item.Route == SignalThroughRoutes.Main ? mainFraction : 1;
            return new ThroughRouteDemand(item.Route, fraction * volume.Total, fraction * volume.Equivalent(approach.Phf));
        }).ToArray();
        var available = demands.Where(demand => demand.Volume > 0)
            .Aggregate(SignalThroughRoutes.None, (routes, demand) => routes | demand.Route);

        // At equal utilization, every set of routes needs enough capacity in its eligible lanes.
        // The highest demand/capacity cut fixes the utilization of its lanes. None of those lanes
        // has spare capacity at that level for the remaining routes, which are solved separately.
        while (available != SignalThroughRoutes.None)
        {
            var bottleneck = SignalThroughRoutes.None;
            var highest = double.NegativeInfinity;
            for (var subset = (uint)available; subset != 0; subset = (subset - 1) & (uint)available)
            {
                var routes = (SignalThroughRoutes)subset;
                var supply = lanes.Where(lane => (lane.Allowed & routes) != 0).Sum(lane => lane.Capacity);
                var ratio = demands.Where(demand => routes.HasFlag(demand.Route)).Sum(demand => demand.Equivalent) / supply;
                if (ratio > highest + 1e-12 ||
                    (Math.Abs(ratio - highest) <= 1e-12 && BitOperations.PopCount(subset) < BitOperations.PopCount((uint)bottleneck)))
                {
                    bottleneck = routes;
                    highest = ratio;
                }
            }
            var group = lanes.Where(lane => (lane.Allowed & bottleneck) != 0).ToArray();
            yield return Row(bottleneck, group);
            available &= ~bottleneck;
            lanes.RemoveAll(lane => (lane.Allowed & bottleneck) != 0);
        }

        // Unused lanes have capacity but no observed movement split.
        foreach (var group in lanes.GroupBy(lane => lane.Allowed))
            yield return Row(group.Key, group.ToArray());

        CapacityRow Row(SignalThroughRoutes routes, ThroughLaneSupply[] group)
        {
            var saturation = group.Sum(lane => lane.Saturation);
            var demand = demands.Where(item => routes.HasFlag(item.Route)).ToArray();
            var flow = demand.Sum(item => item.Equivalent);
            var capacity = group.Sum(lane => lane.Capacity);
            var queue = group.Sum(lane => lane.Queue);
            double? uniform = null;
            double? uniformAtSaturation = null;
            if (LaneIntervals(routes) is { Length: > 1 } windows)
            {
                uniform = BranchUniformDelay(windows, input.Cycle, Math.Min(flow, capacity), saturation);
                // Table 8-7 uses uniform delay at capacity while the initial queue persists.
                // Compute that value across the actual entry windows of a repeating phase.
                if (queue > 0)
                    uniformAtSaturation = flow >= capacity ? uniform : BranchUniformDelay(windows, input.Cycle, capacity, saturation);
            }
            // Validated timed lanes use precisely the same green windows for all their eligible routes.
            return new(SignalTurn.Through, group.Select(lane => lane.Number).ToArray(), demand.Sum(item => item.Volume),
                flow, group[0].Green, saturation, capacity, queue, Uniform: uniform,
                UniformAtSaturation: uniformAtSaturation, ThroughRoutes: routes);
        }
    }

    private static double BranchUniformDelay(SignalFiveLegGeometry.BranchInterval[] windows, double cycle, double arrivals, double saturation)
    {
        var gaps = Enumerable.Range(0, windows.Length)
            .Select(index => SignalFiveLegGeometry.GapAfter(windows, index, cycle)).ToArray();
        if (arrivals == 0)
            return gaps.Sum(gap => gap * gap) / (2 * cycle);

        // Continue the residual queue through each green and red. A cycle run from an empty
        // queue finds the periodic starting queue because arrivals are capped at cycle capacity.
        var startingQueue = RunCycle(0).Queue;
        return RunCycle(startingQueue).Area / (arrivals * cycle);

        (double Queue, double Area) RunCycle(double queue)
        {
            var area = 0d;
            var drain = saturation - arrivals;
            for (var i = 0; i < windows.Length; i++)
            {
                var timeToClear = Math.Min(windows[i].Length, queue / drain);
                area += timeToClear * (queue - drain * timeToClear / 2);
                queue = Math.Max(0, queue - drain * windows[i].Length);
                area += gaps[i] * (queue + arrivals * gaps[i] / 2);
                queue += arrivals * gaps[i];
            }
            return (queue, area);
        }
    }
}

public static partial class SignalFiles
{
    private static int BranchSignalMask(SignalThroughRoutes routes) =>
        (routes.HasFlag(SignalThroughRoutes.Left) ? 16 : 0) | (routes.HasFlag(SignalThroughRoutes.Right) ? 32 : 0);

    private static SignalInput ReadFiveLeg(Dictionary<string, string> information, Dictionary<string, List<string[]>> sections,
        Dictionary<int, string[]> approaches, Dictionary<int, string[]> legs, Dictionary<int, string[]> volumes,
        Dictionary<int, string[]> phases)
    {
        if (legs.Count != approaches.Count || phases.Count < legs.Count || phases.Count > 12 ||
            (information.TryGetValue("LegCount", out var declaredLegs) && Integer(declaredLegs) != legs.Count) ||
            !approaches.Keys.ToHashSet().SetEquals(volumes.Keys))
            throw Bad("5·6지 교차로의 갈래, 교통량과 현시 연결을 확인하세요.");

        var fileLegs = approaches.Select(pair =>
        {
            var (id, row) = pair;
            var leg = IntegerAt(row, 45);
            var clock = Integer(row[14]);
            if (!legs.TryGetValue(leg, out var legRow) || Integer(legRow[1]) != clock)
                throw Bad("5·6지 교차로의 갈래와 접근로 방향이 일치하지 않습니다.");
            return new SignalFileLeg(id, clock, SignalFiveLegGeometry.DirectionAt(clock))
            {
                HasEntry = Flag(legRow[3]), HasExit = Flag(legRow[4]),
            };
        }).ToArray();
        var directions = fileLegs.ToDictionary(leg => leg.Id, leg => leg.Direction);
        var closedEntryIds = fileLegs.Where(leg => !leg.HasEntry).Select(leg => leg.Id).ToHashSet();
        var closedExitIds = fileLegs.Where(leg => !leg.HasExit).Select(leg => leg.Id).ToHashSet();
        var destinations = fileLegs.ToDictionary(leg => leg.Id, leg => SignalFiveLegGeometry.Exits(fileLegs, leg));
        var filteredTurns = new Dictionary<int, SignalTurn>();
        var filteredBranches = new Dictionary<int, SignalThroughRoutes>();

        var lanes = approaches.Keys.ToDictionary(id => id, _ => new SortedDictionary<int, SignalLane>());
        var auxiliaryLanes = new Dictionary<int, (int Number, double Length)>();
        var branches = new List<SignalFileBranch>();
        foreach (var row in sections["Lanes"])
        {
            Require(row, 9, "차로");
            var id = Integer(row[0]);
            var number = Integer(row[1]);
            var turn = Turns(row, 6, 7) | (Flag(row[8]) ? SignalTurn.Right : SignalTurn.None);
            var type = turn switch { SignalTurn.Left => 2, SignalTurn.Through => 4, SignalTurn.Through | SignalTurn.Right => 5, SignalTurn.Right => 6, _ => -1 };
            if (!lanes.TryGetValue(id, out var list) || Flag(row[5]) || type != Integer(row[2]) ||
                Flag(row[4]) && (turn != SignalTurn.Right || !auxiliaryLanes.TryAdd(id, (number, NumberAt(row, 12)))) ||
                !list.TryAdd(number, new(turn, Number(row[3]), NumberAt(row, 9))))
                throw Bad("5·6지 교차로의 차로 번호와 전용차로 조건을 확인하세요.");
            if (FlagAt(row, 10) || FlagAt(row, 11))
            {
                if (turn != SignalTurn.Through) throw Bad("분기 직진은 직진 차로에 지정해야 합니다.");
                branches.Add(new(id, number, FlagAt(row, 10), FlagAt(row, 11)));
            }
        }
        var filePhases = new Dictionary<int, SignalFilePhase>();
        var closedRightIds = destinations.Where(pair => closedEntryIds.Contains(pair.Key) ||
            closedExitIds.Contains(pair.Value.Right)).Select(pair => pair.Key).ToHashSet();
        var dedicatedRightLegs = approaches.Where(pair => IntegerAt(pair.Value, 32) == 2 ||
            (closedRightIds.Contains(pair.Key) && IntegerAt(pair.Value, 32) == 0 && FlagAt(pair.Value, 27)))
            .Select(pair => pair.Key).ToHashSet();
        var mainRightPhases = new HashSet<int>();
        foreach (var row in sections["PhaseMovements"])
        {
            Require(row, 9, "현시 이동");
            var number = Integer(row[0]);
            var id = Integer(row[1]);
            var mainTurns = Turns(row, 3, 4);
            var left = Flag(row[6]);
            var right = Flag(row[7]);
            var routes = (left ? SignalThroughRoutes.Left : SignalThroughRoutes.None) |
                (right ? SignalThroughRoutes.Right : SignalThroughRoutes.None);
            const SignalTurn main = SignalTurn.Left | SignalTurn.Through;
            if (mainTurns != SignalTurn.None && mainTurns != main && destinations.TryGetValue(id, out var exits))
            {
                var missing = main & ~mainTurns;
                if (missing == SignalTurn.Left ? closedExitIds.Contains(exits.Left) : closedExitIds.Contains(exits.Through))
                {
                    filteredTurns[id] = missing;
                    mainTurns = main;
                }
                else if (lanes[id].Values.All(lane => !lane.Turns.HasFlag(missing)))
                {
                    // A beta re-save omits a main movement that has no marked lane.
                    mainTurns = main;
                }
            }
            if (mainTurns == main && destinations.TryGetValue(id, out var mainExits))
            {
                var omitted = SignalThroughRoutes.None;
                if (!left && mainExits.ThroughLeft is int leftExit && closedExitIds.Contains(leftExit))
                    omitted |= SignalThroughRoutes.Left;
                if (!right && mainExits.ThroughRight is int rightExit && closedExitIds.Contains(rightExit))
                    omitted |= SignalThroughRoutes.Right;
                if (omitted != SignalThroughRoutes.None) filteredBranches[number] = omitted;
            }
            var isBranchOnly = mainTurns == SignalTurn.None && routes != SignalThroughRoutes.None;
            var rightOnly = mainTurns == SignalTurn.None && routes == SignalThroughRoutes.None && Flag(row[5]);
            if (!phases.ContainsKey(number) || !directions.ContainsKey(id) || Flag(row[2]) ||
                Flag(row[5]) && (isBranchOnly || !dedicatedRightLegs.Contains(id)) ||
                (!isBranchOnly && !rightOnly && mainTurns != (SignalTurn.Left | SignalTurn.Through)) || !LeftKindMatches(row[8], false))
                throw Bad("5·6지 교차로는 각 현시에 한 접근로의 보호 좌회전·직진이 있는 경우를 지원합니다.");
            if (!rightOnly && !isBranchOnly && Flag(row[5])) mainRightPhases.Add(number);
            var phaseRow = isBranchOnly ? new SignalFilePhase(number, id, false, false, routes)
                : new SignalFilePhase(number, id, left, right) { RightOnly = rightOnly };
            if (!filePhases.TryAdd(number, phaseRow))
            {
                var first = filePhases[number];
                if (first.RightOnly || rightOnly || first.From == id || first.ConcurrentBranches().Any(branch => branch.From == id) ||
                    (!isBranchOnly && first.IsMain))
                    throw Bad("한 현시에는 보호 좌회전·직진 본 현시를 하나만 지정할 수 있습니다.");
                if (!isBranchOnly)
                    filePhases[number] = new SignalFilePhase(number, id, left, right, ConcurrentBranch: new(first.From, first.BranchOnly))
                    {
                        AdditionalConcurrentBranches = first.ConcurrentBranch is null ? null : first.ConcurrentBranches().ToArray(),
                    };
                else if (first.ConcurrentBranch is null)
                    filePhases[number] = first with { ConcurrentBranch = new(id, routes) };
                else
                    filePhases[number] = first with { AdditionalConcurrentBranches = [.. first.AdditionalConcurrentBranches ?? [], new(id, routes)] };
            }
        }
        // KHCS can retain a main phase only in the segments when both main movements are unavailable.
        var unmarkedMainOrigins = lanes.Where(pair => pair.Value.Values.All(lane =>
            (lane.Turns & (SignalTurn.Left | SignalTurn.Through)) == SignalTurn.None))
            .Select(pair => pair.Key).ToHashSet();
        var noThroughLane = lanes.Where(pair => pair.Value.Values.All(lane => !lane.Turns.HasFlag(SignalTurn.Through)))
            .Select(pair => pair.Key).ToHashSet();
        if (closedEntryIds.Count > 0 || closedExitIds.Count > 0 || unmarkedMainOrigins.Count > 0)
        {
            var closedMainMovements = destinations.Where(pair => closedExitIds.Contains(pair.Value.Left) &&
                closedExitIds.Contains(pair.Value.Through)).Select(pair => pair.Key).ToHashSet();
            var suppressedBranchMasks = destinations.ToDictionary(pair => pair.Key, pair =>
                closedEntryIds.Contains(pair.Key) ? 48 :
                (pair.Value.ThroughLeft is int left && closedExitIds.Contains(left) ? 16 : 0) |
                (pair.Value.ThroughRight is int right && closedExitIds.Contains(right) ? 32 : 0));
            var missingMain = closedEntryIds.Concat(closedMainMovements).Concat(unmarkedMainOrigins)
                .Except(filePhases.Values.Where(phase => phase.IsMain).Select(phase => phase.From)).ToHashSet();
            foreach (var (number, index) in phases.Keys.Select((number, index) => (number, index)))
            {
                var existing = filePhases.GetValueOrDefault(number);
                if (existing is { RightOnly: true } && !unmarkedMainOrigins.Contains(existing.From)) continue;
                var indications = sections["PhaseSegments"].Where(row => row.Length >= 7 && Integer(row[0]) == index &&
                    Integer(row[2]) == 0 && Number(row[3]) > 0).SelectMany(row => row[4].Split(';', StringSplitOptions.RemoveEmptyEntries))
                    .Select(item => item.Split(':')).Where(item => item.Length == 2)
                    .Select(item => (From: Integer(item[0]), Mask: Integer(item[1])))
                    .GroupBy(item => item.From)
                    .ToDictionary(group => group.Key, group => group.Aggregate(0, (mask, item) => mask | item.Mask));
                // The beta can clear the right-turn movement type while retaining its signal plan.
                dedicatedRightLegs.UnionWith(indications.Where(item => (item.Value & 64) != 0 &&
                    closedRightIds.Contains(item.Key) && IntegerAt(approaches[item.Key], 32) == 0).Select(item => item.Key));
                if (existing is null && indications.Where(item => (item.Value & 124) != 0).ToArray() is [var right] &&
                    (right.Value & 124) == 64 && closedRightIds.Contains(right.Key) && dedicatedRightLegs.Contains(right.Key))
                {
                    filePhases.Add(number, new(number, right.Key, false, false) { RightOnly = true });
                    continue;
                }
                if (existing is { IsMain: true } && closedRightIds.Contains(existing.From) &&
                    dedicatedRightLegs.Contains(existing.From) && (indications.GetValueOrDefault(existing.From) & 64) != 0)
                    mainRightPhases.Add(number);
                var main = indications.Where(item => (item.Value & 12) == 12).ToArray();
                // With only a right lane, the beta can write the main phase as a right-arrow row.
                // The main indications in the segments distinguish it from a separate arrow phase.
                if (existing is { RightOnly: true })
                {
                    if (main is not [var originalOwner] || originalOwner.Key != existing.From) continue;
                    existing = null;
                }
                if (existing?.IsMain != true && main is [var owner] && missingMain.Remove(owner.Key))
                {
                    if ((owner.Value & 64) != 0) mainRightPhases.Add(number);
                    if (closedMainMovements.Contains(owner.Key))
                        filteredTurns[owner.Key] = filteredTurns.GetValueOrDefault(owner.Key) | SignalTurn.Left | SignalTurn.Through;
                    // With both main destinations closed, KHCS can list only the owner's straight branches.
                    var listedRoutes = existing?.From == owner.Key ? existing.BranchOnly : SignalThroughRoutes.None;
                    var omittedMask = owner.Value & suppressedBranchMasks[owner.Key] & ~BranchSignalMask(listedRoutes);
                    var otherBranches = existing?.ConcurrentBranches().ToList() ?? [];
                    if (existing is not null && existing.From != owner.Key)
                        otherBranches.Insert(0, new(existing.From, existing.BranchOnly));
                    existing = new(number, owner.Key, (owner.Value & 16) != 0 || listedRoutes.HasFlag(SignalThroughRoutes.Left),
                        (owner.Value & 32) != 0 || listedRoutes.HasFlag(SignalThroughRoutes.Right),
                        ConcurrentBranch: otherBranches.FirstOrDefault())
                    {
                        AdditionalConcurrentBranches = otherBranches.Count > 1 ? otherBranches.Skip(1).ToArray() : null,
                        KhcsFilteredBranchSummary = ((omittedMask & 16) != 0 ? SignalThroughRoutes.Left : SignalThroughRoutes.None) |
                            ((omittedMask & 32) != 0 ? SignalThroughRoutes.Right : SignalThroughRoutes.None),
                    };
                }
                var recovered = indications.Where(item => (item.Value & 76) == 0)
                    .Select(item => (item.Key, Mask: item.Value & (noThroughLane.Contains(item.Key)
                        ? 48 : suppressedBranchMasks.GetValueOrDefault(item.Key))))
                    .Where(item => item.Mask != 0)
                    .Select(item => new SignalBranchPhasePermission(item.Key,
                        ((item.Mask & 16) != 0 ? SignalThroughRoutes.Left : SignalThroughRoutes.None) |
                        ((item.Mask & 32) != 0 ? SignalThroughRoutes.Right : SignalThroughRoutes.None))).ToList();
                if (existing is null && main.Length == 0 && recovered.Count > 0)
                {
                    var first = recovered[0];
                    existing = new(number, first.From, false, false, first.Routes);
                    recovered.RemoveAt(0);
                }
                if (existing is null) continue;
                var concurrent = existing.ConcurrentBranches().ToList();
                foreach (var branch in recovered)
                {
                    if (branch.From == existing.From)
                    {
                        if (!existing.IsMain)
                            existing = existing with { BranchOnly = existing.BranchOnly | branch.Routes };
                        continue;
                    }
                    var position = concurrent.FindIndex(item => item.From == branch.From);
                    if (position < 0) concurrent.Add(branch);
                    else concurrent[position] = concurrent[position] with { Routes = concurrent[position].Routes | branch.Routes };
                }
                filePhases[number] = existing with
                {
                    ConcurrentBranch = concurrent.FirstOrDefault(),
                    AdditionalConcurrentBranches = concurrent.Count > 1 ? concurrent.Skip(1).ToArray() : null,
                };
            }
        }
        if (filePhases.Count != phases.Count)
            throw Bad("5·6지 교차로의 현시별 허용 이동을 확인하세요.");
        var phaseList = phases.Keys.Select(number => filePhases[number]).ToArray();
        if (!phaseList.Where(phase => phase.IsMain).Select(phase => phase.From)
            .Order().SequenceEqual(directions.Keys.Order()))
            throw Bad("5·6지 교차로는 접근로마다 보호 좌회전·직진 본 현시가 하나씩 필요합니다.");
        var separateRightLegs = phaseList.Where(phase => phase.RightOnly).Select(phase => phase.From).ToHashSet();
        // The beta may omit the right-turn flag on the main phase when right turns only use that phase.
        mainRightPhases.UnionWith(phaseList.Where(phase => phase.IsMain && dedicatedRightLegs.Contains(phase.From) &&
            !separateRightLegs.Contains(phase.From)).Select(phase => phase.Number));
        var branchWindows = ReadFiveLegSegments(sections, phases, phaseList, mainRightPhases, filteredBranches, noThroughLane);
        var movementRows = sections["Movements"].Select(row =>
        {
            Require(row, 9, "방향별 이동");
            return (Movement: new SignalFileMovement(Integer(row[0]), Integer(row[1]), row[2],
                Flag(row[3]), Number(row[4]), Number(row[5])), Phase: Integer(row[6]));
        });
        var movements = movementRows.GroupBy(row => (row.Movement.From, row.Movement.To)).Select(group =>
        {
            var first = group.First().Movement;
            if (group.Count() == 1) return first;
            var route = first.Kind switch { "TL" => SignalThroughRoutes.Left, "TR" => SignalThroughRoutes.Right, _ => SignalThroughRoutes.None };
            var seenPhases = new HashSet<int>();
            // KHCS repeats one OD demand for each phase that serves the movement.
            if (group.Any(row => row.Movement != first ||
                !seenPhases.Add(row.Phase) || !filePhases.TryGetValue(row.Phase, out var phase) ||
                !ServesMovement(phase)))
                throw Bad("5·6지 교차로의 이동 기종점이 중복되었습니다.");
            return first;

            bool ServesMovement(SignalFilePhase phase) => first.Kind == "R"
                ? dedicatedRightLegs.Contains(first.From) && phase.From == first.From &&
                    (phase.RightOnly || mainRightPhases.Contains(phase.Number))
                : route != SignalThroughRoutes.None && (SignalFiveLegGeometry.BranchOnlyPhaseIncludes(phase, first.From, route) ||
                    phase.From == first.From && (route == SignalThroughRoutes.Left ? phase.LeftBranch : phase.RightBranch));
        }).ToArray();

        var inputApproaches = approaches.Select(pair =>
        {
            var (id, row) = pair;
            var flow = volumes[id];
            var list = lanes[id];
            var prohibitRightOnRed = FlagAt(row, 18);
            var hasCrosswalk = FlagAt(row, 26);
            var dedicatedRight = dedicatedRightLegs.Contains(id);
            var closedEntry = closedEntryIds.Contains(id);
            var hasLeftLane = list.Values.Any(lane => lane.Turns.HasFlag(SignalTurn.Left));
            var hasRightLane = list.Values.Any(lane => lane.Turns.HasFlag(SignalTurn.Right));
            var rightFiltered = closedExitIds.Contains(destinations[id].Right) && IntegerAt(row, 32) == 0 &&
                !AnyNonzero(flow, 10, 11, 12);
            if (rightFiltered) filteredTurns[id] = filteredTurns.GetValueOrDefault(id) | SignalTurn.Right;
            var retainedRightGreen = NumberAt(row, 40);
            var rightAuxiliaryLength = NumberAt(row, 11);
            var islandLength = NumberAt(row, 20);
            var hasIsland = FlagAt(row, 36);
            var auxiliaryCount = IntegerAt(row, 34);
            var (auxiliaryNumber, auxiliaryLength) = auxiliaryLanes.GetValueOrDefault(id);
            if (list.Count == 0 || list.Count != Integer(row[4]) || !list.Keys.SequenceEqual(Enumerable.Range(1, list.Count)) ||
                Flag(row[6]) != hasCrosswalk || !Flag(row[7]) || !hasCrosswalk && !prohibitRightOnRed && !dedicatedRight ||
                (IntegerAt(row, 32) is not (1 or 2) && !((closedEntry || rightFiltered || !hasRightLane) && IntegerAt(row, 32) == 0)) ||
                !dedicatedRight && (FlagAt(row, 27) || retainedRightGreen != 0) ||
                (IntegerAt(row, 31) != 2 && !((closedEntry || !hasLeftLane ||
                    filteredTurns.GetValueOrDefault(id).HasFlag(SignalTurn.Left)) && IntegerAt(row, 31) == 0)) ||
                AnyNonzero(row, 10, 19, 33) || auxiliaryCount != (auxiliaryNumber > 0 ? 1 : 0) ||
                AnyNonzero(flow, 1, 2, 3))
                throw Bad("5·6지 교차로의 유턴, 연동, 부가차로 또는 우회전 신호 방식은 확인되지 않은 조건입니다.");
            var unassignedQueue = ImportApproachQueue(list, NumberAt(row, 12));
            SignalRightGeometry? rightGeometry = null;
            if (auxiliaryNumber > 0 || hasIsland && list.Last().Value.Turns.HasFlag(SignalTurn.Through))
            {
                if (dedicatedRight || !hasCrosswalk || auxiliaryNumber > 0 && auxiliaryNumber != list.Count ||
                    Math.Max(rightAuxiliaryLength, islandLength) <= 0)
                    throw Bad("5·6지 우회전 부가차로·교통섬의 길이와 차로 배치를 확인하세요.");
                var auxiliary = auxiliaryNumber > 0 ? list[auxiliaryNumber] : null;
                if (auxiliary is not null) list.Remove(auxiliaryNumber);
                var adjacent = list.Last();
                var shared = SignalTurn.Through | SignalTurn.Right;
                if (adjacent.Value.Turns != SignalTurn.Through && adjacent.Value.Turns != shared ||
                    branches.Any(mark => mark.From == id && mark.Lane == adjacent.Key))
                    throw Bad("5·6지 우회전 부가차로·교통섬에 인접한 직진 또는 직·우 차로를 확인하세요.");
                list[adjacent.Key] = adjacent.Value with { Turns = shared };
                rightGeometry = new(rightAuxiliaryLength, islandLength, auxiliary is null ? null : auxiliaryLength,
                    adjacent.Value.Turns == SignalTurn.Through, auxiliary?.Queue ?? 0,
                    auxiliary is not null && auxiliary.Width != adjacent.Value.Width ? auxiliary.Width : null);
            }
            var radius = OfficialFiveLegLeftRadius(fileLegs, id, NumberAt(row, 16));
            var opposing = new SignalKhcsOpposingLaneCounts(IntegerAt(row, 29), IntegerAt(row, 30));
            var arrival = NumberAt(row, 13);
            return new SignalApproach
            {
                Direction = directions[id], Name = string.IsNullOrWhiteSpace(row[3]) ? row[1] : row[3],
                Lanes = list.Values.ToArray(), Phf = Number(row[5]), Grade = Number(row[8]), LeftRadius = radius,
                UnassignedInitialQueue = unassignedQueue,
                GreenArrival = arrival != 0 || FlagAt(row, 44) ? arrival : null,
                OpposingLanes = opposing.Effective, LegacyRightBusLane = Flag(row[9]),
                KhcsOpposingLaneCounts = opposing is { Total: > 0, Through: 0 } ? null : opposing,
                ProhibitRightOnRed = prohibitRightOnRed,
                DedicatedRightSignal = dedicatedRight,
                KhcsRightSignalGreen = dedicatedRight && retainedRightGreen != 0 ? retainedRightGreen : null,
                KhcsExclusiveRightStorage = rightGeometry is null && (rightAuxiliaryLength != 0 || islandLength != 0 || hasIsland)
                    ? new(rightAuxiliaryLength, islandLength, hasIsland) : null,
                // The beta loader takes the analyzed demand from Volumes. Movements also carries split OD rows
                // for editing, and those rows do not add demand when the file is opened for analysis.
                Left = new(Number(flow[4]), Number(flow[5]), Number(flow[6])),
                Through = new(Number(flow[7]), Number(flow[8]), Number(flow[9])),
                Right = new(Number(flow[10]), Number(flow[11]), Number(flow[12])),
                RightTiming = hasCrosswalk ? new(NumberAt(row, 25), NumberAt(row, 24), rightGeometry?.StorageMetres ?? 0, rightGeometry) : null,
            };
        }).ToArray();
        double? StoredSetting(string key) => information.TryGetValue(key, out var value) && value.Length > 0 ? Number(value) : null;
        var storedStartupLoss = StoredSetting("StartupLostTime");
        var storedExtension = StoredSetting("ExtensionGreenTime");
        var survey = OfficialSurvey(information);
        var geometry = new SignalFiveLegGeometry(fileLegs.Select(leg => leg with
            { KhcsFilteredExitTurns = filteredTurns.GetValueOrDefault(leg.Id) }).ToArray(), movements, branches, phaseList)
        {
            KhcsDefaultStartupLossMarker = storedStartupLoss is <= 0 ? storedStartupLoss : null,
            KhcsDefaultExtensionMarker = storedExtension is <= 0 ? storedExtension : null,
        };
        // The beta rebuilds enabled OD rows on open from the destinations and permitted movements.
        var enabledMovements = movements.Select(move => !move.Active && IsEnabledMovement(move)
            ? move with { Active = true } : move).ToArray();
        var input = new SignalInput
        {
            CrossRoadA = OptionalRoadName(information.GetValueOrDefault("CrossRoadA")),
            CrossRoadB = OptionalRoadName(information.GetValueOrDefault("CrossRoadB")),
            CrossRoadC = OptionalRoadName(information.GetValueOrDefault("CrossRoadC")),
            Name = information.GetValueOrDefault("IntersectionName", ""), Surveyor = information.GetValueOrDefault("SurveyorName", ""),
            Analyst = information.GetValueOrDefault("AnalystName", ""), SurveyDate = OfficialDate(information.GetValueOrDefault("SurveyDate", "")),
            AnalysisDate = OfficialDate(information.GetValueOrDefault("AnalyzedAt", "")),
            SurveyWindow = survey,
            Hour = SurveyHour(survey),
            StartupLoss = storedStartupLoss is > 0 ? storedStartupLoss.Value : SignalInput.DefaultStartupLoss,
            Extension = storedExtension is > 0 ? storedExtension.Value : SignalInput.DefaultExtension,
            Approaches = inputApproaches,
            Stages = phases.Select((pair, index) => new SignalStage
            {
                Green = Number(pair.Value[1]), Yellow = Number(pair.Value[2]), AllRed = Number(pair.Value[3]),
                Permissions = phaseList[index].RightOnly ? [new(directions[phaseList[index].From], SignalTurn.Right)] : phaseList[index].IsMain
                    ? [new(directions[phaseList[index].From], SignalTurn.Left | SignalTurn.Through |
                        (mainRightPhases.Contains(phaseList[index].Number) ? SignalTurn.Right : SignalTurn.None))] : [],
                ThroughLeftWindow = branchWindows[index].Left.FirstOrDefault(),
                ThroughRightWindow = branchWindows[index].Right.FirstOrDefault(),
                AdditionalThroughLeftWindows = Additional(branchWindows[index].Left),
                AdditionalThroughRightWindows = Additional(branchWindows[index].Right),
                ConcurrentLeftWindows = branchWindows[index].ConcurrentLeft,
                ConcurrentRightWindows = branchWindows[index].ConcurrentRight,
            }).ToArray(),
            FiveLegGeometry = geometry with { Movements = enabledMovements },
        };
        var storedCycle = StoredSetting("CycleLength");
        CheckOfficialCycle(input, storedCycle is > 0 ? storedCycle.Value : input.Cycle);
        CheckStructure(input);
        SignalAnalysis.Validate(input, requireVolume: false, allowUnassignedQueue: true, allowUnusableSaturationFactors: true);
        return input;

        bool IsEnabledMovement(SignalFileMovement move)
        {
            var origin = fileLegs.FirstOrDefault(leg => leg.Id == move.From);
            if (origin is null) return false;
            var exits = geometry.Exits(origin);
            return move.Kind switch
            {
                "L" => move.To == exits.Left,
                "T" => move.To == exits.Through,
                "R" => move.To == exits.Right,
                "TL" => move.To == exits.ThroughLeft && PhaseAllowsBranch(SignalThroughRoutes.Left),
                "TR" => move.To == exits.ThroughRight && PhaseAllowsBranch(SignalThroughRoutes.Right),
                _ => false,
            };

            bool PhaseAllowsBranch(SignalThroughRoutes route) => geometry.HasBranchOnlyPhase(origin.Id, route) ||
                phaseList.Any(phase => phase.From == origin.Id && phase.IsMain &&
                    (route == SignalThroughRoutes.Left ? phase.LeftBranch : phase.RightBranch));
        }

        static SignalBranchWindow[]? Additional(SignalBranchWindow[] windows) => windows.Length > 1 ? windows[1..] : null;
    }

    private static double OfficialFiveLegLeftRadius(IReadOnlyList<SignalFileLeg> legs, int id, double radius)
    {
        var clock = legs.Single(leg => leg.Id == id).Clock;
        var leftAngle = legs.Where(leg => leg.Id != id).Min(leg => ((leg.Clock - clock + 12) % 12 - 6) * 30);
        return leftAngle is < 0 and >= -60 ? 20 : radius;
    }

    private static (SignalBranchWindow[] Left, SignalBranchWindow[] Right, SignalBranchWindow[]? ConcurrentLeft,
        SignalBranchWindow[]? ConcurrentRight)[] ReadFiveLegSegments(
        Dictionary<string, List<string[]>> sections, Dictionary<int, string[]> phases,
        IList<SignalFilePhase> plan, HashSet<int> mainRightPhases, IReadOnlyDictionary<int, SignalThroughRoutes> filteredBranches,
        IReadOnlySet<int> noThroughLane)
    {
        var times = new double[plan.Count, 3];
        var windows = new List<SignalBranchWindow>?[plan.Count, 4];
        var additionalWindows = new Dictionary<(int Phase, int From, int Bit), List<SignalBranchWindow>>();
        var terminalChanges = new int[plan.Count];
        var order = new int[plan.Count];
        var segmentKeys = new HashSet<(int Phase, int Segment)>();
        foreach (var row in sections["PhaseSegments"])
        {
            Require(row, 7, "현시 세부 구간");
            var phase = Integer(row[0]);
            var kind = Integer(row[2]);
            var duration = Number(row[3]);
            if (phase >= plan.Count || kind > 2 || Integer(row[1]) != order[phase]++ || duration < 0)
                throw Bad("5·6지 교차로의 세부 구간 순서와 시간을 확인하세요.");
            var phaseTimes = phases[plan[phase].Number];
            var roundedAllRed = IsKhcsRoundedAllRed(row, phaseTimes, kind, duration);
            if (duration == 0 && kind != 0 && !roundedAllRed)
                throw Bad("5·6지 교차로의 세부 구간 순서와 시간을 확인하세요.");
            var elapsed = times[phase, 0] + times[phase, 1] + times[phase, 2];
            var resavedClearance = roundedAllRed || kind == 0 && IsKhcsResavedClearance(phaseTimes, elapsed, duration);
            if (resavedClearance) kind = 2;
            if (kind == 0 && Flag(row[6]))
                throw Bad("5·6지 교차로의 녹색 현시 안에서 전적색이 별도로 운영됩니다.");
            if (kind == 0) segmentKeys.Add((phase, Integer(row[1])));
            var owner = plan[phase];
            var main = owner.IsMain;
            var expectedMask = owner.RightOnly ? 64 : main ? 12 | (mainRightPhases.Contains(owner.Number) ? 64 : 0)
                : BranchSignalMask(owner.BranchOnly);
            var concurrent = owner.ConcurrentBranch;
            var expectedConcurrentMask = concurrent is null ? 0 : BranchSignalMask(concurrent.Routes);
            var additional = owner.AdditionalConcurrentBranches;
            var originMask = 0;
            var concurrentMask = 0;
            foreach (var indication in row[4].Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var fields = indication.Split(':');
                if (fields.Length != 2) throw Bad("5·6지 교차로의 세부 신호 표시를 확인하세요.");
                var id = Integer(fields[0]);
                var mask = Integer(fields[1]);
                if (roundedAllRed ? mask != 1 : resavedClearance && mask is not (1 or 2))
                    throw Bad("5·6지 교차로의 전적색 세부 신호를 확인하세요.");
                if (kind != 0) continue;
                if (id == owner.From) originMask = mask;
                else if (id == concurrent?.From) concurrentMask = mask;
                else if (additional?.FirstOrDefault(branch => branch.From == id) is { } extra)
                {
                    var expected = BranchSignalMask(extra.Routes);
                    if ((mask & 124 & ~expected) != 0)
                        throw Bad("추가 동시 분기의 세부 녹색이 현시별 허용 이동과 일치하지 않습니다.");
                    if (duration > 0)
                        foreach (var bit in new[] { 16, 32 })
                        {
                            if ((mask & bit) == 0) continue;
                            var key = (phase, id, bit);
                            if (!additionalWindows.TryGetValue(key, out var intervals)) additionalWindows[key] = intervals = [];
                            TrackInterval(intervals);
                        }
                }
                else if ((mask & 124) != 0)
                    throw Bad("5·6지 교차로의 세부 신호가 허용 접근로와 일치하지 않습니다.");
            }
            if (kind == 0)
            {
                if ((main ? (originMask & 76) != expectedMask : owner.RightOnly ? (originMask & 124) != 64
                    : (originMask & 124 & ~expectedMask) != 0) ||
                    (concurrentMask & 124 & ~expectedConcurrentMask) != 0)
                    throw Bad("5·6지 교차로의 세부 녹색이 현시별 허용 이동과 일치하지 않습니다.");
                if (main && duration == 0 && Math.Abs(times[phase, 0] - Number(phaseTimes[1])) < 1e-8)
                    terminalChanges[phase] |= ~originMask & 48;
                if (duration > 0)
                {
                    TrackBranch(0, originMask, 16);
                    TrackBranch(1, originMask, 32);
                    TrackBranch(2, concurrentMask, 16);
                    TrackBranch(3, concurrentMask, 32);
                }
            }
            times[phase, kind] += duration;

            void TrackBranch(int branch, int mask, int bit)
            {
                if ((mask & bit) != 0) TrackInterval(windows[phase, branch] ??= []);
            }

            void TrackInterval(List<SignalBranchWindow> intervals)
            {
                var start = times[phase, 0];
                if (intervals.Count > 0 && Math.Abs(intervals[^1].Start + intervals[^1].Green - start) <= 1e-8)
                    intervals[^1] = new(intervals[^1].Start, start + duration - intervals[^1].Start);
                else
                    intervals.Add(new(start, duration));
            }
        }
        if (sections["PhaseSegments"].Count > 0)
            for (var phase = 0; phase < plan.Count; phase++)
                for (var kind = 0; kind < 3; kind++)
                    if (Math.Abs(times[phase, kind] - Number(phases[plan[phase].Number][kind + 1])) > .02)
                        throw Bad("5·6지 교차로의 현시와 세부 구간 시간 합이 일치하지 않습니다.");
        foreach (var row in sections["SegmentMovements"])
        {
            if (row is ["*", "1"]) continue;
            Require(row, 6, "세부 이동");
            var phase = Integer(row[0]);
            if (!segmentKeys.Contains((phase, Integer(row[1]))) ||
                row[4] is not ("L" or "T" or "TL" or "TR" or "R") || row[4] == "L" && !LeftKindMatches(row[5], false))
                throw Bad("5·6지 교차로의 세부 이동을 확인하세요.");
            var owner = plan[phase];
            var from = Integer(row[2]);
            var concurrent = owner.ConcurrentBranches().FirstOrDefault(branch => branch.From == from);
            var routes = from == owner.From ? owner.BranchOnly : concurrent?.Routes ?? SignalThroughRoutes.None;
            if (from != owner.From && concurrent is null)
                throw Bad("5·6지 교차로의 세부 이동에 허용된 접근로를 지정하세요.");
            if (row[4] == "R" && (from != owner.From || !owner.RightOnly && !mainRightPhases.Contains(owner.Number)))
                throw Bad("우회전 전용신호는 해당 접근로의 본 현시에서만 허용됩니다.");
            if (owner.RightOnly && row[4] != "R") throw Bad("우회전 전용 현시의 허용 이동을 확인하세요.");
            if (routes != SignalThroughRoutes.None &&
                !(row[4] == "TL" && routes.HasFlag(SignalThroughRoutes.Left) ||
                    row[4] == "TR" && routes.HasFlag(SignalThroughRoutes.Right)))
                throw Bad("분기 전용 현시에 허용된 직진 분기만 지정할 수 있습니다.");
        }
        for (var index = 0; index < plan.Count; index++)
        {
            var phase = plan[index];
            if (times[index, 0] == 0 || phase.AdditionalConcurrentBranches is not { } extra) continue;
            plan[index] = phase with
            {
                AdditionalConcurrentBranches = extra.Select(branch => branch with
                {
                    LeftWindows = AdditionalWindows(index, branch, SignalThroughRoutes.Left, 16),
                    RightWindows = AdditionalWindows(index, branch, SignalThroughRoutes.Right, 32),
                }).ToArray(),
            };
        }
        return plan.Select((phase, index) => (PartialWindows(index, 0, phase.LeftBranch || phase.BranchOnly.HasFlag(SignalThroughRoutes.Left)),
            PartialWindows(index, 1, phase.RightBranch || phase.BranchOnly.HasFlag(SignalThroughRoutes.Right)), ConcurrentWindows(index, 2, SignalThroughRoutes.Left),
            ConcurrentWindows(index, 3, SignalThroughRoutes.Right))).ToArray();

        SignalBranchWindow[]? AdditionalWindows(int phase, SignalBranchPhasePermission branch, SignalThroughRoutes route, int bit)
        {
            var intervals = additionalWindows.GetValueOrDefault((phase, branch.From, bit));
            if (branch.Routes.HasFlag(route) != (intervals is not null))
                throw Bad($"{phase + 1}현시의 추가 동시 분기 이동과 세부 녹색이 일치하지 않습니다.");
            return intervals is null || intervals is [{ Start: 0 } window] && Math.Abs(window.Green - times[phase, 0]) <= 1e-8
                ? null : intervals.ToArray();
        }

        SignalBranchWindow[]? ConcurrentWindows(int phase, int branch, SignalThroughRoutes route)
        {
            if (times[phase, 0] == 0) return null;
            var intervals = windows[phase, branch];
            if ((plan[phase].ConcurrentBranch?.Routes.HasFlag(route) == true) != (intervals is not null))
                throw Bad($"{phase + 1}현시의 동시 분기 허용 이동이 세부 구간 신호와 일치하지 않습니다.");
            return intervals is null || intervals is [{ Start: 0 } window] && Math.Abs(window.Green - times[phase, 0]) <= 1e-8
                ? null : intervals.ToArray();
        }

        SignalBranchWindow[] PartialWindows(int phase, int branch, bool enabled)
        {
            var intervals = windows[phase, branch];
            if (times[phase, 0] == 0) return [];
            var route = branch == 0 ? SignalThroughRoutes.Left : SignalThroughRoutes.Right;
            if (enabled != (intervals is not null))
            {
                var stage = plan[phase];
                if (enabled && stage.IsMain && !plan.Any(other => SignalFiveLegGeometry.BranchOnlyPhaseIncludes(other, stage.From, route)))
                    plan[phase] = stage with { KhcsUnservedMainBranches = stage.KhcsUnservedMainBranches | route };
                else if (!enabled && filteredBranches.GetValueOrDefault(stage.Number).HasFlag(route))
                    plan[phase] = stage with { KhcsFilteredBranchSummary = stage.KhcsFilteredBranchSummary | route };
                else if (!enabled && stage.IsMain && noThroughLane.Contains(stage.From))
                    // The beta keeps detailed signal intervals for a branch it omits from the movement summary.
                    plan[phase] = route == SignalThroughRoutes.Left ? stage with { LeftBranch = true } :
                        stage with { RightBranch = true };
                else
                    throw Bad($"{phase + 1}현시의 직진 분기 허용 설정과 세부 구간 신호가 일치하지 않습니다.");
            }
            var changedAtEnd = (terminalChanges[phase] & (branch == 0 ? 16 : 32)) != 0;
            return intervals is null || intervals is [{ Start: 0 } window] && Math.Abs(window.Green - times[phase, 0]) <= 1e-8 &&
                (plan[phase].BranchOnly != SignalThroughRoutes.None || !changedAtEnd &&
                    !plan.Any(other => SignalFiveLegGeometry.BranchOnlyPhaseIncludes(other, plan[phase].From, route)))
                ? [] : intervals.ToArray();
        }
    }

}
