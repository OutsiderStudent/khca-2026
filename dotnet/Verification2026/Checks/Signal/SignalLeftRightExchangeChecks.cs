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
                            Direction = direction, Lanes = [new(lane, Queue: 3)], Left = new(40),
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
                if (!hasThrough)
                {
                    // Hold demand and green fixed while distinguishing the arrow-only
                    // left/right lane from a marked left/through/right lane.
                    var leftRight = expected.Approaches.Single(item => item.Direction == south);
                    var group = leftRight.Groups.Single();
                    var details = group.RightTurn!.Movements;
                    var leftGreen = details.Single(move => move.Turn == SignalTurn.Left);
                    var greenRight = details[^1];
                    Near(greenRight.UniformDelay, input.Cycle * greenRight.Demand / 75 / 2, 1e-9,
                        "좌·우 공용에서 좌회전 대기에 막힌 녹색 우회전 균일지체");
                    var greenRatio = leftGreen.EffectiveGreen / input.Cycle;
                    var greenSaturation = (leftGreen.Demand + greenRight.Demand) / (leftGreen.Capacity + greenRight.Capacity);
                    Near(leftGreen.UniformDelay, .5 * input.Cycle * Math.Pow(1 - greenRatio, 2) /
                        (1 - Math.Min(1, greenSaturation) * greenRatio), 1e-9, "좌·우 공용 좌회전 균일지체");

                    var queueFraction = 3 / (group.Capacity - group.Demand) / input.AnalysisPeriod;
                    var rightUniform = details.Where(move => move.Turn == SignalTurn.Right)
                        .Sum(move => move.Demand * move.UniformDelay) / 75;
                    var rightDelay = leftRight.Directions!.Single(move => move.Turn == SignalTurn.Right).Delay;
                    Near(rightDelay, queueFraction * input.Cycle / 2 +
                        (1 - queueFraction) * (rightUniform + group.IncrementalDelay) + group.QueueDelay, 1e-9,
                        "좌·우 공용 우회전 초기대기 지체");

                    var threeMovement = input with
                    {
                        Approaches = input.Approaches.Select(item => item.Direction != south ? item :
                            item with { Lanes = [new(SignalTurn.Left | SignalTurn.Through | SignalTurn.Right, Queue: 3)] }).ToArray(),
                        Stages = [input.Stages[0] with { Permissions = [new(south, SignalTurn.Left | SignalTurn.Through)] },
                            .. input.Stages.Skip(1)],
                    };
                    var unchanged = SignalAnalysis.Calculate(threeMovement).Approaches.Single(item => item.Direction == south).Groups.Single();
                    Near(unchanged.Capacity, group.Capacity, 1e-9, "좌·우와 직진 0인 좌·직·우의 공급 보존");
                    Check(unchanged.RightTurn!.Movements[^1].UniformDelay < greenRight.UniformDelay,
                        "실제 직진 0인 코드 8은 좌·우 전용 지체 분기를 사용하지 않음");
                }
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
