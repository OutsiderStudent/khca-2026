namespace Khcm.Desktop;

internal enum RoadMovement { Other, Left, Straight, Right }

internal static class RoadLaneRules
{
    internal static RoadMovement ByBearing(int source, int destination) =>
        ((destination - source + 8) % 8) switch
        {
            4 => RoadMovement.Straight,
            1 or 2 or 3 => RoadMovement.Left,
            5 or 6 or 7 => RoadMovement.Right,
            _ => RoadMovement.Other,
        };

    internal static int? RightTurnDestination(int source, IReadOnlyList<bool> active, Func<int, int, RoadMovement> movement)
    {
        if (!active[source]) return null;
        for (var offset = 7; offset >= 1; offset--)
        {
            var destination = (source + offset) % active.Count;
            if (active[destination] && movement(source, destination) == RoadMovement.Right)
                return destination;
        }
        return null;
    }

    internal static int[] ReceivingLaneCounts(IReadOnlyList<bool> active, IReadOnlyList<int> counts,
        IReadOnlyList<int[]> markings, Func<int, int, RoadMovement> movement)
    {
        var receiving = active.Select(enabled => enabled ? 1 : 0).ToArray();
        for (var source = 0; source < active.Count; source++)
        {
            if (!active[source]) continue;
            int straight = 0, left = 0;
            for (var lane = 0; lane < counts[source]; lane++)
            {
                var marking = markings[source][lane];
                if (marking is 2 or 4 or 6 or 8 or 9 or 10) straight++;
                if (marking is 1 or 3 or 5 or 8 or 9 or 11) left++;
            }

            for (var destination = 0; destination < active.Count; destination++)
            {
                if (source == destination || !active[destination]) continue;
                var minimum = movement(source, destination) switch
                {
                    RoadMovement.Straight => straight,
                    RoadMovement.Left => left,
                    _ => 0,
                };
                receiving[destination] = Math.Max(receiving[destination], minimum);
            }
        }
        return receiving;
    }
}
