using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal enum ThemeName { Purple, Green, Navy, Black, Dark }

// 화면 색. 코드에는 기본 테마(퍼플)의 색을 적고 Tone이 지금 테마의 색으로 바꾼다. 퍼플에서는 받은 색을 그대로
// 돌려준다. 밝은 테마 넷은 강조색 계열만 다르고, 다크는 색 하나뿐이다(사용자 결정 2026-12-29).
// 도로 노면·차선·신호 불빛처럼 뜻이 있는 색과 분석지·PDF에는 쓰지 않는다.
internal static class Theme
{
    private const string SettingKey = "appearance.theme";
    private static ThemeName current = Read();
    private static readonly object Gate = new();
    private static Dictionary<int, int> toned = [], sources = [];

    internal static event Action? Changed;
    internal static ThemeName Current => current;
    internal static bool IsDark => current == ThemeName.Dark && DesktopTheme.CustomColors;

    internal static readonly (ThemeName Name, string Text, Color Sample)[] Choices =
    [
        (ThemeName.Purple, "퍼플 (기본)", Rgb(0x6C47E8)), (ThemeName.Green, "그린", Rgb(0x22573F)), (ThemeName.Navy, "네이비", Rgb(0x1F3A68)),
        (ThemeName.Black, "블랙", Rgb(0x24282F)), (ThemeName.Dark, "다크", Rgb(0x7A5AF0)),
    ];

    // The light theme to return to when the dark screen is turned off.
    internal static ThemeName Light => Enum.TryParse<ThemeName>(AppSettings.Get("appearance.lightTheme"), out var name) && name != ThemeName.Dark &&
        Enum.IsDefined(name) ? name : ThemeName.Purple;

    internal static Color Window => Tone(SystemColors.Window);
    internal static Color WindowText => Tone(SystemColors.WindowText);
    internal static Color Control => Tone(SystemColors.Control);
    internal static Color GrayText => Tone(SystemColors.GrayText);
    internal static Color Alert => Tone(Color.Firebrick);

    private static ThemeName Read() =>
        Enum.TryParse<ThemeName>(AppSettings.Get(SettingKey), out var name) && Enum.IsDefined(name) ? name : ThemeName.Purple;

    private static Color Rgb(int value) => Color.FromArgb(unchecked((int)0xFF000000) | value);

    // Accent, accent text, tint and group fill of each light theme.
    private static (Color Accent, Color Ink, Color Tint, Color Group) Family => current switch
    {
        ThemeName.Green => (Rgb(0x22573F), Rgb(0x1B4633), Rgb(0xE6F0EB), Rgb(0xCBE0D5)),
        ThemeName.Navy => (Rgb(0x1F3A68), Rgb(0x1A3157), Rgb(0xE6ECF6), Rgb(0xCBD7EA)),
        _ => (Rgb(0x24282F), Rgb(0x1B1E24), Rgb(0xE9EBEE), Rgb(0xD6D9DE)),
    };

    private static readonly Dictionary<int, int> DarkColors = new()
    {
        // Surfaces, lines and text
        [0xFFFFFF] = 0x2F3136, [0xF4F5F7] = 0x26282C, [0xF9FAFB] = 0x34373D, [0xEEF0F3] = 0x393C42, [0xF0F0F0] = 0x2A2C31, [0xF5F5F5] = 0x2A2C31, [0xE3E3E3] = 0x43474D,
        [0xD5D9E0] = 0x44484F, [0xC5CBD4] = 0x5A6069, [0xE1E5EB] = 0x3F434A, [0xBEC5D1] = 0x5F6670, [0xA0A0A0] = 0x6B717A, [0xE9EBEF] = 0x3D4147,
        [0x1B2430] = 0xE8EAED, [0x000000] = 0xF1F3F4, [0x5B6675] = 0xAAB1BB, [0x6F7885] = 0x8B929C, [0x6D6D6D] = 0x8A919B, [0x667080] = 0x9BA3AE,
        [0x9AA3AF] = 0x6E7681, [0xB22222] = 0xF28B82, [0xC22B36] = 0xF08A90,
        // Accent
        [0x6C47E8] = 0x7A5AF0, [0x4B2FB8] = 0xC9B9FF, [0x38218F] = 0xDCD1FF, [0xEFEAFD] = 0x3E385A, [0xF3EFFD] = 0x3B3850, [0xD8CDFA] = 0x4B4372,
        [0xF3F0FD] = 0x3C3B48, [0xF8F7FD] = 0x36353F, [0xF9F8FF] = 0x34343C, [0x8C74E0] = 0x8F79E6,
        // Required and warning cells
        [0xFFF1DC] = 0x4C3D26, [0xE0A04A] = 0xB98536, [0xFFFBF4] = 0x3B362D,
        // Grades
        [0xDCEFE6] = 0x2C5A49, [0xE8F0D4] = 0x465830, [0xF6EBC2] = 0x5F5528, [0xF9DDBD] = 0x6D4C2B, [0xF5C9BE] = 0x6F3E36, [0xE9B5BE] = 0x6E3349,
        // The land under a road drawing stays lighter than the road.
        [0xF0F6F8] = 0x46505A, [0xF1F7F9] = 0x46505A, [0xF2F7FA] = 0x46505A, [0xE9EFEB] = 0x47524F, [0xCCDBE2] = 0x5B666F, [0xCADBE3] = 0x5B666F,
        [0xCBD8E2] = 0x5B666F, [0xD3DEE8] = 0x5A6671, [0xF7FAFA] = 0x34383D,
    };

    // The colour of the current theme for a colour of the default theme.
    internal static Color Tone(Color color)
    {
        if (current == ThemeName.Purple || !DesktopTheme.CustomColors || color.A == 0) return color;
        var key = color.ToArgb() & 0xFFFFFF;
        lock (Gate)
        {
            if (!toned.TryGetValue(key, out var value))
            {
                value = (current == ThemeName.Dark ? Darken(key) : Recolour(key)).ToArgb() & 0xFFFFFF;
                // Every colour keeps its own result, so a control can be taken back to the default colour (Recolor).
                // Neighbours in blue are not seen as different. When all of them are taken the colour is shared.
                for (var step = 1; step <= 24 && sources.ContainsKey(value); step++)
                {
                    var blue = (value & 0xFF) + (step % 2 == 0 ? -step : step);
                    if (blue is >= 0 and <= 0xFF) value = value & 0xFFFF00 | blue;
                }
                toned[key] = value;
                sources.TryAdd(value, key);
            }
            return Color.FromArgb(color.A, Rgb(value));
        }
    }

    private static Color Recolour(int key)
    {
        var (accent, ink, tint, group) = Family;
        return key switch
        {
            0x6C47E8 => accent, 0x4B2FB8 => ink, 0x38218F => ink, 0xEFEAFD => tint, 0xF3EFFD => tint, 0xD8CDFA => group,
            0xF3F0FD => DesktopTheme.Blend(Color.White, tint, .7), 0xF8F7FD => DesktopTheme.Blend(Color.White, tint, .4),
            0xF9F8FF => DesktopTheme.Blend(Color.White, tint, .3), 0x8C74E0 => DesktopTheme.Blend(accent, Color.White, .4),
            _ => Rgb(key),
        };
    }

    private static Color Darken(int key)
    {
        if (DarkColors.TryGetValue(key, out var known)) return Rgb(known);
        var color = Rgb(key);
        float hue = color.GetHue(), saturation = color.GetSaturation(), light = color.GetBrightness();
        // Pastel fills become deep fills and dark inks become light inks. Colours in between are strong signals and stay.
        if (light >= .75f) return FromHsl(hue, saturation * .42f, .20f + (1 - light) * .9f);
        if (light <= .46f) return FromHsl(hue, saturation * .75f, Math.Clamp(1 - light * .75f, .74f, .92f));
        return color;
    }

    private static Color FromHsl(float hue, float saturation, float light)
    {
        float c = (1 - Math.Abs(2 * light - 1)) * saturation, x = c * (1 - Math.Abs(hue / 60 % 2 - 1)), m = light - c / 2;
        var (r, g, b) = ((int)(hue / 60) % 6) switch { 0 => (c, x, 0f), 1 => (x, c, 0f), 2 => (0f, c, x), 3 => (0f, x, c), 4 => (x, 0f, c), _ => (c, 0f, x) };
        int Channel(float value) => Math.Clamp((int)Math.Round((value + m) * 255), 0, 255);
        return Color.FromArgb(Channel(r), Channel(g), Channel(b));
    }

    internal static void Select(ThemeName name, IEnumerable<Control> roots)
    {
        if (current == name) return;
        var before = sources;
        var wasPurple = current == ThemeName.Purple;
        AppSettings.Set(SettingKey, name.ToString());
        if (name != ThemeName.Dark) AppSettings.Set("appearance.lightTheme", name.ToString());
        lock (Gate)
        {
            current = name;
            toned = [];
            sources = [];
        }
        if (!DesktopTheme.CustomColors) return;
        Color Move(Color color, bool ink)
        {
            if (color.IsEmpty || color.A < 255) return color;
            var key = color.ToArgb() & 0xFFFFFF;
            var source = wasPurple ? key : before.TryGetValue(key, out var found) ? found : key;
            // White text stands on the accent colour or on a road, in every theme.
            return ink && source == 0xFFFFFF ? Color.White : Tone(wasPurple || source == key ? color : Rgb(source));
        }
        // Read every colour first and write afterwards. Some controls pass a new colour on to their neighbours,
        // which must not be taken for a colour of the old theme.
        var seen = new HashSet<Control>();
        changes = [];
        foreach (var root in roots) Recolor(root, Move, seen);
        foreach (var change in changes) change();
        changes = [];
        Changed?.Invoke();
        foreach (var root in roots) root.Invalidate(invalidateChildren: true);
    }

    private static void Recolor(Control control, Func<Color, bool, Color> move, HashSet<Control> seen)
    {
        if (control.IsDisposed || !seen.Add(control)) return;
        // Text boxes and lists have a system colour of their own; other controls inherit until a colour is set.
        var own = control is TextBoxBase or ListControl or UpDownBase or TreeView or Form { Parent: null };
        var inherited = control.Parent;
        if (own || inherited is not null && control.BackColor.ToArgb() != inherited.BackColor.ToArgb() || Explicit(control, nameof(System.Windows.Forms.Control.BackColor)))
            Set(control.BackColor, move(control.BackColor, false), value => control.BackColor = value);
        if (own || inherited is not null && control.ForeColor.ToArgb() != inherited.ForeColor.ToArgb() || Explicit(control, nameof(System.Windows.Forms.Control.ForeColor)))
            Set(control.ForeColor, move(control.ForeColor, true), value => control.ForeColor = value);
        // A page can hold a drawing or a card that is out of the window at the moment.
        if (control is Form or UserControl)
            foreach (var field in control.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
                if (typeof(System.Windows.Forms.Control).IsAssignableFrom(field.FieldType) && field.GetValue(control) is System.Windows.Forms.Control { IsDisposed: false, Parent: null } kept)
                    Recolor(kept, move, seen);
        if (control is IThemeParts parts)
        {
            changes.Add(parts.ThemeChanged);
            foreach (var part in parts.ThemeParts) Recolor(part, move, seen);
        }
        switch (control)
        {
            case DataGridView grid: Recolor(grid, move); break;
            case ToolStrip strip: Recolor(strip.Items, move); break;
            case Form form: changes.Add(() => DesktopTheme.PaintTitleBar(form)); break;
            case ButtonBase { Image: { } image } button when Glyphs.Repaint(image, move) is { } repainted: changes.Add(() => button.Image = repainted); break;
        }
        changes.Add(() => ApplyScrollBars(control));
        if (control is ButtonBase { FlatStyle: FlatStyle.Flat, FlatAppearance: var flat })
        {
            Set(flat.MouseOverBackColor, move(flat.MouseOverBackColor, false), value => flat.MouseOverBackColor = value);
            Set(flat.MouseDownBackColor, move(flat.MouseDownBackColor, false), value => flat.MouseDownBackColor = value);
            Set(flat.CheckedBackColor, move(flat.CheckedBackColor, false), value => flat.CheckedBackColor = value);
            Set(flat.BorderColor, move(flat.BorderColor, false), value => flat.BorderColor = value);
        }
        if (control.ContextMenuStrip is { } menu) Recolor(menu, move, seen);
        foreach (Control child in control.Controls.Cast<Control>().ToArray()) Recolor(child, move, seen);
    }

    private static List<Action> changes = [];

    private static bool Explicit(Control control, string property) =>
        System.ComponentModel.TypeDescriptor.GetProperties(control)[property]?.ShouldSerializeValue(control) == true;

    private static void Set(Color from, Color to, Action<Color> assign)
    {
        if (from != to) changes.Add(() => assign(to));
    }

    private static void Recolor(ToolStripItemCollection items, Func<Color, bool, Color> move)
    {
        foreach (ToolStripItem item in items)
        {
            if (item.ForeColor.ToArgb() != item.Owner?.ForeColor.ToArgb()) Set(item.ForeColor, move(item.ForeColor, true), value => item.ForeColor = value);
            if (item.Image is { } image && Glyphs.Repaint(image, move) is { } repainted) changes.Add(() => item.Image = repainted);
            if (item is ToolStripDropDownItem { HasDropDownItems: true } menu)
            {
                Set(menu.DropDown.BackColor, move(menu.DropDown.BackColor, false), value => menu.DropDown.BackColor = value);
                Recolor(menu.DropDownItems, move);
            }
        }
    }

    private static void Recolor(DataGridView grid, Func<Color, bool, Color> move)
    {
        void Style(DataGridViewCellStyle style)
        {
            Set(style.BackColor, move(style.BackColor, false), value => style.BackColor = value);
            Set(style.ForeColor, move(style.ForeColor, true), value => style.ForeColor = value);
            Set(style.SelectionBackColor, move(style.SelectionBackColor, false), value => style.SelectionBackColor = value);
            Set(style.SelectionForeColor, move(style.SelectionForeColor, true), value => style.SelectionForeColor = value);
        }
        Set(grid.BackgroundColor, move(grid.BackgroundColor, false), value => grid.BackgroundColor = value);
        Set(grid.GridColor, move(grid.GridColor, false), value => grid.GridColor = value);
        Style(grid.DefaultCellStyle);
        Style(grid.ColumnHeadersDefaultCellStyle);
        Style(grid.RowHeadersDefaultCellStyle);
        Style(grid.RowsDefaultCellStyle);
        Style(grid.AlternatingRowsDefaultCellStyle);
        foreach (DataGridViewColumn column in grid.Columns)
        {
            if (column.HasDefaultCellStyle) Style(column.DefaultCellStyle);
            if (column.HeaderCell.HasStyle) Style(column.HeaderCell.Style);
        }
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.IsNewRow) continue;
            if (row.HasDefaultCellStyle) Style(row.DefaultCellStyle);
            foreach (DataGridViewCell cell in row.Cells)
                if (cell.HasStyle) Style(cell.Style);
        }
    }

    // A text box, list or tree starts with the white of Windows, not with a colour of its parent.
    internal static void Attach(Control control)
    {
        if (IsDark && control is TextBoxBase or ListControl or UpDownBase or TreeView)
        {
            if (control.BackColor == SystemColors.Window) control.BackColor = Window;
            if (control.ForeColor == SystemColors.WindowText) control.ForeColor = WindowText;
        }
        if (IsDark && control.BackColor == SystemColors.Control && Explicit(control, nameof(System.Windows.Forms.Control.BackColor))) control.BackColor = Control;
        ApplyScrollBars(control);
        control.HandleCreated += (_, _) => ApplyScrollBars(control);
        if (control is DataGridView table) table.Paint += (_, e) => PaintScrollCorner(table, e.Graphics);
    }

    internal static void StyleGrid(DataGridView grid)
    {
        if (!IsDark) return;
        foreach (var style in new[] { grid.DefaultCellStyle, grid.RowHeadersDefaultCellStyle })
        {
            if (style.BackColor == SystemColors.Window || style.BackColor == SystemColors.Control) style.BackColor = Tone(style.BackColor);
            if (style.ForeColor == SystemColors.WindowText || style.ForeColor == SystemColors.ControlText) style.ForeColor = Tone(style.ForeColor);
        }
    }

    // Combo boxes are drawn by NativeChrome, which has already taken the Windows look off them.
    // Windows draws the scroll bars of lists and text boxes. Without this they stay white on the dark screen.
    internal static void ApplyScrollBars(Control control)
    {
        if (control is ComboBox || control is not (TextBoxBase or ListControl or TreeView or DataGridView or ScrollableControl or ScrollBar) || !control.IsHandleCreated) return;
        try
        {
            if (IsDark && Environment.OSVersion.Version.Build >= 18362)
            {
                _ = SetPreferredAppMode(1);
                _ = SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
            }
            else if (current != ThemeName.Dark && darkApplied) _ = SetWindowTheme(control.Handle, null, null);
            darkApplied |= IsDark;
        }
        catch (Exception error) when (error is EntryPointNotFoundException or DllNotFoundException) { }
    }

    // Tips and the lists of combo boxes are windows of Windows itself. They are dressed as they appear.
    internal static void WatchPopups()
    {
        if (popupHook != IntPtr.Zero || Environment.OSVersion.Version.Build < 18362) return;
        const uint show = 0x8002;
        popupHook = SetWinEventHook(show, show, IntPtr.Zero, popupShown, (uint)Environment.ProcessId, GetCurrentThreadId(), 0);
    }

    private static IntPtr popupHook;
    private static readonly WinEvent popupShown = (_, _, window, part, _, _, _) =>
    {
        if (part != 0 || window == IntPtr.Zero || !IsDark && !darkApplied) return;
        var kind = new System.Text.StringBuilder(64);
        if (GetClassName(window, kind, kind.Capacity) == 0) return;
        var name = kind.ToString();
        if (name == "ComboLBox" || name.Contains("tooltips_class32", StringComparison.OrdinalIgnoreCase))
            _ = SetWindowTheme(window, IsDark ? "DarkMode_Explorer" : null, null);
    };

    private delegate void WinEvent(IntPtr hook, uint type, IntPtr window, int part, int child, uint thread, uint time);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, WinEvent handler, uint process, uint thread, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, System.Text.StringBuilder name, int capacity);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    // Windows leaves the square between the two scroll bars of a table in the light colour.
    private static void PaintScrollCorner(DataGridView table, Graphics graphics)
    {
        if (!IsDark || table.Controls.OfType<VScrollBar>().FirstOrDefault(bar => bar.Visible) is not { } down ||
            table.Controls.OfType<HScrollBar>().FirstOrDefault(bar => bar.Visible) is not { } across) return;
        using var fill = new SolidBrush(DesktopTheme.Background);
        graphics.FillRectangle(fill, down.Left, across.Top, down.Width, across.Height);
    }

    private static bool darkApplied;

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr window, string? application, string? list);

    // Available by number only (Windows 10 1903 and later). 1 allows dark scroll bars.
    [DllImport("uxtheme.dll", EntryPoint = "#135")]
    private static extern int SetPreferredAppMode(int mode);
}

// A control that keeps parts outside its Controls, or a picture drawn with the old colours.
internal interface IThemeParts
{
    IEnumerable<Control> ThemeParts => [];
    void ThemeChanged() { }
}
