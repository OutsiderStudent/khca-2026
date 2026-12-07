using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalLeftRightExchange()
    {
        var directory = Directory.CreateTempSubdirectory("khca-left-right-");
        try
        {
            var directions = new[] { SignalDirection.Southbound, SignalDirection.Westbound,
                SignalDirection.Northbound, SignalDirection.Eastbound };
            var south = directions[0];
            foreach (var hasThrough in new[] { false, true })
            {
                var lane = SignalTurn.Left | SignalTurn.Right | (hasThrough ? SignalTurn.Through : SignalTurn.None);
                var green = SignalTurn.Left | (hasThrough ? SignalTurn.Through : SignalTurn.None);
                var input = new SignalInput
                {
                    Approaches = directions.Select(direction => direction == south
                        ? new SignalApproach
                        {
                            Direction = direction, Lanes = [new(lane)], Left = new(40),
                            Through = new(hasThrough ? 55 : 0), Right = new(75),
                            RightTiming = new(0, 0) { NoPedestrianConflict = true },
                        }
                        : new SignalApproach
                        {
                            Direction = direction, Lanes = [new(SignalTurn.Through)], Through = new(90),
                        }).ToArray(),
                    Stages = directions.Select(direction => new SignalStage
                    {
                        Green = 22, Yellow = 3,
                        Permissions = [new(direction, direction == south ? green : SignalTurn.Through)],
                    }).ToArray(),
                };
                var expected = SignalAnalysis.Calculate(input);
                var path = Path.Combine(directory.FullName, "shared.khcs");
                SignalFiles.WriteOfficial(path, input);
                var lines = File.ReadAllLines(path);
                var laneCode = hasThrough ? 8 : 9;
                var indication = hasThrough ? 12 : 8;
                Check(lines.Any(line => line.StartsWith($"1|1|{laneCode}|", StringComparison.Ordinal)) &&
                    lines.Any(line => line.StartsWith($"0|0|0|22|1:{indication};", StringComparison.Ordinal)),
                    "KHCS 공용차로 코드와 차량 녹색 표시");
                if (!hasThrough)
                    File.AppendAllText(path, "1|3|T|1|97|0|0|Protected|\n"); // Stale duplicate of an absent movement.

                var reopened = SignalFiles.Read(path);
                var approach = reopened.Approaches.Single(item => item.Direction == south);
                Check(approach.Lanes.Single().Turns == lane && approach.Through.Cars == (hasThrough ? 55 : 0) &&
                    reopened.Stages[0].For(south) == green, "KHCS 공용차로 교통량과 녹색 왕복");
                Near(SignalAnalysis.Calculate(reopened).Delay, expected.Delay!.Value, 1e-9, "KHCS 공용차로 왕복 지체");
                SignalFiles.WriteOfficial(path, reopened);
                Check(File.ReadAllLines(path).Where(line => !line.StartsWith("# Saved:", StringComparison.Ordinal)).SequenceEqual(
                    lines.Where(line => !line.StartsWith("# Saved:", StringComparison.Ordinal))), "KHCS 공용차로 정규화 재저장");
            }
        }
        finally { directory.Delete(recursive: true); }
        Console.WriteLine("제8장 KHCS 코드 8·9, 현시 표시 12·8, 남은 직진 행 및 재저장 검증");
    }
}
