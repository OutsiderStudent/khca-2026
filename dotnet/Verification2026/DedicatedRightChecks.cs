using System.Globalization;
using Khcm.Edition2026;

internal static class DedicatedRightChecks
{
    public static void Verify(SignalInput baseline)
    {
        const SignalDirection direction = SignalDirection.Eastbound;
        const SignalTurn turn = SignalTurn.Right;
        var folder = Directory.CreateTempSubdirectory("khcm26-right-signal-");
        try
        {
            var exchange = Path.Combine(folder.FullName, "right.khcs");
            var metrics = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal", "dedicated-right-delays.csv");
            foreach (var entry in File.ReadLines(metrics).Skip(1))
            {
                var row = entry.Split(',');
                var displayedGreen = int.Parse(row[1], CultureInfo.InvariantCulture);
                var queue = int.Parse(row[2], CultureInfo.InvariantCulture);
                var cars = int.Parse(row[3], CultureInfo.InvariantCulture);
                double Metric(int column) => double.Parse(row[column], CultureInfo.InvariantCulture);
                void Near(double actual, double expected, string metric)
                {
                    if (!double.IsFinite(actual) || Math.Abs(actual - expected) > 1e-8)
                        throw new InvalidOperationException($"우회전 전용신호 {row[0]} {metric}: {actual} / {expected}");
                }

                var input = baseline with
                {
                    Stages = baseline.Stages.Select(stage => stage.For(direction) == turn
                        ? stage with { Green = displayedGreen } : stage).ToArray(),
                    Approaches = baseline.Approaches.Select(approach => approach.Direction == direction
                        ? approach with
                        {
                            Right = approach.Right with { Cars = cars },
                            Lanes = approach.Lanes.Select(lane => lane.Turns == turn ? lane with { Queue = queue } : lane).ToArray(),
                        } : approach).ToArray(),
                };
                SignalFiles.WriteOfficial(exchange, input);
                var reopened = SignalFiles.Read(exchange);
                var right = reopened.Approaches.Single(approach => approach.Direction == direction);
                var lane = right.Lanes.Single(item => item.Turns == turn);
                if (!right.DedicatedRightSignal || lane.Queue != queue || right.Right != input.Approaches.Single(a => a.Direction == direction).Right
                    || reopened.Stages.Single(stage => stage.For(direction) == turn).Green != displayedGreen)
                    throw new InvalidOperationException($"우회전 전용신호 {row[0]} 교환 입력 누락");
                var result = SignalAnalysis.Calculate(reopened);
                var group = result.Approaches.Single(approach => approach.Direction == direction).Groups.Single(item => item.Turns == turn);
                Near(result.Cycle, Metric(4), "전체 주기");
                Near(group.Capacity, Metric(6), "베타 용량");
                Near(group.Green, Metric(8), "베타 유효녹색");
                var red = result.Cycle - group.Green;
                var saturation = Math.Min(1, group.Demand / group.Capacity);
                var uniform = red * red / (2 * (result.Cycle - saturation * group.Green));
                Near(group.UniformDelay, uniform, "편람 식 8-5 균일지체");
                Near(group.UniformDelay, Metric(12), "자체판 균일지체 회귀");
                Near(group.IncrementalDelay, Metric(13), "자체판 증분지체 회귀");
                Near(group.QueueDelay, Metric(14), "자체판 대기행렬지체 회귀");
                Near(group.Delay, Metric(15), "자체판 접근지체 회귀");
            }
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제8장 우회전 전용신호 10건 · 베타 유효녹색·용량 대조 및 편람 균일·증분·대기행렬지체 회귀");
    }
}
