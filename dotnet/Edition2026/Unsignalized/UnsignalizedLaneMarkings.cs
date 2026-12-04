namespace Khcm.Edition2026;

public static class UnsignalizedLaneMarkings
{
    private const SignalTurn Left = SignalTurn.Left, Through = SignalTurn.Through, Right = SignalTurn.Right;

    public static SignalTurn[] Choices(SignalTurn[] markings, int index, SignalTurn allowed)
    {
        SignalTurn[] candidates = markings.Length == 1 ? [allowed]
            : index == markings.Length - 1 && (allowed & Right) != 0 ? [Through | Right, Right]
            : [Left, Left | Through, Through];
        var display = (SignalTurn[])markings.Clone();
        return candidates.Select(turn => turn & allowed).Append(markings[index]).Distinct().Where(turn =>
        {
            display[index] = turn;
            return IsCompatible(display);
        }).ToArray();
    }

    public static bool IsCompatible(IReadOnlyList<SignalTurn> markings)
    {
        if (markings.Count is < 1 or > UnsignalizedInput.MaxApproachLanes) return false;
        var inner = SignalTurn.None;
        foreach (var marking in markings)
        {
            if (marking == SignalTurn.None || (marking & ~(Left | Through | Right)) != 0) return false;
            if (((marking & Left) != 0 && (inner & (Through | Right)) != 0) ||
                ((marking & Through) != 0 && (inner & Right) != 0)) return false;
            inner |= marking;
        }
        return true;
    }
}
