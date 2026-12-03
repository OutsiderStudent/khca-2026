using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Text;

namespace Khcm.Desktop;

// The analysis sheet as an A4 landscape PDF. Pages are drawn with GDI+ in the program font (so Korean text needs no
// font embedding) and stored as JPEG images, one per page, in a small hand-written PDF 1.4 file. Tables split
// between rows that no merged cell spans; the header rows repeat on the next page.
internal static class PdfSheetWriter
{
    private const float Dpi = 170;

    internal static void Write(AnalysisSheet sheet, string path)
    {
        using var fonts = new SheetFonts(sheet);
        var pages = SheetPages.Layout(sheet, fonts);
        var images = new List<(byte[] Jpeg, int Width, int Height)>();
        for (var i = 0; i < pages.Count; i++)
            images.Add(Render(sheet, pages[i], i + 1, pages.Count, fonts));
        var temporary = path + ".tmp";
        WritePdf(temporary, sheet.Title, images);
        File.Move(temporary, path, overwrite: true);
    }

    // One page as an image (also used by the UI check to capture the PDF).
    internal static Bitmap RenderPage(AnalysisSheet sheet, int page, float dpi = 110)
    {
        using var fonts = new SheetFonts(sheet);
        var pages = SheetPages.Layout(sheet, fonts);
        return Draw(sheet, pages[Math.Clamp(page, 0, pages.Count - 1)], page + 1, pages.Count, fonts, dpi);
    }

    internal static int PageCount(AnalysisSheet sheet)
    {
        using var fonts = new SheetFonts(sheet);
        return SheetPages.Layout(sheet, fonts).Count;
    }

    private static (byte[], int, int) Render(AnalysisSheet sheet, SheetPages.Page page, int number, int count, SheetFonts fonts)
    {
        using var bitmap = Draw(sheet, page, number, count, fonts, Dpi);
        using var stream = new MemoryStream();
        var codec = ImageCodecInfo.GetImageEncoders().First(codec => codec.FormatID == ImageFormat.Jpeg.Guid);
        using var parameters = new EncoderParameters(1);
        parameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 88L);
        bitmap.Save(stream, codec, parameters);
        return (stream.ToArray(), bitmap.Width, bitmap.Height);
    }

    private static Bitmap Draw(AnalysisSheet sheet, SheetPages.Page page, int number, int count, SheetFonts fonts, float dpi)
    {
        var bitmap = new Bitmap((int)Math.Round(SheetPages.PageWidth * dpi / 72), (int)Math.Round(SheetPages.PageHeight * dpi / 72));
        bitmap.SetResolution(dpi, dpi);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.White);
        SheetPages.Prepare(g);
        foreach (var item in page.Items) item.Draw(g, fonts);
        using var footer = new SolidBrush(SheetPages.Muted);
        var y = SheetPages.PageHeight - SheetPages.Bottom + (sheet.SignalReport ? -2 : 14);
        var caption = sheet.SignalReport ? $"{sheet.Title}   ·   한국도로용량편람 2026 · {Program.ProductName}"
            : $"{sheet.Title} · {Program.ProductName}";
        g.DrawString(caption, fonts.Small, footer, fonts.SideMargin, y);
        using var right = new StringFormat { Alignment = StringAlignment.Far };
        var pagination = sheet.SignalReport ? $"분석 일시 {sheet.Timestamp}     {number} / {count}" : $"{number} / {count}";
        g.DrawString(pagination, fonts.Small, footer, SheetPages.PageWidth - fonts.SideMargin, y, right);
        return bitmap;
    }

    private static void WritePdf(string path, string title, IReadOnlyList<(byte[] Jpeg, int Width, int Height)> images)
    {
        using var file = File.Create(path);
        var offsets = new List<long>();
        void Text(string text) { var bytes = Encoding.ASCII.GetBytes(text); file.Write(bytes); }
        void Begin(int id) { while (offsets.Count < id) offsets.Add(0); offsets[id - 1] = file.Position; Text($"{id} 0 obj\n"); }
        string N(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        Text("%PDF-1.4\n");
        file.Write([0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A]);
        // 1 catalog, 2 pages, 3 info, then per page: page, content, image.
        var pageIds = Enumerable.Range(0, images.Count).Select(i => 4 + i * 3).ToArray();
        Begin(1); Text("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Begin(2); Text($"<< /Type /Pages /Count {images.Count} /Kids [{string.Join(" ", pageIds.Select(id => $"{id} 0 R"))}] >>\nendobj\n");
        Begin(3); Text($"<< /Title {PdfString(title)} /Producer {PdfString(Program.ProductName)} /CreationDate (D:{DateTime.Now:yyyyMMddHHmmss}) >>\nendobj\n");
        for (var i = 0; i < images.Count; i++)
        {
            var (jpeg, width, height) = images[i];
            var id = pageIds[i];
            var content = $"q {N(SheetPages.PageWidth)} 0 0 {N(SheetPages.PageHeight)} 0 0 cm /Im0 Do Q\n";
            Begin(id);
            Text($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {N(SheetPages.PageWidth)} {N(SheetPages.PageHeight)}] " +
                $"/Resources << /XObject << /Im0 {id + 2} 0 R >> >> /Contents {id + 1} 0 R >>\nendobj\n");
            Begin(id + 1);
            Text($"<< /Length {content.Length} >>\nstream\n{content}endstream\nendobj\n");
            Begin(id + 2);
            Text($"<< /Type /XObject /Subtype /Image /Width {width} /Height {height} /ColorSpace /DeviceRGB " +
                $"/BitsPerComponent 8 /Filter /DCTDecode /Length {jpeg.Length} >>\nstream\n");
            file.Write(jpeg);
            Text("\nendstream\nendobj\n");
        }
        var xref = file.Position;
        Text($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) Text($"{offset:D10} 00000 n \n");
        Text($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R /Info 3 0 R >>\nstartxref\n{xref}\n%%EOF\n");
    }

    // Text string in UTF-16BE with a byte order mark, as hex (PDF 1.4 §3.8.1), so Korean titles survive.
    private static string PdfString(string text)
    {
        var hex = new StringBuilder("<FEFF");
        foreach (var b in Encoding.BigEndianUnicode.GetBytes(text)) hex.Append(b.ToString("X2", CultureInfo.InvariantCulture));
        return hex.Append('>').ToString();
    }
}

internal sealed class SheetFonts : IDisposable
{
    internal SheetFonts(AnalysisSheet sheet)
    {
        SignalReport = sheet.SignalReport;
        var family = Program.UiFontFamily ?? FontFamily.GenericSansSerif;
        Scale = SignalReport ? Math.Min(1, 781f / Enumerable.Range(1, sheet.Columns)
            .Sum(i => 5.25f * (float)sheet.ColumnWidth(i) + 3.75f)) : 1;
        Font Face(float ordinary, float report, FontStyle style) => SignalReport
            ? new Font("Malgun Gothic", report * Scale, style, GraphicsUnit.Point)
            : new Font(family, ordinary, style, GraphicsUnit.Point);
        Title = Face(14, 10.5f, FontStyle.Bold);
        Band = Face(9, 9.5f, FontStyle.Bold);
        Section = Face(8, 9, FontStyle.Bold);
        Body = Face(7, 9, FontStyle.Regular);
        Bold = Face(7, 9, FontStyle.Bold);
        Small = Face(6.5f, 7 / Scale, FontStyle.Regular);
        Result = Face(10, 10.5f, FontStyle.Bold);
    }

    internal bool SignalReport { get; }
    internal float Scale { get; }
    internal float SideMargin => SignalReport ? 42.52f : SheetPages.Left;
    internal float TableWidth => 733 * Scale;
    internal float TableLeft => SideMargin + 14 * Scale;
    internal Font Title { get; }
    internal Font Band { get; }
    internal Font Section { get; }
    internal Font Body { get; }
    internal Font Bold { get; }
    internal Font Small { get; }
    internal Font Result { get; }

    public void Dispose()
    {
        foreach (var font in new[] { Title, Band, Section, Body, Bold, Small, Result }) font.Dispose();
    }
}

// Page layout in points (1/72 inch) on A4 landscape.
internal static class SheetPages
{
    internal const float PageWidth = 841.89f, PageHeight = 595.28f, Left = 30, Right = 30, Top = 30, Bottom = 36;
    internal static readonly Color Ink = Color.FromArgb(0x1F, 0x24, 0x30), Muted = Color.FromArgb(0x6B, 0x72, 0x80),
        BandFill = Color.FromArgb(0x4A, 0x4F, 0x63), HeaderFill = Color.FromArgb(0xEC, 0xEB, 0xFB),
        LabelFill = Color.FromArgb(0xF6, 0xF7, 0xF9), Line = Color.FromArgb(0xC9, 0xCD, 0xD6), Accent = Color.FromArgb(0x3C, 0x2A, 0x8C);
    private const float LabelUnits = 24, DataUnits = 9.5f;

    internal sealed record Page(List<Item> Items);

    internal abstract record Item(float Y, float Height)
    {
        internal abstract void Draw(Graphics g, SheetFonts fonts);
    }

    internal static void Prepare(Graphics g)
    {
        g.PageUnit = GraphicsUnit.Point;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
    }

    internal static List<Page> Layout(AnalysisSheet sheet, SheetFonts fonts)
    {
        using var probe = new Bitmap(4, 4);
        probe.SetResolution(200, 200);
        using var g = Graphics.FromImage(probe);
        Prepare(g);
        var margin = fonts.SideMargin;
        var width = PageWidth - 2 * margin;
        var unit = width / (LabelUnits + DataUnits * (sheet.Columns - 1));
        var columnX = new float[sheet.Columns + 1];
        columnX[0] = margin;
        for (var c = 1; c < columnX.Length; c++)
            columnX[c] = columnX[c - 1] + (fonts.SignalReport ? (5.25f * (float)sheet.ColumnWidth(c) + 3.75f) * fonts.Scale
                : (c == 1 ? LabelUnits : DataUnits) * unit);
        var pages = new List<Page> { new([]) };
        var top = fonts.SignalReport ? 36.85f : Top;
        var y = top;
        var limit = PageHeight - (fonts.SignalReport ? 57 : Bottom);

        void NewPage() { pages.Add(new([])); y = top; }
        void Add(Item item) { pages[^1].Items.Add(item); y += item.Height; }
        bool Fits(float height) => y + height <= limit || y == top;

        float[] TablePositions(SheetTable table) => !fonts.SignalReport ? columnX : Enumerable.Range(0, table.Columns + 1)
            .Select(column => fonts.TableLeft + (column == 0 ? 0 : fonts.Scale * (115 + 618f * (column - 1) / Math.Max(1, table.Columns - 1))))
            .ToArray();
        var titleLeft = fonts.SignalReport ? margin + 7 * fonts.Scale : margin;
        var stamp = sheet.Subtitle.LastIndexOf("   ·   분석 일시 ", StringComparison.Ordinal);
        var subtitle = fonts.SignalReport && stamp >= 0 ? sheet.Subtitle[..stamp] : sheet.Subtitle;
        Add(new TextItem(y, fonts.SignalReport ? 16 * fonts.Scale : 22, sheet.Title, TextKind.Title, titleLeft, width));
        Add(new TextItem(y, fonts.SignalReport ? 20 * fonts.Scale : 18, subtitle, TextKind.Subtitle, titleLeft, width));
        var blocks = sheet.Blocks;
        for (var b = 0; b < blocks.Count; b++)
        {
            switch (blocks[b])
            {
                case SheetHeading heading:
                    var height = fonts.SignalReport ? (heading.Level == 0 ? 19 : 16) * fonts.Scale : heading.Level == 0 ? 22f : 16f;
                    // Keep a heading with the start of what follows it.
                    var following = blocks.Skip(b + 1).TakeWhile(next => next is SheetHeading).Count();
                    var nextBlock = blocks.Skip(b + 1 + following).FirstOrDefault();
                    var next = nextBlock is null ? 0 : FirstHeight(nextBlock, g, fonts,
                        nextBlock is SheetTable followingTable ? TablePositions(followingTable) : columnX);
                    var together = height + following * 16 + next;
                    if (!Fits(together)) NewPage();
                    if (heading.Level == 0 && y > top + 1) y += fonts.SignalReport ? 7 * fonts.Scale : 6;
                    var x = !fonts.SignalReport ? margin : heading.Level == 0 ? margin + 6 * fonts.Scale : fonts.TableLeft;
                    Add(new TextItem(y, height, heading.Text, heading.Level switch { 0 => TextKind.Band, 1 => TextKind.Section, _ => TextKind.Item },
                        x, width - 2 * (x - margin)));
                    break;
                case SheetNote note:
                    var noteHeight = g.MeasureString(note.Text, fonts.Small, (int)width).Height + 4;
                    if (!Fits(noteHeight)) NewPage();
                    Add(new TextItem(y, noteHeight, note.Text, TextKind.Note, margin, width));
                    break;
                case SheetResult result:
                    var resultHeight = fonts.SignalReport ? 22 * fonts.Scale : 28;
                    if (!Fits(resultHeight + 6)) NewPage();
                    if (!fonts.SignalReport) y += 6;
                    Add(new TextItem(y, resultHeight, result.Text, TextKind.Result, titleLeft, fonts.SignalReport ? fonts.TableWidth : width));
                    break;
                case SheetFields fields:
                    var fieldsHeight = (fonts.SignalReport ? 18 * fonts.Scale : 14f) * ((fields.Items.Count + 1) / 2) + 4;
                    if (!Fits(fieldsHeight)) NewPage();
                    Add(new FieldsItem(y, fieldsHeight, fields, fonts.SignalReport ? fonts.TableLeft : margin,
                        fonts.SignalReport ? fonts.TableWidth : width));
                    break;
                case SheetTable table:
                    var tablePositions = TablePositions(table);
                    var heights = RowHeights(table, g, fonts, tablePositions);
                    var header = heights.Take(table.HeaderRows).Sum();
                    var breaks = BreakRows(table);
                    var start = table.HeaderRows;
                    while (start < table.RowCount)
                    {
                        // Rows that fit on this page, ending at an allowed break.
                        var used = header;
                        var end = start;
                        var lastBreak = -1;
                        while (end < table.RowCount && y + used + heights[end] <= limit)
                        {
                            used += heights[end];
                            end++;
                            if (breaks.Contains(end)) lastBreak = end;
                        }
                        if (end < table.RowCount) end = lastBreak;
                        if (end <= start)
                        {
                            if (y > top) { NewPage(); continue; }
                            end = breaks.Where(row => row > start).DefaultIfEmpty(table.RowCount).Min();
                        }
                        var sliceHeight = header + heights.Skip(start).Take(end - start).Sum();
                        Add(new TableItem(y, sliceHeight, table, start, end, heights, tablePositions));
                        start = end;
                        if (start < table.RowCount) NewPage();
                    }
                    if (!fonts.SignalReport) y += 8;
                    break;
            }
        }
        return pages;
    }

    private static float FirstHeight(SheetBlock block, Graphics g, SheetFonts fonts, float[] columnX) => block switch
    {
        SheetTable table => RowHeights(table, g, fonts, columnX).Take(Math.Min(table.RowCount, table.HeaderRows + 2)).Sum(),
        SheetFields fields => 14f * ((fields.Items.Count + 1) / 2),
        _ => 20,
    };

    // Rows before which a page may break: no merged cell runs across the boundary.
    private static HashSet<int> BreakRows(SheetTable table)
    {
        var rows = Enumerable.Range(table.HeaderRows + 1, Math.Max(0, table.RowCount - table.HeaderRows)).ToHashSet();
        foreach (var cell in table.Placed.Where(cell => cell.RowSpan > 1))
            for (var r = cell.Row + 1; r < cell.Row + cell.RowSpan; r++) rows.Remove(r);
        return rows;
    }

    private static float[] RowHeights(SheetTable table, Graphics g, SheetFonts fonts, float[] columnX)
    {
        var heights = Enumerable.Repeat(fonts.SignalReport ? 18 * fonts.Scale : 15f, table.RowCount).ToArray();
        foreach (var cell in table.Placed.Where(cell => cell.RowSpan == 1))
        {
            var text = cell.Cell.Text;
            if (text.Length == 0) continue;
            var cellWidth = CellWidth(cell, columnX) - 4;
            var font = cell.Row < table.HeaderRows || cell.Cell.Header ? fonts.Bold : fonts.Body;
            var measured = g.MeasureString(text, font, (int)Math.Max(8, cellWidth)).Height + (fonts.SignalReport ? 2 : 5);
            if (fonts.SignalReport)
                measured = Math.Max(measured, (18 + 13.5f * text.Count(character => character == '\n')) * fonts.Scale);
            heights[cell.Row] = Math.Max(heights[cell.Row], measured);
        }
        return heights;
    }

    private static float CellWidth(SheetPlacedCell cell, float[] columnX)
    {
        var last = Math.Min(columnX.Length - 1, cell.Column + cell.ColumnSpan);
        return columnX[last] - columnX[Math.Min(cell.Column, columnX.Length - 1)];
    }

    internal enum TextKind { Title, Subtitle, Band, Section, Item, Note, Result }

    internal sealed record TextItem(float Y, float Height, string Text, TextKind Kind, float X, float Width) : Item(Y, Height)
    {
        internal override void Draw(Graphics g, SheetFonts fonts)
        {
            var box = new RectangleF(X, Y, Width, Height);
            using var ink = new SolidBrush(Ink);
            using var muted = new SolidBrush(Muted);
            using var left = new StringFormat { LineAlignment = StringAlignment.Center };
            switch (Kind)
            {
                case TextKind.Title: g.DrawString(Text, fonts.Title, ink, box, left); break;
                case TextKind.Subtitle: g.DrawString(Text, fonts.Small, muted, box, left); break;
                case TextKind.Band:
                    using (var fill = new SolidBrush(fonts.SignalReport ? Color.FromArgb(120, 130, 140) : BandFill))
                        g.FillRectangle(fill, X, fonts.SignalReport ? Y : Y + 2, Width, fonts.SignalReport ? Height : Height - 4);
                    g.DrawString(Text, fonts.Band, Brushes.White, new RectangleF(X + 6, Y, Width - 6, Height), left);
                    break;
                case TextKind.Section: g.DrawString(Text, fonts.Section, ink, box, left); break;
                case TextKind.Item: g.DrawString(Text, fonts.Body, ink, new RectangleF(X + 4, Y, Width - 4, Height), left); break;
                case TextKind.Note: g.DrawString(Text, fonts.Small, muted, box); break;
                case TextKind.Result:
                    using (var fill = new SolidBrush(fonts.SignalReport ? Color.FromArgb(234, 242, 251) : HeaderFill)) g.FillRectangle(fill, box);
                    using (var line = new Pen(Line, 0.6f)) g.DrawRectangle(line, X, Y, Width, Height);
                    using (var accent = new SolidBrush(Accent))
                    using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        g.DrawString(Text, fonts.Result, accent, box, center);
                    break;
            }
        }
    }

    internal sealed record FieldsItem(float Y, float Height, SheetFields Fields, float X, float Width) : Item(Y, Height)
    {
        internal override void Draw(Graphics g, SheetFonts fonts)
        {
            using var ink = new SolidBrush(Ink);
            for (var i = 0; i < Fields.Items.Count; i++)
            {
                var x = X + (i % 2) * Width / 2;
                var y = Y + (i / 2) * (fonts.SignalReport ? 18 * fonts.Scale : 14);
                g.DrawString(Fields.Items[i].Label, fonts.Bold, ink, x, y + 2);
                g.DrawString(Fields.Items[i].Value, fonts.Body, ink, x + (fonts.SignalReport ? 58 * fonts.Scale : 80), y + 2);
            }
        }
    }

    internal sealed record TableItem(float Y, float Height, SheetTable Table, int Start, int End, float[] Heights, float[] ColumnX)
        : Item(Y, Height)
    {
        internal override void Draw(Graphics g, SheetFonts fonts)
        {
            // Row tops for the header rows followed by rows Start..End-1.
            var tops = new Dictionary<int, float>();
            var y = Y;
            for (var r = 0; r < Table.HeaderRows; r++) { tops[r] = y; y += Heights[r]; }
            for (var r = Start; r < End; r++) { tops[r] = y; y += Heights[r]; }
            using var ink = new SolidBrush(Ink);
            using var header = new SolidBrush(fonts.SignalReport ? Color.FromArgb(232, 241, 250) : HeaderFill);
            using var label = new SolidBrush(LabelFill);
            using var line = new Pen(Line, 0.5f);
            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            foreach (var cell in Table.Placed)
            {
                if (!tops.TryGetValue(cell.Row, out var top)) continue;
                var height = Enumerable.Range(cell.Row, cell.RowSpan).Where(tops.ContainsKey).Sum(r => Heights[r]);
                var x = ColumnX[Math.Min(cell.Column, ColumnX.Length - 1)];
                var box = new RectangleF(x, top, CellWidth(cell, ColumnX), height);
                var isHeader = cell.Row < Table.HeaderRows || cell.Cell.Header;
                if (isHeader) g.FillRectangle(header, box);
                else if (cell.Column == 0 && !fonts.SignalReport) g.FillRectangle(label, box);
                g.DrawRectangle(line, box.X, box.Y, box.Width, box.Height);
                var text = cell.Cell.Text;
                if (text.Length > 0)
                    g.DrawString(text, isHeader ? fonts.Bold : fonts.Body, ink, RectangleF.Inflate(box, -2, -1), center);
            }
        }
    }
}
