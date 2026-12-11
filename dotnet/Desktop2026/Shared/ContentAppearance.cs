namespace Khcm.Desktop;

internal static class ContentAppearance
{
    // Paint the final controls from the start so they keep their input and accessibility behavior.
    internal static void FadeText(Control content)
    {
        if (!content.Visible || !MotionClock.Allowed) return;
        var textControls = DesktopTheme.Descendants(content)
            .Where(control => control.Visible && control is Label or RecentFileButton)
            .Select(control => (Control: control, Ink: control.ForeColor)).ToArray();
        if (textControls.Length == 0) return;
        MotionClock? motion = null;
        motion = new MotionClock(Apply, animateTabs: true, owner: content);
        content.Disposed += Stop;
        motion.Start(MotionClock.Normal);
        Apply();

        void Stop(object? sender, EventArgs e)
        {
            content.Disposed -= Stop;
            motion?.Dispose();
        }

        void Apply()
        {
            var progress = motion?.At(MotionClock.Normal, 0, MotionClock.Out) ?? 1;
            var finished = progress >= 1 || !content.Visible;
            foreach (var (control, ink) in textControls)
                if (!control.IsDisposed)
                    control.ForeColor = finished ? ink : DesktopTheme.Blend(control.BackColor, ink, progress);
            if (finished) Stop(null, EventArgs.Empty);
        }
    }
}
