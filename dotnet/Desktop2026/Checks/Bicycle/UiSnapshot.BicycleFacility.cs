using System.Reflection;
using System.Text;
using System.IO.Compression;
using System.Xml.Linq;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void VerifyBicycleCrossingReport(StringBuilder log)
    {
        var signal = new BicycleSignal(40, 100, Pedestrian: true, Crossing: 30, Width: 0, Bikes: 150);
        var input = new BicycleInput { Mode = BicycleMode.Signal, Width = 2.4, Bikes = 120, Pmd = 50, Signals = [signal] };
        var local = BicycleAnalysis.Calculate(input).Signals!.Single();
        var localSheet = BicycleSignalSheet.Build(input, local);
        RequireReport(localSheet, "150 대/h", "0 대/h", "150 대/h", "18.5/3.6 × 150 + 22/3.6 × 0");

        var defaultInput = input with { Signals = [signal with { Bikes = 0, Pmd = 0 }] };
        var defaults = BicycleAnalysis.Calculate(defaultInput).Signals!.Single();
        RequireReport(BicycleSignalSheet.Build(defaultInput, defaults), "120 대/h", "50 대/h", "170 대/h", "18.5/3.6 × 120 + 22/3.6 × 50");
        log.AppendLine("PASS bicycle/signal-5 · 횡단속도 대입과 입력 폭·교통량의 실제 적용값");

        static void RequireReport(AnalysisSheet sheet, string bicycles, string pmds, string total, string terms)
        {
            var rows = sheet.Worksheet?.Rows ?? throw new FacilityReviewFailure("자전거 신호교차로 분석지 표가 없습니다.");
            var fields = rows.SelectMany(row => row).Select(cell => cell.Text).ToArray();
            var printed = sheet.ForPrint().Blocks.OfType<SheetNote>().Select(note => note.Text);
            var traffic = Array.IndexOf(fields, "일반 자전거 교통량");
            if (!fields.Contains("2.40 m") || traffic < 0 || traffic + 5 >= fields.Length ||
                fields[traffic + 1] != bicycles || fields[traffic + 3] != pmds || fields[traffic + 5] != total ||
                !fields.Any(line => line.Contains(terms, StringComparison.Ordinal)) || !printed.Any(line => line.Contains(terms, StringComparison.Ordinal)))
                throw new FacilityReviewFailure("자전거 횡단속도에 사용한 도로 폭·교통량과 분석지 대입값이 다릅니다.");
        }
    }

    private static void CheckBicycleHiddenInputs(Form window, string folder, StringBuilder log)
    {
        var method = typeof(BicycleWindow).GetMethod("ReadInput", BindingFlags.Instance | BindingFlags.NonPublic)!;
        BicycleInput Read(bool all) => (BicycleInput)method.Invoke(window, [all])!;
        var mode = Member<ComboBox>(window, "mode");
        var traffic = Member<DataGridView>(window, "traffic");
        var original = traffic.Rows[0].Cells[3].Value;
        var path = Path.Combine(folder, "bicycle-hidden-input-test.khca26");
        try
        {
            traffic.Rows[0].Cells[3].Value = 123;
            var urban = Read(true);
            mode.SelectedIndex = 0;
            BicycleFiles.Write(path, Read(true));
            var reopened = BicycleFiles.Read(path);
            if (reopened.Mode != BicycleMode.Basic || reopened.Forward[0].Volume != 123 ||
                !reopened.Segments.SequenceEqual(urban.Segments) ||
                !reopened.Signals.SequenceEqual(urban.Signals) || Read(false).Signals.Count != 0)
                throw new InvalidOperationException("자전거 분석 유형 변경 후 숨긴 입력의 자체 파일 왕복 불일치");
            log.AppendLine("자전거 · 유형 전환 후 숨긴 신호·부분 구간의 자체 파일 왕복 확인");
        }
        finally
        {
            mode.SelectedIndex = 2;
            traffic.Rows[0].Cells[3].Value = original;
            File.Delete(path);
        }
    }
}
