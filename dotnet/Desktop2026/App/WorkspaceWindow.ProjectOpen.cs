namespace Khcm.Desktop;

internal sealed partial class WorkspaceWindow
{
    private const int ProjectOpenProgressDelay = 300;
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
        using var progress = new ProgressBar
        {
            AccessibleName = "파일 열기 진행률",
            Dock = DockStyle.Right,
            Maximum = files.Length,
            Visible = false,
            Width = DesktopTheme.Px(this, 100),
        };
        using var showProgress = new System.Windows.Forms.Timer { Interval = ProjectOpenProgressDelay };
        showProgress.Tick += (_, _) =>
        {
            showProgress.Stop();
            progress.Show();
        };
        cancel.Click += (_, _) => cancellation.Cancel();
        selectedOpen = cancellation;
        Disposed += CancelOnClose;
        try
        {
            statusHost.Controls.Add(progress);
            statusHost.Controls.Add(cancel);
            cancel.BringToFront();
            progress.BringToFront();
            showProgress.Start();
            await Task.Yield();
            await owner.OpenSelectedProjects(this, files, count => progress.Value = count, cancellation.Token);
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

        void CancelOnClose(object? sender, EventArgs e)
        {
            showProgress.Stop();
            cancellation.Cancel();
        }
    }

    internal bool ProjectOpenPending => selectedOpen is not null;
}
