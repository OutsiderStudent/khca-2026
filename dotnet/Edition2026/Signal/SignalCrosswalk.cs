namespace Khcm.Edition2026;

// Estimated pedestrian green of an approach's own crosswalk when no surveyed pedestrian signal times are given (user
// decision 2026-12-01). 편람 2.5.2.2·표 8-10: a right turn on red enters while the approach's crosswalk shows 보행적색 (the
// red interval splits into 선행·후행 적색 around its 보행녹색), and a U-turn on red enters during that 보행녹색.
// Duration: 보행진입시간 7초 + 횡단보도 길이 / 보행속도 (경찰청 교통신호기 설치·운영·관리 업무편람: 1.0 m/s, 보행약자
// 0.8, 보호구역 0.7). Start: the crosswalk across this approach's leg is walked with the crossing through movements, so
// its green starts with the first phase after this approach's through green in which a crossing approach's through runs.
public static class SignalCrosswalk
{
    public const double EntryTime = 7;
    public const double DefaultWalkingSpeed = 1.0;

    public static double Duration(double crosswalkMetres, double? walkingSpeed) =>
        EntryTime + crosswalkMetres / (walkingSpeed is > 0 ? walkingSpeed.Value : DefaultWalkingSpeed);

    // (start, duration) in seconds from the start of phase 1, or null without a crosswalk or a red interval.
    // crossing: whether a phase lets a crossing movement through (a 3·4-leg crossing approach, a 5·6-leg other leg).
    public static (double Start, double Duration)? EstimatedGreen(IReadOnlyList<SignalStage> stages, SignalDirection direction,
        double crosswalkMetres, double? walkingSpeed, Func<SignalStage, bool>? crossing = null)
    {
        if (crosswalkMetres <= 0 || stages.Count == 0) return null;
        crossing ??= stage => Crossing(direction).Any(other => stage.For(other).HasFlag(SignalTurn.Through));
        bool Moving(SignalStage stage) => stage.For(direction).HasFlag(SignalTurn.Through);
        var count = stages.Count;
        var lastGreen = Enumerable.Range(0, count).LastOrDefault(i => Moving(stages[i]), -1);
        if (lastGreen < 0) return null;
        // From the phase after the through green, cyclically, while the approach stays red.
        int? chosen = null, firstRed = null;
        for (var step = 1; step <= count; step++)
        {
            var i = (lastGreen + step) % count;
            if (Moving(stages[i])) continue;
            firstRed ??= i;
            if (crossing(stages[i])) { chosen = i; break; }
        }
        if ((chosen ?? firstRed) is not int index) return null;
        var cycle = stages.Sum(stage => stage.Green + stage.Yellow + stage.AllRed);
        var start = stages.Take(index).Sum(stage => stage.Green + stage.Yellow + stage.AllRed);
        // The red interval that contains the start: the pedestrian green stays inside it.
        var red = 0.0;
        for (var step = 0; step < count; step++)
        {
            var stage = stages[(index + step) % count];
            if (Moving(stage)) break;
            red += stage.Green + stage.Yellow + stage.AllRed;
        }
        var duration = Math.Min(Math.Ceiling(Duration(crosswalkMetres, walkingSpeed)), Math.Max(1, Math.Min(red, cycle) - 1));
        return (start, duration);
    }

    private static SignalDirection[] Crossing(SignalDirection direction) => direction switch
    {
        SignalDirection.Northbound or SignalDirection.Southbound => [SignalDirection.Eastbound, SignalDirection.Westbound],
        SignalDirection.Eastbound or SignalDirection.Westbound => [SignalDirection.Northbound, SignalDirection.Southbound],
        _ => [],
    };
}
