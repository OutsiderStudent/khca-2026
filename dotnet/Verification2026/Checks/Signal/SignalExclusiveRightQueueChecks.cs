using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalExclusiveRightQueue()
    {
        var fixture = SignalExamples.ExclusiveRight();
        var approach = fixture.Approaches.Single(item => item.Direction == SignalDirection.Eastbound);
        foreach (var (queue, prohibited, clears) in new[]
        {
            (12d, false, true),
            (250d, false, false),
            (12d, true, true),
        })
        {
            var input = fixture with
            {
                Approaches = fixture.Approaches.Select(item => item.Direction != approach.Direction ? item : item with
                {
                    ProhibitRightOnRed = prohibited,
                    Lanes = [.. item.Lanes.SkipLast(1), item.Lanes[^1] with { Queue = queue }],
                }).ToArray(),
            };
            var result = SignalAnalysis.Calculate(input).Approaches.Single(item => item.Direction == approach.Direction);
            var right = result.Groups.Single(group => group.Turns == SignalTurn.Right);
            var demand = right.Demand;
            var capacity = right.Capacity;
            var rawFraction = queue / ((capacity - demand) * input.AnalysisPeriod);
            Check(right.Saturation < 1 && (rawFraction < 1) == clears, "우회전 전용차로 초기대기 소거 조건");
            var fraction = Math.Min(1, rawFraction);
            var movements = right.RightTurn!.Movements;
            var green = movements[^1];
            var greenShare = green.Demand / demand;
            var weightedUniform = movements.Sum(movement => movement.Demand * movement.UniformDelay) / demand;
            var queueDelay = 1800 * (queue / capacity * fraction +
                Math.Max(0, queue / capacity + (right.Saturation - 1) * input.AnalysisPeriod));
            Near(right.QueueDelay, queueDelay, 1e-9, "차로 단위 초기대기지체 보존");
            if (prohibited)
            {
                Check(right.RightTurn.GreenOnly && movements.Count == 1 &&
                    right.DirectionComponents?.Any(item => item.Turn == SignalTurn.Right) != true,
                    "적신호시 우회전 금지는 RTOG만 유지");
                Near(greenShare, 1, 1e-9, "적신호시 우회전 금지의 RTOG 비율");
                Near(right.Delay, 43.815451753836, 1e-9, "적신호시 우회전 금지의 기존 지체 보존");
            }
            else
            {
                Check(movements.Count == 3 && (right.DirectionComponents?.Count == 1) == clears,
                    "우회전 전용차로의 세 이동류와 방향 집계");
                if (clears)
                    Near(right.DirectionComponents!.Single().QueueDelay, queueDelay * greenShare, 1e-9,
                        "초기대기 소거 시 방향 지체에 RTOG 비율 적용");
                else
                    Near(right.Delay, 502.833240379253, 1e-9, "초기대기 잔존 시 기존 지체 복귀");
                var weightedDelay = movements.Sum(movement => movement.Demand * movement.AccessDelay!.Value) / demand;
                Near(right.Delay, weightedDelay, 1e-9, "세 이동류의 최종지체 가중합");
            }
            var greenWhenQueued = clears ? green.EffectiveGreen : movements.Sum(movement => movement.EffectiveGreen);
            var uniformWhenQueued = (input.Cycle - greenWhenQueued) / 2;
            var steadyDelay = weightedUniform + (prohibited ? right.IncrementalDelay : 0);
            Near(right.Delay, fraction * uniformWhenQueued + (1 - fraction) * steadyDelay +
                queueDelay * (clears ? greenShare : 1), 1e-9, "우회전 전용차로 최종 접근지체");
            Console.WriteLine($"제8장 우회전 전용 초기대기 · 적색 {(prohibited ? "금지" : "허용")} · " +
                $"QB {queue:F0} · f {rawFraction:F6} · RTOG 비율 {greenShare:F6} · 지체 {right.Delay:F6} {right.Los}");
        }
    }
}
