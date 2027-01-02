namespace Khcm.Desktop;

// Lives on the document page, outside the rows and their undo/save history.
internal sealed class ExampleNotice : Label
{
    internal ExampleNotice()
    {
        Dock = DockStyle.Top;
        AutoSize = false;
        UseMnemonic = false;
        Visible = false;
    }

    internal void Set(string? notice)
    {
        Text = notice ?? "";
        Visible = Text.Length > 0;
        Fit();
    }

    protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); Fit(); }
    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); Fit(); }
    protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); Fit(); }

    private void Fit()
    {
        if (Width <= 0 || Text.Length == 0) return;
        var size = TextRenderer.MeasureText(Text, Font, new Size(Width, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
        Height = size.Height + DesktopTheme.Px(this, 8);
    }
}
