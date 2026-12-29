using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;

namespace Khcm.Desktop;

// 분석 실행 버튼. 오래 걸리면 버튼이 동그랗게 모여 진행 표시를 돌리고, 끝나면 완료 표시를 잠깐 보인 뒤 펼쳐진다.
// 금방 끝나면 모양은 그대로 두고 아이콘만 완료 표시로 바꾼다. 결과는 기다리지 않고 바로 나온다.
internal static class RunMark
{
    private const int Gather = 220, Hold = 520, Open = 260;
    private static readonly Color Done = Color.FromArgb(0x1E, 0x7A, 0x45);
    private static readonly ConditionalWeakTable<ToolStripItem, State> States = new();

    private sealed class State
    {
        internal MotionClock? Clock;
        internal bool Slow;
        internal bool Running => Clock is not null && Clock.At(Hold + Open, 0, MotionClock.InOut) < 1;
    }

    internal static void Show(ToolStripItem item, bool slow)
    {
        if (!MotionClock.Allowed || item.Owner is not { } strip) return;
        var state = States.GetValue(item, _ => new State());
        if (state.Clock is null)
        {
            var clock = new MotionClock(() => { if (!item.IsDisposed && item.Owner is { } owner) owner.Invalidate(Rectangle.Inflate(item.Bounds, 12, 12)); }, // grid-exempt: 선·글리프 내부 및 그림자
                animateTabs: true, owner: strip);
            state.Clock = clock;
            item.Disposed += (_, _) => clock.Dispose();
        }
        state.Slow = slow;
        state.Clock.Start(Hold + Open);
    }

    private static State? Running(ToolStripItem item) => States.TryGetValue(item, out var state) && state.Running ? state : null;

    private static double Collapse(ToolStripItem item) =>
        Running(item) is { Slow: true, Clock: { } clock } ? 1 - clock.At(Open, Hold, MotionClock.Out)
            : ToolbarActivity.RunningFor(item) is { } time ? MotionClock.Out.At(time / Gather) : 0;

    // The button stays in the accent colour while it works.
    internal static bool Busy(ToolStripItem item) => MotionClock.Allowed && ToolbarActivity.IsBusy(item);
    internal static bool HidesText(ToolStripItem item) => Collapse(item) > .35;

    internal static Rectangle Fit(ToolStripItem item, Rectangle bounds)
    {
        var inset = (int)Math.Round((bounds.Width - bounds.Height) / 2d * Collapse(item));
        return inset <= 0 ? bounds : Rectangle.FromLTRB(bounds.Left + inset, bounds.Top, bounds.Right - inset, bounds.Bottom);
    }

    internal static Rectangle Icon(ToolStripItem item, Rectangle icon)
    {
        var amount = Collapse(item);
        return amount <= 0 ? icon : icon with { X = (int)Math.Round(icon.X + ((item.Width - icon.Width) / 2d - icon.X) * amount) };
    }

    internal static Color Fill(ToolStripItem item, Color accent) =>
        Running(item) is { Slow: true, Clock: { } clock } ? DesktopTheme.Blend(Done, accent, clock.At(Open, Hold, MotionClock.Out)) : accent;

    internal static bool PaintCheck(ToolStripItem item, Graphics graphics, Rectangle box, Color ink)
    {
        if (Running(item) is not { Clock: { } clock } || clock.At(Open, Hold, MotionClock.Out) > .5) return false;
        var drawn = clock.At(180, 0, MotionClock.Out);
        PointF start = new(box.X + box.Width * .2f, box.Y + box.Height * .54f), turn = new(box.X + box.Width * .42f, box.Y + box.Height * .75f),
            end = new(box.X + box.Width * .82f, box.Y + box.Height * .28f);
        PointF Along(PointF from, PointF to, double at) => new((float)(from.X + (to.X - from.X) * at), (float)(from.Y + (to.Y - from.Y) * at));
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(ink, Math.Max(1.6f, box.Width * .13f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        if (drawn < .4) graphics.DrawLine(pen, start, Along(start, turn, drawn / .4));
        else graphics.DrawLines(pen, [start, turn, Along(turn, end, (drawn - .4) / .6)]);
        graphics.SmoothingMode = smoothing;
        return true;
    }
}
