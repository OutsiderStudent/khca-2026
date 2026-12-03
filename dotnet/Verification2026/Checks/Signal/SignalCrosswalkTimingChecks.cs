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
            var unsignalized = noPedestrian with
            {
                Approaches = noPedestrian.Approaches.Select(approach => approach with
                {
                    CrosswalkMetres = 200, CrosswalkSignalized = false,
                }).ToArray(),
            };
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
