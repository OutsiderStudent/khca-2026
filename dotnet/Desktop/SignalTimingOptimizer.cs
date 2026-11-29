using Khcm.Calculations;
using Khcm.LegacyFiles;
using KHCM2019.신호교차로;

namespace Khcm.Desktop;

internal static class SignalTimingOptimizer
{
    internal sealed record Plan(decimal Cycle, decimal[] Green, 신호교차로데이터처리 Results);
    internal sealed record SearchResult(Plan Current, Plan Candidate, int Evaluated, int Rejected);
    private sealed record Trial(decimal Cycle, decimal[] Green, decimal Delay);

    internal static int PhaseCount(신호교차로데이터처리 signal)
    {
        var count = signal.v현시수활성.Count(enabled => enabled);
        if (count == 0 || count != signal.v현시수 || signal.v현시수활성.Take(count).Any(enabled => !enabled))
            throw new InvalidDataException("현시 시간·이동에서 사용할 현시를 1번부터 순서대로 설정하세요.");
        return count;
    }

    internal static SearchResult Search(신호교차로데이터처리 input, decimal minimumCycle, decimal maximumCycle, int cycleStep,
        decimal[] minimumGreen, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var count = PhaseCount(input);
        var currentGreen = input.v녹색시간.Take(count).ToArray();
        if (currentGreen.Any(green => green <= 0) || input.v황색시간.Take(count).Any(time => time < 0) ||
            input.vAllRed.Take(count).Any(time => time < 0) || input.v주기 <= 0)
            throw new InvalidDataException("현재 신호의 녹색·황색·전적색 시간과 주기를 먼저 확인하세요.");
        if (minimumGreen.Length != count || minimumGreen.Where((value, i) => value <= 0 || value < input.v최소녹색시간[i]).Any())
            throw new InvalidDataException("탐색 최소 녹색시간은 0보다 크고 프로젝트의 현시별 최소 녹색시간 이상이어야 합니다.");
        if (minimumCycle <= 0 || maximumCycle < minimumCycle || cycleStep <= 0)
            throw new InvalidDataException("최소·최대 주기와 주기 간격을 확인하세요.");

        var clearance = input.v황색시간.Take(count).Sum() + input.vAllRed.Take(count).Sum();
        var requiredCycle = clearance + minimumGreen.Sum();
        if (maximumCycle < requiredCycle)
            throw new InvalidDataException($"황색·전적색과 최소 녹색시간을 합하면 {requiredCycle:0.##}초입니다. 최대 주기를 늘려주세요.");

        var baseline = Copy(input);
        AnalysisRunner.Run(baseline);
        if (baseline.v교차로교통량 <= 0)
            throw new InvalidDataException("교차로 평균 제어지체를 비교할 수 있도록 분석에 반영되는 교통량을 입력하세요.");

        var current = new Plan(input.v주기, currentGreen, baseline);
        var cache = new Dictionary<string, Trial?>();
        var seeds = new List<Trial>();
        var rejected = 0;
        string? failure = null;
        var lowest = Math.Max(minimumCycle, requiredCycle);
        var originalMatches = input.v주기 == clearance + currentGreen.Sum();
        if (originalMatches && input.v주기 >= lowest && input.v주기 <= maximumCycle &&
            currentGreen.Zip(minimumGreen).All(pair => pair.First >= pair.Second))
        {
            var initial = new Trial(current.Cycle, current.Green, baseline.v교차로평균제어지체);
            cache.Add(Key(currentGreen), initial);
            seeds.Add(initial);
        }

        var weights = currentGreen.Zip(minimumGreen).Select(pair => Math.Max(0, pair.First - pair.Second)).ToArray();
        if (weights.Sum() == 0) Array.Fill(weights, 1m);
        for (var cycle = lowest; cycle < maximumCycle; cycle += cycleStep) Seed(cycle);
        Seed(maximumCycle);
        if (input.v주기 >= lowest && input.v주기 <= maximumCycle) Seed(input.v주기);

        if (seeds.Count == 0)
            throw new InvalidDataException($"입력 범위에서 계산할 수 있는 신호안을 찾지 못했습니다. {failure}");

        var best = seeds.OrderBy(plan => plan.Delay).ThenBy(plan => Math.Abs(plan.Cycle - current.Cycle)).First();
        // Refine promising cycles without changing their total green time.
        foreach (var seed in seeds.OrderBy(plan => plan.Delay).DistinctBy(plan => plan.Cycle).Take(3))
        {
            var candidate = seed;
            foreach (var transfer in new[] { 3m, 1m })
            for (var pass = 0; pass < 5; pass++)
            {
                var next = candidate;
                for (var from = 0; from < count; from++)
                {
                    if (candidate.Green[from] - transfer < minimumGreen[from]) continue;
                    for (var to = 0; to < count; to++)
                    {
                        if (to == from) continue;
                        var green = (decimal[])candidate.Green.Clone();
                        green[from] -= transfer;
                        green[to] += transfer;
                        if (Evaluate(green) is { } plan && Better(plan, next)) next = plan;
                    }
                }
                if (ReferenceEquals(next, candidate)) break;
                candidate = next;
            }
            if (Better(candidate, best)) best = candidate;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var candidateResult = Copy(input);
        SetTiming(candidateResult, best.Cycle, best.Green);
        AnalysisRunner.Run(candidateResult);
        return new SearchResult(current, new Plan(best.Cycle, best.Green, candidateResult), cache.Count - rejected, rejected);

        void Seed(decimal cycle)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var green = (decimal[])minimumGreen.Clone();
            var slack = cycle - requiredCycle;
            var remaining = slack;
            var sum = weights.Sum();
            for (var phase = 0; phase < count - 1; phase++)
            {
                var share = Math.Min(remaining, decimal.Round(slack * weights[phase] / sum, 2));
                green[phase] += share;
                remaining -= share;
            }
            green[^1] += remaining;
            if (Evaluate(green) is { } plan) seeds.Add(plan);
        }

        Trial? Evaluate(decimal[] green)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var key = Key(green);
            if (cache.TryGetValue(key, out var cached)) return cached;
            var cycle = clearance + green.Sum();
            Trial? result = null;
            try
            {
                var trial = Copy(input);
                SetTiming(trial, cycle, green);
                AnalysisRunner.Run(trial);
                if (trial.v교차로교통량 > 0 && trial.v교차로평균제어지체 >= 0)
                    result = new Trial(cycle, green, trial.v교차로평균제어지체);
            }
            catch (Exception error) when (error is not OutOfMemoryException and not OperationCanceledException)
            {
                failure = error.Message;
            }
            if (result is null) rejected++;
            cache.Add(key, result);
            return result;
        }

        static bool Better(Trial next, Trial previous) => next.Delay < previous.Delay;
    }

    internal static 신호교차로데이터처리 Copy(신호교차로데이터처리 input) =>
        (신호교차로데이터처리)AnalysisProjectFile.Copy(input);

    internal static void SetTiming(신호교차로데이터처리 input, decimal cycle, decimal[] green)
    {
        green.CopyTo(input.v녹색시간, 0);
        input.v주기 = cycle;
    }

    private static string Key(IEnumerable<decimal> green) =>
        string.Join("|", green.Select(value => value.ToString("G29", System.Globalization.CultureInfo.InvariantCulture)));
}
