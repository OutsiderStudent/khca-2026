using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class UnsignalizedScreenCheck
{
    // The result display rounds up at an inclusive upper LOS boundary. Verification2026 checks the underlying values.
    private static readonly (string Adjusted, string Label, string Value, string Grade, string Notice)[] Examples =
    [
        ("929.6", "평균운영지체 d (초/대)", "10.1", "B", "평균운영지체 d가 가장 큰 차로"),
        ("1,222.2", "평균운영지체 d (초/대)", "15.5", "C", "평균운영지체 d가 가장 큰 차로"),
        ("775.8", "상충횟수 (회/시)", "117.0", "C", "상충횟수 기준 등급 B"),
    ];

    internal static int Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, "log.txt")) { AutoFlush = true };
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        var messages = new List<(string Text, MessageBoxButtons Buttons)>();
        var originalAnswer = AppMessage.Automatic;
        AppMessage.Automatic = (text, buttons) =>
        {
            messages.Add((text, buttons));
            return buttons == MessageBoxButtons.YesNoCancel ? DialogResult.No
                : buttons == MessageBoxButtons.OK ? DialogResult.OK : DialogResult.Cancel;
        };
        try
        {
            using var context = new AnalysisWindows();
            context.ShowUnsignalized();
            var workspace = (WorkspaceWindow)context.MainForm!;
            log.WriteLine($"[{elapsed.ElapsedMilliseconds}ms] Windows DPI {workspace.DeviceDpi}");
            var junction = (UnsignalizedWindow)workspace.ActiveAnalysis!;
            var fileMenu = workspace.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "파일");
            var toolbar = workspace.SnapshotToolbar()!;
            var examples = toolbar.Items.OfType<ToolStripDropDownButton>().Single(item => item.Text == "편람 예제");
            var tabs = DesktopTheme.Descendants(junction).OfType<TabControl>().Single(tab => tab.TabCount > 0 && tab.TabPages[0].Text == "입력");
            var traffic = DesktopTheme.Descendants(tabs.TabPages[0]).OfType<DataGridView>().Single(grid => grid.Columns.Contains("direction"));
            void LoadExample(int index)
            {
                var prior = junction;
                var dirty = ((IAnalysisDocument)prior).IsDirty;
                examples.DropDownItems[index].PerformClick();
                junction = (UnsignalizedWindow)workspace.ActiveAnalysis!;
                if (dirty) Require(prior != junction && !prior.IsDisposed && ((IAnalysisDocument)prior).IsDirty,
                    "수정된 탭을 보존하고 예제를 새 탭에 표시");
                toolbar = workspace.SnapshotToolbar()!;
                examples = (ToolStripDropDownButton)workspace.SnapshotCommand("편람 예제")!;
                tabs = DesktopTheme.Descendants(junction).OfType<TabControl>().Single(tab => tab.TabCount > 0 && tab.TabPages[0].Text == "입력");
                traffic = DesktopTheme.Descendants(tabs.TabPages[0]).OfType<DataGridView>().Single(grid => grid.Columns.Contains("direction"));
            }
            Require(!examples.AutoToolTip && string.IsNullOrEmpty(examples.ToolTipText),
                "편람 예제 메뉴 제목을 중복 툴팁으로 표시하지 않음");
            Require(messages.Count == 0, "비신호교차로를 검증 안내 없이 열기");
            Require(workspace.SnapshotTargets().Single(tool => tool.Name == nameof(UnsignalizedWindow)).Title == "비신호교차로",
                "탐색 목록에 비신호교차로 표시");
            log.WriteLine($"비신호교차로 · 모션 사용 가능 {MotionClock.Allowed}");
            using (var unnamedExport = Program.CreateKhcsExportDialog(junction, source: null))
                Require(unnamedExport.FileName == "새 분석.khcs" && unnamedExport.DefaultExt == "khcs",
                    "이름과 프로젝트 파일이 없는 KHCS 저장창의 기본 이름");

            var newDate = DesktopTheme.Descendants(tabs.TabPages[0]).OfType<SurveyDateEditor>().Single();
            Require(newDate.TryGetDate(out var today) && today == DateOnly.FromDateTime(DateTime.Today), "새 분석의 조사일자는 오늘 날짜");

            workspace.WindowState = FormWindowState.Normal;
            workspace.Location = Point.Empty;
            foreach (var size in new[] { new Size(1024, 720), workspace.MinimumSize })
            {
                workspace.Size = size;
                for (var i = 0; i < Examples.Length; i++)
                {
                    LoadExample(i);
                    Application.DoEvents();
                    using (var exampleExport = Program.CreateKhcsExportDialog(junction, source: null))
                        Require(junction is IAnalysisDocument { DocumentName: { Length: > 0 } exampleName } &&
                            exampleExport.FileName == exampleName + ".khcs",
                            $"예제 {i + 1} KHCS 저장창의 교차로명 기본 파일명");
                    Require(tabs.SelectedTab!.Text == "입력", $"예제 {i + 1}를 불러오면 입력 유지");
                    Require(RunWithF5(junction), $"예제 {i + 1} F5 분석 실행");
                    Application.DoEvents();
                    var expected = Examples[i];
                    var summary = AnalysisPresentation.Get(junction)!;
                    log.WriteLine(string.Join(" · ", summary.Metrics.Select(metric => $"{metric.Label}={metric.Value}")));
                    Require(summary.Grade == expected.Grade && summary.Basis == "2026 도로용량편람" &&
                        summary.Metrics.Contains((expected.Label, expected.Value)) &&
                        summary.Metrics.Contains(("보정교통량 (pcph)", expected.Adjusted)),
                        $"{size.Width}px 예제 {i + 1}의 보정교통량·판정 지표·서비스수준");
                    var labels = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<Label>().ToArray();
                    var figures = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<KeyFigures>().Single();
                    Require(tabs.SelectedTab!.Text == "분석 결과" &&
                        figures.AccessibleName!.Contains(i == 2 ? expected.Adjusted : expected.Value, StringComparison.Ordinal) &&
                        labels.Any(label => label.Text.Contains(expected.Notice, StringComparison.Ordinal)),
                        $"{size.Width}px 예제 {i + 1}의 결과 카드와 안내 문구");
                    if (i == 2)
                        Require(summary.Metrics[0] == ("보정교통량 (pcph)", expected.Adjusted) &&
                            summary.Metrics[1].Label == "주도로 비율 (%)" &&
                            summary.Metrics[2] == ("교통량 기준 서비스수준", "C") &&
                            !figures.AccessibleName!.Contains("상충횟수", StringComparison.Ordinal),
                            $"{size.Width}px 무통제는 교통량 기준을 앞에 표시하고 상충횟수는 참고 지표");
                    var cards = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<RoundedGroupBox>().ToArray();
                    var details = cards.Single(card => card.Text == "이동류 상세");
                    var visibleColumns = details.Controls.OfType<DataGridView>().Single().Columns.GetColumnCount(DataGridViewElementStates.Visible);
                    Require(visibleColumns == (i == 2 ? 4 : 15), "무통제는 이동류 관측·보정 열만 표시하고 양방향정지는 상세 열 유지");
                    var preceding = cards.Single(card => card.Text == (i == 2 ? "교차로 요약" : "접근로·배분된 차로별 결과"));
                    if (i < 2)
                    {
                        var groups = preceding.Controls.OfType<DataGridView>().Single();
                        Require(groups.Columns[1].DefaultCellStyle.WrapMode == DataGridViewTriState.True &&
                            groups.AutoSizeRowsMode == DataGridViewAutoSizeRowsMode.AllCells &&
                            groups.Columns[1].Width > groups.Columns[0].Width,
                            $"{size.Width}px 차로군 이름의 전체 줄 높이 확보");
                    }
                    Require(!DesktopTheme.Descendants(tabs.SelectedTab!).OfType<TabControl>().Any() &&
                        details.PointToScreen(Point.Empty).Y >= preceding.PointToScreen(new Point(0, preceding.Height)).Y && details.Controls.OfType<DataGridView>().Single().Rows.Count > 0,
                        "이동류 상세를 요약·차로군별 결과 아래에 별도 탭 없이 표시");
                    if (size == workspace.MinimumSize)
                    {
                        var summaryGrid = cards.Single(card => card.Text == "교차로 요약").Controls.OfType<DataGridView>().Single();
                        VerifyCalculation(summaryGrid, i == 2 ? 2 : 4, i == 2 ? "식 10-6" : "표 10-2");
                        if (i != 2)
                        {
                            Require(summaryGrid.Columns[1].HeaderText == "지체가 가장 큰 차로" &&
                                summaryGrid.Columns[2].HeaderText == "평균운영지체 d (초/대)" &&
                                summaryGrid.Columns[3].HeaderText == "교통량 가중 운영지체 (참고)" &&
                                summaryGrid.Rows[0].Cells[1].Value is string lane && lane.Length > 0,
                                "양방향정지 교차로 요약의 판정 차로·지체·가중 참고값");
                            var groups = preceding.Controls.OfType<DataGridView>().Single();
                            VerifyCalculation(groups, 5, "식 10-5");
                            var movementGrid = details.Controls.OfType<DataGridView>().Single();
                            var analyzedRow = movementGrid.Rows.Cast<DataGridViewRow>().First(row => row.Cells[12].Value is string type &&
                                int.TryParse(type, out _));
                            VerifyCalculation(movementGrid, 7, "식 10-1", analyzedRow.Index);
                        }
                    }
                    Save(workspace, folder, $"unsignalized-example-{i + 1}-{size.Width}");
                }

                LoadExample(0);
                tabs.SelectedIndex = 0;
                Application.DoEvents();
                var disabled = traffic.Rows.Cast<DataGridViewRow>().Where(row => row.Visible)
                    .SelectMany(row => row.Cells.Cast<DataGridViewCell>())
                    .First(cell => cell.ColumnIndex is >= 2 and < 8 && cell.ReadOnly);
                Require(disabled.Style.BackColor == (DesktopTheme.CustomColors ? DesktopTheme.DisabledFill : SystemColors.Control) &&
                    disabled.Style.ForeColor == (DesktopTheme.CustomColors ? DesktopTheme.DisabledText : SystemColors.GrayText),
                    $"{size.Width}px 3지 교통량 비활성 칸의 공통 테마");
                var analyzed = RunWithF5(junction);
                Require(analyzed && tabs.SelectedTab!.Text == "분석 결과", $"{size.Width}px F5 분석 실행");
                var detail = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<RoundedGroupBox>().Single(group => group.Text == "이동류 상세");
                CheckPageEnd(tabs.SelectedTab!, detail, $"{size.Width}px 결과 이동류 상세", Require);
            }

            var sheet = GenericAnalysisSheet.Build(junction, workspace.ToolTitle(typeof(UnsignalizedWindow)), "");
            Require(sheet.Title == "비신호교차로 분석", "범용 분석지 제목에서 검증 상태 분리");

            for (var i = 0; i < Examples.Length; i++)
            {
                LoadExample(i);
                var tabName = UnsignalizedExamples.Load(i + 1).Name;
                var reflect = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(WorkspaceWindow).GetMethod("RefreshTabs", reflect)!.Invoke(workspace, null);
                var strip = DesktopTheme.Descendants(workspace).OfType<DocumentTabStrip>().Single();
                var openTabs = (DocumentTabStrip.Tab[])typeof(DocumentTabStrip).GetField("tabs", reflect)!.GetValue(strip)!;
                var position = Array.FindIndex(openTabs, tab => tab.Active && tab.Key == junction);
                Require(position >= 0 && strip.AccessibleDescription!.Contains($"{tabName} · {position + 1} (선택됨)", StringComparison.Ordinal) &&
                    Equals(typeof(WorkspaceWindow).GetMethod("TabTitle", reflect)!.Invoke(workspace, [junction]), tabName),
                    $"예제 {i + 1}의 문서 탭과 분석지 제안 이름");
                Require(RunWithF5(junction), $"예제 {i + 1} 분석지 내보내기 전 분석 실행");
                var report = junction.BuildAnalysisSheet();
                var bands = report.Blocks.OfType<SheetHeading>().Select(heading => heading.Text).ToArray();
                var tables = report.Blocks.OfType<SheetTable>().ToArray();
                var result = UnsignalizedAnalysis.Calculate(UnsignalizedExamples.Load(i + 1));
                Require(bands.Length == (i == 2 ? 7 : 8) && bands[0] == "1. 일반사항" && bands[1] == "2. 자료입력 과정" &&
                    bands[^1] == "결과" && report.Blocks.OfType<SheetResult>().Single().Text.EndsWith($"(LOS) {result.Grade}", StringComparison.Ordinal),
                    $"예제 {i + 1} KHCS 분석지의 섹션 순서와 결과");
                Require(tables[0].Rows[1][0].Text.StartsWith(i == 0 ? "AP2" : "AP1", StringComparison.Ordinal) &&
                    Math.Abs(tables[0].Rows.Skip(1).Sum(row => (double)row[4].Value!) - result.Adjusted) < 1e-8,
                    $"예제 {i + 1} 접근로별 보정교통량 및 합계");
                if (i == 0)
                {
                    var rows = tables[0].Rows.Skip(1).ToArray();
                    var zeroInput = UnsignalizedExamples.Load(1);
                    zeroInput.Approaches[(int)Approach.East] = zeroInput.Approaches[(int)Approach.East] with { Through = new Traffic() };
                    var zeroSheet = UnsignalizedAnalysisSheet.Build(zeroInput, UnsignalizedAnalysis.Calculate(zeroInput), DateTime.Now);
                    var zeroRows = zeroSheet.Blocks.OfType<SheetTable>().First().Rows.Skip(1).ToArray();
                    var absentDemandCells = new[] { rows[0][3], rows[1][2], rows[2][1] };
                    Require(absentDemandCells.All(cell => cell.IsNumber && Equals(cell.Value, 0d)) &&
                        zeroRows[0][2].IsNumber && Equals(zeroRows[0][2].Value, 0d) &&
                        report.Blocks.OfType<SheetNote>().Single().Text.StartsWith("· 분석 시간 주기 T = 1 시", StringComparison.Ordinal),
                        "3지 입력 교통량 표의 0과 참조 분석 시간 주기 로그를 유지합니다");
                }
                if (i < 2)
                {
                    var movement = result.Movements.First(m => result.AppliedFactors(m.Source, m.Turn).Count > 0 && m.Demand.Observed > 0);
                    var worst = result.LaneGroups.MaxBy(group => group.Delay)!;
                    Require(tables[4].Rows[0][0].Text == "배분된 차로" &&
                        tables[4].Rows[0][3].Text == "cR = cSH − V" &&
                        report.Blocks.OfType<SheetFields>().Any(fields => fields.Items.Select(field => field.Label).SequenceEqual(
                            ["지체가 가장 큰 차로", "평균운영지체 d", "교통량 가중 운영지체 (참고)"])) &&
                        tables[2].Rows.Skip(1).Any(row => row[3].IsNumber && row[4].IsNumber) &&
                        tables[3].Rows.Any(row => row[2].Text == UnsignalizedAnalysisSheet.ResistanceText(result, movement)) &&
                        tables[4].Rows.Any(row => row[0].Text.EndsWith("◀", StringComparison.Ordinal) &&
                            Equals(row[3].Value, Math.Floor(worst.ReserveCapacity)) && row[4].Text == Examples[i].Value),
                        $"예제 {i + 1} 수요비·적용 저항계수·잔여용량·운영지체 연결");
                }
                else
                {
                    Require(tables[1].Rows[0][1].Text == "0.1508" && tables[2].Rows[3][0].Text == "C ◀" &&
                        tables[2].Rows[3][1].Text.Contains("960", StringComparison.Ordinal) &&
                        report.Blocks.OfType<SheetFields>().Any(fields => fields.Items.Contains(("주도로 교통량", "394.4 pcph"))),
                        "예제 3 주도로 보정교통량·네 자리 회귀계수·적용 등급표 연결");
                }
                var xlsx = Path.Combine(folder, $"unsignalized-example-{i + 1}.xlsx");
                var pdf = Path.Combine(folder, $"unsignalized-example-{i + 1}.pdf");
                AnalysisSheetExport.Write(report, xlsx);
                AnalysisSheetExport.Write(report, pdf);
                using var book = System.IO.Compression.ZipFile.OpenRead(xlsx);
                using var reader = new StreamReader(book.GetEntry("xl/worksheets/sheet1.xml")!.Open());
                var xml = System.Xml.Linq.XDocument.Load(reader);
                var numeric = xml.Descendants().Where(cell => cell.Name.LocalName == "c" &&
                    (string?)cell.Attribute("t") != "inlineStr")
                    .SelectMany(cell => cell.Elements().Where(value => value.Name.LocalName == "v")).Select(cell => cell.Value).ToArray();
                var exportedValue = i == 2 ? result.ConflictCoefficient!.Value :
                    double.Parse(Examples[i].Value, System.Globalization.CultureInfo.InvariantCulture);
                Require(numeric.Any(value => double.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out var x) &&
                    Math.Abs(x - exportedValue) < 1e-8),
                    $"예제 {i + 1} XLSX 숫자 셀");
                var printReport = FacilityPrintNumbers.Format(report).ForPrint();
                using var reportFonts = new SheetFonts(printReport);
                var pages = SheetPages.Layout(printReport, reportFonts);
                var expectedHeading = i == 2 ? "6. 분석 로그" : "4. 저항계수";
                Require(pages.Skip(1).Any(page => page.Items.OfType<SheetPages.TextItem>().FirstOrDefault()
                        ?.Text.StartsWith(expectedHeading, StringComparison.Ordinal) == true) &&
                    System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(pdf)).Contains("/ToUnicode ", StringComparison.Ordinal),
                    $"예제 {i + 1} PDF 페이지 구성과 텍스트 인코딩");
            }

            SectionTabs.DetailForCheck = true;
            context.ShowBicycle();
            var bicycle = (BicycleWindow)workspace.ActiveAnalysis!;
            var bikeExamples = workspace.SnapshotToolbar()!.Items.OfType<ToolStripDropDownButton>()
                .Single(item => item.Text == "편람 예제");
            bikeExamples.DropDownItems[0].PerformClick();
            workspace.SnapshotCommand("분석 실행")!.PerformClick();
            UiSnapshot.WaitForAnalysisCommand(workspace.SnapshotCommand("분석 실행")!);
            var speedCell = DesktopTheme.Descendants(bicycle).OfType<DataGridView>().SelectMany(grid => grid.Rows.Cast<DataGridViewRow>())
                .Single(row => Equals(row.Cells[0].Value, "평균 통행속도")).Cells[1];
            var speed = Convert.ToString(speedCell.Value);
            Require(decimal.TryParse(speed, out var speedValue) && speed == speedValue.ToString("N1") &&
                !speedCell.ToolTipText.Contains("16.865040436152217", StringComparison.Ordinal),
                $"자전거도로 예제 속도는 표시 자릿수와 일치 · 표시 {speed}");
            workspace.ShowAnalysis(junction);
            Application.DoEvents();
            Require(workspace.ActiveAnalysis == junction && !bicycle.Visible,
                "이전 자전거도로 화면을 숨기고 같은 비신호교차로 문서로 돌아옴");
            messages.Clear();

            Require(workspace.Text.StartsWith($"비신호교차로 · {Program.ProductName}", StringComparison.Ordinal),
                "비신호교차로 창 제목이 도구명부터 시작");
            var commandNames = workspace.SnapshotToolbar()!.Items.Cast<ToolStripItem>().Where(item => item.Available)
                .Select(item => item.Text).ToArray();
            Require(Array.IndexOf(commandNames, Program.ConvertKhcsCommand) > Array.IndexOf(commandNames, "분석 실행") &&
                Array.IndexOf(commandNames, "일괄 분석") > Array.IndexOf(commandNames, "분석지 내보내기"),
                "비신호교차로 공통 명령 순서");
            workspace.Size = new Size(1024, 740);
            Application.DoEvents();
            Require(workspace.SnapshotCommand("분석지 내보내기")?.Placement == ToolStripItemPlacement.Main &&
                workspace.SnapshotCommand("분석 실행")?.Placement == ToolStripItemPlacement.Main,
                "비신호교차로 1024px에서 분석지 내보내기와 분석 실행 버튼 노출");
            var batchInput = Path.Combine(folder, "unsignalized-batch-input");
            Directory.CreateDirectory(batchInput);
            UnsignalizedFiles.Write(Path.Combine(batchInput, "3지.khca26"), UnsignalizedExamples.Load(1));
            UnsignalizedFiles.WriteOfficial(Path.Combine(batchInput, "무통제.khcs"), UnsignalizedExamples.Load(3));
            File.WriteAllText(Path.Combine(batchInput, "입력오류.khcs"), "2026KHCS-UNSIGNAL|v1");
            var unsupported = UnsignalizedExamples.Load(2);
            unsupported.Approaches[0] = unsupported.Approaches[0] with { AdditionalLanes = 1 };
            UnsignalizedFiles.Write(Path.Combine(batchInput, "추가차로.khca26"), unsupported);
            var (batchItems, batchOutput) = UnsignalizedBatch.Run(batchInput);
            var failures = batchItems.Where(item => item.Result is null).ToArray();
            Require(batchItems.Where(item => item.Result is not null).Select(item => item.Result!.Grade).Order().SequenceEqual(["B", "C"]) &&
                failures.Length == 2 && failures.Any(item => item.Error?.Contains("추가 차로", StringComparison.Ordinal) == true) &&
                Directory.GetFiles(batchOutput, "*.xlsx").Length == 3 && Directory.GetFiles(batchOutput, "*.pdf").Length == 2,
                "비신호교차로 두 형식 일괄 분석과 오류 파일 건너뛰기");
            using (var batchCommand = new ToolStripButton("일괄 분석"))
            using (var firstFile = new ManualResetEventSlim())
            {
                var valid = batchItems.Where(item => item.Result is not null).Select(item => item.File).ToArray();
                var uiThread = Environment.CurrentManagedThreadId;
                var pending = BatchJob.Run<UnsignalizedInput, UnsignalizedResult>(junction, batchCommand, batchInput,
                    "합성 일괄 분석 파일이 없습니다.", _ => valid,
                    (directory, files, progress, cancellation) =>
                    {
                        if (Environment.CurrentManagedThreadId == uiThread)
                            throw new InvalidOperationException("일괄 분석이 UI 스레드에서 실행됐습니다.");
                        return UnsignalizedBatch.Run(directory, files: files, progress: (index, total, file) =>
                        {
                            progress(index, total, file);
                            if (index != 1) return;
                            firstFile.Set();
                            if (!cancellation.WaitHandle.WaitOne(TimeSpan.FromSeconds(10)))
                                throw new TimeoutException("검사에서 일괄 분석 중단 요청을 받지 못했습니다.");
                        }, cancellation: cancellation);
                    }, _ => { });
                WaitForBatch(() => firstFile.IsSet);
                Require(!pending.IsCompleted && batchCommand.Text == "일괄 분석 중단" &&
                    BatchJob.Cancel(batchCommand, _ => { }), "분석 중 UI 명령으로 일괄 분석 중단 요청");
                WaitForBatch(() => pending.IsCompleted);
                var (completed, partialOutput, _) = pending.GetAwaiter().GetResult()
                    ?? throw new InvalidOperationException("중단 후 일괄 분석 결과가 없습니다.");
                Require(completed.Count == 1 && completed[0].Result is not null && partialOutput != batchOutput &&
                    Directory.GetFiles(partialOutput, "*.xlsx").Length == 2 && Directory.GetFiles(partialOutput, "*.pdf").Length == 1 &&
                    Directory.GetFiles(batchOutput, "*.xlsx").Length == 3 && batchCommand.Text == "일괄 분석",
                    "비신호교차로 일괄 분석 중단은 현재 파일의 분석지와 요약을 남기며 앞선 분석을 덮어쓰지 않음");

                static void WaitForBatch(Func<bool> ready)
                {
                    var waiting = System.Diagnostics.Stopwatch.StartNew();
                    while (!ready() && waiting.Elapsed < TimeSpan.FromSeconds(10))
                    {
                        Application.DoEvents();
                        Thread.Sleep(10);
                    }
                    if (!ready()) throw new TimeoutException("일괄 분석 Windows 검사 시간 초과");
                }
            }
            using (var summaryBook = System.IO.Compression.ZipFile.OpenRead(Path.Combine(batchOutput, "일괄분석_요약.xlsx")))
            using (var summarySheet = summaryBook.GetEntry("xl/worksheets/sheet1.xml")!.Open())
            {
                var rows = System.Xml.Linq.XDocument.Load(summarySheet).Descendants().Where(element => element.Name.LocalName == "row");
                foreach (var failure in failures)
                {
                    var row = rows.Single(element => element.Elements().Any(cell => cell.Value == Path.GetFileName(failure.File)));
                    Require(row.Elements().Any(cell => ((string?)cell.Attribute("r"))?.StartsWith("I", StringComparison.Ordinal) == true &&
                        cell.Value == failure.Error), "일괄 분석 실패 사유는 요약표의 비고 열에 기록");
                }
            }

            CheckInputModes(workspace, junction, tabs, traffic, folder, Require);
            LoadExample(0);
            CheckHoursDisplay(junction, tabs, Require);

            // The format-loss prompt lets both conversion entry points be verified without opening a save dialog.
            LoadExample(1);
            tabs.SelectedIndex = 0;
            var surveyEditors = DesktopTheme.Descendants(tabs.TabPages[0]).ToArray();
            var exportDate = surveyEditors.OfType<SurveyDateEditor>().Single(box => box.AccessibleName == "조사일자");
            exportDate.SetDate(new DateOnly(2026, 11, 23));
            surveyEditors.OfType<ComboBox>().Single(box => box.AccessibleName == "분석시간대").Text = "08:30";
            var convert = toolbar.Items.OfType<ToolStripButton>().Single(item => item.Text == Program.ConvertKhcsCommand);
            messages.Clear();
            convert.PerformClick();
            fileMenu.ShowDropDown();
            var menuConvert = fileMenu.DropDownItems.OfType<ToolStripMenuItem>()
                .Single(item => item.Text == Program.ConvertKhcsCommand);
            Require(menuConvert.Enabled, "파일 메뉴의 KHCS 변환 명령 활성");
            menuConvert.PerformClick();
            fileMenu.HideDropDown();
            Require(messages.Count == 2 && messages.All(message => message.Buttons == MessageBoxButtons.OKCancel &&
                message.Text.Contains("조사일시", StringComparison.Ordinal)),
                "툴바와 파일 메뉴 모두 실제 KHCS 변환 명령 실행");

            workspace.Size = new Size(1280, 800);
            LoadExample(1);
            Require(RunWithF5(junction), "예제 2 F5 분석 실행");
            Application.DoEvents();
            var movementDetails = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<RoundedGroupBox>()
                .Single(group => group.Text == "이동류 상세");
            var movementTable = movementDetails.Controls.OfType<DataGridView>().Single();
            var movementVertical = movementTable.Controls.OfType<VScrollBar>().FirstOrDefault();
            var lastMovementColumn = movementTable.Columns[^1];
            log.WriteLine($"1280px 이동류 상세 · ClientSize.Width={movementTable.ClientSize.Width}, DisplayRectangle.Width={movementTable.DisplayRectangle.Width}, " +
                $"보이는 열 폭 합계={movementTable.Columns.GetColumnsWidth(DataGridViewElementStates.Visible)}, 행 머리글 폭={movementTable.RowHeadersWidth} (표시={movementTable.RowHeadersVisible}), " +
                $"세로 스크롤바 표시={movementVertical?.Visible == true}, 폭={movementVertical?.Width ?? 0}, 마지막 열 AutoSizeMode={lastMovementColumn.AutoSizeMode}, 폭={lastMovementColumn.Width}");
            Require(!movementTable.Controls.OfType<HScrollBar>().Any(bar => bar.Visible), "1280px 이동류 상세 가로 스크롤 숨김");
            Require(movementDetails.Controls.OfType<Label>().Any(label =>
                label.AccessibleName == "이동류 상세 주석" && label.Text.Contains("보정교통량", StringComparison.Ordinal)),
                "이동류 상세 주석을 카드 안에 표시");
            var minimum = workspace.MinimumSize;
            workspace.Size = new Size(minimum.Width - 100, minimum.Height - 100);
            Require(workspace.Size == minimum && minimum.Width == 900 && minimum.Height == 680,
                "메인 창을 최소 크기보다 작게 줄일 수 없음");
            foreach (var size in new[] { new Size(1200, 760), minimum })
            {
                workspace.Size = size;
                var width = size.Width;
                tabs.SelectedIndex = 0;
                var inputs = DesktopTheme.Descendants(tabs.TabPages[0]).ToArray();
                var roadGeometry = inputs.OfType<RoundedGroupBox>().Single(group => group.Text == "도로 제원");
                Require(inputs.OfType<Panel>().Where(panel => panel.AutoScroll).ToArray() is [var inputScroll] &&
                    inputScroll.Name == "unsignalizedInputScroll" && inputScroll.Contains(roadGeometry) &&
                    inputScroll.Contains(inputs.OfType<SignalPlanSketch>().Single()) && AutoHideScroll.LayoutHost(traffic) == traffic,
                    $"{width}px 도면과 도로 제원을 하나의 입력 스크롤 영역에 표시");
                CheckPageEnd(tabs.TabPages[0], roadGeometry, $"{width}px 입력 도로 제원", Require);
                var card = inputs.OfType<RoundedGroupBox>().Single(group => group.Text == "특수 입력");
                var modeCards = inputs.OfType<RadioButton>().ToArray();
                var stopCard = modeCards.Single(button => button.Text == "양방향정지");
                var uncontrolledCard = modeCards.Single(button => button.Text == "무통제");
                var sketch = inputs.OfType<SignalPlanSketch>().Single();
                uncontrolledCard.PerformClick();
                Require(uncontrolledCard.Checked && !stopCard.Checked &&
                    card.Dimmed && DesktopTheme.Descendants(card).OfType<ToggleSwitch>().All(toggle =>
                        !toggle.Enabled && (!DesktopTheme.CustomColors || toggle.BackColor == DesktopTheme.DisabledFill)),
                    $"{width}px 창에서 무통제 카드 선택 및 양방향정지 전용 입력 비활성화");
                Require(HasApproachLines(sketch), $"{width}px 창에서 무통제 교차로 네 방향에 정지선 표시");
                stopCard.PerformClick();
                Require(stopCard.Checked && !uncontrolledCard.Checked &&
                    card.RectangleToScreen(card.ClientRectangle).Right < sketch.RectangleToScreen(sketch.ClientRectangle).Left &&
                    card.RectangleToScreen(card.ClientRectangle).Bottom <= sketch.RectangleToScreen(sketch.ClientRectangle).Bottom,
                    $"{width}px 창에서 왼쪽 특수 입력과 오른쪽 도면을 나란히 표시");
                var scroll = DesktopTheme.Descendants(tabs.TabPages[0]).OfType<ScrollableControl>()
                    .First(container => container.AutoScroll && container.Contains(card));
                scroll.ScrollControlIntoView(card);
                Application.DoEvents();
                var toggles = DesktopTheme.Descendants(card).OfType<ToggleSwitch>().ToArray();
                var tips = (ToolTip)typeof(UnsignalizedWindow).GetField("inputTips",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(junction)!;
                Require(toggles.Length == 2 && !card.Dimmed && !DesktopTheme.Descendants(card).OfType<Label>().Any() &&
                    toggles.All(toggle => toggle.AccessibleDescription is { Length: > 0 } text &&
                        tips.GetToolTip(toggle) == text && tips.GetToolTip(toggle.Parent!) == text),
                    $"{width}px 창에서 특수 입력 설명을 스위치·행의 마우스 안내로 제공");
                var dateEditor = inputs.OfType<SurveyDateEditor>().Single(box => box.AccessibleName == "조사일자");
                var dateField = ReferenceField.Of(dateEditor);
                var timeEditor = inputs.OfType<ComboBox>().Single(box => box.AccessibleName == "분석시간대");
                var timeField = ReferenceField.Of(timeEditor);
                Require(dateField.Parent == timeField.Parent && dateField.Top == timeField.Top && dateField.Right < timeField.Left &&
                    dateField.Height <= DesktopTheme.Px(dateField, 70) && timeField.Height <= DesktopTheme.Px(timeField, 70),
                    $"{width}px 창에서 조사일자와 조사시간대를 한 줄에 나란히 표시");
                Require(timeEditor.Focus() && timeEditor.ContainsFocus && timeEditor.DropDownStyle == ComboBoxStyle.DropDown &&
                    (!DesktopTheme.CustomColors || timeEditor.Region is not null),
                    $"{width}px 창에서 조사시간대가 입력 포커스에서도 필드 안에 맞고 직접 입력 가능");
                var dateSpace = dateEditor.Height - dateEditor.TextInput.Height;
                var expectedDateTop = Math.Min(dateSpace, dateSpace / 2 + DesktopTheme.Px(dateEditor, 2));
                var expectedTimeTop = (timeEditor.Parent!.Height - timeEditor.PreferredHeight) / 2 + DesktopTheme.Px(timeEditor.Parent, 2);
                Require(Math.Abs(dateEditor.TextInput.Top - expectedDateTop) <= 1 &&
                    (!DesktopTheme.CustomColors || Math.Abs(timeEditor.Top - expectedTimeTop) <= 1),
                    $"{width}px 창에서 조사일자와 조사시간대 입력값의 세로 정렬 · 날짜 {dateEditor.TextInput.Top}/{expectedDateTop}, 시간 {timeEditor.Top}/{expectedTimeTop}");
                var savedDateText = dateEditor.Text;
                var calendarButton = dateEditor.Controls.OfType<Button>().Single();
                calendarButton.PerformClick();
                var popup = (ToolStripDropDown)typeof(SurveyDateEditor).GetField("popup",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(dateEditor)!;
                Require(popup.Visible && !dateEditor.Controls.OfType<CheckBox>().Any(),
                    $"{width}px 창에서 체크박스 없이 달력 열기");
                var calendar = (MonthCalendar)((ToolStripControlHost)popup.Items[0]).Control;
                var chosen = new DateTime(2026, 11, 23);
                typeof(MonthCalendar).GetMethod("OnDateSelected",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                    .Invoke(calendar, [new DateRangeEventArgs(chosen, chosen)]);
                Require(!popup.Visible && dateEditor.Text == "2026-11-23", $"{width}px 창에서 달력 선택을 날짜 입력에 반영");
                dateEditor.Text = savedDateText;
                Require(toggles[0].Focus() && junction.SelectNextControl(toggles[0], true, true, true, false) &&
                    toggles[1].Focused, $"{width}px 창에서 Tab으로 두 특수 입력 스위치 사이 이동");
                scroll.AutoScrollPosition = Point.Empty;
                CheckPlanEditing(junction, tabs, traffic, folder, Require);
                Save(workspace, folder, $"unsignalized-plan-editing-{width}");
            }

            var approachTabs = DesktopTheme.Descendants(tabs.TabPages[0]).OfType<TabControl>()
                .Single(tab => tab.AccessibleName == "교통량 입력 접근로");
            var laneCard = DesktopTheme.Descendants(tabs.TabPages[0]).OfType<RoundedGroupBox>()
                .Single(card => card.Text == "차로 구성");
            var normalItemSize = approachTabs.ItemSize;
            foreach (var state in new[] { FormWindowState.Normal, FormWindowState.Maximized })
            {
                workspace.WindowState = state;
                foreach (var scale in new[] { 1.0, 1.25, 1.5 })
                {
                    var height = (int)Math.Round(normalItemSize.Height * scale);
                    approachTabs.ItemSize = new Size(normalItemSize.Width, height);
                    approachTabs.PerformLayout();
                    Application.DoEvents();
                    var tabBottom = Enumerable.Range(0, approachTabs.TabCount).Max(i => approachTabs.GetTabRect(i).Bottom);
                    Require(tabBottom <= approachTabs.ClientSize.Height &&
                        approachTabs.PointToScreen(new Point(0, tabBottom)).Y <= laneCard.PointToScreen(Point.Empty).Y,
                        $"{state} 창에서 {scale:P0} 모의 탭 높이의 접근로 탭과 차로 구성 카드가 겹치지 않음");
                }
            }
            approachTabs.ItemSize = normalItemSize;
            workspace.WindowState = FormWindowState.Normal;
            UiSnapshot.CloseExampleTabs(workspace, junction);
            Application.DoEvents();
            Require(DesktopTheme.Descendants(workspace).OfType<Label>().Any(label =>
                label.Visible && label.Text == "비신호교차로 · 새 분석 또는 파일 열기"),
                "마지막 탭을 닫으면 빈 작업 화면에 도구 이름 표시");

            var reportProject = Path.Combine(folder, "분석지-비신호.khca26");
            UnsignalizedFiles.Write(reportProject, UnsignalizedExamples.Load(1));
            context.ShowUnsignalized(reportProject);
            var reportJunction = workspace.ActiveAnalysis!;
            Require(workspace.SnapshotCommand("분석지 내보내기")?.Enabled == true &&
                AnalysisPresentation.Get(reportJunction)?.Basis is null &&
                workspace.AnalyzeForExport(reportJunction)?.Blocks.OfType<SheetResult>().Single().Text.EndsWith("(LOS) B") == true,
                "비신호교차로는 분석 전에도 내보내기가 가능하고 최신 전용 분석지를 생성");

            var roundaboutProject = Path.Combine(folder, "분석지-회전교차로.khca26");
            RoundaboutFiles.Write(roundaboutProject, RoundaboutExamples.Load(1));
            context.ShowRoundabout(roundaboutProject);
            var roundabout = workspace.ActiveAnalysis!;
            Require(workspace.SnapshotCommand("분석지 내보내기")?.Enabled == true &&
                AnalysisPresentation.Get(roundabout)?.Basis is null &&
                workspace.AnalyzeForExport(roundabout)?.Blocks.OfType<SheetResult>().Single().Text.EndsWith("서비스수준 (LOS) F", StringComparison.Ordinal) == true,
                "회전교차로 내보내기에서 분석을 자동 실행하고 전용 분석지를 생성");
            var factor = DesktopTheme.Descendants(roundabout).OfType<TextBox>().Single(box => box.AccessibleName == "PHF");
            var previousMetrics = AnalysisPresentation.Get(roundabout)!.Metrics;
            factor.Text = "1";
            Require(workspace.AnalyzeForExport(roundabout) is not null &&
                !previousMetrics.SequenceEqual(AnalysisPresentation.Get(roundabout)!.Metrics),
                "이미 분석한 회전교차로에서도 수정한 PHF로 다시 분석하고 내보내기");
            factor.Text = "입력 오류";
            messages.Clear();
            workspace.SnapshotCommand("분석 실행")!.PerformClick();
            UiSnapshot.WaitForAnalysisCommand(workspace.SnapshotCommand("분석 실행")!);
            Require(messages is [{ Text: var runError }] && runError.Contains("PHF", StringComparison.Ordinal) &&
                !runError.Contains(AppMessage.AnalysisSheetFailure, StringComparison.Ordinal),
                "일반 분석 실행 오류는 기존 입력 오류 안내 유지");
            messages.Clear();
            Require(workspace.AnalyzeForExport(roundabout) is null && messages is [{ Text: var exportError }] &&
                exportError.StartsWith(AppMessage.AnalysisSheetFailure, StringComparison.Ordinal) &&
                exportError.Contains("PHF", StringComparison.Ordinal),
                "분석 실패 시 이전 결과 내보내기를 차단하고 오류 원인을 한 창에서 안내");

            var signalProject = Path.Combine(folder, "분석지-신호.khca26");
            SignalFiles.Write(signalProject, SignalExamples.ManualIntersection());
            context.ShowSignal(signalProject);
            var signal = (SignalWindow)workspace.ActiveAnalysis!;
            Require(workspace.SnapshotCommand("분석지 내보내기")?.Enabled == true && signal.BuildAnalysisSheet() is null, "모두 내보내기 전 신호 미분석");
            var exportFailures = new List<string>();
            messages.Clear();
            var batch = workspace.PrepareAllSheets([roundabout, signal], exportFailures);
            Require(exportFailures.Count == 1 && messages.Count == 0 && batch.Count == 1 && batch[0].Sheet.Title == "신호교차로 용량·서비스수준 분석",
                "신호교차로 내보내기에서 분석을 자동 실행하고 전용 분석지를 생성");
            var signalPeriod = DesktopTheme.Descendants(signal).OfType<ReferenceField>()
                .Single(field => field.FullLabel == "분석기간 (시간)").EditorControl;
            signalPeriod.Text = "입력 오류";
            messages.Clear();
            Require(signal.AnalyzeForExport() is null && messages is [{ Text: var signalError }] &&
                signalError.StartsWith(AppMessage.AnalysisSheetFailure, StringComparison.Ordinal),
                "신호교차로에서도 자동 분석 실패 시 분석지 오류창 하나만 표시");
            IntersectionEntryCheck.Run(folder, Require);
            return 0;
        }
        catch (Exception error)
        {
            log.WriteLine(error);
            return 1;
        }
        finally
        {
            AppMessage.Automatic = originalAnswer;
        }

        void VerifyCalculation(DataGridView grid, int column, string formula, int row = 0)
        {
            var found = false;
            grid.BeginInvoke(() =>
            {
                var dialog = Application.OpenForms.OfType<CalculationDialog>().SingleOrDefault();
                if (dialog is null) return;
                try
                {
                    var steps = DesktopTheme.Descendants(dialog).OfType<DataGridView>().Single();
                    found = steps.Rows.Cast<DataGridViewRow>().Any(item =>
                        Convert.ToString(item.Cells[1].Value)?.Contains(formula, StringComparison.Ordinal) == true);
                }
                finally { dialog.Close(); }
            });
            typeof(DataGridView).GetMethod("OnCellClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .Invoke(grid, [new DataGridViewCellEventArgs(column, row)]);
            Require(found, $"계산값 클릭 시 {formula} 및 대입 과정을 표시");
        }

        void Require(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
            log.WriteLine($"[{elapsed.ElapsedMilliseconds}ms] 통과: {description}");
        }
    }

    private static void CheckPageEnd(TabPage page, Control last, string name, Action<bool, string> require)
    {
        var scroll = DesktopTheme.Descendants(page).OfType<ScrollableControl>()
            .First(container => container.AutoScroll && container.Contains(last));
        scroll.AutoScrollPosition = new Point(0, int.MaxValue);
        Application.DoEvents();
        var view = scroll.RectangleToScreen(scroll.ClientRectangle);
        var item = last.RectangleToScreen(last.ClientRectangle);
        require(view.Bottom >= item.Bottom, $"{name} 마지막 줄까지 스크롤 · 화면 {view.Bottom}, 내용 {item.Bottom}");
        scroll.AutoScrollPosition = Point.Empty;
    }

    private static void CheckInputModes(WorkspaceWindow workspace, UnsignalizedWindow junction, TabControl tabs,
        DataGridView traffic, string folder, Action<bool, string> require)
    {
        var editors = DesktopTheme.Descendants(junction).ToArray();
        var name = editors.OfType<TextBox>().Single(box => box.AccessibleName == "교차로명");
        var stopCard = editors.OfType<RadioButton>().Single(button => button.AccessibleName == "양방향정지");
        var uncontrolledCard = editors.OfType<RadioButton>().Single(button => button.AccessibleName == "무통제");
        require(!editors.OfType<ComboBox>().Any(box => box.AccessibleName is "접근로 수" or "주·부도로 편도 차로"),
            "접근로 수와 차로 형태는 도면에서만 설정");
        var sketch = editors.OfType<SignalPlanSketch>().Single();
        require(!editors.Any(editor => editor.AccessibleName is "주도로" or "자동 판정 주도로"),
            "별도 주도로 입력란을 제거하고 도면에 표시");
        var hours = editors.OfType<TextBox>().Single(box => box.AccessibleName == "분석시간 (시간)");
        var majorRight = editors.OfType<ToggleSwitch>().Single(toggle => toggle.Text == "주도로 우회전 전용차로");
        var minorRight = editors.OfType<ToggleSwitch>().Single(toggle => toggle.Text == "부도로 우회전 광폭·양보 조건");
        var surveyDate = editors.OfType<SurveyDateEditor>().Single(box => box.AccessibleName == "조사일자");
        var surveyTime = editors.OfType<ComboBox>().Single(box => box.AccessibleName == "분석시간대");
        foreach (var (control, glyph) in new (Control, string)[] { (surveyDate, "calendar"), (surveyTime, "clock") })
        {
            var caption = ReferenceField.Of(control).Controls.OfType<Label>().Single();
            require(Glyphs.ForQuantity(caption.Text) == glyph && (!DesktopTheme.CustomColors || caption.Padding.Left > 0),
                $"{caption.Text} 제목에 공용 픽토그램 표시");
        }
        string[] roadFieldNames = ["주도로 차로폭 (m)", "주도로 길어깨 폭 (m)", "주도로 속도 (km/h)",
            "부도로 차로폭 (m)", "부도로 길어깨 폭 (m)", "부도로 속도 (km/h)"];
        var roadFields = roadFieldNames.Select(field => editors.OfType<TextBox>().Single(box => box.AccessibleName == field)).ToArray();
        require(tabs.TabPages.Cast<TabPage>().Select(tab => tab.Text).SequenceEqual(["입력", "분석 결과"]) &&
            roadFields.All(tabs.TabPages[0].Contains), "입력 탭에 주·부도로 제원 여섯 항목을 모두 표시");
        string[] labels = ["SB", "WB", "NB", "EB"];
        var directory = Path.Combine(Path.GetTempPath(), $"khca-unsignalized-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "입력 확인.khca26");
            foreach (var mode in Enum.GetValues<ControlType>())
            foreach (var absent in new Approach?[] { null, Approach.North, Approach.East, Approach.South, Approach.West })
            {
                var stop = mode == ControlType.TwoWayStop;
                var label = $"{(stop ? "양방향정지" : "무통제")} · {(absent is { } arm ? labels[(int)arm] + " 없음" : "4지")}";
                var model = UnsignalizedInput.Empty() with
                {
                    Name = label, Control = mode, Missing = absent, Major = MajorAxis.NorthSouth,
                    Hours = 0, HoursBlank = true, TwoLaneMajor = true, MajorRightTurnLane = stop,
                    Approaches = Enum.GetValues<Approach>().Select(approach => new ApproachInput(
                        LanePlan.LeftExclusive, new Traffic((int)approach % 2 == 1 ? 40 : 2),
                        new Traffic(60), new Traffic(20)) { RightmostThrough = new Traffic(100) }).ToArray(),
                    KhcsGeometry = new UnsignalizedKhcsGeometry(MajorWidth: ""),
                };
                UnsignalizedFiles.Write(path, model);
                junction.Open(path);
                Application.DoEvents();
                var visibleRows = traffic.Rows.Cast<DataGridViewRow>().Where(row => row.Visible).ToArray();
                require(visibleRows.Length == (absent is null ? 4 : 3) && visibleRows.All(row =>
                        labels[row.Index] == Convert.ToString(row.Cells[0].Value) &&
                        Enum.GetValues<Turn>().All(turn => new[] { 2 + 2 * (int)turn, 3 + 2 * (int)turn }.All(column =>
                            row.Cells[column].ReadOnly == (UnsignalizedInput.Exit((Approach)row.Index, turn) == absent)))),
                    $"{label} 접근로 방향과 빠진 갈래의 이동류 비활성화");
                var directionTabs = editors.OfType<TabControl>().Single(tab => tab.AccessibleName == "교통량 입력 접근로");
                require(directionTabs.TabPages.Cast<TabPage>().Select(tab => tab.Text).SequenceEqual(visibleRows.Select(row => labels[row.Index])),
                    $"{label} 실제 접근로만 방향 탭에 표시");
                require((sketch.CanToggleMajorAxis?.Invoke() == true) == stop &&
                    sketch.DisplayedMajorAxis?.Invoke() == (stop ? model.Major : null) && hours.Enabled == stop &&
                    traffic.Columns[1].Visible == stop,
                    $"{label} 운영 유형별 입력 표시");
                name.Focus();
                junction.SelectNextControl(name, forward: true, tabStopOnly: true, nested: true, wrap: false);
                require(surveyDate.TextInput.Focused, $"{label} 교차로명에서 조사일자로 Tab 이동");
                junction.SelectNextControl(surveyDate.TextInput, forward: true, tabStopOnly: true, nested: true, wrap: false);
                require(surveyTime.ContainsFocus, $"{label} 조사일자에서 조사시간대로 Tab 이동");
                junction.SelectNextControl(surveyTime, forward: true, tabStopOnly: true, nested: true, wrap: false);
                var selectedMode = stop ? stopCard : uncontrolledCard;
                require(selectedMode.Focused && selectedMode.Checked,
                    $"{label} 조사시간대에서 선택된 운영 유형 카드로 Tab 이동");
                require(surveyDate.Text.Length == 0 && surveyTime.Text.Length == 0, $"{label} 저장된 조사일시가 없으면 두 입력을 비움");

                if (!stop)
                {
                    require(sketch.DisplayedMajorAxis?.Invoke() is null, $"{label} 분석 전에는 주도로 화살표 표시 대기");
                    RunWithF5(junction);
                    tabs.SelectedIndex = 0;
                    var major = UnsignalizedAnalysis.Calculate(model).Major;
                    require(sketch.DisplayedMajorAxis?.Invoke() == major && sketch.CanToggleMajorAxis?.Invoke() == false,
                        $"{label} 자동 판정한 주도로를 도면에 표시하고 수동 전환 비활성");
                }

                if (stop) require(Math.Abs(majorRight.PointToScreen(Point.Empty).X + majorRight.Width -
                    minorRight.PointToScreen(Point.Empty).X - minorRight.Width) <= 1, "특수 입력 토글 오른쪽 정렬");
                require(majorRight.Enabled == stop && minorRight.Enabled == stop &&
                    majorRight.Checked == model.MajorRightTurnLane && !minorRight.Checked,
                    $"{label} 특수 입력의 운영 유형별 활성 상태와 저장값");
                if (stop)
                {
                    majorRight.Checked = false;
                    minorRight.Checked = true;
                }
                surveyDate.Text = "2026-11-23";
                if (stop && absent is null)
                {
                    RunWithF5(junction);
                    require(junction.BuildAnalysisSheet().Blocks.OfType<SheetFields>().First().Items.Contains(("조사일시", "2026-11-23")),
                        "조사시간대를 비워도 분석하고 분석지에 날짜만 표시");
                    require(junction.HandleShortcut(Keys.Control | Keys.S), "조사일자만 저장");
                    junction.Open(path);
                    require(surveyDate.Text == "2026-11-23" && surveyTime.Text.Length == 0 &&
                        UnsignalizedFiles.Read(path).SurveyDate == new DateOnly(2026, 11, 23), "조사일자만 저장한 프로젝트 재열기");
                }
                surveyTime.Text = "08:30";
                RunWithF5(junction);
                require(junction.BuildAnalysisSheet().Blocks.OfType<SheetFields>().First().Items.Contains(("조사일시", "2026-11-23 08:30")),
                    $"{label} 조사일시를 분석지에 반영");
                tabs.SelectedIndex = 0;
                string[] roadValues = ["3.75", "0.80", "55", "3.10", "0.25", "35"];
                var expectedGeometry = new UnsignalizedKhcsGeometry("3.75", "0.80", "55", "3.10", "0.25", "35");
                for (var field = 0; field < roadFields.Length; field++) roadFields[field].Text = roadValues[field];
                require(junction.HandleShortcut(Keys.Control | Keys.S), $"{label} Ctrl+S 저장");
                var saved = UnsignalizedFiles.Read(path);
                require(saved.Major == model.Major && saved.Control == mode && saved.Missing == absent &&
                    saved.Approaches.SequenceEqual(model.Approaches) && saved.HoursBlank &&
                    !saved.MajorRightTurnLane && saved.MinorExemptRightTurn == stop &&
                    saved.KhcsGeometry == expectedGeometry && saved.SurveyedAt == new DateTime(2026, 11, 23, 8, 30, 0),
                    $"{label} 저장 시 방향·자동 판정과 수동값·공란·도로 제원 유지");
                junction.Open(path);
                require(name.Text == label && roadFields.Select(field => field.Text).SequenceEqual(roadValues) &&
                        hours.Text.Length == 0 && surveyDate.Text == "2026-11-23" &&
                        surveyTime.Text == "08:30~09:30" &&
                        !majorRight.Checked && minorRight.Checked == stop,
                    $"{label} 프로젝트 재열기");
                Save(workspace, folder, $"unsignalized-input-{mode}-{absent?.ToString() ?? "four"}");
            }
        }
        finally
        {
            RecentFiles.Remove(Path.Combine(directory, "입력 확인.khca26"));
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void CheckHoursDisplay(UnsignalizedWindow junction, TabControl tabs,
        Action<bool, string> require)
    {
        tabs.SelectedIndex = 0;
        var inputs = DesktopTheme.Descendants(tabs.TabPages[0]).OfType<TextBox>().ToArray();
        var hours = inputs.Single(box => box.AccessibleName == "분석시간 (시간)");
        var name = inputs.Single(box => box.AccessibleName == "교차로명");
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        require(hours.Text == 1d.ToString("0.00", culture), "양방향정지 기본 분석시간을 소수 둘째 자리로 표시");

        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var read = typeof(UnsignalizedWindow).GetMethod("ReadInput", flags)!;
        UnsignalizedInput Model() => (UnsignalizedInput)read.Invoke(junction, null)!;
        const double precise = 0.123456789;
        hours.Focus();
        hours.Text = precise.ToString("R", culture);
        name.Focus();
        require(hours.Text == precise.ToString("0.00", culture) && Model().Hours == precise,
            "두 자리 표시에서 정밀 분석시간 입력값 보존");
        hours.Focus();
        require(hours.Text == precise.ToString("R", culture), "분석시간 편집 시 정밀 원래 값 표시");
        hours.Text = 0.25.ToString("R", culture);
        name.Focus();
        require(hours.Text == 0.25.ToString("0.00", culture) && Model().Hours == 0.25 &&
            RunWithF5(junction) &&
            junction.BuildAnalysisSheet().Blocks.OfType<SheetFields>().Any(fields => fields.Items.Contains(("분석 시간 주기 T", "0.25 시"))),
            "15분 분석시간을 입력하고 분석지에 0.25 시로 표시");
    }

    private static bool RunWithF5(UnsignalizedWindow junction)
    {
        var handled = junction.HandleShortcut(Keys.F5);
        UiSnapshot.WaitForAnalysisCommand(junction.AnalysisCommand);
        return handled;
    }

    private static void CheckPlanEditing(UnsignalizedWindow junction, TabControl tabs,
        DataGridView traffic, string folder, Action<bool, string> require)
    {
        tabs.SelectedIndex = 0;
        Application.DoEvents();
        var sketch = DesktopTheme.Descendants(junction).OfType<SignalPlanSketch>().Single();
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var hitTest = typeof(SignalPlanSketch).GetMethod("HitTest", flags)!;
        var addTarget = typeof(SignalPlanSketch).GetMethod("AddTarget", flags)!;
        var minusTarget = typeof(SignalPlanSketch).GetMethod("MinusTarget", flags)!;
        var hitMajorAxis = typeof(SignalPlanSketch).GetMethod("HitMajorAxis", flags)!;
        var read = typeof(UnsignalizedWindow).GetMethod("ReadInput", flags)!;
        UnsignalizedInput Model() => (UnsignalizedInput)read.Invoke(junction, null)!;
        var mouseUp = typeof(SignalPlanSketch).GetMethod("OnMouseUp", flags)!;

        Point FindPoint(Func<Point, bool> test)
        {
            for (var y = 0; y < sketch.Height; y += 3)
                for (var x = 0; x < sketch.Width; x += 3)
                    if (test(new Point(x, y))) return new Point(x, y);
            throw new InvalidOperationException("도면에서 편집 위치를 찾지 못했습니다.");
        }
        void Click(Point point) => mouseUp.Invoke(sketch, [new MouseEventArgs(MouseButtons.Left, 1, point.X, point.Y, 0)]);

        var eastLane = FindPoint(point => hitTest.Invoke(sketch, [point]) is ValueTuple<SignalDirection, int?> hit &&
            hit.Item1 == SignalDirection.Westbound && hit.Item2.HasValue);
        var directionTabs = DesktopTheme.Descendants(junction).OfType<TabControl>()
            .Single(tab => tab.AccessibleName == "교통량 입력 접근로");
        var volumes = DesktopTheme.Descendants(junction).OfType<DataGridView>()
            .Single(grid => grid.AccessibleName == "접근로별 첨두 교통량 입력표");
        var approachSelected = typeof(SignalPlanSketch).GetField("ApproachSelected", flags)!;
        ((Action<SignalDirection>)approachSelected.GetValue(sketch)!).Invoke(SignalDirection.Westbound);
        require(directionTabs.SelectedTab?.Text == "WB" &&
            Convert.ToString(volumes[0, 0].Value) == Convert.ToString(traffic.Rows[1].Cells[2].Value),
            "도면 접근로에서 해당 방향 탭과 교통량으로 이동");
        var directions = new[] { SignalDirection.Northbound, SignalDirection.Eastbound, SignalDirection.Southbound };
        SignalTurn[] turns = [SignalTurn.Left, SignalTurn.Through, SignalTurn.Right];
        for (var column = 0; column < turns.Length; column++)
        {
            volumes.CurrentCell = volumes[column, 0];
            volumes.Focus();
            require(sketch.SelectedTrafficMovement?.Invoke() == new SignalPlanSketch.TrafficMovement(
                SignalDirection.Westbound, turns[column], directions[column]),
                $"WB {turns[column]} 교통량 입력 유도선");
        }
        directionTabs.Focus();
        require(sketch.SelectedTrafficMovement?.Invoke() is null, "교통량 입력에서 벗어나면 유도선 숨김");
        var previous = volumes[0, 0].Value;
        volumes[0, 0].Value = 73;
        require(Model().Approaches[1].Left.Light == 73, "접근로 탭 교통량 편집을 분석에 적용");
        volumes[0, 0].Value = previous;

        var strip = DesktopTheme.Descendants(junction).OfType<LaneRoadStrip>().Single();
        var laneCard = DesktopTheme.Descendants(junction).OfType<RoundedGroupBox>().Single(card => card.Text == "차로 구성");
        require(volumes.Parent!.Parent == laneCard.Parent && laneCard.Right < volumes.Parent.Left,
            "차로 구성 카드 오른쪽에 교통량 입력 표 배치");
        var layoutCell = traffic.Rows[1].Cells[1];
        var previousLayout = layoutCell.Value;
        layoutCell.Value = "좌·직·우 전용";
        const SignalTurn left = SignalTurn.Left, through = SignalTurn.Through, right = SignalTurn.Right;
        var pickerShown = false;
        var compactRows = false;
        var fittedWidth = false;
        junction.BeginInvoke(() =>
        {
            var dialog = Application.OpenForms.OfType<LaneMarkingDialog>().SingleOrDefault();
            if (dialog is null) return;
            pickerShown = true;
            try
            {
                var cards = DesktopTheme.Descendants(dialog).Where(control => control.AccessibleRole == AccessibleRole.PushButton &&
                    control.AccessibleName is { Length: > 2 } label && char.IsAsciiDigit(label[0]) && label[1] == '.').ToArray();
                var rows = cards.GroupBy(card => card.Top).OrderBy(row => row.Key).ToArray();
                compactRows = rows.Select(row => row.Count()).SequenceEqual([4, 4]);
                var rightEdge = cards.Max(card => dialog.PointToClient(card.PointToScreen(new Point(card.Width, 0))).X);
                var remaining = dialog.ClientSize.Width - rightEdge;
                fittedWidth = remaining > 0 && remaining <= DesktopTheme.Px(dialog, 30);
                Save(dialog, folder, $"unsignalized-lane-markings-2x4-{junction.Width}");
                dialog.Pick(left | through);
            }
            finally { if (dialog.Visible) dialog.Close(); }
        });
        typeof(LaneRoadStrip).GetMethod("OnKeyDown", flags)!.Invoke(strip, [new KeyEventArgs(Keys.Enter)]);
        require(compactRows && fittedWidth, "비신호교차로 노면표시를 한 줄에 4개씩 배치하고 창 너비를 카드에 맞춤");
        require(pickerShown && Model().Approaches[1].CustomLaneMarkings is { Length: 4 } first &&
            first.SequenceEqual([left | through, through, through, right]),
            "Enter로 노면표시를 열어 1차로만 좌·직으로 변경하고 4차로 유지");
        var picker = typeof(UnsignalizedWindow).GetMethod("CreateApproachMarkingDialog", flags)!;
        LaneMarkingDialog Picker(int lane) => (LaneMarkingDialog)picker.Invoke(junction, [Approach.East, lane])!;
        for (var lane = 0; lane < 4; lane++)
        {
            using var dialog = Picker(lane);
            var choices = DesktopTheme.Descendants(dialog).Where(control => control.AccessibleRole == AccessibleRole.PushButton &&
                control.AccessibleName is { Length: > 2 } label && char.IsAsciiDigit(label[0]) && label[1] == '.')
                .Select(control => control.AccessibleName);
            require(choices.SequenceEqual(["1. 좌", "2. 직", "3. 우", "4. 좌·직", "5. 좌·직·우", "6. 직·우", "7. 좌·우", "0. 초기화"]),
                $"4지 {lane + 1}차로에서 초기화를 포함한 노면표시 카드 8개 제공");
        }
        using (var second = Picker(1)) second.Pick(left);
        require(Model().Approaches[1].CustomLaneMarkings!.SequenceEqual([left | through, left, through, right]),
            "안쪽 차로가 좌·직이어도 2차로에 좌회전 노면표시 적용");
        using (var third = Picker(2)) third.Pick(left | through);
        using (var outer = Picker(3)) outer.Pick(through | right);
        using (var second = Picker(1))
            typeof(LaneMarkingDialog).GetMethod("OnKeyDown", flags)!.Invoke(second, [new KeyEventArgs(Keys.D0)]);
        var marked = Model();
        require(marked.Approaches[1].CustomLaneMarkings!.SequenceEqual([left | through, SignalTurn.None, left | through, through | right]),
            "숫자 0으로 선택한 차로의 표시만 지우고 차로 수와 나머지 노면표시 유지");
        var markingsProject = Path.Combine(Path.GetTempPath(), $"khca-markings-{Guid.NewGuid():N}.khca26");
        try
        {
            UnsignalizedFiles.Write(markingsProject, marked);
            require(UnsignalizedFiles.Read(markingsProject).Approaches[1].CustomLaneMarkings!.SequenceEqual(
                marked.Approaches[1].CustomLaneMarkings!), "미지정 차로를 포함한 노면표시 저장·재열기");
        }
        finally { File.Delete(markingsProject); }
        using (var outer = Picker(3)) outer.Pick(right);
        using (var third = Picker(2)) third.Pick(through);
        using (var second = Picker(1)) second.Pick(through);
        using (var inner = Picker(0)) inner.Pick(left);
        require(Model().Approaches[1].CustomLaneMarkings is null && Model().Approaches[1].Lanes == LanePlan.AllExclusive,
            "기존 4차로 조합으로 되돌리면 편람 기본 차로 구성 복원");
        layoutCell.Value = previousLayout;
        sketch.Refresh();

        var legs = (Array)typeof(SignalPlanSketch).GetField("legs", flags)!.GetValue(sketch)!;
        foreach (var direction in new[] { SignalDirection.Southbound, SignalDirection.Northbound })
        {
            var leg = legs.Cast<object>().Single(item => Equals(item.GetType().GetProperty("Direction")!.GetValue(item), direction));
            RectangleF Bounds(string method) =>
                (RectangleF)typeof(SignalPlanSketch).GetMethod(method, flags)!.Invoke(sketch, [leg])!;
            var badge = Bounds("BadgeBounds");
            var minusButton = Bounds("MinusBounds");
            var plusButton = Bounds("PlusBounds");
            require(minusButton.Right < plusButton.Left && (direction == SignalDirection.Southbound
                    ? minusButton.Bottom <= badge.Top && plusButton.Bottom <= badge.Top
                    : minusButton.Top >= badge.Bottom && plusButton.Top >= badge.Bottom && plusButton.Bottom <= sketch.ClientSize.Height),
                $"{direction} 접근로에서 신호교차로처럼 이름표 바깥에 차로 −/+ 표시");
        }

        var original = Model();
        var center = FindPoint(point => hitMajorAxis.Invoke(sketch, [point]) is true);
        Click(center);
        require(Model().Major == MajorAxis.NorthSouth && sketch.DisplayedMajorAxis?.Invoke() == MajorAxis.NorthSouth &&
            HasApproachLines(sketch), "남북축 주도로로 전환해도 네 방향의 정지선 유지");
        Click(center);
        sketch.Refresh();
        require(Model().Major == MajorAxis.EastWest && sketch.DisplayedMajorAxis?.Invoke() == MajorAxis.EastWest &&
            HasApproachLines(sketch), "동서축 주도로로 전환해도 네 방향의 정지선 유지");
        require(sketch.TabStop && sketch.Focus(), "키보드로 도면 편집에 포커스");
        using var menu = sketch.BuildLaneMenu(eastLane)!;
        var layout = menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "차로 구성");
        layout.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text?.StartsWith("우회전 전용", StringComparison.Ordinal) == true).PerformClick();
        require(Model().Approaches[1].Lanes == LanePlan.RightExclusive &&
            Equals(traffic.Rows[1].Cells[1].Value, "우회전 전용"), "도면 메뉴의 차로 구성이 교통량 표와 저장 입력에 반영");

        var main = menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "주도로 편도 기본 차로");
        main.DropDownItems[0].PerformClick();
        require(!Model().TwoLaneMajor, "도면 메뉴로 1×1 전환");
        var majorRight = DesktopTheme.Descendants(junction).OfType<ToggleSwitch>().Single(toggle => toggle.Text == "주도로 우회전 전용차로");
        var countLabel = DesktopTheme.Descendants(laneCard).OfType<Label>().Single(label => label.AccessibleName == "현재 차로 수");
        var editedLayout = layoutCell.Value;
        var rightTurnLane = majorRight.Checked;
        layoutCell.Value = "좌·직·우 공용";
        majorRight.Checked = true;
        require(countLabel.Text == "2", "주도로 우회전 전용차로를 켜면 차로 수 2로 갱신");
        majorRight.Checked = false;
        require(countLabel.Text == "1", "주도로 우회전 전용차로를 끄면 원래 차로 수 1로 복원");
        layoutCell.Value = editedLayout;
        majorRight.Checked = rightTurnLane;
        sketch.Refresh();
        // Recompute button geometry after each lane change. Searching the entire canvas
        // on every click repeatedly measures all direction labels on the UI thread.
        Point WestboundButton(bool increase, bool restoreApproach = false)
        {
            RectangleF bounds;
            if (restoreApproach)
            {
                var missing = (IEnumerable<(SignalDirection Direction, RectangleF Bounds)>)
                    typeof(SignalPlanSketch).GetMethod("MissingApproaches", flags)!.Invoke(sketch, null)!;
                bounds = missing.Single(item => item.Direction == SignalDirection.Westbound).Bounds;
            }
            else
            {
                var current = (Array)typeof(SignalPlanSketch).GetField("legs", flags)!.GetValue(sketch)!;
                var leg = current.Cast<object>().Single(item =>
                    Equals(item.GetType().GetProperty("Direction")!.GetValue(item), SignalDirection.Westbound));
                var method = increase ? "PlusBounds" : "MinusBounds";
                bounds = (RectangleF)typeof(SignalPlanSketch).GetMethod(method, flags)!.Invoke(sketch, [leg])!;
            }
            var point = Point.Round(new PointF(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2));
            var target = increase ? addTarget : minusTarget;
            require(sketch.ClientRectangle.Contains(point) &&
                target.Invoke(sketch, [point]) is SignalDirection.Westbound, $"WB 버튼 중앙 클릭 판정 · {target.Name} {point}");
            return point;
        }

        var plus = WestboundButton(true);
        Click(plus);
        require(Model().Approaches[1].Lanes == LanePlan.AllExclusive, "도면 + 버튼으로 접근로 차로 추가");
        var cardPlus = DesktopTheme.Descendants(laneCard).OfType<RoundedButton>()
            .Single(button => button.AccessibleName == "차로 수 늘리기");
        require(cardPlus.Enabled, "편람 2×1 형태가 가능한 주도로에서는 차로 구성 카드의 + 활성");
        cardPlus.PerformClick();
        require(Model().TwoLaneMajor && DesktopTheme.Descendants(laneCard).OfType<Label>()
            .Single(label => label.AccessibleName == "현재 차로 수").Text == "4", "주도로 차로 구성 카드에서 4차로 표시");
        for (var count = 4; count < UnsignalizedInput.MaxApproachLanes; count++)
        {
            sketch.Refresh();
            Click(WestboundButton(true));
        }
        require(countLabel.Text == "10" && !cardPlus.Enabled && Model().Approaches[1].AdditionalLanes == 6,
            "도면에서 접근로별 최대 10차로까지 그리고 차로 구성 카드와 동기화");
        var design = Model();
        var projectDirectory = Directory.CreateTempSubdirectory("khca-lanes-");
        try
        {
            var project = Path.Combine(projectDirectory.FullName, "10차로.khca26");
            UnsignalizedFiles.Write(project, design);
            require(UnsignalizedFiles.Read(project).Approaches[1].AdditionalLanes == 6, "10차로 도면의 KHCA 프로젝트 저장·재열기");
            Reject(() => UnsignalizedAnalysis.Calculate(design), "추가 차로를 편람 분석 범위로 계산하지 않음");
            Reject(() => UnsignalizedFiles.WriteOfficial(Path.ChangeExtension(project, ".khcs"), design), "추가 차로를 누락하는 KHCS 변환 차단");
        }
        finally { projectDirectory.Delete(recursive: true); }
        for (var count = UnsignalizedInput.MaxApproachLanes; count > 4; count--)
        {
            sketch.Refresh();
            Click(WestboundButton(false));
        }
        require(countLabel.Text == "4" && Model().Approaches[1].AdditionalLanes == 0, "도면에서 추가 차로를 제거하면 편람 차로 구성으로 복원");

        void Reject(Action test, string description)
        {
            try { test(); }
            catch (InvalidDataException error)
            {
                require(error.Message.Contains("추가 차로", StringComparison.Ordinal), description);
                return;
            }
            require(false, description);
        }

        main.DropDownItems[0].PerformClick();
        sketch.Refresh();
        Click(WestboundButton(true));
        require(Model().TwoLaneMajor && Model().Approaches[1].Lanes == LanePlan.AllExclusive,
            "주도로 3차로에서 + 버튼으로 2×1 전환과 4차로 구성");
        sketch.Refresh();
        var minus = WestboundButton(false);
        Click(minus);
        require(Model().Approaches[1].Lanes is LanePlan.LeftExclusive or LanePlan.RightExclusive, "도면 − 버튼으로 접근로 차로 삭제");
        main.DropDownItems[1].PerformClick();
        require(Model().TwoLaneMajor && volumes.ColumnCount == 3, "2×1 전환 후에도 좌회전·직진·우회전만 입력");

        var remove = menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "WB 접근로 삭제");
        remove.PerformClick();
        require(Model().Missing == Approach.East && !traffic.Rows[1].Visible, "도면 메뉴로 WB 접근로를 삭제해 3지 전환");
        sketch.Refresh();
        var restore = WestboundButton(true, restoreApproach: true);
        Click(restore);
        var restored = Model();
        require(restored.Missing is null && traffic.Rows[1].Visible && restored.Approaches[1].Left == original.Approaches[1].Left &&
            restored.Approaches[1].Through == original.Approaches[1].Through && restored.Approaches[1].Right == original.Approaches[1].Right,
            "도면 버튼으로 4지 복원 및 기존 교통량 보존");
    }

    private static bool HasApproachLines(SignalPlanSketch sketch)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        using var bitmap = new Bitmap(sketch.Width, sketch.Height);
        sketch.DrawToBitmap(bitmap, sketch.ClientRectangle);
        var legs = (Array)typeof(SignalPlanSketch).GetField("legs", flags)!.GetValue(sketch)!;
        return legs.Length == 4 && legs.Cast<object>().All(leg =>
        {
            var arm = (RoadArm)leg.GetType().GetProperty("Arm")!.GetValue(leg)!;
            var outer = arm.Map(-arm.InboundWidth * .65f, arm.Junction + Math.Max(2, arm.LaneWidth * .3f));
            var point = Point.Round(outer);
            for (var y = point.Y - 1; y <= point.Y + 1; y++)
                for (var x = point.X - 1; x <= point.X + 1; x++)
                {
                    var pixel = bitmap.GetPixel(x, y);
                    if (pixel is { R: > 175, G: > 175, B: > 175 }) return true;
                }
            return false;
        });
    }

    private static void Save(Form workspace, string folder, string name)
    {
        workspace.Refresh();
        using var bitmap = new Bitmap(workspace.Width, workspace.Height);
        workspace.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
        bitmap.Save(Path.Combine(folder, name + ".png"));
    }
}
