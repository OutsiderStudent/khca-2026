using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal sealed class RedrawScope : IDisposable
{
    private const uint SetRedraw = 0x000B;
    private readonly Control control;
    private readonly IntPtr handle;

    internal RedrawScope(Control control)
    {
        this.control = control;
        if (!control.IsHandleCreated || !control.Visible) return;
        handle = control.Handle;
        _ = SendMessage(handle, SetRedraw, IntPtr.Zero, IntPtr.Zero);
    }

    public void Dispose()
    {
        if (handle == IntPtr.Zero || !control.IsHandleCreated || control.Handle != handle) return;
        _ = SendMessage(handle, SetRedraw, new IntPtr(1), IntPtr.Zero);
        control.Invalidate(true);
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam);
}
