using System.Text.Json;
using System.Globalization;

namespace Khcm.Edition2026;

public static class DiamondFiles
{
    internal const string Facility = "diamond";
    private static readonly JsonSerializerOptions ReadOptions = FacilityProject.WithFileDefaults(
        () => new DiamondInput { PeakHourFactor = .95 });
    private const string OfficialHeader = "2026KHCS-DIAMOND|v3";
    public static bool IsDiamond(string path)
    {
        if (!HighwayFiles.IsProjectPath(path))
        {
            using var reader = File.OpenText(path);
            return reader.ReadLine()?.Trim() == OfficialHeader;
        }
        return FacilityProject.ReadFacility(path) is Facility or DiamondPairFiles.Facility;
    }

    public static SignalInput? ReadSinglePointSignalDraft(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return null;
        using var reader = File.OpenText(path);
        if (reader.ReadLine()?.Trim() != OfficialHeader) return null;
        var metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('=');
            if (separator <= 0) continue;
            var key = line[..separator];
            if (key.Equals("Kind", StringComparison.OrdinalIgnoreCase) ||
                key.Equals("Name", StringComparison.OrdinalIgnoreCase) ||
                key.Equals("Surveyor", StringComparison.OrdinalIgnoreCase) ||
                key.Equals("SurveyTime", StringComparison.OrdinalIgnoreCase) ||
                key.Equals("eG", StringComparison.OrdinalIgnoreCase) ||
                key.Equals("ls", StringComparison.OrdinalIgnoreCase))
            {
                if (!metadata.TryAdd(key, line[(separator + 1)..]))
                    throw new InvalidDataException("결합부 파일에 중복 필드가 있습니다.");
            }
        }

        bool Parse(string key, out double value) => double.TryParse(metadata.GetValueOrDefault(key),
            NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        if (!Parse("Kind", out var kind) || kind != 1) return null;
        double Time(string key, double fallback)
        {
            if (string.IsNullOrWhiteSpace(metadata.GetValueOrDefault(key))) return fallback;
            if (Parse(key, out var value) && value is >= 0 and <= 10)
                return value == 0 ? fallback : value;
            throw new InvalidDataException($"신호교차로에 가져올 {key} 시간을 확인하세요.");
        }

        // The v3 AP/SG rows describe two separate nodes and group green totals, without Chapter 8 phase assignments.
        var surveyTime = metadata.GetValueOrDefault("SurveyTime", "");
        var surveyWindow = ReadSinglePointSurvey(surveyTime, out var hour);
        return new()
        {
            Name = metadata.GetValueOrDefault("Name", ""),
            Surveyor = metadata.GetValueOrDefault("Surveyor", ""),
            SinglePointSurveyTime = string.IsNullOrWhiteSpace(surveyTime) ? null : surveyTime,
            SurveyWindow = surveyWindow,
            Hour = hour,
            StartupLoss = Time("ls", 2.3),
            Extension = Time("eG", 2),
        };
    }

    private static SignalSurveyWindow? ReadSinglePointSurvey(string surveyTime, out int hour)
    {
        hour = 0;
        var bounds = surveyTime.Split(['~', '～', '〜', '-', '–'], StringSplitOptions.TrimEntries);
        string[] formats = ["H:mm", "HH:mm", "H:mm:ss", "HH:mm:ss"];
        if (bounds.Length != 2 ||
            !TimeOnly.TryParseExact(bounds[0], formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            return null;
        var endText = bounds[1] is "24:00" or "24:00:00" ? "00:00" : bounds[1];
        if (!TimeOnly.TryParseExact(endText, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var end))
            return null;
        if (start == new TimeOnly(start.Hour, 0) && start.AddHours(1) == end)
            hour = start.Hour;
        return new(bounds[0], bounds[1]);
    }

    public static DiamondInput Read(string path)
    {
        if (HighwayFiles.IsProjectPath(path))
        {
            var input = FacilityProject.Read<DiamondInput>(path, Facility, "연결로–일반도로 결합부", ReadOptions);
            CheckSignalProjects(input);
            return input;
        }
        using var reader = File.OpenText(path);
        if (reader.ReadLine()?.Trim() != OfficialHeader)
            throw new InvalidDataException("공식 2026 KHCS 결합부 v3 파일인지 확인하세요.");

        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var approaches = new List<DiamondApproach>();
        var signals = new List<DiamondSignal>();
        var westName = "";
        var eastName = "";
        static double Number(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) &&
            double.IsFinite(number) ? number : throw new InvalidDataException($"결합부 파일의 숫자를 확인하세요. ({text})");
        static int Integer(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value : throw new InvalidDataException($"결합부 파일의 정수 값을 확인하세요. ({text})");
        static DiamondLeg Leg(string side, int direction) => (side, direction) switch
        {
            ("UP", 0) => DiamondLeg.WestRoad, ("UP", 1) => DiamondLeg.WestLink, ("UP", 3) => DiamondLeg.NorthRamp,
            ("DOWN", 0) => DiamondLeg.EastLink, ("DOWN", 1) => DiamondLeg.EastRoad, ("DOWN", 2) => DiamondLeg.SouthRamp,
            _ => throw new InvalidDataException("결합부 파일의 교차로와 접근로 방향을 확인하세요."),
        };
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith("[UP]", StringComparison.Ordinal))
                westName = line[4..];
            else if (line.StartsWith("[DOWN]", StringComparison.Ordinal))
                eastName = line[6..];
            else if (line.StartsWith("AP|", StringComparison.Ordinal))
            {
                var col = line.Split('|');
                if (col.Length < 22) throw new InvalidDataException("결합부 파일의 접근로 행이 부족합니다.");
                double Optional(int index, double fallback = 0) => col.Length > index && !string.IsNullOrWhiteSpace(col[index])
                    ? Number(col[index]) : fallback;
                int LaneCount(int index) => string.IsNullOrWhiteSpace(col[index]) ? 0 : Integer(col[index]);
                var details = new DiamondKhcsApproachDetails(Optional(22), Optional(23), Optional(24),
                    Optional(25), Optional(26), Optional(27) != 0, Optional(28), Optional(29), Optional(30));
                approaches.Add(new(Leg(col[1], Integer(col[2])), LaneCount(4), LaneCount(5), LaneCount(6),
                    Optional(7), Optional(8), Optional(9), Optional(10), Optional(21, 3.5), Optional(20),
                    Optional(11, 1), Optional(12, 1), Optional(13, 1), Optional(14, 1), Optional(16, 1), Optional(17, 1),
                    Optional(18, 1), Optional(19, 1.16), Optional(15, 1), Integer(col[3]) != 0)
                {
                    UpstreamLinkLength = Optional(31), CruiseSpeed = Optional(32, 60),
                    KhcsDetails = details == new DiamondKhcsApproachDetails() ? null : details,
                });
            }
            else if (line.StartsWith("SG|", StringComparison.Ordinal))
            {
                var col = line.Split('|');
                if (col.Length < 7 || col[2].Length < 4 || col[2][2] != '-')
                    throw new InvalidDataException("결합부 파일의 신호조건 행을 확인하세요.");
                var direction = col[2][..2] switch { "EB" => 0, "WB" => 1, "NB" => 2, "SB" => 3, _ => -1 };
                double Timing(int index) => col.Length <= index || string.IsNullOrWhiteSpace(col[index]) ? 0 : Number(col[index]);
                signals.Add(new(Leg(col[1], direction), col[2][3..], Timing(3), (DiamondLinkRole)Integer(col[4]),
                    Timing(5), Timing(6), Timing(7)));
            }
            else if (line.IndexOf('=') is > 0 and var separator && !line[..separator].Contains('|') &&
                !fields.TryAdd(line[..separator], line[(separator + 1)..]))
                throw new InvalidDataException("결합부 파일에 중복 필드가 있습니다.");
        }
        double Field(string key, double fallback) => fields.TryGetValue(key, out var text) && !string.IsNullOrWhiteSpace(text)
            ? Number(text) : fallback;
        double LossTime(string key, double fallback)
        {
            var time = Field(key, fallback);
            return time == 0 ? fallback : time;
        }
        if (Field("Kind", 2) != 2)
            throw new InvalidDataException("1점 교차형은 제8장 신호교차로에서 분석하세요.");
        var draft = new DiamondInput
        {
            Name = fields.GetValueOrDefault("Name", ""), LinkLength = Field("D", 90), PeakHourFactor = Field("PHF", .95),
            SurveyTime = fields.GetValueOrDefault("SurveyTime", ""), Surveyor = fields.GetValueOrDefault("Surveyor", ""),
            WestName = westName, EastName = eastName,
            BasicSaturationFlow = Field("BasicSat", 2200), GreenExtension = LossTime("eG", 2), StartupLoss = LossTime("ls", 2.3),
            HeavyShare = Field("PT", .05), SaturationHeadway = Field("H", 2), QueueSpacing = Field("lQ", 7.6),
            UpstreamSpeed = Field("MuUp", 16.67), DownstreamSpeed = Field("MuDown", 16.67),
            UpstreamFlow = Field("SuUp", 0) is var up && up > 0 ? up : null,
            DownstreamFlow = Field("SdDown", 0) is var down && down > 0 ? down : null,
            Period = Field("T", .25), WestCycle = Field("C1", 100), EastCycle = Field("C2", 100),
            Approaches = approaches, Signals = signals,
        };
        _ = DiamondAnalysis.LaneGroups(draft);
        return draft;
    }

    public static void Write(string path, DiamondInput input)
    {
        _ = DiamondAnalysis.LaneGroups(input);
        CheckSignalProjects(input);
        FacilityProject.Write(path, Facility, input);
    }

    private static void CheckSignalProjects(DiamondInput input)
    {
        if (input.WestSignal is { } west) SignalFiles.CheckStructure(west);
        if (input.EastSignal is { } east) SignalFiles.CheckStructure(east);
    }

    public static IReadOnlyList<string> KhcsPrecisionChanges(DiamondInput input)
    {
        input = DiamondAnalysis.ResolveOriginDestination(input);
        return DiamondAnalysis.BetaPrecisionChanges(input, DiamondAnalysis.PrepareBetaInput(input));
    }

    public static bool KhcsTrimsMetadata(DiamondInput input) =>
        input.Name != input.Name.Trim() || input.SurveyTime != input.SurveyTime.Trim() || input.Surveyor != input.Surveyor.Trim();

    public static void WriteOfficial(string path, DiamondInput input, bool useBetaPrecision = false)
    {
        if (!string.Equals(Path.GetExtension(path), ".khcs", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("KHCS 파일은 .khcs 확장자로 저장하세요.");
        if (input.WestSignal is not null || input.EastSignal is not null)
            throw new InvalidDataException("연결된 개별 교차로의 입력을 보존하려면 .khca26으로 저장하세요.");
        input = DiamondAnalysis.ResolveOriginDestination(input);
        var normalized = DiamondAnalysis.PrepareBetaInput(input);
        if (useBetaPrecision)
            input = normalized;
        else
        {
            if (input.LinkLength != normalized.LinkLength)
                throw new InvalidDataException("KHCS 베타는 내부링크 길이를 0.1m 단위로 저장합니다. 더 정밀한 소수 길이를 보존하려면 .khca26으로 저장하세요.");
            var precisionChanges = DiamondAnalysis.BetaPrecisionChanges(input, normalized);
            if (precisionChanges.Count > 0)
                throw new InvalidDataException($"KHCS 베타에서 다시 열면 {string.Join(", ", precisionChanges)}의 소수 입력이 바뀝니다. 원래 정밀도를 보존하려면 .khca26으로 저장하세요.");
        }
        if (DiamondAnalysis.LaneGroups(input).Count == 0)
            throw new InvalidDataException("KHCS에서 열 수 있도록 교통량이 있는 차로군을 먼저 입력하세요.");
        if (new[] { input.Name, input.SurveyTime, input.Surveyor, input.WestName, input.EastName }
            .Any(value => value is null || value.Contains('\r') || value.Contains('\n')))
            throw new InvalidDataException("명칭과 조사 정보는 한 줄로 입력하세요.");
        static string Format(FormattableString line) => line.ToString(CultureInfo.InvariantCulture);
        string[] lines =
        [
            OfficialHeader, $"Name={input.Name}", "Kind=2", Format($"D={input.LinkLength}"),
            Format($"BasicSat={input.BasicSaturationFlow}"), Format($"PHF={input.PeakHourFactor}"), Format($"PT={input.HeavyShare}"),
            Format($"H={input.SaturationHeadway}"), Format($"MuUp={input.UpstreamSpeed}"), Format($"MuDown={input.DownstreamSpeed}"),
            Format($"SuUp={input.UpstreamFlow ?? 0}"), Format($"SdDown={input.DownstreamFlow ?? 0}"),
            Format($"lQ={input.QueueSpacing}"), Format($"eG={input.GreenExtension}"), Format($"ls={input.StartupLoss}"),
            Format($"T={input.Period}"), Format($"C1={input.WestCycle}"), Format($"C2={input.EastCycle}"),
            $"SurveyTime={input.SurveyTime}", $"Surveyor={input.Surveyor}",
        ];
        static (string Side, int Direction, string Code) Location(DiamondLeg leg) => leg switch
        {
            DiamondLeg.WestRoad => ("UP", 0, "EB"), DiamondLeg.WestLink => ("UP", 1, "WB"),
            DiamondLeg.NorthRamp => ("UP", 3, "SB"), DiamondLeg.EastLink => ("DOWN", 0, "EB"),
            DiamondLeg.EastRoad => ("DOWN", 1, "WB"), DiamondLeg.SouthRamp => ("DOWN", 2, "NB"),
            _ => throw new InvalidDataException("결합부의 접근로 방향을 확인하세요."),
        };
        var output = new List<string>(lines);
        foreach (var side in new[] { "UP", "DOWN" })
        {
            foreach (var a in input.Approaches.Where(a => Location(a.Leg).Side == side))
            {
                var d = a.KhcsDetails ?? new DiamondKhcsApproachDetails();
                output.Add(Format($"AP|{side}|{Location(a.Leg).Direction}|{(a.Enabled ? -1 : 0)}|{a.LeftLanes}|{a.ThroughLanes}|{a.RightLanes}|{a.Left}|{a.Through}|{a.Right}|{a.UTurn}|{a.LeftUse}|{a.ThroughUse}|{a.RightUse}|{a.UTurnUse}|{a.RedRightFactor}|{a.LeftGeometry}|{a.LeftPedestrians}|{a.LeftUTurns}|{a.RightEquivalent}|{a.Grade}|{a.Width}|{d.BusStopDistance}|{d.LeftRadius}|{d.EnteringVolume}|{d.ExitingVolume}|{d.BusStops}|{(d.HasParking ? -1 : 0)}|{d.ParkingActivity}|{d.Pedestrians}|{d.PedestrianGreen}|{a.UpstreamLinkLength}|{a.CruiseSpeed}"));
            }
            foreach (var signal in input.Signals.Where(signal => Location(signal.Leg).Side == side))
            {
                if (string.IsNullOrEmpty(signal.Group) || signal.Group.Any(character => !char.IsAsciiLetterUpper(character)))
                    throw new InvalidDataException($"차로군 코드 {signal.Group}의 KHCS 형식을 확인하세요.");
                output.Add(Format($"SG|{side}|{Location(signal.Leg).Code}-{signal.Group}|{signal.Green}|{(int)signal.Role}|{signal.LinkQueue}|{signal.OverlapGreen}|{signal.InitialQueue}"));
            }
        }
        output.Add($"[UP]{input.WestName}");
        output.Add($"[DOWN]{input.EastName}");
        FacilityProject.WriteOfficial(path, output);
    }
}

public static class DiamondExamples
{
    public static DiamondInput Blank() => new()
    {
        Approaches = Enum.GetValues<DiamondLeg>().Select(leg => new DiamondApproach(leg, 0, 0, 0, 0, 0, 0)).ToArray(),
    };

    public static DiamondInput Load(int example)
    {
        const DiamondLeg w = DiamondLeg.WestRoad, wl = DiamondLeg.WestLink, n = DiamondLeg.NorthRamp;
        const DiamondLeg e = DiamondLeg.EastRoad, el = DiamondLeg.EastLink, s = DiamondLeg.SouthRamp;
        const DiamondLinkRole up = DiamondLinkRole.Upstream, down = DiamondLinkRole.Downstream;
        return example switch
        {
            1 => new()
            {
                Name = "제9장 예제 1 · 오공구 다이아몬드형 인터체인지", PeakHourFactor = .95,
                Approaches =
                [
                    new(w, 0, 3, 1, 0, 2645, 250, ThroughUse: 1.05),
                    new(wl, 1, 3, 0, 575, 730, 0, ThroughUse: 1.1), new(n, 1, 0, 1, 74, 0, 114, Grade: 2),
                    new(el, 1, 3, 0, 810, 1909, 0, ThroughUse: 1.1),
                    new(e, 0, 3, 1, 0, 1073, 132, ThroughUse: 1.1), new(s, 1, 0, 1, 228, 0, 251, Grade: 2),
                ],
                Signals =
                [
                    new(w, "TH", 42, up), new(w, "RT", 42), new(wl, "LT", 27), new(wl, "TH", 72, down),
                    new(n, "LT", 22, up, 4), new(n, "RT", 22), new(el, "LT", 22), new(el, "TH", 67, down, .45),
                    new(e, "TH", 42, up), new(e, "RT", 42), new(s, "LT", 27, up), new(s, "RT", 27),
                ],
            },
            2 => new()
            {
                Name = "제9장 예제 2 · 사이육 다이아몬드형 인터체인지", LinkLength = 120, PeakHourFactor = .97,
                Approaches =
                [
                    new(w, 0, 3, 0, 0, 1100, 110, ThroughUse: 1.02),
                    new(wl, 1, 3, 0, 285, 925, 0, ThroughUse: 1.1), new(n, 1, 0, 1, 185, 0, 120, Grade: 2),
                    new(el, 1, 3, 0, 200, 1085, 0, ThroughUse: 1.1),
                    new(e, 0, 3, 0, 0, 1085, 180, ThroughUse: 1.02), new(s, 1, 0, 1, 125, 0, 210, Grade: 2),
                ],
                Signals =
                [
                    new(w, "TR", 25, up), new(wl, "LT", 30), new(wl, "TH", 60, down, .52, 25),
                    new(n, "LT", 30, up, 3), new(n, "RT", 30), new(el, "LT", 25), new(el, "TH", 60, down, .46, 30),
                    new(e, "TR", 30, up), new(s, "LT", 30, up, 3), new(s, "RT", 30),
                ],
            },
            _ => throw new ArgumentOutOfRangeException(nameof(example)),
        };
    }
}
