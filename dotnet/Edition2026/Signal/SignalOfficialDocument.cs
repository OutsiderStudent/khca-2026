using System.Globalization;

namespace Khcm.Edition2026;

public static partial class SignalFiles
{
    private static double? ImportApproachQueue(SortedDictionary<int, SignalLane> lanes, double approachQueue)
    {
        if (approachQueue < 0) throw Bad("접근로 초기대기행렬을 확인하세요.");
        if (approachQueue == 0 || lanes.Values.Any(lane => lane.Queue != 0)) return null;
        if (lanes.Count != 1) return approachQueue;
        var lane = lanes.First();
        lanes[lane.Key] = lane.Value with { Queue = approachQueue };
        return null;
    }

    private static double? UnassignedQueueForKhcs(SignalApproach approach)
    {
        if (approach.UnassignedInitialQueue is not null && (approach.Lanes.Any(lane => lane.Queue != 0) ||
            approach.RightTiming?.Geometry is { AuxiliaryInitialQueue: not 0 }))
            throw new InvalidDataException("일부 차로만 배정한 초기대기는 .khcm26에 저장하세요. KHCS 교환은 배정을 완료한 뒤 사용할 수 있습니다.");
        return approach.UnassignedInitialQueue;
    }

    private static SignalSurveyWindow? OfficialSurvey(IReadOnlyDictionary<string, string> fields)
    {
        fields.TryGetValue("SurveyTimeFrom", out var start);
        fields.TryGetValue("SurveyTimeTo", out var end);
        return start is null && end is null ? null : new(start ?? "", end ?? "");
    }

    private static int SurveyHour(SignalSurveyWindow? survey) =>
        TimeOnly.TryParse(survey?.Start, CultureInfo.InvariantCulture, out var start) ? start.Hour : 0;

    private static string? OptionalRoadName(string? name) => string.IsNullOrWhiteSpace(name) ? null : name;

    private sealed class SignalOfficialDocument
    {
        private readonly List<string> lines = [OfficialHeader];

        public SignalOfficialDocument(SignalInput input, int legCount)
        {
            Section("Intersection");
            Add("IntersectionName", input.Name);
            if (input.CrossRoadA is { } roadA) Add("CrossRoadA", roadA);
            if (input.CrossRoadB is { } roadB) Add("CrossRoadB", roadB);
            if (input.CrossRoadC is { } roadC) Add("CrossRoadC", roadC);
            Add("ApproachLabelStyle", 0);
            Add("SurveyorName", input.Surveyor);
            Add("SurveyDate", input.SurveyDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            Add("SurveyTimeFrom", input.SurveyWindow?.Start ?? $"{input.Hour:00}:00");
            Add("SurveyTimeTo", input.SurveyWindow?.End ?? $"{(input.Hour + 1) % 24:00}:00");
            Add("AnalystName", input.Analyst);
            Add("AnalyzedAt", input.AnalysisDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            Add("LegCount", legCount);
            Add("CycleLength", input.Cycle);
            Add("StartupLostTime", input.StartupLoss);
            Add("ExtensionGreenTime", input.Extension);
            Add("PedestrianGreenTime", 0);
            Add("ThreeLegShape", 0);
        }

        public void Section(string name) => lines.Add($"[{name}]");
        public void Add(params object[] fields) => lines.Add(string.Join('|', fields.Select(Field)));
        public void Write(string path) => FacilityProject.WriteOfficial(path, lines);

        private static string Field(object field) => field switch
        {
            double value => value.ToString("R", CultureInfo.InvariantCulture),
            bool value => value ? "1" : "0",
            IFormattable value => value.ToString(null, CultureInfo.InvariantCulture),
            string value when value.Contains('|') || value.Contains('\\') || value.Contains('\r') || value.Contains('\n') =>
                throw new InvalidDataException("KHCS 파일의 명칭과 조사 정보에 세로줄, 역슬래시 또는 줄바꿈을 사용할 수 없습니다."),
            _ => field.ToString() ?? "",
        };
    }

    private sealed record OfficialSegment(int Phase, int Index, int Kind, double Seconds, string Crosswalks, double SampleInPhase,
        SignalThroughRoutes TerminalBranchChanges = SignalThroughRoutes.None);

    internal static SignalRightTiming? CrosswalkTiming(SignalApproach approach)
    {
        var right = approach.RightTiming is { PedestrianGreenDuration: > 0 } ? approach.RightTiming : null;
        if (approach.UTurnTiming is not { } uTurn) return right;
        if (right is null) return new(uTurn.PedestrianGreenStart, uTurn.PedestrianGreenDuration);
        if (Math.Abs(right.PedestrianGreenStart - uTurn.PedestrianGreenStart) > 1e-8 ||
            Math.Abs(right.PedestrianGreenDuration - uTurn.PedestrianGreenDuration) > 1e-8)
            throw new InvalidDataException($"{SignalAnalysis.DirectionName(approach.Direction)} 유턴과 우회전의 횡단보도 녹색시간을 일치시키세요.");
        return right;
    }

    internal static IReadOnlyDictionary<SignalDirection, SignalRightTiming> RetimeCrosswalks(SignalInput input, IReadOnlyList<int> greens)
    {
        var timings = input.Approaches.Select(approach => (approach.Direction, Timing: CrosswalkTiming(approach)))
            .Where(item => item.Timing is not null).ToDictionary(item => (int)item.Direction, item => item.Timing!);
        if (timings.Count == 0) return new Dictionary<SignalDirection, SignalRightTiming>();
        var byPhase = CreateOfficialSegments(input, timings).ToLookup(segment => segment.Phase);
        var windows = timings.Keys.ToDictionary(id => id, _ => new List<(double Start, double End)>());
        var clock = 0d;
        for (var phase = 0; phase < input.Stages.Count; phase++)
        {
            var lastGreen = byPhase[phase].LastOrDefault(segment => segment.Kind == 0)?.Index;
            var budget = (double)greens[phase];
            if (lastGreen is null) clock += budget;
            foreach (var segment in byPhase[phase])
            {
                var duration = segment.Kind == 0
                    ? segment.Index == lastGreen ? budget : Math.Min(budget, segment.Seconds)
                    : segment.Seconds;
                if (segment.Kind == 0) budget -= duration;
                if (duration <= 0) continue;
                foreach (var id in segment.Crosswalks.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse))
                    windows[id].Add((clock, clock + duration));
                clock += duration;
            }
        }

        return timings.ToDictionary(pair => (SignalDirection)pair.Key, pair =>
        {
            var active = windows[pair.Key];
            var seconds = active.Sum(window => window.End - window.Start);
            if (seconds <= 1e-8 || active[^1].End - active[0].Start > seconds + 1e-8)
                throw new InvalidDataException($"{SignalAnalysis.DirectionName((SignalDirection)pair.Key)} 보행녹색을 한 구간으로 배치할 수 없습니다.");
            return pair.Value with { PedestrianGreenStart = active[0].Start, PedestrianGreenDuration = seconds };
        });
    }

    private static IReadOnlyList<OfficialSegment> CreateOfficialSegments(SignalInput input, IReadOnlyDictionary<int, SignalRightTiming> crosswalks)
    {
        var segments = new List<OfficialSegment>();
        var cycle = input.Cycle;
        var timings = crosswalks.Select(leg => (Id: leg.Key, Timing: leg.Value)).ToArray();
        var phaseStart = 0d;
        for (var phaseIndex = 0; phaseIndex < input.Stages.Count; phaseIndex++)
        {
            var stage = input.Stages[phaseIndex];
            var phaseOrigin = phaseStart;
            var parts = new[] { stage.Green, stage.Yellow, stage.AllRed };
            var segmentIndex = 0;
            for (var kind = 0; kind < parts.Length; kind++)
            {
                var end = phaseStart + parts[kind];
                if (end <= phaseStart) continue;
                var cuts = timings.SelectMany(item =>
                    new[] { item.Timing.PedestrianGreenStart, (item.Timing.PedestrianGreenStart + item.Timing.PedestrianGreenDuration) % cycle });
                if (kind == 0)
                    foreach (var window in stage.BranchWindows(true).Concat(stage.BranchWindows(false))
                        .Concat(stage.ConcurrentLeftWindows ?? []).Concat(stage.ConcurrentRightWindows ?? [])
                        .Concat(input.FiveLegGeometry?.Phases[phaseIndex].AdditionalBranchWindows() ?? []))
                        cuts = cuts.Append(phaseOrigin + window.Start).Append(phaseOrigin + window.Start + window.Green);
                var boundaries = cuts.Where(time => time > phaseStart + 1e-9 && time < end - 1e-9)
                    .Append(phaseStart).Append(end).Distinct().Order().ToArray();
                for (var i = 1; i < boundaries.Length; i++)
                {
                    var start = boundaries[i - 1];
                    var duration = boundaries[i] - start;
                    var sample = start + duration / 2;
                    var active = timings.Where(item =>
                        (sample - item.Timing.PedestrianGreenStart + cycle) % cycle < item.Timing.PedestrianGreenDuration);
                    segments.Add(new(phaseIndex, segmentIndex++, kind, duration, string.Join(',', active.Select(item => item.Id)), sample - phaseOrigin));
                }
                if (kind == 0 && input.FiveLegGeometry is { } geometry &&
                    geometry.TerminalBranchChanges(geometry.Phases[phaseIndex], stage) is var terminalChanges &&
                    terminalChanges != SignalThroughRoutes.None)
                    segments.Add(new(phaseIndex, segmentIndex++, kind, 0, "", stage.Green, terminalChanges));
                phaseStart = end;
            }
        }
        return segments;
    }
}
