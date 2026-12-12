using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class WeavingFieldSheet
{
    internal const string DemandCapacityRatio = "Vp,p/c";

    internal static string PrintWarning(string warning) =>
        warning.Replace("Vp/c", DemandCapacityRatio, StringComparison.Ordinal);

    internal static AnalysisSheet Build(WeavingResult result, DateTime? analyzedAt = null)
    {
        var input = result.Input;
        var trial = result.Selected;
        var ramp = input.IsRampRamp;
        var design = result.DesignRange;
        var title = design is not null ? "엇갈림 구간 계획 및 설계 분석" : $"엇갈림 구간({(ramp ? "연결로-연결로" : "본선-연결로")})의 운영 상태 분석";
        const string subtitle = "2026 도로용량편람 제4장";
        const string densityUnit = "승용차/km/차로";
        List<IReadOnlyList<SheetCell>> grid = [[Cell(title, FieldSheetStyle.Title)], [Cell(subtitle, FieldSheetStyle.Subtitle)]];
        var blocks = new List<SheetBlock>();
        var fields = new List<IReadOnlyList<SheetCell>>();

        Heading("1. 일반사항");
        Fields("조사지점", input.Name, "조사일시", (analyzedAt ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture));

        Heading("2. 도로조건");
        if (ramp)
        {
            Fields("연결로 1 차로수", $"{input.RampOneLanes} 차로", "경사도", Percent(input.Grade));
            Fields("연결로 2 차로수", $"{input.RampTwoLanes} 차로", "경사구간 길이", Km(input.GradeLength));
            Single("엇갈림 구간 길이", Metres((double)input.Length));
        }
        else
        {
            Fields("본선 상류부 차로수", $"{input.MainUp} 차로", "설계속도", $"{input.DesignSpeed} km/시");
            Fields("본선 하류부 차로수", $"{input.MainDown} 차로", "경사도", Percent(input.Grade));
            Fields("합류 연결로 차로수", $"{input.RampUp} 차로", "경사구간 길이", Km(input.GradeLength));
            Fields("분류 연결로 차로수", $"{input.RampDown} 차로", design is null ? "엇갈림 구간 길이" : "엇갈림 길이 검토 범위",
                design is { } range ? $"{Value((double)range.Minimum, "0")} ~ {Metres((double)range.Maximum)}" : Metres((double)input.Length));
        }

        Heading("3. 교통조건");
        var passenger = input.PassengerPercent ?? 100m - input.Light - input.Middle - input.Heavy;
        (string Label, string Code, decimal Hourly, string Class, decimal Share)[] streams = ramp
            ? [("연결로1", "R1", input.RampOne, "승용차", passenger), ("연결로2", "R2", input.RampTwo, "소형 중차량", input.Light)]
            : [("본선통과", "MT", input.MainThrough, "승용차", passenger), ("본선유입", "MI", input.Entry, "소형 중차량", input.Light),
                ("본선유출", "MO", input.Exit, "중형 중차량", input.Middle), ("연결로통과", "RT", input.RampThrough, "대형 중차량", input.Heavy)];
        foreach (var stream in streams)
            Fields($"{stream.Label} {stream.Code} (대/시)", Count((double)stream.Hourly), stream.Class + " (%)", Count((double)stream.Share));
        var phf = Numeric((double)input.Phf, "0.00", FieldSheetStyle.FieldHundredths);
        if (ramp)
        {
            Fields("관측 공간평균속도", input.ObservedSpeed.HasValue ? $"{Value((double)input.ObservedSpeed.Value, "0.##")} km/시" : "—",
                "중형 중차량 (%)", Count((double)input.Middle));
            Fields("첨두시간계수 PHF", phf, "대형 중차량 (%)", Count((double)input.Heavy));
        }
        else Single("첨두시간계수 PHF", phf);

        Heading("4. 교통량 환산 및 변수 한계 점검", startsPdfPage: true);
        Line("① 첨두환산승용차교통류율   〈식 4-7〉  Vp,p = V / (PHF × fHV)", FieldSheetStyle.Subheading);
        var heavyFactor = Value(result.HeavyVehicleFactor, "0.000");
        string HeavyTerm(decimal percent, double equivalent) => $"{Value((double)(percent / 100), "0.####")}×({Value(equivalent, "0.000")}−1)";
        Line(result.PassengerCarEquivalents is { } equivalents
            ? $"fHV = 1 / (1 + {HeavyTerm(input.Light, equivalents.Light)} + {HeavyTerm(input.Middle, equivalents.Middle)}" +
                $" + {HeavyTerm(input.Heavy, equivalents.Heavy)}) = {heavyFactor}   〈식 2-3〉"
            : $"교통류율 = 교통량 ÷ PHF ÷ fHV · fHV = {heavyFactor}");
        var divisor = input.HasManualPhf ? (double)input.Phf * result.HeavyVehicleFactor : 0;
        double? Converted(decimal hourly) => divisor > 0 ? (double)hourly / divisor : null;
        string FlowCount(decimal hourly) => Value(Converted(hourly), "0");
        foreach (var stream in streams)
        {
            Line($"Vp,p {stream.Code} = {Value((double)stream.Hourly, "0")} / {Value((double)input.Phf)} / " +
                $"{heavyFactor} = {Volume(Converted(stream.Hourly))}");
        }
        if (ramp)
        {
            Line("② 엇갈림 교통량   Vp,pW = Vp,p = Vp,p R1 + Vp,p R2   (연결로-연결로는 전 교통량이 엇갈림)", FieldSheetStyle.Subheading);
            Line($"Vp,p = {FlowCount(input.RampOne)} + {FlowCount(input.RampTwo)} = {Volume(result.PeakVolume)}");
        }
        else
        {
            Line("② 엇갈림 · 비엇갈림 교통량", FieldSheetStyle.Subheading);
            var nonweaving = result.PeakVolume - result.WeavingVolume;
            Line($"Vp,pW  = Vp,p MI + Vp,p MO = {FlowCount(input.Entry)} + {FlowCount(input.Exit)} = {Volume(result.WeavingVolume)}");
            Line($"Vp,pNW = Vp,p MT + Vp,p RT = {FlowCount(input.MainThrough)} + {FlowCount(input.RampThrough)} = {Volume(nonweaving)}");
            Line($"Vp,p   = Vp,pW + Vp,pNW = {Value(result.WeavingVolume, "0")} + {Value(nonweaving, "0")} = {Volume(result.PeakVolume)}");
        }
        var displayedWeavingRatio = Measure(result.Ratio, 2, ResultMeasure.LowerInclusive);
        if (!ramp)
        {
            Line("③ 엇갈림 교통량비", FieldSheetStyle.Subheading);
            Line($"VR = Vp,pW / Vp,p = {Value(result.WeavingVolume, "0")} / {Value(result.PeakVolume, "0")} = {displayedWeavingRatio}");
            Line("④ 차로당 교통량", FieldSheetStyle.Subheading);
            Line($"Vp,p/N = {Value(result.PeakVolume, "0")} / {input.Lanes} = {Value(result.PerLane, "0")} 승용차/시/차로");
        }
        var limits = result.DemandLimits;
        var demandChecked = limits is { VolumeOk: true, RatioOk: true, PerLaneOk: true };
        var limitTitle = $"{(ramp ? "③" : "⑤")} 변수 한계 점검";
        Line((ramp ? result.RampCapacityOk == true : demandChecked) ? limitTitle + " : 이상 없음" : limitTitle,
            FieldSheetStyle.Subheading);
        if (ramp)
        {
            Line($"Vp,pW  = {Value(result.WeavingVolume, "0")}  {Relation(result.RampCapacityOk)}  {Supply(trial.Capacity)}");
            Line($"{DemandCapacityRatio} = {Value(result.PeakVolume, "0")} / {Measure(trial.Capacity, 0, ResultMeasure.Supply)} = {Ratio(trial)}");
        }
        else
        {
            Line($"Vp,pW  = {Value(result.WeavingVolume, "0")}  {Relation(limits?.VolumeOk)}  {Value(WeavingAnalysis.WeavingVolumeLimit, "0")} 승용차/시");
            Line($"VR      = {displayedWeavingRatio}  {Relation(limits?.RatioOk)}  {Value(result.RatioLimit, "0.00")}");
            Line($"Vp,p/N = {Value(result.PerLane, "0")}  {Relation(limits?.PerLaneOk)}  {Value(WeavingAnalysis.PerLaneVolumeLimit, "0")} 승용차/시/차로");
            if (design.HasValue)
                Line($"c       = {Supply(trial.Capacity)} (표4-1~4-4)   ·   {DemandCapacityRatio} = {Ratio(trial)}" +
                    (result.IsOverDesignCapacity(trial) ? "   ← 용량 초과" : ""));
        }

        Heading("5. 서비스수준 분석");
        if (ramp)
        {
            Line($"① 밀도 계산 (현장 관측속도 적용)   〈식 4-8〉  D = Vp,p / (S × N),  N = {input.Lanes}", FieldSheetStyle.Subheading);
            Line($"D = {Value(result.PeakVolume, "0")} / {Value(trial.Speed)} / {input.Lanes} = {Density(trial)}");
            Line($"{DemandCapacityRatio} = {Value(result.PeakVolume, "0")} / {Measure(trial.Capacity, 0, ResultMeasure.Supply)} = {Ratio(trial)}");
            Line("② 서비스수준 판정 : 표4-6(연결로-연결로) 밀도 기준", FieldSheetStyle.Subheading);
        }
        else
        {
            Line($"① 엇갈림 유형 : {input.TypeLabel}   (강도계수 : 표4-5)", FieldSheetStyle.Subheading);
            if (trial.StrengthFactors is { } factors)
            {
                Line($"엇갈림    {Factors(factors.Weaving)}");
                Line($"비엇갈림  {Factors(factors.Nonweaving)}");
                Line("② 강도계수 계산   〈식 4-3〉·〈식 4-4〉  W = α·(1+VR)^β_{1}·(Vp,p/N)^β_{2} / L^β_{3}", FieldSheetStyle.Subheading);
                Line(StrengthSubstitution("W_{W} ", factors.Weaving, trial.WeavingStrength));
                Line(StrengthSubstitution("W_{NW}", factors.Nonweaving, trial.NonweavingStrength));
            }
            else
            {
                Line($"선택 길이 L = {Metres(trial.Length)} · 설계속도 {input.DesignSpeed} km/h");
                Line($"환산 교통량 {Volume(result.PeakVolume)} · 엇갈림 비율 {displayedWeavingRatio}");
                Line("② 관측속도 적용", FieldSheetStyle.Subheading);
                Line("엇갈림 교통류에는 입력한 관측속도를 적용합니다.");
                Line("비엇갈림 교통류에도 입력한 관측속도를 적용합니다.");
            }
            Line("③ 속도 · 밀도 계산   〈식 4-1〉·〈식 4-2〉·〈식 4-5〉·〈식 4-6〉", FieldSheetStyle.Subheading);
            var weavingSpeed = Value(trial.WeavingSpeed, "0.00");
            var nonweavingSpeed = Value(trial.NonweavingSpeed, "0.00");
            if (trial.WeavingStrength is { } ww && trial.NonweavingStrength is { } wnw)
            {
                Line($"S_{{W}}  = 30 + (({input.DesignSpeed}+10) − 30) / (1 + {Value(ww, "0.000")}) = {weavingSpeed} km/시");
                Line($"S_{{NW}} = 30 + (({input.DesignSpeed}+10) − 30) / (1 + {Value(wnw, "0.000")}) = {nonweavingSpeed} km/시");
            }
            else
            {
                Line($"엇갈림 속도 SW = {weavingSpeed} km/시");
                Line($"비엇갈림 속도 SNW = {nonweavingSpeed} km/시");
            }
            var total = Value(result.PeakVolume, "0");
            var speed = Value(trial.Speed, "0.00");
            Line(trial.Speed.HasValue && trial.WeavingSpeed > 0 && trial.NonweavingSpeed > 0
                ? $"S    = {total} / ( {Value(result.WeavingVolume, "0")}/{weavingSpeed} + " +
                    $"{Value(result.PeakVolume - result.WeavingVolume, "0")}/{nonweavingSpeed} ) = {speed} km/시"
                : $"공간평균속도 S = {speed} km/시",
                startsPdfPage: design.HasValue);
            Line(trial.Density.HasValue && trial.Speed > 0
                ? $"D    = ({total} / {input.Lanes}) / {speed} = {Density(trial)}"
                : $"밀도 D = {Density(trial)}", startsPdfPage: !design.HasValue);
            if (design is { } range)
            {
                Line(result.RecommendedLength is { } adopted
                    ? $"(위 대입값은 채택 길이 L = {Metres(adopted)} 기준)" : "채택 길이 없음", FieldSheetStyle.Note);
                Line($"④ 엇갈림 길이별 서비스수준 (S km/시 · D {densityUnit} · 검토 범위 {Value((double)range.Minimum, "0")}~{Value((double)range.Maximum, "0")}m · 간격 {Value((double)range.Step, "0")}m)",
                    FieldSheetStyle.Subheading);
                foreach (var candidate in result.Trials.OrderByDescending(row => row.Length))
                    Line($"L = {Metres(candidate.Length)}    S  {Value(candidate.Speed)}    D  {Measure(candidate.Density, 1, ResultMeasure.LowerInclusive)}    LOS {candidate.Los}" +
                        (candidate.Length == result.RecommendedLength ? "  ◀ 채택" : "") +
                        (candidate.Length is < 200 or > 600 ? "  (참고 : 200~600m 밖)" : ""));
                if (result.DensityOnlyLength.HasValue)
                {
                    var note = result.DensityOnlyLength < 200
                        ? result.RecommendedLength is { } length
                            ? $"※ 200m 미만 길이도 목표 밀도를 만족하나, 밀도와 용량을 만족하는 {Metres(length)}를 적용함"
                            : "※ 200m 미만 길이도 목표 밀도를 만족하나, 밀도와 용량을 함께 만족한 길이가 없음"
                        : string.Empty;
                    Line(note, FieldSheetStyle.Note);
                }
                Fields("적정 엇갈림 구간 길이", Metres(result.RecommendedLength), "목표 서비스수준", input.Target.ToString());
                Line("⑤ 수요에 따른 한계값 점검 (편람 2.1.2 · 표4-1~4-4)", FieldSheetStyle.Subheading);
                Line($"{DemandCapacityRatio} = {Value(result.PeakVolume, "0")} / {Measure(trial.Capacity, 0, ResultMeasure.Supply)} = {Ratio(trial)}" +
                    (result.IsOverDesignCapacity(trial) ? "   ← 용량 초과" : ""));
            }
        }

        Heading("결과");
        var summary = $"밀도 {Density(trial)}   ·   서비스수준 (LOS) {trial.Los}";
        grid.Add([Cell(summary, FieldSheetStyle.Result, 4) with { Header = true }]);
        blocks.Add(new SheetResult(summary));
        blocks.AddRange(result.Warnings.Select(warning => new SheetNote(PrintWarning(warning))));
        return new(title, subtitle, blocks)
        {
            Worksheet = new SheetTable(grid, 0), FieldWorksheet = true, ColumnWidths = [12.710625, 7.710625, 7.710625, 7.710625],
            KhcsExcelPrint = true, GroupNumbers = true, CompactPdfTables = true, FitNotes = true,
        };

        void Heading(string text, bool startsPdfPage = false)
        {
            Flush();
            grid.Add([]);
            grid.Add([Cell(text, FieldSheetStyle.Band, 4) with { Header = true }]);
            blocks.Add(new SheetHeading(text, 0) { StartsPdfPage = startsPdfPage });
        }
        void Fields(string a, SheetCell b, string c, SheetCell d) =>
            AddFields(Cell(a, FieldSheetStyle.Label), StyleField(b, 1), Cell(c, FieldSheetStyle.Label), StyleField(d, 1));
        void Single(string a, SheetCell b) => AddFields(Cell(a, FieldSheetStyle.Label), StyleField(b, 3));
        void AddFields(params SheetCell[] row) { fields.Add(row); grid.Add(row); }
        void Flush()
        {
            if (fields.Count == 0) return;
            blocks.Add(new SheetFields(fields.SelectMany(row => row.Chunk(2)).Select(pair =>
                (pair[0].Text, pair[1].DisplayText(grouped: true))).ToArray()));
            fields.Clear();
        }
        void Line(string text, FieldSheetStyle style = FieldSheetStyle.Equation, bool startsPdfPage = false)
        {
            Flush();
            var marked = text.Replace("Vp,pNW", "V_{p,pNW}", StringComparison.Ordinal)
                .Replace("Vp,pW", "V_{p,pW}", StringComparison.Ordinal)
                .Replace("Vp,p", "V_{p,p}", StringComparison.Ordinal)
                .Replace("fHV", "f_{HV}", StringComparison.Ordinal);
            var cell = new SheetCell(SheetFormula.WithScripts(marked)) { FieldStyle = style };
            grid.Add([cell]);
            blocks.Add(style == FieldSheetStyle.Subheading ? new SheetHeading(cell.Text, 2)
                : new SheetNote(cell.Text) { StartsPdfPage = startsPdfPage });
        }
        string Ratio(WeavingTrial value) => Measure(result.PeakVolume / value.Capacity, 2, ResultMeasure.LowerInclusive);
        static string Coefficient(double number) => number.ToString(number is > 0 and < .0001 ? "0.##E-0" : "0.######",
            System.Globalization.CultureInfo.InvariantCulture);
        static string Factors(WeavingStrengthFactors parameters) =>
            $"α={Coefficient(parameters.Alpha)}  β1={Coefficient(parameters.Beta1)}  β2={Coefficient(parameters.Beta2)}  β3={Coefficient(parameters.Beta3)}";
        static string Power(double value)
        {
            var power = Coefficient(value);
            return $"^{{{power[0]}}}{power[1..]}";
        }
        string StrengthSubstitution(string name, WeavingStrengthFactors parameters, double? strength) =>
            $"{name} = {Coefficient(parameters.Alpha)} · (1+{displayedWeavingRatio}){Power(parameters.Beta1)}" +
            $" · ({Value(result.PerLane, "0")}){Power(parameters.Beta2)} / {Value(trial.Length, "0.##")}{Power(parameters.Beta3)}" +
            $" = {Value(strength, "0.000")}";
        static string Density(WeavingTrial value) => value.Density.HasValue
            ? $"{Measure(value.Density, 1, ResultMeasure.LowerInclusive)} {densityUnit}" : "—";
    }

    private static string Percent(decimal value) => $"{Value((double)value, "0.##")} %";
    private static string Km(decimal value) => $"{Value((double)value / 1000, "0.0")} km";
    private static string Metres(double? value) => value.HasValue ? $"{Value(value, "0.##")} m" : "—";
    private static string Volume(double? value) => value.HasValue ? $"{Value(value, "0")} 승용차/시" : "—";
    private static string Supply(double? value) => value.HasValue ? $"{Measure(value, 0, ResultMeasure.Supply)} 승용차/시" : "—";
    private static string Relation(bool? pass) => pass switch { true => "≤", false => ">", _ => "—" };
    private static SheetCell Count(double value) => Numeric(value, "0", value >= 1000 ? FieldSheetStyle.FieldGroupedInteger : FieldSheetStyle.FieldInteger);
    private static SheetCell Numeric(double? value, string format, FieldSheetStyle style) => new(value, Format: format) { FieldStyle = style };
    private static SheetCell StyleField(SheetCell cell, int span) =>
        cell with { ColumnSpan = span, FieldStyle = cell.FieldStyle == FieldSheetStyle.Default ? FieldSheetStyle.Value : cell.FieldStyle };
    private static SheetCell Cell(string text, FieldSheetStyle style, int span = 1) => new(text, ColumnSpan: span) { FieldStyle = style };
}
