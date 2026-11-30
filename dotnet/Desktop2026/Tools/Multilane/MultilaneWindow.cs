using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class MultilaneWindow : Form
{
    private readonly AnalysisWindows windows;
    private readonly List<MultilaneSegment> segments = [];
    private readonly TextBox name = new() { MaxLength = 300 };
    private readonly ComboBox mode = Choose("운영분석", "계획·설계"), speed = Choose("70", "80", "100"), limit = Choose("70", "80", "90");
    private readonly ComboBox width = Choose("3.50", "3.25", "3.00"), shoulder = Choose("1.50", "1.00", "0.50", "0.00");
    private readonly ComboBox demand = Choose("DDHV 직접 입력", "AADT 환산"), target = Choose("A", "B", "C", "D", "E");
    private readonly MultilaneLanePicker lanes = new(allowUnspecified: true);
    private readonly MultilaneLanePicker khcsLanes = new(allowUnspecified: true);
    private readonly NumericUpDown khcsVolume = Num(100000);
    private readonly CheckBox khcsUseDensity = new() { Text = "신호등 밀도 직접 입력", AutoSize = true };
    private readonly NumericUpDown khcsSignal = Num(decimal.MaxValue, 4);
    private readonly CheckBox separated = new() { Text = "완전 입체교차", AutoSize = true };
    private readonly NumericUpDown phf = Num(1), heavy = Num(100), ddhv = Num(100000), aadt = Num(10000000, 0);
    private readonly NumericUpDown k = Num(1, 3), d = Num(1, 3);
    private readonly NumericUpDown signal = Num(decimal.MaxValue, 4), access = Num(1000, 3), green = Num(1), saturation = Num(4000);
    private readonly NumericUpDown signalLanes = Num(10, 0);
    private readonly DataGridView segmentGrid = Grid(), output = Grid();
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage inputPage = new("입력"), outputPage = new("분석 결과");
    private readonly FlowLayoutPanel cards = new() { AutoSize = true, Dock = DockStyle.Top };
    private readonly ToolStripStatusLabel status = new();
    private readonly ToolStripButton export = new("결과 CSV") { Enabled = false };
    private readonly ToolStripButton beta = new("KHCS 베타 대조");
    private readonly Label classification = new() { AutoSize = true, Padding = new Padding(6) };
    private readonly Label notes = new() { AutoSize = true, Padding = new Padding(6) };
    private readonly MultilaneSketch sketch;
    private Panel operating = null!;
    private GroupBox planning = null!;
    private GroupBox khcsExchange = null!;
    private MultilaneResult? result;
    private string? path;
    private bool loading, dirty;

    public MultilaneWindow(AnalysisWindows windows, string? startupPath)
    {
        this.windows = windows;
        ClientSize = new Size(1120, 735);
        MinimumSize = new Size(885, 645);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.F5) { Run(); e.SuppressKeyPress = true; } };
        FormClosing += (_, e) => e.Cancel = !ConfirmLeave();
        AllowDrop = true;
        DragEnter += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files &&
                Path.GetExtension(files[0]).ToLowerInvariant() is ".khcm26" or ".khcs") e.Effect = DragDropEffects.Copy;
        };
        DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files) Open(files[0]);
        };
        var run = Command("분석 실행", () => Run());
        run.ToolTipText = "F5";
        beta.ToolTipText = "운영분석 및 계획·설계의 KHCS 2026 베타 결과를 대조합니다.";
        beta.Click += (_, _) => Run(betaComparison: true);
        var examples = new ToolStripDropDownButton("편람 예제");
        foreach (var n in Enumerable.Range(1, 4))
        {
            var sample = MultilaneExamples.Load(n);
            examples.DropDownItems.Add(sample.Name, null, (_, _) => { if (ConfirmLeave()) { LoadInput(sample, null); Run(); } });
        }
        var toolbar = new ToolStrip { Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden };
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(run);
        toolbar.Items.AddRange([Command("새 분석", () => { if (ConfirmLeave()) LoadInput(new(), null); }),
            Command("파일 열기", () => Open()), Command("저장", () => Save()), Command("다른 이름으로 저장", () => Save(true)),
            Command("KHCS 내보내기", () => Guard(() =>
            {
                var input = ReadInput();
                if (Program.ExportKhcs(this, path, file => MultilaneFiles.WriteOfficial(file, input)))
                    SetStatus(input is { Mode: MultilaneMode.Operation, DesignSpeed: 70, SignalDensity: 0 } && input.Segments.All(part => part.Signals == 0)
                        ? "KHCS 저장 완료 · 베타는 무신호 70km/h를 밀도 기준으로 평가합니다." : "KHCS 파일 내보내기 완료");
            })),
            new ToolStripSeparator(), examples, run, export]);
        export.Click += (_, _) => Export();

        sketch = new MultilaneSketch(ReadInput) { Dock = DockStyle.Top, Height = 125 };
        inputPage.Controls.Add(BuildInput());
        outputPage.Controls.Add(BuildOutput());
        tabs.TabPages.AddRange([inputPage, outputPage]);
        var bar = new StatusStrip { Dock = DockStyle.Fill };
        bar.Items.Add(status);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = "다차로도로  ·  2026 도로용량편람 제6장", AutoSize = true,
            Font = new Font(Font, FontStyle.Bold), Padding = new Padding(8) });
        layout.Controls.Add(toolbar);
        layout.Controls.Add(tabs);
        layout.Controls.Add(bar);
        Controls.Add(layout);

        foreach (var item in new ComboBox[] { mode, speed, limit, width, shoulder, demand, target, lanes, khcsLanes })
            item.SelectedIndexChanged += (_, _) => Changed();
        speed.SelectedIndexChanged += (_, _) =>
        {
            if (!loading) limit.SelectedIndex = (Math.Min(90, DesignSpeed) - 70) / 10;
        };
        foreach (var item in new[] { phf, heavy, ddhv, aadt, k, d, signal, access, green, saturation, signalLanes, khcsVolume, khcsSignal })
            item.ValueChanged += (_, _) => Changed();
        name.TextChanged += (_, _) => Changed();
        separated.CheckedChanged += (_, _) => Changed();
        khcsUseDensity.CheckedChanged += (_, _) => Changed();
        LoadInput(new(), null);
        if (startupPath is not null) Shown += (_, _) => Open(startupPath);
    }

    private Control BuildInput()
    {
        var content = Stack();
        var top = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3 };
        for (var i = 0; i < 3; i++) top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        top.Controls.Add(Fields("기본 정보", ("구간명", name), ("분석 방식", mode), ("설계속도 (km/h)", speed),
            ("제한속도 (km/h)", limit), ("도로 구분", separated)));
        top.Controls.Add(Fields("공통 도로·교통", ("차로폭 (m)", width), ("측방여유폭 (m)", shoulder), ("첨두시간계수 PHF", phf),
            ("중·대형 중차량 (%)", heavy), ("직진 포화교통류율", saturation)));
        planning = Fields("계획·설계 조건", ("수요 입력 방식", demand), ("DDHV (대/시)", ddhv), ("AADT (대/일)", aadt),
            ("설계시간계수 K", k), ("중방향계수 D", d), ("목표 서비스수준", target), ("신호등 밀도 (개/km)", signal),
            ("유출입 밀도 (개/km)", access), ("임계교차로 g/C", green), ("설계안 편도 차로 수", lanes),
            ("임계 직진 차로 수 (0=동일)", signalLanes));
        khcsExchange = Fields("KHCS 교환·대조 조건", ("대표 편도 차로 수", khcsLanes), ("대표 교통량 (대/시)", khcsVolume),
            ("유형 판정", khcsUseDensity), ("신호등 밀도 (개/km)", khcsSignal));
        var conditions = Stack();
        conditions.Controls.Add(planning);
        conditions.Controls.Add(khcsExchange);
        top.Controls.Add(conditions);
        var tools = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        ActionButton(tools, "소구간 추가", () => Edit(-1));
        ActionButton(tools, "조건 편집", () => { if (Selected >= 0) Edit(Selected); });
        ActionButton(tools, "삭제", () =>
        {
            if (Selected < 0) return;
            segments.RemoveAt(Selected); ReloadRows(); Changed();
        });
        AddColumns(segmentGrid, ["소구간", "길이 (km)", "편도 차로", "교통량 (대/시)", "유출입 점", "굴곡도 (°/km)", "종단 경사 (m/km)", "신호등", "g/C", "시설 조건"]);
        segmentGrid.Columns[0].FillWeight = 135;
        segmentGrid.Height = 185;
        segmentGrid.Dock = DockStyle.Top;
        segmentGrid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Edit(e.RowIndex); };
        operating = new Panel { Dock = DockStyle.Top, Height = 218 };
        operating.Controls.Add(segmentGrid);
        operating.Controls.Add(tools);
        content.Controls.Add(top);
        content.Controls.Add(classification);
        content.Controls.Add(operating);
        content.Controls.Add(sketch);
        return new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8), Controls = { content } };
    }

    private Control BuildOutput()
    {
        var top = Stack();
        top.Controls.Add(cards);
        top.Controls.Add(notes);
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        panel.Controls.Add(output);
        panel.Controls.Add(top);
        return panel;
    }

    private int Selected => segmentGrid.CurrentCell?.RowIndex ?? -1;
    private bool IsDesign => mode.SelectedIndex == 1;
    private int DesignSpeed => speed.SelectedIndex switch { 0 => 70, 2 => 100, _ => 80 };
    private MultilaneInput ReadInput() => new()
    {
        Name = name.Text.Trim(), Mode = IsDesign ? MultilaneMode.Design : MultilaneMode.Operation, DesignSpeed = DesignSpeed,
        LimitSpeed = 70 + 10 * Math.Max(0, limit.SelectedIndex), GradeSeparated = separated.Checked,
        LaneWidth = 3.5m - .25m * Math.Max(0, width.SelectedIndex), Shoulder = 1.5m - .5m * Math.Max(0, shoulder.SelectedIndex),
        Phf = phf.Value, Heavy = heavy.Value, Segments = segments.ToArray(),
        DemandSource = (HighwayDesignDemand)Math.Max(0, demand.SelectedIndex), Ddhv = ddhv.Value, Aadt = aadt.Value,
        K = k.Value, D = d.Value, Target = (HighwayServiceLevel)Math.Max(0, target.SelectedIndex),
        SignalDensity = IsDesign ? signal.Value : khcsUseDensity.Checked ? khcsSignal.Value : 0,
        KhcsUsesExplicitSignalDensity = !IsDesign && khcsUseDensity.Checked,
        AccessDensity = access.Value, CriticalGreen = green.Value, SaturationFlow = saturation.Value,
        PlanLanes = lanes.Total / 2, KhcsOddPlanLaneTotal = lanes.Total % 2 != 0, PlanSignalLanes = (int)signalLanes.Value,
        KhcsRepresentative = khcsLanes.Total == 0 ? null : new(khcsLanes.Total / 2, khcsVolume.Value)
            { KhcsOddLaneTotal = khcsLanes.Total % 2 != 0 },
    };

    private void LoadInput(MultilaneInput model, string? file)
    {
        loading = true;
        try
        {
            name.Text = model.Name; mode.SelectedIndex = (int)model.Mode;
            speed.SelectedIndex = model.DesignSpeed switch { 70 => 0, 100 => 2, _ => 1 };
            limit.SelectedIndex = (model.LimitSpeed - 70) / 10; separated.Checked = model.GradeSeparated;
            width.SelectedIndex = (int)((3.5m - model.LaneWidth) / .25m);
            shoulder.SelectedIndex = (int)((1.5m - model.Shoulder) / .5m);
            phf.Value = model.Phf; heavy.Value = model.Heavy; demand.SelectedIndex = (int)model.DemandSource;
            ddhv.Value = model.Ddhv; aadt.Value = model.Aadt; k.Value = model.K; d.Value = model.D;
            target.SelectedIndex = (int)model.Target; signal.Value = model.SignalDensity; access.Value = model.AccessDensity;
            green.Value = model.CriticalGreen; saturation.Value = model.SaturationFlow;
            lanes.Total = model.PlanLanes * 2 + (model.KhcsOddPlanLaneTotal ? 1 : 0);
            signalLanes.Value = model.PlanSignalLanes;
            khcsLanes.Total = model.KhcsRepresentative is { } representative
                ? representative.Lanes * 2 + (representative.KhcsOddLaneTotal ? 1 : 0) : 0;
            khcsVolume.Value = model.KhcsRepresentative?.Volume ?? 0;
            khcsUseDensity.Checked = model.KhcsUsesExplicitSignalDensity || model.SignalDensity > 0;
            khcsSignal.Value = model.SignalDensity;
            segments.Clear(); segments.AddRange(model.Segments); ReloadRows();
        }
        finally { loading = false; }
        path = file;
        dirty = false;
        ClearResults();
        RefreshInputs();
        tabs.SelectedTab = inputPage;
        SetStatus(file is null ? "분석 조건을 입력하세요."
            : model is { Mode: MultilaneMode.Operation, DesignSpeed: 70, SignalDensity: 0, KhcsRepresentative: not null } &&
              model.Segments.All(part => part.Signals == 0) ? "파일 열기 완료 · KHCS 대표값은 베타의 밀도 평가에 사용됩니다."
            : "파일 열기 완료 · 입력 조건을 확인하세요.");
    }

    private void Edit(int index)
    {
        if (index < 0 && segments.Count >= 100) return;
        var seed = index < 0 ? new MultilaneSegment($"소구간 {segments.Count + 1}", 1, 2, 0) : segments[index];
        using var dialog = new MultilaneSegmentDialog(seed, !separated.Checked && DesignSpeed != 100);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (index < 0) segments.Add(dialog.Segment);
        else segments[index] = dialog.Segment;
        ReloadRows();
        Changed();
    }

    private void ReloadRows()
    {
        segmentGrid.Rows.Clear();
        foreach (var row in segments)
        {
            var facility = row.TunnelLengthM > 0 ? row.WorkLengthKm > 0 ? "터널·공사" : "터널"
                : row.WorkLengthKm > 0 ? "공사" : "—";
            var laneText = MultilaneLanePicker.Describe(row.Lanes * 2 + (row.KhcsOddLaneTotal ? 1 : 0));
            segmentGrid.Rows.Add(row.Name, $"{row.LengthKm:0.###}", laneText, row.Volume, row.Accesses,
                row.Bendiness, row.Hilliness, row.Signals, row.Signals > 0 ? $"{row.GreenRatio:0.00}" : "—", facility);
        }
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
        var model = ReadInput();
        var type = MultilaneAnalysis.Classify(model);
        var canHaveSignals = !model.GradeSeparated && model.DesignSpeed != 100;
        var hasSignals = model.Mode == MultilaneMode.Design ? model.SignalDensity > 0 : model.Segments.Any(row => row.Signals > 0);
        operating.Visible = !IsDesign;
        planning.Visible = IsDesign;
        khcsExchange.Visible = !IsDesign;
        khcsVolume.Enabled = khcsLanes.Total > 0;
        khcsSignal.Enabled = khcsUseDensity.Checked;
        ShowField(limit, IsDesign && type != MultilaneType.TypeI);
        ShowField(ddhv, demand.SelectedIndex == 0);
        foreach (var item in new[] { aadt, k, d }) ShowField(item, demand.SelectedIndex == 1);
        ShowField(signal, canHaveSignals || model.SignalDensity > 0);
        ShowField(access, type != MultilaneType.TypeI && model.PlanLanes > 0);
        ShowField(green, hasSignals);
        ShowField(signalLanes, hasSignals && model.PlanLanes > 0);
        ShowField(saturation, hasSignals);
        classification.Text = type switch
        {
            MultilaneType.TypeI => "유형 I · 밀도 기준",
            MultilaneType.TypeII => "유형 II · 평균 통행속도 기준",
            MultilaneType.Arterial => "신호등 밀도 1/3개/km 초과 · 제12장 도시부 간선도로 대상",
            _ => "설계속도·입체교차와 신호 조건을 확인하세요.",
        };
        sketch.Invalidate();
    }

    private void Run(bool betaComparison = false) => Guard(() =>
    {
        var input = ReadInput();
        var evaluated = betaComparison ? MultilaneAnalysis.CalculateBetaComparison(input) : MultilaneAnalysis.Calculate(input);
        result = evaluated;
        ClearCards();
        foreach (var (label, value) in Summary(evaluated))
            cards.Controls.Add(new GroupBox { Text = label, Width = 185, Height = 58,
                Controls = { new Label { Text = value, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font(Font.FontFamily, 14, FontStyle.Bold) } } });
        AnalysisPresentation.Publish(this, betaComparison ? "KHCS 베타 비교" : "2026 도로용량편람", Summary(evaluated).ToArray());
        output.Rows.Clear();
        output.Columns.Clear();
        AddColumns(output, Headers(evaluated));
        foreach (var row in RowsFor(evaluated)) output.Rows.Add(row);
        notes.Text = string.Join(Environment.NewLine, evaluated.Warnings);
        tabs.SelectedTab = outputPage;
        export.Enabled = true;
        SetStatus(betaComparison ? "KHCS 베타 대조 계산 완료" :
            evaluated.Warnings.Count == 0 ? "분석 완료" : "분석 완료 · 검토 사항을 확인하세요.");
    });

    private static IEnumerable<(string Label, string Value)> Summary(MultilaneResult value)
    {
        if (value.Design is { } design)
        {
            yield return ("중방향 설계시간 교통량 (대/시)", Display(design.Ddhv));
            if (design.Speed.HasValue) yield return ("평균 통행속도 (km/h)", Display(design.Speed));
            if (design.Density.HasValue) yield return ("밀도 (승용차/km/차로)", Display(design.Density));
            if (design.Los is { } los) yield return ("서비스수준", los);
            yield return ("필요 편도 차로", $"{design.LinkLanes:N0}");
            if (design.SignalLanes is { } signal) yield return ("필요 임계 직진 차로", $"{signal:N0}");
        }
        else
        {
            var traffic = value.Rows.Select(row => row.Segment.Volume).ToArray();
            var trafficLabel = value.IsBetaComparison && value.Type == MultilaneType.TypeI
                ? "대표 편도 교통량 (대/시)" : "소구간 편도 교통량 (대/시)";
            yield return (trafficLabel, traffic.Min() == traffic.Max() ? Display((double)traffic[0]) :
                $"{Display((double)traffic.Min())}–{Display((double)traffic.Max())}");
            yield return value.Type == MultilaneType.TypeI ? ("밀도 (승용차/km/차로)", Display(value.Density)) :
                ("평균 통행속도 (km/h)", Display(value.Speed));
            yield return ("서비스수준", value.Los!);
            if (value.OverallRatio is { } ratio) yield return ("전체 V/c", Display(ratio));
        }
    }

    private static string[] Headers(MultilaneResult value) => value.Design is not null ? ["산정 항목", "값", "단위·근거"] :
        value.Type == MultilaneType.TypeI ? value.Rows.Any(row => row.MaxCar.HasValue)
            ? ["소구간", "편도 교통량 (대/시)", "첨두환산류율", "용량 (대/시)", "V/c", "밀도", "LOS", "승용차 최대속도"]
            : ["소구간", "편도 교통량 (대/시)", "첨두환산류율", "용량 (대/시)", "V/c", "밀도", "LOS"]
        : ["소구간", "편도 교통량 (대/시)", "평균 속도", "LOS", "승용차 최고속도", "승용차 평균", "중차량 평균", "용량 (대/시)", "V/c"];

    private static IEnumerable<string[]> RowsFor(MultilaneResult value)
    {
        if (value.Design is { } plan)
        {
            yield return ["첨두설계시간 교통량 (PDDHV)", Display(plan.Peak), "대/시 · 식 2-6"];
            yield return ["목표 서비스수준", value.Input.Target.ToString(), "표 6-8·6-9"];
            yield return ["단로부 서비스교통량", Display(plan.LinkService), "대/시/차로"];
            if (plan.SignalService is not null) yield return ["임계교차로 서비스교통량", Display(plan.SignalService), "대/시/차로"];
            if (plan.LinkCapacity is not null) yield return ["설계안 단로부 용량", Display(plan.LinkCapacity), "대/시"];
            if (plan.SignalCapacity is not null) yield return ["설계안 임계교차로 용량", Display(plan.SignalCapacity), "대/시 · 식 6-14"];
            if (plan.Ratio is not null) yield return ["교통량 대 용량비 (V/c)", Factor(plan.Ratio.Value),
                plan.SignalCapacity is null ? "단로부 기준" : "임계교차로 기준"];
            if (plan.MaximumSpeed is not null) yield return ["설계안 최대 통행속도", Display(plan.MaximumSpeed), "km/h · 식 6-13"];
            yield break;
        }

        var showMaximum = value.Rows.Any(row => row.MaxCar.HasValue);
        foreach (var row in value.Rows)
        {
            if (value.Type == MultilaneType.TypeI)
            {
                string[] cells = [row.Segment.Name, Display((double)row.Segment.Volume), Display(row.Peak), Display(row.Capacity),
                    Factor(row.Ratio), Display(row.Density), row.Los];
                yield return showMaximum ? [.. cells, Display(row.MaxCar)] : cells;
            }
            else
                yield return [row.Segment.Name, Display((double)row.Segment.Volume), Display(row.Speed), row.Los, Display(row.MaxCar),
                    Display(row.Car), Display(row.Truck), Display(row.Capacity), Factor(row.Ratio)];
        }
    }

    private void ClearResults()
    {
        if (result is not null) { result = null; output.Rows.Clear(); ClearCards(); }
        notes.Text = "";
        if (cards.Controls.Count == 0)
            cards.Controls.Add(new Label { AutoSize = true, Text = "분석 실행(F5) 후 결과를 확인할 수 있습니다." });
        export.Enabled = false;
    }

    private void ClearCards()
    {
        AnalysisPresentation.Clear(this);
        foreach (Control card in cards.Controls.Cast<Control>().ToArray()) card.Dispose();
    }

    internal void Open(string? requested = null)
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        Guard(() =>
        {
            if (!MultilaneFiles.IsMultilane(file)) { windows.Start(file); return; }
            if (!ConfirmLeave()) return;
            var imported = !HighwayFiles.IsProjectPath(file);
            LoadInput(MultilaneFiles.Read(file), imported ? null : file);
            RecentFiles.Add(file);
            if (imported) SetStatus($"{Path.GetFileName(file)} 가져오기 완료 · .khcm26으로 저장할 수 있습니다.");
        });
    }
    private bool Save(bool saveAs = false)
    {
        var destination = path;
        if (destination is null || saveAs)
        {
            using var dialog = new SaveFileDialog { Filter = Program.SaveProjectFilter, DefaultExt = "khcm26" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            destination = dialog.FileName;
        }
        return Guard(() => { MultilaneFiles.Write(destination, ReadInput()); path = destination; RecentFiles.Add(destination); dirty = false; SetStatus("저장 완료"); });
    }

    private bool ConfirmLeave() => !dirty || AppMessage.Show(this, "변경한 입력값을 저장할까요?", Program.ProductName,
        MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question) switch
    {
        DialogResult.Yes => Save(),
        DialogResult.No => true,
        _ => false,
    };

    private void Export()
    {
        if (result is not { } value) return;
        using var dialog = new SaveFileDialog { Filter = "CSV|*.csv", DefaultExt = "csv" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        Guard(() =>
        {
            using var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true));
            static string Quoted(string text) => "\"" + text.Replace("\"", "\"\"") + "\"";
            void Write(params string[] items) => writer.WriteLine(string.Join(',', items.Select(Quoted)));
            Write("구간", value.Input.Name, value.Type.ToString());
            foreach (var (label, text) in Summary(value)) Write(label, text);
            Write(Headers(value));
            foreach (var row in RowsFor(value)) Write(row);
            foreach (var warning in value.Warnings) Write("검토 사항", warning);
            SetStatus("결과 CSV 저장 완료");
        });
    }

    private bool Guard(Action action)
    {
        try { action(); return true; }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or
            ArgumentException or System.Text.Json.JsonException)
        {
            AppMessage.Show(this, error.Message, "입력 및 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private void SetStatus(string text)
    {
        var current = path is null ? name.Text : Path.GetFileName(path);
        Text = $"다차로도로 · {Program.ProductName}{(current.Length > 0 ? $" · {current}" : "")}{(dirty ? " *" : "")}";
        status.Text = text;
    }

    private static string Display(double? n) => n is { } v
        ? (Math.Floor(Math.Round(v * 10, 9)) / 10).ToString("N1", CultureInfo.CurrentCulture) : "—";
    private static string Factor(double n) => n.ToString("0.000", CultureInfo.CurrentCulture);
    private static NumericUpDown Num(decimal max, int digits = 2) => new() { Maximum = max, DecimalPlaces = digits,
        Increment = max <= 1 ? .01m : 1m, ThousandsSeparator = max >= 1000 };
    private static ComboBox Choose(params string[] items)
    {
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = 160 };
        box.Items.AddRange(items);
        return box;
    }
    private static TableLayoutPanel Stack() => new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
    private static void ShowField(Control control, bool visible)
    {
        var table = (TableLayoutPanel)control.Parent!;
        var label = table.Controls.OfType<Label>().Single(item => table.GetRow(item) == table.GetRow(control));
        label.Visible = control.Visible = visible;
    }
    private static GroupBox Fields(string title, params (string Label, Control Control)[] fields)
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(6) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        for (var row = 0; row < fields.Length; row++)
        {
            var (label, control) = fields[row];
            table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
            control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            control.AccessibleName = label;
            table.Controls.Add(control, 1, row);
        }
        return new GroupBox { Text = title, Dock = DockStyle.Top, AutoSize = true, Controls = { table } };
    }

    private static void ActionButton(FlowLayoutPanel panel, string text, Action action)
    {
        var button = new RoundedButton { Text = text, AutoSize = true };
        button.Click += (_, _) => action();
        panel.Controls.Add(button);
    }
    private static ToolStripButton Command(string text, Action action)
    {
        var button = new ToolStripButton(text) { Padding = new Padding(7, 3, 7, 3), Margin = new Padding(2) };
        button.Click += (_, _) => action();
        return button;
    }
    private static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True },
        BackgroundColor = SystemColors.Window,
    };
    private static void AddColumns(DataGridView table, string[] names)
    {
        foreach (var heading in names)
        {
            var index = table.Columns.Add($"c{table.Columns.Count}", heading);
            table.Columns[index].SortMode = DataGridViewColumnSortMode.NotSortable;
        }
    }
}

internal sealed class MultilaneLanePicker : ComboBox
{
    private readonly int firstLaneIndex;

    public MultilaneLanePicker(bool allowUnspecified = false)
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DropDownWidth = 154;
        if (allowUnspecified) Items.Add("미지정");
        firstLaneIndex = Items.Count;
        for (var total = 4; total <= 16; total++) Items.Add(Describe(total));
        SelectedIndex = 0;
    }

    public int Total
    {
        get => SelectedIndex < firstLaneIndex ? 0 : SelectedIndex - firstLaneIndex + 4;
        set => SelectedIndex = value == 0 ? 0 : value - 4 + firstLaneIndex;
    }

    public static string Describe(int total) => total % 2 == 0 ? (total / 2).ToString() : $"{total / 2} (양방향 {total})";
}
