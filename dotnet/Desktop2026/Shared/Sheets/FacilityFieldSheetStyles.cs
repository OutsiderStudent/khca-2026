namespace Khcm.Desktop;

// Semantic styles for compact, form-style analyses, shared by all sections of the form.
internal static class FacilityFieldSheetStyles
{
    internal static readonly string Xml = Build();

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
        ];
        return $"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
            <numFmts count="2"><numFmt numFmtId="164" formatCode=""/><numFmt numFmtId="165" formatCode="0.000"/></numFmts>
            <fonts count="{fonts.Length}">{string.Concat(fonts)}</fonts>
            <fills count="4"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FF78828C"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFEAF2FB"/></patternFill></fill></fills>
            <borders count="2">{Border("FF000000", false)}{Border("FFC6D9EF", true, "FF000000")}</borders>
            <cellStyleXfs count="1">{formats[0]}</cellStyleXfs>
            <cellXfs count="{formats.Length}">{string.Concat(formats)}</cellXfs>
            <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
            </styleSheet>
            """;
    }

    private static string Font(string family, double points, string color, bool bold = false) =>
        FormattableString.Invariant($"""<font>{(bold ? "<b/>" : "")}<sz val="{points}"/><color rgb="{color}"/><name val="{family}"/><family val="2"/><vertAlign val="baseline"/></font>""");

    private static string Format(int font, string horizontal, string vertical, int fill = 0, int border = 0, int number = 164) =>
        $"""<xf numFmtId="{number}" fontId="{font}" fillId="{fill}" borderId="{border}" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="{horizontal}" vertical="{vertical}" wrapText="0" shrinkToFit="0" justifyLastLine="0"/></xf>""";

    private static string Border(string color, bool thin, string? rightColor = null)
    {
        var style = thin ? " style=\"thin\"" : "";
        var edges = string.Concat(new[] { "left", "right", "top", "bottom" }
            .Select(name => $"""<{name}{style}><color rgb="{(name == "right" ? rightColor ?? color : color)}"/></{name}>"""));
        return $"""<border>{edges}<diagonal><color rgb="FF000000"/></diagonal></border>""";
    }
}
