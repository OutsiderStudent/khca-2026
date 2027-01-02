using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

// 진행 방향 코드. 북쪽 접근로(SB)부터 시계 방향이며 네 칸 떨어진 두 접근로가 서로 마주 본다.
public enum GradeDirection { SB, SWB, WB, NWB, NB, NEB, EB, SEB }
public enum GradeRoad { Minor, Major1, Major2 }
public enum GradeLeftCondition { OpposingLanes, Radius }
public enum GradeRightTurn { Green, Red, Mixed, RightSignal }

public sealed record GradeConditions
{
    public double LaneWidth { get; init; } = 3;
    public double Grade { get; init; }
    public GradeLeftCondition LeftCondition { get; init; }
    public double LeftRadius { get; init; } = 16;
    public int OpposingLanes { get; init; } = 2;
    public int LaneOrder { get; init; } = 1;
    public double LeftAngle { get; init; } = 90;
    public GradeRightTurn RightTurn { get; init; }
    public double RedRightPercent { get; init; } = 50;

    // 2026 도로용량편람 표 8-14
    [JsonIgnore]
    public double LeftEquivalent => LeftAngle >= 120 ? 1 : SignalAnalysis.LeftTurnEquivalent(new()
    {
        LeftRadius = LeftCondition == GradeLeftCondition.Radius ? LeftRadius : 0, OpposingLanes = OpposingLanes,
    }, LaneOrder);

    [JsonIgnore]
    public double RightEquivalent => RightTurn switch
    {
        GradeRightTurn.Red => 2,
        GradeRightTurn.Mixed => 1.2 + .8 * RedRightPercent / 100,
        _ => 1.2,
    };
}

public sealed record GradeApproach
{
    public GradeDirection Direction { get; init; }
    public int Lanes { get; init; } = 2;
    public double Left { get; init; }
    public double Through { get; init; }
    public double Right { get; init; }
    public double HeavyPercent { get; init; }
    public GradeRoad Road { get; init; }
    public GradeConditions Conditions { get; init; } = new();
    // 보정계수 직접 입력. 도로·이동류 보정계수는 차로폭, 경사, 이동류 보정계수를 곱한 값이다.
    public double? DirectRoadFactor { get; init; }
    public double? DirectHeavyFactor { get; init; }
    // 신호교차로 파일의 차로 구성 표시. 예: 좌 | 직 | 직·우
    public string LaneLayout { get; init; } = "";
    [JsonIgnore]
    public double Total => Left + Through + Right;
}

public sealed record GradeSettings
{
    public bool DirectFactors { get; init; }
    public bool SeparateConditions { get; init; }
    public GradeConditions Common { get; init; } = new();
    public double LaneCapacity { get; init; } = 1800;
    public double RightLaneCapacity { get; init; } = 600;
    public double Cycle { get; init; } = 80;
    public double EffectiveGreen { get; init; } = 36;
    public double LeftPerCycle { get; init; } = 2;
    public double UsePercent { get; init; } = 90;
}

public sealed record GradeSignalSource
{
    public string FileName { get; init; } = "";
    public string Path { get; init; } = "";
    public double Volume { get; init; }
    public double? Delay { get; init; }
    public string? Los { get; init; }
    public bool LanesConfirmed { get; init; }
}

public sealed record GradeInput
{
    public IReadOnlyList<GradeApproach> Approaches { get; init; } = [];
    // 사용자가 주도로를 바꾸지 않았으면 형태와 교통량에 따라 다시 추천한다.
    public bool RoadsChosen { get; init; }
    public bool CommonHeavy { get; init; }
    public double CommonHeavyPercent { get; init; } = 20;
    public GradeSettings Settings { get; init; } = new();
    public GradeSignalSource? Source { get; init; }

    public static GradeInput New() => GradeAnalysis.RecommendRoads(new()
    {
        Approaches = [new() { Direction = GradeDirection.SB }, new() { Direction = GradeDirection.WB },
            new() { Direction = GradeDirection.NB }, new() { Direction = GradeDirection.EB }],
    });
}
