using System.Reflection;
using System.Text;
using System.IO.Compression;
using System.Xml.Linq;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void VerifyTransitStopSupplement(Control active, AnalysisSheet sheet, string workbook, string pdf)
    {
        var expected = sheet.StopResultsSupplement?.Worksheet?.Rows.Skip(5).ToArray()
            ?? throw new FacilityReviewFailure("정류장별 분석지의 표가 없습니다.");
        var grid = DesktopTheme.Descendants(active).OfType<DataGridView>()
            .Single(candidate => candidate.Columns.Count == TransitFieldSheet.StopHeaders.Length &&
                candidate.Columns[1].HeaderText == "정류장명");
        var displayed = grid.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).ToArray();
        if (expected.Length != displayed.Length || expected.Length == 0 ||
            !expected.Zip(displayed).All(pair => pair.First.Select(cell => cell.DisplayText(grouped: true))
                .SequenceEqual(pair.Second.Cells.Cast<DataGridViewCell>().Select(cell => Convert.ToString(cell.Value,
                    System.Globalization.CultureInfo.CurrentCulture) ?? ""))))
            throw new FacilityReviewFailure("정류장별 분석지의 값이 화면과 다릅니다.");
        using var archive = System.IO.Compression.ZipFile.OpenRead(AnalysisSheetExport.SupplementPath(workbook));
        using var xml = archive.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var sheetXml = System.Xml.Linq.XDocument.Load(xml);
        if (sheetXml.Descendants().Count(element => element.Name.LocalName == "row") != expected.Length + 5 ||
            !File.Exists(AnalysisSheetExport.SupplementPath(pdf)))
            throw new FacilityReviewFailure("정류장별 Excel 또는 PDF 출력이 불완전합니다.");
    }
}
