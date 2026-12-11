using System.Globalization;
using System.Xml.Linq;

namespace Khcm.Desktop;

// The workbook already defines the field styles. Use those settings when painting its rows.
internal sealed record FacilityFieldPdfStyle(
    Color Text, bool Bold, Color? Fill, StringAlignment? Horizontal, StringAlignment Vertical, int Indent,
    Color? Left, Color? Top, Color? Right, Color? Bottom)
{
    private static readonly Lazy<FacilityFieldPdfStyle[]> All = new(ReadStyles);

    internal static FacilityFieldPdfStyle For(FieldSheetStyle style) => All.Value[(int)style];

    internal StringAlignment Align(SheetCell cell) => Horizontal ??
        (cell.IsNumber ? StringAlignment.Far : StringAlignment.Near);

    internal void Draw(SheetCanvas canvas, RectangleF box)
    {
        const float edge = .5f;
        if (Fill is not null) canvas.Rectangle(box, Fill);
        if (Left is not null) canvas.Rectangle(new(box.Left, box.Top, edge, box.Height), Left);
        if (Right is not null) canvas.Rectangle(new(box.Right - edge, box.Top, edge, box.Height), Right);
        if (Top is not null) canvas.Rectangle(new(box.Left, box.Top, box.Width, edge), Top);
        if (Bottom is not null) canvas.Rectangle(new(box.Left, box.Bottom - edge, box.Width, edge), Bottom);
    }

    private static FacilityFieldPdfStyle[] ReadStyles()
    {
        var root = XDocument.Parse(FacilityFieldSheetStyles.Xml).Root!;
        var ns = root.Name.Namespace;
        var fonts = root.Element(ns + "fonts")!.Elements(ns + "font").ToArray();
        var fills = root.Element(ns + "fills")!.Elements(ns + "fill").ToArray();
        var borders = root.Element(ns + "borders")!.Elements(ns + "border").ToArray();
        return root.Element(ns + "cellXfs")!.Elements(ns + "xf").Select(style =>
        {
            var font = fonts[(int)style.Attribute("fontId")!];
            var fill = fills[(int)style.Attribute("fillId")!].Element(ns + "patternFill");
            var border = borders[(int)style.Attribute("borderId")!];
            var alignment = style.Element(ns + "alignment");
            Color? Edge(string name) => border.Element(ns + name) is { } side && side.Attribute("style") is not null
                ? ReadColor(side.Element(ns + "color")) : null;
            return new FacilityFieldPdfStyle(ReadColor(font.Element(ns + "color")) ?? Color.Black,
                font.Element(ns + "b") is not null, ReadColor(fill?.Element(ns + "fgColor")),
                (string?)alignment?.Attribute("horizontal") switch
                {
                    "left" => StringAlignment.Near,
                    "center" => StringAlignment.Center,
                    "right" => StringAlignment.Far,
                    _ => null,
                },
                (string?)alignment?.Attribute("vertical") switch
                {
                    "top" => StringAlignment.Near,
                    "center" => StringAlignment.Center,
                    _ => StringAlignment.Far,
                },
                (int?)alignment?.Attribute("indent") ?? 0, Edge("left"), Edge("top"), Edge("right"), Edge("bottom"));
        }).ToArray();
    }

    private static Color? ReadColor(XElement? color) =>
        uint.TryParse((string?)color?.Attribute("rgb"), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var argb)
            ? Color.FromArgb(unchecked((int)argb)) : null;
}
