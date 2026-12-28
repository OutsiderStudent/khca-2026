using System.Text.Json;
using static Khcm.Edition2026.SignalDirection;

namespace Khcm.Edition2026;

// The project of 결합부 from two signalised junctions. It keeps both junctions, so the file opens without theirs.
public static class DiamondPairFiles
{
    public const string Facility = "diamond-pair";

    public static bool IsPair(string path) => HighwayFiles.IsProjectPath(path) && FacilityProject.IsFacility(path, Facility);

    public static DiamondPairInput Read(string path)
    {
        var input = FacilityProject.Read<DiamondPairInput>(path, Facility, "연결로–일반도로 결합부");
        Check(input);
        return input;
    }

    public static void Write(string path, DiamondPairInput input)
    {
        Check(input);
        FacilityProject.Write(path, Facility, input);
    }

    // Whether a junction still has the values that were taken from it, and whether its phases do.
    public static bool Same(SignalInput one, SignalInput other) => JsonSerializer.Serialize(one) == JsonSerializer.Serialize(other);
    public static bool SamePlan(SignalInput one, SignalInput other) => JsonSerializer.Serialize(one.Stages) == JsonSerializer.Serialize(other.Stages);

    private static void Check(DiamondPairInput input)
    {
        static bool Valid(double? value, double max) => value is null || double.IsFinite(value.Value) && value >= 0 && value <= max;
        if (!Valid(input.Distance, 10000) || !Valid(input.Offset, 1000) || !Valid(input.CountedOffset, 1000) || input.Movements is null ||
            input.Movements.Any(item => item is null || !Enum.IsDefined(item.Leg) || item.Turn is not (SignalTurn.Left or SignalTurn.Through or SignalTurn.Right) ||
                !Valid(item.Volume, 20000) || !Valid(item.Standing, 500) || item.LaneUse is { } use && !(use is >= 1 and <= 2)) ||
            input.Movements.Select(item => (item.Leg, item.Turn)).Distinct().Count() != input.Movements.Count)
            throw new InvalidDataException("결합부 파일의 거리, 신호 시작 차이와 이동류 값을 확인하세요.");
        if (input.First is { } first) SignalFiles.CheckStructure(first);
        if (input.Second is { } second) SignalFiles.CheckStructure(second);
    }
}

// The two examples of Chapter 9 as the two junctions that they consist of.
public static class DiamondPairExamples
{
    private const SignalTurn L = SignalTurn.Left, T = SignalTurn.Through, R = SignalTurn.Right;

    private static SignalVolume Mixed(double volume) => new(volume * .95, volume * .05);
    private static SignalStage Stage(double green, double yellow, params (SignalDirection, SignalTurn)[] moves) =>
        new() { Green = green, Yellow = yellow, Permissions = moves.Select(move => new SignalPermission(move.Item1, move.Item2)).ToArray() };
    private static SignalApproach Road(SignalDirection direction, double phf, SignalTurn[] lanes, double left = 0, double through = 0, double right = 0, double grade = 0) => new()
    {
        Direction = direction, Phf = phf, Grade = grade, LeftRadius = 25, Lanes = lanes.Select(turns => new SignalLane(turns, 3.5)).ToArray(), Left = Mixed(left), Through = Mixed(through), Right = Mixed(right),
    };

    public static DiamondPairInput Load(int number) => number == 1 ? new()
    {
        Distance = 90,
        First = new()
        {
            Name = "가IC 서측 교차로", Approaches = [Road(Eastbound, .95, [T, T, T, R], 0, 2645, 250), Road(Westbound, .95, [L, T, T, T], 575, 730), Road(Southbound, .95, [L, R], 74, 0, 114, 2)],
            Stages = [Stage(27, 3, (Westbound, L | T)), Stage(42, 3, (Eastbound, T), (Westbound, T)), Stage(22, 3, (Southbound, L))],
        },
        Second = new()
        {
            Name = "가IC 동측 교차로", Approaches = [Road(Eastbound, .95, [L, T, T, T], 810, 1909), Road(Westbound, .95, [T, T, T, R], 0, 1073, 132), Road(Northbound, .95, [L, R], 228, 0, 251, 2)],
            Stages = [Stage(27, 3, (Northbound, L)), Stage(42, 3, (Eastbound, T), (Westbound, T)), Stage(22, 3, (Eastbound, L | T))],
        },
        Movements = Standing(0, 4, .45, 0, 0, 0),
    } : new()
    {
        Distance = 120,
        First = new()
        {
            Name = "가IC 서측 교차로", Approaches = [Road(Eastbound, .97, [T, T, T | R], 0, 1100, 110), Road(Westbound, .97, [L, T, T, T], 285, 925), Road(Southbound, .97, [L, R], 185, 0, 120, 2)],
            Stages = [Stage(30, 5, (Westbound, L | T)), Stage(25, 5, (Eastbound, T), (Westbound, T)), Stage(30, 5, (Southbound, L))],
        },
        Second = new()
        {
            Name = "가IC 동측 교차로", Approaches = [Road(Eastbound, .97, [L, T, T, T], 200, 1085), Road(Westbound, .97, [T, T, T | R], 0, 1085, 180), Road(Northbound, .97, [L, R], 125, 0, 210, 2)],
            Stages = [Stage(30, 5, (Eastbound, T), (Westbound, T)), Stage(25, 5, (Eastbound, L | T)), Stage(30, 5, (Northbound, L))],
        },
        Movements = Standing(0, 3, .46, 0, 3, .52),
    };

    internal static DiamondPairMovement[] Standing(double west, double north, double eastLink, double east, double south, double westLink) =>
    [
        new(DiamondLeg.WestRoad, T) { Standing = west }, new(DiamondLeg.NorthRamp, L) { Standing = north }, new(DiamondLeg.EastLink, T) { Standing = eastLink },
        new(DiamondLeg.EastRoad, T) { Standing = east }, new(DiamondLeg.SouthRamp, L) { Standing = south }, new(DiamondLeg.WestLink, T) { Standing = westLink },
    ];
}
