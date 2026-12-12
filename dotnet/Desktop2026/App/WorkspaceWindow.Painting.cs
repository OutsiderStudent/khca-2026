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

        protected override CreateParams CreateParams
        {
            get
            {
                // Buffer the embedded form and its native descendants as one frame.
                const int composited = 0x02000000;
                var parameters = base.CreateParams;
                parameters.ExStyle |= composited;
                return parameters;
            }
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
                        const uint redrawDescendantsNow = 0x0001 | 0x0004 | 0x0080 | 0x0100;
                        RedrawWindow(handle, IntPtr.Zero, IntPtr.Zero, redrawDescendantsNow);
                    }
                }
            }
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RedrawWindow(IntPtr window, IntPtr rect, IntPtr region, uint flags);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wparam, IntPtr lparam);
    }
}
