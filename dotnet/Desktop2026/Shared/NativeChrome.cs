using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal interface ICompactComboLabel
{
    string CompactText { get; }
}

// Restyles Windows common controls that WinForms cannot owner-draw completely, without replacing them
// in each analysis window: tab strips, group boxes, numeric spin boxes, date pickers and combo boxes. Each painter
// subclasses the control's existing window (NativeWindow) and paints over the native chrome after
// Windows has drawn it, so input, keyboard handling and accessibility stay native. Only used when
// custom colours are on (not in high contrast). Look: design-references/khca-2026-ui-spec.md.
internal static partial class NativeChrome
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> Attached = new();

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<UpDownBase, object> FacilityNumbers = new();
    internal static void MarkFacilityNumber(UpDownBase number) => FacilityNumbers.GetValue(number, static value => value);

    internal static void Attach(Control control)
    {
        // Apply runs again when a control is re-added; subclass each control once.
        if (control.Parent is UpDownBase number && FacilityNumbers.TryGetValue(number, out _)) return;
        if (Attached.TryGetValue(control, out _)) return;
        Attached.Add(control, control);
        switch (control)
        {
            case TabControl tabs:
                _ = new TabStripPainter(tabs);
                if (tabs is DetailTabs detail) detail.UseAdjustedPageBounds();
                break;
            case RoundedGroupBox rounded:
                rounded.BackColor = rounded.Dimmed ? DesktopTheme.DisabledFill : DesktopTheme.Surface;
                break;
            case GroupBox group:
                group.BackColor = DesktopTheme.Surface;
                _ = new GroupPainter(group);
                break;
            case UpDownBase spin:
                if (FacilityNumbers.TryGetValue(spin, out _))
                {
                    Pill(spin);
                    HideFacilitySpinButtons(spin);
                    HideSpinButtons(spin, facility: true);
                    break;
                }
                HideSpinButtons(spin);
                if (spin.BorderStyle != BorderStyle.None && !Pill(spin)) _ = new SpinBorderPainter(spin);
                break;
            // Grid cells keep the grid's own editing box. Single-line boxes outside a field frame get the same
            // rounded field as the framed ones (user request 2026-11-30); multi-line boxes keep a light line.
            case TextBox box when box.BorderStyle != BorderStyle.None && box is not DataGridViewTextBoxEditingControl:
                if (box.Multiline || !Pill(box)) _ = new FrameBorderPainter(box);
                break;
            case DateTimePicker picker when !picker.ShowUpDown:
                if (picker.Parent?.Parent is not ReferenceField) Pill(picker);
                _ = new DatePainter(picker);
                _ = new FrameBorderPainter(picker);
                BindPopupMotion(picker);
                break;
            // Includes a grid's editing combo, so an edited cell looks like the other drop-downs.
            case ComboBox combo when combo.DropDownStyle != ComboBoxStyle.Simple:
                StyleList(combo);
                _ = new ComboPainter(combo);
                BindPopupMotion(combo);
                break;
        }
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> Pilled = new();

    // A text, number or date input outside a field frame: the native border goes, and its parent paints the
    // rounded field around it, like ReferenceField. The input keeps its parent, position and size, so layout
    // code and lookups are unchanged; only its margins grow by the field padding.
    private static bool Pill(Control input)
    {
        if (input.Parent is not { } parent || input.Parent is DataGridView) return false;
        if (input is TextBox box) box.BorderStyle = BorderStyle.None;
        if (input is UpDownBase spin) spin.BorderStyle = BorderStyle.None;
        if (parent is TableLayoutPanel && input.Dock == DockStyle.Fill)
        {
            // A borderless box filling its cell would keep the cell height with the text at the top.
            input.Dock = DockStyle.None;
            input.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        }
        var across = DesktopTheme.Px(input, 8);
        var facilityRow = parent is FacilityInputLayout.FieldRows;
        (int Top, int Bottom) FieldPadding()
        {
            var spare = Math.Max(0, FacilityInputLayout.FieldSize(input).Height - input.Height);
            // Typed text sits slightly above the middle of its line box.
            var nudge = facilityRow && input is DateTimePicker ? 0 : CenteredText.EditShift(input);
            var top = Math.Min(spare, spare / 2 + nudge);
            return (top, spare - top);
        }
        var (top, bottom) = FieldPadding();
        var stretched = input.Dock != DockStyle.None ||
            (input.Anchor & (AnchorStyles.Left | AnchorStyles.Right)) == (AnchorStyles.Left | AnchorStyles.Right);
        if (!stretched) input.Width = Math.Max(DesktopTheme.Px(input, 24), input.Width - 2 * across);
        var margin = input.Margin;
        // The facility table already budgets the full painted height via the label.
        var lower = facilityRow && input is not DateTimePicker ? 2 * CenteredText.EditShift(input) : 0; // centred in the row: half of it shows
        input.Margin = new Padding(margin.Left + across, margin.Top + (facilityRow ? lower : top),
            margin.Right + across, margin.Bottom + (facilityRow ? 0 : bottom));
        Pilled.Add(input, input);
        MotionClock? focusMotion = null;
        var targetFocus = input.ContainsFocus;
        var fromFocus = targetFocus ? 1d : 0d;
        double FocusAmount() => fromFocus + ((targetFocus ? 1d : 0d) - fromFocus) *
            (focusMotion?.At(MotionClock.Short, 0, MotionClock.Out) ?? 1);
        void ChangeFocus(bool value)
        {
            if (targetFocus == value) return;
            fromFocus = FocusAmount();
            targetFocus = value;
            if (MotionClock.Allowed)
            {
                focusMotion ??= new MotionClock(parent.Invalidate, animateTabs: true, owner: input);
                focusMotion.Start(MotionClock.Short);
            }
            parent.Invalidate();
        }
        input.Disposed += (_, _) => focusMotion?.Dispose();
        parent.Paint += (_, e) =>
        {
            if (!input.Visible || input.Parent != parent) return;
            var (above, below) = FieldPadding();
            var horizontal = DesktopTheme.Px(input, DesktopTheme.Space8);
            var field = Rectangle.FromLTRB(input.Left - horizontal, input.Top - above,
                input.Right + horizontal - 1, input.Bottom + below - 1);
            var fill = !input.Enabled ? DesktopTheme.DisabledFill : input is DateTimePicker ? Theme.Window : input.BackColor;
            var focus = input.Enabled ? FocusAmount() : 0;
            var line = !input.Enabled ? DesktopTheme.DisabledBorder : DesktopTheme.Blend(DesktopTheme.InputBorder, DesktopTheme.Accent, focus);
            if (focus > 0)
            {
                var glow = DesktopTheme.Blend(parent.BackColor, DesktopTheme.AccentTint, focus);
                DesktopTheme.Round(e.Graphics, Rectangle.Inflate(field, 2, 2), DesktopTheme.Px(input, DesktopTheme.Radius + 2), glow, glow);
            }
            if (input.Enabled && FacilityInputError.HasInlineError(input))
            {
                line = Theme.Alert;
                field.Offset(FacilityInputError.OutlineOffset(input), 0);
            }
            DesktopTheme.Round(e.Graphics, field, DesktopTheme.Px(input, DesktopTheme.Radius), fill, line);
        };
        void Repaint(object? sender, EventArgs e) => parent.Invalidate();
        input.LocationChanged += Repaint;
        input.SizeChanged += Repaint;
        input.VisibleChanged += Repaint;
        input.EnabledChanged += Repaint;
        input.Enter += (_, _) => ChangeFocus(true);
        input.Leave += (_, _) => ChangeFocus(false);
        return true;
    }

    // The canvas has plain number fields. Arrow keys and the mouse wheel still step the value.
    private static void HideSpinButtons(UpDownBase spin, bool facility = false)
    {
        void Fit(object? sender, EventArgs e)
        {
            if (!spin.Visible || !spin.IsHandleCreated) return;
            var edit = spin.Controls.OfType<TextBox>().FirstOrDefault();
            if (edit is null) return;
            foreach (Control child in spin.Controls)
                if (child != edit) child.Hide();
            var trailing = DesktopTheme.Px(spin, facility ? 18 : 2);
            var width = Math.Max(1, spin.ClientSize.Width - edit.Left - trailing);
            if (edit.Width != width) edit.Width = width;
            // The inner box fills the spin box with its text at the top; give it its own text height and
            // centre it, so the number sits in the middle of the field.
            if (spin.BorderStyle == BorderStyle.None && edit is TextBox text)
            {
                var height = Math.Min(spin.ClientSize.Height, text.PreferredHeight);
                var top = Math.Max(0, (spin.ClientSize.Height - height) / 2);
                if (edit.Height != height || edit.Top != top) edit.SetBounds(edit.Left, top, edit.Width, height);
            }
        }
        spin.Layout += (sender, _) => Fit(sender, EventArgs.Empty);
        spin.HandleCreated += Fit;
        spin.VisibleChanged += (sender, e) => { if (!WorkspaceWindow.Restoring(spin)) Fit(sender, e); };
        Fit(spin, EventArgs.Empty);
    }

    private static void HideFacilitySpinButtons(UpDownBase spin)
    {
        // The edit and its native parent both paint, so match the field fill across their seam.
        void MatchFill() => spin.BackColor = spin.Enabled ? DesktopTheme.Surface : DesktopTheme.DisabledFill;
        MatchFill();
        spin.EnabledChanged += (_, _) => MatchFill();
        // The rounded parent owns the full field. Exclude the undrawn native gutter so a
        // scroll repaint cannot expose pixels that were never painted by the numeric editor.
        void ClipToEditor()
        {
            var width = Math.Max(1, spin.ClientSize.Width - DesktopTheme.Px(spin, 18)); // grid-exempt: 네이티브 편집 영역 보정
            var oldClip = spin.Region;
            spin.Region = new Region(new Rectangle(0, 0, width, Math.Max(1, spin.ClientSize.Height)));
            oldClip?.Dispose();
        }
        spin.SizeChanged += (_, _) => ClipToEditor();
        spin.DpiChangedAfterParent += (_, _) => ClipToEditor();
        ClipToEditor();
        // Remove the native button window from the visual tree. The number control keeps
        // its text editor, value validation and arrow-key handling.
        foreach (var child in spin.Controls.Cast<Control>().Where(child => child is not TextBox).ToArray())
        {
            spin.Controls.Remove(child);
            spin.Disposed += (_, _) => child.Dispose();
        }
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ComboBox, object> ThemedLists = new();
    private const int GetComboItemHeight = 0x0154, SetComboItemHeight = 0x0153;

    internal static int ClosedComboHeight(ComboBox combo) => DesktopTheme.Px(combo, DesktopTheme.ControlHeight);

    internal static int FittedComboHeight(ComboBox combo) =>
        Math.Max(1, Math.Min(ClosedComboHeight(combo), ReferenceField.FramedComboHeightLimit(combo) ?? int.MaxValue));

    private static int ComboListRowHeight(ComboBox combo) => ClosedComboHeight(combo);

    internal static void PrepareComboList(ComboBox combo)
    {
        if (combo.DropDownStyle == ComboBoxStyle.Simple || combo.DrawMode != DrawMode.Normal) return;
        // In Normal mode the ItemHeight setter only stores the value. Setting it
        // after OwnerDrawFixed would immediately create or resize the native window.
        combo.ItemHeight = ComboListRowHeight(combo);
        combo.IntegralHeight = false;
        ThemedLists.Add(combo, combo);
        combo.DrawMode = DrawMode.OwnerDrawFixed;
    }

    // Drop-down list rows: taller, inset text, accent tint for the highlighted row instead of system blue.
    private static void StyleList(ComboBox combo)
    {
        // Short choices were cut to "1차…" in narrow free-standing combos: widen them to the longest choice,
        // and let every open list be as wide as its longest row.
        var widest = combo.Items.Cast<object>().Select(item => TextRenderer.MeasureText(combo.GetItemText(item), combo.Font).Width)
            .DefaultIfEmpty(0).Max();
        combo.DropDownWidth = Math.Max(combo.DropDownWidth, widest + DesktopTheme.Px(combo, 32));
        var stretched = combo.Dock != DockStyle.None || (combo.Anchor & (AnchorStyles.Left | AnchorStyles.Right)) == (AnchorStyles.Left | AnchorStyles.Right);
        if (combo.DropDownStyle == ComboBoxStyle.DropDownList && !stretched && combo.Parent?.Parent is not ReferenceField &&
            combo is not DataGridViewComboBoxEditingControl)
            combo.Width = Math.Max(combo.Width, widest + DesktopTheme.Px(combo, 40));
        combo.IntegralHeight = false;
        var border=new ListBorder();
        combo.DropDown += (_, _) =>
        {
            FitListPopup(combo);
            border.Attach(combo);
        };
        combo.Disposed+=(_,_)=>border.ReleaseHandle();
        if (combo is not DataGridViewComboBoxEditingControl)
        {
            var tooltip = new MotionToolTip();
            combo.Disposed += (_, _) => tooltip.Dispose();
            combo.MouseEnter += (_, _) =>
            {
                var clipped = TextRenderer.MeasureText(combo.Text, combo.Font).Width >
                    combo.ClientSize.Width - DesktopTheme.Px(combo, 32);
                tooltip.SetToolTip(combo, clipped ? combo.Text : null);
            };
        }
        PrepareComboList(combo);
        if (!ThemedLists.TryGetValue(combo, out _)) return;
        combo.DrawItem += (_, e) =>
        {
            if (e.Index < 0) return;
            var editing = (e.State & DrawItemState.ComboBoxEdit) != 0;
            var highlighted = !editing && (e.State & DrawItemState.Selected) != 0;
            var fill = highlighted ? DesktopTheme.AccentTint : combo.Enabled ? DesktopTheme.Surface : DesktopTheme.DisabledFill;
            using (var brush = new SolidBrush(fill)) e.Graphics.FillRectangle(brush, e.Bounds);
            var text = combo.GetItemText(combo.Items[e.Index]);
            var bounds = Rectangle.FromLTRB(e.Bounds.Left + DesktopTheme.Px(combo, editing ? 2 : 8), e.Bounds.Top, e.Bounds.Right - 2, e.Bounds.Bottom);
            CenteredText.Draw(e.Graphics, text, combo.Font, bounds,
                !combo.Enabled ? DesktopTheme.DisabledText : highlighted ? DesktopTheme.AccentText : DesktopTheme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };
    }

    internal static void FitClosedComboHeight(ComboBox combo)
    {
        if (!combo.IsHandleCreated) return;
        var height = FittedComboHeight(combo);
        var handle = combo.Handle;
        if (!GetWindowRect(handle, out var bounds)) return;
        var actualHeight = bounds.Bottom - bounds.Top;
        if (actualHeight == height) return;

        // Setting ItemHeight also changes the closed selection area in OwnerDrawFixed.
        // Resize that area independently so the list keeps its own row height.
        var selectionHeight = (int)SendMessage(combo.Handle, GetComboItemHeight, -1, IntPtr.Zero);
        if (selectionHeight < 0) return;
        var chrome = Math.Max(0, actualHeight - selectionHeight);
        var content = Math.Max(1, height - chrome);
        if (content != selectionHeight)
            SendMessage(combo.Handle, SetComboItemHeight, -1, (IntPtr)content);
    }

    // Only the non-client border belongs to the popup. Leave its rows and scrolling native.
    private sealed class ListBorder : NativeWindow
    {
        internal void Attach(ComboBox combo)
        {
            if(SystemInformation.HighContrast || !DesktopTheme.CustomColors) return;
            var info=new COMBOBOXINFO { cbSize=Marshal.SizeOf<COMBOBOXINFO>() };
            if(!GetComboBoxInfo(combo.Handle,ref info) || info.hwndList==IntPtr.Zero || info.hwndList==Handle) return;
            if(Handle!=IntPtr.Zero) ReleaseHandle();
            AssignHandle(info.hwndList);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            const int NcPaint=0x85,Paint=0x0F;
            if(m.Msg is not (NcPaint or Paint) || Handle==IntPtr.Zero || SystemInformation.HighContrast ||
                !GetWindowRect(Handle,out var bounds)) return;
            var dc=GetWindowDC(Handle);
            if(dc==IntPtr.Zero) return;
            try
            {
                using var g=Graphics.FromHdc(dc);
                using var pen=new Pen(DesktopTheme.Border);
                g.DrawRectangle(pen,0,0,bounds.Right-bounds.Left-1,bounds.Bottom-bounds.Top-1);
            }
            finally { ReleaseDC(Handle,dc); }
        }
    }

    private static void FitListPopup(ComboBox combo)
    {
        var area = Screen.FromControl(combo).WorkingArea;
        var anchor = combo.RectangleToScreen(combo.ClientRectangle);
        var available = Math.Max(area.Bottom - anchor.Bottom, anchor.Top - area.Top);
        var rows = Math.Min(combo.Items.Count, combo.MaxDropDownItems);
        var border = 2 * SystemInformation.BorderSize.Height;
        var rowHeight = ThemedLists.TryGetValue(combo, out _) ? ComboListRowHeight(combo) : combo.ItemHeight;
        rows = Math.Clamp((available - border) / rowHeight, 1, Math.Max(1, rows));
        combo.DropDownHeight = rows * rowHeight + border;
        var widest = combo.Items.Cast<object>().Select(item => TextRenderer.MeasureText(combo.GetItemText(item), combo.Font).Width)
            .DefaultIfEmpty(0).Max() + SystemInformation.VerticalScrollBarWidth + DesktopTheme.Px(combo, 16);
        combo.DropDownWidth = Math.Min(area.Width, Math.Max(combo.Width, widest));
    }

    // Closed combo box: a flat 6px field with a thin chevron, like the other inputs. A list-only combo is
    // painted completely; an editable one keeps its native text box and gets only the flat button.
    private sealed class ComboPainter : Painter
    {
        private readonly ComboBox combo;
        private IntPtr queuedHeightHandle;
        private bool applyingComboHeights;

        internal ComboPainter(ComboBox combo) : base(combo)
        {
            this.combo = combo;
            combo.GotFocus += (_, _) => combo.Invalidate();
            combo.LostFocus += (_, _) => combo.Invalidate();
            combo.EnabledChanged += (_, _) => combo.Invalidate();
            combo.SelectedIndexChanged += (_, _) => combo.Invalidate();
            combo.DropDown += (_, _) => combo.Invalidate();
            combo.DropDownClosed += (_, _) => combo.Invalidate();
            // Native themed hover can paint before WM_PAINT. Keep the popup and keyboard native,
            // but let the closed field's painter own its appearance.
            combo.HandleCreated += (_, _) => InitializeCombo();
            combo.HandleDestroyed += (_, _) => queuedHeightHandle = IntPtr.Zero;
            combo.DpiChangedAfterParent += (_, _) => QueueComboHeights();
            combo.FontChanged += (_, _) => QueueComboHeights();
            // A page that was hidden during a scale change gives the closed box the height of the list rows.
            combo.VisibleChanged += (_, _) =>
            {
                if (combo.Visible && combo is not DataGridViewComboBoxEditingControl) FitClosedComboHeight(combo);
            };
            combo.SizeChanged += (_, _) =>
            {
                if (!applyingComboHeights && combo is not DataGridViewComboBoxEditingControl &&
                    combo.Height != FittedComboHeight(combo))
                    QueueComboHeights();
            };
            if (combo.IsHandleCreated) InitializeCombo();
        }

        private void InitializeCombo()
        {
            RemoveNativeHover();
            ApplyComboHeights();
            QueueComboHeights();
        }

        private void QueueComboHeights()
        {
            if (!combo.IsHandleCreated) return;
            var handle = combo.Handle;
            if (queuedHeightHandle == handle) return;
            queuedHeightHandle = handle;
            // Native font and selection metrics can change after the managed event.
            // Apply both heights after WinForms has finished the current DPI change.
            combo.BeginInvoke(() =>
            {
                if (queuedHeightHandle != handle) return;
                queuedHeightHandle = IntPtr.Zero;
                if (combo.IsHandleCreated && combo.Handle == handle) ApplyComboHeights();
            });
        }

        private void ApplyComboHeights()
        {
            if (applyingComboHeights) return;
            applyingComboHeights = true;
            try
            {
                if (ThemedLists.TryGetValue(combo, out _))
                {
                    var rowHeight = ComboListRowHeight(combo);
                    if ((int)SendMessage(combo.Handle, GetComboItemHeight, 0, IntPtr.Zero) != rowHeight)
                        SendMessage(combo.Handle, SetComboItemHeight, 0, (IntPtr)rowHeight);
                }
                if (combo is not DataGridViewComboBoxEditingControl)
                {
                    FitClosedComboHeight(combo);
                    if (combo.Parent?.Parent is ReferenceField) combo.Parent.PerformLayout();
                }
            }
            finally { applyingComboHeights = false; }
        }

        private void RemoveNativeHover()
        {
            _ = SetWindowTheme(combo.Handle, "", "");
            if (combo.Parent?.Parent is not ReferenceField) return;
            var editable = combo.DropDownStyle == ComboBoxStyle.DropDown;
            RemoveBorder(combo.Handle, editable);
            if (!editable) return;

            var info = new COMBOBOXINFO { cbSize = Marshal.SizeOf<COMBOBOXINFO>() };
            if (GetComboBoxInfo(combo.Handle, ref info) && info.hwndItem != IntPtr.Zero && info.hwndItem != combo.Handle)
                RemoveBorder(info.hwndItem, true);
        }

        private static void RemoveBorder(IntPtr window, bool removeBorderStyle)
        {
            const int exStyleIndex = -20, styleIndex = -16, clientEdge = 0x200, border = 0x00800000;
            var exStyle = GetWindowLong(window, exStyleIndex);
            var style = GetWindowLong(window, styleIndex);
            var hasBorder = removeBorderStyle && (style & border) != 0;
            if ((exStyle & clientEdge) == 0 && !hasBorder) return;
            if ((exStyle & clientEdge) != 0) _ = SetWindowLong(window, exStyleIndex, exStyle & ~clientEdge);
            if (hasBorder) _ = SetWindowLong(window, styleIndex, style & ~border);
            _ = SetWindowPos(window, IntPtr.Zero, 0, 0, 0, 0, 0x0027); // frame changed, preserve size and position
        }

        protected override void WndProc(ref Message m)
        {
            const int eraseBackground = 0x0014;
            if (combo.DropDownStyle == ComboBoxStyle.DropDownList)
            {
                if (m.Msg == eraseBackground)
                {
                    m.Result = new IntPtr(1);
                    return;
                }
                if (m.Msg == WM_PAINT)
                {
                    var dc = BeginPaint(m.HWnd, out var paint);
                    try
                    {
                        if (dc != IntPtr.Zero && combo.ClientSize is { Width: > 1, Height: > 1 })
                        {
                            using var target = Graphics.FromHdc(dc);
                            using var buffer = BufferedGraphicsManager.Current.Allocate(target, combo.ClientRectangle);
                            PaintField(buffer.Graphics);
                            buffer.Render(target);
                        }
                    }
                    finally { EndPaint(m.HWnd, ref paint); }
                    return;
                }
            }
            base.WndProc(ref m);
        }

        protected override void PaintOver()
        {
            using var graphics = Graphics.FromHwnd(combo.Handle);
            PaintField(graphics);
        }

        private void PaintField(Graphics graphics)
        {
            var info = new COMBOBOXINFO { cbSize = Marshal.SizeOf<COMBOBOXINFO>() };
            if (!GetComboBoxInfo(combo.Handle, ref info)) return;
            var button = Rectangle.FromLTRB(info.rcButton.Left, info.rcButton.Top, info.rcButton.Right, info.rcButton.Bottom);
            var fill = combo.Enabled ? DesktopTheme.Surface : DesktopTheme.DisabledFill;
            var ink = combo.Enabled ? DesktopTheme.Text : DesktopTheme.DisabledText;
            // Inside a ReferenceField the field frame already draws the border and focus ring.
            var framed = combo.Parent?.Parent is ReferenceField;
            if (combo.DropDownStyle == ComboBoxStyle.DropDownList)
            {
                using (var background = new SolidBrush(framed ? fill : combo.Parent?.BackColor ?? DesktopTheme.Background))
                    graphics.FillRectangle(background, combo.ClientRectangle);
                if (!framed)
                {
                    var field = new Rectangle(0, 0, combo.Width - 1, combo.Height - 1);
                    var border = combo.Focused || combo.DroppedDown ? DesktopTheme.Accent : DesktopTheme.InputBorder;
                    DesktopTheme.Round(graphics, field, DesktopTheme.Px(combo, DesktopTheme.Radius), fill, border);
                }
                var inset = DesktopTheme.Px(combo, framed ? 2 : combo.Width < DesktopTheme.Px(combo, 56) ? 4 : 8);
                var textRight = button.Width > 0 ? button.Left : combo.Width - DesktopTheme.Px(combo, 20); // grid-exempt: 네이티브 편집 영역 보정
                // A clipped native combo's outer height and button rectangle can differ from the painted field.
                var fieldBounds = ReferenceField.FramedComboBounds(combo) ?? new Rectangle(0, 0, combo.Width, combo.Height);
                var text = Rectangle.FromLTRB(inset, fieldBounds.Top, Math.Max(inset + 1, textRight - 2), fieldBounds.Bottom);
                var compact = combo as ICompactComboLabel;
                CenteredText.Draw(graphics, compact?.CompactText ?? combo.Text, combo.Font, text, ink,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPrefix | (compact is null ? 0 : TextFormatFlags.NoPadding));
                if (button.Width <= 0) button = Rectangle.FromLTRB(textRight, 0, combo.Width, combo.Height);
                if (framed)
                {
                    button.Y = fieldBounds.Y;
                    button.Height = fieldBounds.Height;
                }
            }
            else if (button.Width > 0)
            {
                using var brush = new SolidBrush(fill);
                if (ReferenceField.FramedComboBounds(combo) is { } field)
                {
                    // Keep the native EDIT (including its caret and selection) and center
                    // its single line in the same inner bounds as the survey date.
                    var state = graphics.Save();
                    graphics.ExcludeClip(CenterEdit(info, field));
                    graphics.FillRectangle(brush, combo.ClientRectangle);
                    graphics.Restore(state);
                    button.Y = field.Y;
                    button.Height = field.Height;
                }
                else graphics.FillRectangle(brush, button);
            }
            if (button.Width > 0) DrawChevron(graphics, combo, button, combo.Enabled ? DesktopTheme.Muted : DesktopTheme.DisabledText);
        }

        private Rectangle CenterEdit(COMBOBOXINFO info, Rectangle field)
        {
            var native = Rectangle.FromLTRB(info.rcItem.Left, info.rcItem.Top, info.rcItem.Right, info.rcItem.Bottom);
            if (info.hwndItem == IntPtr.Zero || info.hwndItem == combo.Handle || !GetWindowRect(info.hwndItem, out var bounds))
                return native;

            var current = combo.RectangleToClient(Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom));
            var height = Math.Min(combo.Font.Height, combo.ClientSize.Height);
            var space = Math.Max(0, field.Height - height);
            var top = field.Top + Math.Min(space, space / 2 + DesktopTheme.Px(combo, 2)); // grid-exempt: 네이티브 편집 영역 보정
            if (current.Top == top && current.Height == height) return current;

            const int noZOrderOrActivate = 0x0014;
            return SetWindowPos(info.hwndItem, IntPtr.Zero, current.Left, top, current.Width, height, noZOrderOrActivate)
                ? new Rectangle(current.Left, top, current.Width, height) : current;
        }
    }

    // Replaces the black sunken border (non-client area) of text boxes and date pickers with a light grey
    // line, accent while focused. Inside a ReferenceField the field frame already draws the border, so the
    // native one is painted in the field colour and disappears.
    private sealed class FrameBorderPainter : NativeWindow
    {
        private const int WM_NCPAINT = 0x0085, WM_SETFOCUS = 0x0007, WM_KILLFOCUS = 0x0008, WM_MOUSEMOVE = 0x0200, WM_MOUSELEAVE = 0x02A3;
        private readonly Control control;

        internal FrameBorderPainter(Control control)
        {
            this.control = control;
            control.HandleCreated += (_, _) => { if (Handle == IntPtr.Zero) AssignHandle(control.Handle); };
            control.HandleDestroyed += (_, _) => { if (Handle != IntPtr.Zero) ReleaseHandle(); };
            control.EnabledChanged += (_, _) => Paint();
            if (control.IsHandleCreated) AssignHandle(control.Handle);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg is WM_NCPAINT or WM_PAINT or WM_SETFOCUS or WM_KILLFOCUS or WM_MOUSEMOVE or WM_MOUSELEAVE) Paint();
        }

        private void Paint()
        {
            if (!control.IsHandleCreated || !GetWindowRect(control.Handle, out var window)) return;
            var width = window.Right - window.Left;
            var height = window.Bottom - window.Top;
            var edge = Math.Max(0, (width - control.ClientSize.Width) / 2);
            if (edge == 0 || width < 4 || height < 4) return;
            var framed = control.Parent?.Parent is ReferenceField || Pilled.TryGetValue(control, out _);
            var inside = control.Enabled ? Theme.Window : DesktopTheme.DisabledFill;
            var line = framed ? inside : !control.Enabled ? DesktopTheme.DisabledBorder : control.Focused ? DesktopTheme.Accent : DesktopTheme.InputBorder;
            if (!framed && control.Enabled && FacilityInputError.HasInlineError(control)) line = Theme.Alert;
            var dc = GetWindowDC(control.Handle);
            if (dc == IntPtr.Zero) return;
            try
            {
                using var graphics = Graphics.FromHdc(dc);
                using var outer = new Pen(line);
                using var inner = new Pen(inside);
                graphics.DrawRectangle(outer, 0, 0, width - 1, height - 1);
                for (var i = 1; i < edge; i++) graphics.DrawRectangle(inner, i, i, width - 1 - 2 * i, height - 1 - 2 * i);
            }
            finally
            {
                ReleaseDC(control.Handle, dc);
            }
        }
    }

    // Numeric boxes outside a field frame draw their own border in the client area; repaint it light grey.
    private sealed class SpinBorderPainter(UpDownBase spin) : Painter(spin)
    {
        protected override void PaintOver()
        {
            using var graphics = Graphics.FromHwnd(spin.Handle);
            var line = !spin.Enabled ? DesktopTheme.DisabledBorder : spin.ContainsFocus ? DesktopTheme.Accent : DesktopTheme.InputBorder;
            if (spin.Enabled && FacilityInputError.HasInlineError(spin)) line = Theme.Alert;
            using var outer = new Pen(line);
            using var inner = new Pen(spin.Enabled ? Theme.Window : DesktopTheme.DisabledFill);
            graphics.DrawRectangle(outer, 0, 0, spin.Width - 1, spin.Height - 1);
            if (spin.BorderStyle == BorderStyle.Fixed3D) graphics.DrawRectangle(inner, 1, 1, spin.Width - 3, spin.Height - 3);
        }
    }

    [DllImport("user32.dll")] private static extern IntPtr GetWindowDC(IntPtr window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out RECT rect);

    private static void DrawChevron(Graphics graphics, Control owner, Rectangle area, Color ink)
    {
        var half = DesktopTheme.Px(owner, 4);
        var center = new Point(area.Left + area.Width / 2, area.Top + area.Height / 2);
        using var pen = new Pen(ink, Math.Max(1.2f, DesktopTheme.Px(owner, 1) * 1.4f)) // grid-exempt: 네이티브 편집 영역 보정
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round,
        };
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        graphics.DrawLines(pen, new Point[] { new Point(center.X - half, center.Y - half / 2), new Point(center.X, center.Y + half / 2),
            new Point(center.X + half, center.Y - half / 2) });
        graphics.SmoothingMode = smoothing;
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
            if (m.Msg == WM_PAINT) BeforePaint();
            base.WndProc(ref m);
            if (m.Msg == WM_PAINT) PaintOver();
        }

        protected virtual void BeforePaint() { }
        protected abstract void PaintOver();
    }

    // A nested tab can already have a cached native page rectangle when its
    // outer page first becomes visible. Query the installed painter directly.
    internal sealed class DetailTabs : TabControl
    {
        private bool adjusted;

        internal void UseAdjustedPageBounds()
        {
            adjusted = true;
            if (!IsHandleCreated) return;
            var bounds = DisplayRectangle;
            foreach (TabPage page in TabPages) page.Bounds = bounds;
            PerformLayout();
        }

        public override Rectangle DisplayRectangle
        {
            get
            {
                if (!adjusted || !IsHandleCreated || Alignment != TabAlignment.Top)
                    return base.DisplayRectangle;
                var rect = new RECT { Right = ClientSize.Width, Bottom = ClientSize.Height };
                SendMessage(Handle, TabStripPainter.AdjustRect, IntPtr.Zero, ref rect);
                return Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
            }
        }
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, ref RECT rect);

    private sealed class TabStripPainter : Painter
    {
        internal const int AdjustRect = 0x1328;
        private readonly TabControl tabs;
        private readonly SlidingTabPill pill;

        internal TabStripPainter(TabControl tabs) : base(tabs)
        {
            this.tabs = tabs;
            // Painted straight onto the strip: a native repaint of the header for each frame would flicker.
            pill = new SlidingTabPill(() => { if (Handle != IntPtr.Zero && tabs.Visible) PaintOver(); }, tabs);
            tabs.SelectedIndexChanged += (_, _) =>
            {
                pill.SlideTo(SelectedBounds());
                tabs.Invalidate();
            };
        }

        private Rectangle PillBounds(Rectangle tab)
        {
            tab.Inflate(-DesktopTheme.Px(tabs, 3), -DesktopTheme.Px(tabs, DesktopTheme.TabInset)); // grid-exempt: 네이티브 편집 영역 보정
            return tab.Width > 0 && tab.Height > 0 ? tab : Rectangle.Empty;
        }

        private Rectangle SelectedBounds() => tabs.SelectedIndex < 0 ? Rectangle.Empty : PillBounds(tabs.GetTabRect(tabs.SelectedIndex));

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != AdjustRect || m.WParam != IntPtr.Zero || tabs.Alignment != TabAlignment.Top) return;
            var rect = Marshal.PtrToStructure<RECT>(m.LParam);
            var edge = DesktopTheme.Px(tabs, 4);
            rect.Left -= edge;
            rect.Right += edge;
            rect.Bottom += edge;
            rect.Top -= DesktopTheme.Px(tabs, 2); // grid-exempt: 네이티브 편집 영역 보정
            Marshal.StructureToPtr(rect, m.LParam, false);
        }

        protected override void PaintOver()
        {
            if (tabs.TabCount == 0 || tabs is FacilityInputTabs { HideHeader: true } or SectionTabs { OnSheet: true } ||
                tabs.Alignment != TabAlignment.Top || tabs.Width < 2) return;
            var strip = Math.Max(1, tabs.DisplayRectangle.Top);
            using var graphics = Graphics.FromHwnd(tabs.Handle);
            using var buffer = BufferedGraphicsManager.Current.Allocate(graphics, new Rectangle(0, 0, tabs.Width, strip));
            var canvas = buffer.Graphics;
            canvas.Clear(tabs.Parent?.BackColor ?? DesktopTheme.Background);
            var background = tabs.Parent?.BackColor ?? DesktopTheme.Background;
            using var rule = new Pen(DesktopTheme.Border);
            canvas.DrawLine(rule, 0, strip - 1, tabs.Width, strip - 1);
            var all = Enumerable.Range(0, tabs.TabCount).Select(tabs.GetTabRect).ToArray();
            foreach (var tab in all)
            {
                var button = PillBounds(tab);
                DesktopTheme.Round(canvas, button, button.Height / 2, background, DesktopTheme.InputBorder);
            }
            pill.MoveTo(SelectedBounds());
            var moving = pill.Shown;
            var sliding = moving != pill.Bounds;
            const TextFormatFlags caption = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            // While the pill is on its way each name is dark outside it and white inside it.
            if (sliding)
                for (var i = 0; i < all.Length; i++)
                    CenteredText.Draw(canvas, tabs.TabPages[i].Text, tabs.SelectedIndex == i ? DesktopTheme.Bold(tabs) : tabs.Font, all[i], DesktopTheme.Text, caption);
            DesktopTheme.Round(canvas, moving, moving.Height / 2, DesktopTheme.Accent, DesktopTheme.Accent);
            for (var i = 0; i < all.Length; i++)
            {
                var tab = all[i];
                var selected = tabs.SelectedIndex == i;
                if (sliding)
                {
                    if (!tab.IntersectsWith(moving)) continue;
                    var state = canvas.Save();
                    canvas.SetClip(moving);
                    CenteredText.Draw(canvas, tabs.TabPages[i].Text, selected ? DesktopTheme.Bold(tabs) : tabs.Font, tab, Color.White,
                        caption | TextFormatFlags.PreserveGraphicsClipping);
                    canvas.Restore(state);
                    continue;
                }
                var overPill = moving.Contains(tab.Left + tab.Width / 2, tab.Top + tab.Height / 2);
                CenteredText.Draw(canvas, tabs.TabPages[i].Text, selected ? DesktopTheme.Bold(tabs) : tabs.Font, tab,
                    overPill ? Color.White : selected ? DesktopTheme.AccentText : DesktopTheme.Text, caption);
                if (selected && tabs.Focused && tabs.ShowKeyboardCues())
                    DesktopTheme.Round(canvas, Rectangle.Inflate(tab, -1, -2), tab.Height / 2,
                        Color.Transparent, DesktopTheme.Accent, DesktopTheme.Px(tabs, 2)); // grid-exempt: 네이티브 편집 영역 보정
            }
            buffer.Render(graphics);
        }
    }

    // Group boxes become white cards with a 6px border and the title inside the top edge.
    private sealed class GroupPainter(GroupBox group) : Painter(group)
    {
        protected override void PaintOver()
        {
            using var graphics = Graphics.FromHwnd(group.Handle);
            DesktopTheme.PaintGroup(group, graphics);
        }
    }

    // Date pickers keep the native date fields (typed editing highlights them) and get a flat calendar
    // glyph in place of the drop-down button.
    private sealed class DatePainter(DateTimePicker picker) : Painter(picker)
    {
        private const int DTM_GETDATETIMEPICKERINFO = 0x100E;

        // Windows has no colours for the text of a date picker. On the dark screen its picture is turned from
        // black on white to light on dark, so all of it must be fresh each time.
        protected override void BeforePaint()
        {
            if (Theme.IsDark) _ = InvalidateRect(picker.Handle, IntPtr.Zero, false);
        }

        private void Darken(Graphics graphics, Color inside)
        {
            var size = picker.ClientSize;
            if (size.Width <= 0 || size.Height <= 0) return;
            using var copy = new Bitmap(size.Width, size.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            using (var target = Graphics.FromImage(copy))
            {
                IntPtr to = target.GetHdc(), from = graphics.GetHdc();
                _ = BitBlt(to, 0, 0, size.Width, size.Height, from, 0, 0, 0x00CC0020);
                graphics.ReleaseHdc(from);
                target.ReleaseHdc(to);
            }
            var ink = DesktopTheme.Text;
            float Scale(byte paper, byte text) => (paper - text) / 255f;
            var colors = new System.Drawing.Imaging.ColorMatrix([
                [Scale(inside.R, ink.R), 0, 0, 0, 0], [0, Scale(inside.G, ink.G), 0, 0, 0], [0, 0, Scale(inside.B, ink.B), 0, 0], [0, 0, 0, 1, 0],
                [ink.R / 255f, ink.G / 255f, ink.B / 255f, 0, 1]]);
            using var change = new System.Drawing.Imaging.ImageAttributes();
            change.SetColorMatrix(colors);
            graphics.DrawImage(copy, new Rectangle(Point.Empty, size), 0, 0, size.Width, size.Height, GraphicsUnit.Pixel, change);
        }

        protected override void PaintOver()
        {
            var info = new DATETIMEPICKERINFO { cbSize = Marshal.SizeOf<DATETIMEPICKERINFO>() };
            SendMessage(picker.Handle, DTM_GETDATETIMEPICKERINFO, IntPtr.Zero, ref info);
            var button = Rectangle.FromLTRB(info.rcButton.Left, info.rcButton.Top, info.rcButton.Right, info.rcButton.Bottom);
            using var graphics = Graphics.FromHwnd(picker.Handle);
            var inside = picker.Enabled ? Theme.Window : DesktopTheme.DisabledFill;
            if (Theme.IsDark) Darken(graphics, inside);
            if (button.Width <= 2 || button.Height <= 2) return;
            // Themed pickers draw a boxed frame and a button separator inside the client area. Inside a
            // field frame both disappear; on its own the picker keeps one light line (user request 2026-11-30).
            var framed = picker.Parent?.Parent is ReferenceField || Pilled.TryGetValue(picker, out _);
            var line = framed ? inside : !picker.Enabled ? DesktopTheme.DisabledBorder : picker.Focused ? DesktopTheme.Accent : DesktopTheme.InputBorder;
            var client = picker.ClientRectangle;
            using (var fill = new SolidBrush(inside))
                graphics.FillRectangle(fill, Rectangle.FromLTRB(button.Left - DesktopTheme.Px(picker, 2), 0, client.Right, client.Bottom)); // grid-exempt: 네이티브 편집 영역 보정
            using (var frame = new Pen(inside))
                for (var i = 1; i < DesktopTheme.Px(picker, 3); i++) // grid-exempt: 네이티브 편집 영역 보정
                    graphics.DrawRectangle(frame, i, i, client.Width - 1 - 2 * i, client.Height - 1 - 2 * i);
            using (var outer = new Pen(line))
                graphics.DrawRectangle(outer, 0, 0, client.Width - 1, client.Height - 1);
            var size = Math.Min(DesktopTheme.Px(picker, 12), Math.Min(button.Width, button.Height) - 4); // grid-exempt: 네이티브 편집 영역 보정
            var glyph = new Rectangle(button.X + (button.Width - size) / 2, button.Y + (button.Height - size) / 2, size, size);
            var ink = picker.Enabled ? DesktopTheme.Muted : DesktopTheme.DisabledText;
            using var pen = new Pen(ink, Math.Max(1, DesktopTheme.Px(picker, 1))); // grid-exempt: 네이티브 편집 영역 보정
            DesktopTheme.Round(graphics, glyph, DesktopTheme.Px(picker, 2), Color.Transparent, ink, pen.Width); // grid-exempt: 네이티브 편집 영역 보정
            graphics.DrawLine(pen, glyph.Left, glyph.Top + size / 3, glyph.Right, glyph.Top + size / 3);
        }
    }

    private const int WM_PAINT = 0x000F;

    [DllImport("user32.dll")]
    private static extern bool InvalidateRect(IntPtr window, IntPtr area, [MarshalAs(UnmanagedType.Bool)] bool erase);

    [DllImport("gdi32.dll")]
    private static extern bool BitBlt(IntPtr target, int x, int y, int width, int height, IntPtr source, int sourceX, int sourceY, int operation);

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

    [StructLayout(LayoutKind.Sequential)]
    private struct PAINTSTRUCT
    {
        public IntPtr Dc;
        public int Erase;
        public RECT Paint;
        public int Restore, IncrementalUpdate;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] Reserved;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr BeginPaint(IntPtr window, out PAINTSTRUCT paint);

    [DllImport("user32.dll")]
    private static extern bool EndPaint(IntPtr window, ref PAINTSTRUCT paint);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr window, int index, int value);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr window, string? appName, string? idList);

    [StructLayout(LayoutKind.Sequential)]
    private struct COMBOBOXINFO
    {
        public int cbSize;
        public RECT rcItem, rcButton;
        public int stateButton;
        public IntPtr hwndCombo, hwndItem, hwndList;
    }

    internal static void ClearComboEditSelection(ComboBox combo, int caret = 0)
    {
        if (combo.DropDownStyle != ComboBoxStyle.DropDown || !combo.IsHandleCreated) return;
        var info = new COMBOBOXINFO { cbSize = Marshal.SizeOf<COMBOBOXINFO>() };
        if (GetComboBoxInfo(combo.Handle, ref info) && info.hwndItem != IntPtr.Zero)
        {
            // Clear the native EDIT child. CB_SETEDITSEL can leave a stale full
            // selection when the themed editable combo was shown without focus.
            const int setEditSelection = 0x00B1;
            SendMessage(info.hwndItem, setEditSelection, (IntPtr)caret, (IntPtr)caret);
        }
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool GetComboBoxInfo(IntPtr combo, ref COMBOBOXINFO info);
}
