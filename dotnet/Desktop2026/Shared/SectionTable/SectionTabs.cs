namespace Khcm.Desktop;

// Keep the same pages and selection events for file loading and the workspace sidebar.
// On the sheet, the first page covers the native tab strip, including its hit targets.
internal sealed class SectionTabs : TabControl
{
    internal bool OnSheet => SelectedIndex == 0;
    public override Rectangle DisplayRectangle => OnSheet ? ClientRectangle : base.DisplayRectangle;

    internal SectionTabs() => TabStop = false;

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
            if (!OnSheet) SelectedIndex = SelectedIndex == 1 ? 2 : 1;
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
