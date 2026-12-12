using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;


internal sealed partial class SignalWindow
{
    private void Optimize() => Guard(() =>
    {
        var input = ReadInput();
        if (input.FiveLegGeometry is not null)
        {
            // The 5·6-leg cards have no per-phase minimum-green editor.
            input = input with
            {
                Stages = input.Stages.Select(stage => stage.MinimumGreen == 0 ? stage with { MinimumGreen = .1 } : stage).ToArray(),
            };
        }
        if (pedestrianMinimum.Checked)
        {
            // Crosswalk minimums as phase minimum greens (the optimiser keeps every phase at or above them, but not above
            // the entered green when that is already shorter).
            var minimums = SignalCrosswalk.PedestrianMinimumGreens(input);
            input = input with
            {
                Stages = input.Stages.Select((stage, i) => minimums[i] > stage.MinimumGreen ? stage with { MinimumGreen = Math.Min(stage.Green, minimums[i]) } : stage).ToArray(),
            };
        }
        var selectedPhase = (input.FiveLegGeometry is null ? phases : fivePhases).CurrentRow?.Index ?? 0;
        using var dialog = BuildTimingComparison(input, SignalAnalysis.Optimize(input), selectedPhase);
        DesktopTheme.Apply(dialog);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Tag is not SignalTimingResult timing) return;
        CommitOptimizedTiming(input, timing.Input, timing.Candidate);
    });

    private void CommitOptimizedTiming(SignalInput original, SignalInput applied, SignalResult result)
    {
        ApplySignalTiming(applied, result);
        var changedGreens = original.Stages.Zip(applied.Stages)
            .Select((stages, index) => F(stages.First.Green) == F(stages.Second.Green) ? -1 : index)
            .Where(index => index >= 0).ToArray();
        var cycleChanged = original.Cycle.ToString("0.#") != applied.Cycle.ToString("0.#");
        var cards = applied.FiveLegGeometry is null ? phaseCards : fiveCards;
        cards?.MarkOptimizedTiming(changedGreens, cycleChanged);
        if (cycleChanged || changedGreens.Length > 0)
            SetStatus("신호 현시 적용 완료 · 현시 탭에서 변경 시간을 확인할 수 있습니다.");
    }

    private void ApplySignalTiming(SignalInput input, SignalResult result)
    {
        crossingBaseline = null;
        if (input.FiveLegGeometry is not null)
        {
            LoadInput(input, path);
            Changed();
            ShowResult(input, result);
            SetStatus("신호 현시 적용 완료 · 저장할 수 있습니다.");
            return;
        }
        loading = true;
        try
        {
            for (var i = 0; i < input.Stages.Count; i++)
                phases[1, i].Value = F(input.Stages[i].Green);
            foreach (var approach in input.Approaches.Where(approach => approach.DedicatedRightSignal))
                rightTraffic[KhcsRightGreenColumn, (int)approach.Direction].Value =
                    approach.KhcsRightSignalGreen is double green ? F(green) : "";
            foreach (var approach in input.Approaches.Where(approach => approach.RightTiming is { NoPedestrianConflict: false }))
            {
                var timing = approach.RightTiming!;
                rightTraffic[3, (int)approach.Direction].Value = F(timing.PedestrianGreenStart);
                rightTraffic[4, (int)approach.Direction].Value = F(timing.PedestrianGreenDuration);
            }
            foreach (var approach in input.Approaches.Where(approach => approach.SurveyedCrosswalkTiming is not null))
                LoadSurveyedCrosswalk(rightTraffic.Rows[(int)approach.Direction], approach.SurveyedCrosswalkTiming);
            foreach (var approach in input.Approaches.Where(approach => approach.UTurnTiming is not null))
            {
                var timing = approach.UTurnTiming!;
                uTurnTraffic[4, (int)approach.Direction].Value = F(timing.PedestrianGreenStart);
                uTurnTraffic[5, (int)approach.Direction].Value = F(timing.PedestrianGreenDuration);
            }
        }
        finally { loading = false; }
        Changed();
        ShowResult(input, result);
        SetStatus("신호 현시 적용 완료 · 저장할 수 있습니다.");
    }

    private Form BuildTimingComparison(SignalInput input, SignalTimingResult timing, int selectedPhase)
    {
        var dialog = new Form { Text = "신호 최적화 · 현시 비교", Icon = Program.AppIcon, ClientSize = new Size(870, 660),
            MinimumSize = new Size(740, 535), StartPosition = FormStartPosition.CenterParent, MinimizeBox = false };
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(10) };
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.Percent, 100));
        content.RowStyles.Add(new(SizeType.AutoSize));
        var searchOptions = Stack();
        content.Controls.Add(ComparisonCard("최적화 조건", searchOptions));
        var cycleBar = Bar();
        var changeCycle = new ToggleSwitch { Name = "changeCycle", Text = "검토 주기 지정", AutoSize = true,
            Margin = new Padding(6, 8, 4, 4) };
        var requestedCycle = new NumericUpDown { Name = "requestedCycle", AccessibleName = "검토 주기 (초)", DecimalPlaces = 1,
            Increment = 1, Minimum = 0, Maximum = decimal.MaxValue, Value = (decimal)input.Cycle, Width = 82,
            TextAlign = HorizontalAlignment.Right, Enabled = false, Margin = new Padding(3, 5, 3, 3) };
        cycleBar.Controls.Add(changeCycle);
        cycleBar.Controls.Add(requestedCycle);
        cycleBar.Controls.Add(Note("초"));
        searchOptions.Controls.Add(cycleBar);
        var limitBar = Bar();
        var restrict = new ToggleSwitch { Name = "limitApproachDelay", Text = "접근로별 지체 증가 제한", AutoSize = true,
            Margin = new Padding(6, 8, 4, 4) };
        var maximum = new NumericUpDown { Name = "maxApproachDelayIncrease", AccessibleName = "공통 지체 증가 한도 (초/대)",
            DecimalPlaces = 1, Increment = 1, Minimum = 0, Maximum = decimal.MaxValue, Value = 5m, Width = 82,
            TextAlign = HorizontalAlignment.Right, Enabled = false, Margin = new Padding(3, 5, 3, 3) };
        limitBar.Controls.Add(restrict);
        limitBar.Controls.Add(Note("공통 한도"));
        limitBar.Controls.Add(maximum);
        limitBar.Controls.Add(Note("초/대"));
        searchOptions.Controls.Add(limitBar);
        var summary = AnalysisResultTable.Card("교차로 비교", ["평균접근지체 (초/대)", "증감 (초/대)", "서비스수준", "신호 주기 (초)"],
            [["", "", "", ""]]);
        content.Controls.Add(summary);
        var summaryValues = summary.Controls.OfType<DataGridView>().Single().Rows[0];

        var comparison = new TabControl { Dock = DockStyle.Fill };
        var phaseComparison = new TabPage("현시별 비교");
        var approachComparison = new TabPage("접근로별 비교");
        comparison.TabPages.AddRange([phaseComparison, approachComparison]);
        content.Controls.Add(comparison);

        var approachDetail = AnalysisResultTable.Card("접근로별 평균접근지체", ["접근로", "교통량 (대/시)", "현재 (초/대)", "최적화안 (초/대)",
            "증감 (초/대)", "서비스수준", "개별 한도 (초/대)"], timing.Original.Approaches.Select(before =>
                new[] { ApproachName(before), Volume(before.Volume), ResultNumber.Format(before.Delay, 1, ResultMeasure.LowerInclusive), "", "", "", "" }).ToArray());
        var approachGrid = approachDetail.Controls.OfType<DataGridView>().Single();
        approachGrid.ReadOnly = false;
        approachGrid.EditMode = DataGridViewEditMode.EditOnEnter;
        foreach (DataGridViewColumn column in approachGrid.Columns) column.ReadOnly = true;
        var individualColumn = approachGrid.Columns[^1];
        individualColumn.Name = "approachDelayLimit";
        individualColumn.ReadOnly = false;
        individualColumn.Visible = false;
        individualColumn.ToolTipText = "공란이면 공통 한도가 적용됩니다. 0은 지체 증가를 허용하지 않는 한도입니다.";
        if (!SystemInformation.HighContrast) individualColumn.DefaultCellStyle.BackColor = Color.FromArgb(230, 244, 245);
        var individualNote = Note("개별 한도를 비워 두면 상단의 공통 한도를 적용합니다.");
        individualNote.Visible = false;
        var approachPane = Stack();
        approachPane.Controls.Add(individualNote);
        approachPane.Controls.Add(approachDetail);
        approachComparison.Controls.Add(new Panel { Dock = DockStyle.Fill, Padding = new Padding(8), AutoScroll = true,
            Controls = { approachPane } });
        var editIndividuals = new LinkLabel { Name = "editApproachLimits", Text = "개별 한도 입력", AutoSize = true,
            Visible = false, Margin = new Padding(6, 9, 3, 3) };
        editIndividuals.LinkClicked += (_, _) =>
        {
            comparison.SelectedTab = approachComparison;
            approachGrid.CurrentCell = approachGrid[individualColumn.Index, 0];
            approachGrid.Focus();
        };
        limitBar.Controls.Add(editIndividuals);

        var phaseContent = Stack();
        var cards = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        var phaseCardsView = new Panel { Dock = DockStyle.Top, Height = DesktopTheme.Px(dialog, 158), Controls = { cards } };
        phaseContent.Controls.Add(ComparisonCard("현시별 녹색시간", phaseCardsView));
        var candidateLabels = new List<Label>();
        var drawings = new List<Control>();
        for (var i = 0; i < input.Stages.Count; i++)
        {
            var index = i;
            var phase = input.FiveLegGeometry is null ? PhaseCard(index) : FivePhaseCard(index);
            var drawing = new Panel { Dock = DockStyle.Top, Height = 59, AccessibleName = $"{index + 1}현시 이동 그림" };
            drawing.Paint += (_, e) =>
            {
                var size = Math.Min(drawing.ClientSize.Width, drawing.ClientSize.Height);
                phase.Diagram?.Invoke(e.Graphics, new RectangleF((drawing.ClientSize.Width - size) / 2f, 0, size, size));
            };
            var original = TimingCaption($"기존 현시  {F(input.Stages[index].Green)}초");
            var candidate = TimingCaption("변경 현시");
            candidate.ForeColor = DesktopTheme.CustomColors ? DesktopTheme.AccentText : SystemColors.WindowText;
            var card = new RoundedGroupBox
            {
                Text = phase.Title, Size = new Size(124, 138), Margin = new Padding(0, 0, 6, 2),
                BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window,
            };
            card.Controls.AddRange([candidate, original, drawing]);
            cards.Controls.Add(card);
            drawings.Add(card);
            candidateLabels.Add(candidate);
        }

        var originalChart = new SignalTimeline { Name = "originalTimingTimeline", Dock = DockStyle.Top, AccessibleName = "기존 현시 시간표" };
        var candidateChart = new SignalTimeline { Name = "candidateTimingTimeline", Dock = DockStyle.Top, AccessibleName = "변경 현시 시간표" };
        phaseContent.Controls.Add(ComparisonCard("기존 현시 시간표", originalChart));
        var candidateChartCard = ComparisonCard("변경 현시 시간표", candidateChart);
        phaseContent.Controls.Add(candidateChartCard);
        phaseComparison.Controls.Add(new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6), Controls = { phaseContent } });

        static Label TimingCaption(string text) => new()
        {
            Text = text, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Top, Height = 20,
        };
        static RoundedGroupBox ComparisonCard(string title, Control child) => new()
        {
            Text = title, Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window,
            Padding = new Padding(8, 4, 8, 3), Controls = { child },
        };

        static TimelineApproach[] Roads(SignalInput plan) => plan.Approaches.Select(approach => new TimelineApproach(approach.Direction,
            approach.Lanes.Aggregate(SignalTurn.None, (mask, lane) => mask | lane.Turns),
            approach.PermissiveLeft, approach.CombinedLeft, approach.DedicatedRightSignal, approach.DedicatedUTurnSignal,
            approach.UTurnTiming, approach.RightTiming)).ToArray();
        void SelectComparisonPhase(int index)
        {
            selectedPhase = index;
            originalChart.SelectPhase(index);
            candidateChart.SelectPhase(index);
            if (index >= 0 && index < drawings.Count) cards.ScrollControlIntoView(drawings[index]);
        }
        originalChart.PhaseSelected += SelectComparisonPhase;
        candidateChart.PhaseSelected += SelectComparisonPhase;

        double? comparedLimit = null;
        double? comparedCycle = null;
        string? searchError = null;
        Dictionary<SignalDirection, double> comparedIndividuals = new();
        string? ReadSettings(out double? cycle, out double? limit, out Dictionary<SignalDirection, double> individuals, bool readCycle = true)
        {
            cycle = null;
            limit = null;
            individuals = new();
            if (readCycle && changeCycle.Checked)
            {
                if (!decimal.TryParse(requestedCycle.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var seconds) || seconds <= 0)
                    return "검토 주기에 0보다 큰 값을 입력하세요.";
                cycle = (double)seconds;
            }
            if (!restrict.Checked) return null;
            if (!decimal.TryParse(maximum.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var entered) || entered < 0)
                return "공통 한도에 0 이상의 값을 입력하세요.";
            limit = (double)entered;
            for (var i = 0; i < timing.Original.Approaches.Count; i++)
            {
                var approach = timing.Original.Approaches[i];
                var cell = approachGrid[individualColumn.Index, i];
                var text = approachGrid.IsCurrentCellInEditMode && approachGrid.CurrentCell == cell &&
                    approachGrid.EditingControl is TextBoxBase editor
                    ? editor.Text : cell.Value?.ToString();
                if (string.IsNullOrWhiteSpace(text)) continue;
                if (!double.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var value) ||
                    !double.IsFinite(value) || value < 0) return $"{ApproachName(approach)} 개별 한도에 0 이상의 값을 입력하세요.";
                individuals.Add(approach.Direction, value);
            }
            return null;
        }
        bool HasNewSettings(double? cycle, double? limit, Dictionary<SignalDirection, double> individuals) =>
            cycle != comparedCycle || limit != comparedLimit || individuals.Count != comparedIndividuals.Count ||
            individuals.Any(entry => !comparedIndividuals.TryGetValue(entry.Key, out var previous) || previous != entry.Value);
        var buttons = Bar();
        buttons.FlowDirection = FlowDirection.RightToLeft;
        var apply = new AccentButton { Text = "최적화 신호 적용", Size = new Size(180, 40), Margin = new Padding(4) };
        buttons.Controls.Add(apply);
        apply.Click += (_, _) =>
        {
            if (!approachGrid.EndEdit() || ReadSettings(out var cycle, out var entered, out var individuals) is not null ||
                HasNewSettings(cycle, entered, individuals) || ReferenceEquals(input, timing.Input)) return;
            dialog.Tag = timing;
            dialog.DialogResult = DialogResult.OK;
        };
        dialog.CancelButton = Button(buttons, "닫기", () => dialog.DialogResult = DialogResult.Cancel);
        var comparisonStatus = Note("");
        comparisonStatus.Name = "timingComparisonStatus";
        comparisonStatus.MaximumSize = new Size(680, 0);
        var footer = Stack();
        footer.Controls.Add(comparisonStatus);
        footer.Controls.Add(buttons);
        content.Controls.Add(footer);
        dialog.Controls.Add(content);

        var recalculate = new RoundedButton { Text = "다시 계산", AutoSize = true };
        cycleBar.Controls.Add(recalculate);
        var rangeSearch = new RoundedButton { Text = "주기 범위 검색", AutoSize = true };
        cycleBar.Controls.Add(rangeSearch);
        rangeSearch.Click += (_, _) =>
        {
            if (!approachGrid.EndEdit() || ReadSettings(out _, out var limit, out var individuals, readCycle: false) is not null) return;
            using var rangeDialog = BuildCycleSearch(input, limit, individuals);
            DesktopTheme.Apply(rangeDialog);
            if (rangeDialog.ShowDialog(dialog) != DialogResult.OK || rangeDialog.Tag is not SignalCycleTrial trial) return;

            changeCycle.Checked = true;
            requestedCycle.Value = trial.Cycle;
            requestedCycle.Text = trial.Cycle.ToString("0.0", CultureInfo.CurrentCulture);
            timing = trial.Timing;
            comparedCycle = (double)trial.Cycle;
            comparedLimit = limit;
            comparedIndividuals = individuals;
            searchError = null;
            RefreshComparison();
        };
        recalculate.Click += (_, _) =>
        {
            if (!approachGrid.EndEdit() || ReadSettings(out var cycle, out var requestedLimit, out var individuals) is not null) return;
            dialog.UseWaitCursor = true;
            try
            {
                timing = SignalAnalysis.Optimize(input, requestedLimit, individuals, cycle);
                comparedCycle = cycle;
                comparedLimit = requestedLimit;
                comparedIndividuals = individuals;
                searchError = null;
                RefreshComparison();
            }
            catch (InvalidDataException error)
            {
                searchError = error.Message;
                RefreshButtons();
            }
            finally { dialog.UseWaitCursor = false; }
        };
        void RefreshButtons()
        {
            var error = ReadSettings(out var cycle, out var entered, out var individuals);
            var pending = HasNewSettings(cycle, entered, individuals);
            var changed = !ReferenceEquals(input, timing.Input);
            recalculate.Enabled = error is null && pending;
            rangeSearch.Enabled = ReadSettings(out _, out _, out _, readCycle: false) is null;
            apply.Enabled = error is null && !pending && changed;
            comparisonStatus.Text = error ?? searchError ??
                (pending ? "새 조건으로 다시 계산하세요." :
                !timing.RequestedCycleFound ? timing.UnavailableReason ??
                    $"검토 주기 {F(comparedCycle!.Value)}초에서 지체 한도를 만족하는 안을 찾지 못했습니다." :
                !changed ? "입력한 조건에서 지체가 더 낮은 안을 찾지 못했습니다." :
                comparedCycle is double appliedCycle ? $"검토 주기 {F(appliedCycle)}초" :
                comparedIndividuals.Count > 0 ? $"공통 한도 {F(comparedLimit!.Value)}초/대 · 개별 한도 {comparedIndividuals.Count}곳 적용" :
                comparedLimit is double appliedLimit ? $"접근로당 지체 증가 한도 {F(appliedLimit)}초/대 적용" : "");
            comparisonStatus.Visible = comparisonStatus.Text.Length > 0;
        }
        void RefreshComparison()
        {
            bool changed = !ReferenceEquals(input, timing.Input);
            var available = timing.RequestedCycleFound;
            var candidateDelay = available ? timing.Candidate.Delay : null;
            var candidateCycle = available ? timing.Candidate.Cycle : comparedCycle;
            var cycleText = Math.Abs(candidateCycle.GetValueOrDefault() - timing.Original.Cycle) < 1e-8 ? DisplayCycle(timing.Original.Cycle) :
                $"{DisplayCycle(timing.Original.Cycle)} → {DisplayCycle(candidateCycle)}";
            summaryValues.SetValues($"{ResultNumber.Format(timing.Original.Delay, 1, ResultMeasure.LowerInclusive)} → {ResultNumber.Format(candidateDelay, 1, ResultMeasure.LowerInclusive)}",
                DisplayDifference(timing.Original.Delay, candidateDelay),
                CompareLos(timing.Original.Los, available ? timing.Candidate.Los : null), cycleText);
            for (var i = 0; i < timing.Original.Approaches.Count; i++)
            {
                var before = timing.Original.Approaches[i];
                var after = timing.Candidate.Approaches.Single(a => a.Direction == before.Direction);
                var delay = available ? after.Delay : null;
                approachGrid[3, i].Value = Display(delay);
                approachGrid[4, i].Value = DisplayDifference(before.Delay, delay);
                approachGrid[5, i].Value = CompareLos(before.Los, available ? after.Los : null);
            }
            for (var i = 0; i < input.Stages.Count; i++)
                candidateLabels[i].Text = available ? $"변경 현시  {F(timing.Input.Stages[i].Green)}초" : "변경 현시  —";
            var axis = Math.Max(input.Cycle, timing.Input.Cycle);
            originalChart.SetPlan(input.Stages, Roads(input), true, axis);
            originalChart.Height = originalChart.ContentHeight;
            candidateChartCard.Visible = available;
            if (available)
            {
                candidateChart.SetPlan(timing.Input.Stages, Roads(timing.Input), true, axis);
                candidateChart.Height = candidateChart.ContentHeight;
            }
            SelectComparisonPhase(selectedPhase);
            RefreshButtons();
        }
        void SettingsEdited()
        {
            searchError = null;
            RefreshButtons();
        }
        changeCycle.CheckedChanged += (_, _) => { requestedCycle.Enabled = changeCycle.Checked; SettingsEdited(); };
        requestedCycle.TextChanged += (_, _) => SettingsEdited();
        restrict.CheckedChanged += (_, _) =>
        {
            if (!restrict.Checked && approachGrid.CurrentCell is { } current && current.ColumnIndex == individualColumn.Index)
            {
                approachGrid.CancelEdit();
                approachGrid.CurrentCell = approachGrid[0, current.RowIndex];
            }
            maximum.Enabled = restrict.Checked;
            individualColumn.Visible = restrict.Checked;
            individualNote.Visible = restrict.Checked;
            editIndividuals.Visible = restrict.Checked;
            SettingsEdited();
        };
        maximum.TextChanged += (_, _) => SettingsEdited();
        void IndividualTextChanged(object? _, EventArgs __) => SettingsEdited();
        approachGrid.EditingControlShowing += (_, e) =>
        {
            e.Control.TextChanged -= IndividualTextChanged;
            e.Control.TextChanged += IndividualTextChanged;
        };
        approachGrid.CellValueChanged += (_, e) => { if (e.ColumnIndex == individualColumn.Index) SettingsEdited(); };
        approachGrid.CellEndEdit += (_, _) => SettingsEdited();
        RefreshComparison();
        dialog.ClientSize = new Size(870, Math.Clamp(Screen.FromControl(this).WorkingArea.Height - 100, 530, 720));
        return dialog;
    }

    private static Form BuildCycleSearch(SignalInput input, double? limit, IReadOnlyDictionary<SignalDirection, double> individuals)
    {
        var dialog = new Form { Text = "신호 최적화 · 주기 범위 검색", Icon = Program.AppIcon, ClientSize = new Size(820, 565),
            MinimumSize = new Size(710, 475), StartPosition = FormStartPosition.CenterParent, MinimizeBox = false };
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(10) };
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.Percent, 100));
        var detailRow = new RowStyle(SizeType.Absolute, 0);
        content.RowStyles.Add(detailRow);
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.AutoSize));
        dialog.Controls.Add(content);

        var settings = Bar();
        content.Controls.Add(settings);
        NumericUpDown Seconds(string name, string label, decimal value)
        {
            settings.Controls.Add(Note(label));
            var box = new NumericUpDown { Name = name, AccessibleName = label, DecimalPlaces = 1, Increment = 1,
                Minimum = 0, Maximum = decimal.MaxValue, Value = value, Width = 75, TextAlign = HorizontalAlignment.Right,
                Margin = new Padding(3, 5, 3, 3) };
            settings.Controls.Add(box);
            return box;
        }
        var (minimum, maximum) = SignalAnalysis.OptimizationCycleBounds(input);
        var first = Seconds("firstCycle", "시작 (초)", (decimal)Math.Ceiling(Math.Max(minimum, input.Cycle - 15) * 10) / 10);
        var last = Seconds("lastCycle", "끝 (초)", (decimal)Math.Floor(Math.Min(maximum, input.Cycle + 15) * 10) / 10);
        var interval = Seconds("cycleInterval", "간격 (초)", 5m);
        var search = new RoundedButton { Text = "검색", AutoSize = true };
        settings.Controls.Add(search);
        CancellationTokenSource? running = null;
        var stop = Button(settings, "중지", () => running?.Cancel());
        stop.Enabled = false;
        var indicator = new ProgressBar
        {
            Width = 85, Height = 8, Visible = false, Margin = new Padding(6, 10, 0, 0),
            Style = ProgressBarStyle.Marquee, AccessibleName = "주기 범위 검색 진행 중",
        };
        var stillIndicator = Note("● 검색 중");
        stillIndicator.Visible = false;
        settings.Controls.AddRange([indicator, stillIndicator]);
        var indicatorDelay = new System.Windows.Forms.Timer { Interval = 300 };
        void UpdateIndicator(bool active)
        {
            var animated = active && MotionClock.Allowed;
            indicator.MarqueeAnimationSpeed = animated ? 30 : 0;
            indicator.Visible = animated;
            stillIndicator.Visible = !animated;
        }
        indicatorDelay.Tick += (_, _) =>
        {
            indicatorDelay.Stop();
            if (running is null) return;
            UpdateIndicator(Form.ActiveForm == dialog);
        };
        dialog.Activated += (_, _) => { if (indicator.Visible || stillIndicator.Visible) UpdateIndicator(active: true); };
        dialog.Deactivate += (_, _) => { if (indicator.Visible || stillIndicator.Visible) UpdateIndicator(active: false); };
        dialog.Disposed += (_, _) => indicatorDelay.Dispose();

        var limitText = limit is double cap ? $"공통 한도 {F(cap)}초/대 · 개별 한도 {individuals.Count}곳" : "지체 증가 한도 미설정";
        var boundText = $"{minimum:0.######}~{maximum:0.######}초";
        content.Controls.Add(Note($"현재 {F(input.Cycle)}초 · 입력 가능 범위 {boundText} · {limitText}"));

        var grid = AnalysisResultTable.Grid(["주기 (초)", "평균접근지체 (초/대)", "현재 대비 (초/대)", "서비스수준", "검토 결과",
            "고정 대비 (초/대)"], []);
        grid.Name = "cycleTrials";
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.Columns[4].FillWeight = 145;
        var referenceColumn = grid.Columns[^1];
        referenceColumn.Visible = false;
        referenceColumn.ToolTipText = "각 후보의 평균접근지체에서 고정 후보의 평균접근지체를 뺀 값입니다.";
        content.Controls.Add(grid);
        var approachTable = AnalysisResultTable.Card("선택 주기의 접근로별 지체 (초/대)",
            ["접근로", "현재", "후보", "증감", "적용 한도", "한도 여유", "고정 후보", "고정 대비"],
            input.Approaches.Select(_ => new[] { "", "", "", "", "", "", "", "" }).ToArray());
        var approachGrid = approachTable.Controls.OfType<DataGridView>().Single();
        approachGrid.Name = "cycleApproaches";
        approachGrid.Columns[0].FillWeight = 115;
        approachGrid.Columns[5].ToolTipText = "적용 한도에서 현재안 대비 지체 증감을 뺀 값입니다.";
        approachGrid.Columns[6].Visible = approachGrid.Columns[7].Visible = false;
        approachGrid.Columns[7].ToolTipText = "선택 후보 지체에서 고정 후보 지체를 뺀 값입니다.";
        var phaseGrid = AnalysisResultTable.Grid(["현시", "현재안", "고정 후보", "선택 후보", "증감", "최소 녹색", "황색", "전적색"], []);
        phaseGrid.Name = "cyclePhases";
        phaseGrid.Columns[0].FillWeight = 120;
        phaseGrid.Columns[2].Visible = false;
        phaseGrid.Rows.Add("전체 주기");
        phaseGrid.Rows[0].Frozen = true;
        for (var i = 1; i <= input.Stages.Count; i++) phaseGrid.Rows.Add($"{i}현시 녹색");
        var approachTab = new TabPage("접근로별 지체") { Controls = { approachTable } };
        var phaseTab = new TabPage("현시 시간 (초)") { Controls = { phaseGrid } };
        var referenceChart = new SignalTimeline { Name = "cycleReferenceTimeline", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 3) };
        var selectedChart = new SignalTimeline { Name = "cycleSelectedTimeline", Dock = DockStyle.Fill };
        var unavailableChart = Note("선택한 주기의 시간표를 표시할 수 없습니다.");
        var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        charts.RowStyles.Add(new(SizeType.Percent, 50));
        charts.RowStyles.Add(new(SizeType.Percent, 50));
        charts.Controls.Add(referenceChart, 0, 0);
        var candidateChartPanel = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
        candidateChartPanel.Controls.Add(selectedChart);
        candidateChartPanel.Controls.Add(unavailableChart);
        charts.Controls.Add(candidateChartPanel, 0, 1);
        var chartTab = new TabPage("시간축 비교 (초)") { Controls = { charts } };
        var details = new TabControl { Name = "cycleDetails", Dock = DockStyle.Fill, Visible = false };
        details.TabPages.AddRange([approachTab, phaseTab, chartTab]);
        content.Controls.Add(details);
        void FitDetails()
        {
            var needed = details.SelectedTab == phaseTab
                ? phaseGrid.ColumnHeadersHeight + phaseGrid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 40
                : approachGrid.ColumnHeadersHeight + approachGrid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 54;
            if (details.SelectedTab == chartTab) needed = referenceChart.ContentHeight + selectedChart.ContentHeight + 40;
            var height = details.Visible ? Math.Clamp(needed, 165, Math.Max(165, content.ClientSize.Height * 9 / 20)) : 0;
            if (detailRow.Height != height) detailRow.Height = height;
        }
        content.SizeChanged += (_, _) => FitDetails();
        details.SelectedIndexChanged += (_, _) => FitDetails();
        void SyncChartPhase()
        {
            var index = (phaseGrid.CurrentRow?.Index ?? 0) - 1;
            referenceChart.SelectPhase(index);
            selectedChart.SelectPhase(index);
        }
        phaseGrid.CurrentCellChanged += (_, _) => SyncChartPhase();
        void SelectChartPhase(int index) => phaseGrid.CurrentCell = phaseGrid[0, index + 1];
        referenceChart.PhaseSelected += SelectChartPhase;
        selectedChart.PhaseSelected += SelectChartPhase;
        const string instructions = "끝 주기를 포함해 최대 120개를 검색합니다.";
        var status = Note(instructions);
        content.Controls.Add(status);
        var buttons = Bar();
        content.Controls.Add(buttons);

        SignalCycleTrial? reference = null;
        SignalCycleTrial? Selected() => grid.CurrentRow?.Tag as SignalCycleTrial;
        var compare = Button(buttons, "선택 주기 비교", () =>
        {
            var trial = Selected();
            if (running is not null || !CanCompareCycle(trial)) return;
            dialog.Tag = trial;
            dialog.DialogResult = DialogResult.OK;
        });
        compare.Enabled = false;
        var pin = new RoundedButton { Text = "기준 후보 고정", AutoSize = true, Enabled = false };
        var unpin = new RoundedButton { Text = "고정 해제", AutoSize = true, Enabled = false };
        buttons.Controls.Add(pin);
        buttons.Controls.Add(unpin);
        dialog.CancelButton = Button(buttons, "닫기", () => dialog.DialogResult = DialogResult.Cancel);

        void SetReference(SignalCycleTrial? trial)
        {
            reference = trial;
            referenceColumn.Visible = approachGrid.Columns[6].Visible = approachGrid.Columns[7].Visible = trial is not null;
            referenceColumn.HeaderText = trial is null ? "고정 대비 (초/대)" : $"{trial.Cycle:0.#}초 대비 (초/대)";
            approachGrid.Columns[6].HeaderText = trial is null ? "고정 후보" : $"고정 {trial.Cycle:0.#}초";
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.Tag is not SignalCycleTrial item) continue;
                var delay = CanCompareCycle(item) ? item.Timing.Candidate.Delay : null;
                row.Cells[0].Value = ReferenceEquals(item, reference) ? $"{item.Cycle:0.#} (고정)" : item.Cycle.ToString("0.#");
                row.Cells[referenceColumn.Index].Value = DisplayDifference(reference?.Timing.Candidate.Delay, delay);
            }
            RefreshSelectedCycle();
        }

        void RefreshSelectedCycle()
        {
            var trial = Selected();
            var comparable = CanCompareCycle(trial);
            compare.Enabled = running is null && comparable;
            pin.Enabled = compare.Enabled && !ReferenceEquals(trial, reference);
            unpin.Enabled = reference is not null;
            details.Visible = running is null && trial is not null;
            FitDetails();
            if (!details.Visible || trial is null)
            {
                details.SelectedTab = approachTab;
                return;
            }

            var candidate = comparable ? trial.Timing.Candidate : null;
            var selectedPlan = comparable ? trial.Timing.Input : null;
            var pinnedPlan = reference?.Timing.Input;
            var referencePlan = pinnedPlan ?? input;
            var axis = Math.Max(referencePlan.Cycle, selectedPlan?.Cycle ?? 0);
            referenceChart.AxisCaption = pinnedPlan is null ? "현재안" : "고정안";
            referenceChart.AccessibleName = $"{referenceChart.AxisCaption} 신호시간표, {referencePlan.Cycle:0.###}초";
            selectedChart.AxisCaption = "선택 후보";
            selectedChart.AccessibleName = $"선택 후보 신호시간표, {trial.Cycle:0.#}초";
            referenceChart.SetPlan(referencePlan.Stages, [], true, axis);
            selectedChart.Visible = selectedPlan is not null;
            unavailableChart.Visible = selectedPlan is null;
            if (selectedPlan is not null) selectedChart.SetPlan(selectedPlan.Stages, [], true, axis);
            SyncChartPhase();
            phaseGrid.Columns[2].Visible = pinnedPlan is not null;
            phaseGrid.Columns[2].HeaderText = reference is null ? "고정 후보" : $"고정 {reference.Cycle:0.#}초";
            phaseGrid.Columns[3].HeaderText = $"선택 {trial.Cycle:0.#}초";
            phaseGrid.Columns[4].HeaderText = reference is null ? "현재안 대비" : "고정안 대비";
            phaseGrid.Rows[0].SetValues("전체 주기", DisplayCycle(input.Cycle), DisplayCycle(pinnedPlan?.Cycle), DisplayCycle(selectedPlan?.Cycle),
                DisplayDifference(pinnedPlan?.Cycle ?? input.Cycle, selectedPlan?.Cycle), "", "", "");
            for (var i = 0; i < input.Stages.Count; i++)
            {
                var originalStage = input.Stages[i];
                var pinnedGreen = pinnedPlan?.Stages[i].Green;
                var selectedGreen = selectedPlan?.Stages[i].Green;
                phaseGrid.Rows[i + 1].SetValues($"{i + 1}현시 녹색", Display(originalStage.Green), Display(pinnedGreen),
                    Display(selectedGreen), DisplayDifference(pinnedGreen ?? originalStage.Green, selectedGreen),
                    Display(originalStage.MinimumGreen), Display(originalStage.Yellow), Display(originalStage.AllRed));
            }
            phaseGrid.ClearSelection();
            SignalApproachResult? mostAffected = null;
            var largestIncrease = 0d;
            for (var i = 0; i < trial.Timing.Original.Approaches.Count; i++)
            {
                var before = trial.Timing.Original.Approaches[i];
                var after = candidate?.Approaches.Single(a => a.Direction == before.Direction);
                var referenceDelay = reference?.Timing.Candidate.Approaches.Single(a => a.Direction == before.Direction).Delay;
                var cap = CycleApproachLimit(before.Direction, limit, individuals);
                var difference = FiniteDelayChange(before.Delay, after?.Delay);
                if (difference is double increase && increase > largestIncrease && ResultTenths(increase) > 0)
                {
                    largestIncrease = increase;
                    mostAffected = before;
                }
                double? headroom = cap is double applied && difference is double change ? Math.Max(0, applied - change) : null;
                approachGrid.Rows[i].SetValues(ApproachName(before), ResultNumber.Format(before.Delay, 1, ResultMeasure.LowerInclusive), ResultNumber.Format(after?.Delay, 1, ResultMeasure.LowerInclusive),
                    DisplayDifference(before.Delay, after?.Delay), cap is double allowed ? F(allowed) : "미설정", Display(headroom),
                    ResultNumber.Format(referenceDelay, 1, ResultMeasure.LowerInclusive), DisplayDifference(referenceDelay, after?.Delay));
                approachGrid[4, i].ToolTipText = individuals.ContainsKey(before.Direction) ? "접근로 개별 한도" :
                    cap.HasValue ? "공통 한도" : "";
            }
            var heading = $"{trial.Cycle:0.#}초 접근로별 지체 (초/대)";
            approachTable.Text = mostAffected is null ? heading :
                $"{heading} · 지체 증가 최대 {SignalDrawingMap.DirectionLabel(mostAffected.Direction)} +{Display(largestIncrease)}";
            for (var i = 0; i < approachGrid.Rows.Count; i++)
                approachGrid.Rows[i].DefaultCellStyle.BackColor = !SystemInformation.HighContrast &&
                    trial.Timing.Original.Approaches[i] == mostAffected ? Color.FromArgb(252, 239, 212) : Color.Empty;
            approachGrid.ClearSelection();
        }

        pin.Click += (_, _) => SetReference(Selected());
        unpin.Click += (_, _) => SetReference(null);
        grid.CurrentCellChanged += (_, _) => RefreshSelectedCycle();
        dialog.Shown += (_, _) => RefreshSelectedCycle();
        dialog.FormClosed += (_, _) => running?.Cancel();

        static bool ReadSeconds(NumericUpDown box, out decimal value) =>
            decimal.TryParse(box.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out value) && decimal.Round(value, 1) == value;
        var fields = new[] { first, last, interval };
        foreach (var field in fields)
            field.TextChanged += (_, _) =>
            {
                if (running is not null) return;
                grid.Rows.Clear();
                SetReference(null);
                compare.Enabled = false;
                status.Text = instructions;
            };
        search.Click += async (_, _) =>
        {
            if (!ReadSeconds(first, out var start) || !ReadSeconds(last, out var end) || !ReadSeconds(interval, out var step))
            {
                status.Text = "시작, 끝, 간격은 소수점 첫째 자리까지 입력하세요.";
                return;
            }
            grid.Rows.Clear();
            SetReference(null);
            compare.Enabled = search.Enabled = false;
            foreach (var field in fields) field.Enabled = false;
            stop.Enabled = true;
            status.Text = "주기별 녹색시간과 지체를 계산하고 있습니다.";

            using var cancellation = new CancellationTokenSource();
            running = cancellation;
            indicatorDelay.Start();
            try
            {
                var trials = await Task.Run(() => SignalAnalysis.OptimizeRange(input, start, end, step, limit, individuals, cancellation.Token));
                if (dialog.IsDisposed || dialog.DialogResult != DialogResult.None) return;
                cancellation.Token.ThrowIfCancellationRequested();
                var best = trials.Where(CanCompareCycle).MinBy(trial => trial.Timing.Candidate.Delay);
                foreach (var trial in trials)
                {
                    var comparable = CanCompareCycle(trial);
                    var after = trial.Timing.Candidate;
                    var index = grid.Rows.Add(trial.Cycle.ToString("0.#"), Display(comparable ? after.Delay : null),
                        DisplayDifference(trial.Timing.Original.Delay, comparable ? after.Delay : null),
                        comparable ? after.Los : "—", CycleTrialStatus(trial, best));
                    grid.Rows[index].Tag = trial;
                    if (ReferenceEquals(best, trial)) grid.CurrentCell = grid[0, index];
                }
                var comparableCount = trials.Count(CanCompareCycle);
                status.Text = best is null ? $"검색한 {trials.Count}개 주기에서 비교 가능한 안을 찾지 못했습니다." :
                    $"{trials.Count}개 검색 · {comparableCount}개 비교 가능. 선택한 주기의 현시와 접근로를 비교할 수 있습니다.";
            }
            catch (OperationCanceledException) { if (!dialog.IsDisposed) status.Text = "검색을 중지했습니다."; }
            catch (InvalidDataException error) { if (!dialog.IsDisposed) status.Text = error.Message; }
            finally
            {
                running = null;
                if (!dialog.IsDisposed && dialog.DialogResult == DialogResult.None)
                {
                    indicatorDelay.Stop();
                    indicator.Hide();
                    stillIndicator.Hide();
                    foreach (var field in fields) field.Enabled = true;
                    search.Enabled = true;
                    stop.Enabled = false;
                    RefreshSelectedCycle();
                }
            }
        };
        return dialog;
    }

    private static double? CycleApproachLimit(SignalDirection direction, double? common,
        IReadOnlyDictionary<SignalDirection, double> individuals) =>
        individuals.TryGetValue(direction, out var individual) ? individual : common;

    private static double? FiniteDelayChange(double? before, double? after) =>
        before is double from && after is double to && double.IsFinite(from) && double.IsFinite(to) ? to - from : null;

    private static bool CanCompareCycle(SignalCycleTrial? trial) =>
        trial?.Timing is { RequestedCycleFound: true, Candidate.Delay: double delay } && double.IsFinite(delay);

    private static string CycleTrialStatus(SignalCycleTrial trial, SignalCycleTrial? best)
    {
        if (ReferenceEquals(trial, best)) return "최저 지체";
        if (trial.Timing.UnavailableReason is not null) return "현시 조건 미충족";
        if (!trial.Timing.RequestedCycleFound) return "지체 한도 미충족";
        return CanCompareCycle(trial) ? "비교 가능" : "지체 산정 불가";
    }

    private static string CompareLos(string? before, string? after) =>
        before == after ? before ?? "—" : $"{before ?? "—"} → {after ?? "—"}";

    private static string DisplayDifference(double? before, double? after)
    {
        if (before is not double from || after is not double to) return "—";
        if (from == to) return double.IsFinite(from) ? Display(0) : "—";
        if (double.IsPositiveInfinity(from)) return "감소";
        if (double.IsPositiveInfinity(to)) return "증가";
        var magnitude = Display(Math.Abs(to - from));
        return magnitude == Display(0) ? magnitude : (to > from ? "+" : "−") + magnitude;
    }
}
