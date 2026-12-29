namespace Khcm.Desktop;

// The rows to look at again, listed under a table. A click goes to the row.
internal sealed class TableNotices : Panel
{
    internal sealed record Notice(string Place, string Text, Func<Color> Fill, string Action = "");

    // Read when the notice is painted, so it follows a change of theme.
    internal static Func<Color> FillFor(bool missing, string? grade) => () =>
        missing ? Theme.Tone(Color.FromArgb(255, 224, 174)) : DesktopTheme.GradeColor(grade) ?? DesktopTheme.DisabledFill;

    private static Color NoticeFill => Theme.Tone(Color.FromArgb(255, 251, 244));
    private readonly Panel card = new() { BackColor = DesktopTheme.Background, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
    private readonly ListBox list = new() { IntegralHeight = false, BorderStyle = BorderStyle.None, DrawMode = DrawMode.OwnerDrawFixed, BackColor = NoticeFill };
    private Notice[] notices = [];
    private string title = "";
    private int hovered = -1;
    private readonly MotionToolTip full = new() { AutoPopDelay = 30000 };
    private Font? bold;

    internal event Action<int>? Activated;
    internal event Action<int>? ActionRequested;
    internal int Count => notices.Length;

    internal TableNotices()
    {
        Dock = DockStyle.Bottom;
        Visible = false;
        BackColor = DesktopTheme.Background;
        Controls.Add(card);
        card.Controls.Add(list);
        card.Paint += (_, e) =>
        {
            if (card.Width < 4 || card.Height < 4) return;
            var box = card.ClientRectangle;
            DesktopTheme.Round(e.Graphics, box, Px(10), NoticeFill, TablePaint.MissingEdge);
            TablePaint.DrawText(e.Graphics, title, new Rectangle(Px(16), 0, box.Width - Px(32), Px(36)),
                Theme.Tone(Color.FromArgb(148, 75, 9)), DesktopTheme.Bold(this), TextFormatFlags.Left);
        };
        card.SizeChanged += (_, _) => card.Invalidate();
        list.DrawItem += DrawNotice;
        list.MouseMove += (_, e) =>
        {
            var next = list.IndexFromPoint(e.Location);
            if (next == hovered) return;
            hovered = next;
            list.Invalidate();
            // A long notice ends in an ellipsis. All of it is shown beside the pointer, one sentence to a line.
            full.SetToolTip(list, next >= 0 && next < notices.Length && SpacedText.Width(notices[next].Text, Font) > TextWidth(next) ? notices[next].Text.Replace(" · ", "\n") : null);
        };
        list.MouseLeave += (_, _) => { hovered = -1; list.Invalidate(); };
        list.MouseClick += (_, e) =>
        {
            var index = list.IndexFromPoint(e.Location);
            if (index >= 0 && index < notices.Length && ActionBox(index).Contains(e.Location)) ActionRequested?.Invoke(index);
            else Activate(index);
        };
        list.KeyDown += (_, e) =>
        {
            if (e.KeyCode is not (Keys.Enter or Keys.Space)) return;
            e.SuppressKeyPress = true;
            Activate(Math.Max(0, list.SelectedIndex));
        };
        list.FontChanged += (_, _) => { bold?.Dispose(); bold = null; };
        Disposed += (_, _) => { bold?.Dispose(); full.Dispose(); };
    }

    private int Px(int value) => DesktopTheme.Px(this, value);
    // No lines: the title and one notice share a line.
    private bool Slim => lines == 0;
    private int CardHeight => Slim ? Px(36) : Px(44) + list.ItemHeight * Math.Min(lines, notices.Length);
    private int Gap => Px(Slim ? 8 : 16);
    private int lines = 2;

    // The notices in view at a time. The rest scrolls.
    internal int Lines
    {
        set
        {
            if (lines == value) return;
            lines = value;
            Fit();
        }
    }

    internal static int LogicalHeight(int lines) => lines == 0 ? 44 : 60 + 24 * lines;

    private void Activate(int index)
    {
        if (index >= 0 && index < notices.Length) Activated?.Invoke(index);
    }

    internal void Present(string heading, IReadOnlyList<Notice> items)
    {
        title = heading;
        var changed = !notices.SequenceEqual(items);
        notices = [.. items];
        if (changed)
        {
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var item in notices) list.Items.Add($"{item.Place} · {item.Text}");
            list.EndUpdate();
        }
        Fit();
    }

    internal void Fit()
    {
        if (IsDisposed || list.IsDisposed || card.IsDisposed) return;
        list.ItemHeight = Px(24);
        card.Visible = notices.Length > 0;
        // Set the reservation before making a previously empty docked footer visible.
        var required = CardHeight + Gap;
        MinimumSize = new Size(0, required);
        Height = required;
        card.SetBounds(0, Gap, ClientSize.Width, CardHeight);
        Visible = notices.Length > 0;
        var left = Slim ? Px(24) + TextRenderer.MeasureText(title, DesktopTheme.Bold(this)).Width : Px(8);
        list.SetBounds(left, Px(Slim ? 6 : 36), Math.Max(1, card.Width - left - Px(8)), Slim ? Px(24) : Math.Max(1, CardHeight - Px(44)));
        list.Invalidate();
        card.Invalidate();
    }

    private Rectangle ActionBox(int index)
    {
        if (notices[index].Action.Length == 0) return Rectangle.Empty;
        var row = list.GetItemRectangle(index);
        int left = Px(56) + Math.Min(SpacedText.Width(notices[index].Text, Font), Math.Max(1, row.Width / 2)) + Px(12);
        return new(left, row.Y + Px(1), TextRenderer.MeasureText(notices[index].Action, Font).Width + Px(20), row.Height - Px(2));
    }

    private int TextWidth(int index) => Math.Max(1, notices[index].Action.Length > 0 ? ActionBox(index).Left - Px(60) : list.GetItemRectangle(index).Width - Px(60));

    private void DrawNotice(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= notices.Length) return;
        var item = notices[e.Index];
        bold ??= new Font(list.Font, FontStyle.Bold);
        var box = e.Bounds;
        using var brush = new SolidBrush(hovered == e.Index || list.Focused && e.Index == list.SelectedIndex ? DesktopTheme.Hover : NoticeFill);
        e.Graphics.FillRectangle(brush, box);
        var chip = new Rectangle(Px(4), box.Y + (box.Height - Px(20)) / 2, Px(44), Px(20));
        DesktopTheme.Round(e.Graphics, chip, Px(6), item.Fill(), item.Fill());
        TablePaint.DrawText(e.Graphics, item.Place, chip, DesktopTheme.Text, bold, TextFormatFlags.HorizontalCenter);
        SpacedText.Draw(e.Graphics, this, item.Text, Font, new Rectangle(Px(56), box.Y, TextWidth(e.Index), box.Height),
            DesktopTheme.Text, center: true);
        if (item.Action.Length == 0) return;
        var button = ActionBox(e.Index);
        DesktopTheme.Round(e.Graphics, button, button.Height / 2, DesktopTheme.Surface, DesktopTheme.Accent);
        TablePaint.DrawText(e.Graphics, item.Action, button, DesktopTheme.AccentText, Font, TextFormatFlags.HorizontalCenter);
    }
}
