using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal sealed class MotionClock : IDisposable
{
    internal const int Short = 120;
    internal const int Normal = 200;
    internal const int Long = 320;
    internal static readonly Curve InOut = new(.42, 0, .58, 1);
    internal static readonly Curve Spring = new(.34, 1.56, .64, 1);
    internal static readonly Curve Sheet = new(.32, .72, 0, 1);
    internal static readonly Curve Out = new(.22, 1, .36, 1);
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };
    private readonly Stopwatch time = new();

    private readonly bool animateTabs;
    private readonly Control? owner;
    private readonly bool sampleInCapture;

    internal MotionClock(Action repaint, bool animateTabs = false, Control? owner = null, bool sampleInCapture = false)
    {
        this.animateTabs = animateTabs;
        this.owner = owner;
        this.sampleInCapture = sampleInCapture;
        timer.Tick += (_, _) =>
        {
            if (ElapsedMilliseconds >= Duration || !Allowed || !OwnerActive) timer.Stop();
            repaint();
        };
    }

    // CI snapshot sessions can have Windows effects disabled even when testing the default rendering.
    internal static bool? WindowsAnimationsForCheck { get; set; }
    internal static int? ElapsedMillisecondsForCheck { get; set; }
    private double ElapsedMilliseconds => sampleInCapture && ElapsedMillisecondsForCheck is { } sample
        ? sample : time.Elapsed.TotalMilliseconds;
    internal static bool Allowed => DesktopTheme.CustomColors && !AppSettings.ReduceMotion &&
        (WindowsAnimationsForCheck ?? (SystemParametersInfo(0x1042, 0, out var animation, 0) && animation));
    private bool OwnerActive => IsOwnerActive(owner);

    internal static bool IsOwnerActive(Control? owner)
    {
        var form = owner?.FindForm();
        while (form is { TopLevel: false, Parent: { } parent })
            form = parent.FindForm();
        return form is null || form.WindowState != FormWindowState.Minimized && Form.ActiveForm == form;
    }
    private int Duration { get; set; }
    internal void Start(int duration)
    {
        Duration = duration;
        time.Restart();
        if (animateTabs && Allowed && OwnerActive)
            timer.Start();
        else
            timer.Stop();
    }

    internal double At(int duration, int delay, Curve curve) => timer.Enabled
        && Allowed && OwnerActive ? curve.At((ElapsedMilliseconds - delay) / duration) : 1;

    public void Dispose() => timer.Dispose();

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint parameter, [MarshalAs(UnmanagedType.Bool)] out bool value, uint flags);

    internal readonly record struct Curve(double X1, double Y1, double X2, double Y2)
    {
        internal double At(double progress)
        {
            if (progress <= 0 || progress >= 1) return Math.Clamp(progress, 0, 1);
            double low = 0, high = 1;
            for (var i = 0; i < 13; i++)
            {
                var t = (low + high) / 2;
                if (Bezier(t, X1, X2) < progress) low = t;
                else high = t;
            }
            return Bezier((low + high) / 2, Y1, Y2);
        }

        private static double Bezier(double t, double p1, double p2) =>
            3 * (1 - t) * (1 - t) * t * p1 + 3 * (1 - t) * t * t * p2 + t * t * t;
    }
}
