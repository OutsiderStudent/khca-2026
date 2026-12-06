using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Lane marking picker (user request 2026-11-30): the lane marking pictures (RoadMarkings, 별표 6 shapes) of the lane choices; a click sets the
// marking and so the movements of the lane. One lane: the picker closes after the choice. All lanes of an
// approach ("일괄 수정"): it starts at the first lane and moves on to the next lane after each choice, closing
// after the last one. Number keys follow the displayed order; "이전 차로"/"다음 차로" move without changing.
internal sealed class LaneMarkingDialog : ThemedDialog
{
    internal static readonly SignalTurn[] StandardChoices =
        [SignalTurn.Left, SignalTurn.Through, SignalTurn.Right, SignalTurn.Left | SignalTurn.Through,
            SignalTurn.Left | SignalTurn.Through | SignalTurn.Right, SignalTurn.Through | SignalTurn.Right,
            SignalTurn.Left | SignalTurn.Right];

    private readonly string approach;
    private readonly int count;
    private readonly bool batch;
    private readonly int columns;
    private readonly RoadMarkingStyle style;
    private readonly SignalTurn[] choices;
    private readonly SignalTurn[] shortcuts;
    private IEnumerable<Tile> Tiles => tiles.Controls.OfType<Tile>().Concat(uTurnTiles.Controls.OfType<Tile>());
    private readonly Func<int, SignalTurn> current;
    private readonly Action<int, SignalTurn> apply;
    private readonly string? instructions;
    private readonly Label heading = new() { AutoSize = true, Margin = new Padding(0, 0, 0, 4) };
    private readonly Label progress = new() { AutoSize = true, Margin = new Padding(0, 0, 0, 12), ForeColor = DesktopTheme.Muted };
    private readonly FlowLayoutPanel tiles = new() { AutoSize = true, WrapContents = true, Margin = Padding.Empty };
    private readonly FlowLayoutPanel uTurnTiles = new() { AutoSize = true, WrapContents = true, Margin = Padding.Empty };
    private readonly RoundedButton previous, next;
    private Font? bold;

    internal int Lane { get; private set; }

    internal LaneMarkingDialog(string approach, int count, int start, bool batch, SignalTurn[] choices,
        Func<int, SignalTurn> current, Action<int, SignalTurn> apply, string? instructions = null, int columns = 5,
        RoadMarkingStyle style = RoadMarkingStyle.General)
        : base(batch ? "노면표시 일괄 수정" : "차로 노면표시")
    {
        this.approach = approach;
        this.count = count;
        this.batch = batch;
        this.columns = columns;
        this.style = style;
        shortcuts = choices.Where(turns => turns != SignalTurn.None).ToArray();
        this.choices = style == RoadMarkingStyle.Roundabout
            ? [.. StandardChoices, SignalTurn.UTurn, SignalTurn.Left | SignalTurn.UTurn,
                SignalTurn.Through | SignalTurn.UTurn, SignalTurn.Left | SignalTurn.Through | SignalTurn.UTurn,
                SignalTurn.Left | SignalTurn.Through | SignalTurn.Right | SignalTurn.UTurn, SignalTurn.None]
            : [.. shortcuts, SignalTurn.None];
        this.instructions = instructions;
        this.current = current;
        this.apply = apply;
        Lane = Math.Clamp(start, 0, Math.Max(0, count - 1));
        ShowClose = true;
        Body.Controls.Add(heading);
        Body.Controls.Add(progress);
        if (style == RoadMarkingStyle.Roundabout)
            Body.Controls.Add(new Label { Text = "일반", AutoSize = true, Margin = new Padding(0, 0, 0, 6) });
        Body.Controls.Add(tiles);
        if (style == RoadMarkingStyle.Roundabout)
        {
            Body.Controls.Add(new Label { Text = "유턴 포함", AutoSize = true, Margin = new Padding(0, 2, 0, 6) });
            Body.Controls.Add(uTurnTiles);
        }
        var close = DialogButton("닫기", DialogResult.Cancel);
        Buttons.Controls.Add(close);
        if (style == RoadMarkingStyle.Roundabout)
        {
            var reset = DialogButton("0 초기화", DialogResult.None);
            reset.Click += (_, _) => Pick(SignalTurn.None);
            Buttons.Controls.Add(reset);
        }
        CancelButton = close;
        previous = DialogButton("이전 차로", DialogResult.None);
        next = DialogButton("다음 차로", DialogResult.None);
        previous.Click += (_, _) => Move(-1);
        next.Click += (_, _) => Move(1);
        LeftButtons.Controls.Add(previous);
        LeftButtons.Controls.Add(next);
        ShowLane(false);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        bold = new Font(Font, FontStyle.Bold);
        heading.Font = bold;
        FitToCards();
        if (style == RoadMarkingStyle.General) FocusCurrent();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (style == RoadMarkingStyle.Roundabout) FocusCurrent();
    }

    private void FitToCards()
    {
        var rowWidth = Tiles.Take(columns).Sum(tile => tile.Width + tile.Margin.Horizontal);
        if (style == RoadMarkingStyle.Roundabout)
        {
            foreach (var group in new[] { tiles, uTurnTiles })
            {
                var first = (Tile)group.Controls[0];
                var rows = (group.Controls.Count + columns - 1) / columns;
                group.AutoSize = false;
                group.Anchor = AnchorStyles.Left;
                group.Size = new Size(rowWidth, rows * (first.Height + first.Margin.Vertical));
            }
        }
        else tiles.MaximumSize = new Size(rowWidth, 0);
        progress.MaximumSize = new Size(rowWidth, 0);
        FitHeight(rowWidth + Body.Padding.Horizontal + Padding.Horizontal);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.D0 or Keys.NumPad0)
        {
            Pick(SignalTurn.None);
            e.Handled = e.SuppressKeyPress = true;
            return;
        }
        var number = e.KeyCode is >= Keys.D1 and <= Keys.D9 ? e.KeyCode - Keys.D1 :
            e.KeyCode is >= Keys.NumPad1 and <= Keys.NumPad9 ? e.KeyCode - Keys.NumPad1 : -1;
        if (number >= 0 && number < shortcuts.Length)
        {
            Pick(shortcuts[number]);
            e.Handled = e.SuppressKeyPress = true;
        }
    }

    // Sets the marking of the current lane; in batch mode goes on to the next lane, after the last one closes.
    internal void Pick(SignalTurn turns)
    {
        if (!choices.Contains(turns)) return;
        apply(Lane, turns);
        if (batch && Lane < count - 1)
        {
            Lane++;
            ShowLane(true);
            return;
        }
        DialogResult = DialogResult.OK;
        if (Visible) Close();
    }

    private void Move(int step)
    {
        Lane = Math.Clamp(Lane + step, 0, count - 1);
        ShowLane(true);
    }

    private void ShowLane(bool focus)
    {
        if (tiles.Controls.Count == 0)
        {
            tiles.SuspendLayout();
            uTurnTiles.SuspendLayout();
            for (var i = 0; i < choices.Length; i++)
            {
                var roundabout = style == RoadMarkingStyle.Roundabout;
                if (roundabout && choices[i] == SignalTurn.None) continue;
                var panel = roundabout && i >= StandardChoices.Length ? uTurnTiles : tiles;
                var tile = new Tile(choices[i], style, choices[i] == SignalTurn.None ? 0 : Array.IndexOf(shortcuts, choices[i]) + 1);
                tile.Click += (_, _) => Pick(tile.Turns);
                if (roundabout)
                {
                    tile.Height = 88;
                    tile.Navigate = step =>
                    {
                        var ordered = Tiles.ToList();
                        var next = ordered.IndexOf(tile) + step;
                        if (next >= 0 && next < ordered.Count) ordered[next].Focus();
                    };
                }
                panel.Controls.Add(tile);
                if (panel.Controls.Count % columns == 0 || i + 1 == choices.Length)
                {
                    tile.Margin = new Padding(0, 0, 0, tile.Margin.Bottom);
                    panel.SetFlowBreak(tile, true);
                }
            }
            tiles.ResumeLayout();
            uTurnTiles.ResumeLayout();
        }
        heading.Text = $"{approach} 접근로 · {Lane + 1}차로 노면표시";
        var shortcutHint = shortcuts.Length switch
        {
            0 => "\n숫자 키 0으로 초기화할 수 있습니다.",
            1 => "\n숫자 키 1로 선택하고 0으로 초기화할 수 있습니다.",
            _ => $"\n숫자 키 1~{shortcuts.Length}로 선택하고 0으로 초기화할 수 있습니다.",
        };
        var now = current(Lane);
        var custom = style == RoadMarkingStyle.Roundabout && !choices.Contains(now)
            ? $"\n현재: {CurrentName(now)} (직접 지정)" : "";
        progress.Text = string.Join("   ", Enumerable.Range(0, count).Select(i =>
            $"{(i == Lane ? "▶ " : "")}{i + 1}차로 {CurrentName(current(i))}")) +
            custom + (batch ? "\n노면표시를 고르면 다음 차로로 넘어갑니다." : "") +
            (instructions is null ? "" : $"\n{instructions}") + shortcutHint;
        foreach (var tile in Tiles) tile.Selected = tile.Turns != SignalTurn.None && tile.Turns == now;
        previous.Enabled = Lane > 0;
        next.Enabled = Lane < count - 1;
        if (focus)
        {
            FitToCards();
            FocusCurrent();
        }
    }

    private void FocusCurrent()
    {
        var available = Tiles;
        var selected = available.FirstOrDefault(tile => tile.Selected);
        if (selected is null && style == RoadMarkingStyle.Roundabout && !choices.Contains(current(Lane)))
        {
            if (CancelButton is Control close) ActiveControl = close;
            return;
        }
        (selected ?? available.FirstOrDefault())?.Focus();
    }

    private string CurrentName(SignalTurn turns) => style == RoadMarkingStyle.Roundabout && turns != SignalTurn.None
        ? RoadMarkings.Directions(turns) : Name(turns);

    private static string Name(SignalTurn turns) => turns == SignalTurn.None ? "미지정" : SignalAnalysis.TurnName(turns);

    protected override void Dispose(bool disposing)
    {
        if (disposing) bold?.Dispose();
        base.Dispose(disposing);
    }

    private sealed class Tile : Control
    {
        private bool selected, hovered;
        private readonly int number;
        private readonly RoadMarkingStyle style;

        internal SignalTurn Turns { get; }
        internal Action<int>? Navigate { get; set; }
        private string Caption => Turns == SignalTurn.None ? "초기화" :
            style == RoadMarkingStyle.Roundabout ? RoadMarkings.Directions(Turns) : Name(Turns);

        internal bool Selected
        {
            get => selected;
            set { selected = value; Invalidate(); }
        }

        internal Tile(SignalTurn turns, RoadMarkingStyle style, int number)
        {
            Turns = turns;
            this.number = number;
            this.style = style;
            Size = new Size(96, 112);
            Margin = new Padding(0, 0, 8, 8);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
            var spoken = style == RoadMarkingStyle.Roundabout && turns != SignalTurn.None
                ? RoadMarkings.Directions(turns).Replace("좌", "좌회전").Replace("직", "직진").Replace("우", "우회전")
                : Caption;
            AccessibleName = number == 0 && turns != SignalTurn.None ? spoken : $"{number % 10}. {spoken}";
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Space or Keys.Enter)
            {
                OnClick(EventArgs.Empty);
                e.Handled = e.SuppressKeyPress = true;
                return;
            }
            var step = e.KeyCode switch { Keys.Left or Keys.Up => -1, Keys.Right or Keys.Down => 1, _ => 0 };
            if (step == 0 || Parent is null) return;
            if (Navigate is { } navigate) navigate(step);
            else
            {
                var index = Parent.Controls.IndexOf(this) + step;
                if (index >= 0 && index < Parent.Controls.Count) Parent.Controls[index].Focus();
            }
            e.Handled = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);
            var card = new Rectangle(0, 0, Width - 1, Height - 1);
            var border = selected || Focused || hovered ? DesktopTheme.Accent : DesktopTheme.Border;
            DesktopTheme.Round(graphics, card, DesktopTheme.Px(this, DesktopTheme.Radius), selected ? DesktopTheme.AccentTint : DesktopTheme.Surface, border);
            var line = Font.Height + 2;
            // Lane: dark road with the marking pointing up (DrawMarking draws traffic running down, so turn it).
            var road = new RectangleF(Width * 0.3f, 8, Width * 0.4f, Height - line - 18);
            if (Turns == SignalTurn.None)
                DrawReset(graphics, road);
            else
            {
                using var asphalt = new SolidBrush(Color.FromArgb(0x3A, 0x42, 0x4C));
                graphics.FillRectangle(asphalt, road);
                var state = graphics.Save();
                graphics.TranslateTransform(road.X + road.Width / 2, road.Y + road.Height / 2);
                graphics.RotateTransform(180);
                RoadMarkings.Draw(graphics, Turns, new RectangleF(-road.Width / 2 + 2, -road.Height / 2 + 4, road.Width - 4, road.Height - 8), style);
                graphics.Restore(state);
            }
            var label = number == 0 && Turns != SignalTurn.None ? Caption : $"{number % 10}  {Caption}";
            TextRenderer.DrawText(graphics, label, Font, new Rectangle(2, Height - line - 6, Width - 4, line),
                selected ? DesktopTheme.AccentText : DesktopTheme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        private void DrawReset(Graphics graphics, RectangleF area)
        {
            var x = area.Left + area.Width / 2;
            var y = area.Top + area.Height / 2;
            var radius = area.Width * .3f;
            var bounds = new RectangleF(x - radius, y - radius, 2 * radius, 2 * radius);
            using var pen = new Pen(DesktopTheme.AccentText, DesktopTheme.Px(this, 2))
            {
                StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round,
            };
            graphics.DrawArc(pen, bounds, -90, 280);
            var tip = new PointF(x - radius, y - radius * .18f);
            graphics.DrawLines(pen, [new(tip.X - radius * .45f, tip.Y + radius * .4f),
                tip, new(tip.X + radius * .55f, tip.Y + radius * .18f)]);
        }
    }
}
