using Khcm.Edition2026;
using static Khcm.Edition2026.SignalDirection;

// 결합부 from two Chapter 8 inputs. The handbook examples entered as two junctions must give the figures of the examples.
internal static class DiamondPairChecks
{
    private const SignalTurn L = SignalTurn.Left, T = SignalTurn.Through, R = SignalTurn.Right;

    private static void Require(bool condition, string what)
    {
        if (!condition) throw new InvalidDataException("결합부 두 교차로 · " + what);
    }

    private static SignalVolume Mixed(double volume) => new(volume * .95, volume * .05);
    private static SignalStage Stage(double green, double yellow, params (SignalDirection, SignalTurn)[] moves) =>
        new() { Green = green, Yellow = yellow, Permissions = moves.Select(move => new SignalPermission(move.Item1, move.Item2)).ToArray() };
    private static SignalApproach Road(SignalDirection direction, double phf, SignalTurn[] lanes, double left = 0, double through = 0, double right = 0, double grade = 0) => new()
    {
        Direction = direction, Phf = phf, Grade = grade, LeftRadius = 25, Lanes = lanes.Select(turns => new SignalLane(turns, 3.5)).ToArray(), Left = Mixed(left), Through = Mixed(through), Right = Mixed(right),
    };

    private static DiamondPairInput Example(int number) => number == 1 ? new()
    {
        Distance = 90,
        First = new()
        {
            Name = "서측", Approaches = [Road(Eastbound, .95, [T, T, T, R], 0, 2645, 250), Road(Westbound, .95, [L, T, T, T], 575, 730), Road(Southbound, .95, [L, R], 74, 0, 114, 2)],
            Stages = [Stage(27, 3, (Westbound, L | T)), Stage(42, 3, (Eastbound, T), (Westbound, T)), Stage(22, 3, (Southbound, L))],
        },
        Second = new()
        {
            Name = "동측", Approaches = [Road(Eastbound, .95, [L, T, T, T], 810, 1909), Road(Westbound, .95, [T, T, T, R], 0, 1073, 132), Road(Northbound, .95, [L, R], 228, 0, 251, 2)],
            Stages = [Stage(27, 3, (Northbound, L)), Stage(42, 3, (Eastbound, T), (Westbound, T)), Stage(22, 3, (Eastbound, L | T))],
        },
        Movements = Standing(0, 4, .45, 0, 0, 0),
    } : new()
    {
        Distance = 120,
        First = new()
        {
            Name = "서측", Approaches = [Road(Eastbound, .97, [T, T, T | R], 0, 1100, 110), Road(Westbound, .97, [L, T, T, T], 285, 925), Road(Southbound, .97, [L, R], 185, 0, 120, 2)],
            Stages = [Stage(30, 5, (Westbound, L | T)), Stage(25, 5, (Eastbound, T), (Westbound, T)), Stage(30, 5, (Southbound, L))],
        },
        Second = new()
        {
            Name = "동측", Approaches = [Road(Eastbound, .97, [L, T, T, T], 200, 1085), Road(Westbound, .97, [T, T, T | R], 0, 1085, 180), Road(Northbound, .97, [L, R], 125, 0, 210, 2)],
            Stages = [Stage(30, 5, (Eastbound, T), (Westbound, T)), Stage(25, 5, (Eastbound, L | T)), Stage(30, 5, (Northbound, L))],
        },
        Movements = Standing(0, 3, .46, 0, 3, .52),
    };

    private static DiamondPairMovement[] Standing(double west, double north, double eastLink, double east, double south, double westLink) =>
    [
        new(DiamondLeg.WestRoad, T) { Standing = west }, new(DiamondLeg.NorthRamp, L) { Standing = north }, new(DiamondLeg.EastLink, T) { Standing = eastLink },
        new(DiamondLeg.EastRoad, T) { Standing = east }, new(DiamondLeg.SouthRamp, L) { Standing = south }, new(DiamondLeg.WestLink, T) { Standing = westLink },
    ];

    private static bool Same(DiamondResult found, DiamondResult expected) => Math.Abs(found.Delay - expected.Delay) < 1e-6 && found.Los == expected.Los && found.Groups.Count == expected.Groups.Count &&
        found.Groups.All(group => expected.Groups.Any(other => other.Group.Leg == group.Group.Leg && other.Group.Code == group.Group.Code && other.Group.Lanes == group.Group.Lanes &&
            Math.Abs(other.Group.Demand - group.Group.Demand) < 1e-6 && Math.Abs(other.Group.SaturationFlow - group.Group.SaturationFlow) < 1e-6 && Math.Abs(other.EffectiveGreen - group.EffectiveGreen) < 1e-6 &&
            Math.Abs(other.Capacity - group.Capacity) < 1e-6 && Math.Abs(other.Delay - group.Delay) < 1e-6));

    internal static void Run()
    {
        // 편람 예제 1 has 4 vehicles more on the westbound link than leave junction 2, which the pair does not accept.
        var uneven = DiamondPair.Analyze(Example(1));
        Require(uneven is { Issue: DiamondPairIssue.Volume, Result: null } && uneven.Links[0].Matches && uneven.Links[1] is { Leaving: 1301, Entering: 1305 }, "예제 1의 교통량 차이");
        DiamondPairInput With(DiamondPairInput input, DiamondLeg leg, SignalTurn turn, Func<DiamondPairMovement, DiamondPairMovement> change) => input with
        { Movements = [.. input.Movements.Where(item => (item.Leg, item.Turn) != (leg, turn)), change(input.Movements.FirstOrDefault(item => (item.Leg, item.Turn) == (leg, turn)) ?? new(leg, turn))] };
        var first = With(Example(1), DiamondLeg.WestLink, T, item => item with { Volume = 726 });
        var book = DiamondExamples.Load(1);
        book = book with { Approaches = book.Approaches.Select(item => item.Leg == DiamondLeg.WestLink ? item with { Through = 726 } : item).ToArray() };
        foreach (var (name, input, expected) in new[] { ("예제 1", first, book), ("예제 2", Example(2), DiamondExamples.Load(2)) })
        {
            var found = DiamondPair.Analyze(input);
            Require(found.Result is { } result && Same(result, DiamondAnalysis.Calculate(expected)), $"편람 {name} {found.Issue} {found.Message} {found.Result?.Delay}");
            Require(found.Input!.Signals.All(signal => expected.Signals.Single(other => (other.Leg, other.Group) == (signal.Leg, signal.Group)) is var other && other.Green == signal.Green && other.Role == signal.Role &&
                Math.Abs(other.OverlapGreen - signal.OverlapGreen) < 1e-9 && other.LinkQueue == signal.LinkQueue), $"편람 {name} 신호");
        }
        var second = DiamondPair.Analyze(Example(2));
        Require(Math.Round(second.Result!.Delay, 1) == 59.4 && second.Result.Los == "C", "편람 예제 2 지체");
        // The cards of the cycle.
        Require(second.Phases.Select(phase => (phase.Start, phase.End)).SequenceEqual([(0, 35), (35, 65), (65, 100)]) && second.Phases[0].Empty.SequenceEqual([DiamondLeg.EastLink]) && second.Phases[1].Empty.SequenceEqual([DiamondLeg.WestLink]) &&
            second.Phases[2].Empty.Count == 0 && second.Phases[2].Green.All(item => item.Leg is DiamondLeg.NorthRamp or DiamondLeg.SouthRamp), "예제 2 현시");
        DiamondPairGreen Row(DiamondPairResult result, DiamondLeg leg, SignalTurn turn) => result.Greens.Single(row => (row.Leg, row.Turn) == (leg, turn));
        Require(Row(second, DiamondLeg.EastLink, T) is { Start: 0, End: 60, Green: 60, Empty: 30, Counts: true } east && Math.Round(east.Used!.Value, 1) == 30.6 && Row(second, DiamondLeg.WestLink, T) is { Empty: 25 }, "예제 2 방향별 시간");

        // Another start of the second junction makes other cards and asks for a new count.
        foreach (var offset in Enumerable.Range(0, 100))
        {
            var moved = DiamondPair.Analyze(Example(2) with { Offset = offset });
            Require(moved.Issue == (offset == 0 ? DiamondPairIssue.None : DiamondPairIssue.Standing) && Math.Abs(moved.Phases.Sum(phase => phase.End - phase.Start) - 100) < 1e-9 && moved.Phases[0].Start == 0, $"{offset}초 현시");
            // Second by second: the through signal of the link shows green and only the opposing left turn moves at the other junction.
            bool On(int at, int start, int length) => ((at - start) % 100 + 100) % 100 < length;
            int eastEmpty = 0, westEmpty = 0;
            for (var at = 0; at < 100; at++)
            {
                if (On(at, offset, 60) && On(at, 0, 30) && !On(at, 35, 25) && !On(at, 65, 30)) eastEmpty++;
                if (On(at, 0, 60) && On(at, offset + 35, 25) && !On(at, offset, 30) && !On(at, offset + 65, 30)) westEmpty++;
            }
            Require(Math.Abs(Row(moved, DiamondLeg.EastLink, T).Empty - eastEmpty) < 1e-9 && Math.Abs(Row(moved, DiamondLeg.WestLink, T).Empty - westEmpty) < 1e-9, $"{offset}초 빈 녹색");
            if (offset > 0) Require(DiamondPair.Analyze(Example(2) with { Offset = offset, CountedOffset = offset }).Result is not null, $"{offset}초 재조사");
        }
        Require(DiamondPair.Analyze(Example(2) with { Offset = 100 }).Result is { } round && Same(round, second.Result), "한 주기 뒤 시작");

        // The same road from north to south, and the junctions picked the other way round.
        SignalInput Turned(SignalInput input, int quarter)
        {
            SignalDirection[] compass = [Eastbound, Southbound, Westbound, Northbound];
            SignalDirection To(SignalDirection direction) => compass[(Array.IndexOf(compass, direction) + quarter) % 4];
            return input with { Approaches = input.Approaches.Select(approach => approach with { Direction = To(approach.Direction) }).ToArray(),
                Stages = input.Stages.Select(stage => stage with { Permissions = stage.Permissions.Select(item => item with { Direction = To(item.Direction) }).ToArray() }).ToArray() };
        }
        for (var quarter = 1; quarter < 4; quarter++)
            Require(DiamondPair.Analyze(Example(2) with { First = Turned(Example(2).First!, quarter), Second = Turned(Example(2).Second!, quarter) }).Result is { } turned && Same(turned, second.Result), $"{90 * quarter}도 돌린 도로");
        Require(DiamondPair.Analyze(Example(2) with { First = Example(2).Second, Second = Example(2).First, Movements = Standing(0, 3, .52, 0, 3, .46) }).Result is { } swapped && Math.Abs(swapped.Delay - second.Result.Delay) < 1e-9, "두 교차로 순서 바꾸기");

        // What stops the analysis, one at a time.
        SignalInput Change(SignalInput input, SignalDirection direction, Func<SignalApproach, SignalApproach> change) => input with { Approaches = input.Approaches.Select(item => item.Direction == direction ? change(item) : item).ToArray() };
        var good = Example(2);
        foreach (var (name, input, issue, words) in new (string, DiamondPairInput, DiamondPairIssue, string)[]
        {
            ("200m", good with { Distance = 200 }, DiamondPairIssue.TooFar, "200m 미만만"), ("교차로 하나", good with { Second = null }, DiamondPairIssue.Junction, "두 개"),
            ("교통량 없는 교차로", good with { Second = new() { Stages = good.Second!.Stages, Approaches = [] } }, DiamondPairIssue.Junction, "교차로 2"),
            ("주기", good with { Second = good.Second! with { Stages = [.. good.Second.Stages.Take(2), good.Second.Stages[2] with { Green = 50 }] } }, DiamondPairIssue.Cycle, "100초, 교차로 2 120초"),
            ("교통량", With(good, DiamondLeg.EastLink, T, item => item with { Volume = 1025 }), DiamondPairIssue.Volume, "60대/시"),
            ("서 있는 차", With(good, DiamondLeg.NorthRamp, L, item => item with { Standing = null }), DiamondPairIssue.Standing, "교차로 1 연결로 좌"),
            ("같은 쪽 연결로", good with { Second = Turned(good.First!, 0) }, DiamondPairIssue.Shape, "방향"),
            ("바깥 좌회전", good with { First = Change(good.First!, Eastbound, item => item with { Left = new(10) }) }, DiamondPairIssue.Shape, "좌회전할 수 없습니다"),
            ("유턴", good with { First = Change(good.First!, Westbound, item => item with { UTurn = new(10) }) }, DiamondPairIssue.Shape, "유턴"),
            ("비보호 좌회전", good with { First = Change(good.First!, Westbound, item => item with { PermissiveLeft = true }) }, DiamondPairIssue.Shape, "비보호"),
            ("좌·우 공용차로", good with { First = Change(good.First!, Southbound, item => item with { Lanes = [new(L | R, 3.5)] }) }, DiamondPairIssue.Shape, "좌·우 공용"),
            ("손실시간", good with { Second = good.Second! with { StartupLoss = 2 } }, DiamondPairIssue.Shape, "출발손실시간"),
        })
            Require(DiamondPair.Analyze(input) is { Result: null } held && held.Issue == issue && held.Message.Contains(words, StringComparison.Ordinal), $"{name} 안내 {DiamondPair.Analyze(input).Issue} {DiamondPair.Analyze(input).Message}");
        Require(DiamondPair.Analyze(good with { Distance = 199.9 }).Result is not null, "199.9m");

        // Values of each approach stay apart.
        var own = DiamondPair.Analyze(good with { Second = Change(good.Second!, Northbound, item => item with { Phf = .8, Left = new(100, 15, 10) }) });
        var plain = second.Result.Groups.Single(group => group.Group is { Leg: DiamondLeg.SouthRamp, Code: "LT" }).Group;
        var ramp = own.Result!.Groups.Single(group => group.Group is { Leg: DiamondLeg.SouthRamp, Code: "LT" }).Group;
        Require(Math.Abs(ramp.Demand - 125 / .8) < 1e-9 && Math.Abs(ramp.SaturationFlow / plain.SaturationFlow - 1.04 / (1 + .8 * (25 + 10.5) / 335)) < 1e-9 &&
            own.Result.Groups.Where(group => group.Group.Leg != DiamondLeg.SouthRamp).All(group => second.Result.Groups.Any(other => other.Group.Leg == group.Group.Leg && other.Group.Code == group.Group.Code && other.Capacity == group.Capacity)), "접근로별 PHF와 중차량");
        Require(new[] { (3, 881.7, 1.05), (3, 243.3, 1.1), (3, 636.3, 1.1), (2, 550, 1.02), (2, 542.5, 1.02), (1, 900, 1) }.All(item => DiamondPair.LaneUse(item.Item1, item.Item2) == item.Item3), "차로이용률계수");
    }
}
