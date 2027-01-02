using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// 교차로 형태. 도로를 누르면 삭제, ＋를 누르면 추가하고 마우스를 올리거나 길게 누르면 주도로를 고른다.
internal sealed class GradePlan : Control
{
    private static readonly GradeDirection[] Directions = Enum.GetValues<GradeDirection>();
    private static readonly (GradeRoad Road, string Text)[] Choices =
        [(GradeRoad.Major1, "주도로 1"), (GradeRoad.Major2, "주도로 2"), (GradeRoad.Minor, "부도로")];
    private readonly System.Windows.Forms.Timer hide = new() { Interval = 350 }, press = new() { Interval = 500 };
    private readonly bool interactive;
    private IReadOnlyList<GradeApproach> approaches = [];
    private GradeDirection? chooser, hovered, pressed;
    private GradeDirection current = GradeDirection.SB;
    private int hoveredChoice = -1;
    private bool held, keyboard;
    internal bool CanChangeLegs { get; set; } = true;
    internal Func<GradeDirection, bool>? Highlight { get; set; }
    internal event Action<GradeDirection>? AddRequested, RemoveRequested;
    internal event Action<GradeDirection, GradeRoad>? RoadChosen;

    internal GradePlan(bool interactive)
    {
        this.interactive = interactive;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, interactive);
        SetStyle(ControlStyles.StandardDoubleClick, false);
        TabStop = interactive;
        AccessibleRole = AccessibleRole.Diagram;
        hide.Tick += (_, _) =>
        {
            hide.Stop();
            if (!keyboard && !KeepChooser(PointToClient(MousePosition))) ShowChooser(null);
        };
        press.Tick += (_, _) =>
        {
            press.Stop();
            if (pressed is not { } direction || Find(direction) is null) return;
            held = true;
            ShowChooser(direction);
        };
    }

    internal void Present(IReadOnlyList<GradeApproach> value)
    {
        approaches = value;
        if (chooser is { } open && Find(open) is null) chooser = null;
        Describe();
        Invalidate();
    }

    private void Describe()
    {
        string Name(GradeRoad road) => Choices.First(choice => choice.Road == road).Text;
        AccessibleName = $"{approaches.Count}지 교차로 형태. " + string.Join(", ", approaches.Select(approach => $"{approach.Direction} {Name(approach.Road)}"));
        if (!interactive) return;
        AccessibleDescription = CanChangeLegs
            ? "좌우 방향키로 접근로를 고르고 Enter 키로 추가하거나 삭제합니다. 1, 2, 0 키로 주도로 1, 주도로 2, 부도로를 정합니다."
            : "좌우 방향키로 접근로를 고르고 1, 2, 0 키로 주도로 1, 주도로 2, 부도로를 정합니다.";
    }

    private GradeApproach? Find(GradeDirection direction) => approaches.FirstOrDefault(approach => approach.Direction == direction);
    private bool CanAdd => interactive && CanChangeLegs && approaches.Count < GradeAnalysis.MaximumLegs;

    private float Box => Math.Min(Width, Height);
    private PointF Centre => new(Width / 2f, Height / 2f);
    private float Reach => Box / 2 - DesktopTheme.Px(this, 26); // grid-exempt: 방향 글자 자리
    private float Hub => Box * .11f;
    private float RoadWidth => Math.Max(DesktopTheme.Px(this, 15), Box * .1f); // grid-exempt: 도로 폭
    private PointF Toward(GradeDirection direction, float distance)
    {
        var angle = (int)direction * Math.PI / 4;
        return new(Centre.X + distance * (float)Math.Sin(angle), Centre.Y - distance * (float)Math.Cos(angle));
    }

    private GradeDirection? RoadAt(Point point)
    {
        foreach (var direction in Directions)
        {
            var angle = (int)direction * Math.PI / 4;
            double x = point.X - Centre.X, y = point.Y - Centre.Y;
            double along = x * Math.Sin(angle) - y * Math.Cos(angle), across = x * Math.Cos(angle) + y * Math.Sin(angle);
            if (along > Hub + 6 && along < Reach + DesktopTheme.Px(this, 22) && Math.Abs(across) <= RoadWidth / 2 + 4) return direction; // grid-exempt: 누르는 범위
        }
        return null;
    }

    private RectangleF RoadBounds(GradeDirection direction)
    {
        PointF near = Toward(direction, Hub), far = Toward(direction, Reach);
        return RectangleF.Inflate(RectangleF.FromLTRB(Math.Min(near.X, far.X), Math.Min(near.Y, far.Y), Math.Max(near.X, far.X), Math.Max(near.Y, far.Y)),
            RoadWidth / 2, RoadWidth / 2);
    }

    private Rectangle[] ChooserItems(out Rectangle frame)
    {
        frame = Rectangle.Empty;
        if (chooser is not { } direction) return [];
        int pad = DesktopTheme.Px(this, 4), height = DesktopTheme.Px(this, 28), swatch = DesktopTheme.Px(this, 16); // grid-exempt: 시안의 선택 단추
        var widths = Choices.Select(choice => GradeUi.TextWidth(this, choice.Text, bold: true) + DesktopTheme.Px(this, 12) +
            (choice.Road == GradeRoad.Minor ? 0 : swatch)).ToArray();
        var road = RoadBounds(direction);
        var width = widths.Sum() + 2 * pad;
        var top = direction is GradeDirection.NWB or GradeDirection.NB or GradeDirection.NEB ? road.Top - height - 3 * pad : road.Bottom + pad;
        frame = new Rectangle((int)Math.Clamp(road.X + road.Width / 2 - width / 2f, 0, Math.Max(0, Width - width - 1)),
            (int)Math.Clamp(top, 0, Math.Max(0, Height - height - 2 * pad - 1)), width, height + 2 * pad);
        var left = frame.X + pad;
        var items = new Rectangle[widths.Length];
        for (var i = 0; i < widths.Length; i++)
        {
            items[i] = new Rectangle(left, frame.Y + pad, widths[i], height);
            left += widths[i];
        }
        return items;
    }

    private bool KeepChooser(Point point)
    {
        if (chooser is not { } direction) return false;
        ChooserItems(out var frame);
        return Rectangle.Inflate(frame, DesktopTheme.Px(this, 8), DesktopTheme.Px(this, 8)).Contains(point) || RoadAt(point) == direction;
    }

    private void ShowChooser(GradeDirection? direction)
    {
        if (chooser == direction) return;
        chooser = direction;
        hoveredChoice = -1;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!interactive) return;
        var items = ChooserItems(out var frame);
        if (frame.Contains(e.Location))
        {
            hide.Stop();
            var choice = Array.FindIndex(items, item => item.Contains(e.Location));
            Cursor = choice >= 0 ? Cursors.Hand : Cursors.Default;
            if (choice != hoveredChoice) { hoveredChoice = choice; Invalidate(); }
            return;
        }
        var road = RoadAt(e.Location);
        var exists = road is { } direction && Find(direction) is not null;
        if (hovered != road || hoveredChoice >= 0) { hovered = road; hoveredChoice = -1; Invalidate(); }
        Cursor = road is not null && (exists ? CanChangeLegs : CanAdd) ? Cursors.Hand : Cursors.Default;
        if (exists && e.Button == MouseButtons.None)
        {
            hide.Stop();
            keyboard = false;
            ShowChooser(road);
        }
        else if (chooser is not null && !KeepChooser(e.Location) && !hide.Enabled) hide.Start();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hovered = null;
        if (chooser is not null && !keyboard) hide.Start();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!interactive || e.Button != MouseButtons.Left) return;
        Focus();
        held = false;
        var items = ChooserItems(out var frame);
        if (chooser is { } open && frame.Contains(e.Location))
        {
            pressed = null;
            var choice = Array.FindIndex(items, item => item.Contains(e.Location));
            if (choice >= 0) RoadChosen?.Invoke(open, Choices[choice].Road);
            return;
        }
        pressed = RoadAt(e.Location);
        if (pressed is null) { ShowChooser(null); return; }
        current = pressed.Value;
        press.Start();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        press.Stop();
        var target = pressed;
        pressed = null;
        if (held || target is not { } direction || RoadAt(e.Location) != direction) return;
        Toggle(direction);
    }

    private void Toggle(GradeDirection direction)
    {
        if (!CanChangeLegs) return;
        if (Find(direction) is not null)
        {
            ShowChooser(null);
            RemoveRequested?.Invoke(direction);
        }
        else if (CanAdd) AddRequested?.Invoke(direction);
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Enter || base.IsInputKey(keyData);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!interactive) return;
        switch (e.KeyCode)
        {
            case Keys.Left or Keys.Up: Move(-1); break;
            case Keys.Right or Keys.Down: Move(1); break;
            case Keys.Enter or Keys.Space or Keys.Delete:
                if (e.KeyCode != Keys.Delete || Find(current) is not null) Toggle(current);
                break;
            case Keys.D1 or Keys.NumPad1: Choose(GradeRoad.Major1); break;
            case Keys.D2 or Keys.NumPad2: Choose(GradeRoad.Major2); break;
            case Keys.D0 or Keys.NumPad0: Choose(GradeRoad.Minor); break;
            case Keys.Escape when chooser is not null: ShowChooser(null); break;
            default: return;
        }
        e.Handled = true;

        void Move(int step)
        {
            do current = (GradeDirection)(((int)current + step + 8) % 8);
            while (Find(current) is null && !CanAdd);
            keyboard = true;
            ShowChooser(Find(current) is null ? null : current);
            Invalidate();
        }
        void Choose(GradeRoad road) { if (Find(current) is not null) RoadChosen?.Invoke(current, road); }
    }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        keyboard = false;
        ShowChooser(null);
        Invalidate();
    }

    internal void ShowChooserForCheck(GradeDirection direction) { keyboard = true; ShowChooser(direction); }

    private static Color RoadColor(GradeRoad road) => road switch
    {
        GradeRoad.Major1 => Color.FromArgb(0xF5, 0x8A, 0x1F), GradeRoad.Major2 => Color.FromArgb(0x1E, 0x96, 0xF0), _ => Color.Empty,
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float scale = DeviceDpi / 96f, width = RoadWidth, length = Reach - Hub + 4 * scale;
        var showBoundary = Theme.IsDark;
        foreach (var direction in Directions)
        {
            var approach = Find(direction);
            if (approach is null && !interactive) continue;
            var state = graphics.Save();
            graphics.TranslateTransform(Centre.X, Centre.Y);
            graphics.RotateTransform((int)direction * 45);
            var road = new RectangleF(-width / 2, -Reach, width, length);
            if (approach is null)
            {
                using var outline = new Pen(Theme.Tone(Color.FromArgb(0xA7, 0xAF, 0xBB)), scale) { DashPattern = [3, 3] };
                graphics.DrawRectangle(outline, road.X, road.Y, road.Width, road.Height);
            }
            else
            {
                using (var asphalt = new SolidBrush(Color.FromArgb(0x1B, 0x24, 0x30))) graphics.FillRectangle(asphalt, road);
                if (showBoundary)
                {
                    using var edge = new Pen(Color.FromArgb(0x74, 0x80, 0x8B), scale);
                    graphics.DrawRectangle(edge, road.X, road.Y, road.Width, road.Height);
                }
                using (var centre = new Pen(Color.FromArgb(0xFF, 0xC9, 0x4A), 1.5f * scale)) graphics.DrawLine(centre, 0, road.Top, 0, road.Bottom);
                using (var lane = new Pen(Color.White, scale) { DashPattern = [6, 4] })
                    foreach (var side in new[] { -1, 1 }) graphics.DrawLine(lane, side * width / 4, road.Top, side * width / 4, road.Bottom);
                if (RoadColor(approach.Road) is { IsEmpty: false } color && Highlight?.Invoke(direction) != false)
                {
                    using var border = new Pen(color, 3 * scale) { LineJoin = LineJoin.Round };
                    graphics.DrawRectangle(border, road.X - scale, road.Y - scale, road.Width + 2 * scale, road.Height + 2 * scale);
                }
            }
            graphics.Restore(state);
            if (approach is null && CanAdd)
            {
                var middle = Toward(direction, (Reach + Hub) / 2 + 2 * scale);
                var radius = 9 * scale;
                var circle = Rectangle.Round(new RectangleF(middle.X - radius, middle.Y - radius, 2 * radius, 2 * radius));
                DesktopTheme.Round(graphics, circle, circle.Width / 2, hovered == direction ? DesktopTheme.AccentTint : DesktopTheme.Surface,
                    DesktopTheme.AccentLine, 1.5f * scale);
                using var sign = new Pen(DesktopTheme.AccentLine, 1.8f * scale);
                graphics.DrawLine(sign, middle.X - 4 * scale, middle.Y, middle.X + 4 * scale, middle.Y);
                graphics.DrawLine(sign, middle.X, middle.Y - 4 * scale, middle.X, middle.Y + 4 * scale);
            }
            var end = Toward(direction, Reach + 13 * scale);
            var marked = approach is not null && approach.Road != GradeRoad.Minor && Highlight?.Invoke(direction) != false;
            var label = Rectangle.Round(new RectangleF(end.X - 22 * scale, end.Y - 9 * scale, 44 * scale, 18 * scale));
            CenteredText.Draw(graphics, direction.ToString(), GradeUi.Font(this, bold: approach is not null), label,
                approach is null ? DesktopTheme.Muted : marked ? DesktopTheme.AccentText : DesktopTheme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.NoClipping);
            if (interactive && Focused && ShowFocusCues && current == direction)
                DesktopTheme.Round(graphics, label, label.Height / 2, Color.Transparent, DesktopTheme.Accent, 2 * scale);
        }
        var hub = Hub + 6 * scale;
        var centreBox = Rectangle.Round(new RectangleF(Centre.X - hub, Centre.Y - hub, 2 * hub, 2 * hub));
        DesktopTheme.Round(graphics, centreBox, centreBox.Width / 2, DesktopTheme.Surface, DesktopTheme.Border);
        GradeUi.Text(graphics, $"{approaches.Count}지", GradeUi.Font(this, 1.08f, bold: true), centreBox, DesktopTheme.Text, TextFormatFlags.HorizontalCenter);

        var items = ChooserItems(out var frame);
        if (items.Length == 0 || Find(chooser!.Value) is not { } open) return;
        DesktopTheme.DrawShadow(graphics, frame, frame.Height / 2, DesktopTheme.Px(this, 8), DesktopTheme.Px(this, 3), Color.Black, 60); // grid-exempt: 그림자
        DesktopTheme.Round(graphics, frame, frame.Height / 2, DesktopTheme.Surface, DesktopTheme.Border);
        for (var i = 0; i < items.Length; i++)
        {
            var (road, text) = Choices[i];
            var selected = open.Road == road;
            if (selected || hoveredChoice == i)
            {
                var fill = selected ? DesktopTheme.AccentTint : DesktopTheme.Hover;
                DesktopTheme.Round(graphics, items[i], items[i].Height / 2, fill, fill);
            }
            var box = items[i];
            if (road != GradeRoad.Minor)
            {
                using var mark = new Pen(RoadColor(road), 2.5f * scale);
                graphics.DrawRectangle(mark, box.X + 7 * scale, box.Y + box.Height / 2f - 4 * scale, 9 * scale, 8 * scale);
                box = Rectangle.FromLTRB(box.X + DesktopTheme.Px(this, 16), box.Y, box.Right, box.Bottom);
            }
            GradeUi.Text(graphics, text, GradeUi.Font(this, bold: selected), box, selected ? DesktopTheme.AccentText : DesktopTheme.Text, TextFormatFlags.HorizontalCenter);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { hide.Dispose(); press.Dispose(); }
        base.Dispose(disposing);
    }
}
