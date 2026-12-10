using Khcm.Edition2026;

internal static class SignalSharedPermissiveChecks
{
    private const SignalTurn LeftThrough = SignalTurn.Left | SignalTurn.Through;
    private const SignalTurn ThroughRight = SignalTurn.Through | SignalTurn.Right;

    public static void Verify()
    {
        var folder = Directory.CreateTempSubdirectory("khca-shared-permissive-");
        try
        {
            foreach (var layout in new[] { "two-lane", "three-lane", "opposite-through" })
            {
                var input = Input(layout);
                var result = SignalAnalysis.Calculate(input);
                var north = result.Approaches.Single(a => a.Direction == SignalDirection.Northbound);
                var south = input.Approaches.Single(a => a.Direction == SignalDirection.Southbound);
                Require(north.PermissiveLeft is { Capacity: > 0, OpposingDemand: var demand } &&
                    Math.Abs(demand - south.Through.Equivalent(south.Phf)) < 1e-9 &&
                    north.PermissiveLeft.OpposingLanes == south.Lanes.Count &&
                    north.LaneAllocation is { } lanes && Math.Abs(lanes.Sum(l => l.Through) - 305 / .87) < 1e-9 &&
                    double.IsFinite(result.Delay.GetValueOrDefault(double.NaN)), $"{layout} 좌·직 배정과 대향 직진량");

                var native = Path.Combine(folder.FullName, layout + ".khcm26");
                SignalFiles.Write(native, input);
                var official = Path.Combine(folder.FullName, layout + ".khcs");
                SignalFiles.WriteOfficial(official, input);
                if (layout == "two-lane") UseCircularOnly(official);
                foreach (var file in new[] { native, official })
                {
                    var reopened = SignalFiles.Read(file);
                    Require(input.Approaches.All(expected => reopened.Approaches.Single(a => a.Direction == expected.Direction) is var actual &&
                            actual.PermissiveLeft == expected.PermissiveLeft && actual.Phf == expected.Phf &&
                            actual.Lanes.SequenceEqual(expected.Lanes)) &&
                        input.Stages.Zip(reopened.Stages).All(pair => input.Approaches.All(a =>
                            pair.First.For(a.Direction) == pair.Second.For(a.Direction))) &&
                        Math.Abs(SignalAnalysis.Calculate(reopened).Delay!.Value - result.Delay!.Value) < 1e-9,
                        $"{layout} {Path.GetExtension(file)} 왕복");
                }
            }
            var blocked = Input("opposite-through");
            blocked = blocked with { Approaches = blocked.Approaches.Select(a =>
                a.Direction == SignalDirection.Southbound ? a with { Through = new(1350) } : a).ToArray() };
            var northBlocked = SignalAnalysis.Calculate(blocked).Approaches.Single(a => a.Direction == SignalDirection.Northbound);
            Require(northBlocked.PermissiveLeft is { EffectiveGreen: 0, Capacity: 0 } &&
                northBlocked.Groups.Single(g => g.Turns == SignalTurn.Left) is { Los: "FF", Delay: double.PositiveInfinity },
                "대향 대기행렬이 녹색 내 해소되지 않으면 좌회전 처리 불가");
            Console.WriteLine("신호 좌·직 공용 비보호 · 2·3차로 및 대향 직진 전용 · 두 형식·원형녹색 왕복");
        }
        finally { folder.Delete(recursive: true); }
    }

    private static SignalInput Input(string layout)
    {
        var input = SignalExamples.FourLegBlank(lanes: true);
        return input with
        {
            Approaches = input.Approaches.Select(a =>
            {
                var oppositeThrough = layout == "opposite-through" && a.Direction == SignalDirection.Southbound;
                return a with
                {
                    PermissiveLeft = !oppositeThrough, Phf = .87,
                    Left = new(oppositeThrough ? 0 : 135), Through = new(305), Right = new(oppositeThrough ? 0 : 120),
                    RightTiming = oppositeThrough ? null : new(0, 0) { NoPedestrianConflict = true },
                    Lanes = oppositeThrough ? [new(SignalTurn.Through, 3)] : layout == "three-lane"
                        ? [new(LeftThrough, 3), new(SignalTurn.Through, 3), new(ThroughRight, 3)]
                        : [new(LeftThrough, 3), new(ThroughRight, 3)],
                };
            }).ToArray(),
            Stages = new[] { true, false }.Select(vertical => new SignalStage
            {
                Green = 27, Yellow = 3,
                Permissions = input.Approaches.Where(a => vertical == (a.Direction is SignalDirection.Northbound or SignalDirection.Southbound))
                    .Select(a => new SignalPermission(a.Direction, layout == "opposite-through" && a.Direction == SignalDirection.Southbound
                        ? SignalTurn.Through : LeftThrough)).ToArray(),
            }).ToArray(),
        };
    }

    private static void UseCircularOnly(string path)
    {
        var section = "";
        var revised = new List<string>();
        foreach (var line in File.ReadLines(path))
        {
            if (line.StartsWith('[')) section = line;
            var cells = line.Split('|');
            if (section == "[PhaseMovements]" && cells.Length == 9 && cells[3] == "1")
            {
                cells[3] = "0";
                cells[8] = "Protected";
            }
            if (section == "[SegmentMovements]" && cells.Length == 6 && cells[4] is "L" or "R") continue;
            if (section == "[Movements]" && cells.Length == 9 && cells[2] == "L")
            {
                cells[6] = "0";
                cells[7] = "Protected";
            }
            revised.Add(string.Join('|', cells));
        }
        File.WriteAllLines(path, revised);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
