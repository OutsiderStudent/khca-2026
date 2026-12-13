using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class SignalWorkflowCheck
{
    internal static int RunPedestrianRegression(string output)
    {
        Directory.CreateDirectory(output);
        using var log = new StreamWriter(Path.Combine(output, "log.txt")) { AutoFlush = true };
        void Require(bool passed, string test)
        {
            if (!passed) throw new InvalidOperationException(test);
            log.WriteLine($"통과 · {test}");
        }

        using var windows = new AnalysisWindows();
        AppMessage.Automatic = (message, _) => throw new InvalidOperationException($"예기치 않은 대화상자: {message}");
        windows.Start(null);
        var workspace = (WorkspaceWindow)windows.MainForm!;
        workspace.BeginInvoke(new Action(async () =>
        {
            try
            {
                await Task.Yield();
                workspace.WindowState = FormWindowState.Normal;
                var bounds = new Rectangle(Screen.FromControl(workspace).WorkingArea.Location, new Size(1280, 800));
                workspace.Bounds = bounds;
                Require(workspace.Bounds == bounds && workspace.DeviceDpi == 96, "1280×800 · Windows 96 DPI");
                windows.ShowSignal();
                var signal = (SignalWindow)workspace.ActiveAnalysis!;
                var tabs = Field<TabControl>(signal, "tabs");
                var phase = Field<TabPage>(signal, "phasePage");
                var traffic = Field<TabPage>(signal, "trafficPage");
                var resultPage = Field<TabPage>(signal, "resultPage");
                var baseline = PedestrianEstimateExample();
                var uTurnFolder = Subfolder(output, "u-turn-column");

                // Queue handle-created refreshes, replace the five-leg controls, and return to three legs
                // before the UI message loop can run those callbacks.
                foreach (var legs in new[] { 5, 6 })
                {
                    Call(signal, "LoadInput", SignalFiveLegGeometry.NewSingleApproachPlan(legs), null);
                    foreach (var (page, field) in new[] { ("lanePage", "fiveLegTabs"), ("trafficPage", "fiveTrafficTabs") })
                    {
                        tabs.SelectedTab = Field<TabPage>(signal, page);
                        _ = Field<TabControl>(signal, field).Handle;
                    }
                }
                Call(signal, "LoadInput", baseline, null);
                await Task.Delay(160);
                Require(((SignalInput)Call(signal, "ReadInput")!).Approaches.Count == 3,
                    "5→6→3지 탭 교체 후 대기 중이던 화면 갱신에 예외 없음");

                foreach (var (input, stem, key) in Cases(baseline))
                {
                    var project = Path.Combine(output, $"{input.Name}.khca26");
                    SignalFiles.Write(project, input);
                    signal.Open(project);
                    tabs.SelectedTab = phase;
                    if (input.FiveLegGeometry is null)
                    {
                        for (var stage = 0; stage < input.Stages.Count; stage++)
                        {
                            Call(signal, "SelectPhase", stage);
                            await Task.Yield();
                        }
                    }
                    else
                    {
                        var phases = Field<DataGridView>(signal, "fivePhases");
                        foreach (DataGridViewRow row in phases.Rows)
                        {
                            phases.CurrentCell = row.Cells[2];
                            await Task.Yield();
                        }
                    }

                    await Task.Delay(160);
                    if (key == "3-SB")
                    {
                        var rows = Field<DataGridView>(signal, "rightTraffic").Rows;
                        Require(Call(signal, "CurrentCrosswalkTiming", rows[(int)SignalDirection.Southbound]) is SignalCrosswalkTiming(60, 29) &&
                            Call(signal, "CurrentCrosswalkTiming", rows[(int)SignalDirection.Eastbound]) is SignalCrosswalkTiming(0, 32),
                            "3-SB · 자동 SB 60·29 / EB 0·32");
                        Capture(workspace.Bounds, Path.Combine(output, "01-phase-cards.png"));
                    }

                    tabs.SelectedTab = traffic;
                    Call(signal, "SelectTrafficDirection", stem);
                    await Task.Delay(160);
                    var active = (SignalInput)Call(signal, "ReadInput")!;
                    Require(active.AutomaticPedestrianGreen && active.Stages.All(stage => stage.PedestrianCrossings is null or { Count: 0 }),
                        $"{key} · 자동 추정, 현시 미지정, 현시 선택과 교통량 탭 전환");
                    if (key == "3-SB") Capture(workspace.Bounds, Path.Combine(output, "02-sb-traffic.png"));
                    if (input.FiveLegGeometry is not null)
                    {
                        var matrix = Field<DataGridView>(signal, "fiveVolumeMatrix");
                        Require(matrix.Columns.Cast<DataGridViewColumn>().All(column =>
                                !column.HeaderText.Contains("유턴", StringComparison.Ordinal)) &&
                            active.Approaches.All(approach => approach.UTurn.IsEmpty()),
                            $"{key} · 현행 비지원 유턴 열·교통량 없음");
                        Capture(workspace.Bounds, Path.Combine(uTurnFolder, key + ".png"));
                    }

                    Require(Call(signal, "TryRun") is true, $"{key} · 분석 실행");
                    tabs.SelectedTab = resultPage;
                    await Task.Delay(160);
                    var result = Field<SignalResult>(signal, "explainedResult");
                    Require(result.Delay.HasValue, $"{key} · 결과 탭");
                    if (key == "3-SB")
                    {
                        Require(result.Delay is double delay && Math.Abs(delay - 20.83477346) < 1e-7 && result.Los == "B",
                            "3-SB · 평균지체 20.83477346초/대 B");
                        Capture(workspace.Bounds, Path.Combine(output, "03-analysis-result.png"));
                    }

                    var sheet = signal.AnalyzeForExport() ?? throw new InvalidOperationException($"{key} · 분석지 생성 실패");
                    foreach (var extension in new[] { ".xlsx", ".pdf" })
                    {
                        var destination = Path.Combine(output, key + extension);
                        AnalysisSheetExport.Write(sheet, destination);
                        Require(new FileInfo(destination).Length > 0, $"{key} · {extension} 분석지 내보내기");
                    }

                    Require(Call(signal, "Save", false) is true, $"{key} · 저장");
                    signal.Open(project);
                    await Task.Delay(100);
                    var reopened = (SignalInput)Call(signal, "ReadInput")!;
                    Require(reopened.Approaches.Count == input.Approaches.Count && reopened.AutomaticPedestrianGreen &&
                        Call(signal, "TryRun") is true && Field<SignalResult>(signal, "explainedResult").Delay == result.Delay,
                        $"{key} · 재열기 후 분석값 유지");
                    ScreenCaptureGuard.RequireNoUnexpectedDialog(workspace.Bounds);
                    log.WriteLine($"예외 0건 · {key}");
                }
                await CheckUTurnColumns(signal, workspace, uTurnFolder, Require);
                await CheckRightTurnOperations(signal, workspace, Subfolder(output, "signal-operation"), Require);
                await CheckSharedPermissiveAndPhf(signal, workspace, Subfolder(output, "shared-permissive-phf"), Require);
                Environment.Exit(0);
            }
            catch (Exception error)
            {
                log.WriteLine(error);
                Environment.Exit(1);
            }
        }));
        Application.Run(windows);
        return 1;
    }

    private static IEnumerable<(SignalInput Input, SignalDirection Stem, string Key)> Cases(SignalInput baseline)
    {
        SignalDirection[] clockwise = [SignalDirection.Southbound, SignalDirection.Westbound,
            SignalDirection.Northbound, SignalDirection.Eastbound];
        string[] labels = ["SB", "WB", "NB", "EB"];
        for (var rotation = 0; rotation < clockwise.Length; rotation++)
        {
            SignalDirection Rotate(SignalDirection direction) => clockwise[(Array.IndexOf(clockwise, direction) + rotation) % 4];
            var label = $"3-{labels[rotation]}";
            yield return (baseline with
            {
                Name = label,
                Approaches = baseline.Approaches.Select(approach => approach with { Direction = Rotate(approach.Direction) }).ToArray(),
                Stages = baseline.Stages.Select(stage => stage with
                {
                    Permissions = stage.Permissions.Select(move => move with { Direction = Rotate(move.Direction) }).ToArray(),
                }).ToArray(),
            }, clockwise[rotation], label);
        }

        const SignalDirection nb = SignalDirection.Northbound;
        yield return (baseline with
        {
            Name = "4-SB",
            Approaches = [.. baseline.Approaches, new SignalApproach { Direction = nb, Lanes = [new(SignalTurn.Through)], Through = new(120) }],
            Stages = [.. baseline.Stages, new SignalStage { Green = 20, Permissions = [new(nb, SignalTurn.Through)] }],
        }, SignalDirection.Southbound, "4-SB");

        foreach (var legs in new[] { 5, 6 })
        {
            var plan = SignalFiveLegGeometry.NewSingleApproachPlan(legs);
            yield return (plan with
            {
                Name = legs + "-leg",
                AutomaticPedestrianGreen = true,
                Approaches = plan.Approaches.Select((approach, index) => approach with
                {
                    Left = new(30), Through = new(160), Right = new(70), RightTiming = null,
                    CrosswalkMetres = index == 0 ? 22 : 0, CrosswalkSignalized = index == 0,
                }).ToArray(),
            }, plan.Approaches[0].Direction, legs + "-leg");
        }
    }
}
