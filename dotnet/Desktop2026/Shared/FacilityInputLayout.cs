namespace Khcm.Desktop;

internal static class FacilityInputLayout
{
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
            Height = 42,
            Padding = new Padding(15, 10, 0, 0),
        };
        DesktopTheme.StyleTitle(heading);
        return heading;
    }

    internal static RoundedGroupBox DiagramCard(Control diagram)
    {
        diagram.Dock = DockStyle.Fill;
        return new RoundedGroupBox { Text = "시설 개요", Dock = DockStyle.Top, Height = 156,
            Padding = new Padding(10, 12, 10, 4), Controls = { diagram } };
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

    internal static RoundedGroupBox GridCard(string title, Control grid) => new()
    {
        Text = title, Dock = DockStyle.Fill, Padding = new Padding(12, 10, 12, 3), Controls = { grid },
    };

    internal static TableLayoutPanel FormRows() => new()
    {
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, Dock = DockStyle.Top,
        Padding = new Padding(3),
        ColumnStyles = { new ColumnStyle(SizeType.Percent, 49), new ColumnStyle(SizeType.Percent, 51), new ColumnStyle(SizeType.Absolute, 32) },
    };

    internal static Label AddField(TableLayoutPanel table, string caption, Control editor)
    {
        var label = new FieldLabel
        {
            Text = caption, Anchor = AnchorStyles.Left, AutoSize = true, Margin = new Padding(3, 5, 8, 5),
            UseMnemonic = false, MinimumSize = editor is NumericUpDown ? new Size(0, DesktopTheme.Px(table, 30)) : Size.Empty,
        };
        void FitLabel() => label.MaximumSize = new Size(Math.Max(1, (int)((table.ClientSize.Width
            - table.Padding.Horizontal - DesktopTheme.Px(table, 32)) * .49) - label.Margin.Horizontal), 0);
        table.SizeChanged += (_, _) => FitLabel();
        editor.AccessibleName = caption;
        editor.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        var row = table.Controls.OfType<Label>().Count();
        table.Controls.Add(label, 0, row);
        table.Controls.Add(editor, 1, row);
        return label;
    }

    internal static RoundedGroupBox FormCard(string title, Control rows) => new()
    {
        Text = title, AccessibleRole = AccessibleRole.Grouping, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Padding = new Padding(10, 10, 10, 3), Controls = { rows },
    };

    internal static RoundedGroupBox Fields(string title, params (string Label, Control Editor)[] items)
    {
        var rows = FormRows();
        foreach (var (label, editor) in items) AddField(rows, label, editor);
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

    private sealed class FieldLabel : Label
    {
        private const TextFormatFlags Flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        private int LineHeight => Font.Height + 1;

        public override Size GetPreferredSize(Size proposedSize)
        {
            var available = MaximumSize.Width > 0 ? MaximumSize.Width : int.MaxValue;
            if (proposedSize.Width > 0) available = Math.Min(available, proposedSize.Width);
            var lines = Lines(available);
            return new Size(Math.Min(available, lines.Max(Measure) + 1), Math.Max(MinimumSize.Height, LineHeight * lines.Count));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var lines = Lines(ClientSize.Width);
            var top = Math.Max(0, (ClientSize.Height - lines.Count * LineHeight) / 2);
            foreach (var line in lines)
            {
                TextRenderer.DrawText(e.Graphics, line, Font, new Rectangle(0, top, ClientSize.Width, LineHeight),
                    Enabled ? ForeColor : SystemColors.GrayText, Flags | TextFormatFlags.EndEllipsis);
                top += LineHeight;
            }
        }

        private int Measure(string text) => TextRenderer.MeasureText(text, Font, Size.Empty, Flags).Width;

        private List<string> Lines(int width)
        {
            var unit = Text.EndsWith(')') ? Text.LastIndexOf(" (", StringComparison.Ordinal) : -1;
            var words = (unit < 0 ? Text : Text[..unit]).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
            if (unit >= 0) words.Add(Text[(unit + 1)..]);
            var lines = new List<string>();
            var current = "";
            foreach (var word in words)
            {
                var next = current.Length == 0 ? word : $"{current} {word}";
                if (current.Length == 0 || Measure(next) <= width) current = next;
                else { lines.Add(current); current = word; }
            }
            lines.Add(current);
            return lines;
        }
    }

    internal static void RegisterNumericDefaults(Control root)
    {
        var tip = new ToolTip();
        root.Disposed += (_, _) => tip.Dispose();
        foreach (var editor in DesktopTheme.Descendants(root).OfType<NumericUpDown>().ToArray())
        {
            if (editor.Parent is not TableLayoutPanel rows || rows.ColumnCount != 3 ||
                rows.GetColumn(editor) != 1 || rows.GetControlFromPosition(0, rows.GetRow(editor)) is not Label) continue;
            var defaultValue = editor.Value;
            var icon = Glyphs.Bitmap("refresh", 17, DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.ControlText);
            var reset = new RoundedButton
            {
                Image = icon, AccessibleName = $"{editor.AccessibleName} 기본값으로",
                Size = new Size(27, 27), Margin = new Padding(2), Anchor = AnchorStyles.None, Visible = false,
            };
            rows.Controls.Add(reset, 2, rows.GetRow(editor));
            tip.SetToolTip(reset, "기본값으로");
            reset.Disposed += (_, _) => icon.Dispose();
            void Update() => reset.Visible = editor.Visible && editor.Enabled && editor.Value != defaultValue
                && defaultValue >= editor.Minimum && defaultValue <= editor.Maximum;
            reset.Click += (_, _) => { editor.Value = defaultValue; editor.Focus(); };
            editor.ValueChanged += (_, _) => Update();
            editor.VisibleChanged += (_, _) => Update();
            editor.EnabledChanged += (_, _) => Update();
            Update();
        }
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
        foreach (var grid in DesktopTheme.Descendants(tool).OfType<DataGridView>().Where(grid => !grid.ReadOnly))
            InputGrid(grid);
        foreach (var number in DesktopTheme.Descendants(tool).OfType<NumericUpDown>())
            NativeChrome.MarkFacilityNumber(number);
    }

    internal static Panel Cards(params Control[] cards) =>
        new() { Dock = DockStyle.Fill, AutoScroll = true, Controls = { CardFlow(cards) } };

    internal static FlowLayoutPanel CardFlow(params Control[] cards)
    {
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(8), WrapContents = true,
        };
        foreach (var card in cards)
        {
            card.Dock = DockStyle.None;
            card.Margin = new Padding(4);
            flow.Controls.Add(card);
        }

        void Fit()
        {
            // Reserve the scrollbar gutter at every width so wrapped rows stay stable as cards change.
            var available = flow.ClientSize.Width - flow.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth;
            if (available <= 0) return;
            var columns = Math.Clamp(available / DesktopTheme.Px(flow, 302), 1, 3);
            foreach (var card in cards)
            {
                var width = Math.Max(1, available / columns - card.Margin.Horizontal);
                if (width == card.MinimumSize.Width) continue;
                card.MinimumSize = Size.Empty;
                card.MaximumSize = new Size(width, 0);
                card.MinimumSize = new Size(width, 0);
                card.Width = width;
            }
        }
        flow.ClientSizeChanged += (_, _) => Fit();
        Fit();
        return flow;
    }
}
