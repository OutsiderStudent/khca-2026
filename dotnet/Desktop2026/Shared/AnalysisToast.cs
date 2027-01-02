namespace Khcm.Desktop;

internal sealed class AnalysisToast : Panel
{
    private readonly Form owner;
    private readonly Form window;
    private readonly MotionClock motion;
    private readonly System.Windows.Forms.Timer lifetime = new() { Interval = 100 };
    private int remaining;
    private bool leaving;
    private readonly FlowLayoutPanel row;
    private readonly Label caption;
    private readonly int actionCount;
    private readonly List<(string Text, int Duration, (string Label, Action Run)[] Actions)> pending = [];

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

        actionCount = actions.Length;
        row = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window,
            Padding = new Padding(16, 8, 8, 8),
            WrapContents = false,
        };
        caption = new Label
        {
            Text = message,
            UseMnemonic = false,
            AutoSize = true,
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 8, 8, 0),
        };
        row.Controls.Add(caption);
        foreach (var (label, run) in actions)
        {
            var button = new RoundedButton { Text = label, AutoSize = true, Margin = new Padding(4, 0, 0, 0) };
            button.Click += (_, _) =>
            {
                CloseToast();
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

    internal static void Notify(Form owner, string? text)
    {
        if (owner.IsDisposed || owner.Disposing || string.IsNullOrWhiteSpace(text)) return;
        // An imported document can be populated before the workspace mounts it.
        if (!owner.Visible)
        {
            owner.VisibleChanged += OnShown;
            return;
        }
        Show(owner, text, text.Length > 32 || text.Contains('\n') ? 8000 : 4000);

        void OnShown(object? sender, EventArgs e)
        {
            if (!owner.Visible) return;
            owner.VisibleChanged -= OnShown;
            Notify(owner, text);
        }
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
        if (owner is WorkspaceWindow { ActiveAnalysis: { Visible: true } active }) owner = active;
        var current = owner.Controls.OfType<AnalysisToast>().FirstOrDefault();
        if (current is not null)
        {
            // Only the latest PHF operation can be undone. Keep other actions available.
            if (actions.Length == 1) current.pending.RemoveAll(item => item.Actions.Length == 1);
            var replaceUndo = current.actionCount == 1 && actions.Length == 1;
            var prioritizeAction = current.actionCount == 0 && actions.Length > 0;
            if (!replaceUndo && !prioritizeAction)
            {
                if (actions.Length > 0 || current.AccessibleName != text && !current.pending.Any(item => item.Text == text))
                    current.pending.Add((text, duration, actions));
                return;
            }
            if (prioritizeAction && !current.leaving && current.AccessibleName is { } interrupted)
                current.pending.Insert(0, (interrupted, current.remaining, []));
            current.Dispose();
        }
        var toast = new AnalysisToast(owner, text, duration, actions);
        owner.Controls.Add(toast);
        if (current is not null) toast.pending.AddRange(current.pending);
        toast.Fit();
        toast.BringToFront();
        toast.motion.Start(MotionClock.Normal);
        toast.Position();
        toast.TrackActivity(null, EventArgs.Empty);
    }

    internal static void Dismiss(Form owner)
    {
        if (owner.Controls.OfType<AnalysisToast>().FirstOrDefault() is not { } current) return;
        current.pending.RemoveAll(item => item.Actions.Length == 1);
        if (current.actionCount == 1) current.CloseToast();
    }

    private void CloseToast()
    {
        Dispose();
        if (pending.Count == 0 || owner.IsDisposed || !owner.Visible) return;
        var next = pending[0];
        Show(owner, next.Text, next.Duration, next.Actions);
        if (owner.Controls.OfType<AnalysisToast>().FirstOrDefault() is { } toast)
            toast.pending.AddRange(pending.Skip(1));
    }

    private void Fit()
    {
        var buttons = row.Controls.OfType<Button>().Sum(button => button.Width + button.Margin.Horizontal);
        var available = owner.ClientSize.Width - DesktopTheme.Px(owner, 32) - row.Padding.Horizontal
            - caption.Margin.Horizontal - buttons;
        caption.MaximumSize = new Size(Math.Max(1, Math.Min(DesktopTheme.Px(owner, 560), available)), 0);
        Size = row.GetPreferredSize(Size.Empty);
    }

    private void Reposition(object? sender, EventArgs e)
    {
        Fit();
        Position();
    }

    private void Position()
    {
        var progress = motion.At(leaving ? MotionClock.Short : MotionClock.Normal, 0, MotionClock.Out);
        if (leaving && progress >= 1)
        {
            CloseToast();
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
