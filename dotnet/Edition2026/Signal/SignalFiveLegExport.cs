namespace Khcm.Edition2026;

public static partial class SignalFiles
{
    public static void WriteOfficialFiveLeg(string path, SignalInput input)
    {
        if (input.FiveLegGeometry is not { } geometry)
            throw new InvalidDataException("접근로별 단독현시를 사용하는 5·6지 교차로를 선택하세요.");
        if (geometry.GuidePaths is { Count: > 0 })
            throw new InvalidDataException("KHCS에는 차로별 유도선 저장 항목이 없습니다. .khcm26으로 저장하거나 ‘KHCS 내보내기’에서 유도선을 제외하세요.");
        CheckFiveLegExchange(input, geometry);

        // The beta retains nonpositive markers in the file while calculating with the defaults.
        var officialSettings = input with
        {
            StartupLoss = input.StartupLoss == SignalInput.DefaultStartupLoss && geometry.KhcsDefaultStartupLossMarker is <= 0
                ? geometry.KhcsDefaultStartupLossMarker.Value : input.StartupLoss,
            Extension = input.Extension == SignalInput.DefaultExtension && geometry.KhcsDefaultExtensionMarker is <= 0
                ? geometry.KhcsDefaultExtensionMarker.Value : input.Extension,
        };
        var document = new SignalOfficialDocument(officialSettings, geometry.Legs.Count);
        void Section(string name) => document.Section(name);
        void Add(params object[] fields) => document.Add(fields);

        var legInputs = geometry.Legs.ToDictionary(leg => leg.Id, leg => input.Approaches.Single(a => a.Direction == leg.Direction));
        var destinations = geometry.Legs.ToDictionary(leg => leg.Id, geometry.Exits);
        var phaseNumbers = geometry.Phases.Select((phase, index) => (phase, Number: index + 1))
            .Where(p => p.phase.IsMain).ToDictionary(p => p.phase.From, p => p.Number);
        var branches = geometry.Branches.ToDictionary(branch => (branch.From, branch.Lane));
        Section("Legs");
        foreach (var leg in geometry.Legs) Add(leg.Id, leg.Clock, "", leg.HasEntry, leg.HasExit);
        Section("Approaches");
        foreach (var leg in geometry.Legs)
        {
            var a = legInputs[leg.Id];
            var rightGeometry = a.RightTiming?.Geometry;
            var label = SignalAnalysis.DirectionName(leg.Direction);
            var fields = Enumerable.Repeat<object>(0, 48).ToArray();
            fields[0] = leg.Id;
            fields[1] = label == "접근로" ? $"{(leg.Clock == 0 ? 12 : leg.Clock)}시" : label;
            fields[2] = "";
            fields[3] = a.Name;
            fields[4] = a.Lanes.Count + (rightGeometry?.AuxiliaryLaneMetres is null ? 0 : 1);
            fields[5] = a.Phf;
            fields[6] = a.RightTiming is not null;
            fields[7] = true;
            fields[8] = a.Grade;
            fields[9] = a.LegacyRightBusLane;
            fields[11] = rightGeometry?.AuxiliaryMetres ?? a.KhcsExclusiveRightStorage?.AuxiliaryMetres ?? 0;
            fields[12] = UnassignedQueueForKhcs(a) ?? (rightGeometry is null ? 0
                : a.Lanes.Sum(lane => lane.Queue) + rightGeometry.AuxiliaryInitialQueue);
            fields[13] = a.GreenArrival ?? 0;
            fields[14] = leg.Clock;
            fields[15] = a.GreenArrival.HasValue;
            fields[16] = a.LeftRadius;
            fields[18] = fields[42] = a.ProhibitRightOnRed;
            fields[20] = rightGeometry?.IslandMetres ?? a.KhcsExclusiveRightStorage?.IslandMetres ?? 0;
            fields[24] = a.RightTiming?.PedestrianGreenDuration ?? 0;
            fields[25] = a.RightTiming?.PedestrianGreenStart ?? -1;
            fields[26] = a.RightTiming is not null;
            fields[27] = a.DedicatedRightSignal;
            fields[29] = a.OpposingLanes;
            if (a.KhcsOpposingLaneCounts is { Total: >= 0, Through: >= 0 } opposing && opposing.Effective == a.OpposingLanes)
            {
                fields[29] = opposing.Total;
                fields[30] = opposing.Through;
            }
            var filtered = geometry.KhcsExitFilter(leg, a);
            fields[31] = filtered.HasFlag(SignalTurn.Left) ? 0 : 2;
            fields[32] = filtered.HasFlag(SignalTurn.Right) ? 0 : a.DedicatedRightSignal ? 2 : 1;
            fields[34] = rightGeometry?.AuxiliaryLaneMetres is null ? 0 : 1;
            fields[36] = rightGeometry is { IslandMetres: > 0 } || a.KhcsExclusiveRightStorage is { HasIsland: true };
            fields[38] = 2;
            fields[40] = a.DedicatedRightSignal ? a.KhcsRightSignalGreen ??
                SignalAnalysis.DisplayedGreen(input, a.Direction, SignalTurn.Right) : 0;
            fields[41] = true;
            fields[43] = a.LeftRadius > 0;
            fields[44] = a.GreenArrival.HasValue;
            fields[45] = leg.Id;
            Add(fields);
        }

        Section("Lanes");
        foreach (var leg in geometry.Legs)
        {
            var approach = legInputs[leg.Id];
            var rightGeometry = approach.RightTiming?.Geometry;
            for (var i = 0; i < approach.Lanes.Count; i++)
            {
                var lane = approach.Lanes[i];
                var branch = branches.GetValueOrDefault((leg.Id, i + 1));
                var mark = i == approach.Lanes.Count - 1 && rightGeometry is { ThroughMarking: true }
                    ? SignalTurn.Through : lane.Turns;
                var type = mark switch { SignalTurn.Left => 2, SignalTurn.Through => 4,
                    SignalTurn.Through | SignalTurn.Right => 5, _ => 6 };
                Add(leg.Id, i + 1, type, lane.Width, false, false, mark.HasFlag(SignalTurn.Left),
                    mark.HasFlag(SignalTurn.Through), mark.HasFlag(SignalTurn.Right), lane.Queue,
                    branch?.Left ?? false, branch?.Right ?? false, 0);
            }
            if (rightGeometry?.AuxiliaryLaneMetres is double length)
                Add(leg.Id, approach.Lanes.Count + 1, 6, rightGeometry.AuxiliaryLaneWidth ?? approach.Lanes[^1].Width,
                    true, false, false, false, true, rightGeometry.AuxiliaryInitialQueue, 0, 0, length);
        }
        Section("Volumes");
        foreach (var leg in geometry.Legs)
        {
            var a = legInputs[leg.Id];
            Add(leg.Id, 0, 0, 0, a.Left.Cars, a.Left.Heavy, a.Left.Buses, a.Through.Cars, a.Through.Heavy, a.Through.Buses,
                a.Right.Cars, a.Right.Heavy, a.Right.Buses);
        }
        Section("Phases");
        for (var i = 0; i < input.Stages.Count; i++)
        {
            var stage = input.Stages[i];
            Add(i + 1, stage.Green, stage.Yellow, stage.AllRed, legInputs[geometry.Phases[i].From].Name);
        }
        Section("PhaseMovements");
        for (var index = 0; index < geometry.Phases.Count; index++)
        {
            var phase = geometry.Phases[index];
            var main = phase.IsMain;
            var filtered = geometry.KhcsExitFilter(geometry.Legs.Single(leg => leg.Id == phase.From), legInputs[phase.From]);
            var filteredBranches = geometry.KhcsBranchSummaryFilter(phase);
            var left = main && !filtered.HasFlag(SignalTurn.Left);
            var through = main && !filtered.HasFlag(SignalTurn.Through);
            var right = AllowsRight(index, phase.From);
            var throughLeft = AllowsBranch(index, phase.From, left: true) && !filteredBranches.HasFlag(SignalThroughRoutes.Left);
            var throughRight = AllowsBranch(index, phase.From, left: false) && !filteredBranches.HasFlag(SignalThroughRoutes.Right);
            if (left || through || right || throughLeft || throughRight)
                Add(index + 1, phase.From, false, left, through, right, throughLeft, throughRight, "Protected");
            foreach (var concurrent in phase.ConcurrentBranches())
                Add(index + 1, concurrent.From, false, false, false, false, concurrent.Routes.HasFlag(SignalThroughRoutes.Left),
                    concurrent.Routes.HasFlag(SignalThroughRoutes.Right), "Protected");
        }

        var segments = CreateOfficialSegments(input, legInputs.Where(leg => leg.Value.RightTiming is not null)
            .ToDictionary(leg => leg.Key, leg => leg.Value.RightTiming!));
        bool AllowsRight(int index, int from) => input.Stages[index].For(legInputs[from].Direction).HasFlag(SignalTurn.Right);
        bool AllowsBranch(int index, int from, bool left, double? sample = null)
        {
            var phase = geometry.Phases[index];
            var route = left ? SignalThroughRoutes.Left : SignalThroughRoutes.Right;
            if (phase.ConcurrentBranch is { } concurrent && concurrent.From == from)
            {
                var overlap = left ? input.Stages[index].ConcurrentLeftWindows : input.Stages[index].ConcurrentRightWindows;
                return concurrent.Routes.HasFlag(route) && (sample is null || overlap is null ||
                    overlap.Any(window => sample >= window.Start && sample < window.Start + window.Green));
            }
            if (phase.AdditionalConcurrentBranches?.FirstOrDefault(branch => branch.From == from) is { } extra)
            {
                var overlap = left ? extra.LeftWindows : extra.RightWindows;
                return extra.Routes.HasFlag(route) && (sample is null || overlap is null ||
                    overlap.Any(window => sample >= window.Start && sample < window.Start + window.Green));
            }
            if (phase.From != from || phase.RightOnly) return false;
            if (phase.KhcsUnservedMainBranches.HasFlag(route)) return sample is null;
            var stage = input.Stages[index];
            if (phase.BranchOnly != SignalThroughRoutes.None ? !phase.BranchOnly.HasFlag(route)
                : !FiveLegMainShowsBranch(geometry, phase, stage, left)) return false;
            var windows = stage.BranchWindows(left);
            return sample is null || !windows.Any() || windows.Any(window => sample >= window.Start && sample < window.Start + window.Green);
        }
        bool SegmentAllowsBranch(OfficialSegment segment, int from, bool left)
        {
            var route = left ? SignalThroughRoutes.Left : SignalThroughRoutes.Right;
            if (segment.TerminalBranchChanges == SignalThroughRoutes.None)
                return AllowsBranch(segment.Phase, from, left, segment.SampleInPhase);
            if (from == geometry.Phases[segment.Phase].From && segment.TerminalBranchChanges.HasFlag(route))
                return false;
            return AllowsBranch(segment.Phase, from, left, Math.BitDecrement(segment.SampleInPhase));
        }
        Section("PhaseSegments");
        foreach (var segment in segments)
        {
            var phase = geometry.Phases[segment.Phase];
            int State(int id)
            {
                if ((id != phase.From && !phase.ConcurrentBranches().Any(branch => branch.From == id)) || segment.Kind == 2) return 1;
                if (segment.Kind == 1) return phase.RightOnly ? 1 : 2;
                var mask = (id == phase.From && phase.IsMain ? 12 : 0)
                    | (AllowsRight(segment.Phase, id) ? 64 : 0)
                    | (SegmentAllowsBranch(segment, id, left: true) ? 16 : 0)
                    | (SegmentAllowsBranch(segment, id, left: false) ? 32 : 0);
                return mask == 0 ? 1 : mask;
            }
            Add(segment.Phase, segment.Index, segment.Kind, segment.Seconds,
                string.Join(';', geometry.Legs.Select(leg => $"{leg.Id}:{State(leg.Id)}")), segment.Crosswalks, segment.Kind == 2);
        }
        Section("SegmentMovements");
        Add("*", 1);
        foreach (var segment in segments.Where(segment => segment.Kind == 0))
        {
            var phase = geometry.Phases[segment.Phase];
            var origin = phase.From;
            var exit = destinations[origin];
            if (phase.IsMain)
            {
                Add(segment.Phase, segment.Index, origin, exit.Left, "L", "Protected");
                Add(segment.Phase, segment.Index, origin, exit.Through, "T", "");
            }
            if (AllowsRight(segment.Phase, origin)) Add(segment.Phase, segment.Index, origin, exit.Right, "R", "");
            AddBranchMoves(origin);
            foreach (var concurrent in phase.ConcurrentBranches()) AddBranchMoves(concurrent.From);

            void AddBranchMoves(int from)
            {
                var exits = destinations[from];
                if (exits.ThroughLeft is int throughLeft && SegmentAllowsBranch(segment, from, left: true))
                    Add(segment.Phase, segment.Index, from, throughLeft, "TL", "");
                if (exits.ThroughRight is int throughRight && SegmentAllowsBranch(segment, from, left: false))
                    Add(segment.Phase, segment.Index, from, throughRight, "TR", "");
            }
        }
        Section("PedSegments");
        foreach (var segment in segments.Where(segment => segment.Kind == 0))
            Add(segment.Phase + 1, segment.Seconds, segment.Crosswalks);

        Section("Movements");
        foreach (var movement in FiveLegExchangeMovements(geometry, legInputs))
        {
            var number = phaseNumbers[movement.From];
            var phase = movement.Kind switch
            {
                "R" => Enumerable.Range(0, input.Stages.Count).FirstOrDefault(index => AllowsRight(index, movement.From), defaultValue: -1) + 1,
                "TL" or "TR" => Enumerable.Range(0, input.Stages.Count)
                    .FirstOrDefault(index => AllowsBranch(index, movement.From, left: movement.Kind == "TL"), defaultValue: number - 1) + 1,
                _ => number,
            };
            Add(movement.From, movement.To, movement.Kind, movement.Active, movement.Cars, movement.Heavy, phase, "Protected",
                legInputs[movement.From].DedicatedRightSignal ? "RightTurnSignal" : "RTOR");
        }
        document.Write(path);
    }

    internal static SignalInput ProjectFiveLegExchangeDemand(SignalInput input, SignalFiveLegGeometry geometry)
    {
        CheckFiveLegExchange(input, geometry);
        var legInputs = geometry.Legs.ToDictionary(leg => leg.Id, leg => input.Approaches.Single(a => a.Direction == leg.Direction));
        return input with
        {
            Approaches = input.Approaches.Select(approach => approach with { BranchDemand = null }).ToArray(),
            FiveLegGeometry = geometry with
            {
                Movements = FiveLegExchangeMovements(geometry, legInputs).ToArray(),
                Branches = geometry.Branches.Select(branch => branch with { Main = false }).ToArray(),
                Phases = geometry.Phases.Zip(input.Stages, (phase, stage) => !phase.IsMain
                    ? phase : phase with
                    {
                        LeftBranch = FiveLegMainShowsBranch(geometry, phase, stage, left: true),
                        RightBranch = FiveLegMainShowsBranch(geometry, phase, stage, left: false),
                    }).ToArray(),
            },
        };
    }

    private static bool FiveLegMainShowsBranch(SignalFiveLegGeometry geometry, SignalFilePhase phase, SignalStage stage, bool left)
    {
        var exits = geometry.Exits(geometry.Legs.Single(leg => leg.Id == phase.From));
        var route = left ? SignalThroughRoutes.Left : SignalThroughRoutes.Right;
        return (left ? exits.ThroughLeft : exits.ThroughRight).HasValue &&
            (phase.KhcsUnservedMainBranches.HasFlag(route) || stage.BranchWindows(left).Any() || !geometry.HasBranchOnlyPhase(phase.From, route) &&
                !OmitsUnmarkedBranch(geometry, phase.From, route));
    }

    private static bool OmitsUnmarkedBranch(SignalFiveLegGeometry geometry, int from, SignalThroughRoutes route)
    {
        var left = route == SignalThroughRoutes.Left;
        var kind = left ? "TL" : "TR";
        return geometry.Movements.Any(move => move.From == from) &&
            !geometry.Movements.Any(move => move.From == from && move.Kind == kind) &&
            !geometry.Branches.Any(mark => mark.From == from && mark.Routes.HasFlag(route)) &&
            !geometry.Phases.Any(phase => phase.From == from && phase.IsMain && (left ? phase.LeftBranch : phase.RightBranch) ||
                SignalFiveLegGeometry.BranchOnlyPhaseIncludes(phase, from, route));
    }

    private static IEnumerable<SignalFileMovement> FiveLegExchangeMovements(SignalFiveLegGeometry geometry,
        IReadOnlyDictionary<int, SignalApproach> approaches, bool addMissing = false)
    {
        foreach (var leg in geometry.Legs)
        {
            var approach = approaches[leg.Id];
            if (!leg.HasEntry && approach.BranchDemand is null)
            {
                var retained = geometry.Movements.Where(move => move.From == leg.Id).ToArray();
                if (retained.Length > 0)
                {
                    foreach (var move in retained) yield return move;
                    continue;
                }
            }
            var exits = geometry.Exits(leg);
            yield return Standard(exits.Left, "L", approach.Left);
            yield return Standard(exits.Through, "T", approach.Through);
            if (exits.ThroughLeft is int left && (addMissing || approach.BranchDemand?.Left is not null ||
                !OmitsUnmarkedBranch(geometry, leg.Id, SignalThroughRoutes.Left)))
                yield return Branch(left, "TL", approach.BranchDemand?.Left);
            if (exits.ThroughRight is int right && (addMissing || approach.BranchDemand?.Right is not null ||
                !OmitsUnmarkedBranch(geometry, leg.Id, SignalThroughRoutes.Right)))
                yield return Branch(right, "TR", approach.BranchDemand?.Right);
            yield return Standard(exits.Right, "R", approach.Right);

            SignalFileMovement Movement(int to, string kind, SignalVolume volume) =>
                new(leg.Id, to, kind, true, volume.Cars, volume.Heavy);

            SignalFileMovement Standard(int to, string kind, SignalVolume volume) =>
                geometry.Movements.FirstOrDefault(move => move.From == leg.Id && move.Kind == kind) is { } recorded
                    ? recorded with { To = to } : Movement(to, kind, volume);

            SignalFileMovement Branch(int to, string kind, SignalVolume? entered) => entered is not null
                ? Movement(to, kind, entered)
                : geometry.Movements.FirstOrDefault(move => move.From == leg.Id && move.To == to && move.Kind == kind)
                    ?? new(leg.Id, to, kind, true, 0, 0);
        }
    }

    public static SignalInput AddMissingFiveLegMovements(SignalInput input)
    {
        if (input.FiveLegGeometry is not { } geometry)
            throw new InvalidDataException("5·6지 교차로의 기종점 기록을 선택하세요.");
        var approaches = geometry.Legs.ToDictionary(leg => leg.Id,
            leg => input.Approaches.Single(approach => approach.Direction == leg.Direction));
        var existing = geometry.Movements.Select(move => (move.From, move.To, move.Kind)).ToHashSet();
        var ordinary = geometry.Movements.Where(move => move.Kind is "L" or "T" or "R")
            .Select(move => (move.From, move.Kind)).ToHashSet();
        var added = FiveLegExchangeMovements(geometry, approaches, addMissing: true).Where(move => move.Kind is "L" or "T" or "R"
            ? !ordinary.Contains((move.From, move.Kind)) : !existing.Contains((move.From, move.To, move.Kind)));
        return input with { FiveLegGeometry = geometry with { Movements = [.. geometry.Movements, .. added] } };
    }

    private static void CheckFiveLegExchange(SignalInput input, SignalFiveLegGeometry geometry)
    {
        if (geometry.HasExplicitProtectedPlan)
            throw new InvalidDataException("접근로별 보호 이동을 지정한 5·6지 현시는 .khcm26 형식으로 저장하세요. KHCS 교환 형식의 지원 범위에 포함되지 않습니다.");
        if (input.Approaches.Any(approach => approach.RightTiming?.NoPedestrianConflict == true))
            throw new InvalidDataException("보행녹색 차단 없는 적색 우회전이 포함된 5·6지 교차로는 .khcm26 형식으로 저장하세요.");
        if (input.Approaches.Any(approach => approach.Lanes.Any(lane => lane.BranchQueue is not null)))
            throw new InvalidDataException("KHCS 파일은 차로별 초기대기 합계만 저장합니다. 방향별 직진 초기대기는 .khcm26으로 저장하세요.");
        CheckStructure(input);
        SignalAnalysis.Validate(input, requireVolume: false, allowUnassignedQueue: true);
        if (input.Approaches.Any(approach => approach.BranchDemand is { } demand &&
            (demand.Left.Buses > 0 || demand.Right.Buses > 0)))
            throw new InvalidDataException("KHCS 기종점 기록은 분기별 버스 대수를 저장할 수 없습니다. .khcm26 형식으로 저장하세요.");
        if (input.StartupLoss == 0 || input.Extension == 0)
            throw new InvalidDataException("KHCS 베타는 출발손실시간 또는 진행연장시간이 0초이면 기본값을 적용합니다. 0초로 계산하려면 자체 형식으로 저장하세요.");
        if (input.Approaches.Any(approach => approach.UpstreamSaturation.HasValue))
            throw new InvalidDataException("KHCS 파일에는 상류 포화도 직접 입력을 저장할 수 없습니다. .khcm26 형식으로 저장하세요.");
        if (input.Stages.Any(stage => stage.MinimumGreen != 0))
            throw new InvalidDataException("KHCS 파일에는 신호 최적화용 최소녹색을 저장할 수 없습니다. .khcm26 형식으로 저장하세요.");
        if (input.Approaches.Any(approach => approach.GreenArrival is double arrival && arrival != Math.Round(arrival, 3)))
            throw new InvalidDataException("5·6지 KHCS 교환 파일은 녹색신호 도착률을 0.000~1.000 범위의 소수 셋째 자리까지 보존합니다. 정밀한 원래 값은 .khcm26에 저장할 수 있습니다.");
        foreach (var leg in geometry.Legs)
        {
            var approach = input.Approaches.Single(item => item.Direction == leg.Direction);
            if (OfficialFiveLegLeftRadius(geometry.Legs, leg.Id, approach.LeftRadius) != approach.LeftRadius)
                throw new InvalidDataException($"접근로 {leg.Id}의 갈래 각도는 KHCS에서 좌회전 반경 20m를 적용합니다. 다른 반경은 자체 형식으로 저장하세요.");
            _ = UnassignedQueueForKhcs(approach);
            if (!leg.HasEntry || approach.BranchDemand is not null) continue;
            var exits = geometry.Exits(leg);
            foreach (var move in geometry.Movements.Where(move => move.From == leg.Id && move.Active &&
                move.Kind is ("TL" or "TR") && (move.Cars > 0 || move.Heavy > 0)))
            {
                var expected = move.Kind == "TL" ? exits.ThroughLeft : exits.ThroughRight;
                if (move.To != expected)
                    throw new InvalidDataException($"접근로 {move.From}에서 갈래 {move.To}로 가는 분기 수요가 현재 갈래 배치와 다릅니다. 기종점 기록의 진출로와 교통량을 확인하세요.");
            }
        }
    }
}
