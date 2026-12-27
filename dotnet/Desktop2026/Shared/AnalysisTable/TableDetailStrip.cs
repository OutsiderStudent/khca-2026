namespace Khcm.Desktop;

// Sample is the widest usual value. Rule draws a line before the field.
internal sealed record DetailField(string Key, string Name, string Unit, string Sample, string[] Choices, bool Rule);

// The line whose detail values a strip edits.
internal interface IDetailLine
{
    string Own(string key);
    string Applied(string key);
    bool Uses(string key);
    void Commit(string key, Control editor, string text);
    void ApplyToChecked();
    void Reset();
    void Leave();
}

// The detail values that open under a line of a table. A strip that is too narrow for every field is read in pages.
internal sealed class TableDetailStrip : Panel
{
    private sealed class BufferedPanel : Panel
    {
        internal BufferedPanel() { DoubleBuffered = true; BackColor = TablePaint.OptionFill; }
    }

    // An arrow hides at the last page. If it held the focus, the first box would take it and scroll the strip back.
    private sealed class ArrowButton : RoundedButton
    {
        private readonly ArrowDirection direction;

        internal ArrowButton(ArrowDirection direction)
        {
            this.direction = direction;
            SetStyle(ControlStyles.Selectable, false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            DesktopTheme.Chevron(e.Graphics, this, new Rectangle(0, 0, Width - 1, Height - 1), direction, DesktopTheme.Text);
        }
    }

    // The native placeholder disappears with the focus, exactly when the value in use matters most.
    private sealed class ValueBox : TextBox
    {
        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 0x000F || !Focused || TextLength > 0 || PlaceholderText.Length == 0) return;
            using var g = Graphics.FromHwnd(Handle);
            TextRenderer.DrawText(g, PlaceholderText, Font, ClientRectangle, DesktopTheme.Muted, BackColor,
                TextFormatFlags.Right | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
    }

    private sealed record Label(DetailField Field, Rectangle Caption, Rectangle Frame, bool Direct);

    private readonly IDetailLine line;
    private readonly DetailField[] fields;
    private readonly Dictionary<string, Control> inputs = [];
    private readonly List<Label> labels = [];
    private readonly BufferedPanel viewport = new(), content = new();
    private readonly ArrowButton back = new(ArrowDirection.Left) { AccessibleName = "앞쪽 상세값", TabStop = false };
    private readonly ArrowButton forward = new(ArrowDirection.Right) { AccessibleName = "뒤쪽 상세값", TabStop = false };
    private readonly RoundedButton apply, reset = new() { Text = "기본값으로" };
    // A button of one tool after the fields, such as a list to choose a value from.
    private RoundedButton? more;
    private int first, limit;

    internal TableDetailStrip(IDetailLine line, DetailField[] fields, string unit)
    {
        this.line = line;
        this.fields = fields;
        apply = new() { Text = $"체크한 {unit}에도 적용" };
        DoubleBuffered = true;
        BackColor = TablePaint.OptionFill;
        viewport.Controls.Add(content);
        Controls.AddRange([viewport, back, forward]);
        content.Paint += PaintFields;
        back.Click += (_, _) =>
        {
            var last = first;
            while (first > 0 && Fits(first - 1, last - 1, true)) first--;
            if (first == last && first > 0) first--;
            ShowFields();
        };
        forward.Click += (_, _) => { first = LastShown() + 1; ShowFields(); };
        for (var i = 0; i < fields.Length; i++)
        {
            var field = fields[i];
            Control editor;
            if (field.Choices.Length > 0)
            {
                var button = new RoundedButton();
                button.Click += (_, _) => ShowChoices(field, button);
                button.KeyDown += (_, e) => { if (e.Alt && e.KeyCode == Keys.Down) { e.SuppressKeyPress = true; ShowChoices(field, button); } };
                editor = button;
            }
            else
            {
                var text = new ValueBox { BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Right };
                text.Enter += (_, _) => text.SelectAll();
                text.Leave += (_, _) => line.Commit(field.Key, text, text.Text);
                text.KeyDown += (_, e) =>
                {
                    if (e.KeyCode == Keys.Escape) text.Text = line.Own(field.Key);
                    if (e.KeyCode is Keys.Escape or Keys.Enter) { e.SuppressKeyPress = true; line.Leave(); }
                };
                editor = text;
            }
            editor.TabIndex = i;
            editor.AccessibleName = field.Name;
            inputs.Add(field.Key, editor);
            content.Controls.Add(editor);
            editor.Enter += (_, _) => Reveal(editor);
        }
        apply.TabIndex = 100;
        reset.TabIndex = 101;
        apply.Click += (_, _) => line.ApplyToChecked();
        reset.Click += (_, _) => line.Reset();
        Controls.AddRange([apply, reset]);
    }

    internal void FocusField(string key) { if (inputs.TryGetValue(key, out var editor)) editor.Focus(); }

    internal void Offer(string text, Action<Button> chosen)
    {
        more = new RoundedButton { Text = text, TabIndex = 99 };
        more.Click += (_, _) => chosen(more);
        Controls.Add(more);
    }

    private int P(int value) => DesktopTheme.Px(Parent ?? this, value);
    internal bool Pending => inputs.Any(pair => pair.Value is TextBox { Focused: true } box && box.Text != line.Own(pair.Key));
    internal bool Editing => inputs.Values.Any(control => control is TextBox && control.Focused);

    internal void Commit()
    {
        foreach (var (key, editor) in inputs)
            if (editor is TextBox { Focused: true } box) line.Commit(key, box, box.Text);
    }

    protected override bool ProcessDialogKey(Keys keyData)
    {
        if ((keyData & Keys.KeyCode) == Keys.Tab && !keyData.HasFlag(Keys.Control))
        {
            var current = inputs.Values.Concat(more is null ? [apply, reset] : [more, apply, reset]).FirstOrDefault(control => control.Focused);
            if (!SelectNextControl(current, !keyData.HasFlag(Keys.Shift), true, true, false)) line.Leave();
            return true;
        }
        if (keyData == Keys.Enter && Controls.OfType<Button>().Concat(inputs.Values.OfType<Button>()).FirstOrDefault(button => button.Focused) is { } pressed)
        {
            pressed.PerformClick();
            return true;
        }
        return base.ProcessDialogKey(keyData);
    }

    private void ShowChoices(DetailField field, Button button)
    {
        var menu = MenuRenderer.Context();
        menu.MinimumSize = new Size(button.Width, 0);
        foreach (var label in field.Choices.Prepend("기본값"))
        {
            var value = label == "기본값" ? "" : label;
            menu.Items.Add(new ToolStripMenuItem(value.Length > 0 ? label + field.Unit : label, null, (_, _) => line.Commit(field.Key, button, value)) { Checked = line.Own(field.Key) == value });
        }
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(button, 0, button.Height);
    }

    // Whole fields only: a page starts at a field name and ends after a value box.
    private bool Fits(int from, int to, bool more)
    {
        var room = limit - P(4) - (from > 0 ? P(36) : 0) - (more || to < labels.Count - 1 ? P(36) : 0);
        return labels[to].Frame.Right - labels[from].Caption.Left + P(5) <= room;
    }

    private int LastShown()
    {
        if (Fits(first, labels.Count - 1, false)) return labels.Count - 1;
        var last = first;
        while (last < labels.Count - 1 && Fits(first, last + 1, false)) last++;
        return last;
    }

    private void ShowFields()
    {
        if (labels.Count == 0) return;
        first = Math.Clamp(first, 0, labels.Count - 1);
        while (first > 0 && Fits(first - 1, labels.Count - 1, false)) first--; // no empty room after the last field
        int last = LastShown(), left = first > 0 ? P(36) : 0;
        int start = labels[first].Caption.Left - P(4), width = labels[last].Frame.Right - start + P(1);
        back.Visible = first > 0;
        forward.Visible = last < labels.Count - 1;
        back.SetBounds(P(6), P(6), P(32), P(32));
        forward.SetBounds(limit - P(32), P(6), P(32), P(32));
        viewport.SetBounds(P(4) + left, 0, Math.Max(1, width), P(44) - 1);
        content.Left = -start;
    }

    private void Reveal(Control editor)
    {
        var index = labels.FindIndex(item => item.Frame.Contains(editor.Bounds.Location));
        if (index < 0) return;
        if (index < first) first = index;
        else while (index > LastShown()) first++;
        ShowFields();
    }

    // Places the fields in a width and returns the height of the strip.
    internal int Arrange(int width, bool hasChecks)
    {
        labels.Clear();
        var shown = fields.Where(field => line.Uses(field.Key)).ToArray();
        foreach (var (key, control) in inputs) control.Visible = shown.Any(field => field.Key == key);
        int Measure(string text) => TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        int applyWidth = Math.Max(P(136), Measure(apply.Text) + P(28));
        int resetWidth = Math.Max(P(88), Measure(reset.Text) + P(28));
        var extraWidth = more is null ? 0 : Measure(more.Text) + P(36);
        limit = width - applyWidth - resetWidth - extraWidth - P(20);
        var height = P(44);
        var shift = P(2); // the digits of the program font are drawn 2px above the middle of their line
        int FieldWidth(DetailField field)
        {
            if (field.Choices.Length > 0) return field.Choices.Max(choice => Measure(choice + field.Unit + " ▾")) + P(24);
            var value = line.Own(field.Key) is { Length: > 0 } own ? own : line.Applied(field.Key);
            return Math.Max(Measure(value), Measure(field.Sample)) + P(16) + Measure(field.Unit);
        }
        var minimum = shown.Sum(field => Measure(field.Name) + FieldWidth(field) + P(8)) + P(12);
        var extra = Math.Clamp((limit - minimum) / Math.Max(1, shown.Length), 0, P(20));
        var gap = P(6) + extra / 3;
        var x = P(6);
        foreach (var field in shown)
        {
            var caption = Measure(field.Name) + P(2) + extra / 4;
            var label = new Rectangle(x, 0, caption, height);
            var frame = new Rectangle(x + caption, P(8), FieldWidth(field) + extra - extra / 3 - extra / 4, P(28));
            string own = line.Own(field.Key), applied = line.Applied(field.Key);
            labels.Add(new(field, label, frame, own.Length > 0));
            var input = inputs[field.Key];
            input.ForeColor = own.Length > 0 ? DesktopTheme.Text : DesktopTheme.Muted;
            if (input is TextBox text)
            {
                text.PlaceholderText = applied;
                if (!text.Focused && text.Text != own) text.Text = own;
                text.SetBounds(frame.Left + P(4), (height - text.PreferredHeight) / 2 + shift,
                    frame.Width - P(10) - Measure(field.Unit), text.PreferredHeight);
            }
            else
            {
                input.Text = applied + (applied.Length > 0 ? field.Unit : "") + " ▾";
                input.Bounds = frame;
            }
            x = frame.Right + gap;
        }
        content.Size = new Size(x, height - 1);
        ShowFields();
        if (inputs.Values.FirstOrDefault(control => control.Focused) is { } focused) Reveal(focused);
        apply.Enabled = hasChecks;
        more?.SetBounds(limit + P(4), P(8), extraWidth - P(8), P(28));
        apply.SetBounds(limit + extraWidth + P(4), P(8), applyWidth, P(28));
        reset.SetBounds(width - resetWidth - P(8), P(8), resetWidth, P(28));
        content.Invalidate();
        return height;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using var accent = new SolidBrush(DesktopTheme.Accent);
        using var rule = new Pen(DesktopTheme.Divider);
        e.Graphics.FillRectangle(accent, 0, 0, P(4), Height);
        e.Graphics.DrawLine(rule, 0, Height - 1, Width, Height - 1);
    }

    private void PaintFields(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        using var rule = new Pen(DesktopTheme.Divider);
        var shift = P(2);
        Rectangle Lower(Rectangle box) => new(box.X, box.Y + shift, box.Width, box.Height);
        foreach (var item in labels)
        {
            if (item.Field.Rule) g.DrawLine(rule, item.Caption.Left - P(3), item.Frame.Top, item.Caption.Left - P(3), item.Frame.Bottom);
            TablePaint.DrawText(g, item.Field.Name, Lower(item.Caption), DesktopTheme.Muted, Font, TextFormatFlags.Left);
            // A choice button draws its own outline.
            if (item.Field.Choices.Length == 0)
                DesktopTheme.Round(g, item.Frame, P(6), Color.White, item.Direct ? DesktopTheme.Accent : DesktopTheme.InputBorder);
            TablePaint.DrawText(g, item.Field.Unit, Lower(Rectangle.Inflate(item.Frame, -P(4), 0)), DesktopTheme.Muted, Font, TextFormatFlags.Right);
        }
    }
}
