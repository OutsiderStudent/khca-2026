using System.Globalization;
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
        if(row.WorkZone) input=input with { WorkZone=true, OpenLanes=(int)N(OpenLanes), WorkLengthKm=N(WorkLength) };
        input.Validate();
        return input;
    }

    // One row for an operation input whose every condition the table can hold; null keeps it on the detail page.
    // With an obstacle on one side, table 2-1 reads only the clearance of that side, so the row holds that value.
    // The source input stays in the saved project.
    public static SectionRow? FromDetail(HighwayInput input)
    {
        if(input.Mode!=HighwayMode.Operation || input.Bridge || input.Night || input.Weather!=HighwayWeather.Clear) return null;
        bool both=input.Obstacle==HighwayObstacle.Both;
        decimal clearance=input.Obstacle switch
        {
            HighwayObstacle.Median => input.MedianClearance,
            HighwayObstacle.Both => (input.MedianClearance+input.ShoulderClearance)/2,
            _ => input.ShoulderClearance,
        };
        var row=new SectionRow();
        foreach(var (field,value) in new (SectionField,object?)[] { (Route,input.RouteName),(Segment,input.Name),(Area,"지방"),(Lanes,input.Lanes*2),
            (Design,input.DesignSpeed),(Hour,input.Volume),(Phf,input.Phf),(Middle,input.MiddlePercent),
            (Light,input.LightPercent),(Heavy,input.HeavyPercent),(Width,input.LaneWidth),
            (Clearance,clearance),(Obstacle,both ? "양쪽" : "한쪽"),
            (Slope,input.GradePercent),(SlopeLength,input.GradeLengthM),(Tunnel,input.TunnelLengthM),
            (OpenLanes,input.WorkZone ? input.OpenLanes : null),(WorkLength,input.WorkZone ? input.WorkLengthKm : null) })
            if(value!=null && !row.Put(field,Convert.ToString(value,CultureInfo.InvariantCulture) ?? "")) return null;
        try
        {
            var analysis=new SectionAnalysis(row,null,SectionLayout.Freeway);
            var expected=input with { MedianClearance=clearance, ShoulderClearance=clearance,
                Obstacle=both ? HighwayObstacle.Both : HighwayObstacle.Shoulder };
            if(analysis.Result is not { Reference:null } result || ToDetail(analysis,row.Text(Route))!=expected) return null;
            var original=HighwayAnalysis.Calculate(input);
            // The factors are multiplied in another order, which moves the last bits only.
            static bool Same(double? a,double? b)=>a.HasValue==b.HasValue &&
                (!a.HasValue || Math.Abs(a.Value-b!.Value)<=1e-12*Math.Max(1,Math.Abs(a.Value)));
            return original.Grade==result.Los && Same(original.EstimatedDensity,result.DensityValue) &&
                Same(original.PeakFlow,result.PeakFlow) && Same(original.Capacity,result.Capacity) &&
                Same(original.VolumeCapacityRatio,result.Vc) && Same(original.HeavyVehicleFactor,result.Fhv) ? row : null;
        }
        catch(InvalidDataException) { return null; }
    }

    // Examples 3 and 4 ask for a year and a number of lanes. The table answers both by comparing rows.
    public static SectionRow[] ExampleRows(int number)
    {
        if(FromDetail(HighwayExamples.Load(number)) is { } single) return [single];
        var input=HighwayExamples.Load(number) with { Mode=HighwayMode.Operation };
        SectionRow Compare(string name,HighwayInput change,string area)
        {
            var row=FromDetail(change with { Name=name }) ?? throw new InvalidDataException($"편람 예제 {number}을 분석표로 열 수 없습니다.");
            row[Area]=area;
            return row;
        }
        var rows=number switch
        {
            // Through the first year above the service flow of LOS D (5.6 years in the handbook).
            3 => Enumerable.Range(0,7).Select(year=>Compare(year==0 ? "현재" : $"{year}년 후",input with
                { Volume=Math.Round(input.Volume*(decimal)Math.Pow(1+(double)input.AnnualGrowthPercent/100,year)),
                  AnnualGrowthPercent=0 },"도시")).ToArray(),
            4 => new[] { 2,3,4 }.Select(lanes=>Compare($"편도 {lanes}차로",input with { Lanes=lanes },"지방")).ToArray(),
            _ => throw new ArgumentOutOfRangeException(nameof(number)),
        };
        rows[0][Route]=HighwayExamples.Load(number).Name;
        return rows;
    }
}
