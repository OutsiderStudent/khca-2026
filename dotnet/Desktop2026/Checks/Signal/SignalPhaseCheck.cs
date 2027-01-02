using System.Reflection;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Screen check for the phase input (KHCA-2026.exe --check-signal-phases <folder> <3·4-leg file> <5·6-leg file>):
// new phase defaults, reopening a file keeps its phase times, the drop-down / cards / table / timeline select
// the same phase, editing a time updates its card, more than 7 phases, the 5·6-leg branch phases, and an
// input error moves to its phase and cell. Writes log.txt and PNGs of the phase page; exit code 1 on failures.
internal static class SignalPhaseCheck
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    public static int Run(string folder, string cardinalFile, string fiveLegFile)
    {
        Directory.CreateDirectory(folder);
        using var log = TextWriter.Synchronized(new StreamWriter(Path.Combine(folder, "log.txt")) { AutoFlush = true });
        var failures = 0;
        void Check(bool ok, string what)
        {
            log.WriteLine($"{(ok ? "통과" : "실패")}: {what}");
            if (!ok) failures++;
        }
        // Program message windows answer at once (a Windows message box is closed by AppMessageAutoClose).
        AppMessage.Automatic = (text, buttons) =>
        {
            log.WriteLine("메시지 닫음");
            return buttons == MessageBoxButtons.OK ? DialogResult.OK : buttons == MessageBoxButtons.YesNo ? DialogResult.No : DialogResult.Cancel;
        };
        try
        {
            var windows = new AnalysisWindows();
            CheckPanelWheelScroll(Check);
            CheckInitialToolChoice(folder, Check);
            CheckRecentTools(folder, cardinalFile, Check);
            CheckOptimizationMenuAndApply(windows, folder, Check);
            CheckSaveConfirmation(windows, cardinalFile, folder, Check);
            CheckPhasePedestrians(windows, folder, Check);
            CheckRecordedClearance(windows, folder, Check);
            CheckRtorNumericBlanks(folder, Check);
            CheckOpposingLeftArrows(folder, Check);
            using (var guideWindow = new SignalWindow(windows, null))
            {
                guideWindow.Show();
                Pump();
                CheckFiveLegLaneGuides(guideWindow, folder, Check);
                CheckFiveProtectedEditor(guideWindow, folder, Check);
                CheckApproachRoadNames(guideWindow, cardinalFile, fiveLegFile, Check);
            }
            Check(ReleaseVersion.TryParse("0.1.0-beta.77", out var priorBeta) &&
                ReleaseVersion.TryParse("1.0.0-beta", out var firstBeta) &&
                ReleaseVersion.TryParse("1.0.1-beta", out var nextBeta) &&
                ReleaseVersion.TryParse("1.0.1", out var stableRelease) &&
                priorBeta.CompareTo(firstBeta) < 0 && firstBeta.CompareTo(nextBeta) < 0 &&
                nextBeta.CompareTo(stableRelease) < 0 && priorBeta.DisplayName() == "0.1.0-beta.77" &&
                firstBeta.DisplayName() == "베타 1.0.0" && firstBeta.ToString() == "1.0.0-beta",
                "이전·새 베타와 정식판 버전 순서 및 표시명");
            var updateOffer = new UpdateOffer(new ReleaseVersion(0, 1, 0, "beta.99"), "- 업데이트 알림 문구 정리", "", "", "", "");
            using (var update = new UpdateOfferForm(updateOffer, null))
            {
                update.Show();
                Pump();
                Check(Descendants(update).OfType<Label>().Any(label => label.Text == "새 업데이트가 있습니다."),
                    "업데이트 알림 제목 표시");
                var message = Descendants(update).OfType<Label>().Single(label => label.AccessibleName == "업데이트 안내");
                Check(message.Text.Split('\n') is [var restart, var save] &&
                    restart.EndsWith("다시 시작합니다.", StringComparison.Ordinal) &&
                    save.StartsWith("저장하지 않은 작업", StringComparison.Ordinal) && message.Visible &&
                    message.Text.Split('\n').All(line => TextRenderer.MeasureText(line, message.Font).Width <= message.MaximumSize.Width),
                    "접힌 업데이트 창에서 다시 시작 안내와 저장 안내를 각 한 줄로 표시");
                SaveVisibleForm(update, folder, "update-offer-closed");
                var originalWidth = message.MaximumSize.Width;
                var details = Descendants(update).OfType<Button>().Single(button => button.Text == "업데이트 내용 보기");
                details.PerformClick();
                Pump();
                Check(message.MaximumSize.Width > originalWidth &&
                    Descendants(update).OfType<Label>().Any(label => label.AccessibleName == "업데이트 내용" && label.Visible && !label.TabStop),
                    "업데이트 내용을 펼치면 안내 폭이 창 너비에 맞게 늘어남");
                SaveVisibleForm(update, folder, "update-offer-notes");
            }
            using var window = new SignalWindow(windows, null) { StartPosition = FormStartPosition.Manual, Location = Point.Empty, Size = new Size(1280, 860) };
            window.Show();
            Pump();
            T Field<T>(string name) => (T)typeof(SignalWindow).GetField(name, Private)!.GetValue(window)!;
            object? Call(string name, params object[] args) => typeof(SignalWindow).GetMethod(name, Private, args.Select(a => a.GetType()).ToArray())!.Invoke(window, args);
            var tabs = Field<TabControl>("tabs");
            var phasePage = Field<TabPage>("phasePage");
            var trafficPage = Field<TabPage>("trafficPage");
            var phases = Field<DataGridView>("phases");
            var picker = Field<ComboBox>("phasePicker");
            var cards = Field<PhaseCardStrip>("phaseCards");
            var cycle = Field<Label>("cycle");

            var lossEditor = Field<TextBox>("loss");
            var periodEditor = Field<TextBox>("period");
            var savedLoss = lossEditor.Text;
            var savedPeriod = periodEditor.Text;
            var timingMessages = new List<string>();
            var answerBeforeTiming = AppMessage.Automatic;
            AppMessage.Automatic = (text, _) => { timingMessages.Add(text); return DialogResult.OK; };
            try
            {
                tabs.SelectedIndex = 0;
                lossEditor.Text = "-1";
                periodEditor.Text = "4.01";
                Pump();
                var hints = Descendants(tabs.SelectedTab!).OfType<Label>()
                    .Where(label => label.Visible && label.AccessibleRole == AccessibleRole.Alert).ToArray();
                Check(timingMessages.Count == 0 && hints.Length == 2 &&
                    hints.Any(label => label.Text == "출발손실시간 (초)은 0 이상 10 이하여야 합니다.") &&
                    hints.Any(label => label.Text == "분석기간 (시간)은 0.05 이상 4 이하여야 합니다."),
                    "기본 시간 입력 중에는 범위를 벗어난 각 칸의 문구만 표시");
                tabs.SelectedTab = phasePage;
                Check(Call("TryRun") is false && timingMessages.Count == 1 &&
                    timingMessages[0] == "입력 오류 2개\n출발손실시간 (초)은 0 이상 10 이하여야 합니다." &&
                    tabs.SelectedIndex == 0 && lossEditor.ContainsFocus, "분석 실행 시 오류 수 안내와 첫 시간 입력칸 포커스");
            }
            finally
            {
                lossEditor.Text = savedLoss;
                periodEditor.Text = savedPeriod;
                AppMessage.Automatic = answerBeforeTiming;
            }
            Check(!Descendants(tabs.SelectedTab!).OfType<Label>().Any(label => label.Visible && label.AccessibleRole == AccessibleRole.Alert),
                "시간 입력을 바로잡으면 인라인 안내를 닫음");

            void CheckTrafficConditionHints(string layout)
            {
                tabs.SelectedTab = trafficPage;
                Pump();
                TextBox Editor(string name) => Descendants(trafficPage).OfType<TextBox>()
                    .Single(editor => editor.Visible && editor.AccessibleName == name);
                Pump();
                var factor = Editor("첨두시간계수 (PHF)");
                var arrival = Editor("녹색신호 도착률");
                var factorBefore = factor.Text;
                var arrivalBefore = arrival.Text;
                var messages = new List<string>();
                var previous = AppMessage.Automatic;
                AppMessage.Automatic = (message, _) => { messages.Add(message); return DialogResult.OK; };
                try
                {
                    Check(factor.Enabled && arrival.Enabled, $"{layout} 교통 조건 편집 가능");
                    bool Shown(string text) => Descendants(trafficPage).OfType<Label>()
                        .Any(label => label.Visible && label.AccessibleRole == AccessibleRole.Alert && label.Text == text);
                    factor.Text = "0";
                    arrival.Text = "1.1";
                    Pump();
                    Check(messages.Count == 0 && Shown("첨두시간계수 (PHF)은 0.01 이상 1 이하여야 합니다.") &&
                        Shown("녹색신호 도착률은 0 이상 1 이하여야 합니다."), $"{layout} 교통 조건 오류를 입력 중 인라인으로 표시");
                    tabs.SelectedTab = phasePage;
                    Check(Call("TryRun") is false && messages.Count == 1 &&
                        messages[0].StartsWith("입력 오류 2개\n", StringComparison.Ordinal) &&
                        messages[0].EndsWith("첨두시간계수 (PHF)은 0.01 이상 1 이하여야 합니다.", StringComparison.Ordinal) &&
                        tabs.SelectedTab == trafficPage && factor.ContainsFocus,
                        $"{layout} 분석 오류 수 안내와 첫 교통 조건 입력칸 포커스");
                    messages.Clear();
                    factor.Text = "0.01";
                    arrival.Text = "";
                    Pump();
                    Check(messages.Count == 0 && !Shown("첨두시간계수 (PHF)은 0.01 이상 1 이하여야 합니다.") &&
                        !Shown("녹색신호 도착률은 0 이상 1 이하여야 합니다."), $"{layout} PHF 하한과 선택 항목 공란은 허용");
                }
                finally
                {
                    factor.Text = factorBefore;
                    arrival.Text = arrivalBefore;
                    AppMessage.Automatic = previous;
                }
            }
            // Lanes added and removed on the plan (new analysis starts as a four-leg intersection).
            var lanesGrid = Field<DataGridView>("lanes");
            var sketch = Field<SignalPlanSketch>("sketch");
            int LanesOf(SignalDirection direction) => lanesGrid.Rows.Cast<DataGridViewRow>().Count(row => Equals(row.Tag, direction));
            void Raise(string name, params object[] args) =>
                ((Delegate?)typeof(SignalPlanSketch).GetField(name, Private)!.GetValue(sketch))?.DynamicInvoke(args);
            // New analysis: four legs without lanes (user decision 2026-12-01), each with its tab; lanes are added on the plan.
            var blankLegs = (Dictionary<SignalDirection, SignalTurn[]>)Call("Geometry")!;
            var laneTabCount = Field<TabControl>("laneDirections").TabCount;
            Check(blankLegs.Count == 4 && blankLegs.Values.All(turns => turns.Length == 0) && lanesGrid.Rows.Count == 0 && laneTabCount == 4,
                $"새 분석 · 접근로 {blankLegs.Count}개, 차로 {lanesGrid.Rows.Count}개, 방향 탭 {laneTabCount}개");
            tabs.SelectedTab = Field<TabPage>("inputPage");
            Pump();
            Save(window, folder, "phase-0-new-basic-1280");
            tabs.SelectedTab = Field<TabPage>("lanePage");
            Pump();
            Save(window, folder, "phase-0-new-blank-1280");
            tabs.SelectedTab = phasePage;
            Pump();
            var newSignal = SignalExamples.FourLegBlank(lanes: false);
            CheckCycleInLegend(cards, phases.Rows.Count * SignalStage.DefaultYellowSeconds, Check);
            Check(phases.Rows.Cast<DataGridViewRow>().All(row => Cell(row, 1) == "0" && Cell(row, 2) == "3" &&
                Cell(row, 3) == "0" && Cell(row, 4) == "0"), "새 분석의 황색 3초 및 녹색·전적색·최소녹색 0초");
            var rightDraft = Field<DataGridView>("rightTraffic");
            Check(rightDraft.Rows.Cast<DataGridViewRow>().All(row => Cell(row, 3) == "" && Cell(row, 4) == ""),
                "새 분석 우회전 보행녹색에 예제값이 남지 않음");
            Check(cycle.Text == "현시별 녹색시간을 입력하세요." &&
                ((PhaseCardStrip.Content)Call("PhaseCard", 1)!) is { Pending: true, Valid: false },
                "새 현시의 0초는 입력 대기 상태로 표시");
            SaveVisibleForm(window, folder, "signal-blank-phase-times");
            var phaseInputs = Descendants(cards).OfType<TextBox>().ToArray();
            var greenTime = phaseInputs.Single(editor => editor.AccessibleName == "1현시 녹색 (초)");
            var yellowTime = phaseInputs.Single(editor => editor.AccessibleName == "1현시 황색 (초)");
            greenTime.Text = "20";
            yellowTime.Text = "21";
            Pump();
            const string yellowError = "1현시 황색 (초)은 0 이상 20 이하여야 합니다.";
            Check(yellowTime.AccessibleDescription == yellowError &&
                Descendants(phasePage).OfType<Label>().Any(label => label.Visible && label.Text == yellowError),
                "현시 카드의 황색 범위 오류를 입력 중 표시");
            SaveVisibleForm(window, folder, "signal-phase-yellow-inline-error");
            yellowTime.Text = "3";
            Pump();
            Check(string.IsNullOrEmpty(yellowTime.AccessibleDescription) &&
                !Descendants(phasePage).OfType<Label>().Any(label => label.Visible && label.Text == yellowError),
                "황색을 고치면 현시 카드의 인라인 안내를 닫음");
            typeof(SignalWindow).GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!.Invoke(window, [newSignal, null]);
            tabs.SelectedTab = Field<TabPage>("resultPage");
            Pump();
            var resultPrompt = Field<Label>("resultPrompt");
            Check(resultPrompt.Visible && !Field<Panel>("resultView").Visible && resultPrompt.TextAlign == ContentAlignment.MiddleCenter &&
                resultPrompt.Bounds == tabs.SelectedTab!.ClientRectangle, "분석 전 결과 안내를 실제 결과 영역 중앙에 표시");
            SaveVisibleForm(window, folder, "signal-result-prompt-centered");
            tabs.SelectedTab = phasePage;
            Pump();
            var warning = (string)Call("DescribeInputError", "북향 우회전 차로 · 보행녹색 시작과 지속시간을 입력하세요.")!;
            Check(warning == "NB 횡단보도 길이를 입력하면 보행녹색을 추정합니다.",
                "횡단보도 길이가 없는 경우 보행녹색 자동 추정에 필요한 입력 안내");
            phases.Rows.Clear();
            cards.RefreshCards();
            Pump();
            CheckCycleInLegend(cards, 0, Check);
            SaveVisibleForm(window, folder, "phase-cycle-left-empty");
            typeof(SignalWindow).GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!.Invoke(window, [newSignal, null]);
            tabs.SelectedTab = Field<TabPage>("lanePage");
            Pump();
            Raise("LaneAddRequested", SignalDirection.Southbound);
            Pump();
            Check(LanesOf(SignalDirection.Southbound) == 1, $"빈 SB 접근로 + → 차로 {LanesOf(SignalDirection.Southbound)}");
            // The diagonal "+" works before every leg has lanes (user request 2026-12-01).
            var answerBeforeDiagonal = AppMessage.Automatic;
            AppMessage.Automatic = (_, _) => DialogResult.OK;
            Raise("DiagonalAddRequested", 4);
            Pump();
            AppMessage.Automatic = answerBeforeDiagonal;
            // Keep the unmarked SB lane and add unmarked first lanes for the other approaches.
            var earlyLanes = Field<DataGridView>("fiveLanes").Rows.Cast<DataGridViewRow>().ToArray();
            var unmarked = earlyLanes.Count(row => Cell(row, 2) is "" or "—");
            Check(Field<object?>("fiveLegTemplate") is not null && earlyLanes.Length == 5 && unmarked == 5,
                $"차로 없는 접근로가 있어도 + NWB → 5지 · 차로 {earlyLanes.Length}개 (미지정 {unmarked}개)");
            tabs.SelectedTab = Field<TabPage>("lanePage");
            Pump();
            Save(window, folder, "phase-0-new-blank-diagonal-1280");
            typeof(SignalWindow).GetField("dirty", Private)!.SetValue(window, false);
            typeof(SignalWindow).GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!.Invoke(window, [SignalExamples.FourLegBlank(), null]);
            Pump();
            Check(new[] { SignalDirection.Northbound, SignalDirection.Southbound, SignalDirection.Eastbound, SignalDirection.Westbound }.All(direction => LanesOf(direction) == 3), "4지 3차로 시작값 불러오기 · 접근로마다 3차로");
            // Crosswalk from the plan: WB leg 20 m; with ‘보행녹색’ unchecked the WB approach's own crosswalk gets
            // 7 + 20 / 1.0 = 27 s of pedestrian green from the first crossing (SB) through green after WB's green: 66 s (편람 표 8-10).
            phases[5 + (int)SignalDirection.Southbound, 2].Value = "직";
            var crosswalkGrid = Field<DataGridView>("rightTraffic");
            var keepCrosswalkAnswer = SignalWindow.CrosswalkAnswer;
            SignalWindow.CrosswalkAnswer = _ => "20";
            Raise("CrosswalkEditRequested", SignalDirection.Westbound);
            Pump();
            SignalWindow.CrosswalkAnswer = keepCrosswalkAnswer;
            typeof(SignalWindow).GetField("usesSurveyedPedestrianGreens", Private)!.SetValue(window, false);
            Call("Changed");
            Pump();
            var nbStart = Cell(crosswalkGrid.Rows[(int)SignalDirection.Westbound], 3);
            var nbDuration = Cell(crosswalkGrid.Rows[(int)SignalDirection.Westbound], 4);
            var uTurnStart = Cell(Field<DataGridView>("uTurnTraffic").Rows[(int)SignalDirection.Westbound], 4);
            var crosswalkRead = (SignalInput)Call("ReadInput")!;
            Check(Cell(crosswalkGrid.Rows[(int)SignalDirection.Westbound], 15) == "20" && nbDuration == "27" && nbStart == "66" && uTurnStart == "66" &&
                    crosswalkRead.Approaches.Single(a => a.Direction == SignalDirection.Westbound).CrosswalkMetres == 20,
                $"평면도 횡단보도 WB 20 m → WB 추정 보행녹색 시작 {nbStart}초 · 지속 {nbDuration}초 · 유턴 시작 {uTurnStart}초 (기대 66·27)");
            tabs.SelectedTab = Field<TabPage>("lanePage");
            Pump();
            Save(window, folder, "phase-0-crosswalk-1280");
            // An 80 m crosswalk needs 87 s; the crossing SB and NB phases give 30 + 3 + 30 = 63 s: the estimate stops at 63 s,
            // the shortfall is reported, and optimisation asks the SB phase for 87 − 33 = 54 s.
            SignalWindow.CrosswalkAnswer = _ => "80";
            Raise("CrosswalkEditRequested", SignalDirection.Westbound);
            Pump();
            SignalWindow.CrosswalkAnswer = keepCrosswalkAnswer;
            var shortInput = (SignalInput)Call("ReadInput")!;
            var shortText = SignalWindow.PedestrianShortfallText(shortInput);
            var shortMinimums = SignalCrosswalk.PedestrianMinimumGreens(shortInput);
            Check(Cell(crosswalkGrid.Rows[(int)SignalDirection.Westbound], 4) == "63" && shortText?.Contains("필요 87초 / 확보 63초") == true &&
                    shortMinimums[2] == 54,
                $"보행시간 부족 · 추정 {Cell(crosswalkGrid.Rows[(int)SignalDirection.Westbound], 4)}초 · {shortText} · 최적화 최소녹색 {string.Join("/", shortMinimums)}");
            typeof(SignalWindow).GetField("usesSurveyedPedestrianGreens", Private)!.SetValue(window, true);
            Call("Changed");
            Pump();
            var lanesBefore = LanesOf(SignalDirection.Eastbound);
            using (var shown = (LaneMarkingDialog)typeof(SignalWindow).GetMethod("CreateLaneMarkingDialog", Private)!
                .Invoke(window, [SignalDirection.Northbound, 1, true])!)
            {
                shown.Show(window);
                Pump();
                var markingTiles = Descendants(shown).Where(control => control.AccessibleRole == AccessibleRole.PushButton &&
                    control.AccessibleName is { Length: > 2 } label && char.IsAsciiDigit(label[0]) && label[1] == '.').ToArray();
                Check(markingTiles.Select(tile => tile.AccessibleName).SequenceEqual(
                        ["1. 유·좌", "2. 유", "3. 좌", "4. 직", "5. 우", "6. 좌·직", "7. 좌·직·우", "8. 직·우", "9. 좌·우", "0. 초기화"]) &&
                    markingTiles.GroupBy(tile => tile.Top).Select(row => row.Count()).SequenceEqual([5, 5]),
                    "노면표시 선택 · 두 줄에 5개씩 정렬하고 마지막에 초기화");
                var cardRight = markingTiles.Max(tile => shown.PointToClient(tile.PointToScreen(new Point(tile.Width, 0))).X);
                Check(shown.ClientSize.Width - cardRight is > 0 and var margin && margin <= DesktopTheme.Px(shown, 30),
                    "신호교차로 노면표시 창 너비를 카드 5열에 맞춤");
                Save(shown, folder, "phase-0-marking-picker");
                shown.Close();
            }
            var northRows = lanesGrid.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, SignalDirection.Northbound)).ToArray();
            var originalMarkings = northRows.Select(row => Cell(row, 2)).ToArray();
            using (var resetPicker = (LaneMarkingDialog)typeof(SignalWindow).GetMethod("CreateLaneMarkingDialog", Private)!
                .Invoke(window, [SignalDirection.Northbound, 1, false])!)
            {
                typeof(LaneMarkingDialog).GetMethod("OnKeyDown", Private)!.Invoke(resetPicker, [new KeyEventArgs(Keys.D0)]);
                Check((northRows.Length > 2 ? resetPicker.Lane == 2 : resetPicker.DialogResult == DialogResult.OK) && Cell(northRows[1], 2) == SignalAnalysis.TurnName(SignalTurn.None) &&
                    northRows.Where((_, index) => index != 1).Select(row => Cell(row, 2))
                        .SequenceEqual(originalMarkings.Where((_, index) => index != 1)),
                    "초기화 단축키 0은 선택 차로의 노면표시만 지움");
                northRows[1].Cells[2].Value = originalMarkings[1];
                Pump();
            }
            // Marking picker in batch mode: each choice sets a lane and moves on; it closes after the last lane.
            using (var picker2 = (LaneMarkingDialog)typeof(SignalWindow).GetMethod("CreateLaneMarkingDialog", Private)!
                .Invoke(window, [SignalDirection.Eastbound, 0, true])!)
            {
                var keyDown = typeof(LaneMarkingDialog).GetMethod("OnKeyDown", Private)!;
                foreach (var key in new[] { Keys.D6, Keys.NumPad4, Keys.D5 })
                    keyDown.Invoke(picker2, [new KeyEventArgs(key)]);
                Pump();
                var marks = lanesGrid.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, SignalDirection.Eastbound))
                    .Select(row => Convert.ToString(row.Cells[2].Value)).ToArray();
                Check(string.Join("/", marks) == "좌·직/직/우" && picker2.DialogResult == DialogResult.OK,
                    $"노면표시 일괄 수정 EB → {string.Join("/", marks)} · 닫힘 {picker2.DialogResult}");
            }
            tabs.SelectedTab = Field<TabPage>("lanePage");
            Pump();
            Save(window, folder, "phase-0-plan-four-leg-1280");
            Raise("LaneAddRequested", SignalDirection.Eastbound);
            Pump();
            Check(LanesOf(SignalDirection.Eastbound) == lanesBefore + 1, $"평면도 + → EB 차로 {lanesBefore} → {LanesOf(SignalDirection.Eastbound)}");
            Raise("LaneRemoveRequested", SignalDirection.Eastbound, 0);
            Pump();
            Check(LanesOf(SignalDirection.Eastbound) == lanesBefore, $"평면도 차로 삭제 → EB 차로 {LanesOf(SignalDirection.Eastbound)}");
            while (LanesOf(SignalDirection.Southbound) > 0) { Raise("LaneRemoveRequested", SignalDirection.Southbound, 0); Pump(); }
            Check(LanesOf(SignalDirection.Southbound) == 0, "SB 차로 모두 삭제 (3지)");
            tabs.SelectedTab = Field<TabPage>("lanePage");
            Pump();
            Save(window, folder, "phase-0-plan-lanes-1280");
            Raise("LaneAddRequested", SignalDirection.Southbound);
            Pump();
            Check(LanesOf(SignalDirection.Southbound) == 1, "없는 SB 접근로에 차로 추가");
            // Right-click "접근로 삭제" on the plan removes every lane of the approach (answered OK), then SB comes back.
            var keepAnswer = AppMessage.Automatic;
            AppMessage.Automatic = (_, _) => DialogResult.OK;
            Raise("ApproachRemoveRequested", SignalDirection.Southbound);
            Pump();
            AppMessage.Automatic = keepAnswer;
            Check(LanesOf(SignalDirection.Southbound) == 0, $"평면도 접근로 삭제 → SB 차로 {LanesOf(SignalDirection.Southbound)}");
            Raise("LaneAddRequested", SignalDirection.Southbound);
            Pump();
            var fourLegStages = ((SignalInput)Call("ReadInput")!).Stages.Count;
            var mainPages = tabs.TabPages.Cast<TabPage>().ToArray();
            tabs.SelectedTab = Field<TabPage>("lanePage");
            // "+ SEB": the four-leg plan becomes a 5-leg plan with one more leg (message answered OK).
            var previousAnswer = AppMessage.Automatic;
            AppMessage.Automatic = (_, _) => DialogResult.OK;
            Raise("DiagonalAddRequested", 10);
            Pump();
            AppMessage.Automatic = previousAnswer;
            // The new SEB leg starts with one unmarked lane; a 5·6-leg input is read once every lane is marked.
            foreach (var row in Field<DataGridView>("fiveLanes").Rows.Cast<DataGridViewRow>().Where(row => Cell(row, 2) is "" or "—"))
                row.Cells[2].Value = "직";
            Pump();
            var diagonal = (SignalInput)Call("ReadInput")!;
            Check(tabs.SelectedTab == Field<TabPage>("lanePage") && mainPages.SequenceEqual(tabs.TabPages.Cast<TabPage>()) &&
                Field<TabControl>("fiveLegTabs").TabCount == 5, "대각선 접근로를 추가해도 기존 화면과 상위 탭 유지");
            Check(diagonal.FiveLegGeometry?.Legs.Count == 5 && diagonal.FiveLegGeometry.Legs.Any(leg => leg.Clock == 10) &&
                    diagonal.Approaches.Single(a => a.Direction == SignalDirection.Eastbound).Lanes.Count == 3,
                $"+ SEB → {diagonal.FiveLegGeometry?.Legs.Count ?? 4}지 (시계 {string.Join("/", diagonal.FiveLegGeometry?.Legs.Select(leg => leg.Clock) ?? [])})");
            tabs.SelectedTab = Field<TabPage>("lanePage");
            Pump();
            Save(window, folder, "phase-0-diagonal-seb-1280");
            // Removing the diagonal leg again returns to the 4-leg input with its phases (user request 2026-12-01), and
            // adding it once more gives the same 5-leg plan.
            var sebPlan = Field<SignalPlanSketch>("fiveSketch");
            var sebLeg = diagonal.FiveLegGeometry!.Legs.Single(leg => leg.Clock == 10);
            var sebDirection = sebLeg.Direction;
            var addFiveLane = (Delegate)typeof(SignalPlanSketch).GetField("LaneAddRequested", Private)!.GetValue(sebPlan)!;
            var removeFiveLane = (Delegate)typeof(SignalPlanSketch).GetField("LaneRemoveRequested", Private)!.GetValue(sebPlan)!;
            var fiveLaneGrid = Field<DataGridView>("fiveLanes");
            int SebLanes() => fiveLaneGrid.Rows.Cast<DataGridViewRow>().Count(row => Equals(row.Tag, sebLeg.Id));
            addFiveLane.DynamicInvoke(sebDirection);
            Pump();
            var addedLane = SebLanes() == 2;
            removeFiveLane.DynamicInvoke(sebDirection, 1);
            Pump();
            Check(addedLane && SebLanes() == 1 &&
                typeof(SignalPlanSketch).GetField("LaneSelected", Private)!.GetValue(sebPlan) is Delegate,
                "5지 도면에서 차로 수와 노면표시 편집 연결");
            var legPages = Field<TabControl>("fiveLegTabs");
            legPages.SelectedTab = legPages.TabPages.Cast<TabPage>().Single(page => Equals(page.Tag, sebLeg.Id));
            Pump();
            var lanePage = Field<TabPage>("lanePage");
            Check(!Descendants(lanePage).OfType<Button>().Any(button => button.Text is
                    "접근로 삭제" or "차로 추가" or "선택 차로 삭제" or "노면표시 일괄 수정") &&
                Descendants(lanePage).OfType<Label>().Any(label => label.Visible && label.Text.Contains("오른쪽 클릭", StringComparison.Ordinal)) &&
                sebPlan.ApproachCanRemove?.Invoke(sebDirection) == true,
                "차로 편집 버튼 정리 · 도면 아래 접근로 삭제 안내 표시");
            var legStepper = Descendants(legPages.SelectedTab!).OfType<LaneCountEditor>().Single();
            var legMinus = Descendants(legStepper).OfType<Button>().Single(button => button.AccessibleName == "차로 수 줄이기");
            var legPlus = Descendants(legStepper).OfType<Button>().Single(button => button.AccessibleName == "차로 수 늘리기");
            var singleLaneIsMinimum = !legMinus.Enabled;
            var fifthQueue = Descendants(legStepper).OfType<TextBox>().Single(box => box.AccessibleName == "1차로 초기대기차량 (대)");
            fifthQueue.Text = "5";
            Check(fifthQueue.Enabled && Cell(fiveLaneGrid.Rows.Cast<DataGridViewRow>().Single(row => Equals(row.Tag, sebLeg.Id)), 7) == "5",
                "5지 차로의 분기별 초기대기 직접 편집");
            Check(LaneInputLegendAligned(legStepper), "5지 차로 구성 · 조절기 아래 왼쪽 범례와 입력행 정렬");
            legPlus.PerformClick();
            Pump();
            var twoLanes = SebLanes() == 2 && legMinus.Enabled;
            legMinus.PerformClick();
            Pump();
            Check(singleLaneIsMinimum && twoLanes && SebLanes() == 1 && !legMinus.Enabled,
                "5지 차로 수 스테퍼로 해당 접근로 편집 · 최소 한 차로 유지");
            ((Delegate)typeof(SignalPlanSketch).GetField("ApproachRemoveRequested", Private)!.GetValue(sebPlan)!).DynamicInvoke(sebDirection);
            Pump();
            var backToFour = (SignalInput)Call("ReadInput")!;
            Check(backToFour.FiveLegGeometry is null && backToFour.Stages.Count == fourLegStages && backToFour.Approaches.Count == 4,
                $"SEB 삭제 → {backToFour.Approaches.Count}지 · 현시 {backToFour.Stages.Count}개 (추가 전 {fourLegStages}개)");
            Raise("DiagonalAddRequested", 10);
            Pump();
            foreach (var row in Field<DataGridView>("fiveLanes").Rows.Cast<DataGridViewRow>().Where(row => Cell(row, 2) is "" or "—"))
                row.Cells[2].Value = "직";
            Pump();
            // "+ SWB" on the 5-leg plan makes it 6-leg; no diagonal is offered beyond 6 legs. The new SEB lane is unmarked:
            // mark it first (a 5·6-leg file is read only with every lane marked).
            foreach (var row in Field<DataGridView>("fiveLanes").Rows.Cast<DataGridViewRow>().Where(row => Cell(row, 2) is "" or "—"))
                row.Cells[2].Value = "직";
            Pump();
            AppMessage.Automatic = (_, _) => DialogResult.OK;
            var fivePlan = Field<SignalPlanSketch>("fiveSketch");
            var originalPage = tabs.SelectedTab;
            var originalLeg = Field<TabControl>("fiveLegTabs").SelectedTab?.Text;
            var scrollingLane = Field<TableLayoutPanel>("fiveLaneEditor");
            scrollingLane.AutoScrollPosition = new Point(0, 80);
            var originalPosition = scrollingLane.AutoScrollPosition;
            ((Delegate?)typeof(SignalPlanSketch).GetField("DiagonalAddRequested", Private)!.GetValue(fivePlan))?.DynamicInvoke(2);
            Pump();
            Check(tabs.SelectedTab == originalPage && Field<TabControl>("fiveLegTabs").SelectedTab?.Text == originalLeg &&
                Field<TableLayoutPanel>("fiveLaneEditor").AutoScrollPosition == originalPosition,
                "5지에서 6지로 전환해도 열린 화면, 선택 접근로와 편집 영역 스크롤을 유지");
            AppMessage.Automatic = previousAnswer;
            foreach (var row in Field<DataGridView>("fiveLanes").Rows.Cast<DataGridViewRow>().Where(row => Cell(row, 2) is "" or "—"))
                row.Cells[2].Value = "직";
            Pump();
            var sixLegs = (SignalInput)Call("ReadInput")!;
            Check(sixLegs.FiveLegGeometry?.Legs.Count == 6 && sixLegs.FiveLegGeometry.Legs.Any(leg => leg.Clock == 2) &&
                    sixLegs.Approaches.Single(a => a.Direction == SignalDirection.Eastbound).Lanes.Count == 3,
                $"+ SWB → {sixLegs.FiveLegGeometry?.Legs.Count}지 (시계 {string.Join("/", sixLegs.FiveLegGeometry?.Legs.Select(leg => leg.Clock) ?? [])})");
            var sixPlan = Field<SignalPlanSketch>("fiveSketch");
            Check(typeof(SignalPlanSketch).GetField("DiagonalAddRequested", Private)!.GetValue(sixPlan) is null, "6지 평면도에는 대각선 추가 없음");
            Save(window, folder, "phase-0-six-leg-1280");
            // 5·6 legs: crosswalk from the plan and the estimated pedestrian green of the leg (user decision 2026-12-01).
            typeof(SignalWindow).GetField("usesSurveyedPedestrianGreens", Private)!.SetValue(window, false);
            Call("Changed");
            Pump();
            var keepSixAnswer = SignalWindow.CrosswalkAnswer;
            SignalWindow.CrosswalkAnswer = _ => "15";
            ((Delegate?)typeof(SignalPlanSketch).GetField("CrosswalkEditRequested", Private)!.GetValue(sixPlan))?.DynamicInvoke(SignalDirection.Southbound);
            Pump();
            SignalWindow.CrosswalkAnswer = keepSixAnswer;
            Call("Changed");
            Pump();
            var sbRoad = (DataGridViewRow?)typeof(SignalWindow).GetMethod("FiveRoadRow", Private)!.Invoke(window, [SignalDirection.Southbound]);
            var sixRead = (SignalInput)Call("ReadInput")!;
            Check(sbRoad is not null && Cell(sbRoad, 21) == "15" && Cell(sbRoad, 8) == "22" &&
                    sixRead.Approaches.Single(a => a.Direction == SignalDirection.Southbound).CrosswalkMetres == 15,
                $"6지 평면도 횡단보도 SB 15 m → 보행녹색 시작 {(sbRoad is null ? "" : Cell(sbRoad, 7))}초 · 지속 {(sbRoad is null ? "" : Cell(sbRoad, 8))}초 (기대 22)");
            tabs.SelectedTab = Field<TabPage>("lanePage");
            Pump();
            Save(window, folder, "phase-0-six-leg-crosswalk-1280");
            var editSixCrosswalk = (Delegate)typeof(SignalPlanSketch).GetField("CrosswalkEditRequested", Private)!.GetValue(sixPlan)!;
            try
            {
                SignalWindow.CrosswalkAnswer = _ => "0.0";
                editSixCrosswalk.DynamicInvoke(SignalDirection.Southbound);
                Pump();
                var withoutCrosswalk = (SignalInput)Call("ReadInput")!;
                var sixFile = Path.Combine(folder, "six-crosswalk-deleted.khca26");
                SignalFiles.Write(sixFile, withoutCrosswalk);
                Check(sixPlan.Crosswalk?.Invoke(SignalDirection.Southbound) == 0 &&
                    SignalFiles.Read(sixFile).Approaches.Single(a => a.Direction == SignalDirection.Southbound)
                        is { CrosswalkMetres: 0, RightTiming: { NoPedestrianConflict: true, PedestrianGreenDuration: 0 } },
                    "6지 횡단보도 삭제 시 도면과 보행녹색을 지우고 자체 파일에 횡단보도 없는 적색 우회전 보존");
                SignalWindow.CrosswalkAnswer = _ => "15";
                editSixCrosswalk.DynamicInvoke(SignalDirection.Southbound);
                Pump();
            }
            finally { SignalWindow.CrosswalkAnswer = keepSixAnswer; }
            var swb = sixRead.FiveLegGeometry!.Legs.Single(leg => leg.Clock == 2);
            var sixPhaseGrid = Field<DataGridView>("fivePhases");
            var sbMain = sixRead.FiveLegGeometry.Phases.ToList().FindIndex(phase =>
                phase.From == sixRead.FiveLegGeometry.Legs.Single(leg => leg.Direction == SignalDirection.Southbound).Id);
            sixPhaseGrid[2, sbMain].Value = "37";
            ((Delegate?)typeof(SignalPlanSketch).GetField("ApproachRemoveRequested", Private)!.GetValue(sixPlan))?.DynamicInvoke(swb.Direction);
            Pump();
            var reduced = (SignalInput)Call("ReadInput")!;
            checkFiveStages(reduced);
            void checkFiveStages(SignalInput plan)
            {
                Check(plan.FiveLegGeometry is { Legs.Count: 5 } reducedGeometry && reducedGeometry.Legs.All(leg => leg.Id != swb.Id) &&
                    reducedGeometry.Phases.Count == 5 && plan.Stages.All(stage => stage.Permissions.Count == 1) &&
                    plan.Stages.Any(stage => stage.For(SignalDirection.Southbound).HasFlag(SignalTurn.Through) && stage.Green == 37) &&
                    plan.Approaches.Single(approach => approach.Direction == SignalDirection.Southbound).CrosswalkMetres == 15,
                    "SWB 삭제 → 5지 · 남은 단독현시 시간 및 SB 횡단보도 유지");
            }

            typeof(SignalWindow).GetField("usesSurveyedPedestrianGreens", Private)!.SetValue(window, true);
            Call("Changed");
            Pump();
            typeof(SignalWindow).GetField("dirty", Private)!.SetValue(window, false);
            typeof(SignalWindow).GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!.Invoke(window, [SignalExamples.FourLegBlank(), null]);
            Pump();
            // A new analysis runs once volumes are typed in (traffic: 좌·직 승용차/화물차, right: 우회전 승용차).
            var trafficGrid = Field<DataGridView>("traffic");
            var rightGrid = Field<DataGridView>("rightTraffic");
            var messages = new List<string>();
            var answer = AppMessage.Automatic;
            AppMessage.Automatic = (text, _) => { messages.Add(text); return DialogResult.OK; };
            window.RunImmediately();
            Pump();
            Check(messages.Count == 0, $"교통량 없이 분석 시 안내창 없음 · {string.Join(" / ", messages)}");
            Check(AnalysisPresentation.Get(window)?.Metrics.Any(metric =>
                metric.Label == "서비스수준" && metric.Value == "미산정") == true, "교통량 없이 분석 → 서비스수준 미산정");
            Check(DesktopTheme.Descendants(window).Any(control => control.Visible &&
                control.Text == "교통량이 없어 지체와 서비스수준을 미산정으로 표시합니다."), "교통량 없이 분석 → 결과 안내 표시");
            messages.Clear();
            for (var row = 0; row < 4; row++)
            {
                trafficGrid[2, row].Value = "120";
                trafficGrid[4, row].Value = "570";
                trafficGrid[5, row].Value = "30";
                rightGrid[1, row].Value = "150";
            }
            Pump();
            // Direction tabs of the traffic page show the values of one approach (user request 2026-11-30).
            tabs.SelectedTab = Field<TabPage>("trafficPage");
            Pump();
            var matrix = Field<DataGridView>("volumeMatrix");
            var trafficTabs = Field<TabControl>("trafficDirections");
            trafficTabs.SelectedIndex = 0;
            Pump();
            Check(trafficTabs.TabPages.Count == 4 && trafficTabs.TabPages[0].Text == "SB" &&
                    Convert.ToString(matrix[1, 0].Value) == "120" && Convert.ToString(matrix[2, 2].Value) == "30",
                $"교통량 방향별 탭 {string.Join("/", trafficTabs.TabPages.Cast<TabPage>().Select(p => p.Text))} · 좌 승용차 {matrix[1, 0].Value} · 직 화물차 {matrix[2, 2].Value}");
            matrix[3, 1].Value = "12";
            Pump();
            Check(Cell(rightGrid.Rows[(int)SignalDirection.Southbound], 7) == "12", $"방향별 탭에서 SB 우회전 버스 입력 → 표 {Cell(rightGrid.Rows[(int)SignalDirection.Southbound], 7)}");
            CheckTrafficConditions(tabs.SelectedTab!, Check);
            var trafficPlan = Descendants(tabs.SelectedTab!).OfType<SignalPlanSketch>().Single(sketch => sketch.Visible);
            matrix.CurrentCell = matrix[1, 0];
            matrix.Focus();
            Pump();
            Check(trafficPlan.SelectedTrafficMovement?.Invoke() == new SignalPlanSketch.TrafficMovement(SignalDirection.Southbound, SignalTurn.Left),
                "4지 좌회전 교통량 칸 선택 → SB 좌회전 유도선");
            typeof(DataGridView).GetMethod("ProcessDataGridViewKey", Private)!.Invoke(matrix, [new KeyEventArgs(Keys.Right)]);
            Pump();
            Check(trafficPlan.SelectedTrafficMovement?.Invoke() == new SignalPlanSketch.TrafficMovement(SignalDirection.Southbound, SignalTurn.Through),
                "4지 교통량 표 방향키 이동 → SB 직진 유도선");
            Check(matrix.BeginEdit(false), "선택한 교통량 칸 편집 시작");
            Pump();
            Check(trafficPlan.SelectedTrafficMovement?.Invoke()?.Turn == SignalTurn.Through, "교통량 편집 중에도 유도선 유지");
            CheckTrafficArrow(trafficPlan, Check);
            Save(window, folder, "phase-0-traffic-1280");
            matrix.EndEdit();
            trafficTabs.Focus();
            Pump();
            Check(trafficPlan.SelectedTrafficMovement?.Invoke() is null, "교통량 표에서 벗어나면 유도선 숨김");
            tabs.SelectedTab = Field<TabPage>("inputPage");
            Pump();
            Save(window, folder, "phase-0-basic-1280");
            // Verify the last card and its labels through the end of the basic page.
            var basicPage = Descendants(Field<TabPage>("inputPage")).OfType<Panel>().First(panel => panel.AutoScroll);
            basicPage.AutoScrollPosition = new Point(0, basicPage.DisplayRectangle.Height);
            Pump();
            var lastCard = Descendants(basicPage).OfType<RoundedGroupBox>().Single(group => group.Text == "교차로 기본 정보");
            Check(lastCard.RectangleToScreen(lastCard.ClientRectangle).Bottom <= basicPage.RectangleToScreen(basicPage.ClientRectangle).Bottom + 2,
                "기본 정보 끝까지 스크롤하여 마지막 카드 아래쪽 표시");
            var clipped = basicPage.Controls.Cast<Control>().SelectMany(Descendants).OfType<Label>()
                .Where(label => label.Visible && label.AutoSize && label.MaximumSize.Width > 0 &&
                    label.GetPreferredSize(new Size(label.MaximumSize.Width, 0)).Height > label.Height + 1).Select(label => label.Text[..Math.Min(12, label.Text.Length)]).ToArray();
            Check(clipped.Length == 0, $"기본 정보 잘린 설명 {clipped.Length}개 {string.Join(" / ", clipped)}");
            Save(window, folder, "phase-0-basic-guide-1280");
            window.Width = 980;
            Pump();
            basicPage.AutoScrollPosition = new Point(0, basicPage.DisplayRectangle.Height);
            Pump();
            Save(window, folder, "phase-0-basic-guide-980");
            window.Width = 1280;
            Pump();
            tabs.SelectedTab = Field<TabPage>("lanePage");
            Pump();
            Save(window, folder, "phase-0-lanes-tab-1280");
            // The help text gets shorter in a wider window. The page then ends where the text ends.
            foreach (var width in new[] { 980, 1600, 1280 })
            {
                window.Width = width;
                Pump();
            }
            var laneBody = Field<TableLayoutPanel>("laneEditor");
            var laneEnd = laneBody.Controls.Cast<Control>().Where(item => item.Visible).Max(item => item.Bottom) - laneBody.AutoScrollPosition.Y;
            Check(!laneBody.VerticalScroll.Visible || laneBody.VerticalScroll.Maximum + 1 <= laneEnd + 8,
                $"접근로·차로 편집 영역은 도움말 끝까지만 스크롤 · 끝 {laneEnd} · 스크롤 {laneBody.VerticalScroll.Maximum + 1}");
            // Narrow window: plan still on the left, and the selected approach page shows its editor.
            window.Width = 980;
            Pump();
            var laneTabs = Field<TabControl>("laneDirections");
            var laneSplit = laneTabs.Parent?.Parent?.Parent as SplitContainer;
            var laneEditorVisible = VisibleDirectionEditor(laneTabs, Field<TableLayoutPanel>("laneEditor"));
            Check(laneEditorVisible && laneSplit?.Orientation == Orientation.Vertical,
                $"좁은 창 접근로·차로 · 편집 영역 {(laneEditorVisible ? "표시" : "없음")} · 배치 {laneSplit?.Orientation}");
            Save(window, folder, "phase-0-lanes-tab-980");
            window.Width = 1280;
            Pump();
            window.RunImmediately();
            Pump();
            AppMessage.Automatic = answer;
            var presented = AnalysisPresentation.Get(window);
            Check(messages.Count == 0 && presented?.Grade is not null,
                $"새 분석 4지에 교통량 입력 → 분석 {(messages.Count == 0 ? "완료" : "오류 " + string.Join(" / ", messages))} · LOS {presented?.Grade ?? "없음"} · " +
                string.Join(", ", presented?.Metrics.Select(m => $"{m.Label} {m.Value}") ?? []));
            Save(window, folder, "phase-0-new-four-leg-result-1280");
            // Calculation steps of a result number (lane group uniform delay): the plain formulas give the analysed values.
            var explained = (SignalResult)typeof(SignalWindow).GetField("explainedResult", Private)!.GetValue(window)!;
            var explainedApproach = explained.Approaches[0];
            var explanation = (CalculationDialog.Explanation)typeof(SignalWindow).GetMethod("GroupExplanation", Private)!
                .Invoke(window, [explainedApproach, explainedApproach.Groups[0], "균일지체"])!;
            foreach (var step in explanation.Steps) log.WriteLine($"  계산 과정 · {step.Quantity} | {step.Basis} | {step.Substitution} | {step.Result}");
            Check(explanation.Steps.Count >= 9 && explanation.Highlight >= 0 && explanation.Steps[explanation.Highlight].Quantity.StartsWith("균일지체", StringComparison.Ordinal),
                $"계산 과정 {explanation.Steps.Count}단계 · 강조 {(explanation.Highlight >= 0 ? explanation.Steps[explanation.Highlight].Quantity : "없음")} · 참고 {explanation.Note ?? "없음"}");
            using (var steps = new CalculationDialog(explanation))
            {
                steps.Show(window);
                Pump();
                Save(steps, folder, "phase-0-calculation-steps");
                steps.Close();
            }
            // Changing a phase time moves the right-turn pedestrian greens with the phases; the analysis still runs.
            var startsBefore = Enumerable.Range(0, 4).Select(row => Cell(rightGrid.Rows[row], 3)).ToArray();
            phases[1, 0].Value = "45";
            Pump();
            var startsAfter = Enumerable.Range(0, 4).Select(row => Cell(rightGrid.Rows[row], 3)).ToArray();
            AppMessage.Automatic = (text, _) => { messages.Add(text); return DialogResult.OK; };
            window.RunImmediately();
            Pump();
            AppMessage.Automatic = answer;
            Check(!startsBefore.SequenceEqual(startsAfter) && messages.Count == 0 && AnalysisPresentation.Get(window)?.Grade is not null,
                $"1현시 녹색 30→45초 → 보행녹색 시작 {string.Join("/", startsBefore)} → {string.Join("/", startsAfter)} · 분석 " +
                (messages.Count == 0 ? $"완료 LOS {AnalysisPresentation.Get(window)?.Grade}" : "오류 " + string.Join(" / ", messages)));
            // Retyping a green passes through its first digit. The same final time must keep the same pedestrian starts.
            typeof(SignalWindow).GetField("dirty", Private)!.SetValue(window, false);
            typeof(SignalWindow).GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!.Invoke(window, [SignalExamples.ManualIntersection(), null]);
            tabs.SelectedTab = phasePage;
            Pump();
            var enteredStarts = Enumerable.Range(0, 4).Select(row => Cell(rightGrid.Rows[row], 3)).ToArray();
            for (var phase = 0; phase < phases.Rows.Count; phase++)
            {
                var name = $"{phase + 1}현시 녹색 (초)";
                var box = Descendants(Field<PhaseCardStrip>("phaseCards")).OfType<TextBox>().Single(editor => editor.AccessibleName == name);
                var green = box.Text;
                typeof(SignalWindow).GetMethod("BeginTimingEntry", Private)!.Invoke(window, null);
                box.Text = green[..1];
                box.Text = green;
                typeof(SignalWindow).GetField("timingEntry", Private)!.SetValue(window, null);
            }
            Pump();
            var retypedStarts = Enumerable.Range(0, 4).Select(row => Cell(rightGrid.Rows[row], 3)).ToArray();
            Check(enteredStarts.SequenceEqual(retypedStarts),
                $"현시 녹색을 같은 값으로 다시 입력해도 보행녹색 시작 유지 {string.Join("/", enteredStarts)} → {string.Join("/", retypedStarts)}");
            phases[1, 0].Value = "20";
            Pump();
            var followedStarts = Enumerable.Range(0, 4).Select(row => Cell(rightGrid.Rows[row], 3)).ToArray();
            Check(followedStarts.SequenceEqual(retypedStarts.Select(value => (double.Parse(value) + 3).ToString("0.###"))),
                $"1현시 녹색 17→20초 → 뒤 현시에서 시작하는 보행녹색도 3초 이동 {string.Join("/", followedStarts)}");
            typeof(SignalWindow).GetField("dirty", Private)!.SetValue(window, false);
            typeof(SignalWindow).GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!.Invoke(window, [SignalExamples.FourLegBlank(), null]);
            Pump();
            tabs.SelectedTab = phasePage;
            Pump();
            Check(!phases.Visible && !Descendants(phasePage).OfType<SignalTimeline>().Any(),
                "3·4지 현시 탭에서 중복 표·시간표 제거");
            Save(window, folder, "phase-1-example-1280");
            var plan = Field<Control>("phaseSketch");
            log.WriteLine($"평면도: 표시 {plan.Visible}, 위치 {plan.Bounds}, 부모 {plan.Parent?.GetType().Name} {plan.Parent?.Bounds}, " +
                $"이동표 {Field<TableLayoutPanel>("movementTable").Parent?.Bounds}, 표 {phases.Bounds}");

            // New phase defaults.
            // "+" after the last phase card (the button row was removed, user request 2026-11-30).
            var addCard = cards.Controls.Cast<Control>().Single(c => c.AccessibleName == "현시 추가");
            void AddPhase() => typeof(Control).GetMethod("OnClick", Private)!.Invoke(addCard, [EventArgs.Empty]);
            var before = phases.Rows.Count;
            AddPhase();
            Pump();
            var added = phases.Rows[^1];
            Check(phases.Rows.Count == before + 1 && Cell(added, 2) == "3" && Cell(added, 3) == "0",
                $"새 현시 기본값 황색 {Cell(added, 2)}초, 전적색 {Cell(added, 3)}초 (기대 3, 0)");
            Check(picker.Items.Count == phases.Rows.Count && cards.CardCount == phases.Rows.Count,
                $"드롭다운 {picker.Items.Count}개 · 카드 {cards.CardCount}개 · 표 {phases.Rows.Count}행");

            // More than 7 phases.
            while (phases.Rows.Count < 9) { AddPhase(); Pump(); }
            Check(phases.Rows.Count == 9 && picker.Items.Count == 9 && cards.CardCount == 9, $"9개 현시 · 드롭다운 {picker.Items.Count} · 카드 {cards.CardCount}");
            // Dragging a card moves its phase; dropping it on the bin (or "현시 삭제" on the card) removes it.
            phases[1, 0].Value = "31";
            Pump();
            ((Action<int, int>)typeof(PhaseCardStrip).GetField("MoveRequested", Private)!.GetValue(cards)!)(0, 2);
            Pump();
            Check(Cell(phases.Rows[2], 1) == "31" && Cell(phases.Rows[0], 1) != "31", $"1현시 카드를 3번째로 이동 → 3현시 녹색 {Cell(phases.Rows[2], 1)}");
            ((Action<int>)typeof(PhaseCardStrip).GetField("RemoveRequested", Private)!.GetValue(cards)!)(8);
            Pump();
            Check(phases.Rows.Count == 8 && cards.CardCount == 8, $"9현시 삭제 → 표 {phases.Rows.Count}행 · 카드 {cards.CardCount}");
            AddPhase();
            Pump();
            Check(cards.CardCount == 9 && phases.CurrentRow is { } addedPhase &&
                Cell(addedPhase, 1) == "0" && Cell(addedPhase, 2) == "3" && Cell(addedPhase, 3) == "0" && Cell(addedPhase, 4) == "0" &&
                cycle.Text == "신호시간 입력 확인", $"9현시 추가 · 카드 {cards.CardCount} · 황색 3초");
            foreach (DataGridViewRow row in phases.Rows)
                if (Cell(row, 1) == "0") row.Cells[1].Value = "30";
            Save(window, folder, "phase-2-nine-phases-1280");

            // Selection follows from each control.
            picker.SelectedIndex = 7;
            Pump();
            Check(phases.CurrentRow?.Index == 7, $"8현시 선택 → 내부 현시 {phases.CurrentRow?.Index + 1}");
            cards.Controls[2].Focus();
            typeof(Control).GetMethod("OnClick", Private)!.Invoke(cards.Controls[2], [EventArgs.Empty]);
            Pump();
            Check(phases.CurrentRow?.Index == 2 && picker.SelectedIndex == 2,
                $"카드 3현시 → 내부 현시 {phases.CurrentRow?.Index + 1}");

            // Editing a time in the card updates the backing cell and the cycle.
            var card = cards.Controls[5];
            var greenField = card.Controls.OfType<TextBox>().Single(box => box.AccessibleName == "6현시 녹색 (초)");
            greenField.Text = "41";
            Pump();
            using (var bitmap = new Bitmap(card.Width, card.Height)) card.DrawToBitmap(bitmap, new Rectangle(Point.Empty, card.Size));
            Check(Cell(phases.Rows[5], 1) == "41" && card.AccessibleName?.Contains("녹색 41", StringComparison.Ordinal) == true,
                $"6현시 카드 직접 입력 → \"{card.AccessibleName}\"");

            // Movement table writes the phase cell.
            var movement = Field<TableLayoutPanel>("movementTable");
            var tile = movement.Controls.Cast<Control>().FirstOrDefault(c => c.Enabled && c.GetType().Name == "MovementTile");
            if (tile is not null)
            {
                var name = tile.AccessibleName;
                var stateBefore = tile.AccessibleDescription;
                typeof(Control).GetMethod("OnClick", Private)!.Invoke(tile, [EventArgs.Empty]);
                Pump();
                var after = movement.Controls.Cast<Control>().First(c => c.AccessibleName == name).AccessibleDescription;
                Check(stateBefore != after, $"이동표 {name}: {stateBefore} → {after}");
                Save(window, folder, "phase-3-movement-1280");
            }
            else Check(false, "이동표에 누를 수 있는 칸이 없음");

            // Input error moves to its phase and cell.
            AppMessageAutoClose(log);
            phases[1, 4].Value = "abc";
            Pump();
            tabs.SelectedIndex = 0;
            window.RunImmediately();
            Pump();
            Check(tabs.SelectedTab == phasePage && phases.CurrentCell?.RowIndex == 4 && phases.CurrentCell?.ColumnIndex == 1 &&
                cards.Controls[4].Controls.OfType<TextBox>().Any(box => box.Focused && box.AccessibleName == "5현시 녹색 (초)"),
                $"입력 오류 → 탭 {tabs.SelectedTab?.Text} · {phases.CurrentCell?.RowIndex + 1}현시 {phases.CurrentCell?.ColumnIndex}열");
            phases[1, 4].Value = "30";
            phases[4, 2].Value = "999";
            Pump();
            window.RunImmediately();
            Pump();
            Check(phases.CurrentCell?.RowIndex == 2 && phases.CurrentCell?.ColumnIndex == 4,
                $"최소 녹색 범위 오류 → {phases.CurrentCell?.RowIndex + 1}현시 {phases.CurrentCell?.ColumnIndex}열");

            var sampleLoader = typeof(SignalWindow).GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!;
            foreach (var sample in new[] { SignalExamples.ManualCombinedLeft(true), SignalExamples.ManualExample3(false), SignalExamples.ManualExample3(true) })
            {
                sampleLoader.Invoke(window, [sample, null]);
                tabs.SelectedTab = phasePage;
                Pump();
                var yellow = Descendants(cards).OfType<TextBox>().Single(box => box.AccessibleName == "2현시 황색 (초)");
                var saved = yellow.Text;
                var diagnostics = new List<string>();
                var previous = AppMessage.Automatic;
                AppMessage.Automatic = (text, _) => { diagnostics.Add(text); return DialogResult.OK; };
                try
                {
                    yellow.Text = "0";
                    tabs.SelectedIndex = 0;
                    Check(Call("TryRun") is false && diagnostics.Count == 1 &&
                        diagnostics[0].Contains("2현시 황색·전적색 합은 진입신호 연장시간", StringComparison.Ordinal) &&
                        tabs.SelectedTab == phasePage && yellow.ContainsFocus,
                        $"{sample.Name} · 겸용 좌회전의 부족한 소거시간 안내와 2현시 황색 포커스");
                    yellow.Text = saved;
                    Check(Call("TryRun") is true, $"{sample.Name} · 황색 복원 후 분석");
                }
                finally { AppMessage.Automatic = previous; }
            }

            // Reopening a file keeps its phase times.
            var expected = SignalFiles.Read(cardinalFile);
            typeof(SignalWindow).GetField("dirty", Private)!.SetValue(window, false);
            typeof(SignalWindow).GetMethod("Open", Private | BindingFlags.Public, [typeof(string)])!.Invoke(window, [cardinalFile]);
            Pump();
            var read = (SignalInput)Call("ReadInput")!;
            Check(read.Stages.Count == expected.Stages.Count && read.Stages.Zip(expected.Stages).All(pair =>
                    pair.First.Green == pair.Second.Green && pair.First.Yellow == pair.Second.Yellow &&
                    pair.First.AllRed == pair.Second.AllRed && pair.First.MinimumGreen == pair.Second.MinimumGreen),
                $"{Path.GetFileName(cardinalFile)} 재열기 현시 {read.Stages.Count}개 시간 보존 (황색 {string.Join("/", read.Stages.Select(s => s.Yellow))}, 전적색 {string.Join("/", read.Stages.Select(s => s.AllRed))})");
            Check(picker.Items.Count == expected.Stages.Count && cards.CardCount == expected.Stages.Count, $"재열기 후 드롭다운 {picker.Items.Count} · 카드 {cards.CardCount}");
            CheckTrafficConditionHints("3·4지");
            tabs.SelectedTab = phasePage;
            Pump();
            Save(window, folder, "phase-4-reopened-1280");
            window.Size = new Size(820, 620);
            Pump();
            Save(window, folder, "phase-5-reopened-820");
            window.Size = new Size(1280, 860);

            // 5·6-leg branch phases.
            typeof(SignalWindow).GetField("dirty", Private)!.SetValue(window, false);
            typeof(SignalWindow).GetMethod("Open", Private | BindingFlags.Public, [typeof(string)])!.Invoke(window, [fiveLegFile]);
            Pump();
            var five = SignalFiles.Read(fiveLegFile);
            var fivePhases = Field<DataGridView>("fivePhases");
            var fiveCards = Field<PhaseCardStrip>("fiveCards");
            tabs.SelectedTab = phasePage;
            Pump();
            var fiveYellow = Descendants(fiveCards).OfType<TextBox>().Single(editor => editor.AccessibleName == "1현시 황색 (초)");
            var savedYellow = fiveYellow.Text;
            fiveYellow.Text = "21";
            Pump();
            Check(fiveYellow.AccessibleDescription == "1현시 황색 (초)은 0 이상 20 이하여야 합니다." &&
                Descendants(phasePage).OfType<Label>().Any(label => label.Visible && label.Text == fiveYellow.AccessibleDescription),
                "5·6지 현시 카드에 기존 황색 범위 안내를 바로 표시");
            fiveYellow.Text = savedYellow;
            Pump();
            CheckTrafficConditionHints("5·6지");
            // 5·6 legs use the same main tabs as 3·4 legs (user decision 2026-12-01).
            var importedPage = Field<TabPage>("lanePage");
            tabs.SelectedTab = importedPage;
            Pump();
            var legTabs = Field<TabControl>("fiveLegTabs");
            Check(tabs.TabPages.Cast<TabPage>().Select(page => page.Text).SequenceEqual(["기본 정보", "접근로·차로", "현시 시간·이동", "교통량·기타", "분석 결과"]) &&
                    legTabs.TabPages.Count == five.FiveLegGeometry!.Legs.Count,
                $"5·6지 탭 {string.Join("/", tabs.TabPages.Cast<TabPage>().Select(page => page.Text))} · 갈래 탭 {string.Join("/", legTabs.TabPages.Cast<TabPage>().Select(page => page.Text))}");
            var selectedLeg = five.FiveLegGeometry!.Legs.Single(leg => Equals(leg.Id, legTabs.SelectedTab!.Tag));
            var exitCountField = Descendants(legTabs.SelectedTab!).OfType<ReferenceField>()
                .Single(field => field.FullLabel == "대향진출로 차로 수 (차로)");
            var exitCount = (ComboBox)exitCountField.EditorControl;
            var previousExitCount = exitCount.SelectedIndex;
            exitCount.SelectedItem = "8";
            Pump();
            var manualExitCount = ((SignalInput)Call("ReadInput")!).Approaches.Single(a => a.Direction == selectedLeg.Direction);
            exitCount.SelectedIndex = 0;
            Pump();
            var automaticExitCount = ((SignalInput)Call("ReadInput")!).Approaches.Single(a => a.Direction == selectedLeg.Direction);
            var expectedExitCount = Field<SignalPlanSketch>("fiveSketch").OppositeExitLaneCount(selectedLeg.Direction) ?? 1;
            Check(manualExitCount is { OpposingLanes: 8, AutomaticOpposingLanes: false } && automaticExitCount.AutomaticOpposingLanes &&
                automaticExitCount.OpposingLanes == expectedExitCount && exitCount.Text.StartsWith("자동", StringComparison.Ordinal),
                "5·6지 기존 파일에서 대향진출로 직접값을 자동 산정값으로 전환");
            Save(window, folder, "workspace-opposing-lanes-auto");
            exitCount.SelectedIndex = previousExitCount;
            Pump();
            Save(window, folder, "phase-6-five-leg-lanes-1280");
            tabs.SelectedTab = Field<TabPage>("trafficPage");
            Pump();
            Save(window, folder, "phase-6-five-leg-traffic-1280");
            tabs.SelectedTab = Field<TabPage>("phasePage");
            Pump();
            Check(fiveCards.CardCount == fivePhases.Rows.Count && fivePhases.Rows.Count > 0,
                $"5·6지 현시 {fivePhases.Rows.Count}행 · 카드 {fiveCards.CardCount}개 (파일 현시 {five.Stages.Count})");
            var fiveRead = (SignalInput)Call("ReadInput")!;
            Check(fiveRead.Stages.Count == five.Stages.Count &&
                    fiveRead.FiveLegGeometry?.Phases.Count == five.FiveLegGeometry?.Phases.Count,
                $"5·6지 재열기 현시 {fiveRead.Stages.Count} · 분기 현시 정의 {fiveRead.FiveLegGeometry?.Phases.Count}");
            if (fivePhases.Rows.Count > 1)
            {
                typeof(Control).GetMethod("OnClick", Private)!.Invoke(fiveCards.Controls[1], [EventArgs.Empty]);
                Pump();
                Check(fivePhases.CurrentRow?.Index == 1, $"5·6지 카드 2현시 → 표 {fivePhases.CurrentRow?.Index + 1}");
            }
            Save(window, folder, "phase-6-five-leg-1280");

            // 분석지 (xlsx·pdf): the 5·6-leg file and the handbook examples, written, reopened and drawn.
            void Sheet(string label, string file)
            {
                AppMessage.Automatic = (text, _) => { log.WriteLine($"메시지: {text}"); return DialogResult.OK; };
                window.RunImmediately();
                Pump();
                var sheet = window.BuildAnalysisSheet();
                Check(sheet is not null, $"분석지 {label} · " + (sheet is null ? "결과 없음"
                    : $"{sheet.Blocks.Count}블록, 표 {sheet.Blocks.OfType<SheetTable>().Count()}개, 열 {sheet.Columns}"));
                if (sheet is null) return;
                var cells = sheet.Blocks.OfType<SheetTable>().SelectMany(table => table.Placed).Select(placed => placed.Cell).ToArray();
                Check(cells.All(cell => cell.BlankInExcel || !string.IsNullOrWhiteSpace(cell.Text)) &&
                    cells.Any(cell => cell.Text == "해당 없음") &&
                    cells.Any(cell => cell.IsNumber && !cell.BlankInExcel && Convert.ToDouble(cell.Value) == 0),
                    $"분석지 {label} · 값이 없는 칸의 상태 표시와 숫자 0 확인");
                var xlsx = Path.Combine(folder, file + ".xlsx");
                var pdf = Path.Combine(folder, file + ".pdf");
                AnalysisSheetExport.Write(sheet, xlsx);
                AnalysisSheetExport.Write(sheet, pdf);
                using (var zip = System.IO.Compression.ZipFile.OpenRead(xlsx))
                {
                    using var bookReader = new StreamReader(zip.GetEntry("xl/workbook.xml")!.Open());
                    using var rowsReader = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
                    var worksheet = System.Xml.Linq.XDocument.Load(rowsReader);
                    var ns = worksheet.Root!.Name.Namespace;
                    System.Xml.Linq.XElement CellAt(string address) => worksheet.Descendants(ns + "c")
                        .Single(c => (string?)c.Attribute("r") == address);
                    string? TextAt(string address) => CellAt(address).Element(ns + "is")?.Element(ns + "t")?.Value;
                    var overview = sheet.Blocks.OfType<SheetFields>().First();
                    var secondValueColumn = (char)('A' + Math.Max(2, sheet.Columns / 2 - (sheet.Columns % 2 == 0 ? 1 : 0)) + 2);
                    var missingOverviewValues = overview.Items.Take(6).Select((item, index) => (item.Value, index))
                        .Where(item => string.IsNullOrWhiteSpace(item.Value))
                        .Select(item => $"{(item.index % 2 == 0 ? 'B' : secondValueColumn)}{5 + item.index / 2}");
                    Check(bookReader.ReadToEnd().Contains("name=\"분석결과\"", StringComparison.Ordinal) &&
                        TextAt("A10") == "[1단계] 입력자료 보정" && TextAt("A12") == "방향" &&
                        CellAt("B8").Element(ns + "v") is not null && !CellAt("A13").HasElements &&
                        missingOverviewValues.All(address => !CellAt(address).HasElements) &&
                        !worksheet.Descendants(ns + "t").Any(text =>
                            text.Value is "해당 없음" or "미산정" or "미입력" or "차로군 참조" ||
                            text.Value.StartsWith("해당 없음:", StringComparison.Ordinal)) &&
                        worksheet.Descendants(ns + "mergeCell").Count() > 100 &&
                        (string?)worksheet.Descendants(ns + "pageSetup").Single().Attribute("pageOrder") == "downThenOver",
                        $"분석지 {label} xlsx · 분석결과 시트, 숫자 주기, 빈칸 표현, 병합 및 인쇄 순서 확인");
                    if (file == "sheet-example-3-improved")
                    {
                        var auxiliaryCells = sheet.Blocks.OfType<SheetTable>()
                            .SelectMany(table => table.Rows)
                            // The turn label in the first column is shared with the preceding rows.
                            .Where(row => row.Count > 2 && row[0].Text == "RTOG-")
                            .Select(row => row[^1])
                            .ToArray();
                        Check(auxiliaryCells.Length >= 5 &&
                            auxiliaryCells[^5] is { IsNumber: true, Text: "397.8" } &&
                            auxiliaryCells[^4] is { IsNumber: true, Text: "0.0" } &&
                            auxiliaryCells.TakeLast(3).All(cell => cell.Text == "해당 없음"),
                            "우회전 부가차로 · 잠재용량과 배정 0을 표시하고 미운영 용량·포화도·지체는 해당 없음");
                    }
                }
                var pdfStructure = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(pdf));
                var pages = PdfSheetWriter.PageCount(sheet);
                Check(pdfStructure.StartsWith("%PDF-", StringComparison.Ordinal) && pages > 0 &&
                    pdfStructure.Contains("/ToUnicode ", StringComparison.Ordinal) &&
                    pdfStructure.Contains("/FontFile2 ", StringComparison.Ordinal) &&
                    !pdfStructure.Contains("/Subtype /Image ", StringComparison.Ordinal),
                    $"분석지 {label} 벡터 PDF {pages}쪽 · 텍스트 글꼴과 유니코드 매핑 확인");
                for (var page = 0; page < Math.Min(pages, 12); page++)
                    using (var image = PdfSheetWriter.RenderPage(sheet, page))
                        image.Save(Path.Combine(folder, $"{file}-p{page + 1}.png"), System.Drawing.Imaging.ImageFormat.Png);
            }
            Sheet("5·6지 파일", "sheet-five-leg");
            CheckWideSignalSheet(folder, Check);
            var baselineFiveLegPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(fiveLegFile))!,
                "ArrivalEndpoints", "five-unset.khcs");
            if (File.Exists(baselineFiveLegPath))
            {
                typeof(SignalWindow).GetField("dirty", Private)!.SetValue(window, false);
                typeof(SignalWindow).GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!
                    .Invoke(window, [SignalFiles.Read(baselineFiveLegPath), null]);
                Pump();
                Sheet("5지 예제 · 교통량 및 페이지 검증", "sheet-five-leg-baseline");
            }
            var improved = SignalExamples.ManualExample3(true);
            var improvement = improved with
            {
                Approaches = improved.Approaches.Select(approach => approach.Direction == SignalDirection.Northbound &&
                    approach.RightTiming is { StorageMetres: > 0 } timing
                        ? approach with { RightTiming = timing with { Geometry = new SignalRightGeometry(timing.StorageMetres, 0, timing.StorageMetres) } }
                        : approach).ToArray(),
            };
            foreach (var (label, file, example) in new[]
            {
                ("편람 예제 1", "sheet-example-1", SignalExamples.ManualIntersection()),
                ("편람 예제 2", "sheet-example-2", SignalExamples.ManualCombinedLeft(true)),
                ("편람 예제 3 기존", "sheet-example-3-existing", SignalExamples.ManualExample3(false)),
                ("편람 예제 3 개선", "sheet-example-3-improved", improvement),
            })
            {
                typeof(SignalWindow).GetField("dirty", Private)!.SetValue(window, false);
                typeof(SignalWindow).GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!.Invoke(window, [example, null]);
                Pump();
                Sheet(label, file);
            }
            var pedestrianExample = PedestrianExamples.Load(1);
            var facilitySheets = new[]
            {
                FacilityAnalysisSheets.Connector(ConnectorAnalysis.Calculate(ConnectorExamples.Load(1))),
                FacilityAnalysisSheets.Weaving(WeavingAnalysis.Calculate(WeavingExamples.Load(1))),
                FacilityAnalysisSheets.Pedestrian(pedestrianExample, PedestrianAnalysis.Calculate(pedestrianExample)),
            };
            foreach (var (sheet, index) in facilitySheets.Select((sheet, index) => (sheet, index)))
            {
                var xlsx = Path.Combine(folder, $"facility-{index}.xlsx");
                var pdf = Path.Combine(folder, $"facility-{index}.pdf");
                AnalysisSheetExport.Write(sheet, xlsx);
                AnalysisSheetExport.Write(sheet, pdf);
                using var book = System.IO.Compression.ZipFile.OpenRead(xlsx);
                using var worksheet = book.GetEntry("xl/worksheets/sheet1.xml")!.Open();
                var workbookXml = System.Xml.Linq.XDocument.Load(worksheet);
                var ns = workbookXml.Root!.Name.Namespace;
                Check(workbookXml.Descendants(ns + "v").Any(value =>
                        double.TryParse(value.Value, System.Globalization.CultureInfo.InvariantCulture, out _)) &&
                    new FileInfo(pdf).Length > 0 && PdfSheetWriter.PageCount(sheet) > 0,
                    $"전용 분석지 {sheet.Title} · Excel/PDF 내보내기");
            }

            using (var narrowContext = new AnalysisWindows())
            {
                narrowContext.ShowSignal();
                var narrowWorkspace = (WorkspaceWindow)narrowContext.MainForm!;
                narrowWorkspace.Size = new Size(1024, 740);
                Pump();
                Check(narrowWorkspace.SnapshotCommand("분석지 내보내기")?.Placement == ToolStripItemPlacement.Main &&
                    narrowWorkspace.SnapshotCommand("분석 실행")?.Placement == ToolStripItemPlacement.Main,
                    "신호교차로 1024px에서 분석지 내보내기와 분석 실행 버튼 노출");
            }
            // 일괄 분석: the handbook examples saved to a folder, analysed in one go (summary and 분석지 per file).
            var batchFolder = Path.Combine(folder, "batch-input");
            Directory.CreateDirectory(batchFolder);
            SignalFiles.Write(Path.Combine(batchFolder, "예제1.khca26"), SignalExamples.ManualIntersection());
            SignalFiles.Write(Path.Combine(batchFolder, "예제2.khca26"), SignalExamples.ManualCombinedLeft(true));
            SignalFiles.Write(Path.Combine(batchFolder, "예제3 개선.khca26"), SignalExamples.ManualExample3(true));
            File.WriteAllText(Path.Combine(batchFolder, "메모.txt"), "분석 파일이 아님");
            var (batchItems, batchOutput) = SignalBatch.Run(batchFolder, Path.Combine(folder, "batch-output"));
            Check(batchItems.Count == 3 && batchItems.All(item => item.Error is null) &&
                    File.Exists(Path.Combine(batchOutput, "일괄분석_요약.xlsx")) && File.Exists(Path.Combine(batchOutput, "예제1 분석지.pdf")),
                $"일괄 분석 {batchItems.Count}개 · " + string.Join(", ", batchItems.Select(item =>
                    $"{Path.GetFileNameWithoutExtension(item.File)} {(item.Result is { } r ? $"{r.Delay:0.0}초 {r.Los}" : item.Error)}")));
            CheckWorkspace(folder, Check);
            window.Close();
        }
        catch (Exception error)
        {
            failures++;
            log.WriteLine($"예외: {error}");
        }
        log.WriteLine(failures == 0 ? "완료: 실패 없음" : $"완료: 실패 {failures}건");
        return failures == 0 ? 0 : 1;
    }

    private static void CheckOpposingLeftArrows(string folder, Action<bool, string> check)
    {
        using var image = new Bitmap(96, 96);
        using var graphics = Graphics.FromImage(image);
        graphics.Clear(Color.White);
        using var road = new SolidBrush(Color.FromArgb(0xEE, 0xF0, 0xF3));
        graphics.FillRectangle(road, 3, 34, 90, 28);
        graphics.FillRectangle(road, 34, 3, 28, 90);
        var paint = typeof(SignalWindow).GetMethod("DrawMove", BindingFlags.Static | BindingFlags.NonPublic)!;
        var ink = Color.FromArgb(0x13, 0x72, 0x56);
        foreach (var direction in new[] { SignalDirection.Eastbound, SignalDirection.Westbound })
            paint.Invoke(null, [graphics, new PointF(48, 48), 45f, direction, SignalTurn.Left, ink, false, false]);
        graphics.Flush();
        check(image.GetPixel(48, 48).ToArgb() == road.Color.ToArgb() &&
            image.GetPixel(14, 55).G < 160 && image.GetPixel(81, 41).G < 160,
            "대향 보호좌회전 곡선의 시작 방향과 교차로 중앙 여백");
        image.Save(Path.Combine(folder, "phase-opposing-left-curves.png"));
    }

    private static void CheckFiveProtectedEditor(SignalWindow window, string folder, Action<bool, string> check)
    {
        foreach (var count in new[] { 5, 6 })
        {
            int[] clocks = count == 5 ? [0, 2, 4, 6, 9] : [0, 2, 4, 6, 8, 10];
            var input = SignalFiveLegGeometry.NewSingleApproachPlan(clocks);
            input = input with
            {
                Approaches = input.Approaches.Select(approach => approach with { Lanes = [new(SignalTurn.Through)], Through = new(120) }).ToArray(),
            };
            var type = typeof(SignalWindow);
            type.GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!.Invoke(window, [input, null]);
            var tabs = (TabControl)type.GetField("tabs", Private)!.GetValue(window)!;
            tabs.SelectedTab = (TabPage)type.GetField("lanePage", Private)!.GetValue(window)!;
            Pump();
            var geometryCard = Descendants(tabs.SelectedTab).OfType<GroupBox>().Single(card => card.Text == "갈래 기하구조");
            var geometryFields = Descendants(geometryCard).OfType<ReferenceField>().ToArray();
            Control GeometryField(string label) => geometryFields.Single(field => field.FullLabel == label).EditorControl;
            check(GeometryFieldsAligned(GeometryField("교통섬"), GeometryField("우회전 부가차로 길이 (m)"), paired: true),
                $"{count}지 교통섬 토글 왼쪽, 우회전 부가차로 길이 오른쪽");
            tabs.SelectedTab = (TabPage)type.GetField("phasePage", Private)!.GetValue(window)!;
            var phases = (DataGridView)type.GetField("fivePhases", Private)!.GetValue(window)!;
            phases.CurrentCell = phases[2, 0];
            Pump();
            var initialCards = (PhaseCardStrip)type.GetField("fiveCards", Private)!.GetValue(window)!;
            CheckCycleInLegend(initialCards, input.Cycle, check);
            var editorButton = Descendants(tabs.SelectedTab!).OfType<Button>().Single(button => button.Text == "차로별 이동류");
            var controls = Descendants(tabs.SelectedTab!).OfType<CheckBox>()
                .Where(box => box.AccessibleName?.EndsWith("주 직진", StringComparison.Ordinal) == true ||
                    box.AccessibleName?.EndsWith("보호 좌회전", StringComparison.Ordinal) == true).ToArray();
            foreach (var box in controls)
                box.Checked = box.AccessibleName is "SB 주 직진" or "NB 주 직진";
            Pump();
            var edited = (SignalInput)type.GetMethod("ReadInput", Private)!.Invoke(window, null)!;
            check(edited.FiveLegGeometry!.Phases[0].ExplicitProtected &&
                edited.Stages[0].Permissions.Count == 2 && edited.Stages[0].Permissions.All(permission => permission.Turns == SignalTurn.Through),
                $"{count}지 현시 카드와 같은 탭에서 대향 두 접근로의 주 직진을 한 현시에 지정");
            var scenarioPath = Path.Combine(Path.GetTempPath(), $"khca-protected-{Guid.NewGuid():N}.khca26");
            try
            {
                SignalFiles.Write(scenarioPath, edited);
                var reopened = SignalFiles.Read(scenarioPath);
                var analyzed = SignalAnalysis.Calculate(reopened);
                check(reopened.Stages[0].Permissions.SequenceEqual(edited.Stages[0].Permissions) &&
                    reopened.Approaches.Select(a => a.Through).SequenceEqual(input.Approaches.Select(a => a.Through)) &&
                    Math.Abs(analyzed.Approaches.Sum(a => a.Demand) - count * 120) < 1e-8,
                    $"{count}지 양방향 보호현시 저장·재열기 및 접근로 총수요 보존");
            }
            finally { File.Delete(scenarioPath); }
            var sketch = (SignalPlanSketch)type.GetField("fivePhaseSketch", Private)!.GetValue(window)!;
            var preview = type.GetMethod("FivePreview", Private)!;
            check(sketch.Visible && (SignalTurn)preview.Invoke(window, [SignalDirection.Northbound])! == SignalTurn.Through &&
                (SignalTurn)preview.Invoke(window, [SignalDirection.Southbound])! == SignalTurn.Through &&
                !Descendants((TabPage)type.GetField("lanePage", Private)!.GetValue(window)!).OfType<Button>().Any(button => button.Text == "차로별 이동류"),
                $"{count}지 도면의 허용 이동 갱신과 차로별 이동류 버튼 이동");
            type.GetMethod("MoveFivePhase", Private)!.Invoke(window, [0, 1]);
            var reordered = (SignalInput)type.GetMethod("ReadInput", Private)!.Invoke(window, null)!;
            check(reordered.Stages[1].Permissions.SequenceEqual(edited.Stages[0].Permissions) &&
                reordered.FiveLegGeometry!.Phases[1].Number == edited.FiveLegGeometry.Phases[0].Number && phases.CurrentRow?.Index == 1,
                $"{count}지 현시 순서 변경 시 선택한 이동과 현시 ID 유지");
            type.GetMethod("MoveFivePhase", Private)!.Invoke(window, [1, 0]);
            var cards = (PhaseCardStrip)type.GetField("fiveCards", Private)!.GetValue(window)!;
            var add = cards.Controls.Cast<Control>().Single(control => control.AccessibleName == "현시 추가");
            typeof(Control).GetMethod("OnClick", Private)!.Invoke(add, [EventArgs.Empty]);
            check(phases.Rows.Count == count + 1 && phases.CurrentRow?.Index == 1 &&
                Cell(phases.CurrentRow, 9) == "접근로별 보호 이동" &&
                Cell(phases.CurrentRow, 2) == "0" && Cell(phases.CurrentRow, 3) == "3" && Cell(phases.CurrentRow, 4) == "0",
                $"{count}지 카드 추가 시 새 현시 선택과 보호 이동 편집 준비");
            ((Delegate)typeof(PhaseCardStrip).GetField("RemoveRequested", Private)!.GetValue(cards)!).DynamicInvoke(1);
            check(phases.Rows.Count == count, $"{count}지 카드에서 추가한 현시 삭제");
            phases.CurrentCell = phases[2, 0];
            window.Size = new Size(980, 740);
            Pump();
            var movementGroup = Descendants(tabs.SelectedTab!).OfType<GroupBox>().Single(group => group.Visible && group.AccessibleName == "이동 설정");
            var buttonBounds = editorButton.RectangleToScreen(editorButton.ClientRectangle);
            check(editorButton.Visible && movementGroup.RectangleToScreen(movementGroup.DisplayRectangle).Contains(buttonBounds) &&
                SignalAnalysis.Calculate(edited).Delay.HasValue, $"{count}지 좁은 현시 화면에서 차로별 이동류 버튼이 잘리지 않고 편람 계산 가능");
            Save(window, folder, $"protected-{count}-phase-980");
            window.Size = new Size(1280, 850);
            Pump();
            Save(window, folder, $"protected-{count}-phase-1280");
            Save(sketch, folder, $"protected-{count}-plan");
            Save(movementGroup, folder, $"protected-{count}-movements");
            CheckFiveTrafficGuide(window, tabs, input.FiveLegGeometry!, folder, check);

        }
    }

    private static void CheckCycleInLegend(PhaseCardStrip cards, double seconds, Action<bool, string> check)
    {
        var cycle = Descendants(AutoHideScroll.LayoutHost(cards).Parent!).OfType<Label>().Single(label => label.AccessibleName?.StartsWith("전체 신호 주기", StringComparison.Ordinal) == true);
        var legendBounds = cycle.Parent!.RectangleToScreen(cycle.Parent.ClientRectangle);
        var cardBounds = cards.RectangleToScreen(cards.ClientRectangle);
        check(cycle.Visible && cycle.Text == $"주기\n{seconds:0.#}초" &&
            legendBounds.Right <= cardBounds.Left && legendBounds.Contains(cycle.RectangleToScreen(cycle.ClientRectangle)) &&
            cycle.Bottom < DesktopTheme.Px(cards, 100),
            $"주기 {seconds:0.#}초가 현시 카드 왼쪽 범례 위에 표시");
    }

    private static void CheckPhasePedestrians(AnalysisWindows windows, string folder, Action<bool, string> check)
    {
        const SignalDirection sb = SignalDirection.Southbound, nb = SignalDirection.Northbound;
        const SignalDirection eb = SignalDirection.Eastbound, wb = SignalDirection.Westbound;
        const SignalTurn through = SignalTurn.Through;
        var four = new SignalInput
        {
            Approaches = new[] { sb, wb, nb, eb }.Select(direction => new SignalApproach
            {
                Direction = direction, Lanes = [new(through), new(SignalTurn.Right)],
            }).ToArray(),
            Stages =
            [
                new() { Green = 33, Yellow = 3, Permissions = [new(eb, through), new(wb, through)] },
                new() { Green = 30, Yellow = 3, Permissions = [new(sb, through), new(nb, through)] },
            ],
        };
        foreach (var count in new[] { 4, 5, 6 })
        {
            var plan = count == 4 ? four : SignalFiveLegGeometry.NewSingleApproachPlan(count);
            var name = $"{count}지 보행 현시";
            var file = Path.Combine(folder, name + ".khca26");
            SignalFiles.Write(file, plan with
            {
                Name = name, AutomaticPedestrianGreen = true,
                Approaches = plan.Approaches.Select(a => a.Direction == sb || count == 4 && a.Direction == nb
                    ? a with { CrosswalkMetres = a.Direction == sb ? 24 : 19, CrosswalkSignalized = true } : a).ToArray(),
            });
            using var window = new SignalWindow(windows, null) { Size = new Size(1024, 740) };
            T Field<T>(string field) => (T)typeof(SignalWindow).GetField(field, Private)!.GetValue(window)!;
            window.Show();
            window.Open(file);
            Field<TabControl>("tabs").SelectedTab = Field<TabPage>("phasePage");
            var phaseTable = Field<DataGridView>(count == 4 ? "phases" : "fivePhases");
            phaseTable.CurrentCell = phaseTable[count == 4 ? 1 : 2, count == 4 ? 0 : 1];
            var strip = Field<PhaseCardStrip>(count == 4 ? "phaseCards" : "fiveCards");
            var sketch = Field<SignalPlanSketch>(count == 4 ? "phaseSketch" : "fivePhaseSketch");
            Pump();
            if (count == 4)
            {
                const string southbound = "SB 횡단보도(북측)", northboundLabel = "NB 횡단보도(남측)";
                var directions = Descendants(strip).OfType<ComboBox>().Single(combo => combo.Items.Contains(southbound));
                directions.SelectedItem = northboundLabel;
                var northbound = directions.Parent!.Controls.OfType<RoundedButton>().Single();
                check(directions.Items.Contains(southbound) && northbound.AccessibleName?.StartsWith("NB ", StringComparison.Ordinal) == true,
                    "보행녹색 드롭다운에서 같은 현시의 다른 접근로를 선택");
                strip.RefreshCards();
                check(Equals(directions.SelectedItem, northboundLabel), "현시를 새로 고쳐도 보행녹색 접근로 선택 유지");
                directions.SelectedItem = southbound;
            }
            var selected = count == 4 ? "0" : "33";
            check(Descendants(strip).OfType<Button>().Any(button =>
                    button.AccessibleName?.Contains($"자동 추정, 주기 시작 후 {selected}초에 시작, 31초 지속", StringComparison.Ordinal) == true) &&
                sketch.PedestrianGreenPreview?.Invoke(sb) == true &&
                sketch.PedestrianGreenPreview?.Invoke(eb) != true,
                $"{count}지 보행녹색 자동 추정은 현시 카드와 횡단보도 도면에 표시");
            bool HasPedestrianArrow(int phase)
            {
                var green = Descendants(strip).OfType<TextBox>()
                    .Single(box => box.AccessibleName == $"{phase}현시 녹색 (초)");
                var card = green.Parent!;
                using var bitmap = new Bitmap(card.Width, card.Height);
                card.DrawToBitmap(bitmap, card.ClientRectangle);
                var ink = (DesktopTheme.CustomColors ? SignalPlanSketch.PedestrianGuideInk : SystemColors.Highlight).ToArgb();
                return Enumerable.Range(0, green.Top).Any(y => Enumerable.Range(0, bitmap.Width).Any(x =>
                    bitmap.GetPixel(x, y).ToArgb() == ink));
            }
            check(HasPedestrianArrow(count == 4 ? 1 : 2) && !HasPedestrianArrow(count == 4 ? 2 : 1),
                $"{count}지 현시 카드의 보행녹색 구간에만 도면과 같은 선홍색 보행 화살표 표시");
            if (count == 4)
            {
                foreach (var width in new[] { 1024, 800 })
                {
                    window.Size = new Size(width, 740);
                    Pump();
                    var pedestrian = Descendants(strip).OfType<Button>().Single(button =>
                        button.AccessibleName?.Contains("자동 추정, 주기 시작 후 0초에 시작, 31초 지속", StringComparison.Ordinal) == true);
                    var card = pedestrian.Parent!;
                    var add = strip.Controls.Cast<Control>().Single(control => control.AccessibleName == "현시 추가");
                    check(add.Top == card.Top && add.Bottom == card.Bottom && add.Width == DesktopTheme.Px(add, 40),
                        $"{width}px 창에서 폭 40px인 현시 추가 카드의 아래 끝을 보행시간이 있는 카드와 정렬");
                    var direction = card.Controls.OfType<ComboBox>().Single();
                    var green = card.Controls.OfType<TextBox>().First();
                    var frame = Rectangle.Inflate(green.Bounds, DesktopTheme.Px(card, 3), DesktopTheme.Px(card, 3));
                    using var cardImage = new Bitmap(card.Width, card.Height);
                    card.DrawToBitmap(cardImage, card.ClientRectangle);
                    var pedestrianInk = SignalPlanSketch.PedestrianGuideInk.ToArgb();
                    var cardOutline = SignalPlanSketch.PedestrianGuideOutline.ToArgb();
                    var pixels = Enumerable.Range(0, green.Top).SelectMany(y =>
                        Enumerable.Range(0, cardImage.Width).Select(x => cardImage.GetPixel(x, y).ToArgb())).ToHashSet();
                    check(pixels.Contains(pedestrianInk) && !pixels.Contains(cardOutline),
                        $"{width}px 창에서 현시 카드의 보행 화살표를 테두리 없이 표시");
                    var divider = DesktopTheme.CustomColors ? DesktopTheme.InputBorder : SystemColors.WindowText;
                    var dividerY = pedestrian.Top - DesktopTheme.Px(card, 4);
                    check(direction.Left == frame.Left && pedestrian.Right == frame.Right &&
                        direction.Right < pedestrian.Left && direction.Top == pedestrian.Top &&
                        card.ClientSize.Height - Math.Max(direction.Bottom, pedestrian.Bottom) >= DesktopTheme.Px(card, 8),
                        $"{width}px 창 현시 카드의 보행 칸 정렬과 아래 여백 · 카드 {card.ClientSize}, 방향 {direction.Bounds}, 시간 {pedestrian.Bounds}");
                    check(Enumerable.Range(dividerY - 1, 3).Any(y =>
                            cardImage.GetPixel(frame.Left + frame.Width / 2, y).ToArgb() == divider.ToArgb()),
                        $"{width}px 창 현시 카드에 보행 칸 구분선 표시");
                    var compactDirection = (direction as ICompactComboLabel)?.CompactText;
                    check(Equals(direction.SelectedItem, "SB 횡단보도(북측)") && compactDirection == "SB" &&
                        pedestrian.Text == "0 · 31 자동",
                        $"{width}px 창 보행녹색 방향 선택과 시간 · {direction.SelectedItem} / {compactDirection} / {pedestrian.Text}");
                    var requiredWidth = TextRenderer.MeasureText(pedestrian.Text, pedestrian.Font).Width;
                    var availableWidth = pedestrian.Width - pedestrian.Padding.Horizontal - pedestrian.Height / 2;
                    check(card.Width <= DesktopTheme.Px(card, 152) && requiredWidth <= availableWidth,
                        $"{width}px 창에 좁은 현시 카드와 보행시간 표시 · 카드 {card.Width}px, 시간 필요 {requiredWidth}px, 여유 {availableWidth}px");
                    using var planImage = new Bitmap(sketch.Width, sketch.Height);
                    sketch.DrawToBitmap(planImage, sketch.ClientRectangle);
                    var ink = DesktopTheme.CustomColors ? SignalPlanSketch.PedestrianGuideInk : SystemColors.Highlight;
                    check(Enumerable.Range(0, planImage.Height).Any(y => Enumerable.Range(0, planImage.Width)
                        .Any(x => planImage.GetPixel(x, y).ToArgb() == ink.ToArgb())),
                        $"{width}px 창의 횡단보도에서 대비가 큰 보행 점선 렌더링");
                    check(Enumerable.Range(0, planImage.Height).Any(y => Enumerable.Range(0, planImage.Width)
                        .Any(x => planImage.GetPixel(x, y).ToArgb() == SignalPlanSketch.ThroughGuideInk.ToArgb())),
                        $"{width}px 창에서 직진 유도선을 초록색으로 렌더링");
                    var toggle = Descendants(window).OfType<ToggleSwitch>().Single(control =>
                        control.Visible && control.Text == "비보호 좌회전 설정");
                    var restriction = Descendants(window).OfType<ToggleSwitch>().Single(control =>
                        control.Visible && control.Text == "적신호시 우회전 금지 설정");
                    check(toggle.Parent is FlowLayoutPanel pair && restriction.Parent == pair &&
                        pair.Parent is TableLayoutPanel header &&
                        header.GetControlFromPosition(0, 0) is Label hint &&
                        header.GetControlFromPosition(1, 0) == pair &&
                        hint.Right <= pair.Left && toggle.Right <= restriction.Left &&
                        Math.Abs(toggle.Top - restriction.Top) <= 2 &&
                        restriction.Right <= pair.ClientSize.Width && pair.Right <= header.ClientSize.Width,
                        $"{width}px 창에서 이동류 안내와 두 설정 토글이 한 줄에 들어감");
                    Save(window, folder, $"phase-pedestrian-styled-{width}");
                }
                window.Size = new Size(1024, 740);
                Pump();
            }
            var timer = new System.Windows.Forms.Timer { Interval = 100 };
            using (timer)
            {
                timer.Tick += (_, _) =>
                {
                    if (Form.ActiveForm is not ThemedDialog dialog || !dialog.Text.EndsWith("횡단보도 보행녹색", StringComparison.Ordinal)) return;
                    timer.Stop();
                    var inputs = Descendants(dialog).OfType<TextBox>().ToArray();
                    inputs[0].Text = count == 4 ? "4" : "35";
                    inputs[1].Text = "18";
                    Descendants(dialog).OfType<Button>().Single(button => button.Text == "조사값 적용").PerformClick();
                };
                var edit = Descendants(strip).OfType<Button>().FirstOrDefault(button =>
                    button.AccessibleName?.Contains($"자동 추정, 주기 시작 후 {selected}초에 시작, 31초 지속", StringComparison.Ordinal) == true);
                if (edit is not null)
                {
                    timer.Start();
                    edit.PerformClick();
                }
            }
            var stored = typeof(SignalWindow).GetMethod("Save", Private)!.Invoke(window, [false]) is true;
            window.Open(file);
            var reopenedStrip = Field<PhaseCardStrip>(count == 4 ? "phaseCards" : "fiveCards");
            const string southboundCrossing = "SB 횡단보도(북측)";
            Descendants(reopenedStrip).OfType<ComboBox>().Single(combo => combo.Items.Contains(southboundCrossing)).SelectedItem = southboundCrossing;
            var saved = SignalFiles.Read(file).Approaches.Single(a => a.Direction == sb);
            check(stored && saved.SurveyedCrosswalkTiming == new SignalCrosswalkTiming(count == 4 ? 4 : 35, 18) &&
                saved.RightTiming?.PedestrianGreenDuration == 18 &&
                Descendants(reopenedStrip).OfType<Button>().Any(button =>
                    button.AccessibleName?.Contains("조사", StringComparison.Ordinal) == true),
                $"{count}지에서 현시 카드 조사값 편집·저장·재열기");

            CheckPedestrianCardEdge(window, reopenedStrip, sb, count, count == 4 ? 1 : 0, folder, check);
        }

        var fullPhaseFile = Path.Combine(folder, "횡단보도 길이 없이 보행현시 입력.khca26");
        SignalFiles.Write(fullPhaseFile, four with
        {
            Name = "횡단보도 길이 없이 보행현시 입력",
            AutomaticPedestrianGreen = true,
            Approaches = four.Approaches.Select(a => a.Direction == sb ? a with { CrosswalkSignalized = true } : a).ToArray(),
        });
        using var fullPhaseWindow = new SignalWindow(windows, null) { Size = new Size(1024, 740) };
        fullPhaseWindow.Show();
        fullPhaseWindow.Open(fullPhaseFile);
        var fullPhaseTabs = (TabControl)typeof(SignalWindow).GetField("tabs", Private)!.GetValue(fullPhaseWindow)!;
        fullPhaseTabs.SelectedTab = (TabPage)typeof(SignalWindow).GetField("phasePage", Private)!.GetValue(fullPhaseWindow)!;
        Pump();
        var unset = Descendants(fullPhaseWindow).OfType<Button>()
            .Single(button => button.Visible && button.AccessibleName == "SB 횡단보도(북측) 보행녹색 추정 불가 편집");
        using var fillTimes = new System.Windows.Forms.Timer { Interval = 100 };
        fillTimes.Tick += (_, _) =>
        {
            if (Form.ActiveForm is not ThemedDialog dialog ||
                !dialog.Text.EndsWith("횡단보도 보행녹색", StringComparison.Ordinal)) return;
            fillTimes.Stop();
            var inputs = Descendants(dialog).OfType<TextBox>().ToArray();
            var dialogKey = typeof(Form).GetMethod("ProcessDialogKey", Private)!;
            inputs[0].Text = "0";
            inputs[1].Text = "33";
            inputs[1].Focus();
            SaveVisibleForm(dialog, folder, "phase-pedestrian-whole-green-settings");
            inputs[1].Text = "0";
            dialogKey.Invoke(dialog, [Keys.Enter]);
            var error = Descendants(dialog).OfType<Label>().Single(label => label.Text.StartsWith("시작은 0 이상", StringComparison.Ordinal));
            var errorBounds = dialog.RectangleToClient(error.Parent!.RectangleToScreen(error.Bounds));
            check(dialog.ClientSize.Width == DesktopTheme.Px(dialog, 340) &&
                dialog.ClientRectangle.Contains(errorBounds) && error.Height > error.Font.Height,
                "좁은 보행녹색 편집창에서 Enter 키로 입력을 검증하고 오류 안내를 줄바꿈");
            inputs[1].Text = "33";
            dialogKey.Invoke(dialog, [Keys.Enter]);
        };
        fillTimes.Start();
        unset.PerformClick();
        var savedFullPhase = typeof(SignalWindow).GetMethod("Save", Private)!.Invoke(fullPhaseWindow, [false]) is true;
        var fullPhaseApproach = SignalFiles.Read(fullPhaseFile).Approaches.Single(a => a.Direction == sb);
        check(savedFullPhase && fullPhaseApproach is { CrosswalkMetres: 0, SurveyedCrosswalkTiming: { Start: 0, Duration: 33 } },
            "횡단보도 길이 없이 1현시 녹색 전체를 보행녹색으로 저장");

        var split = SignalFiles.Read(fullPhaseFile);
        SignalFiles.Write(fullPhaseFile, split with
        {
            Stages = [split.Stages[0], split.Stages[0] with { Green = 8 }, split.Stages[0] with { Green = 10 }, split.Stages[1]],
        });
        fullPhaseWindow.Open(fullPhaseFile);
        fullPhaseTabs.SelectedTab = (TabPage)typeof(SignalWindow).GetField("phasePage", Private)!.GetValue(fullPhaseWindow)!;
        Pump();
        using var choosePhases = new System.Windows.Forms.Timer { Interval = 100 };
        choosePhases.Tick += (_, _) =>
        {
            if (Form.ActiveForm is not ThemedDialog dialog ||
                !dialog.Text.EndsWith("횡단보도 보행녹색", StringComparison.Ordinal)) return;
            choosePhases.Stop();
            var choices = Descendants(dialog).OfType<CheckBox>().ToArray();
            choices[0].Checked = choices[2].Checked = true;
            SaveVisibleForm(dialog, folder, "phase-pedestrian-select-phases");
            typeof(Form).GetMethod("ProcessDialogKey", Private)!.Invoke(dialog, [Keys.Enter]);
        };
        choosePhases.Start();
        Descendants(fullPhaseWindow).OfType<Button>().Single(button =>
            button.Visible && button.AccessibleName?.StartsWith("SB 횡단보도(북측) 보행녹색 조사", StringComparison.Ordinal) == true).PerformClick();
        var splitSaved = typeof(SignalWindow).GetMethod("Save", Private)!.Invoke(fullPhaseWindow, [false]) is true;
        var splitResult = SignalFiles.Read(fullPhaseFile);
        var selectedPhases = splitResult.Stages.Select((stage, index) => (stage, index))
            .Where(item => item.stage.PedestrianCrossings?.Contains(sb) == true).Select(item => item.index);
        check(splitSaved && selectedPhases.SequenceEqual(new[] { 0, 2 }) &&
            splitResult.Approaches.Single(a => a.Direction == sb).RightTiming is { PedestrianGreenStart: 0, PedestrianGreenDuration: 43 },
            "길이 없이 떨어진 1·3현시를 저장하고 두 녹색의 합 43초만 우회전에 적용");
        fullPhaseWindow.Open(fullPhaseFile);
        fullPhaseTabs.SelectedTab = (TabPage)typeof(SignalWindow).GetField("phasePage", Private)!.GetValue(fullPhaseWindow)!;
        Pump();
        check(Descendants(fullPhaseWindow).OfType<Button>().Count(button =>
                button.Visible && button.AccessibleName?.StartsWith("SB 횡단보도(북측) 보행녹색 1, 3현시 · 현시 지정·녹색 전체", StringComparison.Ordinal) == true) == 2,
            "재열기 후 선택한 두 현시 카드에만 보행 현시 지정 표시");

        var threePath = Path.Combine(folder, "3지 보행 현시.khca26");
        SignalFiles.Write(threePath, four with
        {
            Name = "3지 보행 현시",
            Approaches = four.Approaches.Where(approach => approach.Direction != wb).Select(approach =>
                approach.Direction == sb ? approach with { CrosswalkSignalized = true } : approach).ToArray(),
            Stages = four.Stages.Select(phase => phase with
            {
                Permissions = phase.Permissions.Where(permission => permission.Direction != wb).ToArray(),
            }).ToArray(),
        });
        fullPhaseWindow.Open(threePath);
        fullPhaseTabs.SelectedTab = (TabPage)typeof(SignalWindow).GetField("phasePage", Private)!.GetValue(fullPhaseWindow)!;
        Pump();
        var threeStrip = (PhaseCardStrip)typeof(SignalWindow).GetField("phaseCards", Private)!.GetValue(fullPhaseWindow)!;
        CheckPedestrianCardEdge(fullPhaseWindow, threeStrip, sb, 3, 0, folder, check);
        var threeSaved = typeof(SignalWindow).GetMethod("Save", Private)!.Invoke(fullPhaseWindow, [false]) is true;
        var three = SignalFiles.Read(threePath);
        check(threeSaved && three.Approaches.Single(approach => approach.Direction == sb).PedestrianPhasesUnassigned &&
            three.Stages.All(phase => phase.PedestrianCrossings?.Contains(sb) != true),
            "3지의 마지막 보행현시를 끈 상태를 저장");
    }

    private static void CheckPedestrianCardEdge(SignalWindow window, PhaseCardStrip strip, SignalDirection direction,
        int count, int edgePhase, string folder, Action<bool, string> check)
    {
        var target = Descendants(strip).OfType<TextBox>()
            .Single(box => box.AccessibleName == $"{edgePhase + 1}현시 녹색 (초)").Parent!;
        var diagram = (RectangleF)target.GetType().GetMethod("DiagramBounds", Private)!.Invoke(target, null)!;
        var edges = (System.Collections.IEnumerable)typeof(SignalWindow).GetMethod("PhasePedestrianEdges", Private)!
            .Invoke(window, [diagram, count > 4])!;
        var edge = edges.Cast<object>().Single(item =>
            (SignalDirection)item.GetType().GetProperty("Direction")!.GetValue(item)! == direction);
        var point = Point.Round((PointF)edge.GetType().GetProperty("Center")!.GetValue(edge)!);
        var inactiveInk = Color.FromArgb(0x46, 0x71, 0xAC);
        var activeInk = SignalPlanSketch.PedestrianGuideInk;
        bool HasInk(Color ink)
        {
            using var image = new Bitmap(target.Width, target.Height);
            target.DrawToBitmap(image, target.ClientRectangle);
            return Enumerable.Range(point.Y - 4, 9).Any(y =>
                Enumerable.Range(point.X - 4, 9).Any(x =>
                {
                    var pixel = image.GetPixel(x, y);
                    return Math.Abs(pixel.R - ink.R) + Math.Abs(pixel.G - ink.G) + Math.Abs(pixel.B - ink.B) < 110;
                }));
        }
        void ClickEdge()
        {
            var mouse = new MouseEventArgs(MouseButtons.Left, 1, point.X, point.Y, 0);
            target.GetType().GetMethod("OnMouseDown", Private)!.Invoke(target, [mouse]);
            target.GetType().GetMethod("OnMouseUp", Private)!.Invoke(target, [mouse]);
            Pump();
        }
        var beforeEdge = HasInk(inactiveInk);
        ClickEdge();
        var activeEdge = HasInk(activeInk);
        Save(window, folder, $"phase-pedestrian-edge-{count}");
        ClickEdge();
        var restoredEdge = HasInk(inactiveInk);
        check(beforeEdge && activeEdge && restoredEdge,
            $"{count}지에서 현시 카드의 횡단보도 선을 클릭해 보행 화살표로 전환하고 다시 클릭해 해제 · {point} 초기={beforeEdge}, 활성={activeEdge}, 해제={restoredEdge}");
    }

    private static void CheckOptimizationMenuAndApply(AnalysisWindows windows, string folder, Action<bool, string> check)
    {
        var file = Path.Combine(folder, "signal-optimize-menu.khca26");
        var input = SignalExamples.Protected() with { Name = Path.GetFileNameWithoutExtension(file) };
        SignalFiles.Write(file, input);
        using var window = new SignalWindow(windows, null) { Size = new Size(1100, 800) };
        window.Show();
        window.Open(file);
        T Field<T>(string name) => (T)typeof(SignalWindow).GetField(name, Private)!.GetValue(window)!;
        var menu = Field<ToolStripDropDownButton>("optimizeButton");
        menu.ShowDropDown();
        Pump();
        var drop = menu.DropDown;
        check(drop.Visible && (!DesktopTheme.CustomColors || drop.Renderer is MenuRenderer) &&
            Field<ToolStripMenuItem>("pedestrianMinimum").Checked &&
            Field<ToolStripButton>("exportKhcs").Text == "KHCS 파일로 변환하기",
            "도움말과 같은 신호 최적화 메뉴, 보행 최소녹색 체크 표시와 KHCS 변환 이름");
        if (drop.Visible && Screen.FromControl(drop).Bounds.Contains(drop.Bounds))
        {
            using var screenshot = new Bitmap(drop.Width, drop.Height);
            using var graphics = Graphics.FromImage(screenshot);
            graphics.CopyFromScreen(drop.Bounds.Location, Point.Empty, drop.Size);
            screenshot.Save(Path.Combine(folder, "signal-optimization-menu.png"));
        }
        menu.HideDropDown();

        string[][] displayed = [];
        SignalTimingResult? selected = null;
        var applyCandidate = false;
        var shown = false;
        using var timer = new System.Windows.Forms.Timer { Interval = 100 };
        timer.Tick += (_, _) =>
        {
            if (Form.ActiveForm is not { } dialog || dialog.Text != "신호 최적화 · 현시 비교") return;
            timer.Stop();
            shown = true;
            if (!applyCandidate) { dialog.DialogResult = DialogResult.Cancel; return; }
            SaveVisibleForm(dialog, folder, "signal-optimization-comparison");
            var apply = Descendants(dialog).OfType<AccentButton>().Single(button => button.Text == "최적화 신호 적용");
            var close = (Button)dialog.CancelButton!;
            var summaries = Descendants(dialog).OfType<GroupBox>().Select(group => group.Text).ToArray();
            check(dialog.Icon?.Handle == Program.AppIcon?.Handle && apply.Height == close.Height &&
                !Descendants(dialog).OfType<TabControl>().Any() && !Descendants(dialog).OfType<SignalTimeline>().Any() &&
                summaries.Contains("교차로 비교") && summaries.Contains("접근로별 평균접근지체"),
                "최적화 비교에 교차로·접근로 결과와 같은 높이의 적용·닫기 버튼 표시");
            var comparison = (DataGridView)dialog.Controls.Find("optimizationApproaches", true).Single();
            displayed = comparison.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow)
                .Select(row => new[] { 2, 3, 4 }.Select(i => row.Cells[i].Value?.ToString() ?? "").ToArray()).ToArray();
            if (apply.Enabled) apply.PerformClick();
            if (dialog.DialogResult == DialogResult.None) dialog.DialogResult = DialogResult.Cancel;
            selected = dialog.Tag as SignalTimingResult;
        };
        var greenBefore = input.Stages.Select(stage => stage.Green);
        var read = typeof(SignalWindow).GetMethod("ReadInput", Private)!;
        timer.Start();
        Field<ToolStripMenuItem>("optimizeDelay").PerformClick();
        timer.Stop();
        var cancelled = (SignalInput)read.Invoke(window, null)!;
        check(shown && cancelled.Stages.Select(stage => stage.Green).SequenceEqual(greenBefore),
            "지체 최소화 비교 창을 취소하면 입력 현시 유지");
        selected = null;
        applyCandidate = true;
        timer.Start();
        Field<ToolStripMenuItem>("optimizeDelay").PerformClick();
        timer.Stop();
        var applied = (SignalInput)read.Invoke(window, null)!;
        var recalculated = SignalAnalysis.Calculate(applied);
        check(selected != null && displayed.Length == selected.Original.Approaches.Count && displayed.Length > 0 &&
            selected.Original.Approaches.Select((approach, index) =>
            {
                var delay = recalculated.Approaches.Single(a => a.Direction == approach.Direction).Delay;
                var cells = displayed[index];
                return cells[1] == ResultNumber.Format(delay, 1, ResultMeasure.LowerInclusive) &&
                    decimal.TryParse(cells[0], out var from) && decimal.TryParse(cells[1], out var to) &&
                    decimal.TryParse(cells[2].Replace('−', '-'), out var delta) && delta == to - from;
            }).All(matches => matches), "최적화 접근로별 지체와 적용 후 표시 및 증감 일치");
        var saved = typeof(SignalWindow).GetMethod("Save", Private)!.Invoke(window, [false]) is true;
        check(selected is not null && saved && selected.Candidate.Delay < selected.Original.Delay &&
            applied.Stages.Select(stage => stage.Green).SequenceEqual(selected.Input.Stages.Select(stage => stage.Green)) &&
            SignalFiles.Read(file).Stages.Select(stage => stage.Green).SequenceEqual(applied.Stages.Select(stage => stage.Green)),
            $"현시 적용·저장 후 녹색 재확인 · {selected?.Original.Delay:F2} → {selected?.Candidate.Delay:F2}초/대");
    }

    private static void CheckRtorNumericBlanks(string folder, Action<bool, string> check)
    {
        const SignalDirection east = SignalDirection.Eastbound, west = SignalDirection.Westbound, north = SignalDirection.Northbound;
        const SignalTurn left = SignalTurn.Left, through = SignalTurn.Through, right = SignalTurn.Right;
        var input = new SignalInput
        {
            Name = "합성 3지 우회전 분석지",
            Approaches = [
                new() { Direction = east, Lanes = [new(through), new(through), new(right)], Through = new(700), Right = new(120),
                    RightTiming = new(0, 0) { NoPedestrianConflict = true } },
                new() { Direction = west, Lanes = [new(left), new(through), new(through)], Left = new(160), Through = new(900) },
                new() { Direction = north, Lanes = [new(left), new(right)], Left = new(220), Right = new(170),
                    RightTiming = new(0, 20) },
            ],
            Stages = [
                new() { Green = 40, Permissions = [new(east, through), new(west, through)] },
                new() { Green = 18, Permissions = [new(west, left | through)] },
                new() { Green = 33, Permissions = [new(north, left)] },
            ],
        };
        var path = Path.Combine(folder, "three-leg-rtor-numeric-blanks.xlsx");
        AnalysisSheetExport.Write(SignalAnalysisSheet.Build(input, SignalAnalysis.Calculate(input)), path);
        using var book = System.IO.Compression.ZipFile.OpenRead(path);
        using var stream = book.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var xml = System.Xml.Linq.XDocument.Load(stream);
        var ns = xml.Root!.Name.Namespace;
        var cells = xml.Descendants(ns + "c").ToDictionary(cell => (string)cell.Attribute("r")!);
        var slots = new (string Address, FieldSheetStyle Style)[]
        {
            ("J88", FieldSheetStyle.TableCenteredHundredths), ("J90", FieldSheetStyle.TableCenteredHundredths),
            ("J94", FieldSheetStyle.SignalCellGroupedDecimal), ("J96", FieldSheetStyle.SignalCellGroupedDecimal),
            ("J112", FieldSheetStyle.TableCenteredDecimal), ("E131", FieldSheetStyle.TableCenteredHundredths),
            ("E140", FieldSheetStyle.TableCenteredDecimal), ("J140", FieldSheetStyle.TableCenteredDecimal),
        };
        check(slots.All(slot => cells.TryGetValue(slot.Address, out var cell) && cell.Attribute("t") is null &&
            !cell.HasElements && (int?)cell.Attribute("s") == (int)slot.Style),
            "3지 RTOR·RTOG 미산정 칸은 숫자 서식을 유지하고 값은 공란");
    }

    private static void CheckRecordedClearance(AnalysisWindows windows, string folder, Action<bool, string> check)
    {
        var baseline = SignalExamples.ManualCombinedLeft(full: true);
        const SignalDirection west = SignalDirection.Westbound;
        var arrival = baseline.Stages.Where(stage => stage.For(west).HasFlag(SignalTurn.Through)).Sum(stage => stage.Green) / baseline.Cycle;
        var input = baseline with
        {
            Name = "합성 · 원형녹색 비보호",
            Approaches = baseline.Approaches.Select(approach => approach.Direction == west
                ? approach with { GreenArrival = arrival } : approach).ToArray(),
            Stages = baseline.Stages.Select((stage, index) => stage with
            {
                RedDuringYellow = stage.Permissions.Select(permission => permission.Direction).Order().ToArray(),
                ImplicitCombinedLeft = index == 1 ? [west] : null,
            }).ToArray(),
        };
        var temp = Directory.CreateTempSubdirectory("khca-clearance-ui-");
        try
        {
            var path = Path.Combine(temp.FullName, "synthetic.khcs");
            SignalFiles.WriteOfficial(path, input);
            using var window = new SignalWindow(windows, path) { StartPosition = FormStartPosition.Manual, Location = Point.Empty, Size = new Size(1280, 800) };
            window.Show();
            Pump();
            var type = typeof(SignalWindow);
            var tabs = (TabControl)type.GetField("tabs", Private)!.GetValue(window)!;
            tabs.SelectedTab = (TabPage)type.GetField("phasePage", Private)!.GetValue(window)!;
            Pump();
            var imported = (SignalInput)type.GetMethod("ReadInput", Private)!.Invoke(window, null)!;
            check(imported.Stages[1].ImplicitCombinedLeft?.SequenceEqual([west]) == true &&
                imported.Stages.Zip(input.Stages).All(pair => pair.First.RedDuringYellow?.SequenceEqual(pair.Second.RedDuringYellow!) == true),
                "KHCS 불러오기 화면에서 원형녹색 비보호와 종료 등화가 보존됨");
            SaveVisibleForm(window, folder, "phase-import-recorded-clearance");
        }
        finally { temp.Delete(recursive: true); }
    }

    private static void CheckPanelWheelScroll(Action<bool, string> check)
    {
        using var form = new Form { ClientSize = new Size(440, 260) };
        var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, AutoScrollMinSize = new Size(650, 1200) };
        var summary = new Label { Text = "분석 결과" };
        var table = new DataGridView { ReadOnly = true, Height = 100, Top = 30, AllowUserToAddRows = false };
        table.Columns.Add("result", "결과");
        table.Rows.Add("통과");
        panel.Controls.Add(summary);
        panel.Controls.Add(table);
        form.Controls.Add(panel);
        form.Show();
        Pump();
        panel.AutoScrollPosition = new Point(25, 100);

        using var wheel = new PanelWheelScroll();
        var delta = new IntPtr(-120 << 16);
        var message = Message.Create(table.Handle, 0x020A, delta, IntPtr.Zero);
        var accepted = wheel.PreFilterMessage(ref message);
        var deadline = Environment.TickCount64 + 500;
        var expected = SystemInformation.MouseWheelScrollLines switch
        {
            < 0 => panel.ClientSize.Height,
            var lines => panel.LogicalToDeviceUnits(16) * lines,
        };
        while (-panel.AutoScrollPosition.Y != 100 + expected && Environment.TickCount64 < deadline)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        check(accepted && panel.AutoScrollPosition == new Point(-25, -(100 + expected)),
            "결과 표 위에서 휠 이동량에 Windows 설정을 적용하고 기존 가로 위치 유지");

        var selection = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Left = 40, Top = 1050 };
        selection.Items.AddRange(["첫 번째", "두 번째"]);
        selection.SelectedIndex = 0;
        var last = new Label { Text = "마지막 입력 항목", Left = 40, Top = 1175 };
        panel.Controls.AddRange([selection, last]);
        panel.AutoScrollPosition = new Point(25, int.MaxValue);
        var bottom = -panel.AutoScrollPosition.Y;
        panel.AutoScrollPosition = new Point(25, bottom - 15);
        check(bottom > 15 && selection.Focus(), "스크롤 끝 근처 콤보에 포커스");
        var pointer = selection.PointToScreen(new Point(2, 2));
        var wheelLocation = new IntPtr((pointer.X & 0xFFFF) | ((pointer.Y & 0xFFFF) << 16));
        var wheelOverSelection = Message.Create(selection.Handle, 0x020A, delta, wheelLocation);
        check(wheel.PreFilterMessage(ref wheelOverSelection), "닫힌 콤보 위의 세로 휠을 페이지에 전달");
        deadline = Environment.TickCount64 + 500;
        while (-panel.AutoScrollPosition.Y != bottom && Environment.TickCount64 < deadline)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        check(panel.AutoScrollPosition == new Point(-25, -bottom) && last.Bottom <= panel.ClientSize.Height &&
            selection.SelectedIndex == 0, "가로 위치와 콤보 입력을 유지하고 마지막 항목까지 세로 스크롤");

        var modifiedWheel = Message.Create(summary.Handle, 0x020A, new IntPtr(delta.ToInt64() | 0x0004), IntPtr.Zero);
        check(!wheel.PreFilterMessage(ref modifiedWheel), "Shift+휠은 원래 컨트롤로 전달");
    }

    private static void CheckSaveConfirmation(AnalysisWindows windows, string source, string folder, Action<bool, string> check)
    {
        const string name = "저장 확인 검증";
        var file = Path.Combine(folder, name + ".khca26");
        SignalFiles.Write(file, SignalFiles.ReadForAnalysis(source) with { Name = name });
        using var window = new SignalWindow(windows, null) { StartPosition = FormStartPosition.Manual, Location = Point.Empty };
        window.Show();
        window.Open(file);
        var surveyor = (TextBox)typeof(SignalWindow).GetField("surveyor", Private)!.GetValue(window)!;
        var confirmLeave = typeof(SignalWindow).GetMethod("ConfirmLeave", Private)!;
        var automatic = AppMessage.Automatic;

        try
        {
            foreach (var ownerWidth in new[] { 1280, 800 })
            {
                window.Size = new Size(ownerWidth, 740);
                var changed = $"조사자 {ownerWidth}";
                surveyor.Text = changed;
                AppMessage.Automatic = (text, buttons) =>
                {
                    if (buttons != MessageBoxButtons.YesNoCancel)
                    {
                        check(false, text);
                        return DialogResult.Cancel;
                    }

                    using var dialog = new AppMessage.MessageDialog(text, Program.ProductName, buttons,
                        MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
                    dialog.Shown += (_, _) =>
                    {
                        var choices = Descendants(dialog).OfType<Button>().OrderBy(button => button.PointToScreen(Point.Empty).X).ToArray();
                        var yes = choices.FirstOrDefault(button => button.DialogResult == DialogResult.Yes);
                        check(choices.Select(button => button.Text).SequenceEqual(["예", "아니요", "취소"]) &&
                            choices.All(button => button.Visible && button.Enabled &&
                                button.Parent!.RectangleToScreen(button.Parent.ClientRectangle)
                                    .Contains(button.RectangleToScreen(button.ClientRectangle))) &&
                            yes == dialog.AcceptButton && dialog.CancelButton is Button { DialogResult: DialogResult.Cancel },
                            $"{ownerWidth}px 창의 저장 확인에서 예·아니요·취소가 모두 표시되고 기본 응답은 예");
                        Save(dialog, folder, $"save-confirmation-{ownerWidth}");
                        if (yes is null) dialog.Close();
                        else yes.PerformClick();
                    };
                    return dialog.ShowDialog(window);
                };
                check(confirmLeave.Invoke(window, null) is true && SignalFiles.Read(file).Surveyor == changed,
                    $"{ownerWidth}px 창의 저장 확인에서 예를 누르면 수정한 값이 파일에 저장");
            }
        }
        finally { AppMessage.Automatic = automatic; }
    }

    private static void CheckFiveTrafficGuide(SignalWindow window, TabControl tabs, SignalFiveLegGeometry geometry,
        string folder, Action<bool, string> check)
    {
        var type = typeof(SignalWindow);
        T Field<T>(string name) => (T)type.GetField(name, Private)!.GetValue(window)!;
        var branch = geometry.Legs.SelectMany(leg => geometry.GuideDestinations(leg.Id, 1))
            .First(move => move.Kind is "TL" or "TR");
        var origin = SignalFiveLegGeometry.DirectionAt(branch.FromClock);
        var destination = SignalFiveLegGeometry.DirectionAt(branch.ToClock);
        var traffic = Field<TabPage>("trafficPage");
        var legTabs = Field<TabControl>("fiveTrafficTabs");
        var volumes = Field<DataGridView>("fiveVolumes");
        var matrix = Field<DataGridView>("fiveVolumeMatrix");
        tabs.SelectedTab = traffic;
        legTabs.SelectedTab = legTabs.TabPages.Cast<TabPage>().Single(page => Equals(page.Tag, branch.From));
        volumes.Rows.Cast<DataGridViewRow>().Single(row => Equals(row.Tag, branch.From)).Cells[7].Value = true;
        Pump();
        matrix.CurrentCell = matrix[branch.Kind == "TL" ? 3 : 4, 0];
        matrix.Focus();
        Pump();
        var plan = Descendants(traffic).OfType<SignalPlanSketch>().Single(sketch => sketch.Visible);
        check(plan.SelectedTrafficMovement?.Invoke() is { Turn: SignalTurn.Through } movement &&
            movement.Origin == origin && movement.Exit == destination, $"{geometry.Legs.Count}지 직진 분기 교통량 칸 → 정확한 진출 방향");
        CheckTrafficArrow(plan, check);
        window.Size = new Size(980, 740);
        Pump();
        check(plan.Visible && matrix.Visible && plan.Width > 100 && matrix.Width > plan.Width, "좁은 창에서 교통량 표와 유도선 도면 표시");
        CheckTrafficConditions(traffic, check);
        Save(window, folder, $"traffic-guide-{geometry.Legs.Count}-980");

        type.GetMethod("AddMovementRows", Private)!.Invoke(window,
            [geometry, new[] { new SignalFileMovement(branch.From, branch.To, branch.Kind, true, 40, 0) }]);
        legTabs.SelectedTab = legTabs.TabPages[^1];
        var od = Field<DataGridView>("fiveOd");
        od.CurrentCell = od[3, 0];
        od.Focus();
        Pump();
        check(plan.SelectedTrafficMovement?.Invoke() is { } odMove && odMove.Origin == origin && odMove.Exit == destination,
            "기종점 교통량 칸 → 해당 행의 출발 접근로와 진출로 연결");
        window.Size = new Size(1280, 850);
    }

    private static void CheckTrafficConditions(TabPage page, Action<bool, string> check)
    {
        var group = Descendants(page).OfType<GroupBox>().Single(item => item.Visible && item.Text == "교통 조건");
        var field = Descendants(group).OfType<ReferenceField>().Single(item => item.FullLabel == "첨두시간계수 (PHF)");
        check(field.Visible && field.FullLabel == "첨두시간계수 (PHF)" && field.Width > 0 &&
            new[] { "녹색신호 도착률", "상류 포화도" }.All(name => Descendants(group).Any(editor => editor.Visible && editor.AccessibleName == name)),
            "교통 조건에는 PHF, 도착률과 포화도를 항상 표시");
    }

    private static void CheckTrafficArrow(SignalPlanSketch plan, Action<bool, string> check)
    {
        var movement = plan.SelectedTrafficMovement;
        using var without = new Bitmap(plan.Width, plan.Height);
        try
        {
            plan.SelectedTrafficMovement = null;
            plan.DrawToBitmap(without, new Rectangle(Point.Empty, without.Size));
        }
        finally { plan.SelectedTrafficMovement = movement; }
        using var bitmap = new Bitmap(plan.Width, plan.Height);
        plan.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
        var ink = (DesktopTheme.CustomColors ? SignalPlanSketch.TrafficGuideInk : SystemColors.Highlight).ToArgb();
        var pixels = 0;
        for (var y = 0; y < bitmap.Height; y++)
            for (var x = 0; x < bitmap.Width; x++)
                if (bitmap.GetPixel(x, y).ToArgb() == ink && without.GetPixel(x, y).ToArgb() != ink)
                    pixels++;
        check(pixels >= DesktopTheme.Px(plan, 35), "교통량 도면에 선택한 이동의 유도선과 화살촉 렌더링");
    }

    private static void CheckWideSignalSheet(string folder, Action<bool, string> check)
    {
        var plan = SignalFiveLegGeometry.NewSingleApproachPlan(6);
        var input = plan with
        {
            Name = "6지 · 접근로별 8차로 인쇄",
            Approaches = plan.Approaches.Select(approach => approach with
            {
                Lanes = [new(SignalTurn.Left), .. Enumerable.Repeat(new SignalLane(SignalTurn.Through), 6), new(SignalTurn.Right)],
                Left = new(90), Through = new(1380), Right = new(120),
            }).ToArray(),
        };
        var sheet = SignalAnalysisSheet.Build(input, SignalAnalysis.Calculate(input));
        var print = sheet.ForPrint();
        using var fonts = new SheetFonts(print);
        var pages = SheetPages.Layout(print, fonts);
        var tables = pages.SelectMany(page => page.Items).OfType<SheetPages.TableItem>().ToArray();
        double[] NumericCells(AnalysisSheet report) => report.Blocks.OfType<SheetTable>()
            .SelectMany(table => table.Placed).Select(placed => placed.Cell).Where(cell => cell.IsNumber)
            .Select(cell => Convert.ToDouble(cell.Value)).Order().ToArray();
        check(sheet.WideSignalReport && print.Columns <= 22 && pages.Count > 1 &&
            NumericCells(sheet).SequenceEqual(NumericCells(print)) &&
            tables.All(table => table.ColumnX[^1] <= SheetPages.PageWidth - fonts.SideMargin &&
                table.Y + table.Height <= SheetPages.PageHeight - 57 + .01f),
            "6지 48차로 PDF · 접근로별 표 분할, 결과 수치 보존 및 A4 가로 영역 안에 배치");

        var xlsx = Path.Combine(folder, "sheet-six-leg-wide.xlsx");
        var pdf = Path.Combine(folder, "sheet-six-leg-wide.pdf");
        AnalysisSheetExport.Write(sheet, xlsx);
        AnalysisSheetExport.Write(sheet, pdf);
        using var zip = System.IO.Compression.ZipFile.OpenRead(xlsx);
        using var worksheet = zip.GetEntry("xl/worksheets/sheet2.xml")!.Open();
        using var workbook = zip.GetEntry("xl/workbook.xml")!.Open();
        var xml = System.Xml.Linq.XDocument.Load(worksheet);
        var book = System.Xml.Linq.XDocument.Load(workbook);
        var ns = xml.Root!.Name.Namespace;
        var breaks = xml.Descendants(ns + "brk").Select(element => (int)element.Attribute("id")!).ToArray();
        int RowNumber(string address) => int.Parse(address.TrimStart(address.TakeWhile(char.IsLetter).ToArray()));
        var merges = xml.Descendants(ns + "mergeCell").Select(element => ((string)element.Attribute("ref")!).Split(':'))
            .Select(range => (First: RowNumber(range[0]), Last: RowNumber(range[^1]))).ToArray();
        check(breaks.Length > 0 && breaks.All(row => !merges.Any(merge => merge.First <= row && merge.Last > row)) &&
            book.Descendants(ns + "definedName").Any(element => (string?)element.Attribute("name") == "_xlnm.Print_Titles") &&
            book.Descendants(ns + "sheet").Select(element => (string?)element.Attribute("name"))
                .SequenceEqual(["분석결과", "인쇄용"]) &&
            (int?)xml.Descendants(ns + "pageSetup").Single().Attribute("scale") is >= 55 and <= 100,
            "6지 48차로 Excel · 분석결과·인쇄용 시트, 인쇄 비율, 반복 제목과 병합 셀 바깥의 페이지 나눔");
    }

    private static void CheckFiveLegLaneGuides(SignalWindow window, string folder, Action<bool, string> check)
    {
        foreach (var count in new[] { 5, 6 })
        {
            var input = SignalFiveLegGeometry.NewSingleApproachPlan(count);
            var geometry = input.FiveLegGeometry!;
            var origin = geometry.Legs[0];
            var first = input.Approaches[0] with { Lanes = [new(SignalTurn.Left), new(), new(SignalTurn.Right)] };
            var expected = geometry.GuideDestinations(origin.Id, 2).First(move => move.Kind == (count == 5 ? "T" : "TL"));
            // A stale zero O-D row must not mask a positive aggregate input. In the six-leg
            // case the positive O-D record is the only evidence for the left branch.
            if (count == 5) first = first with { Through = new(100, 5) };
            input = input with
            {
                Approaches = [first, .. input.Approaches.Skip(1)],
                FiveLegGeometry = geometry with { Movements = [new(origin.Id, expected.To, expected.Kind, true, count == 5 ? 0 : 100, count == 5 ? 0 : 5)] },
            };
            typeof(SignalWindow).GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!.Invoke(window, [input, null]);
            var draft = (SignalInput)typeof(SignalWindow).GetMethod("ReadFiveMovementLayout", Private)!.Invoke(window, [false])!;
            using var editor = new SignalGuidePathDialog(draft, origin.Id);
            editor.Show(window);
            Pump();
            Button ButtonNamed(string title) => Descendants(editor).OfType<Button>().Single(button => button.Text == title);
            ComboBox ComboNamed(string name) => Descendants(editor).OfType<ComboBox>().Single(box => box.AccessibleName == name);
            ButtonNamed("빈 차로 자동 맞춤").PerformClick();
            Pump();
            var assignment = editor.Lanes[origin.Id];
            var chooser = ComboNamed("편집할 유도선");
            var preview = chooser.Items.Count == 1 && chooser.Items[0]!.ToString()!.Contains($"→ {expected.To}번");
            check(assignment[0].Turns == SignalTurn.Left && assignment[1].Allows(expected.Kind) && assignment[2].Turns == SignalTurn.Right &&
                preview && editor.Paths.Count == 0, $"{count}지 기종점으로 빈 2차로만 자동 설정하고 예상 유도선은 저장 안 함");
            var canvas = Descendants(editor).Single(control => control.AccessibleName == "교차로 유도선 도면");
            void ClickPlan(Point point) => canvas.GetType().GetMethod("OnMouseDown", Private)!
                .Invoke(canvas, [new MouseEventArgs(MouseButtons.Left, 1, point.X, point.Y, 0)]);
            Point LanePoint(int lane) => Point.Round((PointF)canvas.GetType().GetMethod("LanePoint", Private)!.Invoke(canvas, [origin, lane])!);
            ClickPlan(LanePoint(3));
            check(ComboNamed("진입 차로").SelectedIndex == 2, $"{count}지 도면의 차로 표시를 누르면 해당 차로 선택");
            ClickPlan(LanePoint(2));
            chooser.SelectedIndex = 0;
            Pump();
            var exit = Descendants(editor).OfType<NumericUpDown>().Single(control => control.AccessibleName == "진출 차로");
            exit.Value = 2;
            var middle = new Point(canvas.Width / 2, canvas.Height / 2);
            ClickPlan(middle);
            ClickPlan(new Point(middle.X + 12, middle.Y + 16));
            ButtonNamed("점 되돌리기").PerformClick();
            ButtonNamed("유도선 확정").PerformClick();
            Pump();
            check(editor.Paths is [{ ToLane: 2 } guide] && guide.Movement == expected && guide.Bends.Count == 1,
                $"{count}지 진출 차로 수정과 확정 유도선 반영");
            var laneChoice = ComboNamed("차로별 허용 이동류");
            var storedChoice = laneChoice.SelectedItem;
            laneChoice.SelectedIndex = 0;
            check(editor.Paths.Count == 0 && assignment[1].Turns == SignalTurn.None, $"{count}지 수동 이동류 변경에서 연결 재계산");
            laneChoice.SelectedItem = storedChoice;
            editor.Size = new Size(1050, 750);
            Pump();
            Save(editor, folder, $"lane-guides-{count}-wide");
            editor.Size = editor.MinimumSize;
            Pump();
            check(chooser.Visible && chooser.Parent!.Bottom < editor.ClientSize.Height && ButtonNamed("적용").Visible,
                $"{count}지 좁은 창에서 유도선 선택과 적용 버튼 표시");
            Save(editor, folder, $"lane-guides-{count}-narrow");
            typeof(SignalWindow).GetMethod("ApplyFiveMovementLayout", Private)!.Invoke(window, [editor.Lanes, editor.Paths]);
            var applied = (SignalInput)typeof(SignalWindow).GetMethod("ReadFiveLegInput", Private)!.Invoke(window, null)!;
            check(applied.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed))
                    .SequenceEqual(input.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed))) &&
                applied.FiveLegGeometry?.GuidePaths is [{ ToLane: 2 }] &&
                (count == 5 || applied.FiveLegGeometry.Branches.Any(branch => branch.From == origin.Id && branch.Lane == 2 && branch.Left)),
                $"{count}지 적용 후 신호시간·기존 차로 유지와 이동류·확정선 저장");
            var path = Path.Combine(Path.GetTempPath(), $"khca-guides-{Guid.NewGuid():N}.khca26");
            try
            {
                SignalFiles.Write(path, applied);
                var reopened = SignalFiles.Read(path);
                var reopenedOrigin = reopened.Approaches.Single(approach => approach.Direction == origin.Direction);
                check(reopened.FiveLegGeometry?.GuidePaths is [{ ToLane: 2 } line] && line.Movement == expected &&
                    line.Bends.SequenceEqual(editor.Paths[0].Bends) &&
                    reopened.FiveLegGeometry.Movements.SequenceEqual(input.FiveLegGeometry!.Movements) &&
                    reopenedOrigin.Through == first.Through,
                    $"{count}지 사용자 수정 유도선과 기종점·집계 교통량 저장·재열기");
            }
            finally { File.Delete(path); }
            editor.Close();
        }
        var ambiguous = FiveLegLaneMovement.Suggest([new(), new()], ["T"]);
        check(ambiguous.Count == 0, "이동류별 교통량만으로 차로 배분이 불명확한 경우 공란 유지");
    }

    private static void CheckApproachRoadNames(SignalWindow window, string cardinalFile, string fiveLegFile,
        Action<bool, string> check)
    {
        var type = typeof(SignalWindow);
        var load = type.GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!;
        var read = type.GetMethod("ReadInput", Private)!;
        var tabs = (TabControl)type.GetField("tabs", Private)!.GetValue(window)!;
        var basic = (TabPage)type.GetField("inputPage", Private)!.GetValue(window)!;
        var lanes = (TabPage)type.GetField("lanePage", Private)!.GetValue(window)!;
        foreach (var source in new[] { cardinalFile, fiveLegFile })
        {
            var original = SignalFiles.Read(source);
            var input = original with
            {
                CrossRoadA = "기존대로", CrossRoadB = "기존길", CrossRoadC = null,
                Approaches = original.Approaches.Select(approach => approach with { Name = "" }).ToArray(),
            };
            load.Invoke(window, [input, null]);
            tabs.SelectedTab = lanes;
            Pump();
            string ReportRoads(SignalInput value) => SignalAnalysisSheet.Build(value, SignalAnalysis.Calculate(value))
                .Blocks.OfType<SheetFields>().Single().Items.Single(item => item.Label == "교차로도로").Value;
            var editor = Descendants(lanes).OfType<TextBox>().Single(box => box.Visible && box.AccessibleName == "접근로 도로명");
            check(!Descendants(basic).Any(control => control.AccessibleName is "교차로 도로 A" or "교차로 도로 B" or "교차로 도로 C") &&
                ReportRoads(input) == "기존대로 · 기존길", "기본 정보 도로 항목 제거 및 기존 교차로 도로명 표시");
            editor.Text = "가람대로";
            var named = (SignalInput)read.Invoke(window, null)!;
            var file = Path.Combine(Path.GetTempPath(), $"khca-road-{Guid.NewGuid():N}.khca26");
            var exchange = Path.ChangeExtension(file, ".khcs");
            try
            {
                SignalFiles.Write(file, named);
                SignalFiles.WriteOfficial(exchange, named);
                check(ReportRoads(named) == "가람대로" && new[] { file, exchange }.Select(SignalFiles.Read).All(project =>
                        project.Approaches.Any(approach => approach.Name == "가람대로") &&
                        project.CrossRoadA == "기존대로" && project.CrossRoadB == "기존길"),
                    $"{named.Approaches.Count}지 접근로 도로명 입력, 분석지 반영 및 자체·KHCS 저장 왕복");
            }
            finally
            {
                File.Delete(file);
                File.Delete(exchange);
            }
        }
        type.GetField("dirty", Private)!.SetValue(window, false);
    }

    private static void CheckInitialToolChoice(string folder, Action<bool, string> check)
    {
        using var context = new AnalysisWindows();
        context.Start(null);
        var workspace = (WorkspaceWindow)context.MainForm!;
        Pump();
        var processDialogKey = typeof(Form).GetMethod("ProcessDialogKey", Private)!;
        var processShortcut = typeof(WorkspaceWindow).GetMethod("ProcessCmdKey", Private)!;
        var expectedTools = workspace.SnapshotTargets().ToArray();

        InspectPicker(dialog =>
        {
            var headers = Descendants(dialog).OfType<AnalysisToolDialog.AccordionHeader>().ToArray();
            var tools = Descendants(dialog).OfType<AnalysisToolDialog.ToolButton>().ToArray();
            check(headers.Select(header => header.Text).SequenceEqual(new[] { "교차로", "고속도로", "일반도로", "기타시설", "기타 도구" }) &&
                tools.Select(button => button.Text).SequenceEqual(expectedTools.Select(tool => tool.Title)),
                "시작 화면 새 분석 → 아코디언 분류 5개와 도구 15개");
            check(tools.Length == 15 && tools.Zip(expectedTools).All(pair => pair.First.Glyph is { } glyph && glyph == Glyphs.ForAnalysis(pair.Second.Name)),
                "분석 도구 버튼의 픽토그램이 탐색 목록과 일치");
            if (DesktopTheme.CustomColors)
            {
                var fills = new[] { DesktopTheme.Accent, DesktopTheme.Blend(DesktopTheme.Accent, DesktopTheme.AccentText, .45) };
                check(headers.All(header =>
                {
                    using var image = new Bitmap(header.Width, header.Height);
                    header.DrawToBitmap(image, header.ClientRectangle);
                    return fills.Contains(image.GetPixel(image.Width / 2, image.Height / 2));
                }), "상위 분류 5개에 보라색 배경 표시");
            }
            var pickerBounds = dialog.RectangleToScreen(dialog.ClientRectangle);
            foreach (var header in headers.Skip(1).Append(headers[0]))
            {
                header.PerformClick();
                Pump();
                check(header.Expanded && headers.Count(item => item.Expanded) == 1 &&
                    tools.Any(button => button.Visible) && tools.Where(button => button.Visible).All(button =>
                        button.Height > 0 && pickerBounds.Contains(button.RectangleToScreen(button.ClientRectangle))),
                    $"{header.Text} 분류만 펼치고 해당 도구를 모두 표시");
            }
            SaveVisibleForm(dialog, folder, "workspace-start-tool-picker");
            processDialogKey.Invoke(dialog, [Keys.Escape]);
        }, () => workspace.SnapshotCommand("새 분석")!.PerformClick());
        check(workspace.ActiveAnalysis is null, "도구 선택 창 Esc → 시작 화면 유지");

        workspace.Size = new Size(800, 600);
        Pump();
        InspectPicker(dialog =>
        {
            var groupButtons = Descendants(dialog).OfType<AnalysisToolDialog.ToolButton>().Where(button => button.Visible).ToArray();
            var first = groupButtons[0];
            var next = groupButtons[1];
            first.Focus();
            dialog.SelectNextControl(first, forward: true, tabStopOnly: true, nested: true, wrap: false);
            check(next.Text == "비신호교차로" && next.Focused, "좁은 창에서 Tab으로 분석 도구 이동");
            SaveVisibleForm(dialog, folder, "workspace-start-tool-picker-800");
            processDialogKey.Invoke(dialog, [Keys.Enter]);
        }, () => processShortcut.Invoke(workspace, [Message.Create(workspace.Handle, 0, IntPtr.Zero, IntPtr.Zero), Keys.Control | Keys.N]));
        check(workspace.ActiveAnalysis is UnsignalizedWindow, "시작 화면 Ctrl+N 및 Enter → 선택한 도구의 새 분석 탭");
        var active = workspace.ActiveAnalysis;
        var navigation = Descendants(workspace).OfType<TreeView>().Single(tree => tree.AccessibleName == "분석 목록");
        foreach (var width in new[] { 800, 1280 })
        {
            workspace.Size = new Size(width, 720);
            Pump();
            var hasToggle = Descendants(workspace).Any(control => control.AccessibleName is "분석 도구 접기" or "분석 도구 펼치기");
            check(navigation.Visible && navigation.Width > 0 && !hasToggle && workspace.ActiveAnalysis == active,
                $"{width}px 창에서 분석 목록과 현재 탭 표시, 접기 버튼 없음");
            SaveVisibleForm(workspace, folder, $"workspace-navigation-{width}");
        }
        navigation.Focus();
        navigation.SelectedNode = navigation.Nodes[0].Nodes[2];
        typeof(Control).GetMethod("OnKeyDown", Private)!.Invoke(navigation, [new KeyEventArgs(Keys.Enter)]);
        Pump();
        check(workspace.ActiveAnalysis is RoundaboutWindow, "분석 목록의 Enter 키로 회전교차로 열기");

        void InspectPicker(Action<AnalysisToolDialog> inspect, Action command)
        {
            var shown = false;
            workspace.BeginInvoke(() =>
            {
                var picker = Application.OpenForms.OfType<AnalysisToolDialog>().SingleOrDefault();
                if (picker is null) return;
                shown = true;
                Pump();
                try { inspect(picker); }
                finally { if (picker.Visible) picker.Close(); }
            });
            command();
            Pump();
            check(shown, "시작 화면 명령으로 분석 도구 선택 창 표시");
        }
    }

    private static void CheckRecentTools(string folder, string cardinalFile, Action<bool, string> check)
    {
        var before = RecentFiles.Items.ToArray();
        var automatic = AppMessage.Automatic;
        var signal = Path.Combine(folder, "최근 신호 예제.khcs");
        var unsignal = Path.Combine(folder, "최근 비신호 예제.khca26");
        try
        {
            File.Copy(cardinalFile, signal, overwrite: true);
            UnsignalizedFiles.Write(unsignal, UnsignalizedExamples.Load(1));
            RecentFiles.Clear();
            using var context = new AnalysisWindows();
            context.Start(null);
            var workspace = (WorkspaceWindow)context.MainForm!;
            var messages = new List<string>();
            AppMessage.Automatic = (message, _) => { messages.Add(message); return DialogResult.OK; };

            var title = Descendants(workspace).OfType<Label>().Single(label => label.Text == "분석을 시작하세요");
            var body = title.Parent!;
            var viewport = body.Parent!;
            void CheckCentered(int width, string state)
            {
                var block = body.Bounds;
                check(Math.Abs(block.Left + block.Width / 2 - viewport.ClientSize.Width / 2) <= 2 &&
                    Math.Abs(block.Top + block.Height / 2 - viewport.ClientSize.Height / 2) <= 2 &&
                    Math.Abs(title.Left + title.Width / 2 - block.Width / 2) <= 2,
                    $"{width}px 시작 화면 {state} 안내 영역 가로·세로 중앙 · {block} / {viewport.ClientSize}");
            }
            workspace.Size = new Size(1280, 650);
            Pump();
            CheckCentered(1280, "최근 파일 없음");
            SaveVisibleForm(workspace, folder, "workspace-start-centered-empty");
            RecentFiles.Add(signal);
            RecentFiles.Add(unsignal);
            Pump();

            Button[] RecentButtons() => Descendants(workspace).OfType<Button>()
                .Where(button => button.AccessibleName?.StartsWith("최근 파일 ", StringComparison.Ordinal) == true).ToArray();
            foreach (var width in new[] { 1280, 800 })
            {
                workspace.Size = new Size(width, 650);
                Pump();
                var buttons = RecentButtons();
                check(buttons.Length == 2 && buttons[0].Parent?.AccessibleName == "신호교차로" &&
                    buttons[1].Parent?.AccessibleName == "비신호교차로" &&
                    buttons[1].Parent!.Left > buttons[0].Parent!.Left &&
                    buttons.All(button => button.Visible && button.CanSelect && button.Width > 0 &&
                        button.Parent!.Controls.OfType<Label>().Single().Padding.Left > 0),
                    $"{width}px 시작 화면에서 최근 분석 파일을 도구별 두 열에 표시");
                CheckCentered(width, "최근 파일 표시");
                SaveVisibleForm(workspace, folder, $"workspace-recent-{width}");
            }
            var recentSignal = RecentButtons().First(button => button.Parent?.AccessibleName == "신호교차로");
            recentSignal.Focus();
            var activated = recentSignal.Focused;
            typeof(Button).GetMethod("ProcessDialogKey", Private)!.Invoke(recentSignal, [Keys.Enter]);
            Pump();
            check(activated && workspace.ActiveAnalysis is SignalWindow && messages.Count == 0,
                "최근 신호교차로 파일 Enter 열기, 검증 전 안내 없음");
            context.Start(unsignal);
            Pump();
            check(workspace.ActiveAnalysis is UnsignalizedWindow && messages.Count == 0,
                "비신호교차로 파일을 검증 전 안내 없이 열기");
        }
        finally
        {
            AppMessage.Automatic = automatic;
            RecentFiles.Clear();
            foreach (var path in before.Reverse()) RecentFiles.Add(path);
            File.Delete(signal);
            File.Delete(unsignal);
        }
    }

    private static void CheckWorkspace(string folder, Action<bool, string> check)
    {
        using var context = new AnalysisWindows();
        context.ShowUnsignalized();
        var workspace = (WorkspaceWindow)context.MainForm!;
        var fresh = workspace.ActiveAnalysis!;
        var fixture = Path.Combine(folder, "workspace-unsignalized.khca26");
        UnsignalizedFiles.Write(fixture, UnsignalizedInput.Empty());
        context.ShowUnsignalized(fixture);
        var opened = workspace.ActiveAnalysis!;
        check(opened != fresh && workspace.FindDocument(fixture) == opened, "파일 열기: 미수정 탭을 보존하고 새 문서에 표시");

        var automatic = AppMessage.Automatic;
        var notice = "";
        try
        {
            AppMessage.Automatic = (text, _) => { notice = text; return DialogResult.OK; };
            var processKey = typeof(WorkspaceWindow).GetMethod("ProcessCmdKey", Private)!;
            var workspaceMessage = Message.Create(workspace.Handle, 0, IntPtr.Zero, IntPtr.Zero);
            processKey.Invoke(workspace, [workspaceMessage, Keys.Control | Keys.PageUp]);
            check(workspace.ActiveAnalysis == fresh, "중복 파일 검사: 먼저 다른 문서로 이동");
            context.ShowUnsignalized(fixture);
            check(workspace.ActiveAnalysis == opened && notice.Length == 0 &&
                workspace.SnapshotBadgeCounts<UnsignalizedWindow>().Open == 2, "중복 파일 열기: 대화상자 없이 기존 탭 선택");

            var key = typeof(UnsignalizedWindow).GetMethod("HandleShortcut", Private)!;
            key.Invoke(opened, [Keys.Control | Keys.N]);
            var fromShortcut = workspace.ActiveAnalysis!;
            check(fromShortcut != opened && fromShortcut != fresh, "비신호교차로 Ctrl+N: 새 문서");
            var tabs = Descendants(fromShortcut).OfType<TabControl>().First(tab => tab.TabCount > 1);
            var selected = tabs.SelectedIndex;
            var message = Message.Create(tabs.Handle, 0, IntPtr.Zero, IntPtr.Zero);
            processKey.Invoke(workspace, [message, Keys.Control | Keys.Tab]);
            check(workspace.ActiveAnalysis == fromShortcut && tabs.SelectedIndex == (selected + 1) % tabs.TabCount,
                "Ctrl+Tab: 분석 창 내부 탭 이동");

            var selectedAfterTab = tabs.SelectedIndex;
            processKey.Invoke(workspace, [message, Keys.Control | Keys.PageUp]);
            check(workspace.ActiveAnalysis == opened && tabs.SelectedIndex == selectedAfterTab,
                "Ctrl+Page Up: 내부 탭에서 이전 문서 탭으로 이동");
            processKey.Invoke(workspace, [workspaceMessage, Keys.Control | Keys.PageDown]);
            check(workspace.ActiveAnalysis == fromShortcut, "Ctrl+Page Down: 다음 문서 탭으로 이동");
            processKey.Invoke(workspace, [workspaceMessage, Keys.Control | Keys.PageDown]);
            check(workspace.ActiveAnalysis == fresh, "Ctrl+Page Down: 마지막 문서에서 첫 문서로 이동");
            processKey.Invoke(workspace, [workspaceMessage, Keys.Control | Keys.Tab]);
            check(workspace.ActiveAnalysis == fresh, "Ctrl+Tab: 문서 탭 선택 유지");
            processKey.Invoke(workspace, [workspaceMessage, Keys.Control | Keys.PageUp]);
            check(workspace.ActiveAnalysis == fromShortcut, "Ctrl+Page Up: 첫 문서에서 마지막 문서로 이동");

            fromShortcut.Close();
            opened.Close();
            fresh.Close();
            check(workspace.ActiveAnalysis is null && Descendants(workspace).OfType<Label>()
                .Any(label => label.Visible && label.Text.Contains("새 분석 또는 파일 열기")), "마지막 탭을 닫은 뒤 빈 화면");

            workspace.WindowState = FormWindowState.Normal;
            workspace.Location = Screen.FromControl(workspace).Bounds.Location;
            workspace.Size = new Size(1024, 740);
            context.ShowSignal();
            var signal = (SignalWindow)workspace.ActiveAnalysis!;
            TabPage MainPage(string name) => (TabPage)typeof(SignalWindow).GetField(name, Private)!.GetValue(signal)!;
            var signalTabs = (TabControl)typeof(SignalWindow).GetField("tabs", Private)!.GetValue(signal)!;
            signalTabs.SelectedTab = MainPage("trafficPage");
            Pump();
            var analysisCommands = workspace.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "분석");
            analysisCommands.ShowDropDown();
            var signalAnalysisCommands = analysisCommands.DropDownItems.OfType<ToolStripMenuItem>().ToArray();
            check(new[] { "신호 최적화", "일괄 분석", Program.ConvertKhcsCommand }.All(text => signalAnalysisCommands.Any(item => item.Text == text)) &&
                signalAnalysisCommands.Any(item => item.Text == "분석 실행" && item.ShortcutKeyDisplayString == "F5"), "분석 메뉴 명령과 F5 표시");
            analysisCommands.HideDropDown();
            var vehicles = (DataGridView)typeof(SignalWindow).GetField("volumeMatrix", Private)!.GetValue(signal)!;
            check(Enumerable.Range(0, 3).All(row => !vehicles[3, row].ReadOnly),
                "차로가 없는 새 분석의 우회전 승용차·버스·화물차 입력 가능");
            vehicles[3, 0].Value = "27";
            vehicles[3, 1].Value = "2";
            vehicles[3, 2].Value = "4";
            var readInput = typeof(SignalWindow).GetMethod("ReadInput", Private)!;
            var draft = (SignalInput)readInput.Invoke(signal, null)!;
            var rightDraft = Path.Combine(folder, "workspace-right-volume-draft.khca26");
            try
            {
                SignalFiles.Write(rightDraft, draft);
                var reopened = SignalFiles.Read(rightDraft).Approaches.Single(approach => approach.Direction == SignalDirection.Southbound);
                check(reopened.Lanes.Count == 0 && reopened.Right == new SignalVolume(27, 4, 2),
                    "차로 지정 전 우회전 교통량 저장·재열기");
                signal.RunImmediately();
                check(notice.Contains("우회전 차로") && notice.Contains("SB"), "우회전 차로 없이 분석하면 접근로와 조치 안내");
            }
            finally { File.Delete(rightDraft); }
            for (var row = 0; row < 3; row++) vehicles[3, row].Value = "0";
            var phase = MainPage("phasePage");
            var timeGrid = (DataGridView)typeof(SignalWindow).GetField("phases", Private)!.GetValue(signal)!;
            foreach (var width in new[] { 1024, 800 })
            {
                workspace.Size = new Size(width, 740);
                signalTabs.SelectedTab = phase;
                Pump();
                var green = Descendants(phase).OfType<TextBox>().Single(box => box.AccessibleName == "1현시 녹색 (초)");
                var center = phase.PointToClient(green.PointToScreen(new Point(green.Width / 2, green.Height / 2)));
                var front = phase.GetChildAtPoint(center, GetChildAtPointSkip.Invisible);
                check(green.Visible && phase.ClientRectangle.Contains(center) && front?.Contains(green) == true &&
                    !timeGrid.Visible, $"{width}px 작업창 새 분석에서 현시 시간 입력칸이 가려지지 않음");
                var initialGreen = green.Text;
                var focused = green.Focus();
                typeof(Control).GetMethod("OnMouseClick", Private)!.Invoke(green, [new MouseEventArgs(MouseButtons.Left, 1, 2, 2, 0)]);
                green.SelectedText = "10";
                check(green.Text == "10" && Cell(timeGrid.Rows[0], 1) == "10", "현시 값 전체를 10으로 교체");
                green.Text = "34";
                check(focused && Cell(timeGrid.Rows[0], 1) == "34", "작업창에서 현시 카드에 키보드 포커스 및 녹색시간 입력");
                green.Text = initialGreen;
                var nextGreen = Descendants(phase).OfType<TextBox>().Single(box => box.AccessibleName == "2현시 녹색 (초)");
                var dialogKey = green.Parent!.GetType().GetMethod("ProcessDialogKey", Private)!;
                dialogKey.Invoke(green.Parent, [Keys.Tab]);
                var movedRight = nextGreen.Focused;
                dialogKey.Invoke(nextGreen.Parent, [Keys.Shift | Keys.Tab]);
                check(movedRight && green.Focused, "Tab과 Shift+Tab은 옆 현시의 같은 시간 항목으로 이동");
                SaveVisibleForm(workspace, folder, $"workspace-phase-input-{width}");
            }
            workspace.Size = new Size(1024, 740);
            signalTabs.SelectedTab = MainPage("lanePage");
            Pump();
            var directionTabs = (TabControl)typeof(SignalWindow).GetField("laneDirections", Private)!.GetValue(signal)!;
            var laneEdit = (TableLayoutPanel)typeof(SignalWindow).GetField("laneEditor", Private)!.GetValue(signal)!;
            check(directionTabs.SelectedTab?.Text == "SB" && VisibleDirectionEditor(directionTabs, laneEdit),
                "작업창에서 새 분석 SB 편집 화면 바로 표시");
            var laneCount = Descendants(laneEdit).OfType<LaneCountEditor>().Single();
            var initialCardHeight = laneCount.Parent!.Height;
            var drawing = (SignalPlanSketch)typeof(SignalWindow).GetField("sketch", Private)!.GetValue(signal)!;
            ((Delegate)typeof(SignalPlanSketch).GetField("LaneAddRequested", Private)!.GetValue(drawing)!).DynamicInvoke(SignalDirection.Southbound);
            Pump();
            var strip = Descendants(laneEdit).OfType<LaneRoadStrip>().Single();
            using (var pavement = new Bitmap(strip.Width, strip.Height))
            {
                strip.DrawToBitmap(pavement, strip.ClientRectangle);
                var road = (RectangleF)typeof(LaneRoadStrip).GetProperty("Road", Private)!.GetValue(strip)!;
                var color = pavement.GetPixel((int)(road.Left + road.Width / 2), (int)(road.Top + road.Height / 2));
                check(color.GetBrightness() < .6f, "신호 차로 중앙의 어두운 노면색");
            }
            var widthField = strip.Controls.OfType<TextBox>().Single(box => box.AccessibleName == "1차로 폭 (m)");
            var queueField = strip.Controls.OfType<TextBox>().Single(box => box.AccessibleName == "1차로 초기대기차량 (대)");
            widthField.Text = "3.5";
            var laneGrid = (DataGridView)typeof(SignalWindow).GetField("lanes", Private)!.GetValue(signal)!;
            queueField.Text = "4";
            check(queueField.Enabled && widthField.Top > queueField.Top && !laneGrid.Visible &&
                Convert.ToString(laneGrid[3, 0].Value) == "3.5" && Convert.ToString(laneGrid[4, 0].Value) == "4",
                "차로 그림 아래 초기대기·폭을 바로 편집하고 데이터 모델에 반영");
            check(laneCount.Parent is RoundedGroupBox { Text: "차로 구성" } card &&
                card.Height == initialCardHeight &&
                card.RectangleToScreen(card.DisplayRectangle).Contains(strip.RectangleToScreen(strip.ClientRectangle)),
                "차로 추가 전후 카드 높이 유지 · 도면과 입력 필드 표시");
            SaveVisibleForm(workspace, folder, "workspace-lane-input-card");
            var plusLane = Descendants(laneCount).OfType<Button>().Single(button => button.AccessibleName == "차로 수 늘리기");
            var minusLane = Descendants(laneCount).OfType<Button>().Single(button => button.AccessibleName == "차로 수 줄이기");
            check(LaneInputLegendAligned(laneCount) && widthField.Top - queueField.Top <= DesktopTheme.Px(strip, 30),
                "차로 수 조절기 상단 배치와 왼쪽 범례 · 초기대기와 폭 간격 축소");
            plusLane.PerformClick();
            Pump();
            var oneNewLane = laneGrid.Rows.Count == 2 && Descendants(laneCount).OfType<Label>()
                .Any(label => label.AccessibleName == "현재 차로 수" && label.Text == "2");
            var secondQueue = strip.Controls.OfType<TextBox>().Single(box => box.AccessibleName == "2차로 초기대기차량 (대)");
            var secondWidth = strip.Controls.OfType<TextBox>().Single(box => box.AccessibleName == "2차로 폭 (m)");
            bool HasLaneDivider()
            {
                using var bitmap = new Bitmap(strip.Width, strip.Height);
                strip.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                // Re-adding a lane creates a new editor for the second column.
                var adjacent = strip.Controls.OfType<TextBox>().Single(box => box.AccessibleName == "2차로 초기대기차량 (대)");
                var x = (queueField.Right + adjacent.Left) / 2;
                var ink = (DesktopTheme.CustomColors ? DesktopTheme.Divider : SystemColors.WindowText).ToArgb();
                return Enumerable.Range(x - 1, 3).Any(column =>
                    bitmap.GetPixel(column, queueField.Top + queueField.Height / 2).ToArgb() == ink &&
                    bitmap.GetPixel(column, widthField.Top + widthField.Height / 2).ToArgb() == ink);
            }
            check(HasLaneDivider(), "초기대기·폭 입력 사이에 차로 경계와 이어지는 세로선 표시");
            bool TabTo(Control from, Control to, bool forward = true) =>
                workspace.SelectNextControl(from, forward, tabStopOnly: true, nested: true, wrap: false) && to.Focused;
            check(queueField.Focus() && TabTo(queueField, secondQueue) && TabTo(secondQueue, widthField) &&
                TabTo(widthField, secondWidth) && TabTo(secondWidth, widthField, forward: false) &&
                TabTo(widthField, secondQueue, forward: false) && TabTo(secondQueue, queueField, forward: false),
                "차로 입력 Tab은 초기대기 행을 먼저, 폭 행을 다음으로 이동하고 Shift+Tab은 역순");
            minusLane.PerformClick();
            Pump();
            check(oneNewLane && laneGrid.Rows.Count == 1 && Convert.ToString(laneGrid[4, 0].Value) == "4" &&
                (plusLane.PointToScreen(Point.Empty).X < strip.PointToScreen(Point.Empty).X ||
                 plusLane.PointToScreen(Point.Empty).Y < strip.PointToScreen(Point.Empty).Y),
                "4지 왼쪽 스테퍼가 바깥 차로를 추가·삭제하고 기존 차로 입력을 보존");
            for (var i = 1; i < 8; i++) plusLane.PerformClick();
            workspace.Size = new Size(800, 700);
            Pump();
            check(laneGrid.Rows.Count == 8 && laneCount.Parent!.Height == initialCardHeight &&
                strip.Parent is Panel { AutoScroll: true } viewport && strip.Width > viewport.ClientSize.Width &&
                LaneInputLegendAligned(laneCount),
                "좁은 창의 8차로에서 카드 높이, 고정 범례와 도면 가로 스크롤 유지");
            check(HasLaneDivider(), "좁은 창의 8차로에서도 초기대기·폭 입력 세로선 표시");
            SaveVisibleForm(workspace, folder, "workspace-lane-input-card-narrow");
            var lastWidth = strip.Controls.OfType<TextBox>().Single(box => box.AccessibleName == "8차로 폭 (m)");
            var fixedColumn = plusLane.PointToScreen(Point.Empty).X;
            var receivesFocus = lastWidth.Focus();
            Pump();
            check(receivesFocus && lastWidth.Focused && strip.Parent is Panel scrolled &&
                scrolled.HorizontalScroll.Value > 0 && plusLane.PointToScreen(Point.Empty).X == fixedColumn &&
                LaneInputLegendAligned(laneCount), "8차로 폭 입력에 포커스하면 도면과 입력칸만 가로 이동");
            for (var i = 7; i > 0; i--) minusLane.PerformClick();
            workspace.Size = new Size(1024, 740);
            var laneFields = Descendants(laneEdit).OfType<ReferenceField>().ToArray();
            Control LaneField(string label) => laneFields.Single(field => field.FullLabel == label).EditorControl;
            var opposing = (ComboBox)LaneField("대향진출로 차로 수 (차로)");
            var auxiliaryLength = (TextBox)LaneField("우회전 부가차로 길이 (m)");
            var channelized = (ToggleSwitch)LaneField("우회전 도류화");
            var islandLength = LaneField("교통섬 대기공간 길이 (m)");
            var crosswalk = (ToggleSwitch)LaneField("횡단보도 유무");
            var crosswalkLength = (TextBox)LaneField("횡단보도 길이 (m)");
            SignalApproach Southbound() => ((SignalInput)typeof(SignalWindow).GetMethod("ReadInput", Private)!.Invoke(signal, null)!)
                .Approaches.Single(a => a.Direction == SignalDirection.Southbound);
            laneGrid[2, 0].Value = "직";
            Pump();
            check(opposing.Enabled && opposing.SelectedIndex == 0 && opposing.Text == "자동 (1)" &&
                Southbound() is { OpposingLanes: 1, AutomaticOpposingLanes: true }, "새 분석 대향진출로 차로 수 자동 추정");
            plusLane.PerformClick();
            laneGrid[2, 1].Value = "직";
            Pump();
            check(opposing.Text == "자동 (2)" && Southbound().OpposingLanes == 2, "직진 차로를 추가하면 대향진출로 차로 수 갱신");
            opposing.SelectedItem = "4";
            Pump();
            check(drawing.OppositeExitLaneCount(SignalDirection.Southbound) == 4 && Equals(opposing.Items[0], "자동 (2)") &&
                Southbound() is { OpposingLanes: 4, AutomaticOpposingLanes: false }, "직접 입력은 도면·계산에 적용하고 자동 선택지에는 도면 산정값 표시");
            opposing.SelectedIndex = 0;
            Pump();
            check(drawing.OppositeExitLaneCount(SignalDirection.Southbound) == 2 &&
                Southbound() is { OpposingLanes: 2, AutomaticOpposingLanes: true }, "자동 차로 수를 선택하면 도면 산정값으로 복귀");
            var exitDraft = Path.Combine(folder, "workspace-exit-lanes.khca26");
            var modifiedSignal = (SignalInput)typeof(SignalWindow).GetMethod("ReadInput", Private)!.Invoke(signal, null)!;
            SignalFiles.Write(exitDraft, modifiedSignal);
            check(SignalFiles.Read(exitDraft).Approaches.Single() is { OpposingLanes: 2, AutomaticOpposingLanes: true },
                "자체 파일에 자동 적용 여부와 산정된 대향진출 차로 수를 함께 저장");
            laneGrid[2, 1].Value = "우";
            Pump();
            auxiliaryLength.Text = "27";
            channelized.Checked = true;
            Pump();
            check(auxiliaryLength.Enabled &&
                laneFields.All(field => field.FullLabel != "감속차로 길이 (m)") &&
                drawing.Deceleration?.Invoke(SignalDirection.Southbound) == 27 &&
                Southbound().Drawing is { Channelized: true, DecelerationMetres: 27 },
                "우회전 전용차로에서도 통합 길이 입력과 도류화 스위치가 도면 및 저장 자료에 반영");
            laneGrid[2, 1].Value = "직·우";
            Pump();
            auxiliaryLength.Text = "35";
            Pump();
            signalTabs.SelectedTab = MainPage("trafficPage");
            var trafficDirections = (TabControl)typeof(SignalWindow).GetField("trafficDirections", Private)!.GetValue(signal)!;
            trafficDirections.SelectedTab = trafficDirections.TabPages.Cast<TabPage>().Single(page => Equals(page.Tag, SignalDirection.Southbound));
            Pump();
            var surveyPage = MainPage("trafficPage");
            TextBox SurveyEditor(string name) => Descendants(surveyPage).OfType<TextBox>().Single(box => box.AccessibleName == name);
            var auxiliaryQueue = SurveyEditor("우회전 부가차로 초기대기 (대)");
            var throughQueue = SurveyEditor("2차로 직진 초기대기차량 (대)");
            check(auxiliaryQueue.Visible && throughQueue.Visible &&
                drawing.Deceleration?.Invoke(SignalDirection.Southbound) == 35 &&
                Southbound().RightTiming?.Geometry?.AuxiliaryMetres == 35, "공용차로와 부가차로 길이가 있어도 초기대기 입력 표시");
            Pump();
            throughQueue.Text = "0";
            auxiliaryQueue.Text = "2";
            check(auxiliaryQueue.Visible && auxiliaryQueue.Enabled && throughQueue.Visible &&
                Southbound().Lanes[1].ThroughQueue == 0 &&
                Southbound().RightTiming?.Geometry?.AuxiliaryInitialQueue == 2, "추가 조사값에서 조사값 0과 부가차로 초기대기를 분석에 반영");
            Pump();
            check(auxiliaryQueue.Visible && throughQueue.Visible && Southbound().Lanes[1].ThroughQueue == 0 &&
                Southbound().RightTiming?.Geometry?.AuxiliaryInitialQueue == 2, "화면 갱신 뒤 관측값 유지");
            signalTabs.SelectedTab = MainPage("lanePage");
            Pump();
            var channelizedField = ReferenceField.Of(channelized);
            var lengthField = ReferenceField.Of(auxiliaryLength);
            var islandField = ReferenceField.Of(islandLength);
            var auxiliaryWidthField = ReferenceField.Of(LaneField("우회전 부가차로 폭 (m)"));
            var roadNameField = ReferenceField.Of(LaneField("접근로 도로명"));
            var gradeField = ReferenceField.Of(LaneField("접근 경사 (%)"));
            var radiusField = ReferenceField.Of(LaneField("대향진출로 곡선반경 (m)"));
            var geometryCard = Descendants(laneEdit).OfType<GroupBox>().Single(card => card.Text == "접근로 기하구조");
            var shotFolder = Path.Combine(folder, "geometry-card");
            Directory.CreateDirectory(shotFolder);
            workspace.Location = Screen.FromControl(workspace).WorkingArea.Location;
            foreach (var (width, captureHeight) in new[] { (1024, 720), (1280, 800) })
            {
                workspace.Size = new Size(width, captureHeight);
                foreach (var (name, channel, metres) in new[]
                    { ("off", false, "0"), ("channelized", true, "0"), ("auxiliary-85m", false, "85"), ("both", true, "85") })
                {
                    channelized.Checked = channel;
                    auxiliaryLength.Text = metres;
                    Pump();
                    laneEdit.ScrollControlIntoView(geometryCard);
                    Pump();
                    var grid = channelizedField.Parent as TableLayoutPanel;
                    var columnStarts = grid is null ? Array.Empty<int>() : GeometryGridColumnStarts(grid);
                    var channelHeight = channelizedField.Height;
                    var roadNameHeight = roadNameField.Height;
                    var lengthHeight = auxiliaryLength.Parent!.Height;
                    var radiusHeight = radiusField.EditorControl.Parent!.Height;
                    var capture = $"{width}×{captureHeight} {name}";
                    var measurements = $"열 시작 화면 X=[{string.Join(", ", columnStarts)}] · " +
                        $"{GeometryFieldMeasurement("도류화", channelizedField)} · {GeometryFieldMeasurement("부가차로 길이", lengthField)} · " +
                        $"{GeometryFieldMeasurement("도로명", roadNameField)} · {GeometryFieldMeasurement("경사", gradeField)} · " +
                        $"높이 도류화/도로명={channelHeight}/{roadNameHeight}, 부가차로 길이/곡선반경 편집칸 부모={lengthHeight}/{radiusHeight}";
                    if (grid is { ColumnCount: 3 })
                    {
                        check(GeometryGridFieldAligned(grid, channelizedField, columnStarts),
                            $"{capture} ① 도류화 X를 격자 열 시작점에 정렬 · {measurements}");
                        check(GeometryGridFieldAligned(grid, lengthField, columnStarts),
                            $"{capture} ② 부가차로 길이 X를 격자 열 시작점에 정렬 · {measurements}");
                        var channelCell = grid.GetCellPosition(channelizedField);
                        var lengthCell = grid.GetCellPosition(lengthField);
                        check(channelCell.Row != lengthCell.Row ||
                            (channelCell.Column < lengthCell.Column && Math.Abs(channelizedField.Top - lengthField.Top) <= 2),
                            $"{capture} 도류화와 부가차로 길이의 같은 행 정렬 · {measurements}");
                    }
                    else
                    {
                        var paired = Math.Abs(roadNameField.PointToScreen(Point.Empty).Y - gradeField.PointToScreen(Point.Empty).Y) <= 2;
                        check(channelizedField.PointToScreen(Point.Empty).X == roadNameField.PointToScreen(Point.Empty).X,
                            $"{capture} ① 도류화 X를 도로명 열에 정렬 · {measurements}");
                        check(!paired || lengthField.PointToScreen(Point.Empty).X == gradeField.PointToScreen(Point.Empty).X,
                            $"{capture} ② 같은 행의 부가차로 길이 X를 경사 열에 정렬 · {measurements}");
                        check(GeometryFieldsAligned(channelized, auxiliaryLength, paired),
                            $"{capture} 도류화와 부가차로 길이의 2열 정렬 · {measurements}");
                    }
                    check(channelHeight == roadNameHeight, $"{capture} ③ 도류화와 도로명 높이 일치 · {measurements}");
                    check(lengthHeight == radiusHeight, $"{capture} ④ 부가차로 길이와 곡선반경 편집칸 부모 높이 일치 · {measurements}");
                    var hasAuxiliary = metres != "0";
                    check(islandField.Visible == channel && auxiliaryWidthField.Visible == hasAuxiliary,
                        $"{width}×{captureHeight} {name}: 도류화·부가차로 조건부 입력 표시");
                    check(islandField.Parent == auxiliaryWidthField.Parent && islandField.Parent is TableLayoutPanel { ColumnCount: 2 or 3 },
                        $"{width}×{captureHeight} {name}: 조건부 입력을 같은 기하구조 격자에 배치");
                    if (!Screen.FromControl(workspace).Bounds.Contains(workspace.Bounds) || workspace.Size != new Size(width, captureHeight))
                        throw new InvalidOperationException($"직접 캡처에 필요한 Windows 화면 크기: {width}×{captureHeight}");
                    SaveVisibleForm(workspace, shotFolder, $"{width}x{captureHeight}-{name}");
                }
            }
            auxiliaryLength.Text = "35";
            Pump();
            check(channelized.Focus() &&
                workspace.SelectNextControl(channelized, forward: true, tabStopOnly: true, nested: true, wrap: false) &&
                auxiliaryLength.Focused, "도류화 토글에서 Tab으로 부가차로 길이로 이동");
            workspace.Size = new Size(1024, 740);
            Pump();
            check(!crosswalk.Checked && !crosswalkLength.Enabled, "횡단보도 없음이면 길이 입력을 비활성화");
            crosswalk.Checked = true;
            crosswalkLength.Text = "24";
            Pump();
            check(crosswalkLength.Enabled && Southbound().CrosswalkMetres == 24 &&
                drawing.Crosswalk?.Invoke(SignalDirection.Southbound) == 24, "횡단보도 스위치와 길이가 도면에 반영");
            var pedestrianSignal = (ToggleSwitch)LaneField("횡단보도 보행신호");
            pedestrianSignal.Checked = false;
            Pump();
            check(crosswalk.Checked && crosswalkLength.Enabled &&
                Southbound() is { CrosswalkMetres: 24, CrosswalkSignalized: false, RightTiming.NoPedestrianConflict: true } &&
                drawing.HasCrosswalk?.Invoke(SignalDirection.Southbound) == true,
                "무신호 횡단보도는 24m 도면을 보존하고 보행녹색 차단을 적용하지 않음");
            crosswalk.Checked = false;
            Pump();
            check(!crosswalkLength.Enabled && Southbound() is
                { CrosswalkMetres: 0, RightTiming: { NoPedestrianConflict: true, PedestrianGreenDuration: 0 } } &&
                drawing.Crosswalk?.Invoke(SignalDirection.Southbound) == 0,
                "횡단보도를 끄면 도면 표시를 지우고 보행녹색이 필요 없는 적색 우회전으로 전환");
            var crossingFile = Path.Combine(folder, "workspace-crosswalk-deleted.khca26");
            SignalFiles.Write(crossingFile, (SignalInput)typeof(SignalWindow).GetMethod("ReadInput", Private)!.Invoke(signal, null)!);
            check(SignalFiles.Read(crossingFile).Approaches.Single().RightTiming?.NoPedestrianConflict == true,
                "삭제한 횡단보도의 우회전 운영을 자체 파일에 보존");
            crosswalk.Checked = true;
            crosswalkLength.Text = "24";
            Pump();
            check(Southbound() is { CrosswalkMetres: 24 } restoredCrossing &&
                restoredCrossing.RightTiming?.NoPedestrianConflict != true, "횡단보도를 다시 켜면 일반 적색 우회전으로 복귀");
            var savedCrosswalkAnswer = SignalWindow.CrosswalkAnswer;
            SignalWindow.CrosswalkAnswer = _ => "";
            try
            {
                ((Delegate)typeof(SignalPlanSketch).GetField("CrosswalkEditRequested", Private)!.GetValue(drawing)!)
                    .DynamicInvoke(SignalDirection.Southbound);
            }
            finally { SignalWindow.CrosswalkAnswer = savedCrosswalkAnswer; }
            Pump();
            check(!crosswalk.Checked && Southbound() is { CrosswalkMetres: 0, RightTiming.NoPedestrianConflict: true },
                "도면 대화상자에서 횡단보도를 지워도 보행녹색 없는 적색 우회전으로 전환");
            signalTabs.SelectedTab = phase;
            typeof(SignalWindow).GetMethod("SelectPhase", Private)!.Invoke(signal, [0]);
            Pump();
            var movementTable = (TableLayoutPanel)typeof(SignalWindow).GetField("movementTable", Private)!.GetValue(signal)!;
            Control RightTile() => movementTable.Controls.Cast<Control>().Single(tile => tile.AccessibleName == "SB 우회전");
            var rightTile = RightTile();
            var rightCell = movementTable.GetCellPosition(rightTile);
            check(rightTile.Enabled && rightCell is { Column: 4, Row: 1 } &&
                ((Label)movementTable.GetControlFromPosition(4, 0)!).Text == "EB", "SB 우회전은 SB 진입 행의 서쪽 EB 갈래에서 선택");
            typeof(Control).GetMethod("OnClick", Private)!.Invoke(rightTile, [EventArgs.Empty]);
            Pump();
            var pickedRight = (SignalInput)readInput.Invoke(signal, null)!;
            var phasePlan = (SignalPlanSketch)typeof(SignalWindow).GetField("phaseSketch", Private)!.GetValue(signal)!;
            var previewFile = Path.Combine(folder, "workspace-conditional-right.khca26");
            SignalFiles.Write(previewFile, pickedRight);
            check(RightTile().AccessibleDescription?.Contains("표시 선택", StringComparison.Ordinal) == true &&
                phasePlan.ConditionalRightPreview?.Invoke(SignalDirection.Southbound) == true &&
                !pickedRight.Stages[0].For(SignalDirection.Southbound).HasFlag(SignalTurn.Right) &&
                SignalFiles.Read(previewFile).Stages[0].HighlightedConditionalRights?.SequenceEqual([SignalDirection.Southbound]) == true,
                "조건부 우회전 선택은 도면과 자체 파일에 반영하고 전용신호 녹색으로 저장하지 않음");
            timeGrid.CurrentCell = null;
            Pump();
            check(phasePlan.ConditionalRightPreview?.Invoke(SignalDirection.Southbound) == true,
                "숨겨진 현시 표에 선택 셀이 없어도 1현시의 조건부 우회전 유도선 표시");
            typeof(Control).GetMethod("OnClick", Private)!.Invoke(RightTile(), [EventArgs.Empty]);
            Pump();
            check(phasePlan.ConditionalRightPreview?.Invoke(SignalDirection.Southbound) != true, "조건부 우회전을 다시 누르면 도면 선택 해제");
            SaveVisibleForm(workspace, folder, "workspace-phase-origin-destination");
            signalTabs.SelectedTab = MainPage("trafficPage");
            Pump();
            var crosswalkColumn = (int)typeof(SignalWindow).GetField("CrosswalkColumn", BindingFlags.Static | BindingFlags.NonPublic)!
                .GetRawConstantValue()!;
            var rightTraffic = (DataGridView)typeof(SignalWindow).GetField("rightTraffic", Private)!.GetValue(signal)!;
            var southCrosswalk = rightTraffic[crosswalkColumn, (int)SignalDirection.Southbound];
            typeof(SignalWindow).GetMethod("SetCrosswalk", Private)!.Invoke(signal, [southCrosswalk, true, ""]);
            // A new document has zero green times. Enter a valid cycle so the target pedestrian card exists.
            foreach (DataGridViewRow row in timeGrid.Rows) row.Cells[1].Value = "30";
            typeof(SignalWindow).GetMethod("FocusRightPedestrianInput", Private)!.Invoke(signal, [SignalDirection.Southbound]);
            Pump();
            check(signalTabs.SelectedTab == phase && Descendants(phase).OfType<Button>().Any(button => button.Focused &&
                button.AccessibleName?.Contains("횡단보도", StringComparison.Ordinal) == true),
                "횡단보도 길이 없이 보행녹색이 필요할 때 해당 현시 카드의 보행 칸으로 이동");
            signalTabs.SelectedTab = MainPage("inputPage");
            Pump();
            var surveyFile = Path.Combine(folder, "조사시간 호환.khca26");
            var surveyed = SignalExamples.ManualIntersection() with
            {
                Name = Path.GetFileNameWithoutExtension(surveyFile), Hour = 8, HourMinute = 5,
                SurveyWindow = new SignalSurveyWindow("09:15", "09:45"),
            };
            SignalFiles.Write(surveyFile, surveyed);
            typeof(SignalWindow).GetMethod("ApplyInput", Private)!.Invoke(signal,
                [SignalFiles.ReadForAnalysis(surveyFile), surveyFile, MainPage("inputPage")]);
            Pump();
            var basic = Descendants(MainPage("inputPage")).OfType<ReferenceField>().ToArray();
            var speed = basic.First(field => field.FullLabel == "보행속도");
            var basicTime = (ComboBox)basic.First(field => field.FullLabel == "분석시간대").EditorControl;
            var savedSurvey = typeof(SignalWindow).GetMethod("Save", Private)!.Invoke(signal, [false]) is true;
            var reopenedSurvey = SignalFiles.ReadForAnalysis(surveyFile);
            check(savedSurvey && basicTime.Text == "09:15~09:45" && basicTime.Items.Contains("09:15~10:15") &&
                !Descendants(MainPage("inputPage")).Any(control => control.Text == "별도 기록") &&
                !basic.Any(field => field.FullLabel is "조사시간 시작" or "조사시간 종료") &&
                reopenedSurvey.SurveyWindow == surveyed.SurveyWindow && reopenedSurvey.Hour == surveyed.Hour &&
                reopenedSurvey.HourMinute == surveyed.HourMinute, "별도 기록 제거 및 조사시간 파일 왕복");
            check(!Descendants(MainPage("inputPage")).OfType<ToggleSwitch>().Any(toggle => Equals(toggle.Tag, "보행녹색 시작·지속시간 (우회전·유턴)")),
                "기본 정보에서 특수입력 카드 제거");
            var hourField = basic.First(field => field.FullLabel == "분석시간대");
            var hours = (ComboBox)hourField.EditorControl;
            hours.Focus();
            Pump();
            check(ComboPreservesFrame(hours) && ComboPreservesFrame((ComboBox)speed.EditorControl),
                "분석시간대 포커스 상태와 보행속도 기본 상태의 드롭다운 테두리 보존");
            SaveVisibleForm(workspace, folder, "workspace-basic-input-alignment");
            var hourFrame = hours.Parent!;
            var frameBounds = hourFrame.Bounds;
            var minimumSize = hourFrame.MinimumSize;
            hourField.SuspendLayout();
            try
            {
                hourFrame.MinimumSize = Size.Empty;
                hourFrame.Height = DesktopTheme.Px(hours, 23);
                hourFrame.PerformLayout();
                Pump();
                // Ordinary layout now fits the combo to the short frame. Force an
                // oversized native selection area to exercise the clipping fallback.
                hourFrame.SuspendLayout();
                try
                {
                    const uint setComboItemHeight = 0x0153;
                    SendMessage(hours.Handle, setComboItemHeight, new IntPtr(-1),
                        new IntPtr(DesktopTheme.Px(hours, DesktopTheme.ControlHeight)));
                    hours.Top = (hourFrame.ClientSize.Height - hours.Height) / 2;
                    check(hours.Height > hours.Parent!.ClientSize.Height - DesktopTheme.Px(hours, 6) && ComboPreservesFrame(hours),
                        $"드롭다운 창이 테두리의 안쪽 높이보다 클 때도 테두리 보존 · 콤보 {hours.Bounds}, 프레임 {hours.Parent.ClientSize}, 안쪽 보존 {ComboPreservesFrame(hours)}");
                }
                finally { hourFrame.ResumeLayout(performLayout: false); }
            }
            finally
            {
                hourFrame.MinimumSize = minimumSize;
                hourFrame.Bounds = frameBounds;
                hourField.ResumeLayout(performLayout: true);
            }
            Pump();
            hours.DroppedDown = true;
            Pump();
            check(hours.DroppedDown && hours.DropDownHeight >= 2 * hours.ItemHeight &&
                hours.DropDownHeight < hours.Items.Count * hours.ItemHeight,
                "분석시간대 드롭다운은 여러 행을 표시하고 나머지 항목은 스크롤");
            hours.DroppedDown = false;
            typeof(SignalWindow).GetMethod("LoadInput", Private, [typeof(SignalInput), typeof(string)])!
                .Invoke(signal, [SignalExamples.ManualIntersection(), null]);
            var run = workspace.SnapshotCommand("분석 실행");
            if (run is not null) AnalysisRunButton.RunImmediately(run);
            Pump();
            workspace.Size = new Size(800, 600);
            Pump();
            var figures = Descendants(signal).OfType<KeyFigures>().SingleOrDefault();
            var results = (TabPage)typeof(SignalWindow).GetField("resultPage", Private)!.GetValue(signal)!;
            check(run?.Placement == ToolStripItemPlacement.Main && figures is { Visible: true } &&
                figures.RectangleToScreen(figures.ClientRectangle).Right <= results.RectangleToScreen(results.ClientRectangle).Right &&
                results.RectangleToScreen(results.ClientRectangle).Right <= workspace.RectangleToScreen(workspace.ClientRectangle).Right,
                "좁은 창: 분석 실행 버튼과 신호교차로 핵심 결과가 화면 안에 표시");
            var phaseResults = Descendants(results).OfType<GroupBox>().Single(group => group.Text == "신호 현시와 주기");
            var phaseGrid = phaseResults.Controls.OfType<DataGridView>().Single();
            var cycleColumn = phaseGrid.Columns.Cast<DataGridViewColumn>().Single(column => column.HeaderText == "주기 (초)");
            var cycleText = Convert.ToString(phaseGrid[cycleColumn.Index, 0].Value);
            var exampleCycle = SignalExamples.ManualIntersection().Cycle;
            check(exampleCycle == Math.Truncate(exampleCycle) &&
                cycleText == exampleCycle.ToString("N0", System.Globalization.CultureInfo.CurrentCulture),
                "정수인 신호 주기는 현시 결과 표에서 불필요한 소수 없이 표시");
            signalTabs.SelectedTab = phase;
            Pump();
            if (run is not null) AnalysisRunButton.RunImmediately(run);
            Pump();
            check(signalTabs.SelectedTab == results && figures is { Visible: true, IsDisposed: false } &&
                ReferenceEquals(figures, Descendants(results).OfType<KeyFigures>().SingleOrDefault()),
                "같은 입력으로 재분석하면 기존 결과표를 사용해 결과 탭을 다시 엽니다");

            var handbookMenu = (ToolStripDropDownItem)workspace.SnapshotCommand("편람 예제")!;
            check(handbookMenu.DropDownItems.Count == 4, "신호교차로 편람 예제 메뉴 4종");
            (string Example, string[] UTurnVisible)[] expectedHandbookUTurn =
            [
                ("예제 1", []), ("예제 2", []), ("예제 3 기존안", []), ("예제 3 개선안", []),
            ];
            check(handbookMenu.DropDownItems.Count == expectedHandbookUTurn.Length, "편람 유턴 열 기대값과 예제 수 일치");
            for (var index = 0; index < expectedHandbookUTurn.Length; index++)
            {
                notice = "";
                var expectations = expectedHandbookUTurn[index];
                var entry = ((ToolStripDropDownItem)workspace.SnapshotCommand("편람 예제")!).DropDownItems[index];
                var priorTab = signal;
                entry.PerformClick();
                Pump();
                signal = (SignalWindow)workspace.ActiveAnalysis!;
                if (index > 0) check(signal != priorTab && !priorTab.IsDisposed, $"{entry.Text} · 이전 예제 탭 보존");
                T CurrentField<T>(string key) => (T)typeof(SignalWindow).GetField(key, Private)!.GetValue(signal)!;
                signalTabs = CurrentField<TabControl>("tabs");
                results = MainPage("resultPage");
                phase = MainPage("phasePage");
                timeGrid = CurrentField<DataGridView>("phases");
                vehicles = CurrentField<DataGridView>("volumeMatrix");
                run = workspace.SnapshotCommand("분석 실행");
                check(signalTabs.SelectedTab != results, $"{entry.Text} · 불러온 입력 확인");
                if (run is not null) AnalysisRunButton.RunImmediately(run);
                Pump();
                if (index < 2)
                {
                    var phaseResult = Descendants(results).OfType<GroupBox>().Single(group => group.Text == "신호 현시와 주기")
                        .Controls.OfType<DataGridView>().Single();
                    check(signalTabs.SelectedTab == results && phaseResult.Rows[0].Height >= SignalWindow.MinimumPhaseResultHeight(phaseResult),
                        $"{entry.Text} · 결과 탭 첫 표시의 현시 그림과 시간 세 줄 높이 확보");
                }
                var loadedName = (TextBox)typeof(SignalWindow).GetField("name", Private)!.GetValue(signal)!;
                check(loadedName.Text == entry.Text && Descendants(results).OfType<KeyFigures>().Any() && notice.Length == 0,
                    $"{entry.Text} · 메뉴에서 열고 분석");
                signalTabs.SelectedTab = MainPage("lanePage");
                Pump();
                var approachTabs = (TabControl)typeof(SignalWindow).GetField("laneDirections", Private)!.GetValue(signal)!;
                laneEdit = CurrentField<TableLayoutPanel>("laneEditor");
                strip = Descendants(laneEdit).OfType<LaneRoadStrip>().Single();
                laneFields = Descendants(laneEdit).OfType<ReferenceField>().ToArray();
                auxiliaryLength = (TextBox)LaneField("우회전 부가차로 길이 (m)");
                var extrasHidden = true;
                bool FieldVisible(string label) => laneFields.Single(field => field.FullLabel == label).Visible;
                foreach (TabPage approach in approachTabs.TabPages)
                {
                    approachTabs.SelectedTab = approach;
                    Pump();
                    extrasHidden &= !islandLength.Visible &&
                        FieldVisible("유턴 허용구간 길이 (m)") == expectations.UTurnVisible.Contains(approach.Text) &&
                        FieldVisible("유턴 부가차로 길이 (m)") == expectations.UTurnVisible.Contains(approach.Text) &&
                        FieldVisible("우회전 부가차로 폭 (m)") == (auxiliaryLength.Text == "35");
                }
                check(extrasHidden, $"{entry.Text} · 전체 접근로에서 적용 조건 없는 입력칸 숨김");
                signalTabs.SelectedTab = phase;
                Pump();
                check(!timeGrid.Visible && Descendants(phase).OfType<TextBox>()
                    .Any(box => box.Visible && box.AccessibleName == "1현시 녹색 (초)" && box.Text == "17"),
                    $"{entry.Text} · 현시 카드를 유지하고 이전 현시 표는 숨김");
                signalTabs.SelectedTab = MainPage("trafficPage");
                Pump();
                var trafficTabs = (TabControl)typeof(SignalWindow).GetField("trafficDirections", Private)!.GetValue(signal)!;
                var trafficEditor = (TableLayoutPanel)typeof(SignalWindow).GetField("trafficEditor", Private)!.GetValue(signal)!;
                string[] expectedApproaches = ["SB", "WB", "NB", "EB"];
                check(trafficTabs.TabPages.Cast<TabPage>().Select(approach => approach.Text).ToHashSet().SetEquals(expectedApproaches),
                    $"{expectations.Example} · 기대 접근로 SB·WB·NB·EB");
                foreach (TabPage approach in trafficTabs.TabPages)
                {
                    trafficTabs.SelectedTab = approach;
                    Pump();
                    var expected = expectations.UTurnVisible.Contains(approach.Text);
                    check(vehicles.Columns[0].Visible == expected,
                        $"{expectations.Example} · {approach.Text} 유턴 열 {(expected ? "표시" : "숨김")}");
                    check(!Descendants(trafficEditor).OfType<ReferenceField>()
                        .Any(field => field.Visible && ((!expected && field.FullLabel.StartsWith("유턴", StringComparison.Ordinal)) ||
                            field.FullLabel == "우회전 전용신호 녹색 (초)")),
                        $"{expectations.Example} · {approach.Text} 적용 조건 없는 운영 항목 숨김");
                }
            }

            var exampleFile = Path.Combine(folder, "workspace-example3-improved.khca26");
            var example = SignalExamples.ManualExample3(true);
            SignalFiles.Write(exampleFile, example with
            {
                Approaches = example.Approaches.Select(approach => approach.Direction == SignalDirection.Southbound
                    ? approach with { Lanes = [approach.Lanes[0] with { Queue = 4 }, .. approach.Lanes.Skip(1)] }
                    : approach).ToArray(),
            });
            context.ShowSignal(exampleFile);
            workspace.Size = new Size(1024, 740);
            Pump();
            var existing = (SignalWindow)workspace.ActiveAnalysis!;
            T Existing<T>(string name) => (T)typeof(SignalWindow).GetField(name, Private)!.GetValue(existing)!;
            var existingPages = Existing<TabControl>("tabs");
            existingPages.SelectedTab = Existing<TabPage>("lanePage");
            Pump();
            var existingDirections = Existing<TabControl>("laneDirections");
            var existingEditor = Existing<TableLayoutPanel>("laneEditor");
            var originalHost = AutoHideScroll.LayoutHost(existingEditor).Parent;
            var stripForFile = Existing<LaneRoadStrip>("laneStrip");
            var initial = existingDirections.SelectedTab?.Text == "SB" && VisibleDirectionEditor(existingDirections, existingEditor) &&
                stripForFile.Visible && stripForFile.Controls.OfType<TextBox>().Any(box => box.Visible && box.Enabled &&
                    box.AccessibleName == "1차로 초기대기차량 (대)" && box.Text == "4");
            var editorKey = originalHost!.GetType().GetMethod("ProcessCmdKey", Private)!;
            var navigation = Message.Create(existingEditor.Handle, 0, IntPtr.Zero, IntPtr.Zero);
            editorKey.Invoke(originalHost, [navigation, Keys.Control | Keys.Tab]);
            Pump();
            var advanced = existingDirections.SelectedTab?.Text == "WB";
            editorKey.Invoke(originalHost, [navigation, Keys.Control | Keys.Shift | Keys.Tab]);
            workspace.Size = new Size(1280, 850);
            Pump();
            var reopenedAfterResize = existingDirections.SelectedTab?.Text == "SB" && VisibleDirectionEditor(existingDirections, existingEditor) &&
                AutoHideScroll.LayoutHost(existingEditor).Parent == originalHost;
            check(initial && advanced && reopenedAfterResize, $"기존 편람 예제 3 개선안 SB 차로 편집 · 열기 직후 {initial} · Ctrl+Tab으로 WB {advanced} · SB 복귀와 크기 변경 후 {reopenedAfterResize}");
            Save(workspace, folder, "workspace-example3-existing-sb");
            existingDirections.SelectedTab = existingDirections.TabPages.Cast<TabPage>().Single(page => page.Text == "NB");
            Pump();
            var geometryInputs = Descendants(existingEditor).OfType<ReferenceField>().ToArray();
            var bay = geometryInputs.Single(field => field.FullLabel == "우회전 부가차로 길이 (m)");
            var island = geometryInputs.Single(field => field.FullLabel == "교통섬 대기공간 길이 (m)");
            check(bay.EditorControl.Enabled && bay.EditorControl.Text == "35" && !island.Visible,
                "기존 부가차로 35m를 유지하고 도류화하지 않은 교통섬 대기공간은 숨김");
            foreach (var width in new[] { 1280, 800 })
            {
                workspace.Size = new Size(width, 740);
                Pump();
                SaveVisibleForm(workspace, folder, $"workspace-example3-improved-nb-{width}");
            }
            using (var preview = new Form { ClientSize = new Size(340, 230), Font = workspace.Font })
            {
                var sample = new ResultSidebar.Entry("sample", "신호교차로", "C",
                    [("교통량 (대/시)", "3,760"), ("평균접근지체 (초/대)", "32.6")], true);
                var sidebar = new ResultSidebar { Source = () => [sample], Dock = DockStyle.Fill };
                preview.Controls.Add(sidebar);
                preview.Show(workspace);
                Pump();
                sidebar.RefreshList();
                var resultCard = Descendants(sidebar).Single(control =>
                    control.AccessibleName?.Contains("서비스수준 C,", StringComparison.Ordinal) == true);
                Save(resultCard, folder, "workspace-result-grade-c");
                check(resultCard.Visible, "결과 카드에 서비스수준 C 표시");

                AnalysisPresentation.Set(preview, "C", "2026 도로용량편람", sample.Metrics);
                var state = AnalysisPresentation.Get(preview)!;
                var export = Descendants(sidebar).OfType<RoundedButton>().Single(button => button.Text == "모두 내보내기");
                sidebar.Update(state, resultsTab: false, canExport: true);
                var hiddenOnInput = !export.Visible;
                sidebar.Update(state, resultsTab: true, canExport: false);
                check(hiddenOnInput && !export.Visible, "분석지 내보내기는 내보낼 수 있는 결과 탭에서만 표시");
                sidebar.Update(state, resultsTab: true, canExport: true);
                var title = Descendants(sidebar).OfType<Label>().Single(label => label.Text == "결과 및 내보내기");
                foreach (var width in new[] { 340, 280 })
                {
                    preview.ClientSize = new Size(width, 230);
                    Pump();
                    var buttonBounds = export.RectangleToScreen(export.ClientRectangle);
                    var titleBounds = title.RectangleToScreen(title.ClientRectangle);
                    var cardBounds = resultCard.RectangleToScreen(resultCard.ClientRectangle);
                    check(export.Visible && buttonBounds.Left >= titleBounds.Right &&
                        buttonBounds.Top < titleBounds.Bottom && buttonBounds.Bottom > titleBounds.Top &&
                        buttonBounds.Bottom < cardBounds.Top && buttonBounds.Right == cardBounds.Right,
                        $"결과 패널 {width}px · 분석지 내보내기 버튼과 결과 카드의 오른쪽 끝 일치");
                    Save(sidebar, folder, $"workspace-result-export-{width}");
                }
                var exportRequests = 0;
                sidebar.ExportRequested += (_, _) => exportRequests++;
                var focused = sidebar.SelectNextControl(null, forward: true, tabStopOnly: true, nested: true, wrap: false) &&
                    export.Focused;
                preview.AcceptButton = export;
                var enter = Message.Create(preview.Handle, 0, IntPtr.Zero, IntPtr.Zero);
                typeof(Form).GetMethod("ProcessDialogKey", Private)!.Invoke(preview, [Keys.Enter]);
                check(focused && exportRequests == 1, "결과 패널의 Tab과 Enter로 분석지 내보내기 요청");
            }

            SectionTabs.DetailForCheck = true;
            context.ShowPedestrian();
            var pedestrian = workspace.ActiveAnalysis!;
            var document = (IAnalysisDocument)pedestrian;
            var input = (TextBox)typeof(PedestrianWindow).GetField("name", Private)!.GetValue(pedestrian)!;
            check(!document.IsDirty, "새 보행자시설의 초기 상태는 미수정");
            input.Text = "탭 닫기 검증";
            AppMessage.Automatic = (_, _) => DialogResult.Cancel;
            pedestrian.Close();
            check(document.IsDirty && workspace.ActiveAnalysis == pedestrian, "수정된 보행자시설 닫기에서 취소 시 유지");
            AppMessage.Automatic = (_, _) => DialogResult.No;
            pedestrian.Close();
            check(workspace.ActiveAnalysis is null, "저장하지 않기로 하면 해당 탭 닫힘");

            using var form = new Form();
            var pages = new TabControl();
            var first = new TabPage("입력");
            var second = new TabPage("다른 입력");
            var shown = new ReferenceField("보이는 값", new TextBox { Text = "포함" }, 0);
            second.Controls.Add(shown);
            var hidden = new ReferenceField("숨긴 값", new TextBox { Text = "제외" }, 1) { Visible = false };
            second.Controls.Add(hidden);
            pages.TabPages.AddRange([first, second]);
            form.Controls.Add(pages);
            form.Show();
            var selections = 0;
            pages.Selecting += (_, _) => selections++;
            var sheet = GenericAnalysisSheet.Build(form, "검증", "");
            var fields = sheet.Blocks.OfType<SheetFields>().SelectMany(block => block.Items).ToArray();
            check(selections == 0 && pages.SelectedTab == first && fields.Any(field => field.Label == "보이는 값") &&
                fields.All(field => field.Label != "숨긴 값"), "범용 분석지: 탭 전환 없이 표시 예정 항목만 읽기");
        }
        finally { AppMessage.Automatic = automatic; }
    }

    private static bool ComboPreservesFrame(ComboBox combo)
    {
        if (combo.Parent is not { } frame || combo.Region is not { } clip) return false;
        using var transform = new System.Drawing.Drawing2D.Matrix();
        var inner = Rectangle.Inflate(frame.ClientRectangle, -DesktopTheme.Px(frame, 3), -DesktopTheme.Px(frame, 3));
        var scans = clip.GetRegionScans(transform);
        return scans.Length > 0 && clip.IsVisible(combo.Width / 2, combo.Height / 2) && scans.All(scan =>
            scan.Top + combo.Top > inner.Top && scan.Bottom + combo.Top < inner.Bottom);
    }

    private static bool VisibleDirectionEditor(TabControl tabs, Control editor)
    {
        var host = AutoHideScroll.LayoutHost(editor).Parent;
        if (host is not { Visible: true } || host.Parent != tabs.Parent || !editor.Visible ||
            editor.ClientSize is not { Width: > 50, Height: > 100 }) return false;
        return tabs.Bottom <= host.Top && tabs.Left == host.Left && tabs.Right == host.Right;
    }

    // MessageBox would stop this run: close each message box as it appears (Windows dialog class #32770).
    private static void AppMessageAutoClose(TextWriter log)
    {
        var timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (_, _) =>
        {
            foreach (var handle in TopDialogs())
            {
                log.WriteLine("메시지 닫음");
                SendMessage(handle, 0x0010, IntPtr.Zero, IntPtr.Zero);
            }
        };
        timer.Start();
    }

    private static IEnumerable<IntPtr> TopDialogs()
    {
        var found = new List<IntPtr>();
        EnumThreadWindows(GetCurrentThreadId(), (window, _) =>
        {
            var type = new System.Text.StringBuilder(64);
            GetClassName(window, type, type.Capacity);
            if (type.ToString() == "#32770" && IsWindowVisible(window)) found.Add(window);
            return true;
        }, IntPtr.Zero);
        return found;
    }

    private static string Cell(DataGridViewRow row, int column) => Convert.ToString(row.Cells[column].Value) ?? "";

    private static bool LaneInputLegendAligned(LaneCountEditor laneCount)
    {
        var children = Descendants(laneCount).ToArray();
        var queue = children.OfType<TextBox>().Single(box => box.AccessibleName == "1차로 초기대기차량 (대)");
        var width = children.OfType<TextBox>().Single(box => box.AccessibleName == "1차로 폭 (m)");
        var plus = children.OfType<Button>().Single(button => button.AccessibleName == "차로 수 늘리기");
        var strip = (LaneRoadStrip)queue.Parent!;
        static int CenterY(Control control) => control.PointToScreen(new Point(0, control.Height / 2)).Y;
        bool Aligned(string title, TextBox editor) => children.OfType<Label>().SingleOrDefault(label => label.Text == title) is { Visible: true } label &&
            Math.Abs(CenterY(label) - CenterY(editor)) <= 2 &&
            label.PointToScreen(new Point(label.Width, 0)).X <= strip.Parent!.PointToScreen(Point.Empty).X;
        return Aligned("초기대기 (대)", queue) && Aligned("폭 (m)", width) &&
            plus.PointToScreen(new Point(0, plus.Height)).Y <= strip.PointToScreen(new Point(0, strip.HeaderHeight)).Y;
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var inner in Descendants(child)) yield return inner;
        }
    }

    private static int[] GeometryGridColumnStarts(TableLayoutPanel grid)
    {
        var columnWidths = grid.GetColumnWidths();
        var starts = new int[columnWidths.Length];
        // This grid has no cell borders or scrolling. Its first cell starts at the padded client edge.
        var x = grid.PointToScreen(new Point(grid.Padding.Left, 0)).X;
        for (var column = 0; column < columnWidths.Length; column++)
        {
            starts[column] = x;
            x += columnWidths[column];
        }
        return starts;
    }

    private static bool GeometryGridFieldAligned(TableLayoutPanel grid, Control field, int[] columnStarts)
    {
        if (field.Parent != grid)
            return false;
        var column = grid.GetCellPosition(field).Column;
        return column >= 0 && column < columnStarts.Length &&
            Math.Abs(field.PointToScreen(Point.Empty).X - columnStarts[column]) <= 1;
    }

    private static string GeometryFieldMeasurement(string label, Control field) =>
        $"{label}(X={field.PointToScreen(Point.Empty).X}, W={field.Width}, Dock={field.Dock}, Anchor={field.Anchor}, Margin={field.Margin})";

    private static bool GeometryFieldsAligned(Control first, Control second, bool paired)
    {
        var left = ReferenceField.Of(first).PointToScreen(Point.Empty);
        var right = ReferenceField.Of(second).PointToScreen(Point.Empty);
        return paired ? Math.Abs(left.Y - right.Y) <= 2 && left.X < right.X
            : left.X == right.X && left.Y < right.Y;
    }

    private static void Pump()
    {
        for (var i = 0; i < 6; i++) { Application.DoEvents(); Thread.Sleep(25); }
    }

    private static void SaveVisibleForm(Form form, string folder, string name)
    {
        form.Refresh();
        var bounds = form.Bounds;
        ScreenCaptureGuard.RequireNoUnexpectedDialog(bounds, form);
        if (!Screen.FromControl(form).Bounds.Contains(bounds))
        {
            Save(form, folder, name);
            return;
        }
        using var bitmap = new Bitmap(bounds.Width, bounds.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        bitmap.Save(Path.Combine(folder, name + ".png"));
    }

    private static void Save(Control control, string folder, string name)
    {
        using var bitmap = new Bitmap(control.Width, control.Height);
        control.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
        bitmap.Save(Path.Combine(folder, name + ".png"));
    }

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint thread, EnumWindowsProc callback, IntPtr parameter);
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, System.Text.StringBuilder name, int capacity);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
}
