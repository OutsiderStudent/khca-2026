using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Khcm.Desktop;

// One layout feeds the on-screen preview and a searchable vector PDF.
internal static class PdfSheetWriter
{
    internal static void Write(AnalysisSheet sheet, string path)
    {
        sheet = FacilityPrintNumbers.Format(sheet).ForPrint();
        using var fonts = new SheetFonts(sheet);
        var pages = SheetPages.Layout(sheet, fonts);
        var document = new SheetPdfDocument(fonts.PageWidth, fonts.PageHeight, fonts.MinimumSize, fonts.Typeface);
        for (var i = 0; i < pages.Count; i++)
            Draw(sheet, pages[i], i + 1, pages.Count, fonts, document.AddPage());
        var temporary = path + ".tmp";
        try
        {
            document.Write(temporary, sheet.Title);
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    // One page as an image (also used by the UI check to capture the PDF).
    internal static Bitmap RenderPage(AnalysisSheet sheet, int page, float dpi = 110, FontFamily? family = null,
        float? fieldBodySize = null, float? fieldSideMargin = null)
    {
        sheet = FacilityPrintNumbers.Format(sheet).ForPrint();
        using var fonts = new SheetFonts(sheet, family, fieldBodySize, fieldSideMargin);
        var pages = SheetPages.Layout(sheet, fonts);
        return Draw(sheet, pages[Math.Clamp(page, 0, pages.Count - 1)], page + 1, pages.Count, fonts, dpi);
    }

    internal static int PageCount(AnalysisSheet sheet, FontFamily? family = null, float? fieldBodySize = null,
        float? fieldSideMargin = null)
    {
        sheet = FacilityPrintNumbers.Format(sheet).ForPrint();
        using var fonts = new SheetFonts(sheet, family, fieldBodySize, fieldSideMargin);
        return SheetPages.Layout(sheet, fonts).Count;
    }

    private static Bitmap Draw(AnalysisSheet sheet, SheetPages.Page page, int number, int count, SheetFonts fonts, float dpi)
    {
        var bitmap = new Bitmap((int)Math.Round(fonts.PageWidth * dpi / 72), (int)Math.Round(fonts.PageHeight * dpi / 72));
        bitmap.SetResolution(dpi, dpi);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.White);
        SheetPages.Prepare(g);
        Draw(sheet, page, number, count, fonts, new GraphicsSheetCanvas(g, fonts.MinimumSize));
        return bitmap;
    }

    private static void Draw(AnalysisSheet sheet, SheetPages.Page page, int number, int count, SheetFonts fonts, SheetCanvas canvas)
    {
        foreach (var item in page.Items) item.Draw(canvas, fonts);
        var y = fonts.FooterTop;
        var width = fonts.PageWidth - 2 * fonts.SideMargin;
        var pagination = sheet.Timestamp is { Length: > 0 } timestamp
            ? $"분석 일시 {timestamp}     {number} / {count}" : $"{number} / {count}";
        if (sheet.FieldPdfHandbookFooter)
        {
            const float footerMargin = 42.52f;
            var footer = new RectangleF(footerMargin, fonts.PageHeight - 37.3f,
                fonts.PageWidth - 2 * footerMargin, 12);
            using var face = new Font(fonts.Small.FontFamily, 7, FontStyle.Regular, GraphicsUnit.Point);
            var ink = Color.FromArgb(0x7C, 0x8A, 0x9C);
            canvas.Text($"{sheet.Title}   ·   한국도로용량편람 2026", face, ink, footer,
                vertical: StringAlignment.Near, scriptSize: true);
            canvas.Text(pagination, face, ink, footer, StringAlignment.Far, StringAlignment.Near, scriptSize: true);
            return;
        }
        var pageLabelWidth = width / 3;
        var box = new RectangleF(fonts.SideMargin, y, width - pageLabelWidth - 10, 22);
        canvas.Text(pagination, fonts.Small, SheetPages.Muted, new(box.Right + 10, y, pageLabelWidth, 22),
            StringAlignment.Far, StringAlignment.Near, fit: true);
    }
}

internal abstract class SheetCanvas
{
    internal abstract void Rectangle(RectangleF box, Color? fill, Color? line = null, float stroke = .5f);
    internal abstract void Text(string text, Font font, Color ink, RectangleF box,
        StringAlignment horizontal = StringAlignment.Near, StringAlignment vertical = StringAlignment.Center,
        bool fit = false, bool scriptSize = false);
    protected abstract float TextWidth(string text, Font font);

    internal void FormattedText(string text, SheetFormula? formula, Font font, Color ink, RectangleF box,
        StringAlignment horizontal = StringAlignment.Near, StringAlignment vertical = StringAlignment.Center, bool fit = false)
    {
        if (formula is null)
        {
            Text(text, font, ink, box, horizontal, vertical, fit);
            return;
        }
        if (box.Width <= 0) return;
        using var smaller = new Font(font.FontFamily, font.SizeInPoints * .66f, font.Style, GraphicsUnit.Point);
        List<List<SheetTextRun>> lines = [[]];
        foreach (var run in formula.Runs)
        {
            var parts = run.Text.Replace("\r", "").Split('\n');
            for (var i = 0; i < parts.Length; i++)
            {
                if (i > 0) lines.Add([]);
                if (parts[i].Length > 0) lines[^1].Add(run with { Text = parts[i] });
            }
        }
        var lineHeight = font.SizeInPoints * 1.18f;
        var verticalSpace = Math.Max(0, box.Height - lineHeight * lines.Count);
        var top = box.Y + (vertical == StringAlignment.Center ? verticalSpace / 2 : vertical == StringAlignment.Far ? verticalSpace : 0);
        foreach (var line in lines)
        {
            var runs = line.Select(run =>
                (Run: run, Width: TextWidth(run.Text, run.Script == SheetScript.Baseline ? font : smaller))).ToArray();
            var total = runs.Sum(run => run.Width);
            if (total > 0)
            {
                var scale = Math.Min(1, box.Width / total);
                var space = box.Width - total * scale;
                var x = box.X + (horizontal == StringAlignment.Center ? space / 2 : horizontal == StringAlignment.Far ? space : 0);
                foreach (var (run, width) in runs)
                {
                    var shift = run.Script switch
                    {
                        SheetScript.Subscript => font.SizeInPoints * .57f,
                        SheetScript.Superscript => font.SizeInPoints * .08f,
                        _ => 0,
                    };
                    var isScript = run.Script != SheetScript.Baseline;
                    var face = isScript ? smaller : font;
                    Text(run.Text, face, ink, new(x, top + shift, width * scale, face.SizeInPoints * 1.18f),
                        vertical: StringAlignment.Near, fit: true, scriptSize: isScript);
                    x += width * scale;
                }
            }
            top += lineHeight;
        }
    }
}

internal sealed class GraphicsSheetCanvas(Graphics graphics, float minimumSize) : SheetCanvas
{
    internal override void Rectangle(RectangleF box, Color? fill, Color? line, float stroke)
    {
        if (fill is { } color)
        {
            using var brush = new SolidBrush(color);
            graphics.FillRectangle(brush, box);
        }
        if (line is { } outline)
        {
            using var pen = new Pen(outline, stroke);
            graphics.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
        }
    }

    internal override void Text(string text, Font font, Color ink, RectangleF box,
        StringAlignment horizontal, StringAlignment vertical, bool fit, bool scriptSize)
    {
        using var brush = new SolidBrush(ink);
        using var format = new StringFormat { Alignment = horizontal, LineAlignment = vertical };
        if (!fit)
        {
            graphics.DrawString(text, font, brush, box, format);
            return;
        }
        format.FormatFlags |= StringFormatFlags.NoWrap;
        var measured = graphics.MeasureString(text, font, PointF.Empty, format).Width;
        if (box.Width <= 0) return;
        var min = scriptSize ? font.Size : minimumSize;
        var fittedSize = measured > box.Width ? Math.Max(min, font.Size * box.Width / measured) : font.Size;
        using var resized = fittedSize < font.Size ? new Font(font.FontFamily, fittedSize, font.Style, GraphicsUnit.Point) : null;
        var face = resized ?? font;
        var fittedWidth = resized is null ? measured : graphics.MeasureString(text, face, PointF.Empty, format).Width;
        if (fittedWidth <= box.Width)
        {
            graphics.DrawString(text, face, brush, box, format);
            return;
        }
        var state = graphics.Save();
        try
        {
            graphics.TranslateTransform(box.X, box.Y);
            graphics.ScaleTransform(box.Width / fittedWidth, 1);
            graphics.DrawString(text, face, brush, new RectangleF(0, 0, fittedWidth, box.Height), format);
        }
        finally { graphics.Restore(state); }
    }

    protected override float TextWidth(string text, Font font)
    {
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces,
        };
        return graphics.MeasureString(text, font, PointF.Empty, format).Width;
    }
}

internal sealed class SheetFonts : IDisposable
{
    internal SheetFonts(AnalysisSheet sheet, FontFamily? familyOverride = null, float? fieldBodySize = null,
        float? fieldSideMargin = null)
    {
        SignalReport = sheet.SignalReport;
        FieldWorksheet = sheet.FieldWorksheet;
        HasWorksheet = sheet.Worksheet is not null;
        GroupNumbers = sheet.GroupNumbers;
        var portrait = GroupNumbers && !sheet.FacilityLandscape && !sheet.KhcsExcelPrint;
        ReferencePrint = sheet.KhcsExcelPrint;
        FieldSideMargin = fieldSideMargin ?? sheet.FieldPdfSideMargin ?? 42.52f;
        FieldTopMargin = sheet.FieldPdfTopMargin ?? 34.4f;
        FieldTableInsets = sheet.FieldWorksheet && !sheet.SignalReport ? sheet.FieldPdfTableInsets : default;
        PageWidth = portrait ? SheetPages.PageHeight : SheetPages.PageWidth;
        PageHeight = portrait ? SheetPages.PageWidth : SheetPages.PageHeight;
        CompactTables = sheet.CompactPdfTables;
        CompactSections = sheet.CompactPdfSections;
        Typeface = familyOverride is null ? ReportPdfTypeface.Installed : null;
        using var installed = Typeface is null ? null : new FontFamily(ReportPdfTypeface.FamilyName);
        var family = familyOverride ?? installed ?? Program.UiFontFamily ?? FontFamily.GenericSansSerif;
        var signalPrintableWidth = ReferencePrint ? PageWidth - 2 * SideMargin : 781f;
        Scale = SignalReport ? Math.Min(1, signalPrintableWidth / Enumerable.Range(1, sheet.Columns)
            .Sum(i => 5.25f * (float)sheet.ColumnWidth(i) + 3.75f)) : 1;
        if (sheet.SignalPrintLayout) Scale = 1;
        TableWidth = 733 * Scale;
        Font Face(float ordinary, float report, FontStyle style) =>
            new Font(family, SignalReport ? report * Scale : ordinary, style, GraphicsUnit.Point);
        Title = Face(FieldWorksheet ? 10.5f : 14, 10.5f, FontStyle.Bold);
        Band = Face(FieldWorksheet ? 9.5f : 9, 9.5f, FontStyle.Bold);
        Section = Face(8, 9, FontStyle.Bold);
        var bodySize = FieldWorksheet
            ? fieldBodySize ?? sheet.FieldPdfBodySize ?? (ReferencePrint ? 9 : 8)
            : GroupNumbers ? 8 : 7;
        Body = Face(bodySize, 9, FontStyle.Regular);
        Bold = Face(bodySize, 9, FontStyle.Bold);
        MinimumSize = sheet.FacilityLandscape || FieldWorksheet ? 8 : GroupNumbers ? 6.5f : 0;
        Small = Face(Math.Max(6.5f, MinimumSize), 7 / Scale, FontStyle.Regular);
        if (FieldWorksheet && Typeface?.Equation is not null)
            Equation = new Font(ReportPdfTypeface.EquationFamilyName, 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        Result = Face(10, 10.5f, FontStyle.Bold);
    }

    internal ReportPdfTypeface? Typeface { get; }
    internal float MinimumSize { get; }
    internal bool SignalReport { get; }
    internal bool FieldWorksheet { get; }
    internal bool HasWorksheet { get; }
    internal bool GroupNumbers { get; }
    internal bool ReferencePrint { get; }
    internal float PageWidth { get; }
    internal float PageHeight { get; }
    private bool CompactTables { get; }
    internal bool CompactSections { get; }
    internal int NotePadding => CompactSections ? 1 : 4;
    internal int FieldBlockSpacing => CompactSections ? 2 : 4;
    internal int ResultSpacing => CompactSections ? 3 : 6;
    internal float ResultHeight => SignalReport ? 22 * Scale : CompactSections ? 24 : 28;
    internal int TableVerticalPadding => SignalReport ? 2 : CompactSections ? 3 : 5;
    internal float TableRowHeight => SignalReport ? (ReferencePrint || CompactTables ? 15 : 18) * Scale : CompactTables && GroupNumbers ? 12 : 15;
    internal float FieldRowHeight => SignalReport ? (CompactTables ? 16 : 18) * Scale : 14;
    internal float Scale { get; }
    private bool FieldReferencePrint => FieldWorksheet && ReferencePrint;
    private float FieldSideMargin { get; }
    private float FieldTopMargin { get; }
    internal (float Left, float Right) FieldTableInsets { get; }
    internal float SideMargin => FieldReferencePrint ? FieldSideMargin
        : SignalReport && !ReferencePrint ? 42.52f : ReferencePrint ? 54 : SheetPages.Left;
    internal float TopMargin => FieldReferencePrint ? FieldTopMargin : ReferencePrint ? 54 : SignalReport ? 36.85f : SheetPages.Top;
    internal float ContentBottomMargin => FieldReferencePrint ? 55.6f : ReferencePrint ? 36 : SignalReport ? 57 : SheetPages.Bottom;
    internal float FooterTop => PageHeight - (FieldReferencePrint ? 39.125f : SheetPages.Bottom + (SignalReport ? 2 : -14));
    internal float TitleInset => FieldReferencePrint ? 7.5f + (42.52f - FieldSideMargin) : SignalReport ? 7 * Scale : 0;
    internal float TitleHeight => FieldReferencePrint ? 16 : SignalReport ? 16 * Scale : 22;
    internal float SubtitleHeight => FieldReferencePrint ? 13 : SignalReport ? 20 * Scale : 18;
    internal float TableWidth { get; }
    internal float TableLeft => SideMargin + 14 * Scale;
    internal Font Title { get; }
    internal Font Band { get; }
    internal Font Section { get; }
    internal Font Body { get; }
    internal Font Bold { get; }
    internal Font Small { get; }
    private Font? Equation { get; }
    internal Font Result { get; }

    internal Font NoteFace(FieldSheetStyle? style) => style switch
    {
        FieldSheetStyle.Equation => Equation ?? (FieldReferencePrint ? Body : Small),
        FieldSheetStyle.Note or FieldSheetStyle.IndentedNote when FieldReferencePrint => Body,
        _ => Small,
    };

    public void Dispose()
    {
        Equation?.Dispose();
        foreach (var font in new[] { Title, Band, Section, Body, Bold, Small, Result }) font.Dispose();
    }
}

// Page layout in points (1/72 inch) on A4 landscape.
internal static class SheetPages
{
    internal const float PageWidth = 841.89f, PageHeight = 595.28f, Left = 30, Right = 30, Top = 30, Bottom = 36; // grid-exempt: 분석지
    internal static readonly Color Ink = Color.FromArgb(0x1F, 0x24, 0x30), Muted = Color.FromArgb(0x6B, 0x72, 0x80),
        BandFill = Color.FromArgb(0x4A, 0x4F, 0x63), HeaderFill = Color.FromArgb(0xEC, 0xEB, 0xFB),
        LabelFill = Color.FromArgb(0xF6, 0xF7, 0xF9), Line = Color.FromArgb(0xC9, 0xCD, 0xD6), Accent = Color.FromArgb(0x3C, 0x2A, 0x8C);
    private const float LabelUnits = 24, DataUnits = 9.5f;

    internal sealed record Page(List<Item> Items);

    internal abstract record Item(float Y, float Height)
    {
        internal abstract void Draw(SheetCanvas canvas, SheetFonts fonts);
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
        var width = fonts.PageWidth - 2 * margin;
        var unit = width / (LabelUnits + DataUnits * (sheet.Columns - 1));
        var specifiedWidth = sheet.Worksheet is null ? 0 : Enumerable.Range(1, sheet.Columns).Sum(sheet.ColumnWidth);
        var fractions = sheet.FieldPdfColumnFractions;
        var columnX = new float[sheet.Columns + 1];
        columnX[0] = margin;
        for (var c = 1; c < columnX.Length; c++)
            columnX[c] = columnX[c - 1] + (fonts.SignalReport ? (5.25f * (float)sheet.ColumnWidth(c) + 3.75f) * fonts.Scale
                : fractions?.Count == sheet.Columns ? width * fractions[c - 1]
                : specifiedWidth > 0 ? width * (float)(sheet.ColumnWidth(c) / specifiedWidth)
                : (c == 1 ? LabelUnits : DataUnits) * unit);
        var pages = new List<Page> { new([]) };
        var top = fonts.TopMargin;
        var y = top;
        var limit = fonts.PageHeight - fonts.ContentBottomMargin;

        void NewPage() { pages.Add(new([])); y = top; }
        void Add(Item item) { pages[^1].Items.Add(item); y += item.Height; }
        bool Fits(float height) => y + height <= limit || y == top;

        var (leftInset, rightInset) = fonts.FieldTableInsets;
        var fieldTableX = leftInset == 0 && rightInset == 0 ? columnX : columnX.Select(x =>
            margin + leftInset + (x - margin) * (width - leftInset - rightInset) / width).ToArray();

        float[] TablePositions(SheetTable table)
        {
            if (sheet.FieldPdfInfoColumnFractions is { } info && table.Columns == info.Count &&
                table.Rows.All(row => row.Count > 0 && row[0].FieldStyle == FieldSheetStyle.Label))
            {
                // The report's key-value blocks use their own column grid beside the wider data tables.
                var positions = new float[info.Count + 1];
                const float infoInset = 5.5f;
                positions[0] = margin + infoInset;
                for (var c = 1; c < positions.Length; c++)
                    positions[c] = positions[c - 1] + (width - infoInset) * info[c - 1];
                return positions;
            }
            if (sheet.Worksheet is not null) return fieldTableX;
            if (fonts.GroupNumbers)
            {
                var fieldWidth = table.Columns > 1 ? Math.Min(145, width * .36f) : width;
                return Enumerable.Range(0, table.Columns + 1).Select(column => margin + (column == 0 ? 0
                    : fieldWidth + (width - fieldWidth) * (column - 1) / Math.Max(1, table.Columns - 1))).ToArray();
            }
            if (!fonts.SignalReport) return columnX;
            var label = 115 * fonts.Scale;
            return Enumerable.Range(0, table.Columns + 1).Select(column => fonts.TableLeft + (column == 0 ? 0
                : label + (fonts.TableWidth - label) * (column - 1) / Math.Max(1, table.Columns - 1))).ToArray();
        }
        var headingGap = sheet.FieldPdfSectionGap ?? (fonts.SignalReport ? 7 * fonts.Scale : fonts.CompactSections ? 2 : 6);
        float HeadingHeight(SheetHeading heading) => fonts.SignalReport ? (heading.Level == 0 ? 19 : 16) * fonts.Scale
            : fonts.CompactSections ? (heading.Level == 0 ? 16 : 14) : heading.Level == 0 ? 22 : 16;
        var titleLeft = margin + fonts.TitleInset;
        var titleWidth = width - (fonts.FieldWorksheet && fonts.ReferencePrint ? fonts.TitleInset : 0);
        Add(new TextItem(y, fonts.TitleHeight, sheet.Title, TextKind.Title, titleLeft, titleWidth));
        Add(new TextItem(y, fonts.SubtitleHeight, string.Empty, TextKind.Subtitle, titleLeft, titleWidth));
        var blocks = sheet.Blocks;
        string? tableTitle = null;
        for (var b = 0; b < blocks.Count; b++)
        {
            switch (blocks[b])
            {
                case SheetPageBreak when y > top:
                    NewPage();
                    break;
                case SheetHeading heading:
                    if (heading.StartsPdfPage && y > top) NewPage();
                    var height = HeadingHeight(heading);
                    if (b == 0 || blocks[b - 1] is not SheetHeading)
                    {
                        var headings = blocks.Skip(b).TakeWhile(next => next is SheetHeading).Cast<SheetHeading>().ToArray();
                        var nextBlock = blocks.Skip(b + headings.Length).FirstOrDefault();
                        var next = nextBlock is null ? 0 : FirstHeight(nextBlock, g, fonts,
                            nextBlock is SheetTable followingTable ? TablePositions(followingTable) : columnX);
                        var gap = heading.Level == 0 ? headingGap : 0;
                        if (headings.Any(item => item.KeepSectionTogether) && nextBlock is SheetTable groupedTable)
                        {
                            var groupHeight = RowHeights(groupedTable, g, fonts, TablePositions(groupedTable)).Sum();
                            if (!fonts.SignalReport) groupHeight += fonts.CompactSections ? 4 : 8;
                            if (blocks.Skip(b + headings.Length + 1).FirstOrDefault() is SheetNote footnote && !footnote.StartsPdfPage)
                                groupHeight += FirstHeight(footnote, g, fonts, columnX);
                            if (headings.Sum(HeadingHeight) + groupHeight + gap <= limit - top)
                                next = groupHeight;
                        }
                        if (!Fits(headings.Sum(HeadingHeight) + next + gap)) NewPage();
                    }
                    if (heading.Level == 0 && y > top + 1) y += headingGap;
                    var x = !fonts.SignalReport ? margin : heading.Level == 0 ? margin + 6 * fonts.Scale : fonts.TableLeft;
                    Add(new TextItem(y, height, heading.Text, heading.Level switch { 0 => TextKind.Band, 1 => TextKind.Section, _ => TextKind.Item },
                        x, width - 2 * (x - margin)) { FieldStyle = heading.FieldStyle, Formula = heading.Formula });
                    tableTitle = heading.Text;
                    break;
                case SheetNote note:
                    if (note.StartsPdfPage && y > top) NewPage();
                    var noteIndent = NoteIndent(note, fonts);
                    var noteWidth = width - noteIndent;
                    var noteHeight = g.MeasureString(note.Text, fonts.NoteFace(note.FieldStyle), (int)noteWidth).Height + fonts.NotePadding;
                    if (!Fits(noteHeight)) NewPage();
                    Add(new TextItem(y, noteHeight, note.Text, TextKind.Note, margin + noteIndent, noteWidth)
                    { FieldStyle = note.FieldStyle, Formula = note.Formula });
                    break;
                case SheetResult result:
                    if (!Fits(fonts.ResultHeight + fonts.ResultSpacing)) NewPage();
                    if (!fonts.SignalReport) y += fonts.ResultSpacing;
                    Add(new TextItem(y, fonts.ResultHeight, result.Text, TextKind.Result,
                        fonts.SignalReport ? titleLeft : margin, fonts.SignalReport ? fonts.TableWidth : width) { Formula = result.Formula });
                    break;
                case SheetFields fields:
                    var fieldsHeight = FirstHeight(fields, g, fonts, columnX);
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
                        if (start < table.RowCount)
                        {
                            NewPage();
                            if ((table.ContinuationTitle ?? tableTitle) is { } title)
                                Add(new TextItem(y, 22, title + " (계속)", TextKind.Section, tablePositions[0],
                                    tablePositions[^1] - tablePositions[0]));
                        }
                    }
                    if (!fonts.SignalReport) y += fonts.CompactSections ? 4 : 8;
                    break;
            }
        }
        return pages;
    }

    private static float FirstHeight(SheetBlock block, Graphics g, SheetFonts fonts, float[] columnX) => block switch
    {
        SheetTable table => RowHeights(table, g, fonts, columnX).Take(Enumerable.Range(table.HeaderRows + 1,
            table.RowCount - table.HeaderRows).FirstOrDefault(table.CanBreakBefore, table.RowCount)).Sum(),
        SheetFields fields => fonts.FieldRowHeight * (fields.SingleColumn ? fields.Items.Count : (fields.Items.Count + 1) / 2) + fonts.FieldBlockSpacing,
        SheetNote note => g.MeasureString(note.Text, fonts.NoteFace(note.FieldStyle), (int)(fonts.PageWidth - 2 * fonts.SideMargin - NoteIndent(note, fonts))).Height
            + fonts.NotePadding,
        SheetResult => fonts.ResultHeight + fonts.ResultSpacing,
        _ => 20,
    };

    private static float NoteIndent(SheetNote note, SheetFonts fonts)
    {
        if (!fonts.FieldWorksheet || note.FieldStyle is not { } style) return 0;
        // The landscape report grid starts formula runs 18 points inside the reference 42.52-point margin.
        if (style == FieldSheetStyle.Equation && fonts.ReferencePrint) return Math.Max(0, 60.52f - fonts.SideMargin);
        // A worksheet indentation level reserves three spaces, using roughly one quarter em each.
        return FacilityFieldPdfStyle.For(style).Indent * fonts.Small.SizeInPoints * .75f;
    }

    // Rows before which a page may break: no merged cell runs across the boundary.
    private static HashSet<int> BreakRows(SheetTable table)
    {
        return Enumerable.Range(table.HeaderRows + 1, Math.Max(0, table.RowCount - table.HeaderRows))
            .Where(table.CanBreakBefore).ToHashSet();
    }

    private static bool KeepTogether(SheetCell cell, SheetFonts fonts) =>
        fonts.GroupNumbers ? cell.IsNumber : cell.FitText || cell.IsNumber ||
            (cell.Text.Length > 0 && cell.Text.All(character => character is '\n' or >= '!' and <= '~'));

    private static string CellText(SheetPlacedCell placed, SheetTable table, SheetFonts fonts)
    {
        var cell = placed.Cell;
        if (cell.BlankInExcel) return "";
        if (fonts.FieldWorksheet) return FacilityFieldSheetStyles.PrintText(cell);
        if (fonts.SignalReport && fonts.ReferencePrint && cell.IsNumber)
            return FacilityFieldSheetStyles.PrintText(cell, XlsxSheetWriter.SignalWorksheetStyle(placed, table.HeaderRows));
        return cell.DisplayText(fonts.GroupNumbers || fonts.HasWorksheet && !cell.Header && XlsxSheetWriter.WorksheetGroupsInteger(cell));
    }

    private static float[] RowHeights(SheetTable table, Graphics g, SheetFonts fonts, float[] columnX)
    {
        var heights = Enumerable.Repeat(fonts.TableRowHeight, table.RowCount).ToArray();
        foreach (var cell in table.Placed.OrderBy(cell => cell.RowSpan))
        {
            var text = CellText(cell, table, fonts);
            if (text.Length == 0) continue;
            var cellWidth = CellWidth(cell, columnX) - 4;
            var font = CellFont(cell, table, fonts, CellStyle(cell, table, fonts));
            var measured = (KeepTogether(cell.Cell, fonts) ? g.MeasureString(text, font).Height
                : g.MeasureString(text, font, (int)Math.Max(8, cellWidth)).Height) + fonts.TableVerticalPadding;
            if (fonts.SignalReport)
                measured = Math.Max(measured, fonts.TableRowHeight + 13.5f * text.Count(character => character == '\n') * fonts.Scale);
            var available = 0f;
            for (var row = cell.Row; row < cell.Row + cell.RowSpan; row++) available += heights[row];
            if (measured > available) heights[cell.Row + cell.RowSpan - 1] += measured - available;
        }
        return heights;
    }

    private static float CellWidth(SheetPlacedCell cell, float[] columnX)
    {
        var last = Math.Min(columnX.Length - 1, cell.Column + cell.ColumnSpan);
        return columnX[last] - columnX[Math.Min(cell.Column, columnX.Length - 1)];
    }

    private static FacilityFieldPdfStyle? CellStyle(SheetPlacedCell cell, SheetTable table, SheetFonts fonts)
    {
        if (fonts.FieldWorksheet) return FacilityFieldPdfStyle.For(cell.Cell.FieldStyle);
        if (fonts.SignalReport && fonts.ReferencePrint)
            return FacilityFieldPdfStyle.For(XlsxSheetWriter.SignalWorksheetStyle(cell, table.HeaderRows));
        return null;
    }

    private static Font CellFont(SheetPlacedCell cell, SheetTable table, SheetFonts fonts, FacilityFieldPdfStyle? style)
    {
        if (fonts.FieldWorksheet && cell.Cell.FieldStyle == FieldSheetStyle.Equation)
            return fonts.NoteFace(FieldSheetStyle.Equation);
        var bold = style?.Bold ?? (cell.Row < table.HeaderRows || cell.Cell.Header);
        return bold ? fonts.Bold : fonts.Body;
    }

    internal enum TextKind { Title, Subtitle, Band, Section, Item, Note, Result }

    internal sealed record TextItem(float Y, float Height, string Text, TextKind Kind, float X, float Width) : Item(Y, Height)
    {
        internal FieldSheetStyle? FieldStyle { get; init; }
        internal SheetFormula? Formula { get; init; }

        internal override void Draw(SheetCanvas canvas, SheetFonts fonts)
        {
            var box = new RectangleF(X, Y, Width, Height);
            var fieldInk = FieldStyle is { } styleId ? FacilityFieldPdfStyle.For(styleId).Text : (Color?)null;
            switch (Kind)
            {
                case TextKind.Title:
                    canvas.Text(Text, fonts.Title, fonts.FieldWorksheet ? FacilityFieldPdfStyle.For(FieldSheetStyle.Title).Text : Ink, box, fit: true);
                    break;
                case TextKind.Subtitle:
                    canvas.Text(Text, fonts.Small, fonts.FieldWorksheet ? FacilityFieldPdfStyle.For(FieldSheetStyle.Subtitle).Text : Muted, box, fit: true);
                    break;
                case TextKind.Band:
                    canvas.Rectangle(new RectangleF(X, fonts.SignalReport ? Y : Y + 2, Width, fonts.SignalReport ? Height : Height - 4),
                        fonts.SignalReport || fonts.ReferencePrint ? Color.FromArgb(120, 130, 140) : BandFill);
                    canvas.FormattedText(Text, Formula, fonts.Band, Color.White, new RectangleF(X + 6, Y, Width - 12, Height), fit: true);
                    break;
                case TextKind.Section: canvas.FormattedText(Text, Formula, fonts.Section, Ink, box); break;
                case TextKind.Item: canvas.FormattedText(Text, Formula, fonts.Body, fieldInk ?? Ink, new RectangleF(X + 4, Y, Width - 4, Height)); break;
                case TextKind.Note: canvas.FormattedText(Text, Formula, fonts.NoteFace(FieldStyle), fieldInk ?? Muted, box, vertical: StringAlignment.Near); break;
                case TextKind.Result:
                    if (fonts.FieldWorksheet)
                    {
                        var style = FacilityFieldPdfStyle.For(FieldSheetStyle.Result);
                        style.Draw(canvas, box);
                        canvas.FormattedText(Text, Formula, fonts.Result, style.Text, RectangleF.Inflate(box, -8, -3),
                            StringAlignment.Center, fit: true);
                        break;
                    }
                    canvas.Rectangle(box, fonts.SignalReport ? Color.FromArgb(234, 242, 251) : HeaderFill, Line, .6f);
                    canvas.Text(Text, fonts.Result, Accent, RectangleF.Inflate(box, -8, -3), StringAlignment.Center, fit: true);
                    break;
            }
        }
    }

    internal sealed record FieldsItem(float Y, float Height, SheetFields Fields, float X, float Width) : Item(Y, Height)
    {
        internal override void Draw(SheetCanvas canvas, SheetFonts fonts)
        {
            var columns = Fields.SingleColumn ? 1 : 2;
            for (var i = 0; i < Fields.Items.Count; i++)
            {
                var x = X + (i % columns) * Width / columns;
                var rowHeight = fonts.FieldRowHeight;
                var y = Y + (i / columns) * rowHeight;
                var labelWidth = fonts.SignalReport ? 58 * fonts.Scale : 80;
                canvas.Text(Fields.Items[i].Label, fonts.Bold, Ink, new(x, y, labelWidth, rowHeight), fit: true);
                canvas.Text(Fields.Items[i].Value, fonts.Body, Ink,
                    new(x + labelWidth, y, Width / columns - labelWidth - 4, rowHeight), fit: true);
            }
        }
    }

    internal sealed record TableItem(float Y, float Height, SheetTable Table, int Start, int End, float[] Heights, float[] ColumnX)
        : Item(Y, Height)
    {
        internal override void Draw(SheetCanvas canvas, SheetFonts fonts)
        {
            // Row tops for the header rows followed by rows Start..End-1.
            var tops = new Dictionary<int, float>();
            var y = Y;
            for (var r = 0; r < Table.HeaderRows; r++) { tops[r] = y; y += Heights[r]; }
            for (var r = Start; r < End; r++) { tops[r] = y; y += Heights[r]; }
            var header = fonts.SignalReport || fonts.ReferencePrint ? Color.FromArgb(232, 241, 250) : HeaderFill;
            foreach (var cell in Table.Placed)
            {
                if (!tops.TryGetValue(cell.Row, out var top)) continue;
                var height = Enumerable.Range(cell.Row, cell.RowSpan).Where(tops.ContainsKey).Sum(r => Heights[r]);
                var x = ColumnX[Math.Min(cell.Column, ColumnX.Length - 1)];
                var box = new RectangleF(x, top, CellWidth(cell, ColumnX), height);
                var isHeader = cell.Row < Table.HeaderRows || cell.Cell.Header;
                var style = CellStyle(cell, Table, fonts);
                if (style is not null) style.Draw(canvas, box);
                else
                    canvas.Rectangle(box, isHeader ? header : cell.Column == 0 && !fonts.SignalReport && !fonts.ReferencePrint ? LabelFill : null, Line);
                var text = CellText(cell, Table, fonts);
                if (text.Length > 0)
                    canvas.FormattedText(text, cell.Cell.Value as SheetFormula, CellFont(cell, Table, fonts, style),
                        style?.Text ?? Ink, RectangleF.Inflate(box, -2, -1),
                        style?.Align(cell.Cell) ?? StringAlignment.Center, style?.Vertical ?? StringAlignment.Center,
                        fit: KeepTogether(cell.Cell, fonts));
            }
        }
    }
}
