using System.Globalization;
using System.Text;

namespace Khcm.Edition2026;

public static partial class SignalFiles
{
    private static SignalInput ReadOfficial(string path)
    {
        using var reader = new StreamReader(path, new UTF8Encoding(false, true), true);
        if (reader.ReadLine()?.Trim() != OfficialHeader) throw Bad("지원되는 공식 신호교차로 파일 형식인지 확인하세요.");

        string[] knownSections = ["Intersection", "Legs", "Approaches", "Lanes", "Volumes", "Phases", "PhaseMovements",
            "PhaseSegments", "SegmentMovements", "PedSegments", "Movements"];
        var sections = knownSections.ToDictionary(key => key, _ => new List<string[]>());
        List<string[]>? current = null;
        while (reader.ReadLine() is { } line)
        {
            line = line.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                if (!sections.TryGetValue(line[1..^1], out current)) throw Bad($"지원하지 않는 항목 {line}");
            }
            else
            {
                if (current is null) throw Bad("첫 번째 구역 표제가 누락되었습니다.");
                current.Add(SplitFields(line));
            }
        }

        var information = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in sections["Intersection"])
            if (row.Length != 2 || !information.TryAdd(row[0], row[1])) throw Bad("교차로 정보가 중복되었거나 손상되었습니다.");
        var approaches = IndexRows(sections["Approaches"], 33, "접근로");
        var legs = IndexRows(sections["Legs"], 5, "도로 갈래");
        var volumes = IndexRows(sections["Volumes"], 13, "교통량");
        var phaseRows = sections["Phases"];
        var phases = IndexRows(phaseRows, 5, "현시");
        if (approaches.Count is 5 or 6)
            return ReadFiveLeg(information, sections, approaches, legs, volumes, phases);
        if (approaches.Count is < 1 or > 4 || phases.Count is < 1 or > 12 ||
            !approaches.Keys.ToHashSet().SetEquals(volumes.Keys))
            throw Bad("접근로·현시 수와 교통량 자료의 연결을 확인하세요.");
        var directions = new Dictionary<int, SignalDirection>();
        foreach (var (id, row) in approaches) directions.Add(id, Cardinal(NumberAt(row, 14)));
        if (directions.Values.Distinct().Count() != directions.Count || legs.Count > 4)
            throw Bad("동·서·남·북 방향의 보호신호 교차로만 가져올 수 있습니다.");

        var lanes = approaches.Keys.ToDictionary(id => id, _ => new SortedDictionary<int, SignalLane>());
        var auxiliaryLanes = new Dictionary<int, (int LaneId, double Length)>();
        foreach (var row in sections["Lanes"])
        {
            Require(row, 9, "차로");
            var id = Integer(row[0]);
            if (!lanes.TryGetValue(id, out var list)) throw Bad("차로가 연결된 접근로가 없습니다.");
            if (AnyNonzero(row, 10, 11)) throw Bad("분기 직진 차로는 지원 범위를 벗어납니다.");
            var turns = Turns(row, 6, 7) | (Flag(row[8]) ? SignalTurn.Right : SignalTurn.None) |
                (Flag(row[5]) ? SignalTurn.UTurn : SignalTurn.None);
            var type = Integer(row[2]);
            if (type != (turns switch
                { SignalTurn.UTurn => 0, (SignalTurn.UTurn | SignalTurn.Left) => 1, SignalTurn.Left => 2, SignalTurn.Through => 4, SignalTurn.Left | SignalTurn.Through => 3, SignalTurn.Through | SignalTurn.Right => 5, SignalTurn.Right => 6,
                    SignalTurn.Left | SignalTurn.Through | SignalTurn.Right => 8,
                    SignalTurn.Left | SignalTurn.Right => 9, _ => -1 }))
                throw Bad("차로유형과 노면 이동방향이 일치하지 않습니다.");
            var laneId = Integer(row[1]);
            if (Flag(row[4]) && (turns != SignalTurn.Right || !auxiliaryLanes.TryAdd(id, (laneId, NumberAt(row, 12)))))
                throw Bad("가장 오른쪽 우회전 부가차로 한 개만 가져올 수 있습니다.");
            if (!list.TryAdd(laneId, new(turns, Number(row[3]), NumberAt(row, 9))))
                throw Bad("차로 번호가 중복되었습니다.");
        }

        var rightApproaches = new Dictionary<int, SignalRightTiming>();
        var throughGreenRight = new HashSet<int>();
        var dedicatedRight = new HashSet<int>();
        var permissiveLeft = new HashSet<int>();
        var combinedLeft = new HashSet<int>();
        var leftGreenUTurns = new HashSet<int>();
        var dedicatedUTurns = new HashSet<int>();
        var pedestrianUTurns = new Dictionary<int, SignalUTurnTiming>();
        var inputApproaches = new List<SignalApproach>();
        foreach (var (id, row) in approaches)
        {
            var leg = IntegerAt(row, 45);
            if (leg > 0 && legs.Count > 0 &&
                (!legs.TryGetValue(leg, out var legRow) || !Flag(legRow[3]) || Cardinal(NumberAt(legRow, 1)) != directions[id]))
                throw Bad("접근로와 진입 도로 갈래가 일치하지 않습니다.");
            if (!Flag(row[7])) throw Bad("차량 신호가 설치된 접근로만 가져올 수 있습니다.");
            if (NumberAt(row, 19) != 0)
                throw Bad("좌회전 부가차로가 포함되어 있습니다.");
            var uTurnAuxiliary = NumberAt(row, 10);
            var mode = IntegerAt(row, 21);
            if (uTurnAuxiliary != 0)
            {
                if (uTurnAuxiliary < 0 || !FlagAt(row, 33) || mode != 1 ||
                    !lanes[id].TryGetValue(1, out var first) || first.Turns is not (SignalTurn.Left or (SignalTurn.UTurn | SignalTurn.Left)))
                    throw Bad("유턴 부가차로는 보행녹색과 보호 좌회전 녹색을 함께 쓰며 첫 차로가 좌회전을 허용해야 합니다.");
                // KHCS stores the base lane's pavement marking. Table 8-71 analyzes it as shared when a bay is attached.
                lanes[id][1] = first with { Turns = SignalTurn.UTurn | SignalTurn.Left };
            }
            if (lanes[id].Values.Any(l => l.Turns.HasFlag(SignalTurn.UTurn)))
            {
                if (mode is not (1 or 2 or 3 or 4))
                    throw Bad("유턴 통행 방법을 확인하세요.");
                if (mode == 3) dedicatedUTurns.Add(id);
                if (mode is 1 or 4)
                {
                    var shared = lanes[id].Values.Any(l => l.Turns == (SignalTurn.UTurn | SignalTurn.Left));
                    if (shared && (mode != 1 || (FlagAt(row, 33) && uTurnAuxiliary == 0)))
                        throw Bad("유·좌 공용차로의 유턴 허용 신호와 부가차로 길이를 확인하세요.");
                    if (!Flag(row[6]) || !FlagAt(row, 26) ||
                        NumberAt(row, 24) <= 0 || row.Length <= 25 || row[25].Length == 0 || Number(row[25]) < 0)
                        throw Bad("보행녹색 유턴은 보행녹색 시작·지속시간이 명시되어야 합니다.");
                    pedestrianUTurns[id] = new(Number(row[25]), Number(row[24]), mode == 1, shared ? NumberAt(row, 37) : 0, uTurnAuxiliary);
                }
                if (mode is 1 or 2) leftGreenUTurns.Add(id);
            }
            else if (FlagAt(row, 33))
                throw Bad("유턴을 허용하는 노면표시를 확인하세요.");
            var leftType = IntegerAt(row, 31);
            var hasLeft = lanes[id].Values.Any(l => l.Turns.HasFlag(SignalTurn.Left));
            if (leftType is 1 or 3 && hasLeft)
            {
                var opposingId = IntegerAt(row, 46);
                if (opposingId > 0 && (!directions.TryGetValue(opposingId, out var opposingDirection) ||
                    !IsOpposite(directions[id], opposingDirection)))
                    throw Bad("비보호 좌회전의 대향 접근로와 방향이 일치하지 않습니다.");
                (leftType == 1 ? permissiveLeft : combinedLeft).Add(id);
            }
            if (lanes[id].Count != Integer(row[4]) || !lanes[id].Keys.SequenceEqual(Enumerable.Range(1, lanes[id].Count)))
                throw Bad("접근로에 저장된 차로 수와 차로 목록이 일치하지 않습니다.");
            var auxiliaryLength = NumberAt(row, 11);
            var islandLength = NumberAt(row, 20);
            var hasIsland = FlagAt(row, 36);
            var auxiliaryCount = IntegerAt(row, 34);
            var effectiveStorage = Math.Max(auxiliaryLength, islandLength);
            var analysisLanes = lanes[id];
            var (auxiliaryId, auxiliaryLaneLength) = auxiliaryLanes.GetValueOrDefault(id);
            var throughMarking = false;
            var auxiliaryQueue = 0d;
            double? auxiliaryWidth = null;
            if (auxiliaryLength < 0 || islandLength < 0 || auxiliaryLaneLength < 0 || auxiliaryCount > 1 ||
                (auxiliaryCount == 1 && auxiliaryId == 0) ||
                ((auxiliaryId > 0 || hasIsland) && effectiveStorage <= 0))
                throw Bad("우회전 부가차로·교통섬과 대기공간 길이를 확인하세요.");
            if (auxiliaryId > 0)
            {
                var auxiliary = analysisLanes[auxiliaryId];
                if (auxiliaryId != analysisLanes.Count ||
                    !analysisLanes.TryGetValue(auxiliaryId - 1, out var shared) ||
                    shared.Turns is not (SignalTurn.Through or (SignalTurn.Through | SignalTurn.Right)))
                    throw Bad("우회전 부가차로 바로 왼쪽에 직진 차로가 있어야 합니다.");
                auxiliaryQueue = auxiliary.Queue;
                if (Math.Abs(shared.Width - auxiliary.Width) > 1e-8) auxiliaryWidth = auxiliary.Width;
                if (auxiliaryQueue != 0) _ = ImportApproachQueue(analysisLanes, NumberAt(row, 12));
                analysisLanes.Remove(auxiliaryId);
            }
            if (effectiveStorage > 0)
            {
                if (analysisLanes.Count == 0) throw Bad("대기공간에 인접한 직진 차로가 없습니다.");
                var last = analysisLanes.Last();
                var combined = SignalTurn.Through | SignalTurn.Right;
                if (last.Value.Turns == SignalTurn.Through && (auxiliaryId > 0 || hasIsland))
                {
                    throughMarking = true;
                    analysisLanes[last.Key] = last.Value with { Turns = combined };
                }
                else if (last.Value.Turns != combined)
                    throw Bad("도류화 대기공간과 연결되는 직·우 공용차로를 확인하세요.");
            }
            var unassignedQueue = auxiliaryQueue == 0 ? ImportApproachQueue(analysisLanes, NumberAt(row, 12)) : null;
            var flow = volumes[id];
            var rightType = IntegerAt(row, 32);
            var prohibitRightOnRed = rightType == 1 && FlagAt(row, 18);
            if (rightType == 2)
            {
                if (auxiliaryId > 0 || effectiveStorage > 0 || !analysisLanes.Values.Any(l => l.Turns == SignalTurn.Right))
                    throw Bad("우회전 전용신호는 분리된 우회전 전용차로가 필요합니다.");
                dedicatedRight.Add(id);
            }
            else
            {
                if (FlagAt(row, 27) || NumberAt(row, 40) != 0)
                    throw Bad("우회전 전용신호 자료와 우회전 통행 방법이 일치하지 않습니다.");
                if (lanes[id].Values.Any(lane => lane.Turns.HasFlag(SignalTurn.Right)))
                {
                    var hasRightCrosswalk = Flag(row[6]) && Flag(row[26]) &&
                        NumberAt(row, 24) > 0 && row[25].Length > 0 && Number(row[25]) >= 0;
                    var noPedestrianConflict = !Flag(row[6]) && !Flag(row[26]) && NumberAt(row, 24) <= 0;
                    if (rightType != 1 || (!prohibitRightOnRed && !hasRightCrosswalk && !noPedestrianConflict))
                        throw Bad("적색 우회전은 보행녹색 시작·지속시간이 명시된 경우에만 가져올 수 있습니다.");
                    throughGreenRight.Add(id);
                    var geometry = effectiveStorage > 0
                        ? new SignalRightGeometry(auxiliaryLength, islandLength, auxiliaryId > 0 ? auxiliaryLaneLength : null,
                            throughMarking, auxiliaryQueue, auxiliaryWidth)
                        : null;
                    if (hasRightCrosswalk || geometry is not null || noPedestrianConflict && !prohibitRightOnRed)
                        rightApproaches[id] = new(hasRightCrosswalk ? Number(row[25]) : 0,
                            hasRightCrosswalk ? Number(row[24]) : 0, effectiveStorage, geometry)
                        { NoPedestrianConflict = noPedestrianConflict && !prohibitRightOnRed };
                }
                else if (AnyNonzero(flow, 10, 11, 12)) throw Bad("우회전 교통량에 대응하는 차로가 없습니다.");
            }
            var opposing = IntegerAt(row, 29);
            if (opposing <= 0) opposing = IntegerAt(row, 30, 2);
            var arrival = Number(row[13]);
            inputApproaches.Add(new()
            {
                Direction = directions[id], Name = string.IsNullOrWhiteSpace(row[3]) ||
                    row[3] == row[1] && !string.IsNullOrWhiteSpace(row[2]) ? row[2] : row[3],
                LegacyRightBusLane = Flag(row[9]),
                ProhibitRightOnRed = prohibitRightOnRed,
                UnassignedInitialQueue = unassignedQueue,
                Phf = Number(row[5]) == 0 ? 1 : Number(row[5]), Grade = Number(row[8]),
                GreenArrival = arrival != 0 || FlagAt(row, 44) ? arrival : null,
                LeftRadius = FlagAt(row, 17) ? 20 : NumberAt(row, 16), OpposingLanes = Math.Max(1, opposing),
                UTurn = new(Number(flow[1]), Number(flow[2]), Number(flow[3])),
                UTurnTiming = pedestrianUTurns.GetValueOrDefault(id),
                DedicatedUTurnSignal = dedicatedUTurns.Contains(id),
                Left = new(Number(flow[4]), Number(flow[5]), Number(flow[6])),
                Through = new(Number(flow[7]), Number(flow[8]), Number(flow[9])),
                Right = new(Number(flow[10]), Number(flow[11]), Number(flow[12])), RightTiming = rightApproaches.GetValueOrDefault(id),
                DedicatedRightSignal = dedicatedRight.Contains(id),
                KhcsRightSignalGreen = dedicatedRight.Contains(id) && NumberAt(row, 40) > 0 ? NumberAt(row, 40) : null,
                PermissiveLeft = permissiveLeft.Contains(id), CombinedLeft = combinedLeft.Contains(id),
                Lanes = lanes[id].Values.ToArray(),
            });
        }
        var permissions = phases.Keys.ToDictionary(id => id, _ => new Dictionary<int, SignalTurn>());
        foreach (var row in sections["PhaseMovements"])
        {
            Require(row, 9, "현시 이동");
            var phase = Integer(row[0]);
            var id = Integer(row[1]);
            if (!permissions.TryGetValue(phase, out var map) || !approaches.ContainsKey(id))
                throw Bad("현시 이동의 현시 번호 또는 접근로 번호를 찾을 수 없습니다.");
            var hasUTurn = Flag(row[2]);
            var dedicatedU = dedicatedUTurns.Contains(id);
            if (AnyNonzero(row, 6, 7) || (hasUTurn && !dedicatedU && (!leftGreenUTurns.Contains(id) || !Flag(row[3]))) || (Flag(row[3]) && !LeftKindMatches(row[8],
                IsPermissivePhase(id, Turns(row, 3, 4), permissiveLeft, combinedLeft))))
                throw Bad("유턴·분기 직진 또는 접근로 설정과 다른 좌회전 현시가 포함되어 있습니다.");
            var hasRight = Flag(row[5]);
            var dedicated = dedicatedRight.Contains(id);
            if (hasRight && !dedicated && (!throughGreenRight.Contains(id) || !Flag(row[4])))
                throw Bad("적색 우회전 방식의 차량 녹색 우회전은 직진과 같은 현시에 있어야 합니다.");
            var turns = Turns(row, 3, 4) | (hasRight && dedicated ? SignalTurn.Right : SignalTurn.None) |
                (hasUTurn && dedicatedU ? SignalTurn.UTurn : SignalTurn.None);
            if (turns != SignalTurn.None && !map.TryAdd(id, turns)) throw Bad("같은 현시에 접근로 이동이 중복되었습니다.");
        }
        // KHCS 1.1 can retain a former through row after changing a lane to left/right.
        // Volumes is the input; ignore that obsolete row when there is no through lane or demand.
        var leftRightOnly = lanes.Where(entry =>
            entry.Value.Count == 1 && entry.Value.Values.Single().Turns == (SignalTurn.Left | SignalTurn.Right) &&
            !AnyNonzero(volumes[entry.Key], 7, 8, 9)).Select(entry => entry.Key).ToHashSet();
        CheckOfficialVolumes(sections["Movements"].Where(row =>
            row.Length < 3 || row[2] != "T" || !leftRightOnly.Contains(Integer(row[0]))).ToList(),
            approaches, volumes, permissions, throughGreenRight, dedicatedRight,
            permissiveLeft, combinedLeft, leftGreenUTurns.Union(pedestrianUTurns.Keys).Union(dedicatedUTurns).ToHashSet());
        foreach (var id in throughGreenRight)
        {
            var rightPhase = IntegerAt(approaches[id], 28);
            if (rightPhase > 0 && (!permissions.TryGetValue(rightPhase, out var permitted) ||
                !permitted.GetValueOrDefault(id).HasFlag(SignalTurn.Through)))
                throw Bad("우회전 녹색과 직진 녹색에 서로 다른 현시가 지정되어 있습니다.");
        }
        foreach (var id in dedicatedRight)
        {
            var rightPhase = IntegerAt(approaches[id], 28);
            var rightGreen = phaseRows.Where(row => permissions[Integer(row[0])].GetValueOrDefault(id).HasFlag(SignalTurn.Right))
                .Sum(row => Number(row[1]));
            var stored = NumberAt(approaches[id], 40);
            if (rightGreen <= 0 || stored < 0 ||
                (rightPhase > 0 && (!permissions.TryGetValue(rightPhase, out var permitted) ||
                    !permitted.GetValueOrDefault(id).HasFlag(SignalTurn.Right))))
                throw Bad("우회전 전용신호의 녹색시간과 우회전이 허용된 현시를 확인하세요.");
        }
        var pedestrianWindows = rightApproaches.Where(kv => kv.Value.PedestrianGreenDuration > 0).ToDictionary(kv => kv.Key,
            kv => (kv.Value.PedestrianGreenStart, kv.Value.PedestrianGreenDuration));
        foreach (var (id, timing) in pedestrianUTurns)
            pedestrianWindows[id] = (timing.PedestrianGreenStart, timing.PedestrianGreenDuration);
        var redDuringYellow = CheckOfficialSegments(sections["PhaseSegments"], sections["SegmentMovements"], phaseRows, permissions, approaches,
            throughGreenRight, dedicatedRight, permissiveLeft, combinedLeft, leftGreenUTurns, dedicatedUTurns, pedestrianWindows);
        // KHCS 1.1 may record only circular green in the phase and segment tables.
        // The approach's permissive mode supplies the corresponding left-turn permission.
        const SignalTurn both = SignalTurn.Left | SignalTurn.Through;
        var implicitCombined = combinedLeft.Where(id =>
            !permissions.Values.Any(map => (map.GetValueOrDefault(id) & both) == both)).ToArray();
        var implicitByPhase = permissions.ToDictionary(phase => phase.Key, phase =>
            implicitCombined.Where(id => phase.Value.GetValueOrDefault(id).HasFlag(SignalTurn.Through)).ToArray());
        foreach (var map in permissions.Values)
            foreach (var id in permissiveLeft.Where(id => map.GetValueOrDefault(id).HasFlag(SignalTurn.Through)))
                map[id] |= SignalTurn.Left;
        foreach (var (phase, ids) in implicitByPhase)
            foreach (var id in ids)
                permissions[phase][id] |= SignalTurn.Left;
        var stages = phaseRows.Select((row, index) => new SignalStage
        {
            Green = Number(row[1]), Yellow = Number(row[2]), AllRed = Number(row[3]),
            Permissions = permissions[Integer(row[0])].Select(p => new SignalPermission(directions[p.Key], p.Value)).ToArray(),
            RedDuringYellow = redDuringYellow.TryGetValue(index, out var red) ? red.Select(id => directions[id]).Order().ToArray() : null,
            ImplicitCombinedLeft = implicitByPhase[Integer(row[0])] is { Length: > 0 } implicitLeft
                ? implicitLeft.Select(id => directions[id]).Order().ToArray() : null,
        }).ToArray();
        var survey = OfficialSurvey(information);
        var merged = new SignalInput
        {
            CrossRoadA = information.GetValueOrDefault("CrossRoadA"),
            CrossRoadB = information.GetValueOrDefault("CrossRoadB"),
            CrossRoadC = information.GetValueOrDefault("CrossRoadC"),
            Name = information.GetValueOrDefault("IntersectionName", ""),
            Surveyor = information.GetValueOrDefault("SurveyorName", ""),
            Analyst = information.GetValueOrDefault("AnalystName", ""),
            SurveyDate = OfficialDate(information.GetValueOrDefault("SurveyDate", "")),
            SurveyDateOmitted = information.TryGetValue("SurveyDate", out var surveyDate) && string.IsNullOrWhiteSpace(surveyDate),
            AnalysisDate = OfficialDate(information.GetValueOrDefault("AnalyzedAt", "")),
            SurveyWindow = survey,
            Hour = SurveyHour(survey),
            StartupLoss = OfficialSetting("StartupLostTime", 2.3),
            Extension = OfficialSetting("ExtensionGreenTime", 2),
            Approaches = inputApproaches.Select(approach => approach.KhcsRightSignalGreen is double stored &&
                Math.Abs(stored - stages.Where(stage => stage.For(approach.Direction).HasFlag(SignalTurn.Right)).Sum(stage => stage.Green)) < 1e-8
                ? approach with { KhcsRightSignalGreen = null } : approach).ToArray(),
            Stages = stages,
        };
        var cycle = OfficialSetting("CycleLength", 0);
        if (cycle > 0) CheckOfficialCycle(merged, cycle);
        CheckStructure(merged);
        // Opening a file must retain this input error for the editor, while analysis and export
        // continue to validate the original input. All other exchange validation still applies.
        static bool NeedsUTurnLane(SignalApproach a) =>
            !a.UTurn.IsEmpty() && !a.Lanes.Any(lane => lane.Turns.HasFlag(SignalTurn.UTurn));
        var validationInput = merged.Approaches.Any(NeedsUTurnLane) ? merged with
        {
            Approaches = merged.Approaches.Select(a => NeedsUTurnLane(a) ? a with { UTurn = new() } : a).ToArray(),
        } : merged;
        SignalAnalysis.Validate(SignalAnalysis.ForCardinalExchangeValidation(validationInput), requireVolume: false, allowUnassignedQueue: true, allowExchangeOnlyPlans: true, allowUnusableSaturationFactors: true);
        return merged;

        double OfficialSetting(string key, double fallback)
        {
            var value = information.GetValueOrDefault(key, "");
            return value.Length == 0 || Number(value) == 0 ? fallback : Number(value);
        }
    }

    private static void CheckOfficialCycle(SignalInput input, double cycle)
    {
        var cycleTolerance = .02;
        if (cycle == Math.Round(cycle, 2) && input.Stages.All(stage =>
            stage.Green == Math.Round(stage.Green, 2) && stage.Yellow == Math.Round(stage.Yellow, 2) &&
            stage.AllRed == Math.Round(stage.AllRed, 2)))
        {
            // KHCS rounds the displayed cycle and each of the three durations per phase separately.
            cycleTolerance = Math.Max(cycleTolerance, (3 * input.Stages.Count + 1) * .005);
        }
        if (Math.Abs(input.Cycle - cycle) > cycleTolerance + 1e-9)
            throw Bad("저장된 신호 주기와 현시 시간의 합이 일치하지 않습니다.");
    }

    private static void CheckOfficialVolumes(List<string[]> movements, Dictionary<int, string[]> approaches, Dictionary<int, string[]> volumes,
        Dictionary<int, Dictionary<int, SignalTurn>> permissions,
        HashSet<int> rightApproaches, HashSet<int> dedicatedRight, HashSet<int> permissiveLeft, HashSet<int> combinedLeft, HashSet<int> uTurnApproaches)
    {
        if (movements.Count == 0) return;
        var counts = new Dictionary<(int Id, string Movement), (int Destination, double Cars, double Heavy)>();
        var seenPhases = new HashSet<(int Id, string Movement, int Phase)>();
        foreach (var row in movements)
        {
            Require(row, 9, "교통류");
            var id = Integer(row[0]);
            if (!approaches.ContainsKey(id)) throw Bad("교통류의 접근로 번호를 찾을 수 없습니다.");
            var cars = Number(row[4]);
            var heavy = Number(row[5]);
            if (!Flag(row[3]))
            {
                if (cars != 0 || heavy != 0) throw Bad("비활성 이동에 교통량이 설정되어 있습니다.");
                continue;
            }
            var supported = row[2] switch
            {
                "L" or "T" => true,
                "R" => rightApproaches.Contains(id) || dedicatedRight.Contains(id),
                "U" => uTurnApproaches.Contains(id),
                _ => false,
            };
            if (!supported)
            {
                if (cars != 0 || heavy != 0) throw Bad("지원하지 않는 이동에 교통량이 있습니다.");
                continue;
            }
            if (row[2] == "R" && row[8].Length > 0 &&
                !row[8].Equals(dedicatedRight.Contains(id) ? "RightTurnSignal" : "RTOR", StringComparison.OrdinalIgnoreCase))
                throw Bad("이동별 우회전 통행 방법과 접근로 설정이 일치하지 않습니다.");
            var phase = Integer(row[6]);
            if (row[2] == "L" && row[7].Length > 0)
            {
                var turns = permissions.GetValueOrDefault(phase)?.GetValueOrDefault(id) ?? SignalTurn.None;
                // KHCS also writes a row labeled for the second window with the same observed demand.
                var matches = combinedLeft.Contains(id) ?
                    row[7].Equals("ProtectedPermissive", StringComparison.OrdinalIgnoreCase) ||
                    row[7].Equals("ProtectedUnprotected", StringComparison.OrdinalIgnoreCase) ||
                    (turns.HasFlag(SignalTurn.Left) && LeftKindMatches(row[7], turns.HasFlag(SignalTurn.Through))) :
                    LeftKindMatches(row[7], permissiveLeft.Contains(id)) ||
                    phase == 0 && permissiveLeft.Contains(id) &&
                    row[7].Equals("Protected", StringComparison.OrdinalIgnoreCase) &&
                    permissions.Values.Any(map => map.GetValueOrDefault(id).HasFlag(SignalTurn.Through));
                if (!matches) throw Bad("이동별 좌회전 통행 방법과 접근로 설정이 일치하지 않습니다.");
            }
            var key = (id, row[2]);
            var destination = Integer(row[1]);
            if (!seenPhases.Add((id, row[2], phase)))
                throw Bad("같은 현시의 교통류가 중복되었습니다.");
            if (!counts.TryAdd(key, (destination, cars, heavy)))
            {
                var original = counts[key];
                if (original.Destination != destination || Math.Abs(original.Cars - cars) > .01 ||
                    Math.Abs(original.Heavy - heavy) > .01)
                    throw Bad("한 방향의 이동이 서로 다른 진출로 또는 교통량으로 나뉘어 있습니다.");
            }
        }

        foreach (var (id, row) in volumes)
        {
            foreach (var (movement, column) in new[] { ("U", 1), ("L", 4), ("T", 7), ("R", 10) })
            {
                // Without a U-turn lane there is no corresponding movement row. Preserve the
                // Volumes entry for correction in the input screen; analysis still requires a lane.
                if (movement == "U" && !uTurnApproaches.Contains(id)) continue;
                var (_, cars, heavy) = counts.GetValueOrDefault((id, movement));
                // The movement table stores trucks, while buses are stored in the Volumes row.
                if (Math.Abs(cars - Number(row[column])) > .01 || Math.Abs(heavy - Number(row[column + 1])) > .01)
                    throw Bad("교통량과 이동별 교통량이 일치하지 않습니다.");
            }
        }
    }

    // KHCS may resave the final clearance interval as kind 0 with red or yellow indicator bits.
    private static bool IsKhcsResavedClearance(string[] phase, double elapsed, double duration)
    {
        var endOfYellow = Number(phase[1]) + Number(phase[2]);
        var allRed = Number(phase[3]);
        return allRed > 0 && elapsed >= endOfYellow - 1e-8 && elapsed + duration <= endOfYellow + allRed + 1e-8;
    }

    private static bool IsKhcsRoundedAllRed(string[] segment, string[] phase, int kind, double duration) =>
        duration == 0 && kind is 0 or 2 && Flag(segment[6]) && segment[5].Length == 0 && Number(phase[3]) == 0;

    private static Dictionary<int, int[]> CheckOfficialSegments(List<string[]> segmentRows, List<string[]> movementRows, List<string[]> phaseRows,
        Dictionary<int, Dictionary<int, SignalTurn>> permissions, Dictionary<int, string[]> approaches,
        HashSet<int> rightApproaches, HashSet<int> dedicatedRight, HashSet<int> permissiveLeft,
        HashSet<int> combinedLeft, HashSet<int> leftGreenUTurns, HashSet<int> dedicatedUTurns,
        Dictionary<int, (double PedestrianGreenStart, double PedestrianGreenDuration)> pedestrianWindows)
    {
        var segments = new Dictionary<(int Phase, int Index), (int Kind, double Time, string Crosswalks)>();
        var redSeconds = new Dictionary<(int Phase, int Id), double>();
        var elapsedByPhase = new double[phaseRows.Count];
        foreach (var row in segmentRows) Require(row, 7, "현시 세부 구간");
        foreach (var row in segmentRows.OrderBy(row => Integer(row[0])).ThenBy(row => Integer(row[1])))
        {
            var phase = Integer(row[0]);
            var kind = Integer(row[2]);
            var time = Number(row[3]);
            if (phase >= phaseRows.Count || kind > 2)
                throw Bad("현시 세부 구간의 번호·시간을 확인하세요.");
            var roundedAllRed = IsKhcsRoundedAllRed(row, phaseRows[phase], kind, time);
            if (time <= 0 && !roundedAllRed)
                throw Bad("현시 세부 구간의 번호·시간을 확인하세요.");
            var resavedClearance = roundedAllRed || kind == 0 && IsKhcsResavedClearance(phaseRows[phase], elapsedByPhase[phase], time);
            if (resavedClearance) kind = 2;
            elapsedByPhase[phase] += time;
            if (!segments.TryAdd((phase, Integer(row[1])), (kind, time, row[5])))
                throw Bad("현시 세부 구간의 번호·시간을 확인하세요.");
            var plan = permissions[Integer(phaseRows[phase][0])];
            if (kind == 0 && Flag(row[6]) && plan.Count != 0) throw Bad("녹색 현시 안에서 전적색이 별도로 운영됩니다.");
            if (kind < 2 && row[4].Length == 0) continue;
            var indications = new Dictionary<int, int>();
            foreach (var pair in row[4].Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = pair.Split(':');
                if (parts.Length != 2 || !approaches.ContainsKey(Integer(parts[0])) ||
                    !indications.TryAdd(Integer(parts[0]), Integer(parts[1])))
                    throw Bad("현시 세부 구간의 접근로 신호 자료를 확인하세요.");
            }
            foreach (var id in approaches.Keys)
            {
                var planTurns = plan.GetValueOrDefault(id);
                var storedIndication = indications.GetValueOrDefault(id, 1);
                if (resavedClearance && !roundedAllRed && storedIndication is 1 or 2) continue;
                // The file has no U-turn indication bit. The dedicated arrow is mapped as a U movement.
                if (planTurns == SignalTurn.UTurn &&
                    (kind == 0 && storedIndication is 1 or 8 || kind == 1 && storedIndication is 1 or 2)) continue;
                if (planTurns == (SignalTurn.UTurn | SignalTurn.Through) && kind == 0 && storedIndication == 12) continue;
                var expected = planTurns & (SignalTurn.Left | SignalTurn.Through);
                if (IsPermissivePhase(id, expected, permissiveLeft, combinedLeft)) expected &= SignalTurn.Through;
                if (kind == 1 && storedIndication == 4 && expected.HasFlag(SignalTurn.Through) &&
                    Number(phaseRows[phase][3]) == 0 && permissions[Integer(phaseRows[(phase + 1) % phaseRows.Count][0])]
                        .GetValueOrDefault(id).HasFlag(SignalTurn.Through))
                    continue;
                var green = expected switch { SignalTurn.Left => 8, SignalTurn.Through => 4, (SignalTurn)3 => 12, _ => 1 };
                var indication = kind == 0 ? green : kind == 1 && expected != 0 ? 2 : 1;
                if (kind == 1 && indication == 2 && storedIndication == 1)
                {
                    var key = (phase, id);
                    redSeconds[key] = redSeconds.GetValueOrDefault(key) + time;
                    continue;
                }
                if (storedIndication != indication)
                    throw Bad("세부 구간마다 허용 이동이 달라 현시 단위로 가져올 수 없습니다.");
            }
        }
        if (segments.Count > 0)
        {
            for (var phase = 0; phase < phaseRows.Count; phase++)
            {
                var rows = segments.Where(entry => entry.Key.Phase == phase).OrderBy(entry => entry.Key.Index).ToArray();
                if (!rows.Select(r => r.Key.Index).SequenceEqual(Enumerable.Range(0, rows.Length)) ||
                    !rows.Select(r => r.Value.Kind).SequenceEqual(rows.Select(r => r.Value.Kind).Order()))
                    throw Bad("현시 세부 구간의 순서를 확인하세요.");
                for (var kind = 0; kind <= 2; kind++)
                    if (Math.Abs(rows.Where(r => r.Value.Kind == kind).Sum(r => r.Value.Time) - Number(phaseRows[phase][kind + 1])) > .02)
                        throw Bad("현시 시간과 세부 구간 시간이 일치하지 않습니다.");
            }
        }

        if (pedestrianWindows.Count > 0)
        {
            var elapsed = 0d;
            var greenIntervals = new List<(double Start, double End)>();
            var windows = pedestrianWindows.Keys.ToDictionary(id => id, _ => new List<(double Start, double End)>());
            foreach (var segment in segments.OrderBy(x => x.Key).Select(x => x.Value))
            {
                if (segment.Kind == 0) greenIntervals.Add((elapsed, elapsed + segment.Time));
                foreach (var field in segment.Crosswalks.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct())
                    if (windows.TryGetValue(Integer(field), out var intervals))
                    {
                        if (intervals.Count > 0 && Math.Abs(intervals[^1].End - elapsed) < .02)
                            intervals[^1] = (intervals[^1].Start, elapsed + segment.Time);
                        else intervals.Add((elapsed, elapsed + segment.Time));
                    }
                elapsed += segment.Time;
            }
            foreach (var (id, timing) in pedestrianWindows)
            {
                var intervals = windows[id];
                if (intervals.Count > 1 && Math.Abs(intervals[0].Start) < .02 && Math.Abs(intervals[^1].End - elapsed) < .02)
                {
                    var merged = (intervals[^1].Start, intervals[0].End + elapsed);
                    intervals.RemoveAt(intervals.Count - 1);
                    intervals[0] = merged;
                }
                // KHCS 1.1 can mark only the vehicle green portions of consecutive
                // pedestrian phases and store their summed green time in Approaches.
                if (intervals.Count > 1 &&
                    Math.Abs(intervals[0].Start - timing.PedestrianGreenStart) < .02 &&
                    Math.Abs(intervals.Sum(interval => interval.End - interval.Start) - timing.PedestrianGreenDuration) < .02 &&
                    intervals.Zip(intervals.Skip(1)).All(pair => greenIntervals.All(green =>
                        Math.Min(pair.Second.Start, green.End) - Math.Max(pair.First.End, green.Start) <= .02)))
                    continue;
                if (intervals.Count > 1) throw Bad("보행녹색 세부 구간과 접근로에 저장된 보행녹색 시간이 일치하지 않습니다.");
                if (intervals.Count == 0) continue;
                var recorded = intervals[0];
                var end = timing.PedestrianGreenStart + timing.PedestrianGreenDuration;
                // KHCS can redraw the tail of a pedestrian window using the entire vehicle clearance interval.
                var differenceStart = Math.Min(recorded.End, end);
                var differenceEnd = Math.Max(recorded.End, end);
                var clearanceTailOnly = differenceEnd <= elapsed + .02 &&
                    greenIntervals.All(green => Math.Min(differenceEnd, green.End) - Math.Max(differenceStart, green.Start) <= .02);
                if (Math.Abs(recorded.Start - timing.PedestrianGreenStart) > .02 ||
                    Math.Abs(recorded.End - end) > .02 && !clearanceTailOnly)
                    throw Bad("보행녹색 세부 구간과 접근로에 저장된 보행녹색 시간이 일치하지 않습니다.");
            }
        }

        var marker = false;
        var mapped = new Dictionary<(int Phase, int Index, int Id), SignalTurn>();
        foreach (var row in movementRows)
        {
            if (row is ["*", "1"]) { marker = true; continue; }
            Require(row, 6, "세부 이동");
            var phase = Integer(row[0]);
            var index = Integer(row[1]);
            var id = Integer(row[2]);
            if (!segments.TryGetValue((phase, index), out var segment) || segment.Kind != 0 || !approaches.ContainsKey(id))
                throw Bad("세부 이동의 현시 또는 접근로 번호를 찾을 수 없습니다.");
            if (row[4] == "R" && rightApproaches.Contains(id) &&
                permissions[Integer(phaseRows[phase][0])].GetValueOrDefault(id).HasFlag(SignalTurn.Through))
                continue;
            if (row[4] == "U" && leftGreenUTurns.Contains(id) &&
                permissions[Integer(phaseRows[phase][0])].GetValueOrDefault(id).HasFlag(SignalTurn.Left))
                continue;
            var movement = row[4] switch
            {
                "L" when LeftKindMatches(row[5], IsPermissivePhase(id,
                    permissions[Integer(phaseRows[phase][0])].GetValueOrDefault(id), permissiveLeft, combinedLeft)) => SignalTurn.Left,
                "T" => SignalTurn.Through,
                "R" when dedicatedRight.Contains(id) => SignalTurn.Right,
                "U" when dedicatedUTurns.Contains(id) => SignalTurn.UTurn,
                _ => throw Bad("세부 구간에 현재 지원하지 않는 이동이 포함되어 있습니다."),
            };
            var key = (phase, index, id);
            mapped[key] = mapped.GetValueOrDefault(key) | movement;
        }
        foreach (var (key, seconds) in redSeconds)
            if (Math.Abs(seconds - Number(phaseRows[key.Phase][2])) > 1e-8)
                throw Bad("한 황색 구간 안에서 적색 등화가 일부만 기록되어 있습니다.");
        var redByPhase = redSeconds.Keys.GroupBy(key => key.Phase)
            .ToDictionary(group => group.Key, group => group.Select(key => key.Id).ToArray());
        if (!marker && mapped.Count == 0) return redByPhase;
        foreach (var (key, segment) in segments)
        {
            if (segment.Kind != 0) continue;
            var expected = permissions[Integer(phaseRows[key.Phase][0])];
            foreach (var id in approaches.Keys)
                if (mapped.GetValueOrDefault((key.Phase, key.Index, id)) != expected.GetValueOrDefault(id))
                    throw Bad("세부 구간의 이동과 현시에 저장된 이동이 일치하지 않습니다.");
        }
        return redByPhase;
    }

    private static Dictionary<int, string[]> IndexRows(List<string[]> rows, int minimum, string name)
    {
        var result = new Dictionary<int, string[]>();
        foreach (var row in rows)
        {
            Require(row, minimum, name);
            var id = Integer(row[0]);
            if (id < 1 || !result.TryAdd(id, row)) throw Bad($"{name} 번호가 누락되었거나 중복되었습니다.");
        }
        return result;
    }

    private static SignalDirection Cardinal(double value) => value switch
    {
        0 => SignalDirection.Southbound, 3 => SignalDirection.Westbound, 6 => SignalDirection.Northbound,
        9 => SignalDirection.Eastbound, _ => throw Bad("사선 접근로의 기하구조는 현재 지원 범위를 벗어납니다."),
    };
    private static SignalTurn Turns(string[] row, int left, int through) =>
        (Flag(row[left]) ? SignalTurn.Left : SignalTurn.None) | (Flag(row[through]) ? SignalTurn.Through : SignalTurn.None);
    private static bool IsPermissivePhase(int id, SignalTurn turns, HashSet<int> permissive, HashSet<int> combined) =>
        permissive.Contains(id) || (combined.Contains(id) && turns.HasFlag(SignalTurn.Through));

    private static bool IsOpposite(SignalDirection direction, SignalDirection other) => direction != other &&
        (direction is SignalDirection.Northbound or SignalDirection.Southbound) == (other is SignalDirection.Northbound or SignalDirection.Southbound);
    private static bool LeftKindMatches(string value, bool permissive) => permissive
        ? value.Equals("Permissive", StringComparison.OrdinalIgnoreCase) || value.Equals("Unprotected", StringComparison.OrdinalIgnoreCase)
        : value.Length == 0 || value.Equals("Protected", StringComparison.OrdinalIgnoreCase) || value.Equals("Protectedonly", StringComparison.OrdinalIgnoreCase);
    private static InvalidDataException Bad(string text) => new($"공식 KHCS 신호교차로 파일 · {text}");
    private static void Require(string[] row, int minimum, string name)
    {
        if (row.Length < minimum) throw Bad($"{name} 필드가 누락되었습니다.");
    }
    private static double Number(string value)
    {
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number)) return number;
        throw Bad($"숫자값을 확인하세요 ({value}).");
    }
    private static int Integer(string value)
    {
        var number = Number(value);
        if (number != Math.Truncate(number) || number is < 0 or > 10000000) throw Bad($"정수값을 확인하세요 ({value}).");
        return (int)number;
    }
    private static double NumberAt(string[] row, int column) => column < row.Length && row[column].Length > 0 ? Number(row[column]) : 0;
    private static int IntegerAt(string[] row, int column, int fallback = 0) =>
        column < row.Length && row[column].Length > 0 ? Integer(row[column]) : fallback;
    private static bool Flag(string value) => value switch { "1" => true, "0" => false, _ => throw Bad($"선택값을 확인하세요 ({value}).") };
    private static bool FlagAt(string[] row, int column) => column < row.Length && Flag(row[column]);
    private static bool AnyNonzero(string[] row, params int[] columns) => columns.Any(column => NumberAt(row, column) != 0);

    private static DateOnly OfficialDate(string value) =>
        DateTime.TryParse(value, CultureInfo.GetCultureInfo("ko-KR"), DateTimeStyles.AllowWhiteSpaces, out var date) &&
            date.Year is >= 1753 and <= 9998 ? DateOnly.FromDateTime(date) : DateOnly.FromDateTime(DateTime.Today);

    private static string[] SplitFields(string line)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        for (var i = 0; i < line.Length; i++)
        {
            var character = line[i];
            if (character == '\\' && i + 1 < line.Length && line[i + 1] is '\\' or '|' or 'n')
            {
                character = line[++i];
                field.Append(character == 'n' ? '\n' : character);
            }
            else if (character == '|')
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else field.Append(character);
        }
        fields.Add(field.ToString());
        return fields.ToArray();
    }
}
