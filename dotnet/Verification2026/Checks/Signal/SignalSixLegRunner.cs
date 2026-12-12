using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalSixLegChecks(string fiveLegFolder, SignalInput fiveLegDraft, SignalInput six, string[] args)
    {
        var sixGeometry = six.FiveLegGeometry!;
        Check(sixGeometry.Legs.Count == 6 && sixGeometry.Phases.All(phase => phase is { LeftBranch: true, RightBranch: true }) &&
            sixGeometry.Movements.Count == 30 && !sixGeometry.HasRecordedBranchDemand(), "6지 갈래와 양쪽 직진 분기");
        var newSix = SignalFiveLegGeometry.NewSingleApproachPlan(6);
        Check(newSix is { Cycle: 198, Approaches.Count: 6 }, "6지 새 분석 기본 현시와 주기");
        var sixEdited = six with
        {
            Approaches = six.Approaches.Select((approach, index) => index == 1 ? approach with
            {
                Through = new(210, 19), Phf = .92, Grade = 2,
                Lanes = approach.Lanes.Select((lane, laneIndex) => laneIndex == 1 ? lane with { Width = 2.9 } : lane).ToArray(),
            } : approach).ToArray(),
        };
        var sixSave = Directory.CreateTempSubdirectory("khcm26-six-leg-");
        try
        {
            var sixTimed = SignalFiles.Read(Path.Combine(fiveLegFolder, "six-timed.khcs"));
            Check(sixTimed.Stages[0] is { ThroughLeftWindow: { Start: 0, Green: 15 }, ThroughRightWindow: { Start: 15, Green: 15 } } &&
                sixTimed.Stages.Skip(1).All(stage => stage.ThroughLeftWindow is null && stage.ThroughRightWindow is null),
                "6지 KHCS 분기 신호의 서로 다른 녹색 시작과 종료");
            var sixTimedResult = SignalAnalysis.Calculate(sixTimed);
            Near(sixTimedResult.Delay, 70.07039816743071, 1e-9, "6지 분기 시간 입력의 베타 평균지체");
            CheckFiveLegMovements(sixTimedResult, Path.Combine(fiveLegFolder, "six.csv"), "6지 분기 시간 입력 베타 결과");

            var modified = sixTimed with
            {
                Stages = [sixTimed.Stages[0] with { ThroughLeftWindow = new(5.5, 13), ThroughRightWindow = new(16.5, 12) },
                    .. sixTimed.Stages.Skip(1)],
            };
            var timedProject = Path.Combine(sixSave.FullName, "six-timed.khcm26");
            var timedExchange = Path.Combine(sixSave.FullName, "six-timed-export.khcs");
            SignalFiles.Write(timedProject, modified);
            SignalFiles.WriteOfficial(timedExchange, SignalFiles.Read(timedProject));
            var timedExchangeCopy = SignalFiles.Read(timedExchange);
            Check(timedExchangeCopy.Stages[0] is { ThroughLeftWindow: { Start: 5.5, Green: 13 }, ThroughRightWindow: { Start: 16.5, Green: 12 } } &&
                timedExchangeCopy.Approaches.Zip(modified.Approaches).All(pair => pair.First.RightTiming == pair.Second.RightTiming),
                "6지 분기 신호 편집 후 자체 및 KHCS 교환, 횡단보도 시간 유지");
            CheckFiveLegMovements(SignalAnalysis.Calculate(timedExchangeCopy), Path.Combine(fiveLegFolder, "six.csv"), "6지 분기 시간 편집 베타 결과");
            if (args.Length == 1)
                File.Copy(timedExchange, Path.Combine(args[0], "signal-six-timed-export.khcs"), overwrite: true);

            var repeated = SignalFiles.Read(Path.Combine(fiveLegFolder, "six-repeat.khcs"));
            Check(repeated.Stages[0].ThroughLeftWindow == new SignalBranchWindow(0, 5.5) &&
                repeated.Stages[0].AdditionalThroughLeftWindows?.SequenceEqual([new(15, 3.5)]) == true,
                "6지 본 현시에서 분리된 같은 분기 녹색 읽기");
            SignalFiles.Write(timedProject, repeated);
            SignalFiles.WriteOfficial(timedExchange, SignalFiles.Read(timedProject));
            var repeatedCopy = SignalFiles.Read(timedExchange);
            Check(repeatedCopy.Stages[0].ThroughLeftWindow == repeated.Stages[0].ThroughLeftWindow &&
                repeatedCopy.Stages[0].AdditionalThroughLeftWindows?.SequenceEqual([new(15, 3.5)]) == true &&
                repeatedCopy.Stages[0].ThroughRightWindow == new SignalBranchWindow(16.5, 12), "6지 본 현시 여러 녹색의 교환 왕복");
            CheckFiveLegMovements(SignalAnalysis.Calculate(repeatedCopy), Path.Combine(fiveLegFolder, "six.csv"), "6지 반복 분기 통합 베타 결과");
            if (args.Length == 1)
                File.Copy(timedExchange, Path.Combine(args[0], "signal-six-repeat-export.khcs"), overwrite: true);

            var recordedBranches = SignalFiles.Read(Path.Combine(fiveLegFolder, "six-od-unmarked.khcs"));
            Check(recordedBranches.FiveLegGeometry!.HasRecordedBranchDemand() &&
                recordedBranches.Approaches.All(approach => approach.BranchDemand is null), "6지 기종점 기록과 분석 교통량 구분");
            SignalFiles.Write(timedProject, recordedBranches);
            SignalFiles.WriteOfficial(timedExchange, SignalFiles.Read(timedProject));
            var recordedCopy = SignalFiles.Read(timedExchange);
            Check(recordedCopy.FiveLegGeometry!.Movements.Where(move => move.From == 1 && move.Kind is "TL" or "TR")
                .SequenceEqual([new(1, 3, "TL", true, 87, 13), new(1, 5, "TR", true, 46, 4)]), "6지 KHCS 기종점 교통량 왕복");
            Check(recordedCopy.Approaches[0].Through == new SignalVolume(90, 5), "6지 KHCS 접근로 직진 입력 유지");
            CheckFiveLegMovements(SignalAnalysis.Calculate(recordedCopy), Path.Combine(fiveLegFolder, "six.csv"), "6지 기종점 기록이 있는 베타 재열기 결과");
            if (args.Length == 1)
                File.Copy(timedExchange, Path.Combine(args[0], "signal-six-od-export.khcs"), overwrite: true);

            foreach (var (sample, input, delay, demand) in new[]
            {
                ("six", six, 70.07039816743071, 1166.4),
                ("six-edited", sixEdited, 76.610824911313614, 1326.5217391304348),
            })
            {
                var project = Path.Combine(sixSave.FullName, sample + ".khcm26");
                SignalFiles.Write(project, input);
                var ownCopy = SignalFiles.Read(project);
                Check(ownCopy.FiveLegGeometry!.Movements.SequenceEqual(sixGeometry.Movements), "6지 기종점 자체 프로젝트 왕복");
                var exchange = Path.Combine(sixSave.FullName, sample + ".khcs");
                SignalFiles.WriteOfficial(exchange, ownCopy);
                var officialCopy = SignalFiles.Read(exchange);
                Check(officialCopy.FiveLegGeometry!.Legs.SequenceEqual(sixGeometry.Legs) &&
                    officialCopy.FiveLegGeometry.Phases.SequenceEqual(sixGeometry.Phases) &&
                    officialCopy.FiveLegGeometry.Movements.Count == 30, "6지 KHCS 갈래와 분기 입출력");
                foreach (var (original, reopened) in input.Approaches.Zip(officialCopy.Approaches))
                    Check(original == reopened with { Lanes = original.Lanes } && original.Lanes.SequenceEqual(reopened.Lanes),
                        "6지 KHCS 차로폭·경사·PHF·교통량");
                var result = SignalAnalysis.Calculate(officialCopy);
                Check(result is { Cycle: 198, Los: "E" }, "6지 베타 신호주기와 서비스수준");
                Near(result.Delay, delay, 1e-9, "6지 베타 평균지체");
                Near(result.Approaches.Sum(approach => approach.Demand), demand, 1e-9, "6지 베타 보정교통량 합계");
                var count = CheckFiveLegMovements(result, Path.Combine(fiveLegFolder, sample + ".csv"), sample);
                Console.WriteLine($"제8장 6지 {sample} · 이동류 {count}건 · {result.Delay:F8}초/대 · LOS {result.Los}");
            }
            var entryCases = Path.Combine(fiveLegFolder, "EntryFlags");
            foreach (var (file, baseline, legCount, closedClock, cycle, delay, demand, los) in new[]
            {
                ("five-no-entry", "embedded.csv", 5, 3, 140d, 46.10017029958167, 2244d, "C"),
                ("six-no-entry", "six.csv", 6, 2, 198d, 70.4403260035339, 990d, "E"),
            })
            {
                var noEntry = SignalFiles.Read(Path.Combine(entryCases, file + ".khcs"));
                var entryProjectPath = Path.Combine(sixSave.FullName, file + ".khcm26");
                var entryExchangePath = Path.Combine(sixSave.FullName, file + ".khcs");
                SignalFiles.Write(entryProjectPath, noEntry);
                var entrySaved = SignalFiles.Read(entryProjectPath);
                SignalFiles.WriteOfficial(entryExchangePath, entrySaved);
                var noEntryRows = File.ReadLines(Path.Combine(fiveLegFolder, baseline)).Skip(1)
                    .Where(row => !row.StartsWith("2,", StringComparison.Ordinal)).Select(row => row.Split(',')).ToArray();
                foreach (var project in new[] { noEntry, entrySaved, SignalFiles.Read(entryExchangePath),
                    SignalFiles.Read(Path.Combine(entryCases, file + "-beta-resaved.khcs")) })
                {
                    Check(!project.FiveLegGeometry!.Legs.Single(leg => leg.Id == 2).HasEntry &&
                        project.FiveLegGeometry.Phases[1].From == 2 && project.Stages[1].Green == noEntry.Stages[1].Green,
                        file + " 진입이 닫힌 갈래의 기하와 현시 유지");
                    var result = SignalAnalysis.CalculateKhcsBetaComparison(project);
                    Check(result.Approaches.Count == legCount - 1 && result.Approaches.All(approach =>
                        approach.Direction != SignalFiveLegGeometry.DirectionAt(closedClock)) &&
                        result.Cycle == cycle && result.Los == los, file + " 진입 금지와 주기·서비스수준");
                    Near(result.Approaches.Sum(approach => approach.Demand), demand, 1e-9, file + " 교차로 보정교통량");
                    Near(result.Delay, delay, 1e-9, file + " 베타 교차로 지체");
                    CheckFiveLegMovementRows(result, noEntryRows, file + " 베타 이동류");
                    Near(SignalAnalysis.Calculate(project).Delay, result.Delay!.Value, 1e-9, file + " 편람 교차로 지체");
                }
            }
            foreach (var (file, baseline, entryAllowed, cycle, delay, demand, approachCount, los) in new[]
            {
                ("six-no-exit", "six.csv", true, 198d, 70.07039816743071, 1166.4, 6, "E"),
                ("six-closed", "six.csv", false, 198d, 70.4403260035339, 990d, 5, "E"),
                ("five-closed", "embedded.csv", false, 140d, 46.10017029958167, 2244d, 4, "C"),
            })
            {
                var closedExitInput = SignalFiles.Read(Path.Combine(entryCases, file + ".khcs"));
                var project = Path.Combine(sixSave.FullName, file + ".khcm26");
                var exchange = Path.Combine(sixSave.FullName, file + ".khcs");
                SignalFiles.Write(project, closedExitInput);
                var saved = SignalFiles.Read(project);
                SignalFiles.WriteOfficial(exchange, saved);
                var reopened = SignalFiles.Read(exchange);
                var rows = File.ReadLines(Path.Combine(fiveLegFolder, baseline)).Skip(1)
                    .Where(row => entryAllowed || !row.StartsWith("2,", StringComparison.Ordinal)).Select(row => row.Split(',')).ToArray();
                foreach (var input in new[] { closedExitInput, saved, reopened })
                {
                    Check(input.FiveLegGeometry!.Legs.Single(leg => leg.Id == 2) is { HasExit: false } leg && leg.HasEntry == entryAllowed,
                        file + " 진입·진출 허용 두 속성의 왕복");
                    Check(input.Approaches.Select(approach => (approach.Left, approach.Through, approach.Right)).SequenceEqual(
                        closedExitInput.Approaches.Select(approach => (approach.Left, approach.Through, approach.Right))),
                        file + " 원본 집계 교통량 보존");
                    var beta = SignalAnalysis.CalculateKhcsBetaComparison(input);
                    Check(beta.Approaches.Count == approachCount && beta.Cycle == cycle && beta.Los == los, file + " 베타 주기와 서비스수준");
                    Near(beta.Approaches.Sum(approach => approach.Demand), demand, 1e-9, file + " 베타 보정교통량");
                    Near(beta.Delay, delay, 1e-9, file + " 베타 평균접근지체");
                    CheckFiveLegMovementRows(beta, rows, file + " 베타 이동류");
                    try
                    {
                        SignalAnalysis.Calculate(input);
                        throw new InvalidOperationException("진출 금지 조건의 편람 배분을 검증 없이 계산했습니다.");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("진출이 금지되어", StringComparison.Ordinal)) { }
                }
            }
            foreach (var (file, demand, delay, los, odDemand, odDelay, cycle) in new[]
            {
                ("six-no-exit", 954d, 69.699811008965483, "D", 954d, 69.699811008965483, 198d),
                ("six-closed", 777.6, 70.08671556527834, "E", 777.6, 70.08671556527834, 198d),
                ("five-closed", 1673d, 46.670886654249095, "C", 1972d, 49.843686768858056, 140d),
            })
            {
                var timingReference = File.ReadLines(Path.Combine(entryCases, "od-optimization.csv")).Skip(1)
                    .Select(line => line.Split(',')).Single(fields => fields[0] == file);
                var reopened = SignalFiles.Read(Path.Combine(entryCases, file + "-beta-resaved.khcs"));
                var native = Path.Combine(sixSave.FullName, file + "-resaved.khcm26");
                var official = Path.Combine(sixSave.FullName, file + "-resaved.khcs");
                SignalFiles.Write(native, reopened);
                var copied = SignalFiles.Read(native);
                SignalFiles.WriteOfficial(official, copied);
                foreach (var project in new[] { reopened, copied, SignalFiles.Read(official) })
                {
                    Check(!project.FiveLegGeometry!.Legs.Single(leg => leg.Id == 2).HasExit &&
                        project.FiveLegGeometry.Legs.Single(leg => leg.Id == 1).KhcsFilteredExitTurns.HasFlag(SignalTurn.Left),
                        file + " 베타에서 제거된 좌회전과 진출 금지 설정 보존");
                    var compared = SignalAnalysis.CalculateKhcsBetaComparison(project);
                    CheckFiveLegMovements(compared, Path.Combine(entryCases, file + "-beta-resaved.csv"), file + " 베타 재저장 이동류");
                    Near(compared.Approaches.Sum(approach => approach.Demand), demand, 1e-9, file + " 베타 재저장 교통량");
                    Near(compared.Delay, delay, 1e-9, file + " 베타 재저장 지체");
                    Check(compared.Los == los, file + " 베타 재저장 서비스수준");
                    CheckRecordedClosure(project);
                }
                CheckRecordedClosure(SignalFiles.Read(Path.Combine(entryCases, file + ".khcs")));

                void CheckRecordedClosure(SignalInput project)
                {
                    var recorded = SignalAnalysis.CalculateKhcsRecordedBranchComparison(project);
                    CheckFiveLegMovements(recorded, Path.Combine(entryCases, file + "-od.csv"), file + " 폐쇄 진출로 기종점 반영 이동류");
                    Near(recorded.Approaches.Sum(approach => approach.Demand), odDemand, 1e-9, file + " 기종점 반영 교통량");
                    Near(recorded.Delay, odDelay, 1e-9, file + " 기종점 반영 지체");
                    Near(recorded.Cycle, cycle, 1e-9, file + " 기종점 반영 주기");
                    Check(recorded.Los == los, file + " 기종점 반영 서비스수준");
                    foreach (var minimumFirst in new[] { false, true })
                    {
                        var timing = SignalAnalysis.CompareKhcsFixedTiming(project, minimumFirst, useRecordedBranches: true);
                        var expectedGreens = timingReference[minimumFirst ? 4 : 3].Split(';').Select(int.Parse);
                        Check(timing.AnalysisError is null && timing.Allocation.Feasible == minimumFirst &&
                            timing.Allocation.Greens.SequenceEqual(expectedGreens), file + " 기종점 반영 고정 주기 녹색 배분 " + timing.AnalysisError);
                        Near(timing.Original.Delay, odDelay, 1e-9, file + " 기종점 반영 기존 현시 지체");
                        foreach (var (phase, ratio) in timing.PhaseInputs.Zip(timingReference[1].Split(';').Select(Parse)))
                            Near(phase.CriticalFlowRatio, ratio, 1e-9, file + " 기종점 반영 현시별 교통량비");
                        foreach (var (phase, minimum) in timing.PhaseInputs.Zip(timingReference[2].Split(';').Select(Parse)))
                            Near(phase.MinimumGreen, minimum, 1e-9, file + " 기종점 반영 현시별 최소 녹색");
                        if (!minimumFirst)
                        {
                            Check(timing.Candidate is null, file + " 최소 녹색 미달 후보 제외");
                            continue;
                        }
                        var applied = timing.CandidateInput!;
                        Check(applied.FiveLegGeometry!.Legs.SequenceEqual(project.FiveLegGeometry!.Legs) &&
                            applied.FiveLegGeometry.Movements.SequenceEqual(project.FiveLegGeometry.Movements), file + " 현시 적용 후 진출 설정과 기종점 보존");
                        CheckOptimized(timing.Candidate!);
                        foreach (var extension in new[] { "khcm26", "khcs" })
                        {
                            var appliedPath = Path.Combine(sixSave.FullName, $"{file}-applied.{extension}");
                            if (extension == "khcs") SignalFiles.WriteOfficial(appliedPath, applied);
                            else SignalFiles.Write(appliedPath, applied);
                            var exchanged = SignalFiles.Read(appliedPath);
                            Check(!exchanged.FiveLegGeometry!.Legs.Single(leg => leg.Id == 2).HasExit &&
                                exchanged.FiveLegGeometry.Movements.ToHashSet().SetEquals(applied.FiveLegGeometry.Movements),
                                file + " 현시 적용 파일의 진출 설정과 기종점 보존");
                            CheckOptimized(SignalAnalysis.CalculateKhcsRecordedBranchComparison(exchanged));
                        }
                    }

                    void CheckOptimized(SignalResult optimized)
                    {
                        Near(optimized.Delay, Parse(timingReference[5]), 1e-9, file + " 기종점 반영 최적화 교차로 지체");
                        Near(optimized.Cycle, cycle, 1e-9, file + " 최적화 주기 유지");
                        Check(optimized.Los == timingReference[6], file + " 최적화 서비스수준");
                        CheckFiveLegMovements(optimized, Path.Combine(entryCases, file + "-od-optimized.csv"), file + " 기종점 반영 최적화 이동류");
                    }

                    static double Parse(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                }
                var manual = SignalAnalysis.Calculate(reopened);
                Check(manual.ImportedMovementResults!.All(row => !(row.ApproachId == 1 && row.Code == "LTOG") &&
                    !(row.ApproachId == 3 && row.Code is "RTOG" or "RTOR")), file + " 편람 분석에서 진출이 닫힌 좌·우회전 제외");
                Near(manual.Approaches.Sum(approach => approach.Demand), demand, 1e-9, file + " 편람 분석의 허용 이동 보정교통량");
                var geometry = reopened.FiveLegGeometry!;
                var throughLeg = geometry.Legs.Single(leg => leg.Id == 5);
                var approachFive = manual.Approaches.Single(approach => approach.Direction == throughLeg.Direction);
                Check(approachFive.Groups.All(group => !group.Turns.HasFlag(SignalTurn.Through)),
                    file + " 진출이 닫힌 직진은 수요와 차로 용량을 함께 제외");
                if (file == "six-no-exit")
                {
                    var firstPermittedThrough = manual.Approaches[0].Groups.Single(group => group.Turns == SignalTurn.Through);
                    Near(firstPermittedThrough.Capacity, 330, 1e-9, "허용 직진 용량");
                    var factor = 1 - .91 * Math.Pow(120.8 / (330 + 275 + 851.6666666666666), 2.68);
                    var uniform = 99 * Math.Pow(1 - .15, 2) / (1 - .3 * .15);
                    Near(firstPermittedThrough.Delay, uniform + 225 * (-.7 + Math.Sqrt(.49 + 4 * factor * .3 / (330 * .25))),
                        1e-9, "진출이 닫힌 좌회전의 용량을 제외한 직진 지체 수계산");
                    var approachThree = reopened.Approaches[2];
                    var restrictedSharedLane = reopened with
                    {
                        Approaches = [.. reopened.Approaches.Take(2), approachThree with
                        {
                            Lanes = [.. approachThree.Lanes.Take(2), approachThree.Lanes[2] with { Turns = SignalTurn.Through | SignalTurn.Right }],
                        }, .. reopened.Approaches.Skip(3)],
                    };
                    var restrictedSharedResult = SignalAnalysis.Calculate(restrictedSharedLane).Approaches[2];
                    var permittedThrough = restrictedSharedResult.Groups.Single(group => group.Turns == SignalTurn.Through);
                    Check(permittedThrough.Lanes.SequenceEqual(new[] { 2, 3 }) &&
                        restrictedSharedResult.Groups.All(group => !group.Turns.HasFlag(SignalTurn.Right)),
                        "진출이 닫힌 우회전과 직진 공용차로의 허용 직진 차로 공급");
                    Near(permittedThrough.Capacity, 660, 1e-9, "차로 2개의 직진 용량");
                }
                var withOpenExit = reopened with
                {
                    FiveLegGeometry = reopened.FiveLegGeometry! with
                    {
                        Legs = reopened.FiveLegGeometry!.Legs.Select(leg => leg.Id == 2 ? leg with { HasExit = true } : leg).ToArray(),
                    },
                };
                SignalFiles.WriteOfficial(official, withOpenExit);
                var restored = SignalAnalysis.CalculateKhcsBetaComparison(SignalFiles.Read(official));
                Check(restored.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == "LTOG")
                    is { Demand: 0, Capacity: > 0 }, file + " 진출 재개 시 허용 이동 복구 및 재저장 교통량 유지");
            }
            Console.WriteLine("제8장 진출 금지 조건의 베타 재저장 · 현시 표와 세부 구간 및 이동류 원시 결과 검증");
            Console.WriteLine("제8장 진출이 닫힌 5·6지 갈래 · 입력 저장·교환과 베타 원본 열기의 이동류 검증");
            Console.WriteLine("제8장 진입이 닫힌 5·6지 갈래 · 자체·KHCS 교환과 베타 재저장 원시 결과 검증");
            var branched = six with
            {
                Approaches = [six.Approaches[0] with
                {
                    BranchDemand = new(new(50, 5), new(75)),
                    Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through, 2.9),
                        new(SignalTurn.Through), new(SignalTurn.Right)],
                }, .. six.Approaches.Skip(1)],
                FiveLegGeometry = sixGeometry with { Branches = [new(1, 3, true, false), new(1, 4, false, true)] },
            };
            var branchProject = Path.Combine(sixSave.FullName, "six-dedicated-through.khcm26");
            SignalFiles.Write(branchProject, branched);
            var branchCopy = SignalFiles.Read(branchProject);
            Check(branchCopy.Approaches[0].BranchDemand == branched.Approaches[0].BranchDemand &&
                branchCopy.FiveLegGeometry!.Branches.SequenceEqual(branched.FiveLegGeometry.Branches) &&
                branchCopy.FiveLegGeometry.Movements.SequenceEqual(sixGeometry.Movements), "6지 분기 수요·전용차로·원본 기종점의 저장과 재열기");
            var branchResult = SignalAnalysis.Calculate(branchCopy);
            var branchRows = branchResult.ImportedMovementResults!.Where(row => row.ApproachId == 1).ToDictionary(row => row.Code);
            Near(branchRows["THOG"].Demand, 99, 1e-9, "6지 주 직진 보정수요");
            Near(branchRows["THLOG"].Demand, 59, 1e-9, "6지 직진(좌) 보정수요");
            Near(branchRows["THROG"].Demand, 75, 1e-9, "6지 직진(우) 보정수요");
            Near(branchRows["THOG"].Capacity, 330, 1e-9, "6지 주 직진 용량");
            Near(branchRows["THLOG"].Capacity, 318.45, 1e-9, "6지 직진(좌) 차로폭 보정 용량");
            Near(branchRows["THROG"].Capacity, 330, 1e-9, "6지 직진(우) 용량");
            var branchedApproach = branchResult.Approaches[0];
            Near(branchedApproach.Demand, 298.4, 1e-9, "6지 분기 포함 접근로 보정수요");
            Near(branchedApproach.Delay, branchRows.Values.Sum(row => row.Demand * row.Delay) / branchedApproach.Demand, 1e-9, "6지 이동류 지체 가중 집계");
            Check(branchResult.Volume == SignalAnalysis.Calculate(six).Volume + 130, "6지 분기 교통량 중복 또는 누락 방지");
            var leftBranch = branchedApproach.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
            Near(leftBranch.Green, 29.7, 1e-9, "6지 분기 직진 유효녹색");
            Near(leftBranch.UniformDelay, .5 * 198 * Math.Pow(1 - .15, 2) / (1 - 59 / 318.45 * .15),
                1e-9, "6지 직진(좌) 균일지체");
            Check(leftBranch.Lanes.SequenceEqual(new[] { 3 }), "6지 직진(좌) 전용차로");
            var overloadedBranch = SignalAnalysis.Calculate(branched with
            {
                Approaches = [branched.Approaches[0] with { BranchDemand = new(new(400), new(75)) }, .. branched.Approaches.Skip(1)],
            }).Approaches[0];
            Check(overloadedBranch.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left) is
                { Saturation: > 1, IncrementalDelay: > 50 }, "6지 직진(좌) 과포화는 해당 전용차로군에 반영");
            Near(overloadedBranch.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Capacity,
                branchRows["THROG"].Capacity, 1e-9, "6지 직진(좌) 과포화 시 직진(우)의 전용차로 용량 유지");
            void CheckDirectBranchExchange(string sample, SignalInput project)
            {
                var exportPath = Path.Combine(sixSave.FullName, sample + ".khcs");
                SignalFiles.WriteOfficial(exportPath, project);
                var reopened = SignalFiles.Read(exportPath);
                var expected = project.Approaches[0].BranchDemand!;
                Check(reopened.Approaches[0].Through == project.Approaches[0].Through &&
                    reopened.Approaches[0].BranchDemand is null, sample + " 베타 열기 집계 교통량");
                var recorded = reopened.FiveLegGeometry!.Movements.Where(move => move.From == 1).ToDictionary(move => move.Kind);
                Check(recorded["TL"] is { Active: true } left && left.Cars == expected.Left.Cars && left.Heavy == expected.Left.Heavy &&
                    recorded["TR"] is { Active: true } right && right.Cars == expected.Right.Cars && right.Heavy == expected.Right.Heavy,
                    sample + " 직접 입력한 분기별 승용차·중차량 기종점 보존");
                Check(reopened.Stages[0].ThroughLeftWindow == project.Stages[0].ThroughLeftWindow &&
                    reopened.Stages[0].ThroughRightWindow == project.Stages[0].ThroughRightWindow,
                    sample + " 분기별 녹색시간 보존");
                var recordedResult = SignalAnalysis.CalculateKhcsRecordedBranchComparison(reopened);
                Near(recordedResult.Approaches.Sum(approach => approach.Demand),
                    SignalAnalysis.Calculate(project).Approaches.Sum(approach => approach.Demand), 1e-9, sample + " 기종점 반영 교통량 총합");
                CheckFiveLegMovements(SignalAnalysis.CalculateKhcsBetaComparison(reopened), Path.Combine(fiveLegFolder, sample + "-open.csv"), sample);
                CheckFiveLegMovements(recordedResult, Path.Combine(fiveLegFolder, sample + "-recorded.csv"), sample);
                SignalMultilegTimingChecks.VerifyDirect(sample, project);
                if (args.Length == 1)
                    File.Copy(exportPath, Path.Combine(args[0], Path.GetFileName(exportPath)), overwrite: true);
            }
            CheckDirectBranchExchange("six-direct-branch", branchCopy);
            SignalMultilegTimingChecks.VerifyDirect("six-direct-branch", branchCopy with
            {
                FiveLegGeometry = branchCopy.FiveLegGeometry! with
                {
                    Movements = branchCopy.FiveLegGeometry.Movements.Select(move =>
                        move.From == 1 && move.Kind is "TL" or "TR" ? move with { Cars = 900 } : move).ToArray(),
                },
            });
            var busBranch = branchCopy with
            {
                Approaches = [branchCopy.Approaches[0] with { BranchDemand = new(new(50, 5, 1), new(75)) }, .. branchCopy.Approaches.Skip(1)],
            };
            try
            {
                SignalFiles.WriteOfficial(Path.Combine(sixSave.FullName, "branch-bus.khcs"), busBranch);
                throw new InvalidOperationException("분기 버스 수요를 유실하는 KHCS 내보내기가 허용되었습니다.");
            }
            catch (InvalidDataException) { }
            try
            {
                SignalAnalysis.Calculate(branched with { FiveLegGeometry = branched.FiveLegGeometry with { Branches = [new(1, 3, true, false)] } });
                throw new Exception("6지 수요가 있는 분기에 이용 가능한 차로가 누락된 구성 허용");
            }
            catch (InvalidDataException) { }
            var shared = branched with
            {
                Approaches = [branched.Approaches[0] with
                {
                    Lanes = [new(SignalTurn.Left), new(SignalTurn.Through, 2.9), new(SignalTurn.Right)],
                }, .. branched.Approaches.Skip(1)],
                FiveLegGeometry = sixGeometry with { Branches = [new(1, 2, true, true, Main: true)] },
            };
            SignalFiles.Write(branchProject, shared);
            var sharedCopy = SignalFiles.Read(branchProject);
            Check(sharedCopy.FiveLegGeometry!.Branches.SequenceEqual(shared.FiveLegGeometry.Branches), "6지 공용 직진 차로 저장과 재열기");
            var sharedResult = SignalAnalysis.Calculate(sharedCopy);
            var sharedGroup = sharedResult.Approaches[0].Groups.Single(group => group.Turns == SignalTurn.Through);
            var sharedRows = sharedResult.ImportedMovementResults!.Where(row => row.ApproachId == 1 &&
                row.Code is "THOG" or "THLOG" or "THROG").ToArray();
            Check(sharedRows.Length == 3 && sharedGroup.Lanes.SequenceEqual(new[] { 2 }) &&
                branchResult.Volume == sharedResult.Volume, "6지 공용차로의 이동류·차로군 구분과 교통량 보존");
            Near(sharedGroup.Capacity, 318.45, 1e-9, "6지 공용차로 공급 용량");
            Near(sharedGroup.Demand, 233, 1e-9, "6지 공용차로 보정교통량");
            Near(sharedGroup.UniformDelay, .5 * 198 * Math.Pow(1 - .15, 2) / (1 - 233 / 318.45 * .15),
                1e-9, "6지 공용차로의 같은 녹색 균일지체");
            Near(sharedRows.Sum(row => row.Capacity), sharedGroup.Capacity, 1e-9, "6지 공용차로 용량 중복 방지");
            foreach (var row in sharedRows)
            {
                Near(row.Capacity, 318.45 * branchRows[row.Code].Demand / 233, 1e-9, "6지 공용차로 이동류별 용량");
                Near(row.Delay, sharedGroup.Delay, 1e-9, "6지 공용차로 이동류별 공동 지체");
            }
            foreach (var (leftWindow, rightWindow) in new (SignalBranchWindow?, SignalBranchWindow?)[]
            {
                (new(0, 30), new(0, 30)), (new(0, 30), null), (null, new(0, 30)),
            })
            {
                var sameMain = shared with { Stages = [shared.Stages[0] with { ThroughLeftWindow = leftWindow, ThroughRightWindow = rightWindow }, .. shared.Stages.Skip(1)] };
                SignalFiles.Write(branchProject, sameMain);
                var result = SignalAnalysis.Calculate(SignalFiles.Read(branchProject));
                var group = result.Approaches[0].Groups.Single(item => item.Turns == SignalTurn.Through);
                Near(group.Capacity, sharedGroup.Capacity, 1e-9, "6지 본 현시 전체와 명시한 분기 녹색의 공용차로 용량");
                Near(group.UniformDelay, sharedGroup.UniformDelay, 1e-9, "6지 본 현시 전체와 명시한 분기 녹색의 균일지체");
                Near(result.ImportedMovementResults!.Where(row => row.ApproachId == 1 && row.Code is "THOG" or "THLOG" or "THROG").Sum(row => row.Capacity),
                    group.Capacity, 1e-9, "6지 세 이동류에 배분한 한 차로의 용량");
            }
            try
            {
                SignalAnalysis.Calculate(shared with { Stages = [shared.Stages[0] with { ThroughLeftWindow = new(1, 29) }, .. shared.Stages.Skip(1)] });
                throw new Exception("본 현시 전체와 일치하지 않는 공용차로 녹색을 허용함");
            }
            catch (InvalidDataException) { }
            Console.WriteLine($"제8장 5·6지 주 직진·분기 공용 본 현시 · 용량 {sharedGroup.Capacity:F2}pcph");
            var zeroFlow = SignalAnalysis.Calculate(shared with
            {
                Approaches = [shared.Approaches[0] with { Through = new(), BranchDemand = new(new(), new()) }, .. shared.Approaches.Skip(1)],
            });
            foreach (var row in zeroFlow.ImportedMovementResults!.Where(row => row.ApproachId == 1 && row.Code is "THOG" or "THLOG" or "THROG"))
                Near(row.Capacity, 318.45 / 3, 1e-9, "6지 공용차로 수요가 없는 때의 용량 배분");
            var mixed = branched with
            {
                FiveLegGeometry = sixGeometry with { Branches = [new(1, 3, true, false, Main: true), new(1, 4, false, true)] },
            };
            SignalFiles.Write(branchProject, mixed);
            var mixedResult = SignalAnalysis.Calculate(SignalFiles.Read(branchProject));
            var equalizedApproach = mixedResult.Approaches[0];
            var equalized = equalizedApproach.Groups.Single(group => group.ThroughRoutes == (SignalThroughRoutes.Main | SignalThroughRoutes.Left));
            Check(equalized.Lanes.SequenceEqual(new[] { 2, 3 }), "6지 주 직진 전용차로와 공용차로 차로군");
            Near(equalized.Capacity, 648.45, 1e-9, "6지 주 직진 전용차로와 공용차로 실제 용량");
            Near(equalized.Demand, 158, 1e-9, "6지 주 직진 전용차로와 공용차로 수요 보존");
            Near(equalized.Saturation, 158 / 648.45, 1e-9, "6지 전용·공용 평형 포화도");
            var mixedRows = mixedResult.ImportedMovementResults!.Where(row => row.ApproachId == 1 &&
                row.Code is "THOG" or "THLOG" or "THROG").ToDictionary(row => row.Code);
            Near(mixedRows["THOG"].Capacity, 648.45 * 99 / 158, 1e-9, "6지 중복 없이 주 직진 용량 배분");
            Near(mixedRows["THLOG"].Capacity, 648.45 * 59 / 158, 1e-9, "6지 중복 없이 분기 용량 배분");
            Near(mixedRows.Values.Sum(row => row.Capacity), 978.45, 1e-9, "6지 분기 용량 합계 보존");
            Check(mixedResult.Volume == branchResult.Volume, "6지 주 직진의 차로군 간 수요 중복 방지");

            var restricted = SignalAnalysis.Calculate(mixed with
            {
                Approaches = [mixed.Approaches[0] with { BranchDemand = new(new(400), new(75)) }, .. mixed.Approaches.Skip(1)],
            }).Approaches[0];
            var forced = restricted.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
            Check(forced.Lanes.SequenceEqual(new[] { 3 }) && forced.Saturation > 1, "6지 분기 과포화로 공용차로가 실질 전용차로가 되는 경우");
            Near(forced.Demand, 400, 1e-9, "6지 과포화 이동류 수요 보존");
            Near(restricted.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Main).Capacity,
                330, 1e-9, "6지 과포화 분기에서 주 직진은 전용차로 사용");
            var boundaryInput = mixed.Approaches[0];
            var boundary = SignalAnalysis.Calculate(mixed with
            {
                Approaches = [boundaryInput with
                {
                    Through = new(100), BranchDemand = new(new(100), new(75)),
                    Lanes = boundaryInput.Lanes.Select((lane, i) => i == 2 ? lane with { Width = 3 } : lane).ToArray(),
                }, .. mixed.Approaches.Skip(1)],
            }).Approaches[0];
            Check(boundary.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left).Lanes.SequenceEqual(new[] { 3 }) &&
                boundary.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Main).Lanes.SequenceEqual(new[] { 2 }),
                "6지 균형 배분 경계에서 공용차로의 주 직진 잔여 수요 0");

            var chained = mixed with
            {
                Approaches = [mixed.Approaches[0] with
                {
                    Through = new(110), BranchDemand = new(new(125), new(175)),
                    Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)],
                }, .. mixed.Approaches.Skip(1)],
                FiveLegGeometry = sixGeometry with { Branches = [new(1, 2, true, false, Main: true), new(1, 3, true, true)] },
            };
            var connected = SignalAnalysis.Calculate(chained).Approaches[0].Groups.Single(group => group.Turns == SignalTurn.Through);
            Check(connected.Lanes.SequenceEqual(new[] { 2, 3 }) &&
                connected.ThroughRoutes == (SignalThroughRoutes.Main | SignalThroughRoutes.Left | SignalThroughRoutes.Right),
                "6지 교차하는 두 공용차로의 연쇄 교통량 배분");
            Near(connected.Saturation, 410d / 660, 1e-9, "6지 연쇄 공용차로 균형 포화도");
            var timed = branched with
            {
                Stages = [branched.Stages[0] with { ThroughLeftWindow = new(6, 18), ThroughRightWindow = new(0, 24) },
                    .. branched.Stages.Skip(1)],
            };
            CheckDirectBranchExchange("six-direct-branch-timed", timed);
            SignalFiles.Write(branchProject, timed);
            var timedCopy = SignalFiles.Read(branchProject);
            Check(timedCopy.Stages[0].ThroughLeftWindow == new SignalBranchWindow(6, 18) &&
                timedCopy.Stages[0].ThroughRightWindow == new SignalBranchWindow(0, 24), "6지 분기별 녹색 구간 저장과 재열기");
            var timedResult = SignalAnalysis.Calculate(timedCopy);
            var timedGroups = timedResult.Approaches[0].Groups;
            var timedLeft = timedGroups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
            var timedRight = timedGroups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right);
            Near(timedLeft.Green, 17.7, 1e-9, "6지 직진(좌) 별도 유효 녹색");
            Near(timedRight.Green, 23.7, 1e-9, "6지 직진(우) 별도 유효 녹색");
            var expectedLeftCapacity = 2200 * .965 * 17.7 / 198;
            Near(timedLeft.Capacity, expectedLeftCapacity, 1e-9, "6지 직진(좌) 별도 녹색 용량");
            Near(timedRight.Capacity, 2200 * 23.7 / 198, 1e-9, "6지 직진(우) 별도 녹색 용량");
            Near(timedLeft.UniformDelay, .5 * 198 * Math.Pow(1 - 17.7 / 198, 2) / (1 - 59 / expectedLeftCapacity * 17.7 / 198),
                1e-9, "6지 직진(좌) 별도 녹색 균일지체");
            Near(timedGroups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Main).Capacity, 330, 1e-9,
                "6지 별도 분기 녹색 입력 후 주 직진 용량");
            var repeatedDedicated = timed with
            {
                Stages = [timed.Stages[0] with { ThroughLeftWindow = new(0, 5.5), AdditionalThroughLeftWindows = [new(15, 3.5)] },
                    .. timed.Stages.Skip(1)],
            };
            var repeatedLeft = SignalAnalysis.Calculate(repeatedDedicated).Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
            Near(repeatedLeft.Green, 8.4, 1e-9, "6지 분기 전용차로의 본 현시 녹색 두 구간에 각각 손실·연장 적용");
            Near(repeatedLeft.Capacity, 2200 * .965 * 8.4 / 198, 1e-9, "6지 분기 전용차로의 본 현시 분리 녹색 용량");
            try
            {
                SignalAnalysis.Calculate(repeatedDedicated with
                {
                    Stages = [repeatedDedicated.Stages[0] with { AdditionalThroughLeftWindows = [new(5, 4)] },
                        .. repeatedDedicated.Stages.Skip(1)],
                });
                throw new InvalidOperationException("같은 분기의 겹친 본 현시 녹색을 허용했습니다.");
            }
            catch (InvalidDataException) { }
            Check(timedResult.Cycle == branchResult.Cycle && timedResult.Volume == branchResult.Volume,
                "6지 별도 분기 녹색 입력 후 교차로 주기와 수요");
            foreach (var invalid in new[]
            {
                timed with { Stages = [timed.Stages[0] with { ThroughLeftWindow = new(16, 15) }, .. timed.Stages.Skip(1)] },
                timed with { Stages = [timed.Stages[0] with { ThroughLeftWindow = new(0, .2) }, .. timed.Stages.Skip(1)] },
                mixed with { Stages = timed.Stages },
            })
            {
                try
                {
                    SignalAnalysis.Calculate(invalid);
                    throw new Exception("본 현시 밖 분기 녹색, 유효 녹색 0 이하 또는 별도 녹색 공용차로 허용");
                }
                catch (InvalidDataException) { }
            }
            Console.WriteLine($"제8장 6지 별도 분기 녹색 · 유효녹색 {timedLeft.Green:F1}/{timedRight.Green:F1}초 · 용량 {timedLeft.Capacity:F2}/{timedRight.Capacity:F2}pcph");
            var sharedTimed = timed with
            {
                Stages = [timed.Stages[0] with { ThroughRightWindow = timed.Stages[0].ThroughLeftWindow }, .. timed.Stages.Skip(1)],
                Approaches = [branched.Approaches[0] with
                {
                    Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)],
                }, .. branched.Approaches.Skip(1)],
                FiveLegGeometry = sixGeometry with { Branches = [new(1, 3, true, true)] },
            };
            var closedBranchApproach = sharedTimed.Approaches[0] with
            {
                Left = new(), Right = new(), BranchDemand = new(new(), new(75)),
            };
            var closedBranch = sharedTimed with
            {
                Stages = [sharedTimed.Stages[0] with { ThroughRightWindow = new(5, 18) }, .. sharedTimed.Stages.Skip(1)],
                FiveLegGeometry = sharedTimed.FiveLegGeometry! with
                {
                    Legs = sharedTimed.FiveLegGeometry!.Legs.Select(leg => leg.Id == 3 ? leg with { HasExit = false } : leg).ToArray(),
                },
                Approaches = [closedBranchApproach, .. sharedTimed.Approaches.Skip(1).Select(approach =>
                    approach with { Left = new(), Through = new(), Right = new() })],
            };
            var allowedBranch = SignalAnalysis.Calculate(closedBranch);
            Check(allowedBranch.ImportedMovementResults!.All(row => row.ApproachId != 1 || row.Code != "THLOG"),
                "닫힌 갈래로 향하는 직진 분기는 공용차로의 이동류 결과에서 제외");
            var branchCapacity = allowedBranch.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right);
            Near(branchCapacity.Capacity, 2200 * 17.7 / 198, 1e-9, "남은 분기의 공용차로 용량");
            foreach (var unassigned in new[] { false, true })
            {
                var queued = closedBranchApproach with
                {
                    Lanes = closedBranchApproach.Lanes.Select((lane, index) => index == 2
                        ? lane with { Queue = 1, BranchQueue = unassigned ? null : new SignalBranchQueue(0, 1, 0) }
                        : lane).ToArray(),
                };
                try
                {
                    SignalAnalysis.Calculate(closedBranch with { Approaches = [queued, .. closedBranch.Approaches.Skip(1)] });
                    throw new InvalidOperationException("닫힌 분기의 초기대기 입력을 허용했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("진출이 금지된 이동의 초기대기", StringComparison.Ordinal)) { }
            }
            var knownOpenQueue = closedBranchApproach.Lanes.Select((lane, index) => index == 2
                ? lane with { Queue = 1, BranchQueue = new SignalBranchQueue(0, 0, 1) } : lane).ToArray();
            var openQueueInput = closedBranch with
            {
                Approaches = [closedBranchApproach with { Lanes = knownOpenQueue }, .. closedBranch.Approaches.Skip(1)],
            };
            var queuedOpenBranch = SignalAnalysis.Calculate(openQueueInput);
            Check(queuedOpenBranch.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).QueueDelay > 0,
                "허용된 분기 방향의 관측 초기대기 보존");
            // A shortened KHCS plan can retain a branch with no displayed green.
            var closedWithoutGreen = openQueueInput with
            {
                FiveLegGeometry = openQueueInput.FiveLegGeometry! with
                {
                    Phases = [openQueueInput.FiveLegGeometry!.Phases[0] with
                    {
                        LeftBranch = true,
                        KhcsUnservedMainBranches = SignalThroughRoutes.Left,
                    }, .. openQueueInput.FiveLegGeometry.Phases.Skip(1)],
                },
                Stages = [openQueueInput.Stages[0] with { ThroughLeftWindow = null }, .. openQueueInput.Stages.Skip(1)],
            };
            SignalFiles.Write(branchProject, closedWithoutGreen);
            var reopenedWithoutGreen = SignalFiles.Read(branchProject);
            var closedWithoutGreenResult = SignalAnalysis.Calculate(reopenedWithoutGreen);
            Check(reopenedWithoutGreen.FiveLegGeometry!.Phases[0].KhcsUnservedMainBranches == SignalThroughRoutes.Left &&
                closedWithoutGreenResult.ImportedMovementResults!.SequenceEqual(queuedOpenBranch.ImportedMovementResults!),
                "녹색 없는 진출 금지 분기의 설정을 저장하고 열린 분기의 교통량·용량·지체를 유지");
            Near(closedWithoutGreenResult.Delay, queuedOpenBranch.Delay!.Value, 1e-9, "녹색 없는 진출 금지 분기와 교차로 지체");
            try
            {
                SignalAnalysis.Calculate(reopenedWithoutGreen with
                {
                    FiveLegGeometry = reopenedWithoutGreen.FiveLegGeometry with { Legs = sixGeometry.Legs },
                });
                throw new InvalidOperationException("열린 분기에 진입 녹색이 없는 상태에서 편람 분석을 허용했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("직진 분기에 진입 녹색이 없습니다", StringComparison.Ordinal)) { }
            foreach (var (exit, allowRightBranch, keepMain, keepLeft, keepRight, green) in new[]
            {
                (3, false, true, false, false, 0d),
                (3, true, true, false, true, 17.7),
                (4, false, false, true, false, 17.7),
            })
            {
                var zeroAggregate = closedBranch with
                {
                    FiveLegGeometry = closedBranch.FiveLegGeometry! with
                    {
                        Legs = closedBranch.FiveLegGeometry.Legs.Select(leg => leg with { HasExit = leg.Id != exit }).ToArray(),
                        Branches = [new(1, 3, true, allowRightBranch)],
                    },
                    Stages = [closedBranch.Stages[0] with { ThroughRightWindow = allowRightBranch ? new(5, 18) : null },
                        .. closedBranch.Stages.Skip(1)],
                    Approaches = [closedBranchApproach with { Left = new(10), Through = new(), BranchDemand = null },
                        .. closedBranch.Approaches.Skip(1)],
                };
                SignalFiles.Write(branchProject, zeroAggregate);
                var aggregateCopy = SignalFiles.Read(branchProject);
                Check(aggregateCopy.Approaches[0].BranchDemand is null, "집계 입력에서 사용자가 설정한 분기 분석 상태 보존");
                var throughRows = SignalAnalysis.Calculate(aggregateCopy).ImportedMovementResults!
                    .Where(row => row.ApproachId == 1 && row.Code is "THOG" or "THLOG" or "THROG").ToArray();
                Check(throughRows.Any(row => row.Code == "THOG") == keepMain &&
                    throughRows.Any(row => row.Code == "THLOG") == keepLeft &&
                    throughRows.Any(row => row.Code == "THROG") == keepRight &&
                    throughRows.All(row => row.Demand == 0), "교통량 0에서 통행 가능한 직진 방향의 결과만 유지");
                Near(throughRows.Sum(row => row.Capacity), (keepMain ? 330 : 0) + 2200 * green / 198, 1e-9,
                    "교통량 0에서 열린 방향에만 실제 차로 용량 반영");
            }
            Console.WriteLine("제8장 편람 진출 금지 · 전용·공용차로 용량과 분기 방향별 초기대기 검증");
            var bothRoutes = SignalThroughRoutes.Left | SignalThroughRoutes.Right;
            SignalFiles.Write(branchProject, sharedTimed);
            var sharedTimedCopy = SignalFiles.Read(branchProject);
            var sharedTimedResult = SignalAnalysis.Calculate(sharedTimedCopy);
            var timedSharedLane = sharedTimedResult.Approaches[0].Groups.Single(group => group.ThroughRoutes == bothRoutes);
            var timedSharedCapacity = 2200 * 17.7 / 198;
            Near(timedSharedLane.Demand, 134, 1e-9, "두 분기 공용차로 수요 보존");
            Near(timedSharedLane.Green, 17.7, 1e-9, "두 분기 공용차로의 동일 유효녹색");
            Near(timedSharedLane.Capacity, timedSharedCapacity, 1e-9, "동일 녹색을 쓰는 분기 공용차로 용량");
            Near(timedSharedLane.UniformDelay, .5 * 198 * Math.Pow(1 - 17.7 / 198, 2) / (1 - 134 / timedSharedCapacity * 17.7 / 198),
                1e-9, "두 분기 공용차로의 균일지체");
            Near(sharedTimedResult.ImportedMovementResults!.Where(row => row.ApproachId == 1 && row.Code is "THLOG" or "THROG").Sum(row => row.Capacity),
                timedSharedLane.Capacity, 1e-9, "공용차로 이동류 용량 합계 보존");
            var expandedOverlap = Path.Combine(fiveLegFolder, "OverlappingBranchGreen");
            var expandedMovements = File.ReadLines(Path.Combine(expandedOverlap, "beta-expanded-movements.csv")).Skip(1)
                .Select(line => line.Split(',')).ToLookup(fields => (fields[0], fields[1]));
            foreach (var project in File.ReadLines(Path.Combine(expandedOverlap, "beta-expanded-summary.csv")).Skip(1)
                .Select(line => line.Split(',')).GroupBy(fields => fields[0]))
            {
                var source = SignalFiles.Read(Path.Combine(expandedOverlap, project.Key));
                var exchange = Path.Combine(sixSave.FullName, "expanded-overlap.khcs");
                SignalFiles.Write(branchProject, source);
                var stored = SignalFiles.Read(branchProject);
                SignalFiles.WriteOfficial(exchange, stored);
                foreach (var input in new[] { source, stored, SignalFiles.Read(exchange) })
                {
                    var from = source.FiveLegGeometry!.Legs.Single(leg => leg.Id == 1).Direction;
                    var original = source.Approaches.Single(approach => approach.Direction == from);
                    var reopened = input.Approaches.Single(approach => approach.Direction == from);
                    Check(original.Lanes.SequenceEqual(reopened.Lanes) && original.Through == reopened.Through && original.Right == reopened.Right &&
                        original.RightTiming == reopened.RightTiming && original.ProhibitRightOnRed == reopened.ProhibitRightOnRed &&
                        original.UnassignedInitialQueue == reopened.UnassignedInitialQueue && original.GreenArrival == reopened.GreenArrival &&
                        source.FiveLegGeometry.Branches.SequenceEqual(input.FiveLegGeometry!.Branches) &&
                        source.FiveLegGeometry.Movements.ToHashSet().SetEquals(input.FiveLegGeometry.Movements) &&
                        input.Stages[0].ThroughLeftWindow == source.Stages[0].ThroughLeftWindow &&
                        input.Stages[0].ThroughRightWindow == source.Stages[0].ThroughRightWindow, project.Key + " 공용차로·초기대기·분기 녹색 교환");
                    foreach (var fields in project)
                    {
                        var mode = fields[1];
                        var result = mode == "open" ? SignalAnalysis.CalculateKhcsBetaComparison(input) :
                            SignalAnalysis.CalculateKhcsRecordedBranchComparison(input);
                        var label = project.Key + " " + mode;
                        double Raw(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                        Near(result.Delay, Raw(fields[2]), 1e-9, label + " 교차로 지체");
                        Check(result.Los == fields[3], label + " 서비스수준");
                        var reference = expandedMovements[(project.Key, mode)].ToArray();
                        var actual = result.ImportedMovementResults!;
                        Check(actual.Count == reference.Length, label + " 이동류 수");
                        foreach (var row in reference)
                        {
                            var movement = actual.Single(item => item.ApproachId == int.Parse(row[2]) && item.Code == row[3]);
                            Near(movement.Demand, Raw(row[4]), 1e-9, label + " " + row[3] + " 수요");
                            Near(movement.Capacity, Raw(row[5]), 1e-9, label + " " + row[3] + " 용량");
                            Near(movement.Delay, Raw(row[6]), 1e-9, label + " " + row[3] + " 지체");
                        }
                    }
                }
            }
            foreach (var (file, differentWindow, openDelay, recordedDelay, leftOnlyDelay, rightOnlyDelay) in
                new (string, SignalBranchWindow?, double, double, double, double)[]
            {
                ("overlap-shared-offset", new(5, 18), 69.757483557109182, 71.219456048769388, 70.430032337146812, 70.625489722376855),
                ("overlap-shared-nested", new(6, 17), 69.758160555658918, 71.275971725113791, 70.431066942657381, 70.684183792928152),
                ("overlap-shared-main", null, 69.8088407890637, 70.884408187121153, 70.572205894391786, 70.267010231265431),
            })
            {
                var overlap = sharedTimed with
                {
                    Stages = [sharedTimed.Stages[0] with { ThroughRightWindow = differentWindow }, .. sharedTimed.Stages.Skip(1)],
                };
                SignalFiles.Write(branchProject, overlap);
                var saved = SignalFiles.Read(branchProject);
                Check(saved.Stages[0].ThroughLeftWindow == overlap.Stages[0].ThroughLeftWindow &&
                    saved.Stages[0].ThroughRightWindow == differentWindow &&
                    saved.Approaches[0].BranchDemand == overlap.Approaches[0].BranchDemand &&
                    saved.FiveLegGeometry!.Branches.SequenceEqual(overlap.FiveLegGeometry!.Branches), file + " 겹친 녹색 프로젝트 저장");
                try
                {
                    SignalAnalysis.Calculate(saved);
                    throw new InvalidOperationException("일부만 겹치는 녹색을 편람 기준으로 계산했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("유효녹색이 겹칩니다", StringComparison.Ordinal)) { }
                var exchange = Path.Combine(sixSave.FullName, file + ".khcs");
                SignalFiles.WriteOfficial(exchange, saved);
                var reimported = SignalFiles.Read(exchange);
                Check(reimported.Stages[0].ThroughLeftWindow == saved.Stages[0].ThroughLeftWindow &&
                    reimported.Stages[0].ThroughRightWindow == differentWindow &&
                    reimported.FiveLegGeometry!.Branches.SequenceEqual(saved.FiveLegGeometry!.Branches), file + " 겹친 녹색 KHCS 왕복");
                var beforeExport = SignalAnalysis.CalculateKhcsRecordedBranchComparison(saved);
                var afterExport = SignalAnalysis.CalculateKhcsRecordedBranchComparison(reimported);
                Check(beforeExport.ImportedMovementResults!.SequenceEqual(afterExport.ImportedMovementResults!) &&
                    beforeExport.Delay == afterExport.Delay && beforeExport.Los == afterExport.Los, file + " KHCS 교환 전후 기종점 결과");
                var betaFolder = Path.Combine(fiveLegFolder, "OverlappingBranchGreen");
                var betaSaved = SignalFiles.Read(Path.Combine(betaFolder, "beta", file + ".khcs"));
                Check(betaSaved.Stages[0].ThroughLeftWindow == saved.Stages[0].ThroughLeftWindow &&
                    betaSaved.Stages[0].ThroughRightWindow == differentWindow &&
                    betaSaved.FiveLegGeometry is { } betaGeometry && reimported.FiveLegGeometry is { } importedGeometry &&
                    betaGeometry.Branches.SequenceEqual(importedGeometry.Branches), file + " 베타 재저장 녹색·차로 허용");
                CheckResult(SignalAnalysis.CalculateKhcsBetaComparison(reimported), "open", openDelay, "D");
                CheckResult(afterExport, "recorded", recordedDelay, "E");
                CheckResult(SignalAnalysis.CalculateKhcsBetaComparison(betaSaved), "reopen", openDelay, "D");
                var busyApproach = overlap.Approaches[0];
                var unknownQueue = busyApproach.Lanes.Select((lane, i) => i == 2 ? lane with { Queue = 1 } : lane).ToArray();
                try
                {
                    SignalAnalysis.Calculate(overlap with
                    {
                        Approaches = [busyApproach with { Lanes = unknownQueue }, .. overlap.Approaches.Skip(1)],
                    });
                    throw new InvalidOperationException(file + " 두 분기 수요와 초기대기가 있는 겹친 녹색을 허용했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("서로 다른 유효녹색이 겹칩니다", StringComparison.Ordinal)) { }

                var idleApproach = overlap.Approaches[0] with { BranchDemand = new(new(0), new(0)) };
                var idleInput = overlap with { Approaches = [idleApproach, .. overlap.Approaches.Skip(1)] };
                var idlePath = Path.Combine(sixSave.FullName, file + "-idle.khcm26");
                SignalFiles.Write(idlePath, idleInput);
                var idleSaved = SignalFiles.Read(idlePath);
                var idleResult = SignalAnalysis.Calculate(idleSaved);
                Check(idleSaved.Stages[0] == idleInput.Stages[0] with { Permissions = idleSaved.Stages[0].Permissions } &&
                    idleSaved.FiveLegGeometry!.Branches.SequenceEqual(idleInput.FiveLegGeometry!.Branches), file + " 미사용 차로의 녹색과 방향 저장");
                var reference = SignalAnalysis.Calculate(idleInput with
                {
                    FiveLegGeometry = idleInput.FiveLegGeometry! with { Branches = [] },
                    Stages = [idleInput.Stages[0] with { ThroughLeftWindow = null, ThroughRightWindow = null }, .. idleInput.Stages.Skip(1)],
                    Approaches = [idleApproach with { Lanes = idleApproach.Lanes.Where((_, index) => index != 2).ToArray() },
                        .. idleInput.Approaches.Skip(1)],
                });
                Near(idleResult.Delay, reference.Delay!.Value, 1e-9, file + " 미사용 공용차로는 교차로 평균지체에 영향을 주지 않음");
                Check(idleResult.Los == reference.Los && idleResult.ImportedMovementResults!
                    .Count(row => row.ApproachId == 1 && row.Code is "THLOG" or "THROG" && row is { Demand: 0, Capacity: 0, Delay: 0 }) == 2,
                    file + " 미사용 두 분기의 원시 결과와 서비스수준");

                var idleExchange = Path.ChangeExtension(idlePath, ".khcs");
                SignalFiles.WriteOfficial(idleExchange, idleSaved);
                var idleReopened = SignalFiles.Read(idleExchange);
                Check(idleReopened.Stages[0].ThroughLeftWindow == idleSaved.Stages[0].ThroughLeftWindow &&
                    idleReopened.Stages[0].ThroughRightWindow == differentWindow &&
                    idleReopened.FiveLegGeometry!.Movements.Where(move => move.From == 1 && move.Kind is "TL" or "TR")
                        .Count(move => move is { Cars: 0, Heavy: 0 }) == 2, file + " 미사용 두 분기의 KHCS 녹색 및 0 수요 왕복");
                var idleBeta = SignalAnalysis.CalculateKhcsBetaComparison(idleReopened);
                CheckFiveLegMovements(idleBeta, Path.Combine(betaFolder, file + "-idle-open.csv"), file + " 미사용 두 분기의 베타 결과");
                Near(idleBeta.Delay, openDelay, 1e-9, file + " 미사용 두 분기의 베타 교차로 지체");
                Check(idleBeta.Los == "D", file + " 미사용 두 분기의 베타 서비스수준");

                var idleLanes = idleApproach.Lanes.Select((lane, i) => i == 2
                    ? lane with { Queue = 1, BranchQueue = new SignalBranchQueue(0, 1, 0) } : lane).ToArray();
                var observed = SignalAnalysis.Calculate(idleInput with
                {
                    Approaches = [idleApproach with { Lanes = idleLanes }, .. idleInput.Approaches.Skip(1)],
                });
                Check(observed.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left)
                    is { Demand: 0, Capacity: > 0, QueueDelay: > 0 }, file + " 도착 수요 0에서 방향별 초기대기 계산");

                foreach (var route in new[] { SignalThroughRoutes.Left, SignalThroughRoutes.Right })
                {
                    var approach = overlap.Approaches[0];
                    var branchDemand = approach.BranchDemand!;
                    var single = overlap with
                    {
                        Approaches = [approach with
                        {
                            BranchDemand = route == SignalThroughRoutes.Left ? branchDemand with { Right = new(0) } : branchDemand with { Left = new(0) },
                        }, .. overlap.Approaches.Skip(1)],
                    };
                    var result = SignalAnalysis.Calculate(single);
                    var active = result.Approaches[0].Groups.Single(group => group.Lanes.SequenceEqual(new[] { 3 }));
                    var green = route == SignalThroughRoutes.Left ? 17.7 : (differentWindow?.Green ?? overlap.Stages[0].Green) - .3;
                    var demand = route == SignalThroughRoutes.Left ? 59d : 75d;
                    var capacity = 2200 * green / 198;
                    Check(active.ThroughRoutes == route, file + " 겹친 녹색 공용차로의 실제 이용 방향");
                    Near(active.Green, green, 1e-9, file + " 겹친 녹색의 유효녹색");
                    Near(active.Capacity, capacity, 1e-9, file + " 겹친 녹색의 단독 방향 용량");
                    Near(active.UniformDelay, 99 * Math.Pow(1 - green / 198, 2) / (1 - demand / 2200),
                        1e-9, file + " 겹친 녹색의 단독 방향 균일지체");
                    var idle = route == SignalThroughRoutes.Left ? "THROG" : "THLOG";
                    Check(result.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == idle)
                        is { Demand: 0, Capacity: 0 }, file + " 미사용 분기의 용량 중복 배정 방지");
                    SignalBranchQueueChecks.Verify(single, route, file + " 단독 수요", 6, directional: true);
                    var singleExchange = Path.Combine(sixSave.FullName, $"{file}-{route}.khcs");
                    SignalFiles.WriteOfficial(singleExchange, single);
                    var exchanged = SignalFiles.Read(singleExchange);
                    Check(exchanged.Stages[0].ThroughLeftWindow == single.Stages[0].ThroughLeftWindow &&
                        exchanged.Stages[0].ThroughRightWindow == single.Stages[0].ThroughRightWindow,
                        file + " 단독 수요 KHCS 파일의 두 녹색 보존");
                    var betaSingle = SignalAnalysis.CalculateKhcsRecordedBranchComparison(exchanged);
                    Near(betaSingle.Delay, route == SignalThroughRoutes.Left ? leftOnlyDelay : rightOnlyDelay, 1e-9,
                        file + " 단독 수요의 베타 기종점 반영 지체");
                    Check(betaSingle.Los == "E", file + " 단독 수요의 베타 서비스수준");

                    var singleApproach = single.Approaches[0];
                    var unassignedQueues = singleApproach.Lanes.Select((lane, i) => i == 2 ? lane with { Queue = 1 } : lane).ToArray();
                    try
                    {
                        SignalAnalysis.Calculate(single with { Approaches = [singleApproach with { Lanes = unassignedQueues }, .. single.Approaches.Skip(1)] });
                        throw new InvalidOperationException("방향을 모르는 초기대기를 도착 수요가 있는 분기에 배정했습니다.");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("이동 방향별 초기대기", StringComparison.Ordinal)) { }

                    var oppositeQueue = route == SignalThroughRoutes.Left ? new SignalBranchQueue(0, 0, 1) : new SignalBranchQueue(0, 1, 0);
                    var queues = singleApproach.Lanes.Select((lane, i) => i == 2 ? lane with { Queue = 1, BranchQueue = oppositeQueue } : lane).ToArray();
                    try
                    {
                        SignalAnalysis.Calculate(single with { Approaches = [singleApproach with { Lanes = queues }, .. single.Approaches.Skip(1)] });
                        throw new InvalidOperationException("겹친 녹색의 분기 초기대기를 무시했습니다.");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("유효녹색이 겹칩니다", StringComparison.Ordinal)) { }
                }
                if (args.Length == 1)
                {
                    File.Copy(exchange, Path.Combine(args[0], Path.GetFileName(exchange)), overwrite: true);
                    File.Copy(branchProject, Path.Combine(args[0], file + ".khcm26"), overwrite: true);
                }

                void CheckResult(SignalResult result, string stage, double delay, string los)
                {
                    CheckFiveLegMovements(result, Path.Combine(betaFolder, file + "-" + stage + ".csv"), file);
                    Near(result.Delay, delay, 1e-9, file + " " + stage + " 베타 교차로 지체");
                    Check(result.Cycle == 198 && result.Los == los, file + " " + stage + " 베타 주기 및 서비스수준");
                }
            }
            foreach (var (route, green, activeCode, idleCode, demand, file) in new[]
            {
                (SignalThroughRoutes.Left, 17.7, "THLOG", "THROG", 59d, "unused-right-different-green"),
                (SignalThroughRoutes.Right, 23.7, "THROG", "THLOG", 75d, "unused-left-different-green"),
            })
            {
                var firstApproach = sharedTimed.Approaches[0];
                var active = firstApproach.BranchDemand!;
                var scenario = sharedTimed with
                {
                    Stages = timed.Stages,
                    Approaches = [firstApproach with
                    {
                        BranchDemand = route == SignalThroughRoutes.Left ? active with { Right = new(0) } : active with { Left = new(0) },
                    }, .. sharedTimed.Approaches.Skip(1)],
                };
                SignalFiles.Write(branchProject, scenario);
                var saved = SignalFiles.Read(branchProject);
                Check(saved.Approaches[0].BranchDemand == scenario.Approaches[0].BranchDemand &&
                    saved.FiveLegGeometry!.Branches.Single() is { Left: true, Right: true, Main: false }, file + " 분기 허용 및 0 수요 보존");
                var result = SignalAnalysis.Calculate(saved);
                var lane = result.Approaches[0].Groups.Single(group => group.ThroughRoutes == route);
                var capacity = 2200 * green / 198;
                Check(result.Cycle == 198 && lane.Lanes.SequenceEqual(new[] { 3 }), file + " 공용차로와 주기");
                Near(lane.Demand, demand, 1e-9, file + " 주행 방향 수요");
                Near(lane.Green, green, 1e-9, file + " 주행 방향 유효녹색");
                Near(lane.Capacity, capacity, 1e-9, file + " 공용차로 용량 보존");
                Near(lane.UniformDelay, .5 * 198 * Math.Pow(1 - green / 198, 2) / (1 - demand / capacity * green / 198),
                    1e-9, file + " 식 8-4 균일지체");
                var rows = result.ImportedMovementResults!.Where(row => row.ApproachId == 1).ToDictionary(row => row.Code);
                Near(rows[activeCode].Capacity, capacity, 1e-9, file + " 사용 방향 용량");
                Check(rows[idleCode] is { Demand: 0, Capacity: 0 }, file + " 미사용 방향에 중복 용량 배정 방지");
                SignalBranchQueueChecks.Verify(saved, route, file, 6, directional: true);
                var exchange = Path.Combine(sixSave.FullName, file + ".khcs");
                SignalFiles.WriteOfficial(exchange, saved);
                var khcs = SignalFiles.Read(exchange);
                Check(khcs.FiveLegGeometry!.Branches.Single() is { Left: true, Right: true, Main: false } &&
                    khcs.Stages[0].ThroughRightWindow == new SignalBranchWindow(0, 24),
                    file + " KHCS의 원래 공용차로와 현시 보존");
                var betaFolder = Path.Combine(fiveLegFolder, "UnusedBranchGreen");
                var betaSaved = SignalFiles.Read(Path.Combine(betaFolder, "beta", file + ".khcs"));
                var betaOpen = SignalAnalysis.CalculateKhcsBetaComparison(khcs);
                var betaRecorded = SignalAnalysis.CalculateKhcsRecordedBranchComparison(khcs);
                var betaReopened = SignalAnalysis.CalculateKhcsBetaComparison(betaSaved);
                CheckFiveLegMovements(betaOpen, Path.Combine(betaFolder, file + "-open.csv"), file);
                CheckFiveLegMovements(betaRecorded, Path.Combine(betaFolder, file + "-recorded.csv"), file);
                CheckFiveLegMovements(betaReopened, Path.Combine(betaFolder, file + "-reopen.csv"), file);
                Near(betaOpen.Delay, 69.75385503497553, 1e-9, file + " 베타 열기 교차로 지체");
                Near(betaReopened.Delay, 69.75385503497553, 1e-9, file + " 베타 재열기 교차로 지체");
                Near(betaRecorded.Delay, route == SignalThroughRoutes.Left ? 70.424400627573718 : 70.282528057197055, 1e-9,
                    file + " 베타 기종점 반영 교차로 지체");
                Check(betaOpen.Los == "D" && betaRecorded.Los == "E" && betaReopened.Los == "D", file + " 베타 교차로 서비스수준");
                if (args.Length == 1)
                    File.Copy(exchange, Path.Combine(args[0], Path.GetFileName(exchange)), overwrite: true);
            }
            var sharedPhase = new SignalFilePhase(7, 1, false, false, bothRoutes);
            var disjointInPhase = sharedTimed with
            {
                Stages = [sharedTimed.Stages[0] with { ThroughLeftWindow = new(0, 10), ThroughRightWindow = new(14, 12) },
                    .. sharedTimed.Stages.Skip(1)],
            };
            var disjointPhases = sharedTimed with
            {
                Stages = [sharedTimed.Stages[0] with { ThroughLeftWindow = null, ThroughRightWindow = new(0, 24) },
                    .. sharedTimed.Stages.Skip(1), new SignalStage { Green = 18, Yellow = 3, AllRed = 1 }],
                FiveLegGeometry = sharedTimed.FiveLegGeometry with
                {
                    Phases = [sixGeometry.Phases[0] with { LeftBranch = false }, .. sixGeometry.Phases.Skip(1),
                        sharedPhase with { BranchOnly = SignalThroughRoutes.Left }],
                },
            };
            foreach (var (scenario, file, cycle, leftGreen, rightGreen) in new[]
            {
                (disjointInPhase, "shared-branch-disjoint-windows", 198d, 9.7, 11.7),
                (disjointPhases, "shared-branch-disjoint-phases", 220d, 17.7, 23.7),
            })
            {
                SignalFiles.Write(branchProject, scenario);
                var saved = SignalFiles.Read(branchProject);
                var result = SignalAnalysis.Calculate(saved);
                Near(result.Cycle, cycle, 1e-9, file + " 주기");
                var groups = result.Approaches[0].Groups;
                Check(groups.Count(group => group.Lanes.SequenceEqual(new[] { 3 })) == 2 &&
                    groups.All(group => group.ThroughRoutes != bothRoutes), file + " 차로 3의 유효녹색 분리");
                CheckSplitRoute(SignalThroughRoutes.Left, leftGreen, 59);
                CheckSplitRoute(SignalThroughRoutes.Right, rightGreen, 75);
                var branchMovements = result.ImportedMovementResults!.Where(row => row.ApproachId == 1 && row.Code is "THLOG" or "THROG").ToArray();
                Near(branchMovements.Sum(row => row.Demand), 134, 1e-9, file + " 분기 수요 합계");
                Near(branchMovements.Sum(row => row.Capacity), 2200 * (leftGreen + rightGreen) / cycle, 1e-9, file + " 시간대별 용량 합계");

                var queued = saved.Approaches[0];
                try
                {
                    SignalAnalysis.Calculate(saved with
                    {
                        Approaches = [queued with { Lanes = queued.Lanes.Select((lane, index) => index == 2 ? lane with { Queue = 1 } : lane).ToArray() },
                            .. saved.Approaches.Skip(1)],
                    });
                    throw new InvalidOperationException("공용차로의 분리 녹색에 방향을 모르는 초기대기를 배정했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("초기대기", StringComparison.Ordinal)) { }

                var splitQueues = new SignalBranchQueue(0, 2.5, 3.5);
                var queueInput = SetQueue(splitQueues);
                SignalFiles.Write(branchProject, queueInput);
                var queueSaved = SignalFiles.Read(branchProject);
                Check(queueSaved.Approaches[0].Lanes[2] is { Queue: 6, BranchQueue: var stored } && stored == splitQueues,
                    file + " 방향별 초기대기 저장 및 재열기");
                var queuedGroups = SignalAnalysis.Calculate(queueSaved).Approaches[0].Groups;
                foreach (var (route, initial) in new[] { (SignalThroughRoutes.Left, splitQueues.Left), (SignalThroughRoutes.Right, splitQueues.Right) })
                {
                    var original = groups.Single(item => item.ThroughRoutes == route);
                    var calculated = queuedGroups.Single(item => item.ThroughRoutes == route);
                    var spare = original.Capacity - original.Demand;
                    var fraction = Math.Min(1, initial / (.25 * spare));
                    var remainingQueue = Math.Max(0, initial - .25 * spare);
                    var queueDelay = 1800 / original.Capacity * (fraction * initial + remainingQueue);
                    Near(calculated.QueueDelay, queueDelay, 1e-9, file + " 표 8-6 방향별 대기행렬지체");
                    Near(calculated.Delay, fraction * (cycle - original.Green) / 2 +
                        (1 - fraction) * (original.UniformDelay + original.IncrementalDelay) + queueDelay,
                        1e-9, file + " 표 8-7 방향별 접근지체");
                    Near(calculated.Capacity, original.Capacity, 1e-9, file + " 초기대기 입력 전후 용량");
                }
                var queuedApproach = queueInput.Approaches[0];
                var noNewRightTraffic = SignalAnalysis.Calculate(queueInput with
                {
                    Approaches = [queuedApproach with { BranchDemand = queuedApproach.BranchDemand! with { Right = new(0) } },
                        .. queueInput.Approaches.Skip(1)],
                }).Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right);
                Check(noNewRightTraffic.Demand == 0 && noNewRightTraffic.QueueDelay > 0,
                    file + " 도착 수요가 0이어도 관측한 방향별 초기대기를 유지");
                foreach (var bad in new[] { new SignalBranchQueue(1, 2, 3), new SignalBranchQueue(0, 2, 3), new SignalBranchQueue(0, -1, 7) })
                {
                    try
                    {
                        SignalAnalysis.Calculate(SetQueue(bad));
                        throw new InvalidOperationException("허용 방향이나 차로 합계와 맞지 않는 초기대기를 사용했습니다.");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("초기대기", StringComparison.Ordinal)) { }
                }
                if (args.Length == 1)
                    File.Copy(branchProject, Path.Combine(args[0], file + "-queue.khcm26"), overwrite: true);

                SignalInput SetQueue(SignalBranchQueue queue) => saved with
                {
                    Approaches = [queued with
                    {
                        Lanes = queued.Lanes.Select((lane, index) => index == 2 ? lane with { Queue = 6, BranchQueue = queue } : lane).ToArray(),
                    }, .. saved.Approaches.Skip(1)],
                };

                var exchange = Path.Combine(sixSave.FullName, file + ".khcs");
                SignalFiles.WriteOfficial(exchange, saved);
                var khcs = SignalFiles.Read(exchange);
                Check(khcs.FiveLegGeometry!.Branches.SequenceEqual(scenario.FiveLegGeometry!.Branches) &&
                    khcs.FiveLegGeometry.Phases.SequenceEqual(scenario.FiveLegGeometry.Phases) &&
                    khcs.Stages[0].ThroughLeftWindow == scenario.Stages[0].ThroughLeftWindow &&
                    khcs.Stages[0].ThroughRightWindow == scenario.Stages[0].ThroughRightWindow, file + " KHCS 차로·현시 교환");
                var betaFolder = Path.Combine(fiveLegFolder, "DisjointBranchGreen");
                var betaSaved = SignalFiles.Read(Path.Combine(betaFolder, "beta", file + ".khcs"));
                CheckBeta(SignalAnalysis.CalculateKhcsBetaComparison(khcs), "open");
                CheckBeta(SignalAnalysis.CalculateKhcsRecordedBranchComparison(khcs), "recorded");
                CheckBeta(SignalAnalysis.CalculateKhcsBetaComparison(betaSaved), "reopen");
                var originalExchange = File.ReadAllBytes(exchange);
                try
                {
                    SignalFiles.WriteOfficial(exchange, queueSaved);
                    throw new InvalidOperationException("방향별 초기대기 입력을 잃는 KHCS 내보내기를 허용했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("방향별 직진 초기대기", StringComparison.Ordinal)) { }
                Check(File.ReadAllBytes(exchange).SequenceEqual(originalExchange), file + " 기존 KHCS 파일 보존");
                if (args.Length == 1)
                    File.Copy(exchange, Path.Combine(args[0], Path.GetFileName(exchange)), overwrite: true);

                void CheckBeta(SignalResult beta, string stage)
                {
                    var recorded = stage == "recorded";
                    var withinPhase = cycle == 198;
                    CheckFiveLegMovements(beta, Path.Combine(betaFolder, file + "-" + stage + ".csv"), file);
                    Near(beta.Cycle, cycle, 1e-9, file + " 베타 주기");
                    var expectedDelay = (withinPhase, recorded) switch
                    {
                        (true, true) => 71.948375773283288,
                        (true, false) => 69.769531482513131,
                        (false, true) => 81.784680011443342,
                        _ => 80.617010987776979,
                    };
                    Near(beta.Delay, expectedDelay, 1e-9, file + " 베타 교차로 지체");
                    Check(beta.Los == (withinPhase && !recorded ? "D" : "E"), file + " 베타 서비스수준");
                }

                void CheckSplitRoute(SignalThroughRoutes route, double green, double demand)
                {
                    var group = groups.Single(item => item.ThroughRoutes == route);
                    var capacity = 2200 * green / cycle;
                    Near(group.Green, green, 1e-9, file + " 방향별 유효녹색");
                    Near(group.Demand, demand, 1e-9, file + " 방향별 보정교통량");
                    Near(group.Capacity, capacity, 1e-9, file + " 방향별 용량");
                    Near(group.UniformDelay, .5 * cycle * Math.Pow(1 - green / cycle, 2) / (1 - demand / capacity * green / cycle),
                        1e-9, file + " 방향별 균일지체");
                }
            }
            var sharedMultiWindow = sharedTimed with
            {
                Stages = [.. sharedTimed.Stages, new SignalStage { Green = 18, Yellow = 3, AllRed = 1 }],
                FiveLegGeometry = sharedTimed.FiveLegGeometry with { Phases = [.. sixGeometry.Phases, sharedPhase] },
            };
            var sharedTwoWindows = SignalAnalysis.Calculate(sharedMultiWindow).Approaches[0].Groups.Single(group => group.ThroughRoutes == bothRoutes);
            Near(sharedTwoWindows.Green, 35.4, 1e-9, "공용차로의 두 공통 녹색을 합산");
            Near(sharedTwoWindows.Capacity, 2200 * 35.4 / 220, 1e-9, "공용차로의 복수 녹색 용량");
            var sharedUniform = (174.3 * 174.3 + 10.3 * 10.3) / (2 * 220) * 2200 / (2200 - 134);
            Near(sharedTwoWindows.UniformDelay, sharedUniform, 1e-9, "공동 녹색마다 대기열이 해소되는 경우의 균일지체");
            Near(sharedTwoWindows.Demand, timedSharedLane.Demand, 1e-9, "복수 공동 녹색의 수요 보존");
            Console.WriteLine($"제8장 동일 녹색 분기 공용차로 · 수요 {timedSharedLane.Demand:F0} · 녹색 {timedSharedLane.Green:F1}/{sharedTwoWindows.Green:F1}초 · 용량 {timedSharedLane.Capacity:F2}/{sharedTwoWindows.Capacity:F2}pcph");
            var branchPhase = new SignalFilePhase(7, 1, false, false, SignalThroughRoutes.Left);
            var branchStage = new SignalStage { Green = 18, Yellow = 3, AllRed = 1 };
            var standalone = branched with
            {
                Stages = [.. branched.Stages, branchStage],
                FiveLegGeometry = branched.FiveLegGeometry with { Phases = [.. sixGeometry.Phases, branchPhase] },
            };
            SignalFiles.Write(branchProject, standalone);
            var standaloneCopy = SignalFiles.Read(branchProject);
            var standaloneExchange = Path.Combine(sixSave.FullName, "branch-separate-phase.khcs");
            SignalFiles.WriteOfficial(standaloneExchange, standaloneCopy);
            var standaloneReopened = SignalFiles.Read(standaloneExchange);
            Check(standaloneReopened.FiveLegGeometry!.Phases[^1] == branchPhase && standaloneReopened.Stages[^1].Green == 18,
                "6지 분기 전용 현시 KHCS 교환");
            Check(standaloneCopy.FiveLegGeometry!.Phases[^1] == branchPhase && standaloneCopy.Stages[^1].Permissions.Count == 0,
                "6지 분기 전용 현시와 허용 이동 저장·재열기");
            var standaloneResult = SignalAnalysis.Calculate(standaloneCopy);
            var standaloneGroups = standaloneResult.Approaches[0].Groups;
            var standaloneLeft = standaloneGroups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
            var standaloneCapacity = 2200 * .965 * 17.7 / 220;
            Check(standaloneResult.Cycle == 220 && standaloneResult.Volume == branchResult.Volume, "6지 분기 전용 현시 주기 합산과 수요 보존");
            Near(standaloneLeft.Green, 17.7, 1e-9, "6지 왼쪽 분기 전용 현시 유효녹색");
            Near(standaloneLeft.Capacity, standaloneCapacity, 1e-9, "6지 왼쪽 분기 전용 현시 용량");
            Near(standaloneLeft.UniformDelay, .5 * 220 * Math.Pow(1 - 17.7 / 220, 2) / (1 - 59 / standaloneCapacity * 17.7 / 220),
                1e-9, "6지 왼쪽 분기 전용 현시 균일지체");
            Near(standaloneGroups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Main).Capacity, 2200 * 29.7 / 220,
                1e-9, "6지 주 직진의 본 현시 용량");
            var standaloneBoth = standaloneCopy with
            {
                FiveLegGeometry = standaloneCopy.FiveLegGeometry with
                {
                    Phases = [.. sixGeometry.Phases, branchPhase with { BranchOnly = SignalThroughRoutes.Left | SignalThroughRoutes.Right }],
                },
            };
            Near(SignalAnalysis.Calculate(standaloneBoth).Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Green,
                17.7, 1e-9, "6지 두 분기에 같은 전용 현시");
            var concurrent = standaloneCopy with
            {
                Approaches = standaloneCopy.Approaches.Select((approach, index) => index switch
                {
                    1 or 3 => approach with
                    {
                        BranchDemand = new(new(80), new()),
                        Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)],
                    },
                    4 => approach with
                    {
                        BranchDemand = new(new(), new(80)),
                        Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)],
                    },
                    _ => approach,
                }).ToArray(),
                FiveLegGeometry = standaloneCopy.FiveLegGeometry with
                {
                    Branches = [..standaloneCopy.FiveLegGeometry.Branches, new(2, 3, true, false), new(4, 3, true, false), new(5, 3, false, true)],
                    Phases = [..sixGeometry.Phases, branchPhase with { ConcurrentBranch = new(4, SignalThroughRoutes.Left) }],
                },
            };
            SignalFiles.Write(branchProject, concurrent);
            var concurrentCopy = SignalFiles.Read(branchProject);
            Check(concurrentCopy.FiveLegGeometry!.Phases[^1].ConcurrentBranch == new SignalBranchPhasePermission(4, SignalThroughRoutes.Left),
                "6지 동시 분기 접근로·허용 이동의 저장·재열기");
            var concurrentResult = SignalAnalysis.Calculate(concurrentCopy);
            var concurrentlyServed = concurrentResult.Approaches[3].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
            Check(concurrentResult.Cycle == 220 && concurrentlyServed.Lanes.SequenceEqual(new[] { 3 }), "6지 분기 두 곳의 공통 현시와 전용차로");
            Near(concurrentResult.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left).Capacity,
                standaloneCapacity, 1e-9, "6지 기존 분기 용량 유지");
            var concurrentCapacity = 2200 * 17.7 / 220;
            Near(concurrentlyServed.Capacity, concurrentCapacity, 1e-9, "6지 동시 분기의 유효녹색 용량");
            Near(concurrentlyServed.Demand, 80, 1e-9, "6지 동시 분기 수요");
            Near(concurrentlyServed.UniformDelay, .5 * 220 * Math.Pow(1 - 17.7 / 220, 2) / (1 - 80 / concurrentCapacity * 17.7 / 220),
                1e-9, "6지 동시 분기의 균일지체");
            var mixedCrossing = concurrent with
            {
                FiveLegGeometry = concurrent.FiveLegGeometry! with
                {
                    Phases = [sixGeometry.Phases[0] with { ConcurrentBranch = new(5, SignalThroughRoutes.Right) },
                        .. sixGeometry.Phases.Skip(1), branchPhase],
                },
            };
            try
            {
                SignalAnalysis.Calculate(mixedCrossing);
                throw new InvalidOperationException("6지 본 현시 직진과 교차하는 분기의 편람 계산을 허용했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("직진(1→4)", StringComparison.Ordinal) &&
                error.Message.Contains("직진(우)(5→3)가 교차합니다", StringComparison.Ordinal)) { }
            var mixedWithClosedExit = mixedCrossing with
            {
                FiveLegGeometry = mixedCrossing.FiveLegGeometry! with
                {
                    Legs = sixGeometry.Legs.Select(leg => leg.Id == 3 ? leg with { HasExit = false } : leg).ToArray(),
                },
                Stages = [mixedCrossing.Stages[0] with { ConcurrentRightWindows = [new(6, 12)] }, .. mixedCrossing.Stages.Skip(1)],
                Approaches = mixedCrossing.Approaches.Select((approach, index) => index switch
                {
                    0 => approach with { BranchDemand = approach.BranchDemand! with { Left = new() } },
                    1 => approach with { Left = new() },
                    3 => approach with { Right = new() },
                    4 => approach with { BranchDemand = approach.BranchDemand! with { Right = new() } },
                    5 => approach with { Through = new() },
                    _ => approach,
                }).ToArray(),
            };
            var noConcurrentPath = mixedWithClosedExit with
            {
                FiveLegGeometry = mixedWithClosedExit.FiveLegGeometry with
                {
                    Phases = [sixGeometry.Phases[0], .. mixedWithClosedExit.FiveLegGeometry.Phases.Skip(1)],
                },
                Stages = [mixedWithClosedExit.Stages[0] with { ConcurrentRightWindows = null }, .. mixedWithClosedExit.Stages.Skip(1)],
            };
            SignalFiles.Write(branchProject, mixedWithClosedExit);
            var closedConcurrentReopened = SignalFiles.Read(branchProject);
            var closedConcurrentResult = SignalAnalysis.Calculate(closedConcurrentReopened);
            var noConcurrentResult = SignalAnalysis.Calculate(noConcurrentPath);
            Near(closedConcurrentResult.Delay, noConcurrentResult.Delay!.Value, 1e-9, "닫힌 진출로의 동시 분기를 제외한 지체");
            Check(closedConcurrentResult.ImportedMovementResults!.SequenceEqual(noConcurrentResult.ImportedMovementResults!) &&
                closedConcurrentResult.Cycle == noConcurrentResult.Cycle && closedConcurrentResult.Los == noConcurrentResult.Los,
                "닫힌 진출로의 동시 분기를 제외한 이동류 원시값, 주기와 서비스수준");
            var closedConcurrentExchange = Path.Combine(sixSave.FullName, "closed-concurrent-branch.khcs");
            SignalFiles.WriteOfficial(closedConcurrentExchange, closedConcurrentReopened);
            var exchangedClosedConcurrent = SignalFiles.Read(closedConcurrentExchange);
            Check(exchangedClosedConcurrent.FiveLegGeometry!.Legs.Any(leg => leg is { Id: 3, HasExit: false }) &&
                exchangedClosedConcurrent.FiveLegGeometry.Phases[0].ConcurrentBranch == new SignalBranchPhasePermission(5, SignalThroughRoutes.Right) &&
                exchangedClosedConcurrent.Stages[0].ConcurrentRightWindows?.SequenceEqual([new(6, 12)]) == true,
                "닫힌 진출로의 동시 분기 설정과 녹색의 KHCS 교환");
            try
            {
                SignalAnalysis.Calculate(closedConcurrentReopened with
                {
                    FiveLegGeometry = closedConcurrentReopened.FiveLegGeometry! with { Legs = sixGeometry.Legs },
                });
                throw new InvalidOperationException("갈래를 다시 열었을 때 동시 분기의 상충을 확인하지 않았습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("직진(우)(5→3)가 교차합니다", StringComparison.Ordinal)) { }
            var closedAndOpenBranches = closedConcurrentReopened with
            {
                FiveLegGeometry = closedConcurrentReopened.FiveLegGeometry! with
                {
                    Phases = [closedConcurrentReopened.FiveLegGeometry.Phases[0] with
                    {
                        AdditionalConcurrentBranches = [new(4, SignalThroughRoutes.Left)],
                    }, .. closedConcurrentReopened.FiveLegGeometry.Phases.Skip(1)],
                },
            };
            try
            {
                SignalAnalysis.Calculate(closedAndOpenBranches);
                throw new InvalidOperationException("닫힌 분기와 함께 설정된 열린 분기의 상충을 확인하지 않았습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("직진(좌)(4→6)가 갈래를 공유합니다", StringComparison.Ordinal)) { }
            var separateMixedPaths = six with
            {
                Approaches = six.Approaches.Select((approach, index) => approach with
                {
                    ProhibitRightOnRed = true, RightTiming = null,
                    Left = index == 0 ? new(40) : new(),
                    Through = new(),
                    Right = index == 0 ? new(20) : new(),
                    BranchDemand = index == 2 ? new(new(80), new()) : null,
                    Lanes = index == 2 ? [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)] : approach.Lanes,
                }).ToArray(),
                FiveLegGeometry = sixGeometry with
                {
                    Legs = sixGeometry.Legs.Select(leg => leg.Id == 4 ? leg with { HasExit = false } : leg).ToArray(),
                    Branches = [new(3, 3, true, false)],
                    Phases = [sixGeometry.Phases[0] with { ConcurrentBranch = new(3, SignalThroughRoutes.Left) }, .. sixGeometry.Phases.Skip(1)],
                },
                Stages = [six.Stages[0] with { ConcurrentLeftWindows = [new(5, 18)] }, .. six.Stages.Skip(1)],
            };
            SignalFiles.Write(branchProject, separateMixedPaths);
            var reopenedMixedPaths = SignalFiles.Read(branchProject);
            var separateMixedResult = SignalAnalysis.Calculate(reopenedMixedPaths);
            var separateBranch = separateMixedResult.Approaches[2].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
            Check(separateMixedResult.Cycle == 198 && separateBranch.Lanes.SequenceEqual(new[] { 3 }),
                "상충 없는 동시 분기의 차로와 주기");
            Near(separateBranch.Demand, 80, 1e-9, "상충 없는 동시 분기 수요");
            Near(separateBranch.Green, 17.7, 1e-9, "상충 없는 동시 분기 유효녹색");
            Near(separateBranch.Capacity, 2200 * 17.7 / 198, 1e-9, "상충 없는 동시 분기의 차로 용량");
            Near(separateBranch.UniformDelay, 99 * Math.Pow(1 - 17.7 / 198, 2) / (1 - 80d / 2200), 1e-9,
                "상충 없는 동시 분기의 균일지체");
            Check(separateMixedResult.Approaches[0].Groups.Any(group => group.Turns == SignalTurn.Left && group.Demand == 40) &&
                separateMixedResult.Approaches[0].Groups.Any(group => group.Turns == SignalTurn.Right && group.Demand == 20),
                "본 현시의 보호 좌회전·녹색 우회전 수요 유지");
            var openExitMixedPaths = separateMixedPaths with
            {
                FiveLegGeometry = separateMixedPaths.FiveLegGeometry! with { Legs = sixGeometry.Legs },
                Approaches = [separateMixedPaths.Approaches[0] with { Lanes = [new(SignalTurn.Left), new(SignalTurn.Right)] },
                    .. separateMixedPaths.Approaches.Skip(1)],
            };
            SignalFiles.Write(branchProject, openExitMixedPaths);
            var openExitSaved = SignalFiles.Read(branchProject);
            var openExitExchange = Path.Combine(sixSave.FullName, "mixed-without-main-through-lane.khcs");
            SignalFiles.WriteOfficial(openExitExchange, openExitSaved);
            var openExitReopened = SignalFiles.Read(openExitExchange);
            var openExitBranch = SignalAnalysis.Calculate(openExitSaved).Approaches[2].Groups
                .Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
            Check(openExitReopened.FiveLegGeometry!.Legs.All(leg => leg.HasExit) &&
                openExitReopened.Stages[0].For(openExitReopened.Approaches[0].Direction).HasFlag(SignalTurn.Through) &&
                openExitReopened.Approaches[0].Lanes.All(lane => !lane.Turns.HasFlag(SignalTurn.Through)),
                "직진 노면표시가 없는 본 현시의 KHCS 진출로·현시·차로 입력 왕복");
            Near(openExitBranch.Capacity, 2200 * 17.7 / 198, 1e-9, "실제 진입 차로가 있는 동시 분기 용량");
            try
            {
                SignalAnalysis.Calculate(openExitReopened with { Approaches = separateMixedPaths.Approaches });
                throw new InvalidOperationException("수요가 0인 직진 차로의 동시 현시 상충 검사를 건너뛰었습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("직진(1→4)", StringComparison.Ordinal) &&
                error.Message.Contains("직진(좌)(3→5)가 교차합니다", StringComparison.Ordinal)) { }
            var reopenedMixedExchange = Path.Combine(sixSave.FullName, "separate-mixed-paths.khcs");
            SignalFiles.WriteOfficial(reopenedMixedExchange, reopenedMixedPaths);
            var importedMixedPaths = SignalFiles.Read(reopenedMixedExchange);
            Check(importedMixedPaths.Stages[0].ConcurrentLeftWindows?.SequenceEqual([new(5, 18)]) == true &&
                importedMixedPaths.FiveLegGeometry!.Legs.Single(leg => leg.Id == 4).HasExit == false,
                "상충 없는 동시 분기의 KHCS 녹색과 진출 제한 왕복");
            var branchOnlyThrough = separateMixedPaths with
            {
                Approaches = separateMixedPaths.Approaches.Select((approach, index) => index == 0
                    ? approach with { BranchDemand = new(new(50), new()) } : approach).ToArray(),
                Stages = [separateMixedPaths.Stages[0] with
                {
                    ThroughLeftWindow = new(0, 6),
                    ConcurrentLeftWindows = [new(8, 18)],
                }, .. separateMixedPaths.Stages.Skip(1)],
                FiveLegGeometry = separateMixedPaths.FiveLegGeometry! with
                {
                    Legs = sixGeometry.Legs, Branches = [new(1, 2, true, false), new(3, 3, true, false)], Movements = [],
                },
            };
            SignalFiles.Write(branchProject, branchOnlyThrough);
            var branchOnlyReopened = SignalFiles.Read(branchProject);
            SignalFiles.WriteOfficial(reopenedMixedExchange, branchOnlyReopened);
            var branchOnlyImported = SignalFiles.Read(reopenedMixedExchange);
            var timingFromExchange = branchOnlyImported with { Approaches = branchOnlyReopened.Approaches };
            Check(branchOnlyImported.FiveLegGeometry!.Movements.Any(row => row is { From: 1, To: 3, Kind: "TL", Cars: 50 }) &&
                branchOnlyImported.FiveLegGeometry.Movements.Any(row => row is { From: 3, To: 5, Kind: "TL", Cars: 80 }),
                "두 분기의 기종점 교통량 저장");
            foreach (var reopened in new[] { branchOnlyReopened, timingFromExchange })
            {
                var result = SignalAnalysis.Calculate(reopened);
                var movements = result.ImportedMovementResults!;
                Check(!movements.Any(row => row is { ApproachId: 1, Code: "THOG", Capacity: > 0 }),
                    "허용 차로 없는 주 직진에는 용량이 없음");
                Near(movements.Single(row => row is { ApproachId: 1, Code: "THLOG" }).Capacity,
                    2200 * 5.7 / 198, 1e-9, "본 접근로의 직진 분기 용량");
                Near(movements.Single(row => row is { ApproachId: 3, Code: "THLOG" }).Capacity,
                    2200 * 17.7 / 198, 1e-9, "다른 접근로의 동시 직진 분기 용량");
            }
            try
            {
                SignalAnalysis.Calculate(branchOnlyThrough with
                {
                    Stages = [branchOnlyThrough.Stages[0] with { ConcurrentLeftWindows = [new(7.9, 18)] },
                        .. branchOnlyThrough.Stages.Skip(1)],
                });
                throw new InvalidOperationException("주 직진이 없어도 배정된 두 직진 분기의 상충을 검사해야 합니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("같은 갈래를 진입과 진출에 사용합니다", StringComparison.Ordinal) &&
                error.Message.Contains("(1→3)", StringComparison.Ordinal) && error.Message.Contains("(3→5)", StringComparison.Ordinal)) { }
            var mainLaneOptions = new[]
            {
                branchOnlyThrough with { FiveLegGeometry = branchOnlyThrough.FiveLegGeometry! with
                {
                    Branches = [new(1, 2, true, false, Main: true), new(3, 3, true, false)],
                } },
                branchOnlyThrough with { Approaches = branchOnlyThrough.Approaches.Select((approach, index) => index == 0
                    ? approach with { Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right)] }
                    : approach).ToArray() },
                branchOnlyThrough with { Approaches = branchOnlyThrough.Approaches.Select((approach, index) => index == 0
                    ? approach with { Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)] }
                    : approach).ToArray() },
            };
            foreach (var withMainLane in mainLaneOptions)
            {
                try
                {
                    SignalAnalysis.Calculate(withMainLane);
                    throw new InvalidOperationException("주 직진 차로에 현재 수요가 0인 경우에도 열린 이동 경로를 검사해야 합니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("직진(1→4)", StringComparison.Ordinal) &&
                    error.Message.Contains("직진(좌)(3→5)가 교차합니다", StringComparison.Ordinal)) { }
            }
            try
            {
                SignalAnalysis.Calculate(separateMixedPaths with { FiveLegGeometry = separateMixedPaths.FiveLegGeometry! with { Legs = sixGeometry.Legs } });
                throw new InvalidOperationException("본 현시의 직진을 다시 열었을 때 교차하는 분기를 허용했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("직진(좌)(3→5)가 교차합니다", StringComparison.Ordinal)) { }
            var rightOnRedApproaches = reopenedMixedPaths.Approaches.Select((approach, index) => index == 0
                ? approach with { ProhibitRightOnRed = false, RightTiming = new(33, 15) } : approach).ToArray();
            var rightOnRedPlan = reopenedMixedPaths with { Approaches = rightOnRedApproaches };
            var separateRightOnRed = SignalAnalysis.Calculate(rightOnRedPlan);
            var rightOnRedMovement = separateRightOnRed.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == "RTOR");
            Check(rightOnRedMovement.Demand > 0 && rightOnRedMovement.Capacity > 0, "상충 없는 본 현시 접근로의 적색 우회전 계산");
            Near(separateRightOnRed.Approaches[2].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left).Capacity,
                separateBranch.Capacity, 1e-9, "비상충 우회전 조건에서 분기 용량 보존");

            foreach (var (pedestrianGreen, expectedConflict) in new[] { (33d, false), (32.9, true) })
            {
                var crossingPlan = reopenedMixedPaths with
                {
                    Approaches = reopenedMixedPaths.Approaches.Select((approach, index) => index == 2
                        ? approach with { ProhibitRightOnRed = false, RightTiming = new(197, pedestrianGreen), Right = new(20) } : approach).ToArray(),
                };
                try
                {
                    var crossingResult = SignalAnalysis.Calculate(crossingPlan);
                    Check(!expectedConflict && crossingResult.ImportedMovementResults!.Any(row =>
                        row is { ApproachId: 3, Code: "RTOR", Demand: > 0 }),
                        "주기 경계를 넘는 보행녹색이 겹치는 우회전을 막는 경우의 계산");
                }
                catch (InvalidDataException error) when (expectedConflict && error.Message.Contains("우회전(3→2)", StringComparison.Ordinal) &&
                    error.Message.Contains("보호 좌회전(1→2)가 갈래를 공유합니다", StringComparison.Ordinal)) { }
            }
            var optimizableCrosswalk = rightOnRedPlan with
            {
                Stages = rightOnRedPlan.Stages.Select(stage => stage with { MinimumGreen = 5 }).ToArray(),
            };
            var fixedCrosswalk = SignalAnalysis.Optimize(optimizableCrosswalk);
            Check(!fixedCrosswalk.Input.Stages.Select(stage => stage.Green).SequenceEqual(optimizableCrosswalk.Stages.Select(stage => stage.Green)),
                "보행녹색을 포함한 고정 주기에서 적용 가능한 배분");
            CheckCrosswalkTiming(fixedCrosswalk, 198);
            var crosswalkCycles = SignalAnalysis.OptimizeRange(optimizableCrosswalk, 188, 198, 5);
            Check(crosswalkCycles.All(trial => trial.Timing.RequestedCycleFound), "보행녹색을 보존한 188~198초 주기 탐색");
            foreach (var trial in crosswalkCycles) CheckCrosswalkTiming(trial.Timing, (double)trial.Cycle);
            var insufficientCrosswalkCycle = SignalAnalysis.Optimize(optimizableCrosswalk, null, null, 66);
            Check(insufficientCrosswalkCycle is { RequestedCycleFound: false, UnavailableReason: not null } &&
                ReferenceEquals(insufficientCrosswalkCycle.Input, optimizableCrosswalk),
                "보행녹색을 유지할 수 없는 주기는 원안을 보존하고 제외");

            void CheckCrosswalkTiming(SignalTimingResult timing, double expectedCycle)
            {
                var crossing = timing.Input.Approaches[0].RightTiming!;
                var nextGreen = timing.Input.Stages[0].Green + timing.Input.Stages[0].Yellow + timing.Input.Stages[0].AllRed;
                Near(crossing.PedestrianGreenStart, nextGreen, 1e-9, "원래 신호 구간에 맞춰 이동한 보행녹색 시작");
                Near(crossing.PedestrianGreenDuration, 15, 1e-9, "최적화에서 입력 보행녹색 시간 보존");
                Check(timing.Input.Stages[1].Green >= 15, "보행녹색이 같은 현시 녹색에 포함");
                var result = SignalAnalysis.Calculate(timing.Input);
                Near(result.Cycle, expectedCycle, 1e-9, "보행녹색 포함 검토 주기");
                Near(result.Delay, timing.Candidate.Delay!.Value, 1e-9, "보행녹색 포함 최적화 후보 재계산");
            }
            var wrapCrosswalkPlan = optimizableCrosswalk with
            {
                Approaches = optimizableCrosswalk.Approaches.Select((approach, index) => index == 2
                    ? approach with { ProhibitRightOnRed = false, RightTiming = new(197, 33), Right = new(20) } : approach).ToArray(),
            };
            var wrapCrosswalkTiming = SignalAnalysis.Optimize(wrapCrosswalkPlan, null, null, 193);
            Check(wrapCrosswalkTiming.RequestedCycleFound, "주기 경계를 넘는 보행녹색으로 193초 주기 탐색");
            SignalFiles.Write(branchProject, wrapCrosswalkTiming.Input);
            var savedWrapCrosswalk = SignalFiles.Read(branchProject);
            Near(savedWrapCrosswalk.Approaches[2].RightTiming!.PedestrianGreenStart, 192, 1e-9,
                "주기 경계를 넘는 보행녹색 시작");
            Near(savedWrapCrosswalk.Approaches[2].RightTiming!.PedestrianGreenDuration, 33, 1e-9,
                "주기 경계를 넘는 보행녹색 지속시간");
            Near(SignalAnalysis.Calculate(savedWrapCrosswalk).Delay, wrapCrosswalkTiming.Candidate.Delay!.Value, 1e-9,
                "주기 경계를 넘는 보행녹색 최적화 후보의 저장·재열기");
            Console.WriteLine("제8장 보행녹색 포함 편람 최적화 · 지속시간·동시 현시·후보 재계산 검증");
            Console.WriteLine("제8장 동시 분기의 적색 우회전 · 별개 경로와 보행녹색의 주기 경계 검증");
            Console.WriteLine("제8장 6지 비상충 본 현시와 동시 분기 · 수계산·파일 교환과 재개방 상충 검증");
            Console.WriteLine("제8장 닫힌 진출로의 동시 분기 · 편람 계산·KHCS 교환·진출 재개 상충 검증");
            foreach (var conflicting in new[] { new SignalBranchPhasePermission(2, SignalThroughRoutes.Left),
                new SignalBranchPhasePermission(5, SignalThroughRoutes.Right), new SignalBranchPhasePermission(1, SignalThroughRoutes.Left) })
            {
                try
                {
                    SignalAnalysis.Calculate(concurrent with
                    {
                        FiveLegGeometry = concurrent.FiveLegGeometry with { Phases = [..sixGeometry.Phases, branchPhase with { ConcurrentBranch = conflicting }] },
                    });
                    throw new Exception("6지 경로 교차·공유 진출로·같은 접근로의 중복 사용 허용");
                }
                catch (InvalidDataException) { }
            }
            foreach (var (origin, route) in new[] { (2, SignalThroughRoutes.Left), (5, SignalThroughRoutes.Right) })
            {
                var phase = branchPhase with { ConcurrentBranch = new(origin, route) };
                var clearanceBoundary = branchStage with
                {
                    ThroughLeftWindow = new(0, 6),
                    ConcurrentLeftWindows = route == SignalThroughRoutes.Left ? [new(8, 10)] : null,
                    ConcurrentRightWindows = route == SignalThroughRoutes.Right ? [new(8, 10)] : null,
                };
                var separated = concurrent with
                {
                    FiveLegGeometry = concurrent.FiveLegGeometry with { Phases = [.. sixGeometry.Phases, phase] },
                    Stages = [.. six.Stages, clearanceBoundary],
                };
                SignalFiles.Write(branchProject, separated);
                var before = SignalFiles.Read(branchProject);
                var result = SignalAnalysis.Calculate(before);
                Check(result.Cycle == 220, "시간이 분리된 두 분기의 신호 주기");
                var ownerGroup = result.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
                var concurrentGroup = result.Approaches[origin - 1].Groups.Single(group => group.ThroughRoutes == route);
                Near(ownerGroup.Green, 5.7, 1e-9, "교차 또는 공통 진출로 기준 접근로 유효녹색");
                Near(ownerGroup.Capacity, 2200 * .965 * 5.7 / 220, 1e-9, "교차 또는 공통 진출로 기준 접근로 용량");
                Near(concurrentGroup.Green, 9.7, 1e-9, "시간이 분리된 다른 접근로의 유효녹색");
                Near(concurrentGroup.Capacity, 2200 * 9.7 / 220, 1e-9, "시간이 분리된 다른 접근로의 용량");
                Near(concurrentGroup.UniformDelay, .5 * 220 * Math.Pow(1 - 9.7 / 220, 2) / (1 - 80d / 2200),
                    1e-9, "시간이 분리된 다른 접근로의 균일지체");

                var tooEarly = clearanceBoundary with
                {
                    ConcurrentLeftWindows = route == SignalThroughRoutes.Left ? [new(7.9, 10)] : null,
                    ConcurrentRightWindows = route == SignalThroughRoutes.Right ? [new(7.9, 10)] : null,
                };
                try
                {
                    SignalAnalysis.Calculate(before with { Stages = [.. six.Stages, tooEarly] });
                    throw new InvalidOperationException("진입연장과 겹치는 분기 경로를 허용했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains(route == SignalThroughRoutes.Left
                    ? "분기 경로가 교차합니다" : "두 이동의 진출로는 3번입니다", StringComparison.Ordinal)) { }
            }
            var sharedExit = concurrent.FiveLegGeometry! with
            {
                Phases = [.. sixGeometry.Phases, branchPhase with { ConcurrentBranch = new(5, SignalThroughRoutes.Right) }],
            };
            var guideMoves = sharedExit.GuideMovements(concurrent);
            var firstGuideMove = guideMoves.Single(move => move.From == 1 && move.Kind == "TL");
            var secondGuideMove = guideMoves.Single(move => move.From == 5 && move.Kind == "TR");
            Check(firstGuideMove.To == 3 && secondGuideMove.To == 3, "유도선 후보의 실제 분기 진출로");
            var firstGuide = new SignalGuidePath(firstGuideMove, 1, []);
            var endpoints = firstGuide.Points().ToArray();
            firstGuide = firstGuide with { Bends = [new((endpoints[0].X + endpoints[1].X) / 2, (endpoints[0].Y + endpoints[1].Y) / 2)] };
            var secondGuide = new SignalGuidePath(secondGuideMove, 2, []);
            var guides = concurrent with { FiveLegGeometry = sharedExit with { GuidePaths = [firstGuide, secondGuide] } };
            SignalFiles.Write(branchProject, guides);
            var recoveredGuides = SignalFiles.Read(branchProject);
            var reopenedGuides = recoveredGuides.FiveLegGeometry!.GuidePaths!;
            Check(reopenedGuides.Count == 2 && reopenedGuides[0].Movement == firstGuideMove &&
                reopenedGuides[0].Bends.SequenceEqual(firstGuide.Bends) && reopenedGuides[1].ToLane == 2, "유도선 경로와 차로 연결 저장·재열기");
            var guideResult = SignalAnalysis.Calculate(recoveredGuides);
            Near(guideResult.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left).Capacity,
                2200 * .965 * 17.7 / 220, 1e-9, "유도선으로 분리된 첫 분기의 용량");
            Near(guideResult.Approaches[4].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Capacity,
                2200 * 17.7 / 220, 1e-9, "유도선으로 분리된 두 번째 분기의 용량");

            foreach (var (paths, reason) in new (SignalGuidePath[], string)[]
            {
                ([firstGuide], "두 이동의 진출로는 3번입니다"),
                ([firstGuide, secondGuide with { ToLane = 1 }], "입력한 유도선"),
                ([firstGuide with { ToLane = 2, Bends = [] }, secondGuide with { ToLane = 1 }], "입력한 유도선"),
                ([firstGuide with { Movement = firstGuideMove with { FromClock = 1 } }, secondGuide], "현재 방위·노면표시"),
            })
            {
                try
                {
                    _ = SignalAnalysis.Calculate(guides with { FiveLegGeometry = sharedExit with { GuidePaths = paths } });
                    throw new InvalidOperationException("유도선 미입력·교차·합류 또는 변경된 방위의 상충 판정 실패");
                }
                catch (InvalidDataException error) when (error.Message.Contains(reason, StringComparison.Ordinal)) { }
            }
            try
            {
                SignalFiles.WriteOfficial(standaloneExchange, guides);
                throw new InvalidOperationException("차로별 유도선이 누락되는 KHCS 내보내기를 허용했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("차로별 유도선 저장 항목", StringComparison.Ordinal)) { }
            Console.WriteLine("제8장 공통 진출로 수동 유도선 · 저장·재열기, 분리 용량, 교차·합류·미입력 검증");

            var newFive = SignalFiveLegGeometry.NewSingleApproachPlan();
            newFive = newFive with { Approaches = newFive.Approaches.Select(approach => approach with { Through = new(200) }).ToArray() };
            foreach (var basePlan in new[] { newFive, six })
            foreach (var (firstIndex, nextIndex) in new[] { (0, 1), (basePlan.Stages.Count - 1, 0) })
            {
                var geometry = basePlan.FiveLegGeometry!;
                var firstPhase = geometry.Phases[firstIndex];
                var nextPhase = geometry.Phases[nextIndex];
                var mainMoves = geometry.GuideMovements(basePlan);
                var firstMain = mainMoves.First(move => move.From == firstPhase.From && move.Kind == "T");
                var nextMain = mainMoves.First(move => move.From == nextPhase.From && move.Kind == "T");
                var protectedGuides = basePlan with
                {
                    FiveLegGeometry = geometry with { GuidePaths = [new(firstMain, 1, [new(0, 0)]), new(nextMain, 1, [new(0, 0)])] },
                    Approaches = basePlan.Approaches.Select(approach => approach.RightTiming is not null && !approach.DedicatedRightSignal
                        ? approach with { RightTiming = null, ProhibitRightOnRed = true } : approach).ToArray(),
                    Stages = basePlan.Stages.Select((stage, index) => index == firstIndex ? stage with { Yellow = basePlan.Extension, AllRed = 0 } : stage).ToArray(),
                };
                SignalFiles.Write(branchProject, protectedGuides);
                var reopened = SignalFiles.Read(branchProject);
                Check(SignalAnalysis.Calculate(reopened).Delay.HasValue, "유도선이 교차해도 현시가 분리된 본 현시 계산");
                try
                {
                    _ = SignalAnalysis.Calculate(reopened with
                    {
                        Stages = reopened.Stages.Select((stage, index) => index == firstIndex ? stage with { Yellow = basePlan.Extension - .1 } : stage).ToArray(),
                    });
                    throw new InvalidOperationException("현시 경계의 보호 이동류 유도선 교차를 허용했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("보호 이동 직진", StringComparison.Ordinal) &&
                    error.Message.Contains("입력한 유도선", StringComparison.Ordinal) &&
                    error.Message.Contains($"{firstIndex + 1}현시", StringComparison.Ordinal) &&
                    error.Message.Contains($"{nextIndex + 1}현시", StringComparison.Ordinal)) { }
            }
            Console.WriteLine("제8장 보호 이동류 수동 유도선 · 인접 현시와 주기 경계의 진입연장 상충 검증");

            foreach (var legCount in new[] { 5, 6 })
            {
                var basePlan = SignalFiveLegGeometry.NewSingleApproachPlan(legCount);
                var geometry = basePlan.FiveLegGeometry!;
                var input = basePlan with
                {
                    Approaches = basePlan.Approaches.Select((approach, index) => approach with
                    {
                        Through = new(200), ProhibitRightOnRed = true, RightTiming = null,
                        Lanes = index == 0 ? [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right)]
                            : approach.Lanes,
                    }).ToArray(),
                };
                var candidates = geometry.GuideMovements(input).Where(move => move.From == 1).ToArray();
                var inner = new SignalGuidePath(candidates.Single(move => move is { FromLane: 2, Kind: "T" }), 1, []);
                var outer = new SignalGuidePath(candidates.Single(move => move is { FromLane: 3, Kind: "T" }), 2, []);
                var outerRightGuide = new SignalGuidePath(candidates.Single(move => move is { FromLane: 3, Kind: "R" }), 1, [new(0, 0)]);
                SignalInput WithPaths(params SignalGuidePath[] paths) => input with { FiveLegGeometry = geometry with { GuidePaths = paths } };

                SignalFiles.Write(branchProject, WithPaths(inner, outer));
                Check(SignalAnalysis.Calculate(SignalFiles.Read(branchProject)).Delay.HasValue, "같은 접근로 직진 차로의 평행 유도선 계산");
                Check(SignalAnalysis.Calculate(WithPaths(outer with { Bends = [new(0, 0)] }, outerRightGuide)).Delay.HasValue,
                    "같은 진입 차로의 직진과 우회전 유도선은 함께 지정 가능");
                foreach (var conflict in new[]
                {
                    WithPaths(inner with { ToLane = 2 }, outer with { ToLane = 1 }),
                    WithPaths(inner, outer with { ToLane = 1 }),
                    WithPaths(inner with { Bends = [new(0, 0)] }, outerRightGuide),
                })
                {
                    try
                    {
                        _ = SignalAnalysis.Calculate(conflict);
                        throw new InvalidOperationException("같은 접근로의 다른 진입 차로가 연결된 유도선 상충을 허용했습니다.");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("2차로", StringComparison.Ordinal) &&
                        error.Message.Contains("3차로", StringComparison.Ordinal) && error.Message.Contains("입력한 유도선", StringComparison.Ordinal)) { }
                }
            }
            Console.WriteLine("제8장 5·6지 같은 접근로 수동 유도선 · 평행·공용 진입 차로와 차로 간 교차·합류 검증");

            foreach (var wraps in new[] { false, true })
            {
                var withClearance = AdjacentBranchPhases(2);
                SignalFiles.Write(branchProject, withClearance);
                var recovered = SignalFiles.Read(branchProject);
                var result = SignalAnalysis.Calculate(recovered);
                Check(result.Cycle == 222, "연속 분기 현시의 주기");
                var approach1 = result.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
                var approach2 = result.Approaches[1].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
                Near(approach1.Capacity, 2200 * .965 * 7.7 / 222, 1e-9, "앞 분기 유효녹색 7.7초의 용량");
                Near(approach2.Capacity, 2200 * 9.7 / 222, 1e-9, "뒤 분기 유효녹색 9.7초의 용량");
                try
                {
                    SignalAnalysis.Calculate(AdjacentBranchPhases(1.9));
                    throw new InvalidOperationException("별도 현시의 진입연장이 겹치는 교차 분기를 허용했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("분기 경로가 교차합니다", StringComparison.Ordinal) &&
                    error.Message.Contains("(1→3)", StringComparison.Ordinal) && error.Message.Contains("(2→4)", StringComparison.Ordinal)) { }

                SignalInput AdjacentBranchPhases(double yellow)
                {
                    var outgoing = new SignalStage { Green = 8, Yellow = yellow };
                    var incoming = new SignalStage { Green = 10, Yellow = 3, AllRed = 1 };
                    var nextPhase = new SignalFilePhase(8, 2, false, false, SignalThroughRoutes.Left);
                    SignalStage[] stages = wraps ? [incoming, .. six.Stages, outgoing] : [.. six.Stages, outgoing, incoming];
                    SignalFilePhase[] phases = wraps ? [nextPhase, .. sixGeometry.Phases, branchPhase] : [.. sixGeometry.Phases, branchPhase, nextPhase];
                    var cycle = stages.Sum(stage => stage.Green + stage.Yellow + stage.AllRed);
                    return concurrent with
                    {
                        FiveLegGeometry = concurrent.FiveLegGeometry with { Phases = phases },
                        Stages = stages,
                        Approaches = concurrent.Approaches.Select(approach =>
                        {
                            var throughStage = Array.FindIndex(stages, stage => stage.For(approach.Direction).HasFlag(SignalTurn.Through));
                            var start = (stages.Take(throughStage + 1).Sum(stage => stage.Green + stage.Yellow + stage.AllRed) + 3) % cycle;
                            return approach with { RightTiming = new(start, 12) };
                        }).ToArray(),
                    };
                }
            }
            foreach (var wraps in new[] { false, true })
            foreach (var branchFirst in new[] { false, true })
            {
                var safe = BranchAndMainAtBoundary(2);
                SignalFiles.Write(branchProject, safe);
                var accepted = SignalAnalysis.Calculate(SignalFiles.Read(branchProject));
                var branch = accepted.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
                Near(branch.Capacity, 2200 * .965 * 17.7 / safe.Cycle, 1e-9, "분기와 보호 현시 사이의 진입연장 경계");
                try
                {
                    SignalAnalysis.Calculate(BranchAndMainAtBoundary(1.9));
                    throw new InvalidOperationException("분기와 보호 현시 진입연장이 겹치는 조건을 허용했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("현시 경계에서", StringComparison.Ordinal) &&
                    error.Message.Contains("진입연장과 황색·전적색", StringComparison.Ordinal)) { }

                SignalInput BranchAndMainAtBoundary(double clearance)
                {
                    var order = Enumerable.Range(0, sixGeometry.Phases.Count).ToList();
                    if (wraps)
                    {
                        var rotation = branchFirst ? 1 : 2;
                        order = order.Skip(rotation).Concat(order.Take(rotation)).ToList();
                    }
                    var stages = order.Select(index => six.Stages[index]).ToList();
                    var phases = order.Select(index => sixGeometry.Phases[index]).ToList();
                    var insertAt = wraps ? branchFirst ? stages.Count : 0 : branchFirst ? 1 : 2;
                    stages.Insert(insertAt, branchStage);
                    phases.Insert(insertAt, branchPhase);
                    var outgoing = branchFirst ? insertAt : (insertAt + stages.Count - 1) % stages.Count;
                    stages[outgoing] = stages[outgoing] with { Yellow = clearance, AllRed = 0 };
                    return standaloneCopy with
                    {
                        FiveLegGeometry = standaloneCopy.FiveLegGeometry with { Phases = phases },
                        Stages = stages,
                        Approaches = standaloneCopy.Approaches.Select(approach => approach with
                        {
                            ProhibitRightOnRed = true,
                            RightTiming = null,
                        }).ToArray(),
                    };
                }
            }
            foreach (var wraps in new[] { false, true })
            foreach (var branchFirst in new[] { false, true })
            foreach (var clearance in new[] { 2d, 1.9 })
            {
                // Closing exit 4 removes the through path from leg 1 while keeping entry 4 active.
                // The branch from 4 and the green-only turn from 1 both enter exit 6.
                var phases = new List<SignalFilePhase> { sixGeometry.Phases[0], new(7, 4, false, false, SignalThroughRoutes.Left) };
                var stages = new List<SignalStage> { six.Stages[0], branchStage };
                if (branchFirst)
                {
                    phases.Reverse();
                    stages.Reverse();
                }
                stages[0] = stages[0] with { Yellow = clearance, AllRed = 0 };
                phases.AddRange(sixGeometry.Phases.Skip(1));
                stages.AddRange(six.Stages.Skip(1));
                if (wraps)
                {
                    phases.Add(phases[0]);
                    phases.RemoveAt(0);
                    stages.Add(stages[0]);
                    stages.RemoveAt(0);
                }
                var input = separateMixedPaths with
                {
                    Approaches = separateMixedPaths.Approaches.Select((approach, index) => approach with
                    {
                        BranchDemand = index == 3 ? new(new(80), new()) : null,
                        Lanes = index == 3
                            ? [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)]
                            : six.Approaches[index].Lanes,
                    }).ToArray(),
                    Stages = stages,
                    FiveLegGeometry = separateMixedPaths.FiveLegGeometry! with
                    {
                        Phases = phases, Branches = [new(4, 3, true, false)], Movements = [],
                    },
                };
                var name = $"green-right-branch-{(branchFirst ? "branch-first" : "right-first")}-{(wraps ? "cycle" : "adjacent")}-{(clearance == 2 ? "clear" : "overlap")}.khcs";
                var exchange = Path.Combine(sixSave.FullName, name);
                SignalFiles.Write(branchProject, input);
                var project = SignalFiles.Read(branchProject);
                SignalFiles.WriteOfficial(exchange, project);
                if (args.Length == 1) File.Copy(exchange, Path.Combine(args[0], name), overwrite: true);
                var imported = SignalFiles.Read(exchange);
                var recorded = imported.FiveLegGeometry!.Movements.Single(movement => movement is { From: 4, To: 6, Kind: "TL", Active: true });
                Check(recorded.Cars == 80 && recorded.Heavy == 0, "직진 분기 기종점 수요의 KHCS 교환");
                var importedWithDirectionalDemand = imported with
                {
                    Approaches = imported.Approaches.Select((approach, index) => index == 3
                        ? approach with { BranchDemand = new(new(recorded.Cars, recorded.Heavy), new()) } : approach).ToArray(),
                };
                foreach (var reopened in new[] { project, importedWithDirectionalDemand })
                {
                    try
                    {
                        var result = SignalAnalysis.Calculate(reopened);
                        Check(clearance == 2, "녹색 우회전과 분기가 같은 진출로에 동시에 진입하는 조건을 허용했습니다.");
                        var movements = result.ImportedMovementResults!;
                        double Capacity(int approachId, string code) =>
                            movements.Single(movement => movement.ApproachId == approachId && movement.Code == code).Capacity;
                        Near(Capacity(1, "RTOG"), 2200 / 1.2 * 29.7 / input.Cycle, 1e-9, "녹색 우회전 용량");
                        Near(Capacity(4, "THLOG"), 2200 * 17.7 / input.Cycle, 1e-9, "앞뒤가 분리된 직진 분기 용량");
                    }
                    catch (InvalidDataException error) when (clearance < 2 &&
                        error.Message.Contains("녹색 우회전(1→6)가 현시 경계에서 갈래를 공유합니다", StringComparison.Ordinal)) { }
                }
            }
            foreach (var wraps in new[] { false, true })
            foreach (var explicitGreen in new[] { false, true })
            {
                var safe = MainBranchAtBoundary(2);
                SignalFiles.Write(branchProject, safe);
                var exchange = Path.Combine(sixSave.FullName, $"main-branch-boundary-{wraps}-{explicitGreen}.khcs");
                var saved = SignalFiles.Read(branchProject);
                SignalFiles.WriteOfficial(exchange, saved);
                var reopened = SignalFiles.Read(exchange);
                var stageIndex = wraps ? reopened.Stages.Count - 1 : 0;
                Check(reopened.Stages[stageIndex].ThroughLeftWindow == (explicitGreen ? new SignalBranchWindow(0, 30) : null) &&
                    reopened.FiveLegGeometry!.Branches.Any(mark => mark is { From: 1, Lane: 3, Left: true }),
                    "본 현시 안 분기의 KHCS 녹색 입력 왕복");
                SignalAnalysis.Calculate(reopened);
                var movement = SignalAnalysis.Calculate(saved).Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
                Near(movement.Green, 29.7, 1e-9, "본 현시 안 분기 유효녹색");
                Near(movement.Capacity, 2200 * .965 * 29.7 / safe.Cycle, 1e-9, "본 현시 안 분기 용량");
                var tooShort = MainBranchAtBoundary(1.9);
                SignalFiles.WriteOfficial(exchange, tooShort);
                foreach (var input in new[] { tooShort, SignalFiles.Read(exchange) })
                {
                    try
                    {
                        SignalAnalysis.Calculate(input);
                        throw new InvalidOperationException("본 현시 안 분기와 다음 보호 이동의 시간 중첩을 허용했습니다.");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("접근로 1의 분기와 접근로 2의", StringComparison.Ordinal) &&
                        error.Message.Contains("현시 경계에서 갈래를 공유합니다", StringComparison.Ordinal)) { }
                }

                SignalInput MainBranchAtBoundary(double clearance)
                {
                    var stage = branched.Stages[0] with { Yellow = clearance, AllRed = 0, ThroughLeftWindow = explicitGreen ? new(0, 30) : null };
                    return branched with
                    {
                        Stages = wraps ? [.. branched.Stages.Skip(1), stage] : [stage, .. branched.Stages.Skip(1)],
                        FiveLegGeometry = branched.FiveLegGeometry with
                        {
                            Phases = wraps ? [.. sixGeometry.Phases.Skip(1), sixGeometry.Phases[0]] : sixGeometry.Phases,
                        },
                        Approaches = branched.Approaches.Select(approach => approach with
                        {
                            ProhibitRightOnRed = true,
                            RightTiming = null,
                        }).ToArray(),
                    };
                }
            }
            var optimizableBranch = branched with
            {
                Stages = branched.Stages.Select((stage, index) => index == 0
                    ? stage with { MinimumGreen = 5, Yellow = 0, AllRed = 0, ThroughLeftWindow = new(0, 28) }
                    : stage with { MinimumGreen = 5 }).ToArray(),
                Approaches = branched.Approaches.Select((approach, index) => approach with
                {
                    ProhibitRightOnRed = true, RightTiming = null,
                    Through = index == 0 ? new(15) : new(400),
                    BranchDemand = index == 0 ? new(new(15), new()) : null,
                }).ToArray(),
                FiveLegGeometry = branched.FiveLegGeometry! with { Branches = [new(1, 3, true, false)] },
            };
            var fixedBranchTiming = SignalAnalysis.Optimize(optimizableBranch);
            Check(fixedBranchTiming.Input.Stages[0].Green >= 30 - 1e-8, "최적화 후보가 분기 녹색 끝과 진입연장까지 보존");
            Check(fixedBranchTiming.Input.Stages[0].ThroughLeftWindow == new SignalBranchWindow(0, 28),
                "최적화 후보가 분기 녹색 입력 보존");
            var fixedBranchRechecked = SignalAnalysis.Calculate(fixedBranchTiming.Input);
            Near(fixedBranchRechecked.Delay, fixedBranchTiming.Candidate.Delay!.Value, 1e-9, "최적화 후보의 분석 결과 재현");
            Check(fixedBranchRechecked.ImportedMovementResults!.SequenceEqual(fixedBranchTiming.Candidate.ImportedMovementResults!),
                "편람 최적화 후보의 이동류 원시 결과 재현");
            var branchBounds = SignalAnalysis.OptimizationCycleBounds(optimizableBranch);
            Near(branchBounds.Minimum, 68, 1e-8, "주기 입력의 분기 녹색 종료 시각과 일반 최소 녹색 반영");
            var branchCycles = SignalAnalysis.OptimizeRange(optimizableBranch, 193, 197, 2);
            Check(branchCycles.All(trial => trial.Timing.RequestedCycleFound),
                "분기와 보호 이동이 겹치는 초기 배분에서 다른 현시로 주기 차이를 재배분");
            var tooShortForClearance = SignalAnalysis.OptimizeRange(optimizableBranch, 68, 70, 2);
            Check(tooShortForClearance[0].Timing is { RequestedCycleFound: false, UnavailableReason: not null } &&
                tooShortForClearance[1].Timing.RequestedCycleFound, "현시 조건을 충족하지 못한 주기만 비교에서 제외");
            foreach (var trial in branchCycles.Concat(tooShortForClearance).Where(trial => trial.Timing.RequestedCycleFound))
            {
                var checkedTrial = SignalAnalysis.Calculate(trial.Timing.Input);
                Near(checkedTrial.Cycle, (double)trial.Cycle, 1e-8, "검토 주기의 분석 가능 후보");
                Near(checkedTrial.Delay, trial.Timing.Candidate.Delay!.Value, 1e-9, "검토 주기 후보의 지체 재현");
            }
            Console.WriteLine("제8장 6지 분기 신호 최적화 · 현시 경계와 분기 녹색 하한 검증");
            var standaloneWithoutMainBranch = standaloneCopy with
            {
                Stages = [standaloneCopy.Stages[0] with { Yellow = 1.9, AllRed = 0 }, .. standaloneCopy.Stages.Skip(1)],
                FiveLegGeometry = standaloneCopy.FiveLegGeometry! with
                {
                    Branches = standaloneCopy.FiveLegGeometry.Branches.Where(mark => !mark.Right).ToArray(),
                },
                Approaches = [standaloneCopy.Approaches[0] with { BranchDemand = new(new(50, 5), new()) },
                    .. standaloneCopy.Approaches.Skip(1)],
            };
            var standaloneOnlyGreen = SignalAnalysis.Calculate(standaloneWithoutMainBranch).Approaches[0].Groups
                .Single(group => group.ThroughRoutes == SignalThroughRoutes.Left).Green;
            Near(standaloneOnlyGreen, 17.7, 1e-9, "분기 전용 현시가 있으면 본 현시의 녹색을 추가하지 않음");
            Console.WriteLine("제8장 6지 본 현시 안 분기 · 직접 지정 및 공통 녹색의 KHCS 교환과 진입연장 경계 검증");
            Console.WriteLine("제8장 6지 분기·보호 현시 진입연장 · 주기 경계 포함 4개 배치의 허용·상충 경계 검증");
            Console.WriteLine($"제8장 6지 동시 분기 · {concurrentResult.Cycle:F0}초 주기 · 유효녹색 {concurrentlyServed.Green:F1}초 · 용량 {standaloneCapacity:F2}/{concurrentCapacity:F2}pcph");
            var splitMain = SignalAnalysis.Calculate(standaloneCopy with
            {
                FiveLegGeometry = standaloneCopy.FiveLegGeometry with { Branches = mixed.FiveLegGeometry!.Branches },
            }).Approaches[0];
            var mainUsesSharedLane = splitMain.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Main);
            var leftUsesSharedLane = splitMain.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
            Check(mainUsesSharedLane.Lanes.Contains(3) && leftUsesSharedLane.Lanes.SequenceEqual(new[] { 3 }),
                "주 직진과 분기가 같은 물리적 차로를 별도 현시에 사용");
            Near(leftUsesSharedLane.Capacity, standaloneCapacity, 1e-9, "분기 현시의 독립 용량");
            Near(mainUsesSharedLane.Capacity, 2200 * (1 + .965) * 29.7 / 220, 1e-9, "본 현시에서 공용차로와 전용차로의 용량 합계");
            foreach (var invalid in new[]
            {
                standaloneCopy with
                {
                    Stages = [branched.Stages[0] with { ThroughLeftWindow = new(0, 18) }, ..branched.Stages.Skip(1),
                        branchStage with { Yellow = 0, AllRed = 0 }],
                },
                standaloneCopy with
                {
                    Stages = [.. branched.Stages, branchStage with { Yellow = 0, AllRed = 0 }, branchStage],
                    FiveLegGeometry = standaloneCopy.FiveLegGeometry with { Phases = [.. standaloneCopy.FiveLegGeometry.Phases, branchPhase with { Number = 8 }] },
                },
                standaloneCopy with { Stages = [.. branched.Stages, branchStage with { Permissions = [new(six.Approaches[1].Direction, SignalTurn.Through)] }] },
            })
            {
                try
                {
                    SignalAnalysis.Calculate(invalid);
                    throw new Exception("분기 전용 현시의 중복 녹색 또는 허용 범위 밖 동시 이동");
                }
                catch (InvalidDataException) { }
            }
            var splitGreen = branchStage with { Green = 9.15 };
            var secondPhase = branchPhase with { Number = 8 };
            var clustered = standaloneCopy with
            {
                Stages = [.. branched.Stages, splitGreen, splitGreen],
                FiveLegGeometry = standaloneCopy.FiveLegGeometry with { Phases = [.. sixGeometry.Phases, branchPhase, secondPhase] },
            };
            var spread = clustered with
            {
                Stages = [..branched.Stages.Take(3), splitGreen, ..branched.Stages.Skip(3), splitGreen],
                FiveLegGeometry = standaloneCopy.FiveLegGeometry with
                {
                    Phases = [..sixGeometry.Phases.Take(3), branchPhase, ..sixGeometry.Phases.Skip(3), secondPhase],
                },
                Approaches = clustered.Approaches.Select((approach, index) => approach with
                {
                    RightTiming = approach.RightTiming! with { PedestrianGreenStart = (index + 1) * 33 + (index >= 3 ? 13.15 : 0) },
                }).ToArray(),
            };
            SignalFiles.Write(branchProject, spread);
            var spreadCopy = SignalFiles.Read(branchProject);
            Check(spreadCopy.FiveLegGeometry!.Phases[3] == branchPhase && spreadCopy.FiveLegGeometry.Phases[^1] == secondPhase,
                "6지 분기 전용 현시 두 개의 배치 저장·재열기");
            static SignalLaneGroup LeftSplit(SignalInput plan) => SignalAnalysis.Calculate(plan).Approaches[0].Groups
                .Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
            var combinedGreen = standaloneCopy with { Stages = [.. timed.Stages, branchStage] };
            SignalFiles.Write(branchProject, combinedGreen);
            var combinedGreenCopy = SignalFiles.Read(branchProject);
            Check(combinedGreenCopy.Stages[0].ThroughLeftWindow == new SignalBranchWindow(6, 18) &&
                combinedGreenCopy.FiveLegGeometry!.Phases[^1] == branchPhase, "6지 본 현시 안 분기 녹색과 전용 현시 저장·재열기");
            var combinedGreenLeft = LeftSplit(combinedGreenCopy);
            Near(combinedGreenLeft.Green, 35.4, 1e-9, "6지 본 현시 안 녹색과 전용 현시의 유효녹색 합산");
            Near(combinedGreenLeft.Capacity, 2123 * 35.4 / 220, 1e-9, "6지 두 분기 녹색의 합산 용량");
            Near(combinedGreenLeft.UniformDelay, (174.3 * 174.3 + 10.3 * 10.3) / (2 * 220) * 2123 / (2123 - 59),
                1e-9, "6지 두 분기 녹색 사이와 주기의 마지막 적색 구간을 반영한 균일지체");
            var combinedGreenResult = SignalAnalysis.Calculate(combinedGreenCopy);
            Check(combinedGreenResult.Cycle == 220 && combinedGreenResult.Volume == standaloneResult.Volume, "6지 본 현시 안 녹색 추가 후 주기·수요 보존");
            Near(combinedGreenResult.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Green,
                23.7, 1e-9, "6지 별도 현시 없는 우측 분기 녹색");
            Console.WriteLine($"제8장 6지 분기 녹색 병용 · 유효녹색 {combinedGreenLeft.Green:F1}초 · 용량 {combinedGreenLeft.Capacity:F2}pcph · 균일지체 {combinedGreenLeft.UniformDelay:F2}초/대");
            var clusteredResult = LeftSplit(clustered);
            var spreadResult = LeftSplit(spreadCopy);
            Near(clusteredResult.Green, 17.7, 1e-9, "6지 반복 녹색 유효시간 합계");
            Near(clusteredResult.Capacity, 2123 * 17.7 / 224.3, 1e-9, "6지 반복 녹색 차로군 용량");
            Near(spreadResult.Capacity, clusteredResult.Capacity, 1e-9, "6지 배치가 다른 반복 녹색의 동일 용량");
            Near(clusteredResult.UniformDelay, (202.3 * 202.3 + 4.3 * 4.3) / (2 * 224.3) * 2123 / (2123 - 59),
                1e-9, "6지 연속 배치 반복 녹색의 대기행렬 면적");
            Near(spreadResult.UniformDelay, 103.3 * 103.3 / 224.3 * 2123 / (2123 - 59),
                1e-9, "6지 균등 배치 반복 녹색의 대기행렬 면적");
            var splitOverload = spreadCopy with
            {
                Approaches = [spreadCopy.Approaches[0] with { BranchDemand = new(new(500), new(75)) }, .. spreadCopy.Approaches.Skip(1)],
            };
            var splitSaturation = LeftSplit(splitOverload);
            Near(splitSaturation.UniformDelay, 51.65, 1e-9, "6지 포화상태 균등 배치 반복 녹색의 균일지체");
            Check(splitSaturation.Saturation > 1 && splitSaturation.IncrementalDelay > 0, "6지 반복 녹색 과포화 증분지체");
            var residual = LeftSplit(clustered with { Approaches = splitOverload.Approaches.Select((approach, index) =>
                approach with { RightTiming = clustered.Approaches[index].RightTiming }).ToArray() });
            Near(residual.UniformDelay, (8.85 * 150.65 + 4.3 * 101.15 + 8.85 * 51.65 + 202.3 * 202.3 / 2) / 224.3,
                1e-9, "6지 첫 녹색에서 남은 대기행렬의 다음 녹색 이월");
            SignalBranchQueueChecks.Verify(timed, SignalThroughRoutes.Left, "6지 본 현시 안 단일 녹색", 2.8);
            SignalBranchQueueChecks.Verify(chained, connected.ThroughRoutes, "6지 두 공용 직진차로", .8, 1.7);
            SignalBranchQueueChecks.Verify(spread, SignalThroughRoutes.Left, "6지 두 녹색 균등 배치", 2.8, saturatedUniform: 51.65);
            SignalBranchQueueChecks.Verify(clustered, SignalThroughRoutes.Left, "6지 두 녹색 연속 배치", 2.8,
                saturatedUniform: (8.85 * 150.65 + 4.3 * 101.15 + 8.85 * 51.65 + 202.3 * 202.3 / 2) / 224.3);
            var exactlyAtCapacity = spread with
            {
                Approaches = [spread.Approaches[0] with { BranchDemand = new(new(spreadResult.Capacity * spread.Approaches[0].Phf), new(75)) },
                    .. spread.Approaches.Skip(1)],
            };
            SignalBranchQueueChecks.Verify(exactlyAtCapacity, SignalThroughRoutes.Left, "6지 반복 녹색 포화도 1", 2.8, saturatedUniform: 51.65);
            SignalBranchQueueChecks.Verify(splitOverload, SignalThroughRoutes.Left, "6지 반복 녹색 과포화", 2.8, saturatedUniform: 51.65);
            Console.WriteLine($"제8장 6지 반복 분기 녹색 · 용량 {spreadResult.Capacity:F2}pcph · 균일지체 {clusteredResult.UniformDelay:F2}/{spreadResult.UniformDelay:F2}초/대");
            Console.WriteLine($"제8장 6지 분기 전용 현시 · {standaloneResult.Cycle:F0}초 주기 · 유효녹색 {standaloneLeft.Green:F1}초 · 용량 {standaloneLeft.Capacity:F2}pcph");
            Console.WriteLine($"제8장 6지 전용·공용 평형 · 용량 {equalized.Capacity:F2}pcph · 수요 {equalized.Demand:F2}pcph · 포화도 {equalized.Saturation:F6}");
            Console.WriteLine($"제8장 6지 공용 분기 · {sharedGroup.Capacity:F2}pcph · {sharedGroup.Delay:F6}초/대 · {sharedRows.Length} 이동류");
            Console.WriteLine($"제8장 6지 전용 분기 · 좌 {branchRows["THLOG"].Capacity:F2}pcph, {branchRows["THLOG"].Delay:F6}초/대 · 우 {branchRows["THROG"].Capacity:F2}pcph, {branchRows["THROG"].Delay:F6}초/대");
        }
        finally { sixSave.Delete(true); }

        var branchOnly = fiveLegDraft with
        {
            Approaches = [fiveLegDraft.Approaches[0] with { BranchDemand = new(new(), new(25)) }, .. fiveLegDraft.Approaches.Skip(1)],
            FiveLegGeometry = fiveLegDraft.FiveLegGeometry! with { Branches = [new(1, 2, false, true)] },
        };
        var branchOnlyResult = SignalAnalysis.Calculate(branchOnly);
        Check(branchOnlyResult.Volume == 25 && branchOnlyResult.ImportedMovementResults!
            .Where(row => row.ApproachId == 1).All(row => row.Code != "THOG"), "5지 주 직진 없이 분기 교통량만 있는 경우");
        var timedFiveInput = branchOnly with
        {
            Stages = [branchOnly.Stages[0] with { ThroughRightWindow = new(20, 10) }, .. branchOnly.Stages.Skip(1)],
        };
        var timedFive = SignalAnalysis.Calculate(timedFiveInput);
        Near(timedFive.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Capacity,
            2200 * 9.7 / 165, 1e-9, "5지 주 직진 수요 없이 본 현시 끝까지 분기 녹색");
        var fiveDirectFolder = Directory.CreateTempSubdirectory("khcm26-five-leg-direct-");
        try
        {
            var fiveDirectFile = Path.Combine(fiveDirectFolder.FullName, "five-direct-branch-timed.khcs");
            SignalFiles.WriteOfficial(fiveDirectFile, timedFiveInput);
            var directCopy = SignalFiles.Read(fiveDirectFile);
            var directResult = SignalAnalysis.CalculateKhcsRecordedBranchComparison(directCopy);
            Near(directResult.Approaches[0].Demand, 25, 1e-9, "전체 교차로 수요가 분기에만 있는 5지 KHCS 기종점 계산");
            var withOtherDemand = timedFiveInput with
            {
                Approaches = [timedFiveInput.Approaches[0], timedFiveInput.Approaches[1] with { Left = new(50) },
                    .. timedFiveInput.Approaches.Skip(2)],
            };
            SignalFiles.WriteOfficial(fiveDirectFile, withOtherDemand);
            var fiveExchange = SignalFiles.Read(fiveDirectFile);
            var betaOpen = SignalAnalysis.CalculateKhcsBetaComparison(fiveExchange);
            var betaRecorded = SignalAnalysis.CalculateKhcsRecordedBranchComparison(fiveExchange);
            Near(betaOpen.Delay, 57.72925193852717, 1e-9, "5지 직접 분기 KHCS 열기 평균지체");
            Near(betaRecorded.Delay, 63.184940021450068, 1e-9, "5지 직접 분기 기종점 반영 평균지체");
            CheckFiveLegMovements(betaOpen, Path.Combine(fiveLegFolder, "five-direct-branch-timed-open.csv"), "5지 직접 분기 KHCS 열기");
            CheckFiveLegMovements(betaRecorded, Path.Combine(fiveLegFolder, "five-direct-branch-timed-recorded.csv"), "5지 직접 분기 기종점 반영");
            SignalMultilegTimingChecks.VerifyDirect("five-direct-branch-timed", withOtherDemand);
            if (args.Length == 1)
                File.Copy(fiveDirectFile, Path.Combine(args[0], Path.GetFileName(fiveDirectFile)), overwrite: true);
        }
        finally { fiveDirectFolder.Delete(true); }
        var independentFive = SignalAnalysis.Calculate(branchOnly with
        {
            Stages = [.. branchOnly.Stages, new SignalStage { Green = 10, Yellow = 3, AllRed = 1 }],
            FiveLegGeometry = branchOnly.FiveLegGeometry with
            {
                Phases = [.. branchOnly.FiveLegGeometry.Phases, new SignalFilePhase(5, 1, false, false, SignalThroughRoutes.Right)],
            },
        });
        Check(independentFive is { Cycle: 179, Volume: 25 }, "5지 우측 분기 전용 현시와 주 직진 무수요");
        Near(independentFive.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Capacity,
            2200 * 9.7 / 179, 1e-9, "5지 우측 분기 전용 현시 용량");
        var sharedFive = branchOnly with
        {
            Approaches = [branchOnly.Approaches[0] with
            {
                Through = new(75),
                Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through, 2.9), new(SignalTurn.Right)],
            }, .. branchOnly.Approaches.Skip(1)],
            FiveLegGeometry = branchOnly.FiveLegGeometry! with
            {
                Branches = [new(1, 2, false, true, Main: true), new(1, 3, false, true, Main: true)],
            },
        };
        var sharedFiveResult = SignalAnalysis.Calculate(sharedFive);
        var sharedFiveGroup = sharedFiveResult.Approaches[0].Groups.Single(group => group.Turns == SignalTurn.Through);
        Near(sharedFiveGroup.Capacity, 778.14, 1e-9, "5지 동일 이동류를 허용하는 두 공용차로의 용량");
        Near(sharedFiveResult.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == "THROG").Capacity,
            778.14 / 4, 1e-9, "5지 두 공용차로의 우측 분기 용량 배분");
    }
}
