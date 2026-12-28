using System.Globalization;

namespace Khcm.Desktop;

internal static class FacilityInputLayout
{
    internal static string WholeQuantity(double value) => value.ToString(
        double.IsFinite(value) && Math.Truncate(value) == value ? "N0" : "G", CultureInfo.CurrentCulture);

    internal static void GroupWholeQuantities(TextBox editor)
    {
        editor.Leave += (_, _) =>
        {
            var culture = CultureInfo.CurrentCulture;
            if (!long.TryParse(editor.Text, NumberStyles.Integer, culture, out var count)) return;
            var formatted = count.ToString("N0", culture);
            if (editor.Text != formatted) editor.Text = formatted;
        };
    }

    internal static void GroupWholeQuantities(DataGridView grid, params int[] columns)
    {
        grid.CellFormatting += (_, e) =>
        {
            if (!columns.Contains(e.ColumnIndex) || e.Value is not (double or int))
                return;
            var quantity = Convert.ToDouble(e.Value, CultureInfo.CurrentCulture);
            if (!double.IsFinite(quantity) || quantity != Math.Truncate(quantity)) return;
            e.Value = WholeQuantity(quantity);
            e.FormattingApplied = true;
        };
    }

    internal static Panel View(string title, int chapter, Control body)
    {
        return new Panel { Dock = DockStyle.Fill, Controls = { body, Heading(title, chapter) } };
    }

    internal static Label Heading(string title, int chapter)
    {
        var heading = new Label
        {
            Text = $"{title} · 2026 도로용량편람 제{chapter}장",
            Dock = DockStyle.Top,
            AutoSize = true,
            UseMnemonic = false,
        };
        DesktopTheme.StyleTitle(heading);
        return heading;
    }

    internal static RoundedGroupBox DiagramCard(Control diagram)
    {
        diagram.Dock = DockStyle.Fill;
        diagram.Margin = Padding.Empty;
        var card = new RoundedGroupBox { Text = "시설 개요", Margin = Padding.Empty, Dock = DockStyle.Top, Height = 176,
            MinimumSize = new Size(0, 176), Padding = new Padding(16, 16, 16, 4), Controls = { diagram } };
        void Fit()
        {
            var target = Math.Clamp(card.Width / 5, DesktopTheme.Px(card, 176), DesktopTheme.Px(card, 232));
            if (diagram is ConnectorSketch or WeavingSketch)
            {
                // Leave room for the full diagram, in addition to the group title and padding.
                var chromeHeight = card.ClientSize.Height - card.DisplayRectangle.Height;
                target = Math.Max(target, DesktopTheme.Px(card, 144) + chromeHeight);
            }
            // Auto-sized table rows budget the minimum, even when the docked diagram has no preferred height.
            if (card.MinimumSize.Height == target) return;
            card.MinimumSize = new Size(0, target);
            if (card.Height != target) card.Height = target;
        }
        card.SizeChanged += (_, _) => Fit();
        card.DpiChangedAfterParent += (_, _) => Fit();
        return card;
    }

    internal static TabControl Pages(TabControl sections, TabPage result, Control? diagram = null)
    {
        sections.TabPages.Remove(result);
        sections.Multiline = true;
        var input = new TabPage("입력") { Controls = { sections } };
        if (diagram is not null) input.Controls.Add(DiagramCard(diagram));
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.AddRange([input, result]);
        return tabs;
    }

    // The same pages behind the analysis table of the tool.
    internal static SectionTabs Pages(FacilityTableHost table, TabControl sections, TabPage result, Control? diagram = null)
    {
        var tabs = Pages(table.Page, sections, result, diagram);
        table.Attach(tabs);
        return tabs;
    }

    internal static SectionTabs Pages(TabPage sheet, TabControl sections, TabPage result, Control? diagram = null)
    {
        sections.TabPages.Remove(result);
        sections.Multiline = true;
        var input = new TabPage("상세 입력") { Controls = { sections } };
        if (diagram is not null) input.Controls.Add(DiagramCard(diagram));
        SectionTableView.PrepareDetailPage(input);
        var tabs = new SectionTabs { Dock = DockStyle.Fill };
        tabs.AddPages(sheet, input, result);
        return tabs;
    }

    internal static RoundedGroupBox GridCard(string title, Control grid) => new()
    {
        Text = title, Dock = DockStyle.Fill, Padding = new Padding(16, 8, 16, 4), Controls = { grid },
    };

    private static readonly Dictionary<int, (int Height, int Gap)> FieldSizes = new();

    internal static (int Height, int Gap) FieldSize(Control control)
    {
        var dpi = control.DeviceDpi;
        if (!FieldSizes.TryGetValue(dpi, out var size))
            FieldSizes[dpi] = size = (DesktopTheme.Px(control, DesktopTheme.ControlHeight),
                DesktopTheme.Px(control, DesktopTheme.Space4));
        return size;
    }

    internal sealed class FieldRows : TableLayoutPanel
    {
        protected override void OnLayout(LayoutEventArgs args)
        {
            base.OnLayout(args);
            if (!IsHandleCreated || !Visible || ColumnCount < 2) return;
            foreach (Control item in Controls)
            {
                if (item is not FieldLabel { Visible: true, Editor: { Visible: true } editor } label ||
                    editor.Parent != this) continue;
                // A native editor can snap to its final height after the table measures its cell.
                var shift = editor is TextBox or UpDownBase && DesktopTheme.CustomColors ? CenteredText.EditShift(editor) : 0;
                var top = editor.Top - shift + editor.Height / 2 - label.Height / 2;
                if (Math.Abs(label.Top - top) > 1) label.Top = top;
            }
        }
    }

    internal static TableLayoutPanel FormRows() => new FieldRows()
    {
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, Dock = DockStyle.Top,
        Padding = new Padding(4),
        ColumnStyles = { new ColumnStyle(SizeType.Percent, 49), new ColumnStyle(SizeType.Percent, 51), new ColumnStyle(SizeType.Absolute, 32) },
    };

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TableLayoutPanel, ToolTip> FieldTips = new();

    internal static Label AddField(TableLayoutPanel table, string caption, Control editor)
    {
        var shortCaption = caption switch
        {
            "현금 비율 · 거스름돈 없음 (%)" => "정액 현금 비율 (%)",
            "현금 비율 · 거스름돈 있음 (%)" => "거스름 현금 (%)",
            "최대부하 탑승인원 (정류장 자료가 없을 때)" => "최대부하 탑승인원",
            _ => caption,
        };
        var (height, gap) = FieldSize(table);
        var label = new FieldLabel
        {
            Editor = editor, Text = shortCaption, TextAlign = ContentAlignment.MiddleLeft, Anchor = AnchorStyles.Left | AnchorStyles.Right, AutoSize = false, AutoEllipsis = false, Margin = new Padding(4, gap, 8, gap),
            UseMnemonic = false,
            MinimumSize = editor is TextBox or UpDownBase or ComboBox
                ? new Size(0, height) : Size.Empty,
        };
        editor.AccessibleName = caption;
        editor.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        editor.Margin = new Padding(4, gap, 4, gap);
        if (editor is ComboBox combo && DesktopTheme.CustomColors) NativeChrome.PrepareComboList(combo);
        var row = table.Controls.OfType<Label>().Count();
        table.Controls.Add(label, 0, row);
        table.Controls.Add(editor, 1, row);
        if (editor is CheckBox { Text.Length: > 0 } check)
        {
            table.SetColumnSpan(check, 2);
            check.AutoEllipsis = false;
            check.AutoSize = true;
        }
        if (shortCaption != caption) label.AccessibleName = caption;
        label.MouseEnter += (_, _) =>
        {
            var flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            var clipped = TextRenderer.MeasureText(label.Text, label.Font, new Size(label.Width, int.MaxValue), flags).Height > label.Height;
            var fullCaption = label.AccessibleName ?? editor.AccessibleName;
            if (clipped || shortCaption != caption)
                FieldTips.GetValue(table, static host =>
                {
                    var tooltip = new MotionToolTip();
                    host.Disposed += (_, _) => tooltip.Dispose();
                    return tooltip;
                }).SetToolTip(label, fullCaption);
            else if (FieldTips.TryGetValue(table, out var tooltip))
                tooltip.SetToolTip(label, null);
        };
        return label;
    }

    internal static RoundedGroupBox FormCard(string title, Control rows) => new()
    {
        Text = title, AccessibleRole = AccessibleRole.Grouping, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Padding = new Padding(8, 8, 8, 4), Controls = { rows },
    };

    internal static RoundedGroupBox Fields(string title, params (string Label, Control Editor)[] items)
    {
        var rows = FormRows();
        rows.SuspendLayout();
        foreach (var (label, editor) in items) AddField(rows, label, editor);
        rows.ResumeLayout(true);
        var card = FormCard(title, rows);
        card.Dock = DockStyle.Top;
        return card;
    }

    internal static void SetField(Control editor, bool visible, string? caption = null)
    {
        var rows = (TableLayoutPanel)editor.Parent!;
        var label = (Label)rows.GetControlFromPosition(0, rows.GetRow(editor))!;
        if (caption is not null) label.Text = editor.AccessibleName = caption;
        label.Visible = editor.Visible = visible;
    }

    internal static long LabelTicks;

    private sealed class FieldLabel : Label
    {
        internal required Control Editor { get; init; }
        private string? caption;
        // Fixed percentage columns supply the width. Only the line count drives height.
        // Store metrics, never a reference to the editor or its disposable Font.
        private static readonly Dictionary<(string, string, float, FontStyle, int), int> widths = new();
        private int Measure(string value)
        {
            var key = (value, Font.Name, Font.SizeInPoints, Font.Style, DeviceDpi);
            if (widths.TryGetValue(key, out var width)) return width;
            if (widths.Count >= 2048) widths.Clear();
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            var result = widths[key] = TextRenderer.MeasureText(value, Font).Width;
            LabelTicks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
            return result;
        }

        private (string Caption, Font Font, int Width, int Dpi)? measured;
        private TableLayoutPanel? host;
        [System.Diagnostics.CodeAnalysis.AllowNull]
        public override string Text
        {
            get => base.Text;
            set
            {
                caption = value;
                Fit();
            }
        }

        protected override void OnParentChanged(EventArgs e)
        {
            if (host is not null) { host.SizeChanged -= HostSizeChanged; }
            host = Parent as TableLayoutPanel;
            if (host is not null) { host.SizeChanged += HostSizeChanged; }
            base.OnParentChanged(e);
            Fit();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            Fit();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            if (Editor is TextBox or UpDownBase or ComboBox)
                MinimumSize = new Size(0, FieldSize(this).Height);
            Fit();
        }

        private void HostSizeChanged(object? sender, EventArgs e) => Fit();

        private void Fit()
        {
            var text = caption ?? "";
            if (host is not { ClientSize.Width: > 0 } rows)
            {
                measured = null;
                base.Text = text;
                return;
            }
            // Wrap at word boundaries, keeping the parenthesized unit together.
            var available = rows.ClientSize.Width - rows.Padding.Horizontal;
            var width = Math.Max(1, (int)((available - DesktopTheme.Px(rows, 32)) * .49)
                - Margin.Horizontal);
            var key = (text, Font, width, DeviceDpi);
            if (measured == key) return;
            measured = key;
            var unit = text.EndsWith(')') ? text.LastIndexOf(" (", StringComparison.Ordinal) : -1;
            var words = (unit < 0 ? text : text[..unit]).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
            if (unit >= 0) words.Add(text[(unit + 1)..]);
            var lines = new List<string>();
            var line = "";
            foreach (var word in words)
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && Measure(next) > width)
                {
                    lines.Add(line);
                    line = word;
                }
                else line = next;
            }
            lines.Add(line);
            var layout = string.Join("\n", lines);
            // Budget the 32px editor plus the row margins even before its native handle
            // has been created. Hidden fields still collapse with the auto-sized row.
            var minimum = MinimumSize.Height;
            var maximum = new Size(width, Math.Max(minimum, Math.Max(2, lines.Count) * Font.Height + 4));
            if (MaximumSize != maximum) MaximumSize = maximum;
            var needed = Math.Max(minimum, Math.Max(1, lines.Count) * Font.Height + 2);
            if (Height != needed) Height = needed;
            if (base.Text != layout) base.Text = layout;
        }
    }

    internal static void RegisterNumericDefaults(Control root)
    {
        var tip = new MotionToolTip();
        root.Disposed += (_, _) => tip.Dispose();
        var editors = DesktopTheme.Descendants(root).OfType<NumericUpDown>().ToArray();
        var tables = editors.Select(c => c.Parent).OfType<TableLayoutPanel>().Distinct().ToArray();
        foreach (var table in tables) table.SuspendLayout();
        foreach (var editor in editors)
        {
            if (editor.Parent is not TableLayoutPanel rows || rows.ColumnCount != 3 ||
                rows.GetColumn(editor) != 1 || rows.GetControlFromPosition(0, rows.GetRow(editor)) is not Label) continue;
            var defaultValue = editor.Value;
            var icon = Glyphs.Bitmap("refresh", 17, DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.ControlText);
            var reset = new RoundedButton
            {
                Image = icon, AccessibleName = $"{editor.AccessibleName} 기본값으로",
                Size = new Size(32, 32), Margin = new Padding(4), Anchor = AnchorStyles.None, Visible = false,
            };
            rows.Controls.Add(reset, 2, rows.GetRow(editor));
            tip.SetToolTip(reset, "기본값으로");
            MotionClock? motion = null;
            System.Windows.Forms.Timer? staticFlash = null;
            Color? originalFill = null;
            var rotating = false;
            reset.Disposed += (_, _) =>
            {
                icon.Dispose();
                motion?.Dispose();
                staticFlash?.Dispose();
            };
            void Update() => reset.Visible = editor.Visible && editor.Enabled && (rotating || editor.Value != defaultValue)
                && defaultValue >= editor.Minimum && defaultValue <= editor.Maximum;
            void FinishFlash()
            {
                staticFlash?.Stop();
                if (originalFill is Color fill) editor.BackColor = fill;
                originalFill = null;
                rotating = false;
                reset.ImageRotation = 0;
                reset.TabStop = true;
                Update();
            }
            void Frame()
            {
                if (!rotating) return;
                var progress = motion!.At(MotionClock.Normal, 0, MotionClock.Out);
                if (progress >= 1 || editor.Value != defaultValue || !editor.Visible || !editor.Enabled)
                {
                    FinishFlash();
                    return;
                }
                reset.ImageRotation = 360f * (float)progress;
                editor.BackColor = DesktopTheme.Blend(DesktopTheme.AccentTint, originalFill!.Value, progress);
                reset.Invalidate();
            }
            reset.Click += (_, _) =>
            {
                if (editor.Value == defaultValue) return;
                FinishFlash();
                rotating = MotionClock.Allowed;
                editor.Value = defaultValue;
                editor.Focus();
                if (!DesktopTheme.CustomColors) return;
                originalFill = editor.BackColor;
                editor.BackColor = DesktopTheme.AccentTint;
                if (rotating)
                {
                    reset.TabStop = false;
                    motion ??= new MotionClock(Frame, animateTabs: true, owner: editor);
                    motion.Start(MotionClock.Normal);
                    Frame();
                    return;
                }
                if (staticFlash is null)
                {
                    staticFlash = new System.Windows.Forms.Timer { Interval = MotionClock.Normal };
                    staticFlash.Tick += (_, _) => FinishFlash();
                }
                staticFlash.Start();
            };
            editor.ValueChanged += (_, _) => Update();
            editor.VisibleChanged += (_, _) => Update();
            editor.EnabledChanged += (_, _) => Update();
            Update();
        }
        foreach (var table in tables) table.ResumeLayout(true);
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DataGridView, object> InputGrids = new();

    internal static void InputGrid(DataGridView grid)
    {
        if (InputGrids.TryGetValue(grid, out _)) return;
        InputGrids.Add(grid, grid);
        grid.Enter += (_, _) => grid.Invalidate();
        grid.Leave += (_, _) => grid.Invalidate();
    }

    internal static bool IsInputGrid(DataGridView grid) => InputGrids.TryGetValue(grid, out _);

    internal static void PrepareInputs(Control tool)
    {
        NameHints(tool);
        foreach (var grid in DesktopTheme.Descendants(tool).OfType<DataGridView>().Where(grid => !grid.ReadOnly))
            InputGrid(grid);
        foreach (var number in DesktopTheme.Descendants(tool).OfType<NumericUpDown>())
            NativeChrome.MarkFacilityNumber(number);
    }

    private static void NameHints(Control tool)
    {
        var names = DesktopTheme.Descendants(tool).OfType<TextBox>()
            .Where(box => box.AccessibleName is "노선명" or "결합부 명칭" or "구간명" or "시설 명칭" or "도로명")
            .ToArray();
        if (names.Length == 0) return;
        var tooltip = new MotionToolTip();
        tool.Disposed += (_, _) => tooltip.Dispose();
        foreach (var name in names)
        {
            name.MouseEnter += (_, _) => tooltip.SetToolTip(name,
                TextRenderer.MeasureText(name.Text, name.Font).Width > name.ClientSize.Width ? name.Text : null);
        }
    }

    internal static Panel Cards(params Control[] cards) =>
        new() { Dock = DockStyle.Fill, AutoScroll = true, Controls = { CardFlow(cards) } };

    internal static Panel CardFlow(params Control[] cards)
    {
        var flow = new CardColumns { Dock = DockStyle.Top, Margin = Padding.Empty };
        flow.SuspendLayout();
        foreach (var card in cards)
        {
            card.Dock = DockStyle.None;
            card.Margin = Padding.Empty;
            flow.Controls.Add(card);
        }
        flow.ResumeLayout();
        return flow;
    }

    // Keep creation and tab order while stacking the next card in the shortest column.
    internal sealed class CardColumns : Panel
    {
        private bool arranging;
        private (int Width, int Dpi) arrangedAt;

        protected override void OnLayout(LayoutEventArgs e)
        {
            if (arranging) return;
            arranging = true;
            try
            {
                base.OnLayout(e);
                if (!Visible || ClientSize.Width < 1) return;
                var cards = Controls.Cast<Control>().Where(c => c.Visible).ToArray();
                if (cards.Length == 0) { Height = 0; return; }
                var gap = DesktopTheme.Px(this, 8);
                int columns = Math.Clamp(ClientSize.Width / DesktopTheme.Px(this, 302), 1, Math.Min(3, cards.Length));
                var bottoms = new int[columns];
                foreach (var card in cards)
                {
                    int column = Array.IndexOf(bottoms, bottoms.Min());
                    int Edge(int n) => n * (ClientSize.Width + gap) / columns;
                    int width = Edge(column + 1) - Edge(column) - gap;
                    if (card.MinimumSize.Width != width)
                    {
                        card.MinimumSize = Size.Empty;
                        card.MaximumSize = new Size(width, 0);
                        card.MinimumSize = new Size(width, 0);
                    }
                    card.SetBounds(Edge(column), bottoms[column], width, card.GetPreferredSize(new Size(width, 0)).Height);
                    bottoms[column] = card.Bottom + gap;
                }
                Height = bottoms.Max() - gap;
                arrangedAt = (ClientSize.Width, DeviceDpi);
            }
            finally { arranging = false; }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible && arrangedAt != (ClientSize.Width, DeviceDpi)) PerformLayout();
        }
    }
}

// Keep the editor's range, increment and underlying decimal value while omitting padding in its display.
internal sealed class FacilityNumberInput(bool trimDecimalPadding) : NumericUpDown
{
    protected override void OnCreateControl()
    {
        base.OnCreateControl();
        foreach (var text in Controls.OfType<TextBox>())
        {
            text.MouseClick -= SelectValue;
            text.MouseClick += SelectValue;
        }
    }

    private static void SelectValue(object? sender, MouseEventArgs e) => ((TextBox)sender!).SelectAll();

    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        Select(0, Text.Length);
    }

    protected override void UpdateEditText()
    {
        base.UpdateEditText();
        if (!trimDecimalPadding) return;
        var format = ThousandsSeparator ? "#,##0" : "0";
        if (DecimalPlaces > 0) format += "." + new string('#', DecimalPlaces);
        var display = Value.ToString(format, System.Globalization.CultureInfo.CurrentCulture);
        if (Text == display) return;
        ChangingText = true;
        Text = display;
    }
}
