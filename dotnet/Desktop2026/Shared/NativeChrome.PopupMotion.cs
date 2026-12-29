using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal static partial class NativeChrome
{
    private const int DtmGetMonthCal = 0x1008;

    private static void BindPopupMotion(ComboBox combo)
    {
        var motion = new NativePopupMotion(combo);
        combo.DropDown += (_, _) => motion.Open(() => PopupHandle(combo));
        combo.DropDownClosed += (_, _) => motion.Close();
    }

    private static void BindPopupMotion(DateTimePicker picker)
    {
        var motion = new NativePopupMotion(picker);
        picker.DropDown += (_, _) => { DarkenCalendar(picker); motion.Open(() => PopupHandle(picker)); };
        picker.CloseUp += (_, _) => motion.Close();
    }

    // The month calendar takes colours only without the Windows look, and it is larger then.
    private static void DarkenCalendar(DateTimePicker picker)
    {
        if (!Theme.IsDark) return;
        var calendar = PopupMessage(picker.Handle, DtmGetMonthCal, IntPtr.Zero, IntPtr.Zero);
        if (calendar == IntPtr.Zero) return;
        const int setColor = 0x100A, neededSize = 0x1009;
        const uint keepPlace = 0x0016; // no move, z-order or activation
        _ = SetWindowTheme(calendar, "", "");
        void Colour(int part, Color color) => PopupMessage(calendar, setColor, part, ColorTranslator.ToWin32(color));
        Colour(0, DesktopTheme.Surface);
        Colour(1, DesktopTheme.Text);
        // Windows writes the names of the days in the colour behind the title.
        Colour(2, Color.FromArgb(0x8F, 0x79, 0xE6));
        Colour(3, Color.White);
        Colour(4, DesktopTheme.Surface);
        Colour(5, DesktopTheme.DisabledText);
        if (NeededSize(calendar, neededSize, IntPtr.Zero, out var needed) == IntPtr.Zero) return;
        var popup = GetAncestor(calendar, 1);
        if (popup == IntPtr.Zero || !PopupRectangle(popup, out var frame) || !PopupRectangle(calendar, out var inner)) return;
        int width = needed.Right - needed.Left, height = needed.Bottom - needed.Top;
        SetWindowPos(popup, IntPtr.Zero, 0, 0, width + (frame.Right - frame.Left) - (inner.Right - inner.Left),
            height + (frame.Bottom - frame.Top) - (inner.Bottom - inner.Top), keepPlace);
        SetWindowPos(calendar, IntPtr.Zero, 0, 0, width, height, keepPlace);
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr NeededSize(IntPtr window, int message, IntPtr wParam, out RECT size);

    private static IntPtr PopupHandle(Control owner)
    {
        IntPtr content;
        if (owner is DateTimePicker)
        {
            content = PopupMessage(owner.Handle, DtmGetMonthCal, IntPtr.Zero, IntPtr.Zero);
        }
        else if (owner is ComboBox { DroppedDown: true })
        {
            var info = new COMBOBOXINFO { cbSize = Marshal.SizeOf<COMBOBOXINFO>() };
            content = GetComboBoxInfo(owner.Handle, ref info) ? info.hwndList : IntPtr.Zero;
        }
        else return IntPtr.Zero;
        if (content == IntPtr.Zero) return IntPtr.Zero;

        // The month calendar is a child of the native dropdown frame. Layering or moving
        // that child alone can leave the visible frame blank or move its contents outside it.
        var popup = GetAncestor(content, 2); // GA_ROOT excludes the owning top-level window.
        return popup != GetAncestor(owner.Handle, 2) ? popup : IntPtr.Zero;
    }

    internal static (Rectangle Bounds, byte Alpha)? SnapshotPopup(Control owner)
    {
        var popup = PopupHandle(owner);
        if (popup == IntPtr.Zero || !PopupIsVisible(popup) || !PopupRectangle(popup, out var bounds)) return null;
        return (Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom),
            GetLayeredWindowAttributes(popup, out _, out var alpha, out _) ? alpha : byte.MaxValue);
    }

    private sealed class NativePopupMotion : IDisposable
    {
        private const int ExtendedStyle = -20;
        private const int Layered = 0x80000;
        private const uint NoSizeOrZOrderOrActivate = 0x0015;
        private const uint UseAlpha = 2;
        private readonly Control owner;
        private MotionClock? motion;
        private IntPtr window;
        private Point target;
        private int slide;
        private int generation;

        internal NativePopupMotion(Control owner)
        {
            this.owner = owner;
            owner.HandleDestroyed += (_, _) => Close();
            owner.Disposed += (_, _) => Dispose();
        }

        internal void Open(Func<IntPtr> handle)
        {
            if (!MotionClock.Allowed || !owner.IsHandleCreated) return;
            var opened = ++generation;
            owner.BeginInvoke(() =>
            {
                // Native controls finish positioning their popup after the managed DropDown event.
                if (opened != generation || owner.IsDisposed || !MotionClock.IsOwnerActive(owner)) return;
                var popup = handle();
                if (popup == IntPtr.Zero || !PopupIsVisible(popup) || !PopupRectangle(popup, out var bounds)) return;
                var style = GetWindowLong(popup, ExtendedStyle);
                if ((style & Layered) != 0) return;
                SetWindowLong(popup, ExtendedStyle, style | Layered);
                window = popup;
                target = new Point(bounds.Left, bounds.Top);
                slide = Math.Clamp(target.Y - Screen.FromPoint(target).WorkingArea.Top, 0, DesktopTheme.Px(owner, 4));
                motion ??= new MotionClock(Draw, animateTabs: true, owner: owner, sampleInCapture: true);
                motion.Start(MotionClock.Short);
                Draw();
            });
        }

        private void Draw()
        {
            if (window == IntPtr.Zero) return;
            if (!PopupIsVisible(window))
            {
                Close();
                return;
            }
            var progress = motion?.At(MotionClock.Short, 0, MotionClock.Out) ?? 1;
            if (progress >= 1 || !SetLayeredWindowAttributes(window, 0, (byte)Math.Round(153 + 102 * progress), UseAlpha))
            {
                Close();
                return;
            }
            SetWindowPos(window, IntPtr.Zero, target.X, target.Y - (int)Math.Round(slide * (1 - progress)),
                0, 0, NoSizeOrZOrderOrActivate);
        }

        internal void Close()
        {
            generation++;
            if (window == IntPtr.Zero) return;
            if (PopupIsVisible(window))
                SetWindowPos(window, IntPtr.Zero, target.X, target.Y, 0, 0, NoSizeOrZOrderOrActivate);
            SetWindowLong(window, ExtendedStyle, GetWindowLong(window, ExtendedStyle) & ~Layered);
            window = IntPtr.Zero;
        }

        public void Dispose()
        {
            Close();
            motion?.Dispose();
        }
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr PopupMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr window, uint flags);

    [DllImport("user32.dll", EntryPoint = "IsWindowVisible")]
    private static extern bool PopupIsVisible(IntPtr window);

    [DllImport("user32.dll", EntryPoint = "GetWindowRect")]
    private static extern bool PopupRectangle(IntPtr window, out RECT rect);

    [DllImport("user32.dll")]
    private static extern bool SetLayeredWindowAttributes(IntPtr window, uint key, byte alpha, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetLayeredWindowAttributes(IntPtr window, out uint key, out byte alpha, out uint flags);
}
