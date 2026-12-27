using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class ConnectorWindow : Form, IFacilityTableDocument, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => TableTitle ?? (string.IsNullOrWhiteSpace(name.Text) ? route.Text : name.Text);
    bool IAnalysisDocument.IsDirty => dirty || tables.Pending;

    private static readonly string[] Modes = ["운영분석", "계획분석", "가·감속차로 설계"];
    private readonly AnalysisWindows windows;
    private readonly TextBox name = new() { MaxLength = 300 }, route = new() { MaxLength = 300 };
    private readonly ComboBox mode = Select(Modes), type = Select("합류 · 유입", "분류 · 유출");
    private readonly ComboBox side = Select("우측", "좌측");
    private readonly ComboBox betaTerrain = Select("경사도에 따름", "평지", "경사지");
    private readonly ComboBox arrangement = Select("독립", "연속 분류–합류");
    private readonly ComboBox mainLanes = Select("2", "3", "4", "5"), rampLanes = Select("1", "2");
    private readonly ComboBox demand = Select("시간 교통량 직접 입력", "AADT에서 환산");
    private readonly ComboBox target = Select("A", "B", "C", "D");
    private readonly NumericUpDown mainSpeed = Num(90, 120), rampSpeed = Num(0, 120);
    private readonly NumericUpDown length = Num(0, 10000, compact: true), secondLength = Num(0, 10000, compact: true), distance = Num(0, 10000, compact: true);
    private readonly FacilityCheckBox laneChange = new();
    private readonly FacilityCheckBox major = new();
    private readonly NumericUpDown pairedDistance = Num(0, 10000, compact: true);
    private readonly (Label Name, NumericUpDown Lanes, ComboBox Speed, NumericUpDown Capacity)[] majorRoads =
        Enumerable.Range(0, 3).Select(_ => (new Label { AutoSize = true }, Num(1, 10, 0), Select("80", "100", "120"), Num(0, 100000, compact: true))).ToArray();
    private readonly GroupBox majorFields = new() { Text = "접속 전후 도로별 용량", Dock = DockStyle.Top, AutoSize = true };
    private readonly NumericUpDown slope = Num(0, 100), slopeLength = Num(0, 100000, compact: true), phf = Num(0, 1);
    private readonly NumericUpDown k = Num(0, 1, 3), d = Num(0, 1, 3);
    private readonly NumericUpDown[][] traffic = Enumerable.Range(0, 3).Select(_ =>
        new[] { Num(0, 10000000, compact: true), Num(0, 100), Num(0, 100), Num(0, 100) }).ToArray();
    private readonly Label[] legLabels = [new(), new(), new()];
    private readonly Label[] gradeLabels = [new(), new(), new()];
    private readonly FacilityCheckBox[] individualGrade = [new(), new(), new()];
    private readonly NumericUpDown[] gradePercent = [Num(0, 100), Num(0, 100), Num(0, 100)];
    private readonly NumericUpDown[] gradeLengths = [Num(0, 100000, compact: true), Num(0, 100000, compact: true), Num(0, 100000, compact: true)];
    private readonly Label trafficHeading = new() { AutoSize = true };
    private readonly SectionTabs tabs = new() { Dock = DockStyle.Fill };
    private readonly DataGridView capacities = AnalysisResultTable.StackedGrid(hoverOnly: true), calculations = AnalysisResultTable.StackedGrid(hoverOnly: true);
    private readonly ToolStripStatusLabel status = new();
    private readonly ToolStripButton export = new("결과 CSV") { Enabled = false };
    private readonly Button openProcedure = new() { AutoSize = true, Anchor = AnchorStyles.Left, Visible = false };
    private readonly ConnectorSketch sketch;
    private ConnectorResult? result;
    private int analysisGeneration;

    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() =>
        FacilityAnalysisSheets.Connector(result ?? throw new InvalidDataException("연결로 접속부 분석을 먼저 실행하세요."));
    private string? path;
    private FacilityResultView resultView = null!;
    private bool loading, dirty, secondLengthMissing;

    public ConnectorWindow(AnalysisWindows windows, string? startupPath)
    {
        this.windows = windows;
        ClientSize = new Size(1070, 740);
        MinimumSize = new Size(870, 650);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        var run = AnalysisRunButton.For(this, () => analysisGeneration, Guard,
            ReadAnalysisInput, input => (Input: input, Result: ConnectorAnalysis.Calculate(input)),
            calculation => ShowResult(calculation.Input, calculation.Result), useF5: true, table: () => tables.Active);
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
        foreach (var n in Enumerable.Range(1, 5))
        {
            var sample = ConnectorExamples.Load(n);
            samples.DropDownItems.Add(sample.Name, null, (_, _) => { if (ConfirmLeave()) OpenDetail(sample, null); });
        }
        var toolbar = new ToolStrip { Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden };
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(run);
        toolbar.Items.AddRange([Button("새 분석", () => { if (ConfirmLeave()) NewTable(); }),
            Button("파일 열기", () => Open()), Button("저장", () => Save()), Button("다른 이름으로 저장", () => Save(true)),
            Button(Program.ConvertKhcsCommand, () => Guard(() =>
            {
                var input = tables.Active is null ? ReadInput() : tables.Exchange<ConnectorInput>();
                if (Program.ExportKhcs(this, path, file => ConnectorFiles.WriteOfficial(file, input)))
                    SetStatus(input.HasAdjacentRamp && input.Distance > ConnectorInput.AdjacentDistanceLimit
                        ? "KHCS 파일 변환 완료 · 파일에 연속 분류–합류 지정을 유지했습니다."
                        : "KHCS 파일 변환 완료");
            })),
            new ToolStripSeparator(), samples, run, export]);
        export.Click += (_, _) => Export();
        openProcedure.Click += (_, _) =>
        {
            if (result?.Procedure == ConnectorProcedure.Weaving) windows.ShowWeaving();
            else if (result?.Procedure == ConnectorProcedure.DownstreamBasic) windows.ShowHighway();
        };

        sketch = new ConnectorSketch(ReadInput) { Dock = DockStyle.Fill, Height = 160 };
        var input = new TabPage("상세 입력") { Controls = { Scrolling(BuildInput()) } };
        resultView = new FacilityResultView(() => Scrolling(BuildOutput()), openProcedure, capacities, calculations);
        var output = new TabPage("분석 결과") { Controls = { resultView } };
        SectionTableView.PrepareDetailPage(input);
        tabs.AddPages(tables.Page, input, output);
        InitTable();
        var bar = new StatusStrip();
        bar.Items.Add(status);
        Controls.Add(FacilityInputLayout.View("고속도로 연결로 접속부", 3, resultView.WithTabCommand(tabs)));
        Controls.Add(toolbar);
        Controls.Add(bar);

        foreach (var value in new[] { mainSpeed, rampSpeed, length, secondLength, distance, pairedDistance, slope, slopeLength, phf, k, d }
            .Concat(traffic.SelectMany(row => row)).Concat(gradePercent).Concat(gradeLengths)
            .Concat(majorRoads.SelectMany(road => new[] { road.Lanes, road.Capacity })))
            value.ValueChanged += (_, _) => Changed();
        foreach (var checkbox in individualGrade)
            checkbox.CheckedChanged += (_, _) => Changed();
        laneChange.CheckedChanged += (_, _) => Changed();
        major.CheckedChanged += (_, _) => Changed();
        foreach (var combo in new[] { mode, type, side, arrangement, betaTerrain, mainLanes, rampLanes, demand, target }.Concat(majorRoads.Select(road => road.Speed)))
            combo.SelectedIndexChanged += (_, _) => Changed();
        name.TextChanged += (_, _) => Changed();
        route.TextChanged += (_, _) => Changed();

        FacilityDetails.InCard("connector", "route", route);
        FacilityDetails.InCard("connector", "geometry", slope, slopeLength, betaTerrain);
        NewTable();
        FacilityInputLayout.RegisterNumericDefaults(this);
        DefaultHints.RecordField(phf);
        if (startupPath is not null) Shown += (_, _) => Open(startupPath);
    }

    private Control BuildInput()
    {
        var content = Stack();
        var fields = Columns(3);
        fields.Controls.Add(Fields("기본 정보", ("구간명", name), ("노선명", route), ("분석 유형", mode),
            ("수요 입력 방식", demand), ("설계시간계수 K", k), ("중방향계수 D", d), ("목표 서비스수준", target)));
        fields.Controls.Add(Fields("접속 형태", ("합류·분류", type), ("접속 위치", side), ("인접 연결로", arrangement),
            ("편도 본선 차로 수", mainLanes), ("연결로 차로 수", rampLanes), ("가·감속차로 길이 (m)", length),
            ("추가 길이 L2 (m)", secondLength), ("인접 연결로 거리 (m)", distance),
            ("본선 차로 추가·축소", laneChange), ("연계 지점 거리 (m, 없으면 0)", pairedDistance), ("고속도로 간 접속부", major),
            ("공통 경사도 (%)", slope), ("공통 경사구간 길이 (m)", slopeLength), ("KHCS 지형 분류", betaTerrain)));
        fields.Controls.Add(Fields("속도·교통", ("본선 속도 (km/h)", mainSpeed), ("연결로 속도 (km/h)", rampSpeed), ("첨두시간계수 PHF", phf)));
        content.Controls.Add(FacilityInputLayout.DiagramCard(sketch));
        content.Controls.Add(FacilityInputLayout.CardFlow(fields.Controls.Cast<Control>().ToArray()));
        content.Controls.Add(BuildMajorRoads());
        content.Controls.Add(BuildTraffic());
        content.Controls.Add(BuildGrades());
        fields.Dispose();
        return content;
    }

    private Control BuildMajorRoads()
    {
        var table = Columns(4);
        table.Padding = new Padding(5);
        string[] headings = ["도로", "차로 수", "설계속도 (km/h)", "용량 (승용차/시, 0이면 기본값)"];
        for (var i = 0; i < headings.Length; i++)
            table.Controls.Add(new Label { Text = headings[i], AutoSize = true }, i, 0);
        for (var i = 0; i < majorRoads.Length; i++)
        {
            var road = majorRoads[i];
            table.Controls.Add(road.Name, 0, i + 1);
            table.Controls.Add(road.Lanes, 1, i + 1);
            table.Controls.Add(road.Speed, 2, i + 1);
            table.Controls.Add(road.Capacity, 3, i + 1);
        }
        majorFields.Controls.Add(table);
        return majorFields;
    }

    private Control BuildTraffic()
    {
        var table = Columns(5);
        table.Padding = new Padding(5);
        string[] labels = ["교통류", "교통량", "소형 중차량 (%)", "중형 중차량 (%)", "대형 중차량 (%)"];
        for (var col = 0; col < labels.Length; col++)
            table.Controls.Add(col == 1 ? trafficHeading : new Label { Text = labels[col], AutoSize = true }, col, 0);
        for (var row = 0; row < traffic.Length; row++)
        {
            legLabels[row].AutoSize = true;
            legLabels[row].Anchor = AnchorStyles.Left;
            table.Controls.Add(legLabels[row], 0, row + 1);
            for (var col = 0; col < traffic[row].Length; col++)
            {
                traffic[row][col].Anchor = AnchorStyles.Left | AnchorStyles.Right;
                table.Controls.Add(traffic[row][col], col + 1, row + 1);
            }
        }
        return new GroupBox { Text = "교통량·차종 구성", Dock = DockStyle.Top, AutoSize = true, Controls = { table } };
    }

    private Control BuildGrades()
    {
        var table = Columns(4);
        table.Padding = new Padding(5);
        table.RowCount = gradeLabels.Length + 1;
        for (var row = 0; row < table.RowCount; row++) table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        string[] headers = ["교통류", "개별 적용", "경사도 (%)", "경사구간 길이 (m)"];
        for (var column = 0; column < headers.Length; column++)
            table.Controls.Add(new Label { Text = headers[column], AutoSize = true }, column, 0);
        for (var index = 0; index < gradeLabels.Length; index++)
        {
            gradeLabels[index].AutoSize = true;
            gradeLabels[index].Anchor = AnchorStyles.Left;
            individualGrade[index].AutoSize = true;
            gradePercent[index].Anchor = gradeLengths[index].Anchor = AnchorStyles.Left | AnchorStyles.Right;
            table.Controls.Add(gradeLabels[index], 0, index + 1);
            table.Controls.Add(individualGrade[index], 1, index + 1);
            table.Controls.Add(gradePercent[index], 2, index + 1);
            table.Controls.Add(gradeLengths[index], 3, index + 1);
        }
        return new GroupBox { Text = "교통류별 경사 · 미선택 시 공통 경사", Dock = DockStyle.Top, AutoSize = true, Controls = { table } };
    }

    private Control BuildOutput()
    {
        var content = Stack();
        foreach (var label in new[] { "용량 검토 지점", "환산 수요 (승용차/시)", "용량 (승용차/시)", "판정" })
            capacities.Columns.Add($"c{capacities.Columns.Count}", label);
        foreach (var label in new[] { "산정 항목", "값", "단위·근거" })
            calculations.Columns.Add($"c{calculations.Columns.Count}", label);
        capacities.Columns[0].FillWeight = 125;
        capacities.Columns[3].MinimumWidth = DesktopTheme.Px(capacities, 72);
        calculations.Columns[0].FillWeight = 140;
        content.Controls.Add(openProcedure);
        content.Controls.Add(capacities);
        content.Controls.Add(calculations);
        return content;
    }

    private HighwayMode Mode => (HighwayMode)mode.SelectedIndex;
    private ConnectorInput ReadInput() => new()
    {
        Name = name.Text.Trim(), Route = route.Text.Trim(), Mode = Mode, Type = (ConnectorType)type.SelectedIndex,
        Side = (ConnectorSide)side.SelectedIndex,
        ChangesMainlineLanes = laneChange.Checked, PairedJunctionDistance = pairedDistance.Value,
        Major = major.Checked ? new(ReadMajorRoad(0), ReadMajorRoad(1), ReadMajorRoad(2)) : null,
        HasAdjacentRamp = arrangement.SelectedIndex == 1, MainLanes = mainLanes.SelectedIndex + 2,
        RampLanes = rampLanes.SelectedIndex + 1, MainSpeed = mainSpeed.Value, RampSpeed = rampSpeed.Value,
        Length = length.Value, SecondLength = secondLength.Value, Distance = distance.Value, Slope = slope.Value,
        KhcsSlopingTerrain = betaTerrain.SelectedIndex switch { 1 => false, 2 => true, _ => null },
        SecondLengthMissing = secondLengthMissing && rampLanes.SelectedIndex == 1 && secondLength.Value == 0,
        SlopeLength = slopeLength.Value, Phf = phf.Value, K = k.Value, D = d.Value,
        Demand = (HighwayDesignDemand)demand.SelectedIndex, Target = (HighwayServiceLevel)target.SelectedIndex,
        Main = ReadLeg(0), Ramp = ReadLeg(1), Adjacent = ReadLeg(2),
    };

    private ConnectorMajorRoad ReadMajorRoad(int index)
    {
        var road = majorRoads[index];
        return new((int)road.Lanes.Value, 80 + 20 * road.Speed.SelectedIndex, road.Capacity.Value);
    }

    private ConnectorTraffic ReadLeg(int index)
    {
        var row = traffic[index];
        return new(row[0].Value, row[2].Value, row[1].Value, row[3].Value)
        {
            Grade = individualGrade[index].Checked ? new(gradePercent[index].Value, gradeLengths[index].Value) : null,
        };
    }

    private void LoadInput(ConnectorInput input, string? destination, bool showTable = false)
    {
        loading = true;
        try
        {
            name.Text = input.Name; route.Text = input.Route; mode.SelectedIndex = (int)input.Mode;
            type.SelectedIndex = (int)input.Type; side.SelectedIndex = (int)input.Side;
            laneChange.Checked = input.ChangesMainlineLanes; pairedDistance.Value = input.PairedJunctionDistance;
            major.Checked = input.Major is not null;
            var roads = input.Major ?? new ConnectorMajorJunction(new(3), new(2), new(4));
            var configurations = new[] { roads.Main, roads.Branch, roads.Through };
            for (var i = 0; i < configurations.Length; i++)
            {
                var settings = configurations[i];
                var road = majorRoads[i];
                road.Lanes.Value = settings.Lanes; road.Speed.SelectedIndex = (settings.DesignSpeed - 80) / 20;
                road.Capacity.Value = settings.Capacity;
            }
            arrangement.SelectedIndex = input.HasAdjacentRamp ? 1 : 0;
            mainLanes.SelectedIndex = input.MainLanes - 2; rampLanes.SelectedIndex = input.RampLanes - 1;
            mainSpeed.Value = input.MainSpeed; rampSpeed.Value = input.RampSpeed; length.Value = input.Length;
            secondLengthMissing = input.SecondLengthMissing;
            secondLength.Value = input.SecondLength; distance.Value = input.Distance; slope.Value = input.Slope;
            betaTerrain.SelectedIndex = input.KhcsSlopingTerrain switch { true => 2, false => 1, null => 0 };
            slopeLength.Value = input.SlopeLength; phf.Value = input.Phf; k.Value = input.K; d.Value = input.D;
            demand.SelectedIndex = (int)input.Demand; target.SelectedIndex = (int)input.Target;
            var legs = new[] { input.Main, input.Ramp, input.Adjacent };
            for (var index = 0; index < traffic.Length; index++)
            {
                var leg = legs[index];
                traffic[index][0].Value = leg.Volume; traffic[index][1].Value = leg.Light;
                traffic[index][2].Value = leg.Middle; traffic[index][3].Value = leg.Heavy;
                individualGrade[index].Checked = leg.Grade is not null;
                gradePercent[index].Value = leg.Grade?.Percent ?? input.Slope;
                gradeLengths[index].Value = leg.Grade?.Length ?? input.SlopeLength;
            }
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
        var model = ReadInput();
        var merge = model.Type == ConnectorType.Merge;
        var design = model.Mode == HighwayMode.Design;
        var ordinary = !model.ChangesMainlineLanes && model.Major is null;
        ShowField(betaTerrain, ordinary);
        majorFields.Visible = model.Major is not null;
        string[] roadNames = merge ? ["합류 전 본선", "합류 전 유입 고속도로", "합류 후 본선"]
            : ["분류 전 본선", "분류 후 유출 고속도로", "분류 후 본선"];
        for (var i = 0; i < majorRoads.Length; i++)
        {
            var road = majorRoads[i];
            road.Name.Text = roadNames[i];
            road.Lanes.AccessibleName = $"{roadNames[i]} 차로 수";
            road.Speed.AccessibleName = $"{roadNames[i]} 설계속도";
            road.Capacity.AccessibleName = $"{roadNames[i]} 용량";
        }
        ShowField(mainLanes, model.Major is null);
        ShowField(rampLanes, model.Major is null);
        ShowField(demand, model.Mode != HighwayMode.Operation);
        ShowField(k, model.UsesAadt);
        ShowField(d, model.UsesAadt);
        ShowField(target, design && ordinary);
        ShowField(secondLength, ordinary && model.RampLanes == 2);
        ShowField(distance, ordinary && model.HasAdjacentRamp);
        ShowField(arrangement, ordinary);
        ShowField(laneChange, true, merge ? "본선 차로 추가" : "본선 차로 축소");
        ShowField(pairedDistance, model.ChangesMainlineLanes, merge ? "하류 유출 연결로까지 (m, 없으면 0)" : "상류 차로 추가 지점까지 (m, 없으면 0)");
        var lane = merge ? "가속차로" : "감속차로";
        var first = model.RampLanes == 2 ? " L1" : "";
        var prefix = design ? "최소 검토 " : "";
        var speedKind = model.Mode == HighwayMode.Operation ? "자유속도" : "설계속도";
        ShowField(mainSpeed, model.Major is null, $"본선 {speedKind} (km/h)");
        ShowField(rampSpeed, model.Major is null, $"연결로 {speedKind} (km/h)");
        ShowField(length, ordinary, $"{prefix}{lane}{first} (m)");
        legLabels[0].Text = merge ? "합류 전 본선" : "분류 전 본선";
        legLabels[1].Text = model.Major is null ? (merge ? "유입 연결로" : "유출 연결로")
            : (merge ? "유입 고속도로" : "유출 고속도로");
        legLabels[2].Text = merge ? "상류 분류 연결로" : "하류 합류 연결로";
        legLabels[2].Visible = ordinary && model.HasAdjacentRamp;
        trafficHeading.Text = model.UsesAadt ? "AADT (대/일)" : model.Mode == HighwayMode.Operation ? "교통량 (대/시)" : "DDHV (대/시)";
        for (var index = 0; index < traffic.Length; index++)
        {
            var active = index < 2 || ordinary && model.HasAdjacentRamp;
            var legName = legLabels[index].Text;
            gradeLabels[index].Text = legName;
            gradeLabels[index].Visible = individualGrade[index].Visible = active;
            individualGrade[index].AccessibleName = $"{legName} 개별 경사 적용";
            gradePercent[index].Visible = gradeLengths[index].Visible = active && individualGrade[index].Checked;
            gradePercent[index].AccessibleName = $"{legName} 경사도 (%)";
            gradeLengths[index].AccessibleName = $"{legName} 경사구간 길이 (m)";
            var labels = new[] { trafficHeading.Text, "소형 중차량 비율", "중형 중차량 비율", "대형 중차량 비율" };
            for (var col = 0; col < traffic[index].Length; col++)
            {
                traffic[index][col].Visible = active;
                traffic[index][col].AccessibleName = $"{legName} {labels[col]}";
            }
        }
        sketch.Invalidate();
    }

    private void ClearResults()
    {
        analysisGeneration++;
        if (result is not null)
        {
            ClearCards();
            capacities.Rows.Clear();
            calculations.Rows.Clear();
        }
        result = null;
        export.Enabled = capacities.Visible = calculations.Visible = openProcedure.Visible = false;
    }

    private void ClearCards()
    {
        AnalysisPresentation.Clear(this);
        resultView.Clear();
    }

    private ConnectorInput ReadAnalysisInput()
    {
        if (phf.Value <= 0)
            throw new FacilityInputError("첨두시간계수(PHF)는 0 초과 1 이하여야 합니다.", phf);
        return ReadInput();
    }

    private void ShowResult(ConnectorInput input, ConnectorResult calculated)
    {
        analysisGeneration++;
        result = calculated;
        var figures = Summary(calculated)
            .Select(item => (item.Unit.Length == 0 ? item.Label : $"{item.Label} ({item.Unit})", item.Value)).ToArray();
        resultView.Present(HighwayReports.Explain(calculated), figures);
        AnalysisPresentation.Publish(this, "2026 도로용량편람",
            Summary(calculated).Select(item => (item.Unit.Length == 0 ? item.Label : $"{item.Label} ({item.Unit})", item.Value)).ToArray());
        capacities.Rows.Clear();
        foreach (var row in CapacityRows(calculated)) capacities.Rows.Add(row);
        calculations.Rows.Clear();
        foreach (var row in DetailRows(calculated)) calculations.Rows.Add(row);
        tabs.SelectedTab = (TabPage)resultView.Parent!;
        Fit(capacities);
        Fit(calculations);
        capacities.Visible = calculated.Checks.Length > 0;
        openProcedure.Text = calculated.Procedure == ConnectorProcedure.Weaving ? "엇갈림구간 열기" : "고속도로 기본구간 열기";
        openProcedure.Visible = calculated.Procedure is ConnectorProcedure.Weaving or ConnectorProcedure.DownstreamBasic;
        export.Enabled = true;
        if (calculated.Procedure != ConnectorProcedure.InfluenceArea)
        {
            SetStatus(ProcedureLabel(calculated.Procedure));
            return;
        }
        var message = calculated.Design is { RecommendedLength: null }
            ? "검토 범위에서 목표 LOS를 충족하는 50m 단위 길이를 찾지 못했습니다."
            : calculated.Los == "F" ? "용량 한계에 도달한 지점이 있어 LOS F입니다." : $"{Modes[(int)Mode]} 완료";
        if (input.HasAdjacentRamp && !calculated.Input.HasAdjacentRamp)
            message += " · 연결로 간격이 500m를 초과해 독립 모형을 적용했습니다.";
        SetStatus(message);
    }

    private static string ProcedureLabel(ConnectorProcedure procedure) => procedure switch
    {
        ConnectorProcedure.DownstreamBasic => "하류 고속도로 기본구간 분석",
        ConnectorProcedure.RampCapacity => "연결로 자체 용량 검토",
        ConnectorProcedure.Weaving => "엇갈림구간 분석",
        ConnectorProcedure.MajorMerge => "고속도로 간 합류부 검토",
        ConnectorProcedure.MajorDiverge => "고속도로 간 분류부 검토",
        _ => "연결로 영향권 분석",
    };

    private static IEnumerable<(string Label, string Value, string Unit)> Summary(ConnectorResult value)
    {
        yield return ("접속부 통과 교통량", FacilityReport.Value(value.Observed, "0"), "대/시");
        if (value.Procedure != ConnectorProcedure.InfluenceArea)
        {
            if (value.Procedure == ConnectorProcedure.MajorDiverge && value.Density is { } upstreamDensity)
                yield return ("분류부 상류 400m 평균밀도", ResultNumber.Format(upstreamDensity, 1, ResultMeasure.LowerInclusive), "승용차/km/차로");
            else
                yield return ("용량 검토", value.Checks.All(check => check.Pass) ? "충족" : "한계 도달", "");
            yield return ("서비스수준", AnalysisResultDisplay.NotApplicable, "");
            yield return ("적용 분석 절차", ProcedureLabel(value.Procedure), "");
            yield break;
        }
        yield return ("영향권 밀도", ResultNumber.Format(value.Density, 1, ResultMeasure.LowerInclusive), "승용차/km/차로");
        yield return ("서비스수준", value.Los, "");
        if (value.Design is { } design)
            yield return ("50m 단위 권장 길이", design.RecommendedLength?.ToString("N0") ?? "미충족", "m");
    }

    private static IEnumerable<string[]> CapacityRows(ConnectorResult value)
    {
        foreach (var check in value.Checks)
            yield return [check.Name, FacilityReport.Value(check.Flow, "0"), ResultNumber.Format(check.Capacity, 0, ResultMeasure.Supply), check.Pass ? "충족" : "한계 도달"];
    }

    private static IEnumerable<string[]> DetailRows(ConnectorResult value)
    {
        if (value.Procedure != ConnectorProcedure.InfluenceArea)
        {
            if (value.Input.PairedJunctionDistance > 0)
                yield return ["연계 지점 거리", Number((double)value.Input.PairedJunctionDistance), "m · 부록 B.4"];
            if (value.Procedure == ConnectorProcedure.DownstreamBasic)
                yield return ["추가 후 본선 차로 수", (value.Input.MainLanes + 1).ToString("N0"), "차로"];
            if (value.Procedure is ConnectorProcedure.MajorMerge or ConnectorProcedure.MajorDiverge)
            {
                if (value.Input.Major is null)
                    yield return ["도로별 용량 검토", "고속도로 간 접속부를 선택해 도로별 차로 수와 용량을 입력하세요.", "부록 B.5"];
                else
                {
                    yield return ["도로별 용량", "직접 입력값 또는 설계속도별 기본 용량 × 차로 수", "부록 B.5·표 2-7"];
                    if (value.Density is { } density)
                        yield return ["상류 400m 평균밀도", Number(density), "승용차/km/차로 · 식 3B-5"];
                }
            }
            if (value.Procedure is ConnectorProcedure.DownstreamBasic or ConnectorProcedure.RampCapacity)
                yield return ["연결로 첨두승용차환산교통류율", FacilityReport.Value(value.Ramp.Peak, "0"), "승용차/시 · 식 3-1"];
            yield break;
        }
        yield return ["본선 첨두승용차환산교통류율", FacilityReport.Value(value.Main.Peak, "0"), "승용차/시 · 식 3-1"];
        if (value.Input.MainLanes == 5)
        {
            yield return ["제5차로 추정 교통량", FacilityReport.Value(value.FifthLaneFlow, "0"), "승용차/시 · 표 3B-3·3B-4"];
            yield return ["본선 유효 4차로 교통량", FacilityReport.Value(value.EffectiveMainFlow, "0"), "승용차/시 · 식 3B-3·3B-4"];
        }
        yield return ["연결로 첨두승용차환산교통류율", FacilityReport.Value(value.Ramp.Peak, "0"), "승용차/시 · 식 3-1"];
        yield return ["본선 중차량 보정계수", value.Main.HeavyVehicleFactor.ToString("0.000"), "식 3-2"];
        yield return ["연결로 중차량 보정계수", value.Ramp.HeavyVehicleFactor.ToString("0.000"), "식 3-2"];
        if (value.Adjacent is { } adjacent)
        {
            yield return ["인접 연결로 첨두승용차환산교통류율", FacilityReport.Value(adjacent.Peak, "0"), "승용차/시 · 식 3-1"];
            yield return ["인접 연결로 중차량 보정계수", adjacent.HeavyVehicleFactor.ToString("0.000"), "식 3-2"];
        }
        var leftSide = value.Input.Side == ConnectorSide.Left;
        var ratioSource = leftSide ? "표 3B-5" : "표 3-5·3-6 / 부록 B.1";
        yield return ["영향권 비율", value.InfluenceRatio.ToString("0.000"), ratioSource];
        yield return [leftSide ? "좌측 2차로 교통량" : "우측 2차로 교통량", FacilityReport.Value(value.OuterLaneFlow, "0"), "승용차/시 · 식 3-11·3-12"];
        if (value.Input.RampLanes == 2)
            yield return ["유효 가·감속차로 길이", Number(value.EffectiveLength), "m · 2L1 + L2"];
        if (value.Design is { } design)
        {
            yield return ["목표 서비스수준", value.Input.Target.ToString(), "표 3-3"];
            yield return ["목표 충족 최소 검토 길이", design.MinimumLength is double minimum ? Number(minimum) : "—", "m · 1m 간격"];
        }
    }

    internal void Open(string? requested = null)
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        Guard(() =>
        {
            if (SignalFiles.IsSignal(file)) { windows.ShowSignal(file); return; }
            if (TwoLaneFiles.IsTwoLane(file)) { windows.ShowTwoLane(file); return; }
            if (MultilaneFiles.IsMultilane(file)) { windows.ShowMultilane(file); return; }
            if (CorridorFiles.IsCorridor(file)) { windows.ShowCorridor(file); return; }
            if (WeavingFiles.IsWeaving(file)) { windows.ShowWeaving(file); return; }
            if (HighwayFiles.IsHighway(file)) { windows.ShowHighway(file); return; }
            if (!ConnectorFiles.IsConnector(file)) { windows.ShowUnsignalized(file); return; }
            if (!ConfirmLeave()) return;
            var imported = !HighwayFiles.IsProjectPath(file);
            if (tables.IsTable(file)) { tables.Open(file); LoadInput(new(), file, showTable: true); }
            else OpenDetail(ConnectorFiles.Read(file), imported ? null : file);
            RecentFiles.AddOpened(file);
            if (imported) SetStatus(secondLengthMissing ? "KHCS 파일 가져오기 완료 · 분석에 필요한 추가 길이 L2를 입력하세요."
                : $"{Path.GetFileName(file)} 가져오기 완료 · .khca26으로 저장할 수 있습니다.");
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
            if (tables.Active is null) ConnectorFiles.Write(destination, ReadInput());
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
            Write("분석", $"고속도로 연결로 접속부 · {Modes[(int)value.Input.Mode]}");
            foreach (var (label, text, unit) in Summary(value)) Write(label, text, unit);
            writer.WriteLine();
            Write("용량 검토 지점", "환산 수요 (승용차/시)", "용량 (승용차/시)", "판정");
            foreach (var row in CapacityRows(value)) Write(row);
            writer.WriteLine();
            Write("산정 항목", "값", "단위·근거");
            foreach (var row in DetailRows(value)) Write(row);
            SaveLocation.RememberFile(dialog.FileName);
            SetStatus("결과 CSV 저장 완료");
        });
    }

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action, message => status.Text = message);

    private void SetStatus(string message)
    {
        var title = path is null ? TableTitle ?? name.Text : Path.GetFileName(path);
        Text = $"연결로 접속부 · {Program.ProductName}{(title.Length == 0 ? "" : $" · {title}")}{(dirty ? " *" : "")}";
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

    private static void ShowField(Control control, bool show, string? text = null)
    {
        var parent = (TableLayoutPanel)control.Parent!;
        var label = parent.Controls.OfType<Label>().Single(item => parent.GetRow(item) == parent.GetRow(control));
        if (text is not null) label.Text = control.AccessibleName = text;
        label.Visible = control.Visible = show;
    }

    private static void Fit(DataGridView grid)
    {
        grid.Visible = true;
        grid.Height = grid.ColumnHeadersHeight + grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 4;
        grid.ClearSelection();
    }


    private static string Number(double value) => (Math.Floor(Math.Round(value * 10, 9)) / 10).ToString("N1", CultureInfo.CurrentCulture);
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
