using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public enum ControlType { TwoWayStop, Uncontrolled }
public enum Approach { North, East, South, West }
public enum MajorAxis { NorthSouth, EastWest }
public enum LanePlan { Shared, LeftExclusive, RightExclusive, AllExclusive }
public enum Turn { Left, Through, Right }

public sealed record Traffic(int Light = 0, int Heavy = 0)
{
    public long Observed => (long)Light + Heavy;
    internal long AdjustedTenths => 10L * Light + 18L * Heavy;
    public double Adjusted => AdjustedTenths / 10d;
}

public sealed record ApproachInput(LanePlan Lanes, Traffic Left, Traffic Through, Traffic Right)
{
    public static ApproachInput Empty { get; } = new(LanePlan.Shared, new(), new(), new());

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Traffic? RightmostThrough { get; init; }

    public Traffic For(Turn turn) => turn switch
    {
        Turn.Left => Left,
        Turn.Through => Through,
        Turn.Right => Right,
        _ => throw new ArgumentOutOfRangeException(nameof(turn)),
    };
}

public sealed record UnsignalizedKhcsGeometry(
    string MajorWidth = "3.50", string MajorShoulder = "0.50", string MajorSpeed = "60",
    string MinorWidth = "3.25", string MinorShoulder = "0.30", string MinorSpeed = "40");

public sealed record UnsignalizedInput(
    string Name, ControlType Control, Approach? Missing, MajorAxis Major, bool TwoLaneMajor,
    bool MajorRightTurnLane, bool MinorExemptRightTurn, double Hours, ApproachInput[] Approaches)
{
    public UnsignalizedKhcsGeometry? KhcsGeometry { get; init; }
    public bool HoursBlank { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTime? SurveyedAt { get; init; }
    internal double EffectiveHours => Hours > 0 ? Hours : 1;

    public static UnsignalizedInput Empty() => new("", ControlType.TwoWayStop, null, MajorAxis.EastWest,
        false, false, false, 1, [ApproachInput.Empty, ApproachInput.Empty, ApproachInput.Empty, ApproachInput.Empty]);

    public static Approach Exit(Approach source, Turn turn) => (Approach)(((int)source + (int)turn + 1) % 4);

    public bool Exists(Approach source, Turn turn) => source != Missing && Exit(source, turn) != Missing;

    internal bool UsesRightmostThrough(Approach source) => Control == ControlType.TwoWayStop && TwoLaneMajor &&
        UnsignalizedAnalysis.IsMajor(source, Major) && Exists(source, Turn.Through);

    public void Validate()
    {
        if (Name is null || Name.Length > 300 || !Enum.IsDefined(Control) || !Enum.IsDefined(Major) ||
            Missing is { } missing && !Enum.IsDefined(missing) || !double.IsFinite(Hours) || Hours < 0 ||
            Approaches is not { Length: 4 })
            throw new InvalidDataException("교차로 기본 정보와 분석시간(0 이상)을 확인하세요.");
        for (var index = 0; index < Approaches.Length; index++)
        {
            var entry = Approaches[index];
            if (entry is null || !Enum.IsDefined(entry.Lanes) ||
                new[] { entry.Left, entry.Through, entry.Right }.Any(value => value is null || value.Light < 0 || value.Heavy < 0))
                throw new InvalidDataException("접근로 차로 구성과 교통량을 확인하세요.");

            if (entry.RightmostThrough is not { } observed) continue;
            var source = (Approach)index;
            if (observed.Light < 0 || observed.Heavy < 0 ||
                UsesRightmostThrough(source) && (observed.Light > entry.Through.Light || observed.Heavy > entry.Through.Heavy))
                throw new InvalidDataException($"{UnsignalizedAnalysis.ApproachName(source)}측 오른쪽 차로 직진 교통량은 차종별로 전체 직진 교통량 이내의 0 이상 값을 입력하세요.");
        }
    }
}
