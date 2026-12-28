namespace Khcm.Desktop;

// Keep the same pages and selection events for file loading and the workspace sidebar.
// On the sheet, the first page covers the native tab strip, including its hit targets.
internal sealed class SectionTabs : TabControl
{
    private TabPage? sheet, detail;
    internal bool OnSheet => sheet != null && SelectedTab == sheet;
    public override Rectangle DisplayRectangle => OnSheet ? ClientRectangle : base.DisplayRectangle;

    internal SectionTabs() => TabStop = false;

    internal void AddPages(TabPage table, params TabPage[] detail)
    {
        sheet = table;
        this.detail = detail[0];
        TabPages.AddRange([table, ..detail]);
    }

    // Checks of the detail pages open every document there.
    internal static bool DetailForCheck { get; set; }
    internal void Present(bool table) => Present((table && !DetailForCheck ? sheet : detail)!);

    // A document that only the detail page can hold has no table to go back to, so its table tab is left out.
    internal void Present(TabPage page)
    {
        if (sheet is null) return;
        if (page == sheet && !TabPages.Contains(sheet))
        {
            SelectedIndex = -1;
            TabPages.Insert(0, sheet);
            SelectedTab = page;
            // Windows can select the inserted tab by itself, without the event that puts the results of the table beside it.
            if (FindForm() is { } form) (form.Parent?.FindForm() as WorkspaceWindow)?.PresentationChanged(form);
            return;
        }
        SelectedTab = page;
        if (page == sheet || !TabPages.Contains(sheet)) return;
        TabPages.Remove(sheet);
        SelectedTab = page;
        Invalidate();
    }

    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        TabStop = !OnSheet;
        if (IsHandleCreated && SelectedTab is { } page) page.Bounds = DisplayRectangle;
        base.OnSelectedIndexChanged(e);
        if (OnSheet && Focused) SelectNextControl(null, true, true, true, false);
        Invalidate();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData.HasFlag(Keys.Control) && (keyData & Keys.KeyCode) is Keys.Tab or Keys.PageUp or Keys.PageDown)
        {
            if (!OnSheet && TabCount > 1) SelectedIndex = SelectedIndex == TabCount - 1 ? TabCount - 2 : TabCount - 1;
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
