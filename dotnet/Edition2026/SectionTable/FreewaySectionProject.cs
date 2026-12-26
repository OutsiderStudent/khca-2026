using static Khcm.Edition2026.SectionField;

namespace Khcm.Edition2026;

public sealed record FreewaySectionProject(HighwayInput Detail, SectionRow[] Rows)
{
    public const string Facility = "freeway-sections";

    public static bool IsTable(string path) =>
        HighwayFiles.IsProjectPath(path) && FacilityProject.IsFacility(path,Facility);

    public static FreewaySectionProject Open(string path)
    {
        if(!IsTable(path)) return new(HighwayFiles.Read(path),[]);
        var project=FacilityProject.Read<FreewaySectionProject>(path,Facility,"고속도로 기본구간 분석표");
        project.Validate();
        return project;
    }

    private void Validate()
    {
        if(Detail==null || Rows==null || Rows.Length>SectionRow.Limit ||
           Rows.Any(row=>row==null || row.Any(cell=>!SectionLayout.Freeway.Accepts(cell.Key) ||
               string.IsNullOrWhiteSpace(cell.Value) || !SectionRow.Normalize(cell.Key,cell.Value,out var value) ||
               value!=cell.Value)))
            throw new InvalidDataException("고속도로 분석표의 행 수와 입력값을 확인하세요.");
        Detail.Validate();
    }

    public void Save(string path)
    {
        Validate();
        int length=Array.FindLastIndex(Rows,row=>row.Count!=0)+1;
        if(length==0) HighwayFiles.Write(path,Detail);
        else FacilityProject.Write(path,Facility,this with { Rows=Rows[..length] });
    }

    public static HighwayInput ToDetail(SectionAnalysis analysis,string route)
    {
        if(analysis.Result is not { } result || analysis.Volume is not { } volume)
            throw new InvalidDataException("구간 입력값을 확인하세요.");
        var row=analysis.Applied;
        decimal N(SectionField field)=>row.Value(field);
        int lanes=(int)N(Lanes)/2;
        if(lanes>5) throw new InvalidDataException("상세 입력은 편도 5차로까지 지원합니다. 왕복 12차로는 분석표에서 확인하세요.");
        var input=new HighwayInput
        {
            Name=row.Text(Segment), RouteName=route, DesignSpeed=result.AppliedSpeed, Lanes=lanes,
            Volume=volume, Phf=N(Phf), LaneWidth=N(Width), MedianClearance=N(Clearance), ShoulderClearance=N(Clearance),
            Obstacle=row.Text(Obstacle)=="양쪽" ? HighwayObstacle.Both : HighwayObstacle.Shoulder,
            LightPercent=N(Light), MiddlePercent=N(Middle), HeavyPercent=N(Heavy),
            GradePercent=N(Slope), GradeLengthM=N(SlopeLength), Tunnel=N(Tunnel)>0, TunnelLengthM=N(Tunnel)
        };
        input.Validate();
        return input;
    }
}
