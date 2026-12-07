using Khcm.Edition2026;

internal static class SignalQueueChecks
{
    public static void Verify()
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");
        var folder = Directory.CreateTempSubdirectory("khcm26-signal-queue-");
        try
        {
            var cardinal = Path.Combine(fixtures, "Cardinal", "four-separate.khcs");
            var six = Path.Combine(fixtures, "FiveLeg", "six.khcs");
            var local = Path.Combine(folder.FullName, "queue.khcm26");
            var exchange = Path.ChangeExtension(local, "khcs");
            foreach (var (file, laneIndex, queue, expectedDelay) in new[]
            {
                (cardinal, 0, 2.8, 56.71804674398399), (cardinal, 0, 2.8125, 56.720676981873112),
                (six, 0, 2.8, 70.107851576709749), (six, 1, 2.8, 70.1617881218831),
                (six, 2, 2.8, 70.08549914584317),
            })
            {
                var input = SignalFiles.Read(file);
                var approach = input.Approaches[0];
                var lanes = approach.Lanes.ToArray();
                lanes[laneIndex] = lanes[laneIndex] with { Queue = queue };
                var edited = input with { Approaches = [approach with { Lanes = lanes }, .. input.Approaches.Skip(1)] };
                SignalFiles.Write(local, edited);
                var native = SignalFiles.Read(local);
                SignalFiles.WriteOfficial(exchange, native);
                var imported = SignalFiles.Read(exchange);
                if (!native.Approaches[0].Lanes.SequenceEqual(lanes) || !imported.Approaches[0].Lanes.SequenceEqual(lanes) ||
                    SignalFiles.KhcsRoundsInitialQueue(imported) != (queue == 2.8125))
                    throw new InvalidOperationException("제8장 초기대기행렬 입력 보존");
                var result = SignalAnalysis.Calculate(imported);
                if (result.Delay is not double delay || Math.Abs(delay - expectedDelay) > 1e-8)
                    throw new InvalidOperationException($"제8장 초기대기행렬 지체 {result.Delay:R}");
                if (file == six && laneIndex == 2)
                {
                    var right = result.Approaches[0].Groups.Single(g => g.Turns == SignalTurn.Right);
                    var movements = result.ImportedMovementResults!.Where(m => m.ApproachId == 1 && m.Code is "RTOG" or "RTOR");
                    if (right.QueueDelay <= 0 || Math.Abs(right.Delay - movements.Sum(m => m.Delay * m.Demand) / right.Demand) > 1e-8)
                        throw new InvalidOperationException("제8장 표 8-45 우회전 이동류와 차로군 지체");
                }
            }
            var lines = File.ReadLines(cardinal).Select(line =>
            {
                if (!line.StartsWith("1|남향|")) return line;
                var columns = line.Split('|');
                columns[12] = "2.8";
                return string.Join('|', columns);
            }).ToArray();
            File.WriteAllLines(exchange, lines);
            if (SignalFiles.Read(exchange).Approaches[0].Lanes.Single().Queue != 2.8)
                throw new InvalidOperationException("제8장 한 차로 접근로의 초기대기행렬 가져오기");

            foreach (var (file, approachIndex, laneIndex, expectedDelay) in new[]
            {
                (cardinal, 1, 0, 56.644053600830013), (six, 0, 1, 70.1617881218831),
            })
            {
                var insideApproaches = false;
                var rows = File.ReadAllLines(file);
                for (var i = 0; i < rows.Length; i++)
                {
                    if (rows[i].StartsWith('[')) insideApproaches = rows[i] == "[Approaches]";
                    if (!insideApproaches || !rows[i].StartsWith($"{approachIndex + 1}|")) continue;
                    var columns = rows[i].Split('|');
                    columns[12] = "2.8";
                    rows[i] = string.Join('|', columns);
                }
                File.WriteAllLines(exchange, rows);
                var input = SignalFiles.Read(exchange);
                var target = input.Approaches[approachIndex];
                if (target.UnassignedInitialQueue != 2.8 || target.Lanes.Any(lane => lane.Queue != 0))
                    throw new InvalidOperationException("제8장 접근로 초기대기 합계 가져오기");
                SignalFiles.Write(local, input);
                SignalFiles.WriteOfficial(exchange, SignalFiles.Read(local));
                var imported = SignalFiles.Read(exchange);
                if (imported.Approaches[approachIndex].UnassignedInitialQueue != 2.8)
                    throw new InvalidOperationException("제8장 초기대기 합계 자체판과 KHCS 왕복");
                Reject(() => SignalAnalysis.Calculate(imported), "차로별로 배정");

                SignalInput Assign(double amount, double? pending)
                {
                    var approaches = imported.Approaches.ToArray();
                    var lanes = approaches[approachIndex].Lanes.ToArray();
                    lanes[laneIndex] = lanes[laneIndex] with { Queue = amount };
                    approaches[approachIndex] = approaches[approachIndex] with { Lanes = lanes, UnassignedInitialQueue = pending };
                    return imported with { Approaches = approaches };
                }
                var partial = Assign(1, 2.8);
                SignalFiles.Write(local, partial);
                var saved = SignalFiles.Read(local);
                if (saved.Approaches[approachIndex] is not { UnassignedInitialQueue: 2.8 } ||
                    saved.Approaches[approachIndex].Lanes[laneIndex].Queue != 1)
                    throw new InvalidOperationException("제8장 일부 배정 프로젝트 저장");
                Reject(() => SignalFiles.WriteOfficial(exchange, saved), "일부 차로");
                var complete = Assign(2.8, null);
                SignalFiles.WriteOfficial(exchange, complete);
                var result = SignalAnalysis.Calculate(SignalFiles.Read(exchange));
                if (result.Delay is not double delay || Math.Abs(delay - expectedDelay) > 1e-8)
                    throw new InvalidOperationException("제8장 차로별 초기대기 배정 후 지체");
            }
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제8장 소수 초기대기 · 4·6지 파일 교환 및 접근지체 대조");
    }

    private static void Reject(Action action, string message)
    {
        try { action(); }
        catch (InvalidDataException error) when (error.Message.Contains(message)) { return; }
        throw new InvalidOperationException($"제8장 초기대기행렬 확인 메시지 누락 · {message}");
    }
}
