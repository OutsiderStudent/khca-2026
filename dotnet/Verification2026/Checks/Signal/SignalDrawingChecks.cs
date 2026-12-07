using Khcm.Edition2026;

// Plan-drawing data (SignalApproach.Drawing): absent from files that never set it, kept through a native
// save and reopen, and without any effect on the calculation.
internal static class SignalDrawingChecks
{
    public static void Verify()
    {
        var fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal", "four-separate.khcs");
        VerifyRightBay();
        var folder = Directory.CreateTempSubdirectory("khcm26-signal-drawing-");
        try
        {
            var input = SignalFiles.Read(fixture);
            var plain = Path.Combine(folder.FullName, "plain.khcm26");
            SignalFiles.Write(plain, input);
            if (File.ReadAllText(plain).Contains("\"drawing\"", StringComparison.Ordinal))
                throw new InvalidOperationException("평면도 정보가 없는 파일에 drawing 항목이 생김");
            var again = Path.Combine(folder.FullName, "again.khcm26");
            SignalFiles.Write(again, SignalFiles.Read(plain));
            if (!File.ReadAllBytes(plain).AsSpan().SequenceEqual(File.ReadAllBytes(again)))
                throw new InvalidOperationException("평면도 정보가 없는 파일의 저장·재열기 결과가 달라짐");

            var drawings = new[] { new SignalApproachDrawing(true, 0), new SignalApproachDrawing(false, 60), new SignalApproachDrawing(true, 45.5),
                new SignalApproachDrawing(false, 0, 40) };
            // A drawing without a deceleration lane writes no decelerationMetres (files saved before keep their bytes).
            var withoutDeceleration = Path.Combine(folder.FullName, "acceleration-only.khcm26");
            SignalFiles.Write(withoutDeceleration, input with { Approaches = input.Approaches.Select(a => a with { Drawing = new(false, 60) }).ToArray() });
            if (File.ReadAllText(withoutDeceleration).Contains("decelerationMetres", StringComparison.Ordinal))
                throw new InvalidOperationException("감속차로가 없는 평면도 정보에 decelerationMetres 항목이 생김");
            var drawn = input with
            {
                Approaches = input.Approaches.Select((approach, i) => approach with { Drawing = drawings[i % drawings.Length] }).ToArray(),
            };
            var withDrawing = Path.Combine(folder.FullName, "drawing.khcm26");
            SignalFiles.Write(withDrawing, drawn);
            var reopened = SignalFiles.Read(withDrawing);
            for (var i = 0; i < drawn.Approaches.Count; i++)
                if (reopened.Approaches[i].Drawing != drawn.Approaches[i].Drawing)
                    throw new InvalidOperationException($"평면도 정보 저장·재열기 {drawn.Approaches[i].Direction}");
            var before = SignalAnalysis.Calculate(input);
            var after = SignalAnalysis.Calculate(reopened);
            if (before.Delay != after.Delay || before.Approaches.Count != after.Approaches.Count ||
                before.Approaches.Zip(after.Approaches).Any(pair => pair.First.Delay != pair.Second.Delay))
                throw new InvalidOperationException("평면도 정보가 계산 결과를 바꿈");
            Console.WriteLine($"신호교차로 평면도 정보 저장·재열기와 계산 불변 확인 (지체 {after.Delay:F3}초/대)");
        }
        finally { folder.Delete(true); }
    }
    private static void VerifyRightBay()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "SignalRightBay");
        SignalResult Calculate(string name) => SignalAnalysis.Calculate(SignalFiles.Read(Path.Combine(folder, name + ".khcm26")));
        var exclusive = Calculate("4-exclusive-0-off");
        foreach (var variant in new[] { "4-exclusive-0-off", "4-exclusive-0-on", "4-exclusive-85-off", "4-exclusive-85-on" })
        {
            var current = Calculate(variant);
            if (current.Delay != exclusive.Delay || current.Los != exclusive.Los ||
                !Comparison(current).SequenceEqual(Comparison(exclusive)))
                throw new InvalidOperationException($"우회전 전용차로 도면 정보가 계산 결과를 바꿈: {variant}");
            Print(variant, current);
        }
        var shared = Calculate("4-shared-0-off");
        var auxiliary = Calculate("4-shared-85-off");
        var west = SignalDirection.Westbound;
        if (shared.Delay == auxiliary.Delay ||
            shared.Approaches.Single(a => a.Direction == west).Capacity == auxiliary.Approaches.Single(a => a.Direction == west).Capacity)
            throw new InvalidOperationException("직·우 공용차로의 부가차로 길이가 계산에 반영되지 않음");
        Print("4-shared-0-off", shared);
        Print("4-shared-85-off", auxiliary);

        static IEnumerable<(SignalDirection Direction, double? Delay, double Capacity, string? Los)> Comparison(SignalResult result) =>
            result.Approaches.Select(a => (a.Direction, a.Delay, a.Capacity, a.Los));

        static void Print(string name, SignalResult result)
        {
            var wb = result.Approaches.Single(a => a.Direction == SignalDirection.Westbound);
            Console.WriteLine(FormattableString.Invariant(
                $"우회전 차로 도면 검증 {name} · 교차로 {result.Delay:F8}초/대 {result.Los} · WB {wb.Delay:F8}초/대, {wb.Capacity:F8}pcph, {wb.Los}"));
        }
    }

}
