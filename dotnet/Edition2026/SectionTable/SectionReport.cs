using static Khcm.Edition2026.SectionField;

namespace Khcm.Edition2026;

/// <summary>Recalculates one table row with the report engine. A report is made only when the
/// result is the one shown in the table.</summary>
public static class SectionReport
{
    public static HighwayResult Freeway(SectionAnalysis analysis,string route)
    {
        var expected=Formal(analysis);
        var result=HighwayAnalysis.Calculate(FreewaySectionProject.ToDetail(analysis,route) with
            { OtherFactor=analysis.Applied.Value(Other) });
        Match(expected,result.PeakFlow,result.Capacity,result.VolumeCapacityRatio,result.EstimatedDensity,null,result.Grade);
        return result;
    }

    public static MultilaneResult Multilane(SectionAnalysis analysis,string route)
    {
        var expected=Formal(analysis);
        var row=analysis.Applied;
        decimal N(SectionField field)=>row.Value(field);
        bool interrupted=row.Interrupted;
        var segment=new MultilaneSegment(row.Text(Segment),interrupted ? N(Length) : 1,(int)N(Lanes)/2,analysis.Volume!.Value,
            interrupted ? (int)N(Access) : 0,interrupted ? N(Bend) : 0,interrupted ? N(Hill) : 0,
            interrupted ? (int)N(Signals) : 0,expected.GreenRatio ?? 1,interrupted ? N(Cycle) : 0,
            interrupted && row.ContainsKey(Maximum) ? N(Maximum) : null,N(Tunnel));
        var result=MultilaneAnalysis.Calculate(new MultilaneInput
        {
            Name=string.Join(" ",route,segment.Name).Trim(), DesignSpeed=expected.AppliedSpeed,
            LimitSpeed=Math.Min(90,expected.AppliedSpeed), Phf=N(Phf), Heavy=N(Middle), LaneWidth=N(Width), Shoulder=N(Clearance),
            Segments=[segment],
            Table=new(row.Text(Obstacle)=="양쪽" ? HighwayObstacle.Both : HighwayObstacle.Shoulder,
                N(Light),N(Heavy),interrupted ? 0 : N(Slope),interrupted ? 0 : N(SlopeLength),interrupted ? 1 : N(Other))
        });
        var part=result.Rows.Single();
        Match(expected,part.Peak,part.Capacity,part.Ratio,result.Density,part.Speed,result.Los);
        return result;
    }

    private static SectionResult Formal(SectionAnalysis analysis)
    {
        var result=analysis.Result ?? throw new InvalidDataException("구간 입력값을 확인하세요.");
        if(result.Reference!=null)
            throw new InvalidDataException($"참고 등급 구간은 분석지로 만들지 않습니다.\n{result.Reference}");
        return result;
    }

    private static void Match(SectionResult table,double peak,double capacity,double ratio,double? density,double? speed,string? grade)
    {
        static bool Same(double? a,double? b)=>a.HasValue==b.HasValue &&
            (!a.HasValue || Math.Abs(a.Value-b!.Value)<=1e-9*Math.Max(1,Math.Abs(a.Value)));
        if(grade!=table.Los || !Same(peak,table.PeakFlow) || !Same(capacity,table.Capacity) || !Same(ratio,table.Vc) ||
            !Same(density,table.DensityValue) || !Same(speed,table.TravelSpeed))
            throw new InvalidDataException("분석지 결과가 분석표와 다릅니다. 이 구간의 입력값을 알려 주세요.");
    }
}
