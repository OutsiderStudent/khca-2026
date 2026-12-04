using System.Runtime.InteropServices;

namespace Khcm.Desktop;

// WinForms scrollable panels normally jump by the raw wheel delta in pixels.
// Respect Windows wheel settings and move through intermediate pixel positions.
internal sealed class PanelWheelScroll : IMessageFilter, IDisposable
{
    private const int MouseWheel = 0x020A, LeftButtonDown = 0x0201, KeyDown = 0x0100;
    private const int WheelDelta = 120, Duration = 110, GetClientAreaAnimation = 0x1042;
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 15 };
    private ScrollableControl? panel;
    private double start, destination;
    private int lastApplied;
    private long started;

    internal PanelWheelScroll() => timer.Tick += (_, _) => Advance();

    public bool PreFilterMessage(ref Message message)
    {
        if (message.Msg is LeftButtonDown or KeyDown) Stop();
        if (message.Msg != MouseWheel || (message.WParam.ToInt64() & 0x000C) != 0) return false;
        var delta = unchecked((short)(message.WParam.ToInt64() >> 16));
        if (delta == 0) return false;
        var source = Control.FromChildHandle(message.HWnd);
        if (source is null) return false;
        var screenPosition = message.LParam.ToInt64();
        var pointer = new Point(unchecked((short)screenPosition), unchecked((short)(screenPosition >> 16)));
        var hovered = Control.FromChildHandle(WindowFromPoint(pointer));
        var target = hovered?.TopLevelControl == source.TopLevelControl ? hovered : source;
        for (var control = target; control is not null; control = control.Parent)
        {
            if (control is ComboBox { DroppedDown: true } or ListBox or TreeView or TextBoxBase { Multiline: true })
                return false;
            if (control is DataGridView grid &&
                grid.Controls.OfType<VScrollBar>().FirstOrDefault(bar => bar.Visible) is { } rows &&
                (delta < 0 ? rows.Value < LastPosition(rows.Maximum, rows.LargeChange) : rows.Value > rows.Minimum))
                return false;
            if (control is ScrollableControl { AutoScroll: true } scroll && scroll.VerticalScroll.Visible && Move(scroll, delta))
                return true;
        }
        return false;
    }

    internal static int LastPosition(int maximum, int pageSize) => Math.Max(0, maximum - Math.Max(1, pageSize) + 1);

    private bool Move(ScrollableControl scroll, int delta)
    {
        var lines = SystemInformation.MouseWheelScrollLines;
        if (lines == 0) return true;
        var current = -scroll.AutoScrollPosition.Y;
        var page = scroll.ClientSize.Height;
        var distance = lines < 0 ? page : scroll.LogicalToDeviceUnits(16) * (double)lines;
        var maximum = LastPosition(scroll.VerticalScroll.Maximum, scroll.VerticalScroll.LargeChange);
        var previous = panel == scroll && timer.Enabled && current == lastApplied ? destination : current;
        var next = Math.Clamp(previous - delta * distance / WheelDelta, 0, maximum);
        if (next == previous) return panel == scroll && timer.Enabled;

        panel = scroll;
        start = lastApplied = current;
        destination = next;
        started = Environment.TickCount64;
        // Respect the Windows accessibility preference for client-area animation.
        if (SystemParametersInfo(GetClientAreaAnimation, 0, out var animate, 0) && animate != 0)
            timer.Start();
        else
        {
            Apply(scroll, next);
            Stop();
        }
        return true;
    }

    private void Advance()
    {
        if (panel is not { IsDisposed: false, Visible: true } scroll || -scroll.AutoScrollPosition.Y != lastApplied)
        {
            Stop();
            return;
        }
        var progress = Math.Min(1d, (Environment.TickCount64 - started) / (double)Duration);
        var remaining = 1 - progress;
        Apply(scroll, destination + (start - destination) * remaining * remaining);
        if (progress >= 1) Stop();
    }

    private void Apply(ScrollableControl scroll, double position)
    {
        var offset = scroll.AutoScrollPosition;
        var next = (int)Math.Round(position);
        if (next != -offset.Y) scroll.AutoScrollPosition = new Point(-offset.X, next);
        lastApplied = -scroll.AutoScrollPosition.Y;
    }

    private void Stop()
    {
        timer.Stop();
        panel = null;
    }

    public void Dispose() => timer.Dispose();

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(Point point);

    [DllImport("user32.dll")]
    private static extern bool SystemParametersInfo(uint action, uint parameter, out int value, uint flags);
}
