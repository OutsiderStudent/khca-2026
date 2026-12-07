namespace Khcm.Edition2026;

public static class UnsignalizedLaneMarkings
{
    private const SignalTurn Movements = SignalTurn.Left | SignalTurn.Through | SignalTurn.Right;

    public static bool IsValid(IReadOnlyList<SignalTurn> markings) =>
        markings.Count is >= 1 and <= UnsignalizedInput.MaxApproachLanes &&
        markings.All(marking => (marking & ~Movements) == SignalTurn.None);
}
