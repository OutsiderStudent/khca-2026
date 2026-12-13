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
