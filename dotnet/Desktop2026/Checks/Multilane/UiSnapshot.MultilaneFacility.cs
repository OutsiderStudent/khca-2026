using System.Reflection;
using System.Text;
using System.IO.Compression;
using System.Xml.Linq;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void VerifyMultilaneFormulaRuns(AnalysisSheet sheet, string workbookPath, string mode, StringBuilder log)
    {
        var (coordinate, marker, script, prefix) = mode == "type-i-operation"
            ? ("A15", "HV", SheetScript.Subscript, "fHV = 1 /")
            : ("A27", "3", SheetScript.Superscript, "S = Sf /");
        using var archive = ZipFile.OpenRead(workbookPath);
        using var worksheet = archive.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var xml = XDocument.Load(worksheet);
        var ns = xml.Root!.Name.Namespace;
        var formulaCell = xml.Descendants(ns + "c").SingleOrDefault(cell => (string?)cell.Attribute("r") == coordinate);
        var align = script == SheetScript.Subscript ? "subscript" : "superscript";
        var workbookHasScript = formulaCell?.Descendants(ns + "r").Any(run =>
            (string?)run.Element(ns + "rPr")?.Element(ns + "vertAlign")?.Attribute("val") == align &&
            (string?)run.Element(ns + "t") == marker) == true;
        var printable = sheet.ForPrint();
        var printHasScript = printable.Blocks.OfType<SheetNote>().Any(note =>
            note.Formula is { } formula && note.Text.StartsWith(prefix, StringComparison.Ordinal) &&
            formula.Runs.Any(run => run.Script == script && run.Text == marker));
        using var fonts = new SheetFonts(printable);
        var canvas = new FieldPdfStyleCheck();
        foreach (var item in SheetPages.Layout(printable, fonts).SelectMany(page => page.Items))
            item.Draw(canvas, fonts);
        if (!workbookHasScript || !printHasScript || !canvas.ScriptRuns.Contains(marker))
            throw new FacilityReviewFailure($"다차로도로 {mode} 산식의 첨자가 분석지에서 누락됐습니다.");
        log.AppendLine($"PASS multilane/{mode} · Excel과 PDF 인쇄 정의의 첨자");
    }
}
