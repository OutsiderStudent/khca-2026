namespace Khcm.Desktop;

// The facility theme sizes the inner editor after native layout. Avoid the native resize callback
// that expands the editor to the spin box's edges again.
internal sealed class FacilityNumberInput : NumericUpDown
{
    protected override void OnTextBoxResize(object? source, EventArgs e)
    {
        if (!DesktopTheme.CustomColors) base.OnTextBoxResize(source, e);
    }
}
