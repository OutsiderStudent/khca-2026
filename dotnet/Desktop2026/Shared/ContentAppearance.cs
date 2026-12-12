namespace Khcm.Desktop;

internal static class ContentAppearance
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, TextFade> ActiveText = new();
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TabPage, object> Pages = new();
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TabControl, PageSelection> Selections = new();

    internal static void BindTabPage(TabPage page)
    {
        if (Pages.TryGetValue(page, out _)) return;
        Pages.Add(page, page);
        page.VisibleChanged += (_, _) =>
        {
            if (!page.Visible || page.Parent is not TabControl tabs || tabs.SelectedTab != page) return;
            var last = Selections.GetValue(tabs, static _ => new PageSelection());
            if (last.Page == page) return;
            last.Page = page;
            MotionToolTip.HideShown();
            FadeText(page, MotionClock.Short);
        };
    }

    private sealed class PageSelection
    {
        internal TabPage? Page { get; set; }
    }

    // Paint the final controls from the start so they keep their input and accessibility behavior.
    internal static void FadeText(Control content, int duration = MotionClock.Normal)
    {
        if (!content.Visible || !MotionClock.Allowed) return;
        var textControls = DesktopTheme.Descendants(content)
            .Where(control => control.Visible && control is Label or RecentFileButton).ToArray();
        foreach (var control in textControls)
            if (ActiveText.TryGetValue(control, out var previous)) previous.Finish();
        if (textControls.Length != 0) new TextFade(content, textControls, duration).Start();
    }

    private sealed class TextFade(Control content, Control[] controls, int duration)
    {
        private readonly (Control Control, Color Ink)[] text = controls.Select(control => (control, control.ForeColor)).ToArray();
        private MotionClock? motion;

        internal void Start()
        {
            foreach (var (control, _) in text) ActiveText.Add(control, this);
            content.VisibleChanged += OnVisibleChanged;
            content.Disposed += OnDisposed;
            motion = new MotionClock(Apply, animateTabs: true, owner: content);
            motion.Start(duration);
            Apply();
        }

        private void OnVisibleChanged(object? sender, EventArgs args)
        {
            if (!content.Visible) Finish();
        }

        private void OnDisposed(object? sender, EventArgs args) => Finish();

        internal void Finish()
        {
            if (motion is null) return;
            content.VisibleChanged -= OnVisibleChanged;
            content.Disposed -= OnDisposed;
            motion.Dispose();
            motion = null;
            foreach (var (control, ink) in text)
            {
                ActiveText.Remove(control);
                if (!control.IsDisposed) control.ForeColor = ink;
            }
        }

        private void Apply()
        {
            var progress = motion!.At(duration, 0, MotionClock.Out);
            if (progress >= 1)
            {
                Finish();
                return;
            }
            foreach (var (control, ink) in text)
                if (!control.IsDisposed)
                    control.ForeColor = DesktopTheme.Blend(control.BackColor, ink, progress);
        }
    }
}
