using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class PedestrianWindow : Form, IFacilityTableDocument, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => tables.ImportedTitle ?? name.Text;
    bool IAnalysisDocument.IsDirty => edits.IsDirty;
    private readonly DocumentEdits edits = new();
    private (PedestrianInput Input, PedestrianResult Result)? analyzed;

    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet()
    {
        if (analyzed is not { } value)
            throw new InvalidDataException("보행자시설 분석을 먼저 실행하세요.");
        return FacilityAnalysisSheets.Pedestrian(value.Input, value.Result);
    }

    private readonly TextBox name = new() { Width = 240 };
    private readonly ComboBox facility = Choice("보행자도로", "계단", "대기공간");
    private readonly ComboBox mode = Choice("운영 분석", "계획·설계 분석");
    private readonly ComboBox peak = Choice("5분", "10분", "15분");
    private static readonly int[] PeakDurations = [5, 10, 15];
    private readonly ComboBox target = Choice("A", "B", "C", "D", "E");
    private readonly ToggleSwitch direct = new() { AutoSize = true };
    private readonly SectionTabs mainTabs;
    private readonly AnalysisWindows windows;
    private readonly FacilityInputTabs tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage obstacleTab = new("보행지장시설");
    private readonly TabPage resultTab = new("분석 결과");
    private readonly DataGridView obstacles = new() { Dock = DockStyle.Fill,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    private static readonly string[] ObstaclePositions = ["왼쪽", "중앙", "오른쪽", "미지정"];
    private readonly DataGridView results = AnalysisResultTable.Grid(["산정 항목", "값", "단위·근거"], [], hoverOnly: true);
    private readonly FacilityResultView resultView;
    private readonly ToolStripStatusLabel status = new();
    private readonly TableLayoutPanel table = FacilityInputLayout.FormRows();
    private readonly TableLayoutPanel geometry = FacilityInputLayout.FormRows();
    private readonly TableLayoutPanel demand = FacilityInputLayout.FormRows();
    private readonly (Label Caption, TextBox Box) width;
    private readonly (Label Caption, TextBox Box) obstruction;
    private readonly (Label Caption, TextBox Box) people;
    private readonly (Label Caption, TextBox Box) speed;
    private readonly (Label Caption, TextBox Box) length;
    private readonly Label targetLabel;
    private readonly Label peakLabel;
    private readonly FacilityPreview facilityPreview;
    private readonly Label directLabel;
    private readonly RoundedGroupBox geometryCard;
    private string? path;

    public PedestrianWindow(AnalysisWindows windows, string? requested = null)
    {
        this.windows = windows;
        Text = $"보행자시설 · {Program.ProductName}";
        ClientSize = new(800, 530);
        MinimumSize = new(645, 445);
        StartPosition = FormStartPosition.CenterScreen;
        (Label, TextBox) NumberField(TableLayoutPanel rows, string label)
        {
            var box = new TextBox { Width = 115 };
            return (FacilityInputLayout.AddField(rows, label, box), box);
        }
        FacilityInputLayout.AddField(table, "시설 명칭", name);
        FacilityInputLayout.AddField(table, "시설 유형", facility);
        FacilityInputLayout.AddField(table, "분석 모드", mode);
        directLabel = FacilityInputLayout.AddField(table, "입력 방식", direct);
        width = NumberField(geometry, "폭 또는 면적");
        length = NumberField(geometry, "세로");
        obstruction = NumberField(geometry, "방해폭원");
        peakLabel = FacilityInputLayout.AddField(demand, "첨두 조사 시간", peak);
        people = NumberField(demand, "보행량");
        FacilityInputLayout.GroupWholeQuantities(people.Box);
        speed = NumberField(demand, "보행속도");
        targetLabel = FacilityInputLayout.AddField(demand, "목표 서비스수준", target);
        facility.SelectedIndexChanged += (_, _) => UpdateFields();
        mode.SelectedIndexChanged += (_, _) => UpdateFields();
        direct.CheckedChanged += (_, _) => UpdateFields();
        peak.SelectedIndexChanged += (_, _) => UpdateFields();
        var side = new DataGridViewComboBoxColumn { HeaderText = "위치" };
        side.Items.AddRange(ObstaclePositions);
        obstacles.Columns.Add("name", "지장시설");
        obstacles.Columns.Add(side);
        obstacles.Columns.Add("width", "방해폭원 (m)");
        obstacles.DefaultValuesNeeded += (_, e) => e.Row.Cells[1].Value = ObstaclePositions[3];
        obstacles.RowsAdded += (_, _) => UpdateObstructionEntry();
        obstacles.RowsRemoved += (_, _) => UpdateObstructionEntry();
        var catalog = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = "표준 지장시설" };
        foreach (var item in PedestrianObstacleCatalog.Entries)
            catalog.Items.Add($"{item.Name} ({item.Width:G} m)");
        catalog.SelectedIndex = 0;
        var addObstacle = new Button { Text = "지장시설 추가", AutoSize = true };
        addObstacle.Click += (_, _) =>
        {
            if (!obstacles.EndEdit()) return;
            var row = AddObstacle(PedestrianObstacleCatalog.Entries[catalog.SelectedIndex]);
            obstacles.CurrentCell = obstacles.Rows[row].Cells[1];
            edits.MarkChanged();
        };
        var catalogBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false };
        catalogBar.Controls.AddRange([new Label { Text = "표준 지장시설", AutoSize = true, Margin = new(4, 8, 6, 0) },
            catalog, addObstacle]);
        obstacleTab.Controls.Add(obstacles);
        obstacleTab.Controls.Add(catalogBar);
        resultView = new FacilityResultView(() => FacilityInputLayout.GridCard("보행자시설 산정 결과", results), results);
        resultTab.Controls.Add(resultView);
        geometryCard = FacilityInputLayout.FormCard("시설 조건", geometry);
        tabs.TabPages.AddRange([
            new("기본 조건") { Controls = { FacilityInputLayout.Cards(
                FacilityInputLayout.FormCard("기본 정보", table), geometryCard,
                FacilityInputLayout.FormCard("보행 조건", demand)) } },
            resultTab,
        ]);
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        var run = AnalysisRunButton.For(this, () => edits.Revision, Guard,
            ReadAnalysisInput, input => (Input: input, Result: PedestrianAnalysis.Calculate(input)),
            calculation => ShowResult(calculation.Input, calculation.Result), table: () => tables.Active);
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(run);
        void Command(string label, Action action) => toolbar.Items.Add(label, null, (_, _) => Guard(action));
        Command("새 분석", NewTable);
        Command("파일 열기", () => Open());
        Command("저장", Save);
        Command("다른 이름으로 저장", () => Save(saveAs: true));
        Command(Program.ConvertKhcsCommand, () =>
        {
            var input = tables.Active is null ? ReadInput() : tables.Exchange<PedestrianInput>();
            if (Program.ExportKhcs(this, path, file => PedestrianFiles.WriteOfficial(file, input)))
            {
                var notices = new List<string> { "KHCS 내보내기 완료" };
                if (input.PeakMinutes != 15) notices.Add("관측 인원을 15분 기준으로 환산했습니다.");
                if (PedestrianFiles.KhcsObstaclePrecisionNotice(input) is { } notice) notices.Add(notice);
                status.Text = string.Join(" · ", notices);
            }
        });
        toolbar.Items.Add(run);
        var examples = AnalysisToolbarRenderer.HandbookExamples();
        string[] exampleLabels =
        [
            "보행자도로 운영",
            "계단 운영",
            "대기공간 운영",
            "보행자도로 설계",
            "계단 설계",
            "대기공간 설계",
        ];
        for (var i = 1; i <= 6; i++)
        {
            var number = i;
            examples.DropDownItems.Add($"예제 {i} · {exampleLabels[i - 1]}", null, (_, _) => OpenDetail(PedestrianExamples.Load(number), null));
        }
        toolbar.Items.Add(examples);
        var strip = new StatusStrip();
        strip.Items.Add(status);
        facilityPreview = new FacilityPreview(DrawFacility);
        peak.SelectedIndexChanged += (_, _) => UpdateFacilityPreview();
        foreach (var box in new[] { width.Box, length.Box, obstruction.Box, people.Box })
            box.TextChanged += (_, _) => UpdateFacilityPreview();
        facility.SelectedIndexChanged += (_, _) => UpdateFacilityPreview();
        mode.SelectedIndexChanged += (_, _) => UpdateFacilityPreview();
        direct.CheckedChanged += (_, _) => UpdateFacilityPreview();
        obstacles.CellValueChanged += (_, _) => UpdateFacilityPreview();
        obstacles.RowsAdded += (_, _) => UpdateFacilityPreview();
        obstacles.RowsRemoved += (_, _) => UpdateFacilityPreview();
        mainTabs = FacilityInputLayout.Pages(tables, tabs, resultTab, facilityPreview);
        Controls.Add(FacilityInputLayout.View("보행자시설", 13, resultView.WithTabCommand(mainTabs)));
        Controls.Add(toolbar);
        Controls.Add(strip);
        edits.Changed += () => analyzed = null;
        InitTable();
        edits.Attach(this, () => Guard(Save), name, facility, mode, peak, target, direct, width.Box, obstruction.Box, people.Box, speed.Box, length.Box, obstacles);
        obstructionDetails = FacilityDetails.InCard("pedestrian", "stairGrip", obstruction.Box);
        speedDetails = FacilityDetails.InCard("pedestrian", "walkingSpeed", speed.Box);
        NewTable();
        UpdateFacilityPreview();
        if (requested is not null) Open(requested);
    }

    private static ComboBox Choice(params string[] values)
    {
        var box = new ComboBox { Width = 182, DropDownStyle = ComboBoxStyle.DropDownList };
        box.Items.AddRange(values);
        return box;
    }

    private FacilityDetails? obstructionDetails, speedDetails;

    private void UpdateFields()
    {
        var design = mode.SelectedIndex == 1;
        var waiting = facility.SelectedIndex == 2;
        var walkway = facility.SelectedIndex == 0;
        static void Configure((Label Caption, TextBox Box) field, bool visible, string caption)
        {
            field.Caption.Visible = field.Box.Visible = visible;
            field.Caption.Text = field.Box.AccessibleName = caption;
        }
        var showVariant = design ? !waiting : !walkway;
        directLabel.Visible = direct.Visible = showVariant;
        direct.Text = design ? "분당 보행량 직접 입력" : waiting ? "면적 직접 입력" : "유효계단폭 직접 입력";
        Configure(width, !design, waiting ? direct.Checked ? "대기공간 면적 (㎡)" : "대기공간 가로 (m)" :
            walkway ? "실제보도폭 (m)" : direct.Checked ? "유효계단폭 (m)" : "실제계단폭 (m)");
        Configure(length, waiting && !design && !direct.Checked, "대기공간 세로 (m)");
        var showObstruction = !waiting && (design || walkway || !direct.Checked);
        if (geometryCard is not null) geometryCard.Visible = !design || !waiting;
        Configure(obstruction, showObstruction, walkway ? "총 방해폭원 (m)" : "손잡이 폭 (m)");
        if (obstructionDetails is not null)
        {
            obstructionDetails.Visible = showObstruction;
            obstructionDetails.ShowAsMain(walkway);
            obstructionDetails.UpdateSummary();
        }
        if (speedDetails is not null) speedDetails.Visible = walkway && !design;
        UpdateObstructionEntry();
        if (walkway && !tabs.TabPages.Contains(obstacleTab)) tabs.TabPages.Insert(1, obstacleTab);
        if (!walkway && tabs.TabPages.Contains(obstacleTab)) tabs.TabPages.Remove(obstacleTab);
        peakLabel.Visible = peak.Visible = !design && !waiting;
        var minutes = design ? 15 : SelectedPeakMinutes;
        Configure(people, true, waiting ? design ? "목표 대기자 수 (인)" : "최대 대기자 수 (인)" :
            design && direct.Checked ? "목표 보행량 (인/분)" : $"첨두 {minutes}분 보행량 (인/{minutes}분)");
        Configure(speed, walkway && !design, "보행속도 (m/분, 선택)");
        targetLabel.Visible = target.Visible = design;
    }

    private int SelectedPeakMinutes => peak.SelectedIndex < 0 ? 15 : PeakDurations[peak.SelectedIndex];

    private void UpdateObstructionEntry()
    {
        var hasObstacles = facility.SelectedIndex == 0 && obstacles.Rows.Cast<DataGridViewRow>().Any(row => !row.IsNewRow);
        if (facility.SelectedIndex == 0)
            obstruction.Caption.Visible = obstruction.Box.Visible = !hasObstacles;
    }

    private void LoadInput(PedestrianInput input, string? source = null, bool showTable = false)
    {
        if (!Enum.IsDefined(input.Facility) || !Enum.IsDefined(input.Mode))
            throw new InvalidDataException("보행자시설 유형과 분석 모드를 확인하세요.");
        var peakIndex = Array.IndexOf(PeakDurations, input.PeakMinutes);
        if (peakIndex < 0 && input.Mode == PedestrianMode.Operation && input.Facility != PedestrianFacility.WaitingArea)
            throw new InvalidDataException("첨두 조사 시간은 5·10·15분 중 선택하세요.");
        path = source;
        name.Text = input.Name;
        facility.SelectedIndex = (int)input.Facility - 1;
        mode.SelectedIndex = (int)input.Mode - 1;
        direct.Checked = input.Direct;
        peak.SelectedIndex = peakIndex >= 0 ? peakIndex : 2;
        width.Box.Text = input.Width.ToString(CultureInfo.CurrentCulture);
        obstruction.Box.Text = (input.Obstacles is { Count: > 0 } ? 0 : input.Obstruction).ToString(CultureInfo.CurrentCulture);
        obstacles.Rows.Clear();
        foreach (var obstacle in input.Obstacles ?? []) AddObstacle(obstacle);
        people.Box.Text = FacilityInputLayout.WholeQuantity(input.People);
        speed.Box.Text = input.WalkingSpeed == 0 ? "" : input.WalkingSpeed.ToString(CultureInfo.CurrentCulture);
        length.Box.Text = input.AreaLength.ToString(CultureInfo.CurrentCulture);
        target.SelectedItem = input.TargetLos;
        UpdateFields();
        mainTabs.Present(showTable);
        tabs.SelectedIndex = 0;
        analyzed = null;
        results.Rows.Clear();
        AnalysisPresentation.Clear(this);
        resultView.Clear();
        FacilityDetails.AfterLoad(this, source is not null);
        status.Text = source is null ? "분석 조건을 입력하세요." : $"{Path.GetFileName(source)} 열기 완료";
        edits.Reset(replaceInput: true);
    }

    private int AddObstacle(PedestrianObstacle obstacle)
    {
        var position = obstacle.Side == PedestrianObstacleSide.Unspecified ? 3 : (int)obstacle.Side;
        if (position is < 0 or > 3) throw new InvalidDataException("보행지장시설 위치를 확인하세요.");
        var row = obstacles.Rows.Add(obstacle.Name, ObstaclePositions[position], obstacle.Width);
        obstacles.Rows[row].Tag = obstacle;
        return row;
    }

    private PedestrianInput ReadInput(bool forAnalysis = false)
    {
        // Input controls are on the first tab. Their labels determine which values the active analysis uses.
        var design = mode.SelectedIndex == 1;
        var waiting = facility.SelectedIndex == 2;
        var walkway = facility.SelectedIndex == 0;
        var detailed = new List<PedestrianObstacle>();
        if (walkway)
        {
            if (!obstacles.EndEdit()) throw new InvalidDataException("보행지장시설 입력을 확인하세요.");
            foreach (DataGridViewRow row in obstacles.Rows)
            {
                if (row.IsNewRow || row.Cells[2].Value is null && string.IsNullOrWhiteSpace(Convert.ToString(row.Cells[0].Value))) continue;
                var obstacleName = Convert.ToString(row.Cells[0].Value) ?? "";
                if (!double.TryParse(Convert.ToString(row.Cells[2].Value), NumberStyles.Float, CultureInfo.CurrentCulture, out var amount) ||
                    !double.IsFinite(amount) || amount < 0)
                    throw new FacilityInputError($"지장시설 {row.Index + 1}행의 방해폭원에 0 이상의 숫자를 입력하세요.", row.Cells[2]);
                var position = Array.IndexOf(ObstaclePositions, row.Cells[1].Value as string);
                var side = position is >= 0 and <= 2 ? (PedestrianObstacleSide)position : PedestrianObstacleSide.Unspecified;
                var catalogIndex = row.Tag is PedestrianObstacle previous && previous.Width == amount
                    ? previous.CatalogIndex : -1;
                detailed.Add(new(obstacleName, side, amount, catalogIndex));
            }
        }
        double Get((Label Caption, TextBox Box) field, bool applies)
        {
            if (!applies || string.IsNullOrWhiteSpace(field.Box.Text)) return 0;
            if (double.TryParse(field.Box.Text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var n) &&
                double.IsFinite(n) && (!forAnalysis || n >= 0)) return n;
            throw new FacilityInputError($"{field.Box.AccessibleName}에 0 이상의 숫자를 입력하세요.", field.Box);
        }
        return new()
        {
            Name = name.Text, Facility = (PedestrianFacility)(facility.SelectedIndex + 1), Mode = (PedestrianMode)(mode.SelectedIndex + 1),
            Direct = (design ? !waiting : !walkway) && direct.Checked,
            Width = Get(width, !design), AreaLength = Get(length, waiting && !design && !direct.Checked),
            People = Get(people, true), WalkingSpeed = Get(speed, walkway && !design),
            PeakMinutes = !design && !waiting ? SelectedPeakMinutes : 15,
            Obstruction = detailed.Count > 0 ? detailed.Sum(item => item.Width) :
                Get(obstruction, !waiting && (design || walkway || !direct.Checked)),
            Obstacles = detailed.Count > 0 ? detailed : null,
            TargetLos = target.SelectedItem?.ToString() ?? "",
        };
    }

    private void UpdateFacilityPreview()
    {
        var design = mode.SelectedIndex == 1;
        var waiting = facility.SelectedIndex == 2;
        var total = FacilityPreview.Number(width.Box.Text);
        var loss = PreviewObstruction();
        var effective = total >= loss ? total - loss : null;
        var caption = facility.SelectedIndex switch { 1 => "계단 단면", 2 => "대기공간 평면", _ => "보행자도로 단면" };
        var count = FacilityPreview.Display(FacilityPreview.Number(people.Box.Text), "인");
        var detail = design
            ? $"목표 보행·대기 수요와 서비스수준을 입력하면 필요한 {(waiting ? "면적" : "폭")}을 산정합니다."
            : waiting
                ? $"대기 면적 {FacilityPreview.Display(direct.Checked ? total : total * FacilityPreview.Number(length.Box.Text), "㎡")}  ·  대기 인원 {count}"
                : facility.SelectedIndex == 1 && direct.Checked
                    ? $"유효계단폭 {FacilityPreview.Display(total, " m")}  ·  보행량 {count}"
                    : $"전체 폭 {FacilityPreview.Display(total, " m")}  ·  차감 {FacilityPreview.Display(loss, " m")}  ·  유효폭 {FacilityPreview.Display(effective, " m")}";
        facilityPreview.UpdatePreview(caption, detail);
    }

    private double? PreviewObstruction()
    {
        if (facility.SelectedIndex == 1 && direct.Checked && mode.SelectedIndex == 0) return 0;
        if (facility.SelectedIndex == 0)
        {
            var rows = obstacles.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).ToArray();
            if (rows.Length > 0)
            {
                var amounts = rows.Select(row => FacilityPreview.Number(row.Cells[2].Value)).ToArray();
                return amounts.Any(value => value is null) ? null : amounts.Sum();
            }
        }
        return string.IsNullOrWhiteSpace(obstruction.Box.Text) ? 0 : FacilityPreview.Number(obstruction.Box.Text);
    }

    private void DrawFacility(FacilityDiagram diagram) => diagram.Pedestrian(facility.Text,
        FacilityPreview.Number(width.Box.Text), PreviewObstruction());

    private PedestrianInput ReadAnalysisInput()
    {
        analyzed = null;
        results.Rows.Clear();
        AnalysisPresentation.Clear(this);
        resultView.Clear();
        status.Text = "분석 결과 없음 · 입력을 확인하세요.";
        var input = ReadInput(forAnalysis: true);
        if (input.Facility == PedestrianFacility.WaitingArea)
        {
            if (input.People == 0)
                throw new FacilityInputError($"{people.Box.AccessibleName}에 0보다 큰 값을 입력하세요.", people.Box);
            if (input.Mode == PedestrianMode.Operation && input.Width == 0)
                throw new FacilityInputError($"{width.Box.AccessibleName}에 0보다 큰 값을 입력하세요.", width.Box);
            if (input.Mode == PedestrianMode.Operation && !input.Direct && input.AreaLength == 0)
                throw new FacilityInputError($"{length.Box.AccessibleName}에 0보다 큰 값을 입력하세요.", length.Box);
        }
        return input;
    }

    private void ShowResult(PedestrianInput input, PedestrianResult result)
    {
        analyzed = (input, result);
        results.Rows.Add(input.Mode == PedestrianMode.Design ? "목표 서비스수준" : "서비스수준", result.Los, "");
        void Row(string label, double? value, string unit, ResultMeasure? measure = null, int digits = 1)
        {
            if (value is not double number) return;
            var displayed = measure is { } rule ? ResultNumber.Format(number, digits, rule, grouped: false) : label switch
            {
                "필요 유효폭" => FacilityReport.Value(number, "0.00"),
                "유효폭" => FacilityReport.Value(number, "0.0"),
                _ => (Math.Floor(Math.Round(number * 10, 9)) / 10).ToString("0.0"),
            };
            var index = results.Rows.Add(label, displayed, unit);
            results[1, index].ToolTipText = number.ToString("G", CultureInfo.CurrentCulture);
        }
        if (input.PeakMinutes != 15) Row("첨두 조사 시간", input.PeakMinutes, "분");
        Row(input.Mode == PedestrianMode.Design ? "필요 유효폭" : "유효폭", result.EffectiveWidth, "m");
        Row("보행교통류율", result.Flow, "인/분/m", ResultMeasure.LowerInclusive);
        Row("설계 서비스 보행교통류율", result.ServiceFlow, "인/분/m", ResultMeasure.Supply);
        if (input.Facility == PedestrianFacility.WaitingArea && result.SpacePerPerson is double spacePerPerson)
            results.Rows.Add("점유공간", OtherFacilityReports.WaitingSpace(spacePerPerson, grouped: false), "㎡/인");
        else
            Row("점유공간", result.SpacePerPerson, "㎡/인");
        Row("보행밀도", result.Density, "인/㎡");
        if (result.StandardSpace is { } space && result.StandardDensity is { } density)
        {
            results.Rows.Add("점유공간 기준 (표 13-1)", space, "㎡/인");
            results.Rows.Add("보행밀도 기준 (표 13-1)", density, "인/㎡");
        }
        Row("대기공간 면적", result.Area, "㎡");
        Row("최소 실제폭", result.RequiredWidth, "m");
        Row("계산 대기공간 면적", result.RequiredArea, "㎡");
        if (result.RecommendedArea is double recommended && result.RequiredArea is double calculated && recommended - calculated > 1e-9)
            Row("설계 면적 (0.1㎡ 단위)", recommended, "㎡");
        var measure = (result.RequiredWidth, result.RequiredArea, result.Flow) switch
        {
            (double width, _, _) => ("최소 실제폭 (m)", FacilityReport.Value(width, "0.0")),
            (_, double area, _) => ("필요 면적 (㎡)", FacilityReport.Value(area, "0.0")),
            (_, _, double flow) => ("보행교통류율 (인/분/m)", ResultNumber.Format(flow, 1, ResultMeasure.LowerInclusive)),
            _ => ("점유공간 (㎡/인)", OtherFacilityReports.WaitingSpace(result.SpacePerPerson)),
        };
        resultView.Present(OtherFacilityReports.Pedestrian(input, result).Explain(),
            ("보행 인원 (인)", FacilityReport.Value(input.People, "0.##")), measure,
            (input.Mode == PedestrianMode.Design ? "목표 서비스수준" : "서비스수준", result.Los));
        mainTabs.SelectedTab = resultTab;
        AnalysisPresentation.Publish(this, "2026 도로용량편람", results);
        status.Text = input.Facility == PedestrianFacility.Walkway && input.Mode == PedestrianMode.Operation && input.WalkingSpeed == 0
            ? "보행속도 미입력으로 표 13-1의 서비스수준별 기준값을 표시했습니다."
            : "분석 완료";
    }

    internal void Open(string? requested = null) => Guard(() =>
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        if (tables.IsTable(file)) OpenTable(file);
        else OpenDetail(PedestrianFiles.Read(file), file);
        RecentFiles.AddOpened(file);
    });

    private void Save() => Save(saveAs: false);

    private void Save(bool saveAs)
    {
        var destination = saveAs ? null : path;
        var chooseFolder = false;
        if (destination is null || !HighwayFiles.IsProjectPath(destination))
        {
            using var dialog = SaveLocation.CreateDialog(Program.SaveProjectFilter, "khca26");
            if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
            destination = dialog.FileName;
            chooseFolder = true;
        }

        if (ProjectSavePath.Resolve(this, destination, out var migration) is not { } target) return;
        destination = target;
        if (tables.Active is null) PedestrianFiles.Write(destination, ReadInput());
        else tables.Save(destination);
        path = destination;
        if (chooseFolder) SaveLocation.RememberFile(destination);
        RecentFiles.Add(destination);
        status.Text = migration + "보행자시설 프로젝트 저장 완료";
        edits.Reset();
    }

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action);
}
