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

        internal void Present(Action change)
        {
            var handle = IsHandleCreated && Visible ? Handle : IntPtr.Zero;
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
                        Invalidate(true);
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

    private sealed class SwitchCover : Form
    {
        private readonly Bitmap frame;
        private SwitchCover(Rectangle bounds)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Bounds = bounds;
            frame = new Bitmap(bounds.Width, bounds.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            SetStyle(ControlStyles.Opaque, true);
        }

        protected override bool ShowWithoutActivation => true;
        protected override void OnPaint(PaintEventArgs e) => e.Graphics.DrawImageUnscaled(frame, 0, 0);
        protected override void Dispose(bool disposing)
        {
            if (disposing) frame.Dispose();
            base.Dispose(disposing);
        }

        internal static SwitchCover? Hold(WorkspaceWindow host)
        {
            if (host.ActiveAnalysis == null || !host.ContainsFocus || host.WindowState == FormWindowState.Minimized)
                return null;
            var area = Rectangle.Intersect(SystemInformation.VirtualScreen, Rectangle.Union(
                host.content.RectangleToScreen(host.content.ClientRectangle),
                host.toolsHost.RectangleToScreen(host.toolsHost.ClientRectangle)));
            if (area.Width <= 0 || area.Height <= 0) return null;
            var cover = new SwitchCover(area);
            try
            {
                using (var g = Graphics.FromImage(cover.frame))
                    g.CopyFromScreen(area.Location, Point.Empty, area.Size);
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
