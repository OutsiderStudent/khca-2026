using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;

namespace Khcm.Desktop;

// Reaction of a pill button to the pointer (user decision 2026-12-29, strength "보통"): the hover colour spreads from
// where the pointer came in, a press draws the button in a little and it springs back. Both follow the state that the
// button is painted with, so a button needs no events of its own. With reduced motion the final state shows at once.
internal sealed class PressMotion
{
    internal const int Spread = 340, Leave = 220, Down = 90, Up = 280;
    // The button becomes 5% smaller while it is held down.
    private const double Shrink = .05;
    private static readonly ConditionalWeakTable<Control, PressMotion> Motions = new();
    private readonly Control owner;
    private readonly MotionClock hover, press;
    private double hoverFrom, pressFrom;
    private bool hovered, pressed;
    private PointF origin;

    private PressMotion(Control owner)
    {
        this.owner = owner;
        hover = new MotionClock(owner.Invalidate, animateTabs: true, owner: owner);
        press = new MotionClock(owner.Invalidate, animateTabs: true, owner: owner);
        owner.Disposed += (_, _) => { hover.Dispose(); press.Dispose(); };
    }

    internal static PressMotion For(Control owner) => Motions.GetValue(owner, control => new PressMotion(control));

    private double Hover => hovered ? hoverFrom + (1 - hoverFrom) * hover.At(Spread, 0, MotionClock.Out) : hoverFrom * (1 - hover.At(Leave, 0, MotionClock.Out));

    // On release the size passes its rest a little. The edge of the button has no room for that, so it turns inwards.
    private double Press => pressed ? pressFrom + (1 - pressFrom) * press.At(Down, 0, MotionClock.Out)
        : Math.Abs(pressFrom * (1 - press.At(Up, 0, MotionClock.Spring)));

    internal void Follow(bool isHovered, bool isPressed)
    {
        if (isHovered != hovered)
        {
            hoverFrom = Hover;
            hovered = isHovered;
            if (hovered)
            {
                var at = owner.PointToClient(Cursor.Position);
                origin = owner.ClientRectangle.Contains(at) ? at : new PointF(owner.Width / 2f, owner.Height / 2f);
            }
            hover.Start(hovered ? Spread : Leave);
        }
        if (isPressed == pressed) return;
        pressFrom = Press;
        pressed = isPressed;
        press.Start(pressed ? Down : Up);
    }

    internal Rectangle Fit(Rectangle bounds)
    {
        var amount = Press * Shrink / 2;
        bounds.Inflate(-(int)Math.Round(bounds.Width * amount), -(int)Math.Round(bounds.Height * amount));
        return bounds;
    }

    // Paints the pill in its rest colour with the hover and press colours over it.
    internal void Paint(Graphics graphics, Rectangle bounds, Color rest, Color over, Color down, Color restBorder, Color overBorder)
    {
        var amount = Hover;
        var radius = bounds.Height / 2;
        var border = DesktopTheme.Blend(restBorder, overBorder, amount);
        Fill(graphics, bounds, radius, rest, over, border, amount, origin, spreads: hovered && hoverFrom == 0, down, Press);
    }

    internal static void Fill(Graphics graphics, Rectangle bounds, int radius, Color rest, Color over, Color border, double amount,
        PointF origin, bool spreads, Color down, double pressed)
    {
        if (!spreads || amount is <= 0 or >= 1)
        {
            DesktopTheme.Round(graphics, bounds, radius, DesktopTheme.Blend(DesktopTheme.Blend(rest, over, amount), down, pressed), border);
            return;
        }
        var ground = DesktopTheme.Blend(rest, down, pressed);
        DesktopTheme.Round(graphics, bounds, radius, ground, ground);
        var reach = (float)(amount * Math.Sqrt(Math.Pow(Math.Max(origin.X - bounds.Left, bounds.Right - origin.X), 2) +
            Math.Pow(Math.Max(origin.Y - bounds.Top, bounds.Bottom - origin.Y), 2)));
        using (var pill = DesktopTheme.RoundedPath(bounds, radius))
        using (var brush = new SolidBrush(DesktopTheme.Blend(over, down, pressed)))
        {
            var state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.SetClip(pill, CombineMode.Intersect);
            graphics.FillEllipse(brush, origin.X - reach, origin.Y - reach, 2 * reach, 2 * reach);
            graphics.Restore(state);
        }
        DesktopTheme.Round(graphics, bounds, radius, Color.Transparent, border);
    }
}
