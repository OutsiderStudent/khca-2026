using System.Runtime.InteropServices;
using System.Text;

namespace Khcm.Desktop;

internal sealed class MotionToolTip : ToolTip
{
    [ThreadStatic]
    private static HashSet<MotionToolTip>? shownTips;

    internal MotionToolTip()
    {
        ApplyMotionPreference();
        Popup += (_, e) =>
        {
            if (!e.Cancel) (shownTips ??= []).Add(this);
        };
        AppSettings.MotionPreferenceChanged += ApplyMotionPreference;
    }

    internal static void HideShown()
    {
        if (shownTips is { Count: > 0 })
        {
            foreach (var tip in shownTips)
            {
                tip.Active = false;
                tip.Active = true;
            }
            shownTips.Clear();
        }

        // Grids and other native controls own tooltips that never raise MotionToolTip.Popup.
        const int pop = 0x0400 + 28;
        VisitVisibleNativeTips(window =>
        {
            SendMessage(window, pop, IntPtr.Zero, IntPtr.Zero);
            return true;
        });
    }

    internal static bool HasVisibleNativeTip()
    {
        var found = false;
        VisitVisibleNativeTips(_ => { found = true; return false; });
        return found;
    }

    private static void VisitVisibleNativeTips(Func<IntPtr, bool> visit)
    {
        var kind = new StringBuilder(128);
        EnumThreadWindows(GetCurrentThreadId(), (window, _) =>
        {
            if (!IsWindowVisible(window)) return true;
            GetClassName(window, kind, kind.Capacity);
            // WinForms can register a derived window class such as WindowsForms10.tooltips_class32.app.0…
            return !kind.ToString().Contains("tooltips_class32", StringComparison.OrdinalIgnoreCase) || visit(window);
        }, IntPtr.Zero);
    }

    private delegate bool EnumWindow(IntPtr window, IntPtr parameter);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool EnumThreadWindows(uint threadId, EnumWindow callback, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder className, int capacity);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    private void ApplyMotionPreference()
    {
        var animate = MotionClock.Allowed;
        InitialDelay = animate ? 400 : 0;
        ReshowDelay = InitialDelay;
        UseAnimation = animate;
        UseFading = animate;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            shownTips?.Remove(this);
            AppSettings.MotionPreferenceChanged -= ApplyMotionPreference;
        }
        base.Dispose(disposing);
    }
}
