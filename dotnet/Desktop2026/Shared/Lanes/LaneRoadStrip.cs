using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// The lanes of one approach as a piece of road (user request 2026-11-30): side by side as the driver sees them,
// lane 1 on the left, each with its painted marking (RoadMarkings) and the lane number under it.
// Clicking a lane (or Enter on the focused strip) asks for its marking; the arrow keys move between lanes.
internal sealed class LaneRoadStrip : Control
{
    private const int RoadAreaHeight = 90;
    // The plan's colours (user request 2026-12-01): asphalt, and the plan's selected-lane blue for the selected lane.
    private static readonly Color Asphalt = Color.FromArgb(52, 63, 72);
    private static readonly Color Selected = Color.FromArgb(37, 108, 137);
    private SignalTurn[] lanes = [];
    private int selected = -1, hovered = -1;
    private readonly List<(TextBox Queue, TextBox Width, TextBox Through)> editors = [];
    private DataGridViewRow[] rows = [];
    private int queueColumn, widthColumn, throughColumn;
    private bool syncing;
    private bool hasThrough;
    private ComboBox? widthChoice;
    private Label? widthChoiceLabel;
    internal RoadMarkingStyle MarkingStyle { get; init; }
    internal IReadOnlyList<string?> Details { get; private set; } = [];
    private readonly MotionToolTip detailTip = new();

    internal event Action<int>? LaneClicked;
    internal event Action? SelectedLaneChanged;
    internal int SelectedIndex => selected;

    internal LaneRoadStrip(bool showLaneInputs = true)
    {
        ShowsLaneInputs = showLaneInputs;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.List;
        Dock = DockStyle.Top;
        FitSize();
        Disposed += (_, _) => detailTip.Dispose();
    }

    internal void SetDetails(IReadOnlyList<string?> details)
    {
        Details = details;
        detailTip.SetToolTip(this, string.Join(Environment.NewLine, details.Select((value, i) =>
            value is null ? null : $"{i + 1}차로: {value}").OfType<string>()));
        FitSize();
        PerformLayout();
        Invalidate();
    }

    internal void AttachWidthChoice(ComboBox choice, string label)
    {
        widthChoice = choice;
        // The strip owns the editor width. Keep the theme from widening an anchored field.
        choice.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        widthChoiceLabel = new Label { Text = label, AutoSize = true, TabStop = false };
        Controls.AddRange([widthChoiceLabel, choice]);
        FitSize();
    }

    internal void SetMarkings(SignalTurn[] markings, string approach) =>
        SetLanes(markings, -1, approach, [], -1, -1);

    internal void SetLanes(SignalTurn[] markings, int current, string approach, DataGridViewRow[] source,
        int queue, int width, int through = -1)
    {
        lanes = markings;
        selected = current;
        rows = source;
        queueColumn = queue;
        widthColumn = width;
        throughColumn = through;
        hasThrough = through >= 0 && rows.Any(row => !row.Cells[through].ReadOnly);
        syncing = true;
        SuspendLayout();
        try
        {
            var editorCount = ShowsLaneInputs ? rows.Length : 0;
            while (editors.Count > editorCount)
            {
                var removed = editors[^1];
                editors.RemoveAt(editors.Count - 1);
                removed.Queue.Dispose();
                removed.Width.Dispose();
                removed.Through.Dispose();
            }
            while (editors.Count < editorCount)
            {
                var lane = editors.Count;
                editors.Add((Editor(lane, () => queueColumn), Editor(lane, () => widthColumn), Editor(lane, () => throughColumn)));
            }
            for (var i = 0; i < editorCount; i++)
            {
                var editor = editors[i];
                editor.Queue.TabIndex = i;
                editor.Width.TabIndex = rows.Length + i;
                editor.Through.TabIndex = 2 * rows.Length + i;
                editor.Queue.Visible = HasQueueInput;
                if (HasQueueInput) Read(editor.Queue, rows[i].Cells[queue], $"{i + 1}차로 초기대기차량 (대)");
                editor.Queue.AccessibleDescription = "분석 시작 시 대기 중인 차량의 승용차 환산 대수를 입력합니다.";
                Read(editor.Width, rows[i].Cells[width], $"{i + 1}차로 폭 (m)");
                editor.Through.Visible = hasThrough && !rows[i].Cells[through].ReadOnly;
                if (hasThrough) Read(editor.Through, rows[i].Cells[through], $"{i + 1}차로 직진 초기대기차량 (대)");
            }
            if (widthChoice is { } choice) choice.TabIndex = rows.Length * 3;
            FitSize();
            AccessibleName = $"{approach} 접근로 · 차로 {markings.Length}개";
            AccessibleDescription = string.Join(", ", markings.Select((turns, i) => $"{i + 1}차로 {MovementName(turns)}"));
        }
        finally
        {
            syncing = false;
            ResumeLayout(performLayout: true);
        }
        Invalidate();
    }

    private TextBox Editor(int lane, Func<int> column)
    {
        var box = new TextBox { BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Center };
        box.Enter += (_, _) => box.SelectAll();
        box.MouseClick += (_, _) => box.SelectAll();
        box.TextChanged += (_, _) =>
        {
            if (!syncing && lane < rows.Length && column() is >= 0 and var index && box.Enabled)
                rows[lane].Cells[index].Value = box.Text;
        };
        box.Enter += (_, _) => SelectLane(lane);
        box.Leave += (_, _) => Invalidate();
        Controls.Add(box);
        return box;
    }

    internal void SelectLane(int lane)
    {
        if (lane < 0 || lane >= lanes.Length) return;
        selected = lane;
        if (lane < rows.Length && rows[lane] is { Visible: true, DataGridView: { } grid } row &&
            (queueColumn >= 0 || grid.Visible) && grid.CurrentRow != row)
            grid.CurrentCell = row.Cells[widthColumn];
        SelectedLaneChanged?.Invoke();
        Invalidate();
    }

    private static void Read(TextBox box, DataGridViewCell cell, string label)
    {
        var value = Convert.ToString(cell.Value) ?? "";
        if (box.Text != value) box.Text = value;
        box.AccessibleName = label;
        box.Enabled = !cell.ReadOnly;
        box.BackColor = !DesktopTheme.CustomColors ? SystemColors.Window :
            box.Enabled ? DesktopTheme.Surface : DesktopTheme.DisabledFill;
    }

    internal int HeaderHeight => DesktopTheme.Px(this, RoadAreaHeight);
    internal int InputRowHeight => HasWidthChoice
        ? NativeChrome.ClosedComboHeight(widthChoice!) + DesktopTheme.Px(this, DesktopTheme.Space8)
        : Math.Max(DesktopTheme.Px(this, 24), Font.Height + DesktopTheme.Px(this, DesktopTheme.Space8));
    internal bool PlainRoad { get; init; }
    internal bool ShowsLaneInputs { get; }
    internal bool HasQueueInput => ShowsLaneInputs && (rows.Length == 0 || queueColumn >= 0);
    internal bool HasThroughInput => hasThrough;
    internal bool HasWidthChoice => widthChoice is not null;
    private int ChoiceWidth => DesktopTheme.Px(this, 96);
    private int ChoiceGap => DesktopTheme.Px(this, 8);
    private int ChoiceSlotWidth => widthChoiceLabel is { } label
        ? label.PreferredWidth + ChoiceGap + ChoiceWidth
        : 0;

    private int RowTop(int row) => HeaderHeight + row * InputRowHeight;

    private void FitSize()
    {
        var minimumWidth = !ShowsLaneInputs || HasWidthChoice ? 0 : 55 * lanes.Length + 16;
        MinimumSize = new Size(DesktopTheme.Px(this, minimumWidth), 0);
        var height = RowTop(ShowsLaneInputs ? 1 + (HasQueueInput ? 1 : 0) + (hasThrough ? 1 : 0) : 0);
        if (Height != height) Height = height;
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        FitSize();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (widthChoice is { } choice && widthChoiceLabel is { } label)
        {
            var center = RowTop(HasQueueInput ? 1 : 0) + InputRowHeight / 2;
            var choiceLeft = Math.Max(0, Width - ChoiceGap - ChoiceWidth);
            var height = DesktopTheme.CustomColors ? NativeChrome.ClosedComboHeight(choice) : choice.Height;
            choice.SetBounds(choiceLeft, center - height / 2, Math.Min(ChoiceWidth, Width), height);
            label.Location = new Point(Math.Max(0, choiceLeft - ChoiceGap - label.PreferredWidth),
                center - label.PreferredHeight / 2);
        }
        if (editors is null || editors.Count == 0 || LaneWidth <= 0) return;
        for (var i = 0; i < editors.Count; i++)
        {
            var inset = DesktopTheme.Px(this, 4) + DesktopTheme.Px(this, 1); // grid-exempt: 차로 입력 테두리 1px
            var left = (int)Math.Round(Road.Left + LaneWidth * i) + inset;
            var right = (int)Math.Round(Road.Left + LaneWidth * (i + 1)) - inset;
            var width = Math.Max(1, right - left);
            var (queue, size, through) = editors[i];
            PlaceInput(queue, 0);
            PlaceInput(size, HasQueueInput ? 1 : 0);
            PlaceInput(through, 2);

            void PlaceInput(TextBox editor, int row)
            {
                var height = editor.PreferredHeight;
                editor.SetBounds(left, RowTop(row) + (InputRowHeight - height) / 2, width, height);
            }
        }
    }

    private string MovementName(SignalTurn turns) => turns == SignalTurn.None ? "미지정" :
        MarkingStyle == RoadMarkingStyle.Roundabout ? RoadMarkings.Directions(turns) : SignalAnalysis.TurnName(turns);

    private float LaneWidth
    {
        get
        {
            if (lanes.Length == 0) return 0;
            var space = Width - DesktopTheme.Px(this, HasWidthChoice ? 24 : 16) - ChoiceSlotWidth;
            return Math.Max(1, Math.Min(DesktopTheme.Px(this, 74), space / (float)lanes.Length)); // grid-exempt: 선·글리프 내부 및 그림자
        }
    }

    private RectangleF Road
    {
        get
        {
            var width = LaneWidth * lanes.Length;
            return new RectangleF(DesktopTheme.Px(this, 8), DesktopTheme.Px(this, 4), width,
                DesktopTheme.Px(this, RoadAreaHeight - 14) - Font.Height);
        }
    }

    private int HitTest(Point point)
    {
        var road = Road;
        if (lanes.Length == 0 || point.X < road.Left || point.X >= road.Right || point.Y >= RowTop(0)) return -1;
        return Math.Clamp((int)((point.X - road.Left) / LaneWidth), 0, lanes.Length - 1);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = HitTest(e.Location);
        if (hit != hovered) { hovered = hit; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { hovered = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        Focus();
        if (e.Button == MouseButtons.Left && HitTest(e.Location) is var lane and >= 0) LaneClicked?.Invoke(lane);
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right ||
        keyData == Keys.Enter && rows.Length > 0 && queueColumn < 0 || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (lanes.Length == 0) return;
        if (e.KeyCode is Keys.Left or Keys.Right)
        {
            SelectLane(Math.Clamp((selected < 0 ? 0 : selected) + (e.KeyCode == Keys.Left ? -1 : 1), 0, lanes.Length - 1));
            e.Handled = true;
        }
        else if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            LaneClicked?.Invoke(Math.Max(0, selected));
            e.Handled = e.SuppressKeyPress = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(ShowsLaneInputs && DesktopTheme.CustomColors ? DesktopTheme.Surface : Parent?.BackColor is { A: 255 } background ? background :
            DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window);
        if (lanes.Length == 0) return;
        var road = Road;
        var lane = LaneWidth;
        var surface = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window;
        using (var pavement = new SolidBrush(PlainRoad ? surface : Asphalt)) graphics.FillRectangle(pavement, road);
        var highlight = selected >= 0 ? selected : -1;
        for (var i = 0; i < lanes.Length; i++)
        {
            var box = new RectangleF(road.Left + i * lane, road.Top, lane, road.Height);
            if (i == highlight || i == hovered)
            {
                var selectedFill = PlainRoad
                    ? DesktopTheme.CustomColors ? DesktopTheme.AccentTint : SystemColors.Control
                    : Selected;
                using var tint = new SolidBrush(i == highlight ? selectedFill : Color.FromArgb(60, selectedFill));
                graphics.FillRectangle(tint, box);
            }
            if (lanes[i] != SignalTurn.None)
            {
                var state = graphics.Save();
                graphics.TranslateTransform(box.X + box.Width / 2, box.Y + box.Height / 2);
                graphics.RotateTransform(180);
                CardMarking.DrawMarking(graphics, lanes[i], new RectangleF(-box.Width * .32f, -box.Height / 2 + 6, box.Width * .64f, box.Height - 12),
                    PlainRoad ? (DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText) : null);
                graphics.Restore(state);
            }
            var caption = new Rectangle((int)box.Left, (int)road.Bottom + DesktopTheme.Px(this, 3), (int)box.Width, Font.Height + 4); // grid-exempt: 선·글리프 내부 및 그림자
            var detailed = i < Details.Count && Details[i] is not null;
            TextRenderer.DrawText(graphics, detailed ? $"{i + 1}차로 · 상세" : $"{i + 1}차로", Font, caption,
                i == highlight ? DesktopTheme.Accent : DesktopTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPadding);
            if (i >= editors.Count) continue;
            var (queue, width, through) = editors[i];
            if (HasQueueInput) DrawInput(queue);
            DrawInput(width);
            if (hasThrough && through.Visible) DrawInput(through);

            void DrawInput(TextBox editor)
            {
                var boxBounds = Rectangle.Inflate(editor.Bounds, DesktopTheme.Px(this, ShowsLaneInputs ? DesktopTheme.Space4 : 1), DesktopTheme.Px(this, 3)); // grid-exempt: 선·글리프 내부 및 그림자
                if (ReferenceEquals(editor, width) && widthChoice is { } choice)
                {
                    var height = NativeChrome.ClosedComboHeight(choice);
                    var top = RowTop(HasQueueInput ? 1 : 0) + (InputRowHeight - height) / 2;
                    boxBounds = new Rectangle(boxBounds.X, top, boxBounds.Width, height);
                }
                var border = DesktopTheme.CustomColors ? (editor.Focused ? DesktopTheme.Accent : DesktopTheme.InputBorder) : SystemColors.WindowText;
                DesktopTheme.Round(graphics, boxBounds, DesktopTheme.Px(this, DesktopTheme.Radius), editor.BackColor, border);
            }
        }
        // Continue each road lane boundary through its caption and input rows.
        var lineState = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.None;
        using (var divider = new Pen(DesktopTheme.CustomColors ? DesktopTheme.Divider : SystemColors.WindowText))
            for (var i = 1; i < lanes.Length; i++)
            {
                var x = (int)Math.Round(road.Left + i * lane);
                graphics.DrawLine(divider, x, PlainRoad ? (int)Math.Floor(road.Top) : (int)Math.Ceiling(road.Bottom), x, Height - 1);
            }
        graphics.Restore(lineState);

        if (!PlainRoad)
        {
            // Centre line on the left (yellow), road edge on the right, dashed lane lines between.
            using (var centre = new Pen(Color.FromArgb(0xF2, 0xB1, 0x1F), DesktopTheme.Px(this, 3))) // grid-exempt: 선·글리프 내부 및 그림자
                graphics.DrawLine(centre, road.Left + 1, road.Top, road.Left + 1, road.Bottom);
            using (var edge = new Pen(Color.WhiteSmoke, DesktopTheme.Px(this, 2))) // grid-exempt: 선·글리프 내부 및 그림자
                graphics.DrawLine(edge, road.Right - 1, road.Top, road.Right - 1, road.Bottom);
            using (var dash = new Pen(Color.WhiteSmoke, DesktopTheme.Px(this, 2)) { DashPattern = [4, 3] }) // grid-exempt: 선·글리프 내부 및 그림자
                for (var i = 1; i < lanes.Length; i++)
                    graphics.DrawLine(dash, road.Left + i * lane, road.Top, road.Left + i * lane, road.Bottom);
        }
        if (Focused)
        {
            using var focus = new Pen(DesktopTheme.Accent, DesktopTheme.Px(this, 2)) { DashStyle = DashStyle.Dot }; // grid-exempt: 선·글리프 내부 및 그림자
            graphics.DrawRectangle(focus, Rectangle.Round(RectangleF.Inflate(road, 2, 2)));
        }
    }
}
