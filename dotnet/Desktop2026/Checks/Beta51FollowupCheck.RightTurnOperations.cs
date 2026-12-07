using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class Beta51FollowupCheck
{
    private static async Task CheckRightTurnOperations(SignalWindow signal, WorkspaceWindow workspace, string output, Action<bool, string> require)
    {
        const SignalDirection sb = SignalDirection.Southbound;
        var source = SignalExamples.FourLegBlank();
        source = source with
        {
            Name = "4지 우회전 운영 합성",
            Stages = source.Stages.Select(stage => stage with { Green = 30, MinimumGreen = 0 }).ToArray(),
            Approaches = source.Approaches.Select(a => a.Direction == sb ? a with
            {
                Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Right)],
                Left = new(25), Through = new(140), Right = new(75),
                CrosswalkMetres = 20, CrosswalkSignalized = true,
            } : a).ToArray(),
        };
        SignalInput Change(Func<SignalApproach, SignalApproach> change) => source with
        {
            Approaches = source.Approaches.Select(a => a.Direction == sb ? change(a) : a).ToArray(),
        };
        var noCrosswalk = Change(a => a with
        {
            CrosswalkMetres = 0, CrosswalkSignalized = null, RightTiming = new(0, 0) { NoPedestrianConflict = true },
        });
        var prohibited = Change(a => a with { ProhibitRightOnRed = true });
        var dedicated = Change(a => a with { DedicatedRightSignal = true, RightTiming = null }) with
        {
            Stages = source.Stages.Select(stage => stage with
            {
                Permissions = stage.Permissions.Select(move => move.Direction == sb
                    ? move with { Turns = move.Turns | SignalTurn.Right } : move).ToArray(),
            }).ToArray(),
        };
        var tabs = Field<TabControl>(signal, "tabs");
        var traffic = Field<TabPage>(signal, "trafficPage");
        var outcomes = new List<string> { "case,beta52_seconds,candidate_seconds,los,rtor_rtog_match,khcs_match" };
        var cases = new[]
        {
            ("01-signal-crosswalk", source, "보행녹색 기준 적색 우회전", 0),
            ("02-no-crosswalk", noCrosswalk, "횡단보도 없음 · 보행 차단 없이 적색 우회전", 0),
            ("03-no-right-on-red", prohibited, "적신호시 우회전 금지", 1),
            ("04-dedicated", dedicated, "우회전 전용신호(3현시)", 0),
        };

        async Task<(ComboBox Mode, Label Summary)> Open(SignalInput input, SignalDirection direction = sb)
        {
            Call(signal, "LoadInput", input, null);
            tabs.SelectedTab = traffic;
            Call(signal, "SelectTrafficDirection", direction);
            await Task.Delay(160);
            var controls = DesktopTheme.Descendants(traffic).ToArray();
            var mode = (ComboBox)controls.OfType<ReferenceField>().Single(field => field.Visible && field.FullLabel == "우회전 운영").EditorControl;
            var summary = controls.OfType<Label>().Single(label => label.Visible && label.AccessibleName == "우회전 운영 자동 판정");
            require(mode.Items.Cast<string>().SequenceEqual(["상시 우회전", "적신호시 우회전 금지"]), "우회전 운영 선택지 두 개");
            return (mode, summary);
        }

        static string[] RightRows(AnalysisSheet sheet) => sheet.Blocks.OfType<SheetTable>()
            .SelectMany(table => table.Placed.GroupBy(cell => cell.Row)
                .Where(row => row.Any(cell => cell.Cell.Text.Contains("RTOR", StringComparison.Ordinal) ||
                    cell.Cell.Text.Contains("RTOG", StringComparison.Ordinal)))
                .Select(row => string.Join("|", row.Select(cell => $"{cell.Column}:{cell.Cell.Text}")))).ToArray();

        foreach (var (key, reference, message, choice) in cases)
        {
            var (mode, summary) = await Open(reference);
            require(mode.SelectedIndex == choice && summary.Text.Contains(message, StringComparison.Ordinal), $"{key} · 선택지와 자동 판정");
            if (key == "01-signal-crosswalk")
            {
                mode.Focus();
                mode.DroppedDown = true;
                await Task.Delay(200);
                Capture(workspace.Bounds, Path.Combine(output, "00-two-choices.png"));
                mode.DroppedDown = false;
                await Task.Delay(100);
            }
            Capture(workspace.Bounds, Path.Combine(output, key + ".png"));
            var actual = (SignalInput)Call(signal, "ReadInput")!;
            var baseline = SignalAnalysis.Calculate(reference);
            require(Call(signal, "TryRun") is true, $"{key} · UI 분석 실행");
            var result = Field<SignalResult>(signal, "explainedResult");
            var expectedRows = RightRows(SignalAnalysisSheet.Build(reference, baseline));
            var actualRows = RightRows(SignalAnalysisSheet.Build(actual, result));
            require(result.Delay is double delay && baseline.Delay is double expected && Math.Abs(delay - expected) < 1e-8 &&
                result.Los == baseline.Los && expectedRows.Length > 0 && actualRows.SequenceEqual(expectedRows),
                $"{key} · beta.52 방식의 지체·LOS 및 분석지 RTOR/RTOG 일치");
            var baselineFile = Path.Combine(output, key + "-beta52.khcs");
            var actualFile = Path.Combine(output, key + ".khcs");
            SignalFiles.WriteOfficial(baselineFile, reference);
            SignalFiles.WriteOfficial(actualFile, actual);
            require(File.ReadAllLines(baselineFile).SequenceEqual(File.ReadAllLines(actualFile)),
                $"{key} · KHCS 교환 기록 일치");
            outcomes.Add(FormattableString.Invariant($"{key},{baseline.Delay:F8},{result.Delay:F8},{result.Los},true,true"));
        }
        File.WriteAllLines(Path.Combine(output, "comparison.csv"), outcomes);

        var savedConflict = Change(a => a with { RightTiming = new(0, 0) { NoPedestrianConflict = true } });
        var (legacyMode, legacySummary) = await Open(savedConflict);
        var retained = (SignalInput)Call(signal, "ReadInput")!;
        require(legacySummary.Text.Contains("파일에 저장된", StringComparison.Ordinal) &&
            retained.Approaches.Single(a => a.Direction == sb) is { CrosswalkSignalized: true, RightTiming.NoPedestrianConflict: true },
            "기존 무차단 설정과 신호 횡단보도 입력을 함께 유지");
        require(Call(signal, "TryRun") is true &&
            Field<SignalResult>(signal, "explainedResult").Delay == SignalAnalysis.Calculate(noCrosswalk).Delay,
            "기존 무차단을 저장값 그대로 계산");
        tabs.SelectedTab = traffic;
        typeof(ComboBox).GetMethod("OnSelectionChangeCommitted", Private)!.Invoke(legacyMode, [EventArgs.Empty]);
        require(!legacySummary.Text.Contains("파일에 저장된", StringComparison.Ordinal), "같은 항목을 다시 골라도 자동 판정으로 돌아감");

        var historical = Change(a => a with { DedicatedRightSignal = true, RightTiming = null });
        var (_, historicalSummary) = await Open(historical);
        require(historicalSummary.Text.Contains("파일에 저장된", StringComparison.Ordinal) &&
            ((SignalInput)Call(signal, "ReadInput")!).Approaches.Single(a => a.Direction == sb).DedicatedRightSignal,
            "현시에 ‘우’가 없는 구형 전용신호 플래그와 안내 유지");

        var (prohibit, dedicatedSummary) = await Open(dedicated);
        prohibit.SelectedIndex = 1;
        typeof(ComboBox).GetMethod("OnSelectionChangeCommitted", Private)!.Invoke(prohibit, [EventArgs.Empty]);
        var effective = ((SignalInput)Call(signal, "ReadInput")!).Approaches.Single(a => a.Direction == sb);
        require(dedicatedSummary.Text.Contains("전용신호 우선", StringComparison.Ordinal) &&
            effective is { DedicatedRightSignal: true, ProhibitRightOnRed: false }, "현시의 ‘우’가 적신호시 우회전 금지보다 우선");
    }
}
