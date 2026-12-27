using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal sealed partial class WorkspaceWindow
{
    private const int BadgeBounceIntervalMs = 4000;
    private const int BadgeBounceDurationMs = 600;
    private readonly Dictionary<Form, string> openSources = [];
    private readonly HashSet<Form> unreadDocuments = [];
    private readonly Dictionary<ToolNode, BadgeCountMotion> badgeCountMotions = [];
    private readonly System.Windows.Forms.Timer badgeTimer = new() { Interval = 32 };
    private readonly Stopwatch badgeClock = new();
    private bool badgeWindowActive;
    internal bool OpenInBackground { get; set; }
    internal bool SnapshotBadgeAnimation => badgeTimer.Enabled;
    internal int SnapshotBadgeOffset => BounceOffset();
    private bool? snapshotBadgeMotion;
    internal void SetSnapshotBadgeMotion(bool enabled)
    {
        snapshotBadgeMotion = enabled;
        UpdateBadgeTimer();
        navigation.Invalidate();
    }

    internal (int Open, int Unread) SnapshotBadgeCounts<T>() where T : Form =>
        (DocumentsOf(typeof(T)).Count, unreadDocuments.Count(form => form is T));

    internal (int Count, double Scale) SnapshotBadgeFrame<T>() where T : Form =>
        navigation.Nodes.Find(typeof(T).Name, searchAllChildren: true).FirstOrDefault() is ToolNode node &&
        badgeCountMotions.TryGetValue(node, out var motion) ? motion.Frame() : (0, 1);

    internal void RememberSource(Form analysis, string source)
    {
        // Native projects already track their current path, including Save As.
        if (analysis is IAnalysisDocument { DocumentPath: null }) openSources[analysis] = source;
        if (currentTool == analysis.GetType()) RefreshTabs();
    }

    internal void RestoreForProjectOpen()
    {
        if (WindowState == FormWindowState.Minimized) ShowWindow(Handle, 9); // SW_RESTORE
        Activate();
    }

    private void RefreshToolBadge(Type tool)
    {
        if (navigation.Nodes.Find(tool.Name, searchAllChildren: true).FirstOrDefault() is not ToolNode node) return;
        var count = DocumentsOf(tool).Count;
        if (!badgeCountMotions.TryGetValue(node, out var countMotion))
        {
            countMotion = new BadgeCountMotion(new MotionClock(() => InvalidateNode(node),
                animateTabs: true, owner: this, sampleInCapture: true));
            badgeCountMotions.Add(node, countMotion);
        }
        countMotion.SetCount(count);
        node.Text = count == 0 ? node.Label : $"{node.Label}, 열린 탭 {count}개";
        node.ToolTipText = node.Label;
        UpdateBadgeTimer();
        InvalidateNode(node);
    }

    private sealed class BadgeCountMotion(MotionClock clock) : IDisposable
    {
        private int previous;
        private int count;

        internal void SetCount(int next)
        {
            if (next == count) return;
            previous = count;
            count = next;
            clock.Start(MotionClock.Short);
        }

        internal (int Count, double Scale) Frame()
        {
            var progress = clock.At(MotionClock.Short, 0, MotionClock.Out);
            if (count == 0) return progress < 1 ? (previous, 1 - progress) : (0, 1);
            if (previous == 0) return (count, .6 + .4 * progress);
            return (count, 1 + .15 * Math.Sin(Math.PI * progress));
        }

        public void Dispose() => clock.Dispose();
    }

    private void UpdateBadgeTimer()
    {
        bool animate = badgeWindowActive && WindowState != FormWindowState.Minimized && unreadDocuments.Count > 0 &&
            DesktopTheme.CustomColors && (snapshotBadgeMotion ?? MotionClock.Allowed);
        if (animate == badgeTimer.Enabled) return;
        badgeTimer.Enabled = animate;
        if (animate) badgeClock.Restart();
        else
        {
            badgeClock.Reset();
            navigation.Invalidate();
        }
    }

    private void DrawNavigationBadge(Graphics graphics, ToolNode item, Rectangle row, ref Rectangle title)
    {
        var entry = documents.FirstOrDefault(itemType => itemType.Key.Name == item.Name);
        var tabs = entry.Value;
        var (count, scale) = badgeCountMotions.TryGetValue(item, out var countMotion)
            ? countMotion.Frame() : (tabs?.Count ?? 0, 1d);
        if (count == 0) return;
        var label = count > 99 ? "99+" : count.ToString();
        var font = navigationGroup ?? navigation.Font;
        bool pending = tabs?.Any(unreadDocuments.Contains) == true;
        int offset = pending ? BounceOffset() : 0;
        var bounds = NavigationBadgeBounds(graphics, row, label, offset);
        var availableWidth = DrawCompactNavigation ? row.Right - bounds.Left : row.Width;
        var width = Math.Clamp((int)Math.Round(bounds.Width * scale), 1, Math.Max(1, availableWidth));
        var height = Math.Clamp((int)Math.Round(bounds.Height * scale), 1, Math.Max(1, row.Height));
        var left = DrawCompactNavigation ? bounds.Left : Math.Min(bounds.Left + (bounds.Width - width) / 2, row.Right - width);
        var top = Math.Clamp(bounds.Top + (bounds.Height - height) / 2, row.Top, Math.Max(row.Top, row.Bottom - height));
        var badge = new Rectangle(left, top, width, height);
        var ink = pending ? Color.White : DesktopTheme.AccentText;
        var fill = pending ? (badgeTimer.Enabled ? DesktopTheme.Accent : DesktopTheme.AccentText) : DesktopTheme.AccentTint;
        DesktopTheme.Round(graphics, badge, badge.Height / 2, fill, fill);
        if (scale >= .35)
        {
            using var animatedFont = Math.Abs(scale - 1) > .015 ? new Font(font.FontFamily, font.Size * (float)scale, font.Style) : null;
            // The digits of the program font are drawn above the middle of their line.
            var digits = badge with { Y = badge.Y + (int)Math.Round(DesktopTheme.Px(navigation, 2) * scale) }; // grid-exempt: 배지 내부 그리기
            TextRenderer.DrawText(graphics, label, animatedFont ?? font, digits, ink,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        if (!DrawCompactNavigation) title.Width = Math.Max(1, bounds.Left - title.X - DesktopTheme.Px(navigation, 4));
    }

    private Rectangle CompactNavigationIcon(Rectangle row)
    {
        var size = DesktopTheme.Px(navigation, 20); // grid-exempt: 배지 내부 그리기
        return new Rectangle(row.Left + DesktopTheme.Px(navigation, 12), row.Top + (row.Height - size) / 2 + 1, size, size); // grid-exempt: 배지 내부 그리기
    }

    private Rectangle NavigationBadgeBounds(Graphics graphics, Rectangle row, string label, int offset)
    {
        var height = DesktopTheme.Px(navigation, DrawCompactNavigation ? 14 : 18);
        var width = Math.Max(height, TextRenderer.MeasureText(graphics, label, navigationGroup ?? navigation.Font,
            Size.Empty, TextFormatFlags.NoPadding).Width + DesktopTheme.Px(navigation, 7)); // grid-exempt: 배지 내부 그리기
        if (DrawCompactNavigation)
            return new Rectangle(Math.Min(CompactNavigationIcon(row).Right + DesktopTheme.Px(navigation, 2), // grid-exempt: 배지 내부 그리기
                row.Right - width - DesktopTheme.Px(navigation, 2)), // grid-exempt: 배지 내부 그리기
                row.Top + DesktopTheme.Px(navigation, 5) - offset, width, height); // grid-exempt: 배지 내부 그리기
        return new Rectangle(row.Right - width - DesktopTheme.Px(navigation, 4),
            row.Top + (row.Height - height) / 2 - offset, width, height);
    }

    private int BounceOffset()
    {
        if (!badgeTimer.Enabled) return 0;
        var time = (badgeClock.ElapsedMilliseconds + BadgeBounceDurationMs) % BadgeBounceIntervalMs;
        if (time >= BadgeBounceDurationMs) return 0;
        // Easing (이징): a high hop followed by a smaller bounce.
        var progress = time / (double)BadgeBounceDurationMs;
        var arc = progress < .7 ? Math.Sin(Math.PI * progress / .7) : .35 * Math.Sin(Math.PI * (progress - .7) / .3);
        return (int)Math.Round(DesktopTheme.Px(navigation, 5) * arc); // grid-exempt: 배지 내부 그리기
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr window, int showCommand);

}
