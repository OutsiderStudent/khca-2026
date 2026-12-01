namespace Khcm.Edition2026;

// Estimated pedestrian green for a right turn on red when no surveyed pedestrian signal times are given (user decision
// 2026-12-01). Duration: 보행진입시간 7초 + 횡단보도 길이 / 보행속도 (경찰청 교통신호기 설치·운영·관리 업무편람:
// 1.0 m/s, 보행약자 0.8, 보호구역 0.7). Start: the crosswalk the right turn crosses runs parallel to this approach's
// axis, so its green starts with the opposite approach's through green while this approach is red; without such a phase,
// with this approach's own through green.
public static class SignalCrosswalk
{
    public const double EntryTime = 7;
    public const double DefaultWalkingSpeed = 1.0;

    // The approach whose leg the right turn of an approach leaves by (the leg to its right).
    public static SignalDirection RightExit(SignalDirection direction) => direction switch
    {
        SignalDirection.Northbound => SignalDirection.Westbound,
        SignalDirection.Westbound => SignalDirection.Southbound,
        SignalDirection.Southbound => SignalDirection.Eastbound,
        SignalDirection.Eastbound => SignalDirection.Northbound,
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };

    public static SignalDirection Opposite(SignalDirection direction) => direction switch
    {
        SignalDirection.Northbound => SignalDirection.Southbound,
        SignalDirection.Southbound => SignalDirection.Northbound,
        SignalDirection.Eastbound => SignalDirection.Westbound,
        SignalDirection.Westbound => SignalDirection.Eastbound,
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };

    public static double Duration(double crosswalkMetres, double? walkingSpeed) =>
        EntryTime + crosswalkMetres / (walkingSpeed is > 0 ? walkingSpeed.Value : DefaultWalkingSpeed);

    // (start, duration) in seconds from the start of phase 1, or null when the phases give no through green.
    public static (double Start, double Duration)? EstimatedGreen(IReadOnlyList<SignalStage> stages, SignalDirection direction,
        double crosswalkMetres, double? walkingSpeed)
    {
        if (crosswalkMetres <= 0 || stages.Count == 0) return null;
        var cycle = stages.Sum(stage => stage.Green + stage.Yellow + stage.AllRed);
        var opposite = Opposite(direction);
        int Find(Func<SignalStage, bool> test)
        {
            for (var i = 0; i < stages.Count; i++) if (test(stages[i])) return i;
            return -1;
        }
        var index = Find(stage => stage.For(opposite).HasFlag(SignalTurn.Through) && !stage.For(direction).HasFlag(SignalTurn.Through));
        if (index < 0) index = Find(stage => stage.For(direction).HasFlag(SignalTurn.Through));
        if (index < 0) return null;
        var start = stages.Take(index).Sum(stage => stage.Green + stage.Yellow + stage.AllRed);
        var duration = Math.Min(Math.Ceiling(Duration(crosswalkMetres, walkingSpeed)), Math.Max(1, cycle - 1));
        return (start, duration);
    }
}
