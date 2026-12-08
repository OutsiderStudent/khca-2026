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

    internal static TabControl Pages(TabControl sections, TabPage result, Control? diagram = null)
    {
        sections.TabPages.Remove(result);
        sections.Multiline = true;
        var input = new TabPage("입력") { Controls = { sections } };
        if (diagram is not null)
        {
            var card = new RoundedGroupBox
            {
                Text = "시설 개요", Dock = DockStyle.Top, Height = 234, Padding = new Padding(14, 24, 14, 8),
                Controls = { diagram },
            };
            diagram.Dock = DockStyle.Fill;
            input.Controls.Add(card);
            void FitDiagram() => card.Height = DesktopTheme.Px(input, input.ClientSize.Height < 510 ? 116 : 198);
            input.ClientSizeChanged += (_, _) => FitDiagram();
            FitDiagram();
        }
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.AddRange([input, result]);
        return tabs;
    }

    internal static RoundedGroupBox GridCard(string title, Control grid) => new()
    {
        Text = title, Dock = DockStyle.Fill, Padding = new Padding(12, 24, 12, 8), Controls = { grid },
    };

    internal static TableLayoutPanel FormRows() => new()
    {
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, Dock = DockStyle.Top,
        Padding = new Padding(5),
        ColumnStyles = { new ColumnStyle(SizeType.Percent, 48), new ColumnStyle(SizeType.Percent, 52), new ColumnStyle(SizeType.AutoSize) },
    };

    internal static Label AddField(TableLayoutPanel table, string caption, Control editor)
    {
        var label = new Label
        {
            Text = caption, Anchor = AnchorStyles.Left, AutoSize = true, Margin = new Padding(3, 5, 8, 5),
            UseMnemonic = false,
        };
        editor.AccessibleName = caption;
        editor.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        var row = table.Controls.OfType<Label>().Count();
        table.Controls.Add(label, 0, row);
        table.Controls.Add(editor, 1, row);
        return label;
    }

    internal static RoundedGroupBox FormCard(string title, Control rows) => new()
    {
        Text = title, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Padding = new Padding(10, 24, 10, 8), Controls = { rows },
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

    internal static void RegisterNumericDefaults(Control root)
    {
        foreach (var editor in DesktopTheme.Descendants(root).OfType<NumericUpDown>().ToArray())
        {
            if (editor.Value == 0 || editor.Parent is not TableLayoutPanel rows || rows.ColumnCount != 3 ||
                rows.GetColumn(editor) != 1 || rows.GetControlFromPosition(0, rows.GetRow(editor)) is not Label) continue;
            var defaultValue = editor.Value;
            var reset = new RoundedButton
            {
                Text = "↶", AccessibleName = $"{editor.AccessibleName} 기본값으로",
                Size = new Size(28, 28), Margin = new Padding(2), Visible = false,
            };
            rows.Controls.Add(reset, 2, rows.GetRow(editor));
            var tip = new ToolTip();
            tip.SetToolTip(reset, "기본값으로");
            reset.Disposed += (_, _) => tip.Dispose();
            void Update() => reset.Visible = editor.Visible && editor.Enabled && editor.Value != defaultValue
                && defaultValue >= editor.Minimum && defaultValue <= editor.Maximum;
            reset.Click += (_, _) => { editor.Value = defaultValue; editor.Focus(); };
            editor.ValueChanged += (_, _) => Update();
            editor.VisibleChanged += (_, _) => Update();
            editor.EnabledChanged += (_, _) => Update();
            Update();
        }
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
