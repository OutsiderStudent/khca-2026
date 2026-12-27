namespace Khcm.Desktop;

// One result of a table. Row is the row of the table that a click selects.
internal sealed record ResultCard(int Row, string Title, string? Grade, bool Reference, (string Label, string Value)[] Metrics, string Note);

// The result panel of a table: the same white panel and cards as the intersection tools (ResultSidebar).
// The cards are painted on the panel, so a table of 150 sections needs no 150 controls and only visible cards are drawn.
internal sealed class ResultCardPanel : Panel
{
    private readonly List<GradeButton> gradeButtons = [];
    private readonly List<(ResultCard Card, int Top, int Height, int NoteHeight)> cards = [];
    private ResultCard[] items = [];
    private string subtitle = "";
    private int current = -1, hoveredCard = -1, cardWidth, captionTop;
    private bool arranging;

    internal event Action<int>? Selected;
    // Raised with the grade marked before.
    internal event Action<string?>? HighlightChanged;
    // The grade whose rows are marked in the table, and the words shown while they are.
    internal string? Highlighted { get; private set; }
    internal Func<string, string> HighlightCaption { get; init; } = grade => grade;

    internal ResultCardPanel()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = DesktopTheme.Surface;
        AccessibleName = "분석 결과";
        AccessibleRole = AccessibleRole.Grouping;
        foreach (var letter in "ABCDEF")
        {
            var button = new GradeButton(letter.ToString()) { Visible = false, BackColor = DesktopTheme.Surface };
            button.Click += (_, _) => Highlight(Highlighted == button.Grade ? null : button.Grade);
            Controls.Add(button);
            gradeButtons.Add(button);
        }
        ClientSizeChanged += (_, _) => Arrange();
        DpiChangedAfterParent += (_, _) => Arrange();
        FontChanged += (_, _) => Arrange();
        MouseMove += (_, e) => Hover(CardAt(e.Location));
        MouseLeave += (_, _) => Hover(-1);
        MouseClick += (_, e) =>
        {
            var index = CardAt(e.Location);
            if (e.Button == MouseButtons.Left && index >= 0) Selected?.Invoke(cards[index].Card.Row);
        };
    }

    private int Px(int value) => DesktopTheme.Px(this, value);
    private int LineHeight => Font.Height + Px(4);
    private int CardHeader => Math.Max(LineHeight, Px(32));

    protected override void OnScroll(ScrollEventArgs se)
    {
        base.OnScroll(se);
        Invalidate();
    }

    // A click on a grade button must not scroll the panel.
    protected override Point ScrollToControl(Control activeControl) => AutoScrollPosition;

    // The cards need a wide window. A narrow window leaves them out: the table shows every result.
    internal void Mount(Panel? host)
    {
        // The panel moves together with the host that hides its native scroll bar.
        var view = AutoHideScroll.LayoutHost(this);
        if (host == null)
        {
            view.Parent?.Controls.Remove(view);
            // The button that clears the grade marks is on the hidden panel.
            Highlight(null);
        }
        else if (view.Parent != host)
        {
            host.Controls.Add(view);
            view.Dock = DockStyle.Fill;
            view.BringToFront();
            AutoHideScroll.Attach(this);
        }
        Arrange();
    }

    internal void Present(int row, string name, IEnumerable<ResultCard> results)
    {
        if (IsDisposed || Disposing) return;
        var moved = row != current;
        current = row;
        subtitle = name;
        items = results.ToArray();
        Arrange();
        if (moved) ShowCard(row);
    }

    // The number of rows with each grade. A mark goes when its last row is gone.
    internal void ShowGrades(Func<string, int> count)
    {
        foreach (var button in gradeButtons)
        {
            var n = count(button.Grade);
            if (button.Count == n && button.Active == (Highlighted == button.Grade)) continue;
            button.Count = n;
            button.Visible = n > 0;
            button.AccessibleName = $"서비스수준 {button.Grade} {n}개 구간 표시";
            if (n == 0 && Highlighted == button.Grade) Highlighted = null;
            button.Active = Highlighted == button.Grade;
            button.Invalidate();
        }
        Invalidate();
    }

    private void Highlight(string? grade)
    {
        if (grade == Highlighted) return;
        var before = Highlighted;
        Highlighted = grade;
        foreach (var button in gradeButtons)
        {
            if (button.Active == (grade == button.Grade)) continue;
            button.Active = grade == button.Grade;
            button.Invalidate();
        }
        HighlightChanged?.Invoke(before);
        Arrange();
    }

    internal void ClearHighlight() => Highlight(null);

    private void Arrange()
    {
        if (arranging || IsDisposed || Disposing || current < 0) return;
        var inset = Px(16);
        // Measure the host: the panel itself is wider while its native scroll bar is hidden behind the edge.
        var width = AutoHideScroll.LayoutHost(this).Width - SystemInformation.VerticalScrollBarWidth - 2 * inset;
        if (width <= 2 * inset) return;
        arranging = true;
        SuspendLayout();
        try
        {
            cardWidth = width;
            var y = LayoutGrades(inset + 2 * LineHeight + Px(8), width);
            cards.Clear();
            foreach (var card in items)
            {
                var note = card.Note.Length == 0 ? 0 :
                    SpacedText.Wrap(card.Note, Font, width - Px(16)).Count * SpacedText.LineHeight(this, Font);
                var height = 2 * Px(8) + CardHeader + Px(4) + card.Metrics.Length * LineHeight + note;
                cards.Add((card, y, height, note));
                y += height + Px(8);
            }
            hoveredCard = -1;
            AutoScrollMinSize = new Size(0, y + Px(8));
        }
        finally
        {
            ResumeLayout(true);
            arranging = false;
        }
        Invalidate();
    }

    // Places the grade buttons below the title and returns the top of the first card.
    private int LayoutGrades(int top, int width)
    {
        var shown = gradeButtons.Where(button => button.Count > 0).ToArray();
        if (shown.Length == 0) return top;
        int gap = Px(6), x = 0, y = top, height = Px(32);
        foreach (var button in shown)
        {
            var size = Px(40) + TextRenderer.MeasureText(button.Count.ToString(), button.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            if (x > 0 && x + size > width) { x = 0; y += height + gap; }
            button.SetBounds(Px(16) + x, y + AutoScrollPosition.Y, size, height);
            x += size + gap;
        }
        captionTop = y + height + Px(4);
        return y + height + Px(12) + (Highlighted == null ? 0 : LineHeight);
    }

    private void ShowCard(int row)
    {
        var index = cards.FindIndex(item => item.Card.Row == row);
        int view = ClientSize.Height, scroll = -AutoScrollPosition.Y;
        if (index < 0 || view <= 0) return;
        var (_, top, height, _) = cards[index];
        var margin = Px(16);
        // The first card also shows the panel title.
        var target = index == 0 ? 0 : top < scroll + margin ? top - margin
            : top + height > scroll + view - margin ? top + height - view + margin : scroll;
        if (target != scroll) AutoScrollPosition = new Point(0, Math.Max(0, target));
        Invalidate();
    }

    private Rectangle CardBounds(int index) => new(Px(16), cards[index].Top + AutoScrollPosition.Y, cardWidth, cards[index].Height);
    private int CardAt(Point point) => Enumerable.Range(0, cards.Count).FirstOrDefault(index => CardBounds(index).Contains(point), -1);

    private void Hover(int index)
    {
        if (index == hoveredCard) return;
        var before = hoveredCard;
        hoveredCard = index;
        Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
        foreach (var i in new[] { before, index })
            if (i >= 0 && i < cards.Count) Invalidate(CardBounds(i));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (cardWidth <= 0 || current < 0) return;
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var bold = DesktopTheme.Bold(this);
        int x = Px(16), y = Px(16) + AutoScrollPosition.Y, line = LineHeight;
        TablePaint.DrawText(g, "분석 결과", new Rectangle(x, y, cardWidth, line), DesktopTheme.Text, bold, TextFormatFlags.Left);
        TablePaint.DrawText(g, subtitle, new Rectangle(x, y + line, cardWidth, line), DesktopTheme.Text, Font, TextFormatFlags.Left);
        if (Highlighted != null)
            TablePaint.DrawText(g, HighlightCaption(Highlighted), new Rectangle(x, captionTop + AutoScrollPosition.Y, cardWidth, line),
                DesktopTheme.AccentText, Font, TextFormatFlags.Left);
        for (var i = 0; i < cards.Count; i++)
        {
            var bounds = CardBounds(i);
            if (bounds.Top > e.ClipRectangle.Bottom) break;
            if (bounds.Bottom >= e.ClipRectangle.Top) PaintCard(g, cards[i].Card, bounds, i == hoveredCard, cards[i].NoteHeight, bold);
        }
    }

    private void PaintCard(Graphics g, ResultCard card, Rectangle bounds, bool hover, int noteHeight, Font bold)
    {
        var active = card.Row == current;
        int pad = Px(8), chip = Px(32);
        DesktopTheme.Round(g, new Rectangle(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1), Px(DesktopTheme.Radius),
            active ? DesktopTheme.AccentTint : hover ? DesktopTheme.Hover : DesktopTheme.Surface, active ? DesktopTheme.Accent : DesktopTheme.Border);
        var right = bounds.Right - pad;
        if (card.Grade != null)
        {
            var box = new Rectangle(right - chip, bounds.Y + pad + (CardHeader - chip) / 2, chip, chip);
            var fill = card.Reference ? DesktopTheme.HeaderFill : DesktopTheme.GradeColor(card.Grade) ?? DesktopTheme.HeaderFill;
            DesktopTheme.Round(g, box, Px(5), fill, DesktopTheme.Blend(fill, Color.Black, .25f)); // grid-exempt: 선·글리프 내부 및 그림자
            TablePaint.DrawText(g, card.Reference ? "참고" : card.Grade, box, DesktopTheme.Text, card.Reference ? Font : bold, TextFormatFlags.HorizontalCenter);
            right = box.X - pad;
        }
        int x = bounds.X + pad, y = bounds.Y + pad;
        TablePaint.DrawText(g, card.Title, new Rectangle(x, y, Math.Max(1, right - x), CardHeader), DesktopTheme.Text, bold, TextFormatFlags.Left);
        y += CardHeader + Px(4);
        var width = bounds.Width - 2 * pad;
        foreach (var (label, value) in card.Metrics)
        {
            var row = new Rectangle(x, y, width, LineHeight);
            TablePaint.DrawText(g, label, row, DesktopTheme.Muted, Font, TextFormatFlags.Left);
            TablePaint.DrawText(g, value, row, DesktopTheme.Text, Font, TextFormatFlags.Right);
            y += LineHeight;
        }
        if (noteHeight > 0) SpacedText.Draw(g, this, card.Note, Font, new Rectangle(x, y, width, noteHeight), DesktopTheme.Muted);
    }

    private sealed class GradeButton(string grade) : RoundedButton
    {
        internal string Grade { get; } = grade;
        internal int Count { get; set; }
        internal bool Active { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            int Px(int value) => DesktopTheme.Px(this, value);
            e.Graphics.Clear(DesktopTheme.Surface);
            var box = ClientRectangle;
            var fill = Active ? DesktopTheme.AccentTint : Hovered ? DesktopTheme.Hover : DesktopTheme.Surface;
            DesktopTheme.Round(e.Graphics, box, Px(8), fill, Active || Focused ? DesktopTheme.Accent : DesktopTheme.Border, Active ? Px(2) : 1);
            var chip = new Rectangle(Px(4), Px(4), Px(24), Px(24));
            var color = DesktopTheme.GradeColor(Grade) ?? DesktopTheme.HeaderFill;
            DesktopTheme.Round(e.Graphics, chip, Px(6), color, color);
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
            TextRenderer.DrawText(e.Graphics, Grade, DesktopTheme.Bold(this), chip, DesktopTheme.Text, flags);
            TextRenderer.DrawText(e.Graphics, Count.ToString(), Font, Rectangle.FromLTRB(chip.Right, 0, Width - Px(2), Height), DesktopTheme.Text, flags);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(box, -Px(4), -Px(4)));
        }
    }
}
