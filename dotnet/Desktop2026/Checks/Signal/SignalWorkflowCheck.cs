using System.Diagnostics;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class SignalWorkflowCheck
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string SampleTitle = "가나다라마바사아자차";
    private const int FrameRate = 30;
    private const int FrameCount = 90;

    private static async Task MeasureResultGridSizing(AnalysisWindows windows, WorkspaceWindow workspace, string output,
        Action<bool, string> require)
    {
        var path = Path.Combine(output, "합성 4지 표 계측.khca26");
        SignalFiles.Write(path, SignalExamples.ManualIntersection());
        var lines = new List<string> { "pair,immediate_ms,deferred_ms" };
        var (_, baseline) = await Measure(defer: false);
        var (_, candidate) = await Measure(defer: true);
        require(baseline.SequenceEqual(candidate), "표 높이와 머리글·값·열 폭이 같습니다");
        for (var pair = 1; pair <= 12; pair++)
        {
            var deferredFirst = pair % 2 == 0;
            var (first, firstState) = await Measure(deferredFirst);
            var (second, secondState) = await Measure(!deferredFirst);
            require(firstState.SequenceEqual(secondState) && baseline.SequenceEqual(firstState), "한 쌍의 결과 값과 표 배치가 같습니다");
            var (immediate, deferred) = deferredFirst ? (second, first) : (first, second);
            lines.Add(FormattableString.Invariant($"{pair},{immediate:0.000},{deferred:0.000}"));
        }
        File.WriteAllLines(Path.Combine(output, "signal-grid-sizing-measurement.csv"), lines);

        async Task<(double Time, string[] State)> Measure(bool defer)
        {
            windows.ShowSignal(path);
            var analysis = (SignalWindow)workspace.ActiveAnalysis!;
            await Task.Yield();
            workspace.Update();
            AnalysisResultTable.DeferSizingForMeasurement = defer;
            try
            {
                var timer = Stopwatch.StartNew();
                analysis.RunImmediately();
                workspace.Update();
                var elapsed = timer.Elapsed.TotalMilliseconds;
                var result = Field<TabPage>(analysis, "resultPage");
                require(AnalysisPresentation.Get(analysis) is { Basis: not null } &&
                    Field<TabControl>(analysis, "tabs").SelectedTab == result, "동일 입력의 첫 분석 결과를 표시합니다");
                var state = DesktopTheme.Descendants(result).OfType<PresentationGrid>().Select(grid =>
                    $"{grid.ColumnHeadersHeight}|{grid.Height}|" +
                    string.Join(';', grid.Columns.Cast<DataGridViewColumn>().Select(column => $"{column.Width}:{column.HeaderText}")) + "|" +
                    string.Join(';', grid.Rows.Cast<DataGridViewRow>().Select(row =>
                        $"{row.Height}:" + string.Join('␟', row.Cells.Cast<DataGridViewCell>().Select(cell => cell.Value))))).ToArray();
                return (elapsed, state);
            }
            finally
            {
                AnalysisResultTable.DeferSizingForMeasurement = false;
                analysis.Close();
            }
        }
    }

    internal static void Run(string output)
    {
        Directory.CreateDirectory(output);
        using var log = new StreamWriter(Path.Combine(output, "log.txt")) { AutoFlush = true };
        using var windows = new AnalysisWindows();
        AppMessage.Automatic = (_, buttons) => buttons == MessageBoxButtons.YesNoCancel ? DialogResult.No : DialogResult.OK;
        windows.Start(null);
        var workspace = (WorkspaceWindow)windows.MainForm!;
        workspace.Shown += async (_, _) =>
        {
            try
            {
                await Task.Yield();
                var bounds = new Rectangle(Screen.FromControl(workspace).WorkingArea.Location, new Size(1280, 800));
                workspace.WindowState = FormWindowState.Normal;
                workspace.Bounds = bounds;
                Require(workspace.Bounds == bounds && workspace.DeviceDpi == 96, "1280×800 · Windows 96 DPI");
                await CheckYellow(windows, workspace, output);
                await CaptureInvalidPhaseTimes(windows, workspace, output);
                await CheckPedestrians(windows, workspace, output);
                await CheckSidebar(windows, workspace, output);
                await MeasureResultGridSizing(windows, workspace, output, Require);
                await CheckMissingMovements(windows, workspace, output, Require);
                await CheckPedestrianEstimate(windows, workspace, output, Require);
                File.WriteAllText(Path.Combine(output, "complete.txt"), "통과");
                Environment.Exit(0);
            }
            catch (Exception error)
            {
                log.WriteLine(error);
                Environment.Exit(1);
            }
        };
        Application.Run(windows);

        void Require(bool passed, string test)
        {
            log.WriteLine($"{(passed ? "통과" : "실패")} · {test}");
            if (!passed) throw new InvalidOperationException(test);
        }

        async Task CheckYellow(AnalysisWindows owner, WorkspaceWindow frame, string folder)
        {
            var gallery = Subfolder(folder, "default-yellow");
            owner.ShowSignal();
            var signal = (SignalWindow)frame.ActiveAnalysis!;
            var stagePage = Field<TabPage>(signal, "phasePage");
            Field<TabControl>(signal, "tabs").SelectedTab = stagePage;
            var cards = Field<PhaseCardStrip>(signal, "phaseCards");
            var phases = Field<DataGridView>(signal, "phases");
            await Task.Delay(300);
            Require(phases.Rows.Cast<DataGridViewRow>().All(row => Values(row, 1, 4).SequenceEqual(["0", "3", "0", "0"])) &&
                DesktopTheme.Descendants(cards).OfType<TextBox>()
                    .Where(box => box.AccessibleName?.EndsWith("황색 (초)", StringComparison.Ordinal) == true)
                    .All(box => box.Text == "3" && box.AccessibleDescription != "(기본값)"),
                "4지 새 분석의 황색에는 숫자 3만 표시");
            Capture(frame.Bounds, Path.Combine(gallery, "01-new.png"));
            AddCard(cards);
            Require(Convert.ToString(phases.Rows[^1].Cells[2].Value) == "3", "4지 현시 추가 시 황색 3초");
            await Task.Delay(150);
            Capture(frame.Bounds, Path.Combine(gallery, "02-add-four.png"));

            var ordered = new[] { SignalDirection.Eastbound, SignalDirection.Southbound, SignalDirection.Westbound, SignalDirection.Northbound };
            var template = SignalExamples.FourLegBlank();
            var four = template with
            {
                Approaches = template.Approaches.Select(approach => approach with
                    { Lanes = [new(SignalTurn.Left), new(SignalTurn.Through)], RightTiming = null }).ToArray(),
                Stages = ordered.Select((direction, index) => new SignalStage
                    { Green = 30, Yellow = index, Permissions = [new(direction, SignalTurn.Through | SignalTurn.Left)] }).ToArray(),
            };
            Call(signal, "LoadInput", four, null);
            Call(signal, "AddDiagonalLeg", 4);
            var five = Field<DataGridView>(signal, "fivePhases");
            Require(five.Rows.Count == 5 && five.Rows.Cast<DataGridViewRow>().Count(row => Convert.ToString(row.Cells[3].Value) == "3") == 2 &&
                Enumerable.Range(0, 3).All(value => five.Rows.Cast<DataGridViewRow>().Any(row => Convert.ToString(row.Cells[3].Value) == value.ToString())),
                "4→5지 새 현시 3초 및 기존 0·1·2·3초 보존");
            Call(signal, "RemoveFiveLegApproach", SignalFiveLegGeometry.DirectionAt(4));
            phases = Field<DataGridView>(signal, "phases");
            Require(phases.Rows.Cast<DataGridViewRow>().Select(row => Convert.ToString(row.Cells[2].Value)).SequenceEqual(["0", "1", "2", "3"]),
                "5→4지 기존 황색 복원");
            var native = Path.Combine(folder, "synthetic-yellow-zero.khca26");
            var official = Path.Combine(folder, "synthetic-yellow-zero.khcs");
            var yellowBox = DesktopTheme.Descendants(Field<PhaseCardStrip>(signal, "phaseCards")).OfType<TextBox>()
                .Single(box => box.AccessibleName == "2현시 황색 (초)");
            yellowBox.Text = "0";
            var edited = (SignalInput)Call(signal, "ReadInput")!;
            SignalFiles.Write(native, edited);
            SignalFiles.WriteOfficial(official, edited);
            signal.Open(native);
            Require(Convert.ToString(Field<DataGridView>(signal, "phases").Rows[1].Cells[2].Value) == "0", "직접 입력한 0초 자체 파일 재열기");
            signal.Open(official);
            Require(Convert.ToString(Field<DataGridView>(signal, "phases").Rows[0].Cells[2].Value) == "0", "기존 0초 KHCS 파일 재열기");
            foreach (var legs in new[] { 5, 6 })
            {
                Call(signal, "LoadInput", SignalFiveLegGeometry.NewSingleApproachPlan(legs), null);
                Field<TabControl>(signal, "tabs").SelectedTab = stagePage;
                var multi = Field<PhaseCardStrip>(signal, "fiveCards");
                var grid = Field<DataGridView>(signal, "fivePhases");
                grid[3, 0].Value = "0";
                grid.CurrentCell = grid[2, grid.Rows.Count - 1];
                AddCard(multi);
                Require(grid.Rows.Count == legs + 1 && Convert.ToString(grid.Rows[^1].Cells[3].Value) == "3" &&
                    Convert.ToString(grid.Rows[0].Cells[3].Value) == "0", $"{legs}지 현시 추가 3초 및 기존 0초 보존");
                await Task.Delay(150);
                Require(DesktopTheme.Descendants(multi).OfType<TextBox>()
                    .Where(box => box.AccessibleName?.EndsWith("황색 (초)", StringComparison.Ordinal) == true)
                    .All(box => double.TryParse(box.Text, out _) && box.AccessibleDescription != "(기본값)"),
                    $"{legs}지 현시 카드와 표의 황색에는 숫자만 표시");
                Capture(frame.Bounds, Path.Combine(gallery, $"0{legs - 2}-add-{legs}.png"));
            }
            signal.Close();
        }

        async Task CaptureInvalidPhaseTimes(AnalysisWindows owner, WorkspaceWindow frame, string folder)
        {
            var gallery = Subfolder(folder, "phase-time-validation");
            owner.ShowSignal();
            var signal = (SignalWindow)frame.ActiveAnalysis!;
            var originalBounds = frame.Bounds;
            try
            {
                var tabs = Field<TabControl>(signal, "tabs");
                var phasePage = Field<TabPage>(signal, "phasePage");
                var plans = new (int Legs, SignalInput Input)[]
                {
                    (3, PedestrianEstimateExample()),
                    (4, SignalExamples.FourLegBlank()),
                    (5, SignalFiveLegGeometry.NewSingleApproachPlan(5)),
                    (6, SignalFiveLegGeometry.NewSingleApproachPlan(6)),
                };
                foreach (var (legs, input) in plans)
                {
                    Call(signal, "LoadInput", input with { Name = $"{legs}지 현시 시간 합성 예제" }, null);
                    tabs.SelectedTab = phasePage;
                    await Task.Yield();
                    var cards = Field<PhaseCardStrip>(signal, legs <= 4 ? "phaseCards" : "fiveCards");
                    var yellow = DesktopTheme.Descendants(cards).OfType<TextBox>()
                        .Single(box => box.AccessibleName == "1현시 황색 (초)");
                    var saved = yellow.Text;
                    yellow.Text = "21";
                    const string warning = "1현시 황색 (초)은 0 이상 20 이하여야 합니다.";
                    foreach (var size in new[] { new Size(1280, 800), new Size(1024, 720) })
                    {
                        frame.Bounds = new Rectangle(originalBounds.Location, size);
                        // Allow the 320 ms topology transition and a following paint before taking a still.
                        await Task.Delay(400);
                        frame.Refresh();
                        signal.Refresh();
                        Require(frame.Size == size && frame.DeviceDpi == 96 && yellow.AccessibleDescription == warning &&
                            DesktopTheme.Descendants(phasePage).OfType<Label>().Any(label => label.Visible && label.Text == warning),
                            $"{legs}지 작업 창 {size.Width}×{size.Height}의 황색 범위 안내");
                        Capture(frame.Bounds, Path.Combine(gallery, $"{legs}-leg-invalid-yellow-{size.Width}x{size.Height}.png"));
                    }
                    yellow.Text = saved;
                }
            }
            finally
            {
                frame.Bounds = originalBounds;
                signal.Close();
            }
        }

        async Task CheckPedestrians(AnalysisWindows owner, WorkspaceWindow frame, string folder)
        {
            var gallery = Subfolder(folder, "pedestrian-phase");
            var directions = new[] { SignalDirection.Eastbound, SignalDirection.Southbound, SignalDirection.Westbound, SignalDirection.Northbound };
            SignalInput Make(bool corrected) => SignalExamples.FourLegBlank() with
            {
                Name = corrected ? "보행녹색 합성 B" : "보행녹색 합성 A",
                Approaches = directions.Select(direction => new SignalApproach
                {
                    Direction = direction, Left = new(45), Through = new(180), Right = new(45),
                    ProhibitRightOnRed = direction != SignalDirection.Northbound,
                    Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Right)], CrosswalkMetres = 15, CrosswalkSignalized = true,
                }).ToArray(),
                Stages = directions.Select((direction, index) => new SignalStage
                {
                    Green = corrected ? 34 : new[] { 37, 34, 40, 37 }[index],
                    Yellow = corrected ? SignalStage.DefaultYellowSeconds : 0,
                    Permissions = [new(direction, SignalTurn.Through | SignalTurn.Left)],
                    PedestrianCrossings = [directions[(index + 3) % 4]],
                }).ToArray(),
            };
            owner.ShowSignal();
            var signal = (SignalWindow)frame.ActiveAnalysis!;
            var tabs = Field<TabControl>(signal, "tabs");
            var stagePage = Field<TabPage>(signal, "phasePage");
            var a = Make(false);
            // Use the same editor command as clicking the crossing on the card.
            var withoutAssignment = a with { Stages = a.Stages.Select((stage, index) =>
                index == 0 ? stage with { PedestrianCrossings = null } : stage).ToArray() };
            Call(signal, "LoadInput", withoutAssignment, null);
            tabs.SelectedTab = stagePage;
            var northRow = Field<DataGridView>(signal, "rightTraffic").Rows[(int)SignalDirection.Northbound];
            Call(signal, "SetPedestrianPhases", SignalDirection.Northbound, false, new[] { 0 });
            Call(signal, "SetPhasePedestrianGreen", northRow, null, false);
            await Task.Delay(180);
            var warning = (string)Call(signal, "PhasePedestrianWarning", false)!;
            Require(warning.Contains("4현시 황색이 0초", StringComparison.Ordinal) && warning.Contains("2초 겹칩니다", StringComparison.Ordinal) &&
                DesktopTheme.Descendants(stagePage).OfType<Label>().Any(label => label.Visible && label.AccessibleName == "보행녹색 겹침 안내"),
                "합성 A 보행 지정 후 현시 카드에서 주기 경계 2초 겹침 안내");
            SignalFiles.Write(Path.Combine(folder, "synthetic-pedestrian-A.khca26"), (SignalInput)Call(signal, "ReadInput")!);
            Capture(frame.Bounds, Path.Combine(gallery, "01-inline-warning.png"));

            string? dialogText = null;
            var before = AppMessage.Automatic;
            AppMessage.Automatic = null;
            using (var interaction = new System.Windows.Forms.Timer { Interval = 150 })
            {
                var attempts = 0;
                interaction.Tick += (_, _) =>
                {
                    if (Form.ActiveForm is AppMessage.MessageDialog dialog)
                    {
                        var move = DesktopTheme.Descendants(dialog).OfType<Button>().FirstOrDefault(button => button.Text == "해당 현시로 이동");
                        dialogText = string.Join(" ", DesktopTheme.Descendants(dialog).OfType<Label>().Select(label => label.Text));
                        Capture(frame.Bounds, Path.Combine(gallery, "02-analysis-warning.png"), dialog);
                        if (move is null) dialog.Close();
                        else move.PerformClick();
                    }
                    else if (++attempts >= 30) interaction.Stop();
                };
                try
                {
                    interaction.Start();
                    Require(Call(signal, "TryRun") is false, "합성 A 분석은 기존 규칙으로 실패");
                }
                finally { AppMessage.Automatic = before; }
            }
            var message = System.Text.RegularExpressions.Regex.Replace(dialogText ?? "", @"\s+", " ");
            Require(message.Contains("2초 겹칩니다", StringComparison.Ordinal) && tabs.SelectedTab == stagePage &&
                Field<DataGridView>(signal, "phases").CurrentRow?.Index == 0 &&
                DesktopTheme.Descendants(stagePage).OfType<Button>().Any(button => button.Focused &&
                    button.AccessibleName?.Contains("NB 횡단보도", StringComparison.Ordinal) == true), "오류 대화상자에서 1현시 NB 보행녹색으로 이동");
            Capture(frame.Bounds, Path.Combine(gallery, "03-focused-phase.png"));
            var b = Make(true);
            Call(signal, "LoadInput", b, null);
            Require((string)Call(signal, "PhasePedestrianWarning", false)! == "" && Call(signal, "TryRun") is true,
                "합성 B 황색 3초·주기 148초 기본 분석 정상");
            SignalFiles.Write(Path.Combine(folder, "synthetic-pedestrian-B.khca26"), (SignalInput)Call(signal, "ReadInput")!);
            signal.Close();
        }

        async Task CheckSidebar(AnalysisWindows owner, WorkspaceWindow frame, string folder)
        {
            var gallery = Subfolder(folder, "result-panel-flicker");
            var csv = new List<string> { "tool,frame,elapsed_ms,visible_cards,changed_sidebar_pixels" };
            var fileSignal = Path.Combine(folder, "sidebar-signal.khca26");
            var fileUnsignalized = Path.Combine(folder, "sidebar-unsignalized.khca26");
            var fileRoundabout = Path.Combine(folder, "sidebar-roundabout.khca26");
            SignalFiles.Write(fileSignal, SignalExamples.ManualIntersection());
            UnsignalizedFiles.Write(fileUnsignalized, UnsignalizedExamples.Load(1));
            RoundaboutFiles.Write(fileRoundabout, RoundaboutExamples.Load(1));
            var layout = Field<SplitContainer>(frame, "layout");
            // Set the resizable navigation divider as a user would, leaving enough space for the sidebar at 1280px.
            layout.SplitterDistance = Math.Max(layout.Panel1MinSize, 170);
            foreach (var (key, open) in new (string, Action)[]
                { ("signal", () => owner.ShowSignal(fileSignal)), ("unsignalized", () => owner.ShowUnsignalized(fileUnsignalized)),
                    ("roundabout", () => owner.ShowRoundabout(fileRoundabout)) })
            {
                open();
                await Task.Delay(200);
                var document = frame.ActiveAnalysis!;
                frame.NewDocument();
                layout.SplitterDistance = Math.Max(layout.Panel1MinSize, 170);
                Call(frame, "UpdateSidebar");
                await Task.Delay(180);
                var active = frame.ActiveAnalysis!;
                var sidebar = Field<ResultSidebar>(frame, "sidebar");
                Control[] Cards() => DesktopTheme.Descendants(sidebar).Where(control => control.GetType().Name == "ResultCard").ToArray();
                var cards = Cards();
                Require(sidebar.Visible && cards.Length == 2, $"{key} · 문서 추가 후 카드 {cards.Length}개, 표시 {sidebar.Visible}");
                var name = Field<TextBox>(active, "name");
                var tabs = Field<TabControl>(active, "tabs");
                tabs.SelectedIndex = 0;
                name.Focus();
                name.Clear();
                sidebar.RefreshList();
                await Task.Delay(160);
                var sidebarRect = sidebar.RectangleToScreen(sidebar.ClientRectangle);
                var cardRect = cards[1].RectangleToScreen(cards[1].ClientRectangle);
                var frames = StartRecording(frame.Bounds, sidebarRect, cardRect, gallery, key);
                await Task.Delay(350);
                foreach (var letter in SampleTitle)
                {
                    _ = SendCharacter(name.Handle, 0x0102, new IntPtr(letter), new IntPtr(1));
                    sidebar.RefreshList();
                    await Task.Delay(130);
                    Require(Cards().SequenceEqual(cards), $"{key} · 이름 {name.Text.Length}글자 입력 뒤 같은 카드 참조");
                }
                Require(name.Text == SampleTitle && Cards()[1].AccessibleName!.StartsWith(SampleTitle, StringComparison.Ordinal),
                    $"{key} · 카드 제목 10글자 반영");
                var samples = await frames;
                csv.AddRange(samples.Select(sample => $"{key},{sample.Frame},{sample.Milliseconds},{sample.VisibleCards},{sample.Changes}"));
                File.WriteAllLines(Path.Combine(gallery, "frames.csv"), csv);
                Require(samples.Count == FrameCount && samples.All(sample => sample.VisibleCards > 0),
                    $"{key} · 30fps {samples.Count}프레임, 카드 0장인 프레임 {samples.Count(sample => sample.VisibleCards == 0)}");
                Capture(frame.Bounds, Path.Combine(gallery, $"{key}-after.png"));
                active.Close();
                await Task.Delay(160);
                Require(Cards().Length == 1 && ReferenceEquals(document, frame.ActiveAnalysis), $"{key} · 문서 닫기 후 카드 1개");
                var analyze = frame.SnapshotCommand("분석 실행") ?? throw new InvalidOperationException("분석 실행 명령이 없습니다.");
                await UiSnapshot.ClickAnalysisCommand(analyze);
                sidebar.RefreshList();
                Require(Cards()[0].AccessibleName?.Contains("서비스수준 없음", StringComparison.Ordinal) == false, $"{key} · 분석 후 등급 표시");
                frame.SetBatchResults(document, [(Path.Combine(folder, $"{key}-batch.khca26"), "합성 일괄", "A", [])]);
                Require(Cards().Length == 2 && Cards()[1].AccessibleName!.StartsWith("합성 일괄", StringComparison.Ordinal),
                    $"{key} · 일괄 분석 묶음 표시");
            }
        }
    }

    private sealed record FrameSample(int Frame, long Milliseconds, int VisibleCards, int Changes);

    private static Task<List<FrameSample>> StartRecording(Rectangle screen, Rectangle sidebar, Rectangle activeCard, string folder, string name) =>
        Task.Run(() =>
        {
            var framesDirectory = Subfolder(folder, name);
            var sidebarLocal = sidebar;
            sidebarLocal.Offset(-screen.X, -screen.Y);
            var cardLocal = activeCard;
            cardLocal.Offset(-screen.X, -screen.Y);
            var tint = DesktopTheme.AccentTint.ToArgb();
            var buffer = new List<Bitmap>(FrameCount);
            var time = Stopwatch.StartNew();
            var elapsed = new long[FrameCount];
            for (var index = 0; index < FrameCount; index++)
            {
                var remaining = index * 1000d / FrameRate - time.Elapsed.TotalMilliseconds;
                if (remaining > 1) Thread.Sleep((int)remaining);
                elapsed[index] = time.ElapsedMilliseconds;
                buffer.Add(Capture(screen));
            }
            var samples = new List<FrameSample>();
            int[]? previous = null;
            foreach (var (bitmap, index) in buffer.Select((bitmap, index) => (bitmap, index)))
            {
                using (bitmap)
                {
                    var probe = cardLocal.Left + 12;
                    var visible = Enumerable.Range(cardLocal.Top + 10, Math.Min(35, cardLocal.Height - 11))
                        .Any(y => bitmap.GetPixel(probe, y).ToArgb() == tint);
                    var pixels = ScanSidebar(bitmap, sidebarLocal);
                    var difference = previous is null ? 0 : pixels.Zip(previous).Count(pair => pair.First != pair.Second);
                    samples.Add(new(index, elapsed[index], visible ? 1 : 0, difference));
                    previous = pixels;
                    bitmap.Save(Path.Combine(framesDirectory, $"{index:000}.jpg"), ImageFormat.Jpeg);
                }
            }
            return samples;
        });

    private static int[] ScanSidebar(Bitmap picture, Rectangle area)
    {
        using var cropped = picture.Clone(area, PixelFormat.Format32bppArgb);
        var bits = cropped.LockBits(new Rectangle(Point.Empty, cropped.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var values = new int[cropped.Width * cropped.Height];
            for (var row = 0; row < cropped.Height; row++)
                Marshal.Copy(IntPtr.Add(bits.Scan0, row * bits.Stride), values, row * cropped.Width, cropped.Width);
            return values;
        }
        finally { cropped.UnlockBits(bits); }
    }

    private static string[] Values(DataGridViewRow row, int from, int count) =>
        Enumerable.Range(from, count).Select(index => Convert.ToString(row.Cells[index].Value) ?? "").ToArray();

    private static void AddCard(PhaseCardStrip strip) => typeof(Control).GetMethod("OnClick", Private)!
        .Invoke(strip.Controls.Cast<Control>().Single(control => control.AccessibleName == "현시 추가"), [EventArgs.Empty]);

    private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Private)!.GetValue(owner)!;
    private static object? Call(object owner, string name, params object?[] args) =>
        owner.GetType().GetMethods(Private).Single(method => method.Name == name && method.GetParameters().Length == args.Length).Invoke(owner, args);

    private static string Subfolder(string root, string name) => Directory.CreateDirectory(Path.Combine(root, name)).FullName;

    private static Bitmap Capture(Rectangle bounds, Form? expectedDialog = null)
    {
        var bitmap = new Bitmap(bounds.Width, bounds.Height);
        using var graphics = Graphics.FromImage(bitmap);
        ScreenCaptureGuard.RequireNoUnexpectedDialog(bounds, expectedDialog);
        graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        return bitmap;
    }

    private static void Capture(Rectangle bounds, string file, Form? expectedDialog = null)
    {
        using var bitmap = Capture(bounds, expectedDialog);
        bitmap.Save(file);
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendCharacter(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam);
}
