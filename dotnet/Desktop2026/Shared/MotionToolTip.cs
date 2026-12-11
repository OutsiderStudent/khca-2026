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
        if (shownTips is not { Count: > 0 }) return;
        foreach (var tip in shownTips)
        {
            tip.Active = false;
            tip.Active = true;
        }
        shownTips.Clear();
    }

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
