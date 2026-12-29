using System.Runtime.InteropServices;

namespace Khcm.Desktop;

// Vertical scroll bars that fade away (user request 2026-11-29). A scrollable control is put inside a
// host panel and made one scroll-bar width wider than the host while its native bar is showing, so the
// host clips the native bar off and the control's client width never changes. A thin thumb drawn on
// the host appears while the content scrolls or the pointer is near the right edge, can be dragged,
// and hides 1.5 seconds after the last change. The wheel, keyboard and screen readers keep working on
// the native control. Horizontal bars stay native. Only with custom colours (not high contrast).
internal static class AutoHideScroll
{
    private const int HideAfter = 1500, Poll = 120;
    private static readonly List<Entry> Entries = [];
    private static System.Windows.Forms.Timer? timer;

    // Wraps every vertically scrolling, fill-docked panel, tree and grid under root.
    internal static void Wrap(Control root)
    {
        if (!DesktopTheme.CustomColors) return;
        var targets = DesktopTheme.Descendants(root).Prepend(root).Where(IsTarget).ToArray();
        foreach (var target in targets) Attach(target);
    }

    // Move an editor with its scroll host when it is shared across approach tabs.
    internal static Control LayoutHost(Control target) => target.Parent is ScrollHost host ? host : target;

    internal static void Attach(Control target)
    {
        if (!DesktopTheme.CustomColors || target.Parent is null || target.Parent is ScrollHost || !IsTarget(target)) return;
        var parent = target.Parent;
        var host = new ScrollHost
        {
            Dock = target.Dock, Margin = target.Margin, BackColor = target.BackColor,
            Name = target.Name + "ScrollHost",
        };
        parent.SuspendLayout();
        if (parent is TableLayoutPanel table)
        {
            var cell = table.GetCellPosition(target);
            var columnSpan = table.GetColumnSpan(target);
            var rowSpan = table.GetRowSpan(target);
            table.Controls.Remove(target);
            table.Controls.Add(host, cell.Column, cell.Row);
            table.SetColumnSpan(host, columnSpan);
            table.SetRowSpan(host, rowSpan);
        }
        else
        {
            var index = parent.Controls.GetChildIndex(target);
            parent.Controls.Remove(target);
            parent.Controls.Add(host);
            parent.Controls.SetChildIndex(host, index);
        }
        target.Dock = DockStyle.None;
        target.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        target.Margin = Padding.Empty;
        target.Location = Point.Empty;
        host.Controls.Add(target);
        var entry = new Entry(host, target);
        host.Thumb.Entry = entry;
        host.Resize += (_, _) => entry.Fit();
        host.Disposed += (_, _) => Entries.Remove(entry);
        Entries.Add(entry);
        // Follow the bar of a grid at once. Until the host hides it, it takes width from the columns.
        if (target is DataGridView grid)
            foreach (var bar in grid.Controls.OfType<VScrollBar>())
                bar.VisibleChanged += (_, _) =>
                {
                    if (host.IsHandleCreated && !host.IsDisposed && !grid.IsDisposed && entry.MayFollow())
                        host.BeginInvoke(() => { if (!host.IsDisposed && !grid.IsDisposed) entry.Fit(); });
                };
        entry.Fit();
        parent.ResumeLayout();
        if (timer is null)
        {
            timer = new System.Windows.Forms.Timer { Interval = Poll };
            timer.Tick += (_, _) => { foreach (var each in Entries.ToArray()) each.Tick(); };
            timer.Start();
        }
    }

    private static bool IsTarget(Control control) => control.Dock == DockStyle.Fill && control switch
    {
        TreeView or DataGridView => true,
        TabPage or Form or ScrollHost => false,
        ScrollableControl scroll => scroll.AutoScroll,
        _ => false,
    };

    private sealed class ScrollHost : Panel
    {
        internal readonly ScrollThumb Thumb = new();

        internal ScrollHost()
        {
            Controls.Add(Thumb);
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            Thumb.BringToFront();
        }
    }

    private sealed class Entry(Panel host, Control target)
    {
        private int lastPosition = -1;
        private long lastChange;
        internal Control Target => target;

        // Native bar showing → make the control wider by its width so the host hides it.
        internal void Fit()
        {
            var extra = BarVisible() && !OnlyForHorizontal() ? BarWidth() : 0;
            var size = new Size(host.ClientSize.Width + extra, host.ClientSize.Height);
            if (target.Size != size) target.Size = size;
        }

        // Rows that fit until the horizontal bar takes their place, in columns that fit once the grid is wider: each
        // width would then ask for the other one without end (the window stopped answering, 2026-12-29).
        // Such a grid keeps the width of the host.
        private bool OnlyForHorizontal()
        {
            if (target is not DataGridView grid) return false;
            var room = host.ClientSize - (grid.Size - grid.ClientSize);
            var columns = grid.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) + (grid.RowHeadersVisible ? grid.RowHeadersWidth : 1); // the outer line takes a pixel
            return columns > room.Width && columns <= room.Width + BarWidth() &&
                grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + (grid.ColumnHeadersVisible ? grid.ColumnHeadersHeight : 1) <= room.Height;
        }

        // A bar that keeps coming and going is left to the next tick, so that the window goes on answering.
        private int followed;
        internal bool MayFollow() => ++followed <= 8;

        internal void Tick()
        {
            followed = 0;
            if (!host.Visible || host.IsDisposed || !target.IsHandleCreated) return;
            Fit();
            var thumb = ((ScrollHost)host).Thumb;
            if (!Read(out var position, out var page, out var maximum) || page >= maximum)
            {
                thumb.Visible = false;
                return;
            }
            var now = Environment.TickCount64;
            // The first reading is where the view starts, not a scroll: stay hidden.
            if (lastPosition < 0) lastPosition = position;
            else if (position != lastPosition) { lastPosition = position; lastChange = now; }
            var pointer = host.PointToClient(Cursor.Position);
            var near = host.ClientRectangle.Contains(pointer) && pointer.X >= host.ClientSize.Width - DesktopTheme.Px(host, 24);
            if (near || thumb.Dragging) lastChange = now;
            var show = now - lastChange < HideAfter;
            if (show) thumb.Place(position, page, maximum, host.ClientSize, near || thumb.Dragging);
            if (thumb.Visible != show) thumb.Visible = show;
        }

        internal bool Read(out int position, out int page, out int maximum)
        {
            switch (target)
            {
                case DataGridView grid when grid.Controls.OfType<VScrollBar>().FirstOrDefault() is { } bar:
                    position = bar.Value - bar.Minimum;
                    page = Math.Max(1, bar.LargeChange);
                    maximum = Math.Max(page, bar.Maximum - bar.Minimum + 1);
                    return bar.Visible;
                case ScrollableControl scroll:
                    position = -scroll.AutoScrollPosition.Y;
                    page = Math.Max(1, scroll.VerticalScroll.LargeChange);
                    maximum = Math.Max(page, scroll.VerticalScroll.Maximum + 1);
                    return scroll.VerticalScroll.Visible;
                case TreeView:
                    var info = new SCROLLINFO { cbSize = Marshal.SizeOf<SCROLLINFO>(), fMask = SIF_ALL };
                    var shown = GetScrollInfo(target.Handle, SB_VERT, ref info) && BarVisible();
                    position = info.nPos - info.nMin;
                    page = Math.Max(1, info.nPage);
                    maximum = Math.Max(page, info.nMax - info.nMin + 1);
                    return shown;
                default:
                    position = page = maximum = 0;
                    return false;
            }
        }

        // Moves the content so the top of the view is at the given fraction of the whole.
        internal void ScrollTo(double fraction)
        {
            if (!Read(out _, out var page, out var maximum)) return;
            var position = (int)Math.Round(Math.Clamp(fraction, 0, 1) * Math.Max(0, maximum - page));
            switch (target)
            {
                case DataGridView grid when grid.RowCount > 0:
                    var rows = Math.Max(1, grid.RowCount - grid.DisplayedRowCount(false));
                    var row = Math.Clamp((int)Math.Round(fraction * rows), 0, grid.RowCount - 1);
                    if (grid.Rows[row].Visible) grid.FirstDisplayedScrollingRowIndex = row;
                    break;
                case ScrollableControl scroll:
                    scroll.AutoScrollPosition = new Point(-scroll.AutoScrollPosition.X, position);
                    break;
                case TreeView:
                    SendMessage(target.Handle, WM_VSCROLL, (IntPtr)(SB_THUMBPOSITION | (position << 16)), IntPtr.Zero);
                    break;
            }
            lastChange = Environment.TickCount64;
        }

        private bool BarVisible() => target switch
        {
            DataGridView grid => grid.Controls.OfType<VScrollBar>().Any(bar => bar.Visible),
            ScrollableControl scroll => scroll.VerticalScroll.Visible,
            _ => target.IsHandleCreated && (GetWindowLong(target.Handle, GWL_STYLE) & WS_VSCROLL) != 0,
        };

        private int BarWidth() => target is DataGridView grid && grid.Controls.OfType<VScrollBar>().FirstOrDefault() is { } bar
            ? bar.Width : SystemInformation.VerticalScrollBarWidth;
    }

    private sealed class ScrollThumb : Control
    {
        private int grab = -1;
        internal Entry? Entry;
        internal bool Dragging => grab >= 0;

        internal ScrollThumb()
        {
            Visible = false;
            TabStop = false;
            Cursor = Cursors.Default;
            BackColor = Theme.Tone(Color.FromArgb(0x9A, 0xA3, 0xAF));
            AccessibleRole = AccessibleRole.None;
        }

        internal void Place(int position, int page, int maximum, Size area, bool wide)
        {
            var margin = DesktopTheme.Px(this, 2);
            var width = DesktopTheme.Px(this, wide ? 8 : 5);
            var track = Math.Max(1, area.Height - 2 * margin);
            var height = Math.Max(DesktopTheme.Px(this, 28), (int)((long)track * page / maximum));
            var top = margin + (int)((long)(track - height) * position / Math.Max(1, maximum - page));
            var bounds = new Rectangle(area.Width - width - margin, top, width, height);
            if (Bounds != bounds)
            {
                Bounds = bounds;
                using var path = new System.Drawing.Drawing2D.GraphicsPath();
                var d = width;
                path.AddArc(0, 0, d, d, 180, 180);
                path.AddArc(0, height - d, d, d, 0, 180);
                path.CloseFigure();
                Region = new Region(path);
            }
            BackColor = wide ? Theme.Tone(Color.FromArgb(0x6F, 0x78, 0x85)) : Theme.Tone(Color.FromArgb(0x9A, 0xA3, 0xAF));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { grab = e.Y; Capture = true; }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!Dragging || Parent is null || Entry is null) return;
            var margin = DesktopTheme.Px(this, 2);
            var travel = Math.Max(1, Parent.ClientSize.Height - 2 * margin - Height);
            var top = Parent.PointToClient(Cursor.Position).Y - grab - margin;
            Entry.ScrollTo((double)top / travel);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            grab = -1;
            Capture = false;
        }
    }

    private const int SB_VERT = 1, SIF_ALL = 0x17, WM_VSCROLL = 0x0115, SB_THUMBPOSITION = 4, GWL_STYLE = -16, WS_VSCROLL = 0x00200000;

    [StructLayout(LayoutKind.Sequential)]
    private struct SCROLLINFO
    {
        public int cbSize, fMask, nMin, nMax, nPage, nPos, nTrackPos;
    }

    [DllImport("user32.dll")] private static extern bool GetScrollInfo(IntPtr window, int bar, ref SCROLLINFO info);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
}
