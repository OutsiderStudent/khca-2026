using System.Runtime.InteropServices;
using System.Text;

namespace Khcm.Desktop;

internal static class ScreenCaptureGuard
{
    internal static void RequireNoUnexpectedDialog(Rectangle bounds, Form? expected = null, IntPtr expectedNative = default)
    {
        string? dialog = null;
        EnumThreadWindows(GetCurrentThreadId(), (window, _) =>
        {
            if (!IsWindowVisible(window) || !GetWindowRect(window, out var rect)
                || !bounds.IntersectsWith(Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom)))
                return true;

            var type = new StringBuilder(128);
            GetClassName(window, type, type.Capacity);
            var form = Control.FromHandle(window) as Form;
            if (form is ThreadExceptionDialog || type.ToString() == "#32770" && window != expectedNative ||
                form is AppMessage.MessageDialog && !ReferenceEquals(form, expected))
            {
                var title = new StringBuilder(256);
                GetWindowText(window, title, title.Capacity);
                dialog = $"{title} ({type})";
                return false;
            }
            return true;
        }, IntPtr.Zero);

        if (dialog is not null)
            throw new InvalidOperationException($"캡처에 예기치 않은 대화상자가 표시됩니다: {dialog}");
    }

    internal static IntPtr FindVisibleFilePicker()
    {
        var match = IntPtr.Zero;
        EnumThreadWindows(GetCurrentThreadId(), (window, _) =>
        {
            if (!IsWindowVisible(window)) return true;
            var type = new StringBuilder(32);
            GetClassName(window, type, type.Capacity);
            if (type.ToString() != "#32770") return true;
            var title = new StringBuilder(128);
            GetWindowText(window, title, title.Capacity);
            if (title.ToString() is not ("Open" or "Save As" or "Save" or "열기" or "파일 열기" or "다른 이름으로 저장" or "저장"))
                return true;
            match = window;
            return false;
        }, IntPtr.Zero);
        return match;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowRect { public int Left, Top, Right, Bottom; }
    private delegate bool WindowCallback(IntPtr window, IntPtr parameter);

    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint thread, WindowCallback callback, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out WindowRect rect);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder text, int length);
}
