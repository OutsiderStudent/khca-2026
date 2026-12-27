using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;


internal sealed partial class SignalWindow
{
    private void Optimize() => Guard(() =>
    {
        var input = ReadInput();
        // List every missing condition at once instead of one per attempt.
        var missing = new List<string>();
        if (input.Approaches.All(approach => approach.Lanes.Count == 0))
            missing.Add("차로가 없습니다. 접근로·차로 탭에서 차로를 추가하세요.");
        if (input.Approaches.All(approach => approach.Left.Total + approach.Through.Total + approach.Right.Total + approach.UTurn.Total +
            (approach.BranchDemand is { } branch ? branch.Left.Total + branch.Right.Total : 0) == 0))
            missing.Add("교통량이 없습니다. 교통량·기타 탭에서 한 개 이상의 방향에 교통량을 입력하세요.");
        if (pedestrianMinimum.Checked && input.Stages.Any(stage => stage.MinimumGreen == 0) &&
            !input.Approaches.Any(approach => approach.CrosswalkMetres > 0))
            missing.Add("횡단보도 길이가 없어 보행 최소녹색을 계산할 수 없습니다. 현시별 최소녹색을 입력하거나 횡단보도 길이를 입력하세요.");
        if (input.Approaches.Where(approach => approach.GreenArrival.HasValue).Select(approach => SignalDrawingMap.DirectionLabel(approach.Direction)).ToArray()
            is { Length: > 0 } arrivals)
            missing.Add($"{string.Join("·", arrivals)} 접근로의 녹색신호 도착률은 조사한 현시에 해당합니다. 도착률을 비워 둔 균일도착 조건에서 실행하세요.");
        if (missing.Count > 0)
        {
            AppMessage.Show(this, missing.Count == 1 ? missing[0] : string.Join("\n\n", missing.Select((text, i) => $"{i + 1}. {text}")),
                "신호 최적화", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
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
        using var dialog = BuildTimingComparison(input, SignalAnalysis.Optimize(input));
        DesktopTheme.Apply(dialog);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Tag is not SignalTimingResult timing) return;
        CommitOptimizedTiming(input, timing.Input, timing.Candidate);
    }, "신호 최적화");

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
        timingEntry = null;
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

    private Form BuildTimingComparison(SignalInput input, SignalTimingResult timing)
    {
        var dialog = OptimizationForm("신호 최적화 · 현시 비교", new Size(872, 568), new Size(744, 536));
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(16) };
        content.ColumnStyles.Add(new(SizeType.Percent, 100));
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.Percent, 100));
        content.RowStyles.Add(new(SizeType.AutoSize));
        var searchOptions = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 5 };
        for (var i = 0; i < searchOptions.ColumnCount; i++) searchOptions.ColumnStyles.Add(new(SizeType.AutoSize));
        content.Controls.Add(new RoundedGroupBox
        {
            Text = "최적화 조건", Dock = DockStyle.Top, AutoSize = true,
            Padding = new Padding(16, 4, 16, 4), Controls = { searchOptions },
        });
        var changeCycle = new ToggleSwitch { Boxed = true, Name = "changeCycle", AccessibleName = "검토 주기 지정", AutoSize = true, Anchor = AnchorStyles.Left };
        var restrict = new ToggleSwitch { Boxed = true, Name = "limitApproachDelay", AccessibleName = "접근로별 지체 증가 제한", AutoSize = true, Anchor = AnchorStyles.Left };
        var requestedCycle = new OptimizationNumber { Name = "requestedCycle", AccessibleName = "검토 주기 (초)",
            Value = (decimal)input.Cycle, Enabled = false };
        var maximum = new OptimizationNumber { Name = "maxApproachDelayIncrease", AccessibleName = "공통 지체 증가 한도 (초/대)",
            Value = 5m, Enabled = false };
        var cycleCommands = OptimizationBar();
        var limitCommands = OptimizationBar();
        void AddOption(int row, ToggleSwitch toggle, string label, string detail, OptimizationNumber number, string unit, FlowLayoutPanel commands)
        {
            toggle.Text = label;
            toggle.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            searchOptions.Controls.Add(toggle, 0, row);
            toggle.TabIndex = row * 3;
            number.Frame.TabIndex = row * 3 + 1;
            commands.TabIndex = row * 3 + 2;
            searchOptions.Controls.Add(OptimizationLabel(detail), 1, row);
            searchOptions.Controls.Add(number.Frame, 2, row);
            searchOptions.Controls.Add(OptimizationLabel(unit), 3, row);
            searchOptions.Controls.Add(commands, 4, row);
        }
        AddOption(0, changeCycle, "검토 주기 지정", "", requestedCycle, "초", cycleCommands);
        AddOption(1, restrict, "접근로별 지체 증가 제한", "공통 한도", maximum, "초/대", limitCommands);
        var summary = AnalysisResultTable.Card("교차로 비교", ["평균접근지체 (초/대)", "증감 (초/대)", "서비스수준", "신호 주기 (초)"],
            [["", "", "", ""]]);
        content.Controls.Add(summary);
        var summaryValues = summary.Controls.OfType<DataGridView>().Single().Rows[0];

        var approachDetail = AnalysisResultTable.Card("접근로별 평균접근지체", ["접근로", "교통량 (대/시)", "현재 (초/대)", "최적화안 (초/대)",
            "증감 (초/대)", "서비스수준", "개별 한도 (초/대)"], timing.Original.Approaches.Select(before =>
                new[] { ApproachName(before), Volume(before.Volume), ResultNumber.Format(before.Delay, 1, ResultMeasure.LowerInclusive), "", "", "", "" }).ToArray());
        var approachGrid = approachDetail.Controls.OfType<DataGridView>().Single();
        foreach (var table in new[] { summaryValues.DataGridView!, approachGrid })
        {
            if (table is PresentationGrid presentation) presentation.HideIdleSelection = true;
            dialog.Shown += (_, _) => { table.CurrentCell = null; table.ClearSelection(); };
        }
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
        approachGrid.Name = "optimizationApproaches";
        approachGrid.Dock = DockStyle.Fill;
        approachGrid.ScrollBars = ScrollBars.Both;
        approachDetail.AutoSize = false;
        approachDetail.Dock = DockStyle.Fill;
        var approachPane = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        approachPane.ColumnStyles.Add(new(SizeType.Percent, 100));
        approachPane.RowStyles.Add(new(SizeType.AutoSize));
        approachPane.RowStyles.Add(new(SizeType.Percent, 100));
        approachPane.Controls.Add(individualNote, 0, 0);
        approachPane.Controls.Add(approachDetail, 0, 1);
        content.Controls.Add(approachPane);
        var editIndividuals = new LinkLabel { Name = "editApproachLimits", Text = "개별 한도 입력", AutoSize = true,
            Visible = false, Margin = new Padding(8, 8, 4, 4) };
        editIndividuals.LinkClicked += (_, _) =>
        {
            approachGrid.CurrentCell = approachGrid[individualColumn.Index, 0];
            approachGrid.Focus();
        };
        limitCommands.Controls.Add(editIndividuals);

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
        var buttons = OptimizationBar();
        buttons.FlowDirection = FlowDirection.RightToLeft;
        dialog.CancelButton = OptimizationButton(buttons, "닫기", () => dialog.DialogResult = DialogResult.Cancel);
        var apply = OptimizationButton(buttons, "최적화 신호 적용", main: true);
        apply.Click += (_, _) =>
        {
            if (!approachGrid.EndEdit() || ReadSettings(out var cycle, out var entered, out var individuals) is not null ||
                HasNewSettings(cycle, entered, individuals) || ReferenceEquals(input, timing.Input)) return;
            dialog.Tag = timing;
            dialog.DialogResult = DialogResult.OK;
        };
        var comparisonStatus = Note("");
        comparisonStatus.Name = "timingComparisonStatus";
        comparisonStatus.MaximumSize = new Size(680, 0);
        var footer = Stack();
        footer.Controls.Add(comparisonStatus);
        footer.Controls.Add(buttons);
        content.Controls.Add(footer);
        dialog.Controls.Add(content);
        FitOptimizationWindow(dialog, searchOptions, buttons);

        var recalculate = OptimizationButton(cycleCommands, "다시 계산");
        var rangeSearch = OptimizationButton(cycleCommands, "주기 범위 검색");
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
                DelayDifference(timing.Original.Delay, candidateDelay),
                CompareLos(timing.Original.Los, available ? timing.Candidate.Los : null), cycleText);
            for (var i = 0; i < timing.Original.Approaches.Count; i++)
            {
                var before = timing.Original.Approaches[i];
                var after = timing.Candidate.Approaches.Single(a => a.Direction == before.Direction);
                var delay = available ? after.Delay : null;
                approachGrid[3, i].Value = ResultNumber.Format(delay, 1, ResultMeasure.LowerInclusive);
                approachGrid[4, i].Value = DelayDifference(before.Delay, delay);
                approachGrid[5, i].Value = CompareLos(before.Los, available ? after.Los : null);
            }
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
        return dialog;
    }

    private static Form BuildCycleSearch(SignalInput input, double? limit, IReadOnlyDictionary<SignalDirection, double> individuals)
    {
        var dialog = OptimizationForm("신호 최적화 · 주기 범위 검색", new Size(936, 736), new Size(712, 464));
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(16) };
        content.ColumnStyles.Add(new(SizeType.Percent, 100));
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.Percent, 100));
        var detailRow = new RowStyle(SizeType.Absolute, 0);
        content.RowStyles.Add(detailRow);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.ColumnStyles.Add(new(SizeType.Percent, 100));
        layout.RowStyles.Add(new(SizeType.Percent, 100));
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.RowStyles.Add(new(SizeType.Absolute, OptimizationControlHeight + 16));
        content.Margin = Padding.Empty;
        layout.Controls.Add(content, 0, 0);
        dialog.Controls.Add(layout);

        var settings = OptimizationBar();
        settings.WrapContents = true;
        content.Controls.Add(settings);
        NumericUpDown Seconds(string name, string label, decimal value)
        {
            var box = new OptimizationNumber(80) { Name = name, AccessibleName = $"{label} (초)", Value = value };
            settings.Controls.AddRange([OptimizationLabel(label), box.Frame, OptimizationLabel("초")]);
            return box;
        }
        var (minimum, maximum) = SignalAnalysis.OptimizationCycleBounds(input);
        var first = Seconds("firstCycle", "시작", (decimal)Math.Ceiling(Math.Max(minimum, input.Cycle - 15) * 10) / 10);
        var last = Seconds("lastCycle", "끝", (decimal)Math.Floor(Math.Min(maximum, input.Cycle + 15) * 10) / 10);
        var interval = Seconds("cycleInterval", "간격", 5m);
        var search = OptimizationButton(settings, "검색");
        CancellationTokenSource? running = null;
        var stop = OptimizationButton(settings, "중지", () => running?.Cancel());
        stop.Enabled = false;
        var indicator = new ProgressBar
        {
            Width = 88, Height = 8, Visible = false, Margin = new Padding(8, 8, 0, 0),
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
        content.Controls.Add(Note($"현재 {F(input.Cycle)}초 · 최소 검토 주기 {minimum:0.######}초 · {limitText}"));

        var grid = AnalysisResultTable.Grid(["주기 (초)", "평균접근지체 (초/대)", "현재 대비 (초/대)", "서비스수준", "검토 결과",
            "고정 대비 (초/대)"], []);
        grid.Name = "cycleTrials";
        grid.MinimumSize = Size.Empty;
        grid.Dock = DockStyle.Fill;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        var statusColumn = grid.Columns[4];
        for (var index = 0; index < grid.Columns.Count; index++)
            grid.Columns[index].AutoSizeMode = index == 4 ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.AllCells;
        grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
        foreach (DataGridViewColumn column in grid.Columns.Cast<DataGridViewColumn>().Take(3))
            column.MinimumWidth = TextRenderer.MeasureText(column.HeaderText, grid.ColumnHeadersDefaultCellStyle.Font ?? grid.Font).Width + DesktopTheme.Px(grid, 24);
        statusColumn.MinimumWidth = 96;
        grid.Columns[3].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
        void FitLosHeader() => grid.Columns[3].Width = Math.Max(DesktopTheme.Px(grid, 104),
            TextRenderer.MeasureText("서비스수준", grid.ColumnHeadersDefaultCellStyle.Font ?? grid.Font).Width + DesktopTheme.Px(grid, 24));
        grid.DpiChangedAfterParent += (_, _) => FitLosHeader();
        dialog.Shown += (_, _) => FitLosHeader();
        var referenceColumn = grid.Columns[^1];
        referenceColumn.Visible = false;
        referenceColumn.ToolTipText = "각 후보의 평균접근지체에서 고정 후보의 평균접근지체를 뺀 값입니다.";
        var empty = OptimizationLabel("주기 범위를 정하고 검색을 누르세요.");
        empty.AutoSize = false;
        empty.AutoEllipsis = true;
        empty.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        empty.Height = OptimizationControlHeight;
        empty.TextAlign = ContentAlignment.MiddleCenter;
        empty.TabStop = false;
        var trialPane = new Panel { Dock = DockStyle.Fill, Controls = { grid, empty } };
        empty.BringToFront();
        void PlaceInstructions()
        {
            empty.BackColor = grid.BackgroundColor;
            empty.SetBounds(0, grid.ColumnHeadersHeight + DesktopTheme.Px(grid, 4), trialPane.ClientSize.Width,
                DesktopTheme.Px(grid, OptimizationControlHeight));
        }
        trialPane.SizeChanged += (_, _) => PlaceInstructions();
        grid.ColumnHeadersHeightChanged += (_, _) => PlaceInstructions();
        dialog.Shown += (_, _) => PlaceInstructions();
        content.Controls.Add(trialPane);
        var approachTable = AnalysisResultTable.Card("선택 주기의 접근로별 지체 (초/대)",
            ["접근로", "현재", "후보", "증감", "적용 한도", "한도 여유", "고정 후보", "고정 대비"],
            input.Approaches.Select(_ => new[] { "", "", "", "", "", "", "", "" }).ToArray());
        var approachGrid = approachTable.Controls.OfType<DataGridView>().Single();
        approachTable.AutoSize = false;
        approachTable.Dock = DockStyle.Fill;
        approachGrid.Dock = DockStyle.Fill;
        approachGrid.Name = "cycleApproaches";
        approachGrid.ScrollBars = ScrollBars.Both;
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
        var referenceChart = new SignalTimeline { Name = "cycleReferenceTimeline", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 4) };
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
                ? phaseGrid.ColumnHeadersHeight + phaseGrid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + DesktopTheme.Px(details, 40)
                : approachGrid.ColumnHeadersHeight + approachGrid.Rows.GetRowsHeight(DataGridViewElementStates.Visible)
                    + DesktopTheme.Px(details, 56) + SystemInformation.HorizontalScrollBarHeight;
            if (details.SelectedTab == chartTab) needed = referenceChart.ContentHeight + selectedChart.ContentHeight + DesktopTheme.Px(details, 40);
            var available = Math.Max(0, content.ClientSize.Height - content.Padding.Bottom - trialPane.Top - trialPane.Margin.Vertical - details.Margin.Vertical);
            var trialMinimum = Math.Max(DesktopTheme.Px(grid, 88),
                grid.ColumnHeadersHeight + grid.RowTemplate.Height + SystemInformation.HorizontalScrollBarHeight);
            var detailMinimum = DesktopTheme.Px(details, 112);
            var height = details.Visible ? Math.Min(Math.Max(needed, detailMinimum), Math.Max(0, available - trialMinimum)) : 0;
            if (detailRow.Height != height) detailRow.Height = height;
        }
        content.SizeChanged += (_, _) => FitDetails();
        trialPane.LocationChanged += (_, _) => FitDetails();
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
        status.AutoSize = false;
        status.AutoEllipsis = true;
        status.Dock = DockStyle.Top;
        status.Height = Math.Max(OptimizationControlHeight, status.Font.Height + status.Padding.Vertical);
        status.Margin = new Padding(8, 0, 8, 0);
        layout.Controls.Add(status, 0, 1);
        var footer = new TableLayoutPanel
        {
            Name = "cycleFooter", Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            Margin = Padding.Empty, Padding = new Padding(16, 0, 16, 8),
        };
        footer.ColumnStyles.Add(new(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new(SizeType.AutoSize));
        footer.RowStyles.Add(new(SizeType.Percent, 100));
        var buttons = OptimizationBar();
        buttons.Dock = DockStyle.Fill;
        buttons.AutoSize = false;
        footer.Controls.Add(buttons, 0, 0);
        layout.Controls.Add(footer, 0, 2);

        SignalCycleTrial? reference = null;
        SignalCycleTrial? Selected() => grid.CurrentRow?.Tag as SignalCycleTrial;
        var compare = OptimizationButton(buttons, "선택 주기 비교", () =>
        {
            var trial = Selected();
            if (running is not null || !CanCompareCycle(trial)) return;
            dialog.Tag = trial;
            dialog.DialogResult = DialogResult.OK;
        });
        compare.Enabled = false;
        var pin = OptimizationButton(buttons, "기준 후보 고정");
        var unpin = OptimizationButton(buttons, "고정 해제");
        pin.Enabled = unpin.Enabled = false;
        var close = new RoundedButton
        {
            Text = "닫기", AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(4, 4, 4, 4),
            MinimumSize = new Size(80, OptimizationControlHeight), MaximumSize = new Size(0, OptimizationControlHeight),
        };
        close.Click += (_, _) => dialog.DialogResult = DialogResult.Cancel;
        footer.Controls.Add(close, 1, 0);
        dialog.CancelButton = close;
        FitOptimizationWindow(dialog, settings, footer, stop);
        void FitFooter()
        {
            var height = DesktopTheme.Px(footer, OptimizationControlHeight);
            var gap = DesktopTheme.Px(footer, 4);
            footer.Padding = new Padding(4 * gap, 0, 4 * gap, 2 * gap);
            foreach (var button in new[] { compare, pin, unpin, close })
            {
                button.Margin = new Padding(gap);
                button.MaximumSize = new Size(0, height);
                button.MinimumSize = new Size(button == close ? DesktopTheme.Px(footer, 80) : 0, height);
            }
            layout.RowStyles[2].Height = height + 2 * gap + footer.Padding.Vertical;
        }
        dialog.Shown += (_, _) => FitFooter();
        dialog.DpiChanged += (_, _) => dialog.BeginInvoke((Action)FitFooter);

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
                row.Cells[referenceColumn.Index].Value = DelayDifference(reference?.Timing.Candidate.Delay, delay);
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
                if (FiniteDelayChange(ShownDelay(before.Delay), ShownDelay(after?.Delay)) is double increase && increase > largestIncrease && ResultTenths(increase) > 0)
                {
                    largestIncrease = increase;
                    mostAffected = before;
                }
                double? headroom = cap is double applied && difference is double change ? Math.Max(0, applied - change) : null;
                approachGrid.Rows[i].SetValues(ApproachName(before), ResultNumber.Format(before.Delay, 1, ResultMeasure.LowerInclusive), ResultNumber.Format(after?.Delay, 1, ResultMeasure.LowerInclusive),
                    DelayDifference(before.Delay, after?.Delay), cap is double allowed ? F(allowed) : "미설정", Display(headroom),
                    ResultNumber.Format(referenceDelay, 1, ResultMeasure.LowerInclusive), DelayDifference(referenceDelay, after?.Delay));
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
                empty.Visible = true;
            };
        search.Click += async (_, _) =>
        {
            if (!ReadSeconds(first, out var start) || !ReadSeconds(last, out var end) || !ReadSeconds(interval, out var step))
            {
                status.Text = "시작, 끝, 간격은 소수점 첫째 자리까지 입력하세요.";
                return;
            }
            empty.Visible = false;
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
                    var index = grid.Rows.Add(trial.Cycle.ToString("0.#"), comparable ? ResultNumber.Format(after.Delay, 1, ResultMeasure.LowerInclusive) : "—",
                        DelayDifference(trial.Timing.Original.Delay, comparable ? after.Delay : null),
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

    private const int OptimizationControlHeight = 32;

    private static Form OptimizationForm(string title, Size size, Size minimum)
    {
        var dialog = new Form
        {
            Text = title, Icon = Program.AppIcon, ClientSize = size, MinimumSize = minimum,
            AutoScaleDimensions = new SizeF(96, 96), AutoScaleMode = AutoScaleMode.Dpi,
            StartPosition = FormStartPosition.CenterParent, MinimizeBox = false,
        };
        return dialog;
    }

    private static void FitOptimizationWindow(Form dialog, Control options, Control actions, Button? lastInputButton = null)
    {
        void Fit()
        {
            var area = Screen.FromControl(dialog).WorkingArea;
            var inset = DesktopTheme.Px(dialog, 32);
            // Ignore docked containers, progress indicators and status text when measuring the rows.
            var range = lastInputButton is not null;
            var inputWidth = range
                ? options.Controls.Cast<Control>().Take(options.Controls.GetChildIndex(lastInputButton!) + 1).Sum(c => c.Width + c.Margin.Horizontal)
                : options.GetPreferredSize(Size.Empty).Width + inset;
            var buttonWidth = DesktopTheme.Descendants(actions).OfType<Button>()
                .Sum(button => button.PreferredSize.Width + button.Margin.Horizontal);
            var chrome = dialog.Size - dialog.ClientSize;
            var requiredWidth = Math.Max(inputWidth, buttonWidth) + inset;
            var requiredHeight = options.Height + actions.Height + DesktopTheme.Px(dialog, 240);
            var limit = range ? dialog.LogicalToDeviceUnits(new Size(710, 460)) : area.Size;
            var minimum = dialog.LogicalToDeviceUnits(range ? new Size(712, 464) : new Size(744, 536));
            dialog.MinimumSize = new Size(
                Math.Min(area.Width, Math.Max(minimum.Width, Math.Min(limit.Width, requiredWidth) + chrome.Width)),
                Math.Min(area.Height, Math.Max(minimum.Height, Math.Min(limit.Height, requiredHeight) + chrome.Height)));
            dialog.Size = new Size(Math.Min(dialog.Width, area.Width), Math.Min(dialog.Height, area.Height));
            dialog.Location = new Point(Math.Clamp(dialog.Left, area.Left, Math.Max(area.Left, area.Right - dialog.Width)),
                Math.Clamp(dialog.Top, area.Top, Math.Max(area.Top, area.Bottom - dialog.Height)));
        }
        dialog.Shown += (_, _) => Fit();
        dialog.DpiChanged += (_, _) => dialog.BeginInvoke((Action)Fit);
    }

    private static FlowLayoutPanel OptimizationBar() => new()
    {
        AutoSize = true, Dock = DockStyle.Top, WrapContents = false, Margin = Padding.Empty,
    };

    private static Label OptimizationLabel(string text) => new()
    {
        AutoSize = true, Text = text, MinimumSize = new Size(0, OptimizationControlHeight),
        TextAlign = ContentAlignment.MiddleLeft, Anchor = AnchorStyles.Left, Margin = new Padding(4, 4, 4, 4),
    };

    private static RoundedButton OptimizationButton(FlowLayoutPanel parent, string text, Action? click = null, bool main = false)
    {
        RoundedButton button = main ? new AccentButton() : new RoundedButton();
        button.Text = text;
        button.AutoSize = true;
        button.MinimumSize = new Size(0, OptimizationControlHeight);
        button.MaximumSize = new Size(0, OptimizationControlHeight);
        button.Margin = new Padding(4, 4, 4, 4);
        if (click is not null) button.Click += (_, _) => click();
        parent.Controls.Add(button);
        return button;
    }

    private sealed class OptimizationNumber : NumericUpDown
    {
        internal Panel Frame { get; }

        internal OptimizationNumber(int width = 88)
        {
            AutoSize = false;
            DecimalPlaces = 1;
            Increment = 1;
            Maximum = decimal.MaxValue;
            TextAlign = HorizontalAlignment.Right;
            if (DesktopTheme.CustomColors)
            {
                BorderStyle = BorderStyle.None;
                foreach (var child in Controls.Cast<Control>().Where(child => child is not TextBoxBase).ToArray())
                {
                    Controls.Remove(child);
                    Disposed += (_, _) => child.Dispose();
                }
                var edit = Controls.OfType<TextBoxBase>().Single();
                Rectangle? clipped = null;
                void ClipToEdit()
                {
                    if (clipped == edit.Bounds) return;
                    clipped = edit.Bounds;
                    var previous = Region;
                    Region = new Region(edit.Bounds);
                    previous?.Dispose();
                }
                // The frame paints the space outside the edit, including the old native spinner gutter.
                edit.SizeChanged += (_, _) => ClipToEdit();
                edit.LocationChanged += (_, _) => ClipToEdit();
                ClipToEdit();
            }

            Frame = new Panel
            {
                Width = width, Height = OptimizationControlHeight, Margin = new Padding(4, 4, 4, 4),
                Anchor = AnchorStyles.Left, TabStop = false, Controls = { this },
            };
            void FitWidth()
            {
                var target = DesktopTheme.Px(Frame, OptimizationControlHeight);
                if (Frame.Height != target) Frame.Height = target;
                var sample = TextRenderer.MeasureText("115.0", Font).Width;
                var gutter = Math.Max(0, Width - Controls.OfType<TextBoxBase>().Single().Width);
                Frame.Width = Math.Max(DesktopTheme.Px(Frame, width), sample + DesktopTheme.Px(Frame, 24) +
                    Math.Max(gutter, DesktopTheme.Px(Frame, 24)));
            }
            Frame.HandleCreated += (_, _) => FitWidth();
            Frame.DpiChangedAfterParent += (_, _) => FitWidth();
            Frame.FontChanged += (_, _) => FitWidth();
            Frame.VisibleChanged += (_, _) => { if (Frame.Visible) FitWidth(); };
            Frame.Layout += (_, _) =>
            {
                var inset = DesktopTheme.Px(Frame, 8);
                var height = Math.Min(PreferredHeight, Frame.ClientSize.Height);
                var edit = Controls.OfType<TextBoxBase>().Single();
                var textHeight = TextRenderer.MeasureText(edit.Text.Length == 0 ? "0" : edit.Text, edit.Font,
                    Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Height;
                var top = Math.Clamp((Frame.ClientSize.Height - textHeight + 1) / 2 - edit.Top,
                    0, Math.Max(0, Frame.ClientSize.Height - height));
                SetBounds(inset, top, Math.Max(1, Frame.ClientSize.Width - 2 * inset), height);
            };
            Frame.Paint += (_, e) =>
            {
                if (!DesktopTheme.CustomColors) return;
                var stroke = !Enabled ? DesktopTheme.DisabledBorder : ContainsFocus ? DesktopTheme.Accent : DesktopTheme.InputBorder;
                DesktopTheme.Round(e.Graphics, Rectangle.Inflate(Frame.ClientRectangle, -1, -1),
                    DesktopTheme.Px(Frame, DesktopTheme.Radius), BackColor, stroke);
                if (!Enabled)
                {
                    var textArea = Rectangle.Inflate(Frame.ClientRectangle, -DesktopTheme.Px(Frame, 8), 0);
                    TextRenderer.DrawText(e.Graphics, Text, Font, textArea, DesktopTheme.DisabledText,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                        TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                }
            };
            TextChanged += (_, _) => Frame.Invalidate();
            Enter += (_, _) => Frame.Invalidate();
            Leave += (_, _) => Frame.Invalidate();
            UpdateFill();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            UpdateFill();
            if (Frame is null) return;
            // A disabled native edit can paint its own white gutter. Present the same value in
            // the frame until the editor is enabled again, and repaint the full field at the switch.
            if (DesktopTheme.CustomColors)
            {
                Frame.AccessibleName = Enabled ? null : $"{AccessibleName}: {Text}";
                Frame.AccessibleRole = Enabled ? AccessibleRole.Default : AccessibleRole.StaticText;
                Visible = Enabled;
            }
            Frame.Refresh();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateFill();
        }

        private void UpdateFill()
        {
            BackColor = !DesktopTheme.CustomColors
                ? Enabled ? SystemColors.Window : SystemColors.Control
                : Enabled ? DesktopTheme.Surface : DesktopTheme.DisabledFill;
            foreach (Control child in Controls) child.BackColor = BackColor;
        }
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

    private static double? ShownDelay(double? value) => value is double n && double.IsFinite(n)
        ? ResultNumber.Quantize(n, 1, ResultMeasure.LowerInclusive) : value;

    private static string DelayDifference(double? before, double? after) =>
        DisplayDifference(ShownDelay(before), ShownDelay(after));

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
