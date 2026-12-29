using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

// Colours and drawing shared by the analysis tables.
internal static class TablePaint
{
    internal static Color MissingFill => Theme.Tone(Color.FromArgb(255, 241, 220));
    internal static Color MissingEdge => Theme.Tone(Color.FromArgb(224, 160, 74));
    internal static Color DefaultInk => Theme.Tone(Color.FromArgb(102, 112, 128));
    internal static Color CellLine => Theme.Tone(Color.FromArgb(225, 229, 235));
    internal static Color GroupLine => Theme.Tone(Color.FromArgb(140, 116, 224));
    internal static Color DarkHeader => Theme.Tone(Color.FromArgb(243, 239, 253));
    internal static Color OptionFill => Theme.Tone(Color.FromArgb(249, 248, 255));

    internal static void DrawText(Graphics graphics, string text, Rectangle box, Color ink, Font font, TextFormatFlags align)
    {
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping;
        var lines = text.Split('\n');
        var width = lines.Max(line => TextRenderer.MeasureText(graphics, line, font, Size.Empty, TextFormatFlags.NoPadding).Width);
        using var small = width > box.Width && box.Width > 0
            ? new Font(font.FontFamily, font.Size * Math.Max(.74f, (float)box.Width / width), font.Style) : null;
        font = small ?? font;
        var height = box.Height / lines.Length;
        for (var i = 0; i < lines.Length; i++)
            CenteredText.Draw(graphics, lines[i], font, new Rectangle(box.X, box.Y + i * height, box.Width, height), ink,
                flags | align | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
    }

    // Long names take two lines at the normal size. The full name is in the tooltip when even that is short.
    internal static void DrawName(Graphics g, Control owner, string text, Rectangle box, Color ink, Font font)
    {
        if (SpacedText.Width(text, font) <= box.Width) { DrawText(g, text, box, ink, font, TextFormatFlags.Left); return; }
        var line = Math.Min(SpacedText.LineHeight(owner, font), box.Height / 2);
        var lines = SpacedText.Wrap(text, font, box.Width);
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping;
        var y = box.Y + (box.Height - 2 * line) / 2;
        CenteredText.Draw(g, lines[0], font, new Rectangle(box.X, y, box.Width, line), ink, flags);
        CenteredText.Draw(g, string.Join(" ", lines.Skip(1)), font, new Rectangle(box.X, y + line, box.Width, line), ink, flags);
    }

    internal static void DrawGrip(Graphics g, Control owner, Rectangle box)
    {
        int Px(int value) => DesktopTheme.Px(owner, value);
        using var brush = new SolidBrush(DesktopTheme.Muted);
        for (var x = 5; x <= 9; x += 4)
            for (var y = -5; y <= 5; y += 5)
                g.FillEllipse(brush, box.X + Px(x), box.Y + box.Height / 2 + Px(y), Px(2), Px(2));
    }

    internal static void DrawCheck(Graphics g, Control owner, Rectangle box, bool on, bool partly)
    {
        int Px(int value) => DesktopTheme.Px(owner, value);
        var check = new Rectangle(box.X + Px(16), box.Y + (box.Height - Px(16)) / 2, Px(16), Px(16));
        DesktopTheme.Round(g, check, Px(4), on ? DesktopTheme.Accent : DesktopTheme.Surface, on ? DesktopTheme.Accent : DesktopTheme.Muted);
        if (!on) return;
        if (partly) { DesktopTheme.Sign(g, owner, check, false, Color.White); return; }
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var tick = new Pen(Color.White, Math.Max(1.6f, check.Width * .12f));
        g.DrawLines(tick, new PointF[] { new(check.X + check.Width * .25f, check.Y + check.Height * .52f),
            new(check.X + check.Width * .43f, check.Y + check.Height * .70f), new(check.X + check.Width * .75f, check.Y + check.Height * .32f) });
        g.SmoothingMode = smoothing;
    }

    // The coloured bands above the column headings, and the line before each group.
    internal static void DrawGroups(Graphics g, DataGridView grid, Func<int, int> groupOf, Func<int, string> title)
    {
        int Px(int value) => DesktopTheme.Px(grid, value);
        var columns = grid.Columns.Cast<DataGridViewColumn>().Where(column => column.Visible).OrderBy(column => column.DisplayIndex).ToArray();
        if (columns.Length == 0) return;
        var last = grid.Rows.GetLastRow(DataGridViewElementStates.Displayed);
        var bottom = last < 0 ? grid.ColumnHeadersHeight : grid.GetRowDisplayRectangle(last, true).Bottom;
        var x = grid.GetCellDisplayRectangle(columns[0].Index, -1, false).Left;
        var pinned = x + columns.Where(column => column.Frozen).Sum(column => column.Width);
        var offset = grid.HorizontalScrollingOffset;
        using var divider = new SolidBrush(GroupLine);
        // Lay out complete groups in document coordinates. Only the viewport clips the title.
        foreach (var group in columns.GroupBy(column => groupOf(column.Index)))
        {
            var width = group.Sum(column => column.Width);
            var anchored = group.First().Frozen;
            var left = x - (anchored ? 0 : offset);
            var right = Math.Max(pinned, x + width - offset);
            var start = anchored ? x : Math.Max(left, pinned);
            x += width;
            if (right <= start || start >= grid.ClientSize.Width) continue;
            var dark = group.Key % 2 == 1;
            using var brush = new SolidBrush(dark ? Theme.Tone(Color.FromArgb(216, 205, 250)) : Theme.Tone(Color.FromArgb(239, 234, 253)));
            var band = new Rectangle(start, 0, right - start, Px(28));
            g.FillRectangle(brush, band);
            var ink = dark ? Theme.Tone(Color.FromArgb(56, 33, 143)) : Theme.Tone(Color.FromArgb(75, 47, 184));
            var saved = g.Save();
            g.SetClip(band, CombineMode.Intersect);
            // A partly scrolled group keeps its title centred in the visible part while it fits there.
            var visible = Math.Min(right, grid.ClientSize.Width) - start;
            var needed = TextRenderer.MeasureText(title(group.Key), DesktopTheme.Bold(grid), Size.Empty, TextFormatFlags.NoPadding).Width + Px(8);
            if (visible >= Math.Min(width, needed)) CenteredText.Draw(g, title(group.Key), DesktopTheme.Bold(grid),
                new Rectangle(start, 0, visible, band.Height), ink, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.PreserveGraphicsClipping);
            g.Restore(saved);
            if (group.Key != 0 && left >= pinned) g.FillRectangle(divider, left - 1, 0, Px(2), bottom);
        }
    }

    internal static void DrawChoiceArrow(Graphics g, Control owner, Rectangle cell, int middle, bool focus)
    {
        int Px(int value) => DesktopTheme.Px(owner, value);
        var center = cell.Right - Px(8);
        using var arrow = new SolidBrush(focus ? DesktopTheme.AccentText : DesktopTheme.Muted);
        g.FillPolygon(arrow, new Point[] { new(center - Px(4), middle - Px(2)), new(center + Px(4), middle - Px(2)), new(center, middle + Px(3)) });
    }

    // The bars at the top and bottom of the card lie over its rounded corners, so they draw that part of the outline.
    internal static void OutlineOn(Control card, Panel bar)
    {
        bar.Paint += (_, e) =>
        {
            var state = e.Graphics.Save();
            e.Graphics.TranslateTransform(-bar.Left, -bar.Top);
            Outline(e.Graphics, card);
            e.Graphics.Restore(state);
        };
        bar.SizeChanged += (_, _) => bar.Invalidate();
    }

    internal static void Outline(Graphics g, Control card) =>
        DesktopTheme.Round(g, new Rectangle(0, 0, card.Width - 1, card.Height - 1), DesktopTheme.Px(card, 10), DesktopTheme.Surface, DesktopTheme.Divider);

    internal static void SetBold(Control control, int pixels)
    {
        var font = new Font(control.Font.FontFamily, pixels * .75f, FontStyle.Bold);
        control.Font = font;
        control.Disposed += (_, _) => font.Dispose();
    }

    // Grade marks in the table.
    internal static Color HighlightFill(string grade) => DesktopTheme.Blend(DesktopTheme.Surface, DesktopTheme.GradeColor(grade) ?? DesktopTheme.HeaderFill, .36);
    internal static Color HighlightBar(string grade) => grade switch
    {
        "A" => Color.FromArgb(34, 135, 95), "B" => Color.FromArgb(120, 155, 40),
        "C" => Color.FromArgb(206, 155, 20), "D" => Color.FromArgb(243, 135, 32),
        "E" => Color.FromArgb(220, 93, 60), _ => Color.FromArgb(184, 49, 78),
    };

    // The explanation of the cell colours below a table. The hint takes the room that is left.
    internal static void DrawLegend(Graphics g, Panel panel, Font font, Font? italic, bool details, bool grip, string hint)
    {
        int Px(int value) => DesktopTheme.Px(panel, value);
        int x = Px(12), height = panel.Height;
        var small = panel.Width < Px(660);
        void Item(string sample, string description, Color fill, Color edge)
        {
            var width = Px(sample == "" ? 16 : 36);
            if (sample == "")
            {
                var box = new Rectangle(x, (height - Px(16)) / 2, width, width);
                using var brush = new SolidBrush(fill);
                using var pen = new Pen(edge);
                g.FillRectangle(brush, box);
                g.DrawRectangle(pen, box);
            }
            else DrawText(g, sample, new Rectangle(x, 0, width, height), fill, sample == "기울임" ? italic ?? font : font, TextFormatFlags.Left);
            x += width + Px(4);
            var w = TextRenderer.MeasureText(description, font).Width;
            DrawText(g, description, new Rectangle(x, 0, w, height), DesktopTheme.Muted, font, TextFormatFlags.Left);
            x += w + Px(small ? 4 : 16);
        }
        Item("", "꼭 넣을 칸", MissingFill, MissingEdge);
        Item("", "계산 결과", DesktopTheme.HeaderFill, DesktopTheme.Divider);
        Item("기울임", small ? "이어짐" : "윗줄에서 이어진 값", DesktopTheme.Muted, Color.Empty);
        Item("0.95", small ? "기본값" : "비워서 적용한 기본값", DefaultInk, Color.Empty);
        Item("", "안 쓰는 칸", DesktopTheme.DisabledFill, DesktopTheme.Divider);
        if (!small && details) Item("＋•", "상세값을 넣은 행", DesktopTheme.Accent, Color.Empty);
        if (!small && grip && x + Px(36) + TextRenderer.MeasureText("끌어서 순서 바꾸기", font).Width <= panel.Width)
        {
            DrawGrip(g, panel, new Rectangle(x, 0, Px(16), height));
            x += Px(20);
            var w = TextRenderer.MeasureText("끌어서 순서 바꾸기", font).Width;
            DrawText(g, "끌어서 순서 바꾸기", new Rectangle(x, 0, w, height), DesktopTheme.Muted, font, TextFormatFlags.Left);
            x += w + Px(16);
        }
        if (panel.Width - x > Px(360))
            DrawText(g, hint, new Rectangle(x, 0, panel.Width - x - Px(16), height), DesktopTheme.Muted, font, TextFormatFlags.Right);
    }
}
