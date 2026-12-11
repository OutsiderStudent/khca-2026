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
}
