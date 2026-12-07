using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private static readonly SignalTurn[] ResultMovements =
        [SignalTurn.Through, SignalTurn.Left, SignalTurn.Right, SignalTurn.UTurn];

    private List<ResultPhaseDiagram.Movement> ResultPhaseMovements(DataGridViewRow row)
    {
        if (fiveLegTemplate is not null)
            return FivePhasePaths(row).Select(path => new ResultPhaseDiagram.Movement(path.Clock, path.Destination, path.Turn,
                path.Turn == SignalTurn.Right && !path.RightSignal)).ToList();

        var movements = new List<ResultPhaseDiagram.Movement>();
        foreach (var (direction, lanes) in Geometry())
        {
            var turns = PhaseTurn(row, 5 + (int)direction);
            var dedicatedRight = UsesDedicatedRight(direction);
            if (!dedicatedRight && lanes.Any(lane => lane.HasFlag(SignalTurn.Right)) &&
                (ShowConditionalRight(row, direction) || turns.HasFlag(SignalTurn.Through)))
                turns |= SignalTurn.Right;

            var origin = ResultClock(direction);
            foreach (var turn in ResultMovements)
            {
                if (!turns.HasFlag(turn)) continue;
                var destination = turn switch
                {
                    SignalTurn.Through => (origin + 6) % 12,
                    SignalTurn.Left => (origin + 3) % 12,
                    SignalTurn.Right => (origin + 9) % 12,
                    _ => origin,
                };
                var permissive = turn == SignalTurn.Right && !dedicatedRight ||
                    turn == SignalTurn.Left && (LeftMode(direction) == PermissiveLeft ||
                        LeftMode(direction) == CombinedLeft && turns.HasFlag(SignalTurn.Through));
                movements.Add(new(origin, destination, turn, permissive));
            }
        }
        return movements;
    }

    private static int ResultClock(SignalDirection direction) => direction switch
    {
        SignalDirection.Southbound => 0,
        SignalDirection.Westbound => 3,
        SignalDirection.Northbound => 6,
        SignalDirection.Eastbound => 9,
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };
}
