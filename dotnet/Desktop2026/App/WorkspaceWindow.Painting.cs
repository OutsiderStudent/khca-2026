using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal sealed partial class WorkspaceWindow
{
    private sealed class AnalysisHost : Panel
    {
        internal AnalysisHost()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.ResizeRedraw, true);
        }

        internal void Present(Action change, bool covered = false)
        {
            var handle = !covered && IsHandleCreated && Visible ? Handle : IntPtr.Zero;
            SuspendLayout();
            if (handle != IntPtr.Zero) SendMessage(handle, 0x000B, IntPtr.Zero, IntPtr.Zero); // WM_SETREDRAW
            try { change(); }
            finally
            {
                try { ResumeLayout(performLayout: true); }
                finally
                {
                    if (handle != IntPtr.Zero && IsHandleCreated)
                    {
                        SendMessage(handle, 0x000B, new IntPtr(1), IntPtr.Zero);
                        // Queue the final invalid region without a synchronous repaint of every descendant.
                        Invalidate(false);
                    }
                }
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wparam, IntPtr lparam);
    }
}

internal sealed partial class WorkspaceWindow
{
    // Hold just the last visible toolbar and page until the new controls have painted.
    // No permanent compositing, input hooks or saved screenshots.
    [DllImport("user32.dll", EntryPoint = "RedrawWindow")]
    private static extern bool FlushPendingPaint(IntPtr hwnd, IntPtr rect, IntPtr region, uint flags);

    [DllImport("gdi32.dll")]
    private static extern bool GdiFlush();

    // Force the visible chrome to paint after mounting a new document. Returning
    // documents retain their queued native invalidation and need only an update.
    private void PaintMountedAnalysis(bool firstDisplay)
    {
        const uint update = 0x0100 | 0x0080;
        const uint invalidate = 0x0001;
        if (firstDisplay)
        {
            // The old title can leave pixels outside the new label's bounds.
            // Repaint the top of the visible document, including its tab strip.
            // Leave the rest of the document on the pending-region path.
            var headingHeight = Math.Min(content.ClientSize.Height, DesktopTheme.Px(content, 112));
            content.Invalidate(new Rectangle(0, 0, content.ClientSize.Width, headingHeight), invalidateChildren: true);
            foreach (var area in new Control[] { toolsHost, statusHost, tabStrip })
                if (area is { Visible: true, IsHandleCreated: true })
                    FlushPendingPaint(area.Handle, IntPtr.Zero, IntPtr.Zero, update | invalidate);
        }
        FlushPendingPaint(Handle, IntPtr.Zero, IntPtr.Zero, update);
        GdiFlush();
    }

    internal sealed class SwitchCover : Form
    {
        // Keep the old pixels in a device-dependent bitmap. Converting a full
        // high-DPI frame to GDI+ ARGB and back would block every tool change.
        private const uint CopyPixels = 0x00CC0020;
        private IntPtr buffer, image, previous;
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int width, int height);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr item);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr item);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern bool BitBlt(IntPtr dest, int x, int y,
            int width, int height, IntPtr src, int left, int top, uint operation);

        [DllImport("user32.dll")] private static extern IntPtr GetDCEx(IntPtr hwnd, IntPtr region, uint flags);

        private bool CapturePixels(WorkspaceWindow host, Rectangle area)
        {
            // Read the workspace's own redirected surface. DCX_CACHE without
            // DCX_CLIPCHILDREN includes its hosted tools, without a desktop readback.
            var window = host.Handle;
            var screen = GetDCEx(window, IntPtr.Zero, 2);
            var origin = host.PointToClient(area.Location);
            if (screen == IntPtr.Zero) return false;
            try
            {
                buffer = CreateCompatibleDC(screen);
                image = CreateCompatibleBitmap(screen, area.Width, area.Height);
                if (buffer == IntPtr.Zero || image == IntPtr.Zero) return false;
                previous = SelectObject(buffer, image);
                return previous != IntPtr.Zero && BitBlt(buffer, 0, 0, area.Width, area.Height,
                    screen, origin.X, origin.Y, CopyPixels);
            }
            finally { ReleaseDC(window, screen); }
        }

        private SwitchCover(Rectangle bounds)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Bounds = bounds;
            SetStyle(ControlStyles.Opaque, true);
        }

        private bool waiting;
        internal bool WaitingPainted { get; private set; }
        internal bool ShowWaiting()
        {
            if (waiting) return false;
            waiting = true;
            Refresh();
            return true;
        }

        protected override bool ShowWithoutActivation => true;
        protected override void OnPaint(PaintEventArgs e)
        {
            var dc = e.Graphics.GetHdc();
            try { BitBlt(dc, 0, 0, ClientSize.Width, ClientSize.Height, buffer, 0, 0, CopyPixels); }
            finally { e.Graphics.ReleaseHdc(dc); }
            if (!waiting) return;
            using var tint = new SolidBrush(Color.FromArgb(34, Color.Black));
            e.Graphics.FillRectangle(tint, ClientRectangle);
            WaitingPainted = true;
            const string message = "불러오는 중…";
            var size = TextRenderer.MeasureText(message, Font);
            var rect = new Rectangle((Width - size.Width)/2, (Height - size.Height)/2, size.Width, size.Height);
            rect.Inflate(DesktopTheme.Px(this, 20), DesktopTheme.Px(this, 10));
            DesktopTheme.Round(e.Graphics, rect, DesktopTheme.Px(this, 8), DesktopTheme.Surface, DesktopTheme.Border);
            TextRenderer.DrawText(e.Graphics, message, Font, rect, DesktopTheme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (previous != IntPtr.Zero) SelectObject(buffer, previous);
                if (image != IntPtr.Zero) DeleteObject(image);
                if (buffer != IntPtr.Zero) DeleteDC(buffer);
                previous = image = buffer = IntPtr.Zero;
            }
            base.Dispose(disposing);
        }

        internal static SwitchCover? Hold(WorkspaceWindow host, bool immediate = false)
        {
            if (!host.Visible || !host.ContainsFocus || host.WindowState == FormWindowState.Minimized)
                return null;
            var area = Rectangle.Intersect(SystemInformation.VirtualScreen, Rectangle.Union(
                host.content.RectangleToScreen(host.content.ClientRectangle),
                Rectangle.Union(host.toolsHost.RectangleToScreen(host.toolsHost.ClientRectangle),
                    host.statusHost.RectangleToScreen(host.statusHost.ClientRectangle))));
            if (area.Width <= 0 || area.Height <= 0) return null;
            var cover = new SwitchCover(area);
            try
            {
                if (!cover.CapturePixels(host, area))
                {
                    cover.Dispose();
                    return null;
                }
                host.SwitchCheckpoint?.Invoke("copy");
                cover.waiting = immediate;
                cover.Show(host);
                cover.Update();
                return cover;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                cover.Dispose();
                return null;
            }
        }
    }
}
