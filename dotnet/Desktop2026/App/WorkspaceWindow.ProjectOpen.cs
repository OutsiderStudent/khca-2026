namespace Khcm.Desktop;

internal sealed partial class WorkspaceWindow
{
    private CancellationTokenSource? selectedOpen;

    private async void OpenSelection(string[] files)
    {
        if (files.Length == 0 || selectedOpen is not null) return;
        using var cancellation = new CancellationTokenSource();
        using var cancel = new Button
        {
            Text = "파일 열기 취소",
            AccessibleName = "파일 열기 취소",
            Dock = DockStyle.Right,
            Width = DesktopTheme.Px(this, 116),
        };
        cancel.Click += (_, _) => cancellation.Cancel();
        selectedOpen = cancellation;
        Disposed += CancelOnClose;
        try
        {
            statusHost.Controls.Add(cancel);
            cancel.BringToFront();
            await Task.Yield();
            await owner.OpenSelectedProjects(this, files, cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException
            or ArgumentException or System.Text.Json.JsonException)
        {
            if (!IsDisposed) AppMessage.Show(this, error.Message, "입력 및 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            Disposed -= CancelOnClose;
            selectedOpen = null;
        }

        void CancelOnClose(object? sender, EventArgs e) => cancellation.Cancel();
    }

    internal bool ProjectOpenPending => selectedOpen is not null;
}
