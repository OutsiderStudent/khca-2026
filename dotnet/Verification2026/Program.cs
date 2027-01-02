using Khcm.Edition2026;

return VerificationRunner.Run(args);

internal static partial class VerificationRunner
{
    internal static int Run(string[] args)
    {
        var selected = args.Length > 0 && args[0] == "--only" ? args.ElementAtOrDefault(1) : null;
        if (args.Length > 0 && args[0] == "--only")
        {
            string[] tools = ["signal", "diamond", "arterial", "pedestrian", "transit", "bicycle",
                "roundabout", "unsignalized", "highway", "connector", "weaving", "corridor", "multilane", "two-lane", "grade-separation"];
            if (args.Length != 2 || !tools.Contains(selected, StringComparer.Ordinal))
            {
                Console.Error.WriteLine("Usage: Verification2026 [output-directory] | --only <" + string.Join("|", tools) + ">");
                return 2;
            }
            args = [];
        }

        bool Include(string tool) => selected is null || selected == tool;
        if (selected is null)
        {
            RunResultNumberChecks();
            RunFacilityIntegerDisplayChecks();
            RunDefaultPhfChecks();
        }

        if (Include("signal"))
        {
            RunSignalReporting();
            RunSignalTiming(args);
            RunSignalMultileg(args);
            RunSignalCardinalFiles(args);
            RunSignalLeftRightExchange();
            RunSignalExclusiveRightQueue();
        }
        if (Include("diamond")) { RunDiamondHandbookChecks(args); DiamondPairChecks.Run(); }
        if (Include("arterial")) RunArterialHandbookChecks(args);
        var pedestrianCases = Include("pedestrian") ? RunPedestrianChecks(args) : null;
        if (Include("pedestrian") || Include("bicycle") || Include("arterial")) RunFacilityExchange(selected, pedestrianCases, args);
        if (Include("transit")) RunTransitHandbookChecks(args);
        if (Include("bicycle")) RunBicycleHandbookChecks(args);
        if (Include("roundabout")) RunRoundaboutHandbookChecks(args);
        if (Include("unsignalized")) RunUnsignalizedHandbookChecks(args);
        if (Include("highway")) RunHighwayHandbookChecks(args);
        if (Include("connector")) RunConnectorHandbookChecks(args);
        if (Include("weaving")) RunWeavingHandbookChecks(args);
        if (Include("corridor")) { RunHighwayCorridorChecks(args); FacilityTableChecks.RunCorridor(); }
        if (Include("multilane")) RunMultilaneHandbookChecks(args);
        if (Include("two-lane")) RunTwoLaneHandbookChecks(args);
        if (Include("grade-separation")) GradeSeparationChecks.Run(report: selected is not null); // 전체 실행의 기준 1,726줄은 늘리지 않는다.
        if (Include("signal"))
        {
            RunSignalManual(args);
            RunSignalSharedRightAndJunction(args);
            RunSignalProtectedUTurn(args);
            RunSignalPedestrianUTurn(args);
            RunSignalDedicatedUTurn(args);
        }
        return 0;
    }

    static void Check(bool condition, string details)
    {
        if (!condition) throw new InvalidOperationException(details);
    }
    static void Near(double? actual, double expected, double tolerance, string label) =>
        Check(actual is { } value && Math.Abs(value - expected) <= tolerance, $"{label}: {actual} / {expected}");
}
