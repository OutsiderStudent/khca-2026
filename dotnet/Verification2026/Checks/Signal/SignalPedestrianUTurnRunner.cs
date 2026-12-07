using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalPedestrianUTurn(string[] args)
    {
        var pedestrianUPlan = SignalExamples.PedestrianUTurn();
        var pedestrianUApproach = pedestrianUPlan.Approaches.Single();
        SignalResult AnalyzePedestrianU(SignalApproach approach) =>
            SignalAnalysis.Calculate(pedestrianUPlan with { Approaches = [approach] });
        var pedestrianUResult = AnalyzePedestrianU(pedestrianUApproach);
        var pedestrianU = ExclusiveU(pedestrianUResult);
        Check(pedestrianUResult.Volume == 545 && pedestrianU.Volume == 70 && pedestrianU.UTurnMovements?.Count == 2,
            "보행녹색과 보호 좌회전 유턴을 같은 차량 수요에서 나눠 계산");
        Near(pedestrianU.Capacity, 607.2, 1e-9, "유턴 전용차로 보행·좌회전 베타 합산 용량");
        Near(pedestrianU.Delay, 9.236092174747961, 1e-9, "유턴 전용차로 보행·좌회전 베타 접근지체");
        // Aggregate delay uses the Appendix C lane capacity (607.2); beta retains 978.2667 in its group calculation.
        Near(pedestrianUResult.Delay, 34.93162691846702, 1e-8, "편람 유턴 합산 용량을 적용한 교차로 지체");
        var pedestrianWindows = pedestrianU.UTurnMovements!;
        Near(pedestrianWindows[0].AnalysisCycle, 58, 1e-9, "보행녹색 유턴 분석주기");
        Near(pedestrianWindows[0].Capacity, 362.26666666666665, 1e-9, "보행녹색 유턴 베타 용량");
        Near(pedestrianWindows[0].Demand, 45.24, 1e-9, "보행녹색 유턴 베타 수요 배정");
        Near(pedestrianWindows[1].UniformDelay, 8.048133415632218, 1e-9, "보호 좌회전 녹색 유턴 베타 균일지체");
        var shortPedestrianGreen = pedestrianUApproach with { UTurnTiming = new(50, 10) };
        Near(ExclusiveU(AnalyzePedestrianU(shortPedestrianGreen)).Delay, 14.432443590974554, 1e-9,
            "보행녹색의 서비스 비율이 낮은 경우 베타 지체");
        Near(ExclusiveU(AnalyzePedestrianU(shortPedestrianGreen with { UTurn = new(480, 10) })).Delay, 155.13699315167014, 1e-8,
            "보행녹색의 서비스 비율이 낮고 과포화인 경우 베타 지체");
        var congestedPedestrianU = AnalyzePedestrianU(pedestrianUApproach with { UTurn = new(660, 10) });
        Near(ExclusiveU(congestedPedestrianU).Delay, 70.61239112945539, 1e-8, "두 녹색 과포화 유턴 베타 지체");
        Near(ExclusiveU(congestedPedestrianU).UTurnMovements![0].Demand, 433.0666666666666, 1e-8, "초과 유턴 교통량을 후행 녹색에 배정");
        var queuedPedestrianU = AnalyzePedestrianU(pedestrianUApproach with
        {
            Lanes = [pedestrianUApproach.Lanes[0] with { Queue = 20 }, .. pedestrianUApproach.Lanes.Skip(1)],
        });
        Near(ExclusiveU(queuedPedestrianU).Delay, 19.06563796078865, 1e-8, "두 녹색 초기 대기열의 베타 지체");
        var onlyPedestrianU = ExclusiveU(AnalyzePedestrianU(pedestrianUApproach with { UTurnTiming = new(50, 25, false) }));
        Near(onlyPedestrianU.Capacity, 362.26666666666665, 1e-9, "보행녹색 단독 유턴 베타 용량");
        Near(onlyPedestrianU.Delay, .5 * 100 * Math.Pow(1 - .247, 2) / (1 - 78 / onlyPedestrianU.Capacity * .247),
            1e-9, "보행녹색 단독 유턴은 한 주기를 적용한 균일지체");
        Check(onlyPedestrianU.UTurnMovements?.Count == 1, "보행녹색 단독 허용");
        try
        {
            AnalyzePedestrianU(pedestrianUApproach with { UTurnTiming = new(40, 25) });
            throw new Exception("차량 녹색과 겹친 보행녹색 유턴을 허용함");
        }
        catch (InvalidDataException error) when (error.Message.Contains("적색 구간", StringComparison.Ordinal)) { }
        if (args.Length == 1)
        {
            var native = Path.Combine(args[0], "signal-pedestrian-uturn.khcm26");
            SignalFiles.Write(native, pedestrianUPlan);
            var officialSource = File.ReadAllLines(Path.Combine(args[0], "signal-exclusive-uturn-import.khcs"));
            var approachIndex = Array.IndexOf(officialSource, "[Approaches]") + 1;
            var fields = officialSource[approachIndex].Split('|');
            fields[6] = "1";
            fields[21] = "1";
            fields[24] = "25";
            fields[25] = "50";
            fields[26] = "1";
            officialSource[approachIndex] = string.Join('|', fields);
            var official = Path.Combine(args[0], "signal-pedestrian-uturn-import.khcs");
            var spec = string.Join("\n", officialSource).Replace("유턴 전용차로 · 공식 규격 검증", "보행녹색 유턴 전용차로 · 공식 규격 검증")
                .Replace("2|0|0|47|1:1||0\n2|1|1|3|1:1||0", "2|0|0|25|1:1|1|0\n2|1|0|22|1:1||0\n2|2|1|3|1:1||0");
            File.WriteAllText(official, spec, new UTF8Encoding(true));
            fields[21] = "4";
            var pedestrianOnlySpec = spec.Replace(officialSource[approachIndex], string.Join('|', fields))
                .Replace("1|1|1|1|0|0|0|0|Protected", "1|1|0|1|0|0|0|0|Protected")
                .Replace("\n0|0|1|0|U|", "");
            var pedestrianOnlyFile = Path.Combine(args[0], "signal-pedestrian-only-uturn-import.khcs");
            File.WriteAllText(pedestrianOnlyFile, pedestrianOnlySpec, new UTF8Encoding(true));
            Near(ExclusiveU(SignalAnalysis.Calculate(SignalFiles.Read(pedestrianOnlyFile))).Delay, onlyPedestrianU.Delay, 1e-9,
                "보행녹색 단독 유턴 공식 규격 재계산");
            foreach (var file in new[] { native, official })
            {
                var imported = SignalFiles.Read(file);
                Check(imported.Approaches[0].UTurnTiming == new SignalUTurnTiming(50, 25), "보행녹색 유턴 운영 파일 호환");
                Near(SignalAnalysis.Calculate(imported).Delay, pedestrianUResult.Delay!.Value, 1e-9, "보행녹색 유턴 파일 재계산");
            }
        }
        Console.WriteLine($"제8장 부록 C · 두 녹색 유턴 용량 {pedestrianU.Capacity:F6} · 지체 {pedestrianU.Delay:F6} · 과포화 {ExclusiveU(congestedPedestrianU).Delay:F6} · 초기대기 {ExclusiveU(queuedPedestrianU).Delay:F6} · 단독 보행녹색 {onlyPedestrianU.Delay:F6}");

        var sharedPedestrianPlan = SignalExamples.SharedPedestrianUTurn();
        var sharedPedestrianApproach = sharedPedestrianPlan.Approaches.Single();
        SignalResult AnalyzeSharedPedestrianU(SignalApproach approach) =>
            SignalAnalysis.Calculate(sharedPedestrianPlan with { Approaches = [approach] });
        SignalLaneGroup SharedPedestrianGroup(SignalResult result) =>
            result.Approaches[0].Groups.Single(g => g.Turns == (SignalTurn.UTurn | SignalTurn.Left));

        // Use the beta Appendix C function with conserved left-turn demand and the manual saturation flows.
        var blockedSharedResult = AnalyzeSharedPedestrianU(sharedPedestrianApproach);
        var blockedShared = SharedPedestrianGroup(blockedSharedResult);
        var blockedSharedDetails = blockedShared.SharedUTurn!;
        Check(blockedSharedResult.Volume == 545 && blockedShared.Volume == 245 && blockedShared.UTurnMovements?.Count == 3,
            "유·좌 실측 교통량은 신호별 배정 후에도 유지");
        Near(blockedSharedDetails.LeftStorage, 1, 1e-9, "정지선에서 허용구간 끝까지 14m일 때 대기공간");
        Check(blockedSharedDetails.LimitingFactor == "좌회전 대기행렬", "표 8C-13 조건 3");
        Near(blockedShared.UTurnMovements![0].Demand, 28.8, 1e-9, "좌회전 대기행렬이 제한한 보행녹색 유턴 수요");
        Near(blockedSharedDetails.UTurn.Capacity, 92.35864978902954, 1e-9, "공용차로 유턴 베타 방향별 용량");
        Near(blockedSharedDetails.Left.Capacity, 251.90928270042193, 1e-9, "공용차로 좌회전 베타 방향별 용량");
        Near(blockedSharedDetails.UTurn.Delay, 30.006796151922828, 1e-8, "공용차로 유턴 베타 지체");
        Near(blockedSharedDetails.Left.Delay, 48.6228695047798, 1e-8, "공용차로 좌회전 베타 지체");

        var queuedShared = SharedPedestrianGroup(AnalyzeSharedPedestrianU(sharedPedestrianApproach with
        {
            Lanes = [sharedPedestrianApproach.Lanes[0] with { Queue = 12 }, sharedPedestrianApproach.Lanes[1]],
        }));
        Near(queuedShared.SharedUTurn!.UTurn.Delay, 80.10620954562359, 1e-8, "초기 대기행렬이 있는 공용차로 유턴 베타 접근지체");
        Near(queuedShared.SharedUTurn.Left.Delay, 86.18408388352536, 1e-8, "초기 대기행렬이 있는 공용차로 좌회전 베타 접근지체");

        var arrivalsLimited = SharedPedestrianGroup(AnalyzeSharedPedestrianU(sharedPedestrianApproach with { UTurnTiming = new(50, 25, ZoneMetres: 35) }));
        Check(arrivalsLimited.SharedUTurn!.LimitingFactor == "보행녹색 종료까지 도착한 수요", "표 8C-9 조건 1");
        Near(arrivalsLimited.UTurnMovements![0].Demand, 45.24, 1e-9, "도착 수요가 제한한 보행녹색 유턴 교통량");
        Near(arrivalsLimited.SharedUTurn.UTurn.Delay, 19.53644447365842, 1e-8, "도착 수요가 제한한 공용차로 유턴 베타 접근지체");
        Near(arrivalsLimited.SharedUTurn.Left.Delay, 46.59818251753329, 1e-8, "도착 수요가 제한한 공용차로 좌회전 베타 접근지체");
        Check(arrivalsLimited.SharedUTurn.Left.Demand == 195, "차로군과 방향별 결과에 좌회전 보정교통량 보존");

        var greenLimited = SharedPedestrianGroup(AnalyzeSharedPedestrianU(sharedPedestrianApproach with
        {
            UTurn = new(800, 10), UTurnTiming = new(50, 25, ZoneMetres: 70),
        }));
        Check(greenLimited.SharedUTurn!.LimitingFactor == "보행녹색 중 통과 용량", "표 8C-11 조건 2");
        Near(greenLimited.UTurnMovements![0].Demand, 362.26666666666665, 1e-9, "녹색 통과 용량이 제한한 보행녹색 유턴 교통량");
        Near(greenLimited.SharedUTurn.UTurn.Delay, 297.129793091943, 1e-8, "과포화 공용차로 유턴 베타 접근지체");
        Near(greenLimited.SharedUTurn.Left.Delay, 311.3667781394579, 1e-8, "과포화 공용차로 좌회전 베타 접근지체");

        var noSharedLeft = SharedPedestrianGroup(AnalyzeSharedPedestrianU(sharedPedestrianApproach with { Left = new() }));
        Near(noSharedLeft.Capacity, 607.2, 1e-9, "좌회전 수요 0이면 유턴 단독 통과 용량");
        Near(noSharedLeft.Delay, pedestrianU.Delay, 1e-9, "좌회전 수요 0이면 유턴 단독 지체");
        var noSharedU = SharedPedestrianGroup(AnalyzeSharedPedestrianU(sharedPedestrianApproach with { UTurn = new() }));
        Near(noSharedU.Capacity, 2200 / 1.08 * .167, 1e-9, "유턴 수요 0이면 좌회전 용량");
        Check(double.IsFinite(noSharedU.Delay), "유턴 수요 0에서 지체 유한");
        if (args.Length == 1)
        {
            var native = Path.Combine(args[0], "signal-shared-pedestrian-uturn.khcm26");
            SignalFiles.Write(native, sharedPedestrianPlan);
            var lines = File.ReadAllLines(Path.Combine(args[0], "signal-pedestrian-uturn-import.khcs")).ToList();
            var approachIndex = lines.IndexOf("[Approaches]") + 1;
            var original = lines[approachIndex].Split('|');
            var fields = new string[38];
            original.CopyTo(fields, 0);
            fields[4] = "2";
            fields[33] = "0";
            fields[36] = "0";
            fields[37] = "14";
            lines[approachIndex] = string.Join('|', fields);
            var laneIndex = lines.IndexOf("[Lanes]") + 1;
            lines[laneIndex] = "1|1|1|3|0|1|1|0|0|0|0|0|0";
            lines[laneIndex + 1] = "1|2|4|3|0|0|0|1|0|0|0|0|0";
            lines.RemoveAt(laneIndex + 2);
            var official = Path.Combine(args[0], "signal-shared-pedestrian-uturn-import.khcs");
            File.WriteAllText(official, string.Join("\n", lines).Replace("보행녹색 유턴 전용차로 · 공식 규격 검증",
                "유·좌 공용차로 보행녹색 유턴 · 공식 규격 검증"), new UTF8Encoding(true));
            foreach (var file in new[] { native, official })
            {
                var reopened = SignalFiles.Read(file);
                Check(reopened.Approaches[0].UTurnTiming == sharedPedestrianApproach.UTurnTiming, "공용차로 유턴 허용구간 저장·불러오기");
                Near(SharedPedestrianGroup(SignalAnalysis.Calculate(reopened)).Delay, blockedShared.Delay, 1e-9,
                    "보행녹색 공용차로 파일의 지체 재계산");
            }
        }
        Console.WriteLine($"제8장 부록 C.2 · 유턴 용량 {blockedSharedDetails.UTurn.Capacity:F6} · 유턴 지체 {blockedSharedDetails.UTurn.Delay:F6} · 좌회전 지체 {blockedSharedDetails.Left.Delay:F6} · 베타 3조건 및 초기대기 통과");

        var auxiliaryUPlan = SignalExamples.AuxiliaryUTurnLane();
        var auxiliaryUApproach = auxiliaryUPlan.Approaches.Single();
        var auxiliaryUTiming = auxiliaryUApproach.UTurnTiming!;
        SignalLaneGroup AnalyzeAuxiliaryU(SignalApproach approach) =>
            SharedPedestrianGroup(SignalAnalysis.Calculate(auxiliaryUPlan with { Approaches = [approach] }));
        var auxiliaryU = AnalyzeAuxiliaryU(auxiliaryUApproach);
        var auxiliaryUDirections = auxiliaryU.SharedUTurn!;
        var auxiliaryUMovements = auxiliaryU.UTurnMovements!;
        Check(auxiliaryU.Volume == 245 && auxiliaryU.Lanes.SequenceEqual(new[] { 1 }) && auxiliaryUMovements.Count == 4,
            "유턴 부가차로는 기존 공용차로군에 포함");
        Near(auxiliaryUDirections.LeftStorage, 3, 1e-9, "표 8-27 부가차로 21m의 좌회전 대기공간");
        Near(auxiliaryUMovements[0].Demand, 45.24, 1e-9, "보행녹색 유턴 수요");
        Near(auxiliaryUMovements[1].Demand, 12.36, 1e-9, "식 8C-4 부가차로 수요");
        Near(auxiliaryUMovements[2].Demand, 20.4, 1e-9, "보호녹색 공용차로 유턴 수요");
        Near(auxiliaryUMovements[1].UniformDelay, 17.498286713286717, 1e-9, "부록 C 베타 함수의 부가차로 균일지체");
        Near(auxiliaryUDirections.UTurn.Capacity, 88.67363184079602, 1e-9, "부록 C 베타 함수의 유턴 방향 용량");
        Near(auxiliaryUDirections.Left.Capacity, 297.0273631840796, 1e-9, "부록 C 베타 함수의 좌회전 방향 용량");
        Near(auxiliaryUDirections.UTurn.Delay, 17.30012122143154, 1e-8, "부록 C 베타 함수의 유턴 방향 접근지체");
        Near(auxiliaryUDirections.Left.Delay, 45.42545949536872, 1e-8, "부록 C 베타 함수의 좌회전 방향 접근지체");

        var capacityLimitedAux = AnalyzeAuxiliaryU(auxiliaryUApproach with
            { UTurn = new(800, 10), UTurnTiming = auxiliaryUTiming with { AuxiliaryMetres = 35 } });
        Near(capacityLimitedAux.UTurnMovements![1].Demand, 455.73333333333335, 1e-8, "보행녹색 통과 용량 초과 시 부가차로 수요");
        Near(capacityLimitedAux.UTurnMovements![1].UniformDelay, 26.392924353560055, 1e-8, "표 8C-12 부가차로 균일지체");
        Near(capacityLimitedAux.SharedUTurn!.UTurn.Delay, 28.822898255972035, 1e-8, "녹색 통과 용량 조건의 유턴 베타 함수 접근지체");
        var blockedAux = AnalyzeAuxiliaryU(auxiliaryUApproach with { UTurnTiming = auxiliaryUTiming with { AuxiliaryMetres = 7 } });
        Near(blockedAux.UTurnMovements![1].Demand, 0, 1e-9, "대기행렬이 막으면 부가차로 배정 수요가 없음");
        Near(blockedAux.Delay, blockedShared.Delay, 1e-9, "짧은 부가차로 조건의 공용차로군 지체");
        var queuedAux = AnalyzeAuxiliaryU(auxiliaryUApproach with
        {
            Lanes = [auxiliaryUApproach.Lanes[0] with { Queue = 12 }, auxiliaryUApproach.Lanes[1]],
        });
        Near(queuedAux.SharedUTurn!.UTurn.Delay, 51.522417174092254, 1e-8, "초기 대기행렬 조건의 유턴 베타 함수 접근지체");
        Near(queuedAux.SharedUTurn.Left.Delay, 67.66901260861611, 1e-8, "초기 대기행렬 조건의 좌회전 베타 함수 접근지체");
        var longerZone = AnalyzeAuxiliaryU(auxiliaryUApproach with { UTurnTiming = auxiliaryUTiming with { ZoneMetres = 42 } });
        Near(longerZone.SharedUTurn!.LeftStorage, 5, 1e-9, "허용구간이 길 때 표 8-27에서 더 큰 유효 길이 적용");
        var onlyAuxU = AnalyzeAuxiliaryU(auxiliaryUApproach with { Left = new() });
        Near(onlyAuxU.Capacity, 607.2, 1e-9, "좌회전 수요가 없는 경우 유턴만 처리");
        Check(onlyAuxU.UTurnMovements![1].Name.Contains("부가차로", StringComparison.Ordinal), "유턴 단독 이용 시 부가차로 표시");
        if (args.Length == 1)
        {
            var native = Path.Combine(args[0], "signal-auxiliary-uturn.khcm26");
            SignalFiles.Write(native, auxiliaryUPlan);
            var lines = File.ReadAllLines(Path.Combine(args[0], "signal-shared-pedestrian-uturn-import.khcs")).ToList();
            var approachIndex = lines.IndexOf("[Approaches]") + 1;
            var fields = lines[approachIndex].Split('|');
            fields[10] = "21";
            fields[33] = "1";
            lines[approachIndex] = string.Join('|', fields);
            lines[lines.IndexOf("[Lanes]") + 1] = "1|1|2|3|0|0|1|0|0|0|0|0|0";
            var official = Path.Combine(args[0], "signal-auxiliary-uturn-import.khcs");
            File.WriteAllText(official, string.Join("\n", lines).Replace("유·좌 공용차로 보행녹색 유턴 · 공식 규격 검증",
                "유턴 부가차로 · 공식 규격 검증"), new UTF8Encoding(true));
            foreach (var file in new[] { native, official })
            {
                var reopened = SignalFiles.Read(file);
                Check(reopened.Approaches[0].UTurnTiming == auxiliaryUTiming &&
                    reopened.Approaches[0].Lanes.SequenceEqual(auxiliaryUApproach.Lanes), "부가차로 저장 및 좌회전 본차로의 공용차로 해석");
                Near(SharedPedestrianGroup(SignalAnalysis.Calculate(reopened)).Delay, auxiliaryU.Delay, 1e-9, "부가차로 파일 재계산");
            }
        }
        Console.WriteLine($"제8장 부록 C.2 · 부가차로 배정 {auxiliaryUMovements[1].Demand:F6} · 유턴 지체 {auxiliaryUDirections.UTurn.Delay:F6} · 좌회전 지체 {auxiliaryUDirections.Left.Delay:F6} · 베타 부록 C 함수 대조 통과");
    }
}
