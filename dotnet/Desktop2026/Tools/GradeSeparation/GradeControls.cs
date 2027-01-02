using System.Globalization;

namespace Khcm.Desktop;

internal static class GradeUi
{
    private static readonly Dictionary<(string, float, FontStyle), Font> Fonts = new();

    internal static Font Font(Control owner, float scale = 1, bool bold = false)
    {
        var key = (owner.Font.FontFamily.Name, owner.Font.SizeInPoints * scale, bold ? FontStyle.Bold : FontStyle.Regular);
        if (!Fonts.TryGetValue(key, out var font)) Fonts[key] = font = new Font(owner.Font.FontFamily, key.Item2, key.Item3);
        return font;
    }

    internal static Color WarningFill => Theme.Tone(Color.FromArgb(0xFF, 0xF6, 0xDF));
    internal static Color WarningText => Theme.Tone(Color.FromArgb(0x6B, 0x47, 0x00));

    internal static int TextWidth(Control owner, string text, bool bold = false) =>
        TextRenderer.MeasureText(text, Font(owner, 1, bold), Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;

    internal static int TextHeight(Control owner, string text, int width, bool bold = false) =>
        TextRenderer.MeasureText(text, Font(owner, 1, bold), new Size(Math.Max(1, width), int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height;

    internal static void Text(Graphics graphics, string text, Font font, Rectangle box, Color color, TextFormatFlags align = TextFormatFlags.Left) =>
        CenteredText.Draw(graphics, text, font, box, color, align | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
}

// 가로 폭에 맞춰 카드를 놓고 길어지면 세로로만 스크롤하는 입력·결과 화면
internal sealed class GradePage : Panel
{
    private readonly Panel canvas = new() { Location = Point.Empty };
    private readonly Func<int, int> arrange;
    private bool arranging;

    internal GradePage(Func<int, int> arrange, params Control[] cards)
    {
        this.arrange = arrange;
        Dock = DockStyle.Fill;
        AutoScroll = true;
        canvas.Controls.AddRange(cards);
        Controls.Add(canvas);
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        Arrange();
    }

    internal void Arrange()
    {
        if (arranging || ClientSize.Width < 50) return;
        arranging = true;
        canvas.SuspendLayout();
        try
        {
            if (AutoHideScroll.LayoutHost(this) is var host && host != this)
            {
                // 세로 막대는 바깥 판이 가린다. 카드 폭은 막대와 관계없이 바깥 판의 폭으로 두어 배치가 흔들리지 않게 한다.
                var width = host.ClientSize.Width;
                var height = arrange(width);
                var outer = new Size(width + (height > host.ClientSize.Height ? SystemInformation.VerticalScrollBarWidth : 0), host.ClientSize.Height);
                if (outer.Width > Width) Size = outer;
                canvas.Size = new Size(width, height);
                PerformLayout();
                if (Size != outer) Size = outer;
                PerformLayout();
            }
            else for (int pass = 0, width = 0; pass < 2 && width != ClientSize.Width; pass++)
            {
                width = ClientSize.Width;
                canvas.Size = new Size(width, arrange(width));
                PerformLayout();
            }
        }
        finally
        {
            canvas.ResumeLayout();
            arranging = false;
        }
        canvas.Invalidate(true);
    }
}

internal sealed class GradeCard : Panel
{
    private string title = "", hint = "";
    internal string Title { get => title; set { title = value; AccessibleName = value; Invalidate(); } }
    internal string Hint { get => hint; set { hint = value; Invalidate(); } }

    internal GradeCard(string title = "", string hint = "", params Control[] content)
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        BackColor = DesktopTheme.Surface;
        AccessibleRole = AccessibleRole.Grouping;
        Title = title;
        Hint = hint;
        Controls.AddRange(content);
    }

    internal int Inset => DesktopTheme.Px(this, DesktopTheme.Space16);
    internal int TitleHeight => title.Length == 0 ? 0 : DesktopTheme.Px(this, DesktopTheme.Space24);
    internal Rectangle TitleBounds => new(Inset, DesktopTheme.Px(this, 10), Math.Max(1, Width - 2 * Inset), TitleHeight);
    internal Rectangle Inner
    {
        get
        {
            var top = title.Length == 0 ? DesktopTheme.Px(this, 8) : TitleBounds.Bottom + DesktopTheme.Px(this, 8);
            return Rectangle.FromLTRB(Inset, top, Math.Max(Inset + 1, Width - Inset), Math.Max(top + 1, Height - DesktopTheme.Px(this, 12)));
        }
    }
    internal int Frame => Inner.Top + DesktopTheme.Px(this, 12);
    internal int TitleWidth => GradeUi.TextWidth(this, title, bold: true);

    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Parent?.BackColor ?? DesktopTheme.Background);

    protected override void OnPaint(PaintEventArgs e)
    {
        DesktopTheme.Round(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), DesktopTheme.Px(this, DesktopTheme.Radius),
            DesktopTheme.Surface, DesktopTheme.Border);
        PaintTitle(e);
        base.OnPaint(e);
    }

    private void PaintTitle(PaintEventArgs e)
    {
        if (title.Length == 0) return;
        var box = TitleBounds;
        GradeUi.Text(e.Graphics, title, GradeUi.Font(this, bold: true), box, DesktopTheme.AccentText);
        var used = TitleWidth + DesktopTheme.Px(this, 8);
        if (hint.Length > 0 && GradeUi.TextWidth(this, hint) <= box.Width - used)
            GradeUi.Text(e.Graphics, hint, GradeUi.Font(this), box with { X = box.X + used, Width = box.Width - used }, DesktopTheme.Muted, TextFormatFlags.Right);
    }
}

// 탭과 입력 방식 선택. 누른 상태를 색으로 표시한다.
internal sealed class GradeChoice : RoundedButton
{
    private readonly bool strong;
    private bool selected;
    internal bool Selected
    {
        get => selected;
        set
        {
            selected = value;
            AccessibleDescription = value ? "선택됨" : null;
            Invalidate();
        }
    }

    internal GradeChoice(string text, bool strong = false)
    {
        Text = AccessibleName = text;
        this.strong = strong;
    }

    internal Size Fit() => Size = new Size(GradeUi.TextWidth(this, Text, bold: true) + DesktopTheme.Px(this, 32), DesktopTheme.Px(this, DesktopTheme.ControlHeight));

    protected override void OnPaint(PaintEventArgs e)
    {
        if (!DesktopTheme.CustomColors) { base.OnPaint(e); return; }
        e.Graphics.Clear(Parent?.BackColor ?? DesktopTheme.Background);
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        var fill = !Enabled ? DesktopTheme.DisabledFill : selected ? strong ? DesktopTheme.Accent : DesktopTheme.AccentTint
            : Hovered ? DesktopTheme.Hover : DesktopTheme.Surface;
        var border = Enabled && (selected || Hovered) ? DesktopTheme.Accent : DesktopTheme.InputBorder;
        var ink = !Enabled ? DesktopTheme.DisabledText : selected ? strong ? Color.White : DesktopTheme.AccentText : DesktopTheme.Text;
        DesktopTheme.Round(e.Graphics, bounds, bounds.Height / 2, fill, border);
        if (Focused && ShowFocusCues) DesktopTheme.FocusRing(e.Graphics, this, bounds, selected && strong ? Color.White : null);
        GradeUi.Text(e.Graphics, Text, GradeUi.Font(this, bold: selected), bounds, ink, TextFormatFlags.HorizontalCenter);
    }
}

// 오른쪽으로 정렬한 숫자 입력칸. 편집하지 않을 때는 천 단위 쉼표와 단위를 표시한다.
internal sealed class GradeNumber : Panel
{
    private readonly TextBox box = new() { BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Right };
    private readonly int digits;
    private readonly bool signed;
    private readonly string suffix;
    private double number;
    private bool showing;
    internal event Action? Edited;
    internal event Action<Keys>? Moved;
    internal double? Default { get; init; }

    internal GradeNumber(string name, int digits = 0, string suffix = "", bool signed = false)
    {
        this.digits = digits;
        this.suffix = suffix;
        this.signed = signed;
        box.AccessibleName = name;
        box.MaxLength = 12;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        Controls.Add(box);
        box.GotFocus += (_, _) => { Show(editing: true); box.SelectAll(); Invalidate(); };
        box.LostFocus += (_, _) => { Show(editing: false); Invalidate(); };
        box.TextChanged += (_, _) =>
        {
            if (showing) return;
            var text = box.Text.Trim();
            if (text.Length == 0) Commit(0);
            else if (double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var value) && double.IsFinite(value))
                Commit(Math.Round(value, digits, MidpointRounding.AwayFromZero));
        };
        box.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsAsciiDigit(e.KeyChar) && e.KeyChar != ',' &&
            !(e.KeyChar == '.' && digits > 0) && !(e.KeyChar == '-' && signed);
        box.KeyDown += (_, e) =>
        {
            if (e.KeyCode is not (Keys.Up or Keys.Down or Keys.Enter)) return;
            e.Handled = e.SuppressKeyPress = true;
            Moved?.Invoke(e.KeyCode);
        };
        box.MouseEnter += (_, _) => Invalidate();
        Cursor = Cursors.IBeam;
        Click += (_, _) => box.Focus();
        Show(editing: false);
    }

    private void Commit(double value)
    {
        if (number == value) return;
        number = value;
        Edited?.Invoke();
    }

    internal double Value
    {
        get => number;
        set
        {
            number = value;
            if (!box.Focused) Show(editing: false);
            else if (!double.TryParse(box.Text, out var shown) || shown != value) Show(editing: true);
        }
    }

    internal void FocusBox() => box.Focus();

    private void Show(bool editing)
    {
        showing = true;
        var format = digits == 0 ? "0" : "0." + new string('#', digits);
        box.Text = editing ? number.ToString(format, CultureInfo.CurrentCulture)
            : number.ToString(digits == 0 ? "#,0" : "#,0." + new string('#', digits), CultureInfo.CurrentCulture) + suffix +
                (Default == number ? " (기본값)" : "");
        showing = false;
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        box.BackColor = Enabled ? DesktopTheme.Surface : DesktopTheme.DisabledFill;
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var inset = DesktopTheme.Px(this, 8);
        box.SetBounds(inset, Math.Max(1, (Height - box.PreferredHeight) / 2 + CenteredText.EditShift(box)), Math.Max(1, Width - 2 * inset), box.PreferredHeight);
    }

    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);

    protected override void OnPaint(PaintEventArgs e)
    {
        var fill = Enabled ? DesktopTheme.Surface : DesktopTheme.DisabledFill;
        box.BackColor = fill;
        box.ForeColor = Enabled ? DesktopTheme.Text : DesktopTheme.DisabledText;
        DesktopTheme.Round(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), DesktopTheme.Px(this, 8), fill,
            box.Focused ? DesktopTheme.Accent : DesktopTheme.InputBorder);
    }
}

// 편도 차로수. 왼쪽과 오른쪽 단추 또는 방향키로 바꾼다.
internal sealed class GradeStepper : Control
{
    private int value = 2, hover;
    internal event Action? Edited;
    internal int Minimum { get; init; } = 1;
    internal int Maximum { get; init; } = 12;

    internal GradeStepper(string name)
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        label = name;
        AccessibleRole = AccessibleRole.SpinButton;
        UpdateName();
    }

    private readonly string label;
    private void UpdateName() => AccessibleName = $"{label} {value}";

    internal int Value
    {
        get => value;
        set { this.value = value; UpdateName(); Invalidate(); }
    }

    private void Step(int change)
    {
        var next = Math.Clamp(value + change, Minimum, Maximum);
        if (next == value) return;
        Value = next;
        Edited?.Invoke();
    }

    private Rectangle Side(int side)
    {
        var size = Math.Min(Height - 1, DesktopTheme.Px(this, 28)); // grid-exempt: 시안의 둥근 단추
        var reach = Math.Min(DesktopTheme.Px(this, 26), (Width - size) / 2);
        return new Rectangle(Width / 2 + side * reach - size / 2, (Height - size) / 2, size, size);
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Left or Keys.Down or Keys.Subtract or Keys.OemMinus) Step(-1);
        else if (e.KeyCode is Keys.Right or Keys.Up or Keys.Add or Keys.Oemplus) Step(1);
        else if (e.KeyCode is >= Keys.D1 and <= Keys.D9) Step(e.KeyCode - Keys.D0 - value);
        else return;
        e.Handled = true;
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left) return;
        if (Side(-1).Contains(e.Location)) Step(-1);
        else if (Side(1).Contains(e.Location)) Step(1);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var over = Side(-1).Contains(e.Location) ? -1 : Side(1).Contains(e.Location) ? 1 : 0;
        if (over == hover) return;
        hover = over;
        Cursor = over == 0 ? Cursors.Default : Cursors.Hand;
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = 0; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);
        foreach (var side in new[] { -1, 1 })
        {
            var box = Side(side);
            var available = side < 0 ? value > Minimum : value < Maximum;
            DesktopTheme.Round(e.Graphics, box, box.Height / 2, hover == side && available ? DesktopTheme.Hover : DesktopTheme.Surface,
                hover == side && available ? DesktopTheme.Accent : DesktopTheme.InputBorder);
            DesktopTheme.Sign(e.Graphics, this, box, side > 0, available ? DesktopTheme.Text : DesktopTheme.InputBorder);
        }
        GradeUi.Text(e.Graphics, value.ToString(), GradeUi.Font(this, bold: true), ClientRectangle,
            Focused ? DesktopTheme.Accent : DesktopTheme.Text, TextFormatFlags.HorizontalCenter);
        if (Focused && ShowFocusCues) DesktopTheme.FocusRing(e.Graphics, this, new Rectangle(0, 0, Width - 1, Height - 1));
    }
}

internal enum GradeAlign { Center, Left, Right }
internal sealed record GradeColumn(string Header, int Weight, GradeAlign Align = GradeAlign.Center, bool Bold = false);

// 결과 표. 행을 고를 수 있으면 위아래 방향키로도 바꾼다.
internal sealed class GradeTable : Control
{
    private readonly GradeColumn[] columns;
    private readonly bool selectable;
    private string[][] rows = [];
    private int selected = -1;
    internal event Action<int>? RowSelected;
    internal int RowPixels { get; init; } = 30;
    internal bool Wrap { get; init; }

    internal GradeTable(string name, bool selectable, params GradeColumn[] columns)
    {
        this.columns = columns;
        this.selectable = selectable;
        label = name;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, selectable);
        TabStop = selectable;
        AccessibleRole = AccessibleRole.Table;
        AccessibleName = name;
    }

    private readonly string label;

    internal void Present(string[][] values, int selection = -1)
    {
        rows = values;
        selected = selection;
        Describe();
        Invalidate();
    }

    private void Describe() => AccessibleName = $"{label}. " + string.Join(". ", rows.Select((row, index) =>
        (index == selected ? "선택됨 " : "") + string.Join(", ", row.Select((cell, column) => $"{columns[column].Header.Replace('\n', ' ')} {cell}"))));

    private int HeaderHeight => columns.Any(column => column.Header.Contains('\n')) ? 2 * Font.Height + DesktopTheme.Px(this, 10) : DesktopTheme.Px(this, 32);
    private int[] RowHeights(int width) => rows.Select(row => !Wrap ? DesktopTheme.Px(this, RowPixels)
        : Math.Max(DesktopTheme.Px(this, RowPixels), row.Select((cell, column) =>
            GradeUi.TextHeight(this, cell, ColumnBounds(column, width).Width - DesktopTheme.Px(this, 16), columns[column].Bold)).Max() + DesktopTheme.Px(this, 12))).ToArray();
    internal int HeightFor(int width) => HeaderHeight + RowHeights(width).Sum() + 1;

    private Rectangle ColumnBounds(int column, int width)
    {
        double total = columns.Sum(item => item.Weight), before = columns.Take(column).Sum(item => item.Weight);
        var left = (int)Math.Round(width * before / total);
        return new Rectangle(left, 0, (int)Math.Round(width * (before + columns[column].Weight) / total) - left, 0);
    }

    private void Select(int row)
    {
        row = Math.Clamp(row, 0, rows.Length - 1);
        if (!selectable || rows.Length == 0 || row == selected) return;
        selected = row;
        Describe();
        Invalidate();
        RowSelected?.Invoke(row);
    }

    private int RowAt(int y)
    {
        var top = HeaderHeight;
        var heights = RowHeights(Width);
        for (var row = 0; row < rows.Length; row++)
        {
            if (y >= top && y < top + heights[row]) return row;
            top += heights[row];
        }
        return -1;
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Up or Keys.Down || base.IsInputKey(keyData);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is not (Keys.Up or Keys.Down) || rows.Length == 0) return;
        Select(selected + (e.KeyCode == Keys.Down ? 1 : -1));
        e.Handled = true;
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!selectable) return;
        Focus();
        if (e.Button == MouseButtons.Left && RowAt(e.Y) is >= 0 and var row) Select(row);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (selectable) Cursor = RowAt(e.Y) >= 0 ? Cursors.Hand : Cursors.Default;
    }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);
        using var line = new Pen(DesktopTheme.Divider);
        using (var fill = new SolidBrush(DesktopTheme.HeaderFill)) graphics.FillRectangle(fill, 0, 0, Width, HeaderHeight);
        for (var column = 0; column < columns.Length; column++)
        {
            var box = ColumnBounds(column, Width) with { Height = HeaderHeight };
            CenteredText.Draw(graphics, columns[column].Header, Font, box, DesktopTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
        var top = HeaderHeight;
        graphics.DrawLine(line, 0, top - 1, Width, top - 1);
        var heights = RowHeights(Width);
        for (var row = 0; row < rows.Length; row++)
        {
            if (row == selected)
            {
                using var tint = new SolidBrush(DesktopTheme.AccentTint);
                graphics.FillRectangle(tint, 0, top, Width, heights[row] - 1);
            }
            for (var column = 0; column < columns.Length; column++)
            {
                var item = columns[column];
                var inset = item.Align == GradeAlign.Center ? 0 : DesktopTheme.Px(this, item.Align == GradeAlign.Left ? 8 : 4);
                var box = ColumnBounds(column, Width) with { Y = top, Height = heights[row] - 1 };
                box = Rectangle.FromLTRB(box.Left + inset, box.Top, box.Right - inset, box.Bottom);
                var align = item.Align switch { GradeAlign.Left => TextFormatFlags.Left, GradeAlign.Right => TextFormatFlags.Right, _ => TextFormatFlags.HorizontalCenter };
                if (Wrap)
                    CenteredText.Draw(graphics, rows[row][column], GradeUi.Font(this, bold: item.Bold), box, DesktopTheme.Text,
                        align | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                else GradeUi.Text(graphics, rows[row][column], GradeUi.Font(this, bold: item.Bold), box, DesktopTheme.Text, align);
            }
            top += heights[row];
            if (row < rows.Length - 1) graphics.DrawLine(line, 0, top - 1, Width, top - 1);
        }
        if (selectable && Focused && ShowFocusCues && selected >= 0)
        {
            var y = HeaderHeight + heights.Take(selected).Sum();
            DesktopTheme.FocusRing(graphics, this, new Rectangle(0, y, Width - 1, heights[selected] - 2));
        }
    }
}

// 확인이 필요한 내용을 노란 띠로 표시한다.
internal sealed class GradeNotice : Panel
{
    private readonly RoundedButton? button;
    private string message = "";
    internal string Message { get => message; set { message = value; AccessibleName = value; Invalidate(); } }

    internal GradeNotice(string message = "", string? command = null, Action? action = null)
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        BackColor = GradeUi.WarningFill;
        Message = message;
        AccessibleRole = AccessibleRole.Alert;
        if (command is null) return;
        button = new RoundedButton { Text = command, AccessibleName = command };
        button.Click += (_, _) => action?.Invoke();
        Controls.Add(button);
    }

    private int ButtonWidth => button is null ? 0 : GradeUi.TextWidth(this, button.Text) + DesktopTheme.Px(this, 40);
    private int TextRoom(int width) => width - DesktopTheme.Px(this, 24) - (button is null ? 0 : ButtonWidth + DesktopTheme.Px(this, 8));
    internal int HeightFor(int width) => Math.Max(DesktopTheme.Px(this, button is null ? 36 : 44),
        GradeUi.TextHeight(this, message, TextRoom(width)) + DesktopTheme.Px(this, 16));

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (button is null) return;
        var height = DesktopTheme.Px(this, DesktopTheme.ControlHeight);
        button.SetBounds(Width - ButtonWidth - DesktopTheme.Px(this, 8), (Height - height) / 2, ButtonWidth, height);
    }

    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);
    protected override void OnPaint(PaintEventArgs e)
    {
        var fill = GradeUi.WarningFill;
        DesktopTheme.Round(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), DesktopTheme.Px(this, DesktopTheme.Radius), fill, fill);
        CenteredText.Draw(e.Graphics, message, Font, new Rectangle(DesktopTheme.Px(this, 12), 0, Math.Max(1, TextRoom(Width)), Height), GradeUi.WarningText,
            TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }
}

// "검토결과" 제목 옆의 문구 복사 픽토그램
internal sealed class GradeCopyButton : RoundedButton
{
    internal GradeCopyButton()
    {
        AccessibleName = "검토결과 문구 복사";
        var tip = new MotionToolTip();
        tip.SetToolTip(this, "문구 복사");
        Disposed += (_, _) => tip.Dispose();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        if (Enabled && Hovered) DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(this, 6), DesktopTheme.Hover, DesktopTheme.Hover); // grid-exempt: 선·글리프 내부
        if (Focused && ShowFocusCues) DesktopTheme.FocusRing(e.Graphics, this, bounds);
        var size = DesktopTheme.Px(this, DesktopTheme.Space16);
        Glyphs.Draw(e.Graphics, "copy", new RectangleF((Width - size) / 2f, (Height - size) / 2f, size, size),
            Enabled ? DesktopTheme.Muted : DesktopTheme.InputBorder);
    }
}
