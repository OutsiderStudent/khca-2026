using Khcm.Edition2026;

// 신호교차로 입력 범위 점검 (2026-11-30 사용자 요청): 새 분석의 4지 교차로에 교통량을 넣어 실제로 분석되는지,
// 그리고 접근로 수·차로 수·교통량·변수의 경계에서 엔진이 받아들이는지/거절하는지를 한 줄씩 기록합니다.
// Expected: true = 분석되어야 함, false = 입력 확인 메시지로 거절되어야 함, null = 기록만 함(판단 보류).
internal static class SignalInputLimitChecks
{
    private static readonly SignalDirection E = SignalDirection.Eastbound, W = SignalDirection.Westbound,
        S = SignalDirection.Southbound, N = SignalDirection.Northbound;

    public static void Verify()
    {
        // 새 분석 기본값 + 실무형 교통량(접근로마다 좌 120, 직 600(화물 30), 우 150 대/시).
        var basis = SignalExamples.FourLegBlank() with
        {
            Approaches = SignalExamples.FourLegBlank().Approaches.Select(a => a with
            {
                Left = new(120), Through = new(570, 30), Right = new(150),
            }).ToArray(),
        };
        var failures = new List<string>();
        var rows = new List<string>();
        void Case(string area, string name, Func<SignalInput, SignalInput> change, bool? expected)
        {
            string outcome;
            bool accepted;
            try
            {
                var result = SignalAnalysis.Calculate(change(basis));
                accepted = true;
                outcome = $"분석됨 · 평균지체 {result.Delay:0.0}초/대 · LOS {result.Los ?? "—"}";
            }
            catch (InvalidDataException error)
            {
                accepted = false;
                outcome = "거절 · " + error.Message;
            }
            catch (Exception error)
            {
                // Anything but an input message is a program error, whatever was expected.
                rows.Add($"{area}|{name}|예외|{error.GetType().Name} · {error.Message}");
                failures.Add($"{area} {name}: 예외 {error.GetType().Name} · {error.Message}");
                return;
            }
            var mark = expected is null ? "기록" : expected == accepted ? "통과" : "불일치";
            rows.Add($"{area}|{name}|{mark}|{outcome}");
            if (expected is not null && expected != accepted) failures.Add($"{area} {name}: {outcome}");
        }

        SignalInput Edit(SignalInput input, SignalDirection direction, Func<SignalApproach, SignalApproach> change) =>
            input with { Approaches = input.Approaches.Select(a => a.Direction == direction ? change(a) : a).ToArray() };
        SignalInput All(SignalInput input, Func<SignalApproach, SignalApproach> change) =>
            input with { Approaches = input.Approaches.Select(change).ToArray() };
        // Changing phase times moves the phases: the pedestrian greens follow (next phase start), as a user would
        // re-enter them; the program does not move them by itself.
        SignalInput Stages(SignalInput input, Func<SignalStage, SignalStage> change) =>
            Retime(input with { Stages = input.Stages.Select(change).ToArray() });
        SignalInput Retime(SignalInput input)
        {
            var stages = input.Stages;
            var starts = new Dictionary<SignalDirection, double>();
            double time = 0;
            for (var i = 0; i < stages.Count; i++)
            {
                time += stages[i].Green + stages[i].Yellow + stages[i].AllRed;
                foreach (var permission in stages[i].Permissions) starts[permission.Direction] = time % input.Cycle;
            }
            return input with
            {
                Approaches = input.Approaches.Select(a => a with
                {
                    RightTiming = a.RightTiming is { } timing && starts.TryGetValue(a.Direction, out var start) ? timing with { PedestrianGreenStart = start } : a.RightTiming,
                }).ToArray(),
            };
        }
        // Removes an approach and its phase; the pedestrian greens move with the shorter cycle (next phase start).
        SignalInput Without(SignalInput input, SignalDirection direction)
        {
            var stages = input.Stages.Where(stage => stage.Permissions.All(p => p.Direction != direction)).ToArray();
            var starts = stages.Select((stage, i) => (stage.Permissions[0].Direction, Start: (i + 1) % stages.Length * (stage.Green + stage.Yellow)))
                .ToDictionary(item => item.Direction, item => item.Start);
            return input with
            {
                Approaches = input.Approaches.Where(a => a.Direction != direction)
                    .Select(a => a with { RightTiming = a.RightTiming is { } timing ? timing with { PedestrianGreenStart = starts[a.Direction] } : null }).ToArray(),
                Stages = stages,
            };
        }

        // 실제 분석 가능 여부
        Case("기본", "새 분석 4지 + 교통량", input => input, true);
        Case("기본", "교통량 미입력(모두 0)", input => All(input, a => a with { Left = new(), Through = new(), Right = new() }), false);
        Case("기본", "한 방향 직진 1대/시만", input => All(input, a => a with
            { Left = new(), Through = new(a.Direction == E ? 1 : 0), Right = new() }), true);
        Case("기본", "과포화(직진 3,000대/시)", input => Edit(input, E, a => a with { Through = new(3000) }), true);

        // 접근로 수
        Case("접근로", "3지(SB 없음)", input => Without(input, S), true);
        Case("접근로", "2지(EB·WB)", input => Without(Without(input, S), N), true);
        Case("접근로", "1개(EB)", input => Without(Without(Without(input, S), N), W), null);

        // 차로 수(접근로당 1~8)
        SignalLane[] Lanes(int through) =>
            [new(SignalTurn.Left), .. Enumerable.Range(0, through).Select(_ => new SignalLane(SignalTurn.Through)), new(SignalTurn.Through | SignalTurn.Right)];
        Case("차로", "EB 8차로(좌1·직6·직우1)", input => Edit(input, E, a => a with { Lanes = Lanes(6) }), true);
        Case("차로", "EB 9차로", input => Edit(input, E, a => a with { Lanes = Lanes(7) }), false);
        Case("차로", "EB 2차로(좌·직우)", input => Edit(input, E, a => a with { Lanes = Lanes(0) }), true);
        Case("차로", "EB 1차로 좌·직·우(보호 좌·직 동시)", input => Edit(input, E, a => a with
            { Lanes = [new(SignalTurn.Left | SignalTurn.Through | SignalTurn.Right)] }), null);
        // 좌·우 공용차로 (편람 확장 적용): 3지의 직진 없는 접근로(NB, 북측 갈래 없음) 한 차로.
        SignalInput Stem(SignalInput input, SignalTurn turns) => Edit(Without(input, S), N, a => a with { Lanes = [new(turns)], Through = new() });
        Case("차로", "3지 NB 1차로 좌·우(직진 없음)", input => Stem(input, SignalTurn.Left | SignalTurn.Right), true);
        Case("차로", "NB 2차로 좌·우 + 직", input => Edit(input, N, a => a with { Lanes = [new(SignalTurn.Left | SignalTurn.Right), new(SignalTurn.Through)] }), false);
        Case("차로", "좌·우 차로에 직진 교통량", input => Edit(Without(input, S), N, a => a with { Lanes = [new(SignalTurn.Left | SignalTurn.Right)] }), false);
        {
            var leftRight = SignalAnalysis.Calculate(Stem(basis, SignalTurn.Left | SignalTurn.Right));
            var threeWay = SignalAnalysis.Calculate(Stem(basis, SignalTurn.Left | SignalTurn.Through | SignalTurn.Right));
            var stem = leftRight.Approaches.Single(a => a.Direction == N);
            if (leftRight.Delay != threeWay.Delay || leftRight.LeftRightLanes.SequenceEqual([N]) is false ||
                stem.Groups.Any(g => g.Turns == (SignalTurn.Left | SignalTurn.Through | SignalTurn.Right)))
                failures.Add($"좌·우 공용차로 = 좌·직·우(직진 0) 결과: {leftRight.Delay} / {threeWay.Delay}");
            rows.Add($"차로|좌·우 = 좌·직·우(직진 0)|{(leftRight.Delay == threeWay.Delay ? "통과" : "불일치")}|교차로 {leftRight.Delay:0.0} / {threeWay.Delay:0.0}초/대 · 차로군 {string.Join(",", stem.Groups.Select(g => SignalAnalysis.TurnName(g.Turns)))}");
        }
        Case("차로", "노면표시 미지정 차로", input => Edit(input, E, a => a with
            { Lanes = [.. a.Lanes, new(SignalTurn.None)] }), false);

        // 교통량 범위(대/시, 차종별 0~20,000)
        Case("교통량", "직진 승용차 20,000", input => Edit(input, E, a => a with { Through = new(20000) }), true);
        Case("교통량", "직진 승용차 20,001", input => Edit(input, E, a => a with { Through = new(20001) }), false);
        Case("교통량", "직진 승용차 -1", input => Edit(input, E, a => a with { Through = new(-1) }), false);
        Case("교통량", "차로 없는 이동에 교통량(좌회전 차로 없음)", input => Edit(input, E, a => a with
            { Lanes = [new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right)] }), false);

        // 접근로 변수
        foreach (var (value, ok) in new[] { (.01, (bool?)null), (.85, true), (1.0, true), (0.0, false), (1.01, false) })
            Case("변수", $"PHF {value}", input => All(input, a => a with { Phf = value }), ok);
        foreach (var (value, ok) in new[] { (-10.0, (bool?)true), (0.0, true), (10.0, true), (83.0, null), (84.0, false) })
            Case("변수", $"경사 {value}%", input => All(input, a => a with { Grade = value }), ok);
        foreach (var (value, ok) in new[] { (.15, (bool?)null), (2.5, true), (3.0, true), (3.6, true), (.14, false) })
            Case("변수", $"차로폭 {value}m", input => All(input, a => a with { Lanes = a.Lanes.Select(l => l with { Width = value }).ToArray() }), ok);
        foreach (var (value, ok) in new[] { (0.0, true), (1000.0, true), (1001.0, false) })
            Case("변수", $"좌회전 반경 {value}m", input => All(input, a => a with { LeftRadius = value }), ok);
        foreach (var (value, ok) in new[] { (1, true), (8, true), (0, false), (9, false) })
            Case("변수", $"대향 차로 수 {value}", input => All(input, a => a with { OpposingLanes = value }), ok);
        foreach (var (value, ok) in new[] { (0.0, (bool?)null), (1.0, null), (1.01, false) })
            Case("변수", $"상류 포화도 {value}", input => All(input, a => a with { UpstreamSaturation = value }), ok);
        foreach (var (value, ok) in new[] { (0.0, (bool?)null), (.5, null), (1.0, null), (1.1, false) })
            Case("변수", $"녹색신호 도착률 {value}", input => All(input, a => a with { GreenArrival = value }), ok);
        foreach (var (value, ok) in new[] { (0.0, true), (1000.0, true), (1001.0, false) })
            Case("변수", $"초기대기 {value}대", input => All(input, a => a with { Lanes = a.Lanes.Select(l => l with { Queue = value }).ToArray() }), ok);

        // 신호 변수
        foreach (var (value, ok) in new[] { (5.0, true), (600.0, true), (601.0, false), (.2, false) })
            Case("신호", $"녹색 {value}초", input => Stages(input, s => s with { Green = value, MinimumGreen = Math.Min(s.MinimumGreen, value) }), ok);
        foreach (var (value, ok) in new[] { (0.0, (bool?)null), (20.0, true), (21.0, false) })
            Case("신호", $"황색 {value}초", input => Stages(input, s => s with { Yellow = value }), ok);
        foreach (var (value, ok) in new[] { (0.0, true), (30.0, true), (31.0, false) })
            Case("신호", $"전적색 {value}초", input => Stages(input, s => s with { AllRed = value }), ok);
        Case("신호", "최소 녹색 > 녹색", input => Stages(input, s => s with { MinimumGreen = s.Green + 1 }), false);
        foreach (var (value, ok) in new[] { (0.0, true), (10.0, true), (10.1, false) })
            Case("신호", $"출발손실시간 {value}초", input => input with { StartupLoss = value }, ok);
        foreach (var (value, ok) in new[] { (0.0, (bool?)true), (10.0, null), (10.1, false) })
            Case("신호", $"진입신호 연장시간 {value}초", input => input with { Extension = value }, ok);
        Case("신호", "현시 13개", input => input with { Stages = Enumerable.Range(0, 13).Select(i => input.Stages[i % 4]).ToArray() }, false);
        Case("신호", "같은 현시에 교차 방향 직진(EB·SB)", input => input with
        {
            Stages = [new() { Permissions = [new(E, SignalTurn.Left | SignalTurn.Through), new(S, SignalTurn.Left | SignalTurn.Through)] },
                input.Stages[1], input.Stages[3]],
        }, false);
        Case("신호", "분석시간대 24시", input => input with { Hour = 24 }, false);
        foreach (var (value, ok) in new[] { (.25, true), (1.0, true), (.04, false), (4.1, false) })
            Case("신호", $"분석기간 {value}시간", input => input with { AnalysisPeriod = value }, ok);

        // 적색 우회전(표 8-40) 입력
        Case("우회전", "신호 횡단보도에서 보행녹색 미입력",
            input => All(input, a => a with { RightTiming = null, CrosswalkSignalized = true }), false);
        Case("우회전", "적색 우회전 금지", input => All(input, a => a with { RightTiming = null, ProhibitRightOnRed = true }), true);

        Console.WriteLine("제8장 신호교차로 입력 범위 점검 (구분|조건|판정|결과)");
        foreach (var row in rows) Console.WriteLine("  " + row);
        if (failures.Count > 0)
            throw new InvalidOperationException("신호교차로 입력 범위 점검 불일치:\n" + string.Join("\n", failures));
        Console.WriteLine($"제8장 신호교차로 입력 범위 점검 {rows.Count}건 · 기대와 일치");
    }
}
