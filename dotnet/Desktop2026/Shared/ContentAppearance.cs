namespace Khcm.Desktop;

internal static class ContentAppearance
{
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
        };
    }

    private sealed class PageSelection
    {
        internal TabPage? Page { get; set; }
    }

}
