using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal static class DesktopTheme
{
    internal const int Space4 = 4, Space8 = 8, Space16 = 16, Space24 = 24, Space32 = 32;
    internal const int ControlHeight = Space32, TabHeight = 40, ToolbarHeight = 48;
    internal const int CardPadding = Space16;
    internal const int MenuHeight = ControlHeight, StatusHeight = ControlHeight;
    // Shapes follow the layout reference the user pointed to (design-references/khca-2026-ui-spec.md):
    // pill buttons, 10px fields, cards and list items. Widths from the KHCA boards.
    internal const int NavigationWidth = 220, SummaryWidth = 340, Radius = 10; // grid-exempt: UI-GRID-01 목록·결과 폭과 반경
    internal const int Stagger = 60;
    internal static Color Accent => Theme.Tone(Color.FromArgb(0x6C, 0x47, 0xE8));
    internal static Color AccentTint => Theme.Tone(Color.FromArgb(0xEF, 0xEA, 0xFD));
    // Thin lines and small pictograms. The accent colour itself is too dim for them on the dark screen.
    internal static Color AccentLine => Theme.IsDark ? Color.FromArgb(0xA9, 0x93, 0xFF) : Accent;
    internal static Color AccentText => Theme.Tone(Color.FromArgb(0x4B, 0x2F, 0xB8));
    internal static Color Text => Theme.Tone(Color.FromArgb(0x1B, 0x24, 0x30));
    internal static Color Muted => Theme.Tone(Color.FromArgb(0x5B, 0x66, 0x75));
    internal static Color Surface => Theme.Tone(Color.White);
    internal static Color Background => Theme.Tone(Color.FromArgb(0xF4, 0xF5, 0xF7));
    internal static Color Border => Theme.Tone(Color.FromArgb(0xD5, 0xD9, 0xE0));
    internal static Color InputBorder => Theme.Tone(Color.FromArgb(0xC5, 0xCB, 0xD4));
    internal static Color Divider => Theme.Tone(Color.FromArgb(0xE1, 0xE5, 0xEB));
    internal static Color Hover => Theme.Tone(Color.FromArgb(0xF3, 0xF0, 0xFD));
    internal static Color HeaderFill => Theme.Tone(Color.FromArgb(0xF9, 0xFA, 0xFB));
    internal static Color DisabledFill => Theme.Tone(Color.FromArgb(0xEE, 0xF0, 0xF3));
    internal static Color DisabledBorder => Divider;
    // Fill of a pressed main button: darker than the accent. In the dark theme the accent text is lighter than the accent.
    internal static Color AccentDeep => Theme.IsDark ? Color.FromArgb(0x5D, 0x40, 0xCC) : AccentText;
    internal static Color DisabledText => Theme.Tone(Color.FromArgb(0x6F, 0x78, 0x85));
    internal static bool CustomColors => !SystemInformation.HighContrast;
    internal static void FocusRing(Graphics graphics, Control owner, Rectangle bounds, Color? ink = null)
    {
        var inset = Px(owner, 2); // grid-exempt: 선·글리프 내부 및 그림자
        bounds.Inflate(-inset, -inset);
        if (bounds.Width <= 1 || bounds.Height <= 1) return;
        if (!CustomColors) ControlPaint.DrawFocusRectangle(graphics, bounds);
        else Round(graphics, bounds, Px(owner, Radius), Color.Transparent, ink ?? Accent, Px(owner, 2)); // grid-exempt: 선·글리프 내부 및 그림자
    }

    internal static int Px(Control control, int pixels) => control.LogicalToDeviceUnits(pixels);

    internal static Color? GradeColor(string? grade) => grade switch
    {
        "A" => Theme.Tone(Color.FromArgb(0xDC, 0xEF, 0xE6)), "B" => Theme.Tone(Color.FromArgb(0xE8, 0xF0, 0xD4)),
        "C" => Theme.Tone(Color.FromArgb(0xF6, 0xEB, 0xC2)), "D" => Theme.Tone(Color.FromArgb(0xF9, 0xDD, 0xBD)),
        "E" => Theme.Tone(Color.FromArgb(0xF5, 0xC9, 0xBE)), "F" or "FF" or "FFF" => Theme.Tone(Color.FromArgb(0xE9, 0xB5, 0xBE)),
        _ => null,
    };

    internal static Color Blend(Color from, Color to, double progress)
    {
        progress = Math.Clamp(progress, 0, 1);
        int Channel(int a, int b) => (int)Math.Round(a + (b - a) * progress);
        return Color.FromArgb(Channel(from.R, to.R), Channel(from.G, to.G), Channel(from.B, to.B));
    }

    internal static void Round(Graphics graphics, Rectangle bounds, int radius, Color fill, Color border, float thickness = 1)
    {
        if (bounds.Width <= thickness || bounds.Height <= thickness) return;
        var area = new RectangleF(bounds.X + thickness / 2, bounds.Y + thickness / 2,
            bounds.Width - thickness, bounds.Height - thickness);
        using var path = RoundedPath(area, radius);
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(border, thickness);
        graphics.FillPath(brush, path);
        graphics.DrawPath(pen, path);
        graphics.SmoothingMode = smoothing;
    }

    // Arrows and signs are drawn: the glyphs of the program font are small and sit off the centre of a button.
    internal static void Chevron(Graphics graphics, Control control, Rectangle box, ArrowDirection direction, Color color)
    {
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float x = box.X + box.Width / 2f, y = box.Y + box.Height / 2f, scale = control.DeviceDpi / 96f, arm = 4.5f * scale, half = arm / 2;
        using var pen = new Pen(color, 1.7f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        graphics.DrawLines(pen, direction switch
        {
            ArrowDirection.Left => [new(x + half, y - arm), new(x - half, y), new(x + half, y + arm)],
            ArrowDirection.Right => [new(x - half, y - arm), new(x + half, y), new(x - half, y + arm)],
            _ => new PointF[] { new(x - arm, y - half), new(x, y + half), new(x + arm, y - half) },
        });
        graphics.SmoothingMode = smoothing;
    }

    internal static void Sign(Graphics graphics, Control control, Rectangle box, bool plus, Color color)
    {
        // Whole pixels with the parity of the box leave the same room on every side.
        int thickness = Math.Max(1, (int)Math.Round(1.6 * control.DeviceDpi / 96));
        int Fit(int length, int room) => length + (room - length) % 2;
        int length = Px(control, 10);
        using var brush = new SolidBrush(color);
        int width = Fit(length, box.Width), height = Fit(thickness, box.Height);
        graphics.FillRectangle(brush, box.X + (box.Width - width) / 2, box.Y + (box.Height - height) / 2, width, height);
        if (!plus) return;
        width = Fit(thickness, box.Width);
        height = Fit(length, box.Height);
        graphics.FillRectangle(brush, box.X + (box.Width - width) / 2, box.Y + (box.Height - height) / 2, width, height);
    }

    internal static void DrawShadow(Graphics graphics, Rectangle bounds, int radius, int blur,
        int offsetY, Color color, int opacity)
    {
        if (!CustomColors || bounds.Width < 2 || bounds.Height < 2 || blur < 1 || opacity <= 0) return;

        // Four translucent shells approximate a soft edge without allocating a bitmap on repaint.
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        bounds.Offset(0, offsetY);
        for (var layer = 4; layer > 0; layer--)
        {
            var spread = blur * layer / 4f;
            using var path = RoundedPath(RectangleF.Inflate(bounds, spread, spread), radius + spread);
            using var brush = new SolidBrush(Color.FromArgb(Math.Max(1, opacity / (layer * (layer + 1))), color));
            graphics.FillPath(brush, path);
        }
        graphics.SmoothingMode = smoothing;
    }

    internal static GraphicsPath RoundedPath(RectangleF area, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(area.Width, area.Height));
        var path = new GraphicsPath();
        path.AddArc(area.Left, area.Top, d, d, 180, 90);
        path.AddArc(area.Right - d, area.Top, d, d, 270, 90);
        path.AddArc(area.Right - d, area.Bottom - d, d, d, 0, 90);
        path.AddArc(area.Left, area.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // Analysis headings are 18px (13.5pt) bold in the canvas; the start page title is 16px (12pt).
    // Pill button for in-page commands (RoundedButton): white with a grey outline, lavender on hover,
    // accent outline on hover or keyboard focus, grey when disabled.
    internal static void PaintButton(RoundedButton button, PaintEventArgs e, bool hovered, bool pressed)
    {
        e.Graphics.Clear(button.Parent?.BackColor ?? Background);
        var enabled = button.Enabled;
        var main = button is AccentButton;
        var bounds = PaintPill(e.Graphics, button, main, hovered, pressed);
        if (enabled && button.Focused && button.ShowKeyboardCues())
            FocusRing(e.Graphics, button, bounds, main ? Color.White : null);
        if (button.Image is { } image && button.Text.Length == 0)
        {
            var size = Px(button, 17); // grid-exempt: 선·글리프 내부 및 그림자
            var imageBounds = new Rectangle((bounds.Width - size) / 2, (bounds.Height - size) / 2, size, size);
            if (button.ImageRotation == 0) e.Graphics.DrawImage(image, imageBounds);
            else
            {
                var state = e.Graphics.Save();
                e.Graphics.TranslateTransform(imageBounds.X + size / 2f, imageBounds.Y + size / 2f);
                e.Graphics.RotateTransform(button.ImageRotation);
                e.Graphics.DrawImage(image, -size / 2f, -size / 2f, size, size);
                e.Graphics.Restore(state);
            }
        }
        if (button.Text.Length == 0) return;
        if (button.Text is "+" or "-" or "−")
        {
            Sign(e.Graphics, button, bounds, button.Text == "+", !enabled ? DisabledText : main ? Color.White : Text);
            return;
        }
        var text = Rectangle.FromLTRB(button.Padding.Left + bounds.Height / 4, button.Padding.Top,
            button.Width - button.Padding.Right - bounds.Height / 4, button.Height - button.Padding.Bottom);
        var horizontal = button.TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
        CenteredText.Draw(e.Graphics, button.Text, button.Font, text, !enabled ? DisabledText : main ? Color.White : Text,
            // No automatic wrapping ("결과 CSV 내보내기" broke into two lines); explicit line breaks still apply.
            TextFormatFlags.VerticalCenter | horizontal |
            (button.ShowKeyboardCues() ? 0 : TextFormatFlags.HidePrefix));
    }

    // Fill and border of a pill button. Returns its bounds, which are smaller while it is held down.
    private static Rectangle PaintPill(Graphics graphics, Control button, bool main, bool hovered, bool pressed)
    {
        var bounds = new Rectangle(0, 0, button.Width - 1, button.Height - 1);
        var motion = PressMotion.For(button);
        if (!button.Enabled)
        {
            motion.Follow(false, false);
            Round(graphics, bounds, bounds.Height / 2, DisabledFill, DisabledBorder);
            return bounds;
        }
        motion.Follow(hovered, pressed);
        bounds = motion.Fit(bounds);
        var focused = button.Focused && button.ShowKeyboardCues();
        if (main)
        {
            var over = Blend(Accent, AccentDeep, .45);
            motion.Paint(graphics, bounds, Accent, over, AccentDeep, focused ? AccentText : Accent, focused ? AccentText : over);
        }
        else motion.Paint(graphics, bounds, Surface, Hover, AccentTint, focused ? Accent : InputBorder, Accent);
        return bounds;
    }

    private const int GroupTopSpace = 8;
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<RoundedButton, RoundedButton> Widened = new();
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GroupBox, GroupBox> Spaced = new();

    // Group box as a white card with a 10px border and the title inside the top edge.
    internal static int GroupTitleTop(GroupBox group)
    {
        var contentTop = group is RoundedGroupBox rounded ? rounded.TitleContentTop : group.DisplayRectangle.Top;
        return Math.Max(0, Math.Min(Px(group, 2) + Px(group, GroupTopSpace), contentTop - group.Font.Height - 2 - Px(group, 1))); // grid-exempt: 선·글리프 내부 및 그림자
    }

    internal static void PaintGroup(GroupBox group, Graphics graphics)
    {
        using (var fill = new SolidBrush(group.Parent?.BackColor ?? Background))
            graphics.FillRectangle(fill, group.ClientRectangle);
        // The card stays inside the group box, so its light shadow takes the bottom few pixels.
        var card = new Rectangle(1, 0, group.Width - 3, group.Height - 1 - Px(group, 3)); // grid-exempt: 선·글리프 내부 및 그림자
        // The opaque card covers the centre of all four shadow layers.
        var state = graphics.Save();
        var inner = Rectangle.Inflate(card, -Px(group, Radius), -Px(group, Radius));
        if (inner.Width > 0 && inner.Height > 0) graphics.ExcludeClip(inner);
        DrawShadow(graphics, card, Px(group, Radius), Px(group, 3), Px(group, 1), Text, 22); // grid-exempt: 선·글리프 내부 및 그림자
        graphics.Restore(state);
        var enabled = group.Enabled && group is not RoundedGroupBox { Dimmed: true };
        Round(graphics, card, Px(group, Radius), enabled ? Surface : DisabledFill, Border);
        if (group.Text.Length == 0) return;
        var inset = Px(group, 16);
        // Room above the title inside the card (user request 2026-11-30); GroupTopSpace moves the content down as much.
        // The title always ends above the content (DisplayRectangle), so a table docked at the top never covers it
        // (user request 2026-11-30), also where the group has not had its extra top space yet.
        var titleHeight = group.Font.Height + 2;
        var top = GroupTitleTop(group);
        var title = new Rectangle(inset, top, Math.Max(1, group.Width - 2 * inset), titleHeight);
        CenteredText.Draw(graphics, group.Text, group.Font, title, enabled ? AccentText : DisabledText,
            TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    internal static void StyleTitle(Label label, float points = 13.5f)
    {
        var font = new Font(label.Font.FontFamily, points, FontStyle.Bold);
        label.Font = font;
        label.Padding = new Padding(16, 8, 8, 4);
        if (CustomColors) label.ForeColor = AccentText;
        label.Disposed += (_, _) => font.Dispose();
    }

    internal static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }

    // Field grids without column widths size each column to its widest editor and overflow narrow windows.
    // Equal percentage columns let the editors shrink and grow with the window instead. Layout, so it also
    // runs in high contrast.
    internal static void StretchFieldGrids(Control root)
    {
        if (root is TableLayoutPanel table && table.ColumnStyles.Count == 0)
        {
            // A single auto-sized column takes the widest child's preferred width, so a stack of group boxes
            // grew past the tab page and cut off its right-hand fields. A full-width column fits the page.
            if (table.ColumnCount == 1 && table.Dock is DockStyle.Top or DockStyle.Fill)
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            else if (table.ColumnCount > 1 && table.Controls.OfType<ReferenceField>().Any())
                for (var column = 0; column < table.ColumnCount; column++)
                    table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / table.ColumnCount));
        }
        foreach (Control child in root.Controls) StretchFieldGrids(child);
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> Styled = new();

    internal const int TabInset = 4;

    internal static void Apply(Control root)
    {
        // Wrapping a scroll host reparents the entire subtree. Don't bind its events twice.
        if (!CustomColors || Styled.TryGetValue(root, out _)) return;
        Styled.Add(root, root);
        if (root is TabPage page && page.Parent is TabControl tabs && tabs.SelectedTab != page)
        {
            void OnSelected(object? sender, EventArgs e)
            {
                if (!page.Visible && tabs.SelectedTab != page) return;
                page.VisibleChanged -= OnSelected;
                tabs.SelectedIndexChanged -= OnSelected;
                ApplyNow(page);
            }
            page.VisibleChanged += OnSelected;
            if (tabs.FindForm() is ITableDocument) tabs.SelectedIndexChanged += OnSelected;
            return;
        }
        ApplyNow(root);
    }

    private static void ApplyNow(Control root)
    {
        root.SuspendLayout();
        try { StyleTree(root); }
        finally { root.ResumeLayout(true); }
    }

    private static void StyleTree(Control root)
    {
        switch (root)
        {
            case TabControl tabs:
                tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
                tabs.SizeMode = TabSizeMode.Normal;
                void SizeTabs()
                {
                    tabs.ItemSize = new Size(0, Px(tabs, TabHeight));
                    tabs.Padding = new Point(Px(tabs, 16), 0);
                }
                SizeTabs();
                tabs.VisibleChanged += (_, _) => { if (tabs.Visible && tabs.ItemSize.Height != Px(tabs, TabHeight)) SizeTabs(); };
                tabs.DpiChangedAfterParent += (_, _) => SizeTabs();
                tabs.GotFocus += Invalidate;
                tabs.LostFocus += Invalidate;
                break;
            case TabPage page:
                page.BackColor = Background;
                page.ForeColor = Text;
                page.UseVisualStyleBackColor = false;
                ContentAppearance.BindTabPage(page);
                break;
            case DataGridView grid:
                grid.EnableHeadersVisualStyles = false;
                // The 3D frame reads as a thick black box on the light page; the white table edge is enough.
                grid.BorderStyle = BorderStyle.None;
                // Result tables use row rules only, like the canvas; input tables keep their cell grid for editing.
                if (grid.ReadOnly) grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
                grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
                grid.BackgroundColor = Surface;
                Theme.StyleGrid(grid);
                grid.GridColor = Divider;
                grid.ForeColor = Text;
                grid.ColumnHeadersDefaultCellStyle.BackColor = HeaderFill;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
                grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = AccentTint;
                grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = AccentText;
                grid.DefaultCellStyle.SelectionBackColor = AccentTint;
                grid.DefaultCellStyle.SelectionForeColor = AccentText;
                grid.CellFormatting += FormatGrade;
                // Table look (user request 2026-11-29): taller rows, centred values, headers that break before
                // their unit, flat row numbers, drop-down cells without the boxed Windows button.
                FitDataRows(grid);
                grid.HandleCreated += (_, _) => FitDataRows(grid);
                grid.VisibleChanged += (_, _) => { if (grid.Visible && !WorkspaceWindow.Restoring(grid)) FitDataRows(grid); };
                if (grid.ReadOnly)
                {
                    grid.VisibleChanged += (_, _) => { if (!WorkspaceWindow.Restoring(grid)) FitNumbers(grid); };
                    grid.RowsAdded += (_, _) => QueueNumberFit(grid);
                    grid.CellValueChanged += (_, _) => QueueNumberFit(grid);
                }
                grid.DpiChangedAfterParent += (_, _) =>
                {
                    FitDataRows(grid);
                    QueueNumberFit(grid);
                    FitHeaderHeight(grid);
                };
                foreach (DataGridViewColumn column in grid.Columns) StyleColumn(grid, column);
                grid.ColumnAdded += (_, e) => StyleColumn(grid, e.Column);
                grid.EditingControlShowing += (_, e) =>
                {
                    if (e.Control is ComboBox) NativeChrome.Attach(e.Control);
                };
                // Headers always put their unit on a second line (SplitHeader), which automatic sizing does not see:
                // the header height follows the painted text instead.
                if (grid.ColumnHeadersHeightSizeMode == DataGridViewColumnHeadersHeightSizeMode.AutoSize)
                    grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
                // Fill columns resize inside layout, where the header height cannot change: do it afterwards.
                grid.ColumnWidthChanged += (_, _) => { if (grid.IsHandleCreated) grid.BeginInvoke(() => FitHeaderHeight(grid)); };
                grid.SizeChanged += (_, _) => { if (grid.IsHandleCreated) grid.BeginInvoke(() => FitHeaderHeight(grid)); };
                if (grid is not TableGrid) grid.CellPainting += PaintGridCell;
                grid.CurrentCellChanged += (_, _) =>
                {
                    // Repaint the row numbers so the current-row mark follows the selection.
                    if (grid.RowHeadersVisible) grid.Invalidate(new Rectangle(0, 0, grid.RowHeadersWidth, grid.Height));
                };
                FitHeaderHeight(grid);
                break;
            // Emphasis (bold text) uses the accent text colour (user request 2026-11-30). Labels already given
            // a meaning colour (warnings, grades) keep it.
            // Analysis heading under the toolbar ("신호교차로 · 2026 도로용량편람 제8장"): more room above it
            // (user request 2026-11-30).
            case Label heading when heading.Font.Bold && heading.Text.Contains("2026 도로용량편람", StringComparison.Ordinal):
                heading.ForeColor = AccentText;
                heading.Margin = Padding.Empty;
                heading.Padding = new Padding(Px(heading, 16), Px(heading, 16), Px(heading, 8), Px(heading, 8));
                break;
            case Label label when label.Font.Bold && (label.ForeColor == Text || label.ForeColor == SystemColors.ControlText ||
                label.ForeColor == Color.Black || label.ForeColor == Theme.WindowText || label.ForeColor == SystemColors.WindowText):
                label.ForeColor = AccentText;
                break;
            case StatusStrip status:
                status.BackColor = Surface;
                status.ForeColor = Muted;
                if (status.Renderer is not StatusMotionRenderer) status.Renderer = new StatusMotionRenderer(status);
                break;
            case Form form:
                form.BackColor = Background;
                form.ForeColor = Text;
                TitleBar(form);
                break;
            // An auto-sized pill button is measured without the rounded ends; widen it so its text fits on one line.
            case RoundedButton pill when pill.AutoSize && !Widened.TryGetValue(pill, out _):
                Widened.Add(pill, pill);
                pill.Padding = new Padding(pill.Padding.Left + Px(pill, 8), pill.Padding.Top, pill.Padding.Right + Px(pill, 8), pill.Padding.Bottom);
                break;
            // Plain Windows buttons, check boxes and option buttons get the program look (user request 2026-11-30).
            case Button plain when plain is not RoundedButton:
                StylePlainButton(plain);
                break;
            case CheckBox check when check is not (ToggleSwitch or FacilityCheckBox) && check.Appearance == Appearance.Normal:
                StyleCheck(check, round: false);
                break;
            case RadioButton option when option.Appearance == Appearance.Normal:
                StyleCheck(option, round: true);
                break;
            case GroupBox group:
                group.ForeColor = Muted;
                if (!Spaced.TryGetValue(group, out _))
                {
                    Spaced.Add(group, group);
                    var padding = group.Padding;
                    var titleSpace = group.Text.Length == 0 ? 0 : Px(group, GroupTopSpace);
                    var cornerSpace = Px(group, Radius / 2 + 4);
                    group.Padding = new Padding(padding.Left, padding.Top + titleSpace, padding.Right, padding.Bottom + cornerSpace);
                }
                break;

        }

        if (root is Button { AutoSize: true } button && button.Image == null)
        {
            void FitButton() => button.MinimumSize = new Size(button.MinimumSize.Width, Px(button, ControlHeight));
            FitButton();
            button.DpiChangedAfterParent += (_, _) => FitButton();
        }
        Theme.Attach(root);
        NativeChrome.Attach(root);
        foreach (Control child in root.Controls) Apply(child);
        // Result tables and field collections can be rebuilt when an analysis runs.
        root.ControlAdded += (_, e) => { if (e.Control is { } child) Apply(child); };
    }

    // Windows 11 draws the title bar of windows that keep one (analysis windows, editors) in the program's
    // colours: white bar, dark text, light border. Windows 10 ignores these attributes.
    internal static void TitleBar(Form form)
    {
        if (form.IsHandleCreated) PaintTitleBar(form);
        form.HandleCreated += (_, _) => PaintTitleBar(form);
    }

    internal static void PaintTitleBar(Form form)
    {
        if (!CustomColors || !form.IsHandleCreated || form.FormBorderStyle == FormBorderStyle.None || !form.TopLevel) return;
        {
            int Rgb(Color color) => color.R | color.G << 8 | color.B << 16;
            var caption = Rgb(Surface);
            var text = Rgb(Text);
            var border = Rgb(Border);
            _ = DwmSetWindowAttribute(form.Handle, 35, ref caption, sizeof(int));
            _ = DwmSetWindowAttribute(form.Handle, 36, ref text, sizeof(int));
            var dark = Theme.IsDark ? 1 : 0;
            _ = DwmSetWindowAttribute(form.Handle, 20, ref dark, sizeof(int));
            _ = DwmSetWindowAttribute(form.Handle, 34, ref border, sizeof(int));
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private sealed class PressState { internal bool Hovered, Pressed; }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, PressState> States = new();

    // A Button created as a plain Windows button: painted as the pill button (accent when it is the
    // window's accept button).
    private static void StylePlainButton(Button button)
    {
        if (States.TryGetValue(button, out _)) return;
        var state = States.GetValue(button, _ => new PressState());
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.UseVisualStyleBackColor = false;
        button.MouseEnter += (_, _) => { state.Hovered = true; button.Invalidate(); };
        button.MouseLeave += (_, _) => { state.Hovered = state.Pressed = false; button.Invalidate(); };
        button.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) { state.Pressed = true; button.Invalidate(); } };
        button.MouseUp += (_, _) => { state.Pressed = false; button.Invalidate(); };
        button.Paint += (_, e) =>
        {
            var graphics = e.Graphics;
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            graphics.Clear(button.Parent?.BackColor ?? Background);
            var main = button.FindForm()?.AcceptButton == button;
            var enabled = button.Enabled;
            var bounds = PaintPill(graphics, button, main, state.Hovered, state.Pressed);
            if (enabled && button.Focused && button.ShowKeyboardCues())
                FocusRing(graphics, button, bounds, main ? Color.White : null);
            CenteredText.Draw(graphics, button.Text, button.Font, bounds, !enabled ? DisabledText : main ? Color.White : Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                (button.ShowKeyboardCues() ? 0 : TextFormatFlags.HidePrefix));
        };
        button.Invalidate();
    }

    // Check boxes and option buttons: the Windows box or circle is painted over with a rounded box (accent
    // fill and a white tick when checked) or a ring with an accent dot.
    private static void StyleCheck(ButtonBase check, bool round)
    {
        if (States.TryGetValue(check, out _)) return;
        var state = States.GetValue(check, _ => new PressState());
        check.FlatStyle = FlatStyle.Flat;
        check.MouseEnter += (_, _) => { state.Hovered = true; check.Invalidate(); };
        check.MouseLeave += (_, _) => { state.Hovered = false; check.Invalidate(); };
        bool Checked() => check is CheckBox box ? box.CheckState != CheckState.Unchecked : ((RadioButton)check).Checked;
        void Repaint(object? sender, EventArgs e) => check.Invalidate();
        if (check is CheckBox boxControl) boxControl.CheckStateChanged += Repaint;
        else ((RadioButton)check).CheckedChanged += Repaint;
        check.Paint += (_, e) =>
        {
            var size = Px(check, round ? 14 : Space16);
            var glyph = new Rectangle(0, (check.Height - size) / 2, size, size);
            var graphics = e.Graphics;
            using (var clear = new SolidBrush(check.BackColor.A == 255 ? check.BackColor : check.Parent?.BackColor ?? Background))
                graphics.FillRectangle(clear, Rectangle.Inflate(glyph, 1, 1));
            var on = Checked();
            var focused = check.Focused && check.ShowKeyboardCues();
            if (check is CheckBox checkBox)
            {
                PaintCheckBox(graphics, check, glyph, checkBox.CheckState, state.Hovered || focused);
                return;
            }
            var box = new Rectangle(glyph.X, glyph.Y, glyph.Width - 1, glyph.Height - 1);
            var border = !check.Enabled ? DisabledBorder : on || state.Hovered || focused ? Accent : InputBorder;
            Round(graphics, box, box.Width / 2, check.Enabled ? Surface : DisabledFill, border, on ? 1.5f : 1);
            if (on)
            {
                var dot = Rectangle.Inflate(box, -Px(check, Space4), -Px(check, Space4));
                Round(graphics, dot, dot.Width / 2, check.Enabled ? Accent : DisabledText, check.Enabled ? Accent : DisabledText);
            }
        };
        check.Invalidate();
    }

    internal static void PaintCheckBox(Graphics graphics, Control owner, Rectangle glyph, CheckState state, bool highlighted)
    {
        var on = state != CheckState.Unchecked;
        var enabled = owner.Enabled;
        var box = new Rectangle(glyph.X, glyph.Y, glyph.Width - 1, glyph.Height - 1);
        var fill = !enabled ? DisabledFill : on ? Accent : Surface;
        var border = enabled && (on || highlighted) ? Accent : Muted;
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Round(graphics, box, Px(owner, Space4), fill, border);
        if (on)
        {
            using var tick = new Pen(enabled ? Color.White : DisabledText, Math.Max(1.6f, Px(owner, 2))) // grid-exempt: 선·글리프 내부 및 그림자
            {
                StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round,
            };
            var size = glyph.Width;
            if (state == CheckState.Indeterminate)
                graphics.DrawLine(tick, box.Left + size / 4, box.Top + size / 2, box.Right - size / 4, box.Top + size / 2);
            else
                graphics.DrawLines(tick, [new PointF(box.Left + size * .26f, box.Top + size * .52f),
                    new PointF(box.Left + size * .43f, box.Top + size * .68f), new PointF(box.Left + size * .74f, box.Top + size * .33f)]);
        }
        graphics.SmoothingMode = smoothing;
    }

    // WM_QUERYUISTATE: focus rectangles are hidden until the user presses a key in the window.
    internal static bool ShowKeyboardCues(this Control control) =>
        control.IsHandleCreated && ((int)SendMessage(control.Handle, 0x0129, IntPtr.Zero, IntPtr.Zero) & 0x1) == 0;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    private static void Invalidate(object? sender, EventArgs e) => ((Control)sender!).Invalidate();

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, Font> BoldFonts = new();

    internal static Font Bold(Control control) => BoldFonts.GetValue(control, owner =>
    {
        var font = new Font(owner.Font, FontStyle.Bold);
        void Reset(object? sender, EventArgs args)
        {
            owner.FontChanged -= Reset;
            owner.Disposed -= Reset;
            BoldFonts.Remove(owner);
            font.Dispose();
        }
        owner.FontChanged += Reset;
        owner.Disposed += Reset;
        return font;
    });

    private static readonly HashSet<DataGridView> PendingFits = [];

    private static void QueueNumberFit(DataGridView grid)
    {
        if (grid is TableGrid) return;
        if (!grid.Visible || !grid.IsHandleCreated || !PendingFits.Add(grid)) return;
        grid.BeginInvoke(() =>
        {
            PendingFits.Remove(grid);
            if (!grid.IsDisposed) FitNumbers(grid);
        });
    }

    internal static int NumberWidth(DataGridViewCell cell)
    {
        var value = cell.FormattedValue?.ToString() ?? "";
        if (!double.TryParse(value.Split('\n')[0], out _)) return 0;
        var style = cell.InheritedStyle;
        return value.Split('\n').Max(line => TextRenderer.MeasureText(line, style.Font).Width)
            + style.Padding.Horizontal + Px(cell.DataGridView!, 8);
    }

    private static void FitNumbers(DataGridView grid)
    {
        if (!grid.Visible || !grid.ReadOnly || grid.RowCount == 0) return;
        foreach (DataGridViewColumn column in grid.Columns)
        {
            if (!column.Visible) continue;
            var width = grid.Rows.Cast<DataGridViewRow>().Max(row => NumberWidth(row.Cells[column.Index]));
            if (width > column.MinimumWidth) column.MinimumWidth = width;
        }
        if (grid.ScrollBars == ScrollBars.Vertical) grid.ScrollBars = ScrollBars.Both;
    }

    private static void FitDataRows(DataGridView grid)
    {
        if (grid is TableGrid) return;
        var height = Math.Max(Px(grid, 32), grid.Font.Height + Px(grid, 8));
        if (grid.ReadOnly)
        {
            var padding = new Padding(Px(grid, 4), Px(grid, 4), Px(grid, 4), Px(grid, 4));
            grid.DefaultCellStyle.Padding = padding;
        }
        // A nested grid can acquire its monitor DPI only when its HWND is created.
        // Recompute from the logical size on both increase and decrease, including recycled rows.
        grid.RowTemplate.MinimumHeight = height;
        grid.RowTemplate.Height = height;
        foreach (DataGridViewRow row in grid.Rows)
        {
            var multiline = grid.ReadOnly && row.Cells.Cast<DataGridViewCell>().Any(cell =>
                cell.Value is string value && value.Contains('\n'));
            var minimum = multiline ? Math.Max(height, 2 * grid.Font.Height + Px(grid, 16)) : height;
            if (grid is PresentationGrid { MinimumResultRowHeight: { } customHeight })
                minimum = Math.Max(minimum, customHeight());
            row.MinimumHeight = minimum;
            if (grid.AutoSizeRowsMode == DataGridViewAutoSizeRowsMode.None && row.Height != minimum)
                row.Height = minimum;
        }
    }

    private static void StyleColumn(DataGridView grid, DataGridViewColumn column)
    {
        // Every cell, names in the first column included, is centred unless a column asks otherwise.
        if (column.DefaultCellStyle.Alignment == DataGridViewContentAlignment.NotSet)
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        if (grid is not TableGrid && grid is not PresentationGrid { KeepCompactColumns: true } &&
            grid.ScrollBars is ScrollBars.Both or ScrollBars.Horizontal && column.HeaderText.Length > 0)
        {
            var font = grid.ColumnHeadersDefaultCellStyle.Font ?? grid.Font;
            var widest = SplitHeader(column.HeaderText).Split('\n')
                .SelectMany(line => line.StartsWith('(') && line.EndsWith(')') ? [line] : line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                .Select(word => TextRenderer.MeasureText(word, font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width)
                .DefaultIfEmpty(0).Max();
            column.MinimumWidth = Math.Max(column.MinimumWidth, widest + Px(grid, 16));
        }
        if (column is DataGridViewComboBoxColumn combo)
        {
            combo.DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing;

            combo.FlatStyle = FlatStyle.Flat;
            var widest = combo.Items.Cast<object>().Select(item => TextRenderer.MeasureText(item?.ToString() ?? "", grid.Font).Width)
                .DefaultIfEmpty(0).Max();
            combo.DropDownWidth = Math.Max(combo.DropDownWidth, widest + Px(grid, 32));
        }
        FitHeaderHeight(grid);
    }

    private static void FitHeaderHeight(DataGridView grid)
    {
        if (grid is TableGrid) return;
        if (grid.ColumnHeadersHeightSizeMode == DataGridViewColumnHeadersHeightSizeMode.AutoSize) return;
        // Tall enough for the longest wrapped header, so narrow columns are not cut off at the bottom.
        var font = grid.ColumnHeadersDefaultCellStyle.Font ?? grid.Font;
        var text = grid.Columns.Cast<DataGridViewColumn>().Where(column => column.Visible).Select(column =>
        {
            var width = Math.Max(1, column.Width - Px(grid, 8));
            var lines = GridHeaderLines(column.HeaderText, font, width);
            if (column.ToolTipText.Length == 0 && lines.Any(line => GridHeaderWidth(line, font) > width))
                column.ToolTipText = column.HeaderText;
            return lines.Length * font.Height;
        }).DefaultIfEmpty(font.Height).Max();
        var height = Math.Max(font.Height, text) + Px(grid, 16);
        if (grid.ColumnHeadersHeight >= height) return;
        try
        {
            grid.ColumnHeadersHeight = height;
        }
        catch (InvalidOperationException)
        {
            // Called while the grid is laying out its fill columns; the next width change tries again.
        }
    }

    // "횡단보행자 (인/시)" breaks before the unit when it does not fit, instead of inside the brackets.
    private static string SplitHeader(string text)
    {
        // The unit always goes on its own line: "교통량⏎(대/시)" (user request 2026-11-30, every analysis tool).
        if (text.Contains('\n') || !text.EndsWith(')')) return text;
        var open = text.LastIndexOf(" (", StringComparison.Ordinal);
        return open <= 0 ? text : text[..open] + "\n" + text[(open + 1)..];
    }

    private const TextFormatFlags HeaderLineFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    private static int GridHeaderWidth(string line, Font font) => TextRenderer.MeasureText(line, font, Size.Empty, HeaderLineFlags).Width;

    internal static string[] GridHeaderLines(string header, Font font, int width)
    {
        var lines = new List<string>();
        foreach (var segment in SplitHeader(header).Split('\n'))
        {
            if (segment.StartsWith('(') && segment.EndsWith(')'))
            {
                lines.Add(segment);
                continue;
            }
            var line = "";
            foreach (var word in segment.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var joined = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && GridHeaderWidth(joined, font) > width)
                {
                    lines.Add(line);
                    joined = word;
                }
                line = joined;
            }
            lines.Add(line);
        }
        return lines.ToArray();
    }

    private static void PaintGridCell(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        var grid = (DataGridView)sender!;
        if (e.Graphics is null) return;
        var bounds = e.CellBounds;
        var input = FacilityInputLayout.IsInputGrid(grid);
        var currentInput = grid.ContainsFocus && grid.CurrentCellAddress == new Point(e.ColumnIndex, e.RowIndex);
        var paint = input && !currentInput ? DataGridViewPaintParts.All & ~DataGridViewPaintParts.SelectionBackground & ~DataGridViewPaintParts.Focus
            : DataGridViewPaintParts.All;
        if (e.RowIndex == -1 || e.ColumnIndex == -1 && e.RowIndex >= 0)
        {
            var header = e.RowIndex == -1;
            var current = !header && !input && grid is not PresentationGrid { ShowSelection: false } &&
                grid.CurrentCell?.RowIndex == e.RowIndex;
            using (var fill = new SolidBrush(current ? AccentTint : HeaderFill))
                e.Graphics.FillRectangle(fill, bounds);
            using (var rule = new Pen(header ? Border : Divider))
                e.Graphics.DrawLine(rule, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
            using (var divider = new Pen(Divider))
                e.Graphics.DrawLine(divider, bounds.Right - 1, bounds.Top + (header ? Px(grid, 6) : 0), bounds.Right - 1, bounds.Bottom - (header ? Px(grid, 6) : 1)); // grid-exempt: 선·글리프 내부 및 그림자
            if (current)
            {
                using var bar = new SolidBrush(Accent);
                e.Graphics.FillRectangle(bar, bounds.Left, bounds.Top, Px(grid, 3), bounds.Height); // grid-exempt: 선·글리프 내부 및 그림자
            }
            var box = Rectangle.Inflate(bounds, -Px(grid, 4), 0);
            var font = grid.ColumnHeadersDefaultCellStyle.Font ?? grid.Font;
            const TextFormatFlags alignment = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            if (header && e.ColumnIndex >= 0)
            {
                var lines = GridHeaderLines(grid.Columns[e.ColumnIndex].HeaderText, font, Math.Max(1, box.Width));
                var y = box.Top + Math.Max(0, (box.Height - lines.Length * font.Height) / 2);
                foreach (var line in lines)
                {
                    if (y + font.Height > box.Bottom) break;
                    CenteredText.Draw(e.Graphics, line, font, new Rectangle(box.Left, y, box.Width, font.Height), Muted, HeaderLineFlags | alignment);
                    y += font.Height;
                }
            }
            else if (!header)
            {
                var text = e.FormattedValue?.ToString() ?? grid.Rows[e.RowIndex].HeaderCell.Value?.ToString() ?? "";
                CenteredText.Draw(e.Graphics, text, font, box, current ? AccentText : Muted, HeaderLineFlags | alignment);
            }
            e.Handled = true;
            return;
        }
        // While the cell is being edited its editing combo box covers it; paint nothing of our own there.
        var editing = grid.IsCurrentCellInEditMode && grid.CurrentCell?.RowIndex == e.RowIndex && grid.CurrentCell?.ColumnIndex == e.ColumnIndex;
        // Any drop-down cell, including ones placed in a text column (e.g. 대중교통 "버스 유형", "대도시 기준").
        if (!editing && e.RowIndex >= 0 && e.ColumnIndex >= 0 && grid[e.ColumnIndex, e.RowIndex] is DataGridViewComboBoxCell comboCell)
        {
            // A cell placed on its own keeps the boxed Windows button, which is part of the cell background.
            if (comboCell.DisplayStyle != DataGridViewComboBoxDisplayStyle.Nothing)
            {
                comboCell.DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing;
                comboCell.FlatStyle = FlatStyle.Flat;
            }
            // Value as text with a thin chevron at the right; the list opens when the cell is edited.
            e.Paint(e.ClipBounds, paint & ~DataGridViewPaintParts.ContentForeground);
            var selected = (!input || currentInput) && (e.State & DataGridViewElementStates.Selected) != 0;
            var style = e.CellStyle;
            var textBox = Rectangle.FromLTRB(bounds.Left + Px(grid, 4), bounds.Top, bounds.Right - Px(grid, 24), bounds.Bottom - 1);
            var align = style?.Alignment is DataGridViewContentAlignment.MiddleLeft or DataGridViewContentAlignment.TopLeft or DataGridViewContentAlignment.BottomLeft
                ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
            CenteredText.Draw(e.Graphics, e.FormattedValue?.ToString() ?? "", style?.Font ?? grid.Font, textBox,
                selected ? style?.SelectionForeColor ?? AccentText : style?.ForeColor ?? Text,
                align | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            var half = Px(grid, 4);
            var center = new Point(bounds.Right - Px(grid, 12), bounds.Top + bounds.Height / 2); // grid-exempt: 선·글리프 내부 및 그림자
            using var pen = new Pen(comboCell.ReadOnly ? DisabledText : Muted, Math.Max(1.2f, Px(grid, 1) * 1.4f)); // grid-exempt: 선·글리프 내부 및 그림자
            var smoothing = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawLines(pen, new Point[] { new(center.X - half, center.Y - half / 2), new(center.X, center.Y + half / 2), new(center.X + half, center.Y - half / 2) });
            e.Graphics.SmoothingMode = smoothing;
            e.Handled = true;
        }
        else if (input && !currentInput && (e.State & DataGridViewElementStates.Selected) != 0)
        {
            if (e.CellStyle is { } style) style.SelectionForeColor = style.ForeColor;
            e.Paint(e.ClipBounds, paint);
            e.Handled = true;
        }
    }

    private static void FormatGrade(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        var grid = (DataGridView)sender!;
        if (grid is PresentationGrid { FacilityResults: true } ||
            !grid.ReadOnly || e.ColumnIndex < 0 || e.CellStyle is null || e.Value is not string value) return;
        var header = grid.Columns[e.ColumnIndex].HeaderText;
        if ((!header.Contains("서비스수준") && !header.Contains("LOS", StringComparison.OrdinalIgnoreCase)) ||
            GradeColor(value) is not { } color) return;
        e.CellStyle.BackColor = color;
        e.CellStyle.ForeColor = Text;
    }
}
