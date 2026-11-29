using System.Runtime.InteropServices;

namespace Khcm.Desktop;

// Restyles Windows common controls that WinForms cannot owner-draw completely, without replacing them
// in each analysis window: tab strips, group boxes, numeric spin boxes and date pickers. Each painter
// subclasses the control's existing window (NativeWindow) and paints over the native chrome after
// Windows has drawn it, so input, keyboard handling and accessibility stay native. Only used when
// custom colours are on (not in high contrast). Look: design-references/khca-2026-ui-spec.md.
internal static class NativeChrome
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> Attached = new();

    internal static void Attach(Control control)
    {
        // Apply runs again when a control is re-added; subclass each control once.
        if (Attached.TryGetValue(control, out _)) return;
        Attached.Add(control, control);
        switch (control)
        {
            case TabControl tabs:
                _ = new TabStripPainter(tabs);
                break;
            case RoundedGroupBox rounded:
                rounded.BackColor = DesktopTheme.Surface;
                break;
            case GroupBox group:
                group.BackColor = DesktopTheme.Surface;
                _ = new GroupPainter(group);
                break;
            case UpDownBase spin:
                HideSpinButtons(spin);
                break;
            case DateTimePicker picker when !picker.ShowUpDown:
                _ = new DatePainter(picker);
                break;
        }
    }

    // The canvas has plain number fields. Arrow keys and the mouse wheel still step the value.
    private static void HideSpinButtons(UpDownBase spin)
    {
        void Fit(object? sender, EventArgs e)
        {
            if (spin.Controls.Count < 2) return;
            var buttons = spin.Controls[0];
            var edit = spin.Controls[1];
            if (buttons.Visible) buttons.Visible = false;
            var width = Math.Max(1, spin.ClientSize.Width - edit.Left - DesktopTheme.Px(spin, 2));
            if (edit.Width != width) edit.Width = width;
        }
        spin.Layout += (sender, _) => Fit(sender, EventArgs.Empty);
        spin.HandleCreated += Fit;
        Fit(spin, EventArgs.Empty);
    }

    private abstract class Painter : NativeWindow
    {
        protected Painter(Control owner)
        {
            owner.HandleCreated += (_, _) => { if (Handle == IntPtr.Zero) AssignHandle(owner.Handle); };
            owner.HandleDestroyed += (_, _) => { if (Handle != IntPtr.Zero) ReleaseHandle(); };
            if (owner.IsHandleCreated) AssignHandle(owner.Handle);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_PAINT) PaintOver();
        }

        protected abstract void PaintOver();
    }

    // Flat tab strip on the page background: no 3D frame, a 1px rule under the tabs and an accent bar
    // under the selected tab (drawn by DesktopTheme.PaintTab, as before).
    private sealed class TabStripPainter(TabControl tabs) : Painter(tabs)
    {
        private const int TCM_ADJUSTRECT = 0x1328;

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != TCM_ADJUSTRECT || m.WParam != IntPtr.Zero || tabs.Alignment != TabAlignment.Top) return;
            // Let the pages cover the native border, so only the strip is left to paint.
            var rect = Marshal.PtrToStructure<RECT>(m.LParam);
            var edge = DesktopTheme.Px(tabs, 4);
            rect.Left -= edge;
            rect.Right += edge;
            rect.Bottom += edge;
            rect.Top -= DesktopTheme.Px(tabs, 2);
            Marshal.StructureToPtr(rect, m.LParam, false);
        }

        protected override void PaintOver()
        {
            if (tabs.TabCount == 0 || tabs.Alignment != TabAlignment.Top) return;
            using var graphics = Graphics.FromHwnd(tabs.Handle);
            var strip = Math.Max(1, tabs.DisplayRectangle.Top);
            var background = tabs.Parent?.BackColor ?? DesktopTheme.Background;
            using (var fill = new SolidBrush(background))
                graphics.FillRectangle(fill, 0, 0, tabs.Width, strip);
            using (var rule = new Pen(DesktopTheme.Border))
                graphics.DrawLine(rule, 0, strip - 1, tabs.Width, strip - 1);
            for (var i = 0; i < tabs.TabCount; i++) DesktopTheme.PaintTab(graphics, tabs, i, background);
        }
    }

    // Group boxes become white cards with a 6px border and the title inside the top edge.
    private sealed class GroupPainter(GroupBox group) : Painter(group)
    {
        protected override void PaintOver()
        {
            using var graphics = Graphics.FromHwnd(group.Handle);
            var outside = group.Parent?.BackColor ?? DesktopTheme.Background;
            using (var fill = new SolidBrush(outside))
                graphics.FillRectangle(fill, group.ClientRectangle);
            var card = new Rectangle(0, 0, group.Width - 1, group.Height - 1);
            DesktopTheme.Round(graphics, card, DesktopTheme.Px(group, DesktopTheme.Radius), DesktopTheme.Surface, DesktopTheme.Border);
            if (group.Text.Length == 0) return;
            var inset = DesktopTheme.Px(group, 10);
            var title = new Rectangle(inset, DesktopTheme.Px(group, 2), Math.Max(1, group.Width - 2 * inset), group.Font.Height + 2);
            TextRenderer.DrawText(graphics, group.Text, group.Font, title, DesktopTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // Date pickers keep the native date fields (typed editing highlights them) and get a flat calendar
    // glyph in place of the drop-down button.
    private sealed class DatePainter(DateTimePicker picker) : Painter(picker)
    {
        private const int DTM_GETDATETIMEPICKERINFO = 0x100E;

        protected override void PaintOver()
        {
            var info = new DATETIMEPICKERINFO { cbSize = Marshal.SizeOf<DATETIMEPICKERINFO>() };
            SendMessage(picker.Handle, DTM_GETDATETIMEPICKERINFO, IntPtr.Zero, ref info);
            var button = Rectangle.FromLTRB(info.rcButton.Left, info.rcButton.Top, info.rcButton.Right, info.rcButton.Bottom);
            if (button.Width <= 2 || button.Height <= 2) return;
            using var graphics = Graphics.FromHwnd(picker.Handle);
            using (var fill = new SolidBrush(picker.Enabled ? SystemColors.Window : DesktopTheme.DisabledFill))
                graphics.FillRectangle(fill, button);
            var size = Math.Min(DesktopTheme.Px(picker, 12), Math.Min(button.Width, button.Height) - 4);
            var glyph = new Rectangle(button.X + (button.Width - size) / 2, button.Y + (button.Height - size) / 2, size, size);
            var ink = picker.Enabled ? DesktopTheme.Muted : DesktopTheme.DisabledText;
            using var pen = new Pen(ink, Math.Max(1, DesktopTheme.Px(picker, 1)));
            DesktopTheme.Round(graphics, glyph, DesktopTheme.Px(picker, 2), Color.Transparent, ink, pen.Width);
            graphics.DrawLine(pen, glyph.Left, glyph.Top + size / 3, glyph.Right, glyph.Top + size / 3);
        }
    }

    private const int WM_PAINT = 0x000F;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct DATETIMEPICKERINFO
    {
        public int cbSize;
        public RECT rcCheck;
        public int stateCheck;
        public RECT rcButton;
        public int stateButton;
        public IntPtr hwndEdit, hwndUD, hwndDropDown;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, ref DATETIMEPICKERINFO info);
}
