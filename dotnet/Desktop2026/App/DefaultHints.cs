using System.Globalization;

namespace Khcm.Desktop;

// "(기본값)" after a value that is still the default (user request 2026-11-30). The default of a field is the
// value a new analysis starts with, read once when the analysis window is created (before any file is opened).
// Zero starting values (volumes, counts to fill in) are inputs, not defaults, and get no mark. The mark is a
// muted label inside the box after the text; it hides when the value changes or does not fit.
internal static class DefaultHints
{
    private const string InlineHintName = "inlineDefaultHint";
    internal static void Record(Control root)
    {
        if (!DesktopTheme.CustomColors) return;
        foreach (var control in DesktopTheme.Descendants(root).ToArray())
        {
            switch (control)
            {
                case UpDownBase spin when spin.Controls.Count > 1 && spin.Controls[1] is TextBox inner:
                    Attach(inner, () => spin.Text);
                    break;
                case TextBox box when box.Parent is not UpDownBase && !box.Multiline && !box.ReadOnly &&
                    box is not DataGridViewTextBoxEditingControl && box.TextAlign == HorizontalAlignment.Left &&
                    !box.Controls.ContainsKey(InlineHintName):
                    Action<bool>? fallback = box.AccessibleName == "PHF" && box.Parent?.Parent is ReferenceField frame
                        ? show => frame.SetSupportingMessage(show ? "(기본값)" : null) : null;
                    Attach(box, () => box.Text, fallback);
                    break;
            }
        }
    }

    internal static void RecordField(Control field)
    {
        if (!DesktopTheme.CustomColors) return;
        Action<bool>? fallback = null;
        if (field.Parent is TableLayoutPanel rows && rows.GetControlFromPosition(0, rows.GetRow(field)) is Label label)
        {
            var caption = field.AccessibleName ?? label.Text;
            fallback = show => label.Text = show ? $"{caption} (기본값)" : caption;
        }
        if (field is UpDownBase spin && spin.Controls.OfType<TextBox>().FirstOrDefault() is { } inner)
            Attach(inner, () => spin.Text, fallback);
        else if (field is TextBox box)
            Attach(box, () => box.Text, fallback);
    }

    internal static RoundedButton TextReset(TextBox editor, string defaultText)
    {
        var icon = Glyphs.Bitmap("refresh", 17, DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.ControlText);
        var tip = new MotionToolTip();
        var reset = new RoundedButton
        {
            Image = icon, AccessibleName = $"{editor.AccessibleName} 기본값으로",
            Size = new Size(32, 32), Margin = new Padding(4), Anchor = AnchorStyles.None,
        };
        tip.SetToolTip(reset, "기본값으로");
        reset.Disposed += (_, _) => { icon.Dispose(); tip.Dispose(); };
        var standard = double.Parse(defaultText, CultureInfo.CurrentCulture);
        void Update() => reset.Visible = editor.Enabled &&
            (!double.TryParse(editor.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var value) || value != standard);
        reset.Click += (_, _) =>
        {
            editor.Text = defaultText;
            editor.Focus();
        };
        editor.TextChanged += (_, _) => Update();
        editor.EnabledChanged += (_, _) => Update();
        Update();
        return reset;
    }

    internal static void RecordInline(TextBox editor, string defaultText)
    {
        if (DesktopTheme.CustomColors) Attach(editor, () => editor.Text, explicitDefault: defaultText);
    }

    private static void Attach(TextBox box, Func<string> current, Action<bool>? showFallback = null, string? explicitDefault = null)
    {
        var start = (explicitDefault ?? current()).Trim();
        if (!double.TryParse(start, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var standard) ||
            !double.IsFinite(standard) || standard == 0) return;
        var hint = new Label
        {
            Name = explicitDefault is null ? "" : InlineHintName,
            Text = "(기본값)", AutoSize = true, UseMnemonic = false, ForeColor = DesktopTheme.Muted, Cursor = Cursors.IBeam,
            BackColor = box.BackColor, AccessibleRole = AccessibleRole.StaticText,
        };
        box.Controls.Add(hint);
        hint.Click += (_, _) => box.Focus();
        var initialized = false;
        var showingFallback = false;
        var target = 0d;
        var from = 0d;
        MotionClock? motion = null;
        double Opacity() => from + (target - from) * (motion?.At(MotionClock.Short, 0, MotionClock.Out) ?? 1);
        void Draw()
        {
            var opacity = Opacity();
            hint.ForeColor = DesktopTheme.Blend(hint.BackColor, DesktopTheme.Muted, opacity);
            hint.Visible = opacity > 0 || target > 0;
        }
        hint.Disposed += (_, _) => motion?.Dispose();

        void Update(object? sender, EventArgs e)
        {
            var text = current().Trim();
            var same = double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var value) &&
                (explicitDefault is not null ? value == standard : Math.Abs(value - standard) <= Math.Abs(standard) * 1e-12);
            var used = TextRenderer.MeasureText(box.Text, box.Font).Width;
            var size = hint.PreferredSize;
            var gap = DesktopTheme.Px(box, 8);
            var fits = used + gap + size.Width <= box.ClientSize.Width;
            var next = same && fits ? 1d : 0d;
            if (!initialized || !box.Visible || !fits || !MotionClock.Allowed || explicitDefault is not null && !same)
            {
                initialized = true;
                from = target = next;
            }
            else if (next != target)
            {
                from = Opacity();
                target = next;
                motion ??= new MotionClock(Draw, animateTabs: true, owner: box, sampleInCapture: true);
                motion.Start(MotionClock.Short);
            }
            hint.BackColor = box.BackColor;
            hint.Location = new Point(Math.Min(box.ClientSize.Width - size.Width, used + gap), Math.Max(0, (box.ClientSize.Height - size.Height) / 2));
            box.AccessibleDescription = same ? "기본값" : null;
            Draw();
            var fallback = same && !fits;
            if (showFallback is not null && showingFallback != fallback)
            {
                showingFallback = fallback;
                showFallback(fallback);
            }
        }
        box.TextChanged += Update;
        box.Resize += Update;
        box.FontChanged += Update;
        box.BackColorChanged += Update;
        Update(null, EventArgs.Empty);
    }
}
