using Khcm.Edition2026;

namespace Khcm.Desktop;

internal readonly record struct FiveLegLaneMovement(SignalTurn Turns, SignalThroughRoutes Through = SignalThroughRoutes.None)
{
    internal static readonly string[] MovementKinds = ["L", "TL", "T", "TR", "R"];
    internal static readonly FiveLegLaneMovement[] Choices =
    [
        new(SignalTurn.None), new(SignalTurn.Left), new(SignalTurn.Right),
        new(SignalTurn.Through, SignalThroughRoutes.Main), new(SignalTurn.Through | SignalTurn.Right, SignalThroughRoutes.Main),
        new(SignalTurn.Through, SignalThroughRoutes.Left), new(SignalTurn.Through, SignalThroughRoutes.Right),
        new(SignalTurn.Through, SignalThroughRoutes.Left | SignalThroughRoutes.Right),
        new(SignalTurn.Through, SignalThroughRoutes.Left | SignalThroughRoutes.Main),
        new(SignalTurn.Through, SignalThroughRoutes.Main | SignalThroughRoutes.Right),
        new(SignalTurn.Through, SignalThroughRoutes.Left | SignalThroughRoutes.Main | SignalThroughRoutes.Right),
    ];

    internal bool HasBranch => (Through & (SignalThroughRoutes.Left | SignalThroughRoutes.Right)) != 0;

    internal bool Allows(string kind) => kind switch
    {
        "L" => Turns.HasFlag(SignalTurn.Left), "R" => Turns.HasFlag(SignalTurn.Right),
        "TL" => Through.HasFlag(SignalThroughRoutes.Left), "T" => Through.HasFlag(SignalThroughRoutes.Main),
        "TR" => Through.HasFlag(SignalThroughRoutes.Right), _ => false,
    };

    public override string ToString()
    {
        if (Turns == SignalTurn.None) return "미지정";
        if (Allows("L")) return "좌회전";
        if (Turns == SignalTurn.Right) return "우회전";
        if (Allows("R")) return "주 직진 + 우회전";
        var choice = this;
        return string.Join(" + ", new[] { ("TL", "직진(좌)"), ("T", "주 직진"), ("TR", "직진(우)") }
            .Where(item => choice.Allows(item.Item1)).Select(item => item.Item2));
    }

    internal static IReadOnlyDictionary<int, FiveLegLaneMovement> Suggest(IReadOnlyList<FiveLegLaneMovement> lanes,
        IReadOnlyList<string> observedKinds)
    {
        var empty = Enumerable.Range(0, lanes.Count).Where(i => lanes[i].Turns == SignalTurn.None).ToArray();
        var missing = observedKinds.Where(kind => MovementKinds.Contains(kind) && !lanes.Any(lane => lane.Allows(kind))).Distinct().ToArray();
        if (empty.Length == 0 || missing.Length == 0) return new Dictionary<int, FiveLegLaneMovement>();
        if (empty.Length == 1 && Choice(missing) is { } shared)
            return new Dictionary<int, FiveLegLaneMovement> { [empty[0]] = shared };
        if (empty.Length != missing.Length) return new Dictionary<int, FiveLegLaneMovement>();
        return empty.Zip(missing).ToDictionary(pair => pair.First, pair => Choice([pair.Second])!.Value);

        static FiveLegLaneMovement? Choice(string[] kinds) => Choices.Where(choice => kinds.All(choice.Allows) &&
            MovementKinds.Count(choice.Allows) == kinds.Length)
            .Select(choice => (FiveLegLaneMovement?)choice).FirstOrDefault();
    }
}
