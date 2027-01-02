using System.Diagnostics;
using System.Text;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task MeasureToolSwitches(string folder, StringBuilder log, List<string> errors)
    {
        var samples = new Dictionary<(string Name, bool Return), List<double>>();
        for (int trial = 0; trial < 1; trial++)
        {
            using var context = new AnalysisWindows();
            context.Start(null);
            using var host = (WorkspaceWindow)context.MainForm!;
            if (host.DeviceDpi != 144) throw new InvalidOperationException("전환 측정에 144 DPI가 필요합니다.");
            // The pre-removal baseline has one extra tool. Match the released tool set.
            var omitted = Environment.GetEnvironmentVariable("KHCA_SWITCH_OMIT_TOOL");
            var tools = host.SnapshotTargets().Where(t => t.Name != omitted).ToArray();
            if (tools.Length != (omitted is null ? 15 : 14)) throw new InvalidOperationException("전환 측정 도구 수가 다릅니다.");
            var requested = Environment.GetEnvironmentVariable("KHCA_SWITCH_TOOL");
            var measured = requested is null ? tools : tools.Where(t => t.Name == requested).ToArray();
            if (measured.Length == 0) throw new InvalidOperationException($"전환 측정 도구 없음: {requested}");
            var cached = new Dictionary<string, Form>();
            foreach (var repeat in new[] { false, true })
            foreach (var target in measured)
            {
                if (repeat && requested is not null)
                {
                    tools.First(t => t.Name != requested).Open();
                    Application.DoEvents();
                }
                await Task.Yield();
                log.AppendLine($"{target.Name} {(repeat ? "복귀" : "첫 열기")}");
                var labelTicks = FacilityInputLayout.LabelTicks;
                var timer = Stopwatch.StartNew();
                host.SwitchCheckpoint = step => log.AppendLine($"{target.Name} {step} {timer.ElapsedMilliseconds}");
                target.Open(); // Same action as the navigation node.
                var opened = timer.ElapsedMilliseconds;
                Application.DoEvents();
                timer.Stop();
                log.AppendLine($"{target.Name} label-ms {1000d*(FacilityInputLayout.LabelTicks-labelTicks)/Stopwatch.Frequency:F2}");
                host.SwitchCheckpoint = null;
                log.AppendLine($"{target.Name} open {opened} paint {timer.ElapsedMilliseconds - opened}");
                var active = host.ActiveAnalysis ?? throw new InvalidOperationException(target.Title);
                if (active.GetType().Name != target.Name || !active.Visible ||
                    (repeat && active != cached[target.Name]))
                    throw new InvalidOperationException($"{target.Title} 전환 또는 재사용 실패");
                cached[target.Name] = active;
                var key = (target.Name, repeat);
                if (!samples.ContainsKey(key)) samples.Add(key, []);
                samples[key].Add(timer.Elapsed.TotalMilliseconds);
            }
        }
        var rows = new List<string> { "tool,first_ms,return_ms" };
        foreach (var name in samples.Keys.Select(k => k.Name).Distinct())
        {
            var first = samples[(name, false)].Single();
            var back = samples[(name, true)].Single();
            var row = FormattableString.Invariant($"{name},{first:F1},{back:F1}");
            rows.Add(row);
            log.AppendLine(row);
            // The paired runner checks the seven samples after both binaries finish.
        }
        File.WriteAllLines(Path.Combine(folder, "switch-times.csv"), rows);
    }
}
