using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class ArterialWindow : Form, IFacilityTableDocument, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => tables.ImportedTitle ?? name.Text;
    bool IAnalysisDocument.IsDirty => edits.IsDirty;
    private readonly DocumentEdits edits = new();

    private readonly TextBox name = new() { Width = 165, AccessibleName = "도로명" };
    private readonly TextBox startPoint = new() { Width = 115, AccessibleName = "분석 시점" };
    private readonly TextBox endPoint = new() { Width = 115, AccessibleName = "분석 종점" };
    private readonly ComboBox direction = new() { Width = 130, DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "진행 방향" };
    private readonly NumericUpDown lanes = new() { Minimum = 1, Maximum = 20, Value = 2, Width = 50, AccessibleName = "기본차로수" };
    private readonly ComboBox method = new() { Width = 175, DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "분석 방법" };
    private readonly DataGridView segments = Grid(["시점", "종점", "길이 (m)", "제한속도 (km/h)", "종점 유형", "접근지체 (초/대)"], true, animate: true);
    private readonly DataGridView samples = Grid(["차량 ID", "구간통행시간 (초)", "구간통행속도 (km/h)"], true);
    private readonly DataGridView unmatchedDelays = Grid(["종점", "종점 유형", "접근지체 (초/대)"], true);
    private readonly TabPage unmatchedPage = new("미연결 접근지체"), resultPage = new("분석 결과");
    private readonly DataGridView criteria = AnalysisResultTable.Grid(["서비스수준", "최소 평균통행속도 (km/h)"], [], hoverOnly: true);
    private readonly DataGridView segmentResults = AnalysisResultTable.Grid(["소구간", "종점", "길이 (m)", "제한속도 (km/h)", "순행시간 (초)", "적용 지체 (초/대)"], [], hoverOnly: true);
    private readonly Label results = new() { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
    private readonly SectionTabs mainTabs;
    private readonly AnalysisWindows windows;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly ToolStripStatusLabel status = new();
    private FacilityResultView resultView = null!;
    private FacilityReport? report;

    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() => report?.Sheet() ??
        throw new InvalidDataException("도시부 간선도로 분석을 먼저 실행하세요.");

    private string? path;

    public ArterialWindow(AnalysisWindows windows, string? requested = null)
    {
        this.windows = windows;
        Text = $"도시부 간선도로 · {Program.ProductName}";
        ClientSize = new(1000, 650);
        MinimumSize = new(800, 470);
        StartPosition = FormStartPosition.CenterScreen;
        var endTypes = new DataGridViewComboBoxColumn { HeaderText = "종점 유형" };
        endTypes.Items.AddRange(Enum.GetValues<ArterialEnd>().Select(type => (object)ArterialAnalysis.EndName(type)).ToArray());
        segments.Columns.RemoveAt(4);
        segments.Columns.Insert(4, endTypes);
        segments.Columns[5].HeaderCell.ToolTipText = "횡단보도를 묶을 때는 하류 횡단보도에 묶음 전체의 평균접근지체를 입력하세요.";
        segments.Columns.Add(new DataGridViewCheckBoxColumn
        {
            HeaderText = "하류 횡단보도와 묶기",
            ToolTipText = "인접 횡단보도 중 상류 행에 표시합니다. 묶음은 가장 하류에 있는 횡단보도에서 한 번 평가합니다.",
        });
        segments.CellBeginEdit += (_, e) =>
        {
            if (e.ColumnIndex != 6) return;
            var row = segments.Rows[e.RowIndex];
            e.Cancel = !Equals(row.Cells[4].Value, ArterialAnalysis.EndName(ArterialEnd.Crosswalk)) && row.Cells[6].Value is not true;
        };
        segments.DefaultValuesNeeded += (_, e) => e.Row.Cells[4].Value = ArterialAnalysis.EndName(ArterialEnd.Intersection);
        criteria.ReadOnly = true;

        direction.Items.AddRange([ArterialFiles.ForwardDirection, ArterialFiles.ReverseDirection, "미지정"]);
        method.Items.AddRange(["구간통행시간 조사자료", "교통신호 접근지체"]);
        method.SelectedIndexChanged += (_, _) =>
        {
            segments.Columns[5].Visible = method.SelectedIndex == 1;
            tabs.TabPages[1].Enabled = method.SelectedIndex == 0;
        };
        var advancedColumns = new FacilityDetails("arterial", "connections", null,
            [FacilityDetails.InspectColumn(segments, 6, value => value is not true)],
            expanded =>
            {
                FacilityDetails.ShowColumns(segments, expanded, 6);
            }, "세부 열 보기");
        segments.CellValueChanged += (_, _) => advancedColumns.UpdateSummary();
        var basics = FacilityInputLayout.CardFlow(
            FacilityInputLayout.Fields("기본 정보", ("도로명", name), ("분석 시점", startPoint), ("분석 종점", endPoint)),
            FacilityInputLayout.Fields("도로 조건", ("방향", direction), ("기본차로", lanes), ("분석 방법", method)));
        resultView = new FacilityResultView(() =>
        {
            var resultTables = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            resultTables.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
            resultTables.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            resultTables.Controls.Add(new GroupBox { Text = "소구간별 결과", Dock = DockStyle.Fill, Controls = { segmentResults } }, 0, 0);
            resultTables.Controls.Add(new GroupBox { Text = "서비스수준 기준", Dock = DockStyle.Fill, Controls = { criteria } }, 1, 0);
            var overview = FacilityInputLayout.FormCard("분석 요약", results);
            overview.Dock = DockStyle.Top;
            var resultBody = new Panel { Dock = DockStyle.Fill, Controls = { resultTables, overview } };
            return resultBody;
        }, segmentResults, criteria, results);
        resultPage.Controls.Add(resultView);
        tabs.TabPages.AddRange([
            new("소구간·신호") { Controls = { FacilityInputLayout.GridCard("소구간 및 신호", segments), advancedColumns, basics } },
            new("통행 조사자료")
            {
                Controls = { samples, new Label
                {
                    Dock = DockStyle.Top, Padding = new Padding(6), AutoSize = true,
                    Text = "차량별로 전체 분석구간의 통행시간 또는 통행속도를 입력하세요.",
                } },
            },
            resultPage,
        ]);
        tabs.Selecting += (_, e) => { if (e.TabPageIndex == 1 && method.SelectedIndex == 1) e.Cancel = true; };
        unmatchedPage.Controls.Add(unmatchedDelays);
        unmatchedPage.Controls.Add(new Label
        {
            Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6),
            Text = "분석에는 종점 연결이 필요합니다.",
        });

        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        void Add(string label, Action action) => toolbar.Items.Add(label, null, (_, _) => Guard(action));
        var run = AnalysisRunButton.For(this, () => edits.Revision, Guard,
            ReadInput, input => (Input: input, Result: ArterialAnalysis.Calculate(input)),
            calculation => ShowResult(calculation.Input, calculation.Result), table: () => tables.Active);
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(run);
        Add("새 분석", NewTable);
        Add("파일 열기", () => Open());
        Add("저장", Save);
        Add("다른 이름으로 저장", () => Save(saveAs: true));
        Add(Program.ConvertKhcsCommand, () =>
        {
            Program.ExportKhcs(this, path, file =>
            {
                var input = tables.Active is null ? ReadInput() : tables.Exchange<ArterialInput>();
                ArterialFiles.WriteOfficial(file, input);
                var notices = new List<string> { "KHCS 파일 변환 완료" };
                if (input.Direction != ArterialFiles.OfficialDirection(input.Direction))
                    notices.Add("사용자 지정 진행 방향을 KHCS 기본값인 시점 → 종점으로 내보냈습니다.");
                if (input.Samples.Any(sample => sample.TravelSpeed > 0)) notices.Add("조사 속도를 등가 통행시간으로 저장했습니다.");
                if (input.Samples.Any(sample => sample.TravelTime < 0) || input.Segments.Any(segment => segment.Delay < 0) ||
                    input.UnmatchedDelays.Any(delay => delay.Delay < 0))
                    notices.Add("음수 통행시간 또는 접근지체를 원래 값으로 저장했습니다.");
                if (input.Segments.Any(segment => segment.CombineWithNextCrosswalk))
                    notices.Add("묶은 횡단보도를 하류 종점 한 곳으로 기록했습니다. 개별 자료는 자체 프로젝트에서 확인할 수 있습니다.");
                status.Text = string.Join(" · ", notices);
            });
        });
        toolbar.Items.Add(run);
        var examples = AnalysisToolbarRenderer.HandbookExamples();
        examples.DropDownItems.Add("예제 1 · 구간통행시간 조사자료", null, (_, _) => Guard(() => OpenDetail(ArterialExamples.Load(1), null)));
        examples.DropDownItems.Add("예제 2 · 교통신호 지체산정 결과", null, (_, _) => Guard(() => OpenDetail(ArterialExamples.Load(2), null)));
        examples.DropDownItems.Add("예제 3 · 신호교차로 입체화 후", null, (_, _) => Guard(() => OpenDetail(ArterialExamples.Load(3), null)));
        toolbar.Items.Add(examples);
        var strip = new StatusStrip();
        strip.Items.Add(status);
        mainTabs = FacilityInputLayout.Pages(tables, tabs, resultPage);
        Controls.Add(FacilityInputLayout.View("도시부 간선도로", 12, resultView.WithTabCommand(mainTabs)));
        Controls.Add(toolbar);
        Controls.Add(strip);
        InitTable();
        edits.Attach(this, () => Guard(Save), name, startPoint, endPoint, direction, lanes, method, segments, samples, unmatchedDelays);
        FacilityDetails.InCard("arterial", "location", startPoint, endPoint);
        NewTable();
        if (requested is not null) Open(requested);
    }

    private static DataGridView Grid(string[] columns, bool editable = false, bool animate = false)
    {
        DataGridView grid = animate ? new BufferedInputGrid() : new DataGridView();
        grid.Dock = DockStyle.Fill;
        grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = grid.RowHeadersVisible = editable;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.SelectionMode = editable ? DataGridViewSelectionMode.RowHeaderSelect : DataGridViewSelectionMode.FullRowSelect;
        grid.BackgroundColor = SystemColors.Window;
        foreach (var column in columns)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = column, SortMode = DataGridViewColumnSortMode.NotSortable });
        return grid;
    }

    private void LoadInput(ArterialInput input, string? source = null, bool showTable = false)
    {
        if (!Enum.IsDefined(input.Method) || input.Segments.Any(segment => !Enum.IsDefined(segment.EndType)))
            throw new InvalidDataException("분석 방법 및 소구간 종점 유형을 확인하세요.");
        if (input.Lanes < lanes.Minimum || input.Lanes > lanes.Maximum)
            throw new InvalidDataException("한 방향 기본차로수의 범위를 확인하세요.");
        path = source;
        name.Text = input.Name;
        startPoint.Text = input.StartPoint;
        endPoint.Text = input.EndPoint;
        if (direction.Items.Count > 3) direction.Items.RemoveAt(3);
        direction.SelectedIndex = input.Direction switch
        {
            ArterialFiles.ForwardDirection => 0,
            ArterialFiles.ReverseDirection => 1,
            "" => 2,
            _ => direction.Items.Add(input.Direction),
        };
        lanes.Value = input.Lanes;
        method.SelectedIndex = (int)input.Method;
        segments.Rows.Clear();
        samples.Rows.Clear();
        unmatchedDelays.Rows.Clear();
        foreach (var segment in input.Segments)
        {
            var row = segments.Rows.Add(segment.Start, segment.End, segment.Length, segment.SpeedLimit,
                ArterialAnalysis.EndName(segment.EndType), segment.Delay, segment.CombineWithNextCrosswalk);
            segments.Rows[row].Tag = segment.BetaDelayRow;
        }
        foreach (var sample in input.Samples) samples.Rows.Add(sample.Vehicle, sample.TravelTime, sample.TravelSpeed);
        foreach (var delay in input.UnmatchedDelays)
        {
            var row = unmatchedDelays.Rows.Add(delay.End, delay.EndType, delay.Delay);
            unmatchedDelays.Rows[row].Tag = delay.BetaDelayRow;
        }
        if (input.UnmatchedDelays.Count > 0 && !tabs.TabPages.Contains(unmatchedPage)) tabs.TabPages.Add(unmatchedPage);
        if (input.UnmatchedDelays.Count == 0 && tabs.TabPages.Contains(unmatchedPage)) tabs.TabPages.Remove(unmatchedPage);
        criteria.Rows.Clear();
        results.Text = "";
        AnalysisPresentation.Clear(this);
        report = null;
        resultView.Clear();
        segmentResults.Rows.Clear();
        mainTabs.Present(showTable);
        tabs.SelectedIndex = 0;
        FacilityDetails.AfterLoad(this, source is not null);
        status.Text = source is null ? "소구간과 통행 조사자료를 입력하세요." : $"{Path.GetFileName(source)} 열기 완료";
        edits.Reset(replaceInput: true);
    }

    private ArterialInput ReadInput()
    {
        if (!segments.EndEdit() || !samples.EndEdit() || !unmatchedDelays.EndEdit())
            throw new InvalidDataException("편집 중인 입력을 확인하세요.");
        static string TextAt(DataGridViewRow row, int column) => Convert.ToString(row.Cells[column].Value) ?? "";
        static double Number(DataGridViewRow row, int column)
        {
            if (double.TryParse(TextAt(row, column), NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.CurrentCulture, out var number) && double.IsFinite(number)) return number;
            throw new FacilityInputError($"{row.Index + 1}행의 {row.DataGridView!.Columns[column].HeaderText} 값을 입력하세요.", row.Cells[column]);
        }
        static double? Optional(DataGridViewRow row, int column) =>
            string.IsNullOrWhiteSpace(TextAt(row, column)) ? null : Number(row, column);
        var road = segments.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).Select(row =>
        {
            var end = Array.FindIndex(Enum.GetValues<ArterialEnd>(), type => ArterialAnalysis.EndName(type) == TextAt(row, 4));
            if (end < 0) throw new InvalidDataException($"소구간 {row.Index + 1}의 종점 유형을 선택하세요.");
            return new ArterialSegment(TextAt(row, 0), TextAt(row, 1), Number(row, 2), Number(row, 3),
                (ArterialEnd)end, Optional(row, 5), row.Cells[6].Value is true) { BetaDelayRow = row.Tag as int? };
        }).ToArray();
        var travel = samples.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).Select(row =>
            new ArterialSample(TextAt(row, 0), Optional(row, 1), Optional(row, 2))).ToArray();
        var unmatched = unmatchedDelays.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).Select(row =>
            new ArterialDelayEntry(TextAt(row, 0), TextAt(row, 1), Optional(row, 2)) { BetaDelayRow = row.Tag as int? }).ToArray();
        return new() { Name = name.Text, Direction = direction.SelectedIndex == 2 ? "" : direction.Text, Lanes = (int)lanes.Value, Method = (ArterialMethod)method.SelectedIndex,
            StartPoint = startPoint.Text, EndPoint = endPoint.Text, Segments = road, Samples = travel, UnmatchedDelays = unmatched };
    }

    private void ShowResult(ArterialInput input, ArterialResult result)
    {
        static string Show(double number) => number.ToString("N1");
        var displayedSpeed = ResultNumber.PreserveBand(result.Speed, 1, result.SpeedBoundaries, ResultMeasure.HigherInclusive);
        var speedText = ResultNumber.Format(displayedSpeed.Value, displayedSpeed.Digits, ResultMeasure.HigherInclusive);
        var delayLabel = input.Method == ArterialMethod.TravelTimeSurvey ? "추정 총지체" : "신호 접근지체 합계";
        const string basis = "2026 도로용량편람";
        results.Text = $"{basis}\n구간 평균통행속도 {speedText} km/h    서비스수준 {result.Los}    평균통행시간 {Show(result.TravelTime)} 초\n" +
            $"구간 길이 {ArterialFieldSheet.LinearDimension(result.Length)} m    순행시간 {Show(result.RunningTime)} 초    {delayLabel} {Show(result.Delay)} 초";
        AnalysisPresentation.Publish(this, basis, ("구간 평균통행속도 (km/h)", speedText), ("서비스수준", result.Los ?? "—"),
            ("평균통행시간 (초)", Show(result.TravelTime)), ("구간 길이 (m)", ArterialFieldSheet.LinearDimension(result.Length)), (delayLabel + " (초)", Show(result.Delay)));
        if (result.SurveySampleCount is int sampleCount)
            results.Text += $"\n평균에 사용한 조사 표본 {sampleCount:N0} / {input.Samples.Count:N0}개";
        criteria.Rows.Clear();
        var matchingCriterion = -1;
        foreach (var threshold in result.Thresholds)
        {
            var row = criteria.Rows.Add(threshold.Los, threshold.Los == "F" ? "E 기준 미만" :
                ResultNumber.Format(threshold.MinimumSpeed, displayedSpeed.Digits, ResultMeasure.HigherExclusive));
            if (threshold.Los == result.Los) matchingCriterion = row;
        }
        segmentResults.Rows.Clear();
        segmentResults.Columns[5].Visible = input.Method == ArterialMethod.SignalDelay;
        for (var i = 0; i < input.Segments.Count; i++)
        {
            var segment = input.Segments[i];
            segmentResults.Rows.Add(i + 1, string.IsNullOrEmpty(segment.End) ? "—" : segment.End, ArterialFieldSheet.LinearDimension(segment.Length),
                ArterialFieldSheet.LinearDimension(segment.SpeedLimit), Show(segment.RunningTime), result.AppliedSegmentDelays?[i] is double delay ? Show(delay) : "—");
        }
        report = GeneralRoadReports.Arterial(input, result);
        resultView.Present(report.Explain(), ("구간 길이 (m)", ArterialFieldSheet.LinearDimension(result.Length)),
            ("평균 통행속도 (km/h)", speedText), ("서비스수준", result.Los ?? "—"));
        mainTabs.SelectedTab = resultPage;
        if (criteria is PresentationGrid thresholdGrid) thresholdGrid.HighlightLinkedRow(matchingCriterion);
        status.Text = result.Notices.Count == 0 ? "분석 완료" : string.Join(" ", result.Notices);
    }

    internal void Open(string? requested = null) => Guard(() =>
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        if (tables.IsTable(file)) OpenTable(file);
        else OpenDetail(ArterialFiles.Read(file), file);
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
        if (tables.Active is null) ArterialFiles.Write(destination, ReadInput());
        else tables.Save(destination);
        path = destination;
        if (chooseFolder) SaveLocation.RememberFile(destination);
        RecentFiles.Add(destination);
        status.Text = migration + "간선도로 프로젝트 저장 완료";
        edits.Reset();
    }

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action);
}
