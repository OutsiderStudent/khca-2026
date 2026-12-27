using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class WeavingWindow : Form, IFacilityTableDocument, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => TableTitle ?? (name.Text);
    bool IAnalysisDocument.IsDirty => dirty || tables.Pending;

    private readonly AnalysisWindows windows;
    private readonly TextBox name = new() { MaxLength = 300 };
    private readonly ComboBox facility = Select("본선–연결로", "연결로–연결로"), mode = Select("운영분석", "길이 설계");
    private readonly ComboBox speed = Select("80", "100", "120"), target = Select("A", "B", "C", "D", "E");
    private readonly ComboBox mainUp = Select("2", "3", "4", "5"), mainDown = Select("2", "3", "4", "5");
    private readonly ComboBox rampUp = Select("1", "2"), rampDown = Select("1", "2");
    private readonly ComboBox rampOneLanes = Select("1", "2"), rampTwoLanes = Select("1", "2");
    private readonly ToggleSwitch observed = new() { Text = "관측값 사용", AutoSize = true };
    private readonly CheckBox mainKhcsUse = new() { Text = "사용으로 기록", AutoSize = true };
    private readonly TextBox mainKhcsSpeed = new() { Width = 100 };
    private readonly CheckBox explicitPassenger = new() { Text = "직접 입력", AutoSize = true };
    private readonly NumericUpDown length = Num(0, 5000, compact: true);
    private readonly NumericUpDown minimum = DesignLength(), maximum = DesignLength(), step = DesignLength();
    private readonly NumericUpDown grade = PrecisionNumber(100), gradeLength = Num(0, 100000, compact: true),
        phf = PrecisionNumber(decimal.MaxValue, .01m);
    private readonly NumericUpDown width = Num(2.75m, 10, compact: true), shoulder = Num(0, 100, compact: true);
    private readonly NumericUpDown passenger = PrecisionNumber(100), light = PrecisionNumber(100),
        middle = PrecisionNumber(100), heavy = PrecisionNumber(100);
    private readonly NumericUpDown through = Num(0, 1000000, 0), entry = Num(0, 1000000, 0), exit = Num(0, 1000000, 0),
        rampThrough = Num(0, 1000000, 0), rampOne = Num(0, 1000000, 0), rampTwo = Num(0, 1000000, 0);
    private readonly TextBox observedSpeed = new() { Width = 100 };
    private readonly NumericUpDown weavingSpeed = Num(0, 150), nonweavingSpeed = Num(0, 150);
    private readonly Label geometry = new() { AutoSize = true, Padding = new Padding(8, 0, 0, 5) };
    private readonly SectionTabs tabs = new() { Dock = DockStyle.Fill };
    private readonly DataGridView trials = AnalysisResultTable.StackedGrid(hoverOnly: true), detail = AnalysisResultTable.StackedGrid(hoverOnly: true);
    private readonly Label notice = new() { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(5) };
    private readonly Label comparison = new()
    {
        AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(7), Visible = false,
        AccessibleName = "KHCS 베타 비교",
    };
    private readonly ToolStripStatusLabel status = new();
    private readonly ToolStripButton export = new("결과 CSV") { Enabled = false };
    private readonly WeavingSketch sketch;
    private Panel inputCards = null!;
    private WeavingResult? result;

    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() =>
        FacilityAnalysisSheets.Weaving(result ?? throw new InvalidDataException("엇갈림구간 분석을 먼저 실행하세요."));
    private string? path;
    private FacilityResultView resultView = null!;
    private int analysisGeneration;
    private bool loading, dirty;

    public WeavingWindow(AnalysisWindows windows, string? startupPath)
    {
        this.windows = windows;
        ClientSize = new Size(1070, 740);
        MinimumSize = new Size(870, 650);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        var run = AnalysisRunButton.For(this, () => analysisGeneration, GuardAnalysis,
            ReadAnalysisInput, Calculate, ShowResult, useF5: true, table: () => tables.Active);
        KeyDown += (_, e) => { if (e.KeyCode == Keys.F5) { run.PerformClick(); e.SuppressKeyPress = true; } };
        FormClosing += (_, e) => e.Cancel = !ConfirmLeave();
        AllowDrop = true;
        DragEnter += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files &&
                Path.GetExtension(files[0]).ToLowerInvariant() is ".khca26" or ".khcm26" or ".khcs") e.Effect = DragDropEffects.Copy;
        };
        DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files) Open(files[0]);
        };

        var samples = AnalysisToolbarRenderer.HandbookExamples();
        foreach (var n in Enumerable.Range(1, 3))
        {
            var sample = WeavingExamples.Load(n);
            samples.DropDownItems.Add(sample.Name, null, (_, _) => { if (ConfirmLeave()) OpenDetail(sample, null); });
        }
        var toolbar = new ToolStrip { Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden };
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(run);
        toolbar.Items.AddRange([Button("새 분석", () => { if (ConfirmLeave()) NewTable(); }),
            Button("파일 열기", () => Open()), Button("저장", () => Save()), Button("다른 이름으로 저장", () => Save(true)),
            Button(Program.ConvertKhcsCommand, () => Guard(() =>
            {
                var input = tables.Active is null ? ReadValidatedInput() : tables.Exchange<WeavingInput>();
                if (Program.ExportKhcs(this, path, file => WeavingFiles.WriteOfficial(file, input)))
                    SetStatus("KHCS 파일 변환 완료");
            })),
            new ToolStripSeparator(), samples, run, export]);
        export.Click += (_, _) => Export();

        sketch = new WeavingSketch(ReadInput) { Dock = DockStyle.Fill, Height = 155 };
        var input = new TabPage("상세 입력") { Controls = { Scrolling(BuildInput()) } };
        resultView = new FacilityResultView(() => Scrolling(BuildOutput()), notice, trials, detail, comparison);
        var output = new TabPage("분석 결과") { Controls = { resultView } };
        SectionTableView.PrepareDetailPage(input);
        tabs.AddPages(tables.Page, input, output);
        InitTable();
        var bar = new StatusStrip();
        bar.Items.Add(status);
        Controls.Add(FacilityInputLayout.View("고속도로 엇갈림구간", 4, resultView.WithTabCommand(tabs)));
        Controls.Add(toolbar);
        Controls.Add(bar);

        foreach (var value in new[] { length, minimum, maximum, step, grade, gradeLength, phf, width, shoulder, passenger, light, middle, heavy,
            through, entry, exit, rampThrough, rampOne, rampTwo, weavingSpeed, nonweavingSpeed })
            value.ValueChanged += (_, _) => Changed();
        foreach (var combo in new[] { facility, mode, speed, target, mainUp, mainDown, rampUp, rampDown, rampOneLanes, rampTwoLanes })
            combo.SelectedIndexChanged += (_, _) => Changed();
        observed.CheckedChanged += (_, _) => Changed();
        observedSpeed.TextChanged += (_, _) => Changed();
        mainKhcsUse.CheckedChanged += (_, _) => Changed();
        mainKhcsSpeed.TextChanged += (_, _) => Changed();
        explicitPassenger.CheckedChanged += (_, _) => Changed();
        name.TextChanged += (_, _) => Changed();

        FacilityDetails.InCard("weaving", "length", step);
        FacilityDetails.InCard("weaving", "geometry", width, shoulder, grade, gradeLength);
        FacilityDetails.InCard("weaving", "traffic", explicitPassenger, passenger, mainKhcsSpeed, mainKhcsUse);
        NewTable();
        FacilityInputLayout.RegisterNumericDefaults(this);
        DefaultHints.RecordField(phf);
        if (startupPath is not null) Shown += (_, _) => Open(startupPath);
    }

    private Control BuildInput()
    {
        var content = Stack();
        var fields = Columns(3);
        fields.Controls.Add(Fields("구간 및 분석 조건", ("구간명", name), ("시설 유형", facility), ("분석 유형", mode),
            ("설계속도 (km/h)", speed), ("엇갈림 길이 (m)", length), ("최소 검토 길이 (m)", minimum),
            ("최대 검토 길이 (m)", maximum), ("검토 간격 (m)", step), ("목표 서비스수준", target)));
        fields.Controls.Add(Fields("차로 및 교통 조건", ("본선 상류 차로", mainUp), ("본선 하류 차로", mainDown),
            ("합류 연결로 차로", rampUp), ("분류 연결로 차로", rampDown),
            ("연결로 1 차로 수", rampOneLanes), ("연결로 2 차로 수", rampTwoLanes),
            ("차로폭 (m)", width), ("길어깨측 여유 (m)", shoulder),
            ("오르막 종단경사 (%)", grade), ("경사구간 길이 (m)", gradeLength), ("첨두시간계수 PHF", phf),
            ("소형 중차량 (%)", light), ("중형 중차량 (%)", middle), ("대형 중차량 (%)", heavy)));
        fields.Controls.Add(Fields("방향별 교통량·속도", ("본선 통과 MT (대/시)", through),
            ("연결로 → 본선 MI (대/시)", entry), ("본선 → 연결로 MO (대/시)", exit),
            ("연결로 통과 RT (대/시)", rampThrough), ("연결로 1 R1 (대/시)", rampOne), ("연결로 2 R2 (대/시)", rampTwo),
            ("현장 관측속도", observed), ("공간평균속도 (km/h)", observedSpeed), ("엇갈림 속도 (km/h, 0이면 미입력)", weavingSpeed),
            ("비엇갈림 속도 (km/h, 0이면 미입력)", nonweavingSpeed),
            ("승용차 구성비 지정", explicitPassenger), ("승용차 (%)", passenger),
            ("KHCS 단일 속도 (km/h, 교환용)", mainKhcsSpeed), ("KHCS 속도 사용 여부", mainKhcsUse)));
        content.Controls.Add(FacilityInputLayout.DiagramCard(sketch));
        inputCards = FacilityInputLayout.CardFlow(fields.Controls.Cast<Control>().ToArray());
        content.Controls.Add(inputCards);
        content.Controls.Add(geometry);
        fields.Dispose();
        return content;
    }

    private Control BuildOutput()
    {
        var content = Stack();
        foreach (var label in new[] { "검토 길이 (m)", "밀도 (승용차/km/차로)", "LOS", "용량 (승용차/시)", WeavingFieldSheet.DemandCapacityRatio, "목표 판정" })
            trials.Columns.Add($"c{trials.Columns.Count}", label);
        var verdict = trials.Columns[^1];
        verdict.FillWeight = 165;
        verdict.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        trials.RowHeightChanged += (_, _) => Fit(trials);
        trials.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        foreach (var label in new[] { "산정 항목", "값", "단위·근거" })
            detail.Columns.Add($"c{detail.Columns.Count}", label);
        detail.Columns[0].FillWeight = 145;
        content.Controls.Add(notice);
        content.Controls.Add(trials);
        content.Controls.Add(detail);
        content.Controls.Add(comparison);
        return content;
    }

    private bool IsRamp => facility.SelectedIndex == 1;
    private bool IsDesign => !IsRamp && mode.SelectedIndex == 1;
    private WeavingInput ReadInput() => new()
    {
        Name = name.Text.Trim(), Facility = (WeavingFacility)facility.SelectedIndex, Mode = (WeavingMode)mode.SelectedIndex,
        MainUp = mainUp.SelectedIndex + 2, MainDown = mainDown.SelectedIndex + 2,
        RampUp = rampUp.SelectedIndex + 1, RampDown = rampDown.SelectedIndex + 1,
        RampOneLanes = rampOneLanes.SelectedIndex + 1, RampTwoLanes = rampTwoLanes.SelectedIndex + 1,
        DesignSpeed = 80 + 20 * speed.SelectedIndex, Length = length.Value, Minimum = minimum.Value, Maximum = maximum.Value,
        Step = step.Value, Target = (HighwayServiceLevel)target.SelectedIndex, LaneWidth = width.Value, Shoulder = shoulder.Value,
        Grade = grade.Value, GradeLength = gradeLength.Value, Phf = phf.Value, Light = light.Value, Middle = middle.Value, Heavy = heavy.Value,
        PassengerPercent = explicitPassenger.Checked ? passenger.Value : null,
        MainThrough = through.Value, Entry = entry.Value, Exit = exit.Value, RampThrough = rampThrough.Value,
        RampOne = rampOne.Value, RampTwo = rampTwo.Value,
        ObservedSpeed = observed.Checked && IsRamp ? ReadRampSpeed() ?? 55 : null,
        InactiveRampSpeed = IsRamp && !observed.Checked && ReadRampSpeed() is decimal saved && saved != 55 ? saved : null,
        RampSpeedBlank = IsRamp && string.IsNullOrWhiteSpace(observedSpeed.Text),
        ObservedWeaving = observed.Checked && !IsRamp && !IsDesign && weavingSpeed.Value > 0 ? weavingSpeed.Value : null,
        ObservedNonweaving = observed.Checked && !IsRamp && !IsDesign && nonweavingSpeed.Value > 0 ? nonweavingSpeed.Value : null,
        MainKhcsSpeed = ReadMainKhcsSpeed(),
    };

    private bool TryReadMainKhcsSpeed(out decimal value) => decimal.TryParse(mainKhcsSpeed.Text.Trim(),
        NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, out value);

    private decimal? ReadRampSpeed() => decimal.TryParse(observedSpeed.Text.Trim(), NumberStyles.AllowDecimalPoint,
        CultureInfo.CurrentCulture, out var value) ? value : null;

    private WeavingKhcsSpeed? ReadMainKhcsSpeed()
    {
        if (IsRamp) return null;
        decimal? value = TryReadMainKhcsSpeed(out var speed) ? speed : null;
        return mainKhcsUse.Checked || value != 55 ? new(mainKhcsUse.Checked, value) : null;
    }

    private WeavingInput ReadValidatedInput()
    {
        if (IsRamp && !string.IsNullOrWhiteSpace(observedSpeed.Text) &&
            (ReadRampSpeed() is null or < 0 or > 150))
            throw new FacilityInputError("공간평균속도는 0~150 km/h 또는 공란으로 입력하세요.", observedSpeed);
        if (!IsRamp && !string.IsNullOrWhiteSpace(mainKhcsSpeed.Text) && !TryReadMainKhcsSpeed(out _))
            throw new FacilityInputError("KHCS 단일 속도는 0 이상의 숫자 또는 공란으로 입력하세요.", mainKhcsSpeed);
        return ReadInput();
    }

    private void LoadInput(WeavingInput input, string? destination, bool showTable = false)
    {
        loading = true;
        try
        {
            name.Text = input.Name; facility.SelectedIndex = (int)input.Facility; mode.SelectedIndex = (int)input.Mode;
            mainUp.SelectedIndex = input.MainUp - 2; mainDown.SelectedIndex = input.MainDown - 2;
            rampUp.SelectedIndex = input.RampUp - 1; rampDown.SelectedIndex = input.RampDown - 1;
            rampOneLanes.SelectedIndex = input.RampOneLanes - 1; rampTwoLanes.SelectedIndex = input.RampTwoLanes - 1;
            speed.SelectedIndex = (input.DesignSpeed - 80) / 20; target.SelectedIndex = (int)input.Target;
            length.Value = input.Length; minimum.Value = input.Minimum; maximum.Value = input.Maximum; step.Value = input.Step;
            width.Value = input.LaneWidth; shoulder.Value = input.Shoulder; grade.Value = input.Grade; gradeLength.Value = input.GradeLength;
            phf.Value = input.Phf; light.Value = input.Light; middle.Value = input.Middle; heavy.Value = input.Heavy;
            passenger.Value = input.PassengerPercent ?? 100 - input.Light - input.Middle - input.Heavy;
            explicitPassenger.Checked = input.PassengerPercent.HasValue;
            through.Value = input.MainThrough; entry.Value = input.Entry; exit.Value = input.Exit; rampThrough.Value = input.RampThrough;
            rampOne.Value = input.RampOne; rampTwo.Value = input.RampTwo;
            var archive = input.MainKhcsSpeed ?? new WeavingKhcsSpeed(false, 55);
            mainKhcsUse.Checked = archive.Enabled;
            mainKhcsSpeed.Text = archive.Value?.ToString(CultureInfo.CurrentCulture) ?? "";
            observed.Checked = input.IsRampRamp ? input.ObservedSpeed.HasValue : input.ObservedWeaving.HasValue || input.ObservedNonweaving.HasValue;
            observedSpeed.Text = input.RampSpeedBlank ? "" :
                (input.ObservedSpeed ?? input.InactiveRampSpeed ?? 55).ToString(CultureInfo.CurrentCulture);
            weavingSpeed.Value = input.ObservedWeaving ?? 0;
            nonweavingSpeed.Value = input.ObservedNonweaving ?? 0;
        }
        finally { loading = false; }
        path = destination;
        dirty = false;
        ClearResults();
        tabs.Present(showTable);
        RefreshInputs();
        FacilityDetails.AfterLoad(this, destination is not null);
        SetStatus(destination is null ? "분석 조건을 입력하세요." : "파일 열기 완료 · 입력값을 확인하세요.");
    }

    private void Changed()
    {
        if (loading) return;
        dirty = true;
        ClearResults();
        RefreshInputs();
        SetStatus("입력 변경 · F5로 분석");
    }

    private void RefreshInputs()
    {
        RefreshFieldVisibility();
        var model = ReadInput();
        geometry.Text = model.IsRampRamp || model.HasStandardGeometry ? $"분석 유형 {model.TypeLabel} · 총 {model.Lanes}차로" :
            "본선 상·하류와 합류·분류 차로 수를 확인하세요.";
        if (model.IsRampRamp && !model.HasManualRampGeometry)
            geometry.Text = $"입력 {model.RampOneLanes}+{model.RampTwoLanes}차로";
        if (!model.IsRampRamp)
            geometry.Text += "\nKHCS 단일 속도는 파일 교환용입니다. 본선 밀도 산정에는 엇갈림·비엇갈림 속도를 적용합니다.";
        if (model.IsDesign)
            geometry.Text += "\n설계 검토 범위는 150~750m, 검토 간격은 5~100m입니다. 보정된 범위는 분석 결과에 표시합니다.";
        if (model.InactiveRampSpeed is decimal savedRamp)
            geometry.Text += $"\n관측속도 {savedRamp:G} km/h 보관 중 · 미사용 상태에서는 교통량으로 판정합니다.";
        if (model.IsRampRamp && observed.Checked)
            geometry.Text += "\n공란 또는 0은 편람의 교통량 기준을 적용합니다. KHCS 베타는 공란에 55km/h를 적용합니다.";
        sketch.Invalidate();
    }

    private void RefreshFieldVisibility()
    {
        var ramp = IsRamp;
        var design = IsDesign;
        var useObservedSpeed = observed.Checked;
        (Control Field, bool Show)[] visibility =
        [
            (mode, !ramp), (speed, !ramp), (mainUp, !ramp), (mainDown, !ramp), (rampUp, !ramp), (rampDown, !ramp),
            (through, !ramp), (entry, !ramp), (exit, !ramp), (rampThrough, !ramp),
            (minimum, design), (maximum, design), (step, design), (target, design), (width, design), (shoulder, design),
            (rampOne, ramp), (rampTwo, ramp), (rampOneLanes, ramp), (rampTwoLanes, ramp),
            (passenger, explicitPassenger.Checked), (length, !design), (gradeLength, grade.Value >= 2), (observed, !design),
            (observedSpeed, ramp && useObservedSpeed), (weavingSpeed, !ramp && !design && useObservedSpeed),
            (nonweavingSpeed, !ramp && !design && useObservedSpeed), (mainKhcsSpeed, !ramp), (mainKhcsUse, !ramp),
        ];
        inputCards.SuspendLayout();
        try
        {
            foreach (var group in visibility.GroupBy(item => (TableLayoutPanel)item.Field.Parent!))
            {
                group.Key.SuspendLayout();
                try
                {
                    foreach (var (field, show) in group) ShowField(field, show);
                }
                finally { group.Key.ResumeLayout(); }
            }
        }
        finally { inputCards.ResumeLayout(); }
    }

    private void ClearResults()
    {
        analysisGeneration++;
        if (result is not null)
        {
            ClearCards();
            trials.Rows.Clear();
            detail.Rows.Clear();
        }
        result = null;
        export.Enabled = trials.Visible = detail.Visible = notice.Visible = comparison.Visible = false;
    }

    private void ClearCards()
    {
        AnalysisPresentation.Clear(this);
        resultView.Clear();
    }

    private WeavingInput ReadAnalysisInput()
    {
        if (light.Value + middle.Value + heavy.Value > 100)
            throw new FacilityInputError("중차량 구성비의 합은 100% 이하여야 합니다.", new[] { light, middle, heavy }.FirstOrDefault(field => field.ContainsFocus) ?? light);
        if (observed.Checked && !IsRamp && !IsDesign && weavingSpeed.Value == 0 && nonweavingSpeed.Value == 0)
            throw new InvalidDataException("교통량이 있는 엇갈림·비엇갈림 교통류의 관측속도를 입력하세요.");
        return ReadValidatedInput();
    }

    private static WeavingResult Calculate(WeavingInput input) =>
        !input.HasManualPhf ? WeavingAnalysis.CalculateOutsideManualPhf(input) :
        input.IsRampRamp && !input.HasManualRampGeometry ? WeavingAnalysis.CalculateRampBeta(input) :
        WeavingAnalysis.Calculate(input);

    private bool GuardAnalysis(Action action) => Guard(() =>
    {
        try { action(); }
        catch (InvalidDataException error) when (error.Message == "경사구간 길이를 입력하세요.")
        {
            throw new FacilityInputError("경사구간 길이 (m)는 0보다 커야 합니다.", gradeLength);
        }
    });

    private void ShowResult(WeavingResult calculated)
    {
        analysisGeneration++;
        result = calculated;
        var figures = Summary(calculated)
            .Select(item => (item.Unit.Length == 0 ? item.Label : $"{item.Label} ({item.Unit})", item.Value)).ToArray();
        resultView.Present(HighwayReports.Explain(calculated), figures);
        AnalysisPresentation.Publish(this, "2026 도로용량편람",
            Summary(calculated).Select(item => (item.Unit.Length == 0 ? item.Label : $"{item.Label} ({item.Unit})", item.Value)).ToArray());
        trials.Rows.Clear();
        foreach (var row in TrialRows(calculated)) trials.Rows.Add(row);
        detail.Rows.Clear();
        foreach (var row in DetailRows(calculated)) detail.Rows.Add(row);
        var notes = new List<string>(calculated.Warnings.Select(WeavingFieldSheet.PrintWarning));
        if (calculated.RampCapacityOk == true && calculated.Selected.Speed is null)
            notes.Add("관측속도 미입력 · 표 4-7의 환산 교통량 기준으로 판정했습니다.");
        notice.Text = string.Join(Environment.NewLine, notes);
        notice.Visible = notes.Count > 0;
        comparison.Visible = false;
        if (calculated.Input.IsDesign && !calculated.MainlineBetaOnly && calculated.BetaDesign is { } reference)
        {
            var length = LengthOrUnmet(reference.MinimumLength);
            comparison.Text = $"비교 · KHCS 베타 선정 길이 {(reference.MinimumLength.HasValue ? $"{length} m" : length)}";
            comparison.Visible = true;
        }
        tabs.SelectedTab = (TabPage)resultView.Parent!;
        if (calculated.Input.IsDesign && !calculated.MainlineBetaOnly) Fit(trials);
        else trials.Visible = false;
        Fit(detail);
        export.Enabled = true;
        SetStatus(calculated.IsBetaOnly ? "KHCS 베타 비교 완료" : calculated.Input.IsDesign ? "길이 설계 완료" : "운영분석 완료");
    }

    private static IEnumerable<(string Label, string Value, string Unit)> Summary(WeavingResult value)
    {
        yield return ("구간 교통량", FacilityReport.Value(value.ObservedVolume, "0"), "대/시");
        var prefix = value.IsBetaOnly ? "KHCS 베타 " : "";
        yield return (prefix + "밀도", ResultNumber.Format(value.Selected.Density, 1, ResultMeasure.LowerInclusive), "승용차/km/차로");
        yield return (prefix + "서비스수준", value.Selected.Los, "");
        if (value.Input.IsDesign)
        {
            if (!value.MainlineBetaOnly) yield return ("편람 기준 권장 길이", LengthOrUnmet(value.RecommendedLength), "m");
            else if (value.BetaDesign is { } beta)
                yield return ("KHCS 베타 선정 길이", LengthOrUnmet(beta.MinimumLength), "m");
        }
        else if (value.Selected.Speed is not null)
            yield return (prefix + "공간평균속도", Number(value.Selected.Speed), "km/h");
    }

    private static string LengthOrUnmet(double? value) => value is { } length ? length.ToString("#,0.##") : "미충족";

    private static IEnumerable<string[]> TrialRows(WeavingResult value)
    {
        foreach (var trial in value.Trials)
        {
            yield return [trial.Length.ToString("#,0.##"), ResultNumber.Format(trial.Density, 1, ResultMeasure.LowerInclusive), trial.Los, ResultNumber.Format(trial.Capacity, 0, ResultMeasure.Supply),
                ResultNumber.Format(value.PeakVolume / trial.Capacity, 2, ResultMeasure.LowerInclusive), value.DesignCandidateStatus(trial)];
        }
    }

    // KHCS 베타 대조 행은 표시하지 않습니다(사용자 요청 2026-11-30). 편람 결과가 없는 베타 전용 결과는 그대로 둡니다.
    private static IEnumerable<string[]> DetailRows(WeavingResult value) =>
        value.IsBetaOnly ? AllDetailRows(value) : AllDetailRows(value).Where(row => !row[0].StartsWith("KHCS 베타", StringComparison.Ordinal));

    private static IEnumerable<string[]> AllDetailRows(WeavingResult value)
    {
        yield return ["분석 유형", value.Input.TypeLabel, $"{value.Input.Lanes}차로"];
        var prefix = value.IsBetaOnly ? "KHCS 베타 " : "";
        yield return [prefix + "첨두승용차환산교통류율", FacilityReport.Value(value.PeakVolume, "0"), value.IsBetaOnly ? "승용차/시" : "승용차/시 · 식 4-7"];
        yield return [prefix + "중차량 보정계수", Factor(value.HeavyVehicleFactor), "식 2-3"];
        if (value.Input.IsRampRamp)
        {
            yield return ["입력 차로 수", $"{value.Input.RampOneLanes} + {value.Input.RampTwoLanes}", "연결로 1 + 연결로 2"];
            yield return ["연결로–연결로 용량", "3,000", "승용차/시 · 표 4-7"];
            yield return [$"교통량 대 용량비 ({WeavingFieldSheet.DemandCapacityRatio})", ResultNumber.Format(value.PeakVolume / 3000, 2, ResultMeasure.LowerInclusive), "표 4-7"];
            if (!value.RampBetaOnly)
                yield return ["편람 서비스수준", value.Selected.Los, RampLosBasis(value.Selected, value.RampCapacityOk == true)];
            if (value.RampBeta is { } beta)
            {
                yield return ["KHCS 베타 첨두 교통량", FacilityReport.Value(beta.PeakVolume, "0"), "승용차/시 · 전체 2차로 적용"];
                yield return ["KHCS 베타 연결로 1 / 2 보정교통량", $"{FacilityReport.Value(beta.RampOneFlow, "0")} / {FacilityReport.Value(beta.RampTwoFlow, "0")}", "승용차/시"];
                yield return ["KHCS 베타 밀도 / LOS", $"{ResultNumber.Format(beta.Evaluated.Density, 1, ResultMeasure.LowerInclusive)} / {beta.Evaluated.Los}",
                    RampLosBasis(beta.Evaluated, beta.CapacityOk)];
            }
            yield break;
        }
        if (value.DemandLimits is { } limits)
        {
            var ratioLimit = value.Input.Lanes > 5
                ? $"{Factor(value.RatioLimit)} · 5차로 기준 준용" : Factor(value.RatioLimit);
            yield return ["엇갈림 교통량", FacilityReport.Value(value.WeavingVolume, "0"), $"한계 2,800승용차/시 · {LimitStatus(limits.VolumeOk)}"];
            yield return ["엇갈림 교통량비 (VR)", ResultNumber.Format(value.Ratio, 2, ResultMeasure.LowerInclusive), $"한계 {ratioLimit} · {LimitStatus(limits.RatioOk)}"];
            yield return ["차로당 교통량", Number(value.PerLane), $"한계 2,000승용차/시/차로 · {LimitStatus(limits.PerLaneOk)}"];
        }
        yield return [prefix + "엇갈림 / 비엇갈림 속도", $"{Number(value.Selected.WeavingSpeed)} / {Number(value.Selected.NonweavingSpeed)}", "km/h"];
        if (value.BetaDemand is { } demand)
        {
            yield return ["KHCS 베타 엇갈림 교통량", FacilityReport.Value(demand.WeavingVolume, "0"), $"승용차/시 · {LimitStatus(demand.Limits.VolumeOk)}"];
            yield return ["KHCS 베타 엇갈림 교통량비 (VR)", ResultNumber.Format(demand.Ratio, 2, ResultMeasure.LowerInclusive), LimitStatus(demand.Limits.RatioOk)];
            yield return ["KHCS 베타 차로당 교통량", FacilityReport.Value(demand.PeakVolume / value.Input.Lanes, "0"),
                $"승용차/시/차로 · {LimitStatus(demand.Limits.PerLaneOk)}"];
        }
        if (value.BetaOperation is { } operation)
            yield return ["KHCS 베타 밀도 / LOS", $"{ResultNumber.Format(operation.Density, 1, ResultMeasure.LowerInclusive)} / {operation.Los}", "승용차/km/차로"];
        if (value.Input.IsDesign)
        {
            if (value.DesignRange is { } range)
                yield return ["적용한 검토 범위·간격", $"{range.Minimum:G}~{range.Maximum:G} / {range.Step:G}", "m"];
            if (!value.MainlineBetaOnly)
            {
                yield return ["편람 목표 LOS 최소 길이", LengthOrUnmet(value.DensityOnlyLength), $"m · 표 4-5·4-6 · LOS {value.Input.Target}"];
                yield return ["편람 결과의 평가 길이", Number(value.Selected.Length), "m"];
                yield return ["편람 결과의 평가 길이 용량", ResultNumber.Format(value.Selected.Capacity, 0, ResultMeasure.Supply), "승용차/시 · 표 4-1~4"];
            }
            if (value.BetaDesign is { } beta)
            {
                var candidate = beta.EvaluatedAt;
                yield return ["KHCS 베타 평가 길이", Number(candidate.Length),
                    beta.MinimumLength.HasValue ? "m · 목표 밀도 충족" : "m · 목표 미달 시 검토 상한"];
                yield return ["KHCS 베타 밀도 / LOS", $"{ResultNumber.Format(candidate.Density, 1, ResultMeasure.LowerInclusive)} / {candidate.Los}", "승용차/km/차로"];
                yield return ["KHCS 베타 첨두 수요 / 용량",
                    $"{FacilityReport.Value(beta.PeakVolume, "0")} / {ResultNumber.Format(candidate.Capacity, 0, ResultMeasure.Supply)}", "승용차/시"];
                yield return [$"KHCS 베타 교통량 대 용량비 ({WeavingFieldSheet.DemandCapacityRatio})", ResultNumber.Format(beta.PeakVolume / candidate.Capacity, 2, ResultMeasure.LowerInclusive),
                    beta.PeakVolume > candidate.Capacity ? "용량 초과" : ""];
            }
            else
                yield return ["KHCS 베타 비교", "동일 입력 비교 불가", "베타의 입력 범위 또는 표준 기하조건 확인"];
        }
    }

    private static string RampLosBasis(WeavingTrial trial, bool capacityOk) =>
        !capacityOk ? "용량 초과" : trial.Density.HasValue ? "밀도 기준 (승용차/km/차로)" : "교통량 기준";

    private static string LimitStatus(bool met) => met ? "한계 이내" : "한계 초과";

    internal void Open(string? requested = null)
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        Guard(() =>
        {
            if (!WeavingFiles.IsWeaving(file))
            {
                windows.Start(file);
                return;
            }
            if (!ConfirmLeave()) return;
            var imported = !HighwayFiles.IsProjectPath(file);
            if (tables.IsTable(file)) { tables.Open(file); LoadInput(new(), file, showTable: true); }
            else OpenDetail(WeavingFiles.Read(file), imported ? null : file);
            RecentFiles.AddOpened(file);
            if (imported) SetStatus($"{Path.GetFileName(file)} 가져오기 완료 · .khca26으로 저장할 수 있습니다.");
        });
    }
    private bool Save(bool saveAs = false)
    {
        var destination = path;
        var chooseFolder = false;
        if (destination is null || saveAs)
        {
            using var dialog = SaveLocation.CreateDialog(Program.SaveProjectFilter, "khca26");
            if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return false;
            destination = dialog.FileName;
            chooseFolder = true;
        }

        if (ProjectSavePath.Resolve(this, destination, out var migration) is not { } target) return false;
        destination = target;
        return Guard(() =>
        {
            if (tables.Active is null) WeavingFiles.Write(destination, ReadValidatedInput());
            else tables.Save(destination);
            path = destination;
            if (chooseFolder) SaveLocation.RememberFile(destination);
            RecentFiles.Add(destination);
            dirty = false;
            SetStatus(migration + "저장 완료");
        });
    }

    private bool ConfirmLeave() => !dirty || AppMessage.AskToSaveChanges(this) switch
    {
        DialogResult.Yes => Save(),
        DialogResult.No => true,
        _ => false,
    };

    private void Export()
    {
        if (result is not { } value) return;
        using var dialog = SaveLocation.CreateDialog("CSV|*.csv", "csv");
        if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
        Guard(() =>
        {
            using var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true));
            static string Csv(string text) => "\"" + text.Replace("\"", "\"\"") + "\"";
            void Write(params string[] items) => writer.WriteLine(string.Join(',', items.Select(Csv)));
            Write("분석", $"고속도로 엇갈림구간 · {value.Input.TypeLabel}");
            foreach (var (label, text, unit) in Summary(value)) Write(label, text, unit);
            if (value.Input.IsDesign && !value.MainlineBetaOnly)
            {
                writer.WriteLine();
                Write(trials.Columns.Cast<DataGridViewColumn>().Select(column => column.HeaderText).ToArray());
                foreach (var row in TrialRows(value)) Write(row);
            }
            writer.WriteLine();
            Write("산정 항목", "값", "단위·근거");
            foreach (var row in DetailRows(value)) Write(row);
            foreach (var warning in value.Warnings) Write("검토 사항", WeavingFieldSheet.PrintWarning(warning));
            SaveLocation.RememberFile(dialog.FileName);
            SetStatus("결과 CSV 저장 완료");
        });
    }

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action, message => status.Text = message);

    private void SetStatus(string message)
    {
        var title = path is null ? TableTitle ?? name.Text : Path.GetFileName(path);
        Text = $"엇갈림구간 · {Program.ProductName}{(title.Length == 0 ? "" : $" · {title}")}{(dirty ? " *" : "")}";
        status.Text = message;
    }

    private static Control Scrolling(Control content) => new Panel
    {
        Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10), Controls = { content },
    };

    private static TableLayoutPanel Stack() => new() { ColumnCount = 1, Dock = DockStyle.Top, AutoSize = true };
    private static TableLayoutPanel Columns(int count)
    {
        var panel = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = count };
        for (var index = 0; index < count; index++) panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / count));
        return panel;
    }

    private static GroupBox Fields(string title, params (string Label, Control Control)[] fields) =>
        FacilityInputLayout.Fields(title, fields);

    private static void ShowField(Control control, bool show)
    {
        var parent = (TableLayoutPanel)control.Parent!;
        var label = parent.Controls.OfType<Label>().Single(item => parent.GetRow(item) == parent.GetRow(control));
        label.Visible = control.Visible = show;
    }

    private static void Fit(DataGridView grid)
    {
        grid.Visible = true;
        grid.Height = grid.ColumnHeadersHeight + grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 4;
        grid.ClearSelection();
    }


    private static string Number(double? value) => value is { } number
        ? (Math.Floor(Math.Round(number * 10, 9)) / 10).ToString("N1", CultureInfo.CurrentCulture) : "—";
    private static string Factor(double? value) => value?.ToString("0.000", CultureInfo.CurrentCulture) ?? "—";
    private static NumericUpDown DesignLength() => Num(decimal.MinValue, decimal.MaxValue, 0);
    private static NumericUpDown PrecisionNumber(decimal maximum, decimal increment = 1)
    {
        var control = Num(0, maximum);
        control.Increment = increment;
        control.ThousandsSeparator = false;
        control.ValueChanged += (_, _) =>
        {
            var fraction = (control.Value % 1).ToString("0.############################", CultureInfo.InvariantCulture);
            control.DecimalPlaces = Math.Max(2, fraction.Length - 2);
        };
        return control;
    }

    private static NumericUpDown Num(decimal min, decimal max, int digits = 2, bool compact = false) =>
        new FacilityNumberInput(compact) { Minimum = min, Maximum = max, DecimalPlaces = digits, ThousandsSeparator = max >= 1000,
            Increment = max <= 1 ? .01m : 1 };
    private static ComboBox Select(params string[] labels)
    {
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = 175 };
        combo.Items.AddRange(labels);
        return combo;
    }
    private static ToolStripButton Button(string text, Action action)
    {
        var button = new ToolStripButton(text) { Padding = new Padding(7, 3, 7, 3), Margin = new Padding(2) };
        button.Click += (_, _) => action();
        return button;
    }
}
