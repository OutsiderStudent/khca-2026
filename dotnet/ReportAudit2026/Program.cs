using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Khcm.Desktop;
using Khcm.Edition2026;

if (args.Length < 2)
{
    Console.Error.WriteLine("ReportAudit2026 <output directory> <local analysis files...>");
    return 2;
}
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var output = Path.GetFullPath(args[0]);
Directory.CreateDirectory(output);
var json = new JsonSerializerOptions { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };
Console.WriteLine("case\ttool\tnative-roundtrip-input\tnative-roundtrip-result\treport");
var failed = false;
for (var index = 1; index < args.Length; index++)
{
    var source = Path.GetFullPath(args[index]);
    var id = index.ToString("D3");
    var native = Path.Combine(output, id + HighwayFiles.ProjectExtension);
    var workbook = Path.Combine(output, id + ".xlsx");
    try
    {
        if (SignalFiles.IsSignal(source))
            Audit("signal", SignalFiles.ReadForAnalysis, SignalFiles.Write, SignalAnalysis.Calculate, SignalAnalysisSheet.Build);
        else if (UnsignalizedFiles.IsUnsignalized(source))
            Audit("unsignalized", UnsignalizedFiles.Read, UnsignalizedFiles.Write, UnsignalizedAnalysis.Calculate,
                (input, result) => UnsignalizedAnalysisSheet.Build(input, result, DateTime.UtcNow));
        else if (RoundaboutFiles.IsRoundabout(source))
            Audit("roundabout", RoundaboutFiles.Read, RoundaboutFiles.Write, RoundaboutAnalysis.Calculate,
                (input, result) => RoundaboutAnalysisSheet.Build(input, result, DateTime.UtcNow));
        else if (HighwayFiles.IsHighway(source))
            Audit("highway", HighwayFiles.Read, HighwayFiles.Write, HighwayAnalysis.Calculate, (_, result) => HighwayReports.Basic(result).Sheet());
        else if (CorridorFiles.IsCorridor(source))
            Audit("corridor", CorridorFiles.Read, CorridorFiles.Write, CorridorAnalysis.Calculate, (_, result) => HighwayReports.Corridor(result).Sheet());
        else if (WeavingFiles.IsWeaving(source))
            Audit("weaving", WeavingFiles.Read, WeavingFiles.Write, WeavingAnalysis.Calculate, (_, result) => FacilityAnalysisSheets.Weaving(result));
        else if (ConnectorFiles.IsConnector(source))
            Audit("connector", ConnectorFiles.Read, ConnectorFiles.Write, ConnectorAnalysis.Calculate, (_, result) => FacilityAnalysisSheets.Connector(result));
        else if (DiamondFiles.IsDiamond(source))
            Audit("diamond", DiamondFiles.Read, DiamondFiles.Write, DiamondAnalysis.Calculate, (input, result) => HighwayReports.Diamond(input, result).Sheet());
        else if (MultilaneFiles.IsMultilane(source))
            Audit("multilane", MultilaneFiles.Read, MultilaneFiles.Write, MultilaneAnalysis.Calculate, (_, result) => GeneralRoadReports.Multilane(result).Sheet());
        else if (TwoLaneFiles.IsTwoLane(source))
            Audit("twolane", TwoLaneFiles.Read, TwoLaneFiles.Write, TwoLaneAnalysis.Calculate, (input, result) => GeneralRoadReports.TwoLane(input, result).Sheet());
        else if (ArterialFiles.IsArterial(source))
            Audit("arterial", ArterialFiles.Read, ArterialFiles.Write, ArterialAnalysis.Calculate, (input, result) => GeneralRoadReports.Arterial(input, result).Sheet());
        else if (TransitFiles.IsTransit(source))
            Audit("transit", TransitFiles.Read, TransitFiles.Write, TransitAnalysis.Calculate, (input, result) => OtherFacilityReports.Transit(input, result).Sheet());
        else if (PedestrianFiles.IsPedestrian(source))
            Audit("pedestrian", PedestrianFiles.Read, PedestrianFiles.Write, PedestrianAnalysis.Calculate, FacilityAnalysisSheets.Pedestrian);
        else if (BicycleFiles.IsBicycle(source))
            Audit("bicycle", BicycleFiles.Read, BicycleFiles.Write, BicycleAnalysis.Calculate, (input, result) => OtherFacilityReports.Bicycle(input, result).Sheet());
        else throw new InvalidDataException("지원하는 프로젝트 형식이 아닙니다.");
    }
    catch (Exception error) when (error is IOException or ArgumentException or InvalidDataException or InvalidOperationException or JsonException)
    {
        failed = true;
        Console.WriteLine($"{id}\t-\t-\t-\t{error.GetType().Name}");
        Console.Error.WriteLine($"{id}: {error.Message}");
    }

    void Audit<TInput, TResult>(string tool, Func<string, TInput> read, Action<string, TInput> write,
        Func<TInput, TResult> calculate, Func<TInput, TResult, AnalysisSheet> sheet)
    {
        var input = read(source);
        write(native, input);
        var reopened = read(native);
        var sameInput = JsonSerializer.Serialize(input, json) == JsonSerializer.Serialize(reopened, json);
        var result = calculate(input);
        var sameResult = JsonSerializer.Serialize(result, json) == JsonSerializer.Serialize(calculate(reopened), json);
        XlsxSheetWriter.Write(sheet(input, result), workbook);
        failed |= !sameInput || !sameResult;
        Console.WriteLine($"{id}\t{tool}\t{sameInput}\t{sameResult}\tOK");
    }
}
return failed ? 1 : 0;
