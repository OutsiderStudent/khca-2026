namespace Khcm.Desktop;

internal sealed class AnalysisRunButton : ToolStripButton
{
    private readonly Action runImmediately;

    internal AnalysisRunButton(Action runImmediately, Func<AnalysisRunButton, Task> runInteractive) : base("분석 실행")
    {
        this.runImmediately = runImmediately;
        Click += async (_, _) => await runInteractive(this);
    }

    internal static AnalysisRunButton For<TInput, TResult>(Form owner, Func<int> revision, Func<Action, bool> guard,
        Func<TInput> capture, Func<TInput, TResult> calculate, Action<TResult> publish, bool useF5 = false) where TInput : class
    {
        Task Run(AnalysisRunButton command)
        {
            TInput? input = null;
            if (!command.Enabled || !guard(() => input = capture()) || input is null) return Task.CompletedTask;
            var capturedRevision = revision();
            return command.Calculate(() => calculate(input), () => !owner.IsDisposed && revision() == capturedRevision, publish, guard);
        }

        var command = new AnalysisRunButton(() => guard(() => publish(calculate(capture()))), Run);
        if (useF5)
        {
            command.Padding = new Padding(7, 3, 7, 3);
            command.Margin = new Padding(2);
            command.ToolTipText = "F5";
        }
        return command;
    }

    internal void RunPreset() => runImmediately();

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
