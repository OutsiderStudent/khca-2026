using System.Text.RegularExpressions;
using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class DiamondFieldSheet
{
    private static readonly Regex FormulaSymbols = new(@"\b(?:lQ|hS|[μS][ud],i|S0|[PE]T|GL|LB|LQ|LDS|QL|QV|μ[BF]|τ[012]|gi|CGDS)\b");

    internal static AnalysisSheet Build(DiamondInput input, DiamondResult result, DateTime? analyzedAt = null, DiamondPairResult? pair = null)
    {
        input = DiamondAnalysis.ResolveOriginDestination(input);
        const string title = "연결로-일반도로 결합부(다이아몬드형 인터체인지)의 운영 상태 분석";
        const string subtitle = "2026 도로용량편람 제9장";
        var analysisTime = (analyzedAt ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm");
        List<IReadOnlyList<SheetCell>> rows =
            [[WithStyle(title, FieldSheetStyle.Title)], [WithStyle(subtitle, FieldSheetStyle.Subtitle)]];
        var blocks = new List<SheetBlock>();
        var timings = input.Signals.ToDictionary(signal => (signal.Leg, signal.Group));
        var groups = result.Groups.OrderBy(row => row.Group.Leg).ToArray();

        Heading("1. 일반사항");
        Field("결합부 명칭", input.Name, "분석일시", analysisTime);
        Field("결합부 형식", "2점 교차형", "분석기간", $"{Value(input.Period, "0.##")} 시간");

        // Approaches that come from two junction analyses can have their own values. Section 3 and 4 list them.
        var enabled = input.Approaches.Where(a => a.Enabled).ToArray();
        var ownPeak = enabled.Any(a => a.PeakHourFactor is not null);
        var ownHeavy = enabled.Any(a => a.HeavyShare is not null);
        Heading("2. 기하 및 신호 조건");
        if (pair is not null) Field("교차로 1", input.WestName.Length > 0 ? input.WestName : "이름 없음", "교차로 2", input.EastName.Length > 0 ? input.EastName : "이름 없음");
        Field("교차로 사이의 거리 D", $"{Value(input.LinkLength, "0.##")} m", "주기 C (교차로1/교차로2)",
            $"{Value(input.WestCycle, "0.##")} / {Value(input.EastCycle, "0.##")} 초");
        Field("대기행렬 차량간 평균거리 lQ", $"{Value(input.QueueSpacing, "0.##")} m", "포화차두시간 hS", $"{Value(input.SaturationHeadway, "0.##")} 초/대");
        Field("상류 자유통행속도 μu,i", $"{Value(input.UpstreamSpeed)} m/초", "하류 자유통행속도 μd,i", $"{Value(input.DownstreamSpeed)} m/초");
        Field("상류 방출교통류율 Su,i", $"{Value(input.UpstreamFlow ?? 1 / input.SaturationHeadway, "0.000")} 대/초",
            "하류 방출교통류율 Sd,i", $"{Value(input.DownstreamFlow ?? 1 / input.SaturationHeadway, "0.000")} 대/초");
        Field("기본포화교통류율 S0", $"{Value(input.BasicSaturationFlow, "0")} pcphgpl", "첨두시간계수 PHF",
            ownPeak ? "접근로별 (3절)" : new SheetCell(ResultNumber.Judgment(input.PeakHourFactor), Format: "0.00") { FieldStyle = FieldSheetStyle.FieldHundredths });
        Field("중차량 혼입율 PT", ownHeavy ? "접근로별 (4절 fHV)" : $"{Value(100 * input.HeavyShare, "0.##")} %", "중차량 승용차환산계수 ET",
            new SheetCell(DiamondAnalysis.HeavyVehicleEquivalent, Format: "0.0") { FieldStyle = FieldSheetStyle.FieldDecimal });
        Field("진행연장시간 GL", $"{Value(input.GreenExtension, "0.0")} 초", "출발손실시간 LB", $"{Value(input.StartupLoss, "0.0")} 초");

        Heading("3. 교통량 보정 및 차로군 분류", startsPdfPage: true);
        var approaches = input.Approaches.Where(a => a.Enabled).OrderBy(a => a.Leg);
        foreach (var junction in approaches.GroupBy(a => Side(a.Leg)))
        {
            Subheading($"교차로 {junction.Key}");
            Line("접근로  이동류        VH      FU     PHF    RTOR          V");
            foreach (var approach in junction)
            {
                var (left, through, right, uTurn) = DiamondAnalysis.AdjustedDemand(approach, input.PeakHourFactor);
                (string Code, double Demand, double Use, double RedRight, double Adjusted)[] turns =
                [
                    ("LT", approach.Left, approach.LeftUse, 1, left), ("TH", approach.Through, approach.ThroughUse, 1, through),
                    ("RT", approach.Right, approach.RightUse, approach.RedRightFactor, right), ("UT", approach.UTurn, approach.UTurnUse, 1, uTurn),
                ];
                foreach (var turn in turns.Where(turn => turn.Demand > 0))
                    Line($"{Direction(approach.Leg),-8}{turn.Code,-6}{Value(turn.Demand, "0"),6} {Value(turn.Use, "0.000"),7}" +
                        $" {Value(approach.PeakHourFactor ?? input.PeakHourFactor, "0.000"),7} {Value(turn.RedRight, "0.000"),7} {Value(turn.Adjusted, "0"),10}");
            }
        }
        var shared = groups.Where(row => row.Group.EffectiveExclusive ||
            row.Group.Turns.HasFlag(SignalTurn.Through) && row.Group.Turns != SignalTurn.Through).ToArray();
        if (shared.Length > 0)
        {
            Subheading("전용차로가 없는 접근로의 실질전용 판별",
                "V_{STR} < V_{RF} → 실질적 전용 우회전 · V_{STL} < V_{LF} → 실질적 전용 좌회전");
            Line("차로군             VLF      VSTL       VRF      VSTR     판정");
            foreach (var row in shared)
            {
                var factors = row.Group.SharedLaneFactors.GetValueOrDefault();
                var turn = row.Group.Turns;
                var verdict = row.Group.EffectiveExclusive ? $"{SignalAnalysis.TurnName(turn)} 실질전용"
                    : turn switch
                    {
                        SignalTurn.Through | SignalTurn.Right => "직진-우회전 공용",
                        SignalTurn.Left | SignalTurn.Through => "좌회전-직진 공용",
                        _ => $"{SignalAnalysis.TurnName(turn)} 공용",
                    };
                Line($"교{Side(row.Group.Leg)} {ShortLabel(row.Group),-9} {Value(factors.LeftFiltered, "0.0"),9}" +
                    $" {Value(factors.LeftRemaining, "0.0"),9} {Value(factors.RightFiltered, "0.0"),9}" +
                    $" {Value(factors.RightRemaining, "0.0"),9}     {verdict}");
            }
        }

        Heading("4. 포화교통류율 산정");
        ByJunction("차로군      Ni     fLT/fRT      fw      fg     fHV         Si",
            row =>
            {
                var factors = row.Group.SaturationFactors;
                string Factor(double? value) => value is double factor ? Value(factor, "0.000") : "—";
                return $"{ShortLabel(row.Group),-10}{row.Group.Lanes,4} {Factor(factors?.Turn),11} {Factor(factors?.Width),7}" +
                    $" {Factor(factors?.Grade),7} {Factor(factors?.HeavyVehicles),7} {Measure(row.Group.SaturationFlow, 0, ResultMeasure.Supply),10}";
            });

        var upstream = groups.Where(row => row.LinkQueue is not null).ToArray();
        Heading($"5. 추가녹색손실시간 계산 ①  내부링크의 초기대기행렬에 의한 상류교차로 LQ : {Occurrence(upstream)}   〈식 9-1〉 ~ 〈식 9-5〉");
        var linkLength = Value(input.LinkLength, "0.##");
        var queueSpacing = Value(input.QueueSpacing, "0.0");
        var upstreamSpeed = Value(input.UpstreamSpeed);
        var backFlow = Value(input.UpstreamFlow ?? 1 / input.SaturationHeadway, "0.000");
        var frontFlow = Value(input.DownstreamFlow ?? 1 / input.SaturationHeadway, "0.000");
        var downstreamSpeed = Value(input.DownstreamSpeed);
        foreach (var row in upstream)
        {
            var queue = row.LinkQueue!;
            var timing = timings[(row.Group.Leg, row.Group.Code)];
            Subheading(Label(row.Group));
            var length = Value(queue.Length);
            var back = Value(queue.BackWaveSpeed);
            var front = Value(queue.FrontWaveSpeed);
            var freeTime = Value(queue.FreeTravelTime);
            Line($"QL = QV × lQ = {Value(timing.LinkQueue)} × {queueSpacing} = {length} m      (D = {linkLength} m)");
            Line($"μB = {backFlow} / ( {backFlow} / {upstreamSpeed} − 1 / {queueSpacing} ) = {back} m/초      〈식 9-4〉");
            Line($"μF = {frontFlow} / ( {frontFlow} / {downstreamSpeed} − 1 / {queueSpacing} ) = {front} m/초      〈식 9-5〉");
            Line($"τ0 = ( {linkLength} − {length} ) / {upstreamSpeed} = {freeTime} 초      〈식 9-2〉");
            Line($"τ1 = ( {linkLength} − {length} ) / {Value(Math.Abs(queue.BackWaveSpeed))} = {Value(queue.BackWaveTravelTime)} 초      〈식 9-3〉");
            var queueAtArrival = Value(queue.QueueAtArrival);
            var queueState = queue.QueueAtArrival < 0 ? "< 0  → 추가녹색손실시간 없음" : "≥ 0  → 추가녹색손실시간 발생";
            Line($"QL + μF × τ0 = {length} + ( {front} ) × {freeTime} = {queueAtArrival}  {queueState}");
            if (row.GreenLoss > 0)
            {
                // Both wave speeds are signed in the report. Use their difference as
                // magnitudes when reconstructing the queue term used by equation 9-1.
                var waveCorrection = (queue.FrontWaveSpeed - queue.BackWaveSpeed) * queue.BackWaveTravelTime;
                Line($"LQ = τ2 = ( {length} + ( {Value(queue.FrontWaveSpeed * queue.FreeTravelTime)} ) + ( {Value(waveCorrection)} ) ) / {Value(Math.Abs(queue.FrontWaveSpeed))} = {Value(row.GreenLoss, "0.00")} 초      〈식 9-1〉");
            }
            Green(row, timing);
        }

        var downstream = groups.Where(row => timings[(row.Group.Leg, row.Group.Code)].Role == DiamondLinkRole.Downstream).ToArray();
        Heading($"5. 추가녹색손실시간 계산 ②  녹색시간 미사용으로 인한 하류교차로 LDS : {Occurrence(downstream)}   〈식 9-6〉");
        foreach (var row in downstream)
        {
            var timing = timings[(row.Group.Leg, row.Group.Code)];
            Subheading(Label(row.Group));
            var unboundedLoss = timing.OverlapGreen - timing.LinkQueue * input.SaturationHeadway;
            var resultText = $"{Value(row.GreenLoss, "0.00")} 초";
            if (unboundedLoss < 0)
                resultText = $"{Value(unboundedLoss)} → {resultText} (미사용 녹색시간 없음)";
            Line($"LDS = CGDS − QV × hS = {Value(timing.OverlapGreen, "0.0")} − {Value(timing.LinkQueue)} × " +
                $"{Value(input.SaturationHeadway, "0.##")} = {resultText}      〈식 9-6〉");
            Green(row, timing);
        }

        Heading("6. 용량 및 포화도   〈식 9-9〉 · 〈식 9-10〉");
        ByJunction("차로군          Vi      gi′   (g′/C)i        ci       Xi",
            row =>
            {
                var cycle = Side(row.Group.Leg) == 1 ? input.WestCycle : input.EastCycle;
                var ratio = row.EffectiveGreen / cycle;
                return $"{ShortLabel(row.Group),-10} {Value(row.Group.Demand, "0"),7} {Value(row.EffectiveGreen, "0.00"),8}" +
                    $" {Value(ratio, "0.000"),9} {Measure(row.Capacity, 0, ResultMeasure.Supply),9} {Measure(row.Saturation, 2, ResultMeasure.LowerInclusive),8}" +
                    (row.Saturation > 1 ? "   ← 용량 초과" : "");
            }, formulaHeader: false);

        Heading("7. 차로군별 차량당 평균제어지체");
        ByJunction("차로군         Qb      유형       d1        d2        d3          di", row =>
        {
            var queueType = row.InitialQueueClears switch { true => "해소", false => "잔류", null => "-" };
            return $"{ShortLabel(row.Group),-10} {Value(timings[(row.Group.Leg, row.Group.Code)].InitialQueue, "0"),6}" +
                $" {queueType,7} {Value(row.UniformDelay, "0.0"),8} {Value(row.IncrementalDelay, "0.0"),9}" +
                $" {Value(row.QueueDelay, "0.0"),9} {Measure(row.Delay, 1, ResultMeasure.LowerInclusive),11}";
        });

        Heading("8. 지체 종합 및 서비스수준 판정   〈식 9-11〉 · 〈식 9-12〉");
        var routes = new List<IReadOnlyList<SheetCell>>
        {
            new[] { "기종점 이동류", "교통량 (대/시)", "평균제어지체 (초/대)", "서비스수준" }
                .Select(label => WithStyle(label, FieldSheetStyle.TableHeader) with { Header = true }).ToArray(),
        };
        routes.AddRange(result.Routes.Select(route => (IReadOnlyList<SheetCell>)(route.Demand > 0
            ? [WithStyle(RouteLabel(route.Code), FieldSheetStyle.TableRowTitle), new SheetCell(route.Demand, Format: "0") { FieldStyle = route.Demand >= 1000 ? FieldSheetStyle.TableCenteredGroupedInteger : FieldSheetStyle.TableCenteredInteger },
                new SheetCell(route.Delay, Format: "0.0") { FieldStyle = FieldSheetStyle.TableCenteredDecimal }.AsResult(ResultMeasure.LowerInclusive), WithStyle(route.Los ?? "—", FieldSheetStyle.TableStatus)]
            : [WithStyle(RouteLabel(route.Code), FieldSheetStyle.TableRowTitle), new SheetCell(0, Format: "0") { FieldStyle = FieldSheetStyle.TableCenteredInteger }, WithStyle("-", FieldSheetStyle.TableStatus), WithStyle("-", FieldSheetStyle.TableStatus)])));
        rows.AddRange(routes);
        blocks.Add(new SheetTable(routes, 1));
        var groupDelays = groups.ToDictionary(row => row.Group, row => row.Delay);
        foreach (var route in result.Routes.Where(route => route.Demand > 0))
            Line($"{route.Code}  = {string.Join(" + ", route.Path.Select(group => $"{Side(group.Leg)}:{ShortLabel(group)}({Measure(groupDelays[group], 1, ResultMeasure.LowerInclusive)})"))} = {Measure(route.Delay, 1, ResultMeasure.LowerInclusive)}");

        if (pair is not null)
        {
            Heading("9. 함께 켜지는 신호");
            Line(pair.Message, formatFormula: false);
            foreach (var (phase, i) in pair.Phases.Select((phase, i) => (phase, i)))
                Line($"{i + 1}현시 {Value(phase.Start, "0.#")}~{Value(phase.End, "0.#")}초   " + string.Join(", ", phase.Green.Select(move => pair.Greens.First(row => (row.Leg, row.Turn) == move))
                    .Select(row => $"교차로 {Side(row.Leg)} {row.Movement}")), formatFormula: false);
            foreach (var junction in pair.Greens.GroupBy(row => Side(row.Leg)))
            {
                Subheading($"교차로 {junction.Key}");
                foreach (var row in junction)
                    Line($"{row.Movement}   {Value(row.Start, "0.#")}~{Value(row.End, "0.#")}초   녹색 {Value(row.Green, "0.#")}초" + (row.Counts && row.Standing is { } cars ? $"   서 있는 차 {Value(cars, "0.##")}대" : "") +
                        (row.Empty > 0 ? $"   빈 녹색 {Value(row.Empty, "0.#")}초" : ""), formatFormula: false);
            }
        }

        Heading("결과");
        var summary = $"결합부 차량당 평균제어지체 {Measure(result.Delay, 1, ResultMeasure.LowerInclusive)} 초/대   ·   서비스수준 (LOS) {result.Los}";
        rows.Add([WithStyle(summary, FieldSheetStyle.Result, 4) with { Header = true }]);
        blocks.Add(new SheetResult(summary));
        foreach (var notice in result.Notices) blocks.Add(new SheetNote(notice));
        return new(title, subtitle, blocks)
        {
            Worksheet = new SheetTable(rows, 0), FieldWorksheet = true, ColumnWidths = [40.710625, 16.710625, 22.710625, 12.710625],
            KhcsExcelPrint = true, FacilityLandscape = true, CompactPdfTables = true, FitNotes = true, GroupNumbers = true,
            FieldPdfHandbookFooter = true, Timestamp = analysisTime,
            FieldPdfSideMargin = 48.52f,
            FieldPdfInfoColumnFractions = [.187f, .318f, .169f, .326f],
        };

        void Heading(string label, bool startsPdfPage = false)
        {
            rows.Add([]);
            var heading = WithStyle(label, FieldSheetStyle.Band, 4) with { Header = true };
            rows.Add([heading]);
            blocks.Add(new SheetHeading(heading.Text, 1) { StartsPdfPage = startsPdfPage });
        }

        void Field(string label, string first, string otherLabel, SheetCell second)
        {
            rows.Add([WithStyle(label, FieldSheetStyle.Label), WithStyle(first, FieldSheetStyle.Value),
                WithStyle(otherLabel, FieldSheetStyle.Label), second.FieldStyle == FieldSheetStyle.Default ? second with { FieldStyle = FieldSheetStyle.Value } : second]);
            if (blocks.LastOrDefault() is SheetFields fields)
                blocks[^1] = new SheetFields([.. fields.Items, (label, first), (otherLabel, second.DisplayText(grouped: true))]);
            else
                blocks.Add(new SheetFields([(label, first), (otherLabel, second.DisplayText(grouped: true))]));
        }

        void Subheading(string text, string? detail = null)
        {
            rows.Add([WithStyle(detail is null ? $"[{text}]" : $"[{text}]  {detail}", FieldSheetStyle.Subheading)]);
            blocks.Add(new SheetHeading(text, 2));
        }

        void Line(string text, bool formatFormula = true)
        {
            var cell = (formatFormula ? WithStyle(text, FieldSheetStyle.Equation)
                : new SheetCell(text) { FieldStyle = FieldSheetStyle.Equation }) with { FitText = true };
            rows.Add([cell]);
            blocks.Add(new SheetNote(cell.Text));
        }

        void ByJunction(string header, Func<DiamondGroupResult, string> describe, bool formulaHeader = true)
        {
            foreach (var junction in groups.GroupBy(row => Side(row.Group.Leg)))
            {
                Subheading($"교차로 {junction.Key}");
                Line(header, formatFormula: formulaHeader);
                foreach (var row in junction) Line(describe(row));
            }
        }

        void Green(DiamondGroupResult row, DiamondSignal timing)
        {
            var loss = timing.Role == DiamondLinkRole.Upstream ? "LQ" : "LDS";
            var equation = timing.Role == DiamondLinkRole.Upstream ? "9-7" : "9-8";
            Line($"gi′ = G − LB + GL − {loss} = {Value(timing.Green, "0.0")} − {Value(input.StartupLoss, "0.0")}" +
                $" + {Value(input.GreenExtension, "0.0")} − {Value(row.GreenLoss, "0.00")} = {Value(row.EffectiveGreen, "0.00")} 초      〈식 {equation}〉");
        }
    }

    private static SheetCell WithStyle(string text, FieldSheetStyle style, int span = 1)
    {
        var value = style is FieldSheetStyle.Label or FieldSheetStyle.Band or FieldSheetStyle.Equation
            ? SheetFormula.WithScripts(FormulaSymbols.Replace(text, match =>
            {
                var index = match.Value == "CGDS" ? 2 : 1;
                return $"{match.Value[..index]}_{{{match.Value[index..]}}}";
            }))
            : SheetFormula.WithScripts(text);
        return new(value, ColumnSpan: span) { FieldStyle = style };
    }

    private static string Occurrence(IEnumerable<DiamondGroupResult> groups)
    {
        var count = groups.Count(group => group.GreenLoss > 0);
        return count == 0 ? "발생 없음" : $"발생 {count}건";
    }

    private static int Side(DiamondLeg leg) => leg <= DiamondLeg.NorthRamp ? 1 : 2;
    private static string Direction(DiamondLeg leg) => DiamondAnalysis.LegName(leg).Split(' ')[^1];
    private static string Label(DiamondGroup group) => $"교차로 {Side(group.Leg)} · {ShortLabel(group)}";
    private static string ShortLabel(DiamondGroup group) => $"{Direction(group.Leg)}-{group.Code}";

    private static string RouteLabel(string code)
    {
        // Table 9-3 distinguishes the two ramps at each junction. A ramp's compass
        // direction alone does not distinguish traffic leaving and entering the freeway.
        const string southRampExit = "교차로2 남측(NB 유출)";
        const string northRampExit = "교차로1 북측(SB 유출)";
        const string northRampEntry = "교차로2 북측(진출)";
        const string southRampEntry = "교차로1 남측(진출)";
        const string westRoad = "서측 일반도로";
        const string eastRoad = "동측 일반도로";
        var movement = code switch
        {
            "A" => $"{southRampExit} 연결로 → {westRoad}",
            "B" => $"{southRampExit} 연결로 → {eastRoad}",
            "C" => $"{northRampExit} 연결로 → {westRoad}",
            "D" => $"{northRampExit} 연결로 → {eastRoad}",
            "E" => $"{westRoad} → {northRampEntry} 연결로",
            "F" => $"{westRoad} → {southRampEntry} 연결로",
            "G" => $"{eastRoad} → {northRampEntry} 연결로",
            "H" => $"{eastRoad} → {southRampEntry} 연결로",
            "I" => $"서측 → {eastRoad} 직진",
            "J" => $"동측 → {westRoad} 직진",
            "K" => $"{southRampExit} → 북측(진출) 연결로 [연결로 통과]",
            "L" => $"{northRampExit} → 남측(진출) 연결로 [연결로 통과]",
            "M" => "고속도로 NB → SB U턴 (교차로2 좌회전 → 교차로1 좌회전)",
            "N" => "고속도로 SB → NB U턴 (교차로1 좌회전 → 교차로2 좌회전)",
            _ => "",
        };
        return movement.Length == 0 ? code : $"{code}  {movement}";
    }
}
