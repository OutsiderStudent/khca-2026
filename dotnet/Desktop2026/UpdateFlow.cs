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
        // The release notes open with "업데이트 내용 보기" in the same window (user request 2026-11-30).
        var installable = UpdateService.CanInstallHere(out var reason);
        using (var choice = new UpdateOfferForm(offer, installable ? null : reason))
        {
            if (choice.ShowDialog(owner) != DialogResult.OK) return;
        }
        if (!installable)
        {
            OpenPage(offer.PageUrl);
            return;
        }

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

    // Release notes are Markdown; show them as plain lines (headings, bold and code marks removed).
    internal static string PlainNotes(string notes)
    {
        var lines = notes.Replace("\r\n", "\n").Trim().Split('\n').Select(line =>
        {
            var text = line.TrimEnd();
            var heading = text.TrimStart('#');
            if (heading.Length < text.Length && heading.StartsWith(' ')) text = heading.Trim();
            text = text.Replace("**", "").Replace("`", "");
            var indent = text.Length - text.TrimStart().Length;
            if (text.TrimStart() is ['-' or '*', ' ', ..] item) text = new string(' ', indent) + "• " + item[2..];
            return text;
        });
        return string.Join(Environment.NewLine, lines);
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

// New-version dialog: version line, "업데이트 내용 보기" (opens the full release notes below), then
// "지금 업데이트" (or "배포 페이지 열기" when this copy cannot update itself) and "나중에".
internal sealed class UpdateOfferForm : Form
{
    private readonly TextBox notes = new()
    {
        Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Visible = false,
        BorderStyle = BorderStyle.FixedSingle, AccessibleName = "업데이트 내용",
    };
    private readonly Button details = new() { Text = "업데이트 내용 보기", AutoSize = true };
    private readonly Size closed, opened;

    internal UpdateOfferForm(UpdateOffer offer, string? cannotInstall)
    {
        Text = $"{Program.ProductName} 업데이트";
        if (Program.AppIcon is { } icon) Icon = icon;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        closed = new Size(500, 170);
        opened = new Size(560, 470);
        ClientSize = closed;

        var title = new Label
        {
            AutoSize = true, Dock = DockStyle.Fill, Font = new Font(Font.FontFamily, Font.Size + 2, FontStyle.Bold),
            Text = $"새 버전 {offer.Version}이 있습니다.",
        };
        var message = new Label
        {
            AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 6, 0, 6),
            Text = $"사용 중인 버전: {UpdateService.Current}\n" + (cannotInstall is null
                ? "지금 업데이트하면 내려받은 뒤 프로그램을 다시 시작합니다. 저장하지 않은 입력이 있으면 먼저 저장할지 묻습니다."
                : $"자동으로 설치할 수 없습니다. {cannotInstall} 배포 페이지에서 직접 내려받으세요."),
        };
        var text = UpdateFlow.PlainNotes(offer.Notes);
        notes.Text = text.Length > 0 ? text : "이 버전에는 업데이트 내용이 기록되어 있지 않습니다.";
        notes.Margin = new Padding(0, 4, 0, 8);

        var accept = new Button { Text = cannotInstall is null ? "지금 업데이트" : "배포 페이지 열기", AutoSize = true, DialogResult = DialogResult.OK };
        var later = new Button { Text = "나중에", AutoSize = true, DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        buttons.Controls.Add(later);
        buttons.Controls.Add(accept);
        buttons.Controls.Add(details);
        details.Margin = new Padding(0, 3, 12, 3);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(18, 14, 18, 12) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(message, 0, 1);
        layout.Controls.Add(notes, 0, 2);
        layout.Controls.Add(buttons, 0, 3);
        Controls.Add(layout);
        AcceptButton = accept;
        CancelButton = later;

        details.Click += (_, _) =>
        {
            notes.Visible = !notes.Visible;
            details.Text = notes.Visible ? "업데이트 내용 닫기" : "업데이트 내용 보기";
            ClientSize = LogicalToDeviceUnits(notes.Visible ? opened : closed);
            if (notes.Visible)
            {
                notes.SelectionStart = 0;
                notes.SelectionLength = 0;
                notes.Focus();
            }
        };
        Load += (_, _) => accept.Focus();
    }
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
