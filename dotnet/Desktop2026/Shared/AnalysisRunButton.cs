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
        Func<TInput> capture, Func<TInput, TResult> calculate, Action<TResult> publish, bool useF5 = false,
        Func<FacilityTableView?>? table = null, Func<bool>? sheet = null) where TInput : class
    {
        Task Run(AnalysisRunButton command)
        {
            // A visible table calculates its own lines.
            if (command.Enabled && table?.Invoke() is { } view)
            {
                view.Run();
                if (view.Lines.Any(line => line.Calculated)) RunMark.Show(command, slow: false);
                return Task.CompletedTask;
            }
            // A page that calculates as it is typed has its result already.
            if (command.Enabled && sheet?.Invoke() == true) return Task.CompletedTask;
            TInput? input = null;
            if (!command.Enabled || !guard(() => input = capture()) || input is null) return Task.CompletedTask;
            var capturedRevision = revision();
            return command.Calculate(owner, () => calculate(input), () => revision() == capturedRevision, publish, guard);
        }

        var command = new AnalysisRunButton(() =>
        {
            if (table?.Invoke() is { } view) view.Run();
            else if (sheet?.Invoke() != true) guard(() => publish(calculate(capture())));
        }, Run);
        if (useF5)
        {
            command.Padding = new Padding(8, 4, 8, 4);
            command.Margin = new Padding(4);
            command.ToolTipText = "F5";
        }
        return command;
    }

    // Exports and check code may need the finished result before proceeding.
    internal static void RunImmediately(ToolStripItem command)
    {
        if (!command.Enabled) return;
        if (command is AnalysisRunButton analysis) analysis.runImmediately();
        else command.PerformClick();
    }

    internal Task Calculate<T>(Form owner, Func<T> calculate, Func<bool> isCurrent, Action<T> publish, Func<Action, bool> guard)
    {
        if (!Enabled) return Task.CompletedTask;
        Enabled = false;
        var activity = new ToolbarActivity(this, "분석 중");
        return Task.Run(() =>
        {
            T result = default!;
            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            try { result = calculate(); }
            catch (Exception error) { failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error); }
            // Re-enter the document's UI thread even when the command was started by a nested message pump.
            try { owner.Invoke(Finish); }
            catch (InvalidOperationException) when (owner.IsDisposed || owner.Disposing)
            {
                if (failure is not null) System.Diagnostics.Trace.WriteLine(failure.SourceException);
            }

            void Finish()
            {
                var succeeded = false;
                try
                {
                    if (!owner.IsDisposed && !IsDisposed && isCurrent())
                        succeeded = guard(() => { failure?.Throw(); publish(result); });
                    else if (failure is not null) System.Diagnostics.Trace.WriteLine(failure.SourceException);
                }
                finally
                {
                    if (!IsDisposed) Enabled = true;
                    if (succeeded && !IsDisposed) RunMark.Show(this, slow: ToolbarActivity.RunningFor(this) is not null);
                    activity.Dispose();
                }
            }
        });
    }
}
