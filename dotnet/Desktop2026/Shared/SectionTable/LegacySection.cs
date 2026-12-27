using System.Globalization;
using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

// Project a legacy input only if the existing export conversion can reconstruct it.
// Never alter the source record or use projected values to populate the legacy form.
internal static class LegacySection
{
    private static SectionRow? Create(params (SectionField Key,object? Value)[] fields)
    {
        var row=new SectionRow();
        foreach(var (key,value) in fields)
        {
            if(value==null) continue;
            if(!row.Put(key,Convert.ToString(value,CultureInfo.InvariantCulture) ?? "")) return null;
        }
        return row;
    }

    internal static SectionRow? Project(HighwayInput input)
    {
        if(input.Mode!=HighwayMode.Operation || input.WorkZone || input.Bridge || input.Night ||
            input.Weather!=HighwayWeather.Clear || input.MedianClearance!=input.ShoulderClearance) return null;
        var row=Create((Route,input.RouteName),(Segment,input.Name),(Area,"지방"),(Lanes,input.Lanes*2),
            (Design,input.DesignSpeed),(Hour,input.Volume),(Phf,input.Phf),(Middle,input.MiddlePercent),
            (Light,input.LightPercent),(Heavy,input.HeavyPercent),(Width,input.LaneWidth),
            (Clearance,input.ShoulderClearance),(Obstacle,input.Obstacle==HighwayObstacle.Both ? "양쪽" : "한쪽"),
            (Slope,input.GradePercent),(SlopeLength,input.GradeLengthM),(Tunnel,input.TunnelLengthM));
        if(row==null) return null;
        try
        {
            var analysis=new SectionAnalysis(row,null,SectionLayout.Freeway);
            if(analysis.Result is not { Reference:null } result ||
                FreewaySectionProject.ToDetail(analysis,row.Text(Route))!=input) return null;
            var original=HighwayAnalysis.Calculate(input);
            return original.Grade==result.Los && original.EstimatedDensity==result.DensityValue &&
                original.PeakFlow==result.PeakFlow && original.Capacity==result.Capacity &&
                original.VolumeCapacityRatio==result.Vc && original.HeavyVehicleFactor==result.Fhv ? row : null;
        }
        catch(InvalidDataException) { return null; }
    }

    // A single uninterrupted section is judged by density alone. Its length, grade separation, speed limit,
    // signal timing and a KHCS header repeating the same lanes and volume do not enter the calculation,
    // so they must not keep the file out of the table. The source input is still saved with the project.
    private static MultilaneInput WithoutUnusedTypeI(MultilaneInput input,MultilaneSegment part,int limitSpeed)
    {
        bool repeated=input.SignalDensity==0 && input.KhcsRepresentative is { } header && header.Lanes==part.Lanes &&
            header.Volume==part.Volume && header.KhcsOddLaneTotal==part.KhcsOddLaneTotal;
        return input with
        {
            GradeSeparated=false, LimitSpeed=limitSpeed,
            KhcsRepresentative=repeated ? null : input.KhcsRepresentative,
            KhcsUsesExplicitSignalDensity=!repeated && input.KhcsUsesExplicitSignalDensity,
            Segments=[part.Signals==0 ? part with { LengthKm=1, GreenRatio=1, Cycle=0 } : part with { LengthKm=1 }]
        };
    }

    internal static SectionRow? Project(MultilaneInput input)
    {
        if(input.Mode!=MultilaneMode.Operation || input.Segments is not [var part] ||
            part.WorkLengthKm!=0 || part.ObservedWorkCapacity!=null) return null;
        bool interrupted=MultilaneAnalysis.Classify(input)==MultilaneType.TypeII;
        string route="";
        if(input.Name!=part.Name)
        {
            if(part.Name.Length==0) route=input.Name;
            else if(input.Name.EndsWith(" "+part.Name,StringComparison.Ordinal))
                route=input.Name[..^(part.Name.Length+1)];
            else return null;
        }
        var row=Create((Route,route),(Segment,part.Name),(Road,"일반국도"),(Area,"지방"),(Lanes,part.Lanes*2),
            (Flow,interrupted ? "단속류" : "연속류"),(Design,input.DesignSpeed),(Hour,part.Volume),
            (Phf,input.Phf),(Middle,input.Heavy),(Width,input.LaneWidth),(Clearance,input.Shoulder),
            (Obstacle,interrupted ? null : "한쪽"), // the legacy engine reads table 2-1 with one-sided clearance
            (Tunnel,part.TunnelLengthM),(Length,interrupted ? part.LengthKm : null),
            (Signals,interrupted ? part.Signals : null),(Cycle,part.Signals>0 ? part.Cycle : null),
            (Green,part.Signals>0 ? part.GreenRatio*part.Cycle+.3m : null),
            (Access,interrupted ? part.Accesses : null),(Bend,interrupted ? part.Bendiness : null),
            (Hill,interrupted ? part.Hilliness : null),(Maximum,part.ObservedCarMaximum));
        if(row==null) return null;
        try
        {
            var analysis=new SectionAnalysis(row);
            if(analysis.Result is not { Reference:null } result) return null;
            var warnings=new List<string>();
            var restored=MultilaneWindow.ConvertSection(analysis,row.Text(Route),warnings);
            if(!interrupted) warnings.RemoveAll(w=>w is MultilaneWindow.LengthWarning or MultilaneWindow.ObstacleWarning);
            var expected=interrupted ? input : WithoutUnusedTypeI(input,part,restored.LimitSpeed);
            if(warnings.Count!=0 || !expected.Segments.SequenceEqual(restored.Segments) ||
                expected!=(restored with { Segments=expected.Segments })) return null;
            var original=MultilaneAnalysis.Calculate(input);
            var segment=original.Rows.Single();
            return original.Los==result.Los && original.Density==result.DensityValue &&
                segment.Speed==result.TravelSpeed && segment.Peak==result.PeakFlow &&
                segment.Capacity==result.Capacity && segment.Ratio==result.Vc ? row : null;
        }
        catch(InvalidDataException) { return null; }
    }
}
