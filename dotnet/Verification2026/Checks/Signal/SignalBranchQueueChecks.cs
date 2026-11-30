using Khcm.Edition2026;

internal static class SignalBranchQueueChecks
{
    public static void Verify(SignalInput input, SignalThroughRoutes routes, string label, double firstQueue,
        double secondQueue = 0, double? saturatedUniform = null, bool directional = false)
    {
        SignalLaneGroup Group(SignalResult result) => result.Approaches[0].Groups.Single(group => group.ThroughRoutes == routes);
        var original = SignalAnalysis.Calculate(input);
        var baseline = Group(original);
        var approach = input.Approaches[0];
        var lanes = approach.Lanes.ToArray();
        lanes[baseline.Lanes[0] - 1] = SetFirstQueue(lanes[baseline.Lanes[0] - 1], firstQueue);
        if (secondQueue > 0)
            lanes[baseline.Lanes[1] - 1] = lanes[baseline.Lanes[1] - 1] with { Queue = secondQueue };
        var queued = input with { Approaches = [approach with { Lanes = lanes }, .. input.Approaches.Skip(1)] };

        const double period = .25;
        var spare = Math.Max(0, baseline.Capacity - baseline.Demand);
        var limit = spare * period;
        var queues = new List<double> { firstQueue };
        if (spare > 0 && secondQueue == 0)
            queues.AddRange([limit - .01, limit, limit + .01]);
        foreach (var amount in queues)
        {
            var updated = lanes.ToArray();
            updated[baseline.Lanes[0] - 1] = SetFirstQueue(updated[baseline.Lanes[0] - 1], amount);
            var result = SignalAnalysis.Calculate(queued with { Approaches = [approach with { Lanes = updated }, .. input.Approaches.Skip(1)] });
            var group = Group(result);
            var queue = amount + secondQueue;
            var fraction = spare == 0 ? 1 : Math.Min(1, queue / limit);
            var remaining = Math.Max(0, queue + period * (baseline.Demand - baseline.Capacity));
            var queueDelay = 1800 / baseline.Capacity * (fraction * queue + remaining);
            var saturatedDelay = saturatedUniform ?? (original.Cycle - baseline.Green) / 2;
            Near(group.QueueDelay, queueDelay, "표 8-6 대기행렬지체");
            Near(group.Delay, fraction * saturatedDelay + (1 - fraction) * (baseline.UniformDelay + baseline.IncrementalDelay) + queueDelay,
                "표 8-7 평균접근지체");
            Near(group.Capacity, baseline.Capacity, "초기대기 입력 전후 용량");
            foreach (var other in original.Approaches[0].Groups.Where(g => g.Turns == SignalTurn.Through && g.ThroughRoutes != routes))
                Near(result.Approaches[0].Groups.Single(g => g.ThroughRoutes == other.ThroughRoutes).Delay, other.Delay, "다른 직진 차로군 지체");
        }
        var folder = Directory.CreateTempSubdirectory("khcm26-branch-queue-");
        try
        {
            var file = Path.Combine(folder.FullName, "branch-queue.khcm26");
            SignalFiles.Write(file, queued);
            var saved = SignalFiles.Read(file);
            if (!saved.Approaches[0].Lanes.SequenceEqual(lanes))
                throw new InvalidOperationException($"제8장 {label} 초기대기 저장·재열기");
            var verified = Group(SignalAnalysis.Calculate(saved));
            Console.WriteLine($"제8장 {label} · 초기대기 {firstQueue + secondQueue:F2} · 평균접근지체 {verified.Delay:F8} · 대기행렬지체 {verified.QueueDelay:F8}");
        }
        finally { folder.Delete(true); }

        SignalLane SetFirstQueue(SignalLane lane, double amount) => lane with
        {
            Queue = amount,
            BranchQueue = directional ? new SignalBranchQueue(0, routes == SignalThroughRoutes.Left ? amount : 0,
                routes == SignalThroughRoutes.Right ? amount : 0) : lane.BranchQueue,
        };

        void Near(double actual, double expected, string metric)
        {
            if (!double.IsFinite(actual) || Math.Abs(actual - expected) > 1e-8)
                throw new InvalidOperationException($"제8장 {label} {metric} ({actual:R} / {expected:R})");
        }
    }
}
