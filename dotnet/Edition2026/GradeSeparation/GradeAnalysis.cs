namespace Khcm.Edition2026;

public sealed record GradeCapacity(GradeApproach Approach, double Segment, double Entry, double WithTurnLanes,
    double MovementFactor, double HeavyFactor)
{
    public GradeDirection Direction => Approach.Direction;
    public double Volume => Approach.Total;
}

public sealed record GradePair(GradeCapacity First, GradeCapacity Second)
{
    private const double Tolerance = 1e-9;
    public double EntryRatio => First.Volume / First.Entry + Second.Volume / Second.Entry;
    public double TurnLaneRatio => First.Volume / First.WithTurnLanes + Second.Volume / Second.WithTurnLanes;
    // 교차로 설계 지침(2025.06) 235~236쪽. 단로부 용량을 먼저 확인한다.
    public char Area => First.Volume > First.Segment + Tolerance || Second.Volume > Second.Segment + Tolerance ? 'D'
        : EntryRatio <= 1 + Tolerance ? 'A' : TurnLaneRatio <= 1 + Tolerance ? 'B' : 'C';
    public string Name => $"{First.Direction}–{Second.Direction}";
}

public sealed record GradeResult(IReadOnlyList<GradePair> Pairs, IReadOnlyList<GradeCapacity> Capacities,
    IReadOnlyList<GradeDirection> Excluded, int Legs, double Volume)
{
    public GradePair Worst { get; } = Pairs.OrderByDescending(pair => pair.Area)
        .ThenByDescending(pair => Math.Max(pair.EntryRatio, pair.TurnLaneRatio)).First();
    public char Area => Worst.Area;
    public string AreaText => GradeAnalysis.AreaText(Area);

    public string ReportText
    {
        get
        {
            var groups = Pairs.GroupBy(pair => pair.Area).OrderByDescending(group => group.Key).ToArray();
            var areas = groups.Length == 1 ? $"모든 방향 “{Area}”"
                : string.Join(", ", groups.Select(group => $"{string.Join(", ", group.Select(pair => pair.Name))} 교차 영역은 “{group.Key}”"));
            var excluded = Excluded.Count == 0 ? "" : $". 부도로인 {string.Join(", ", Excluded)} 방향은 비교에서 제외하였음";
            return $"{Legs}지 교차 형태로 교차 방향별 검토 결과, {areas}에 해당함에 따라 {GradeAnalysis.Conclusion(Area)} 것으로 검토되었음{excluded}";
        }
    }
}

public static class GradeAnalysis
{
    public const int MinimumLegs = 3, MaximumLegs = 6;

    public static string AreaText(char area) => area switch
    {
        'A' => "회전 차로의 부가 없이 신호 처리할 수 있는 영역",
        'B' => "회전 차로를 부가하여 신호 처리할 수 있는 영역",
        'C' => "입체교차 또는 직진 부가차로가 아니면 처리되지 않는 영역",
        _ => "교통 처리 능력을 초과하므로 단로부의 확폭 또는 추가 도로계획을 필요로 하는 영역",
    };

    internal static string Conclusion(char area) => area switch
    {
        'A' => "현행 평면교차 형식 유지가 가능한",
        'B' => "회전 차로를 부가하면 평면 신호처리가 가능한",
        'C' => "직진 부가차로 설치 또는 입체교차 처리가 필요한",
        _ => "단로부의 확폭 또는 추가 도로계획이 필요한",
    };

    public static GradeDirection Opposite(GradeDirection direction) => (GradeDirection)(((int)direction + 4) % 8);

    // 마주 보는 두 쌍은 주도로 1·2, 세 쌍은 교통량이 많은 두 쌍, 한 쌍은 주도로 1로 추천한다.
    public static GradeInput RecommendRoads(GradeInput input)
    {
        var codes = input.Approaches.Select(approach => approach.Direction).ToHashSet();
        var axes = input.Approaches.Where(approach => (int)approach.Direction < 4 && codes.Contains(Opposite(approach.Direction)))
            .OrderByDescending(approach => approach.Total +
                input.Approaches.First(other => other.Direction == Opposite(approach.Direction)).Total)
            .ThenBy(approach => approach.Direction).Take(2).Select(approach => approach.Direction).Order().ToArray();
        GradeRoad Road(GradeDirection direction)
        {
            var axis = Array.FindIndex(axes, start => start == direction || Opposite(start) == direction);
            return axis < 0 ? GradeRoad.Minor : axis == 0 ? GradeRoad.Major1 : GradeRoad.Major2;
        }
        return input with { RoadsChosen = false,
            Approaches = input.Approaches.Select(approach => approach with { Road = Road(approach.Direction) }).ToArray() };
    }

    public static GradeConditions ConditionsOf(GradeInput input, GradeApproach approach) =>
        input.Settings.SeparateConditions ? approach.Conditions : input.Settings.Common;

    // 입력 조건으로 계산한 도로·이동류 보정계수와 중차량 보정계수 (2026 도로용량편람 표 8-4, 8-13, 8-14)
    public static (double Road, double Movement, double Heavy) Factors(GradeInput input, GradeApproach approach)
    {
        var conditions = ConditionsOf(input, approach);
        var movement = approach.Total == 0 ? 1 : approach.Total /
            (approach.Through + approach.Left * conditions.LeftEquivalent + approach.Right * conditions.RightEquivalent);
        var road = SignalAnalysis.SaturationWidthFactor(conditions.LaneWidth) * Math.Min(1, 1 - .012 * conditions.Grade);
        return (road, movement, 1 / (1 + .8 * approach.HeavyPercent / 100));
    }

    public static GradeResult Calculate(GradeInput input)
    {
        Validate(input);
        var approaches = input.Approaches;
        var first = approaches.Where(approach => approach.Road == GradeRoad.Major1).ToArray();
        var second = approaches.Where(approach => approach.Road == GradeRoad.Major2).ToArray();
        // 3지는 주도로의 두 방향을 각각 부도로와 비교한다.
        if (approaches.Count == 3 && (first.Length == 0 || second.Length == 0))
        {
            if (first.Length == 0) (first, second) = (second, first);
            second = approaches.Where(approach => approach.Road == GradeRoad.Minor).ToArray();
        }
        if (first.Length is 0 or > 2 || second.Length is 0 or > 2)
            throw new ArgumentException("교차로 형태에서 비교할 주도로 1과 주도로 2를 접근로 1개 또는 2개로 지정하세요.");
        var empty = approaches.All(approach => approach.Total == 0);
        if (empty) throw new ArgumentException("접근로별 교통량을 입력하세요.");

        var settings = input.Settings;
        GradeCapacity Capacity(GradeApproach approach)
        {
            var segment = settings.LaneCapacity * approach.Lanes;
            var (road, movement, heavy) = Factors(input, approach);
            if (settings.DirectFactors)
            {
                (road, movement) = (1, approach.DirectRoadFactor ?? road * movement);
                heavy = approach.DirectHeavyFactor ?? heavy;
            }
            var use = settings.UsePercent / 100;
            return new(approach, segment, segment * road * movement * heavy * use,
                (segment + settings.RightLaneCapacity) * use + settings.LeftPerCycle * 3600 / settings.EffectiveGreen,
                road * movement, heavy);
        }
        var capacities = approaches.Where(approach => first.Contains(approach) || second.Contains(approach))
            .OrderBy(approach => approach.Direction).Select(Capacity).ToArray();
        GradeCapacity Of(GradeApproach approach) => capacities.Single(capacity => capacity.Direction == approach.Direction);
        var pairs = first.OrderBy(approach => approach.Direction)
            .SelectMany(a => second.OrderBy(approach => approach.Direction).Select(b => new GradePair(Of(a), Of(b)))).ToArray();
        return new(pairs, capacities, approaches.Where(approach => !first.Contains(approach) && !second.Contains(approach))
            .Select(approach => approach.Direction).Order().ToArray(), approaches.Count, approaches.Sum(approach => approach.Total));
    }

    public static void Validate(GradeInput input)
    {
        static void Range(double value, double minimum, double maximum, string name, bool exclusive = false)
        {
            if (!double.IsFinite(value) || value < minimum || value > maximum || exclusive && value == minimum)
                throw new InvalidDataException(exclusive ? $"{name}: {minimum:G} 초과 {maximum:G} 이하로 입력하세요."
                    : $"{name}: {minimum:G}~{maximum:G} 범위로 입력하세요.");
        }
        static void Conditions(GradeConditions? value, string owner)
        {
            if (value is null) throw new InvalidDataException($"{owner}도로조건이 없습니다.");
            Range(value.LaneWidth, 2, 6, owner + "차로폭");
            Range(value.Grade, -20, 20, owner + "경사");
            Range(value.LeftRadius, 1, 500, owner + "좌회전 곡선반경");
            Range(value.OpposingLanes, 1, 12, owner + "대향 차로수");
            Range(value.LaneOrder, 1, 12, owner + "차로순서");
            Range(value.LeftAngle, 1, 179, owner + "교차각");
            Range(value.RedRightPercent, 0, 100, owner + "적색신호 우회전 비율");
        }
        if (input.Approaches is null || input.Approaches.Count is < MinimumLegs or > MaximumLegs ||
            input.Approaches.Any(approach => approach is null || !Enum.IsDefined(approach.Direction)) ||
            input.Approaches.Select(approach => approach.Direction).Distinct().Count() != input.Approaches.Count)
            throw new InvalidDataException("3지부터 6지까지 서로 다른 방향의 접근로를 입력하세요.");
        if (input.Settings is not { } settings) throw new InvalidDataException("상세 설정이 없습니다.");
        foreach (var approach in input.Approaches)
        {
            var name = approach.Direction + " ";
            Range(approach.Lanes, 1, 12, name + "편도 차로수");
            Range(approach.Left, 0, 99999, name + "좌회전 교통량");
            Range(approach.Through, 0, 99999, name + "직진 교통량");
            Range(approach.Right, 0, 99999, name + "우회전 교통량");
            Range(approach.HeavyPercent, 0, 100, name + "중차량 비율");
            Conditions(approach.Conditions, name);
            if (approach.DirectRoadFactor is { } road) Range(road, 0, 1, name + "도로·이동류 보정계수", true);
            if (approach.DirectHeavyFactor is { } heavy) Range(heavy, 0, 1, name + "중차량 보정계수", true);
        }
        Conditions(settings.Common, "");
        Range(input.CommonHeavyPercent, 0, 100, "중차량 비율");
        Range(settings.LaneCapacity, 0, 10000, "단로부 용량", true);
        Range(settings.RightLaneCapacity, 0, 10000, "우회전 차로 용량");
        Range(settings.Cycle, 0, 600, "신호주기", true);
        Range(settings.EffectiveGreen, 0, 600, "유효녹색시간", true);
        if (settings.EffectiveGreen >= settings.Cycle) throw new InvalidDataException("유효녹색시간: 신호주기보다 짧게 입력하세요.");
        Range(settings.LeftPerCycle, 0, 100, "주기당 좌회전 교통량");
        Range(settings.UsePercent, 0, 100, "유입부 용량 적용 비율", true);
    }
}
