using System.Diagnostics;

namespace Khcm.Desktop;

// Update check from the Help menu and at startup (user decision 2026-11-29: tell the user about a
// new version and install only when they choose "update now"). Runs on the UI thread; the network
// work in UpdateService is awaited so the window stays responsive.
internal static class UpdateFlow
{
    private static bool busy;

    // Startup check: silent unless a newer version exists. Development builds never check.
    internal static async void CheckOnStartup(WorkspaceWindow owner)
    {
        if (busy || UpdateService.IsDevelopmentBuild || !AppSettings.CheckUpdatesOnStart) return;
        busy = true;
        try
        {
            // Let the first screen finish drawing before touching the network.
            await Task.Delay(2500);
            if (owner.IsDisposed) return;
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var offer = await UpdateService.CheckAsync(timeout.Token);
            if (offer is not null && !owner.IsDisposed) await Offer(owner, offer);
        }
        catch (Exception)
        {
            // A failed background check is not worth interrupting the user; the Help menu reports errors.
        }
        finally
        {
            busy = false;
        }
    }

    internal static async Task CheckNow(WorkspaceWindow owner)
    {
        if (busy) return;
        busy = true;
        try
        {
            UpdateOffer? offer;
            owner.UseWaitCursor = true;
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                offer = await UpdateService.CheckAsync(timeout.Token);
            }
            finally
            {
                owner.UseWaitCursor = false;
            }
            if (owner.IsDisposed) return;
            if (offer is null)
            {
                MessageBox.Show(owner, $"사용 중인 {Program.ProductName} {UpdateService.Current}이 최신 버전입니다.",
                    Program.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            await Offer(owner, offer);
        }
        catch (UpdateException error)
        {
            if (!owner.IsDisposed) Warn(owner, error.Message);
        }
        catch (OperationCanceledException)
        {
            if (!owner.IsDisposed) Warn(owner, "업데이트 서버의 응답이 없어 시간이 초과되었습니다.");
        }
        finally
        {
            busy = false;
        }
    }

    private static async Task Offer(WorkspaceWindow owner, UpdateOffer offer)
    {
        var notes = Excerpt(offer.Notes);
        var header = $"새 버전 {offer.Version}이 있습니다. (사용 중: {UpdateService.Current})" +
            (notes.Length > 0 ? "\n\n" + notes : "");
        if (!UpdateService.CanInstallHere(out var reason))
        {
            if (MessageBox.Show(owner, $"{header}\n\n자동으로 설치할 수 없습니다. {reason}\n배포 페이지를 열어 직접 내려받을까요?",
                    Program.ProductName, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                OpenPage(offer.PageUrl);
            return;
        }
        if (MessageBox.Show(owner, $"{header}\n\n지금 내려받아 업데이트하고 다시 시작할까요?\n저장하지 않은 입력이 있으면 먼저 저장할지 묻습니다.",
                Program.ProductName, MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes) return;

        PreparedUpdate? prepared = null;
        string? failure = null;
        using (var dialog = new UpdateProgressForm(offer.Version))
        {
            owner.Enabled = false;
            dialog.Show(owner);
            try
            {
                prepared = await UpdateService.DownloadAsync(offer, new Progress<double>(dialog.Report), dialog.Canceler.Token);
            }
            catch (OperationCanceledException)
            {
                // The user pressed Cancel.
            }
            catch (UpdateException error)
            {
                failure = error.Message;
            }
            finally
            {
                if (!owner.IsDisposed) owner.Enabled = true;
                dialog.Close();
            }
        }
        if (owner.IsDisposed) return;
        if (failure is not null) Warn(owner, failure);
        else if (prepared is not null) owner.InstallUpdateAndClose(prepared);
    }

    private static string Excerpt(string notes)
    {
        var text = notes.Replace("\r\n", "\n").Trim();
        if (text.Length <= 600) return text;
        var cut = text.LastIndexOf('\n', 600);
        return text[..(cut > 200 ? cut : 600)].TrimEnd() + "\n…";
    }

    internal static void OpenPage(string url)
    {
        try
        {
            using var browser = Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // No browser registered: the address is still shown in the message the user just read.
        }
    }

    private static void Warn(IWin32Window owner, string message) =>
        MessageBox.Show(owner, message, Program.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
}

internal sealed class UpdateProgressForm : Form
{
    private readonly ProgressBar bar = new() { Minimum = 0, Maximum = 1000, Dock = DockStyle.Fill };
    private readonly Label message = new() { AutoSize = true, Dock = DockStyle.Fill };
    private readonly Button cancel = new() { Text = "취소", AutoSize = true, Anchor = AnchorStyles.Right };

    internal CancellationTokenSource Canceler { get; } = new();

    internal UpdateProgressForm(ReleaseVersion version)
    {
        Text = $"{Program.ProductName} 업데이트";
        if (Program.AppIcon is { } icon) Icon = icon;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ControlBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(440, 132);
        message.Text = $"새 버전 {version}을 내려받는 중입니다.";
        bar.AccessibleName = "내려받기 진행률";

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(16) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        bar.Margin = new Padding(0, 10, 0, 10);
        layout.Controls.Add(message, 0, 0);
        layout.Controls.Add(bar, 0, 1);
        layout.Controls.Add(cancel, 0, 2);
        Controls.Add(layout);
        CancelButton = cancel;
        cancel.Click += (_, _) =>
        {
            cancel.Enabled = false;
            message.Text = "취소하는 중입니다.";
            Canceler.Cancel();
        };
    }

    internal void Report(double fraction)
    {
        if (IsDisposed) return;
        bar.Value = (int)Math.Round(Math.Clamp(fraction, 0, 1) * bar.Maximum);
        bar.AccessibleDescription = $"{fraction:P0}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Canceler.Dispose();
        base.Dispose(disposing);
    }
}
