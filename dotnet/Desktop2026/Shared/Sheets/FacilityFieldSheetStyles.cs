using System.Globalization;
using System.Xml.Linq;

namespace Khcm.Desktop;

// Semantic styles for compact, form-style analyses, shared by all sections of the form.
internal static class FacilityFieldSheetStyles
{
    internal static readonly string Xml = Build();
    private static readonly string?[] NumberFormats = ReadNumberFormats();

    internal static string PrintText(SheetCell cell, FieldSheetStyle? style = null)
    {
        if (!cell.IsNumber || NumberFormats[(int)(style ?? cell.FieldStyle)] is not { } format)
            return cell.Text;
        return Convert.ToDouble(cell.Value, CultureInfo.InvariantCulture).ToString(format, CultureInfo.InvariantCulture);
    }

    private static string?[] ReadNumberFormats()
    {
        var root = XElement.Parse(Xml);
        var ns = root.Name.Namespace;
        var formats = new Dictionary<int, string> { [1] = "0", [2] = "0.00", [3] = "#,##0" };
        foreach (var item in root.Element(ns + "numFmts")!.Elements(ns + "numFmt"))
        {
            var code = (string)item.Attribute("formatCode")!;
            if (code.Length > 0) formats.Add((int)item.Attribute("numFmtId")!, code);
        }
        return root.Element(ns + "cellXfs")!.Elements(ns + "xf")
            .Select(item => formats.GetValueOrDefault((int)item.Attribute("numFmtId")!)).ToArray();
    }

    private static string Build()
    {
        const string sans = "맑은 고딕";
        string[] fonts =
        [
            Font("Calibri", 11, "FF000000"),
            Font(sans, 10.5, "FF1F3864", bold: true),
            Font(sans, 8.5, "FF7C8A9C"),
            Font(sans, 9.5, "FFFFFFFF", bold: true),
            Font(sans, 9, "FF344254", bold: true),
            Font(sans, 9, "FF282D37"),
            Font("Consolas", 9.5, "FF33404F"),
            Font(sans, 9, "FF000000"),
            Font(sans, 9, "FF1F3864", bold: true),
            Font(sans, 9, "FF282D37", bold: true),
        ];
        string[] formats =
        [
            """<xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>""",
            Format(1, "general", "bottom"), Format(2, "general", "bottom"),
            Format(3, "general", "center", fill: 2),
            Format(4, "left", "bottom"), Format(5, "left", "bottom"),
            Format(6, "general", "bottom"), Format(5, "general", "bottom"),
            Format(1, "center", "center", fill: 3, border: 1),
            Format(5, "left", "bottom", number: 165),
            Format(7, "general", "bottom"),
            Format(8, "center", "center", fill: 4, border: 2, wrap: true),
            Format(4, "center", "center", border: 2, wrap: true),
            Format(5, "right", "center", border: 2, number: 1, wrap: true),
            Format(5, "right", "center", border: 2, number: 166, wrap: true),
            Format(5, "right", "center", border: 2, number: 2, wrap: true),
            Format(5, "right", "center", border: 2, number: 165, wrap: true),
            Format(5, "right", "center", border: 2, number: 167, wrap: true),
            Format(4, "left", "center", border: 2, wrap: true),
            Format(5, "right", "center", border: 2, wrap: true),
            Format(5, "right", "center", border: 2, number: 3, wrap: true),
            Format(9, "general", "bottom"),
            Format(5, "left", "bottom", number: 166),
            Format(5, "left", "bottom", number: 2),
            Format(5, "left", "center", border: 2, wrap: true),
            Format(5, "center", "center", border: 2, wrap: true),
            Format(5, "center", "center", border: 2, number: 1, wrap: true),
            Format(5, "center", "center", border: 2, number: 166, wrap: true),
            Format(5, "center", "center", border: 2, number: 3, wrap: true),
            Format(5, "center", "center", border: 2, number: 2, wrap: true),
            Format(5, "center", "center", border: 2, number: 165, wrap: true),
            Format(8, "center", "center", fill: 4, border: 3, wrap: true),
            Format(5, "center", "center", border: 3, number: 1, wrap: true),
            Format(5, "center", "center", border: 3, number: 3, wrap: true),
            Format(9, "center", "center", border: 2, wrap: true),
            Format(9, "center", "center", border: 2, number: 1, wrap: true),
            Format(9, "center", "center", border: 2, number: 3, wrap: true),
            Format(9, "center", "center", border: 2, number: 2, wrap: true),
            Format(9, "center", "center", border: 2, number: 165, wrap: true),
            Format(9, "center", "center", border: 3, number: 1, wrap: true),
            Format(9, "center", "center", border: 3, number: 3, wrap: true),
            Format(4, "center", "center", border: 3, wrap: true),
            Format(5, "center", "center", border: 3, number: 165, wrap: true),
            Format(5, "left", "bottom", indent: 2),
            Format(5, "left", "bottom", number: 1),
            Format(5, "left", "bottom", number: 3),
            Format(4, "right", "center", border: 3, wrap: true),
            Format(9, "right", "center", border: 2, wrap: true),
            Format(9, "right", "center", border: 2, number: 1, wrap: true),
            Format(9, "right", "center", border: 2, number: 3, wrap: true),
            Format(9, "right", "center", border: 2, number: 166, wrap: true),
            Format(9, "right", "center", border: 2, number: 2, wrap: true),
            Format(5, "center", "center", border: 4, wrap: true),
            Format(4, "center", "center", border: 2, wrap: true),
            Format(5, "right", "center", border: 3, wrap: true),
            Format(9, "right", "center", border: 3, wrap: true),
            Format(4, "left", "center", border: 4, wrap: true),
            Format(4, "left", "center", border: 5, wrap: true),
            Format(4, "left", "center", border: 3, wrap: true),
            Format(5, "right", "center", border: 3, number: 1, wrap: true),
            Format(5, "right", "center", border: 3, number: 3, wrap: true),
            Format(5, "right", "center", border: 3, number: 166, wrap: true),
            Format(5, "left", "center", border: 3, wrap: true),
            Format(9, "center", "center", border: 3, number: 2, wrap: true),
            Format(9, "center", "center", border: 2, number: 166, wrap: true),
            Format(9, "center", "center", border: 3, number: 168, wrap: true),
            Format(8, "center", "center", fill: 4, border: 2, number: 1, wrap: true),
            Format(5, "center", "center", border: 2, number: 169, wrap: true),
            Format(5, "center", "center", border: 2, number: 170, wrap: true),
            Format(5, "center", "center", border: 2, number: 171, wrap: true),
            Format(7, "general", "bottom"),
            Format(5, "center", "center", border: 3, wrap: true),
            Format(9, "general", "bottom"),
            Format(5, "center", "center", border: 4, wrap: true),
            Format(5, "center", "center", border: 3, number: 166, wrap: true),
            Format(5, "center", "center", border: 3, number: 169, wrap: true),
            Format(5, "center", "center", border: 3, number: 2, wrap: true),
            Format(5, "center", "center", border: 3, number: 165, wrap: true),
            Format(5, "center", "center", border: 4, number: 166, wrap: true),
            Format(5, "center", "center", border: 4, number: 169, wrap: true),
            Format(5, "right", "center", border: 2, number: 169, wrap: true),
            Format(9, "right", "center", border: 2, number: 169, wrap: true),
            Format(5, "right", "center", border: 3, number: 2, wrap: true),
            Format(5, "center", "center", border: 3, number: 1, wrap: true),
            Format(5, "left", "bottom", number: 170),
            Format(5, "center", "center", border: 3, wrap: true),
            Format(9, "center", "center", border: 3, wrap: true),
            Format(9, "left", "center", border: 3, wrap: true),
        ];
        return $"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
            <numFmts count="8"><numFmt numFmtId="164" formatCode=""/><numFmt numFmtId="165" formatCode="0.000"/><numFmt numFmtId="166" formatCode="0.0"/><numFmt numFmtId="167" formatCode="0.###"/><numFmt numFmtId="168" formatCode="0.0000E+0"/><numFmt numFmtId="169" formatCode="#,##0.0"/><numFmt numFmtId="170" formatCode="0.0000"/><numFmt numFmtId="171" formatCode="0.00000"/></numFmts>
            <fonts count="{fonts.Length}">{string.Concat(fonts)}</fonts>
            <fills count="5"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FF78828C"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFEAF2FB"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFE8F1FA"/></patternFill></fill></fills>
            <borders count="6">{Border("FF000000", false)}{Border("FFC6D9EF", true, "FF000000")}{Border("FFCED8E5", true)}{Border("FFCED8E5", true, "FF000000")}{Border("FFCED8E5", true, bottomColor: "FF000000")}{Border("FFCED8E5", true, "FF000000", "FF000000")}</borders>
            <cellStyleXfs count="1">{formats[0]}</cellStyleXfs>
            <cellXfs count="{formats.Length}">{string.Concat(formats)}</cellXfs>
            <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
            </styleSheet>
            """;
    }

    private static string Font(string family, double points, string color, bool bold = false) =>
        FormattableString.Invariant($"""<font>{(bold ? "<b/>" : "")}<sz val="{points}"/><color rgb="{color}"/><name val="{family}"/><family val="2"/><vertAlign val="baseline"/></font>""");

    private static string Format(int font, string horizontal, string vertical, int fill = 0, int border = 0, int number = 164, bool wrap = false, int indent = 0) =>
        $"""<xf numFmtId="{number}" fontId="{font}" fillId="{fill}" borderId="{border}" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="{horizontal}" vertical="{vertical}" indent="{indent}" wrapText="{(wrap ? 1 : 0)}" shrinkToFit="0" justifyLastLine="0"/></xf>""";

    private static string Border(string color, bool thin, string? rightColor = null, string? bottomColor = null)
    {
        var style = thin ? " style=\"thin\"" : "";
        var edges = string.Concat(new[] { "left", "right", "top", "bottom" }
            .Select(name => $"""<{name}{style}><color rgb="{(name switch { "right" => rightColor ?? color, "bottom" => bottomColor ?? color, _ => color })}"/></{name}>"""));
        return $"""<border>{edges}<diagonal><color rgb="FF000000"/></diagonal></border>""";
    }
}
