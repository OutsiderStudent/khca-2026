using System.Globalization;
using Khcm.Edition2026;

internal static class SignalPermissiveLeftBetaChecks
{
    public static void Verify(string fixtures)
    {
        VerifyProjects(fixtures, "permissive-left-beta.csv");
        VerifyProjects(fixtures, "combined-left-beta.csv");
        VerifyProjects(fixtures, "combined-multi-beta.csv");
        VerifyProjects(fixtures, "combined-red-beta.csv");
        VerifyProjects(fixtures, "left-three-beta.csv");
        VerifyProjects(fixtures, "combined-shared-beta.csv");
        VerifyProjects(fixtures, "opposing-shared-beta.csv");
        VerifyProjects(fixtures, "left-shared-single-beta.csv");
        VerifyProjects(fixtures, "pure-shared-arrival-beta.csv");
        VerifyProjects(fixtures, "pure-shared-two-markings-beta.csv", "pure-shared-two-markings-lanes-beta.csv");
        VerifyProjects(fixtures, "pure-shared-three-markings-beta.csv", "pure-shared-three-markings-lanes-beta.csv");
        VerifyProjects(fixtures, "pure-mixed-two-shared-beta.csv", "pure-mixed-two-shared-lanes-beta.csv");
        VerifyProjects(fixtures, "pure-mixed-more-layouts-beta.csv", "pure-mixed-more-layouts-lanes-beta.csv");
        VerifyProjects(fixtures, "pure-mixed-lane-order-beta.csv", "pure-mixed-lane-order-lanes-beta.csv");
        VerifyProjects(fixtures, "pure-exclusive-left-right-beta.csv");
        VerifyProjects(fixtures, "pure-shared-left-right-beta.csv", "pure-shared-left-right-lanes-beta.csv");
        VerifyProjects(fixtures, "pure-left-and-right-shared-lanes-beta.csv", "pure-left-and-right-shared-lanes-allocation-beta.csv");
        VerifyProjects(fixtures, "pure-permissive-active-shared-right-beta.csv", "pure-permissive-active-shared-right-lanes-beta.csv");
        VerifyProjects(fixtures, "pure-permissive-shared-right-queue-beta.csv", "pure-permissive-shared-right-queue-lanes-beta.csv");
        VerifyProjects(fixtures, "pure-permissive-shared-right-arrival-beta.csv", "pure-permissive-shared-right-arrival-lanes-beta.csv");
        VerifyProjects(fixtures, "pure-permissive-shared-right-island-beta.csv", "pure-permissive-shared-right-island-lanes-beta.csv",
            verifyRightInput: true);
        VerifyProjects(fixtures, "pure-permissive-shared-right-bay-beta.csv", "pure-permissive-shared-right-bay-lanes-beta.csv",
            verifyRightInput: true);
        VerifyProjects(fixtures, "pure-permissive-shared-right-bay-width-beta.csv", "pure-permissive-shared-right-bay-width-lanes-beta.csv",
            verifyRightInput: true);
        VerifyProjects(fixtures, "pure-permissive-shared-right-bay-queue-arrival-beta.csv",
            "pure-permissive-shared-right-bay-queue-arrival-lanes-beta.csv", verifyRightInput: true);
        VerifyProjects(fixtures, "pure-permissive-shared-right-island-queue-arrival-beta.csv",
            "pure-permissive-shared-right-island-queue-arrival-lanes-beta.csv", verifyRightInput: true);
        VerifySharedPermissiveTiming(fixtures, "pure-shared-arrival");
        VerifySharedPermissiveTiming(fixtures, "pure-shared-two-markings");
        VerifySharedPermissiveTiming(fixtures, "pure-shared-three-markings");
        VerifySharedPermissiveTiming(fixtures, "pure-mixed-two-shared");
        VerifySharedPermissiveTiming(fixtures, "pure-mixed-more-layouts");
        VerifySharedPermissiveTiming(fixtures, "pure-exclusive-left-right", verifyAppliedDelaySeparately: true);
        VerifySharedPermissiveTiming(fixtures, "pure-shared-left-right", verifyAppliedDelaySeparately: true);
        VerifySharedPermissiveTiming(fixtures, "pure-left-and-right-shared-lanes", verifyAppliedDelaySeparately: true);
        VerifySharedPermissiveTiming(fixtures, "pure-permissive-active-shared-right", verifyAppliedDelaySeparately: true);
        VerifySharedPermissiveTiming(fixtures, "pure-permissive-shared-right-queue", verifyAppliedDelaySeparately: true);
        VerifySharedPermissiveTiming(fixtures, "pure-permissive-shared-right-arrival", verifyAppliedDelaySeparately: true);
        VerifySharedPermissiveTiming(fixtures, "pure-permissive-shared-right-island", verifyAppliedDelaySeparately: true);
        VerifySharedPermissiveTiming(fixtures, "pure-permissive-shared-right-bay", verifyAppliedDelaySeparately: true);
        VerifySharedPermissiveTiming(fixtures, "pure-permissive-shared-right-bay-width", verifyAppliedDelaySeparately: true);
        VerifySharedPermissiveTiming(fixtures, "pure-permissive-shared-right-bay-queue-arrival", verifyAppliedDelaySeparately: true);
        VerifySharedPermissiveTiming(fixtures, "pure-permissive-shared-right-island-queue-arrival", verifyAppliedDelaySeparately: true);
        VerifySharedPermissiveTiming(fixtures, "pure-multi-reformed");
        VerifyProjects(fixtures, "pure-multi-beta.csv");
        VerifyProjects(fixtures, "pure-multi-reformed-beta.csv", "pure-multi-reformed-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-two-shared-beta.csv", "combined-two-shared-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-three-shared-beta.csv", "combined-three-shared-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-four-shared-beta.csv", "combined-four-shared-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-many-shared-beta.csv", "combined-many-shared-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-seven-eight-shared-beta.csv", "combined-seven-eight-shared-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-mixed-layout-beta.csv", "combined-mixed-layout-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-mixed-extra-layout-beta.csv", "combined-mixed-extra-layout-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-mixed-zero-demand-beta.csv", "combined-mixed-zero-demand-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-mixed-three-shared-beta.csv", "combined-mixed-three-shared-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-mixed-wide-layout-beta.csv", "combined-mixed-wide-layout-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-two-lane-single-demand-beta.csv", "combined-two-lane-single-demand-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-mixed-single-common-beta.csv", "combined-mixed-single-common-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-two-common-left-only-beta.csv", "combined-two-common-left-only-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-two-common-tail-left-only-beta.csv", "combined-two-common-tail-left-only-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-two-common-through-only-beta.csv", "combined-two-common-through-only-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-two-common-tail-through-only-beta.csv", "combined-two-common-tail-through-only-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-many-single-demand-beta.csv", "combined-many-single-demand-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-many-opposing-single-demand-beta.csv", "combined-many-opposing-single-demand-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-eight-through-over-threshold-beta.csv", "combined-eight-through-over-threshold-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-shared-equilibrium-boundary-beta.csv", "combined-shared-equilibrium-boundary-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-shared-equilibrium-timing-vehicles-beta.csv", "combined-shared-equilibrium-timing-vehicles-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-mixed-equilibrium-beta.csv", "combined-mixed-equilibrium-lanes-beta.csv");
        VerifyProjects(fixtures, "combined-exclusive-equilibrium-beta.csv", "combined-exclusive-equilibrium-lanes-beta.csv");
        VerifySharedFileExchange(fixtures);
        VerifyAppendixDMultipleExclusiveLanes(fixtures);
        VerifyAppendixDLeadingBoundaries(fixtures);
        VerifyAppendixDOpposingSharedLanes(fixtures);
        VerifyAppendixDContinuousBlocks(fixtures);
        VerifyAppendixDWithExclusiveRight(fixtures);

        var blocked = SignalFiles.Read(Path.Combine(fixtures, "permissive-demand-900.khcs"));
        if (SignalAnalysis.Calculate(blocked) is not { Delay: double.PositiveInfinity, Los: "FF" })
            throw new Exception("The manual analysis must identify the blocked permissive left as unserved.");
        var blockedCombined = SignalFiles.Read(Path.Combine(fixtures, "combined-lagging-blocked.khcs"));
        var manualLeft = SignalAnalysis.Calculate(blockedCombined).Approaches.Single(item => item.PermissiveLeft is not null).PermissiveLeft!.Combined!;
        if (manualLeft.Permissive is not { Demand: 0, Capacity: 0 } || manualLeft.Protected.Demand != 140)
            throw new Exception("The manual analysis must route all left demand to the protected window when permissive capacity is zero.");
        var multi = SignalFiles.Read(Path.Combine(fixtures, "combined-multi-sandwich-prot.khcs"));
        try
        {
            _ = SignalAnalysis.Calculate(multi);
            throw new Exception("Appendix D single-pair timing must not be applied to separated permissive greens.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("편람 부록 D", StringComparison.Ordinal)) { }

        var clearance = SignalFiles.Read(Path.Combine(fixtures, "combined-red-lead-two-plain.khcs"));
        static double PermissiveCycle(SignalResult result) => result.Approaches.Single(item => item.PermissiveLeft is not null)
            .PermissiveLeft!.Combined!.Permissive.AnalysisCycle;
        Near(PermissiveCycle(SignalAnalysis.Calculate(clearance)), "29", "combined-red-lead-two-plain", "manual permissive cycle");
        Near(PermissiveCycle(SignalAnalysis.CalculateKhcsBetaComparison(clearance)), "28", "combined-red-lead-two-plain", "beta permissive cycle");

        var throughBoundary = SignalFiles.Read(Path.Combine(fixtures,
            "combined-multi-lane-lag-mixed-l-lt-lt-t-through-tail-edge-12-0-2.khcs"));
        var boundaryResult = SignalAnalysis.CalculateKhcsBetaComparison(throughBoundary);
        Near(boundaryResult.Delay, "31.203109635614886", "mixed-lane threshold", "intersection delay before KHCS rounding");
        Near(boundaryResult.Approaches.Single(a => a.Direction == SignalDirection.Westbound)
            .Groups.Single(group => group.Turns == SignalTurn.Through).Capacity,
            "1719.0260999999998", "mixed-lane threshold", "through capacity before KHCS rounding");
    }

    private static void VerifyAppendixDWithExclusiveRight(string fixtures)
    {
        const SignalDirection west = SignalDirection.Westbound;
        var directory = Directory.CreateTempSubdirectory("khca-combined-exclusive-right-");
        try
        {
            var project = Path.Combine(directory.FullName, "right.khcm26");
            var exchange = Path.ChangeExtension(project, "khcs");
            foreach (var row in File.ReadLines(Path.Combine(fixtures, "combined-exclusive-right-beta.csv")).Skip(1))
            {
                var fields = row.Split(',');
                var name = fields[0];
                var input = SignalFiles.Read(Path.Combine(fixtures, name));
                var withoutRight = input with
                {
                    Approaches = input.Approaches.Select(approach => approach.Direction == west ? approach with
                    {
                        Lanes = approach.Lanes.Take(approach.Lanes.Count - 1).ToArray(), Right = new(), RightTiming = null,
                        ProhibitRightOnRed = false, DedicatedRightSignal = false, KhcsRightSignalGreen = null,
                    } : approach).ToArray(),
                    Stages = input.Stages.Select(stage => stage with
                    {
                        Permissions = stage.Permissions.Select(permission => permission.Direction == west
                            ? permission with { Turns = permission.Turns & ~SignalTurn.Right } : permission)
                            .Where(permission => permission.Turns != SignalTurn.None).ToArray(),
                    }).ToArray(),
                };
                var baseline = SignalAnalysis.Calculate(withoutRight).Approaches.Single(approach => approach.Direction == west);
                SignalFiles.Write(project, input);
                SignalFiles.WriteOfficial(exchange, input);
                foreach (var plan in new[] { input, SignalFiles.Read(project), SignalFiles.Read(exchange) })
                {
                    var entry = plan.Approaches.Single(approach => approach.Direction == west);
                    var actual = SignalAnalysis.Calculate(plan).Approaches.Single(approach => approach.Direction == west);
                    var left = actual.Groups.Single(group => group.Turns == SignalTurn.Left);
                    var right = actual.Groups.Single(group => group.Turns == SignalTurn.Right);
                    Near(left.Capacity, baseline.PermissiveLeft!.Combined!.Capacity.ToString("R", CultureInfo.InvariantCulture),
                        name, "Appendix D left capacity with an independent right lane");
                    Near(left.UniformDelay, baseline.PermissiveLeft.Combined.UniformDelay.ToString("R", CultureInfo.InvariantCulture),
                        name, "Appendix D left uniform delay with an independent right lane");
                    Near(actual.LaneAllocation!.Sum(lane => lane.Left), entry.Left.Equivalent(entry.Phf).ToString("R", CultureInfo.InvariantCulture),
                        name, "left lane demand conservation");
                    Near(actual.LaneAllocation![^1].Right, right.Demand.ToString("R", CultureInfo.InvariantCulture),
                        name, "exclusive right lane demand");
                    Near(entry.Lanes[^1].Queue, name.EndsWith("-6.khcs", StringComparison.Ordinal) ? "6" : "0", name, "saved right queue");
                    var beta = SignalAnalysis.CalculateKhcsBetaComparison(plan);
                    Near(beta.Cycle, fields[1], name, "KHCS cycle");
                    Near(beta.Delay, fields[2], name, "KHCS intersection delay");
                    Near(beta.Approaches.Sum(approach => approach.Demand), fields[4], name, "KHCS adjusted demand");
                    if (beta.Los != fields[3]) throw new Exception($"{name}: KHCS service level differs.");
                }
            }
        }
        finally { directory.Delete(true); }
        Console.WriteLine("제8장 부록 D · 좌회전 전용차로 두 개와 별도 우회전 차로, 파일 왕복 및 베타 8건 대조");
    }

    private static void VerifyAppendixDContinuousBlocks(string fixtures)
    {
        var source = SignalExamples.ManualCombinedLeft(true);
        const SignalDirection west = SignalDirection.Westbound;
        static SignalCombinedLeftResult Combined(SignalResult result) =>
            result.Approaches.Single(approach => approach.Direction == west).PermissiveLeft!.Combined!;

        var directory = Directory.CreateTempSubdirectory("khca-continuous-left-");
        try
        {
            var project = Path.Combine(directory.FullName, "continuous.khcm26");
            var official = Path.Combine(directory.FullName, "continuous.khcs");
            SignalStage[] reversed = [source.Stages[1], source.Stages[0], .. source.Stages.Skip(2)];
            foreach (var stages in new[] { source.Stages.ToArray(), reversed })
            {
                var original = source with { Stages = stages };
                var baseline = SignalAnalysis.Calculate(original);
                var expected = Combined(baseline);
                var consecutive = stages.SelectMany(stage =>
                {
                    var movements = stage.For(west);
                    if (!movements.HasFlag(SignalTurn.Left)) return new[] { stage };
                    var continuingYellow = movements.HasFlag(SignalTurn.Through) ? 2 : 0;
                    return new[] { stage with { Green = 5 - continuingYellow, Yellow = continuingYellow, AllRed = 0 },
                        stage with { Green = stage.Green - 5 } };
                }).ToArray();
                foreach (var wrap in new[] { false, true })
                {
                    var timing = wrap ? consecutive.Skip(1).Append(consecutive[0]).ToArray() : consecutive;
                    var offset = wrap ? consecutive[0].Green + consecutive[0].Yellow : 0;
                    var split = original with
                    {
                        Stages = timing,
                        Approaches = original.Approaches.Select(approach => approach.RightTiming is { } right
                            ? approach with
                            {
                                RightTiming = right with
                                {
                                    PedestrianGreenStart = (right.PedestrianGreenStart - offset + original.Cycle) % original.Cycle,
                                },
                            }
                            : approach).ToArray(),
                    };
                    SignalFiles.Write(project, split);
                    SignalFiles.WriteOfficial(official, split);
                    foreach (var input in new[] { split, SignalFiles.Read(project), SignalFiles.Read(official) })
                    {
                        if (input.Stages.Count != timing.Length)
                            throw new Exception("File exchange must preserve the entered phase subdivisions.");
                        var result = SignalAnalysis.Calculate(input);
                        var combined = Combined(result);
                        if (combined.ProtectedLeads != expected.ProtectedLeads)
                            throw new Exception("Subdividing a continuous green must preserve Appendix D phase order.");
                        foreach (var (actual, value, field) in new[]
                        {
                            (combined.Permissive.AnalysisCycle, expected.Permissive.AnalysisCycle, "permissive analysis cycle"),
                            (combined.Protected.EffectiveGreen, expected.Protected.EffectiveGreen, "protected effective green"),
                            (combined.Permissive.EffectiveGreen, expected.Permissive.EffectiveGreen, "permissive effective green"),
                            (combined.Capacity, expected.Capacity, "left capacity"),
                            (result.Delay!.Value, baseline.Delay!.Value, "intersection delay"),
                        })
                            Near(actual, value.ToString("R", CultureInfo.InvariantCulture), "Appendix D continuous timing", field);
                    }
                }
                var interrupted = consecutive.ToArray();
                interrupted[0] = interrupted[0] with { Green = interrupted[0].Green - 1, AllRed = 1 };
                try
                {
                    _ = SignalAnalysis.Calculate(original with
                    {
                        Stages = interrupted,
                        Approaches = original.Approaches.OrderByDescending(approach => approach.Direction == west).ToArray(),
                    });
                    throw new Exception("Appendix D must distinguish a split entry row from interrupted green.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("편람 부록 D", StringComparison.Ordinal)) { }
            }
        }
        finally { directory.Delete(true); }

        foreach (var (file, manualDelay, betaDelay) in new[]
        {
            ("combined-continuous-leading", "30.398352770593636", "30.50296386564948"),
            ("combined-continuous-leading-yellow", "30.398352770593636", "30.431538317018809"),
            ("combined-continuous-lagging-yellow", "30.952337081023412", "30.478798768464237"),
        })
        {
            var input = SignalFiles.Read(Path.Combine(fixtures, file + ".khcs"));
            var manual = SignalAnalysis.Calculate(input);
            var beta = SignalAnalysis.CalculateKhcsBetaComparison(input);
            Near(manual.Delay, manualDelay, file, "manual delay from one continuous pair");
            Near(beta.Delay, betaDelay, file, "KHCS beta delay after save and reopen");
            if (manual.Los != "C" || beta.Los != "C")
                throw new Exception($"{file}: expected service level C in both standards.");
        }
        Console.WriteLine("제8장 부록 D · 연속 보호·비보호 녹색의 행 분할, 주기 경계 및 베타 재저장 원시 결과 검증");
    }

    private static void VerifyAppendixDMultipleExclusiveLanes(string fixtures)
    {
        var source = SignalFiles.Read(Path.Combine(fixtures, "exclusive-left-equilibrium-lltt-lag-1.khcs"));
        // Independent calculation using Eq. 8-26, Eq. 8D-3 and Tables 8D-2 through 8D-5.
        var cases = new[]
        {
            (Left: 250, Opposing: 200, Queued: true, Permissive: "214.2857142857143", ProtectedCycle: "22",
                FirstLane: "141.36139790590053", Uniform: "17.145988781343604", QueueDelay: "0.8252098372471458", Delay: "19.41435081829267"),
            (Left: 595, Opposing: 200, Queued: true, Permissive: "504.3176054813733", ProtectedCycle: "22.904079167319292",
                FirstLane: "336.4401270160432", Uniform: "21.460445270494887", QueueDelay: "1.4266842431064881", Delay: "26.797715505494725"),
            (Left: 750, Opposing: 200, Queued: false, Permissive: "511.1144582272898", ProtectedCycle: "38.0448735473486",
                FirstLane: "424.08419371770157", Uniform: "24.714482984213802", QueueDelay: "0", Delay: "31.073448560798038"),
            (Left: 1800, Opposing: 200, Queued: false, Permissive: "511.1144582272898", ProtectedCycle: "74.16566841033385",
                FirstLane: "1017.8020649224839", Uniform: "35.085491990675244", QueueDelay: "0", Delay: "350.0810057736931"),
            (Left: 750, Opposing: 1700, Queued: false, Permissive: "0", ProtectedCycle: "100",
                FirstLane: "424.08419371770157", Uniform: "41.65", QueueDelay: "0", Delay: "172.54931758708508"),
            (Left: 0, Opposing: 200, Queued: false, Permissive: "0", ProtectedCycle: "22",
                FirstLane: "0", Uniform: "0", QueueDelay: "0", Delay: "0"),
        };
        foreach (var test in cases)
        {
            var input = source with { Approaches = source.Approaches.Select(approach => approach.Direction switch
            {
                SignalDirection.Westbound => approach with
                {
                    Left = new(test.Left), OpposingLanes = 3, UpstreamSaturation = .4, UnassignedInitialQueue = null,
                    Lanes = test.Queued ? approach.Lanes : approach.Lanes.Select(lane => lane with { Queue = 0 }).ToArray(),
                },
                SignalDirection.Eastbound => approach with { Through = new(test.Opposing), Lanes = approach.Lanes.Take(3).ToArray() },
                _ => approach,
            }).ToArray() };
            var result = SignalAnalysis.Calculate(input).Approaches.Single(approach => approach.Direction == SignalDirection.Westbound);
            var group = result.Groups.Single(item => item.Turns == SignalTurn.Left);
            var combined = result.PermissiveLeft!.Combined!;
            var scenario = $"Appendix D two left lanes, {test.Left}/{test.Opposing} vph";
            if (!group.Lanes.SequenceEqual(new[] { 1, 2 })) throw new Exception($"{scenario}: expected one left lane group.");
            Near(result.LaneAllocation![0].Left, test.FirstLane, scenario, "lane 1 demand");
            Near(combined.Protected.Demand + combined.Permissive.Demand, (test.Left / .91).ToString("R", CultureInfo.InvariantCulture),
                scenario, "conserved left demand");
            Near(combined.Protected.Capacity, "662.8773176247618", scenario, "protected capacity");
            Near(combined.Permissive.Capacity, test.Opposing == 200 ? "511.1144582272898" : "0", scenario, "permissive capacity");
            Near(combined.Permissive.Demand, test.Permissive, scenario, "permissive served demand");
            Near(combined.Protected.AnalysisCycle, test.ProtectedCycle, scenario, "demand-weighted protected cycle");
            Near(group.UniformDelay, test.Uniform, scenario, "weighted uniform delay");
            Near(group.QueueDelay, test.QueueDelay, scenario, "initial-queue delay");
            Near(group.Delay, test.Delay, scenario, "control delay");
        }
    }

    private static void VerifyAppendixDLeadingBoundaries(string fixtures)
    {
        var source = SignalFiles.Read(Path.Combine(fixtures, "exclusive-left-equilibrium-lltt-lag-1.khcs"));
        // Independent solutions of v_LT,2 * 28/100 = c_LTPM,2 and Q_B = (c_LG - v_LT) * 0.25.
        const double firstOverflow = 1619.456965742982;
        const double queueClearsAtPeriodEnd = 183.60783407290296;
        var cases = new[]
        {
            (Left: firstOverflow - .01, Queue: 0d, Served: "498.2913740747636", Cycle: "72", Uniform: "20.47209747182815",
                QueueDelay: "0", Delay: "260.64041806148"),
            (Left: firstOverflow, Queue: 0d, Served: "498.2944509978406", Cycle: "72", Uniform: "20.4721137186556",
                QueueDelay: "0", Delay: "260.6445581908596"),
            (Left: firstOverflow + .01, Queue: 0d, Served: "498.2960342454971", Cycle: "72.00008393170968", Uniform: "20.47218338852279",
                QueueDelay: "0", Delay: "260.6487517462127"),
            (Left: 400d, Queue: queueClearsAtPeriodEnd - .01, Served: "123.0769230769231", Cycle: "72", Uniform: "17.32096071082628",
                QueueDelay: "281.4824678577822", Delay: "311.3771127134883"),
            (Left: 400d, Queue: queueClearsAtPeriodEnd, Served: "123.0769230769231", Cycle: "72", Uniform: "17.32096071082628",
                QueueDelay: "281.5131316327677", Delay: "311.4083697280058"),
            (Left: 400d, Queue: queueClearsAtPeriodEnd + .01, Served: "123.0769230769231", Cycle: "72", Uniform: "17.32096071082628",
                QueueDelay: "281.5437962428105", Delay: "311.4390343380486"),
        };
        foreach (var test in cases)
        {
            var input = source with
            {
                Stages = [source.Stages[1], source.Stages[0], source.Stages[2]],
                Approaches = source.Approaches.Select(approach => approach.Direction switch
                {
                    SignalDirection.Westbound => approach with
                    {
                        Left = new(test.Left), OpposingLanes = 3, UpstreamSaturation = .4, UnassignedInitialQueue = null,
                        Lanes = approach.Lanes.Select((lane, i) => lane with { Queue = i == 0 ? test.Queue : 0 }).ToArray(),
                    },
                    SignalDirection.Eastbound => approach with { Lanes = approach.Lanes.Take(3).ToArray() },
                    _ => approach,
                }).ToArray(),
            };
            var approach = SignalAnalysis.Calculate(input).Approaches.Single(item => item.Direction == SignalDirection.Westbound);
            var combined = approach.PermissiveLeft!.Combined!;
            var group = approach.Groups.Single(item => item.Turns == SignalTurn.Left);
            var scenario = $"Appendix D leading protected, demand {test.Left:R}, queue {test.Queue:R}";
            if (!combined.ProtectedLeads) throw new Exception($"{scenario}: expected the protected stage before permissive.");
            Near(combined.Permissive.AnalysisCycle, "28", scenario, "permissive cycle");
            Near(combined.Permissive.Demand, test.Served, scenario, "permissive served demand");
            Near(combined.Protected.AnalysisCycle, test.Cycle, scenario, "demand-weighted protected cycle");
            Near(group.UniformDelay, test.Uniform, scenario, "weighted uniform delay");
            Near(group.QueueDelay, test.QueueDelay, scenario, "initial-queue delay");
            Near(group.Delay, test.Delay, scenario, "control delay");
        }
    }

    private static void VerifyAppendixDOpposingSharedLanes(string fixtures)
    {
        var source = SignalFiles.Read(Path.Combine(fixtures, "opposing-shared-lagging-green-plus-over.khcs"));
        static SignalPermissiveLeftResult Permissive(SignalInput input) => SignalAnalysis.Calculate(input).Approaches
            .Single(a => a.Direction == SignalDirection.Westbound).PermissiveLeft!;
        SignalInput WithOpposingFlows(double through, double right, bool dedicated, double queue, double? sharedWidth = null) => source with
        {
            Approaches = source.Approaches.Select(approach => approach.Direction == SignalDirection.Eastbound ? approach with
            {
                Through = new(through), Right = new(right), UnassignedInitialQueue = null,
                Lanes = approach.Lanes.Where(lane => dedicated || lane.Turns != SignalTurn.Through)
                    .Select(lane => lane.Turns.HasFlag(SignalTurn.Right) ? lane with { Queue = queue, Width = sharedWidth ?? lane.Width }
                        : lane with { Queue = 0 }).ToArray(),
            } : approach).ToArray(),
        };
        // Through discharge from the table 8-24 lane allocation and the green capacity split, then Eqs. 8D-1 to 8D-3.
        var cases = new[]
        {
            (Through: 200, Right: 0, Dedicated: true, Queue: 9, Count: 2, Clearance: "11.371544558283395", Capacity: "183.5964462877244"),
            (Through: 200, Right: 950, Dedicated: true, Queue: 9, Count: 1, Clearance: "7.33", Capacity: "240.23805416954852"),
            (Through: 200, Right: 80, Dedicated: true, Queue: 0, Count: 2, Clearance: "5.36730655056402", Capacity: "254.13168023928134"),
            (Through: 200, Right: 80, Dedicated: false, Queue: 0, Count: 1, Clearance: "11.776378636561008", Capacity: "185.93254569224973"),
            (Through: 0, Right: 80, Dedicated: false, Queue: 0, Count: 0, Clearance: "0", Capacity: "388.2352941176471"),
        };
        var directory = Directory.CreateTempSubdirectory("khcm-opposing-right-");
        try
        {
            var project = Path.Combine(directory.FullName, "right.khcm26");
            var exchange = Path.Combine(directory.FullName, "right.khcs");
            foreach (var test in cases)
            {
                var input = WithOpposingFlows(test.Through, test.Right, test.Dedicated, test.Queue);
                SignalFiles.Write(project, input);
                SignalFiles.WriteOfficial(exchange, input);
                foreach (var item in new[] { input, SignalFiles.Read(project), SignalFiles.Read(exchange) })
                {
                    var result = Permissive(item);
                    var scenario = $"Appendix D opposing through {test.Through}, right {test.Right}, extra lane {test.Dedicated}";
                    if (result.OpposingLanes != test.Count) throw new Exception($"{scenario}: expected {test.Count} opposing through lanes.");
                    Near(result.CriticalGap, test.Count < 2 ? "4.2" : "4.9", scenario, "critical gap");
                    Near(result.QueueClearance, test.Clearance, scenario, "opposing queue clearance");
                    Near(result.Capacity, test.Capacity, scenario, "permissive capacity");
                }
            }
        }
        finally { directory.Delete(true); }

        var redAllowed = SignalFiles.Read(Path.Combine(fixtures, "opposing-pure-red-plus-straight.khcs"));
        var pure = Permissive(redAllowed);
        Near(pure.QueueClearance, "4.717308596593782", "opposing pure red allowed", "opposing queue clearance");
        Near(pure.Capacity, "261.76757969769386", "opposing pure red allowed", "permissive capacity");

        var pureOver = SignalFiles.Read(Path.Combine(fixtures, "opposing-pure-green-plus-over.khcs"));
        var overManual = Permissive(pureOver);
        var overBeta = SignalAnalysis.CalculateKhcsBetaComparison(pureOver).Approaches
            .Single(approach => approach.Direction == SignalDirection.Westbound).PermissiveLeft!;
        if (overManual.OpposingLanes != 1 || overBeta.OpposingLanes != 2)
            throw new InvalidOperationException("The Appendix D case uses one operating through lane and two marked through lanes.");
        const double opposingDemand = 200, cycle = 100, displayedGreen = 27, effectiveGreen = 26.7;
        var overClearance = opposingDemand * (cycle - effectiveGreen) / (2200 - opposingDemand);
        var gapFlow = opposingDemand * Math.Exp(-opposingDemand * 4.2 / 3600) /
            (1 - Math.Exp(-opposingDemand * 2.5 / 3600));
        Near(overManual.Capacity, (gapFlow * (displayedGreen - overClearance) / cycle).ToString("R", CultureInfo.InvariantCulture),
            "opposing pure overcapacity", "Appendix D one-lane capacity");
        Near(overBeta.Capacity, "276.17988491837332", "opposing pure overcapacity", "KHCS two-marked-lane capacity");

        // The table 8-24 balance gives 120 * (1 - 0.35 * (3 - 2.6)) / 1.2 = 86 at the transition.
        foreach (var (right, count, expectedCapacity) in new[]
        {
            (85.99, 2, "290.2600710850619"), (86d, 1, "297.10930187919877"), (86.01, 1, "297.10930187919877"),
        })
        {
            var result = Permissive(WithOpposingFlows(120, right, dedicated: true, queue: 0, sharedWidth: 2.6));
            var scenario = $"opposing shared-lane balance, right {right:R}";
            if (result.OpposingLanes != count) throw new Exception($"{scenario}: expected {count} opposing through lanes.");
            Near(result.Capacity, expectedCapacity, scenario, "permissive capacity");
        }
        // Eq. 8D-3 tends to 3600/2.5 for positive demand approaching zero. Exact zero applies the stated 1.53 equivalent.
        var nearZero = Permissive(WithOpposingFlows(1e-14, 0, dedicated: true, queue: 0));
        Near(nearZero.Capacity, "388.8", "tiny positive opposing demand", "permissive capacity");
        var zero = Permissive(WithOpposingFlows(0, 0, dedicated: true, queue: 0));
        Near(zero.Capacity, "388.2352941176471", "zero opposing demand", "permissive capacity");

        var mixedQueue = WithOpposingFlows(200, 80, dedicated: true, queue: 9);
        try
        {
            _ = Permissive(mixedQueue);
            throw new Exception("The manual analysis must flag a shared opposing queue whose movement mix is unknown.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("직진·우회전으로 구분", StringComparison.Ordinal)) { }

        SignalInput WithObservedThroughQueue(double throughQueue) => mixedQueue with
        {
            Approaches = mixedQueue.Approaches.Select(approach => approach.Direction == SignalDirection.Eastbound ? approach with
            {
                Lanes = approach.Lanes.Select(lane => lane.Turns.HasFlag(SignalTurn.Right) ? lane with { ThroughQueue = throughQueue } : lane).ToArray(),
            } : approach).ToArray(),
        };
        var tailPlan = WithObservedThroughQueue(3.25);
        var tailOpposing = tailPlan with
        {
            Approaches = tailPlan.Approaches.Select(approach => approach.Direction == SignalDirection.Eastbound ? approach with
            {
                Lanes = [.. approach.Lanes, new(SignalTurn.Right)],
            } : approach).ToArray(),
        };
        var tailResult = Permissive(tailOpposing);
        if (tailResult.OpposingLanes != 2)
            throw new Exception("The exclusive right lane lets the shared lane serve through demand at full saturation.");
        var tailClearance = (200 * 73.3 + 3600 * 3.25) / (2200 + 2200 * (1 - .35 * .08) - 200);
        Near(tailResult.QueueClearance, tailClearance.ToString("R", CultureInfo.InvariantCulture),
            "opposing shared lane with an exclusive right-turn lane", "queue clearance");

        var observedDirectory = Directory.CreateTempSubdirectory("khcm-observed-through-queue-");
        try
        {
            var project = Path.Combine(observedDirectory.FullName, "observed.khcm26");
            var official = Path.Combine(observedDirectory.FullName, "observed.khcs");
            foreach (var (observed, clearance, capacity) in new[]
            {
                (0d, "5.36730655056402", "254.13168023928134"),
                (3.25, "9.650900455175142", "203.8098412604209"),
                (9d, "17.22956659410251", "114.77889537474454"),
            })
            {
                var entered = WithObservedThroughQueue(observed);
                SignalFiles.Write(project, entered);
                var restored = SignalFiles.Read(project);
                var lane = restored.Approaches.Single(a => a.Direction == SignalDirection.Eastbound).Lanes[^1];
                if (lane.Queue != 9 || lane.ThroughQueue != observed) throw new Exception("Observed queue and total must survive project exchange.");
                var result = Permissive(restored);
                Near(result.QueueClearance, clearance, "observed through queue", "opposing queue clearance");
                Near(result.Capacity, capacity, "observed through queue", "permissive capacity");
                try
                {
                    SignalFiles.WriteOfficial(official, restored);
                    throw new Exception("KHCS export must preserve a queue observation or explicitly reject it.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("별도로 보존", StringComparison.Ordinal)) { }
            }
            if (File.Exists(official)) throw new Exception("The rejected export must not create a partial file.");

            var original = WithObservedThroughQueue(3.25);
            SignalFiles.Write(project, original);
            SignalFiles.WriteOfficial(official, mixedQueue);
            var exchange = SignalFiles.Read(official);
            var exportedLane = exchange.Approaches.Single(a => a.Direction == SignalDirection.Eastbound).Lanes[^1];
            var savedLane = SignalFiles.Read(project).Approaches.Single(a => a.Direction == SignalDirection.Eastbound).Lanes[^1];
            if (exportedLane is not { Queue: 9, ThroughQueue: null } || savedLane is not { Queue: 9, ThroughQueue: 3.25 })
                throw new Exception("The KHCS copy must retain the lane total and the primary project must retain the observation.");
            var beforeExport = SignalAnalysis.CalculateKhcsBetaComparison(original);
            var afterExport = SignalAnalysis.CalculateKhcsBetaComparison(exchange);
            Near(afterExport.Delay, beforeExport.Delay!.Value.ToString("R", CultureInfo.InvariantCulture),
                "observed through queue KHCS copy", "intersection delay");
            Near(afterExport.Approaches.Single(a => a.PermissiveLeft is not null).PermissiveLeft!.Capacity,
                beforeExport.Approaches.Single(a => a.PermissiveLeft is not null).PermissiveLeft!.Capacity.ToString("R", CultureInfo.InvariantCulture),
                "observed through queue KHCS copy", "permissive capacity");
            Console.WriteLine("제8장 직진 초기대기 관측 · 자체 저장과 KHCS 사본의 차로 합계·베타 결과 검증");
        }
        finally { observedDirectory.Delete(true); }

        foreach (var invalid in new[] { -.01, 9.01 })
        {
            try
            {
                _ = Permissive(WithObservedThroughQueue(invalid));
                throw new Exception("The observed through queue must be part of the recorded lane total.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("초기대기 합계 사이", StringComparison.Ordinal)) { }
        }
    }

    private static void VerifySharedFileExchange(string fixtures)
    {
        var directory = Directory.CreateTempSubdirectory("khcm-shared-left-");
        try
        {
            var exchange = Path.Combine(directory.FullName, "shared.khcs");
            var project = Path.Combine(directory.FullName, "shared.khcm26");
            var mixedFiles = Directory.EnumerateFiles(fixtures, "shared-left-*.khcs")
                .Where(file => !Path.GetFileName(file).Contains("-single", StringComparison.Ordinal));
            var fourLaneFiles = new[] { "combined-multi-lane-lag-four-over-574.khcs", "combined-multi-lane-lag-four-over-650.khcs" }
                .Select(name => Path.Combine(fixtures, name));
            var singleDemand = Directory.EnumerateFiles(fixtures, "combined-multi-lane-lag-many-*-single-*.khcs");
            foreach (var file in mixedFiles.Concat(fourLaneFiles).Concat(singleDemand))
            {
                var input = SignalFiles.Read(file);
                SignalFiles.WriteOfficial(exchange, input);
                SignalFiles.Write(project, input);
                var before = input.Approaches.Single(item => item.PermissiveLeft || item.CombinedLeft);
                foreach (var restored in new[] { SignalFiles.Read(exchange), SignalFiles.Read(project) })
                {
                    var after = restored.Approaches.Single(item => item.Direction == before.Direction);
                    if (before.PermissiveLeft != after.PermissiveLeft || before.CombinedLeft != after.CombinedLeft ||
                        before.UnassignedInitialQueue != after.UnassignedInitialQueue || !before.Lanes.SequenceEqual(after.Lanes) ||
                        before.Left != after.Left || before.Through != after.Through ||
                        !input.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed, stage.For(before.Direction)))
                            .SequenceEqual(restored.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed, stage.For(before.Direction)))))
                        throw new Exception($"{Path.GetFileName(file)} shared left-turn input changed after save and reopen.");
                }
            }
        }
        finally { directory.Delete(recursive: true); }
    }

    private static void VerifySharedPermissiveTiming(string fixtures, string scenario, bool verifyAppliedDelaySeparately = false)
    {
        var timing = Path.Combine(Path.GetDirectoryName(fixtures)!, "SignalTiming");
        var movements = File.ReadLines(Path.Combine(timing, scenario + "-timing-movements.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => (row[0], row[1]));
        var appliedResults = verifyAppliedDelaySeparately
            ? File.ReadLines(Path.Combine(timing, scenario + "-applied.csv")).Skip(1)
                .Select(line => line.Split(',')).ToDictionary(row => (row[0], row[1]))
            : null;
        var scratch = Directory.CreateTempSubdirectory("khcm-permissive-timing-");
        try
        {
            foreach (var row in File.ReadLines(Path.Combine(timing, scenario + "-fixed.csv")).Skip(1).Select(line => line.Split(',')))
            {
                var input = SignalFiles.Read(Path.Combine(fixtures, row[0]));
                var result = SignalAnalysis.CompareKhcsFixedTiming(input, bool.Parse(row[1]));
                var label = row[0] + " fixed " + row[1];
                if (result.Allocation.Feasible != bool.Parse(row[2]) ||
                    !result.Allocation.Greens.SequenceEqual(row[3].Split(';').Select(int.Parse)))
                    throw new Exception(label + " greens differ from the beta.");
                var phases = row[4].Split(';').Select(item => item.Split(':')).ToArray();
                if (phases.Length != result.PhaseInputs.Count) throw new Exception(label + " phase count differs from the beta.");
                foreach (var (phase, expected) in result.PhaseInputs.Zip(phases))
                {
                    Near(phase.CriticalFlowRatio, expected[0], label, "phase volume ratio");
                    Near(phase.MinimumGreen, expected[1], label, "minimum green");
                }
                Near(result.Original.Delay, row[5], label, "original delay");
                Near(result.Candidate!.Delay, row[6], label, "candidate delay");
                CheckCandidate(result, movements[(row[0], row[1])], label);
            }
            foreach (var group in movements.Where(group => group.Key.Item2 is "default" or "minimum" or "bounded" or "capped"))
            {
                var (project, mode) = group.Key;
                var input = SignalFiles.Read(Path.Combine(fixtures, project));
                var result = SignalAnalysis.CompareKhcsAutomaticTiming(input, mode == "minimum",
                    mode == "bounded" ? 75 : mode == "capped" ? 25 : null, mode == "bounded" ? 5 : 10);
                CheckCandidate(result.Selected!.Timing, group, project + " automatic " + mode);
            }
        }
        finally { scratch.Delete(recursive: true); }

        void CheckCandidate(SignalKhcsFixedTimingComparison timingResult, IEnumerable<string[]> expected, string label)
        {
            var candidate = timingResult.Candidate!;
            var path = Path.Combine(scratch.FullName, "candidate.khcs");
            SignalFiles.WriteOfficial(path, timingResult.CandidateInput!);
            var reopened = SignalAnalysis.CalculateKhcsBetaComparison(SignalFiles.Read(path));
            if (appliedResults is not null)
            {
                var key = expected.First();
                var applied = appliedResults[(key[0], key[1])];
                Near(reopened.Delay, applied[2], label, "reopened delay");
                if (reopened.Los != applied[3]) throw new Exception(label + " reopened LOS differs from the beta.");
            }
            else
                Near(reopened.Delay, candidate.Delay!.Value.ToString("R", CultureInfo.InvariantCulture), label, "reopened delay");
            foreach (var result in verifyAppliedDelaySeparately ? new[] { reopened } : new[] { candidate, reopened })
                foreach (var row in expected)
                {
                    var direction = SignalFiveLegGeometry.DirectionAt((int.Parse(row[2]) - 1) * 3);
                    var approach = result.Approaches.Single(item => item.Direction == direction);
                    var values = MovementMetrics(approach, row[3]);
                    Near(values[0], row[4], label, row[3] + " demand");
                    Near(values[1], row[5], label, row[3] + " capacity");
                    Near(values[2], row[6], label, row[3] + " delay");
                }
        }
    }

    private static void VerifyProjects(string fixtures, string reference, string? laneReference = null, bool verifyRightInput = false)
    {
        var records = File.ReadLines(Path.Combine(fixtures, reference)).Skip(1)
            .Select(line => line.Split(',')).GroupBy(fields => fields[0]).ToArray();
        var laneRecords = laneReference is null ? null : File.ReadLines(Path.Combine(fixtures, laneReference)).Skip(1)
            .Select(line => line.Split(',')).ToLookup(fields => fields[0]);
        var directory = Directory.CreateTempSubdirectory("khcm-permissive-");
        try
        {
            foreach (var rows in records)
            {
                var source = SignalFiles.Read(Path.Combine(fixtures, rows.Key));
                var project = Path.Combine(directory.FullName, "signal.khcm26");
                var exchange = Path.Combine(directory.FullName, "signal.khcs");
                SignalFiles.Write(project, source);
                SignalFiles.WriteOfficial(exchange, source);
                if (reference == "left-shared-single-beta.csv" && rows.Key.EndsWith("-both-zero.khcs", StringComparison.Ordinal))
                {
                    var lane = File.ReadLines(exchange).SkipWhile(line => line != "[Lanes]").Skip(1)
                        .TakeWhile(line => !line.StartsWith('[')).Single(line => line.StartsWith("2|1|", StringComparison.Ordinal));
                    if (lane.Split('|')[9] != "0")
                        throw new Exception($"{rows.Key} the no-arrival shared lane queue must be saved as an approach total.");
                }
                foreach (var input in new[] { source, SignalFiles.Read(project), SignalFiles.Read(exchange) })
                {
                    if (!input.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed))
                        .SequenceEqual(source.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed))))
                        throw new Exception($"{rows.Key} phase timing changed after save and reopen.");
                    foreach (var approach in source.Approaches)
                    {
                        var restored = input.Approaches.Single(item => item.Direction == approach.Direction);
                        if (verifyRightInput && (restored.Right != approach.Right || restored.RightTiming != approach.RightTiming))
                            throw new Exception($"{rows.Key} {approach.Direction} right-turn demand or geometry changed.");
                        if (restored.PermissiveLeft != approach.PermissiveLeft || restored.CombinedLeft != approach.CombinedLeft ||
                            restored.GreenArrival != approach.GreenArrival ||
                            restored.UnassignedInitialQueue != approach.UnassignedInitialQueue ||
                            restored.DedicatedRightSignal != approach.DedicatedRightSignal ||
                            restored.ProhibitRightOnRed != approach.ProhibitRightOnRed ||
                            (approach.PermissiveLeft || approach.CombinedLeft) && restored.OpposingLanes != approach.OpposingLanes ||
                            !restored.Lanes.SequenceEqual(approach.Lanes) ||
                            !input.Stages.Select(stage => stage.For(approach.Direction))
                                .SequenceEqual(source.Stages.Select(stage => stage.For(approach.Direction))))
                            throw new Exception($"{rows.Key} {approach.Direction} permissive project fields changed.");
                    }

                    var result = SignalAnalysis.CalculateKhcsBetaComparison(input);
                    var first = rows.First();
                    Near(result.Cycle, first[1], rows.Key, "cycle");
                    Near(result.Delay, first[2], rows.Key, "intersection delay");
                    if (result.Los != first[3]) throw new Exception($"{rows.Key} intersection LOS differs from KHCS beta.");
                    Near(result.Approaches.Sum(approach => approach.Demand), first[4], rows.Key, "intersection demand");
                    foreach (var row in rows)
                    {
                        var direction = row[5] switch
                        {
                            "1" => SignalDirection.Southbound,
                            "2" => SignalDirection.Westbound,
                            "3" => SignalDirection.Northbound,
                            "4" => SignalDirection.Eastbound,
                            _ => throw new Exception($"Unknown KHCS approach {row[5]}"),
                        };
                        var approach = result.Approaches.Single(item => item.Direction == direction);
                        var actual = MovementMetrics(approach, row[6]);
                        for (var field = 0; field < actual.Length; field++)
                            Near(actual[field], row[field + 7], rows.Key, $"{direction} {row[6]} metric {field + 1}");
                    }
                    if (laneRecords is not null)
                    {
                        var allocation = result.Approaches.Single(approach => approach.PermissiveLeft is not null).LaneAllocation!;
                        foreach (var lane in laneRecords[rows.Key])
                        {
                            var number = int.Parse(lane[1], CultureInfo.InvariantCulture);
                            var flow = allocation.Single(item => item.Lane == number);
                            Near(flow.Left, lane[2], rows.Key, $"lane {number} left flow");
                            Near(flow.Through, lane[3], rows.Key, $"lane {number} through flow");
                            if (lane.Length > 4) Near(flow.Right, lane[4], rows.Key, $"lane {number} right flow");
                        }
                    }
                }
            }
        }
        finally { directory.Delete(recursive: true); }
        Console.WriteLine($"KHCS {reference}: {records.Length} intersections, {records.Sum(rows => rows.Count())} movement rows and both project round trips passed.");
    }

    private static double?[] MovementMetrics(SignalApproachResult approach, string code)
    {
        if (approach.PermissiveLeft?.Combined is { } combined && code is "LTOG" or "LTPM")
        {
            var movement = code == "LTOG" ? combined.Protected : combined.Permissive;
            return [movement.Demand, movement.Capacity, movement.ControlDelay, movement.EffectiveGreen,
                movement.UniformDelay, movement.IncrementalDelay, movement.QueueDelay];
        }

        if (code is "RTOG" or "RTOR" or "THOG")
        {
            var rightGroup = approach.Groups.SingleOrDefault(group => group.RightTurn is { Dedicated: false });
            if (rightGroup?.RightTurn is { } timing)
            {
                var right = timing.Movements.Where(movement => movement.Turn == SignalTurn.Right).ToArray();
                if (code == "RTOG")
                {
                    var green = right[^1];
                    return RightDelayMetrics(green.Demand, green.KhcsDisplayedCapacity ?? green.Capacity, green.AccessDelay,
                        timing.KhcsGreenDelay);
                }
                if (code == "RTOR")
                {
                    var red = right[..^1];
                    var demand = red.Sum(movement => movement.Demand);
                    var delay = demand > 0 ? red.Sum(movement => movement.Demand * movement.AccessDelay!.Value) / demand : red[0].AccessDelay;
                    return RightDelayMetrics(demand, red.Sum(movement => movement.KhcsDisplayedCapacity ?? movement.Capacity), delay,
                        timing.KhcsRedDelay);
                }
                if (rightGroup.Turns.HasFlag(SignalTurn.Through))
                {
                    var demand = rightGroup.Demand - right.Sum(movement => movement.Demand);
                    var rightDelay = right.Sum(movement => movement.Demand * movement.AccessDelay!.Value);
                    return [demand, rightGroup.Capacity - right.Sum(movement => movement.Capacity),
                        (rightGroup.Delay * rightGroup.Demand - rightDelay) / demand];
                }
            }
        }

        var turn = code switch
        {
            "LTOG" or "LTPM" => SignalTurn.Left,
            "THOG" => SignalTurn.Through,
            "RTOG" => SignalTurn.Right,
            _ => throw new Exception($"Unknown KHCS movement {code}"),
        };
        var group = approach.Groups.Single(item => item.Turns == turn);
        return [group.Demand, group.Capacity, group.Delay, group.Green, group.UniformDelay, group.IncrementalDelay, group.QueueDelay];
    }

    private static double?[] RightDelayMetrics(double demand, double capacity, double? delay, SignalRightDelayComponents? components)
        => components is null ? [demand, capacity, delay] :
            [demand, capacity, delay, components.EffectiveGreen, components.UniformDelay, components.IncrementalDelay, components.QueueDelay];

    private static void Near(double? actual, string reference, string project, string metric)
    {
        var expected = double.Parse(reference, CultureInfo.InvariantCulture);
        if (actual is not double value || !(Math.Abs(value - expected) <= 1e-9))
            throw new Exception($"{project} {metric}: expected {expected:R}, received {actual:R}.");
    }
}
