namespace Khcm.Edition2026;

public static partial class SignalFiles
{
    public static bool KhcsRoundsTrafficVolume(SignalInput input)
    {
        return input.Approaches.SelectMany(a => new[] { a.UTurn, a.Left, a.Through, a.Right })
            .Any(v => KhcsRounds(v.Cars) || KhcsRounds(v.Heavy) || KhcsRounds(v.Buses)) ||
            input.Approaches.Any(a => a.BranchDemand is { } split &&
                (KhcsRounds(split.Left.Cars) || KhcsRounds(split.Left.Heavy) ||
                    KhcsRounds(split.Right.Cars) || KhcsRounds(split.Right.Heavy))) ||
            input.FiveLegGeometry?.Movements.Any(move => move.Kind is "TL" or "TR" &&
                (KhcsRounds(move.Cars) || KhcsRounds(move.Heavy))) == true;
    }

    public static bool KhcsRoundsInitialQueue(SignalInput input) =>
        input.Approaches.Any(a => KhcsRounds(a.UnassignedInitialQueue ?? 0) || a.Lanes.Any(lane => KhcsRounds(lane.Queue)) ||
            KhcsRounds(a.RightTiming?.Geometry?.AuxiliaryInitialQueue ?? 0));

    public static string? KhcsApproachPrecisionNotice(SignalInput input)
    {
        var fields = new List<string>();
        if (input.Approaches.Any(approach => approach.Phf != Math.Round(approach.Phf, 3)))
            fields.Add("PHF(소수 셋째 자리)");
        if (input.Approaches.Any(approach => approach.Grade != Math.Round(approach.Grade, 2)))
            fields.Add("접근로 경사(소수 둘째 자리)");
        if (input.Approaches.Any(approach => approach.Lanes.Any(lane => lane.Width != Math.Round(lane.Width, 2))))
            fields.Add("차로폭(소수 둘째 자리)");
        return fields.Count == 0 ? null : $"베타에서 재저장하면 다음 입력이 반올림됩니다. {string.Join(", ", fields)}";
    }

    public static string? KhcsTimingPrecisionNotice(SignalInput input)
    {
        static bool Changes(double seconds) => seconds != Math.Round(seconds, 2);
        static bool WindowChanges(SignalBranchWindow window) =>
            Math.Abs(window.Start - Math.Round(window.Start, 2)) > 1e-10 ||
            Math.Abs(window.Green - Math.Round(window.Green, 2)) > 1e-10;
        var fields = new List<string>();
        if (Changes(input.StartupLoss)) fields.Add("출발손실시간");
        if (Changes(input.Extension)) fields.Add("진행연장시간");
        if (input.Stages.Any(stage => Changes(stage.Green) || Changes(stage.Yellow) || Changes(stage.AllRed)))
            fields.Add("현시 시간");
        if (input.Stages.Any(stage => stage.BranchWindows(true).Concat(stage.BranchWindows(false))
            .Concat(stage.ConcurrentLeftWindows ?? []).Concat(stage.ConcurrentRightWindows ?? []).Any(WindowChanges)) ||
            input.FiveLegGeometry?.Phases.SelectMany(phase => phase.AdditionalBranchWindows()).Any(WindowChanges) == true)
            fields.Add("분기 녹색 시간");
        if (fields.Count == 0) return null;
        var notice = $"베타에서 재저장하면 {string.Join(", ", fields)}을 소수 둘째 자리로 반올림합니다.";
        if (input.Stages.Any(stage => stage.AllRed is > 0 and < .005))
            notice += " 0.005초 미만 전적색은 0초로 저장됩니다.";
        if (input.FiveLegGeometry is not null && (input.StartupLoss is > 0 and < .005 || input.Extension is > 0 and < .005))
            notice += " 0.005초 미만의 출발손실시간·진행연장시간은 0초로 저장되며, 베타가 다시 열 때 해당 항목에 기본값을 적용합니다.";
        return notice;
    }

    private static bool KhcsRounds(double value) => value != Math.Round(value, 2);

    public static void WriteOfficial(string path, SignalInput input)
    {
        if (input.Stages.SelectMany(stage => stage.PedestrianCrossings ?? []).GroupBy(direction => direction).Any(group => group.Count() > 1))
            throw new InvalidDataException("여러 현시에 지정한 보행녹색을 보존하려면 .khcm26 형식으로 저장하세요.");
        input = SignalCrosswalk.ResolveAssignedGreens(input);
        if (input.FiveLegGeometry is not null)
        {
            WriteOfficialFiveLeg(path, input);
            return;
        }
        CheckStructure(input);
        if (input.Approaches.Any(approach => approach.Lanes.Any(lane => lane.ThroughQueue.HasValue)))
            throw new InvalidDataException("KHCS 파일은 공용차로의 직진 초기대기를 별도로 보존할 수 없습니다. .khcm26 형식으로 저장하세요.");
        SignalAnalysis.Validate(SignalAnalysis.ForCardinalExchangeValidation(input), requireVolume: false, allowUnassignedQueue: true, allowExchangeOnlyPlans: true);
        if (input.Approaches.Count is not (3 or 4))
            throw new InvalidDataException("KHCS 내보내기는 3지·4지 교차로와 5·6지 단독현시를 지원합니다.");
        if (input.StartupLoss == 0 || input.Extension == 0)
            throw new InvalidDataException("KHCS 베타는 출발손실시간 또는 진행연장시간이 0초이면 기본값을 적용합니다. 0초로 계산하려면 자체 형식으로 저장하세요.");
        if (input.Approaches.Any(approach => approach.UpstreamSaturation.HasValue))
            throw new InvalidDataException("KHCS 파일에는 상류 포화도 직접 입력을 저장할 수 없습니다. .khcm26 형식으로 저장하세요.");
        if (input.Stages.Any(stage => stage.MinimumGreen != 0))
            throw new InvalidDataException("KHCS 파일에는 신호 최적화용 최소녹색을 저장할 수 없습니다. .khcm26 형식으로 저장하세요.");
        if (input.Approaches.Any(approach => approach.GreenArrival is double arrival && arrival != Math.Round(arrival, 3)))
            throw new InvalidDataException("KHCS 교환 파일은 녹색신호 도착률을 0.000~1.000 범위의 소수 셋째 자리까지 보존합니다. 정밀한 원래 값은 .khcm26에 저장할 수 있습니다.");

        static int Clock(SignalDirection direction) => direction switch
        {
            SignalDirection.Southbound => 0, SignalDirection.Westbound => 3,
            SignalDirection.Northbound => 6, SignalDirection.Eastbound => 9,
            _ => throw new InvalidDataException("동·서·남·북 접근로의 방위를 확인하세요."),
        };
        var legs = input.Approaches.OrderBy(a => Clock(a.Direction)).Select((a, index) =>
            (Id: index + 1, Clock: Clock(a.Direction), Approach: a)).ToArray();
        var rightGeometry = legs.ToDictionary(leg => leg.Id, leg => leg.Approach.RightTiming switch
        {
            { Geometry: { } geometry } => geometry,
            { StorageMetres: > 0 } timing => new SignalRightGeometry(timing.StorageMetres, 0, timing.StorageMetres, ThroughMarking: true),
            _ => null,
        });
        var byClock = legs.ToDictionary(leg => leg.Clock, leg => leg.Id);
        (SignalTurn Turn, string Code, int Offset)[] turns =
            [(SignalTurn.Left, "L", 3), (SignalTurn.Through, "T", 6), (SignalTurn.Right, "R", 9), (SignalTurn.UTurn, "U", 0)];
        var destinations = legs.ToDictionary(leg => leg.Id, leg => turns.Where(turn =>
            leg.Approach.Lanes.Any(lane => lane.Turns.HasFlag(turn.Turn))).ToDictionary(turn => turn.Turn, turn =>
            {
                if (!byClock.TryGetValue((leg.Clock + turn.Offset) % 12, out var destination))
                    throw new InvalidDataException($"{SignalAnalysis.DirectionName(leg.Approach.Direction)}의 {SignalAnalysis.TurnName(turn.Turn)}에 연결될 진출로가 없습니다.");
                return destination;
            }));

        var document = new SignalOfficialDocument(input, legs.Length);
        SignalTurn OfficialTurns(SignalStage stage, int id, SignalApproach approach)
        {
            var allowed = stage.For(approach.Direction);
            if (approach.CombinedLeft && allowed.HasFlag(SignalTurn.Through) &&
                stage.ImplicitCombinedLeft?.Contains(approach.Direction) == true)
                allowed &= ~SignalTurn.Left;
            var permissive = approach.PermissiveLeft || approach.CombinedLeft && allowed.HasFlag(SignalTurn.Through);
            return !permissive && !approach.DedicatedUTurnSignal && approach.UTurnTiming is not { IncludesProtectedLeft: false } &&
                destinations[id].ContainsKey(SignalTurn.UTurn) && allowed.HasFlag(SignalTurn.Left)
                ? allowed | SignalTurn.UTurn : allowed;
        }
        static bool PermissivePhase(SignalApproach approach, SignalTurn allowed) =>
            approach.PermissiveLeft || approach.CombinedLeft && allowed.HasFlag(SignalTurn.Through);

        static string LeftPhaseKind(SignalApproach approach, SignalTurn allowed) =>
            PermissivePhase(approach, allowed) ? "Permissive" : "Protected";
        void Section(string name) => document.Section(name);
        void Add(params object[] fields) => document.Add(fields);
        Section("Legs");
        foreach (var leg in legs) Add(leg.Id, leg.Clock, leg.Approach.Name, true, true);
        Section("Approaches");
        foreach (var leg in legs)
        {
            var a = leg.Approach;
            var label = SignalAnalysis.DirectionName(a.Direction);
            var hasLeft = destinations[leg.Id].ContainsKey(SignalTurn.Left);
            var hasThrough = destinations[leg.Id].ContainsKey(SignalTurn.Through);
            var hasRight = destinations[leg.Id].ContainsKey(SignalTurn.Right);
            var pedestrian = CrosswalkTiming(a);
            var crosswalk = pedestrian is not null;
            var geometry = rightGeometry[leg.Id];
            var dedicatedRight = a.DedicatedRightSignal;
            var rightGreen = dedicatedRight ? input.Stages.Where(s => s.For(a.Direction).HasFlag(SignalTurn.Right)).Sum(s => s.Green) : 0;
            var fields = Enumerable.Repeat<object>(0, 48).ToArray();
            fields[0] = leg.Id;
            fields[1] = label;
            fields[2] = a.Name;
            fields[3] = a.Name;
            fields[4] = a.Lanes.Count + (geometry?.AuxiliaryLaneMetres is null ? 0 : 1);
            fields[5] = a.Phf;
            fields[6] = crosswalk;
            fields[7] = true;
            fields[8] = a.Grade;
            fields[9] = a.LegacyRightBusLane;
            fields[10] = a.UTurnTiming?.AuxiliaryMetres ?? 0;
            fields[11] = geometry?.AuxiliaryMetres ?? 0;
            fields[12] = UnassignedQueueForKhcs(a) ?? a.Lanes.Sum(lane => lane.Queue) + (geometry?.AuxiliaryInitialQueue ?? 0);
            fields[13] = a.GreenArrival ?? 0;
            fields[14] = leg.Clock;
            fields[15] = a.GreenArrival.HasValue;
            fields[16] = a.LeftRadius;
            fields[18] = a.ProhibitRightOnRed;
            fields[20] = geometry?.IslandMetres ?? 0;
            fields[23] = a.PermissiveLeft || a.CombinedLeft;
            if (destinations[leg.Id].ContainsKey(SignalTurn.UTurn))
            {
                fields[21] = a.DedicatedUTurnSignal ? 3 : a.UTurnTiming switch
                {
                    { IncludesProtectedLeft: true } => 1,
                    { IncludesProtectedLeft: false } => 4,
                    _ => 2,
                };
                fields[22] = true;
            }
            fields[24] = pedestrian?.PedestrianGreenDuration ?? 0;
            fields[25] = pedestrian?.PedestrianGreenStart ?? -1;
            fields[26] = crosswalk;
            fields[27] = dedicatedRight;
            fields[29] = a.OpposingLanes;
            fields[31] = hasLeft ? (a.CombinedLeft ? 3 : a.PermissiveLeft ? 1 : 2) : 0;
            fields[32] = dedicatedRight ? 2 : hasRight ? 1 : 0;
            fields[33] = a.UTurnTiming is { AuxiliaryMetres: > 0 };
            fields[34] = geometry?.AuxiliaryLaneMetres is null ? 0 : 1;
            fields[36] = geometry is { IslandMetres: > 0 };
            fields[37] = a.UTurnTiming?.ZoneMetres ?? 0;
            fields[38] = hasLeft && !hasThrough ? 1 : 0;
            fields[39] = hasLeft && !hasThrough ? 1 : 0;
            fields[40] = a.KhcsRightSignalGreen ?? rightGreen;
            fields[42] = a.ProhibitRightOnRed;
            fields[43] = a.LeftRadius > 0;
            fields[44] = a.GreenArrival.HasValue;
            fields[45] = leg.Id;
            if (a.PermissiveLeft || a.CombinedLeft) fields[46] = byClock[(leg.Clock + 6) % 12];
            Add(fields);
        }

        Section("Lanes");
        foreach (var leg in legs)
        {
            var geometry = rightGeometry[leg.Id];
            for (var index = 0; index < leg.Approach.Lanes.Count; index++)
            {
                var lane = leg.Approach.Lanes[index];
                var mark = index == leg.Approach.Lanes.Count - 1 && geometry is { ThroughMarking: true }
                    ? SignalTurn.Through : lane.Turns;
                if (index == 0 && leg.Approach.UTurnTiming is { AuxiliaryMetres: > 0 })
                    mark = SignalTurn.Left;
                var type = mark switch
                {
                    SignalTurn.UTurn => 0, SignalTurn.UTurn | SignalTurn.Left => 1,
                    SignalTurn.Left => 2, SignalTurn.Left | SignalTurn.Through => 3,
                    SignalTurn.Through => 4, SignalTurn.Through | SignalTurn.Right => 5, SignalTurn.Right => 6,
                    SignalTurn.Left | SignalTurn.Through | SignalTurn.Right => 8,
                    SignalTurn.Left | SignalTurn.Right => 9,
                    _ => throw new InvalidDataException($"{SignalAnalysis.DirectionName(leg.Approach.Direction)}의 노면표시를 확인하세요."),
                };
                // With no arrivals on a single shared permissive lane, KHCS retains the queue at approach level.
                var laneQueue = mark == (SignalTurn.Left | SignalTurn.Through) && leg.Approach.Lanes.Count == 1 &&
                    (leg.Approach.PermissiveLeft || leg.Approach.CombinedLeft) && leg.Approach.Left.IsEmpty() && leg.Approach.Through.IsEmpty()
                    ? 0 : lane.Queue;
                Add(leg.Id, index + 1, type, lane.Width, false, mark.HasFlag(SignalTurn.UTurn),
                    mark.HasFlag(SignalTurn.Left), mark.HasFlag(SignalTurn.Through), mark.HasFlag(SignalTurn.Right), laneQueue, 0, 0, 0);
            }
            if (geometry?.AuxiliaryLaneMetres is double length)
                Add(leg.Id, leg.Approach.Lanes.Count + 1, 6, geometry.AuxiliaryLaneWidth ?? leg.Approach.Lanes[^1].Width, true, false,
                    false, false, true, geometry.AuxiliaryInitialQueue, 0, 0, length);
        }

        Section("Volumes");
        foreach (var leg in legs)
        {
            var a = leg.Approach;
            Add(leg.Id, a.UTurn.Cars, a.UTurn.Heavy, a.UTurn.Buses, a.Left.Cars, a.Left.Heavy, a.Left.Buses, a.Through.Cars, a.Through.Heavy, a.Through.Buses,
                a.Right.Cars, a.Right.Heavy, a.Right.Buses);
        }
        Section("Phases");
        for (var index = 0; index < input.Stages.Count; index++)
        {
            var stage = input.Stages[index];
            Add(index + 1, stage.Green, stage.Yellow, stage.AllRed, $"현시 {index + 1}");
        }
        Section("PhaseMovements");
        for (var index = 0; index < input.Stages.Count; index++)
            foreach (var leg in legs)
            {
                var allowed = OfficialTurns(input.Stages[index], leg.Id, leg.Approach);
                if (allowed != SignalTurn.None)
                    Add(index + 1, leg.Id, allowed.HasFlag(SignalTurn.UTurn), allowed.HasFlag(SignalTurn.Left), allowed.HasFlag(SignalTurn.Through),
                        allowed.HasFlag(SignalTurn.Right), false, false, LeftPhaseKind(leg.Approach, allowed));
            }

        var crosswalks = legs.Select(leg => (leg.Id, Pedestrian: CrosswalkTiming(leg.Approach)))
            .Where(leg => leg.Pedestrian is not null).ToDictionary(leg => leg.Id, leg => leg.Pedestrian!);
        var segments = CreateOfficialSegments(input, crosswalks);
        if (input.Stages.Select((stage, index) => (stage, index)).Any(item =>
            item.stage.Permissions.All(permission => permission.Turns == SignalTurn.None) &&
            !segments.Any(segment => segment.Phase == item.index && segment.Kind == 0 && segment.Crosswalks.Length > 0)))
            throw new InvalidDataException("차량·보행 이동이 모두 없는 현시는 자체 형식으로 저장하세요.");
        Section("PhaseSegments");
        foreach (var segment in segments)
        {
            var plan = input.Stages[segment.Phase];
            int State(SignalApproach approach)
            {
                var allowed = plan.For(approach.Direction) & (SignalTurn.Left | SignalTurn.Through | SignalTurn.UTurn);
                if (PermissivePhase(approach, allowed)) allowed &= ~SignalTurn.Left;
                if (segment.Kind == 2 || allowed == SignalTurn.None) return 1;
                if (segment.Kind == 1) return plan.ShowsRedDuringYellow(approach.Direction) ? 1 : 2;
                return ((allowed & (SignalTurn.UTurn | SignalTurn.Left)) != 0 ? 8 : 0) | (allowed.HasFlag(SignalTurn.Through) ? 4 : 0);
            }
            Add(segment.Phase, segment.Index, segment.Kind, segment.Seconds,
                string.Join(';', legs.Select(leg => $"{leg.Id}:{State(leg.Approach)}")),
                segment.Crosswalks, segment.Kind == 2);
        }
        Section("SegmentMovements");
        Add("*", 1);
        foreach (var segment in segments.Where(segment => segment.Kind == 0))
            foreach (var leg in legs)
            {
                var allowed = OfficialTurns(input.Stages[segment.Phase], leg.Id, leg.Approach);
                foreach (var turn in turns.Where(turn => allowed.HasFlag(turn.Turn)))
                    Add(segment.Phase, segment.Index, leg.Id, destinations[leg.Id][turn.Turn], turn.Code,
                        turn.Turn == SignalTurn.Left ? LeftPhaseKind(leg.Approach, allowed) : "");
            }

        Section("PedSegments");
        foreach (var segment in segments.Where(segment => segment.Kind == 0))
            Add(segment.Phase + 1, segment.Seconds, segment.Crosswalks);
        Section("Movements");
        foreach (var leg in legs)
            foreach (var turn in turns)
            {
                if (!destinations[leg.Id].TryGetValue(turn.Turn, out var destination)) continue;
                var volume = leg.Approach.Volume(turn.Turn);
                if (turn.Turn == SignalTurn.Left && leg.Approach.CombinedLeft &&
                    destinations[leg.Id].ContainsKey(SignalTurn.UTurn))
                {
                    // KHCS rebuilds the phase mapping on save. It needs one left demand record per window.
                    foreach (var (stage, index) in input.Stages.Select((stage, index) => (stage, index)))
                    {
                        var allowed = stage.For(leg.Approach.Direction);
                        if (allowed.HasFlag(SignalTurn.Left))
                            Add(leg.Id, destination, turn.Code, true, volume.Cars, volume.Heavy, index + 1,
                                LeftPhaseKind(leg.Approach, allowed), "RTOR");
                    }
                    continue;
                }
                var phase = input.Stages.Select((stage, index) => (stage, index))
                    .Where(item => OfficialTurns(item.stage, leg.Id, leg.Approach).HasFlag(turn.Turn) ||
                        turn.Turn == SignalTurn.UTurn && leg.Approach.PermissiveLeft && item.stage.For(leg.Approach.Direction).HasFlag(SignalTurn.Left))
                    .Select(item => item.index + 1).FirstOrDefault();
                var leftKind = turn.Turn == SignalTurn.Left && leg.Approach.CombinedLeft ? "ProtectedPermissive" :
                    turn.Turn == SignalTurn.Left && leg.Approach.PermissiveLeft ?
                        (destinations[leg.Id].ContainsKey(SignalTurn.UTurn) ? "Permissive" : "Unprotected") : "Protected";
                Add(leg.Id, destination, turn.Code, true, volume.Cars, volume.Heavy, phase, leftKind,
                    leg.Approach.DedicatedRightSignal ? "RightTurnSignal" : "RTOR");
            }
        document.Write(path);
    }
}
