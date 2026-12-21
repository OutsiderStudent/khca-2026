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
    private readonly Func<int, SignalTurn> current;
    private readonly Action<int, SignalTurn> apply;
    private readonly Func<int, SignalTurn, bool>? canApply;
    private readonly bool compact;
    private readonly string? instructions;
    private readonly LaneHeading heading = new() { AutoSize = true, Margin = new Padding(0, 0, 0, 4) };
    private readonly Label progress = new() { AutoSize = true, Margin = new Padding(0, 0, 0, 8), ForeColor = DesktopTheme.Muted };
    private readonly FlowLayoutPanel tiles = new() { AutoSize = true, WrapContents = true, Margin = Padding.Empty };
    private readonly RoundedButton previous, next;
    private Font? bold;

    internal int Lane { get; private set; }

    internal LaneMarkingDialog(string approach, int count, int start, bool batch, SignalTurn[] choices,
        Func<int, SignalTurn> current, Action<int, SignalTurn> apply, string? instructions = null, int columns = 5,
        RoadMarkingStyle style = RoadMarkingStyle.General, Func<int, SignalTurn, bool>? canApply = null, bool compact = false)
        : base(batch ? "노면표시 일괄 수정" : "차로 노면표시")
    {
        this.compact = compact;
        this.approach = approach;
        this.count = count;
        this.batch = batch;
        this.columns = columns;
        this.style = style;
        this.choices = [.. choices.Where(turns => turns != SignalTurn.None), SignalTurn.None];
        this.instructions = instructions;
        this.current = current;
        this.apply = apply;
        this.canApply = canApply;
        Lane = Math.Clamp(start, 0, Math.Max(0, count - 1));
        ShowClose = true;
        Body.Controls.Add(heading);
        Body.Controls.Add(progress);
        if (compact) heading.Visible = progress.Visible = false;
        Body.Controls.Add(tiles);
        var close = DialogButton("닫기", DialogResult.Cancel);
        Buttons.Controls.Add(close);
        CancelButton = close;
        previous = DialogButton("이전 차로", DialogResult.None);
        next = DialogButton("다음 차로", DialogResult.None);
        previous.Click += (_, _) => MoveSelection(-1);
        next.Click += (_, _) => MoveSelection(1);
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
        FocusCurrent();
    }

    private void FitToCards()
    {
        var rowWidth = tiles.Controls.Cast<Control>().Take(columns).Sum(tile => tile.Width + tile.Margin.Horizontal);
        tiles.MaximumSize = new Size(rowWidth, 0);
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
        if (number >= 0 && number < choices.Length - 1)
        {
            Pick(choices[number]);
            e.Handled = e.SuppressKeyPress = true;
        }
    }

    // Sets the marking of the current lane; goes on to the next lane, after the last one closes.
    internal void Pick(SignalTurn turns)
    {
        if (!choices.Contains(turns) || canApply?.Invoke(Lane, turns) == false) return;
        apply(Lane, turns);
        if (Lane < count - 1)
        {
            Lane++;
            ShowLane(true);
            return;
        }
        DialogResult = DialogResult.OK;
        if (Visible) Close();
    }

    private void MoveSelection(int step)
    {
        Lane = Math.Clamp(Lane + step, 0, count - 1);
        ShowLane(true);
    }

    private void ShowLane(bool focus)
    {
        if (tiles.Controls.Count == 0)
        {
            tiles.SuspendLayout();
            for (var i = 0; i < choices.Length; i++)
            {
                var tile = new Tile(choices[i], choices[i] == SignalTurn.None ? 0 : i + 1);
                tile.Click += (_, _) => Pick(tile.Turns);
                tiles.Controls.Add(tile);
                if ((i + 1) % columns == 0 || i + 1 == choices.Length)
                {
                    tile.Margin = new Padding(0, 0, 0, tile.Margin.Bottom);
                    tiles.SetFlowBreak(tile, true);
                }
            }
            tiles.ResumeLayout();
        }
        if (compact) Text = $"차로 노면표시 · {approach} 접근로 {Lane + 1}차로";
        heading.ShowLane(Lane, $"{approach} 접근로 · {Lane + 1}차로 노면표시");
        var shortcuts = choices.Length switch
        {
            1 => "\n숫자 키 0으로 초기화할 수 있습니다.",
            2 => "\n숫자 키 1로 선택하고 0으로 초기화할 수 있습니다.",
            _ => $"\n숫자 키 1~{choices.Length - 1}로 선택하고 0으로 초기화할 수 있습니다.",
        };
        var now = current(Lane);
        var custom = style == RoadMarkingStyle.Roundabout && !choices.Contains(now)
            ? $"\n현재: {CurrentName(now)} (직접 지정)" : "";
        progress.Text = string.Join("   ", Enumerable.Range(0, count).Select(i =>
            $"{(i == Lane ? "▶ " : "")}{i + 1}차로 {CurrentName(current(i))}")) +
            custom + (batch ? "\n노면표시를 고르면 다음 차로로 넘어갑니다." : "") +
            (instructions is null ? "" : $"\n{instructions}") + shortcuts;
        foreach (Tile tile in tiles.Controls) tile.Selected = tile.Turns != SignalTurn.None && tile.Turns == now;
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
        var available = tiles.Controls.Cast<Tile>();
        var selected = available.FirstOrDefault(tile => tile.Selected);
        if (selected is null && style == RoadMarkingStyle.Roundabout && !choices.Contains(current(Lane)))
        {
            if (CancelButton is Control close) ActiveControl = close;
            return;
        }
        if ((selected ?? available.FirstOrDefault()) is { } tile)
        {
            ActiveControl = tile;
            tile.Focus();
        }
    }

    private string CurrentName(SignalTurn turns) => style == RoadMarkingStyle.Roundabout && turns != SignalTurn.None
        ? RoadMarkings.Directions(turns) : MovementName(turns);

    private static string MovementName(SignalTurn turns) => turns == SignalTurn.None ? "미지정" : SignalAnalysis.TurnName(turns);

    protected override void Dispose(bool disposing)
    {
        if (disposing) bold?.Dispose();
        base.Dispose(disposing);
    }

    private sealed class LaneHeading : Label
    {
        private MotionClock? transition;
        private int lane = -1, direction;

        internal void ShowLane(int nextLane, string title)
        {
            if (lane >= 0 && lane != nextLane && IsHandleCreated && Visible)
            {
                direction = Math.Sign(nextLane - lane);
                transition ??= new MotionClock(Invalidate, animateTabs: true, owner: this);
                transition.Start(MotionClock.Short);
            }
            lane = nextLane;
            Text = title;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var progress = transition?.At(MotionClock.Short, 0, MotionClock.Out) ?? 1;
            if (progress >= 1)
            {
                base.OnPaint(e);
                return;
            }
            var offset = (int)Math.Round(direction * DesktopTheme.Px(this, 8) * (1 - progress));
            var color = DesktopTheme.Blend(Parent?.BackColor ?? BackColor, ForeColor, progress);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(offset, 0, Width, Height), color,
                TextFormatFlags.Top | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) transition?.Dispose();
            base.Dispose(disposing);
        }
    }

    private sealed class Tile : Control
    {
        private bool selected, hovered;
        private readonly int number;
        private MotionClock? selectionMotion;
        private double priorSelection;

        internal SignalTurn Turns { get; }
        private string Caption => Turns == SignalTurn.None ? "초기화" : MovementName(Turns);

        internal bool Selected
        {
            get => selected;
            set
            {
                if (selected == value) return;
                priorSelection = SelectionAmount;
                selected = value;
                if (IsHandleCreated && Visible)
                {
                    selectionMotion ??= new MotionClock(Invalidate, animateTabs: true, owner: this);
                    selectionMotion.Start(MotionClock.Short);
                }
                Invalidate();
            }
        }

        private double SelectionAmount => priorSelection + ((selected ? 1 : 0) - priorSelection) *
            (selectionMotion?.At(MotionClock.Short, 0, MotionClock.Out) ?? 1);

        internal Tile(SignalTurn turns, int number)
        {
            Turns = turns;
            this.number = number;
            Size = new Size(96, 112);
            Margin = new Padding(0, 0, 8, 8);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = $"{number % 10}. {Caption}";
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
            var index = Parent.Controls.IndexOf(this) + step;
            if (index >= 0 && index < Parent.Controls.Count) Parent.Controls[index].Focus();
            e.Handled = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);
            var card = new Rectangle(0, 0, Width - 1, Height - 1);
            var amount = SelectionAmount;
            var border = Focused || hovered ? DesktopTheme.Accent : DesktopTheme.Blend(DesktopTheme.Border, DesktopTheme.Accent, amount);
            DesktopTheme.Round(graphics, card, DesktopTheme.Px(this, DesktopTheme.Radius),
                DesktopTheme.Blend(DesktopTheme.Surface, DesktopTheme.AccentTint, amount), border);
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
                CardMarking.DrawMarking(graphics, Turns, new RectangleF(-road.Width / 2 + 2, -road.Height / 2 + 4, road.Width - 4, road.Height - 8));
                graphics.Restore(state);
            }
            TextRenderer.DrawText(graphics, $"{number % 10}  {Caption}", Font, new Rectangle(2, Height - line - 6, Width - 4, line),
                DesktopTheme.Blend(DesktopTheme.Text, DesktopTheme.AccentText, amount),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) selectionMotion?.Dispose();
            base.Dispose(disposing);
        }

        private void DrawReset(Graphics graphics, RectangleF area)
        {
            var x = area.Left + area.Width / 2;
            var y = area.Top + area.Height / 2;
            var radius = area.Width * .3f;
            var bounds = new RectangleF(x - radius, y - radius, 2 * radius, 2 * radius);
            using var pen = new Pen(DesktopTheme.AccentText, DesktopTheme.Px(this, 2)) // grid-exempt: 도면·아이콘 내부 선 및 선택 영역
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
