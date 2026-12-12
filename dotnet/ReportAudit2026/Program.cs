using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Khcm.Desktop;
using Khcm.Edition2026;

var auditExchange = args.FirstOrDefault() == "--khcs-roundtrip";
var inputs = auditExchange ? args[1..] : args;
DateTime? reportAnalysisTime = null;
if (inputs.FirstOrDefault() == "--analysis-time")
{
    if (inputs.Length < 2 || !DateTime.TryParseExact(inputs[1], "yyyy-MM-dd HH:mm",
        CultureInfo.InvariantCulture, DateTimeStyles.None, out var analysisTime))
    {
        Console.Error.WriteLine("--analysis-time expects yyyy-MM-dd HH:mm");
        return 2;
    }
    reportAnalysisTime = analysisTime;
    inputs = inputs[2..];
}
if (inputs.Length < 2)
{
    Console.Error.WriteLine("ReportAudit2026 [--khcs-roundtrip] [--analysis-time \"yyyy-MM-dd HH:mm\"] <output directory> <local analysis files...>");
    return 2;
}
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var output = Path.GetFullPath(inputs[0]);
Directory.CreateDirectory(output);
using var exchange = auditExchange ? File.CreateText(Path.Combine(output, "khcs-roundtrip.tsv")) : null;
exchange?.WriteLine("case\ttool\texchange-roundtrip-input\texchange-roundtrip-result\tstatus");
var json = new JsonSerializerOptions { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };
Console.WriteLine("case\ttool\tnative-roundtrip-input\tnative-roundtrip-result\treport");
var failed = false;
for (var index = 1; index < inputs.Length; index++)
{
    var source = Path.GetFullPath(inputs[index]);
    var id = index.ToString("D3");
    var native = Path.Combine(output, id + HighwayFiles.ProjectExtension);
    var workbook = Path.Combine(output, id + ".xlsx");
    try
    {
        if (SignalFiles.IsSignal(source))
            Audit("signal", SignalFiles.ReadForAnalysis, SignalFiles.Write, SignalAnalysis.Calculate,
                (input, result) => SignalAnalysisSheet.Build(input, result, reportAnalysisTime),
                SignalFiles.WriteOfficial,
                input => input with
                {
                    Approaches = input.Approaches.OrderBy(approach => approach.Direction).ToArray(),
                    FiveLegGeometry = input.FiveLegGeometry is { } geometry ? geometry with
                    {
                        Movements = geometry.Movements.OrderBy(movement => movement.From).ThenBy(movement => movement.To)
                            .ThenBy(movement => movement.Kind, StringComparer.Ordinal).ToArray(),
                    } : null,
                    Stages = input.Stages.Select(stage => stage with
                    {
                        Permissions = stage.Permissions.OrderBy(permission => permission.Direction).ToArray(),
                    }).ToArray(),
                },
                result => result with
                {
                    Approaches = result.Approaches.OrderBy(approach => approach.Direction).ToArray(),
                    Delay = result.Delay is { } delay ? ResultNumber.Judgment(delay) : null,
                });
        else if (UnsignalizedFiles.IsUnsignalized(source))
            Audit("unsignalized", UnsignalizedFiles.Read, UnsignalizedFiles.Write, UnsignalizedAnalysis.Calculate,
                (input, result) => UnsignalizedAnalysisSheet.Build(input, result, reportAnalysisTime ?? DateTime.Now), UnsignalizedFiles.WriteOfficial);
        else if (RoundaboutFiles.IsRoundabout(source))
            Audit("roundabout", RoundaboutFiles.Read, RoundaboutFiles.Write, RoundaboutAnalysis.Calculate,
                (input, result) => RoundaboutAnalysisSheet.Build(input, result, reportAnalysisTime ?? DateTime.UtcNow), RoundaboutFiles.WriteOfficial);
        else if (HighwayFiles.IsHighway(source))
            Audit("highway", HighwayFiles.Read, HighwayFiles.Write, HighwayAnalysis.Calculate, (_, result) => HighwayReports.Basic(result, reportAnalysisTime).Sheet(),
                HighwayFiles.WriteOfficial);
        else if (CorridorFiles.IsCorridor(source))
            Audit("corridor", CorridorFiles.Read, CorridorFiles.Write, CorridorAnalysis.Calculate, (_, result) => HighwayReports.Corridor(result).Sheet());
        else if (WeavingFiles.IsWeaving(source))
            Audit("weaving", WeavingFiles.Read, WeavingFiles.Write, WeavingAnalysis.Calculate, (_, result) => FacilityAnalysisSheets.Weaving(result, reportAnalysisTime),
                WeavingFiles.WriteOfficial);
        else if (ConnectorFiles.IsConnector(source))
            Audit("connector", ConnectorFiles.Read, ConnectorFiles.Write, ConnectorAnalysis.Calculate, (_, result) => FacilityAnalysisSheets.Connector(result, reportAnalysisTime),
                ConnectorFiles.WriteOfficial);
        else if (DiamondFiles.IsDiamond(source))
            Audit("diamond", DiamondFiles.Read, DiamondFiles.Write, DiamondAnalysis.Calculate, (input, result) => HighwayReports.Diamond(input, result, reportAnalysisTime).Sheet(),
                (path, input) => DiamondFiles.WriteOfficial(path, input));
        else if (MultilaneFiles.IsMultilane(source))
            Audit("multilane", MultilaneFiles.Read, MultilaneFiles.Write, MultilaneAnalysis.Calculate, (_, result) =>
                GeneralRoadReports.Multilane(result, reportAnalysisTime).Sheet(),
                MultilaneFiles.WriteOfficial);
        else if (TwoLaneFiles.IsTwoLane(source))
            Audit("twolane", TwoLaneFiles.Read, TwoLaneFiles.Write, TwoLaneAnalysis.Calculate, (input, result) => GeneralRoadReports.TwoLane(input, result, reportAnalysisTime).Sheet(),
                TwoLaneFiles.WriteOfficial);
        else if (ArterialFiles.IsArterial(source))
            Audit("arterial", ArterialFiles.Read, ArterialFiles.Write, ArterialAnalysis.Calculate, (input, result) => GeneralRoadReports.Arterial(input, result, reportAnalysisTime).Sheet(),
                ArterialFiles.WriteOfficial);
        else if (TransitFiles.IsTransit(source))
            Audit("transit", TransitFiles.Read, TransitFiles.Write, TransitAnalysis.Calculate, (input, result) => OtherFacilityReports.Transit(input, result, reportAnalysisTime).Sheet(),
                TransitFiles.WriteOfficial);
        else if (PedestrianFiles.IsPedestrian(source))
            Audit("pedestrian", PedestrianFiles.Read, PedestrianFiles.Write, PedestrianAnalysis.Calculate,
                (input, result) => OtherFacilityReports.Pedestrian(input, result, reportAnalysisTime).Sheet(),
                PedestrianFiles.WriteOfficial);
        else if (BicycleFiles.IsBicycle(source))
            Audit("bicycle", BicycleFiles.Read, BicycleFiles.Write, BicycleAnalysis.Calculate, (input, result) => OtherFacilityReports.Bicycle(input, result, reportAnalysisTime).Sheet(),
                BicycleFiles.WriteOfficial);
        else throw new InvalidDataException("지원하는 프로젝트 형식이 아닙니다.");
    }
    catch (Exception error) when (error is IOException or ArgumentException or InvalidDataException or InvalidOperationException or JsonException)
    {
        failed = true;
        Console.WriteLine($"{id}\t-\t-\t-\t{error.GetType().Name}");
        Console.Error.WriteLine($"{id}: {error.Message}");
    }

    void Audit<TInput, TResult>(string tool, Func<string, TInput> read, Action<string, TInput> write,
        Func<TInput, TResult> calculate, Func<TInput, TResult, AnalysisSheet> sheet, Action<string, TInput>? writeOfficial = null,
        Func<TInput, TInput>? orderExchangeInput = null, Func<TResult, TResult>? normalizeExchangeResult = null)
    {
        var input = read(source);
        write(native, input);
        var reopened = read(native);
        var sameInput = SameValues(input, reopened);
        var result = calculate(input);
        var sameResult = SameValues(result, calculate(reopened));
        XlsxSheetWriter.Write(sheet(input, result), workbook);
        failed |= !sameInput || !sameResult;
        Console.WriteLine($"{id}\t{tool}\t{sameInput}\t{sameResult}\tOK");
        if (exchange is null) return;
        if (writeOfficial is null)
        {
            exchange.WriteLine($"{id}\t{tool}\t-\t-\tNotSupported");
            return;
        }
        try
        {
            var official = Path.Combine(output, id + ".khcs");
            writeOfficial(official, reopened);
            var imported = read(official);
            var recalculated = calculate(imported);
            var sameExchangeInput = orderExchangeInput is null ? SameValues(input, imported)
                : SameValues(orderExchangeInput(input), orderExchangeInput(imported));
            var sameExchangeResult = normalizeExchangeResult is null ? SameValues(result, recalculated)
                : SameValues(normalizeExchangeResult(result), normalizeExchangeResult(recalculated));
            exchange.WriteLine($"{id}\t{tool}\t{sameExchangeInput}\t{sameExchangeResult}\tOK");
            failed |= !sameExchangeInput || !sameExchangeResult;
        }
        catch (Exception error) when (error is IOException or ArgumentException or InvalidDataException or InvalidOperationException or JsonException)
        {
            exchange.WriteLine($"{id}\t{tool}\t-\t-\t{error.GetType().Name}");
            failed = true;
        }
    }
}
return failed ? 1 : 0;

bool SameValues<T>(T first, T second) =>
    SameJson(JsonSerializer.SerializeToElement(first, json), JsonSerializer.SerializeToElement(second, json));

static bool SameJson(JsonElement first, JsonElement second)
{
    if (first.ValueKind != second.ValueKind) return false;
    return first.ValueKind switch
    {
        JsonValueKind.Object => first.EnumerateObject().Count() == second.EnumerateObject().Count() &&
            first.EnumerateObject().All(item => second.TryGetProperty(item.Name, out var value) && SameJson(item.Value, value)),
        JsonValueKind.Array => first.GetArrayLength() == second.GetArrayLength() &&
            first.EnumerateArray().Zip(second.EnumerateArray()).All(pair => SameJson(pair.First, pair.Second)),
        JsonValueKind.Number => WithoutDecimalScale(first.GetRawText()) == WithoutDecimalScale(second.GetRawText()),
        _ => first.GetRawText() == second.GetRawText(),
    };
}

// An exchange file may write 0.90 as 0.9. The decimal scale is not an input value.
static string WithoutDecimalScale(string number) =>
    number.Contains('.') && number.IndexOfAny(['e', 'E']) < 0 ? number.TrimEnd('0').TrimEnd('.') : number;
