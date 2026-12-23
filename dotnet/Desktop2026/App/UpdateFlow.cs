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
                AppMessage.Show(owner, $"사용 중인 {Program.ProductName} {UpdateService.Current.DisplayName()}이 최신 버전입니다.",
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
        AppMessage.Show(owner, message, Program.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
}

// New-version dialog in the program style (ThemedDialog): headline, current → new version, "업데이트 내용 보기"
// (opens the full release notes inside the window), then "나중에" and the accent "지금 업데이트"
// ("배포 페이지 열기" when this copy cannot update itself).
internal sealed class UpdateOfferForm : ThemedDialog
{
    private readonly Label notes = new()
    {
        AutoSize = true, Dock = DockStyle.Top, UseMnemonic = false,
        AccessibleName = "업데이트 내용", TabStop = false,
    };
    private readonly Panel notesCard = new() { Dock = DockStyle.Fill, Visible = false, Margin = new Padding(0, 8, 0, 4) };
    private readonly RoundedButton details = new() { Text = "업데이트 내용 보기", AutoSize = false };
    private readonly Label message = new()
    {
        AutoSize = true, Margin = new Padding(0, 0, 0, 4), ForeColor = DesktopTheme.Text,
        AccessibleName = "업데이트 안내",
    };

    internal UpdateOfferForm(UpdateOffer offer, string? cannotInstall) : base($"{Program.ProductName} 업데이트")
    {
        var headline = new Label
        {
            AutoSize = true, Text = "새 업데이트가 있습니다.", ForeColor = DesktopTheme.AccentText,
            Font = new Font(Font.FontFamily, Font.SizeInPoints + 4, FontStyle.Bold), Margin = new Padding(0, 0, 0, 8),
        };
        var versions = new Label
        {
            AutoSize = true, Text = $"사용 중 {UpdateService.Current.DisplayName()}   →   새 버전 {offer.Version.DisplayName()}", ForeColor = DesktopTheme.Muted,
            Margin = new Padding(0, 0, 0, 8),
        };
        message.Text = cannotInstall is null
            ? "다운로드가 끝나면 프로그램을 다시 시작합니다.\n저장하지 않은 작업이 있으면 먼저 저장 여부를 묻습니다."
            : $"자동 업데이트를 설치할 수 없습니다.\n{cannotInstall}\n배포 페이지에서 내려받아 설치하세요.";
        var markup = offer.Notes.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var headingOnly = markup.Length == 1 && (markup[0].StartsWith('#') || ReleaseVersion.TryParse(markup[0], out _));
        var text = UpdateFlow.PlainNotes(offer.Notes);
        notes.Text = text.Length > 0 ? text : "이 버전에는 업데이트 내용이 기록되어 있지 않습니다.";
        notes.BackColor = DesktopTheme.HeaderFill;
        notes.ForeColor = DesktopTheme.Text;
        // Notes sit on a light rounded card.
        notesCard.Padding = new Padding(16, 16, 8, 16);
        notesCard.BackColor = DesktopTheme.Surface;
        notesCard.AutoScroll = true;
        notesCard.Controls.Add(notes);
        notesCard.SizeChanged += (_, _) =>
            notes.MaximumSize = new Size(Math.Max(1, notesCard.ClientSize.Width - notesCard.Padding.Horizontal -
                SystemInformation.VerticalScrollBarWidth), 0);
        notesCard.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var card = new Rectangle(0, 0, notesCard.Width - 1, notesCard.Height - 1);
            DesktopTheme.Round(e.Graphics, card, DesktopTheme.Px(notesCard, DesktopTheme.Radius), DesktopTheme.HeaderFill, DesktopTheme.Border);
        };
        Body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Body.Controls.Add(headline, 0, 0);
        Body.Controls.Add(versions, 0, 1);
        Body.Controls.Add(message, 0, 2);
        Body.Controls.Add(notesCard, 0, 3);

        var accept = DialogButton(cannotInstall is null ? "지금 업데이트" : "배포 페이지 열기", DialogResult.OK, main: true);
        var later = DialogButton("나중에", DialogResult.Cancel);
        details.Size = new Size(TextRenderer.MeasureText("업데이트 내용 닫기", Font).Width + 40, 32);
        details.AccessibleDescription = "이번 버전의 변경 내용을 이 창에서 펼칩니다.";
        // "업데이트 내용 보기" on the left edge and "지금 업데이트" on the right edge of the notes box.
        Buttons.Controls.Add(accept);
        Buttons.Controls.Add(later);
        LeftButtons.Controls.Add(details);
        AcceptButton = accept;
        CancelButton = later;

        details.Click += (_, _) =>
        {
            if (text.Length == 0 || headingOnly)
            {
                UpdateFlow.OpenPage(offer.PageUrl);
                return;
            }
            notesCard.Visible = !notesCard.Visible;
            details.Text = notesCard.Visible ? "업데이트 내용 닫기" : "업데이트 내용 보기";
            SizeFor(notesCard.Visible);

        };
        Shown += (_, _) => accept.Focus();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        SizeFor(false);
    }

    private void SizeFor(bool open)
    {
        var width = DesktopTheme.Px(this, open ? 600 : 540);
        var textWidth = width - Padding.Horizontal - Body.Padding.Horizontal - message.Margin.Horizontal;
        message.MaximumSize = new Size(Math.Max(1, textWidth), 0);
        if (!open)
        {
            FitHeight(width);
        }
        else
        {
            ClientSize = new Size(width, DesktopTheme.Px(this, 520));
        }
        if (Owner is { } owner)
            Location = new Point(owner.Left + (owner.Width - Width) / 2, owner.Top + (owner.Height - Height) / 2);
    }
}

// Download progress in the program style: message, accent progress line and "취소".
internal sealed class UpdateProgressForm : ThemedDialog
{
    private readonly ProgressLine bar = new() { Dock = DockStyle.Top, Height = 8, Margin = new Padding(0, 16, 0, 8) };
    private readonly Label message = new() { AutoSize = true, ForeColor = DesktopTheme.Text };
    private readonly Label percent = new() { AutoSize = true, ForeColor = DesktopTheme.Muted };

    internal CancellationTokenSource Canceler { get; } = new();

    internal UpdateProgressForm(ReleaseVersion version) : base($"{Program.ProductName} 업데이트")
    {
        ShowClose = false;
        message.Text = $"새 버전 {version.DisplayName()}을 내려받는 중입니다.";
        bar.AccessibleName = "내려받기 진행률";
        percent.Text = "0%";
        Body.Controls.Add(message);
        Body.Controls.Add(bar);
        Body.Controls.Add(percent);
        var cancel = DialogButton("취소", DialogResult.None);
        Buttons.Controls.Add(cancel);
        CancelButton = cancel;
        cancel.Click += (_, _) =>
        {
            cancel.Enabled = false;
            message.Text = "취소하는 중입니다.";
            Canceler.Cancel();
        };
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        FitHeight(DesktopTheme.Px(this, 464));
    }

    internal void Report(double fraction)
    {
        if (IsDisposed) return;
        bar.Value = fraction;
        percent.Text = $"{Math.Clamp(fraction, 0, 1):P0}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Canceler.Dispose();
        base.Dispose(disposing);
    }
}
