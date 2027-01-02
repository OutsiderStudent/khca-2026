using System.Drawing.Imaging;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// 입체화검토 화면: 입력, 판정, 도표 복사와 저장, 접근로 삭제, 이전 파일 열기를 실제 창에서 확인하고 화면을 남긴다.
internal static class GradeScreenCheck
{
    internal static int Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, "log.txt")) { AutoFlush = true };
        var originalAnswer = AppMessage.Automatic;
        var originalMotion = AppSettings.ReduceMotion;
        var originalTheme = Theme.Current;
        var messages = new List<string>();
        var answer = DialogResult.Cancel;
        AppMessage.Automatic = (text, _) => { messages.Add(text); return answer; };
        void Require(bool condition, string scenario)
        {
            log.WriteLine($"{(condition ? "통과" : "실패")} · {scenario}");
            if (!condition) throw new InvalidOperationException(scenario);
        }
        try
        {
            using var context = new AnalysisWindows();
            context.ShowGrade();
            var workspace = (WorkspaceWindow)context.MainForm!;
            var grade = (GradeWindow)workspace.ActiveAnalysis!;
            workspace.WindowState = FormWindowState.Normal;
            workspace.Location = Point.Empty;
            log.WriteLine($"DPI {workspace.DeviceDpi}");
            T Find<T>(string name) where T : Control => DesktopTheme.Descendants(workspace).OfType<T>()
                .Where(control => control.AccessibleName == name || control.Text == name).OrderByDescending(control => control.Visible).First();
            void Settle()
            {
                for (var until = Environment.TickCount64 + 350; Environment.TickCount64 < until; Thread.Sleep(10)) Application.DoEvents();
            }
            void Photo(string name, Form? target = null)
            {
                target ??= workspace;
                Settle();
                foreach (var page in DesktopTheme.Descendants(grade).OfType<GradePage>().Where(page => page.Visible))
                    Require(!page.HorizontalScroll.Visible && page.Controls[0].Width <= page.Parent!.ClientSize.Width, $"{name} · 가로로 잘리거나 가로 막대가 생기지 않음");
                target.Refresh();
                using var bitmap = new Bitmap(target.Width, target.Height);
                using (var graphics = Graphics.FromImage(bitmap)) graphics.CopyFromScreen(target.Location, Point.Empty, target.Size);
                bitmap.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
            }
            void Analyse()
            {
                SendKey(grade, Keys.F5);
                UiSnapshot.WaitForAnalysisCommand(workspace.SnapshotCommand("분석 실행")!);
                Settle();
            }
            void Dialog<T>(Action open, string name, Action<T>? prepare = null) where T : Form
            {
                using var timer = new System.Windows.Forms.Timer { Interval = 300 };
                timer.Tick += (_, _) =>
                {
                    if (Application.OpenForms.OfType<T>().LastOrDefault(form => form.Visible) is not { } dialog) return;
                    timer.Stop();
                    try { prepare?.Invoke(dialog); Photo(name, dialog); }
                    finally { dialog.DialogResult = DialogResult.Cancel; }
                };
                timer.Start();
                open();
            }

            Require(grade.Result is null && workspace.SnapshotCommand("분석지 내보내기") is not { Available: true, Enabled: true },
                "새 분석에는 결과와 분석지 명령이 없음");
            workspace.Size = new Size(1440, 900);
            Photo("new-wide");

            var four = Path.Combine(folder, "four.khca26");
            GradeFiles.Write(four, Sample());
            context.ShowGrade(four);
            grade = (GradeWindow)workspace.ActiveAnalysis!;
            Photo("input-wide");
            Analyse();
            Require(grade.Result is { Pairs.Count: 4 } result && grade.SelectedPair == result.Worst, "분석하면 가장 불리한 교차 방향의 도표를 먼저 표시");
            Require(AnalysisPresentation.Get(grade)!.Metrics.Any(metric => metric.Label == "가장 불리한 교차 방향"), "오른쪽 결과 칸에 가장 불리한 교차 방향 표시");
            Photo("result-wide");

            workspace.Size = new Size(1280, 800);
            Photo("result-middle");
            workspace.Size = new Size(1024, 720);
            Photo("result-narrow");
            Require(Find<GradeCard>("내보내기").Visible, "오른쪽 결과 칸이 없는 창에서는 복사와 저장 단추를 결과 탭에 표시");
            Require(SendKey(grade, Keys.Control | Keys.Tab), "Ctrl+Tab으로 입력 탭 이동");
            Photo("input-narrow");
            workspace.Size = workspace.MinimumSize;
            Photo("input-minimum");
            SendKey(grade, Keys.Control | Keys.Tab);
            Photo("result-minimum");
            workspace.Size = new Size(1440, 900);
            Settle();

            Find<RoundedButton>("클립보드에 복사하기").PerformClick();
            Require(Clipboard.GetDataObject() is { } copied && copied.GetDataPresent("PNG") && copied.GetDataPresent(DataFormats.Bitmap), "화면의 도표를 그림으로 복사");
            Find<GradeCopyButton>("검토결과 문구 복사").PerformClick();
            Require(Clipboard.GetText().ReplaceLineEndings("\n") == grade.Result!.ReportText.ReplaceLineEndings("\n"), "검토결과 문구를 그대로 복사");
            var charts = Path.Combine(folder, "charts");
            if (Directory.Exists(charts)) Directory.Delete(charts, recursive: true);
            Directory.CreateDirectory(charts);
            grade.SaveAllCharts(charts);
            var files = Directory.GetFiles(charts, "*.png");
            using (var saved = new Bitmap(files[0]))
                Require(files.Length == 4 && saved.Width == 839 && Math.Abs(saved.HorizontalResolution - 300) < 1, "모든 교차 방향의 도표를 71mm, 300dpi로 저장");

            SendKey(grade, Keys.Control | Keys.Tab);
            var volume = Find<TextBox>("NB 직진 교통량");
            volume.Focus();
            volume.Text = "1500";
            SendKey(grade, Keys.Control | Keys.Tab);
            Require(grade.IsStale && !Find<RoundedButton>("PNG 저장").Enabled, "입력을 바꾸면 다시 분석할 때까지 복사와 저장을 잠금");
            Photo("result-stale");
            Analyse();
            Require(!grade.IsStale && Find<RoundedButton>("PNG 저장").Enabled, "다시 분석하면 잠금 해제");

            messages.Clear();
            grade.RemoveForCheck(GradeDirection.WB);
            Require(messages.Count == 1 && grade.LegCount == 4, "입력한 접근로 삭제는 확인을 받고 취소하면 유지");
            answer = DialogResult.OK;
            grade.RemoveForCheck(GradeDirection.WB);
            Require(grade.LegCount == 3, "확인하면 접근로 삭제");
            Analyse();
            Require(grade.Result is { Pairs.Count: 2 }, "3지는 주도로 두 방향을 각각 부도로와 비교");
            Photo("result-three");
            answer = DialogResult.Cancel;

            var five = Path.Combine(folder, "five.khca26");
            GradeFiles.Write(five, Sample() with
            {
                RoadsChosen = false, Approaches = [.. Sample().Approaches, new() { Direction = GradeDirection.SEB, Lanes = 1, Left = 60, Through = 120, Right = 40, HeavyPercent = 10 }],
            });
            context.ShowGrade(five);
            grade = (GradeWindow)workspace.ActiveAnalysis!;
            Analyse();
            Require(grade.Result is { Pairs.Count: 4, Excluded.Count: 1 }, "5지는 두 주도로의 네 접근로를 비교하고 부도로 제외");
            Photo("result-five");
            SendKey(grade, Keys.Control | Keys.Tab);
            Photo("input-five");

            var signal = Path.Combine(folder, "signal.khca26");
            SignalFiles.Write(signal, SignalExamples.ManualIntersection());
            context.ShowGrade();
            grade = (GradeWindow)workspace.ActiveAnalysis!;
            grade.LoadSignal(signal);
            Photo("input-signal");
            Analyse();
            Photo("result-signal");

            SendKey(grade, Keys.Control | Keys.Tab);
            Dialog<GradeSettingsDialog>(Find<RoundedButton>("상세 설정").PerformClick, "settings");
            Dialog<GradeSettingsDialog>(Find<RoundedButton>("상세 설정").PerformClick, "settings-separate", dialog =>
                DesktopTheme.Descendants(dialog).OfType<GradeChoice>().Single(choice => choice.Text == "접근로별 설정").PerformClick());
            Dialog<GradeSettingsDialog>(Find<RoundedButton>("상세 설정").PerformClick, "settings-direct", dialog =>
                DesktopTheme.Descendants(dialog).OfType<GradeChoice>().Single(choice => choice.Text == "보정계수 직접 입력").PerformClick());
            Dialog<GradeCriteriaDialog>(() => workspace.SnapshotCommand(GradeWindow.CriteriaCommand)!.PerformClick(), "criteria");

            var old = Path.Combine(folder, "old.igr3");
            File.WriteAllText(old, """
                {"schema":4,"active_codes":["SB","WB","NB"],"same_heavy":false,"global_heavy":20,"approaches":[
                {"code":"SB","lanes":2,"left":120,"through":640,"right":90,"heavy_percent":10},
                {"code":"WB","lanes":1,"left":80,"through":0,"right":110,"heavy_percent":6},
                {"code":"NB","lanes":2,"left":70,"through":700,"right":60,"heavy_percent":12}],"calculation_settings":{"mode":"auto"}}
                """);
            context.ShowGrade(old);
            grade = (GradeWindow)workspace.ActiveAnalysis!;
            Require(grade.LegCount == 3 && ((IAnalysisDocument)grade).DocumentPath is null, "이전 파일은 새 분석으로 불러와 원본을 덮어쓰지 않음");
            DesktopTheme.Descendants(grade).OfType<GradePlan>().First(plan => plan.Visible).ShowChooserForCheck(GradeDirection.NB);
            Photo("input-old-file");

            workspace.ChangeTheme(ThemeName.Dark);
            Photo("input-dark");
            SendKey(grade, Keys.Control | Keys.Tab);
            Photo("result-dark");
            context.ShowPedestrian();
            context.ShowGrade();
            Require(workspace.ActiveAnalysis is GradeWindow && Find<RoundedButton>("클립보드에 복사하기").Parent is not null, "다른 도구를 다녀와도 복사와 저장 단추 유지");
            log.WriteLine("입체화검토 화면 검사 완료");
            workspace.ChangeTheme(originalTheme);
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
            AppSettings.ReduceMotion = originalMotion;
        }
    }

    // 화면 확인용으로 만든 값
    private static GradeInput Sample() => GradeInput.New() with
    {
        RoadsChosen = true, CommonHeavy = false,
        Approaches =
        [
            new() { Direction = GradeDirection.SB, Left = 300, Through = 1850, Right = 260, HeavyPercent = 12, Road = GradeRoad.Major1 },
            new() { Direction = GradeDirection.WB, Left = 260, Through = 1400, Right = 220, HeavyPercent = 15, Road = GradeRoad.Major2 },
            new() { Direction = GradeDirection.NB, Left = 320, Through = 1950, Right = 290, HeavyPercent = 12, Road = GradeRoad.Major1 },
            new() { Direction = GradeDirection.EB, Left = 240, Through = 1320, Right = 210, HeavyPercent = 15, Road = GradeRoad.Major2 },
        ],
    };

    private static bool SendKey(Form form, Keys keys)
    {
        var message = new Message { HWnd = form.Handle, Msg = 0x100, WParam = (IntPtr)(int)(keys & Keys.KeyCode) };
        object[] arguments = [message, keys];
        for (Control? target = form; target is not null; target = target.Parent)
            if (target is Form && target.GetType().GetMethod("ProcessCmdKey", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(target, arguments) is true) return true;
        return false;
    }
}
