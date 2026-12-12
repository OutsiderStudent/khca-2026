using System.Buffers.Binary;
using System.Drawing;
using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Khcm.Desktop;

internal sealed class SheetPdfDocument(float pageWidth, float pageHeight, float minimumSize = 0, ReportPdfTypeface? typeface = null)
{
    internal static bool ValidateGlyphsForChecks { get; set; }

    private readonly PdfFont regular = typeface is null ? new("KHCASquare-Regular") : new("MalgunGothic", typeface.Regular);
    private readonly PdfFont bold = typeface is null ? new("KHCASquare-Bold") : new("MalgunGothic-Bold", typeface.Bold);
    private readonly PdfFont? fallbackRegular = typeface is null ? null : new("KHCASquare-Regular");
    private readonly PdfFont? fallbackBold = typeface is null ? null : new("KHCASquare-Bold");
    private readonly PdfFont? equation = typeface?.Equation is { } data ? new("Consolas", data) : null;
    private readonly List<StringBuilder> pages = [];

    internal SheetCanvas AddPage()
    {
        var content = new StringBuilder();
        pages.Add(content);
        return new PageCanvas(content, regular, bold, fallbackRegular, fallbackBold, equation, pageHeight, minimumSize);
    }

    internal void Write(string path, string title)
    {
        using var file = File.Create(path);
        var offsets = new List<long> { 0 };
        void Text(string text) => file.Write(Encoding.ASCII.GetBytes(text));
        void Begin()
        {
            offsets.Add(file.Position);
            Text($"{offsets.Count - 1} 0 obj\n");
        }
        void Object(string value)
        {
            Begin();
            Text(value + "\nendobj\n");
        }
        void Stream(byte[] raw, string entries = "")
        {
            using var compressed = new MemoryStream();
            using (var encoder = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
                encoder.Write(raw);
            Begin();
            Text($"<< /Length {compressed.Length} /Filter /FlateDecode {entries} >>\nstream\n");
            compressed.WriteTo(file);
            Text("\nendstream\nendobj\n");
        }

        Text("%PDF-1.4\n");
        file.Write([0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A]);
        Object("<< /Type /Catalog /Pages 2 0 R >>");
        var faces = new List<(string Key, PdfFont Font)> { ("R", regular), ("B", bold) };
        if (fallbackRegular is { Used: true }) faces.Add(("RF", fallbackRegular));
        if (fallbackBold is { Used: true }) faces.Add(("BF", fallbackBold));
        if (equation is { Used: true }) faces.Add(("E", equation));
        const int firstFont = 4, fontObjects = 6;
        var firstPage = firstFont + fontObjects * faces.Count;
        Object($"<< /Type /Pages /Count {pages.Count} /Kids [{string.Join(' ', Enumerable.Range(0, pages.Count).Select(i => $"{firstPage + 2 * i} 0 R"))}] >>");
        Object($"<< /Title <FEFF{Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(title))}> >>");
        var resources = string.Join(' ', faces.Select((face, i) => $"/{face.Key} {firstFont + i * fontObjects} 0 R"));
        for (var i = 0; i < faces.Count; i++) WriteFont(faces[i].Font, firstFont + i * fontObjects);
        foreach (var page in pages)
        {
            var id = offsets.Count;
            Object($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {N(pageWidth)} {N(pageHeight)}] " +
                $"/Resources << /Font << {resources} >> >> /Contents {id + 1} 0 R >>");
            Stream(Encoding.ASCII.GetBytes(page.ToString()));
        }
        var xref = file.Position;
        Text($"xref\n0 {offsets.Count}\n0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1)) Text($"{offset:D10} 00000 n \n");
        Text($"trailer\n<< /Size {offsets.Count} /Root 1 0 R /Info 3 0 R >>\nstartxref\n{xref}\n%%EOF\n");

        void WriteFont(PdfFont font, int id)
        {
            Object($"<< /Type /Font /Subtype /Type0 /BaseFont /{font.Name} /Encoding /Identity-H " +
                $"/DescendantFonts [{id + 1} 0 R] /ToUnicode {id + 5} 0 R >>");
            var widths = font.Widths.Length > 0 ? $" /W [1 [{font.Widths}]]" : "";
            Object($"<< /Type /Font /Subtype /CIDFontType2 /BaseFont /{font.Name} /CIDSystemInfo " +
                $"<< /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /FontDescriptor {id + 2} 0 R " +
                $"/CIDToGIDMap {id + 4} 0 R{widths} >>");
            Object($"<< /Type /FontDescriptor /FontName /{font.Name} /Flags 4 /FontBBox [{font.Bounds}] " +
                $"/ItalicAngle 0 /Ascent {font.Ascent} /Descent {font.Descent} /CapHeight {font.Ascent} /StemV 80 /FontFile2 {id + 3} 0 R >>");
            Stream(font.Data, $"/Length1 {font.Data.Length}");
            Stream(font.GlyphMap());
            Stream(Encoding.ASCII.GetBytes(font.UnicodeMap()));
        }
    }

    private static string N(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    private static string Rgb(Color color) => $"{N(color.R / 255f)} {N(color.G / 255f)} {N(color.B / 255f)}";

    private sealed class PageCanvas(StringBuilder content, PdfFont regular, PdfFont bold, PdfFont? fallbackRegular,
        PdfFont? fallbackBold, PdfFont? equation, float pageHeight, float minimumSize) : SheetCanvas
    {
        internal override void Rectangle(RectangleF box, Color? fill, Color? line, float stroke)
        {
            var rect = $"{N(box.X)} {N(pageHeight - box.Bottom)} {N(box.Width)} {N(box.Height)} re";
            if (fill is { } color) content.AppendLine($"{Rgb(color)} rg {rect} f");
            if (line is { } outline) content.AppendLine($"{Rgb(outline)} RG {N(stroke)} w {rect} S");
        }

        internal override void Text(string text, Font font, Color ink, RectangleF box,
            StringAlignment horizontal, StringAlignment vertical, bool fit, bool scriptSize)
        {
            if (text.Length == 0 || box.Width <= 0) return;
            var face = font.Bold ? bold : regular;
            var fallback = font.Bold ? fallbackBold : fallbackRegular;
            var key = font.Bold ? "B" : "R";
            var formulaFace = font.Name == ReportPdfTypeface.EquationFamilyName ? equation : null;
            var startingFace = formulaFace ?? face;
            PdfFont Select(Rune rune)
            {
                if (formulaFace?.CanDraw(rune) == true) return formulaFace;
                return fallback is not null && !face.CanDraw(rune) ? fallback : face;
            }
            float Advance(Rune rune) => Select(rune).Advance(rune);
            float Measure(string line) => fallback is null && formulaFace is null
                ? face.Measure(line) : line.EnumerateRunes().Sum(Advance);
            var floor = scriptSize ? font.SizeInPoints : minimumSize;
            var size = Math.Max(floor, font.SizeInPoints);
            var lines = text.Replace("\r", "").Split('\n');
            if (fit)
            {
                var widest = lines.Max(Measure) * size;
                if (widest > box.Width) size = Math.Max(floor, size * box.Width / widest);
            }
            else
                lines = lines.SelectMany(line => Wrap(line, box.Width / size, Advance, Measure)).ToArray();

            var lineHeight = size * 1.18f;
            if (lineHeight * lines.Length > box.Height && box.Height > 0)
            {
                lineHeight = box.Height / lines.Length;
                size = Math.Max(floor, lineHeight / 1.18f);
            }
            var remainingHeight = box.Height - lineHeight * lines.Length;
            var top = box.Y + (vertical switch
            {
                StringAlignment.Center => remainingHeight / 2,
                StringAlignment.Far => remainingHeight,
                _ => 0,
            });
            foreach (var line in lines)
            {
                var naturalWidth = Measure(line) * size;
                // At the minimum font size, fit a long unbroken value horizontally instead of
                // letting it cross the cell boundary or reducing the height of the letters.
                var widthScale = naturalWidth > box.Width ? box.Width / naturalWidth : 1;
                var remaining = box.Width - naturalWidth * widthScale;
                var x = box.X + (horizontal == StringAlignment.Center ? remaining / 2 : horizontal == StringAlignment.Far ? remaining : 0);
                var baseline = pageHeight - top - size * .91f;
                if (fallback is null && formulaFace is null)
                {
                    WriteRun(key, face, line, x, baseline, widthScale);
                }
                else
                {
                    var run = new StringBuilder();
                    var active = startingFace;
                    foreach (var rune in line.EnumerateRunes())
                    {
                        var next = Select(rune);
                        if (next != active)
                        {
                            Flush();
                            active = next;
                        }
                        run.Append(rune.ToString());
                    }
                    Flush();

                    void Flush()
                    {
                        if (run.Length == 0) return;
                        var text = run.ToString();
                        var resource = active == face ? key : active == formulaFace ? "E" : key + "F";
                        WriteRun(resource, active, text, x, baseline, widthScale);
                        x += active.Measure(text) * size * widthScale;
                        run.Clear();
                    }
                }
                top += lineHeight;
            }

            void WriteRun(string resource, PdfFont active, string run, float x, float baseline, float widthScale) =>
                content.AppendLine($"BT /{resource} {N(size)} Tf {Rgb(ink)} rg {N(widthScale)} 0 0 1 {N(x)} {N(baseline)} Tm {active.ShowText(run)} ET");
        }

        protected override float TextWidth(string text, Font font)
        {
            var face = font.Bold ? bold : regular;
            var fallback = font.Bold ? fallbackBold : fallbackRegular;
            var formulaFace = font.Name == ReportPdfTypeface.EquationFamilyName ? equation : null;
            float Advance(Rune rune) => formulaFace?.CanDraw(rune) == true ? formulaFace.Advance(rune)
                : (fallback is not null && !face.CanDraw(rune) ? fallback : face).Advance(rune);
            return text.EnumerateRunes().Sum(Advance) * font.SizeInPoints;
        }

        private static IEnumerable<string> Wrap(string line, float width, Func<Rune, float> advanceOf, Func<string, float> measure)
        {
            while (line.Length > 1 && measure(line) > width)
            {
                var length = 0;
                var lastSpace = 0;
                var used = 0f;
                foreach (var rune in line.EnumerateRunes())
                {
                    var advance = advanceOf(rune);
                    if (length > 0 && used + advance > width) break;
                    used += advance;
                    length += rune.Utf16SequenceLength;
                    if (rune.Value == ' ') lastSpace = length;
                }
                var end = lastSpace > 0 ? lastSpace : length;
                yield return line[..end].TrimEnd();
                line = line[end..].TrimStart();
            }
            yield return line;
        }
    }

    // The bundled OFL TrueType faces have a Unicode BMP format-4 cmap. PDF CIDs
    // identify Unicode characters independently of glyph IDs, including fallback glyphs.
    private sealed class PdfFont
    {
        private readonly Dictionary<Rune, ushort> cids = [];
        private readonly List<(Rune Unicode, ushort Glyph, int Width)> chars = [];
        private readonly int cmap, hmtx, units, metrics;

        internal PdfFont(string name) : this(name, ReadBundledFace(name)) { }

        private static byte[] ReadBundledFace(string name)
        {
            using var source = typeof(SheetPdfDocument).Assembly.GetManifestResourceStream(name + ".ttf")
                ?? throw new InvalidOperationException($"Missing PDF font {name}.");
            using var buffer = new MemoryStream();
            source.CopyTo(buffer);
            return buffer.ToArray();
        }

        internal PdfFont(string name, byte[] data)
        {
            Name = name;
            Data = data;
            var head = Table("head");
            var hhea = Table("hhea");
            units = U16(head + 18);
            metrics = U16(hhea + 34);
            hmtx = Table("hmtx");
            var maps = Table("cmap");
            cmap = Enumerable.Range(0, U16(maps + 2)).Select(i => maps + (int)U32(maps + 8 + i * 8))
                .First(offset => U16(offset) == 4);
            Bounds = string.Join(' ', Enumerable.Range(0, 4).Select(i => Scale(I16(head + 36 + 2 * i))));
            Ascent = Scale(I16(hhea + 4));
            Descent = Scale(I16(hhea + 6));
        }

        internal string Name { get; }
        internal byte[] Data { get; }
        internal string Bounds { get; }
        internal int Ascent { get; }
        internal int Descent { get; }
        internal bool Used => chars.Count != 0;
        internal bool CanDraw(Rune rune) => Rune.IsWhiteSpace(rune) || Glyph(rune) != 0;
        internal string Widths => string.Join(' ', chars.Select(c => c.Width));

        internal string ShowText(string line)
        {
            // The bundled faces omit some whitespace glyphs. Keep their Unicode and
            // advance in the PDF, but don't paint the font's missing-character box.
            var commands = new StringBuilder();
            var run = new StringBuilder();
            var invisible = false;
            foreach (var rune in line.EnumerateRunes())
            {
                var hide = Rune.IsWhiteSpace(rune) && Glyph(rune) == 0;
                if (hide != invisible)
                {
                    Flush();
                    commands.Append(hide ? "3 Tr " : "0 Tr ");
                    invisible = hide;
                }
                run.Append(Encode(rune));
            }
            Flush();
            if (invisible) commands.Append("0 Tr");
            return commands.ToString();

            void Flush()
            {
                if (run.Length == 0) return;
                commands.Append('<').Append(run).Append("> Tj ");
                run.Clear();
            }
        }

        private string Encode(Rune rune)
        {
            if (!cids.TryGetValue(rune, out var cid))
            {
                var glyph = Glyph(rune);
                if (ValidateGlyphsForChecks && glyph == 0 && !Rune.IsWhiteSpace(rune))
                    throw new InvalidDataException($"PDF 글꼴 {Name}에 U+{rune.Value:X4} 글리프가 없습니다.");
                chars.Add((rune, glyph, Width(rune, glyph)));
                cid = checked((ushort)chars.Count);
                cids.Add(rune, cid);
            }
            return cid.ToString("X4", CultureInfo.InvariantCulture);
        }

        internal float Measure(string line) => line.EnumerateRunes().Sum(Advance);
        internal float Advance(Rune rune) => Width(rune, Glyph(rune)) / 1000f;
        private int Width(Rune rune, ushort glyph) => glyph == 0 && Rune.IsWhiteSpace(rune) ? 250
            : Scale(U16(hmtx + 4 * Math.Min(glyph, metrics - 1)));
        private int Scale(int value) => (int)Math.Round(value * 1000d / units);

        internal byte[] GlyphMap()
        {
            var map = new byte[(chars.Count + 1) * 2];
            for (var i = 0; i < chars.Count; i++) BinaryPrimitives.WriteUInt16BigEndian(map.AsSpan((i + 1) * 2), chars[i].Glyph);
            return map;
        }

        internal string UnicodeMap()
        {
            var map = new StringBuilder("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n" +
                "/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n" +
                "/CMapName /KHCAUnicode def\n/CMapType 2 def\n1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
            for (var start = 0; start < chars.Count; start += 100)
            {
                var end = Math.Min(start + 100, chars.Count);
                map.AppendLine($"{end - start} beginbfchar");
                for (var i = start; i < end; i++)
                    map.AppendLine($"<{i + 1:X4}> <{Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(chars[i].Unicode.ToString()))}>");
                map.AppendLine("endbfchar");
            }
            return map.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n").ToString();
        }

        private ushort Glyph(Rune rune) => FaceGlyph(rune) is var glyph && glyph != 0 ? glyph : rune.Value switch
        {
            // Semantically preserve Unicode in the ToUnicode map, with a same-face substitute for painting.
            0x2212 => FaceGlyph(new Rune('–')),
            0x2248 => FaceGlyph(new Rune('~')),
            _ => (ushort)0,
        };

        private ushort FaceGlyph(Rune rune)
        {
            var code = rune.Value;
            var segments = U16(cmap + 6) / 2;
            var end = cmap + 14;
            var lo = 0;
            var hi = segments;
            while (lo < hi)
            {
                var mid = (lo + hi) / 2;
                if (U16(end + 2 * mid) < code) lo = mid + 1;
                else hi = mid;
            }
            if (lo == segments) return 0;
            var start = end + 2 * segments + 2;
            var first = U16(start + lo * 2);
            if (code < first) return 0;
            var delta = I16(start + 2 * (segments + lo));
            var range = start + 4 * segments + lo * 2;
            var shift = U16(range);
            if (shift == 0) return unchecked((ushort)(code + delta));
            var glyph = U16(range + shift + (code - first) * 2);
            return glyph == 0 ? (ushort)0 : unchecked((ushort)(glyph + delta));
        }

        private int Table(string name)
        {
            for (var i = 0; i < U16(4); i++)
            {
                var record = 12 + i * 16;
                if (Encoding.ASCII.GetString(Data, record, 4) == name) return (int)U32(record + 8);
            }
            throw new InvalidDataException($"Missing TrueType table {name}.");
        }

        private ushort U16(int offset) => BinaryPrimitives.ReadUInt16BigEndian(Data.AsSpan(offset));
        private short I16(int offset) => BinaryPrimitives.ReadInt16BigEndian(Data.AsSpan(offset));
        private uint U32(int offset) => BinaryPrimitives.ReadUInt32BigEndian(Data.AsSpan(offset));
    }
}
