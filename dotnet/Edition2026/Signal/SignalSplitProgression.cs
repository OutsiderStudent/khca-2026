namespace Khcm.Edition2026;

public static partial class SignalAnalysis
{
    private static double SplitGreenProgression(SignalFiveLegGeometry.BranchInterval[] displayed,
        SignalFiveLegGeometry.BranchInterval[] effective, double cycle, double demand, double saturation,
        double greenArrival, double uniform)
    {
        var green = displayed.Sum(window => window.Length);
        if (demand <= 0 || uniform <= 0 || Math.Abs(greenArrival - green / cycle) < 1e-12) return 1;

        // The observed arrival fraction uses displayed green. Discharge uses each effective green.
        var duringGreen = demand * greenArrival * cycle / green;
        var outsideGreen = demand * (1 - greenArrival) * cycle / (cycle - green);
        bool IsInside(SignalFiveLegGeometry.BranchInterval window, double time) =>
            (time - window.Start % cycle + cycle) % cycle < window.Length;

        var points = displayed.Concat(effective)
            .SelectMany(window => new[] { window.Start % cycle, window.End % cycle })
            .Append(0d).Append(cycle).Distinct().Order().ToArray();
        var pieces = new (double Length, double QueueRate)[points.Length - 1];
        for (var i = 0; i < pieces.Length; i++)
        {
            var time = (points[i] + points[i + 1]) / 2;
            var arrivals = displayed.Any(window => IsInside(window, time)) ? duringGreen : outsideGreen;
            var service = effective.Any(window => IsInside(window, time)) ? saturation : 0;
            pieces[i] = (points[i + 1] - points[i], arrivals - service);
        }

        // Demand is capped at cycle capacity. The queue after a cycle starting empty is
        // the minimum periodic starting queue, including at X = 1.
        var startingQueue = RunCycle(0).EndQueue;
        return RunCycle(startingQueue).Area / (demand * cycle * uniform);

        (double EndQueue, double Area) RunCycle(double queue)
        {
            var area = 0d;
            foreach (var (length, rate) in pieces)
            {
                var end = queue + rate * length;
                var duration = end < 0 ? queue / -rate : length;
                end = Math.Max(0, end);
                area += duration * (queue + end) / 2;
                queue = end;
            }
            return (queue, area);
        }
    }
}
