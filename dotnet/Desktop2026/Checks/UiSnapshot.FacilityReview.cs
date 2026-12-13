using System.Reflection;
using System.Text;
using System.IO.Compression;
using System.Xml.Linq;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private sealed record ReviewTool(string Name, string[] Modes);
    private sealed class FacilityReviewFailure(string message) : Exception(message);
    private static readonly IReadOnlyDictionary<string, ReviewTool> ReviewTools = new Dictionary<string, ReviewTool>
    {
        ["highway"] = new(nameof(HighwayWindow), ["operation-flat", "operation-grade", "planning", "lane-design", "tunnel", "work-zone"]),
        ["weaving"] = new(nameof(WeavingWindow), ["a1-design", "b1-operation", "ramp-ramp"]),
        ["connector"] = new(nameof(ConnectorWindow), ["diverge", "merge", "independent-merge", "independent-diverge", "acceleration-design"]),
        ["diamond"] = new(nameof(DiamondWindow), ["example-1", "example-2"]),
        ["corridor"] = new(nameof(CorridorWindow), ["mainline-design", "side-road-design", "congestion"]),
        ["multilane"] = new(nameof(MultilaneWindow), ["type-i-operation", "type-ii-operation", "lane-design", "capacity-review"]),
        ["twolane"] = new(nameof(TwoLaneWindow), ["flat-service-flow", "flat-service-level", "grade-service-flow", "grade-service-level", "climbing-lane", "lane-planning", "expansion-planning"]),
        ["arterial"] = new(nameof(ArterialWindow), ["travel-time", "approach-delay", "grade-separation"]),
        ["pedestrian"] = new(nameof(PedestrianWindow), ["walkway-operation", "stairs-operation", "waiting-operation", "walkway-design", "stairs-design", "waiting-design"]),
        ["bicycle"] = new(nameof(BicycleWindow), ["basic-1", "basic-2", "basic-3", "signal-4", "signal-5", "urban-6"]),
        ["transit"] = new(nameof(TransitWindow), ["route-examples-1-6"]),
        ["signal"] = new(nameof(SignalWindow), ["example-1", "example-2", "example-3-existing", "example-3-auxiliary"]),
        ["unsignalized"] = new(nameof(UnsignalizedWindow), ["example-1", "example-2", "example-3-uncontrolled"]),
        ["roundabout"] = new(nameof(RoundaboutWindow), ["example-1", "example-2"]),
    };

    private static async Task CaptureFacilityReview(WorkspaceWindow workspace, string folder, StringBuilder log,
        string? key, bool fullReview, bool reportsOnly)
    {
        if (key is null || !ReviewTools.TryGetValue(key, out var tool))
            throw new ArgumentException("캡처 도구 키를 지정하세요.");
        if (reportsOnly || key is "signal" or "unsignalized" or "roundabout")
        {
            await CaptureReportExports(workspace, folder, log, tool, reportsOnly);
            return;
        }
        using (var numeric = new FacilityNumberInput(true) { Maximum = 5000, ThousandsSeparator = true, DecimalPlaces = 2 })
        {
            var culture = System.Globalization.CultureInfo.CurrentCulture;
            numeric.Value = 1000;
            if (numeric.Text != 1000m.ToString("N0", culture))
                throw new FacilityReviewFailure("정수 입력에 소수 자릿수가 붙거나 천 단위 쉼표가 없습니다.");
            numeric.Value = 3.50m;
            if (numeric.Text != 3.5m.ToString("0.#", culture) || numeric.Value != 3.50m)
                throw new FacilityReviewFailure("거리 입력의 표시를 줄일 때 소수값이 보존되지 않았습니다.");
        }
        if (key == "highway") VerifyFieldPdfStyles(log);
        var target = workspace.SnapshotTargets().Single(target => target.Name == tool.Name);
        var cases = tool.Modes.Select((mode, index) => (Mode: mode, Index: index)).ToList();
        if (key == "arterial") cases.Add(("variable-threshold", 0));
        if (key == "corridor") cases.Add(("operation", 0));
        if (key == "transit") cases.AddRange([("route-stop-dwell", 0), ("route-observed-dwell", 0)]);

        var widths = fullReview ? (1280, 800, 720) : (1600, 900, 700);
        var incomplete = new List<string>();
        foreach (var (size, variant) in new[] { (new Size(widths.Item1, widths.Item2), "wide"), (new Size(1024, widths.Item3), "narrow") })
        {
            var output = Directory.CreateDirectory(Path.Combine(folder, variant)).FullName;
            var sheets = Directory.CreateDirectory(Path.Combine(folder, "sheets", variant)).FullName;
            using var index = File.CreateText(Path.Combine(output, "index.tsv"));
            using var issues = File.CreateText(Path.Combine(output, "observations.tsv"));
            index.AutoFlush = issues.AutoFlush = true;
            workspace.WindowState = FormWindowState.Normal;
            workspace.Location = Screen.PrimaryScreen!.WorkingArea.Location;
            workspace.Size = size;
            var sequence = 0;
            var selectedMode = "common";
            var selectedExample = "새 분석 · 모드 공통";
            string? lastCapture = null;
            var capturedKinds = new HashSet<string>(StringComparer.Ordinal);
            void Note(string message) => issues.WriteLine($"{selectedMode}\t{variant}\t{lastCapture ?? "—"}\t{Clean(message)}");

            if (workspace.DeviceDpi != 96 || workspace.Size != size || !Screen.FromControl(workspace).WorkingArea.Contains(workspace.Bounds))
            {
                var mismatch = $"요청 {size.Width}×{size.Height}, 창 {workspace.Size}, DPI {workspace.DeviceDpi}, 작업영역 {Screen.FromControl(workspace).WorkingArea.Size}";
                Note($"미실행 · {mismatch}");
                incomplete.Add($"{variant} · {mismatch}");
                continue;
            }

            void Photo(string kind, string description, Form? dialog = null)
            {
                var name = $"{selectedMode}-{++sequence:00}-{kind}-{variant}.png";
                Cursor.Position = new Point(workspace.Right + 20, workspace.Bottom + 20);
                (dialog ?? workspace).Activate();
                (dialog ?? workspace).Refresh();
                Application.DoEvents();
                var bounds = workspace.Bounds;
                ScreenCaptureGuard.RequireNoUnexpectedDialog(bounds, dialog ?? workspace);
                if (dialog is not null && !bounds.Contains(dialog.Bounds))
                    throw new FacilityReviewFailure($"{selectedMode}/{variant} · 대화상자가 작업 창을 벗어납니다. {dialog.Bounds}, 작업 창 {bounds}");
                if (!Screen.FromControl(workspace).WorkingArea.Contains(bounds))
                    throw new InvalidOperationException("Windows 작업 영역에서 벗어난 창은 캡처할 수 없습니다.");
                using var bitmap = new Bitmap(bounds.Width, bounds.Height);
                using (var graphics = Graphics.FromImage(bitmap))
                    graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                bitmap.Save(Path.Combine(output, name), System.Drawing.Imaging.ImageFormat.Png);
                index.WriteLine($"{name}\t{Clean(selectedExample)}\t{Clean(description)}");
                capturedKinds.Add(kind);
                lastCapture = name;
            }

            target.Open();
            var active = workspace.ActiveAnalysis ?? throw new InvalidOperationException(target.Title);
            await Task.Delay(540);
            string[] detailsTitles = key switch
            {
                "multilane" => ["세부 조건 · 차로폭·측방", "세부 조건 · 포화교통류율"],
                "transit" => ["세부 조건 · 개폐시간", "세부 조건 · 대기 비율"],
                _ => [],
            };
            var sections = DesktopTheme.Descendants(active).OfType<FacilityDetails>().ToArray();
            foreach (var title in detailsTitles)
                if (sections.Count(section => section.SectionName == title) != 1)
                    throw new FacilityReviewFailure($"{title}이 분석 입력에 한 번 표시되어야 합니다.");
            await VisitTabs(active, "blank", "새 분석 · 모드 공통", Photo, Note, includeResults: false);
            if (!capturedKinds.Any(kind => kind.StartsWith("blank", StringComparison.Ordinal)))
                incomplete.Add($"{variant} · 새 분석 화면");

            foreach (var (mode, exampleIndex) in cases)
            {
                sequence = 0;
                lastCapture = null;
                selectedMode = mode;
                capturedKinds.Clear();
                try
                {
                    if (workspace.ActiveAnalysis != active) target.Open();
                    active = workspace.ActiveAnalysis ?? throw new InvalidOperationException(target.Title);
                    var tabs = DesktopTheme.Descendants(active).OfType<TabControl>().First(control => control.Visible);
                    var examples = workspace.SnapshotToolbar()!.Items.OfType<ToolStripDropDownItem>()
                        .Single(item => item.Text?.Contains("예제", StringComparison.Ordinal) == true && item.HasDropDownItems);
                    selectedExample = examples.DropDownItems[exampleIndex].Text!;
                    examples.DropDownItems[exampleIndex].PerformClick();
                    active = workspace.ActiveAnalysis ?? throw new FacilityReviewFailure("예제 탭이 열리지 않았습니다.");
                    tabs = DesktopTheme.Descendants(active).OfType<TabControl>().First(control => control.Visible);
                    if (active is TwoLaneWindow)
                    {
                        var designSpeed = Member<NumericUpDown>(active, "design");
                        if (designSpeed.Value == decimal.Truncate(designSpeed.Value) &&
                            designSpeed.Text != designSpeed.Value.ToString("0", System.Globalization.CultureInfo.CurrentCulture))
                            throw new FacilityReviewFailure($"2차로도로/{variant} · 설계속도 정수 입력에 소수 자리가 보입니다.");
                    }
                    if (active is PedestrianWindow)
                    {
                        var inputSections = Member<FacilityInputTabs>(active, "tabs");
                        var hideHeader = !mode.StartsWith("walkway", StringComparison.Ordinal);
                        if (inputSections.HideHeader != hideHeader || (inputSections.DisplayRectangle.Top == 0) != hideHeader)
                            throw new FacilityReviewFailure("보행자시설 입력 구역 수에 맞춰 하위 탭 머리글을 표시해야 합니다.");
                    }
                    var run = workspace.SnapshotCommand("분석 실행") ?? throw new InvalidOperationException("분석 실행 명령 없음");
                    if (mode == "variable-threshold")
                    {
                        var edited = ApplyArterialBoundary(active);
                        if (!edited) { Note("미실행 · 예제에서 가변 경계 변환을 재현하지 못함"); continue; }
                        selectedExample += " · C 하한 바로 위로 통행시간 조정";
                    }
                    if (mode == "operation" && key == "corridor")
                    {
                        Member<ComboBox>(active, "mode").SelectedIndex = 0;
                        selectedExample += " · 정상류 운영 선택";
                    }
                    if (mode is "route-stop-dwell" or "route-observed-dwell")
                    {
                        var inputs = Member<Dictionary<string, Control>>(active, "values");
                        var direct = mode == "route-observed-dwell";
                        ((ComboBox)inputs["dwellMode"]).SelectedItem = direct ? "직접 입력" : "정류장 자료";
                        if (direct) inputs["dwell"].Text = 46.4.ToString(System.Globalization.CultureInfo.CurrentCulture);
                        selectedExample += direct ? " · 정차시간 46.4초 직접 지정" : " · 정류장 자료 산정 선택";
                    }
                    tabs.SelectedIndex = 0;
                    await Task.Delay(540);
                    CheckApprovedFacilityTabs(active, key, mode, log);
                    if (key == "pedestrian" && mode == "walkway-operation")
                    {
                        var volume = Member<(Label Caption, TextBox Box)>(active, "people").Box;
                        if (volume.Text != 1827.ToString("N0", System.Globalization.CultureInfo.CurrentCulture))
                            throw new FacilityReviewFailure("보행자도로 예제의 1,827인 보행량에 천 단위 구분 표시가 없습니다.");
                    }
                    if (key == "diamond" && mode == "example-2") VerifyGridHeaderWrapping(active.Font, log);
                    if (key == "pedestrian" && mode == "walkway-operation") VerifyPedestrianQuantityEntry(active, log);
                    if (key == "bicycle" && mode == "urban-6")
                        CheckBicycleHiddenInputs(active, output, log);
                    await VisitTabs(active, "input", "편람 예제 입력", Photo, Note, includeResults: false);
                    WatchFacilityTabOrder(tabs.SelectedTab!, log, $"{key}/{mode}/{variant} 입력");
                    log.AppendLine($"{key}/{mode}/{variant} · 모션 사용 가능 {MotionClock.Allowed}");
                    await ClickAnalysisCommand(run);
                    await Task.Delay(620);
                    if (tabs.SelectedTab is not { } resultPage || !resultPage.Text.Contains("결과"))
                        throw new FacilityReviewFailure($"{key}/{mode}/{variant} · 분석 결과로 이동하지 않음");
                    if (active is PedestrianWindow pedestrian && mode is "waiting-operation" or "walkway-operation" or "stairs-operation")
                        VerifyPedestrianResultDisplay(pedestrian, mode, variant, log);
                    if (active is CorridorWindow corridor && mode == "congestion")
                    {
                        var result = Member<CorridorResult>(corridor, "result");
                        var expected = FacilityReport.Value(result.QueueLengthM, "0");
                        var card = DesktopTheme.Descendants(resultPage).OfType<RoundedGroupBox>()
                            .Single(control => control.Text == "15분 후 대기행렬 (m)");
                        var step = HighwayReports.Corridor(result).Explain().Steps.Single(step => step.Quantity == "병목 방출과 혼잡 전이");
                        var resultRows = Member<DataGridView>(corridor, "outputTable").Rows.Cast<DataGridViewRow>();
                        if (card.Controls.OfType<Label>().Single().Text != expected || step.Result != $"대기행렬 {expected} m" ||
                            !result.Rows.Select(row => FacilityReport.Value(row.QueueLengthM, "0"))
                                .SequenceEqual(resultRows.Where(row => !row.IsNewRow).Select(row => (string?)row.Cells[13].Value)))
                            throw new FacilityReviewFailure($"{mode}/{variant} · 15분 후 대기행렬의 표시 자릿수가 다릅니다.");
                        log.AppendLine($"{mode}/{variant} · 대기행렬 {expected} m를 보조 카드와 계산 설명에 표시하고 소구간 대기행렬도 정수로 표시");
                    }
                    if (mode is "flat-service-flow" or "grade-service-flow")
                    {
                        var example = TwoLaneExamples.Load(mode == "flat-service-flow" ? 1 : 3);
                        var result = TwoLaneAnalysis.Calculate(example);
                        var expected = ResultNumber.Format(result.Rows[example.Target].Flow, 0, ResultMeasure.Supply);
                        var figures = DesktopTheme.Descendants(resultPage).OfType<KeyFigures>().Single();
                        if (!Member<(string Label, string Unit, string Value)[]>(figures, "figures")
                            .Any(item => item.Label == "목표 서비스 교통량" && item.Value == expected) ||
                            !(AnalysisPresentation.Get(active)?.Metrics.Any(item => item.Item1 == "목표 서비스 교통량 (대/시/차로)" && item.Item2 == expected) ?? false))
                            throw new FacilityReviewFailure($"{mode}/{variant} · 요약 카드와 결과 패널에서 목표 서비스 교통량을 확인할 수 없습니다.");
                        log.AppendLine($"{mode}/{variant} · 목표 서비스 교통량 {expected} 대/시/차로가 요약과 결과 패널에 표시됨");
                    }
                    var special = mode is "a1-design" or "variable-threshold" or "flat-service-flow" or "grade-service-flow" ||
                        mode == "lane-design" && key == "multilane";
                    await VisitTabs(resultPage, special ? "result-special" : "result",
                        "결과 요약·표·사이드바(공간이 있는 창)", Photo, Note, includeResults: true);
                    foreach (var indicator in DesktopTheme.Descendants(resultPage).OfType<TableLayoutPanel>()
                        .Where(table => table.AccessibleName == "보조 지표" && table.Visible)
                        .SelectMany(DesktopTheme.Descendants).OfType<Label>().Where(label => label.Text.Length > 0))
                        if (indicator.ClientSize.Height < indicator.Font.Height)
                            throw new FacilityReviewFailure($"보조 지표 값이 잘렸습니다 · {indicator.Text}");
                    VerifyFacilityResultNumbers(active, resultPage);
                    if (key == "weaving" && mode == "a1-design")
                    {
                        var grid = Member<DataGridView>(active, "trials");
                        var verdict = grid.Columns[^1];
                        if (!grid.Visible || verdict.HeaderText != "목표 판정" ||
                            verdict.DefaultCellStyle.WrapMode != DataGridViewTriState.True ||
                            !grid.Rows.Cast<DataGridViewRow>().Any(row =>
                                row.Cells[verdict.Index].FormattedValue is string value && value.Contains("채택 제외")))
                            throw new FacilityReviewFailure($"엇갈림/{variant} · 용량 초과 후보의 채택 제외 표시와 줄바꿈 설정을 확인할 수 없습니다.");
                    }
                    if (key == "diamond")
                    {
                        var grid = Member<DataGridView>(active, "output");
                        var headers = grid.Columns.Cast<DataGridViewColumn>()
                            .Where(column => column.HeaderText is "보정교통량" or "포화교통류율" or "평균제어지체").ToArray();
                        if (headers.Length != 3 || headers.Any(column => column.Width < DesktopTheme.Px(grid, 96)) ||
                            grid.ScrollBars is not (ScrollBars.Horizontal or ScrollBars.Both))
                            throw new FacilityReviewFailure($"결합부/{variant} · 결과 머리글 너비 또는 가로 스크롤이 부족합니다.");
                    }
                    WatchFacilityTabOrder(resultPage, log, $"{key}/{mode}/{variant} 결과");
                    var button = DesktopTheme.Descendants(active).OfType<Button>()
                        .FirstOrDefault(control => control.Visible && control.Enabled && control.Text == "계산 과정");
                    if (button is null || !Modal<CalculationDialog>(button.PerformClick, dialog =>
                    {
                        var grid = DesktopTheme.Descendants(dialog).OfType<DataGridView>().First();
                        for (var row = 0; row < grid.Rows.Count; row++)
                        {
                            if (!grid.Rows[row].Visible) continue;
                            grid.FirstDisplayedScrollingRowIndex = row;
                            grid.CurrentCell = grid.Rows[row].Cells[0];
                            var label = Convert.ToString(grid.Rows[row].Cells[0].Value) ?? "";
                            CheckIntegerDisplay("", Convert.ToString(grid.Rows[row].Cells[2].FormattedValue) ?? "", "", "계산 과정 대입");
                            CheckIntegerDisplay(label, Convert.ToString(grid.Rows[row].Cells[3].FormattedValue) ?? "", "", "계산 과정 결과");
                            Photo($"explain-step{row + 1:00}", $"계산 설명 · 단계 {row + 1} {grid.Rows[row].Cells[0].Value}", dialog);
                        }
                    })) throw new FacilityReviewFailure($"{key}/{mode}/{variant} · 계산 과정 대화상자 없음");

                    try
                    {
                        var baseSheet = ((IAnalysisSheetSource)active).BuildAnalysisSheet();
                        var sheet = baseSheet;
                        VerifyFacilityPrintNumbers(FacilityPrintNumbers.Format(sheet));
                        if (key == "highway")
                        {
                            var formats = sheet.Worksheet?.Rows ?? throw new FacilityReviewFailure("고속도로 분석지 표가 없습니다.");
                            var factors = formats.SingleOrDefault(row => row.Count == 4 && row[0].Text == "차로폭 및 측방여유폭 보정계수 fW" &&
                                row[2].Text == "중차량 보정계수 fHV");
                            if (factors is null || !factors[1].Text.EndsWith("〈표 2-1〉", StringComparison.Ordinal) ||
                                !factors[3].Text.EndsWith("〈식 2-3〉", StringComparison.Ordinal))
                                throw new FacilityReviewFailure("고속도로 분석지 보정계수 근거 누락");
                        }
                        if (key == "diamond")
                        {
                            VerifyDiamondGreenLoss(baseSheet, mode, variant, log);
                            if (mode == "example-2") VerifyEmptyDiamondRoutes(active, sheet, log);
                        }
                        if (key == "bicycle" && mode == "signal-5") VerifyBicycleCrossingReport(log);
                        AnalysisSheetExport.Write(sheet, Path.Combine(sheets, $"{mode}.xlsx"));
                        AnalysisSheetExport.Write(sheet, Path.Combine(sheets, $"{mode}.pdf"));
                        if (key == "multilane" && mode is "type-i-operation" or "capacity-review")
                            VerifyMultilaneFormulaRuns(sheet, Path.Combine(sheets, $"{mode}.xlsx"), mode, log);
                        File.AppendAllText(Path.Combine(sheets, "examples.tsv"), $"{mode}\t{Clean(selectedExample)}\n");
                        if (key == "transit")
                            File.AppendAllText(Path.Combine(sheets, "examples.tsv"),
                                CaptureTransitSupplement(active, sheet, sheets, mode, variant, log));
                        if (key is "highway" or "arterial" && variant == "wide" &&
                            Environment.GetEnvironmentVariable("KHCA_REPORT_FONT_PROBE") == "1")
                            CompareReportFontPreview(baseSheet, key, mode, Path.Combine(folder, "font-probe"), log);
                        var expectedPages = (key, mode) switch
                        {
                            ("highway", "operation-flat" or "operation-grade") => 1,
                            ("highway", "planning" or "lane-design" or "tunnel" or "work-zone") => 2,
                            ("arterial", "travel-time" or "approach-delay" or "grade-separation" or "variable-threshold") => 2,
                            ("weaving", "a1-design" or "b1-operation") => 3,
                            ("weaving", "ramp-ramp") => 2,
                            ("bicycle", "basic-1" or "basic-2" or "basic-3") => 4,
                            ("pedestrian", "walkway-operation" or "walkway-design" or "stairs-design") => 2,
                            ("pedestrian", "stairs-operation" or "waiting-operation" or "waiting-design") => 1,
                            _ => 0,
                        };
                        if (expectedPages > 0)
                        {
                            var pages = PdfSheetWriter.PageCount(baseSheet);
                            if (pages != expectedPages)
                                throw new FacilityReviewFailure($"PDF 본문 {pages}쪽 · 기대 {expectedPages}쪽 ({key}/{mode})");
                            log.AppendLine($"PASS {key}/{mode}/{variant} · 분석지 PDF {pages}쪽");
                        }
                        log.AppendLine($"PASS {key}/{mode}/{variant} · 정수 표시 (요약·보조·표·패널·계산 과정·분석지)");
                    }
                    catch (Exception error) when (error is not FacilityReviewFailure)
                    {
                        throw new FacilityReviewFailure($"{key}/{mode}/{variant} · 분석지 {error.Message}");
                    }

                    tabs.SelectedIndex = 0;
                    await Task.Delay(520);
                    var transitDoor = key == "transit" ? Member<Dictionary<string, Control>>(active, "values")["door"] : null;
                    var transitDetails = transitDoor?.Parent?.Parent as FacilityDetails;
                    var edit = transitDoor is TextBox door && transitDetails is not null
                        ? SetText(door, "오류", "세부 조건 출입문 개폐시간")
                        : MakeInvalid(key, active);
                    transitDetails?.SetExpanded(false);
                    if (edit is { } invalid)
                    {
                        Photo("error-field", $"오류 조건 · {invalid.Label}");
                        if (!Modal<AppMessage.MessageDialog>(() => AnalysisRunButton.RunImmediately(run),
                            dialog => Photo("error-dialog", $"입력 오류 안내 · {invalid.Label}", dialog), DialogResult.OK))
                            Note($"미실행 · 입력 오류 대화상자가 나타나지 않음 ({invalid.Label})");
                        await Task.Delay(350);
                        var hint = DesktopTheme.Descendants(active).OfType<Label>()
                            .FirstOrDefault(label => label.Visible && label.AccessibleName == label.Text
                                && label.ForeColor == Color.Firebrick);
                        if (transitDetails is not null)
                        {
                            if (!transitDetails.Expanded || transitDoor?.ContainsFocus != true || hint is null)
                                throw new FacilityReviewFailure("출입문 개폐시간의 세부 조건 펼침 또는 포커스 복원 실패");
                            log.AppendLine($"PASS {key}/{mode}/{variant} · 오류 확인 후 세부 조건 펼침 및 입력 포커스");
                        }
                        if (key == "pedestrian" && (hint is null || !Member<(Label Caption, TextBox Box)>(active, "people").Box.ContainsFocus))
                            throw new FacilityReviewFailure("보행량 오류 확인 후 안내 또는 입력칸 포커스 누락");
                        if (key == "weaving" && (hint is null || !Member<NumericUpDown>(active, "gradeLength").ContainsFocus))
                            throw new FacilityReviewFailure("경사구간 길이의 인라인 안내 또는 입력칸 포커스 누락");
                        if (hint is not null)
                            Photo("error-inline", $"오류 확인 후 입력 위치 · {hint.Text}");
                        else
                            log.AppendLine($"{key}/{mode}/{variant} · 해당 입력칸의 인라인 오류 안내 확인 안 됨");
                        invalid.Restore();
                        if (key == "corridor" && invalid.Label.StartsWith("필수 소구간", StringComparison.Ordinal))
                            log.AppendLine($"{key}/{mode}/{variant} · 소구간 삭제 시나리오 복구 미실행");
                        else
                        {
                            var warnedAgain = Modal<AppMessage.MessageDialog>(() => AnalysisRunButton.RunImmediately(run), _ => { }, DialogResult.OK);
                            await Task.Delay(200);
                            if (warnedAgain || tabs.SelectedTab is not { } recovered || !recovered.Text.Contains("결과"))
                                throw new FacilityReviewFailure($"{key}/{mode}/{variant} · 입력 수정 후 재분석 실패");
                            log.AppendLine($"PASS {key}/{mode}/{variant} · 잘못된 값 수정 후 재분석");
                        }
                    }
                    else Note("미실행 · 이 모드의 입력 오류 재현 경로 없음");

                    if (active is not IAnalysisDocument { IsDirty: true })
                    {
                        if (key == "transit")
                        {
                            var name = Member<Dictionary<string, Control>>(active, "values")["name"];
                            name.Text += " ·";
                        }
                        else Member<TextBox>(active, "name").Text += " ·";
                    }
                    if (!Modal<AppMessage.MessageDialog>(active.Close,
                        dialog => Photo("save-dialog", "입력 수정 후 닫기 · 저장 확인", dialog), DialogResult.No))
                        Note("미실행 · 저장 확인 대화상자가 나타나지 않음");
                }
                catch (Exception error) when (error is not FacilityReviewFailure)
                {
                    Note("캡처 중 관찰 · " + error.Message);
                    log.AppendLine($"{key}/{mode}/{variant}: {error}");
                }
                finally
                {
                    if (fullReview)
                    {
                        foreach (var capture in new[] { "input", "result", "explain-step", "save-dialog" })
                            if (!capturedKinds.Any(kind => kind.StartsWith(capture, StringComparison.Ordinal)))
                                incomplete.Add($"{mode}/{variant} · {capture}");
                        foreach (var extension in new[] { "xlsx", "pdf" })
                            if (!File.Exists(Path.Combine(sheets, $"{mode}.{extension}")))
                                incomplete.Add($"{mode}/{variant} · 분석지 {extension}");
                    }
                }
            }
            // A canceled/failed mode must not carry its edits into the next window size.
            if (workspace.ActiveAnalysis is { } remaining)
            {
                var old = AppMessage.Automatic;
                try { AppMessage.Automatic = (_, _) => DialogResult.No; remaining.Close(); }
                finally { AppMessage.Automatic = old; }
            }
        }
        if (fullReview && incomplete.Count > 0)
            throw new FacilityReviewFailure($"{key} · 필수 캡처 누락 {incomplete.Count}건\n{string.Join("\n", incomplete)}");
    }

    private static async Task CaptureReportExports(WorkspaceWindow workspace, string folder, StringBuilder log,
        ReviewTool tool, bool reportsOnly)
    {
        var target = workspace.SnapshotTargets().Single(target => target.Name == tool.Name);
        foreach (var (size, variant) in new[] { (new Size(1280, 800), "wide"), (new Size(1024, 720), "narrow") })
        {
            workspace.WindowState = FormWindowState.Normal;
            workspace.Location = Screen.PrimaryScreen!.WorkingArea.Location;
            workspace.Size = size;
            if (workspace.DeviceDpi != 96 || workspace.Size != size || !Screen.FromControl(workspace).WorkingArea.Contains(workspace.Bounds))
                throw new FacilityReviewFailure($"{tool.Name}/{variant} · 캡처에 필요한 창 크기와 96 DPI를 맞출 수 없습니다.");
            var images = reportsOnly ? null : Directory.CreateDirectory(Path.Combine(folder, variant)).FullName;
            var sheets = Directory.CreateDirectory(Path.Combine(folder, "sheets", variant)).FullName;
            using var index = File.CreateText(Path.Combine(sheets, "examples.tsv"));
            target.Open();
            await Task.Delay(300);
            var analysis = workspace.ActiveAnalysis ?? throw new FacilityReviewFailure($"{tool.Name} 분석 탭을 열 수 없습니다.");
            if (images is not null && analysis is SignalWindow)
            {
                var time = DesktopTheme.Descendants(analysis).OfType<SurveyTimeEditor>().Single(editor => editor.Visible);
                if (time.SelectionLength != 0)
                    throw new FacilityReviewFailure("새 신호 분석의 분석시간대 글자가 선택되어 있습니다.");
                Save(workspace, images, $"signal-survey-time-initial-{variant}", log);
            }
            var examples = workspace.SnapshotCommand("편람 예제") as ToolStripDropDownItem
                ?? throw new FacilityReviewFailure($"{tool.Name}의 편람 예제 메뉴를 찾을 수 없습니다.");
            var choices = examples.DropDownItems.Cast<ToolStripItem>()
                .Where(item => item is not ToolStripSeparator && item.Enabled).Take(tool.Modes.Length).ToArray();
            if (choices.Length != tool.Modes.Length)
                throw new FacilityReviewFailure($"{tool.Name} 편람 예제 수가 검사 조건과 다릅니다.");
            for (var i = 0; i < tool.Modes.Length; i++)
            {
                var mode = tool.Modes[i];
                ((ToolStripDropDownItem)workspace.SnapshotCommand("편람 예제")!).DropDownItems[i].PerformClick();
                analysis = workspace.ActiveAnalysis ?? throw new FacilityReviewFailure("예제 탭이 열리지 않았습니다.");
                await Task.Delay(300);
                var report = (analysis is SignalWindow signal ? signal.AnalyzeForExport() : workspace.AnalyzeForExport(analysis))
                    ?? throw new FacilityReviewFailure($"{tool.Name}/{mode}/{variant} 분석지 생성 실패");
                AnalysisSheetExport.Write(report, Path.Combine(sheets, $"{mode}.xlsx"));
                AnalysisSheetExport.Write(report, Path.Combine(sheets, $"{mode}.pdf"));
                index.WriteLine($"{mode}\t{choices[i].Text}");
                if (analysis is TransitWindow)
                    index.Write(CaptureTransitSupplement(analysis, report, sheets, mode, variant, log));
                if (images is not null) Save(workspace, images, $"{mode}-result-{variant}", log);
                log.AppendLine($"{tool.Name}/{mode}/{variant} · {PdfSheetWriter.PageCount(report)}쪽");
            }
            var automatic = AppMessage.Automatic;
            try
            {
                AppMessage.Automatic = (_, _) => DialogResult.No;
                CloseExampleTabs(workspace, analysis);
            }
            finally { AppMessage.Automatic = automatic; }
        }
    }

    // A subsequent example opens a new tab. Close the background examples first so
    // the next width starts on the empty input page rather than a previous result.
    internal static void CloseExampleTabs(WorkspaceWindow workspace, Form active)
    {
        var documents = Member<Dictionary<Type, List<Form>>>(workspace, "documents");
        foreach (var tab in documents[active.GetType()].ToArray())
            if (tab != active) tab.Close();
        active.Close();
    }

    private static string CaptureTransitSupplement(Control active, AnalysisSheet sheet, string folder,
        string mode, string variant, StringBuilder log)
    {
        var workbook = Path.Combine(folder, $"{mode}.xlsx");
        var pdf = Path.ChangeExtension(workbook, ".pdf");
        var fallback = AnalysisSheetExport.WriteCompletedSheet(sheet, pdf, CancellationToken.None);
        VerifyTransitStopSupplement(active, sheet, workbook, pdf);
        log.AppendLine($"PASS transit/{variant} · 정류장별 Excel·PDF와 화면 값 일치 · {(fallback is null ? "Excel PDF" : "대체 PDF")}");
        return $"{mode} 정류장별 결과\t정류장별 결과\n";
    }

    private static void VerifyTransitStopSupplement(Control active, AnalysisSheet sheet, string workbook, string pdf)
    {
        var expected = sheet.StopResultsSupplement?.Worksheet?.Rows.Skip(5).ToArray()
            ?? throw new FacilityReviewFailure("정류장별 분석지의 표가 없습니다.");
        var grid = DesktopTheme.Descendants(active).OfType<DataGridView>()
            .Single(candidate => candidate.Columns.Count == TransitFieldSheet.StopHeaders.Length &&
                candidate.Columns[1].HeaderText == "정류장명");
        var displayed = grid.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).ToArray();
        if (expected.Length != displayed.Length || expected.Length == 0 ||
            !expected.Zip(displayed).All(pair => pair.First.Select(cell => cell.DisplayText(grouped: true))
                .SequenceEqual(pair.Second.Cells.Cast<DataGridViewCell>().Select(cell => Convert.ToString(cell.Value,
                    System.Globalization.CultureInfo.CurrentCulture) ?? ""))))
            throw new FacilityReviewFailure("정류장별 분석지의 값이 화면과 다릅니다.");
        using var archive = System.IO.Compression.ZipFile.OpenRead(AnalysisSheetExport.SupplementPath(workbook));
        using var xml = archive.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var sheetXml = System.Xml.Linq.XDocument.Load(xml);
        if (sheetXml.Descendants().Count(element => element.Name.LocalName == "row") != expected.Length + 5 ||
            !File.Exists(AnalysisSheetExport.SupplementPath(pdf)))
            throw new FacilityReviewFailure("정류장별 Excel 또는 PDF 출력이 불완전합니다.");
    }

    private static void VerifyPedestrianResultDisplay(PedestrianWindow window, string mode, string variant, StringBuilder log)
    {
        var (item, sheetLabel, value, format, unit, grade) = mode switch
        {
            "waiting-operation" => ("점유공간", "점유공간", 0.26, "F2", "㎡/인", "E"),
            "walkway-operation" => ("유효폭", "유효보도폭", 3.6, "F1", "m", "C"),
            _ => ("유효폭", "유효계단폭", 3.0, "F1", "m", "C"),
        };
        var expected = value.ToString(format, System.Globalization.CultureInfo.CurrentCulture);
        var rows = Member<DataGridView>(window, "results").Rows.Cast<DataGridViewRow>();
        var valueCell = rows.Single(row => Equals(row.Cells[0].Value, item)).Cells[1];
        var (input, result) = Member<(PedestrianInput Input, PedestrianResult Result)?>(window, "analyzed")!.Value;
        var step = OtherFacilityReports.Pedestrian(input, result).Explain().Steps.Single(step => step.Quantity == item);
        var sheet = ((IAnalysisSheetSource)window).BuildAnalysisSheet();
        var workbookCell = sheet.Worksheet!.Rows.Single(row => row.Count >= 2 && row[0].Text == sheetLabel)[1];
        if (result.Los != grade || !Equals(valueCell.Value, expected) || step.Result != $"{expected} {unit}" ||
            workbookCell.Text != value.ToString(format, System.Globalization.CultureInfo.InvariantCulture))
            throw new FacilityReviewFailure($"{mode}/{variant} · {item}은 결과 표·계산 설명·분석지에서 {expected} {unit}로 표시해야 합니다.");
        log.AppendLine($"{mode}/{variant} · 결과 표·계산 설명·분석지 {item} {expected} {unit} · LOS {grade}");
    }

    private static void CheckIntegerDisplay(string label, string value, string unit, string surface)
    {
        if (FacilityResultNumbers.HasDecimalInteger(label, value, unit))
            throw new FacilityReviewFailure($"{surface} 정수 표시 · {label} / {value} / {unit}");
    }

    private static void VerifyFieldPdfStyles(StringBuilder log)
    {
        var rows = new SheetTable(
        [
            [new SheetCell("검사")],
            [new SheetCell("스타일")],
            [new SheetCell("항목") { FieldStyle = FieldSheetStyle.TableHeader, Header = true },
                new SheetCell("용량") { FieldStyle = FieldSheetStyle.TableHeader, Header = true }],
            [new SheetCell("서비스 교통량") { FieldStyle = FieldSheetStyle.TableRowTitle },
                new SheetCell(1234, Format: "#,##0") { FieldStyle = FieldSheetStyle.TableGroupedInteger }],
            [new SheetCell("계산 소제목") { FieldStyle = FieldSheetStyle.Subheading }],
            [new SheetCell("수식") { FieldStyle = FieldSheetStyle.Equation }],
            [new SheetCell("각주") { FieldStyle = FieldSheetStyle.Note }],
            [new SheetCell("들여쓴 각주") { FieldStyle = FieldSheetStyle.IndentedNote }],
        ], 0);
        var sheet = new AnalysisSheet("분석지", "표 범위", [])
        {
            Worksheet = rows, FieldWorksheet = true, GroupNumbers = true,
        }.ForPrint();
        using var fonts = new SheetFonts(sheet);
        var items = SheetPages.Layout(sheet, fonts).SelectMany(page => page.Items).ToArray();
        var canvas = new FieldPdfStyleCheck();
        foreach (var item in items) item.Draw(canvas, fonts);
        if (canvas.TextAlignments["1,234"] != StringAlignment.Far ||
            canvas.TextAlignments["항목"] != StringAlignment.Center ||
            !canvas.Fills.Contains(Color.FromArgb(232, 241, 250)) ||
            !canvas.Fills.Contains(Color.FromArgb(206, 216, 229)) ||
            canvas.TextColors["계산 소제목"] != Color.FromArgb(40, 45, 55) ||
            canvas.TextColors["수식"] != Color.FromArgb(51, 64, 79) ||
            canvas.TextColors["각주"] != Color.FromArgb(40, 45, 55) ||
            canvas.TextBounds["들여쓴 각주"].Left <= canvas.TextBounds["각주"].Left ||
            Math.Abs(canvas.TextBounds["들여쓴 각주"].Right - canvas.TextBounds["각주"].Right) > .01f)
            throw new FacilityReviewFailure("PDF의 정렬·채우기·테두리·글자색·들여쓰기가 Excel 셀 스타일과 다릅니다.");
        log.AppendLine("PASS PDF 표와 설명에 Excel 셀의 스타일 적용");

        const float leftInset = 7.5f;
        const float rightInset = 4.6f;
        var insetSheet = sheet with { FieldPdfTableInsets = (leftInset, rightInset) };
        using var insetFonts = new SheetFonts(insetSheet);
        var insetCanvas = new FieldPdfStyleCheck();
        foreach (var item in SheetPages.Layout(insetSheet, insetFonts).SelectMany(page => page.Items))
            item.Draw(insetCanvas, insetFonts);
        if (Math.Abs(insetCanvas.TextBounds["서비스 교통량"].Left - canvas.TextBounds["서비스 교통량"].Left - leftInset) > .01f ||
            Math.Abs(canvas.TextBounds["1,234"].Right - insetCanvas.TextBounds["1,234"].Right - rightInset) > .01f ||
            insetCanvas.TextBounds["각주"] != canvas.TextBounds["각주"])
            throw new FacilityReviewFailure("PDF 표 들여쓰기는 표 너비에만 적용되어야 합니다.");
        log.AppendLine("PASS PDF 표 좌우 들여쓰기와 본문 폭");
    }

    private sealed class FieldPdfStyleCheck : SheetCanvas
    {
        internal Dictionary<string, StringAlignment> TextAlignments { get; } = new(StringComparer.Ordinal);
        internal Dictionary<string, Color> TextColors { get; } = new(StringComparer.Ordinal);
        internal Dictionary<string, RectangleF> TextBounds { get; } = new(StringComparer.Ordinal);
        internal HashSet<Color> Fills { get; } = [];
        internal HashSet<string> ScriptRuns { get; } = new(StringComparer.Ordinal);

        internal override void Rectangle(RectangleF box, Color? fill, Color? line, float stroke)
        {
            if (fill is { } color) Fills.Add(color);
        }

        internal override void Text(string text, Font font, Color ink, RectangleF box, StringAlignment horizontal,
            StringAlignment vertical, bool fit, bool scriptSize)
        {
            TextAlignments[text] = horizontal;
            TextColors[text] = ink;
            TextBounds[text] = box;
            if (scriptSize) ScriptRuns.Add(text);
        }

        protected override float TextWidth(string text, Font font) => text.Length * font.SizeInPoints / 2;
    }

    private static void CompareReportFontPreview(AnalysisSheet sheet, string tool, string mode, string output, StringBuilder log)
    {
        Directory.CreateDirectory(output);
        var baseline = sheet with { CompactPdfTables = true, FieldPdfTableInsets = default };
        int Capture(string font, FontFamily? family, float fieldBodySize = 8, float? fieldSideMargin = null,
            AnalysisSheet? printVariant = null)
        {
            var outputSheet = printVariant ?? baseline;
            var pages = PdfSheetWriter.PageCount(outputSheet, family, fieldBodySize, fieldSideMargin);
            for (var page = 0; page < pages; page++)
            {
                using var bitmap = PdfSheetWriter.RenderPage(outputSheet, page, 96, family, fieldBodySize, fieldSideMargin);
                bitmap.Save(Path.Combine(output, $"{mode}-{font}-{page + 1:D2}.png"));
            }
            return pages;
        }

        var bundled = Capture("khca-square", null, fieldSideMargin: 42.52f);
        var workbookSize = Capture("khca-square-9pt", null, 9, fieldSideMargin: 42.52f);
        var workbookMargin = Capture("khca-square-margin-48", null, fieldSideMargin: 48.52f);
        var combined = Capture("khca-square-9pt-margin-48", null, 9, fieldSideMargin: 48.52f);
        var workbookRows = Capture("khca-square-rows-15", null, fieldSideMargin: 48.52f,
            printVariant: baseline with { CompactPdfTables = false });
        log.AppendLine($"{tool}/{mode} · GDI 미리보기 96 DPI · KHCA Square {bundled}쪽 · Excel 본문 9pt {workbookSize}쪽 · 여백 48.52pt {workbookMargin}쪽 · 9pt 및 48.52pt {combined}쪽 · 최소 행 높이 15pt {workbookRows}쪽");
        var inset = Capture("khca-square-table-inset", null, tool == "arterial" ? 9 : 8, fieldSideMargin: 48.52f,
            printVariant: sheet with { FieldPdfTableInsets = (7.5f, 7.5f) });
        log.AppendLine($"{tool}/{mode} · 구역 띠는 유지하고 표만 좌우 7.5pt 들여쓰기 {inset}쪽");
        if (tool == "arterial")
        {
            var tableEdges = Capture("khca-square-table-edges", null, 9, fieldSideMargin: 48.52f,
                printVariant: sheet);
            log.AppendLine($"{tool}/{mode} · 간선도로 PDF의 실제 좌우 표 폭 {tableEdges}쪽");
            var compact = Capture("khca-square-compact-sections", null, 9, fieldSideMargin: 48.52f,
                printVariant: baseline with { CompactPdfSections = true });
            log.AppendLine($"{tool}/{mode} · 좁은 구역 간격 {compact}쪽");
        }

        FontFamily malgun;
        try { malgun = new FontFamily("Malgun Gothic"); }
        catch (ArgumentException)
        {
            log.AppendLine("미실행 · 맑은 고딕이 설치되지 않았습니다.");
            return;
        }
        using (malgun)
        {
            var windows = Capture("malgun-gothic", malgun, fieldSideMargin: 42.52f);
            log.AppendLine($"{tool}/{mode} · GDI 미리보기 96 DPI · {malgun.Name} {windows}쪽");
        }
    }

    private static void VerifyFacilityResultNumbers(Form active, Control result)
    {
        var controls = DesktopTheme.Descendants(result).ToArray();
        foreach (var summary in controls.OfType<KeyFigures>())
            foreach (var (label, unit, value) in Member<(string Label, string Unit, string Value)[]>(summary, "figures"))
                CheckIntegerDisplay(label, value, unit, "요약 카드");
        foreach (var row in controls.OfType<TableLayoutPanel>().Where(table => table.AccessibleName == "보조 지표"))
        {
            var cards = row.Controls.OfType<RoundedGroupBox>().ToArray();
            if (row.ColumnCount != 5 || cards.Any(card => Math.Abs(card.Width - (row.Width - 2 * KeyFigures.Gap(row)) / 3) > 4))
                throw new FacilityReviewFailure("보조 지표의 1/3 카드 너비 불일치");
            foreach (var card in cards)
                CheckIntegerDisplay(card.Text, card.Controls.OfType<Label>().Single().Text, "", "보조 카드");
        }
        foreach (var grid in controls.OfType<PresentationGrid>())
        {
            var headers = grid.Columns.Cast<DataGridViewColumn>().Select(column => column.HeaderText).ToArray();
            foreach (DataGridViewRow row in grid.Rows)
            {
                var cells = row.Cells.Cast<DataGridViewCell>().Select(cell => cell.Value).ToArray();
                foreach (DataGridViewCell cell in row.Cells)
                {
                    var (label, unit) = FacilityResultNumbers.ColumnContext(headers, cells, cell.ColumnIndex);
                    CheckIntegerDisplay(label, Convert.ToString(cell.FormattedValue) ?? "", unit, "결과 표");
                }
            }
        }
        foreach (var (label, value) in AnalysisPresentation.Get(active)?.Metrics ?? [])
            CheckIntegerDisplay(label, value, "", "결과 패널");
    }

    private static void VerifyFacilityPrintNumbers(AnalysisSheet sheet)
    {
        foreach (var result in sheet.Blocks.OfType<SheetResult>())
            CheckIntegerDisplay("", result.Text, "", "분석지 요약");
        foreach (var table in sheet.Blocks.OfType<SheetTable>().Where(table => table.HeaderRows == 1))
        {
            var headers = table.Rows[0].Select(cell => cell.Text).ToArray();
            if (headers.LastOrDefault() == "기본값") continue;
            foreach (var row in table.Rows.Skip(1))
            {
                var cells = row.Select(cell => cell.Value).ToArray();
                for (var column = 0; column < row.Count; column++)
                {
                    var (label, unit) = FacilityResultNumbers.ColumnContext(headers, cells, column);
                    CheckIntegerDisplay(label, row[column].DisplayText(grouped: true), unit, "분석지 표");
                }
            }
        }
    }

    private static void VerifyDiamondGreenLoss(AnalysisSheet sheet, string mode, string variant, StringBuilder log)
    {
        var book = sheet.Worksheet?.Rows ?? throw new FacilityReviewFailure("결합부 분석지 표가 없습니다.");
        var printed = sheet.ForPrint().Blocks.OfType<SheetNote>().Select(note => note.Text);
        foreach (var content in new[] { book.Select(row => row.FirstOrDefault()?.Text ?? ""), printed })
        {
            var lines = content.ToArray();
            if (!lines.Any(line => line.StartsWith("QL = QV × lQ", StringComparison.Ordinal)) ||
                !lines.Any(line => line.Contains("추가녹색손실시간 없음", StringComparison.Ordinal)) ||
                !lines.Any(line => line.StartsWith("LDS =", StringComparison.Ordinal) && line.Contains("식 9-6", StringComparison.Ordinal)) ||
                (mode == "example-1" && !lines.Any(line => line.Contains("2.60 초      〈식 9-1〉", StringComparison.Ordinal))) ||
                (mode == "example-2" && !lines.Any(line => line.EndsWith("23.96 초      〈식 9-6〉", StringComparison.Ordinal))))
                throw new FacilityReviewFailure($"결합부 {mode} · 분석지 추가녹색손실의 대입·결과 누락");
            if (mode == "example-2" && (!ShowsSharedRight("EB-TR", "122.4", "446.8") ||
                !ShowsSharedRight("WB-TR", "73.8", "355.2")))
                throw new FacilityReviewFailure("결합부 예제 2 · 실질전용 판정에 사용한 VRF·VSTR 값이 다릅니다.");

            bool ShowsSharedRight(string lane, string filtered, string remaining) =>
                lines.Any(line => line.Contains(lane, StringComparison.Ordinal) && line.Contains(filtered, StringComparison.Ordinal) &&
                    line.Contains(remaining, StringComparison.Ordinal) && line.EndsWith("직진-우회전 공용", StringComparison.Ordinal));
        }
        log.AppendLine($"PASS diamond/{mode}/{variant} · 내부링크 대기행렬과 미사용 녹색의 분석지 대입");
    }

    private static void VerifyBicycleCrossingReport(StringBuilder log)
    {
        var signal = new BicycleSignal(40, 100, Pedestrian: true, Crossing: 30, Width: 0, Bikes: 150);
        var input = new BicycleInput { Mode = BicycleMode.Signal, Width = 2.4, Bikes = 120, Pmd = 50, Signals = [signal] };
        var local = BicycleAnalysis.Calculate(input).Signals!.Single();
        var localSheet = BicycleSignalSheet.Build(input, local);
        RequireReport(localSheet, "150 대/h", "0 대/h", "150 대/h", "18.5/3.6 × 150 + 22/3.6 × 0");

        var defaultInput = input with { Signals = [signal with { Bikes = 0, Pmd = 0 }] };
        var defaults = BicycleAnalysis.Calculate(defaultInput).Signals!.Single();
        RequireReport(BicycleSignalSheet.Build(defaultInput, defaults), "120 대/h", "50 대/h", "170 대/h", "18.5/3.6 × 120 + 22/3.6 × 50");
        log.AppendLine("PASS bicycle/signal-5 · 횡단속도 대입과 입력 폭·교통량의 실제 적용값");

        static void RequireReport(AnalysisSheet sheet, string bicycles, string pmds, string total, string terms)
        {
            var rows = sheet.Worksheet?.Rows ?? throw new FacilityReviewFailure("자전거 신호교차로 분석지 표가 없습니다.");
            var fields = rows.SelectMany(row => row).Select(cell => cell.Text).ToArray();
            var printed = sheet.ForPrint().Blocks.OfType<SheetNote>().Select(note => note.Text);
            var traffic = Array.IndexOf(fields, "일반 자전거 교통량");
            if (!fields.Contains("2.40 m") || traffic < 0 || traffic + 5 >= fields.Length ||
                fields[traffic + 1] != bicycles || fields[traffic + 3] != pmds || fields[traffic + 5] != total ||
                !fields.Any(line => line.Contains(terms, StringComparison.Ordinal)) || !printed.Any(line => line.Contains(terms, StringComparison.Ordinal)))
                throw new FacilityReviewFailure("자전거 횡단속도에 사용한 도로 폭·교통량과 분석지 대입값이 다릅니다.");
        }
    }

    private static void VerifyMultilaneFormulaRuns(AnalysisSheet sheet, string workbookPath, string mode, StringBuilder log)
    {
        var (coordinate, marker, script, prefix) = mode == "type-i-operation"
            ? ("A15", "HV", SheetScript.Subscript, "fHV = 1 /")
            : ("A27", "3", SheetScript.Superscript, "S = Sf /");
        using var archive = ZipFile.OpenRead(workbookPath);
        using var worksheet = archive.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var xml = XDocument.Load(worksheet);
        var ns = xml.Root!.Name.Namespace;
        var formulaCell = xml.Descendants(ns + "c").SingleOrDefault(cell => (string?)cell.Attribute("r") == coordinate);
        var align = script == SheetScript.Subscript ? "subscript" : "superscript";
        var workbookHasScript = formulaCell?.Descendants(ns + "r").Any(run =>
            (string?)run.Element(ns + "rPr")?.Element(ns + "vertAlign")?.Attribute("val") == align &&
            (string?)run.Element(ns + "t") == marker) == true;
        var printable = sheet.ForPrint();
        var printHasScript = printable.Blocks.OfType<SheetNote>().Any(note =>
            note.Formula is { } formula && note.Text.StartsWith(prefix, StringComparison.Ordinal) &&
            formula.Runs.Any(run => run.Script == script && run.Text == marker));
        using var fonts = new SheetFonts(printable);
        var canvas = new FieldPdfStyleCheck();
        foreach (var item in SheetPages.Layout(printable, fonts).SelectMany(page => page.Items))
            item.Draw(canvas, fonts);
        if (!workbookHasScript || !printHasScript || !canvas.ScriptRuns.Contains(marker))
            throw new FacilityReviewFailure($"다차로도로 {mode} 산식의 첨자가 분석지에서 누락됐습니다.");
        log.AppendLine($"PASS multilane/{mode} · Excel과 PDF 인쇄 정의의 첨자");
    }

    private static void VerifyGridHeaderWrapping(Font font, StringBuilder log)
    {
        if (!DesktopTheme.GridHeaderLines("번호", font, 5).SequenceEqual(new[] { "번호" }) ||
            !DesktopTheme.GridHeaderLines("포화교통류율 (대/시)", font, 5).SequenceEqual(new[] { "포화교통류율", "(대/시)" }) ||
            !DesktopTheme.GridHeaderLines("개별 밀도 (승용차/km/차로)", font, 5).SequenceEqual(new[] { "개별", "밀도", "(승용차/km/차로)" }) ||
            !DesktopTheme.GridHeaderLines("개별 밀도 (승용차/km/차로)", font, 500).SequenceEqual(new[] { "개별 밀도", "(승용차/km/차로)" }))
            throw new FacilityReviewFailure("표 머리글이 단어 또는 단위 괄호 안에서 나뉩니다.");
        log.AppendLine("PASS diamond · 표 머리글 단어와 괄호 단위 보존");
    }

    private static void VerifyPedestrianQuantityEntry(Form active, StringBuilder log)
    {
        var editor = Member<(Label Caption, TextBox Box)>(active, "people").Box;
        var next = Member<ComboBox>(active, "peak");
        var original = editor.Text;
        if (!editor.Focus()) throw new FacilityReviewFailure("보행량 입력칸에 포커스를 줄 수 없습니다.");
        editor.Text = "2187";
        if (!next.Focus() || editor.Text != 2187.ToString("N0", System.Globalization.CultureInfo.CurrentCulture))
            throw new FacilityReviewFailure("보행량 입력을 마친 뒤 천 단위 구분이 표시되지 않습니다.");
        editor.Text = original;
        Member<DocumentEdits>(active, "edits").Reset();
        log.AppendLine("PASS pedestrian · 보행량 입력에서 포커스를 옮길 때 천 단위 표시");
    }

    private static void VerifyEmptyDiamondRoutes(Form active, AnalysisSheet sheet, StringBuilder log)
    {
        var example = DiamondAnalysis.Calculate(DiamondExamples.Load(2));
        var zero = example.Routes.Where(route => route.Demand == 0).Select(route => route.Code).ToHashSet();
        var computed = example.Routes.Where(route => route.Demand > 0 && route.Delay.HasValue).ToArray();
        var total = computed.Sum(route => route.Demand);
        var delay = computed.Sum(route => route.Demand * route.Delay!.Value) / total;
        var screen = Member<DataGridView>(active, "routes");
        var table = sheet.Blocks.OfType<SheetTable>().SingleOrDefault(block =>
            block.Rows[0][0].Text == "기종점 이동류") ??
            throw new FacilityReviewFailure("분석지에서 기종점 이동류 표를 찾지 못했습니다.");
        if (!table.Rows.Any(row => row[0].Text == "A  교차로2 남측(NB 유출) 연결로 → 서측 일반도로") ||
            !table.Rows.Any(row => row[0].Text == "E  서측 일반도로 → 교차로2 북측(진출) 연결로"))
            throw new FacilityReviewFailure("기종점 이동류의 연결로 위치와 진출·유출 표기가 다릅니다.");
        static bool ShowsNoDemand(IReadOnlyList<SheetCell> row, string code) =>
            row.Count == 4 && row[0].Text.StartsWith(code + "  ", StringComparison.Ordinal) &&
            row[1].Text == "0" && row[2].Text == "-" && row[3].Text == "-";
        if (zero.Count == 0 || total != example.Demand || Math.Abs(example.Delay - delay) > 1e-8 ||
            !zero.All(code => table.Rows.Any(row => ShowsNoDemand(row, code)) &&
                sheet.Worksheet?.Rows.Any(row => ShowsNoDemand(row, code)) == true &&
                screen.Rows.Cast<DataGridViewRow>().Any(row => Equals(row.Cells[0].Value, code) &&
                    row.Cells.Cast<DataGridViewCell>().Skip(1).Take(3).All(cell => Equals(cell.Value, "—")))))
            throw new FacilityReviewFailure("무수요 기종점 행의 화면·분석지 또는 원래 가중 지체가 다릅니다.");
        log.AppendLine($"다이아몬드 예제 2 · 무수요 {string.Join(" ", zero.Order())} 화면 — · 분석지 0 / - / - · 교통량 {total:F4} · 지체 {delay:F8}");
    }

    private static void WatchFacilityTabOrder(Control root, StringBuilder log, string scenario)
    {
        var previousFocus = DesktopTheme.Descendants(root).FirstOrDefault(control => control.Focused);
        var seen = new HashSet<Control>();
        var names = new List<string>();
        Control? current = null;
        while (root.SelectNextControl(current, forward: true, tabStopOnly: true, nested: true, wrap: false))
        {
            var next = DesktopTheme.Descendants(root).FirstOrDefault(control => control.Focused);
            if (next is null || !seen.Add(next)) break;
            names.Add(Clean(next.AccessibleName ?? (next.Text.Length > 0 ? next.Text : next.GetType().Name)));
            current = next;
        }
        if (previousFocus?.CanFocus == true) previousFocus.Focus();
        log.AppendLine($"{scenario} · WinForms Tab 순회 {names.Count}개 · {string.Join(" → ", names)}");
    }

    private static string Clean(string value) => value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
    private static T Member<T>(object owner, string field) => (T)(owner.GetType()
        .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(owner)
        ?? throw new InvalidOperationException($"캡처 입력을 찾을 수 없습니다: {field}"));

    private static bool Modal<T>(Action open, Action<T> capture, DialogResult answer = DialogResult.Cancel) where T : Form
    {
        var automatic = AppMessage.Automatic;
        var captured = false;
        Exception? failure = null;
        using var timer = new System.Windows.Forms.Timer { Interval = 560 };
        timer.Tick += (_, _) =>
        {
            if (Application.OpenForms.OfType<T>().LastOrDefault(form => form.Visible && form.Modal) is not { } dialog) return;
            timer.Stop();
            try { capture(dialog); captured = true; }
            catch (Exception error) { failure = error; }
            finally { dialog.DialogResult = answer; }
        };
        try
        {
            AppMessage.Automatic = null;
            timer.Start();
            open();
        }
        finally { timer.Stop(); AppMessage.Automatic = automatic; }
        if (failure is FacilityReviewFailure reviewFailure) throw reviewFailure;
        if (failure is not null) throw new InvalidOperationException("대화상자 캡처 실패", failure);
        return captured;
    }

    private static async Task VisitTabs(Control root, string kind, string title,
        Action<string, string, Form?> photo, Action<string> note, bool includeResults)
    {
        var tab = DesktopTheme.Descendants(root).OfType<TabControl>().FirstOrDefault(control => control.Visible);
        if (tab is null)
        {
            CaptureScroll(root, kind, title, photo, note);
            return;
        }
        var original = tab.SelectedTab;
        foreach (var page in tab.TabPages.Cast<TabPage>().Where(page => page.Enabled &&
            (includeResults || !page.Text.Contains("결과"))))
        {
            tab.SelectedTab = page;
            await Task.Delay(500);
            if (page.Text == "독립 교차로 결과" && page.Controls.OfType<Label>()
                .FirstOrDefault(label => label.Text.Contains("200 m 미만", StringComparison.Ordinal)) is { } empty)
            {
                var center = new Point(page.ClientSize.Width / 2, page.ClientSize.Height / 2);
                if (!empty.Visible || page.GetChildAtPoint(center, GetChildAtPointSkip.Invisible) != empty)
                    throw new InvalidOperationException("독립 교차로 결과의 해당 없음 안내가 가려졌습니다.");
            }
            await VisitTabs(page, kind, $"{title} › {page.Text}", photo, note, includeResults);
        }
        if (original is { Enabled: true }) tab.SelectedTab = original;
    }

    private static ScrollableControl? AncestorScrollPanel(Control control)
    {
        for (var ancestor = control.Parent; ancestor is not null; ancestor = ancestor.Parent)
            if (ancestor is ScrollableControl { AutoScroll: true } scroll) return scroll;
        return null;
    }

    private static void CheckApprovedFacilityTabs(Form window, string key, string mode, StringBuilder log)
    {
        string[]? expected = key switch
        {
            "diamond" => ["기본·연결", "차로·기하구조", "교통량", "신호조건"],
            "bicycle" when mode.StartsWith("basic-") => ["기본 조건", "방향별 교통량"],
            "bicycle" when mode.StartsWith("signal-") => ["기본 조건", "교차로 신호조건"],
            "bicycle" when mode.StartsWith("urban-") => ["기본 조건", "도시가로 부분 구간"],
            _ => null,
        };
        if (expected is null) return;
        var tabs = Member<TabControl>(window, "tabs");
        var actual = tabs.TabPages.Cast<TabPage>().Select(page => page.Text).ToArray();
        if (!actual.SequenceEqual(expected))
            throw new InvalidOperationException($"{key}/{mode} 입력 탭 불일치 · {string.Join(" / ", actual)}");
        log.AppendLine($"{key}/{mode} 입력 탭 확인 · {string.Join(" / ", actual)}");
    }

    private static void CheckBicycleHiddenInputs(Form window, string folder, StringBuilder log)
    {
        var method = typeof(BicycleWindow).GetMethod("ReadInput", BindingFlags.Instance | BindingFlags.NonPublic)!;
        BicycleInput Read(bool all) => (BicycleInput)method.Invoke(window, [all])!;
        var mode = Member<ComboBox>(window, "mode");
        var traffic = Member<DataGridView>(window, "traffic");
        var original = traffic.Rows[0].Cells[3].Value;
        var path = Path.Combine(folder, "bicycle-hidden-input-test.khca26");
        try
        {
            traffic.Rows[0].Cells[3].Value = 123;
            var urban = Read(true);
            mode.SelectedIndex = 0;
            BicycleFiles.Write(path, Read(true));
            var reopened = BicycleFiles.Read(path);
            if (reopened.Mode != BicycleMode.Basic || reopened.Forward[0].Volume != 123 ||
                !reopened.Segments.SequenceEqual(urban.Segments) ||
                !reopened.Signals.SequenceEqual(urban.Signals) || Read(false).Signals.Count != 0)
                throw new InvalidOperationException("자전거 분석 유형 변경 후 숨긴 입력의 자체 파일 왕복 불일치");
            log.AppendLine("자전거 · 유형 전환 후 숨긴 신호·부분 구간의 자체 파일 왕복 확인");
        }
        finally
        {
            mode.SelectedIndex = 2;
            traffic.Rows[0].Cells[3].Value = original;
            File.Delete(path);
        }
    }

    private static void CaptureScroll(Control root, string kind, string title, Action<string, string, Form?> photo, Action<string> note)
    {
        var controls = DesktopTheme.Descendants(root).Prepend(root).Where(control => control.Visible).ToArray();
        photo(kind, title + " · 상단", null);
        if (kind is "input" or "blank")
        {
            foreach (var rows in controls.OfType<TableLayoutPanel>().Where(table => table.ColumnCount == 3))
            {
                var inputs = rows.Controls.Cast<Control>()
                    .Where(control => control.Visible && control is ComboBox or NumericUpDown or TextBox)
                    .OrderBy(rows.GetRow).ToArray();
                for (var index = 1; index < inputs.Length; index++)
                {
                    var previous = inputs[index - 1];
                    var current = inputs[index];
                    if (previous is ComboBox && rows.GetRow(previous) < rows.GetRow(current) && current.Top - previous.Bottom < 2)
                        throw new FacilityReviewFailure($"입력 행 간격 {previous.AccessibleName} / {current.AccessibleName} · {current.Top - previous.Bottom}px");
                }
            }
            foreach (var name in controls.OfType<TextBox>().Where(box => box.AccessibleName is
                "노선명" or "결합부 명칭" or "구간명" or "시설 명칭" or "도로명"))
                if (name.Parent is TableLayoutPanel { ColumnCount: 3 } rows &&
                    (rows.GetColumnSpan(name) != 1 || rows.GetPositionFromControl(name).Column != 1))
                    throw new FacilityReviewFailure($"이름 칸이 공통 입력 열에 정렬되지 않았습니다 · {name.AccessibleName}");
            foreach (var card in controls.OfType<RoundedGroupBox>().Where(card => card.AccessibleRole == AccessibleRole.Grouping))
                if (!DesktopTheme.Descendants(card).Any(control => control.Visible && control is not Panel and not Label))
                    note($"캡처 중 관찰 · 빈 입력 카드 {card.Text} ({title})");
        }
        if (kind == "input")
        {
            foreach (var details in controls.OfType<FacilityDetails>().Where(details => details.CanToggle))
            {
                var scroll = AncestorScrollPanel(details);
                var originalPosition = scroll is null ? 0 : -scroll.AutoScrollPosition.Y;
                var expanded = details.Expanded;
                try
                {
                    foreach (var open in new[] { false, true })
                    {
                        details.SetExpanded(open);
                        root.PerformLayout();
                        scroll?.ScrollControlIntoView(details);
                        photo(open ? "details-open" : "details-closed", $"{title} · {details.SectionName} {(open ? "펼침" : "접힘")}", null);
                    }
                }
                finally
                {
                    details.SetExpanded(expanded);
                    if (scroll is not null) scroll.AutoScrollPosition = new Point(0, originalPosition);
                }
            }
        }
        foreach (var panel in controls.OfType<ScrollableControl>().Where(panel => panel.AutoScroll))
        {
            var scrolling = panel.VerticalScroll;
            if (!scrolling.Visible || scrolling.LargeChange <= 1) continue;
            var original = -panel.AutoScrollPosition.Y;
            var step = Math.Max(1, scrolling.LargeChange - Math.Min(50, scrolling.LargeChange / 4));
            var end = Math.Max(0, scrolling.Maximum - scrolling.LargeChange + 1);
            for (var y = Math.Min(end, step); y > 0; y = Math.Min(end, y + step))
            {
                panel.AutoScrollPosition = new Point(0, y);
                photo(kind + "-scroll", $"{title} · 세로 스크롤 {y}px", null);
                if (y == end) break;
            }
            panel.AutoScrollPosition = new Point(0, original);
        }
        foreach (var grid in controls.OfType<DataGridView>())
        {
            var label = grid.AccessibleName ?? grid.Columns.Cast<DataGridViewColumn>().FirstOrDefault()?.HeaderText ?? "표";
            var rows = grid.Rows.Cast<DataGridViewRow>().Where(row => row.Visible && !row.Frozen && !row.IsNewRow).ToArray();
            var original = grid.FirstDisplayedScrollingRowIndex;
            var visibleRows = grid.DisplayedRowCount(true);
            if (visibleRows == 0 && rows.Length > 0)
            {
                note($"캡처 중 관찰 · {label} 표의 행이 보이지 않음 ({rows.Length}행, 표 높이 {grid.Height}px)");
                continue;
            }
            var step = Math.Max(1, grid.DisplayedRowCount(false) - 1);
            for (var i = step; i < rows.Length; i += step)
            {
                if (rows[i].Displayed && rows[^1].Displayed) break;
                grid.FirstDisplayedScrollingRowIndex = rows[i].Index;
                photo(kind + "-rows", $"{title} · {label} 표 {rows[i].Index + 1}행부터", null);
            }
            if (original >= 0 && rows.Length > 0 && !grid.Rows[original].Frozen) grid.FirstDisplayedScrollingRowIndex = original;

            var horizontal = grid.Controls.OfType<HScrollBar>().FirstOrDefault(scroll => scroll.Visible);
            if (horizontal is null) continue;
            var offset = grid.HorizontalScrollingOffset;
            var columns = grid.Columns.Cast<DataGridViewColumn>().Where(column => column.Visible).Sum(column => column.Width);
            var width = Math.Max(1, grid.DisplayRectangle.Width - 40);
            for (var x = width; x < columns; x += width)
            {
                grid.HorizontalScrollingOffset = x;
                if (grid.HorizontalScrollingOffset == offset) break;
                photo(kind + "-columns", $"{title} · {label} 표 가로 {grid.HorizontalScrollingOffset}px", null);
                if (grid.HorizontalScrollingOffset < x) break;
            }
            grid.HorizontalScrollingOffset = offset;
        }
    }

    private static bool ApplyArterialBoundary(Form active)
    {
        var input = ArterialExamples.Load(1);
        var result = ArterialAnalysis.Calculate(input);
        var boundary = result.SpeedBoundaries[2];
        var speed = Math.Ceiling(boundary * 100) / 100 + .001;
        if (ResultNumber.PreserveBand(speed, 1, result.SpeedBoundaries, ResultMeasure.HigherInclusive).Digits <= 1) return false;
        var grid = Member<DataGridView>(active, "samples");
        foreach (DataGridViewRow row in grid.Rows)
            if (!row.IsNewRow) { row.Cells[1].Value = 3.6 * result.Length / speed; row.Cells[2].Value = null; }
        return true;
    }

    private static (string Label, Action Restore)? MakeInvalid(string key, Form active)
    {
        if (key is "highway" or "connector" or "multilane")
            return SetNumber(Member<NumericUpDown>(active, "phf"), 0, "PHF 0");
        if (key == "weaving")
        {
            var grade = Member<NumericUpDown>(active, "grade");
            var length = SetNumber(Member<NumericUpDown>(active, "gradeLength"), 0, "오르막 2% 이상 · 경사구간 길이 누락");
            var incline = SetNumber(grade, 2.5m, length.Item1);
            grade.Focus();
            return (length.Item1, () => { length.Item2(); incline.Item2(); });
        }
        if (key == "twolane")
            return SetNumber(Member<NumericUpDown>(active, "small"), 100, "중차량 비율 합계 100% 초과");
        if (key == "arterial") return ChangeCell(Member<DataGridView>(active, "segments")[2, 0], "", "첫 소구간 길이 누락");
        if (key == "diamond") return SetText(Member<Dictionary<string, TextBox>>(active, "fields")["phf"], "0", "PHF 0");
        if (key == "pedestrian")
            return SetText(Member<(Label Caption, TextBox Box)>(active, "people").Box, "-1", "보행량 −1");
        if (key == "bicycle")
            return SetText(Member<Dictionary<string, (Label Label, TextBox Box)>>(active, "fields")["폭 (m)"].Box, "-1", "도로 폭 −1");
        if (key == "transit")
            return SetText((TextBox)Member<Dictionary<string, Control>>(active, "values")["headway"], "오류", "배차간격에 숫자가 아닌 값");
        if (key == "corridor")
        {
            if (Member<TextBox>(active, "quarters") is { Visible: true } quarters)
                return SetText(quarters, "100 / 200", "15분 환산 수요 두 구간 누락");
            var grid = Member<DataGridView>(active, "inputTable");
            var delete = DesktopTheme.Descendants(active).OfType<Button>().Single(button => button.Visible && button.Text == "삭제");
            while (grid.Rows.Count > 0)
            {
                grid.CurrentCell = grid[0, 0];
                var count = grid.Rows.Count;
                delete.PerformClick();
                if (grid.Rows.Count == count) return null;
            }
            return ("필수 소구간 전체 제거 · 저장하지 않을 임시 상태", () => { });
        }
        return null;
    }

    private static (string, Action) SetNumber(NumericUpDown field, decimal value, string label)
    {
        var original = field.Value;
        field.Focus();
        field.Value = Math.Clamp(value, field.Minimum, field.Maximum);
        return (label, () => field.Value = original);
    }

    private static (string, Action) SetText(TextBox field, string value, string label)
    {
        var original = field.Text;
        field.Focus();
        field.Text = value;
        return (label, () => field.Text = original);
    }

    private static (string, Action) ChangeCell(DataGridViewCell cell, string value, string label)
    {
        var original = cell.Value;
        cell.DataGridView!.CurrentCell = cell;
        cell.DataGridView.Focus();
        cell.Value = value;
        return (label, () => cell.Value = original);
    }
}
