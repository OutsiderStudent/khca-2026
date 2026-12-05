using System.Globalization;
using System.Xml.Linq;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class RoundaboutScreenCheck
{
    internal static int Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, "log.txt")) { AutoFlush = true };
        var previous = AppMessage.Automatic;
        AppMessage.Automatic = (text, buttons) =>
        {
            log.WriteLine(text);
            return buttons == MessageBoxButtons.YesNoCancel ? DialogResult.No : DialogResult.OK;
        };
        try
        {
            CheckBatch(folder, Require);
            using var context = new AnalysisWindows();
            for (var number = 1; number <= 2; number++)
            {
                var input = RoundaboutExamples.Load(number);
                var project = Path.Combine(folder, $"example-{number}.khcm26");
                RoundaboutFiles.Write(project, input);
                context.ShowRoundabout(project);
                var workspace = (WorkspaceWindow)context.MainForm!;
                var junction = (RoundaboutWindow)workspace.ActiveAnalysis!;
                var tabs = DesktopTheme.Descendants(junction).OfType<TabControl>().First();
                log.WriteLine($"Windows DPI {workspace.DeviceDpi}");
                Require(((IAnalysisDocument)junction).DocumentName == input.Name, $"예제 {number} 문서 이름");
                Require(tabs.TabPages.Cast<TabPage>().Select(page => page.Text).SequenceEqual(["입력", "분석 결과"]),
                    "회전교차로 상단 입력·분석 결과 2탭");
                foreach (var width in new[] { 1024, 1200 })
                {
                    workspace.WindowState = FormWindowState.Normal;
                    workspace.Size = new Size(width, 740);
                    Application.DoEvents();
                    foreach (var caption in new[] { "새 분석", "파일 열기", "저장", "다른 이름으로 저장", "편람 예제",
                        "분석 실행", Program.ConvertKhcsCommand, "분석지 내보내기", "일괄 분석" })
                        Require(workspace.SnapshotCommand(caption) is { Enabled: true }, $"{width}px {caption} 명령");
                    var toolbar = workspace.SnapshotToolbar()!;
                    var reportCommand = workspace.SnapshotCommand("분석지 내보내기")!;
                    var batchCommand = workspace.SnapshotCommand("일괄 분석")!;
                    Require(reportCommand.Placement == ToolStripItemPlacement.Main && batchCommand.Placement == ToolStripItemPlacement.Main &&
                        toolbar.Items.IndexOf(reportCommand) < toolbar.Items.IndexOf(batchCommand),
                        $"{width}px 분석지 내보내기와 일괄 분석 표시 및 순서");
                    tabs.SelectedIndex = 0;
                    var sketch = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<RoundaboutPlan>().Single();
                    var surveyDate = DesktopTheme.Descendants(junction).OfType<SurveyDateEditor>().Single();
                    var surveyTime = DesktopTheme.Descendants(junction).OfType<ComboBox>().Single(box => box.AccessibleName == "조사시간대");
                    var scroll = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<Panel>()
                        .Single(panel => panel.Name == "roundaboutInputScroll");
                    var grids = DesktopTheme.Descendants(scroll).OfType<DataGridView>().ToArray();
                    var last = AutoHideScroll.LayoutHost(grids.Single(grid => grid.AccessibleName == "차로별 허용 이동"));
                    Require(grids.Select(grid => grid.AccessibleName).ToHashSet()
                        .SetEquals(["도로 조건", "기종점 교통량", "차로별 허용 이동"]), "입력 탭에 기존 세 편집 표 제공");
                    var selector = DesktopTheme.Descendants(scroll).OfType<ComboBox>()
                        .Single(box => box.AccessibleName == "선택 접근로");
                    var flows = grids.Single(grid => grid.AccessibleName == "기종점 교통량");
                    var roads = grids.Single(grid => grid.AccessibleName == "도로 조건");
                    var key = typeof(RoundaboutPlan).GetMethod("OnKeyDown",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                    selector.SelectedIndex = 0;
                    key.Invoke(sketch, [new KeyEventArgs(Keys.Right)]);
                    Require(selector.SelectedIndex == 1 && roads.CurrentRow?.Index == 1,
                        $"{width}px 도면 방향키·도로 조건·접근로 선택 연동");
                    selector.SelectedIndex = 2;
                    var ordinary = flows.Rows.Cast<DataGridViewRow>().Single(row => Equals(row.Tag, (1, false)));
                    var bypass = flows.Rows.Cast<DataGridViewRow>().Single(row => Equals(row.Tag, (1, true)));
                    Require(!ReferenceEquals(ordinary, bypass), $"{width}px 일반·우회 교통량 분리");
                    var oldPassenger = ordinary.Cells[1].Value;
                    ordinary.Cells[1].Value = 47;
                    flows.CurrentCell = ordinary.Cells[1];
                    Require(sketch.TrafficMovement?.Invoke() is { Origin: 2, Destination: 1, Bypass: false, Volume: >= 47 },
                        $"{width}px 선택 이동과 교통량이 도면에 전달");
                    ordinary.Cells[1].Value = oldPassenger;
                    selector.SelectedIndex = 0;
                    surveyDate.SetDate(new DateOnly(2026, 12, 5));
                    surveyTime.Text = "09:15";
                    var originalBounds = junction.Bounds;
                    // The runner can clamp top-level windows to its desktop. Test the effective
                    // document viewport in the embedded form, including any clamped space.
                    var nominalWidth = originalBounds.Width + width - workspace.Width;
                    var nominalHeight = originalBounds.Height + 740 - workspace.Height;
                    try
                    {
                        foreach (var scale in new[] { 1d, 1.25, 1.5 })
                        {
                            var viewport = new Size((int)Math.Round(nominalWidth / scale), (int)Math.Round(nominalHeight / scale));
                            junction.Size = viewport;
                            Application.DoEvents();
                            var planArea = sketch.RectangleToScreen(sketch.ClientRectangle);
                            var fields = DesktopTheme.Descendants(scroll).Single(control => control.AccessibleName == "회전교차로 기본 정보");
                            var fieldArea = fields.RectangleToScreen(fields.ClientRectangle);
                            var stacked = sketch.Parent!.Width < DesktopTheme.Px(junction, 850);
                            Require(junction.Size == viewport &&
                                (stacked ? planArea.Bottom <= fieldArea.Top : planArea.Right <= fieldArea.Left) &&
                                !scroll.HorizontalScroll.Visible,
                                $"{width}px {scale:P0} 도면·입력 배치 및 가로 스크롤 없음 · 세로 배치 {stacked}, " +
                                $"도면 {planArea}, 입력 {fieldArea}, 가로 {scroll.HorizontalScroll.Visible}");
                            if (width == 1200 && scale == 1d)
                            {
                                Require(!stacked, "1200px 워크스페이스에 해당하는 문서 폭에서 좌우 배치");
                                // Capture the document while its tested size is applied. The outer
                                // runner window may be clamped even though this viewport is wider.
                                using var wide = new Bitmap(junction.Width, junction.Height);
                                junction.DrawToBitmap(wide, new Rectangle(Point.Empty, wide.Size));
                                wide.Save(Path.Combine(folder, $"roundabout-input-{number}-wide-document.png"));
                            }
                            scroll.AutoScrollPosition = new Point(0, int.MaxValue);
                            Application.DoEvents();
                            var view = scroll.RectangleToScreen(scroll.ClientRectangle);
                            var lastGrid = last.RectangleToScreen(last.ClientRectangle);
                            Require(view.Bottom >= lastGrid.Bottom,
                                $"{width}px {scale:P0} 입력 마지막 표까지 스크롤 · 화면 {view.Bottom}, 내용 {lastGrid.Bottom}, " +
                                $"위치 {scroll.AutoScrollPosition.Y}, 범위 {scroll.DisplayRectangle.Height}");
                            scroll.AutoScrollPosition = Point.Empty;
                        }
                    }
                    finally { junction.Bounds = originalBounds; }
                    Application.DoEvents();
                    using (var inputBitmap = new Bitmap(workspace.Width, workspace.Height))
                    {
                        workspace.DrawToBitmap(inputBitmap, new Rectangle(Point.Empty, inputBitmap.Size));
                        inputBitmap.Save(Path.Combine(folder, $"roundabout-input-{number}-{width}.png"));
                    }
                    if (width == 1024)
                    {
                        var bounds = workspace.Bounds;
                        try
                        {
                            PrepareDesktopCapture(workspace, log);
                            scroll.AutoScrollPosition = Point.Empty;
                            SaveDesktop(workspace, folder, $"example-{number}-input", log);
                            scroll.ScrollControlIntoView(AutoHideScroll.LayoutHost(flows));
                            SaveDesktop(workspace, folder, $"example-{number}-traffic", log);
                            scroll.AutoScrollPosition = Point.Empty;
                        }
                        finally { workspace.Bounds = bounds; }
                    }
                    workspace.SnapshotCommand("저장")!.PerformClick();
                    var saved = RoundaboutFiles.Read(project);
                    Require(saved.SurveyDate == new DateOnly(2026, 12, 5) && saved.SurveyTime == new TimeOnly(9, 15),
                        $"예제 {number} 조사일시 자체 파일 왕복");
                    Require(saved.Approaches.Zip(input.Approaches).All(pair => pair.First.Movements.SequenceEqual(pair.Second.Movements)),
                        $"예제 {number} 일반·우회, 빈 이동류와 명시적 0의 자체 파일 왕복");
                    var file = workspace.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "파일");
                    file.ShowDropDown();
                    Require(file.DropDownItems.OfType<ToolStripMenuItem>()
                        .Any(item => item.Text == Program.ConvertKhcsCommand), $"{width}px 파일 메뉴 KHCS 변환");
                    file.HideDropDown();
                    workspace.SnapshotCommand("분석 실행")!.PerformClick();
                    Require(tabs.SelectedTab?.Text == "분석 결과" &&
                        AnalysisPresentation.Get(junction)?.Grade == (number == 1 ? "F" : "C"),
                        $"{width}px 예제 {number} 분석 결과");
                    var mode = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<ComboBox>()
                        .Single(box => box.AccessibleName == "도면 결과 표시");
                    var resultSketch = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<RoundaboutPlan>().Single();
                    mode.SelectedIndex = 1;
                    Require(resultSketch.Visible && resultSketch.BadgeValue?.Invoke(0) == RoundaboutAnalysis.Calculate(input).Approaches[0].Los,
                        $"{width}px 접근로별 서비스수준 도면 표시");
                    if (width == 1024)
                    {
                        var bounds = workspace.Bounds;
                        try
                        {
                            PrepareDesktopCapture(workspace, log);
                            SaveDesktop(workspace, folder, $"example-{number}-result", log);
                        }
                        finally { workspace.Bounds = bounds; }
                    }
                    mode.SelectedIndex = 0;
                    Require(!resultSketch.Visible, $"{width}px 결과 도면 접기");
                }
                var baseline = RoundaboutAnalysis.Calculate(input);
                var explanation = RoundaboutWindow.Explain(input, baseline, 0, baseline.Approaches[0].Lanes[0], "용량");
                Require(explanation.Steps.Any(step => step.Basis.StartsWith("식 11-2", StringComparison.Ordinal)) &&
                    explanation.Steps.Any(step => step.Quantity == "용량에 적용한 상충량"),
                    $"예제 {number} 초기 상충량과 최종 적용값의 계산 과정");
                if (number == 1)
                    Require(Math.Abs(baseline.Approaches[0].InitialConflict - 676.842105263) < 1e-6 &&
                        Math.Abs(baseline.Approaches[0].CapacityConflict!.Value - 602.3589) < 0.001,
                        "예제 1 제한 전 상충량 및 실제 적용값");
                var overall = RoundaboutWindow.Explain(input, baseline, null, null, "상충교통류율 반복");
                Require(overall.Steps.Any(step => step.Quantity == "상충교통류율 반복" &&
                    step.Substitution.Contains(RoundaboutAnalysisSheet.IterationPassNotice(baseline), StringComparison.Ordinal)),
                    $"예제 {number} 편람 충족과 잔차 종료 계산 과정 안내");
                var report = workspace.AnalyzeForExport(junction);
                Require(report?.Blocks.OfType<SheetResult>().Any() == true, $"예제 {number} 분석지 자동 계산");
                Require(report!.Blocks.OfType<SheetNote>().Any(note => note.Text == RoundaboutAnalysisSheet.IterationPassNotice(baseline)),
                    $"예제 {number} 편람 충족과 잔차 종료 분석지 안내");
                var xlsx = Path.Combine(folder, $"roundabout-example-{number}.xlsx");
                var pdf = Path.Combine(folder, $"roundabout-example-{number}.pdf");
                AnalysisSheetExport.Write(report!, xlsx);
                AnalysisSheetExport.Write(report!, pdf);
                using var workbook = System.IO.Compression.ZipFile.OpenRead(xlsx);
                using var worksheet = workbook.GetEntry("xl/worksheets/sheet1.xml")!.Open();
                var xml = XDocument.Load(worksheet);
                var ns = xml.Root!.Name.Namespace;
                var cells = xml.Descendants(ns + "c").ToDictionary(cell => (string)cell.Attribute("r")!);
                string? Value(string address) => cells[address].Element(ns + "v")?.Value;
                var example1 = number == 1;
                var delayCell = example1 ? "C95" : "C102";
                var delay = double.Parse(Value(delayCell)!, CultureInfo.InvariantCulture);
                Require((string?)xml.Root.Element(ns + "dimension")?.Attribute("ref") == (example1 ? "A1:F122" : "A1:F134") &&
                    xml.Descendants(ns + "mergeCell").Count() == 76 &&
                    Math.Abs(delay - baseline.Delay) < 1e-8 &&
                    Value("C17") == "0" && Value("C23") is null,
                    $"예제 {number} Excel 범위·병합, 최종 지체 숫자, 실제 0과 미산정 빈칸");
                var print = xml.Root.Element(ns + "pageSetup");
                Require((string?)print?.Attribute("orientation") == "landscape" &&
                    (string?)print.Attribute("paperSize") == "9" &&
                    (string?)print.Attribute("fitToWidth") == "1" &&
                    xml.Root.Element(ns + "rowBreaks") is null &&
                    xml.Root.Element(ns + "headerFooter") is null,
                    $"예제 {number} Excel 가로 한 쪽 맞춤 인쇄 설정");
                using var styles = workbook.GetEntry("xl/styles.xml")!.Open();
                var styleRoot = XDocument.Load(styles).Root!;
                var normalFontIndex = (int)styleRoot.Element(ns + "cellStyleXfs")!.Element(ns + "xf")!.Attribute("fontId")!;
                var normalFont = styleRoot.Element(ns + "fonts")!.Elements(ns + "font").ElementAt(normalFontIndex);
                Require((string?)normalFont.Element(ns + "name")?.Attribute("val") == "Calibri" &&
                    (string?)normalFont.Element(ns + "sz")?.Attribute("val") == "11",
                    $"예제 {number} Excel 열 너비의 기본 글꼴");
                if (example1)
                    Require(Value("E62") is not null && Value("F62") is null,
                        "예제 1 우회 교통류율의 실제 접근로 열");
                Require(PdfSheetWriter.PageCount(report!) == (example1 ? 5 : 6) && new FileInfo(pdf).Length > 0,
                    $"예제 {number} PDF 쪽수");
                using var bitmap = new Bitmap(workspace.Width, workspace.Height);
                workspace.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(folder, $"roundabout-{number}.png"));
            }
            CheckSheetWarnings(Require);
            CheckExchangeNotice(context, folder, Require);
            return 0;
        }
        catch (Exception error)
        {
            log.WriteLine(error);
            return 1;
        }
        finally { AppMessage.Automatic = previous; }

        void Require(bool passed, string label)
        {
            if (!passed) throw new InvalidOperationException(label);
            log.WriteLine($"통과: {label}");
        }
    }

    private static void PrepareDesktopCapture(Form form, TextWriter log)
    {
        var display = Screen.FromControl(form);
        var work = display.WorkingArea;
        form.Bounds = new Rectangle(work.X, work.Y, Math.Min(1280, work.Width), Math.Min(850, work.Height));
        log.WriteLine($"Windows desktop {display.Bounds.Size}, work area {work.Size}, DPI {form.DeviceDpi}");
    }

    private static void SaveDesktop(Form form, string folder, string name, TextWriter log)
    {
        form.Activate();
        form.Refresh();
        for (var i = 0; i < 6; i++)
        {
            Application.DoEvents();
            Thread.Sleep(30);
        }
        var bounds = form.Bounds;
        if (!Screen.FromControl(form).WorkingArea.Contains(bounds))
            throw new InvalidOperationException($"Window {bounds} exceeds the visible desktop.");
        var destination = Path.Combine(folder, "windows-desktop");
        Directory.CreateDirectory(destination);
        using var bitmap = new Bitmap(bounds.Width, bounds.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        bitmap.Save(Path.Combine(destination, name + ".png"), System.Drawing.Imaging.ImageFormat.Png);
        log.WriteLine($"Desktop pixels: {name}, {bounds.Width} × {bounds.Height}");
    }

    private static void CheckSheetWarnings(Action<bool, string> require)
    {
        var empty = RoundaboutExamples.Blank();
        var namedRoads = empty.Approaches.ToArray();
        namedRoads[0] = namedRoads[0] with { Name = "AP1" };
        namedRoads[1] = namedRoads[1] with { Name = "AP2", FromName = "시청", ToName = "역" };
        empty = empty with { Approaches = namedRoads };
        var zero = RoundaboutAnalysisSheet.Build(empty, RoundaboutAnalysis.Calculate(empty), DateTime.Now);
        var grid = zero.Worksheet!;
        var firstTable = grid.Placed;
        require(grid.RowCount == 117 &&
            firstTable.Count(cell => cell.ColumnSpan > 1 || cell.RowSpan > 1) == 70 &&
            firstTable.Single(cell => cell.Row == 8 && cell.Column == 2).Cell.Text == "AP1" &&
            firstTable.Single(cell => cell.Row == 8 && cell.Column == 3).Cell.Text == "시청 → 역" &&
            !firstTable.Any(cell => cell.Cell.Text.StartsWith("　└ 우회로", StringComparison.Ordinal)) &&
            zero.Blocks.OfType<SheetNote>().Any(note => note.Text.StartsWith("⚠ 분석에 적용된 교통량", StringComparison.Ordinal)),
            "우회로 없는 분석지 행·병합과 접근지명, 교통량 0 안내");

        var example = RoundaboutExamples.Load(1);
        var roads = example.Approaches.ToArray();
        roads[2] = roads[2] with
        {
            Movements = roads[2].Movements.Where(move => move.Destination != 1 || move.Bypass)
                .Append(new RoundaboutMovement(1, 42, 0)).ToArray(),
        };
        example = example with { Approaches = roads };
        var split = RoundaboutAnalysisSheet.Build(example, RoundaboutAnalysis.Calculate(example), DateTime.Now);
        var placed = split.Worksheet!.Placed;
        var warning = placed.Single(cell => cell.Cell.Text.StartsWith("⚠ 접근로", StringComparison.Ordinal));
        var result = placed.Single(cell => cell.Cell.Text == "결과");
        require(warning.Row + 2 == result.Row &&
            warning.Cell.Text.Contains("회전부 42대/시", StringComparison.Ordinal) &&
            split.Blocks.OfType<SheetNote>().Any(note => note.Text == warning.Cell.Text),
            "우회로·회전부 동일 진출의 경고 위치와 PDF 공통 표시");
    }

    private static void CheckExchangeNotice(AnalysisWindows context, string folder, Action<bool, string> require)
    {
        var input = RoundaboutExamples.Load(2);
        var approaches = input.Approaches.ToArray();
        var lanes = (approaches[0].Lanes ?? RoundaboutFiles.DefaultLanes(0, approaches.Length, approaches[0])).ToArray();
        lanes[0] = lanes[0] with { Width = 3.25 };
        lanes[1] = lanes[1] with { Width = 3.55 };
        approaches[0] = approaches[0] with
        {
            Lanes = lanes, Operation = RoundaboutApproachOperation.EntryOnly, ConflictLanes = 1,
            FromName = "시청", ToName = "역", ApproachWidth = 3.725, HasSplitterIsland = false,
        };
        input = input with { Approaches = approaches, CirculatingLanes = 1, PeakHourFactor = .87, HeavyEquivalent = 2.1, Period = .5 };
        var file = Path.Combine(folder, "exchange-notices.khcm26");
        RoundaboutFiles.Write(file, input);
        context.ShowRoundabout(file);
        var workspace = (WorkspaceWindow)context.MainForm!;
        var junction = (RoundaboutWindow)workspace.ActiveAnalysis!;
        var controls = DesktopTheme.Descendants(junction).ToArray();
        var details = controls.OfType<ToggleSwitch>().Single(toggle => toggle.Text == "상세 입력");
        var roadDetails = controls.OfType<ToggleSwitch>().Single(toggle => toggle.Text == "접근로 상세 입력");
        var phfEditor = controls.OfType<TextBox>().Single(editor => editor.AccessibleName == "PHF");
        var roads = controls.OfType<DataGridView>().Single(grid => grid.AccessibleName == "도로 조건");
        require(!details.Checked && !phfEditor.Visible && !roads.Columns[2].Visible &&
            controls.OfType<Label>().Any(label => label.AccessibleName == "상세 입력 적용값" &&
                label.Text.Contains("PHF 0.87", StringComparison.Ordinal)),
            "상세 입력을 접어도 현재 적용값 요약 표시");
        details.Focus();
        var toggle = typeof(CheckBox).GetMethod("OnClick",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        toggle.Invoke(details, [EventArgs.Empty]);
        roadDetails.Checked = true;
        require(details.Checked && phfEditor.Visible && phfEditor.Text == "0.87" &&
            roads.Columns[2].Visible && Equals(roads.Rows[0].Cells[6].Value, "시청"),
            "상세 입력 펼치기와 기존 값 표시");
        details.Checked = roadDetails.Checked = false;
        workspace.SnapshotCommand("저장")!.PerformClick();
        var saved = RoundaboutFiles.Read(file);
        var exchange = Path.Combine(folder, "exchange-notices.khcs");
        RoundaboutFiles.WriteOfficial(exchange, saved);
        foreach (var reopened in new[] { saved, RoundaboutFiles.Read(exchange) })
            require(reopened.CirculatingLanes == 1 && reopened.PeakHourFactor == .87 &&
                reopened.HeavyEquivalent == 2.1 && reopened.Period == .5 &&
                reopened.Approaches[0] is { ConflictLanes: 1, FromName: "시청", ToName: "역", ApproachWidth: 3.725, HasSplitterIsland: false },
                "접힌 상세 입력의 자체·KHCS 파일 왕복 값 보존");
        foreach (var width in new[] { 1024, 1200 })
        {
            workspace.Size = new Size(width, 740);
            Application.DoEvents();
            var previous = AppMessage.Automatic;
            string? notice = null;
            AppMessage.Automatic = (text, _) =>
            {
                notice = text;
                return DialogResult.Cancel;
            };
            try { workspace.SnapshotCommand(Program.ConvertKhcsCommand)!.PerformClick(); }
            finally { AppMessage.Automatic = previous; }
            require(notice?.Contains("AP1 1차로  3.25 → 3.30 m", StringComparison.Ordinal) == true &&
                notice.Contains("AP1 2차로  3.55 → 3.60 m", StringComparison.Ordinal),
                $"{width}px KHCS 변환 확인 대화상자의 차로폭 변경 목록과 취소");
        }

        var shortcut = typeof(RoundaboutWindow).GetMethod("ProcessCmdKey",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        require(shortcut.Invoke(junction, [default(Message), Keys.F5]) is true, "F5로 회전교차로 분석 실행");
        var noticeLabel = DesktopTheme.Descendants(junction).OfType<Label>()
            .SingleOrDefault(label => label.Text == RoundaboutAnalysisSheet.KhcsOperationNotice);
        var sheet = ((IAnalysisSheetSource)junction).BuildAnalysisSheet();
        require(noticeLabel is { Visible: true } &&
            sheet.Blocks.OfType<SheetNote>().Any(note => note.Text == RoundaboutAnalysisSheet.KhcsOperationNotice),
            "진입·진출 전용의 KHCS 적용 범위 안내와 분석지 주석");
    }

    private static void CheckBatch(string folder, Action<bool, string> require)
    {
        var mixed = Path.Combine(folder, "roundabout-batch-input");
        Directory.CreateDirectory(mixed);
        RoundaboutFiles.Write(Path.Combine(mixed, "예제.khcm26"), RoundaboutExamples.Load(1));
        RoundaboutFiles.WriteOfficial(Path.Combine(mixed, "예제.khcs"), RoundaboutExamples.Load(2));
        File.WriteAllText(Path.Combine(mixed, "입력오류.khcs"), "2026KHCS-ROUNDABOUT|v1");
        UnsignalizedFiles.Write(Path.Combine(mixed, "다른도구.khcm26"), UnsignalizedExamples.Load(1));
        var invalid = RoundaboutExamples.Load(1) with { PeakHourFactor = 0 };
        RoundaboutFiles.Write(Path.Combine(mixed, "PHF오류.khcm26"), invalid);
        var (items, output) = RoundaboutBatch.Run(mixed, RoundaboutBatch.Files(mixed));
        var failures = items.Where(item => item.Error is not null).ToArray();
        require(items.Count == 4 && failures.Length == 2 &&
            items.Where(item => item.Result is not null).Select(item => item.Result!.Los).Order().SequenceEqual(["C", "F"]) &&
            Directory.GetFiles(output, "*.xlsx").Length == 3 && Directory.GetFiles(output, "*.pdf").Length == 2 &&
            File.Exists(Path.Combine(output, "예제.khcm26 분석지.xlsx")) &&
            File.Exists(Path.Combine(output, "예제.khcs 분석지.xlsx")),
            "혼합 폴더 두 형식 일괄 분석, 파일명 충돌 방지 및 입력 오류 분리");
        using var workbook = System.IO.Compression.ZipFile.OpenRead(Path.Combine(output, "일괄분석_요약.xlsx"));
        using var sheet = workbook.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var xml = XDocument.Load(sheet);
        var ns = xml.Root!.Name.Namespace;
        var rows = xml.Descendants(ns + "row").ToArray();
        foreach (var failure in failures)
        {
            var row = rows.Single(element => element.Elements().Any(cell => cell.Value == Path.GetFileName(failure.File)));
            require(row.Elements().Any(cell => ((string?)cell.Attribute("r"))?.StartsWith("G", StringComparison.Ordinal) == true &&
                cell.Value == failure.Error), "일괄 분석 요약표에 해당 파일의 실패 사유 기록");
        }
    }

}
