using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class PedestrianWindow : Form, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => name.Text;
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
    private readonly CheckBox direct = new() { AutoSize = true };
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage obstacleTab = new("보행지장시설");
    private readonly TabPage resultTab = new("분석 결과");
    private readonly DataGridView obstacles = new() { Dock = DockStyle.Fill,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    private readonly LinkLabel obstacleLink = new() { Text = "지장시설별로 입력", AutoSize = true, Margin = new(8, 6, 0, 0) };
    private static readonly string[] ObstaclePositions = ["왼쪽", "중앙", "오른쪽", "미지정"];
    private readonly DataGridView results = AnalysisResultTable.Grid(["분석 항목", "결과", "단위"], [], hoverOnly: true);
    private readonly FacilityResultView resultView;
    private readonly ToolStripStatusLabel status = new();
    private readonly TableLayoutPanel table = new() { Dock = DockStyle.Top, ColumnCount = 2, AutoSize = true, Padding = new Padding(10) };
    private readonly (Label Caption, TextBox Box) width;
    private readonly (Label Caption, TextBox Box) obstruction;
    private readonly (Label Caption, TextBox Box) people;
    private readonly (Label Caption, TextBox Box) speed;
    private readonly (Label Caption, TextBox Box) length;
    private readonly Label targetLabel;
    private readonly Label peakLabel;
    private readonly FacilityPreview facilityPreview;
    private string? path;

    public PedestrianWindow(AnalysisWindows windows, string? requested = null)
    {
        Text = $"보행자시설 · {Program.ProductName}";
        ClientSize = new(800, 530);
        MinimumSize = new(645, 445);
        StartPosition = FormStartPosition.CenterScreen;
        Label Add(string caption, Control control)
        {
            var label = new Label { Text = caption, AutoSize = true, Margin = new Padding(4, 6, 12, 4) };
            control.AccessibleName = caption;
            table.Controls.Add(label);
            table.Controls.Add(control);
            return label;
        }
        (Label, TextBox) NumberField(string label)
        {
            var box = new TextBox { Width = 115 };
            return (Add(label, box), box);
        }
        Add("시설 명칭", name);
        Add("시설 유형", facility);
        Add("분석 모드", mode);
        Add("입력 방식", direct);
        width = NumberField("폭 또는 면적");
        length = NumberField("세로");
        var obstructionBox = new TextBox { Width = 115 };
        var obstructionEntry = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new(0) };
        obstructionEntry.Controls.AddRange([obstructionBox, obstacleLink]);
        obstruction = (Add("방해폭원", obstructionEntry), obstructionBox);
        peakLabel = Add("첨두 조사 시간", peak);
        people = NumberField("보행량");
        speed = NumberField("보행속도");
        targetLabel = Add("목표 서비스수준", target);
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
        resultView = new FacilityResultView(results);
        resultTab.Controls.Add(resultView);
        obstacleLink.LinkClicked += (_, _) => tabs.SelectedTab = obstacleTab;
        tabs.TabPages.AddRange([
            new("분석 입력") { Controls = { new Panel { Dock = DockStyle.Fill, AutoScroll = true, Controls = { table } } } },
            resultTab,
        ]);
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        var run = new ToolStripButton("분석 실행");
        run.Click += (_, _) => Guard(() => Run());
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(run);
        void Command(string label, Action action) => toolbar.Items.Add(label, null, (_, _) => Guard(action));
        Command("새 분석", () => LoadInput(new()));
        Command("파일 열기", () => Open());
        Command("저장", Save);
        Command(Program.ConvertKhcsCommand, () =>
        {
            var input = ReadInput();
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
        for (var i = 1; i <= 6; i++)
        {
            var number = i;
            examples.DropDownItems.Add($"예제 {i}", null, (_, _) => LoadInput(PedestrianExamples.Load(number)));
        }
        toolbar.Items.Add(examples);
        var strip = new StatusStrip();
        strip.Items.Add(status);
        facilityPreview = new FacilityPreview(DrawFacility);
        var previewWidth = facilityPreview.AddInput("width", "폭 (m)", value => width.Box.Text = value);
        var previewLength = facilityPreview.AddInput("length", "세로 (m)", value => length.Box.Text = value);
        var previewLoss = facilityPreview.AddInput("obstruction", "차감폭 (m)", value => obstruction.Box.Text = value);
        var previewPeople = facilityPreview.AddInput("people", "보행량", value => people.Box.Text = value);
        var editWidth = facilityPreview.AddLink("시설 폭·면적 입력", () =>
        {
            tabs.SelectedIndex = 0;
            (mode.SelectedIndex == 1 ? people.Box : width.Box).Focus();
        });
        var editObstacles = facilityPreview.AddLink("지장시설 입력", () => tabs.SelectedTab = obstacleTab);
        void RefreshPreview()
        {
            editWidth.Text = mode.SelectedIndex == 1 ? "설계 수요 입력" : "시설 폭·면적 입력";
            editObstacles.Visible = facility.SelectedIndex == 0;
            var design = mode.SelectedIndex == 1;
            var waiting = facility.SelectedIndex == 2;
            var walkway = facility.SelectedIndex == 0;
            var detailed = walkway && obstacles.Rows.Cast<DataGridViewRow>().Any(row => !row.IsNewRow);
            previewWidth.Sync(width.Box.Text, !design, waiting && direct.Checked ? "면적 (㎡)" : waiting ? "가로 (m)" : "폭 (m)");
            previewLength.Sync(length.Box.Text, waiting && !design && !direct.Checked);
            previewLoss.Sync(obstruction.Box.Text, !waiting && !detailed && (walkway || design || !direct.Checked));
            previewPeople.Sync(people.Box.Text, caption: waiting ? "대기자 (인)" : design && direct.Checked ? "보행량 (인/분)" :
                $"보행자 (인/{(design ? 15 : SelectedPeakMinutes)}분)");
            UpdateFacilityPreview();
        }
        peak.SelectedIndexChanged += (_, _) => RefreshPreview();
        foreach (var box in new[] { width.Box, length.Box, obstruction.Box, people.Box })
            box.TextChanged += (_, _) => RefreshPreview();
        facility.SelectedIndexChanged += (_, _) => RefreshPreview();
        mode.SelectedIndexChanged += (_, _) => RefreshPreview();
        direct.CheckedChanged += (_, _) => RefreshPreview();
        obstacles.CellValueChanged += (_, _) => RefreshPreview();
        obstacles.RowsAdded += (_, _) => RefreshPreview();
        obstacles.RowsRemoved += (_, _) => RefreshPreview();
        tabs.SelectedIndexChanged += (_, _) =>
        {
            facilityPreview.Visible = tabs.SelectedTab != resultTab;
            if (facilityPreview.Visible) RefreshPreview();
        };
        Controls.Add(FacilityPreview.Arrange(facilityPreview, tabs, "보행자시설"));
        Controls.Add(toolbar);
        Controls.Add(strip);
        edits.Changed += () => analyzed = null;
        edits.Attach(this, () => Guard(Save), name, facility, mode, peak, target, direct, width.Box, obstruction.Box, people.Box, speed.Box, length.Box, obstacles);
        LoadInput(new());
        RefreshPreview();
        if (requested is not null) Open(requested);
    }

    private static ComboBox Choice(params string[] values)
    {
        var box = new ComboBox { Width = 182, DropDownStyle = ComboBoxStyle.DropDownList };
        box.Items.AddRange(values);
        return box;
    }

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
        table.GetControlFromPosition(0, 3)!.Visible = direct.Visible = showVariant;
        direct.Text = design ? "분당 보행량 직접 입력" : waiting ? "면적 직접 입력" : "유효계단폭 직접 입력";
        Configure(width, !design, waiting ? direct.Checked ? "대기공간 면적 (㎡)" : "대기공간 가로 (m)" :
            walkway ? "실제보도폭 (m)" : direct.Checked ? "유효계단폭 (m)" : "실제계단폭 (m)");
        Configure(length, waiting && !design && !direct.Checked, "대기공간 세로 (m)");
        var showObstruction = !waiting && (design || walkway || !direct.Checked);
        Configure(obstruction, showObstruction, walkway ? "총 방해폭원 (m)" : "손잡이 폭 (m)");
        obstruction.Box.Parent!.Visible = showObstruction;
        obstacleLink.Visible = walkway;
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
        obstruction.Box.Visible = !hasObstacles;
        obstacleLink.Text = hasObstacles ? "지장시설별 입력값 수정" : "지장시설별로 입력";
    }

    private void LoadInput(PedestrianInput input, string? source = null)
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
        people.Box.Text = input.People.ToString(CultureInfo.CurrentCulture);
        speed.Box.Text = input.WalkingSpeed == 0 ? "" : input.WalkingSpeed.ToString(CultureInfo.CurrentCulture);
        length.Box.Text = input.AreaLength.ToString(CultureInfo.CurrentCulture);
        target.SelectedItem = input.TargetLos;
        UpdateFields();
        tabs.SelectedIndex = 0;
        analyzed = null;
        results.Rows.Clear();
        AnalysisPresentation.Clear(this);
        resultView.Clear();
        status.Text = source is null ? "분석 조건을 입력하세요." : $"{Path.GetFileName(source)} 열기 완료";
        edits.Reset();
    }

    private int AddObstacle(PedestrianObstacle obstacle)
    {
        var position = obstacle.Side == PedestrianObstacleSide.Unspecified ? 3 : (int)obstacle.Side;
        if (position is < 0 or > 3) throw new InvalidDataException("보행지장시설 위치를 확인하세요.");
        var row = obstacles.Rows.Add(obstacle.Name, ObstaclePositions[position], obstacle.Width);
        obstacles.Rows[row].Tag = obstacle;
        return row;
    }

    private PedestrianInput ReadInput()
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
                    throw new InvalidDataException($"지장시설 {row.Index + 1}행의 방해폭원을 확인하세요.");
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
                double.IsFinite(n)) return n;
            throw new InvalidDataException($"{field.Caption.Text} 값을 확인하세요.");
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

    private void DrawFacility(FacilityDiagram diagram)
    {
        var kind = facility.Text;
        diagram.Title(kind);
        diagram.Pedestrian(kind);
    }

    private void Run()
    {
        analyzed = null;
        results.Rows.Clear();
        AnalysisPresentation.Clear(this);
        resultView.Clear();
        status.Text = "분석 결과 없음 · 입력을 확인하세요.";
        var input = ReadInput();
        var result = PedestrianAnalysis.Calculate(input);
        analyzed = (input, result);
        results.Rows.Add(input.Mode == PedestrianMode.Design ? "목표 서비스수준" : "서비스수준", result.Los, "");
        void Row(string label, double? value, string unit, ResultMeasure? measure = null, int digits = 1)
        {
            if (value is not double number) return;
            var displayed = measure is { } rule ? ResultNumber.Format(number, digits, rule, grouped: false) : input.Mode == PedestrianMode.Design && label == "필요 유효폭"
                ? number.ToString("0.00") : (Math.Floor(Math.Round(number * 10, 9)) / 10).ToString("0.0");
            var index = results.Rows.Add(label, displayed, unit);
            results[1, index].ToolTipText = number.ToString("G", CultureInfo.CurrentCulture);
        }
        if (input.PeakMinutes != 15) Row("첨두 조사 시간", input.PeakMinutes, "분");
        Row(input.Mode == PedestrianMode.Design ? "필요 유효폭" : "유효폭", result.EffectiveWidth, "m");
        Row("보행교통류율", result.Flow, "인/분/m", ResultMeasure.LowerInclusive);
        Row("설계 서비스 보행교통류율", result.ServiceFlow, "인/분/m", ResultMeasure.Supply);
        if (input.Facility == PedestrianFacility.WaitingArea && input.Mode == PedestrianMode.Operation && result.SpacePerPerson is double spacePerPerson)
            results.Rows.Add("점유공간", ResultNumber.FormatBand(spacePerPerson, 1, PedestrianAnalysis.WaitingSpaceLimits,
                ResultMeasure.HigherInclusive, grouped: false), "㎡/인");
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
            _ => ("점유공간 (㎡/인)", ResultNumber.Format(result.SpacePerPerson, 2, ResultMeasure.HigherInclusive)),
        };
        resultView.Present(OtherFacilityReports.Pedestrian(input, result).Explain(),
            ("보행 인원 (인)", FacilityReport.Value(input.People, "0.##")), measure,
            (input.Mode == PedestrianMode.Design ? "목표 서비스수준" : "서비스수준", result.Los));
        tabs.SelectedTab = resultTab;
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
        LoadInput(PedestrianFiles.Read(file), file);
        RecentFiles.Add(file);
    });

    private void Save()
    {
        var destination = path;
        if (destination is null || !HighwayFiles.IsProjectPath(destination))
        {
            using var dialog = new SaveFileDialog { Filter = Program.SaveProjectFilter, DefaultExt = "khcm26" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            destination = dialog.FileName;
        }
        PedestrianFiles.Write(destination, ReadInput());
        path = destination;
        RecentFiles.Add(destination);
        status.Text = "보행자시설 프로젝트 저장 완료";
        edits.Reset();
    }

    private void Guard(Action action) => AppMessage.TryInputAction(this, action);
}
