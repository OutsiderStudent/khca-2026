using KHCM2019.신호교차로;

namespace Khcm.Desktop;

internal static class SignalTopology
{
    internal const int PermissiveLeft = 2;
    internal static readonly string[] Directions = ["SB", "SWB", "WB", "NWB", "NB", "NEB", "EB", "SEB"];

    internal static int BusDestination(int source, int column) => (source + column + 1) % 8;

    internal static IEnumerable<int> Destinations(IReadOnlyList<bool> active, int source) =>
        Enumerable.Range(1, 7).Select(offset => (source + offset) % 8).Where(i => active[i]);

    internal static bool[] PermissiveLeftApproaches(신호교차로데이터처리 signal, int[][,] general)
    {
        var active = signal.v접근로활성;
        var result = new bool[active.Length];
        for (var source = 0; source < active.Length; source++)
        {
            if (!active[source]) continue;
            for (var phase = 0; phase < general.Length && phase < signal.v현시수; phase++)
            {
                var from = source;
                if (Destinations(active, from).Any(to => general[phase][from, to] == PermissiveLeft &&
                    ReceivingMovement(signal, from, to) == RoadMovement.Left))
                {
                    result[source] = true;
                    break;
                }
            }
        }
        return result;
    }

    internal static void ApplyPermissiveLeftFlags(신호교차로데이터처리 signal, int[][,] general, bool[] previous)
    {
        var selected = PermissiveLeftApproaches(signal, general);
        for (var i = 0; i < selected.Length; i++)
        {
            // Preserve legacy approach-level inputs when there was no phase assignment.
            if (selected[i] || previous[i])
                signal.접근로[i].v비보호좌회전여부 = selected[i];
        }
    }

    internal static RoadMovement ReceivingMovement(신호교차로데이터처리 signal, int source, int destination)
        => Classify(ReadMovement(signal, source, destination).Turn);

    internal static RoadMovement Classify(string turn) => turn switch
    {
        "직진" => RoadMovement.Straight,
        "좌회전" => RoadMovement.Left,
        "우회전" => RoadMovement.Right,
        _ => RoadMovement.Other,
    };

    internal static (string Turn, decimal Volume) ReadMovement(신호교차로데이터처리 signal, int source, int destination)
    {
        var active = signal.v접근로활성;
        var index = active[source] ? Array.IndexOf(Destinations(active, source).ToArray(), destination) : -1;
        var approach = signal.접근로[source];
        var turn = index >= 0 && approach.v회전타입 is { } types && index < types.Length ? types[index] : null;
        var volume = index >= 0 && approach.v교통량 is { } volumes && index < volumes.Length ? volumes[index] : 0;
        var offset = (destination - source + 8) % 8;
        return (string.IsNullOrWhiteSpace(turn) ? offset < 4 ? "좌회전" : offset == 4 ? "직진" : "우회전" : turn, volume);
    }

    internal static void RemapApproaches(신호교차로데이터처리 signal, bool[] active)
    {
        var old = signal.v접근로활성;
        if (old.SequenceEqual(active))
            return;

        for (var source = 0; source < active.Length; source++)
        {
            ref var approach = ref signal.접근로[source];
            var destinations = Destinations(active, source).ToArray();
            var types = new string[destinations.Length];
            var volumes = new decimal[destinations.Length];
            for (var index = 0; index < destinations.Length; index++)
            {
                (types[index], volumes[index]) = ReadMovement(signal, source, destinations[index]);
            }
            approach.v회전타입 = types;
            approach.v교통량 = volumes;
        }
        signal.v접근로활성 = (bool[])active.Clone();
    }
}
