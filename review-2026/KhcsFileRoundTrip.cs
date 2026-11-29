using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

// Compile as a Windows .NET Framework 4.8 console application.
internal static class KhcsFileRoundTrip
{
    private static Assembly beta;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length != 3)
        {
            Console.Error.WriteLine("KhcsFileRoundTrip <beta folder> <input folder> <output folder>");
            return 2;
        }
        try
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            var betaDirectory = Path.GetFullPath(args[0]);
            var inputDirectory = Path.GetFullPath(args[1]);
            var outputDirectory = Path.GetFullPath(args[2]);
            AppDomain.CurrentDomain.AssemblyResolve += (sender, request) =>
            {
                var file = Path.Combine(betaDirectory, new AssemblyName(request.Name).Name + ".dll");
                return File.Exists(file) ? Assembly.LoadFrom(file) : null;
            };
            beta = Assembly.LoadFrom(Path.Combine(betaDirectory, "2026KHCS.exe"));
            Directory.CreateDirectory(outputDirectory);
            using (var log = new StreamWriter(Path.Combine(outputDirectory, "beta-results.csv")) { AutoFlush = true })
            {
                log.WriteLine("case,stage,metric,value");
                var files = Directory.GetFiles(inputDirectory, "*.khcs").OrderBy(file => file, StringComparer.Ordinal).ToArray();
                if (files.Length == 0) throw new InvalidDataException("No .khcs files found");
                foreach (var file in files)
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    var header = File.ReadLines(file).Take(2).ToArray();
                    switch (header.FirstOrDefault())
                    {
                        case "2026KHCS-HIGHWAY|v1":
                            Compare(name, "frmHighway", "HighwayAnalyzer", null, file, outputDirectory, log,
                                "Mode", "Capacity", "PeakFlowRate", "Density", "VCRatio", "LOSText", "FactorWidth", "FactorHV",
                                "FactorTunnel", "FactorWorkLaneClose", "FactorWorkLength", "FactorWeather", "FactorDayNight",
                                "LightPCE", "MiddlePCE", "HeavyPCE",
                                "PeakFlowFuture", "DensityFuture", "LOSFuture", "VCFuture", "ExpansionServiceFlow", "ExpansionYears", "ExpansionAlreadyExceeded",
                                "PDDHV", "ServiceFlowTarget", "RequiredLanesExact", "RequiredLanes");
                            break;
                        case "2026KHCS-CONNECTOR|v2":
                            Compare(name, "frmConnector", "ConnectorAnalyzer", "BuildInput", file, outputDirectory, log,
                                "Density", "LOS", "DesignLength", "DesignMinLength", "DesignFound", "MainCapacity",
                                "RampCapacity", "InfluenceCapacity", "InfluenceRatio", "InfluenceVolume",
                                "PeakMain", "PeakRamp", "PeakAdjacent", "FhvMain", "FhvRamp", "FhvAdjacent",
                                "VfUpstream", "VfDownstream", "MainOk", "MainDownOk", "InfluenceOk", "RampOk");
                            break;
                        case "2026KHCS-WEAVING|v1":
                            Compare(name, "frmWeaving", "WeavingAnalyzer", "CollectInputFromUi", file, outputDirectory, log,
                                "Density", "LOSText", "OptimalLength", "Capacity", "Fhv", "DensityAvailable",
                                "V", "Vw", "VbyN", "SpaceMeanSpeed", "SpeedW", "SpeedNW", "TotalLanes", "VcRatio",
                                "AnalyzedLength", "Trials.Count");
                            break;
                        case "2026KHCS-TWOLANE|v1":
                            var twoLaneMetrics = new[] {
                                "CapacityResult", "LOSText", "TargetLanes", "TargetLanesExact", "FactorWidth", "FactorHV",
                                "LightPCE", "MiddlePCE", "HeavyPCE", "PHFUsed", "PeakFlowRate", "UphillSpeedInterp",
                                "ExpansionYears", "ConstructionStartYears", "UphillSpeedForPce", "UphillSpeedResult",
                                "VCByLOS", "ServiceFlow" };
                            var twoLaneFields = File.ReadAllLines(file);
                            if (twoLaneFields.Contains("Mode=1"))
                                twoLaneMetrics = twoLaneMetrics.Concat(new[] { "PHFByLOS", "PDDHVByLOS", "LanesByLOS", "NeedFourLane" }).ToArray();
                            else if (twoLaneFields.Contains("Terrain=1"))
                                twoLaneMetrics = twoLaneMetrics.Concat(new[] { "ClimbingReview" }).ToArray();
                            Compare(name, "frm2Roadway", "TwoLaneAnalyzer", "BuildInput", file, outputDirectory, log, twoLaneMetrics);
                            break;
                        case "2026KHCS-UNSIGNAL|v1":
                            Compare(name, "frmUnsignalIntersection", "UnsignalIntersectionAnalyzer", "CollectInputFromUi",
                                file, outputDirectory, log, "TotalVolume", "WorstDelay", "WeightedDelay", "ConflictPerHour", "OverallLos",
                                "Movements", "LaneGroups", "ActualMajorAxis", "MainFlowRatio", "RegressionCoeffA", "LosByConflict");
                            break;
                        case "2026KHCS-DIAMOND|v3":
                            Compare(name, "frmDiamond", "DiamondAnalyzer", "CollectInfoFromUi", file, outputDirectory, log,
                                "IntersectionDelay", "LOS", "Up.LaneGroups", "Down.LaneGroups", "ODResults");
                            break;
                        case "2026KHCS-ROUNDABOUT|v1":
                            Compare(name, "frmRoundabout", "RoundaboutAnalyzer", null, file, outputDirectory, log,
                                "OverallDelay", "OverallLOS", "ApproachResults", "RoundaboutLanes");
                            break;
                        case "2026KHCS" when header.Length == 2 && header[1] == "다차로도로":
                            Compare(name, "frmManyWay", "ManyWayAnalyzer", "CollectInputFromUi", file, outputDirectory, log,
                                "OverallSpeed", "OverallLOS", "Density", "Capacity", "PlanLOS", "PlanSpeed",
                                "MaxSpeed", "IntersectionCapacity", "LinkCapacity", "SegmentLaneNo", "CriticalLaneNo",
                                "SegmentServiceFlow", "CriticalServiceFlow", "RoadType", "OverallVC", "Vp", "DirLaneCount", "MultilaneSegments",
                                "PlanVC", "HasDesignCheck", "PlanDirLaneNo");
                            break;
                        case "2026KHCS" when header.Length == 2 && header[1] == "도시및교외간선도로":
                            Compare(name, "frmUrbanArterial", "UrbanArterialAnalyzer", "ReadInput", file, outputDirectory, log,
                                "AverageSpeedKmh", "TotalDelaySec", "TotalLengthM", "LOS", "AverageTravelTimeSec",
                                "RunningTimeSumSec", "TravelTimeSampleCount", "SignalIntersectionCount", "SignalCrosswalkCount", "Criteria", "Segments");
                            break;
                        case "2026KHCS" when header.Length == 2 && header[1] == "대중교통시설":
                            Compare(name, "frmTransit", "TransitAnalyzer", "CollectInputFromUi", file, outputDirectory, log,
                                "InVehicle.Evaluated", "InVehicle.StopIndex", "InVehicle.PersonsPerSeat", "InVehicle.AreaPerPerson", "InVehicle.Los",
                                "Headway.Evaluated", "Headway.EffectiveHeadwayMinutes", "Headway.OperatingHours",
                                "Headway.HeadwayLos", "Headway.OperatingHoursLos", "Headway.CombinedLos", "Headway.HoursFromFirstLast",
                                "BerthStop.Evaluated", "BerthStop.DwellTime",
                                "BerthStop.ClearanceTime", "BerthStop.FactorR", "BerthStop.BerthCount", "BerthStop.EfficiencyN",
                                "BerthStop.BerthVehicleCapacity", "BerthStop.StopVehicleCapacity", "BerthStop.StopPersonCapacity",
                                "Route.Stops");
                            break;
                        case "KHCS_PEDESTRIAN_V2":
                            Compare(name, "frmPedestrian", "PedestrianAnalyzer", "BuildInput", file, outputDirectory, log,
                                "FlowRate", "EffectiveWidth", "Density", "OccupiedSpace", "Area", "RequiredEffectiveWidth",
                                "RoundedEffectiveWidth", "SuggestedActualWidth", "RequiredArea", "DesignOccSpace",
                                "ServiceFlowRate", "LOS", "RecommendedDimension");
                            break;
                        case "2026KHCS-BIKE|v2":
                            Compare(name, "frmBike", "BikeAnalyzer", null, file, outputDirectory, log,
                                "ServiceMeasure", "ControlDelay_s", "AvgTravelSpeed_kmph", "OverallLOS",
                                "EffectiveWidth_m", "BasicCells", "EffectiveGreen_s", "SaturationFactor", "Capacity_vph",
                                "TotalLength_km", "TotalTravelTime_s", "IntersectionCapacities", "IntersectionDelays");
                            break;
                        default:
                            throw new InvalidDataException("Unsupported input in this verification run: " + name);
                    }
                }
            }
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void Compare(string name, string formType, string analyzerType, string buildInput, string inputFile,
        string outputDirectory, TextWriter log, params string[] metrics)
    {
        var outputFile = Path.Combine(outputDirectory, name + ".khcs");
        var original = Evaluate(formType, analyzerType, buildInput, inputFile, outputFile, metrics);
        var reopened = Evaluate(formType, analyzerType, buildInput, outputFile, null, metrics);
        for (var index = 0; index < metrics.Length; index++)
        {
            log.WriteLine("{0},open,{1},{2}", name, metrics[index], original[index]);
            log.WriteLine("{0},reopen,{1},{2}", name, metrics[index], reopened[index]);
        }
        if (!original.SequenceEqual(reopened))
            throw new InvalidDataException("KHCS changed the analysis results when reopening " + name);
        var inputFields = ProjectFields(inputFile, formType);
        var outputFields = ProjectFields(outputFile, formType);
        if (formType == "frmPedestrian")
        {
            // Scalar input fields may move on save. Keep the obstacle row order.
            inputFields = inputFields.OrderBy(line => line.StartsWith("OBS=", StringComparison.Ordinal) ? "OBS=" : line, StringComparer.Ordinal);
            outputFields = outputFields.OrderBy(line => line.StartsWith("OBS=", StringComparison.Ordinal) ? "OBS=" : line, StringComparer.Ordinal);
        }
        else if (formType == "frmBike" || formType == "frmTransit")
        {
            inputFields = inputFields.OrderBy(line => line, StringComparer.Ordinal);
            outputFields = outputFields.OrderBy(line => line, StringComparer.Ordinal);
        }
        if (!inputFields.SequenceEqual(outputFields))
            throw new InvalidDataException("KHCS changed project fields on save: " + name);
    }

    private static System.Collections.Generic.IEnumerable<string> ProjectFields(string path, string formType)
    {
        var lines = File.ReadAllLines(path);
        foreach (var line in lines)
        {
            if (formType == "frmWeaving" && (line.StartsWith("LaneWidth=", StringComparison.Ordinal) ||
                line.StartsWith("Lateral=", StringComparison.Ordinal)))
                continue; // The beta omits these inputs from analysis and writes fixed geometry on save.
            if (formType == "frmTransit")
            {
                var separator = line.IndexOf('=');
                if (separator > 0)
                {
                    var key = line.Substring(0, separator);
                    var value = line.Substring(separator + 1);
                    if (key == "STOPCOUNT" && value == "0" || key == "TARGETSTOP" && value == "0") continue;
                    if (key == "Clearance" && lines.Contains("UseTableClearance=1") ||
                        key == "OperHours" && lines.Any(item => item.StartsWith("FirstBus=", StringComparison.Ordinal) && item.Length > "FirstBus=".Length) &&
                            lines.Any(item => item.StartsWith("LastBus=", StringComparison.Ordinal) && item.Length > "LastBus=".Length))
                        continue;
                    double number;
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                    {
                        yield return key + "=" + number.ToString("R", CultureInfo.InvariantCulture);
                        continue;
                    }
                }
            }
            if (formType == "frmDiamond" &&
                (line.StartsWith("LG|", StringComparison.Ordinal) || line.StartsWith("OD|", StringComparison.Ordinal)))
                continue; // The beta regenerates these results from AP and SG when the project is opened.
            if (formType == "frmRoundabout" && line.StartsWith("MV|", StringComparison.Ordinal))
            {
                var columns = line.Split('|');
                var total = double.Parse(columns[4], CultureInfo.InvariantCulture);
                var heavy = double.Parse(columns[6], CultureInfo.InvariantCulture);
                var ratio = total > 0 ? heavy / total : 0;
                if (Math.Abs(double.Parse(columns[5], CultureInfo.InvariantCulture) - ratio) > 1e-12)
                    throw new InvalidDataException("Heavy vehicle ratio differs from the movement volume: " + line);
                columns[5] = ratio.ToString("R", CultureInfo.InvariantCulture);
                yield return string.Join("|", columns);
                continue;
            }
            if (formType == "frmPedestrian")
            {
                // The form regenerates display values from the width, dimensions, demand and target LOS.
                if (new[] { "IN.Wo=", "IN.We=", "IN.Area=", "IN.V=", "IN.SV=", "IN.Mt=" }
                    .Any(key => line.StartsWith(key, StringComparison.Ordinal)))
                    continue;
                if (line.StartsWith("OBS=", StringComparison.Ordinal))
                {
                    var parts = line.Split(new[] { ',' }, 4);
                    // The beta restores catalogue names, and records user-defined obstacles as measured width.
                    if (parts[0] == "OBS=-1") parts[1] = "99";
                    parts[2] = NormalizeNumber(parts[2]);
                    yield return string.Join(",", parts.Take(3));
                    continue;
                }
                var separator = line.IndexOf('=');
                double value;
                if (line.StartsWith("IN.", StringComparison.Ordinal) && separator > 0 &&
                    double.TryParse(line.Substring(separator + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                {
                    yield return line.Substring(0, separator + 1) + value.ToString("R", CultureInfo.InvariantCulture);
                    continue;
                }
            }
            if (formType == "frmBike" && (line.StartsWith("U_Width=", StringComparison.Ordinal) || line.StartsWith("S_Width=", StringComparison.Ordinal)))
                yield return line.Substring(0, "U_Width=".Length) + NormalizeNumber(line.Substring("U_Width=".Length));
            else
                yield return line;
        }
    }

    private static string NormalizeNumber(string value) =>
        double.Parse(value, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture);

    private static string[] Evaluate(string formType, string analyzerType, string buildInput, string inputFile, string outputFile,
        string[] metrics)
    {
        var type = Find(formType);
        using (var form = (Form)Activator.CreateInstance(type))
        {
            // Several facilities populate selectors in Load or Shown.
            form.Show();
            Application.DoEvents();
            if (formType == "frmBike" && File.ReadLines(inputFile).Any(line => line == "Mode=1"))
            {
                // The stand-alone test host does not always initialize the embedded basic grid on Shown.
                var traffic = (DataGridView)type.GetProperty("dgvTraffic", Instance).GetValue(form, null);
                if (traffic.Rows.Count == 0)
                    type.GetMethod("BuildTrafficGridColumns", Instance).Invoke(form, null);
            }
            type.GetMethod("Opendata", Instance).Invoke(form, new object[] { inputFile });
            // The arterial approach-delay workflow synchronizes its delay rows during analysis.
            var result = analyzerType == "UrbanArterialAnalyzer" &&
                File.ReadLines(inputFile).Contains("산정방법|SignalDelay") ? Analyze(form, analyzerType, buildInput) : null;
            if (outputFile != null)
            {
                type.GetMethod("SaveData", Instance).Invoke(form, new object[] { outputFile });
                if (!File.Exists(outputFile)) throw new IOException("KHCS did not write " + outputFile);
            }
            if (result == null) result = Analyze(form, analyzerType, buildInput);
            if (analyzerType == "ManyWayAnalyzer" || analyzerType == "PedestrianAnalyzer")
            {
                if (!(bool)Read(result, "IsValid")) throw new InvalidDataException((string)Read(result, "Message"));
            }
            else if (analyzerType == "BikeAnalyzer" || analyzerType == "RoundaboutAnalyzer")
            {
                if (!(bool)Read(result, "IsValid")) throw new InvalidDataException(
                    string.Join(" / ", ((IEnumerable)Read(result, "Errors")).Cast<object>()));
            }
            else if (analyzerType != "UnsignalIntersectionAnalyzer" && analyzerType != "UrbanArterialAnalyzer" &&
                analyzerType != "TransitAnalyzer")
            {
                var issues = Read(result, "Log");
                if ((bool)Read(issues, "HasErrors"))
                    throw new InvalidDataException(string.Join(" / ", ((IEnumerable)Read(issues, "Errors")).Cast<object>()));
            }
            return metrics.Select(metric =>
            {
                if (metric == "ClimbingReview")
                    return ((IEnumerable)Read(Read(result, "Log"), "Messages")).Cast<string>()
                        .Any(message => message.Contains("오르막차로 설치 검토 대상")).ToString();
                if (metric == "RecommendedDimension")
                {
                    var fields = File.ReadAllLines(inputFile);
                    if (!fields.Contains("Mode=2")) return "";
                    var property = fields.Contains("Facility=3") ? "RequiredArea" : "SuggestedActualWidth";
                    var round = Find("PedestrianAnalyzer").GetMethod("DesignMinUp1", BindingFlags.Static | BindingFlags.NonPublic);
                    return FormatResult(round.Invoke(null, new[] { Read(result, property) }));
                }
                if (metric == "RoundaboutLanes")
                {
                    var approaches = ((IEnumerable)Read(result, "ApproachResults")).Cast<object>();
                    var laneFields = new[] { "LanePos", "EntryVolumePCE", "EntryVolumeVeh", "Capacity",
                        "CapacityVeh", "VCRatio", "ControlDelay", "LOS" };
                    return string.Join(";", approaches.SelectMany(approach =>
                        ((IEnumerable)Read(approach, "LaneResults")).Cast<object>().Select(lane =>
                            FormatResult(Read(approach, "ApproachID")) + "|" +
                            string.Join("|", laneFields.Select(field => FormatResult(Read(lane, field)))))));
                }
                var value = (metric == "MultilaneSegments" ? "Segments" : metric).Split('.').Aggregate(result, Read);
                if (metric == "VCByLOS" || metric == "ServiceFlow" || metric == "PHFByLOS" ||
                    metric == "PDDHVByLOS" || metric == "LanesByLOS" ||
                    metric == "IntersectionCapacities" || metric == "IntersectionDelays")
                    return string.Join("|", ((IEnumerable)value).Cast<object>().Select(FormatResult));
                var rowFields = metric == "Route.Stops"
                    ? new[] { "Index", "Boarding", "Alighting", "Occupancy", "BoardRate", "DwellTime", "Los" }
                    : metric == "BasicCells" ? new[] { "DirectionNo", "ModeIndex", "SubjectVolume_vph", "FreeSpeed_kmph",
                        "TravelSpeed_kmph", "GeneralPassings", "DelayedPassings", "GeneralEffectSum_s", "DelayedEffectSum_s" }
                    : metric == "Criteria" ? new[] { "Level", "MinSpeed" }
                    : metric == "MultilaneSegments" ? new[] { "LengthKm", "DirectionalLaneNo", "Vpl", "SignalDensity",
                        "InOutDensity", "Sp1", "Fs", "Fst", "Fv", "Fvt", "Sp2", "St2", "S", "LaneCapacity", "VC", "LOS" }
                    : metric == "Segments" ? new[] { "SegmentNo", "LengthM", "SpeedKmh", "RunningTimeSec", "ApproachDelaySec", "IsSignal" }
                    : metric == "Movements" ? new[] { "ApproachNo", "Direction", "IsAnalyzed", "AdjustedVolume", "ConflictingVolume",
                        "CriticalGap", "FollowupTime", "PotentialCapacity", "ImpedanceFactor", "MovementCapacity", "DelayPerVeh", "Los" }
                    : metric == "LaneGroups" ? new[] { "ApproachNo", "Directions", "Demand", "SharedLaneCapacity", "DelayPerVeh", "Los" }
                    : metric == "ApproachResults" ? new[] { "ApproachID", "EntryVolumePCE", "EntryVolumeVeh", "ConflictingVolumePCE",
                        "Capacity", "PedFactor", "VCRatio", "ControlDelay", "LOS", "ApproachDelay", "ApproachLOS", "HasBypass",
                        "BypassVolumePCE", "BypassVolumeVeh", "BypassConflictPCE", "BypassPedFactor", "BypassCapacity",
                        "BypassCapacityVeh", "BypassDelay", "BypassLOS" }
                    : metric == "Up.LaneGroups" || metric == "Down.LaneGroups" ? new[] { "GroupID", "Volume", "SaturationFlow",
                        "AddedGreenLoss", "EffectiveGreen", "Capacity", "VCRatio", "UniformDelay", "IncrementalDelay", "AdditionalDelay", "TotalDelay" }
                    : metric == "ODResults" ? new[] { "Letter", "Volume", "Delay", "LOS" }
                    : null;
                if (rowFields == null) return FormatResult(value);
                return string.Join(";", ((IEnumerable)value).Cast<object>().Select(stop =>
                    string.Join("|", rowFields.Select(field => field == "Directions"
                        ? string.Join("+", ((IEnumerable)Read(stop, field)).Cast<object>())
                        : FormatResult(Read(stop, field))))));
            }).ToArray();
        }
    }

    private static object Analyze(Form form, string analyzerType, string buildInput)
    {
        var type = form.GetType();
        if (analyzerType == "BikeAnalyzer" && (int)type.GetField("_currentMode", Instance).GetValue(form) == 2)
        {
            // Use the loaded controls to capture results even when the UI opens an oversaturation warning.
            var input = Activator.CreateInstance(Find("BikeInfo"));
            var mode = input.GetType().GetProperty("Mode");
            mode.SetValue(input, Enum.Parse(mode.PropertyType, "SignalIntersection"), null);
            var signal = Read(input, "Signal");
            var method = signal.GetType().GetProperty("SignalMethod");
            var selected = (int)Read(type.GetField("_m2cboSignalType", Instance).GetValue(form), "SelectedIndex");
            method.SetValue(signal, Enum.Parse(method.PropertyType, selected == 1 ? "VehicleThrough" : "PedestrianCrossing"), null);
            foreach (var mapping in new[] { "Width_m:Width", "CrossingLength_m:Crossing", "GreenTime_s:Green",
                "CycleLength_s:Cycle", "Volume1_vph:Vol1", "Volume2_vph:Vol2" })
            {
                var parts = mapping.Split(':');
                var control = type.GetField("_m2nud" + parts[1], Instance).GetValue(form);
                signal.GetType().GetProperty(parts[0]).SetValue(signal, Convert.ToDouble(Read(control, "Value")), null);
            }
            var engine = Activator.CreateInstance(Find(analyzerType));
            return engine.GetType().GetMethod("Analyze").Invoke(engine, new[] { input });
        }
        if (analyzerType == "BikeAnalyzer" || analyzerType == "HighwayAnalyzer")
        {
            type.GetMethod("btnAnalyze_Click", Instance).Invoke(form, new object[] { form, EventArgs.Empty });
            return type.GetField(analyzerType == "BikeAnalyzer" ? "_lastResult" : "_result", Instance).GetValue(form)
                ?? throw new InvalidDataException("KHCS did not calculate " + analyzerType);
        }
        var inputs = buildInput == null ? null : type.GetMethod(buildInput, Instance).Invoke(form, null);
        if (analyzerType == "DiamondAnalyzer" || analyzerType == "RoundaboutAnalyzer")
            inputs = type.GetField("_info", Instance).GetValue(form);
        var analyzer = Activator.CreateInstance(Find(analyzerType));
        var design = analyzerType == "ConnectorAnalyzer" && Read(inputs, "Mode").ToString() == "Design";
        return design
            ? analyzer.GetType().GetMethod("AnalyzeDesign").Invoke(analyzer,
                new[] { inputs, type.GetMethod("CurrentTargetLos", Instance).Invoke(form, null) })
            : analyzer.GetType().GetMethod("Analyze").Invoke(analyzer, new[] { inputs });
    }

    private static object Read(object item, string property) => item.GetType().GetProperty(property).GetValue(item, null);
    private static string FormatResult(object value) =>
        value is double number ? number.ToString("R", CultureInfo.InvariantCulture) : value.ToString();
    private static Type Find(string name) => beta.GetType("WindowsApplication1." + name, true);
}
