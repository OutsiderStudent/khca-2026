namespace Khcm.Desktop;

internal sealed class AnalysisRunButton : ToolStripButton
{
    private readonly Action runImmediately;

    internal AnalysisRunButton(Action runImmediately, Func<AnalysisRunButton, Task> runInteractive) : base("분석 실행")
    {
        this.runImmediately = runImmediately;
        Click += async (_, _) => await runInteractive(this);
    }

    // Exports and check code may need the finished result before proceeding.
    internal static void RunImmediately(ToolStripItem command)
    {
        if (!command.Enabled) return;
        if (command is AnalysisRunButton analysis) analysis.runImmediately();
        else command.PerformClick();
    }

    internal async Task Calculate<T>(Func<T> calculate, Func<bool> isCurrent, Action<T> publish, Func<Action, bool> guard)
    {
        if (!Enabled) return;
        Enabled = false;
        using var activity = new ToolbarActivity(this, "분석 중");
        try
        {
            var worker = Task.Run(calculate);
            await Task.WhenAny(worker);
            if (!IsDisposed && isCurrent()) guard(() => publish(worker.GetAwaiter().GetResult()));
            else if (worker.Exception is { } error) System.Diagnostics.Trace.WriteLine(error);
        }
        finally
        {
            if (!IsDisposed) Enabled = true;
        }
    }
}
