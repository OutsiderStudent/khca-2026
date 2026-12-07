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
        var phase = Field<TabPage>(signal, "phasePage");
        const string restrictionLabel = "적신호시 우회전 금지 설정";
        var restriction = Field<ToggleSwitch>(signal, "cardinalRightRestriction");
        var permissive = Field<ToggleSwitch>(signal, "permissiveMode");
        var sketch = Field<SignalPlanSketch>(signal, "phaseSketch");
        Control RightTile() => DesktopTheme.Descendants(phase).Single(control => control.Visible && control.AccessibleName == "SB 우회전");
        bool RemovedCard() => !DesktopTheme.Descendants(traffic).OfType<RoundedGroupBox>().Any(box => box.Text == "신호 운영");
        var outcomes = new List<string> { "case,beta53_seconds,candidate_seconds,los,rtor_rtog_match,khcs_match" };
        var cases = new[]
        {
            ("01-signal-crosswalk", source, "보행녹색 기준 적색 우회전", 0),
            ("02-no-crosswalk", noCrosswalk, "횡단보도 없음 · 보행 차단 없이 적색 우회전", 0),
            ("03-no-right-on-red", prohibited, "적신호시 우회전 금지", 1),
            ("04-dedicated", dedicated, "우회전 전용신호(3현시)", 0),
        };

        async Task<Control> Open(SignalInput input)
        {
            Call(signal, "LoadInput", input, null);
            tabs.SelectedTab = phase;
            Call(signal, "SelectPhase", 0);
            restriction.Checked = false;
            await Task.Delay(160);
            require(restriction.Visible && DesktopTheme.Descendants(phase).OfType<ToggleSwitch>()
                .Any(toggle => toggle.Visible && toggle.Text == "비보호 좌회전 설정"), "현시 단계에서 두 설정 토글 표시");
            return RightTile();
        }

        static string[] RightRows(AnalysisSheet sheet) => sheet.Blocks.OfType<SheetTable>()
            .SelectMany(table => table.Placed.GroupBy(cell => cell.Row)
                .Where(row => row.Any(cell => cell.Cell.Text.Contains("RTOR", StringComparison.Ordinal) ||
                    cell.Cell.Text.Contains("RTOG", StringComparison.Ordinal)))
                .Select(row => string.Join("|", row.Select(cell => $"{cell.Column}:{cell.Cell.Text}")))).ToArray();

        foreach (var (key, reference, message, choice) in cases)
        {
            var tile = await Open(reference);
            require(tile.AccessibleDescription?.Contains(message, StringComparison.Ordinal) == true &&
                sketch.RightProhibitionPreview?.Invoke(sb) == (choice == 1), $"{key} · 우회전 칸 안내와 도면 금지 표시");
            var actual = (SignalInput)Call(signal, "ReadInput")!;
            var baseline = SignalAnalysis.Calculate(reference);
            require(Call(signal, "TryRun") is true, $"{key} · UI 분석 실행");
            var result = Field<SignalResult>(signal, "explainedResult");
            var expectedRows = RightRows(SignalAnalysisSheet.Build(reference, baseline));
            var actualRows = RightRows(SignalAnalysisSheet.Build(actual, result));
            require(result.Delay is double delay && baseline.Delay is double expected && Math.Abs(delay - expected) < 1e-8 &&
                result.Los == baseline.Los && expectedRows.Length > 0 && actualRows.SequenceEqual(expectedRows),
                $"{key} · beta.53 방식의 지체·LOS 및 분석지 RTOR/RTOG 일치");
            var baselineFile = Path.Combine(output, key + "-beta53.khcs");
            var actualFile = Path.Combine(output, key + ".khcs");
            SignalFiles.WriteOfficial(baselineFile, reference);
            SignalFiles.WriteOfficial(actualFile, actual);
            require(File.ReadAllLines(baselineFile).SequenceEqual(File.ReadAllLines(actualFile)),
                $"{key} · KHCS 교환 기록 일치");
            outcomes.Add(FormattableString.Invariant($"{key},{baseline.Delay:F8},{result.Delay:F8},{result.Los},true,true"));
        }
        File.WriteAllLines(Path.Combine(output, "comparison.csv"), outcomes);

        var savedConflict = Change(a => a with { RightTiming = new(0, 0) { NoPedestrianConflict = true } });
        var legacy = await Open(savedConflict);
        var retained = (SignalInput)Call(signal, "ReadInput")!;
        require(legacy.AccessibleDescription?.Contains("파일에 저장된", StringComparison.Ordinal) == true &&
            retained.Approaches.Single(a => a.Direction == sb) is { CrosswalkSignalized: true, RightTiming.NoPedestrianConflict: true },
            "기존 무차단 설정과 신호 횡단보도 입력을 함께 유지");
        require(Call(signal, "TryRun") is true &&
            Field<SignalResult>(signal, "explainedResult").Delay == SignalAnalysis.Calculate(noCrosswalk).Delay,
            "기존 무차단을 저장값 그대로 계산");

        var historical = Change(a => a with { DedicatedRightSignal = true, RightTiming = null });
        var historicalTile = await Open(historical);
        require(historicalTile.AccessibleDescription?.Contains("파일에 저장된", StringComparison.Ordinal) == true &&
            ((SignalInput)Call(signal, "ReadInput")!).Approaches.Single(a => a.Direction == sb).DedicatedRightSignal,
            "현시에 ‘우’가 없는 구형 전용신호 플래그와 안내 유지");

        var surveyed = Change(a => a with { RightTiming = new(0, 20) }) with { AutomaticPedestrianGreen = false };
        const SignalDirection eb = SignalDirection.Eastbound;
        // EB is red from 33 s onward. The SB-only phase begins at 66 s and does not use the WB U-turn exit.
        var uTurn = source with
        {
            AutomaticPedestrianGreen = false,
            Approaches = source.Approaches.Select(approach => approach.Direction == eb ? approach with
            {
                Lanes = [new(SignalTurn.Left | SignalTurn.UTurn), new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right)],
                UTurn = new(30), Left = new(175), Through = new(300), Right = new(80),
                CrosswalkMetres = 24, CrosswalkSignalized = true, SurveyedCrosswalkTiming = new(66, 20),
                RightTiming = new(66, 20), UTurnTiming = new(66, 20, ZoneMetres: 14),
            } : approach).ToArray(),
        };
        var legacyCases = new (string Key, SignalInput Input, Func<SignalApproach, bool> Retained)[]
        {
            ("prohibited", prohibited, a => a.ProhibitRightOnRed),
            ("surveyed", surveyed, a => a.RightTiming is { PedestrianGreenStart: 0, PedestrianGreenDuration: 20 }),
            ("saved-conflict", savedConflict, a => a.RightTiming?.NoPedestrianConflict == true && a.CrosswalkSignalized == true),
            ("u-turn", uTurn, a => a.UTurn.Total == 30 && a.UTurnTiming is { PedestrianGreenStart: 66, PedestrianGreenDuration: 20, IncludesProtectedLeft: true, ZoneMetres: 14 }),
        };
        var files = legacyCases.ToDictionary(test => test.Key, test => WriteFixture(test.Key, test.Input));
        var saveTest = WriteFixture("ui-save-on-open", source);

        foreach (var (key, file) in files)
            OpenWithSaveCheck(file, null, $"{key} · 검사 입력을 열 때 입력 검증 경고 0건");

        await Open(dedicated);
        restriction.Checked = true;
        Click(RightTile());
        var effective = ((SignalInput)Call(signal, "ReadInput")!).Approaches.Single(a => a.Direction == sb);
        require(RightTile().AccessibleDescription?.Contains("전용신호 우선", StringComparison.Ordinal) == true &&
            effective is { DedicatedRightSignal: true, ProhibitRightOnRed: false }, "현시의 ‘우’가 적신호시 우회전 금지보다 우선");

        OpenWithSaveCheck(saveTest, DialogResult.No, "변경 후 열기 · 저장 안 함");
        require(!South().ProhibitRightOnRed, "저장 안 함 응답 후 요청한 파일을 열고 원본 설정 유지");
        OpenWithSaveCheck(files["surveyed"], null, "변경 없이 다른 파일 열기 · 확인창 없음");
        OpenWithSaveCheck(saveTest, null, "저장 응답 검사용 파일 열기");
        tabs.SelectedTab = phase;
        Call(signal, "SelectPhase", 0);
        restriction.Checked = true;
        Click(RightTile());
        require(South().ProhibitRightOnRed, "저장 응답 검사용 파일에서 우회전 금지 지정");
        OpenWithSaveCheck(files["prohibited"], DialogResult.Yes, "변경 후 열기 · 저장");
        require(SignalFiles.Read(saveTest).Approaches.Single(a => a.Direction == sb).ProhibitRightOnRed,
            "저장 응답으로 실제 파일에 우회전 금지 기록");
        OpenWithSaveCheck(saveTest, null, "저장한 파일 다시 열기");
        require(South().ProhibitRightOnRed, "저장 후 다시 열면 우회전 금지 유지");

        foreach (var (key, input, retainedOnOpen) in legacyCases)
        {
            var native = files[key];
            var original = input.Approaches.Single(a => retainedOnOpen(a)).Direction;
            OpenWithSaveCheck(native, null, $"{key} · 기존 파일 열기");
            require(retainedOnOpen(((SignalInput)Call(signal, "ReadInput")!).Approaches.Single(a => a.Direction == original)),
                $"{key} · 기존 설정 표시용 입력 유지");
            require(Call(signal, "Save", false) is true, $"{key} · 프로그램 저장 명령");
            OpenWithSaveCheck(native, null, $"{key} · 프로그램으로 저장한 파일 다시 열기");
            var reopened = (SignalInput)Call(signal, "ReadInput")!;
            var expected = SignalAnalysis.Calculate(input);
            var result = SignalAnalysis.Calculate(reopened);
            require(retainedOnOpen(reopened.Approaches.Single(a => a.Direction == original)) &&
                Math.Abs(expected.Delay!.Value - result.Delay!.Value) < 1e-8 && expected.Los == result.Los,
                $"{key} · 기존 설정 및 결과 유지");
            var baselineFile = Path.Combine(output, key + "-legacy.khcs");
            var actualFile = Path.Combine(output, key + "-saved.khcs");
            SignalFiles.WriteOfficial(baselineFile, input with { Name = key });
            SignalFiles.WriteOfficial(actualFile, reopened);
            var exchanged = SignalFiles.Read(actualFile);
            require(File.ReadAllLines(baselineFile).SequenceEqual(File.ReadAllLines(actualFile)) &&
                (key != "u-turn" || retainedOnOpen(exchanged.Approaches.Single(a => a.Direction == original))) &&
                SignalAnalysis.Calculate(SignalFiles.Read(baselineFile)).Delay == SignalAnalysis.Calculate(exchanged).Delay,
                $"{key} · KHCS 왕복 결과 유지");
        }

        string WriteFixture(string key, SignalInput input)
        {
            var path = Path.Combine(output, key + ".khcm26");
            SignalFiles.Write(path, input with { Name = key });
            return path;
        }

        SignalApproach South() => ((SignalInput)Call(signal, "ReadInput")!).Approaches.Single(a => a.Direction == sb);

        void OpenWithSaveCheck(string path, DialogResult? expectedAnswer, string check)
        {
            var previous = AppMessage.Automatic;
            var count = 0;
            try
            {
                AppMessage.Automatic = (message, buttons) =>
                {
                    if (expectedAnswer is null || buttons != MessageBoxButtons.YesNoCancel ||
                        message != "변경한 입력값을 저장할까요?" || ++count != 1)
                        throw new InvalidOperationException($"{check} · 예기치 않은 대화상자 ({buttons}): {message}");
                    return expectedAnswer.Value;
                };
                signal.Open(path);
                require(count == (expectedAnswer.HasValue ? 1 : 0) && Field<string>(signal, "path") == path, check);
            }
            finally { AppMessage.Automatic = previous; }
        }

        foreach (var legs in new[] { 5, 6 })
        {
            Call(signal, "LoadInput", SignalFiveLegGeometry.NewSingleApproachPlan(legs), null);
            tabs.SelectedTab = phase;
            await Task.Delay(140);
            var mode = DesktopTheme.Descendants(phase).OfType<ToggleSwitch>().Single(toggle => toggle.Visible && toggle.Text == restrictionLabel);
            mode.Checked = true;
            var tile = DesktopTheme.Descendants(phase).First(control => control.Visible && control.Enabled &&
                control.GetType().Name == "FiveMovementTile" && !string.IsNullOrEmpty(control.AccessibleDescription));
            var roadName = tile.AccessibleName;
            Click(tile);
            require(tile.AccessibleDescription!.Contains("적신호시 우회전 금지", StringComparison.Ordinal), $"{legs}지 {roadName} · 우회전 금지 지정");
            InvokeKey(tile, Keys.Enter);
            require(!tile.AccessibleDescription!.Contains("적신호시 우회전 금지", StringComparison.Ordinal), $"{legs}지 {roadName} · Enter로 금지 해제");
            tabs.SelectedTab = traffic;
            require(RemovedCard(), $"{legs}지 교통량 탭에 신호 운영 카드 없음");
            var five = (SignalInput)Call(signal, "ReadInput")!;
            require(five.Approaches.All(a => a.UTurn.IsEmpty() && a.UTurnTiming is null &&
                !a.DedicatedUTurnSignal && a.Lanes.All(lane => !lane.Turns.HasFlag(SignalTurn.UTurn))),
                $"{legs}지 유턴 비지원 유지");
        }

        var bounds = workspace.Bounds;
        foreach (var size in new[] { new Size(1024, 720), new Size(1280, 800) })
        {
            workspace.Size = size;
            var gallery = Subfolder(output, $"{size.Width}x{size.Height}");
            await Open(source);
            tabs.SelectedTab = traffic;
            await Task.Delay(140);
            require(RemovedCard(), "4지 교통량 탭에 신호 운영 카드 없음");
            Capture(workspace.Bounds, Path.Combine(gallery, "01-traffic.png"));
            tabs.SelectedTab = phase;
            await MouseClick(permissive);
            require(permissive.Checked, $"{size.Width} · 마우스로 비보호 좌회전 설정 켜기");
            await Press(permissive, " ");
            require(!permissive.Checked, $"{size.Width} · Space로 비보호 좌회전 설정 끄기");
            await MouseClick(restriction);
            require(restriction.Checked, $"{size.Width} · 마우스로 적신호시 우회전 금지 설정 켜기");
            await Press(restriction, " ");
            require(!restriction.Checked, $"{size.Width} · Space로 적신호시 우회전 금지 설정 끄기");
            await Press(restriction, " ");
            require(restriction.Checked, $"{size.Width} · Space로 적신호시 우회전 금지 설정 다시 켜기");
            require(workspace.Size == size, $"{size.Width}×{size.Height} · 캡처 크기");
            Capture(workspace.Bounds, Path.Combine(gallery, "02-phase-switches.png"));
            await MouseClick(RightTile());
            require(sketch.RightProhibitionPreview?.Invoke(sb) == true, "마우스로 우회전 금지 지정");
            var tile = RightTile();
            require(tile.AccessibleDescription?.Contains("적신호시 우회전 금지", StringComparison.Ordinal) == true,
                "금지 칸의 툴팁 문구 확인");
            Cursor.Position = workspace.PointToScreen(new Point(12, 12));
            await Task.Delay(120);
            Cursor.Position = TileCenter(tile);
            await Task.Delay(700);
            Capture(workspace.Bounds, Path.Combine(gallery, "03-prohibited-tooltip.png"));
            await Press(tile, " ");
            require(sketch.RightProhibitionPreview?.Invoke(sb) == false, "Space로 우회전 금지 해제");
            await Press(RightTile(), "{ENTER}");
            require(sketch.RightProhibitionPreview?.Invoke(sb) == true, "Enter로 우회전 금지 지정");
            await Open(surveyed);
            Call(signal, "FocusRightPedestrianInput", sb);
            var surveyedButton = DesktopTheme.Descendants(phase).OfType<Button>().Single(button =>
                button.Focused && button.AccessibleName?.Contains("보행녹색 조사", StringComparison.Ordinal) == true);
            Form? openedDialog = null;
            using var timer = new System.Windows.Forms.Timer { Interval = 180 };
            timer.Tick += (_, _) =>
            {
                openedDialog = Form.ActiveForm;
                timer.Stop();
                if (openedDialog is not { } dialog || dialog == workspace) return;
                Capture(workspace.Bounds, Path.Combine(gallery, "04-pedestrian-dialog.png"), dialog);
                dialog.Close();
            };
            timer.Start();
            surveyedButton.PerformClick();
            require(openedDialog?.Text.Contains("횡단보도 보행녹색", StringComparison.Ordinal) == true,
                "조사값 표시 및 현시 카드에서 보행녹색 창 열기");
        }
        workspace.Bounds = bounds;

        static Point TileCenter(Control control) =>
            control.PointToScreen(new Point(control.Width / 2, control.Height / 2));

        static async Task MouseClick(Control control)
        {
            Cursor.Position = TileCenter(control);
            await Task.Delay(80);
            MouseButton(0x0002, 0, 0, 0, UIntPtr.Zero);
            MouseButton(0x0004, 0, 0, 0, UIntPtr.Zero);
            await Task.Delay(150);
        }

        async Task Press(Control control, string keys)
        {
            require(control.Focus(), $"키 입력 포커스 · {control.AccessibleName ?? control.Text}");
            SendKeys.SendWait(keys);
            await Task.Delay(150);
        }

        static void Click(Control tile) => typeof(Control).GetMethod("OnClick", Private)!.Invoke(tile, [EventArgs.Empty]);
        static void InvokeKey(Control tile, Keys key) =>
            tile.GetType().GetMethod("OnKeyDown", Private)!.Invoke(tile, [new KeyEventArgs(key)]);
    }
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "mouse_event")]
    private static extern void MouseButton(uint flags, uint x, uint y, uint data, UIntPtr extraInfo);
}
