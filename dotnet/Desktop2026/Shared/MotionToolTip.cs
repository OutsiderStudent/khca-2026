namespace Khcm.Desktop;

internal sealed class MotionToolTip : ToolTip
{
    internal MotionToolTip()
    {
        ApplyMotionPreference();
        AppSettings.MotionPreferenceChanged += ApplyMotionPreference;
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
        if (disposing) AppSettings.MotionPreferenceChanged -= ApplyMotionPreference;
        base.Dispose(disposing);
    }
}
