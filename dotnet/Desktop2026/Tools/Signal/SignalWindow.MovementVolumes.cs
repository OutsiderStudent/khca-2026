using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private const string MissingMovementVolumes = "갈래가 없는 이동류에 교통량이 있습니다.";

    private static SignalDirection CardinalExit(SignalDirection origin, SignalTurn turn)
    {
        if (turn == SignalTurn.UTurn) return origin;
        var from = SignalDrawingMap.Outward(SignalDrawingMap.CardinalClock(origin));
        var wanted = turn switch
        {
            SignalTurn.Left => RoadMovement.Left,
            SignalTurn.Right => RoadMovement.Right,
            _ => RoadMovement.Straight,
        };
        return Directions.Single(candidate => candidate != origin &&
            SignalDrawingMap.Movement(from, SignalDrawingMap.Outward(SignalDrawingMap.CardinalClock(candidate))) == wanted);
    }

    private static string CardinalMovementLabel(SignalDirection origin, int column) =>
        $"{SignalDrawingMap.DirectionLabel(origin)} {MovementColumns[column]}";

    private static string? CardinalVolumeRestriction(SignalDirection origin, int column, IReadOnlySet<SignalDirection> available)
    {
        var exit = CardinalExit(origin, CardinalTrafficTurns[column]);
        if (available.Contains(exit)) return null;
        var side = exit switch
        {
            SignalDirection.Southbound => "북측", SignalDirection.Westbound => "동측",
            SignalDirection.Northbound => "남측", _ => "서측",
        };
        return $"{side} 갈래가 없어 {CardinalMovementLabel(origin, column)}이 없습니다.";
    }

    private sealed record VolumeRestriction(string Label, DataGridViewCell[] Cells)
    {
        internal string? Description
        {
            get
            {
                var entries = Cells.Select(cell => cell.Value?.ToString()).Where(TrafficVolumeGrid.HasStoredVolume).ToArray();
                if (entries.Length == 0) return null;
                if (entries.All(text => decimal.TryParse(text, out _)))
                    return $"{Label} {entries.Sum(text => decimal.Parse(text!)):0.##}대/시";
                return $"{Label} ({string.Join(" · ", entries)})";
            }
        }

        internal void Clear()
        {
            foreach (var cell in Cells) cell.Value = "0";
        }
    }

    private IEnumerable<VolumeRestriction> CardinalVolumeRestrictions(IReadOnlySet<SignalDirection> available,
        SignalDirection? onlyExit = null)
    {
        foreach (var origin in TabOrder.Where(available.Contains))
            for (var column = 0; column < CardinalTrafficTurns.Length; column++)
            {
                var exit = CardinalExit(origin, CardinalTrafficTurns[column]);
                if (available.Contains(exit) || onlyExit.HasValue && exit != onlyExit) continue;
                yield return new(CardinalMovementLabel(origin, column),
                    Enumerable.Range(0, VehicleRows.Length).Select(vehicle => VolumeCell(origin, vehicle, column)).ToArray());
            }
    }

    private SignalFiveLegGeometry? LiveMovementGeometry()
    {
        if (fiveLegTemplate?.FiveLegGeometry is not { } original || fiveRoads.Rows.Count != original.Legs.Count) return null;
        try { return original with { Legs = ReadFiveLegs(original, fiveRoads.Rows.Cast<DataGridViewRow>().ToDictionary(LegId)) }; }
        catch (InvalidDataException) { return null; }
    }

    private IEnumerable<VolumeRestriction> FiveVolumeRestrictions(SignalFiveLegGeometry geometry)
    {
        foreach (var leg in geometry.Legs.Where(leg => leg.HasEntry))
        {
            if (LegRow(fiveVolumes, leg.Id) is not { } row) continue;
            var kinds = geometry.GuideDestinations(leg.Id, 1).Select(move => move.Kind).ToHashSet();
            for (var column = 0; column < FiveTrafficKinds.Length; column++)
            {
                if (kinds.Contains(FiveTrafficKinds[column])) continue;
                yield return new($"{SignalDrawingMap.LegDirectionLabel(leg.Clock)} {FiveMovementNames[column]}",
                    Enumerable.Range(0, VehicleRows.Length).Select(vehicle => row.Cells[FiveVolumeColumns[vehicle, column]]).ToArray());
            }
        }
    }

    private string? MissingVolumeMessage()
    {
        var restrictions = fiveLegTemplate is null ? CardinalVolumeRestrictions(Geometry().Keys.ToHashSet()) :
            LiveMovementGeometry() is { } geometry ? FiveVolumeRestrictions(geometry) : [];
        var details = string.Join(", ", restrictions.Select(item => item.Description).OfType<string>());
        return details.Length == 0 ? null : $"{MissingMovementVolumes}\n{details}\n교통량·기타에서 해당 값을 0으로 수정하세요.";
    }

    private static (SignalInput Cleared, string[] Losses) ClearFiveVolumesForRemoval(SignalInput input, SignalDirection removed)
    {
        var geometry = input.FiveLegGeometry!;
        var removedLeg = geometry.Legs.Single(leg => leg.Direction == removed);
        var reduced = geometry with { Legs = geometry.Legs.Where(leg => leg.Id != removedLeg.Id).ToArray() };
        var details = new List<string>();
        var approaches = input.Approaches.Select(approach =>
        {
            if (approach.Direction == removed) return approach;
            var leg = geometry.Legs.Single(item => item.Direction == approach.Direction);
            var before = geometry.GuideDestinations(leg.Id, 1).ToDictionary(move => move.Kind, move => move.To);
            var after = reduced.Legs.Count == 5 ? reduced.GuideDestinations(leg.Id, 1).ToDictionary(move => move.Kind, move => move.To) : null;
            SignalVolume Clear(string kind, int column, SignalVolume volume)
            {
                if (!before.TryGetValue(kind, out var exit)) return volume;
                var branch = kind is "TL" or "TR";
                if (exit != removedLeg.Id && (!branch || after?.GetValueOrDefault(kind) == exit)) return volume;
                if (!volume.IsEmpty()) details.Add($"{SignalDrawingMap.LegDirectionLabel(leg.Clock)} {FiveMovementNames[column]} {volume.Total:0.##}대/시");
                return new();
            }
            return approach with
            {
                Left = Clear("L", 0, approach.Left),
                Through = Clear("T", 1, approach.Through),
                Right = Clear("R", 2, approach.Right),
                BranchDemand = approach.BranchDemand is { } branches
                    ? new(Clear("TL", 3, branches.Left), Clear("TR", 4, branches.Right)) : null,
            };
        }).ToArray();
        var recorded = geometry.Movements.Select(move =>
        {
            if (move.To != removedLeg.Id || !move.Active || move.Cars == 0 && move.Heavy == 0) return move;
            var origin = geometry.Legs.Single(leg => leg.Id == move.From);
            var movement = Array.IndexOf(FiveTrafficKinds, move.Kind);
            var label = movement < 0 ? move.Kind : FiveMovementNames[movement];
            details.Add($"{SignalDrawingMap.LegDirectionLabel(origin.Clock)} {label} 기종점 기록 {move.Cars + move.Heavy:0.##}대/시");
            return move with { Cars = 0, Heavy = 0 };
        }).ToArray();
        return (input with { Approaches = approaches, FiveLegGeometry = geometry with { Movements = recorded } }, details.ToArray());
    }
}
