namespace Khcm.Desktop;

// The editor is outside the TabControl, so reserve only the space used by the native tab strip.
internal static class TabHeader
{
    internal static void FitToContent(TabControl tabs)
    {
        void Fit()
        {
            if (!tabs.IsHandleCreated) return;
            var height = DesktopTheme.Px(tabs, DesktopTheme.TabHeight);
            if (tabs.TabCount > 0)
            {
                height = Math.Max(height, tabs.DisplayRectangle.Top);
                for (var index = 0; index < tabs.TabCount; index++)
                    height = Math.Max(height, tabs.GetTabRect(index).Bottom);
            }
            if (tabs.Height != height) tabs.Height = height;
        }

        tabs.Resize += (_, _) => Fit();
        tabs.Layout += (_, _) => Fit();
        tabs.VisibleChanged += (_, _) => Fit();
        tabs.SelectedIndexChanged += (_, _) => Fit();
        tabs.ControlAdded += (_, _) => Fit();
        tabs.ControlRemoved += (_, _) => Fit();
        tabs.HandleCreated += (_, _) => tabs.BeginInvoke(Fit);
        tabs.DpiChangedAfterParent += (_, _) => Fit();
        tabs.Height = DesktopTheme.Px(tabs, DesktopTheme.TabHeight);
        Fit();
    }
}

internal sealed class FacilityInputTabs : TabControl
{
    internal bool HideHeader => TabCount == 1;
    public override Rectangle DisplayRectangle => HideHeader ? ClientRectangle : base.DisplayRectangle;
}
