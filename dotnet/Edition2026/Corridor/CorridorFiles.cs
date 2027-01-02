using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public static class CorridorFiles
{
    internal const string Facility = "freeway-corridor";
    private sealed record Project(int StandardEdition, int Version, string Facility, CorridorInput Input);

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };


    public static bool IsCorridor(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.ReadFacility(path) is Facility or CorridorTable.Name;
        return false;
    }

    public static CorridorInput Read(string path)
    {
        CorridorInput input;
        if (HighwayFiles.IsProjectPath(path))
        {
            using var stream = File.OpenRead(path);
            var project = JsonSerializer.Deserialize<Project>(stream, Options);
            if (project is not { StandardEdition: 2026, Version: 1, Facility: Facility, Input: not null })
                throw new InvalidDataException("2026 고속도로 종합분석 프로젝트인지 확인하세요.");
            input = project.Input;
        }
        else throw new InvalidDataException("고속도로 종합분석 .khca26 파일을 선택하세요.");
        input.Validate();
        return input;
    }

    public static void Write(string path, CorridorInput input)
    {
        if (!HighwayFiles.IsProjectPath(path)) throw new InvalidDataException(".khca26 확장자로 저장하세요.");
        input.Validate();
        var destination = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = File.Create(temporary))
                JsonSerializer.Serialize(stream, new Project(2026, 1, Facility, input), Options);
            File.Move(temporary, destination, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    public static decimal ImportSpillbackCapacity(string path)
    {
        var input = FreewaySectionProject.IsTable(path) ? WorkZoneRow(path) : HighwayFiles.Read(path);
        if (!input.UsesWorkZone)
            throw new InvalidDataException("공사구간 조건을 적용한 고속도로 기본구간 분석 파일을 선택하세요.");
        return PassengerCarCapacity(HighwayAnalysis.Calculate(input with { Mode = HighwayMode.Operation }));
    }

    // The one row of a section table that has work zone conditions.
    private static HighwayInput WorkZoneRow(string path)
    {
        var found = new List<SectionAnalysis>();
        SectionRow? above = null;
        foreach (var row in FreewaySectionProject.Open(path).Rows)
        {
            var analysis = new SectionAnalysis(row, above, SectionLayout.Freeway);
            above = row.Count == 0 ? null : analysis.Applied;
            if (row.WorkZone) found.Add(analysis);
        }
        return found.Count == 1 ? FreewaySectionProject.ToDetail(found[0], "")
            : throw new InvalidDataException("공사 조건을 넣은 구간이 하나인 고속도로 기본구간 분석 파일을 선택하세요.");
    }

    private static decimal PassengerCarCapacity(HighwayResult result) =>
        (decimal)(result.Capacity / result.HeavyVehicleFactor);

    public static CorridorSegment ImportSegment(string path)
    {
        if (HighwayFiles.IsHighway(path))
        {
            var project = HighwayFiles.Read(path);
            var demand = project.Mode == HighwayMode.Design && project.DesignDemand == HighwayDesignDemand.Aadt
                ? project.Aadt * project.K * project.D : project.Volume;
            var source = project with { Mode = HighwayMode.Operation, Volume = demand };
            var result = HighwayAnalysis.Calculate(source);
            var length = source.WorkZone ? source.WorkLengthKm * 1000 : source.Tunnel ? source.TunnelLengthM : 500;
            if (decimal.TryParse(source.StartKm, NumberStyles.Number, CultureInfo.InvariantCulture, out var start) &&
                decimal.TryParse(source.EndKm, NumberStyles.Number, CultureInfo.InvariantCulture, out var end) &&
                end > start && end - start <= 100)
                length = (end - start) * 1000;
            return new()
            {
                Name = source.Name, LengthM = length, Lanes = source.WorkZone ? Math.Max(2, source.OpenLanes) : source.Lanes,
                Speed = source.DesignSpeed, Width = source.LaneWidth, Shoulder = source.ShoulderClearance,
                Main = (decimal)(result.PeakFlow / result.HeavyVehicleFactor),
                MainCapacity = PassengerCarCapacity(result),
                IndependentDensity = (decimal?)result.EstimatedDensity, IndependentLos = result.Grade,
            };
        }
        if (ConnectorFiles.IsConnector(path))
        {
            var source = ConnectorFiles.Read(path);
            var operation = source with { Mode = source.UsesAadt ? HighwayMode.Planning : HighwayMode.Operation };
            var result = ConnectorAnalysis.Calculate(operation);
            var changesLanes = result.Procedure is ConnectorProcedure.DownstreamBasic or ConnectorProcedure.RampCapacity;
            if (result.Procedure == ConnectorProcedure.Weaving)
                throw new InvalidDataException("750m 이내 짝 접속부는 엇갈림 절차를 적용합니다. 진입·진출 차로 수와 이동류를 입력한 제4장 엇갈림 분석 파일을 가져오세요.");
            var merge = source.Type == ConnectorType.Merge;
            if (result.Procedure is ConnectorProcedure.MajorMerge or ConnectorProcedure.MajorDiverge)
            {
                if (source.Major is null)
                    throw new InvalidDataException("부록 B.5의 고속도로 간 접속부 도로별 차로 수·속도·용량을 입력한 파일을 가져오세요.");
                return new()
                {
                    Name = source.Name, Kind = merge ? CorridorKind.Merge : CorridorKind.Diverge, Major = source.Major,
                    Main = (decimal)result.Main.Peak, Entry = merge ? (decimal)result.Ramp.Peak : 0,
                    Exit = merge ? 0 : (decimal)result.Ramp.Peak,
                };
            }
            var includeNeighbor = !changesLanes && source.HasAdjacentRamp;
            var adjacent = result.Adjacent;
            if (includeNeighbor && adjacent is null && source.GradeFor(source.Adjacent) is not { Percent: >= 2, Length: <= 0 })
                adjacent = ConnectorAnalysis.ConvertTraffic(operation, source.Adjacent, "인접 연결로");
            var segment = new CorridorSegment
            {
                Name = source.Name, Kind = merge ? CorridorKind.Merge : CorridorKind.Diverge, Lanes = source.MainLanes,
                ChangesMainlineLanes = changesLanes,
                MainDown = changesLanes ? source.MainLanes + (merge ? 1 : -1) : source.MainLanes,
                Speed = source.MainSpeed <= 90 ? 80 : source.MainSpeed <= 110 ? 100 : 120,
                ConnectorMainSpeed = source.MainSpeed, ConnectorSide = source.Side,
                Main = (decimal)result.Main.Peak, Entry = merge ? (decimal)result.Ramp.Peak : 0,
                Exit = merge ? 0 : (decimal)result.Ramp.Peak, RampUp = merge ? source.RampLanes : 1,
                RampDown = merge ? 1 : source.RampLanes, RampSpeed = source.RampSpeed, AuxiliaryLength = source.Length,
                SecondAuxiliaryLength = source.SecondLength, NeighborDistance = includeNeighbor ? source.Distance : 0,
                NeighborDemand = (decimal)(adjacent?.Peak ?? 0),
                MainCapacity = changesLanes ? null : source.MainLanes * ConnectorAnalysis.MainlineLaneCapacity(source.MainSpeed),
                IndependentDensity = (decimal?)result.Density, IndependentLos = changesLanes ? null : result.Los,
            };
            segment.Validate();
            return segment;
        }
        if (WeavingFiles.IsWeaving(path))
        {
            var source = WeavingFiles.Read(path) with { Mode = WeavingMode.Operation };
            var result = WeavingAnalysis.Calculate(source);
            var factor = (decimal)result.HeavyVehicleFactor * source.Phf;
            decimal Peak(decimal observed) => source.Grade < 2
                ? observed * WeavingAnalysis.LevelTrafficAdjustment(source) / source.Phf : observed / factor;
            var entry = Peak(source.IsRampRamp ? source.RampOne : source.Entry + source.RampThrough);
            // Round the corrected total once, so two divisions cannot push an exact ramp LOS boundary upward.
            var exit = source.IsRampRamp ? Peak(source.RampOne + source.RampTwo) - entry : Peak(source.Exit + source.RampThrough);
            // High observed densities can be recalculated without storing a reference outside its input range.
            var density = source.IsRampRamp && result.Selected.Density > 300 ? null : (decimal?)result.Selected.Density;
            return new()
            {
                Name = source.Name, Kind = source.IsRampRamp ? CorridorKind.RampRamp : CorridorKind.Weaving, LengthM = source.Length,
                Lanes = source.MainUp, MainDown = source.MainDown, Speed = source.DesignSpeed,
                Width = source.LaneWidth, Shoulder = source.Shoulder, RampUp = source.RampUp, RampDown = source.RampDown,
                Main = source.IsRampRamp ? 0 : Peak(source.MainThrough + source.Exit),
                Entry = entry, Exit = exit,
                RampThrough = source.IsRampRamp ? 0 : Peak(source.RampThrough),
                ObservedSpeed = source.IsRampRamp ? source.ManualRampSpeed : source.ObservedSpeed,
                ObservedWeaving = source.ObservedWeaving, ObservedNonweaving = source.ObservedNonweaving,
                IndependentDensity = density,
                IndependentLos = density.HasValue || (result.Selected.Density is null && result.Selected.Los == "F")
                    ? result.Selected.Los : null,
            };
        }
        throw new InvalidDataException("기본구간, 연결로 접속부 또는 엇갈림구간 분석 파일을 선택하세요.");
    }
}
