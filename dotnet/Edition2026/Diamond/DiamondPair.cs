namespace Khcm.Edition2026;

// 연결로–일반도로 결합부 from two analysed signalised junctions. Chapter 9 adds to Chapter 8 the distance between them,
// the vehicles that stand on the link when a green starts, and the green that no vehicle can reach.
public sealed record DiamondPairInput
{
    public SignalInput? First { get; init; }
    public SignalInput? Second { get; init; }
    public double Distance { get; init; }
    // Seconds that the first phase of the second junction starts after that of the first.
    public double Offset { get; init; }
    // The offset at which the standing vehicles were counted.
    public double CountedOffset { get; init; }
    public IReadOnlyList<DiamondPairMovement> Movements { get; init; } = [];
}

// What the user gives for a movement of the pair. A volume here replaces that of the junction file in this analysis only.
public sealed record DiamondPairMovement(DiamondLeg Leg, SignalTurn Turn)
{
    public double? Volume { get; init; }
    public double? LaneUse { get; init; }
    // Vehicles that stand between the junctions when the green of this movement starts.
    public double? Standing { get; init; }
}

public enum DiamondPairIssue { None, Junction, TooFar, Shape, Cycle, Volume, Distance, Standing, Analysis }
// The volume that leaves one junction for the other, and the volume that the other one has.
public sealed record DiamondPairLink(DiamondLeg Entered, double Leaving, double Entering, IReadOnlyList<(DiamondLeg Leg, SignalTurn Turn, double Volume)> Parts)
{
    public bool Matches => Math.Abs(Leaving - Entering) < 1;
}
// One stretch of the cycle in which neither junction changes its phase.
public sealed record DiamondPairPhase(double Start, double End, IReadOnlyList<(DiamondLeg Leg, SignalTurn Turn)> Green, IReadOnlyList<DiamondLeg> Empty);
// Road is the direction of travel on the screen, or 연결로. A movement that Counts needs the vehicles that stand on the link.
public sealed record DiamondPairGreen(DiamondLeg Leg, SignalTurn Turn, string Road, double Start, double End, double Green, double Volume, bool Counts, double? Standing,
    double Empty, double? Used, double LaneUse)
{
    public string Movement => $"{Road} {DiamondPair.TurnName(Turn)}";
}
public sealed record DiamondPairResult(DiamondPairIssue Issue, string Message)
{
    public double? FirstCycle { get; init; }
    public double? SecondCycle { get; init; }
    public IReadOnlyList<DiamondPairLink> Links { get; init; } = [];
    public IReadOnlyList<DiamondPairPhase> Phases { get; init; } = [];
    public IReadOnlyList<DiamondPairGreen> Greens { get; init; } = [];
    public DiamondInput? Input { get; init; }
    public DiamondResult? Result { get; init; }
}

public static class DiamondPair
{
    private const double Tolerance = 1e-9;
    private const SignalTurn L = SignalTurn.Left, T = SignalTurn.Through, R = SignalTurn.Right;
    private static readonly SignalDirection[] Compass = [SignalDirection.Eastbound, SignalDirection.Southbound, SignalDirection.Westbound, SignalDirection.Northbound];
    // The directions of travel on a road that runs from junction 1 in the west to junction 2 in the east, as places in Compass.
    private static readonly (DiamondLeg Leg, bool First, int Place)[] Legs =
        [(DiamondLeg.WestRoad, true, 0), (DiamondLeg.WestLink, true, 2), (DiamondLeg.NorthRamp, true, 1), (DiamondLeg.EastLink, false, 0), (DiamondLeg.EastRoad, false, 2), (DiamondLeg.SouthRamp, false, 3)];

    public static string TurnName(SignalTurn turn) => turn switch { L => "좌회전", R => "우회전", _ => "직진" };
    public static bool AtFirst(DiamondLeg leg) => First(leg);

    // The input with another value for one movement.
    public static DiamondPairInput With(DiamondPairInput input, DiamondLeg leg, SignalTurn turn, Func<DiamondPairMovement, DiamondPairMovement> change) => input with
    {
        Movements = [.. input.Movements.Where(item => (item.Leg, item.Turn) != (leg, turn)), change(input.Movements.FirstOrDefault(item => (item.Leg, item.Turn) == (leg, turn)) ?? new(leg, turn))],
    };

    // A count belongs to the offset at which it was made, so the first count after a change drops the older ones.
    public static DiamondPairInput Count(DiamondPairInput input, DiamondLeg leg, SignalTurn turn, double? vehicles)
    {
        if (!Counted(input)) input = input with { CountedOffset = input.Offset, Movements = input.Movements.Select(item => item with { Standing = null }).ToArray() };
        return With(input, leg, turn, item => item with { Standing = vehicles });
    }

    // The same place in the cycle needs no new count.
    public static bool Counted(DiamondPairInput input) => input.Offset == input.CountedOffset ||
        input.First is { Cycle: > 0 } first && Wrap(input.Offset - input.CountedOffset, first.Cycle) < 1e-6;

    // Gives one side of a link the volume of the other. The through traffic takes the difference as far as it can.
    public static DiamondPairInput Balance(DiamondPairInput input, DiamondPairLink link, bool keepLeaving)
    {
        var (through, left) = keepLeaving ? (link.Parts[2], link.Parts[3]) : (link.Parts[0], link.Parts[1]);
        var gap = keepLeaving ? link.Leaving - link.Entering : link.Entering - link.Leaving;
        var moved = Math.Max(0, through.Volume + gap);
        input = With(input, through.Leg, T, item => item with { Volume = moved });
        var rest = gap - (moved - through.Volume);
        return Math.Abs(rest) < Tolerance ? input : With(input, left.Leg, L, item => item with { Volume = left.Volume + rest });
    }

    private static bool First(DiamondLeg leg) => Legs.First(item => item.Leg == leg).First;
    private static bool Ramp(DiamondLeg leg) => leg is DiamondLeg.NorthRamp or DiamondLeg.SouthRamp;
    private static bool Empty(SignalApproach approach) => new[] { approach.Left, approach.Through, approach.Right, approach.UTurn }.All(volume => volume.Total <= 0);

    public static DiamondPairResult Analyze(DiamondPairInput input)
    {
        // Nothing is analysed at 200 m and over (user decision 2026-12-28).
        if (DiamondAnalysis.RequiresIndependentAnalysis(input.Distance))
            return new(DiamondPairIssue.TooFar, $"교차로 사이 거리가 {input.Distance:0.#}m입니다. 편람 9장은 200m 미만만 결합부로 분석합니다. 200m 이상이면 두 교차로를 신호교차로에서 각각 분석하세요.");
        if (input.First is not { } first || input.Second is not { } second) return new(DiamondPairIssue.Junction, "신호교차로 분석 두 개를 고르세요.");
        foreach (var (signal, number) in new[] { (first, 1), (second, 2) })
            if (signal.Stages.Count == 0 || signal.Cycle <= 0 || signal.Approaches.All(Empty)) return new(DiamondPairIssue.Junction, $"교차로 {number}의 교통량과 현시를 신호교차로에서 먼저 넣으세요.");
        var cycles = new DiamondPairResult(DiamondPairIssue.None, "") { FirstCycle = first.Cycle, SecondCycle = second.Cycle };
        if (Orient(first, second) is not { } turn)
            return cycles with { Issue = DiamondPairIssue.Shape, Message = "두 교차로의 접근 방향이 결합부와 맞지 않습니다. 교차로마다 도로 양방향과 진출 연결로 한 방향만 있고, 두 연결로는 서로 반대쪽에서 들어와야 합니다." };
        var approaches = new List<Approach>();
        foreach (var (leg, isFirst, place) in Legs)
        {
            var direction = Compass[(place + turn) % 4];
            var signal = isFirst ? first : second;
            var source = signal.Approaches.FirstOrDefault(item => item.Direction == direction && !Empty(item)) ?? new SignalApproach { Direction = direction };
            var road = Ramp(leg) ? "연결로" : SignalAnalysis.DirectionName(direction);
            var name = $"교차로 {(isFirst ? 1 : 2)} {road}";
            if (Refused(source, leg) is { } reason) return cycles with { Issue = DiamondPairIssue.Shape, Message = $"{name}: {reason}" };
            approaches.Add(new(leg, name, road, source, signal, input.Movements.Where(item => item.Leg == leg).ToArray()));
        }
        Approach At(DiamondLeg leg) => approaches.First(item => item.Leg == leg);
        var links = new (DiamondLeg Entered, DiamondLeg Road, DiamondLeg Ramp)[] { ( DiamondLeg.EastLink, DiamondLeg.WestRoad, DiamondLeg.NorthRamp), (DiamondLeg.WestLink, DiamondLeg.EastRoad, DiamondLeg.SouthRamp) }.Select(link =>
        {
            double through = At(link.Road).Volume(T), left = At(link.Ramp).Volume(L), on = At(link.Entered).Volume(T), off = At(link.Entered).Volume(L);
            return new DiamondPairLink(link.Entered, through + left, on + off, [(link.Road, T, through), (link.Ramp, L, left), (link.Entered, T, on), (link.Entered, L, off)]);
        }).ToArray();
        var state = cycles with { Links = links };
        // The greens that overlap change from cycle to cycle when the cycles differ.
        if (Math.Abs(first.Cycle - second.Cycle) > Tolerance)
            return state with { Issue = DiamondPairIssue.Cycle, Message = $"두 교차로의 신호 주기가 다릅니다(교차로 1 {first.Cycle:0.#}초, 교차로 2 {second.Cycle:0.#}초). 결합부는 두 신호의 주기가 같아야 계산합니다. 신호 계획을 확인하세요." };

        var cycle = first.Cycle;
        var windows = approaches.SelectMany(approach => new[] { L, T, R }.Where(movement => approach.Volume(movement) > 0 || approach.Shown(movement))
            .Select(movement => (approach.Leg, Turn: movement, Windows: Windows(approach, movement, First(approach.Leg) ? 0 : input.Offset)))).Where(item => item.Windows.Count > 0).ToArray();
        bool Green(DiamondLeg leg, SignalTurn movement, double at) => windows.Any(item => item.Leg == leg && item.Turn == movement && item.Windows.Any(window => window.Holds(at, cycle)));
        // 식 9-6: the downstream through is green while the opposing left turn stops the vehicles that would come to it.
        bool Starved(DiamondLeg leg, double at) => leg == DiamondLeg.EastLink
            ? Green(leg, T, at) && Green(DiamondLeg.WestLink, L, at) && !Green(DiamondLeg.WestRoad, T, at) && !Green(DiamondLeg.NorthRamp, L, at)
            : Green(leg, T, at) && Green(DiamondLeg.EastLink, L, at) && !Green(DiamondLeg.EastRoad, T, at) && !Green(DiamondLeg.SouthRamp, L, at);
        DiamondLeg[] entered = [DiamondLeg.EastLink, DiamondLeg.WestLink];
        var edges = windows.SelectMany(item => item.Windows).SelectMany(window => new[] { window.Start, window.End }).Select(at => Wrap(at, cycle)).Append(0).Append(cycle).ToArray();
        var pieces = Pieces(edges).ToArray();
        double Overlap(DiamondLeg leg) => pieces.Where(piece => Starved(leg, piece.Middle)).Sum(piece => piece.Length);

        var starts = Starts(first, 0).Concat(Starts(second, input.Offset)).Select(at => Wrap(at, cycle)).Append(cycle).ToArray();
        var phases = Pieces(starts).Select(phase =>
        {
            var inside = pieces.Where(piece => piece.Start >= phase.Start - Tolerance && piece.End <= phase.End + Tolerance).ToArray();
            return new DiamondPairPhase(phase.Start, phase.End, windows.Where(item => inside.Any(piece => item.Windows.Any(window => window.Holds(piece.Middle, cycle)))).Select(item => (item.Leg, item.Turn)).ToArray(),
                entered.Where(leg => inside.Any(piece => Starved(leg, piece.Middle))).ToArray());
        }).ToArray();
        var counted = Counted(input);
        DiamondPairGreen Row((DiamondLeg Leg, SignalTurn Turn, List<Window> Windows) item)
        {
            var approach = At(item.Leg);
            var role = Role(item.Leg, item.Turn);
            var green = item.Windows.Sum(window => window.Length);
            var overlap = role == DiamondLinkRole.Downstream ? Overlap(item.Leg) : 0;
            var start = Wrap(item.Windows[0].Start, cycle);
            return new(item.Leg, item.Turn, approach.Road, start, start + item.Windows[^1].End - item.Windows[0].Start, green, approach.Volume(item.Turn), role != DiamondLinkRole.Unrelated,
                approach.Edit(item.Turn)?.Standing, overlap, null, approach.Use(item.Turn));
        }
        var greens = windows.Select(Row).ToArray();
        state = state with { Phases = phases, Greens = greens };
        if (links.FirstOrDefault(link => !link.Matches) is { } gap)
            return state with { Issue = DiamondPairIssue.Volume, Message = $"교차로 {(gap.Entered == DiamondLeg.EastLink ? "1에서 2로 가는" : "2에서 1로 가는")} 교통량이 {Math.Abs(gap.Leaving - gap.Entering):#,0.#}대/시 다릅니다. 나가는 교통량과 들어오는 교통량을 맞추세요." };
        if (approaches.FirstOrDefault(item => item.Any && !greens.Any(row => row.Leg == item.Leg)) is { } dark)
            return state with { Issue = DiamondPairIssue.Shape, Message = $"{dark.Name}에 켜지는 신호가 없습니다. 신호교차로의 현시를 확인하세요." };
        if (input.Distance <= 0) return state with { Issue = DiamondPairIssue.Distance, Message = "교차로 사이 거리를 넣으세요." };
        if (greens.FirstOrDefault(row => row.Counts && row.Volume > 0 && row.Standing is null) is { } blank)
            return state with { Issue = DiamondPairIssue.Standing, Message = $"{At(blank.Leg).Name} {TurnName(blank.Turn)}의 녹색이 켜질 때 두 교차로 사이에 서 있는 차를 넣으세요(없으면 0)." };
        if (!counted) return state with { Issue = DiamondPairIssue.Standing, Message = "신호 시작 차이가 바뀌었습니다. 서 있는 차를 다시 조사해 넣으세요." };
        if (first.StartupLoss != second.StartupLoss || first.Extension != second.Extension || first.AnalysisPeriod != second.AnalysisPeriod)
            return state with { Issue = DiamondPairIssue.Shape, Message = "두 교차로의 출발손실시간, 진행연장시간, 분석기간이 다릅니다. 신호교차로에서 같게 맞추세요." };
        try
        {
            var diamond = Build(input, approaches, Overlap);
            var result = DiamondAnalysis.Calculate(diamond);
            return state with
            {
                Input = diamond, Result = result,
                Greens = greens.Select(row => row with { Used = result.Groups.FirstOrDefault(group => group.Group.Leg == row.Leg && group.Group.Turns.HasFlag(row.Turn))?.EffectiveGreen }).ToArray(),
            };
        }
        catch (InvalidDataException error) { return state with { Issue = DiamondPairIssue.Analysis, Message = error.Message }; }
    }

    // How many quarter turns the road is away from west–east. Also right when the junctions are picked the other way round.
    private static int? Orient(SignalInput first, SignalInput second)
    {
        for (var turn = 0; turn < 4; turn++)
        {
            bool Fits(SignalInput signal, bool isFirst)
            {
                if (signal.FiveLegGeometry is not null) return false;
                var used = signal.Approaches.Where(approach => !Empty(approach)).Select(approach => approach.Direction).ToHashSet();
                return used.IsSubsetOf(Legs.Where(leg => leg.First == isFirst).Select(leg => Compass[(leg.Place + turn) % 4])) &&
                    used.Contains(Compass[(Legs.First(leg => leg.First == isFirst && Ramp(leg.Leg)).Place + turn) % 4]);
            }
            if (Fits(first, true) && Fits(second, false)) return turn;
        }
        return null;
    }

    // Movements and lanes that Chapter 9 does not have.
    private static string? Refused(SignalApproach source, DiamondLeg leg)
    {
        if (source.UTurn.Total > 0) return "유턴 교통량이 있는 접근로는 결합부로 이을 수 없습니다.";
        if (leg is DiamondLeg.WestRoad or DiamondLeg.EastRoad && source.Left.Total > 0) return "결합부 바깥에서 들어오는 차는 이 교차로에서 좌회전할 수 없습니다.";
        if (leg is DiamondLeg.WestLink or DiamondLeg.EastLink && source.Right.Total > 0) return "교차로 사이에서 들어오는 차는 이 교차로에서 우회전할 수 없습니다.";
        if (Empty(source)) return null;
        if (source.PermissiveLeft && source.Left.Total > 0) return "비보호 좌회전은 결합부로 이을 수 없습니다.";
        if (source.Lanes.Any(lane => lane.Turns == (L | R))) return "좌·우 공용차로가 있어 결합부로 이을 수 없습니다.";
        bool Mixed(SignalTurn turn) => source.Volume(turn).Total > 0 && source.Lanes.Any(lane => lane.Turns == turn) && source.Lanes.Any(lane => lane.Turns != turn && lane.Turns.HasFlag(turn));
        if (Mixed(L)) return "좌회전 전용차로와 공용차로를 함께 쓰는 접근로는 결합부로 이을 수 없습니다.";
        if (Mixed(R)) return "우회전 전용차로와 공용차로를 함께 쓰는 접근로는 결합부로 이을 수 없습니다.";
        foreach (var turn in new[] { L, T, R })
            if (source.Volume(turn).Total > 0 && !source.Lanes.Any(lane => lane.Turns.HasFlag(turn))) return $"{TurnName(turn)} 교통량이 있지만 차로가 없습니다.";
        return null;
    }

    private sealed record Approach(DiamondLeg Leg, string Name, string Road, SignalApproach Source, SignalInput Signal, DiamondPairMovement[] Edits)
    {
        public DiamondPairMovement? Edit(SignalTurn turn) => Edits.FirstOrDefault(item => item.Turn == turn);
        public double Volume(SignalTurn turn) => Edit(turn)?.Volume ?? Source.Volume(turn).Total;
        // The user's factor, or the one that Chapter 9 uses for the lanes of the through traffic.
        public double Use(SignalTurn turn) => Edit(turn)?.LaneUse ?? (turn == T ? LaneUse(Lanes(T), Volume(T) / Math.Max(1, Lanes(T))) : 1);
        public int Lanes(SignalTurn turn) => Source.Lanes.Count(lane => lane.Turns == turn);
        public bool Any => new[] { L, T, R }.Any(turn => Volume(turn) > 0);
        public bool Shown(SignalTurn turn) => turn != R && Source.Lanes.Any(lane => lane.Turns.HasFlag(turn));
        // A right turn moves with the other signals of its approach unless a phase names it.
        public Func<SignalStage, bool> Serves(SignalTurn turn) =>
            Signal.Stages.Any(stage => stage.For(Source.Direction).HasFlag(turn)) || turn != R ? stage => stage.For(Source.Direction).HasFlag(turn) : stage => stage.For(Source.Direction) != SignalTurn.None;
    }

    private readonly record struct Window(double Start, double Length)
    {
        public double End => Start + Length;
        public bool Holds(double at, double cycle) => Wrap(at - Start, cycle) < Length;
    }

    private static double Wrap(double at, double cycle) => (at % cycle + cycle) % cycle is var place && cycle - place < Tolerance ? 0 : place;

    private static IEnumerable<double> Starts(SignalInput signal, double offset)
    {
        var at = offset;
        foreach (var stage in signal.Stages) { yield return at; at += stage.Green + stage.Yellow + stage.AllRed; }
    }

    // The greens of a movement. A green that goes on into the next phase takes the yellow between them, as in Chapter 8.
    private static List<Window> Windows(Approach approach, SignalTurn turn, double offset)
    {
        var stages = approach.Signal.Stages;
        var serves = approach.Serves(turn);
        var starts = Starts(approach.Signal, offset).ToArray();
        var found = new List<Window>();
        bool Continues(int i) => stages.Count > 1 && stages[i].AllRed == 0 && !stages[i].ShowsRedDuringYellow(approach.Source.Direction) && serves(stages[i]) && serves(stages[(i + 1) % stages.Count]);
        // Start after a phase that does not go on, so that a green over the end of the cycle stays whole.
        var from = Enumerable.Range(0, stages.Count).FirstOrDefault(i => !Continues((i + stages.Count - 1) % stages.Count));
        var joined = false;
        for (var n = 0; n < stages.Count; n++)
        {
            var i = (from + n) % stages.Count;
            if (serves(stages[i]))
            {
                var length = stages[i].Green + (Continues(i) ? stages[i].Yellow : 0);
                if (joined) found[^1] = found[^1] with { Length = found[^1].Length + length };
                else found.Add(new(starts[i], length));
            }
            joined = Continues(i);
        }
        return found;
    }

    private static IEnumerable<(double Start, double End, double Middle, double Length)> Pieces(IEnumerable<double> edges)
    {
        var order = new List<double>();
        foreach (var edge in edges.Order()) if (order.Count == 0 || edge - order[^1] > Tolerance) order.Add(edge);
        return order.Zip(order.Skip(1)).Select(pair => (pair.First, pair.Second, (pair.First + pair.Second) / 2, pair.Second - pair.First));
    }

    private static DiamondLinkRole Role(DiamondLeg leg, SignalTurn turn) => (leg, turn) switch
    {
        (DiamondLeg.WestRoad or DiamondLeg.EastRoad, T) or (DiamondLeg.NorthRamp or DiamondLeg.SouthRamp, L) => DiamondLinkRole.Upstream,
        (DiamondLeg.WestLink or DiamondLeg.EastLink, T) => DiamondLinkRole.Downstream,
        _ => DiamondLinkRole.Unrelated,
    };

    // Chapter 9 has a factor for the lane use and no table of it. These values, by the lanes for through traffic alone and the volume in each,
    // give every factor of its two examples. The user can type another one.
    internal static double LaneUse(int lanes, double each) => lanes switch { <= 1 => 1, 2 => each <= 800 ? 1.02 : 1, 3 => each <= 800 ? 1.1 : 1.05, _ => each <= 800 ? 1.15 : 1.08 };

    private static DiamondInput Build(DiamondPairInput input, IReadOnlyList<Approach> approaches, Func<DiamondLeg, double> overlap)
    {
        var signal = input.First!;
        DiamondApproach Convert(Approach approach)
        {
            var source = approach.Source;
            if (!approach.Any) return new(approach.Leg, 0, 0, 0, 0, 0, 0);
            int Exclusive(SignalTurn turn) => source.Lanes.Count(lane => lane.Turns == turn);
            var lefts = source.Lanes.Select((lane, i) => (lane, Factor: SignalAnalysis.LeftTurnEquivalent(source, i))).Where(item => item.lane.Turns.HasFlag(L)).Select(item => item.Factor).ToArray();
            double total = 0, heavy = 0;
            foreach (var turn in new[] { L, T, R }) { total += source.Volume(turn).Total; heavy += source.Volume(turn).Total - source.Volume(turn).Cars; }
            return new(approach.Leg, Exclusive(L), source.Lanes.Count(lane => lane.Turns.HasFlag(T)), Exclusive(R), approach.Volume(L), approach.Volume(T), approach.Volume(R),
                Width: source.Lanes.Where(lane => lane.Turns != SignalTurn.None).Average(lane => lane.Width), Grade: source.Grade,
                LeftUse: approach.Use(L), ThroughUse: approach.Use(T), RightUse: approach.Use(R), LeftGeometry: lefts.Length > 0 ? lefts.Length / lefts.Sum(factor => 1 / factor) : 1)
            { PeakHourFactor = source.Phf, HeavyShare = total > 0 ? Math.Round(heavy / total, 12) : 0 };
        }
        var plain = new DiamondInput
        {
            LinkLength = input.Distance, PeakHourFactor = 1, HeavyShare = 0, GreenExtension = signal.Extension, StartupLoss = signal.StartupLoss, Period = signal.AnalysisPeriod,
            WestCycle = signal.Cycle, EastCycle = input.Second!.Cycle, WestName = signal.Name, EastName = input.Second.Name, Approaches = approaches.Select(Convert).ToArray(),
        };
        // One value for the whole junction is written once, as the detail page and the exchange file have it.
        var used = plain.Approaches.Where(approach => approach.PeakHourFactor is not null).ToArray();
        if (used.Select(approach => approach.PeakHourFactor).Distinct().Count() == 1)
            plain = plain with { PeakHourFactor = used[0].PeakHourFactor!.Value, Approaches = plain.Approaches.Select(approach => approach with { PeakHourFactor = null }).ToArray() };
        if (used.Select(approach => approach.HeavyShare).Distinct().Count() == 1)
            plain = plain with { HeavyShare = used[0].HeavyShare!.Value, Approaches = plain.Approaches.Select(approach => approach with { HeavyShare = null }).ToArray() };
        return plain with
        {
            Signals = DiamondAnalysis.LaneGroups(plain).Select(group =>
            {
                var approach = approaches.First(item => item.Leg == group.Leg);
                // A shared lane moves with the through signal where the approach has one.
                var turn = group.Turns.HasFlag(T) && (approach.Volume(T) > 0 || Windows(approach, T, 0).Count > 0) ? T : group.Turns.HasFlag(L) ? L : R;
                var role = Role(group.Leg, turn);
                var standing = role == DiamondLinkRole.Unrelated ? 0 : approach.Edit(turn)?.Standing ?? 0;
                var queue = approach.Source.Lanes.Where(lane => group.Turns.HasFlag(T) ? lane.Turns.HasFlag(T) : lane.Turns == turn).Sum(lane => lane.Queue);
                return new DiamondSignal(group.Leg, group.Code, Windows(approach, turn, 0).Sum(window => window.Length), role, standing, role == DiamondLinkRole.Downstream ? overlap(group.Leg) : 0, queue);
            }).ToArray(),
        };
    }
}
