namespace Khcm.Desktop;

internal sealed class AnalysisToast : Panel
{
    private readonly Form owner;
    private readonly Form window;
    private readonly MotionClock motion;
    private readonly System.Windows.Forms.Timer lifetime = new() { Interval = 100 };
    private int remaining;
    private bool leaving;

    private AnalysisToast(Form owner, string message, int duration, (string Label, Action Run)[] actions)
    {
        this.owner = owner;
        window = owner;
        while (window is { TopLevel: false, Parent: { } parent } && parent.FindForm() is { } container)
            window = container;
        remaining = duration;
        AccessibleRole = AccessibleRole.Alert;
        AccessibleName = message;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        var row = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window,
            Padding = new Padding(16, 8, 8, 8),
            WrapContents = false,
        };
        row.Controls.Add(new Label
        {
            Text = message,
            UseMnemonic = false,
            AutoSize = true,
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 8, 8, 0),
        });
        foreach (var (label, run) in actions)
        {
            var button = new RoundedButton { Text = label, AutoSize = true, Margin = new Padding(4, 0, 0, 0) };
            button.Click += (_, _) =>
            {
                Dismiss(owner);
                run();
            };
            row.Controls.Add(button);
        }
        Controls.Add(row);
        Size = row.GetPreferredSize(Size.Empty);
        motion = new MotionClock(Position, animateTabs: true, owner: owner);
        owner.ClientSizeChanged += Reposition;
        owner.VisibleChanged += TrackActivity;
        window.Activated += TrackActivity;
        window.Deactivate += TrackActivity;
        window.SizeChanged += TrackActivity;
        lifetime.Tick += Tick;
    }

    internal static void ShowUndo(Form owner, string text, Action undo) =>
        Show(owner, text, 8000, ("취소", undo));

    internal static void ShowSavedReport(Form owner, string path, string? notice = null) =>
        Show(owner, notice is null ? "분석지를 저장했습니다." : $"분석지를 저장했습니다.\n{notice}", notice is null ? 4000 : 8000,
            ("열기", () => OpenSavedReport(owner, path)),
            ("폴더 열기", () => OpenSavedReport(owner, Path.GetDirectoryName(path)!)));

    internal static void ShowSavedSections(Form owner, string path) =>
        Show(owner, "엑셀 분석시트를 저장했습니다.", 4000,
            ("열기", () => OpenSavedReport(owner, path)),
            ("폴더 열기", () => OpenSavedReport(owner, Path.GetDirectoryName(path)!)));

    private static void OpenSavedReport(Form owner, string path)
    {
        try
        {
            using var launched = System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            AppMessage.Show(owner, "저장한 위치를 열 수 없습니다. 파일 또는 폴더가 있는지 확인하세요.",
                "분석지 내보내기", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static void Show(Form owner, string text, int duration, params (string Label, Action Run)[] actions)
    {
        if (owner.IsDisposed || !owner.Visible) return;
        Dismiss(owner);
        var toast = new AnalysisToast(owner, text, duration, actions);
        owner.Controls.Add(toast);
        toast.BringToFront();
        toast.motion.Start(MotionClock.Normal);
        toast.Position();
        toast.TrackActivity(null, EventArgs.Empty);
    }

    internal static void Dismiss(Form owner) => owner.Controls.OfType<AnalysisToast>().FirstOrDefault()?.Dispose();

    private void Reposition(object? sender, EventArgs e) => Position();

    private void Position()
    {
        var progress = motion.At(leaving ? MotionClock.Short : MotionClock.Normal, 0, MotionClock.Out);
        if (leaving && progress >= 1)
        {
            Dispose();
            return;
        }
        var edge = DesktopTheme.Px(owner, 16);
        var slide = DesktopTheme.Px(owner, 18) * (1 - progress);
        Location = new Point(Math.Max(edge, owner.ClientSize.Width - Width - edge),
            Math.Max(edge, owner.ClientSize.Height - Height - edge + (int)Math.Round(slide)));
        Invalidate();
    }

    private void TrackActivity(object? sender, EventArgs e) =>
        lifetime.Enabled = !leaving && owner.Visible && window.WindowState != FormWindowState.Minimized && Form.ActiveForm == window;

    private void Tick(object? sender, EventArgs e)
    {
        if (ContainsFocus || ClientRectangle.Contains(PointToClient(MousePosition))) return;
        remaining -= lifetime.Interval;
        if (remaining > 0) return;
        lifetime.Stop();
        leaving = true;
        motion.Start(MotionClock.Short);
        Position();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var fill = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window;
        var edge = DesktopTheme.CustomColors ? DesktopTheme.Accent : SystemColors.WindowText;
        if (leaving)
            edge = DesktopTheme.Blend(edge, fill, motion.At(MotionClock.Short, 0, MotionClock.Out));
        DesktopTheme.Round(e.Graphics, Rectangle.Inflate(ClientRectangle, -1, -1), DesktopTheme.Px(this, 8), fill, edge);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            owner.ClientSizeChanged -= Reposition;
            owner.VisibleChanged -= TrackActivity;
            window.Activated -= TrackActivity;
            window.Deactivate -= TrackActivity;
            window.SizeChanged -= TrackActivity;
            lifetime.Dispose();
            motion.Dispose();
        }
        base.Dispose(disposing);
    }
}
