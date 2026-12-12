using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class PedestrianFieldSheet
{
    internal static AnalysisSheet Build(PedestrianInput input, PedestrianResult result, DateTime? analyzedAt = null)
    {
        var waiting = input.Facility == PedestrianFacility.WaitingArea;
        var walkway = input.Facility == PedestrianFacility.Walkway;
        var design = input.Mode == PedestrianMode.Design;
        var code = (int)input.Facility;
        var title = $"{(waiting ? "대기공간" : walkway ? "보행자도로" : "계단")} 서비스수준 분석표";
        const string subtitle = "2026 도로용량편람 제13장";
        var width = walkway ? "보도폭" : "계단폭";
        var obstacle = walkway ? "방해폭원" : "계단 손잡이 폭";
        var obstruction = walkway && input.Obstacles is { } obstacles ? obstacles.Sum(item => item.Width) : input.Obstruction;
        var flow = Measure(result.Flow, 1, ResultMeasure.LowerInclusive);
        var space = OtherFacilityReports.WaitingSpace(result.SpacePerPerson);
        var area = Value(design ? result.RequiredArea : result.Area, "0.0");
        var los = $"LOS {result.Los}";
        var peopleUnit = design && input.Direct ? "인/분" : $"인/{input.PeakMinutes}분";
        var totalPeople = Value(input.People, "0.##");
        var perMinute = Value(input.Direct ? input.People : input.People / input.PeakMinutes, "0.##");
        var peakVolume = $"첨두 {input.PeakMinutes}분 보행교통량 V_{{{input.PeakMinutes}}}";
        var widthRule = walkway ? "식 13-3" : "식 13-5";
        var flowRule = walkway ? "식 13-4" : "식 13-6";
        var designRule = walkway ? "식 13-9" : "식 13-10";
        var criteria = $"표 13-{code}";
        var compactCriteria = criteria.Replace(" ", "");
        var designExample = walkway ? 4 : 5;
        List<IReadOnlyList<SheetCell>> grid = [[Cell(title, FieldSheetStyle.Title)], [Cell(subtitle, FieldSheetStyle.Subtitle)]];
        var blocks = new List<SheetBlock>();
        var measures = new List<IReadOnlyList<SheetCell>> { new[] { Header("항  목", 2), Header("값"), Header("단위") } };
        var steps = new List<IReadOnlyList<SheetCell>> { new[] { Header("단계"), Header("항목"), Header("값"), Header("근거") } };

        Heading("1. 일반사항");
        var date = analyzedAt ?? DateTime.Now;
        var metadata = new (string, string)[] { ("분 석 자", ""), ("분석지점", input.Name),
            ("분석일자", date.ToString("yyyy-MM-dd")), ("분석시간", date.ToString("HH:mm")) };
        for (var row = 0; row < metadata.Length; row += 2)
            grid.Add(metadata.Skip(row).Take(2).SelectMany(field => new[]
            {
                Cell(field.Item1, FieldSheetStyle.Label), Cell(field.Item2, FieldSheetStyle.Value),
            }).ToArray());
        blocks.Add(new SheetFields(metadata));

        Heading($"2. {(design ? "계획 및 설계 분석" : "운영상태 분석")}   〈표 13B-{code}〉");
        if (waiting)
        {
            MeasureRow(design ? "목표 서비스수준" : "대기공간 면적", design ? los : Numeric(result.Area, "0.0"), design ? "" : "㎡");
            if (!design) MeasureRow($"첨두 {input.PeakMinutes}분 대기자 수", "—", "인");
            MeasureRow(design ? "계획 목표연도의 대기자 수" : "최대 대기자 수", Numeric(input.People, "0"), "인");
            MeasureRow(design ? "서비스 점유공간" : "점유공간",
                Numeric(result.SpacePerPerson, "0.00")
                    .AsResult(ResultMeasure.HigherInclusive), "㎡/인");
            MeasureRow(design ? "대기공간 면적" : "서비스수준", design ? Numeric(result.RequiredArea, "0.0") : los, design ? "㎡" : "");
        }
        else if (design)
        {
            MeasureRow("목표 서비스수준", los, "");
            MeasureRow("보행교통량 추정", Numeric(input.People, "0"), peopleUnit);
            MeasureRow("계획 목표연도의 보행교통량", Numeric(input.Direct ? input.People : input.People / input.PeakMinutes, "0"), "인/분");
            MeasureRow("서비스 보행교통류율", Numeric(result.ServiceFlow, "0").AsResult(ResultMeasure.Supply), "인/분/m");
            MeasureRow($"유효{width}", Numeric(result.EffectiveWidth, "0.00"), "m");
            MeasureRow($"유효{width} (소수1 올림)", Numeric(result.RoundedEffectiveWidth, "0.0"), "m");
            MeasureRow(obstacle, Numeric(obstruction, "0.##"), "m");
            MeasureRow(walkway ? "실제보도폭 (최소)" : "실제계단폭", Numeric(result.RequiredWidth, "0.0"), "m");
        }
        else
        {
            MeasureRow($"실제{width}", input.Direct ? "—" : Numeric(input.Width, "0.0"), "m");
            MeasureRow(obstacle, input.Direct ? "—" : Numeric(obstruction, "0.##"), "m");
            MeasureRow($"유효{width}", Numeric(result.EffectiveWidth, "0.0"), "m");
            MeasureRow($"첨두 {input.PeakMinutes}분 보행교통량", Numeric(input.People, "0"), peopleUnit);
            MeasureRow("보행교통류율", Numeric(result.Flow, "0.0").AsResult(ResultMeasure.LowerInclusive), "인/분/m");
            MeasureRow("서비스수준", los, "");
        }
        Table(measures);

        var obstacleReference = walkway && !input.Direct ? " · 〈표 13-6〉 · 〈표 13-7〉" : "";
        Heading(design ? $"3. 적용 근거   〈{(waiting ? "식 13-11" : designRule)}〉 · 〈{criteria}〉"
            : waiting ? $"3. 적용 근거   〈식 13-7〉 · 〈식 13-8〉 · 〈{criteria}〉"
            : $"3. 적용 근거   〈{widthRule}〉 · 〈{flowRule}〉 · 〈{criteria}〉{obstacleReference}");
        if (waiting)
        {
            if (design)
                Step("①", "1인당 점유공간 SM_{i}", $"{space} ㎡/인", $"표13-{code} (목표 {los})");
            else
                Step("①", "대기공간 면적 A", $"{area} ㎡", input.Direct ? "관측 면적" : "식13-7 (가로 × 세로)");
            Step("②", design ? "계획 목표연도의 대기자 수 N" : "최대 대기자 수 N", $"{totalPeople} 인",
                design ? "입력" : $"입력(첨두 {input.PeakMinutes}분 관측 최대)", span: 2);
            Step("", design ? "대기공간 면적 A" : "점유공간 M", design ? $"{area} ㎡" : $"{space} ㎡/인",
                design ? "식13-11 (N × M)" : "식13-8");
            if (!design) Step("보조", "보행밀도 D_{P}", $"{Value(result.Density)} 인/㎡", "M 의 역수 (표13-3 기준 ≤4.2)");
            Step("③", design ? "설계 결론" : "서비스수준", design ? $"면적 {area} ㎡ 이상" : los,
                design ? $"목표 {los} 유지" : "표13-3 (점유공간 기준)");
        }
        else if (design)
        {
            Step("①", input.Direct ? "추정 분당 보행교통량" : $"추정 첨두 {input.PeakMinutes}분 보행교통량",
                $"{totalPeople} {peopleUnit}", "입력", span: 2);
            Step("", "계획 목표연도의 보행교통량 V", $"{perMinute} 인/분",
                input.Direct ? "분당 보행량 입력" : input.PeakMinutes == 15 ? "V₁₅ / 15" : $"V{input.PeakMinutes} / {input.PeakMinutes}");
            Step("②", "서비스 보행교통류율 SV_{i}", $"{Measure(result.ServiceFlow, 0, ResultMeasure.Supply)} 인/분/m", $"{compactCriteria} (목표 {los})");
            Step("③", $"유효{width} W_{{E}}", $"{Value(result.EffectiveWidth)} m", designRule.Replace(" ", ""), span: 2);
            Step("", $"유효{width}(소수1 올림)", $"{Value(result.RoundedEffectiveWidth, "0.0")} m", $"편람 4절 예제{designExample} 적용 규칙");
            Step("④", walkway ? "총 방해폭원 W_{O}" : $"{obstacle} W_{{O}}", $"{Value(obstruction)} m", walkway ? "표13-6·13-7" : "입력(양측 합)", span: 2);
            Step("", walkway ? "실제보도폭(최소)" : "실제계단폭", $"{Value(result.RequiredWidth, "0.0")} m",
                walkway ? "W_{E} + W_{O} (편람 3.4.1)" : "W_{E} + 손잡이 폭 (편람 3.4.2)");
        }
        else if (input.Direct)
        {
            Step("①", $"유효{width} W_{{E}}", $"{Value(result.EffectiveWidth, "0.0")} m", $"입력 ({widthRule.Replace(" ", "")} 생략)");
            Step("②", peakVolume, $"{totalPeople} {peopleUnit}", "입력");
            Step("③", "보행교통류율 V_{P}", $"{flow} 인/분/m", flowRule.Replace(" ", ""));
            Step("④", "서비스수준", los, compactCriteria);
        }
        else
        {
            Step("①", $"총 {obstacle} W_{{O}}", $"{Value(obstruction)} m", walkway ? "표13-6·13-7" : "양측 손잡이 폭의 합");
            Step("②", $"실제{width} W_{{T}}", $"{Value(input.Width, "0.0")} m", "입력", span: 2);
            Step("", $"유효{width} W_{{E}}", $"{Value(result.EffectiveWidth, "0.0")} m", widthRule.Replace(" ", ""));
            Step("③", peakVolume, $"{totalPeople} {peopleUnit}", "입력", span: 2);
            Step("", "보행교통류율 V_{P}", $"{flow} 인/분/m", flowRule.Replace(" ", ""));
            if (walkway)
                Step("보조", "점유공간 M / 보행밀도 D_{P}",
                    result.StandardSpace is { } boundary
                        ? $"{boundary} ㎡/인 · {result.StandardDensity} 인/㎡"
                        : $"{Value(result.SpacePerPerson)} ㎡/인 · {Value(result.Density)} 인/㎡",
                    result.StandardSpace is not null ? $"{compactCriteria} ({los} 기준값)" : "관측 보행속도 적용");
            Step("④", "서비스수준", los, compactCriteria);
        }
        Table(steps);

        if (design || !waiting)
        {
            Heading("주의", startsPdfPage: !waiting && (design || walkway && result.StandardSpace is not null));
            if (design)
            {
                if (walkway && obstruction == 0)
                    Line("※ 보행지장시설이 선택되지 않아 방해폭원 ΣWₒ = 0.00 m 로 처리했습니다. 편람 3.4.1 은 유효보도폭 산정 후 방해폭원을 더해 실제보도폭을 결정하도록 규정합니다.");
                Line(waiting
                    ? "대기자 수 (인)와 1인당 점유공간 (㎡/인)을 곱해 필요 면적을 산정합니다 (식 13-11)."
                    : "※ 편람 예제4·5 의 분석표는 「계획 목표연도의 보행교통량」 칸에 첨두 15분 보행교통량(인/15분)을, " +
                        "「서비스 보행교통류율」 칸에 계획 목표연도의 보행교통량(인/분)을 기입해 한 행씩 밀려 있습니다. " +
                        "본 분석표는 <표 13-8> 입력자료의 항목 정의에 따라 바로잡아 표기했습니다.");
            }
            else if (input.Direct)
                Line(walkway
                    ? $"유효{width} {Value(result.EffectiveWidth, "0.0")} m를 직접 적용했습니다. {widthRule}의 점유폭 차감은 생략합니다."
                    : $"※ 실제계단폭·손잡이 폭이 주어지지 않아 유효계단폭 {Value(result.EffectiveWidth, "0.0")} m 를 직접 적용했습니다(식13-5 생략). 편람 예제2 와 같은 조건 형태입니다.");
            else if (result.StandardSpace is not null)
                Line($"※ 보행속도 S 가 입력되지 않아 보행밀도·점유공간은 {criteria.Replace(" ", "")} 의 {los} 기준값으로 표시했습니다(실측값 아님).");
            else
                Line("유효폭은 실제 시설 폭에서 통행에 쓰이지 않는 폭을 제외합니다.");
        }
        Heading("결과");
        var summary = design ? waiting ? $"대기공간 면적 {area} ㎡"
            : $"{(walkway ? "실제보도폭 (최소)" : "실제계단폭")} {Value(result.RequiredWidth, "0.0")} m"
            : waiting ? $"점유공간 {space} ㎡/인" : $"보행교통류율 {flow} 인/분/m";
        summary += $"   ·   서비스수준 (LOS) {result.Los}";
        grid.Add([Cell(summary, FieldSheetStyle.Result, 4) with { Header = true }]);
        blocks.Add(new SheetResult(summary));
        return new(title, subtitle, blocks)
        {
            Worksheet = new SheetTable(grid, 0), FieldWorksheet = true,
            ColumnWidths = (waiting, walkway, design) switch
            {
                (true, _, true) => [12.710625, 24.710625, 19.710625, 21.710625],
                (true, _, false) => [12.710625, 18.710625, 12.710625, 24.710625],
                (false, true, false) => [12.710625, 24.710625, 24.710625, 23.710625],
                (false, false, false) => [12.710625, 24.710625, 15.710625, 20.710625],
                _ => [12.710625, 24.710625, 15.710625, 24.710625],
            },
            KhcsExcelPrint = true, CompactPdfTables = true, GroupNumbers = true, FitNotes = true,
        };

        void Heading(string label, bool startsPdfPage = false)
        {
            grid.Add([]);
            grid.Add([Cell(label, FieldSheetStyle.Band, 4) with { Header = true }]);
            blocks.Add(new SheetHeading(label, 0) { StartsPdfPage = startsPdfPage });
        }
        void MeasureRow(string label, SheetCell value, string unit) =>
            measures.Add([Cell(label, FieldSheetStyle.TableMeasureLabel, 2), Data(value), Cell(unit, FieldSheetStyle.TableStatus)]);
        void Step(string step, string label, string value, string basis, int span = 1)
        {
            SheetCell[] cells = [Cell(label, FieldSheetStyle.TableRowTitle), Cell(value, FieldSheetStyle.TableMissing), Cell(basis, FieldSheetStyle.TableRowTitle)];
            steps.Add(step.Length > 0 ? [Cell(step, span > 1 ? FieldSheetStyle.TableMergedStep : FieldSheetStyle.TableStatus) with { RowSpan = span }, .. cells] : cells);
        }
        void Line(string text)
        {
            grid.Add([Cell(text, FieldSheetStyle.Note)]);
            blocks.Add(new SheetNote(text));
        }
        void Table(List<IReadOnlyList<SheetCell>> rows)
        {
            grid.AddRange(rows);
            blocks.Add(new SheetTable(rows, 1));
        }
    }

    private static SheetCell Cell(string text, FieldSheetStyle style, int span = 1) =>
        new(SheetFormula.WithScripts(text), ColumnSpan: span) { FieldStyle = style };
    private static SheetCell Header(string text, int span = 1) =>
        Cell(text, span > 1 ? FieldSheetStyle.TableMergedHeader : FieldSheetStyle.TableHeader, span) with { Header = true };
    private static SheetCell Data(SheetCell value) =>
        value.FieldStyle == FieldSheetStyle.Default ? value with { FieldStyle = FieldSheetStyle.TableMeasureText } : value;
    private static SheetCell Numeric(double? number, string format) => new(number, Format: format)
    {
        FieldStyle = format switch
        {
            "0.0" => FieldSheetStyle.TableMeasureDecimal,
            "0.00" or "0.##" => FieldSheetStyle.TableMeasureHundredths,
            _ => number >= 1000 ? FieldSheetStyle.TableMeasureGroupedInteger : FieldSheetStyle.TableMeasureInteger,
        },
    };
}
