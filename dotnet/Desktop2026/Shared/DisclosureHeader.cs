namespace Khcm.Desktop;

internal sealed class DisclosureHeader : Control
{
    private bool expanded;
    private readonly MotionClock turn;
    private double turnFrom;
    internal Control? Summary { get; set; }

    public DisclosureHeader()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
        AccessibleDescription = "접힘";
        Cursor = Cursors.Hand;
        turn = new MotionClock(Invalidate, animateTabs: true, owner: this);
    }

    protected override bool IsInputKey(Keys keyData) => keyData == Keys.Enter || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Enter)
        {
            e.Handled = e.SuppressKeyPress = true;
            OnClick(EventArgs.Empty);
        }
        else if (e.KeyCode == Keys.Space) e.Handled = e.SuppressKeyPress = true;
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode == Keys.Space && Focused) OnClick(EventArgs.Empty);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) Focus();
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override AccessibleObject CreateAccessibilityInstance() => new DisclosureAccessibleObject(this);

    private sealed class DisclosureAccessibleObject(DisclosureHeader owner) : ControlAccessibleObject(owner)
    {
        public override string DefaultAction => owner.Expanded ? "접기" : "펼치기";
        public override void DoDefaultAction() => owner.OnClick(EventArgs.Empty);
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (Summary is not { } summary) return;
        var titleWidth = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
        var reserved = Math.Max(DesktopTheme.Px(this, 104), titleWidth + DesktopTheme.Px(this, 32));
        var right = Math.Max(0, ClientSize.Width - DesktopTheme.Px(this, 8));
        var width = Math.Min(Math.Max(0, right - reserved), TextRenderer.MeasureText(summary.Text, summary.Font, Size.Empty, TextFormatFlags.SingleLine).Width);
        var height = Math.Max(0, ClientSize.Height - 2 * DesktopTheme.Px(this, 2)); // grid-exempt: 선·글리프 내부 및 그림자
        summary.Bounds = new Rectangle(right - width, (ClientSize.Height - height) / 2, width, height);
    }

    internal bool Expanded
    {
        get => expanded;
        set
        {
            if (expanded == value) return;
            turnFrom = Turn;
            expanded = value;
            AccessibleDescription = value ? "펼쳐짐" : "접힘";
            turn.Start(MotionClock.Normal);
            Invalidate();
        }
    }

    private double Turn => turnFrom + ((expanded ? 1d : 0d) - turnFrom) * turn.At(MotionClock.Normal, 0, MotionClock.InOut);

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? SystemColors.Control);
        var focused = Focused && ShowFocusCues;
        var outline = DesktopTheme.CustomColors ? focused ? DesktopTheme.Accent : DesktopTheme.InputBorder
            : focused ? SystemColors.Highlight : SystemColors.WindowText;
        var fill = DesktopTheme.CustomColors
            ? Expanded ? DesktopTheme.AccentTint : DesktopTheme.Surface
            : Expanded ? SystemColors.Highlight : SystemColors.Window;
        var ink = DesktopTheme.CustomColors
            ? Expanded ? DesktopTheme.AccentText : DesktopTheme.Text
            : Expanded ? SystemColors.HighlightText : SystemColors.WindowText;
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(this, 9), fill, outline); // grid-exempt: 선·글리프 내부 및 그림자
        var x = DesktopTheme.Px(this, 11); // grid-exempt: 선·글리프 내부 및 그림자
        var y = Height / 2;
        var tip = DesktopTheme.Px(this, 4);
        var state = e.Graphics.Save();
        e.Graphics.TranslateTransform(x, y);
        e.Graphics.RotateTransform((float)(Turn * 90));
        Point[] arrow = [new(-tip / 2, -tip), new(-tip / 2, tip), new(tip, 0)];
        using var brush = new SolidBrush(ink);
        e.Graphics.FillPolygon(brush, arrow);
        e.Graphics.Restore(state);
        if (Summary is { } summary) summary.BackColor = fill;
        var label = Rectangle.FromLTRB(DesktopTheme.Px(this, 24), 0, Summary?.Left ?? Width - 2, Height);
        TextRenderer.DrawText(e.Graphics, Text, Font, label, ink, TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) turn.Dispose();
        base.Dispose(disposing);
    }
}
