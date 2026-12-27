namespace Khcm.Edition2026;

public enum MultilaneMode { Operation, Design }
public enum MultilaneType { TypeI, TypeII, Arterial, Incompatible }

public sealed record MultilaneKhcsRepresentative(int Lanes, decimal Volume)
{
    public bool KhcsOddLaneTotal { get; init; }
}

public sealed record MultilaneSegment(string Name, decimal LengthKm, int Lanes, decimal Volume,
    int Accesses = 0, decimal Bendiness = 0, decimal Hilliness = 0, int Signals = 0,
    decimal GreenRatio = .75m, decimal Cycle = 0, decimal? ObservedCarMaximum = null,
    decimal TunnelLengthM = 0, decimal WorkLengthKm = 0, int WorkOpenLanes = 0)
{
    public bool KhcsOddLaneTotal { get; init; }
    public decimal? ObservedWorkCapacity { get; init; }

    public void Validate() => Validate(200);

    internal void Validate(decimal maximumLength)
    {
        if (Name is null || LengthKm <= 0 || LengthKm > maximumLength || Lanes is < 2 or > 8 || (Lanes == 8 && KhcsOddLaneTotal) ||
            Volume is < 0 or > 100000 ||
            Accesses is < 0 or > 10000 || Bendiness is < 0 or > 1000 || Hilliness is < 0 or > 1000 ||
            Signals is < 0 or > 1000 || GreenRatio is < 0 or > 1 || Cycle is < 0 or > 1000 ||
            ObservedCarMaximum is <= 0 or > 150)
            throw new InvalidDataException("구간 길이, 편도 2~8차로, 교통량 및 신호·선형 조건을 확인하세요.");
        if (TunnelLengthM is < 0 or > 100000 || WorkLengthKm is < 0 or > 100 ||
            (WorkLengthKm == 0 ? WorkOpenLanes != 0 : WorkOpenLanes < 1 || WorkOpenLanes > Lanes))
            throw new InvalidDataException("터널·공사 구간의 연장과 편도 개방 차로 수를 확인하세요.");
        if (ObservedWorkCapacity is <= 0 or > 100000 || (ObservedWorkCapacity.HasValue && WorkLengthKm == 0))
            throw new InvalidDataException("실측 공사 용량은 공사 구간에 0 초과 100,000 이하의 시간당 최대 통과 대수로 입력하세요.");
    }
}

/// <summary>Conditions that only the section table has. They let its report reproduce the table's result
/// and are never written to a file, so existing projects and KHCS exchange keep their fields.</summary>
public sealed record MultilaneTableTerms(HighwayObstacle Obstacle, decimal Light, decimal Heavy,
    decimal Slope, decimal SlopeLength, decimal Other);

public sealed record MultilaneInput
{
    [System.Text.Json.Serialization.JsonIgnore]
    public MultilaneTableTerms? Table { get; init; }

    public string Name { get; init; } = "";
    public MultilaneMode Mode { get; init; }
    public int DesignSpeed { get; init; } = 80;
    public int LimitSpeed { get; init; } = 80;
    public bool GradeSeparated { get; init; }
    public decimal LaneWidth { get; init; } = 3.5m;
    public decimal Shoulder { get; init; } = 1.5m;
    public decimal Phf { get; init; } = 1m;
    public decimal Heavy { get; init; }
    public MultilaneSegment[] Segments { get; init; } = [];
    public MultilaneKhcsRepresentative? KhcsRepresentative { get; init; }
    public bool KhcsUsesExplicitSignalDensity { get; init; }
    public HighwayDesignDemand DemandSource { get; init; }
    public decimal Ddhv { get; init; }
    public decimal Aadt { get; init; }
    public decimal K { get; init; } = .14m;
    public decimal D { get; init; } = .65m;
    public HighwayServiceLevel Target { get; init; } = HighwayServiceLevel.D;
    public decimal SignalDensity { get; init; }
    public decimal AccessDensity { get; init; }
    public decimal CriticalGreen { get; init; } = .70m;
    public decimal SaturationFlow { get; init; } = 2200;
    public int PlanLanes { get; init; }
    public bool KhcsOddPlanLaneTotal { get; init; }
    public int PlanSignalLanes { get; init; }

    internal void Validate()
    {
        if (Name is null || !Enum.IsDefined(Mode) || !Enum.IsDefined(Target) || !Enum.IsDefined(DemandSource) ||
            DesignSpeed is not (70 or 80 or 100) && !(Table != null && DesignSpeed == 120) || LimitSpeed is not (70 or 80 or 90) ||
            (Table == null ? LaneWidth is not (3m or 3.25m or 3.5m) || Shoulder is not (0 or .5m or 1m or 1.5m)
                : LaneWidth is < 2.75m or > 10 || Shoulder is < 0 or > 20) ||
            Phf is <= 0 or > 1 || Heavy is < 0 or > 100)
            throw new InvalidDataException("속도, 차로폭, 측방여유폭, PHF와 중차량 비율을 확인하세요.");
        if (Ddhv is < 0 or > 100000 || Aadt is < 0 or > 10000000 || K is <= 0 or > 1 || D is <= 0 or > 1 ||
            SignalDensity < 0 || AccessDensity is < 0 or > 1000 || CriticalGreen is <= 0 or > 1 ||
            SaturationFlow is <= 0 or > 4000 || PlanLanes is 1 or < 0 or > 8 || (KhcsOddPlanLaneTotal && PlanLanes is 0 or 8) ||
            PlanSignalLanes is < 0 or > 10 ||
            Segments is null)
            throw new InvalidDataException("설계 교통량, 임계 신호 조건 또는 검토 차로 수를 확인하세요.");
        foreach (var segment in Segments)
            (segment ?? throw new InvalidDataException("비어 있는 소구간이 있습니다.")).Validate(Table == null ? 200 : 300);
        if (KhcsRepresentative is { Lanes: < 2 or > 8 } or { Lanes: 8, KhcsOddLaneTotal: true } or { Volume: < 0 or > 100000 })
            throw new InvalidDataException("KHCS 대표값의 편도 2~8차로와 교통량을 확인하세요.");
    }
}

public readonly record struct MultilaneGeometryLoss(double Width, int Bend, int CarHill, int TruckHill, int Access)
{
    public const int BasicTruckSpeed = 80;
}

public sealed record MultilaneRow(MultilaneSegment Segment, double Peak, double Capacity, double Ratio, string Los,
    double? Density = null, double? Speed = null, double? MaxCar = null, double? Car = null, double? Truck = null,
    double GeometryLoss = 0, double CarSignalLoss = 0, double TruckSignalLoss = 0,
    double CarVolumeLoss = 0, double TruckVolumeLoss = 0)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public double WidthFactor { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public double HeavyVehicleFactor { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public int? UnadjustedLaneCapacity { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public MultilaneGeometryLoss GeometryTerms { get; init; }
}

public sealed record MultilaneDesign(double Ddhv, double Peak, double LinkLanes, double? SignalLanes,
    double LinkService, double? SignalService, double? LinkCapacity, double? SignalCapacity, double? Ratio,
    double? MaximumSpeed, double? Speed, double? Density, string? Los)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public double? MaximumSpeedIntercept { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool AppliesSpeedReduction { get; init; }
}

public sealed record MultilaneResult(MultilaneType Type, MultilaneInput Input, IReadOnlyList<MultilaneRow> Rows,
    string? Los, double? Speed, double? Density, MultilaneDesign? Design, IReadOnlyList<string> Warnings)
{
    public bool IsBetaComparison { get; init; }
    public double? OverallRatio { get; init; }
}

public static class MultilaneAnalysis
{
    private const decimal SignalLimit = 1m / 3m;
    private static readonly double[][] SignalCar = [[4, 9], [3, 7], [2, 5], [1, 4], [1, 2]];
    private static readonly double[][] SignalTruck = [[3, 8], [2, 6], [2, 5], [1, 3], [1, 2]];
    private static readonly double[][] FlowCar =
    [
        [1,1,1], [1,1,2], [1,2,3], [2,2,4], [2,3,5], [3,4,6], [4,5,7], [4,6,8],
        [6,8,10], [8,10,12], [9,11,16], [12,14,19], [16,19,22], [20,23,24],
    ];
    private static readonly double[][] FlowTruck =
    [
        [1,1,3], [1,2,4], [2,2,4], [2,3,5], [2,3,6], [3,4,7], [3,4,8], [4,5,9],
        [4,6,10], [5,7,12], [6,8,14], [7,9,17], [9,12,20], [10,15,24],
    ];
    private static readonly double[][] SignalService =
        [[200,250,350], [500,600,800], [800,900,1250], [950,1100,1500], [1100,1500,1750]];

    public static MultilaneType Classify(MultilaneInput input)
    {
        var signalSegments = input.Segments.Where(segment => segment.LengthKm > 0 && segment.GreenRatio >= .60m && segment.Signals > 0);
        var design = input.Mode == MultilaneMode.Design;
        // The table's 0.33 is the rounded reciprocal of a 3 km mean spacing.
        var exceedsLimit = design ? input.SignalDensity > SignalLimit :
            signalSegments.Any(segment => 3m * segment.Signals > segment.LengthKm);
        if (exceedsLimit) return MultilaneType.Arterial;
        var hasSignals = design ? input.SignalDensity > 0 : signalSegments.Any();
        if (hasSignals && (input.DesignSpeed == 100 || input.GradeSeparated)) return MultilaneType.Incompatible;
        if (!hasSignals && input.DesignSpeed != 70) return MultilaneType.TypeI;
        return MultilaneType.TypeII;
    }

    public static MultilaneResult Calculate(MultilaneInput input)
    {
        input.Validate();
        var notes = new List<string>();
        if (input.Mode == MultilaneMode.Operation && input.Segments.Length == 0)
            throw new InvalidDataException("분석할 소구간을 추가하세요.");
        if (input.Mode == MultilaneMode.Operation && input.Segments.Any(s => s.Signals > 0 && s.GreenRatio < .60m))
            throw new InvalidDataException("g/C 0.60 미만 교차로는 제8장 지체를 별도 평가합니다. 구간에서 분리하고 제6장에는 해당 신호를 제외해 입력하세요.");
        if (input.Mode == MultilaneMode.Operation)
        {
            for (var i = 0; i < input.Segments.Length; i++)
            {
                var segment = input.Segments[i];
                if (segment.WorkLengthKm == 0 || segment.ObservedWorkCapacity.HasValue) continue;
                if (input.DesignSpeed == 70)
                    throw new InvalidDataException($"소구간 {i + 1} · 편람 표 2-13에 70km/h 공사 기본 용량이 없습니다. 현장에서 확인한 최종 공사 용량을 입력하세요.");
                if (segment.Lanes > 4 || segment.WorkOpenLanes == segment.Lanes)
                    throw new InvalidDataException($"소구간 {i + 1} · 편람 표 2-14에 해당 개방 차로 조합이 없습니다. 현장에서 확인한 최종 공사 용량을 입력하세요.");
            }
        }

        var type = Classify(input);
        if (type == MultilaneType.Arterial)
            throw new InvalidDataException("신호등 밀도가 1/3개/km를 초과합니다. 제12장 도시부 간선도로 대상입니다.");
        if (type == MultilaneType.Incompatible)
            throw new InvalidDataException("신호가 있는 구간과 완전 입체교차 또는 100km/h 조건이 함께 입력되었습니다. 구간을 분할하거나 도로 조건을 확인하세요.");

        var heavy = (double)(input.Heavy + (input.Table?.Heavy ?? 0)) / 100;
        var fhv = input.Table is { } terms
            ? HighwayAnalysis.HeavyVehicles(type == MultilaneType.TypeI ? terms.Slope : 0, terms.SlopeLength,
                terms.Light, input.Heavy, terms.Heavy).Factor
            : 1 / (1 + heavy * .5);
        if (input.Mode == MultilaneMode.Design)
        {
            var design = Design(input, type, fhv, notes);
            return new(type, input, [], design.Los, design.Speed, design.Density, design, notes);
        }

        foreach (var segment in input.Segments.Where(segment => segment.ObservedWorkCapacity.HasValue))
            notes.Add($"{segment.Name} · 현장 공사 용량 {segment.ObservedWorkCapacity:G}대/시를 적용했습니다.");
        var rows = input.Segments.Select(segment => type == MultilaneType.TypeI
            ? TypeIRow(input, segment, fhv) : TypeIIRow(input, segment, heavy, fhv, notes,
                widthLoss: input.Table == null ? null : WidthLoss(input))).ToArray();
        if (type == MultilaneType.TypeI)
        {
            var worst = rows.OrderByDescending(r => r.Ratio).First();
            return new(type, input, rows, worst.Los, null, worst.Density, null, notes);
        }

        var length = 0m;
        var time = 0d;
        var correction = 0d;
        foreach (var row in rows)
        {
            length += row.Segment.LengthKm;
            // Keep accumulated travel-time rounding from moving long routes across a LOS boundary.
            var increment = (double)row.Segment.LengthKm / row.Speed!.Value - correction;
            var nextTime = time + increment;
            correction = (nextTime - time) - increment;
            time = nextTime;
        }
        var speed = (double)length / time;
        return new(type, input, rows, SpeedLos(input.DesignSpeed, speed), speed, null, null, notes);
    }

    internal static decimal KhcsOperationSignalDensity(MultilaneInput input) =>
        input.KhcsUsesExplicitSignalDensity || input.SignalDensity != 0 ? input.SignalDensity :
            input.Segments.Select(segment => segment.Signals / segment.LengthKm).DefaultIfEmpty(0).Max();

    internal static bool KhcsUsesRepresentative(MultilaneInput input, decimal signalDensity) =>
        input.DesignSpeed == 100 || input.GradeSeparated || signalDensity == 0;

    internal static void ValidateKhcsDesign(MultilaneInput input)
    {
        if (input.DemandSource == HighwayDesignDemand.Aadt || input.PlanSignalLanes != 0)
            throw new InvalidDataException("KHCS 계획·설계는 DDHV 직접 입력과 단로부·임계교차로 동일 차로 수를 사용합니다.");
        if (input.Ddhv is < 1 or > 20000 || input.Ddhv != decimal.Truncate(input.Ddhv))
            throw new InvalidDataException("KHCS 계획·설계의 DDHV는 1~20,000대/시 범위의 정수를 입력하세요.");
    }

    public static MultilaneResult CalculateBetaComparison(MultilaneInput input)
    {
        input.Validate();
        if (input.LimitSpeed != Math.Min(input.DesignSpeed, 90) || input.SaturationFlow != 2200)
            throw new InvalidDataException("KHCS 베타 대조는 기본 제한속도와 포화교통류율 2,200을 사용합니다.");
        if (input.Segments.Any(segment => segment.ObservedCarMaximum.HasValue ||
            segment.TunnelLengthM > 0 || segment.WorkLengthKm > 0))
            throw new InvalidDataException("KHCS 베타에서 입력할 수 있는 소구간 조건으로 대조하세요. 관측 최대속도·터널·공사 조건은 편람 분석에서 사용합니다.");

        var heavy = (double)input.Heavy / 100;
        var fhv = 1 / (1 + heavy * .5);
        var notes = new List<string> { input.Mode == MultilaneMode.Design
            ? "KHCS 2026 베타 대조 · 계획·설계" : $"KHCS 2026 베타 대조 · 설계속도 {input.DesignSpeed}km/h 운영" };
        if (Classify(input) == MultilaneType.Arterial)
            notes.Add("편람 기준으로는 신호등 밀도 1/3개/km를 초과하므로 제12장 도시부 간선도로 대상입니다.");
        if (input.Mode == MultilaneMode.Design)
        {
            ValidateKhcsDesign(input);
            var type = KhcsUsesRepresentative(input, input.SignalDensity) ? MultilaneType.TypeI : MultilaneType.TypeII;
            if (type == MultilaneType.TypeII) ValidateKhcsSignalDensity((double)input.SignalDensity);
            var design = Design(input, type, fhv, notes, betaComparison: true);
            return new(type, input, [], design.Los, design.Speed, design.Density, design, notes) { IsBetaComparison = true };
        }

        var representativeOnly = KhcsUsesRepresentative(input, KhcsOperationSignalDensity(input));
        if (representativeOnly || input.Segments.All(segment => segment.Signals == 0))
        {
            var representative = representativeOnly ? input.KhcsRepresentative : null;
            if (representative is null && input.Segments.Length > 0 && (!representativeOnly || input.Segments.Length == 1))
                representative = new(input.Segments[0].Lanes, input.Segments[0].Volume);
            if (representative is null)
                throw new InvalidDataException("KHCS 대조에 사용할 대표 교통량과 편도 차로 수를 입력하세요.");
            var row = TypeIRow(input, new("본선", 1, representative.Lanes, representative.Volume), fhv, betaComparison: true);
            notes.Add("유형 I · 대표 교통량과 차로 수로 밀도를 산정합니다.");
            return new(MultilaneType.TypeI, input, [row], row.Los, null, row.Density, null, notes)
                { IsBetaComparison = true, OverallRatio = row.Ratio };
        }

        var density = input.Segments.Max(segment => segment.Signals / (double)segment.LengthKm);
        ValidateKhcsSignalDensity(density);
        if (input.Segments.Any(segment => segment.GreenRatio is > 0 and < .5995m))
            notes.Add("g/C 0.60 미만 교차로의 지체는 편람 제8장에서 별도로 평가합니다.");
        var rows = input.Segments.Select(segment => TypeIIRow(input, segment, heavy, fhv, notes, betaComparison: true)).ToArray();
        var length = rows.Sum(row => (double)row.Segment.LengthKm);
        var time = rows.Where(row => row.Speed > 0).Sum(row => (double)row.Segment.LengthKm / row.Speed!.Value);
        var speed = time > 0 ? length / time : 0;
        var ratio = rows.Sum(row => (double)row.Segment.LengthKm * row.Ratio) / length;
        return new(MultilaneType.TypeII, input, rows,
            SpeedLos(input.DesignSpeed, speed, betaComparison: true,
                aggregateLengths: rows.Select(row => (double)row.Segment.LengthKm).ToArray()),
            speed, null, null, notes) { IsBetaComparison = true, OverallRatio = ratio };
    }

    private static void ValidateKhcsSignalDensity(double density)
    {
        if (Math.Round(density, 2, MidpointRounding.AwayFromZero) > .33)
            throw new InvalidDataException("KHCS 베타의 유형 II 신호등 밀도 상한을 초과해 제12장 도시부 간선도로에서 평가합니다.");
    }

    private static MultilaneRow TypeIRow(MultilaneInput input, MultilaneSegment segment, double fhv, bool betaComparison = false)
    {
        var peak = (double)segment.Volume / (double)input.Phf;
        var capacity = SegmentCapacity(input, segment, fhv, typeOne: true);
        var state = HighwayAnalysis.EvaluateTraffic((double)segment.Volume, peak, capacity, (input.DesignSpeed - 80) / 20, betaComparison);
        var maximum = segment.TunnelLengthM > 0 || segment.WorkLengthKm > 0
            ? (double?)segment.ObservedCarMaximum ?? MaximumCar(input, segment).Speed : (double?)null;
        return new(segment, peak, capacity, state.VolumeCapacityRatio, state.Grade,
            betaComparison ? state.Density : state.EstimatedDensity, MaxCar: maximum)
        {
            WidthFactor = Width(input, segment.Lanes),
            HeavyVehicleFactor = fhv,
            UnadjustedLaneCapacity = segment is { TunnelLengthM: 0, WorkLengthKm: 0, ObservedWorkCapacity: null, Signals: 0 }
                ? HighwayAnalysis.BasicLaneCapacity(input.DesignSpeed) : null,
        };
    }

    private static double SegmentCapacity(MultilaneInput input, MultilaneSegment segment, double fhv, bool typeOne)
    {
        var tunnel = segment.TunnelLengthM > 0 ? HighwayAnalysis.TunnelLengthFactor(segment.TunnelLengthM) : 1;
        var signal = segment.Signals > 0 ? (double?)(segment.Lanes * input.SaturationFlow * segment.GreenRatio) : null;
        if (segment.ObservedWorkCapacity is { } observed)
        {
            // The measurement already includes conditions at the work site.
            var workCapacity = (double)observed;
            return signal is { } signalCapacity ? Math.Min(workCapacity, signalCapacity * fhv * tunnel) : workCapacity;
        }
        var width = Width(input, segment.Lanes);
        var link = typeOne ? HighwayAnalysis.BasicLaneCapacity(input.DesignSpeed) * segment.Lanes * width : 2000d * segment.Lanes;
        if (segment.WorkLengthKm > 0)
            link = HighwayAnalysis.WorkLaneCapacity(input.DesignSpeed) * segment.WorkOpenLanes * width *
                HighwayAnalysis.WorkClosureFactor(segment.Lanes, segment.WorkOpenLanes) *
                HighwayAnalysis.WorkLengthFactor(input.DesignSpeed, segment.WorkLengthKm);
        var capacity = signal is { } signalLimit ? segment.WorkLengthKm > 0 ? Math.Min(link, signalLimit) : signalLimit : link;
        return capacity * fhv * tunnel * (typeOne ? (double)(input.Table?.Other ?? 1) : 1);
    }

    private static (double Speed, double CarLoss, double TruckLoss, MultilaneGeometryLoss Terms) MaximumCar(MultilaneInput input, MultilaneSegment segment,
        bool betaComparison = false, double? widthLoss = null)
    {
        var betaAccessDensity = betaComparison ? segment.Accesses / (double)segment.LengthKm : 0;
        bool WithinAccessDensity(int threshold) => betaComparison
            ? betaAccessDensity <= threshold
            : segment.Accesses <= threshold * segment.LengthKm;
        var width = widthLoss ?? (double)((1.5m - input.Shoulder) / .5m) +
            (input.LaneWidth == 3.5m ? 0 : input.LaneWidth == 3.25m ? 1 : 3);
        var bend = input.DesignSpeed == 100
            ? segment.Bendiness switch { <= 10 => 0, <= 20 => 1, <= 40 => 2, <= 60 => 3, _ => 4 }
            : segment.Bendiness switch { <= 10 => 0, <= 40 => 1, <= 60 => 2, _ => 3 };
        var hillIndex = UpperBand((double)segment.Hilliness, [2, 5, 10, 20, 30, 40, 50, 60, 70, 80]);
        int[] hillCar = input.DesignSpeed == 100
            ? [0, 1, 2, 4, 6, 9, 11, 13, 15, 17, 19] : [0, 1, 2, 4, 6, 8, 10, 12, 14, 16, 18];
        int[] hillTruck = [0, 3, 5, 10, 15, 19, 22, 25, 27, 28, 30];
        var accessLoss = segment.Accesses switch
        {
            0 => 0,
            _ when WithinAccessDensity(4) => 1,
            _ when WithinAccessDensity(8) => 2,
            _ when WithinAccessDensity(12) => 3,
            _ when WithinAccessDensity(16) => 4,
            _ when WithinAccessDensity(20) => 6,
            _ => 8,
        };
        var geometry = width + bend + hillCar[hillIndex] + accessLoss;
        var basic = input.DesignSpeed switch { 70 => 70, 100 => 97, _ => 87 };
        return (basic - geometry, geometry, width + hillTruck[hillIndex] + accessLoss,
            new(width, bend, hillCar[hillIndex], hillTruck[hillIndex], accessLoss));
    }

    internal static MultilaneRow SectionSpeed(MultilaneInput input, MultilaneSegment segment, double heavy, double fhv)
        => TypeIIRow(input, segment, heavy, fhv, [], widthLoss: WidthLoss(input));

    // Table 6-2, interpolated for the widths the section table accepts.
    private static double WidthLoss(MultilaneInput input)
    {
        var s = (3.5m - Math.Min(input.LaneWidth, 3.5m)) / .25m;
        var width = s <= 1 ? s : 1 + 2 * (Math.Min(s, 2) - 1);
        return (double)((1.5m - Math.Min(input.Shoulder, 1.5m)) / .5m + width);
    }

    private static MultilaneRow TypeIIRow(MultilaneInput input, MultilaneSegment segment, double heavy, double fhv, List<string> notes,
        bool betaComparison = false, double? widthLoss = null)
    {
        if (segment.Bendiness > 80 || segment.Hilliness > 90)
            notes.Add($"{segment.Name} · 선형 보정표의 상한값을 적용했습니다.");
        var peak = (double)segment.Volume / (double)input.Phf;
        var laneDemand = betaComparison ? (double)segment.Volume / (segment.Lanes * (double)input.Phf) :
            peak / (segment.WorkOpenLanes > 0 ? segment.WorkOpenLanes : segment.Lanes);
        var density = betaComparison ? segment.Signals / (double)segment.LengthKm : (double)(segment.Signals / segment.LengthKm);
        var (estimated, geometry, truckGeometry, geometryTerms) = MaximumCar(input, segment, betaComparison, widthLoss);
        var max = (double?)segment.ObservedCarMaximum ?? estimated;
        var signalBand = density <= .17 ? 0 : 1;
        var signalRow = ((double)segment.GreenRatio - .60) / .05;
        var sc = !betaComparison && density == 0 ? 0 : Interpolate(SignalCar, signalRow, signalBand);
        var st = !betaComparison && density == 0 ? 0 : Interpolate(SignalTruck, signalRow, signalBand);
        var flowBand = density <= .11 ? 0 : density <= .17 ? 1 : 2;
        var vc = laneDemand > 500 ? Interpolate(FlowCar, (laneDemand - 500) / 100, flowBand) : 0;
        var vt = laneDemand > 500 ? Interpolate(FlowTruck, (laneDemand - 500) / 100, flowBand) : 0;
        if (laneDemand > 1800) notes.Add($"{segment.Name} · 차로당 교통량이 표 6-7 상한을 초과해 최종 행을 준용했습니다.");
        var car = max - sc - vc;
        var truck = MultilaneGeometryLoss.BasicTruckSpeed - truckGeometry - st - vt;
        var speed = (1 - heavy) * car + heavy * truck;
        if (widthLoss.HasValue) speed = Math.Max(.1, speed);
        if (!betaComparison && speed <= 0) throw new InvalidDataException($"{segment.Name} · 추정 속도가 0 이하입니다. 관측 최대속도와 입력 조건을 확인하세요.");
        var laneCapacity = 2200 * (double)segment.GreenRatio;
        var capacity = betaComparison ? laneCapacity * segment.Lanes : SegmentCapacity(input, segment, fhv, typeOne: false);
        var ratio = betaComparison ? (laneCapacity > 0 ? laneDemand / laneCapacity : 0) : HighwayAnalysis.CapacityRatio(peak, capacity);
        if (ratio > 1 && (segment.TunnelLengthM > 0 || segment.WorkLengthKm > 0))
            notes.Add($"{segment.Name} · 보정 용량을 초과합니다. 속도 기준 서비스수준과 별도로 수요 수용 여부를 확인하세요.");
        return new(segment, peak, capacity, ratio, SpeedLos(input.DesignSpeed, speed, betaComparison), Speed: speed,
            MaxCar: max, Car: car, Truck: truck, GeometryLoss: geometry, CarSignalLoss: sc, TruckSignalLoss: st,
            CarVolumeLoss: vc, TruckVolumeLoss: vt)
        {
            GeometryTerms = geometryTerms,
        };
    }

    private static MultilaneDesign Design(MultilaneInput input, MultilaneType type, double fhv, List<string> notes,
        bool betaComparison = false)
    {
        var ddhv = (double)(input.DemandSource == HighwayDesignDemand.Aadt ? input.Aadt * input.K * input.D : input.Ddhv);
        if (ddhv <= 0) throw new InvalidDataException("중방향 설계시간 교통량 또는 AADT·K·D를 입력하세요.");
        var peak = ddhv / (double)input.Phf;
        var target = (int)input.Target;
        var linkMsf = (input.DesignSpeed == 100 ? new[] { 600, 1000, 1350, 1750, 2200 } : [500, 800, 1150, 1500, 2000])[target];
        var green = (double)input.CriticalGreen;
        var signal = type == MultilaneType.TypeII && input.SignalDensity > 0;
        var signalRow = SignalService[target];
        var signalMsf = green <= .6 ? Lerp(signalRow[0], signalRow[1], (green - .5) / .1)
            : Lerp(signalRow[1], signalRow[2], (green - .6) / .2);

        (double Lanes, double Service) Require(double basic)
        {
            if (betaComparison)
            {
                var narrowService = basic * Width(input, 2) * fhv;
                var demand = peak / narrowService - 1e-7;
                if (demand <= 2) return (Math.Max(1, Math.Ceiling(demand)), narrowService);
                var wideService = basic * Width(input, 3) * fhv;
                return (Math.Max(3, Math.Ceiling(peak / wideService - 1e-7)), wideService);
            }
            var service = basic * fhv * Width(input, 2);
            var lanes = Math.Ceiling(peak / service - 1e-8);
            if (lanes > 2)
            {
                service = basic * fhv * Width(input, 3);
                lanes = Math.Max(3, Math.Ceiling(peak / service - 1e-8));
            }
            return (Math.Max(lanes, 1), service);
        }

        var link = Require(linkMsf);
        var critical = signal ? Require(signalMsf) : ((double, double)?)null;
        var summary = new MultilaneDesign(ddhv, peak, link.Lanes, critical?.Item1, link.Service, critical?.Item2,
            null, null, null, null, null, null, null);
        if (input.PlanLanes == 0) return summary;
        if (type == MultilaneType.TypeI)
        {
            var row = TypeIRow(input, new(input.Name, 1, input.PlanLanes, (decimal)ddhv), fhv, betaComparison);
            return summary with { LinkCapacity = row.Capacity, Ratio = row.Ratio, Density = row.Density, Los = row.Los };
        }

        var linkCapacity = 2000 * input.PlanLanes * fhv;
        double? signalCapacity = signal ? (double)input.SaturationFlow * (input.PlanSignalLanes == 0 ? input.PlanLanes : input.PlanSignalLanes) * fhv * green : null;
        var ratio = peak / (signalCapacity ?? linkCapacity);
        var density = (double)input.SignalDensity;
        var alpha = input.LimitSpeed switch { 70 => 70, 80 => 90.76, _ => 98.41 };
        var free = alpha - .1094 * (double)input.AccessDensity - 54.37 * density + 59.06 * green * density;
        if (free <= 0) throw new InvalidDataException("식 6-13의 최대 통행속도가 0 이하입니다. 유출입 밀도를 확인하세요.");
        var applySpeedReduction = betaComparison || peak / input.PlanLanes > 500;
        var speed = applySpeedReduction ? free / (1 + .51 * Math.Pow(ratio, 3.55)) : free;
        if (peak > Math.Min(linkCapacity, signalCapacity ?? linkCapacity))
            notes.Add("설계안 용량이 첨두 수요보다 낮습니다. 속도 기준 LOS와 별도로 용량을 확인하세요.");
        return summary with { LinkCapacity = linkCapacity, SignalCapacity = signalCapacity, Ratio = ratio,
            MaximumSpeed = free, Speed = speed, Los = SpeedLos(input.LimitSpeed, speed, betaComparison),
            MaximumSpeedIntercept = alpha, AppliesSpeedReduction = applySpeedReduction };
    }

    public static double[] SpeedThresholds(int speedClass) =>
        speedClass == 70 ? [70, 68, 61, 54, 46] : [86, 84, 76, 68, 58];

    private static string SpeedLos(int speedClass, double speed, bool betaComparison = false, double[]? aggregateLengths = null)
    {
        var bounds = SpeedThresholds(speedClass);
        if (!betaComparison) return "ABCDEF"[ResultNumber.Band(speed, bounds, ResultMeasure.HigherInclusive)].ToString();
        var level = Array.FindIndex(bounds, threshold => speed >= (aggregateLengths is not null ?
            aggregateLengths.Sum() / aggregateLengths.Sum(length => length / threshold) :
            threshold));
        return level < 0 ? "F" : "ABCDE"[level].ToString();
    }

    private static double Width(MultilaneInput input, int lanes) =>
        HighwayAnalysis.WidthFactor(new HighwayInput { LaneWidth = input.LaneWidth, MedianClearance = input.Shoulder,
            ShoulderClearance = input.Shoulder, Obstacle = input.Table?.Obstacle ?? HighwayObstacle.Shoulder }, lanes);

    private static int UpperBand(double n, double[] limits)
    {
        var index = Array.FindIndex(limits, cutoff => n <= cutoff);
        return index < 0 ? limits.Length : index;
    }

    private static double Interpolate(double[][] source, double position, int column)
    {
        var x = Math.Clamp(position, 0, source.Length - 1);
        var lower = Math.Min((int)x, source.Length - 2);
        return Lerp(source[lower][column], source[lower + 1][column], x - lower);
    }

    private static double Lerp(double a, double b, double fraction) => a + Math.Clamp(fraction, 0, 1) * (b - a);
}

public static class MultilaneExamples
{
    private const string TypeIExampleName = "예제 1 · 유형 I 운영";

    public static MultilaneInput Load(int number) => number switch
    {
        1 => new() { Name = TypeIExampleName, Phf = .95m, GradeSeparated = true, LaneWidth = 3, Shoulder = .5m, Heavy = 10,
            Segments = [new(TypeIExampleName, 1, 3, 2500)] },
        2 => new() { Name = "예제 2 · 유형 II 운영", Phf = .95m, Heavy = 5,
            Segments = [new("구간 1", 4, 2, 1900, 2, 6, 2, 1, .75m, 140), new("구간 2", 3, 2, 2500, 3, 6, 2, 1, .80m, 120)] },
        3 => new() { Name = "예제 3 · 필요 차로 수", Phf = .95m, Mode = MultilaneMode.Design, Heavy = 15,
            Ddhv = 3000, SignalDensity = .33m, CriticalGreen = .60m },
        4 => new() { Name = "예제 4 · 설계안 용량·속도", Phf = .95m, Mode = MultilaneMode.Design, Heavy = 5,
            Ddhv = 2300, SignalDensity = .25m, AccessDensity = 1.125m, PlanLanes = 2 },
        _ => throw new ArgumentOutOfRangeException(nameof(number)),
    };
}
