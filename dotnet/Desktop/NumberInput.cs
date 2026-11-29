namespace Khcm.Desktop;

internal sealed class NumberInput : NumericUpDown
{
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (e is HandledMouseEventArgs handled)
            handled.Handled = true;
    }
}
