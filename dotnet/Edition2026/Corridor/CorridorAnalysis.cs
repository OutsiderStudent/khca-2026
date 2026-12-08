namespace Khcm.Edition2026;

public enum CorridorMode { Operation, Design, Congestion }
public enum CorridorKind { Basic, Merge, Diverge, Weaving, RampRamp }

public sealed record CorridorSegment
{
    public string Name { get; init; } = "";
    public CorridorKind Kind { get; init; }
    public decimal LengthM { get; init; } = 500;
    public int Lanes { get; init; } = 3;
    public int MainDown { get; init; } = 3;
    public bool ChangesMainlineLanes { get; init; }
    public ConnectorMajorJunction? Major { get; init; }
    public int Speed { get; init; } = 100;
    public decimal Width { get; init; } = 3.5m;
    public decimal Shoulder { get; init; } = 1.5m;
    public decimal Main { get; init; }
    public decimal Entry { get; init; }
    public decimal Exit { get; init; }
    public decimal RampThrough { get; init; }
    public int RampUp { get; init; } = 1;
    public int RampDown { get; init; } = 1;
    public decimal RampSpeed { get; init; } = 60;
    public decimal? ConnectorMainSpeed { get; init; }
    public ConnectorSide ConnectorSide { get; init; }
    public decimal AuxiliaryLength { get; init; } = 200;
    public decimal SecondAuxiliaryLength { get; init; }
    public decimal NeighborDistance { get; init; }
    public decimal NeighborDemand { get; init; }
    public decimal? ObservedSpeed { get; init; }
    public decimal? ObservedWeaving { get; init; }
    public decimal? ObservedNonweaving { get; init; }
    public decimal? MainCapacity { get; init; }
    public decimal? EffectiveExitRampCapacity { get; init; }
    public decimal? SpillbackNodeCapacity { get; init; }
    public decimal? IndependentDensity { get; init; }
    public string? IndependentLos { get; init; }
    public decimal? WaveDensity { get; init; }
    public decimal? DischargeDensity { get; init; }

    public void Validate()
    {
        if (Name is null || !Enum.IsDefined(Kind) || !Enum.IsDefined(ConnectorSide) || Lanes is < 2 or > 5 ||
            MainDown > 5 || MainDown < (ChangesMainlineLanes && Kind == CorridorKind.Diverge ? 1 : 2) ||
            Speed is not (80 or 100 or 120) || RampUp is < 1 or > 2 || RampDown is < 1 or > 2 ||
            IndependentLos is not (null or "A" or "B" or "C" or "D" or "E" or "F"))
            throw new InvalidDataException("구간 유형·차로 수·설계속도 또는 기준 LOS를 확인하세요.");
        if (ChangesMainlineLanes && !(Kind == CorridorKind.Merge && RampUp == 1 && MainDown == Lanes + 1 ||
            Kind == CorridorKind.Diverge && RampDown == 1 && MainDown == Lanes - 1))
            throw new InvalidDataException("차로 추가·축소는 1차로 연결로에 적용하며 본선 하류 차로 수는 상류보다 한 차로 많거나 적어야 합니다.");
        if (Major is not null && (Kind is not (CorridorKind.Merge or CorridorKind.Diverge) || ChangesMainlineLanes ||
            Major is not { Main.IsValid: true, Branch.IsValid: true, Through.IsValid: true } ||
            MainCapacity.HasValue || EffectiveExitRampCapacity.HasValue || SpillbackNodeCapacity.HasValue ||
            IndependentDensity.HasValue || IndependentLos is not null))
            throw new InvalidDataException("고속도로 간 접속부는 합류·분류를 선택하고 도로별 차로 수, 설계속도와 용량을 입력하세요.");
        if (ConnectorMainSpeed is < 90 or > 120 || LengthM is <= 0 or > 100000 || Width is < 2.75m or > 10 || Shoulder is < 0 or > 100 ||
            RampSpeed is <= 0 or > 120 || AuxiliaryLength is < 0 or > 10000 || SecondAuxiliaryLength is < 0 or > 10000 ||
            NeighborDistance is < 0 or > 10000 || MainCapacity is <= 0 or > 1000000 ||
            ObservedSpeed is <= 0 or > 150 || ObservedWeaving is <= 0 or > 150 || ObservedNonweaving is <= 0 or > 150 ||
            IndependentDensity is < 0 or > 300 ||
            WaveDensity is < 0 or >= 28 || DischargeDensity is < 0 or > 28)
            throw new InvalidDataException("길이, 용량 또는 밀도 입력 범위를 확인하세요. 충격파 정상류 밀도는 28 미만입니다.");
        if (EffectiveExitRampCapacity is <= 0 or > 1000000 || SpillbackNodeCapacity is <= 0 or > 1000000 ||
            SpillbackNodeCapacity.HasValue && !EffectiveExitRampCapacity.HasValue)
            throw new InvalidDataException("역류 시 본선 용량을 입력하려면 분류 연결로의 실질 용량도 입력하세요. 용량은 0 초과 1,000,000 이하입니다.");
        if (new[] { Main, Entry, Exit, RampThrough, NeighborDemand }.Any(x => x is < 0 or > 100000) ||
            Kind == CorridorKind.Diverge && Exit > Main || Kind == CorridorKind.Weaving && Exit - RampThrough > Main ||
            Kind == CorridorKind.Weaving && RampThrough > Math.Min(Entry, Exit))
            throw new InvalidDataException("교통량과 유출입 관계를 확인하세요. 연결로 통과량은 유입과 유출에 모두 포함됩니다.");
        if ((IndependentDensity.HasValue || IndependentLos is not null) && IndependentLos is not ("F") &&
            (!IndependentDensity.HasValue || IndependentLos is null))
            throw new InvalidDataException("개별 분석 참고값은 밀도와 LOS를 함께 입력하세요. LOS F는 밀도를 생략할 수 있습니다.");
    }
}

public sealed record CorridorInput
{
    public string Name { get; init; } = "";
    public CorridorMode Mode { get; init; }
    public HighwayServiceLevel Target { get; init; } = HighwayServiceLevel.C;
    public CorridorSegment[] Segments { get; init; } = [];
    public int Bottleneck { get; init; } = 1;
    public decimal CapacityDrop { get; init; } = 7;
    public decimal JamDensity { get; init; } = 120;
    public decimal[] PeakQuarterRates { get; init; } = [];

    internal void Validate(bool complete = false)
    {
        if (Name is null || !Enum.IsDefined(Mode) || !Enum.IsDefined(Target) || Segments is null ||
            Segments.Length > 150 || complete && Segments.Length == 0 || Bottleneck is < 1 or > 150 ||
            CapacityDrop is < 0 or > 30 || JamDensity is <= 28 or > 300 ||
            PeakQuarterRates is null || PeakQuarterRates.Length is not (0 or 4) ||
            PeakQuarterRates.Any(x => x is < 0 or > 100000))
            throw new InvalidDataException("소구간 수, 병목 번호, 병목 용량 감소율과 첨두 4개 시간대 교통량을 확인하세요.");
        for (var i = 0; i < Segments.Length; i++)
        {
            try { (Segments[i] ?? throw new InvalidDataException("소구간이 비어 있습니다.")).Validate(); }
            catch (InvalidDataException error) { throw new InvalidDataException($"소구간 {i + 1} · {error.Message}", error); }
        }
    }
}

public sealed record CorridorConnectorCase(string Name, double? Density, string Los);
public sealed record CorridorConnectorComparison(CorridorConnectorCase Isolated, CorridorConnectorCase Adjacent, bool UseAdjacent);
public sealed record CorridorWeavingMovements(decimal MainThrough, decimal RampEntry, decimal RampExit, decimal RampThrough)
{
    public decimal MainLeaving => MainThrough + RampEntry;
}

public sealed record CorridorRow(int Index, CorridorSegment Segment, double Demand, double Capacity,
    double? IndependentDensity, string IndependentLos, double? Density, string Los,
    double? RequiredLanes, double AdjustedFlow, double Share = 0,
    double? QueueDensity = null, double? WaveSpeed = null, double? ArrivalMinute = null, double QueueLengthM = 0)
{
    public double NominalCapacity { get; init; }
    public IReadOnlyList<ConnectorCapacity> RoadChecks { get; init; } = [];
    public CorridorConnectorComparison? ConnectorComparison { get; init; }
    public CorridorWeavingMovements? AdjustedWeavingMovements { get; init; }
    public bool SpillbackLimited => Capacity < NominalCapacity;
}

public sealed record CorridorResult(CorridorInput Input, IReadOnlyList<CorridorRow> Rows, string Los,
    IReadOnlyList<int> CriticalSegments, double QueueLengthM, double? BottleneckDischarge, IReadOnlyList<string> Warnings);

public static class CorridorAnalysis
{
    private const double PeakMinutes = 15;
    private const double WaveTimeTolerance = 1e-10;
    private const double CriticalDensity = 28;

    public static CorridorResult Calculate(CorridorInput input)
    {
        input.Validate(complete: true);
        if (input.Mode == CorridorMode.Congestion && input.Segments.Any(segment => segment.Major is not null))
            throw new InvalidDataException("고속도로 간 접속부는 간소화 혼잡 연계분석의 적용 범위 밖입니다. 운영 또는 설계 분석에서 용량을 확인하세요.");
        var notes = new List<string>();
        var nodeLimits = new decimal?[input.Segments.Length];
        for (var i = 0; i < input.Segments.Length; i++)
        {
            var segment = input.Segments[i];
            if (segment.Kind != CorridorKind.Diverge || segment.EffectiveExitRampCapacity is not { } rampCapacity)
                continue;
            var ratio = segment.Exit / rampCapacity;
            var state = ratio < .95m ? "분류 연결로 여유 구간" :
                ratio <= 1 ? "감속차로 대기행렬 및 간헐적 본선 침해 검토" : "연결로 용량 초과 · 본선 역류 가능성 검토";
            notes.Add($"소구간 {i + 1} · 분류 연결로 수요/용량 {ratio:0.###} · {state}.");
            if (ratio < .95m) continue;
            if (segment.SpillbackNodeCapacity is not { } limit)
            {
                notes.Add($"소구간 {i + 1} · 역류 시 본선 용량을 입력하면 바로 상류 노드에 반영합니다.");
                continue;
            }

            var upstream = i - 1;
            while (upstream >= 0 && input.Segments[upstream].Kind == CorridorKind.RampRamp) upstream--;
            if (upstream < 0)
                notes.Add($"소구간 {i + 1} · 용량을 적용할 상류 본선 노드가 노선에 없습니다.");
            else
            {
                nodeLimits[upstream] = limit;
                notes.Add($"소구간 {upstream + 1} → {i + 1} · 상류 노드 최대통과교통량 상한 {limit:N1}승용차/시를 적용했습니다.");
            }
        }
        var rows = new CorridorRow[input.Segments.Length];
        int? previousMainline = null;
        for (var i = 0; i < rows.Length; i++)
        {
            try
            {
                var segment = input.Segments[i];
                var baseline = Independent(segment, i + 1, segment.Main, input);
                rows[i] = nodeLimits[i] is { } limit
                    ? Independent(segment, i + 1, segment.Main, input, nodeLimit: limit) with
                    {
                        IndependentDensity = baseline.IndependentDensity,
                        IndependentLos = baseline.IndependentLos,
                    }
                    : baseline;
                if (input.Mode == CorridorMode.Congestion && segment.IndependentLos is not null && rows[i].IndependentLos == "F" &&
                    segment.IndependentDensity is null)
                    notes.Add($"소구간 {i + 1} · F 기준 밀도 미입력. 연계 시 기본구간 용량 상태 밀도 28을 사용합니다.");
                if (segment.Kind == CorridorKind.Weaving && segment.LengthM is < 200 or > 750)
                    notes.Add($"소구간 {i + 1} · 제5장 본선–연결로 엇갈림 영향권 200~750m 범위 밖입니다.");
                if (segment.Kind == CorridorKind.RampRamp && segment.LengthM < 150)
                    notes.Add($"소구간 {i + 1} · 제5장 연결로–연결로 엇갈림 영향권 최소 150m에 미달합니다.");
                if (segment.ChangesMainlineLanes)
                {
                    var merge = segment.Kind == CorridorKind.Merge;
                    var ramp = merge ? segment.Entry : segment.Exit;
                    var capacity = ConnectorAnalysis.RampLaneCapacity(segment.RampSpeed);
                    var basis = merge ? "차로 추가 후 하류 본선 기본구간" : "차로 축소 전 상류 본선 기본구간";
                    notes.Add($"소구간 {i + 1} · {basis} 밀도 · 연결로 수요 {ramp:N1} / 용량 {capacity:N0}승용차/시.");
                }
                if (rows[i].ConnectorComparison is { } comparison)
                {
                    var governing = comparison.UseAdjacent ? comparison.Adjacent : comparison.Isolated;
                    notes.Add($"소구간 {i + 1} · 독립 LOS {comparison.Isolated.Los} / {comparison.Adjacent.Name} LOS {comparison.Adjacent.Los} · {governing.Name} 적용.");
                }
                else if (input.Mode != CorridorMode.Congestion && segment.Kind is (CorridorKind.Merge or CorridorKind.Diverge) &&
                    !segment.ChangesMainlineLanes && segment.Major is null && segment.NeighborDistance > ConnectorInput.AdjacentDistanceLimit)
                    notes.Add($"소구간 {i + 1} · 노면 표시 끝단 간격 {segment.NeighborDistance:N1}m · 500m 초과로 독립 접속부 분석 적용.");
                foreach (var check in rows[i].RoadChecks)
                    notes.Add($"소구간 {i + 1} · {check.Name} · 수요 {check.Flow:N1} / 용량 {check.Capacity:N1}승용차/시 · {(check.Pass ? "용량 미만" : "용량 도달·초과")}.");
                if (rows[i].RoadChecks.Count > 0)
                    notes.Add($"소구간 {i + 1} · 부록 B.5 도로별 용량 검사 · 노선 최저 LOS 계산에서 제외합니다.");
                // A side-road weave is evaluated separately while the mainline continues past it.
                if (segment.Kind == CorridorKind.RampRamp) continue;
                if (previousMainline is { } upstreamIndex)
                {
                    var upstream = rows[upstreamIndex].Segment;
                    var connection = $"소구간 {upstreamIndex + 1} → {i + 1}";
                    if ((upstream.ChangesMainlineLanes || segment.ChangesMainlineLanes ||
                        upstream.Major is not null || segment.Major is not null) &&
                        DownstreamLanes(upstream) != (segment.Major?.Main.Lanes ?? segment.Lanes))
                        notes.Add($"{connection} · 상류 구간의 본선 하류 차로 수와 다음 구간의 진입 차로 수가 다릅니다.");
                    if (Math.Abs(Outflow(upstream) - segment.Main) >= 1)
                        notes.Add($"{connection} · 상류 유출량과 다음 구간 진입 수요가 다릅니다.");
                }
                previousMainline = i;
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException($"소구간 {i + 1} · {error.Message}", error);
            }
        }

        double? discharge = null;
        if (input.Mode == CorridorMode.Congestion) discharge = Link(input, rows, notes, nodeLimits);
        var worst = rows.Max(row => row.Los)!;
        return new(input, rows, worst, rows.Where(row => row.Los.Length > 0 && row.Los == worst).Select(row => row.Index).ToArray(),
            rows.Sum(row => row.QueueLengthM), discharge, notes);
    }

    private static CorridorRow Independent(CorridorSegment segment, int number, decimal arriving, CorridorInput input,
        bool useReference = true, decimal? nodeLimit = null)
    {
        var demand = (double)(segment.Kind switch
        {
            CorridorKind.Merge or CorridorKind.Weaving => arriving + segment.Entry,
            CorridorKind.RampRamp => segment.Entry + segment.Exit,
            _ => arriving,
        });
        if (segment.Major is { } geometry)
        {
            var majorMerge = segment.Kind == CorridorKind.Merge;
            var junction = ConnectorAnalysis.Calculate(new ConnectorInput
            {
                Type = majorMerge ? ConnectorType.Merge : ConnectorType.Diverge, Major = geometry,
                Main = new(arriving), Ramp = new(majorMerge ? segment.Entry : segment.Exit), Phf = 1,
            });
            var nominalMainCapacity = junction.Checks[majorMerge ? 2 : 0].Capacity;
            var capacity = nominalMainCapacity;
            if (nodeLimit is { } exitLimit)
            {
                var throughIndex = majorMerge ? 2 : 1;
                var through = junction.Checks[throughIndex];
                var limited = Math.Min(through.Capacity, (double)exitLimit);
                junction.Checks[throughIndex] = through with { Capacity = limited };
                if (limited < through.Capacity)
                    capacity = Math.Min(capacity, limited + (majorMerge ? 0 : (double)segment.Exit));
            }
            return new(number, segment, demand, capacity, junction.Density, "", junction.Density, "", null, demand)
            {
                NominalCapacity = nominalMainCapacity, RoadChecks = junction.Checks,
            };
        }

        var highway = new HighwayInput
        {
            Volume = (decimal)Math.Max(demand, 1), Phf = 1, DesignSpeed = segment.Speed,
            Lanes = segment.ChangesMainlineLanes && segment.Kind == CorridorKind.Merge ? segment.MainDown : segment.Lanes,
            LaneWidth = segment.Width, ShoulderClearance = segment.Shoulder, TargetLevel = input.Target,
        };
        var mainCapacity = segment.Kind == CorridorKind.RampRamp ? WeavingAnalysis.RampRampCapacity :
            (double?)segment.MainCapacity ?? HighwayAnalysis.Calculate(highway).Capacity;
        var nominalCapacity = mainCapacity;
        // The limit refers to the end node, after any diverging flow leaves this segment.
        if (nodeLimit is { } limit)
            mainCapacity = Math.Min(mainCapacity, (double)(limit +
                (segment.Kind is CorridorKind.Diverge or CorridorKind.Weaving ? segment.Exit : 0)));
        var grade = "A";
        double? density = 0;
        CorridorConnectorComparison? connectorComparison = null;
        CorridorWeavingMovements? adjustedWeavingMovements = null;
        switch (segment.Kind)
        {
            case CorridorKind.Basic:
                var flow = HighwayAnalysis.EvaluateTraffic(demand, demand, mainCapacity, (segment.Speed - 80) / 20);
                grade = flow.Grade;
                density = flow.EstimatedDensity;
                break;
            case CorridorKind.Merge:
            case CorridorKind.Diverge:
                var merge = segment.Kind == CorridorKind.Merge;
                if (segment.ChangesMainlineLanes)
                {
                    var basic = HighwayAnalysis.EvaluateTraffic(demand, demand, mainCapacity, (segment.Speed - 80) / 20);
                    (grade, density) = (basic.Grade, basic.EstimatedDensity);
                    break;
                }
                var connectorInput = new ConnectorInput
                {
                    Main = new(arriving), MainLanes = segment.Lanes, MainSpeed = segment.ConnectorMainSpeed ?? segment.Speed, RampSpeed = segment.RampSpeed,
                    Ramp = new(merge ? segment.Entry : segment.Exit), RampLanes = merge ? segment.RampUp : segment.RampDown,
                    Type = merge ? ConnectorType.Merge : ConnectorType.Diverge, Side = segment.ConnectorSide,
                    Phf = 1, Length = segment.AuxiliaryLength,
                    SecondLength = segment.SecondAuxiliaryLength, HasAdjacentRamp = segment.NeighborDistance > 0,
                    Distance = segment.NeighborDistance, Adjacent = new(segment.NeighborDemand),
                };
                if (demand == 0)
                {
                    connectorInput.Validate();
                    ConnectorAnalysis.ValidateOrdinaryGeometry(connectorInput);
                    break;
                }
                var connector = ConnectorAnalysis.Calculate(connectorInput);
                if (input.Mode != CorridorMode.Congestion && connectorInput.UsesAdjacentRamp)
                {
                    var isolated = ConnectorAnalysis.Calculate(connectorInput with { HasAdjacentRamp = false });
                    var useAdjacent = string.CompareOrdinal(connector.Los, isolated.Los) > 0 ||
                        connector.Los == isolated.Los && connector.Density > isolated.Density;
                    connectorComparison = new(new("독립", isolated.Density, isolated.Los),
                        new(merge ? "상류 분류 연계" : "하류 합류 연계", connector.Density, connector.Los), useAdjacent);
                    if (!useAdjacent) connector = isolated;
                }
                (grade, density) = (connector.Los, connector.Density);
                break;
            case CorridorKind.Weaving:
            case CorridorKind.RampRamp:
                var rampRamp = segment.Kind == CorridorKind.RampRamp;
                var rampExit = rampRamp ? 0 : segment.Exit - segment.RampThrough;
                var mainThrough = rampRamp ? 0 : arriving - rampExit;
                if (mainThrough < 0)
                    throw new InvalidDataException("조정된 본선 진입량이 엇갈림구간의 본선 유출 이동류보다 작습니다.");
                if (!useReference && !rampRamp)
                    adjustedWeavingMovements = new(mainThrough, segment.Entry - segment.RampThrough, rampExit, segment.RampThrough);
                var weavingInput = new WeavingInput
                {
                    Facility = rampRamp ? WeavingFacility.RampRamp : WeavingFacility.MainlineRamp,
                    DesignSpeed = segment.Speed, Phf = 1, MainUp = segment.Lanes, MainDown = segment.MainDown,
                    RampUp = segment.RampUp, RampDown = segment.RampDown, Length = segment.LengthM,
                    MainThrough = mainThrough,
                    Entry = rampRamp ? 0 : segment.Entry - segment.RampThrough,
                    Exit = rampExit, RampThrough = segment.RampThrough,
                    RampOne = segment.Entry, RampTwo = segment.Exit, ObservedSpeed = segment.ObservedSpeed,
                    ObservedWeaving = segment.ObservedWeaving, ObservedNonweaving = segment.ObservedNonweaving,
                };
                if (demand == 0)
                {
                    WeavingAnalysis.ValidateApplicability(weavingInput);
                    break;
                }
                var weave = WeavingAnalysis.Calculate(weavingInput);
                (grade, density) = (weave.Selected.Los, weave.Selected.Density);
                break;
        }

        if (demand > 0 && !useReference && grade != "F" && segment.DischargeDensity is { } reference)
        {
            density = (double)reference;
            grade = segment.Kind switch
            {
                CorridorKind.Weaving => WeavingAnalysis.MainlineLos(density.Value),
                CorridorKind.Merge or CorridorKind.Diverge => ConnectorAnalysis.DensityLos(density.Value),
                _ => BasicLos(density.Value),
            };
        }
        var capacityExceeded = HighwayAnalysis.CapacityRatio(demand, mainCapacity) > 1;
        if (capacityExceeded) grade = "F";
        if (demand > 0 && useReference && connectorComparison is null && mainCapacity == nominalCapacity &&
            segment.IndependentLos is { } referenceLos && (!capacityExceeded || referenceLos == "F"))
            (grade, density) = (referenceLos, (double?)segment.IndependentDensity);
        if (segment.ChangesMainlineLanes && (segment.Kind == CorridorKind.Merge ? segment.Entry : segment.Exit) >=
            ConnectorAnalysis.RampLaneCapacity(segment.RampSpeed)) grade = "F";
        var required = input.Mode == CorridorMode.Design && demand > 0 && segment.Kind != CorridorKind.RampRamp
            ? HighwayAnalysis.Calculate(highway with { Mode = HighwayMode.Design }).Design?.RequiredLanes : null;
        return new(number, segment, demand, mainCapacity, density, grade, density, grade, required, demand)
        {
            NominalCapacity = nominalCapacity, ConnectorComparison = connectorComparison,
            AdjustedWeavingMovements = adjustedWeavingMovements,
        };
    }

    private static double Link(CorridorInput input, CorridorRow[] rows, List<string> notes, decimal?[] nodeLimits)
    {
        var index = input.Bottleneck - 1;
        if (index >= rows.Length) throw new InvalidDataException("병목 소구간 번호가 노선 범위를 벗어났습니다.");
        var origin = rows[index];
        var nominal = origin.Segment.MainCapacity ?? (decimal)origin.NominalCapacity;
        var capacity = Math.Min(nominal, nodeLimits[index] ?? nominal);
        var demand = Outflow(origin.Segment);
        if (origin.Segment.Kind is not (CorridorKind.Basic or CorridorKind.Merge) ||
            demand <= capacity)
            throw new InvalidDataException("간소화 연계분석은 본선 용량을 초과한 기본구간 또는 합류부의 병목을 대상으로 합니다.");
        if (rows.Any(row => row.Segment.Kind == CorridorKind.RampRamp || row.Segment.ChangesMainlineLanes || row.Segment.Lanes != origin.Segment.Lanes ||
            row.Segment.Kind == CorridorKind.Weaving && row.Segment.MainDown != row.Segment.Lanes))
            throw new InvalidDataException("연계분석은 본선 차로 수가 일정한 단일 노선에 적용합니다.");
        if (rows.Take(index).Any(row => row.IndependentLos == "F" || HighwayAnalysis.CapacityRatio(row.Demand, row.Capacity) > 1))
            throw new InvalidDataException("선택한 병목 상류에 독립 분석상 또 다른 혼잡이 있습니다.");
        if (input.PeakQuarterRates.Length == 0)
            notes.Add("첨두 4개 시간대 수요 미입력 · 15분 1회 초과 조건은 별도 확인이 필요합니다.");
        else
        {
            var overloadedQuarters = input.PeakQuarterRates.Count(rate => rate > capacity);
            if (overloadedQuarters != 1)
                throw new InvalidDataException(overloadedQuarters == 0
                    ? "첨두 4개 시간대 모두 병목 용량 이하입니다. 용량을 초과하는 15분이 한 번이어야 합니다."
                    : "첨두 4개 시간대 중 둘 이상이 용량을 초과해 간소화 연계분석 범위를 벗어납니다.");
            if (Math.Abs(input.PeakQuarterRates.Max() - demand) >= 1)
                throw new InvalidDataException("입력한 첨두 4개 시간대 수요의 최대값과 선택 병목의 수요가 일치해야 합니다.");
        }

        var discharge = capacity < nominal ? capacity : capacity * (100 - input.CapacityDrop) / 100;
        var arriving = discharge;
        for (var i = index + 1; i < rows.Length; i++)
        {
            var original = rows[i];
            var segment = original.Segment;
            if (segment.Kind == CorridorKind.Diverge && arriving < segment.Exit)
                throw new InvalidDataException($"소구간 {i + 1}의 유출 교통량이 조정 후 본선 유입량보다 큽니다.");
            CorridorRow adjusted;
            try { adjusted = Independent(segment, original.Index, arriving, input, useReference: false, nodeLimit: nodeLimits[i]); }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException($"하류 소구간 {i + 1} · {error.Message}", error);
            }
            if (adjusted.Los == "F")
                throw new InvalidDataException($"소구간 {i + 1}은 병목 유출량을 적용해도 F이므로 단일 병목 조건을 충족하지 않습니다.");
            rows[i] = original with
            {
                Density = adjusted.Density, Los = adjusted.Los, AdjustedFlow = adjusted.Demand,
                AdjustedWeavingMovements = adjusted.AdjustedWeavingMovements,
            };
            arriving = adjusted.AdjustedWeavingMovements?.MainLeaving ?? Outflow(segment with { Main = arriving });
        }

        var time = 0d;
        var allowed = discharge;
        var jam = (double)input.JamDensity;
        var lanes = origin.Segment.Lanes;
        var initialWave = origin.NominalCapacity / lanes / (jam - CriticalDensity);
        var reachedUpstreamBoundary = false;
        for (var i = index; i >= 0 && time < PeakMinutes; i--)
        {
            var row = rows[i];
            var segment = row.Segment;
            // Compare the demand and discharge at the same node, after any ramp exit.
            var freeFlow = Outflow(segment);
            var surplus = freeFlow - allowed;
            var localCapacity = row.NominalCapacity;
            if (surplus <= 0) break;
            var congestedDensity = jam - (double)allowed / localCapacity * (jam - CriticalDensity);
            var freeDensity = (double?)segment.WaveDensity ?? HighwayAnalysis.EvaluateTraffic((double)freeFlow, (double)freeFlow,
                localCapacity, (segment.Speed - 80) / 20).Density;
            var wave = i == index ? initialWave : (double)surplus / lanes / (congestedDensity - freeDensity);
            if (wave <= 0 || !double.IsFinite(wave)) break;

            var duration = (double)segment.LengthM * .06 / wave;
            var remaining = PeakMinutes - time;
            // Normalize a boundary hit at the end of the analysis period before visiting the next segment.
            var atPeriodEnd = Math.Abs(duration - remaining) <= WaveTimeTolerance;
            var reachesStart = atPeriodEnd || duration < remaining;
            var coveredTime = Math.Min(remaining, duration);
            var fractionCovered = reachesStart ? 1 : coveredTime / duration;
            var share = fractionCovered * (remaining - coveredTime / 2) / PeakMinutes;
            var density = (row.IndependentDensity ?? CriticalDensity) * (1 - share) + congestedDensity * share;
            rows[i] = row with { Density = density, Los = BasicLos(density), AdjustedFlow = (double)allowed, Share = share, QueueDensity = congestedDensity,
                WaveSpeed = -wave, ArrivalMinute = time, QueueLengthM = (double)segment.LengthM * fractionCovered };
            reachedUpstreamBoundary = i == 0 && reachesStart;
            time = atPeriodEnd ? PeakMinutes : time + duration;
            if (segment.Kind == CorridorKind.Merge && time < PeakMinutes)
                allowed -= Math.Min(segment.Entry, allowed / (2 * lanes));
        }
        if (reachedUpstreamBoundary)
            notes.Add("충격파가 노선 상류 경계까지 도달했습니다. 계산된 대기행렬은 분석 범위 안의 길이입니다.");
        return (double)discharge;
    }

    private static string BasicLos(double density) => ResultNumber.Judgment(density) switch
    {
        <= 6 => "A", <= 10 => "B", <= 14 => "C", <= 19 => "D", <= 28 => "E", _ => "F",
    };

    private static decimal Outflow(CorridorSegment segment) => segment.Kind switch
    {
        CorridorKind.Merge => segment.Main + segment.Entry,
        CorridorKind.Diverge => segment.Main - segment.Exit,
        CorridorKind.Weaving => segment.Main + segment.Entry - segment.Exit,
        _ => segment.Main,
    };

    private static int DownstreamLanes(CorridorSegment segment) => segment.Major?.Through.Lanes ??
        (segment.ChangesMainlineLanes || segment.Kind == CorridorKind.Weaving ? segment.MainDown : segment.Lanes);
}

public static class CorridorExamples
{
    private static CorridorSegment Basic(string name, decimal meters, decimal demand) =>
        new() { Name = name, LengthM = meters, Main = demand };

    public static CorridorInput Load(int number) => number switch
    {
        1 => new()
        {
            Name = "3.3절 · 본선–연결로 엇갈림 설계안", Mode = CorridorMode.Design,
            Segments =
            [
                Basic("기본구간 1", 1000, 3100),
                Basic("합류 A", 500, 3100) with { Kind = CorridorKind.Merge, Entry = 300, AuxiliaryLength = 300, RampSpeed = 50 },
                Basic("기본구간 2", 1000, 3400),
                Basic("엇갈림 B–C", 250, 3400) with { Kind = CorridorKind.Weaving, Entry = 600, Exit = 500 },
                Basic("기본구간 4", 1000, 3500),
                Basic("분류 D", 500, 3500) with { Kind = CorridorKind.Diverge, Exit = 300, AuxiliaryLength = 190, RampSpeed = 50 },
                Basic("기본구간 5", 1000, 3200),
            ],
        },
        2 => new()
        {
            Name = "5.5절 · 첨두 15분 혼잡", Mode = CorridorMode.Congestion, Bottleneck = 6,
            Segments =
            [
                Basic("소구간 1", 3000, 5412) with { IndependentDensity = 19.9m, IndependentLos = "E" },
                Basic("소구간 2", 500, 5412) with { Kind = CorridorKind.Merge, Entry = 516, AuxiliaryLength = 250,
                    IndependentDensity = 21.8m, IndependentLos = "E" },
                Basic("소구간 3", 1500, 5928) with { IndependentDensity = 23.5m, IndependentLos = "E", WaveDensity = 23 },
                Basic("소구간 4", 500, 5928) with { Kind = CorridorKind.Diverge, Exit = 413,
                    AuxiliaryLength = 250, IndependentDensity = 16.7m, IndependentLos = "C", WaveDensity = 20 },
                Basic("소구간 5", 120, 5515) with { IndependentDensity = 20.8m, IndependentLos = "E", WaveDensity = 20 },
                Basic("소구간 6", 500, 5515) with { Kind = CorridorKind.Merge, Entry = 1186,
                    AuxiliaryLength = 180, IndependentDensity = 28, IndependentLos = "F" },
                Basic("소구간 7", 3000, 6701) with { IndependentDensity = 28, IndependentLos = "F", DischargeDensity = 24.5m },
            ],
        },
        3 => SideRoadExample(),
        _ => throw new ArgumentOutOfRangeException(nameof(number)),
    };

    private static CorridorInput SideRoadExample()
    {
        var mainline = Load(1);
        var weaving = mainline.Segments[3];
        var remainingMainline = weaving.Main - weaving.Exit;
        return mainline with
        {
            Name = "3.3절 · 측도–연결로 엇갈림 설계안",
            Segments =
            [
                ..mainline.Segments[..3],
                Basic("측도 진입 B · 분류", 500, weaving.Main) with
                {
                    Kind = CorridorKind.Diverge, Exit = weaving.Exit, AuxiliaryLength = 250, RampSpeed = 50,
                },
                new()
                {
                    Name = "측도–연결로 엇갈림 B–C", Kind = CorridorKind.RampRamp, LengthM = weaving.LengthM,
                    Entry = weaving.Exit, Exit = weaving.Entry,
                },
                Basic("측도 진출 C · 합류", 500, remainingMainline) with
                {
                    Kind = CorridorKind.Merge, Entry = weaving.Entry, AuxiliaryLength = 450, RampSpeed = 50,
                },
                ..mainline.Segments[4..],
            ],
        };
    }
}
