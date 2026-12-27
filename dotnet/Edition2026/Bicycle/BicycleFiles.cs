using System.Globalization;

namespace Khcm.Edition2026;

public static class BicycleFiles
{
    internal const string Facility = "bicycle";
    private const string Header = "2026KHCS-BIKE|v2";
    private const string VehicleSignal = "차량 직진신호";
    private const string PedestrianSignal = "횡단보도신호 이용";

    private static bool IsUrbanPedestrian(string value) => !value.Contains("직진", StringComparison.Ordinal);
    public static bool IsBicycle(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.ReadFacility(path) is Facility or BicycleTable.Name;
        using var stream = File.OpenText(path);
        return stream.ReadLine()?.Trim() == Header;
    }

    public static BicycleInput Read(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.Read<BicycleInput>(path, Facility, "자전거도로");
        using var stream = File.OpenText(path);
        if (stream.ReadLine()?.Trim() != Header) throw new InvalidDataException("공식 2026 KHCS 자전거도로 v2 파일인지 확인하세요.");
        var entries = new Dictionary<string, string>(StringComparer.Ordinal);
        var fileRows = new List<(string Key, string Value)>();
        while (stream.ReadLine() is { } line)
        {
            var equals = line.IndexOf('=');
            if (equals <= 0) continue;
            var key = line[..equals];
            var value = line[(equals + 1)..];
            if (!entries.TryAdd(key, value))
                throw new InvalidDataException("자전거도로 파일의 중복 항목을 확인하세요.");
            fileRows.Add((key, value));
        }
        static double? Number(string input) => string.IsNullOrWhiteSpace(input) ? null :
            double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && double.IsFinite(n) ? n :
            throw new InvalidDataException($"자전거도로 파일의 숫자를 확인하세요. ({input})");
        double Field(string name, double fallback = 0) => Number(entries.GetValueOrDefault(name, "")) ?? fallback;
        string[] Row(string input, int count)
        {
            var values = input.Split('|');
            if (values.Length < count) throw new InvalidDataException("자전거도로 파일의 구간 또는 교통 자료를 확인하세요.");
            return values;
        }
        var mode = Field("Mode", 1) switch
        {
            1 => BicycleMode.Basic, 2 => BicycleMode.Signal, 3 => BicycleMode.Urban,
            _ => throw new InvalidDataException("자전거도로 분석 유형을 확인하세요."),
        };
        int Selection(string key, int maximum, int fallback = -1)
        {
            var index = Field(key, fallback);
            if (index < -1 || index > maximum || index != Math.Truncate(index))
                throw new InvalidDataException($"자전거도로 파일의 {key} 값을 확인하세요.");
            return (int)index;
        }
        var basicInfo = new BicycleInput
        {
            Name = entries.GetValueOrDefault("FacilityName", ""), Mode = mode,
            SegmentName = entries.GetValueOrDefault("SegmentName", ""),
            Manager = entries.GetValueOrDefault("Manager", ""),
            SurveyDate = entries.GetValueOrDefault("SurveyDate", ""),
            TimePeriod = Selection("TimePeriod", 3), BikeType = Selection("BikeType", 2),
            InstallType = Selection("InstallType", 2), TwoWay = Selection("Direction", 1, 1) != 0,
        };
        if (mode == BicycleMode.Basic)
        {
            var data = Enumerable.Range(0, 3).Select(i => Row(entries.GetValueOrDefault($"TR{i}", "|||||"), 6)).ToArray();
            BicycleFlow Flow(int index) => new(Number(data[0][index]), Number(data[1][index]), Number(data[2][index]));
            return basicInfo with
            {
                Width = Field("W0", 2.4),
                LeftClearance = Field("LWL"), RightClearance = Field("LWR"),
                LeftObstacleDistance = Field("ObsL", 1) == 0 ? Field("SWL") : null,
                RightObstacleDistance = Field("ObsR", 1) == 0 ? Field("SWR") : null,
                Forward = Enumerable.Range(0, 3).Select(Flow).ToArray(), Reverse = Enumerable.Range(3, 3).Select(Flow).ToArray(),
            };
        }
        if (mode == BicycleMode.Signal)
        {
            var hasSelection = int.TryParse(entries.GetValueOrDefault("S_SigType", ""), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var selection);
            var pedestrian = !hasSelection || selection <= 0;
            return basicInfo with { Width = Field("S_Width", 2), Bikes = Field("S_Vol1", 200), Pmd = Field("S_Vol2", 50),
                Signals = [new(Field("S_Green", 30), Field("S_Cycle", 120), pedestrian, Field("S_Cross", pedestrian ? 20 : 0))
                    { KhcsSignalLabel = hasSelection && selection < 0 ? "-1" : null }] };
        }

        IEnumerable<string[]> Rows(string prefix, int columns) => fileRows
            .Where(pair => pair.Key.StartsWith(prefix, StringComparison.Ordinal) &&
                int.TryParse(pair.Key.AsSpan(prefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            .Select(pair => Row(pair.Value, columns));
        var segmentRows = Rows("SGK", 2).ToArray();
        var lengthDivisor = segmentRows.Length > 0 ? 1d : 1000d;
        if (segmentRows.Length == 0) segmentRows = Rows("SEG", 2).ToArray();
        BicycleSignal UrbanSignal(string[] row) => new(Number(row[1]), Number(row[2]), IsUrbanPedestrian(row[0]),
            Number(row[3]), Number(row[4]), Number(row[5]), Number(row[6]))
            { KhcsSignalLabel = row[0] is VehicleSignal or PedestrianSignal ? null : row[0] };
        return basicInfo with
        {
            Width = Field("U_Width", 1.5), Bikes = Field("U_Vol1"), Pmd = Field("U_Vol2"),
            Signals = Rows("ISX", 7).Select(UrbanSignal).ToArray(),
            Segments = segmentRows.Select(row => new BicycleSegment(Number(row[0]) / lengthDivisor, Number(row[1]))).ToArray(),
        };
    }

    public static void Write(string path, BicycleInput input) => FacilityProject.Write(path, Facility, input);

    public static void WriteOfficial(string path, BicycleInput input)
    {
        if (!Enum.IsDefined(input.Mode) || input.TimePeriod is < -1 or > 3 ||
            input.BikeType is < -1 or > 2 || input.InstallType is < -1 or > 2)
            throw new InvalidDataException("자전거도로 분석 유형과 기본 정보를 확인하세요.");
        static string N(double? value) => value switch
        {
            null => "",
            double number when double.IsFinite(number) => number.ToString("G", CultureInfo.InvariantCulture),
            _ => throw new InvalidDataException("자전거도로 파일의 숫자를 확인하세요."),
        };
        var fields = new Dictionary<string, string>
        {
            ["Mode"] = N((int)input.Mode), ["FacilityName"] = input.Name, ["SegmentName"] = input.SegmentName,
            ["Manager"] = input.Manager, ["SurveyDate"] = input.SurveyDate, ["TimePeriod"] = N(input.TimePeriod),
            ["BikeType"] = N(input.BikeType), ["InstallType"] = N(input.InstallType), ["Direction"] = input.TwoWay ? "1" : "0",
        };
        switch (input.Mode)
        {
            case BicycleMode.Basic:
                if (input.Forward.Count != 3 || input.Reverse.Count != 3)
                    throw new InvalidDataException("방향별 교통조건을 확인하세요.");
                if (input.Width is < 0 or > 10 || input.LeftClearance is < 0 or > 2 || input.RightClearance is < 0 or > 2 ||
                    input.LeftObstacleDistance is < 0 or > 2 || input.RightObstacleDistance is < 0 or > 2)
                    throw new InvalidDataException("KHCS 기본구간의 노면폭은 0~10m, 측방여유와 장애물 거리는 0~2m까지 저장됩니다. 원래 값은 .khcm26으로 저장하세요.");
                fields["W0"] = N(input.Width);
                fields["LWL"] = N(input.LeftClearance);
                fields["LWR"] = N(input.RightClearance);
                fields["ObsL"] = input.LeftObstacleDistance.HasValue ? "0" : "1";
                fields["ObsR"] = input.RightObstacleDistance.HasValue ? "0" : "1";
                fields["SWL"] = N(input.LeftObstacleDistance ?? 0);
                fields["SWR"] = N(input.RightObstacleDistance ?? 0);
                var flows = input.Forward.Concat(input.Reverse).ToArray();
                fields["TR0"] = string.Join('|', flows.Select(f => N(f.Mean)));
                fields["TR1"] = string.Join('|', flows.Select(f => N(f.Deviation)));
                fields["TR2"] = string.Join('|', flows.Select(f => N(f.Volume)));
                break;
            case BicycleMode.Signal:
                if (input.Signals.Count != 1)
                    throw new InvalidDataException("KHCS 신호교차로 유형의 교차로 신호조건은 한 행이어야 합니다.");
                var signal = input.Signals[0];
                if (signal.Green > 100)
                    throw new InvalidDataException("KHCS 자전거도로 신호교차로 화면은 녹색시간을 최대 100초까지 저장합니다. 현재 값을 보존하려면 .khcm26으로 저장하세요.");
                if (signal.Cycle > 300)
                    throw new InvalidDataException("KHCS 자전거도로 신호교차로 화면은 주기를 최대 300초까지 저장합니다. 현재 값을 보존하려면 .khcm26으로 저장하세요.");
                if (signal.Cycle is null or < 1)
                    throw new InvalidDataException("KHCS 자전거도로 신호교차로 화면은 주기를 최소 1초로 저장합니다. 현재 값을 보존하려면 .khcm26으로 저장하세요.");
                if (signal.Pedestrian && signal.Crossing > 100)
                    throw new InvalidDataException("KHCS 자전거도로 신호교차로 화면은 횡단도 길이를 최대 100m까지 저장합니다. 현재 값을 보존하려면 .khcm26으로 저장하세요.");
                if (!signal.Pedestrian && signal.Crossing.GetValueOrDefault() != 0)
                    throw new InvalidDataException("KHCS에서 차량 직진신호를 선택하면 횡단도 길이를 0m로 저장합니다. 현재 값을 보존하려면 .khcm26으로 저장하세요.");
                var (width, bikes, pmd) = BicycleAnalysis.SignalInputs(input, signal);
                if (signal.Green < 0 || signal.Crossing < 0 || width is < 0 or > 3.5 || bikes is < 0 or > 9999 || pmd is < 0 or > 9999)
                    throw new InvalidDataException("KHCS에서 신호시간, 횡단도 길이, 도로 폭 또는 교통량이 달라질 수 있습니다. 원래 값을 보존하려면 .khcm26으로 저장하세요.");
                fields["S_Width"] = N(width);
                fields["S_Vol1"] = N(bikes);
                fields["S_Vol2"] = N(pmd);
                fields["S_SigType"] = signal.Pedestrian ? (signal.KhcsSignalLabel == "-1" ? "-1" : "0") : "1";
                fields["S_Cross"] = N(signal.Crossing.GetValueOrDefault());
                fields["S_Cycle"] = N(signal.Cycle);
                fields["S_Green"] = N(signal.Green.GetValueOrDefault());
                break;
            case BicycleMode.Urban:
                var defaults = BicycleAnalysis.BetaUrbanDefaults(input);
                if (input.Width != defaults.Width || input.Bikes != defaults.Bikes || input.Pmd != defaults.Pmd)
                    throw new InvalidDataException("KHCS에서 도시가로의 기본 폭이나 기본 교통량이 달라집니다. 원래 입력은 .khcm26으로 저장하세요.");
                fields["U_Width"] = N(input.Width);
                fields["U_Vol1"] = N(input.Bikes);
                fields["U_Vol2"] = N(input.Pmd);
                for (var i = 0; i < input.Signals.Count; i++)
                {
                    var intersection = input.Signals[i];
                    var label = intersection.KhcsSignalLabel is string original && IsUrbanPedestrian(original) == intersection.Pedestrian
                        ? original
                        : intersection.Pedestrian ? PedestrianSignal : VehicleSignal;
                    if (label.Contains('|'))
                        throw new InvalidDataException("KHCS 교차로 신호 유형의 | 문자를 확인하세요.");
                    fields[$"ISX{i}"] = string.Join('|', label,
                        N(intersection.Green), N(intersection.Cycle), N(intersection.Crossing), N(intersection.Width),
                        N(intersection.Bikes), N(intersection.Pmd));
                }
                for (var i = 0; i < input.Segments.Count; i++)
                    fields[$"SGK{i}"] = string.Join('|', N(input.Segments[i].Length), N(input.Segments[i].Speed));
                break;
        }
        FacilityProject.WriteOfficial(path, Header, fields);
    }
}
