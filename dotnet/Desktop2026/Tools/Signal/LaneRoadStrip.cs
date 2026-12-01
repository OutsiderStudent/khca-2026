using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// The lanes of one approach as a piece of road (user request 2026-11-30): side by side as the driver sees them,
// lane 1 on the left, each with its painted marking (Tools/Signal/RoadMarkings) and the lane number under it.
// Clicking a lane (or Enter on the focused strip) asks for its marking; the arrow keys move between lanes.
internal sealed class LaneRoadStrip : Control
{
    // The plan's colours (user request 2026-12-01): asphalt, and the plan's selected-lane blue for the selected lane.
    private static readonly Color Asphalt = Color.FromArgb(52, 63, 72);
    private static readonly Color Selected = Color.FromArgb(37, 108, 137);
    private SignalTurn[] lanes = [];
    private int selected = -1, hovered = -1;

    internal event Action<int>? LaneClicked;

    internal LaneRoadStrip()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.List;
        Dock = DockStyle.Top;
        Height = DesktopTheme.Px(this, 112);
    }

    internal void SetLanes(SignalTurn[] markings, int current, string approach)
    {
        lanes = markings;
        selected = current;
        AccessibleName = $"{approach} 접근로 · 차로 {markings.Length}개";
        AccessibleDescription = string.Join(", ", markings.Select((turns, i) => $"{i + 1}차로 {Name(turns)}")) + " · 눌러서 노면표시를 고릅니다";
        Invalidate();
    }

    private static string Name(SignalTurn turns) => turns == SignalTurn.None ? "미지정" : SignalAnalysis.TurnName(turns);

    private float LaneWidth => lanes.Length == 0 ? 0 : Math.Min(DesktopTheme.Px(this, 74), (Width - DesktopTheme.Px(this, 16)) / (float)lanes.Length);

    private RectangleF Road
    {
        get
        {
            var width = LaneWidth * lanes.Length;
            return new RectangleF(DesktopTheme.Px(this, 8), DesktopTheme.Px(this, 4), width, Height - Font.Height - DesktopTheme.Px(this, 14));
        }
    }

    private int HitTest(Point point)
    {
        var road = Road;
        if (lanes.Length == 0 || point.X < road.Left || point.X >= road.Right) return -1;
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

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (lanes.Length == 0) return;
        if (e.KeyCode is Keys.Left or Keys.Right)
        {
            selected = Math.Clamp((selected < 0 ? 0 : selected) + (e.KeyCode == Keys.Left ? -1 : 1), 0, lanes.Length - 1);
            Invalidate();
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
        graphics.Clear(Parent?.BackColor ?? DesktopTheme.Background);
        if (lanes.Length == 0) return;
        var road = Road;
        var lane = LaneWidth;
        using (var asphalt = new SolidBrush(Asphalt)) graphics.FillRectangle(asphalt, road);
        var highlight = selected >= 0 ? selected : -1;
        for (var i = 0; i < lanes.Length; i++)
        {
            var box = new RectangleF(road.Left + i * lane, road.Top, lane, road.Height);
            if (i == highlight || i == hovered)
            {
                using var tint = new SolidBrush(i == highlight ? Selected : Color.FromArgb(60, Selected));
                graphics.FillRectangle(tint, box);
            }
            if (lanes[i] != SignalTurn.None)
            {
                var state = graphics.Save();
                graphics.TranslateTransform(box.X + box.Width / 2, box.Y + box.Height / 2);
                graphics.RotateTransform(180);
                SignalPlanSketch.DrawMarking(graphics, lanes[i], new RectangleF(-box.Width * .32f, -box.Height / 2 + 6, box.Width * .64f, box.Height - 12));
                graphics.Restore(state);
            }
            var caption = new Rectangle((int)box.Left, (int)road.Bottom + DesktopTheme.Px(this, 3), (int)box.Width, Font.Height + 4);
            TextRenderer.DrawText(graphics, $"{i + 1}차로", Font, caption, i == highlight ? DesktopTheme.Accent : DesktopTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPadding);
        }
        // Centre line on the left (yellow), road edge on the right, dashed lane lines between.
        using (var centre = new Pen(Color.FromArgb(0xF2, 0xB1, 0x1F), DesktopTheme.Px(this, 3)))
            graphics.DrawLine(centre, road.Left + 1, road.Top, road.Left + 1, road.Bottom);
        using (var edge = new Pen(Color.WhiteSmoke, DesktopTheme.Px(this, 2)))
            graphics.DrawLine(edge, road.Right - 1, road.Top, road.Right - 1, road.Bottom);
        using (var dash = new Pen(Color.WhiteSmoke, DesktopTheme.Px(this, 2)) { DashPattern = [4, 3] })
            for (var i = 1; i < lanes.Length; i++)
                graphics.DrawLine(dash, road.Left + i * lane, road.Top, road.Left + i * lane, road.Bottom);
        if (Focused)
        {
            using var focus = new Pen(DesktopTheme.Accent, DesktopTheme.Px(this, 2)) { DashStyle = DashStyle.Dot };
            graphics.DrawRectangle(focus, Rectangle.Round(RectangleF.Inflate(road, 2, 2)));
        }
    }
}
