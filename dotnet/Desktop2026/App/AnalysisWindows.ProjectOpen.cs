using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class AnalysisWindows
{
    private sealed record PreparedProject(FileTool? Tool, SignalInput? Signal = null, bool SinglePointDraft = false);

    private void OpenWithTool(string path, FileTool? tool)
    {
        if (tool is not null) tool.Open(this, path);
        else ShowAnalysis(() => new UnsignalizedWindow(null, this), (window, file) => window.Open(file),
            path, showValidationNotice: false);
    }

    internal async Task OpenSelectedProjects(WorkspaceWindow workspace, IReadOnlyList<string> paths,
        Action<int> reportProcessed, CancellationToken token)
    {
        for (var i = 0; i < paths.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            var path = paths[i];
            var inBackground = i < paths.Count - 1;
            if (workspace.FindDocument(path) is { } existing)
            {
                if (!inBackground) workspace.ShowAnalysis(existing);
                reportProcessed(i + 1);
                continue;
            }

            var prepared = await Task.Run(() => PrepareProject(path), token);
            token.ThrowIfCancellationRequested();
            var previous = workspace.OpenInBackground;
            workspace.OpenInBackground = inBackground;
            try
            {
                if (prepared.Signal is { } signal)
                    ShowAnalysis(() => new SignalWindow(this, null),
                        (window, file) => window.OpenPreparedSignal(file, signal, prepared.SinglePointDraft), path);
                else OpenWithTool(path, prepared.Tool);
            }
            finally { workspace.OpenInBackground = previous; }
            reportProcessed(i + 1);
        }
    }

    private static PreparedProject PrepareProject(string path)
    {
        var tool = ResolveFileTool(path);
        if (tool?.WindowName != nameof(SignalWindow)) return new(tool);

        try
        {
            return DiamondFiles.ReadSinglePointSignalDraft(path) is { } draft
                ? new(tool, draft, SinglePointDraft: true)
                : new(tool, SignalFiles.ReadForAnalysis(path));
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException
            or ArgumentException or System.Text.Json.JsonException)
        {
            // Leave failures to each tool's existing open-warning and focus path.
            return new(tool);
        }
    }
}
