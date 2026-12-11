using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class BicycleSignalSheet
{
    internal static AnalysisSheet Build(BicycleInput input, BicycleSignalResult result)
    {
        var signal = result.AdjustedInput ?? input.Signals[0];
        var name = string.IsNullOrWhiteSpace(input.Name) ? input.SegmentName : input.Name;
        const string title = "자전거도로 신호교차로 운영 분석";
        var subtitle = $"2026 도로용량편람 · {name}";
        var cycle = signal.Cycle.GetValueOrDefault();
        var greenRatio = result.EffectiveGreen / cycle;
        var ratio = result.Demand / result.Capacity;
        var capacity = Measure(result.Capacity, 0, ResultMeasure.Supply);
        var delay = Measure(result.Delay, 1, ResultMeasure.LowerExclusive);
        var summary = $"제어지체 {delay} 초/대 · 서비스수준 (LOS) {result.Los}";
        List<IReadOnlyList<SheetCell>> rows = [[new SheetCell(title) { FieldStyle = FieldSheetStyle.Title }],
            [new SheetCell(subtitle) { FieldStyle = FieldSheetStyle.Subtitle }]];
        var print = new List<SheetBlock>();
        var section = new List<IReadOnlyList<SheetCell>>();
        var number = 0;
        void Add(params SheetCell[] cells)
        {
            rows.Add(cells);
            section.Add(cells);
        }
        void Heading(string text, bool numbered = true)
        {
            if (section.Count > 0)
            {
                print.Add(new SheetTable(section.Select(row => row is [{ FitText: true } note]
                    ? (IReadOnlyList<SheetCell>)[note with { ColumnSpan = 6 }] : row).ToArray(), 0));
                section.Clear();
            }
            rows.Add([]);
            var label = numbered ? $"{++number}. {text}" : text;
            rows.Add([new SheetCell(label, ColumnSpan: 6, Header: true) { FieldStyle = FieldSheetStyle.Band }]);
            print.Add(new SheetHeading(label, 1));
        }
        void Fields(string left, SheetCell value, string right, SheetCell other) =>
            Add(Label(left), Data(value), Label(right) with { ColumnSpan = 2 }, Data(other) with { ColumnSpan = 2 });
        static SheetCell Label(string text) => new(text) { FieldStyle = FieldSheetStyle.Label };
        static SheetCell Data(SheetCell value) => value with { FieldStyle = value.IsNumber ? FieldSheetStyle.Ratio : FieldSheetStyle.Value };
        void Single(string label, SheetCell value) => Add(Label(label), Data(value) with { ColumnSpan = 5 });
        void Equation(string text, FieldSheetStyle style = FieldSheetStyle.Equation) =>
            Add(new SheetCell(text) { FitText = true, FieldStyle = style });

        Heading("일반사항");
        Fields("분석 구간", name, "분석일시", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        Fields("분석 유형", "신호교차로", "분석 시간대", Choice(input.TimePeriod, "오전 첨두", "오후 첨두", "비첨두", "주말"));
        Fields("자전거도로 형태", Choice(input.BikeType, "자전거 전용도로", "자전거 전용차로", "자전거·보행자 겸용도로 (분리형)"),
            "설치 유형", Choice(input.InstallType, "독립 설치형", "차도 설치형", "보도 설치형"));

        Heading("분석 조건");
        Fields("자전거도로 폭", $"{Value(signal.Width ?? input.Width)} m", "신호 방식", signal.Pedestrian ? "횡단보도 보행자신호" : "차량 직진신호");
        Fields(signal.Pedestrian ? "횡단보도 보행녹색 ĝ" : "차량 직진 유효녹색 g", $"{Value(signal.Green, "0.##")} 초",
            "주기 C", $"{Value(cycle, "0.##")} 초");
        if (signal.Pedestrian) Single("자전거횡단도 길이", $"{Value(signal.Crossing, "0.0")} m");
        Fields("일반 자전거 교통량", $"{Value(signal.Bikes ?? input.Bikes, "0")} 대/h",
            "전동 PMD 교통량", $"{Value(signal.Pmd ?? input.Pmd, "0")} 대/h");
        Single("자전거등의 교통량", $"{Value(result.Demand, "0")} 대/h");

        if (signal.Pedestrian)
        {
            Heading("유효녹색시간 계산");
            Equation("식 14-24 · 통행 수단별 교통량으로 횡단 속도를 가중 평균합니다.");
            Equation($"횡단거리 {Value(signal.Crossing, "0.0")} m · 관측 보행녹색 {Value(signal.Green, "0.0")} 초");
            Equation($"g = 관측 녹색 − 출발 지연 − 횡단시간 = {Value(result.EffectiveGreen, "0.0")} 초");
            Equation("출발 지연과 횡단시간을 반영합니다.", FieldSheetStyle.Note);
        }

        Heading("신호교차로 용량 산정");
        Equation($"식 14-25 · 3,000 × {Value(result.SaturationFactor)} × {Value(greenRatio, "0.000")} = {capacity} 대/h");
        Fields("폭 보정계수 fw", new SheetCell(result.SaturationFactor, Format: "0.00"), "용량 cbike", $"{capacity} 대/h");

        Heading("제어지체(균일지체) 산정");
        Equation("식 14-26 · d = 0.5 × C × (1 − g/C)² ÷ (1 − (g/C) × min(Q/cbike, 1))");
        Equation($"주기 {Value(cycle, "0.##")} 초 · 녹색비 {Value(greenRatio, "0.000")} · 포화도 {Value(ratio, "0.000")}");
        Equation($"제어지체 = {delay} 초/대");
        Fields("g/C", new SheetCell(greenRatio, Format: "0.000"), "포화도 Q/cbike", new SheetCell(Math.Round(ratio, 3, MidpointRounding.AwayFromZero), Format: "0.000"));

        Heading("서비스수준 판정");
        Equation($"표 14-23 · 제어지체 {delay} 초/대에 해당하는 서비스수준은 {result.Los}입니다.", FieldSheetStyle.Note);
        Heading("안내", numbered: false);
        Equation($"유효녹색 {Value(result.EffectiveGreen, "0.0")} 초 · 용량 {capacity} 대/h", FieldSheetStyle.Note);
        Heading("결과", numbered: false);
        rows.Add([new SheetCell(summary, ColumnSpan: 6, Header: true) { FieldStyle = FieldSheetStyle.Result }]);
        print.Add(new SheetResult(summary));

        return new(title, subtitle, print)
        {
            GroupNumbers = true, KhcsExcelPrint = true, CompactPdfTables = true, FitNotes = true,
            Worksheet = new SheetTable(rows, 0), FieldWorksheet = true, ColumnWidths = [12.710625, .. Enumerable.Repeat(7.710625, 5)],
        };

        static string Choice(int selected, params string[] names) => selected >= 0 && selected < names.Length ? names[selected] : "-";
    }
}
