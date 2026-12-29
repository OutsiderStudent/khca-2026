using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// All phases at a glance, one card per phase in a single row at the top of the phase page (user requests
// 2026-11-30): the phase number, the permitted movements as arrows and, under them, the green, yellow, all-red and
// minimum green of that phase as boxes to type in. The cards share the width of the row; when they would be too
// narrow to read, the row scrolls sideways. There is no fixed number of phases.
// The time names are not repeated on every card (user request 2026-12-01): a narrow column before the cards
// (Legend) names the four rows with a coloured lamp, and each card has one box per row with the same colour.
//  - Clicking a card (or the arrow keys on a focused card) selects that phase.
//  - "+" after the last card adds a phase.
//  - Right-click on a card: delete that phase.
//  - Dragging a card moves the phase; while dragging, the "+" turns into a red bin that deletes the phase dropped
//    on it.
internal sealed class PhaseCardStrip : FlowLayoutPanel
{
    internal sealed record Content(string Title, Action<Graphics, RectangleF>? Diagram, bool Valid, bool Pending = false);
    internal sealed record PedestrianGreen(int Phase, string Direction, string Text, string AccessibleText, Action Edit);

    internal static readonly string[] TimeNames = ["녹색", "황색", "전적색", "최소녹색"];
    internal static readonly Color[] TimeColors =
        [Color.FromArgb(0x1F, 0xA0, 0x5A), Color.FromArgb(0xF2, 0xB1, 0x1F), Color.FromArgb(0xE5, 0x3E, 0x3E), Color.FromArgb(0x5B, 0x66, 0x75)];

    // Rows of the time boxes, shared by the cards and the legend so they line up.
    private static int RowHeight(Control control) => control.LogicalToDeviceUnits(32);
    private static int RowTop(Control control, int field) =>
        control.LogicalToDeviceUnits(CardHeight) - (4 - field) * RowHeight(control) - control.LogicalToDeviceUnits(8);

    // Column of the time names before the cards.
    private readonly Control legend;
    private readonly PulseValueLabel cycleSummary = new() { Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleCenter,
        AccessibleName = "전체 신호 주기" };
    private const int TimingHighlightMilliseconds = 1500;
    private readonly System.Windows.Forms.Timer timingHighlightTimer = new();
    private int[] optimizedGreens = [];
    private bool optimizedCycle, timingHighlightPending, fadeTimingHighlight;
    private long timingHighlightStart;
    private Color cycleSummaryBackground;
    private const string DragFormat = "KHCA.PhaseCard";

    private readonly Func<int> count;
    private readonly Func<int, Content> content;
    private readonly Func<int> selected;
    private readonly Func<int, int, string> readTime;
    private readonly Action<int, int, string> writeTime;
    private readonly AddCard add;
    private readonly bool minimumGreen;
    private int dropAt = -1;
    private bool hasPedestrianGreens;
    private const int PedestrianRowHeight = 32;
    private const int PedestrianTopInset = 4;
    private const int PedestrianBottomInset = 8;
    private const int MinimumPedestrianDirectionWidth = 48;
    private int pedestrianTextWidth;
    private int pedestrianDirectionWidth;
    private readonly MotionToolTip pedestrianHelp = new();
    private readonly Label warning = new() { Dock = DockStyle.Top, Visible = false, UseMnemonic = false,
        ForeColor = Theme.Tone(Color.FromArgb(0x83, 0x4D, 0x00)), BackColor = Theme.Tone(Color.FromArgb(0xFF, 0xF4, 0xE0)),
        Padding = new Padding(8, 4, 8, 4), AccessibleName = "보행녹색 겹침 안내" };
    private readonly Label timingError = new() { Dock = DockStyle.Bottom, Visible = false, UseMnemonic = false,
        AutoEllipsis = true, ForeColor = Theme.Alert, Padding = new Padding(8, 0, 8, 0), AccessibleRole = AccessibleRole.Alert };

    internal Func<IReadOnlyList<PedestrianGreen>>? ReadPedestrianGreens { get; set; }
    internal Func<string>? ReadPedestrianWarning { get; set; }
    internal Func<int, int, string?>? ReadTimeError { get; set; }
    internal Func<int, RectangleF, Point, Action?>? PedestrianEdgeAt { get; set; }
    internal event Action? HeaderHeightChanged;
    internal int PreferredHeaderHeight => LogicalToDeviceUnits(HeaderHeight) + PedestrianHeight +
        (warning.Text.Length > 0 ? warning.Height : 0) + (timingError.Text.Length > 0 ? timingError.Height : 0);
    private int PedestrianHeight => Math.Max(LogicalToDeviceUnits(PedestrianRowHeight),
            Controls.OfType<Card>().FirstOrDefault()?.PedestrianControlHeight ?? 0)
            + LogicalToDeviceUnits(PedestrianTopInset) + LogicalToDeviceUnits(PedestrianBottomInset);

    internal event Action<int>? PhaseSelected;
    internal event Action? AddRequested;
    internal event Action? TimeEntryStarted, TimeEntryEnded;
    internal event Action<int>? RemoveRequested;
    internal event Action<int, int>? MoveRequested;

    internal PhaseCardStrip(Func<int> count, Func<int, Content> content, Func<int> selected,
        Func<int, int, string> readTime, Action<int, int, string> writeTime, bool minimumGreen = true)
    {
        this.minimumGreen = minimumGreen;
        this.count = count;
        this.content = content;
        this.selected = selected;
        this.readTime = readTime;
        this.writeTime = writeTime;
        WrapContents = false;
        AutoScroll = true;
        AllowDrop = true;
        FlowDirection = FlowDirection.LeftToRight;
        Padding = new Padding(0, 4, 0, 0);
        AccessibleName = "현시 카드";
        AccessibleRole = AccessibleRole.List;
        add = new AddCard(this);
        Controls.Add(add);
        legend = new TimeLegend(this) { Dock = DockStyle.Left };
        var cycleFont = new Font(Font.FontFamily, 16, FontStyle.Bold);
        cycleSummary.Font = cycleFont;
        cycleSummary.Height = LogicalToDeviceUnits(88);
        cycleSummary.ForeColor = DesktopTheme.CustomColors ? DesktopTheme.AccentText : SystemColors.WindowText;
        cycleSummary.Disposed += (_, _) => cycleFont.Dispose();
        legend.Controls.Add(cycleSummary);
        timingHighlightTimer.Tick += (_, _) => UpdateTimingHighlight();
        Disposed += (_, _) =>
        {
            pedestrianHelp.Dispose();
            timingHighlightTimer.Dispose();
        };
    }

    internal const int HeaderHeight = 280;

    internal void MarkOptimizedTiming(int[] changedGreens, bool cycleChanged)
    {
        ClearTimingHighlight();
        optimizedGreens = changedGreens;
        optimizedCycle = cycleChanged;
        timingHighlightPending = cycleChanged || changedGreens.Length > 0;
        StartTimingHighlight();
    }

    internal void ClearTimingHighlight()
    {
        if (timingHighlightTimer.Enabled)
        {
            timingHighlightTimer.Stop();
            cycleSummary.BackColor = cycleSummaryBackground;
            foreach (var card in Controls.OfType<Card>().Where(card => optimizedGreens.Contains(card.Index)))
                card.Invalidate();
        }
        optimizedGreens = [];
        optimizedCycle = timingHighlightPending = false;
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible) StartTimingHighlight();
        else if (timingHighlightTimer is { Enabled: true }) ClearTimingHighlight();
    }

    private void StartTimingHighlight()
    {
        if (!timingHighlightPending || !Visible || !DesktopTheme.CustomColors) return;
        timingHighlightPending = false;
        fadeTimingHighlight = MotionClock.Allowed;
        timingHighlightStart = Environment.TickCount64;
        cycleSummaryBackground = cycleSummary.BackColor;
        timingHighlightTimer.Interval = fadeTimingHighlight ? 16 : TimingHighlightMilliseconds;
        timingHighlightTimer.Start();
        UpdateTimingHighlight();
    }

    private double TimingHighlightOpacity => !timingHighlightTimer.Enabled ? 0 : !fadeTimingHighlight ? 1 :
        1 - Math.Clamp((Environment.TickCount64 - timingHighlightStart) / (double)TimingHighlightMilliseconds, 0, 1);

    private void UpdateTimingHighlight()
    {
        if (!Visible || !MotionClock.IsOwnerActive(this) ||
            Environment.TickCount64 - timingHighlightStart >= TimingHighlightMilliseconds)
        {
            ClearTimingHighlight();
            return;
        }
        if (optimizedCycle)
            cycleSummary.BackColor = DesktopTheme.Blend(cycleSummaryBackground, DesktopTheme.AccentTint, TimingHighlightOpacity);
        foreach (var card in Controls.OfType<Card>().Where(card => optimizedGreens.Contains(card.Index)))
            card.Invalidate();
    }

    internal void FocusTime(int index, int field)
    {
        var card = Controls.OfType<Card>().FirstOrDefault(card => card.Index == index);
        if (card is null) return;
        ScrollControlIntoView(card);
        card.FocusTime(field);
    }

    internal void FocusPedestrian(int index, string direction)
    {
        var card = Controls.OfType<Card>().FirstOrDefault(item => item.Index == index);
        if (card is null) return;
        ScrollControlIntoView(card);
        if (!card.FocusPedestrianGreen(direction)) card.FocusTime(0);
    }

    private bool TabTime(Card card, int field, bool backwards)
    {
        var cards = count();
        if (cards == 0) return false;
        var next = field * cards + card.Index + (backwards ? -1 : 1);
        if (next < 0) return card.Focus();
        if (next >= cards * (minimumGreen ? 4 : 3))
            return Controls.OfType<Card>().FirstOrDefault(candidate => candidate.HasPedestrianGreens)?.FocusPedestrianGreen() ?? add.Focus();
        FocusTime(next % cards, next / cards);
        return true;
    }

    internal Panel CreatePanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill, Height = PreferredHeaderHeight, Margin = new Padding(0, 4, 0, 4),
            Controls = { this, legend, warning, timingError },
        };
        HeaderHeightChanged += () => { if (panel.Dock == DockStyle.Top) panel.Height = PreferredHeaderHeight; };
        panel.ClientSizeChanged += (_, _) =>
        {
            if (warning.Text.Length == 0 || !SizeWarning(panel.ClientSize.Width)) return;
            HeaderHeightChanged?.Invoke();
        };
        return panel;
    }

    private bool SizeWarning(int width)
    {
        var textHeight = TextRenderer.MeasureText(warning.Text, warning.Font,
            new Size(Math.Max(50, width - warning.Padding.Horizontal), 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        var height = textHeight + warning.Padding.Vertical;
        if (warning.Height == height) return false;
        warning.Height = height;
        return true;
    }

    private void RefreshCycle()
    {
        var cycle = 0d;
        for (var card = 0; card < count(); card++)
            for (var field = 0; field < 3; field++)
                if (double.TryParse(readTime(card, field), out var seconds) && double.IsFinite(seconds)) cycle += seconds;
        cycleSummary.Text = $"주기\n{cycle:0.#}초";
        cycleSummary.AccessibleName = $"전체 신호 주기 {cycle:0.#}초";
    }

    private sealed class TimeLegend : Control
    {
        private readonly PhaseCardStrip strip;

        internal TimeLegend(PhaseCardStrip strip)
        {
            this.strip = strip;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            Width = LogicalToDeviceUnits(96);
            AccessibleName = "현시 시간 항목: 녹색, 황색, 전적색, 최소녹색 (초)";
            strip.Layout += (_, _) => Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var graphics = e.Graphics;
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            graphics.Clear(Parent?.BackColor ?? SystemColors.Control);
            // Rows measured on the cards' height (cards start at the strip's top padding).
            var cardTop = strip.Padding.Top;
            var cardHeight = strip.LogicalToDeviceUnits(CardHeight);
            var count = strip.minimumGreen ? 4 : 3;
            for (var field = 0; field < count; field++)
            {
                var top = cardTop + cardHeight - (4 - field) * RowHeight(strip) - strip.LogicalToDeviceUnits(8);
                var row = new Rectangle(0, top, Width - LogicalToDeviceUnits(8), RowHeight(strip) - LogicalToDeviceUnits(4));
                var lamp = LogicalToDeviceUnits(10); // grid-exempt: 현시 아이콘·테두리 및 표시선
                using (var fill = new SolidBrush(TimeColors[field]))
                    graphics.FillEllipse(fill, row.Left + LogicalToDeviceUnits(2), row.Top + (row.Height - lamp) / 2f, lamp, lamp); // grid-exempt: 현시 아이콘·테두리 및 표시선
                var label = field == count - 1 ? TimeNames[field] + " (초)" : TimeNames[field];
                CenteredText.Draw(graphics, label, Font, Rectangle.FromLTRB(row.Left + lamp + LogicalToDeviceUnits(6), row.Top, row.Right, row.Bottom), // grid-exempt: 현시 아이콘·테두리 및 표시선
                    Theme.Tone(Color.FromArgb(0x1B, 0x24, 0x30)), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
            }
            var pedestrianTop = cardTop + cardHeight + strip.LogicalToDeviceUnits(PedestrianTopInset);
            var icon = LogicalToDeviceUnits(14); // grid-exempt: 현시 아이콘·테두리 및 표시선
            var captionX = LogicalToDeviceUnits(18); // grid-exempt: 현시 아이콘·테두리 및 표시선
            var ink = DesktopTheme.CustomColors ? SignalPlanSketch.PedestrianGuideOutline : SystemColors.WindowText;
            Glyphs.Draw(graphics, "walk", new RectangleF(1, pedestrianTop + 1, icon, icon), ink);
            CenteredText.Draw(graphics, "보행녹색\n시작·지속 (초)", Font,
                new Rectangle(captionX, pedestrianTop, Width - captionX, strip.PedestrianHeight),
                SystemInformation.HighContrast ? SystemColors.WindowText : DesktopTheme.Text,
                TextFormatFlags.Left | TextFormatFlags.NoPadding);
        }
    }

    private const int CardHeight = 240;

    internal int CardCount => Controls.OfType<Card>().Count();

    internal void RefreshCards()
    {
        RefreshCycle();
        var wanted = Math.Max(0, count());
        var greens = (ReadPedestrianGreens?.Invoke() ?? []).ToLookup(green => green.Phase);
        var previousHeight = PreferredHeaderHeight;
        hasPedestrianGreens = greens.Count > 0;
        var message = ReadPedestrianWarning?.Invoke() ?? "";
        if (warning.Text != message)
        {
            warning.Text = message;
            warning.Visible = message.Length > 0;
            if (message.Length > 0) SizeWarning(Parent?.ClientSize.Width ?? ClientSize.Width);
        }
        pedestrianTextWidth = greens.SelectMany(group => group)
            .Select(green => TextRenderer.MeasureText(green.Text, Font).Width)
            .DefaultIfEmpty(0).Max();
        pedestrianDirectionWidth = Math.Max(LogicalToDeviceUnits(MinimumPedestrianDirectionWidth),
            greens.SelectMany(group => group).Select(green => TextRenderer.MeasureText(DirectionCombo.DirectionCode(green.Direction),
                Font, Size.Empty, TextFormatFlags.NoPadding).Width)
                .DefaultIfEmpty(0).Max() + LogicalToDeviceUnits(24));
        SuspendLayout();
        var cards = Controls.OfType<Card>().ToList();
        while (cards.Count > wanted)
        {
            cards[^1].Dispose();
            cards.RemoveAt(cards.Count - 1);
        }
        while (cards.Count < wanted)
        {
            var card = new Card(this, cards.Count);
            Controls.Add(card);
            cards.Add(card);
        }
        // The "+" stays after the last card.
        Controls.SetChildIndex(add, Controls.Count - 1);
        FitCards();
        ResumeLayout();
        foreach (var card in cards)
        {
            card.Refresh();
            card.SetPedestrianGreens(greens[card.Index]);
        }
        RefreshTimingErrors();
        var timeLabels = string.Join(", ", TimeNames.Take(minimumGreen ? 4 : 3));
        legend.AccessibleName = $"현시 시간 항목: {timeLabels} (초)" +
            " · 보행녹색 시작과 지속시간 (초)";
        legend.Invalidate();
        if (PreferredHeaderHeight != previousHeight) HeaderHeightChanged?.Invoke();
        var current = selected();
        if (current >= 0 && current < cards.Count) ScrollControlIntoView(cards[current]);
    }

    private void RefreshTimingErrors()
    {
        if (ReadTimeError is null) return;
        string? first = null;
        foreach (var card in Controls.OfType<Card>())
        {
            var message = card.RefreshTimeErrors(ReadTimeError);
            first ??= message;
        }
        timingError.Height = timingError.Font.Height + timingError.Padding.Vertical;
        timingError.Text = first ?? "";
        timingError.AccessibleName = first;
        timingError.Visible = first is not null;
    }

    internal void ResetTimeEdits()
    {
        foreach (var card in Controls.OfType<Card>()) card.TimeEdited = false;
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        FitCards();
    }

    // Cards share the width, between a readable minimum and a maximum, scaled to the screen DPI.
    private void FitCards()
    {
        var cards = Controls.OfType<Card>().ToArray();
        var gap = LogicalToDeviceUnits(8);
        var height = LogicalToDeviceUnits(CardHeight);
        var addWidth = LogicalToDeviceUnits(40);
        add.Size = new Size(addWidth, height + PedestrianHeight);
        add.Margin = new Padding(cards.Length == 0 ? 0 : gap, 0, 0, 4);
        if (cards.Length == 0) return;
        var minimum = LogicalToDeviceUnits(104);
        if (hasPedestrianGreens)
        {
            // The remaining width covers the inset of the timing fields, the gap and the rounded button padding.
            minimum = Math.Max(minimum, pedestrianTextWidth + pedestrianDirectionWidth + LogicalToDeviceUnits(40));
        }
        var maximum = Math.Max(minimum, LogicalToDeviceUnits(152));
        var width = (ClientSize.Width - Padding.Horizontal - addWidth - gap * cards.Length) / cards.Length;
        width = Math.Clamp(width, minimum, maximum);
        foreach (var card in cards)
        {
            card.Size = new Size(width, height + PedestrianHeight);
            card.Margin = new Padding(0, 0, card == cards[^1] ? 0 : gap, 4);
        }
    }

    // Drop position among the cards for a point in screen coordinates: before the card under the pointer
    // (or after the last card).
    private int DropIndex(Point screen)
    {
        var point = PointToClient(screen);
        var cards = Controls.OfType<Card>().ToArray();
        for (var i = 0; i < cards.Length; i++)
            if (point.X < cards[i].Left + cards[i].Width / 2) return i;
        return cards.Length;
    }

    private void SetDropMark(int index)
    {
        if (dropAt == index) return;
        dropAt = index;
        Invalidate();
    }

    protected override void OnDragOver(DragEventArgs drgevent)
    {
        base.OnDragOver(drgevent);
        DragOverCards(drgevent);
    }

    // Cards and their boxes pass the drag on to the strip, so a card can be dropped anywhere in the row.
    private void DragOverCards(DragEventArgs drgevent)
    {
        if (drgevent.Data?.GetDataPresent(DragFormat) != true) return;
        drgevent.Effect = DragDropEffects.Move;
        SetDropMark(DropIndex(new Point(drgevent.X, drgevent.Y)));
    }

    private void Forward(Control control)
    {
        control.AllowDrop = true;
        control.DragOver += (_, e) => DragOverCards(e);
        control.DragDrop += (_, e) => DropCard(e);
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        SetDropMark(-1);
    }

    protected override void OnDragDrop(DragEventArgs drgevent)
    {
        base.OnDragDrop(drgevent);
        DropCard(drgevent);
    }

    private void DropCard(DragEventArgs drgevent)
    {
        SetDropMark(-1);
        if (drgevent.Data?.GetData(DragFormat) is not int from) return;
        var to = DropIndex(new Point(drgevent.X, drgevent.Y));
        // Dropping after itself leaves the order as it is.
        if (to > from) to--;
        if (to != from) MoveRequested?.Invoke(from, to);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (dropAt < 0) return;
        var cards = Controls.OfType<Card>().ToArray();
        var x = dropAt < cards.Length ? cards[dropAt].Left - LogicalToDeviceUnits(4) : cards.Length > 0 ? cards[^1].Right + LogicalToDeviceUnits(3) : 0; // grid-exempt: 현시 아이콘·테두리 및 표시선
        using var mark = new Pen(DesktopTheme.Accent, LogicalToDeviceUnits(3)); // grid-exempt: 현시 아이콘·테두리 및 표시선
        e.Graphics.DrawLine(mark, x, LogicalToDeviceUnits(4), x, ClientSize.Height - LogicalToDeviceUnits(6)); // grid-exempt: 현시 아이콘·테두리 및 표시선
    }

    // Shared by the cards: start dragging a phase; the "+" turns into the bin until the drag ends.
    private void Drag(Card card)
    {
        add.Bin = true;
        try { card.DoDragDrop(new DataObject(DragFormat, card.Index), DragDropEffects.Move); }
        finally
        {
            add.Bin = false;
            SetDropMark(-1);
        }
    }

    private sealed class Card : Control
    {
        private readonly PhaseCardStrip strip;
        private readonly TextBox[] times = new TextBox[4];
        private readonly Label[] captions = new Label[4];
        private bool hovered, refreshing;
        private Point? pressed;

        internal int Index { get; }
        internal void FocusTime(int field)
        {
            if (times[field].Focus()) times[field].SelectAll();
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData is Keys.Tab or (Keys.Shift | Keys.Tab) &&
                Array.FindIndex(times, box => box.Focused) is var field and >= 0)
                return strip.TabTime(this, field, (keyData & Keys.Shift) != 0);
            return base.ProcessDialogKey(keyData);
        }

        private readonly DirectionCombo pedestrianDirection = new()
        {
            DropDownStyle = ComboBoxStyle.DropDownList, Visible = false, TabIndex = 10,
        };
        private readonly RoundedButton pedestrianTime = new()
        {
            UseMnemonic = false, Visible = false, TabIndex = 11, Padding = new Padding(0, 0, 0, 0),
        };
        private readonly Label noPedestrian = new()
        {
            Text = "보행 없음", TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.WindowText,
        };
        private PedestrianGreen[] pedestrianGreens = [];

        internal bool HasPedestrianGreens => pedestrianGreens.Length != 0;
        internal bool FocusPedestrianGreen() => pedestrianDirection.Focus();
        internal bool FocusPedestrianGreen(string direction)
        {
            var index = Array.FindIndex(pedestrianGreens, entry =>
                entry.Direction == direction || entry.Direction.StartsWith(direction + " ", StringComparison.Ordinal));
            if (index < 0) return false;
            pedestrianDirection.SelectedIndex = index;
            return pedestrianTime.Focus();
        }

        internal int PedestrianControlHeight => pedestrianDirection.PreferredHeight;

        internal void SetPedestrianGreens(IEnumerable<PedestrianGreen> greens)
        {
            pedestrianGreens = greens.ToArray();
            var selection = pedestrianDirection.SelectedItem as string;
            var directions = pedestrianGreens.Select(entry => entry.Direction).ToArray();
            if (!pedestrianDirection.Items.Cast<string>().SequenceEqual(directions))
            {
                pedestrianDirection.Items.Clear();
                pedestrianDirection.Items.AddRange(directions);
                if (HasPedestrianGreens)
                    pedestrianDirection.SelectedIndex = Math.Max(0, Array.IndexOf(directions, selection));
            }
            pedestrianDirection.Visible = pedestrianTime.Visible = HasPedestrianGreens;
            noPedestrian.Visible = !HasPedestrianGreens;
            pedestrianDirection.DropDownWidth = directions.Select(direction =>
                TextRenderer.MeasureText(direction, pedestrianDirection.Font).Width + LogicalToDeviceUnits(24))
                .DefaultIfEmpty(Math.Max(1, pedestrianDirection.Width)).Max();
            ShowSelectedPedestrianGreen();
        }

        private void ShowSelectedPedestrianGreen()
        {
            if (pedestrianDirection.SelectedIndex < 0)
            {
                pedestrianTime.Text = "";
                pedestrianTime.AccessibleName = null;
                strip.pedestrianHelp.SetToolTip(pedestrianDirection, null);
                strip.pedestrianHelp.SetToolTip(pedestrianTime, null);
                return;
            }
            var entry = pedestrianGreens[pedestrianDirection.SelectedIndex];
            strip.pedestrianHelp.SetToolTip(pedestrianDirection, entry.Direction);
            pedestrianTime.Text = entry.Text;
            pedestrianTime.AccessibleName = entry.AccessibleText + " 편집";
            strip.pedestrianHelp.SetToolTip(pedestrianTime, entry.AccessibleText);
        }

        internal Card(PhaseCardStrip strip, int index)
        {
            this.strip = strip;
            Index = index;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.ListItem;
            for (var field = 0; field < times.Length; field++)
            {
                var column = field;
                captions[field] = new Label
                {
                    Text = TimeNames[field], AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent,
                    ForeColor = Theme.Tone(Color.FromArgb(0x5B, 0x66, 0x75)), Cursor = Cursors.Default,
                };
                times[field] = new TextBox
                {
                    TextAlign = HorizontalAlignment.Center, BorderStyle = BorderStyle.None,
                    AccessibleName = $"{index + 1}현시 {TimeNames[field]} (초)",
                };
                times[field].MouseClick += (_, _) => times[column].SelectAll();
                times[field].TextChanged += (_, _) =>
                {
                    MotionToolTip.HideShown();
                    if (refreshing) return;
                    TimeEdited = true;
                    strip.writeTime(Index, column, times[column].Text);
                };
                times[field].Enter += (_, _) => { if (strip.selected() != Index) strip.PhaseSelected?.Invoke(Index); };
                times[field].GotFocus += (_, _) => { strip.TimeEntryStarted?.Invoke(); Invalidate(); };
                times[field].LostFocus += (_, _) => { strip.TimeEntryEnded?.Invoke(); MotionToolTip.HideShown(); Invalidate(); };
                Controls.Add(captions[field]);
                Controls.Add(times[field]);
                strip.Forward(captions[field]);
                strip.Forward(times[field]);
            }
            pedestrianDirection.AccessibleName = $"{index + 1}현시 보행녹색 접근로 방향";
            pedestrianDirection.SelectedIndexChanged += (_, _) => ShowSelectedPedestrianGreen();
            pedestrianDirection.Enter += (_, _) => { if (strip.selected() != Index) strip.PhaseSelected?.Invoke(Index); };
            pedestrianTime.Click += (_, _) =>
            {
                if (pedestrianDirection.SelectedIndex >= 0)
                    pedestrianGreens[pedestrianDirection.SelectedIndex].Edit();
            };
            Controls.Add(pedestrianDirection);
            Controls.Add(pedestrianTime);
            Controls.Add(noPedestrian);
            strip.Forward(this);
            // 5·6-leg phases have no minimum green of their own.
            times[3].Visible = strip.minimumGreen;
            var menu = MenuRenderer.Context();
            menu.Items.Add($"{index + 1}현시 삭제", null, (_, _) => strip.RemoveRequested?.Invoke(Index));
            menu.Opening += (_, e) => menu.Items[0].Enabled = strip.count() > 1;
            DesktopTheme.Apply(menu);
            ContextMenuStrip = menu;
            Disposed += (_, _) => menu.Dispose();
        }

        internal bool TimeEdited { get; set; }

        internal string? RefreshTimeErrors(Func<int, int, string?> read)
        {
            var pending = !TimeEdited && strip.content(Index).Pending;
            string? first = null;
            for (var field = 0; field < (strip.minimumGreen ? 4 : 3); field++)
            {
                var message = pending ? null : read(Index, field);
                times[field].AccessibleDescription = message;
                first ??= message;
            }
            Invalidate();
            return first;
        }

        // Times from the phase table; a box being typed in keeps its text.
        public override void Refresh()
        {
            refreshing = true;
            try
            {
                for (var field = 0; field < times.Length; field++)
                {
                    var text = strip.readTime(Index, field);
                    if (!times[field].Focused && times[field].Text != text) times[field].Text = text;
                }
            }
            finally { refreshing = false; }
            Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            // Layout runs while the constructor adds the boxes.
            if (times.Any(box => box is null) || captions.Any(caption => caption is null)) return;
            // One box per time under the diagram, in the rows of the legend, behind a small lamp of its colour.
            var pad = LogicalToDeviceUnits(8);
            var lamp = LogicalToDeviceUnits(16); // grid-exempt: 현시 아이콘·테두리 및 표시선
            for (var field = 0; field < times.Length; field++)
            {
                captions[field].Visible = false;
                var height = times[field].PreferredHeight;
                var top = RowTop(this, field) + (RowHeight(this) - LogicalToDeviceUnits(4) - height) / 2 + CenteredText.EditShift(this);
                var fieldWidth = Width - 2 * pad - lamp;
                times[field].SetBounds(pad + lamp, top, fieldWidth, height);
            }
            var timeBounds = TimeFrameBounds(times[0]);
            var directionWidth = Math.Max(LogicalToDeviceUnits(MinimumPedestrianDirectionWidth), strip.pedestrianDirectionWidth);
            var gap = LogicalToDeviceUnits(4);
            var topOfPedestrianRow = LogicalToDeviceUnits(CardHeight) + LogicalToDeviceUnits(PedestrianTopInset);
            noPedestrian.SetBounds(timeBounds.Left, topOfPedestrianRow, timeBounds.Width, strip.PedestrianHeight - LogicalToDeviceUnits(PedestrianTopInset + PedestrianBottomInset));
            pedestrianDirection.SetBounds(timeBounds.Left, topOfPedestrianRow, directionWidth, PedestrianControlHeight);
            pedestrianTime.SetBounds(timeBounds.Left + directionWidth + gap, topOfPedestrianRow,
                Math.Max(1, timeBounds.Width - directionWidth - gap), pedestrianDirection.Height);
        }

        private RectangleF DiagramBounds()
        {
            var top = LogicalToDeviceUnits(16) + Font.Height;
            var side = Math.Min(Width - LogicalToDeviceUnits(16), RowTop(this, 0) - top - LogicalToDeviceUnits(4));
            return new RectangleF((Width - side) / 2f, top, side, side);
        }

        private Rectangle TimeFrameBounds(TextBox editor)
        {
            // The frame stays in the row; only the box inside it goes down.
            var bounds = editor.Bounds with { Y = editor.Top - CenteredText.EditShift(this) };
            return Rectangle.Inflate(bounds, LogicalToDeviceUnits(3), LogicalToDeviceUnits(3)); // grid-exempt: 현시 아이콘·테두리 및 표시선
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) pressed = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = strip.PedestrianEdgeAt?.Invoke(Index, DiagramBounds(), e.Location) is not null ? Cursors.Hand : Cursors.Default;
            if (pressed is not { } start || e.Button != MouseButtons.Left) return;
            var size = SystemInformation.DragSize;
            if (Math.Abs(e.X - start.X) < size.Width && Math.Abs(e.Y - start.Y) < size.Height) return;
            pressed = null;
            strip.Drag(this);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (pressed is null || e.Button != MouseButtons.Left) return;
            pressed = null;
            var action = strip.PedestrianEdgeAt?.Invoke(Index, DiagramBounds(), e.Location);
            Focus();
            strip.PhaseSelected?.Invoke(Index);
            action?.Invoke();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (e is MouseEventArgs) return;
            Focus();
            strip.PhaseSelected?.Invoke(Index);
        }

        protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            var cards = strip.Controls.OfType<Card>().ToArray();
            var target = e.KeyCode switch { Keys.Left => Index - 1, Keys.Right => Index + 1, Keys.Space or Keys.Enter => Index, _ => -2 };
            if (e.KeyCode == Keys.Delete && strip.count() > 1)
            {
                strip.RemoveRequested?.Invoke(Index);
                e.Handled = true;
                return;
            }
            if (target < 0 || target >= cards.Length) return;
            cards[target].Focus();
            strip.PhaseSelected?.Invoke(target);
            e.Handled = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Parent?.BackColor ?? SystemColors.Control);
            if (ContainsFocus) MotionToolTip.HideShown();
            var data = strip.content(Index);
            var timesText = string.Join(" · ", TimeNames.Take(strip.minimumGreen ? 4 : 3).Select((name, field) => $"{name} {strip.readTime(Index, field)}"));
            AccessibleName = $"{data.Title} · {timesText}";
            var picked = strip.selected() == Index;
            var contrast = SystemInformation.HighContrast;
            var fill = contrast ? SystemColors.Window : picked ? Theme.Tone(Color.FromArgb(0xEF, 0xEA, 0xFD)) : hovered ? Theme.Tone(Color.FromArgb(0xF8, 0xF7, 0xFD)) : DesktopTheme.Surface;
            var border = contrast ? (picked ? SystemColors.Highlight : SystemColors.WindowText)
                : picked ? Theme.Tone(Color.FromArgb(0x6C, 0x47, 0xE8)) : !data.Valid && !data.Pending ? Theme.Tone(Color.FromArgb(0xC2, 0x2B, 0x36)) : Theme.Tone(Color.FromArgb(0xD5, 0xD9, 0xE0));
            RoundedChrome.Draw(graphics, new Rectangle(0, 0, Width - 1, Height - 1), DeviceDpi, fill, border);
            if (picked && !contrast)
            {
                using var accent = new Pen(border, 2);
                using var outline = Rounded(new RectangleF(1, 1, Width - 3, Height - 3), LogicalToDeviceUnits(10)); // grid-exempt: 현시 아이콘·테두리 및 표시선
                graphics.DrawPath(accent, outline);
            }
            // The button and native combo paint their rounded corners over the parent background.
            if (BackColor != fill) BackColor = fill;
            var ink = contrast ? SystemColors.WindowText : Theme.Tone(Color.FromArgb(0x1B, 0x24, 0x30));
            using var bold = new Font(Font, FontStyle.Bold);
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
            var line = Font.Height + 1;
            CenteredText.Draw(graphics, data.Title, bold, new Rectangle(4, LogicalToDeviceUnits(8), Width - 8, line),
                picked && !contrast ? Theme.Tone(Color.FromArgb(0x4B, 0x2F, 0xB8)) : ink, flags);
            for (var field = 0; field < times.Length; field++)
            {
                if (!times[field].Visible) continue;
                var size = LogicalToDeviceUnits(8);
                using var fillLamp = new SolidBrush(TimeColors[field]);
                graphics.FillEllipse(fillLamp, LogicalToDeviceUnits(10), RowTop(this, field) + (RowHeight(this) - LogicalToDeviceUnits(4) - size) / 2f, size, size); // grid-exempt: 현시 아이콘·테두리 및 표시선
                var editor = times[field];
                var fieldBounds = TimeFrameBounds(editor);
                var invalid = !string.IsNullOrEmpty(editor.AccessibleDescription);
                var fieldBorder = contrast ? SystemColors.WindowText : invalid ? Theme.Alert
                    : editor.Focused ? DesktopTheme.Accent : DesktopTheme.InputBorder;
                if (field == 0 && !contrast && !invalid && strip.optimizedGreens.Contains(Index))
                    fieldBorder = DesktopTheme.Blend(fieldBorder, DesktopTheme.AccentText, strip.TimingHighlightOpacity);
                RoundedChrome.Draw(graphics, fieldBounds, DeviceDpi, editor.BackColor, fieldBorder);
            }
            if (HasPedestrianGreens)
            {
                var bounds = TimeFrameBounds(times[0]);
                var y = LogicalToDeviceUnits(CardHeight);
                var smoothing = graphics.SmoothingMode;
                graphics.SmoothingMode = SmoothingMode.None;
                using var rule = new Pen(contrast ? SystemColors.WindowText : DesktopTheme.InputBorder);
                graphics.DrawLine(rule, bounds.Left, y, bounds.Right - 1, y);
                graphics.SmoothingMode = smoothing;
            }
            var diagramBounds = DiagramBounds();
            if (diagramBounds.Height > 12) data.Diagram?.Invoke(graphics, diagramBounds);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(graphics, Rectangle.Inflate(ClientRectangle, -4, -4));
        }
    }

    private sealed class DirectionCombo : ComboBox, ICompactComboLabel
    {
        public string CompactText => DirectionCode(SelectedItem as string ?? Text);

        internal static string DirectionCode(string label)
        {
            var crossing = label.IndexOf(" 횡단보도", StringComparison.Ordinal);
            return crossing < 0 ? label : label[..crossing];
        }
    }

    // "+" after the last card; the red bin while a card is dragged.
    private sealed class AddCard : Control
    {
        private readonly PhaseCardStrip strip;
        private bool hovered, bin, over;

        internal bool Bin
        {
            get => bin;
            set { bin = value; over = false; AccessibleName = bin ? "현시 삭제 (여기에 놓기)" : "현시 추가"; Invalidate(); }
        }

        internal AddCard(PhaseCardStrip strip)
        {
            this.strip = strip;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            TabStop = true;
            AllowDrop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = "현시 추가";
            strip.pedestrianHelp.SetToolTip(this, "현시 추가 · 현시 카드를 여기로 끌어 놓으면 삭제");
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!bin) strip.AddRequested?.Invoke();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Space or Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
        }

        protected override void OnDragEnter(DragEventArgs drgevent)
        {
            base.OnDragEnter(drgevent);
            if (drgevent.Data?.GetDataPresent(DragFormat) != true) return;
            drgevent.Effect = strip.count() > 1 ? DragDropEffects.Move : DragDropEffects.None;
            over = true;
            strip.SetDropMark(-1);
            Invalidate();
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            over = false;
            Invalidate();
        }

        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            base.OnDragDrop(drgevent);
            over = false;
            if (drgevent.Data?.GetData(DragFormat) is int index && strip.count() > 1) strip.RemoveRequested?.Invoke(index);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Parent?.BackColor ?? SystemColors.Control);
            var box = new Rectangle(0, 0, Width - 1, Height - 1);
            var red = Theme.Tone(Color.FromArgb(0xC2, 0x2B, 0x36));
            if (bin)
            {
                RoundedChrome.Draw(graphics, box, DeviceDpi, over ? Theme.Tone(Color.FromArgb(0xFD, 0xE7, 0xE9)) : Theme.Tone(Color.FromArgb(0xFE, 0xF4, 0xF5)), red);
                DrawBin(graphics, new RectangleF(Width / 2f - Width * .22f, Height / 2f - Width * .3f, Width * .44f, Width * .52f), red);
                CenteredText.Draw(graphics, "삭제", Font, new Rectangle(0, Height / 2 + (int)(Width * .3f), Width, Font.Height + 6), red,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                return;
            }
            var accent = Theme.Tone(Color.FromArgb(0x6C, 0x47, 0xE8));
            using (var path = new GraphicsPath())
            {
                var r = LogicalToDeviceUnits(10) * 2; // grid-exempt: 현시 아이콘·테두리 및 표시선
                path.AddArc(box.X, box.Y, r, r, 180, 90);
                path.AddArc(box.Right - r, box.Y, r, r, 270, 90);
                path.AddArc(box.Right - r, box.Bottom - r, r, r, 0, 90);
                path.AddArc(box.X, box.Bottom - r, r, r, 90, 90);
                path.CloseFigure();
                using var fill = new SolidBrush(hovered || Focused ? Theme.Tone(Color.FromArgb(0xEF, 0xEA, 0xFD)) : DesktopTheme.Surface);
                graphics.FillPath(fill, path);
                using var dashed = new Pen(accent, 1.4f) { DashStyle = DashStyle.Dash };
                graphics.DrawPath(dashed, path);
            }
            using var plus = new Pen(accent, LogicalToDeviceUnits(3)) { StartCap = LineCap.Round, EndCap = LineCap.Round }; // grid-exempt: 현시 아이콘·테두리 및 표시선
            var c = new PointF(Width / 2f, Height / 2f);
            var arm = Math.Min(Width, Height) * .18f;
            graphics.DrawLine(plus, c.X - arm, c.Y, c.X + arm, c.Y);
            graphics.DrawLine(plus, c.X, c.Y - arm, c.X, c.Y + arm);
        }

        private static void DrawBin(Graphics graphics, RectangleF area, Color color)
        {
            using var pen = new Pen(color, Math.Max(1.5f, area.Width * .09f)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            var lid = area.Top + area.Height * .18f;
            graphics.DrawLine(pen, area.Left, lid, area.Right, lid);
            graphics.DrawLine(pen, area.Left + area.Width * .35f, area.Top, area.Right - area.Width * .35f, area.Top);
            graphics.DrawLine(pen, area.Left + area.Width * .35f, area.Top, area.Left + area.Width * .35f, lid);
            graphics.DrawLine(pen, area.Right - area.Width * .35f, area.Top, area.Right - area.Width * .35f, lid);
            graphics.DrawPolygon(pen, [new PointF(area.Left + area.Width * .1f, lid), new PointF(area.Right - area.Width * .1f, lid),
                new PointF(area.Right - area.Width * .2f, area.Bottom), new PointF(area.Left + area.Width * .2f, area.Bottom)]);
            for (var i = 1; i <= 2; i++)
            {
                var x = area.Left + area.Width * (.2f + .3f * i);
                graphics.DrawLine(pen, x - area.Width * .1f, lid + area.Height * .18f, x - area.Width * .12f, area.Bottom - area.Height * .14f);
            }
        }
    }

    private static GraphicsPath Rounded(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
