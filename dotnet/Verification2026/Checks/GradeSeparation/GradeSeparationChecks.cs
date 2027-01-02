using System.Text.Json.Nodes;
using Khcm.Edition2026;
using static Khcm.Edition2026.GradeDirection;

internal static class GradeSeparationChecks
{
    private static int count;

    internal static void Run(bool report)
    {
        count = 0;
        Capacities();
        Areas();
        Roads();
        Limits();
        var folder = Directory.CreateTempSubdirectory("khca-grade-");
        try { Files(folder.FullName); }
        finally { folder.Delete(recursive: true); }
        if (report) Console.WriteLine($"GradeSeparation: {count} checks (A-D areas, capacity factors, main roads, signal import, .khca26 and .igr3)");
    }

    private static GradeApproach Leg(GradeDirection direction, double left, double through, double right, double heavy, int lanes = 2) =>
        new() { Direction = direction, Left = left, Through = through, Right = right, HeavyPercent = heavy, Lanes = lanes };
    private static GradeInput Input(params GradeApproach[] approaches) => GradeAnalysis.RecommendRoads(new() { Approaches = approaches });
    private static GradeInput FourLeg() => Input(Leg(SB, 300, 1850, 260, 12), Leg(WB, 260, 1400, 220, 15),
        Leg(NB, 320, 1950, 290, 12), Leg(EB, 240, 1320, 210, 15));

    private static void Capacities()
    {
        var result = GradeAnalysis.Calculate(FourLeg());
        foreach (var (direction, entry) in new[] { (SB, 2865.8), (WB, 2796.5), (NB, 2862.7), (EB, 2796.3) })
            Near(result.Capacities.Single(row => row.Direction == direction).Entry, entry, .15, $"{direction} P");
        True(result.Capacities.All(row => row.Segment == 3600 && Math.Abs(row.WithTurnLanes - 3980) < 1e-9), "C와 P′");
        True(result.Area == 'C' && result.Worst.Name == "NB–WB" && result.Volume == 8620, "4지 영역과 가장 불리한 교차 방향");
        True(result.Pairs.Select(pair => pair.Name).SequenceEqual(["SB–WB", "SB–EB", "NB–WB", "NB–EB"]), "교차 방향 순서");
        True(result.ReportText == "4지 교차 형태로 교차 방향별 검토 결과, 모든 방향 “C”에 해당함에 따라 직진 부가차로 설치 또는 입체교차 처리가 필요한 것으로 검토되었음", "4지 문구");

        // 차로폭 2.8m, 경사 5%, 곡선반경 12m(1.11), 적색신호 우회전(2.0)을 손으로 곱한 값과 비교한다.
        var input = Input(Leg(SB, 100, 800, 100, 10), Leg(WB, 0, 500, 0, 0), Leg(NB, 0, 500, 0, 0), Leg(EB, 0, 500, 0, 0));
        input = input with { Settings = input.Settings with { Common = new()
            { LaneWidth = 2.8, Grade = 5, LeftCondition = GradeLeftCondition.Radius, LeftRadius = 12, RightTurn = GradeRightTurn.Red } } };
        Near(GradeAnalysis.Calculate(input).Capacities[0].Entry, 3600 * .93 * .94 / 1.111 / 1.08 * .9, 1e-6, "도로조건 보정");
        True(new GradeConditions { LeftAngle = 120 }.LeftEquivalent == 1 && new GradeConditions().LeftEquivalent == 1.08 &&
            new GradeConditions { OpposingLanes = 3 }.LeftEquivalent == 1.05 && new GradeConditions { OpposingLanes = 1 }.LeftEquivalent == 1.11, "표 8-14");
        Near(new GradeConditions { RightTurn = GradeRightTurn.Mixed, RedRightPercent = 25 }.RightEquivalent, 1.4, 1e-12, "녹색·적색신호 우회전");
        var separate = input with { Settings = input.Settings with { SeparateConditions = true } };
        Near(GradeAnalysis.Calculate(separate).Capacities[1].Entry, 3240, 1e-9, "접근로별 설정");
        var direct = input with { Settings = new() { DirectFactors = true },
            Approaches = input.Approaches.Select(row => row with { DirectRoadFactor = .9, DirectHeavyFactor = .8 }).ToArray() };
        Near(GradeAnalysis.Calculate(direct).Capacities[0].Entry, 3600 * .9 * .8 * .9, 1e-9, "보정계수 직접 입력");
        var settings = FourLeg() with { Settings = new() { LaneCapacity = 1700, RightLaneCapacity = 500, Cycle = 120, EffectiveGreen = 40, LeftPerCycle = 3, UsePercent = 80 } };
        Near(GradeAnalysis.Calculate(settings).Capacities[0].WithTurnLanes, (3400 + 500) * .8 + 270, 1e-9, "P′ 입력값");
    }

    private static void Areas()
    {
        // 계수가 모두 1인 2차로: C 3,600, P 3,240, P′ 3,980
        char Area(double first, double second) => GradeAnalysis.Calculate(Input(Leg(SB, 0, first, 0, 0), Leg(WB, 0, second, 0, 0),
            Leg(NB, 0, 0, 0, 0), Leg(EB, 0, 0, 0, 0))).Pairs.Single(pair => pair.Name == "SB–WB").Area;
        True(Area(1620, 1620) == 'A' && Area(1621, 1620) == 'B' && Area(1990, 1990) == 'B' && Area(1991, 1990) == 'C', "A·B·C 경계");
        True(Area(3600, 0) == 'B' && Area(3601, 0) == 'D' && Area(3600, 3600) == 'C' && Area(10, 3601) == 'D', "D 경계");

        var mixed = GradeAnalysis.Calculate(Input(Leg(SB, 0, 2400, 0, 0), Leg(WB, 0, 1900, 0, 0), Leg(NB, 0, 2400, 0, 0), Leg(EB, 0, 1200, 0, 0)));
        True(mixed.ReportText.Contains("SB–WB, NB–WB 교차 영역은 “C”, SB–EB, NB–EB 교차 영역은 “B”에 해당함에 따라 직진 부가차로", StringComparison.Ordinal), "영역이 다른 문구");
        var three = GradeAnalysis.Calculate(Input(Leg(SB, 0, 1560, 310, 10), Leg(NB, 450, 1500, 0, 10), Leg(EB, 380, 0, 500, 10)));
        True(three is { Area: 'A', Legs: 3, Excluded.Count: 0 } && three.Pairs.Select(pair => pair.Name).SequenceEqual(["SB–EB", "NB–EB"]), "3지 비교");
        Near(three.Capacities.Single(row => row.Direction == EB).Entry, 2612.7, .15, "3지 부도로 P");
        var five = GradeAnalysis.Calculate(Input(Leg(SB, 140, 770, 126, 12), Leg(WB, 112, 560, 98, 15), Leg(NB, 154, 805, 133, 12),
            Leg(EB, 105, 532, 91, 15), Leg(SEB, 84, 182, 70, 10, 1)));
        True(five is { Area: 'A', Volume: 3962, Pairs.Count: 4 } && five.Excluded.SequenceEqual([SEB]) &&
            five.ReportText.EndsWith("검토되었음. 부도로인 SEB 방향은 비교에서 제외하였음", StringComparison.Ordinal), "5지 부도로 제외");
    }

    private static void Roads()
    {
        string Recommended(params GradeApproach[] rows) => string.Concat(Input(rows).Approaches.Select(row => (int)row.Road));
        True(Recommended(Leg(SB, 0, 1, 0, 0), Leg(WB, 0, 9, 0, 0), Leg(NB, 0, 1, 0, 0), Leg(EB, 0, 9, 0, 0)) == "1212", "4지 추천");
        True(Recommended(Leg(SB, 0, 1, 0, 0), Leg(NB, 0, 1, 0, 0), Leg(EB, 0, 9, 0, 0)) == "110", "3지 추천");
        True(Recommended(Leg(SB, 0, 1, 0, 0), Leg(WB, 0, 5, 0, 0), Leg(NWB, 0, 9, 0, 0), Leg(NB, 0, 1, 0, 0), Leg(EB, 0, 5, 0, 0), Leg(SEB, 0, 9, 0, 0)) == "012012", "6지 추천");
        True(Recommended(Leg(SB, 0, 1, 0, 0), Leg(NWB, 0, 1, 0, 0), Leg(NEB, 0, 1, 0, 0)) == "000", "Y형 3지는 사용자가 선택");
        Fails(() => GradeAnalysis.Calculate(Input(Leg(SB, 0, 1, 0, 0), Leg(NWB, 0, 1, 0, 0), Leg(NEB, 0, 1, 0, 0))), "주도로 1");
        var chosen = Input(Leg(SB, 0, 900, 0, 0), Leg(NWB, 0, 700, 0, 0), Leg(NEB, 0, 300, 0, 0));
        chosen = chosen with { RoadsChosen = true, Approaches = chosen.Approaches.Select(row => row with { Road = row.Direction == NEB ? GradeRoad.Minor : GradeRoad.Major2 }).ToArray() };
        True(GradeAnalysis.Calculate(chosen).Pairs.Count == 2, "3지는 주도로 한쪽만 지정");
    }

    private static void Limits()
    {
        var input = FourLeg();
        Fails(() => GradeAnalysis.Calculate(GradeInput.New()), "교통량을 입력");
        Fails(() => GradeAnalysis.Calculate(input with { Approaches = input.Approaches.Take(2).ToArray() }), "3지부터");
        Fails(() => GradeAnalysis.Calculate(input with { Approaches = [.. input.Approaches, input.Approaches[0]] }), "서로 다른");
        Fails(() => GradeAnalysis.Calculate(input with { Settings = new() { EffectiveGreen = 80 } }), "신호주기보다");
        Fails(() => GradeAnalysis.Calculate(input with { Settings = new() { Common = new() { LaneWidth = 1.9 } } }), "차로폭");
        Fails(() => GradeAnalysis.Calculate(input with { Approaches = [input.Approaches[0] with { Lanes = 13 }, .. input.Approaches.Skip(1)] }), "편도 차로수");
    }

    private static void Files(string folder)
    {
        var path = Path.Combine(folder, "check.khca26");
        var input = FourLeg() with { RoadsChosen = true, CommonHeavy = true, CommonHeavyPercent = 12.5,
            Settings = new() { SeparateConditions = true, LaneCapacity = 1750, Common = new() { Grade = 2 } },
            Source = new() { FileName = "a.khca26", Path = "a.khca26", Volume = 8620, Delay = 280.9, Los = "FF", LanesConfirmed = true } };
        GradeFiles.Write(path, input);
        var reopened = GradeFiles.Read(path);
        True(reopened.Approaches.SequenceEqual(input.Approaches) && reopened with { Approaches = input.Approaches } == input, ".khca26 왕복");
        True(GradeFiles.IsGrade(path) && !SignalFiles.IsSignal(path) && !File.ReadAllText(path).Contains("\"total\"", StringComparison.Ordinal), "파일 구분");

        var signal = SignalExamples.ManualIntersection();
        var signalPath = Path.Combine(folder, "signal.khca26");
        SignalFiles.Write(signalPath, signal);
        var imported = GradeFiles.ReadSignal(signalPath);
        var analysis = SignalAnalysis.Calculate(signal);
        True(imported.Source is { } source && source.FileName == "signal.khca26" && source.Los == analysis.Los &&
            source.Delay == analysis.Delay && source.Volume == analysis.Volume, "신호교차로 분석 결과 한 줄");
        foreach (var leg in signal.Approaches)
        {
            var row = imported.Approaches.Single(row => (int)row.Direction == leg.Direction switch
                { SignalDirection.Southbound => 0, SignalDirection.Westbound => 2, SignalDirection.Northbound => 4, _ => 6 });
            True(row.Left == leg.Left.Total + leg.UTurn.Total && row.Through == leg.Through.Total && row.Right == leg.Right.Total &&
                row.Lanes == Math.Max(1, leg.Lanes.Count(lane => lane.Turns.HasFlag(SignalTurn.Through))) && row.LaneLayout.Length > 0, $"{leg.Direction} 신호교차로 입력");
        }
        var edited = imported with { RoadsChosen = true, Approaches = imported.Approaches.Select(row => row with { Road = GradeRoad.Minor }).ToArray() };
        True(GradeFiles.ReadSignal(signalPath, edited).Approaches.All(row => row.Road == GradeRoad.Minor), "다시 불러올 때 고른 주도로 유지");
        Fails(() => GradeFiles.ReadSignal(path), "신호교차로 분석 파일");

        Legacy(folder);
    }

    private static void Legacy(string folder)
    {
        JsonObject Project(int schema, string settingsName, JsonObject settings) => new()
        {
            ["schema"] = schema, ["active_codes"] = new JsonArray("SB", "WB", "NB", "EB"), ["same_heavy"] = false, ["global_heavy"] = 20,
            ["approaches"] = new JsonArray([.. FourLeg().Approaches.Select(row => (JsonNode)new JsonObject
            {
                ["code"] = row.Direction.ToString(), ["lanes"] = row.Lanes, ["left"] = row.Left, ["through"] = row.Through,
                ["right"] = row.Right, ["heavy_percent"] = row.HeavyPercent, ["direct_turn_factor"] = .9, ["direct_heavy_factor"] = .8,
            })]),
            [settingsName] = settings,
        };
        GradeInput Open(JsonObject project)
        {
            var path = Path.Combine(folder, "old.igr3");
            File.WriteAllText(path, project.ToJsonString());
            True(GradeFiles.IsGrade(path), ".igr3 구분");
            return GradeFiles.Read(path);
        }
        double Entry(GradeInput input) => GradeAnalysis.Calculate(input).Capacities[0].Entry;
        var expected = Entry(FourLeg());
        JsonObject Common() => new() { ["mode"] = "auto", ["left_equivalent"] = 1.08, ["right_equivalent"] = 1.2, ["heavy_equivalent"] = 1.8,
            ["lane_width_m"] = 3, ["grade_percent"] = 0, ["right_turn_mode"] = "green", ["detail_scope"] = "common", ["utilization"] = .9 };

        var current = Open(Project(4, "calculation_settings", Common()));
        True(!current.Settings.DirectFactors && current.Settings.UsePercent == 90, "schema 4 공통 설정");
        Near(Entry(current), expected, 1e-9, "schema 4 P");
        var old = Open(Project(1, "assumptions", new() { ["left_equivalent"] = 2, ["right_equivalent"] = 1.5, ["effective_green_seconds"] = 40, ["utilization_factor"] = .85 }));
        True(!old.Settings.DirectFactors && old.Settings is { EffectiveGreen: 40, UsePercent: 85 }, "schema 1 설정");
        Near(Entry(old), expected / .9 * .85, 1e-9, "schema 1은 2026 편람으로 다시 계산");
        var custom = Common();
        custom["left_equivalent"] = 1.3;
        custom["heavy_equivalent"] = 2;
        var row = FourLeg().Approaches[0];
        Near(Entry(Open(Project(3, "calculation_settings", custom))),
            3240 * row.Total / (row.Through + 1.3 * row.Left + 1.2 * row.Right) / 1.12, 1e-6, "표에 없는 환산계수 보존");
        var direct = Common();
        direct["mode"] = "direct";
        Near(Entry(Open(Project(4, "calculation_settings", direct))), 3240 * .72, 1e-9, "보정계수 직접 입력 파일");
        var approach = Common();
        approach["detail_scope"] = "approach";
        approach["approach_conditions"] = new JsonObject { ["SB"] = new JsonObject { ["lane_width_m"] = 2.8, ["left_geometry"] = "radius", ["radius_m"] = 12, ["right_turn_mode"] = "mixed", ["red_right_percent"] = 25 } };
        var separate = Open(Project(4, "calculation_settings", approach));
        True(separate.Settings.SeparateConditions && separate.Approaches[0].Conditions is { LaneWidth: 2.8, LeftEquivalent: 1.11, RightTurn: GradeRightTurn.Mixed } &&
            separate.Approaches[1].Conditions == new GradeConditions(), "접근로별 도로조건");
        Fails(() => Open(Project(5, "calculation_settings", Common())), "지원하지 않는 버전");
        File.WriteAllText(Path.Combine(folder, "bad.igr3"), "{");
        Fails(() => GradeFiles.Read(Path.Combine(folder, "bad.igr3")), "읽을 수 없습니다");
    }

    private static void True(bool condition, string name)
    {
        count++;
        if (!condition) throw new InvalidOperationException($"입체화검토: {name}");
    }
    private static void Near(double actual, double expected, double tolerance, string name) =>
        True(Math.Abs(actual - expected) <= tolerance, $"{name} {actual} / {expected}");
    private static void Fails(Action action, string message)
    {
        try { action(); }
        catch (Exception error) when (error is ArgumentException or InvalidDataException)
        {
            True(error.Message.Contains(message, StringComparison.Ordinal), $"오류 문구 {error.Message}");
            return;
        }
        True(false, $"오류가 나야 함: {message}");
    }
}
