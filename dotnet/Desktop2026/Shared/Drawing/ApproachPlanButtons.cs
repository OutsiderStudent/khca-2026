using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

internal static class ApproachPlanButtons
{
    internal static RectangleF OutsideEnd(Control owner, PointF end, PointF outward, SizeF badge)
    {
        var gap = DesktopTheme.Px(owner, 4);
        var bounds = new RectangleF(end.X - badge.Width / 2, end.Y - badge.Height / 2, badge.Width, badge.Height);
        if (Math.Abs(outward.X) < .5f)
            bounds.Offset(0, Math.Sign(outward.Y) * (badge.Height / 2 + gap));
        else
            bounds.Offset(Math.Sign(outward.X) * (badge.Width / 2 + gap), 0);
        return bounds;
    }

    internal static (RectangleF Minus, RectangleF Plus) LaneBounds(Control owner, RectangleF badge, PointF outward, bool pair)
    {
        var size = badge.Height;
        var gap = DesktopTheme.Px(owner, 4);
        var northSouth = Math.Abs(outward.Y) >= Math.Abs(outward.X);
        var above = northSouth && outward.Y < 0;
        var top = DesktopTheme.Px(owner, 22); // grid-exempt: 도면 내부 접근로 표시
        var y = above ? badge.Top - gap - size : badge.Bottom + gap;
        if (y < top || y + size > owner.ClientSize.Height) y = above ? badge.Bottom + gap : badge.Top - gap - size;
        var centre = badge.X + badge.Width / 2;
        var plus = pair ? new RectangleF(centre + gap / 2f, y, size, size) : new RectangleF(centre - size / 2f, y, size, size);
        var minus = new RectangleF(centre - gap / 2f - size, y, size, size);
        // Keep the row inside the plan sideways.
        var shift = Math.Max(0, -(pair ? minus.Left : plus.Left)) - Math.Max(0, plus.Right - owner.ClientSize.Width);
        if (pair && shift != 0 && !northSouth)
        {
            // At the side of a narrow plan the row would move onto the road: stand above and below the name instead.
            var middle = Math.Clamp(centre - size / 2f, 0, Math.Max(0, owner.ClientSize.Width - size));
            return (new RectangleF(middle, badge.Top - gap - size, size, size), new RectangleF(middle, badge.Bottom + gap, size, size));
        }
        plus.Offset(shift, 0);
        minus.Offset(shift, 0);
        return (minus, plus);
    }

    internal static RectangleF DiagonalBounds(Control owner, int clock, string text)
    {
        var margin = DesktopTheme.Px(owner, 8);
        var width = TextRenderer.MeasureText(text, owner.Font, Size.Empty, TextFormatFlags.NoPadding).Width + DesktopTheme.Px(owner, 18); // grid-exempt: 도면 내부 접근로 표시
        var height = owner.Font.Height + DesktopTheme.Px(owner, 10); // grid-exempt: 도면 내부 접근로 표시
        var left = clock is 10 or 8 ? margin : owner.ClientSize.Width - width - margin;
        var top = clock is 10 or 2 ? DesktopTheme.Px(owner, 28) : owner.ClientSize.Height - height - margin; // grid-exempt: 도면 내부 접근로 표시
        return new RectangleF(Math.Max(0, left), Math.Max(0, top), width, height);
    }

    internal static void DrawBadge(Control owner, Graphics graphics, RectangleF bounds, string text, bool selected,
        Color? grade = null, TextFormatFlags extraFlags = 0, (string Text, Color? Grade, double Progress)? previous = null)
    {
        var box = Rectangle.Round(bounds);
        var normalFill = selected ? Color.FromArgb(29, 83, 114) : DesktopTheme.Surface;
        var fill = grade ?? normalFill;
        var border = selected && grade.HasValue ? DesktopTheme.Accent : Theme.Tone(Color.FromArgb(115, 134, 127));
        var ink = selected && !grade.HasValue ? Color.White : Theme.Tone(Color.FromArgb(35, 56, 58));
        if (previous is { } prior && prior.Progress < 1)
        {
            fill = DesktopTheme.Blend(prior.Grade ?? normalFill, fill, prior.Progress);
            RoundedChrome.Draw(graphics, box, owner.DeviceDpi, fill, border);
            using var layout = new StringFormat
            {
                Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter,
            };
            var priorInk = selected && !prior.Grade.HasValue ? Color.White : Theme.Tone(Color.FromArgb(35, 56, 58));
            using var from = new SolidBrush(Color.FromArgb((int)Math.Round(255 * (1 - prior.Progress)), priorInk));
            using var to = new SolidBrush(Color.FromArgb((int)Math.Round(255 * prior.Progress), ink));
            box = box with { Y = box.Y + CenteredText.Shift(graphics, owner.Font, box.Height) };
            graphics.DrawString(prior.Text, owner.Font, from, box, layout);
            graphics.DrawString(text, owner.Font, to, box, layout);
            return;
        }
        RoundedChrome.Draw(graphics, box, owner.DeviceDpi, fill, border);
        CenteredText.Draw(graphics, text, owner.Font, box, ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | extraFlags);
    }

    internal static void DrawLaneStepper(Control owner, Graphics graphics, RectangleF bounds, string text, bool enabled)
    {
        var box = Rectangle.Round(bounds);
        var fill = enabled ? DesktopTheme.Accent : DesktopTheme.AccentTint;
        RoundedChrome.Draw(graphics, box, owner.DeviceDpi, fill, fill);
        DesktopTheme.Sign(graphics, owner, box, text == "+", enabled ? Color.White : DesktopTheme.Muted);
    }

    internal static void DrawAddPill(Control owner, Graphics graphics, RectangleF bounds, string text, bool ghost)
    {
        var box = Rectangle.Round(bounds);
        var accent = Theme.Tone(Color.FromArgb(0x6C, 0x47, 0xE8));
        if (ghost)
        {
            using var fill = new SolidBrush(Color.FromArgb(235, DesktopTheme.Surface));
            using var path = Pill(box);
            graphics.FillPath(fill, path);
            using var dashed = new Pen(DesktopTheme.AccentLine, 1.2f) { DashStyle = DashStyle.Dash };
            graphics.DrawPath(dashed, path);
        }
        else RoundedChrome.Draw(graphics, box, owner.DeviceDpi, accent, accent);
        CenteredText.Draw(graphics, text, owner.Font, box, ghost ? DesktopTheme.AccentLine : Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }

    private static GraphicsPath Pill(Rectangle bounds)
    {
        var path = new GraphicsPath();
        var d = Math.Min(bounds.Height, bounds.Width);
        path.AddArc(bounds.X, bounds.Y, d, d, 90, 180);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 180);
        path.CloseFigure();
        return path;
    }

}
