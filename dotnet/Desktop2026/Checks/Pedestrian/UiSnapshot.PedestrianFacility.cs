using System.Reflection;
using System.Text;
using System.IO.Compression;
using System.Xml.Linq;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void VerifyPedestrianResultDisplay(PedestrianWindow window, string mode, string variant, StringBuilder log)
    {
        var (item, sheetLabel, value, format, unit, grade) = mode switch
        {
            "waiting-operation" => ("점유공간", "점유공간", 0.26, "F2", "㎡/인", "E"),
            "walkway-operation" => ("유효폭", "유효보도폭", 3.6, "F1", "m", "C"),
            _ => ("유효폭", "유효계단폭", 3.0, "F1", "m", "C"),
        };
        var expected = value.ToString(format, System.Globalization.CultureInfo.CurrentCulture);
        var rows = Member<DataGridView>(window, "results").Rows.Cast<DataGridViewRow>();
        var valueCell = rows.Single(row => Equals(row.Cells[0].Value, item)).Cells[1];
        var (input, result) = Member<(PedestrianInput Input, PedestrianResult Result)?>(window, "analyzed")!.Value;
        var step = OtherFacilityReports.Pedestrian(input, result).Explain().Steps.Single(step => step.Quantity == item);
        var sheet = ((IAnalysisSheetSource)window).BuildAnalysisSheet();
        var workbookCell = sheet.Worksheet!.Rows.Single(row => row.Count >= 2 && row[0].Text == sheetLabel)[1];
        if (result.Los != grade || !Equals(valueCell.Value, expected) || step.Result != $"{expected} {unit}" ||
            workbookCell.Text != value.ToString(format, System.Globalization.CultureInfo.InvariantCulture))
            throw new FacilityReviewFailure($"{mode}/{variant} · {item}은 결과 표·계산 설명·분석지에서 {expected} {unit}로 표시해야 합니다.");
        log.AppendLine($"{mode}/{variant} · 결과 표·계산 설명·분석지 {item} {expected} {unit} · LOS {grade}");
    }

    private static void VerifyPedestrianQuantityEntry(Form active, StringBuilder log)
    {
        var editor = Member<(Label Caption, TextBox Box)>(active, "people").Box;
        var next = Member<ComboBox>(active, "peak");
        var original = editor.Text;
        if (!editor.Focus()) throw new FacilityReviewFailure("보행량 입력칸에 포커스를 줄 수 없습니다.");
        editor.Text = "2187";
        if (!next.Focus() || editor.Text != 2187.ToString("N0", System.Globalization.CultureInfo.CurrentCulture))
            throw new FacilityReviewFailure("보행량 입력을 마친 뒤 천 단위 구분이 표시되지 않습니다.");
        editor.Text = original;
        Member<DocumentEdits>(active, "edits").Reset();
        log.AppendLine("PASS pedestrian · 보행량 입력에서 포커스를 옮길 때 천 단위 표시");
    }
}
