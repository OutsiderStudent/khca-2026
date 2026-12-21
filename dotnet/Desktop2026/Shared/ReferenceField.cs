namespace Khcm.Desktop;

internal sealed class ReferenceField : TableLayoutPanel
{
    private static readonly HashSet<string> Units = new(StringComparer.Ordinal)
        { "m", "km", "km/h", "%", "초", "대/시", "면", "인", "분", "㎡", "차로", "시간" };

    private readonly Label caption = new() { TextAlign = ContentAlignment.BottomLeft, Dock = DockStyle.Fill, AutoSize = true, UseMnemonic = false };
    private readonly FieldFrame frame;
    private readonly Control editor;
    private Label? hint;
    private string? glyph;

    internal ReferenceField(string label, Control editor, int index)
    {
        this.editor = editor;
        if (editor is TextBox number)
        {
            void SelectNumber(object? sender, EventArgs args)
            {
                if (double.TryParse(number.Text, out _)) number.SelectAll();
            }
            number.Enter += SelectNumber;
            number.MouseClick += SelectNumber;
        }
        Dock = DockStyle.Fill;
        AutoSize = true;
        ColumnCount = 1;
        RowCount = 3;
        Margin = new Padding(0, 0, 8, 8);
        RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        RowStyles.Add(new RowStyle(SizeType.Absolute, EditorRowHeight));
        // The final row absorbs any rounding remainder, away from the native combo frame.
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        caption.Margin = new Padding(0, 0, 0, 4);
        caption.Paint += (_, e) =>
        {
            if (glyph is null || !DesktopTheme.CustomColors) return;
            var size = DesktopTheme.Px(caption, 14); // grid-exempt: 필드 아이콘 내부
            Glyphs.Draw(e.Graphics, glyph, new RectangleF(0, (caption.Height - caption.Padding.Bottom - size) / 2f, size, size), DesktopTheme.Accent);
        };
        if (DesktopTheme.CustomColors) caption.ForeColor = DesktopTheme.Muted;
        frame = new FieldFrame(editor)
        {
            Dock = DockStyle.Fill, Margin = Padding.Empty, MinimumSize = new Size(0, EditorRowHeight),
        };
        Controls.Add(caption, 0, 0);
        Controls.Add(frame, 0, 1);
        SetLabel(label);
        // Set the list style before showing the field to avoid recreating its native handle.
        // Row height is applied by NativeChrome after that handle exists.
        if (DesktopTheme.CustomColors && editor is ComboBox { DropDownStyle: not ComboBoxStyle.Simple })
            NativeChrome.Attach(editor);
    }

    private int EditorRowHeight => DesktopTheme.Px(this, DesktopTheme.ControlHeight + DesktopTheme.Space8);

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        RowStyles[1].Height = EditorRowHeight;
        frame.MinimumSize = new Size(0, EditorRowHeight);
        PerformLayout();
    }

    // The editor has a fixed-height frame. Measuring the nested editor tree on
    // every pass through an auto-sized table does not change the row height.
    private (int Width, string Caption, Font Font, Padding Padding, int Dpi) measured;
    private int measuredHeight;
    public override Size GetPreferredSize(Size proposedSize)
    {
        if (Parent is not TableLayoutPanel || frame == null || hint != null || proposedSize.Width <= 1 || proposedSize.Width >= 32767)
            return base.GetPreferredSize(proposedSize);
        int width = Math.Max(1, proposedSize.Width - caption.Margin.Horizontal);
        var key = (width, caption.Text, caption.Font, caption.Padding, DeviceDpi);
        if (key != measured)
        {
            measured = key;
            measuredHeight = caption.GetPreferredSize(new Size(width, 0)).Height;
        }
        int height = measuredHeight + caption.Margin.Vertical;
        return new Size(proposedSize.Width, height + EditorRowHeight);
    }

    // The label as given ("폭 (m)") and the editor, for the generic analysis sheet (GenericAnalysisSheet).
    internal string FullLabel { get; private set; } = "";
    internal Control EditorControl => editor;
    internal void PulseOutline() => frame.PulseOutline();

    internal void AddInlineRestore(RoundedButton button)
    {
        frame.Restore = button;
        button.AutoSize = false;
        frame.Controls.Add(button);
        button.BringToFront();
    }

    internal void AddRestoreButton(RoundedButton button)
    {
        ColumnCount = 2;
        ColumnStyles.Clear();
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        SetColumnSpan(caption, 2);
        if (hint is not null) SetColumnSpan(hint, 2);
        Controls.Add(button, 1, 1);
    }

    internal void SetValidationMessage(string? message)
    {
        frame.Invalid = message is not null;
        frame.Invalidate();
        SetHint(message, validation: true);
    }

    internal void SetSupportingMessage(string? message) => SetHint(message, validation: false);

    private void SetHint(string? message, bool validation)
    {
        if (message is null && hint is null) return;
        if (hint is null)
        {
            hint = new Label { Dock = DockStyle.Top, AutoSize = true, UseMnemonic = false, Margin = new Padding(4, 4, 4, 4) };
            Controls.Add(hint, 0, 2);
            SetColumnSpan(hint, ColumnCount);
            void Fit() => hint.MaximumSize = new Size(Math.Max(1, Width - hint.Margin.Horizontal), 0);
            SizeChanged += (_, _) => Fit();
            Fit();
        }
        hint.ForeColor = DesktopTheme.CustomColors
            ? validation ? Color.Firebrick : DesktopTheme.Muted
            : SystemColors.WindowText;
        hint.AccessibleRole = validation ? AccessibleRole.Alert : AccessibleRole.StaticText;
        hint.Text = message ?? "";
        hint.Visible = message is not null;
    }

    internal void SetLabel(string label)
    {
        FullLabel = label;
        var start = label.LastIndexOf(" (", StringComparison.Ordinal);
        var unit = start >= 0 && label.EndsWith(')') ? label[(start + 2)..^1] : "";
        if (!Units.Contains(unit)) unit = "";
        caption.Text = unit.Length == 0 ? label : label[..start];
        // Key quantities (traffic volume, speed, width, time...) get a small pictogram before the caption.
        glyph = DesktopTheme.CustomColors && editor is not CheckBox ? Glyphs.ForQuantity(label) : null;
        caption.Padding = new Padding(glyph is null ? 0 : DesktopTheme.Px(caption, 24), 0, 0, 0);
        caption.Invalidate();
        editor.AccessibleName = editor is CheckBox ? editor.Text : label;
        frame.Unit = unit;
    }

    internal static ReferenceField Of(Control editor) => (ReferenceField)editor.Parent!.Parent!;

    internal static int? FramedComboHeightLimit(ComboBox combo) =>
        combo.Parent is FieldFrame frame ? frame.FrameBounds.Height : null;

    internal static Rectangle? FramedComboBounds(ComboBox combo) =>
        combo.Parent is FieldFrame frame ? combo.RectangleToClient(frame.RectangleToScreen(frame.EditorBounds)) : null;

    private sealed class FieldFrame : Panel
    {
        private readonly Control editor;
        internal RoundedButton? Restore { get; set; }
        private readonly Label unit = new() { AutoSize = true, UseMnemonic = false };
        private readonly MotionClock focus;
        private MotionClock? pulse;
        private bool focused;
        private double fromFocus;
        private (Rectangle Bounds, int Radius)? comboClip;
        private bool fittingEditor;

        internal FieldFrame(Control editor)
        {
            this.editor = editor;
            if (DesktopTheme.CustomColors && editor is ComboBox { DropDownStyle: not ComboBoxStyle.Simple })
            {
                editor.SizeChanged += (_, _) => FitComboClip();
                editor.LocationChanged += (_, _) => FitComboClip();
            }
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            focus = new MotionClock(Invalidate, animateTabs: true, owner: this);
            if (DesktopTheme.CustomColors)
            {
                if (editor is TextBox box) box.BorderStyle = BorderStyle.None;
                if (editor is TextBox or CheckBox or ComboBox)
                {
                    void Fill() => editor.BackColor = editor.Enabled ? DesktopTheme.Surface : DesktopTheme.DisabledFill;
                    editor.EnabledChanged += (_, _) => { Fill(); Parent?.Invalidate(Bounds); Invalidate(); };
                    Fill();
                }
                if (editor is UpDownBase numeric) numeric.BorderStyle = BorderStyle.None;
                unit.ForeColor = DesktopTheme.Muted;
                // The unit label takes the field's fill too: a disabled field showed "m" or "차로" on a white block
                // (user report 2026-12-01).
                void UnitFill() => unit.BackColor = editor.Enabled ? DesktopTheme.Surface : DesktopTheme.DisabledFill;
                editor.EnabledChanged += (_, _) => UnitFill();
                UnitFill();
            }
            editor.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            editor.Dock = DockStyle.None;
            Controls.Add(editor);
            Controls.Add(unit);
            Enter += (_, _) => SetFocus(true);
            Leave += (_, _) => SetFocus(false);
        }

        internal string Unit
        {
            set
            {
                unit.Text = value;
                unit.Visible = value.Length > 0;
                // The drop-down button belongs to the native combo's window. Resize
                // that window with the unit slot even while a parent layout is suspended.
                if (editor is ComboBox)
                {
                    unit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                    editor.Anchor = AnchorStyles.Top | AnchorStyles.Left |
                        (value.Length > 0 ? AnchorStyles.Right : AnchorStyles.None);
                }
                PerformLayout();
            }
        }

        private void SetFocus(bool value)
        {
            fromFocus = FocusRing;
            focused = value;
            focus.Start(MotionClock.Short);
            Invalidate();
        }

        private double FocusRing => fromFocus + ((focused ? 1d : 0d) - fromFocus) * focus.At(MotionClock.Short, 0, MotionClock.Out);

        internal void PulseOutline()
        {
            if (!Visible || !MotionClock.Allowed) return;
            pulse ??= new MotionClock(Invalidate, animateTabs: true, owner: this);
            pulse.Start(MotionClock.Normal);
            Invalidate();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (DesktopTheme.CustomColors && editor is ComboBox { DropDownStyle: not ComboBoxStyle.Simple } combo)
                NativeChrome.FitClosedComboHeight(combo);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (editor is null || unit is null || fittingEditor) return;
            fittingEditor = true;
            try
            {
                FitEditor();
            }
            finally
            {
                fittingEditor = false;
            }
        }

        private void FitEditor()
        {
            var inset = DesktopTheme.Px(this, DesktopTheme.Space8);
            // Compensate for the native text inset so the values start on the same line.
            var own = editor switch { ComboBox => 2, DateTimePicker => 3, _ => 1 };
            var left = Grouped ? 0 : DesktopTheme.Px(this, 14 - own);
            var unitSize = unit.Text.Length == 0 ? Size.Empty : unit.GetPreferredSize(Size.Empty);
            unit.Location = new Point(Width - DesktopTheme.Px(this, 16) - unitSize.Width,
                (Height - unitSize.Height) / 2 + DesktopTheme.Px(this, 2)); // grid-exempt: 네이티브 편집 영역 보정
            var editorRight = unitSize.IsEmpty ? ClientSize.Width : unit.Left;
            if (Restore is { } restore)
            {
                var side = DesktopTheme.Px(this, 24);
                editorRight -= side + DesktopTheme.Px(this, 8);
                restore.SetBounds(editorRight, (Height - side) / 2, side, side);
            }
            var width = Math.Max(1, editorRight - left - inset);
            var inner = EditorBounds;
            var combo = DesktopTheme.CustomColors && editor is ComboBox { DropDownStyle: not ComboBoxStyle.Simple } dropDown
                ? dropDown : null;
            var fillsEditorRow = combo is not null || editor is SurveyDateEditor or DateTimePicker;
            var height = combo is not null ? NativeChrome.FittedComboHeight(combo) :
                editor is DateTimePicker date ? Math.Min(inner.Height, date.PreferredHeight) : fillsEditorRow ? inner.Height :
                Math.Min(Height, editor.GetPreferredSize(new Size(width, Height)).Height);
            // Text and numeric edits sit slightly above the center of their line box.
            var nudge = editor is TextBox or UpDownBase ? DesktopTheme.Px(this, 2) : 0; // grid-exempt: 네이티브 편집 영역 보정
            var top = fillsEditorRow ? inner.Top + (inner.Height - height) / 2 :
                Math.Clamp((Height - height) / 2 + nudge, 0, Math.Max(0, Height - height));
            // Keep the time editor's vertical offset aligned with the date's text.
            // The native preferred height is used for its position only.
            var useTimeOffset = combo is SurveyTimeEditor && height == NativeChrome.ClosedComboHeight(combo);
            if (useTimeOffset && combo is not null)
                top = (Height - combo.PreferredHeight) / 2 + DesktopTheme.Px(this, 2); // grid-exempt: 네이티브 편집 영역 보정
            if (Grouped) width = Math.Max(1, Width - (unitSize.IsEmpty ? 0 : unitSize.Width + DesktopTheme.Px(this, 16)));
            editor.SetBounds(left, top, width, Math.Max(1, height));
            if (combo is not null)
            {
                if (!useTimeOffset)
                    combo.Top = inner.Top + (inner.Height - combo.Height) / 2;
                FitComboClip();
            }
            else if (comboClip is not null)
            {
                comboClip = null;
                editor.Region = null;
            }
        }

        private const int EditorInset = 2;
        internal Rectangle EditorBounds
        {
            get
            {
                var inset = DesktopTheme.Px(this, EditorInset);
                return Rectangle.Inflate(FrameBounds, -inset, -inset);
            }
        }

        internal Rectangle FrameBounds
        {
            get
            {
                var inset = DesktopTheme.Px(this, 3); // grid-exempt: 네이티브 편집 영역 보정
                var verticalPadding = DesktopTheme.Px(this, DesktopTheme.Space8);
                var height = Math.Clamp(ClientSize.Height - verticalPadding, 0, DesktopTheme.Px(this, DesktopTheme.ControlHeight));
                return new Rectangle(inset, (ClientSize.Height - height) / 2, Math.Max(0, ClientSize.Width - 2 * inset), height);
            }
        }
        internal bool Invalid { get; set; }

        private void FitComboClip()
        {
            // A native combo can be taller than the painted field, especially after DPI scaling.
            // Clip the closed child window inside the outline. Its popup is a separate native window.
            var bounds = EditorBounds;
            bounds.Offset(-editor.Left, -editor.Top);
            bounds.Intersect(editor.ClientRectangle);
            var radius = Math.Max(1, Math.Min(DesktopTheme.Px(this, DesktopTheme.Radius - EditorInset),
                Math.Min(bounds.Width, bounds.Height) / 2));
            if (comboClip == (bounds, radius)) return;
            comboClip = (bounds, radius);
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                var empty = new Region();
                empty.MakeEmpty();
                editor.Region = empty;
                return;
            }
            using var path = DesktopTheme.RoundedPath(bounds, radius);
            editor.Region = new Region(path);
        }

        // Several controls in one field ("조사시간": check box, start and end boxes) keep their own fields and
        // start on the caption's line; an outer field around them was hidden behind them except at its left end
        // and touched the check box (user request 2026-11-30).
        private bool Grouped => editor is Panel and not SurveyDateEditor or UserControl;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Grouped) return;
            if (!DesktopTheme.CustomColors)
            {
                if (ContainsFocus) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -1, -1));
                return;
            }
            var pulseProgress = pulse?.At(MotionClock.Normal, 0, MotionClock.InOut) ?? 1;
            var ring = pulseProgress < 1 ? Math.Max(FocusRing, Math.Sin(Math.PI * pulseProgress)) : FocusRing;
            var bounds = FrameBounds;
            if (ring > 0)
            {
                var halo = DesktopTheme.Blend(DesktopTheme.Background, DesktopTheme.AccentTint, ring);
                DesktopTheme.Round(e.Graphics, ClientRectangle, DesktopTheme.Px(this, DesktopTheme.Radius + 3), halo, halo);
            }
            var border = DesktopTheme.Blend(DesktopTheme.InputBorder, DesktopTheme.Accent, ring);
            if (Invalid) border = Color.Firebrick;
            if (FacilityInputError.HasInlineError(editor))
            {
                border = Color.Firebrick;
                bounds.Offset(FacilityInputError.OutlineOffset(editor), 0);
            }
            // A disabled field is filled grey as a whole, matching its box.
            DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(this, DesktopTheme.Radius),
                editor.Enabled ? DesktopTheme.Surface : DesktopTheme.DisabledFill, editor.Enabled ? border : DesktopTheme.DisabledBorder);
            // The unit sits in the field as muted text, without a divider line (user request 2026-11-30).
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                focus.Dispose();
                pulse?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
