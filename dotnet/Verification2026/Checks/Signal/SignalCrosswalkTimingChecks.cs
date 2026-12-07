using Khcm.Edition2026;

internal static class SignalCrosswalkTimingChecks
{
    public static void Verify()
    {
        const SignalDirection sb = SignalDirection.Southbound, nb = SignalDirection.Northbound;
        const SignalDirection eb = SignalDirection.Eastbound, wb = SignalDirection.Westbound;
        const SignalTurn through = SignalTurn.Through, leftThrough = SignalTurn.Left | SignalTurn.Through;
        SignalStage Phase(double green, params SignalPermission[] moves) => new()
        {
            Green = green, Yellow = 3, Permissions = moves,
        };
        SignalStage[] stages =
        [
            Phase(19, new SignalPermission(eb, leftThrough)),
            Phase(12, new(eb, through), new(wb, through)),
            Phase(19, new SignalPermission(wb, leftThrough)),
            Phase(23, new SignalPermission(nb, leftThrough)),
            Phase(33, new(nb, through), new(sb, through)),
            Phase(36, new SignalPermission(sb, leftThrough)),
        ];
        var input = new SignalInput
        {
            Stages = stages,
            Approaches = [new() { Direction = sb, CrosswalkMetres = 24 }],
        };
        Check(input.Cycle == 160 && SignalCrosswalk.EstimatedGreen(stages, sb, 24, 1) == (22, 31),
            "1현시 보호좌회전을 제외하고 2현시 시작에 보행녹색 31초 추정");
        Check(SignalCrosswalk.AvailableFor(stages, sb) == 34 && SignalCrosswalk.Shortfalls(input).Count == 0,
            "2~3현시 녹색 31초와 사이 황색 3초를 연속 구간으로 합산");
        SignalStage[] noCrossing = [stages[0], .. stages.Skip(3)];
        Check(SignalCrosswalk.EstimatedGreen(noCrossing, sb, 24, 1) is null,
            "보행 횡단과 상충하는 현시에는 보행녹색을 추정하지 않음");
        var leftOnly = new SignalInput
        {
            AutomaticPedestrianGreen = true,
            Stages = [Phase(57, new SignalPermission(sb, SignalTurn.Left)), Phase(65, new(eb, through), new(wb, through)),
                Phase(29, new SignalPermission(eb, leftThrough))],
            Approaches =
            [
                new() { Direction = sb, CrosswalkMetres = 22, CrosswalkSignalized = true, OpposingLanes = 2,
                    Lanes = [new(SignalTurn.Left), new(SignalTurn.Left), new(SignalTurn.Left), new(SignalTurn.Right)],
                    Left = new(240), Right = new(530) },
                new() { Direction = eb, Lanes = [new(SignalTurn.Left), new(SignalTurn.Left), new(through), new(through)],
                    Left = new(100), Through = new(400) },
                new() { Direction = wb, Lanes = [new(through), new(through), new(through), new(SignalTurn.Right)],
                    Through = new(400), Right = new(120) },
            ],
        };
        for (var rotation = 0; rotation < 4; rotation++)
        {
            var stem = leftOnly.Approaches[0];
            Check(leftOnly.Cycle == 160 && SignalCrosswalk.EstimatedGreen(leftOnly, stem) == (60, 29),
                $"{stem.Direction} · 직진 없는 줄기의 보행녹색 60초 시작, 29초 지속");
            var surveyed = leftOnly with
            {
                Approaches = [stem with { RightTiming = new(60, 29), SurveyedCrosswalkTiming = new(60, 29) },
                    .. leftOnly.Approaches.Skip(1)],
            };
            var automaticDelay = SignalAnalysis.Calculate(leftOnly).Delay;
            Check(automaticDelay.HasValue && automaticDelay == SignalAnalysis.Calculate(surveyed).Delay,
                $"{stem.Direction} · 자동 추정과 동일 조사값의 지체 일치");
            var shortGreen = leftOnly with { Stages = [leftOnly.Stages[0], leftOnly.Stages[1] with { Green = 20 }, leftOnly.Stages[2]] };
            Check(SignalCrosswalk.Shortfalls(shortGreen).Single().Direction == stem.Direction &&
                SignalCrosswalk.PedestrianMinimumGreens(shortGreen)[1] == 29,
                $"{stem.Direction} · 보행시간 부족과 최적화 최소녹색 반영");
            leftOnly = leftOnly with
            {
                Stages = leftOnly.Stages.Select(stage => stage with
                {
                    Permissions = stage.Permissions.Select(permission =>
                        permission with { Direction = SignalAnalysis.Clockwise(permission.Direction) }).ToArray(),
                }).ToArray(),
                Approaches = leftOnly.Approaches.Select(approach =>
                    approach with { Direction = SignalAnalysis.Clockwise(approach.Direction) }).ToArray(),
            };
        }
        foreach (var legs in new[] { 5, 6 })
        {
            var plan = SignalFiveLegGeometry.NewSingleApproachPlan(legs);
            var noPedestrian = plan with
            {
                Approaches = plan.Approaches.Select(approach => approach with
                {
                    Right = new(40),
                    RightTiming = new(0, 0) { NoPedestrianConflict = true },
                }).ToArray(),
            };
            var absent = SignalAnalysis.Calculate(noPedestrian).Delay;
            var legacy = noPedestrian with { Approaches = noPedestrian.Approaches.Select(approach =>
                approach with { RightTiming = null }).ToArray() };
            Check(absent == SignalAnalysis.Calculate(legacy).Delay, $"{legs}지 · 횡단보도 없는 기존 파일의 적색 우회전");
            var unsignalized = noPedestrian with
            {
                Approaches = noPedestrian.Approaches.Select(approach => approach with
                {
                    CrosswalkMetres = 200, CrosswalkSignalized = false,
                }).ToArray(),
            };
            foreach (var explicitPlan in new[] { false, true })
            {
                var stem = noPedestrian.Approaches[0];
                var geometry = plan.FiveLegGeometry!;
                var leftAndRight = noPedestrian with
                {
                    AutomaticPedestrianGreen = true,
                    Approaches = [stem with
                    {
                        Lanes = [new(SignalTurn.Left), new(SignalTurn.Right)], Left = new(45),
                        CrosswalkMetres = 12, CrosswalkSignalized = true, RightTiming = null,
                    }, .. legacy.Approaches.Skip(1)],
                    Stages = explicitPlan ? [plan.Stages[0] with { Permissions = [new(stem.Direction, SignalTurn.Left)] },
                        .. plan.Stages.Skip(1)] : plan.Stages,
                    FiveLegGeometry = explicitPlan ? geometry with
                        { Phases = geometry.Phases.Select(phase => phase with { ExplicitProtected = true }).ToArray() } : geometry,
                };
                var green = SignalCrosswalk.EstimatedGreen(leftAndRight, leftAndRight.Approaches[0]);
                Check(green is { Duration: 19 }, $"{legs}지 · 보호현시 {explicitPlan} · 직진 없는 갈래 보행녹색 추정");
                if (green is not { } window) continue;
                var surveyed = leftAndRight with
                {
                    Approaches = [leftAndRight.Approaches[0] with
                    {
                        RightTiming = new(window.Start, window.Duration), SurveyedCrosswalkTiming = new(window.Start, window.Duration),
                    }, .. leftAndRight.Approaches.Skip(1)],
                };
                Check(SignalAnalysis.Calculate(leftAndRight).Delay == SignalAnalysis.Calculate(surveyed).Delay,
                    $"{legs}지 · 보호현시 {explicitPlan} · 동일 조사값과 자동 추정 지체 일치");
            }
            var delay = SignalAnalysis.Calculate(unsignalized).Delay;
            Check(absent.HasValue && double.IsFinite(absent.Value) && absent == delay &&
                SignalCrosswalk.Shortfalls(unsignalized).Count == 0,
                $"{legs}지에서 무신호 횡단보도를 보행녹색 차단과 최소녹색 요구 없이 분석");
        }
        Console.WriteLine("제8장 보행녹색 추정 · 시작 22초, 필요 31초, 연속 가용 34초");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
