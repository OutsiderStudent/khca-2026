namespace Khcm.Desktop;

// Editable rows and column visibility changes are displayed immediately.
internal sealed class BufferedInputGrid : DataGridView
{
    internal BufferedInputGrid() => DoubleBuffered = true;
}
