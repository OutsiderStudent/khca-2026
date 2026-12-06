using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Screen-check mode for the signal intersection plan: KHCA-2026.exe --render-signal-drawings <folder> [signal files...]
// Writes PNGs of the plan for the cases that matter (3, 4, 5 and 6 legs, six lanes and more, channelisation
// on and off, deceleration only, acceleration only, phase preview), clicks every lane and leg name of the
// four-leg plan and checks which lane or approach is reported, then opens each given file in the signal
// window and captures every page at a wide and a narrow size. Nothing is saved over the given files.
internal static class SignalDrawingRender
{
    private const SignalTurn L = SignalTurn.Left, T = SignalTurn.Through, R = SignalTurn.Right, U = SignalTurn.UTurn;
    private static readonly SignalDirection N = SignalDirection.Northbound, S = SignalDirection.Southbound,
        E = SignalDirection.Eastbound, W = SignalDirection.Westbound;

    private sealed record Case(string Name, Dictionary<SignalDirection, SignalTurn[]> Lanes,
        Func<SignalDirection, bool>? Channelized = null, Func<SignalDirection, double>? Deceleration = null,
        Func<SignalDirection, double>? Acceleration = null, Func<SignalDirection, SignalTurn>? Preview = null,
        Func<SignalDirection, int>? Clock = null, Func<SignalDirection, double>? UTurnBay = null);

    public static int Run(string folder, IEnumerable<string> files)
    {
        Directory.CreateDirectory(folder);
        using var log = TextWriter.Synchronized(new StreamWriter(Path.Combine(folder, "log.txt")) { AutoFlush = true });
        var failures = 0;
        Application.ThreadException += (_, e) => { failures++; log.WriteLine($"예외: {e.Exception}"); };
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        using var dialogs = DismissDialogs(log);
        AppMessage.Automatic = (text, buttons) =>
        {
            log.WriteLine($"메시지 창 자동 응답: {text.Replace('\n', ' ')}");
            return buttons switch
            {
                MessageBoxButtons.YesNoCancel or MessageBoxButtons.OKCancel or MessageBoxButtons.RetryCancel => DialogResult.Cancel,
                MessageBoxButtons.YesNo => DialogResult.No,
                _ => DialogResult.OK,
            };
        };

        failures += Guard(log, "노면표시 15종과 도면 생략 기준", () => { CheckRoadMarkings(); log.WriteLine("통과: 노면표시 15종, 도면 생략, 전체 방향, 폭·높이 상한"); });
        var four = new Dictionary<SignalDirection, SignalTurn[]>
        {
            [N] = [L, T, T | R], [S] = [U | L, T, T, T | R], [E] = [L, T, T | R], [W] = [L, L | T, T, R],
        };
        var three = new Dictionary<SignalDirection, SignalTurn[]> { [N] = [L, T | R], [S] = [T, T | R], [W] = [L, R] };
        var wide = new Dictionary<SignalDirection, SignalTurn[]>
        {
            [N] = [U, L, L, T, T, T, T, T | R], [S] = [L, L, T, T, T, T, R], [E] = [L, T, T, T | R], [W] = [L, T, T, T | R],
        };
        var five = new Dictionary<SignalDirection, SignalTurn[]>
        {
            [S] = [L, T, T | R], [SignalDirection.ExitClock2] = [L | T, R], [W] = [L, T, T | R],
            [SignalDirection.ExitClock7] = [L | T | R], [E] = [L, T, T, T | R],
        };
        var fiveClock = new Dictionary<SignalDirection, int> { [S] = 0, [SignalDirection.ExitClock2] = 2, [W] = 3, [SignalDirection.ExitClock7] = 7, [E] = 9 };
        var six = new Dictionary<SignalDirection, SignalTurn[]>
        {
            [S] = [L, T, T | R], [SignalDirection.ExitClock2] = [L | T, R], [W] = [L, T | R],
            [N] = [L, T, T, T | R], [SignalDirection.ExitClock8] = [L | T | R], [E] = [L, T, T | R],
        };
        var sixClock = new Dictionary<SignalDirection, int> { [S] = 0, [SignalDirection.ExitClock2] = 2, [W] = 3, [N] = 6, [SignalDirection.ExitClock8] = 8, [E] = 9 };
        static double Length(SignalDirection direction, double metres, params SignalDirection[] legs) => legs.Contains(direction) ? metres : 0;

        var cases = new[]
        {
            new Case("01-4지-부가차로없음", four),
            new Case("02-4지-도류화-감가속", four, d => true, d => 60, d => 50),
            new Case("03-4지-도류화꺼짐-감가속", four, d => false, d => 60, d => 50),
            new Case("04-4지-감속차로만", four, d => false, d => Length(d, 70, N, E)),
            new Case("05-4지-가속차로만", four, d => false, Acceleration: d => Length(d, 60, W, S)),
            new Case("06-4지-도류화-감속만", four, d => d == N, d => Length(d, 60, N)),
            new Case("07-4지-도류화-가속만", four, d => d == N, Acceleration: d => Length(d, 60, W)),
            new Case("08-3지-도류화", three, d => d != W, d => 50, d => 40),
            new Case("09-3지-도류화꺼짐", three, d => false, d => Length(d, 50, N), d => Length(d, 40, W)),
            new Case("10-6차로이상", wide, d => d == S, d => Length(d, 80, S, N), d => Length(d, 60, E), UTurnBay: d => Length(d, 40, N)),
            new Case("11-5지", five, d => d == S, d => Length(d, 50, S, E), d => Length(d, 40, SignalDirection.ExitClock2), Clock: d => fiveClock[d]),
            new Case("12-6지", six, d => false, d => Length(d, 50, N), d => Length(d, 40, W), Clock: d => sixClock[d]),
            new Case("13-현시미리보기", four, d => d == E, d => 60, d => 50, d => d == N || d == S ? T | R | U : SignalTurn.None),
        };
        foreach (var (width, height) in new[] { (640, 520), (360, 300) })
            foreach (var test in cases)
                failures += Guard(log, test.Name, () =>
                {
                    using var plan = Sketch(test);
                    plan.Size = new Size(width, height);
                    Save(plan, Path.Combine(folder, $"plan-{test.Name}-{width}.png"));
                });
        failures += Guard(log, "넓은·좁은 도면에서 현시·교통량 우회전 유도선이 도류화 차로 중앙을 통과",
            () => CheckChannelizedGuide(four, folder));
        failures += OtherIntersections(log, folder);
        failures += Guard(log, "업데이트 창", () => CaptureUpdateDialog(folder));
        var clickErrors = 0;
        failures += Guard(log, "클릭", () => clickErrors = CheckClicks(log, cases[1]) + CheckClicks(log, cases[10]));
        failures += clickErrors;

        foreach (var file in files)
            failures += Guard(log, file, () => CaptureWindow(log, folder, file));
        log.WriteLine(failures == 0 ? "완료: 오류 없음" : $"완료: 오류 {failures}건");
        return failures == 0 ? 0 : 1;
    }

    private static void CheckRoadMarkings()
    {
        using var image = new Bitmap(128, 200);
        using var graphics = Graphics.FromImage(image);
        foreach (var style in Enum.GetValues<RoadMarkingStyle>())
        {
            for (var code = 1; code <= 15; code++)
                if (!RoadMarkings.Draw(graphics, (SignalTurn)code, new RectangleF(0, 0, 16, 22), style))
                    throw new InvalidOperationException($"{style} 노면표시 {code} 누락");

            var combination = L | T | R | U;
            if (RoadMarkings.Draw(graphics, combination, new RectangleF(0, 0, 16, 22), style, plan: true) ||
                RoadMarkings.Directions(combination) != "좌·직·우·유턴")
                throw new InvalidOperationException($"{style} 작은 도면 표시 또는 전체 방향 문구");
        }
        var box = RoadMarkings.PlanBox(10, 12, 38, 20, RoadMarkings.ApproachClearance(20));
        if (box.Top < 12 - .001f || box.Bottom > 38 || box.Width != 16)
            throw new InvalidOperationException("노면표시 사용 영역을 벗어남");
    }

    // 비신호교차로 and 회전교차로 plans: lane plans, 3 legs, two-lane major, stop control; 3–6 legs, mini,
    // two-lane, bypass (yield and free), no splitter, entry or exit only. Clicks every lane and leg name.
    private static int OtherIntersections(TextWriter log, string folder)
    {
        var errors = 0;
        var unsignalized = new (string Name, Approach? Missing, bool Stop, bool TwoLane, bool RightLane, LanePlan[] Plans)[]
        {
            ("u1-4지-정지-공용", null, true, false, false, [LanePlan.Shared, LanePlan.Shared, LanePlan.Shared, LanePlan.Shared]),
            ("u2-4지-정지-2차로-전용", null, true, true, true, [LanePlan.LeftExclusive, LanePlan.AllExclusive, LanePlan.RightExclusive, LanePlan.Shared]),
            ("u3-3지-남측없음", Approach.South, true, false, false, [LanePlan.Shared, LanePlan.LeftExclusive, LanePlan.Shared, LanePlan.RightExclusive]),
            ("u4-4지-무통제", null, false, false, false, [LanePlan.Shared, LanePlan.Shared, LanePlan.Shared, LanePlan.Shared]),
        };
        foreach (var test in unsignalized)
            errors += Guard(log, test.Name, () =>
            {
                using var plan = new IntersectionPlan(() => test.Missing, () => MajorAxis.EastWest, () => test.Stop)
                {
                    LanePlanOf = approach => test.Plans[(int)approach], TwoLaneMajor = () => test.TwoLane,
                    MajorRightTurnLane = () => test.RightLane, ActiveApproach = () => Approach.West, Font = new Font("맑은 고딕", 9),
                };
                plan.CreateControl();
                foreach (var (width, height) in new[] { (640, 420), (380, 300) })
                {
                    plan.Size = new Size(width, height);
                    plan.PerformLayout();
                    Save(plan, Path.Combine(folder, $"plan-{test.Name}-{width}.png"));
                }
            });

        RoundaboutPlan.Leg Leg(string name, int entry, int exit, RoundaboutBypass bypass = RoundaboutBypass.None, bool splitter = true,
            int index = 0, int count = 4) => new(name, entry, exit, bypass, splitter, entry == 0 ? [] :
                RoundaboutFiles.DefaultLanes(index, count, new RoundaboutApproach(name, entry, 1, 0, bypass, [])));
        RoundaboutPlan.Leg[] Legs(int count, Func<int, RoundaboutPlan.Leg> make) => Enumerable.Range(0, count).Select(make).ToArray();
        var roundabouts = new (string Name, RoundaboutPlan.Leg[] Legs, int Lanes, bool Mini)[]
        {
            ("r1-4지-1차로", Legs(4, i => Leg($"접근로 {i + 1}", 1, 1, index: i)), 1, false),
            ("r2-3지-소형", Legs(3, i => Leg($"접근로 {i + 1}", 1, 1, index: i, count: 3)), 1, true),
            ("r3-4지-2차로-우회로", Legs(4, i => Leg($"접근로 {i + 1}", 2, 2, i == 0 ? RoundaboutBypass.Yield : i == 2 ? RoundaboutBypass.Free : RoundaboutBypass.None, index: i)), 2, false),
            ("r4-5지-분리섬없음-진입전용", Legs(5, i => Leg($"접근로 {i + 1}", i == 3 ? 0 : 1, i == 1 ? 0 : 1, splitter: i % 2 == 0, index: i, count: 5)), 1, false),
            ("r5-6지-2차로", Legs(6, i => Leg($"접근로 {i + 1}", i % 2 == 0 ? 2 : 1, i % 2 == 0 ? 2 : 1, index: i, count: 6)), 2, false),
        };
        foreach (var test in roundabouts)
            errors += Guard(log, test.Name, () =>
            {
                using var plan = new RoundaboutPlan(() => test.Legs, () => test.Lanes, () => test.Mini, () => 1) { Font = new Font("맑은 고딕", 9) };
                plan.SelectedLane = (approach, lane) => approach == 0 && lane == 0;
                plan.CreateControl();
                foreach (var (width, height) in new[] { (640, 420), (380, 300) })
                {
                    plan.Size = new Size(width, height);
                    Save(plan, Path.Combine(folder, $"plan-{test.Name}-{width}.png"));
                }
                // Clicks: middle of every entry lane and every name tag.
                plan.Size = new Size(640, 420);
                using (var bitmap = new Bitmap(640, 420)) plan.DrawToBitmap(bitmap, new Rectangle(0, 0, 640, 420));
                (int, int?)? reported = null;
                plan.ApproachSelected += approach => reported = (approach, null);
                plan.LaneSelected += (approach, lane) => reported = (approach, lane);
                var arms = (Array)typeof(RoundaboutPlan).GetField("arms", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plan)!;
                var mouseUp = typeof(RoundaboutPlan).GetMethod("OnMouseUp", BindingFlags.NonPublic | BindingFlags.Instance)!;
                var badge = typeof(RoundaboutPlan).GetMethod("BadgeBounds", BindingFlags.NonPublic | BindingFlags.Instance)!;
                for (var i = 0; i < arms.Length; i++)
                {
                    var entry = (RoadArm)arms.GetValue(i)!.GetType().GetField("Item1")!.GetValue(arms.GetValue(i))!;
                    var targets = Enumerable.Range(0, entry.LaneCount)
                        .Select(lane => ((int?)lane, Point.Round(entry.Map(-entry.LaneWidth * (lane + 0.5f), (entry.Junction * 1.25f + entry.End) / 2.25f))))
                        .Append(((int?)null, Point.Round(Center((RectangleF)badge.Invoke(plan, [i])!))));
                    foreach (var (lane, point) in targets)
                    {
                        reported = null;
                        mouseUp.Invoke(plan, [new MouseEventArgs(MouseButtons.Left, 1, point.X, point.Y, 0)]);
                        var ok = reported == (i, lane);
                        if (!ok) errors++;
                        log.WriteLine($"클릭 {test.Name} 접근로 {i + 1} {(lane is int n ? $"{n + 1}차로" : "이름표")} → " +
                            $"{(reported is { } r ? $"접근로 {r.Item1 + 1} {(r.Item2 is int m ? $"{m + 1}차로" : "")}" : "없음")} {(ok ? "일치" : "불일치")}");
                    }
                }
            });
        return errors;

        static PointF Center(RectangleF r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);
    }

    // The new-version dialog, closed and with "업데이트 내용 보기" pressed.
    private static void CaptureUpdateDialog(string folder)
    {
        ReleaseVersion.TryParse("0.1.0-beta.9", out var version);
        var offer = new UpdateOffer(version, "## 주요 변경\n- **신호교차로** 평면도를 2013 도면 방식으로 교체\n- 입력칸 모양 통일\n\n## 알려진 문제\n- 실제 Windows 150% 확인 미실행",
            "https://example.invalid", "", "", "");
        using var dialog = new UpdateOfferForm(offer, null);
        dialog.StartPosition = FormStartPosition.Manual;
        dialog.Location = new Point(0, 0);
        dialog.Show();
        Pump();
        Save(dialog, Path.Combine(folder, "update-1-closed.png"));
        var button = Descendants(dialog).OfType<Button>().Single(b => b.Text == "업데이트 내용 보기");
        button.PerformClick();
        Pump();
        Save(dialog, Path.Combine(folder, "update-2-notes.png"));
        dialog.Close();

        using var progress = new UpdateProgressForm(version) { StartPosition = FormStartPosition.Manual, Location = Point.Empty };
        progress.Show();
        progress.Report(0.42);
        Pump();
        Save(progress, Path.Combine(folder, "update-3-progress.png"));
        progress.Close();

        foreach (var (name, buttons, icon) in new[]
        {
            ("message-1-warning", MessageBoxButtons.OK, MessageBoxIcon.Warning),
            ("message-2-question", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question),
        })
        {
            using var message = new AppMessage.MessageDialog(icon == MessageBoxIcon.Warning
                ? "교통량 표에서 삭제된 접근로를 참조합니다. 출발 접근로 번호를 확인하세요."
                : "변경한 입력값을 저장할까요?", Program.ProductName, buttons, icon, MessageBoxDefaultButton.Button1)
            { StartPosition = FormStartPosition.Manual, Location = Point.Empty };
            message.Show();
            Pump();
            Save(message, Path.Combine(folder, name + ".png"));
            message.Close();
        }
    }

    private static SignalPlanSketch Sketch(Case test)
    {
        var plan = new SignalPlanSketch(() => test.Lanes, test.Preview, uTurnAuxiliary: test.UTurnBay, legClock: test.Clock,
            dedicatedRight: _ => false, permissiveLeft: d => d == E)
        {
            Channelized = test.Channelized, Deceleration = test.Deceleration ?? (_ => 0), Acceleration = test.Acceleration,
            Font = new Font("맑은 고딕", 9),
        };
        plan.SelectedLane = (direction, lane) => direction == W && lane == 1;
        plan.SelectedApproach = direction => direction == W;
        if (test.Preview is null) plan.LaneSelected += (_, _) => { };
        plan.CreateControl();
        return plan;
    }

    private static void CheckChannelizedGuide(Dictionary<SignalDirection, SignalTurn[]> lanes, string folder)
    {
        foreach (var size in new[] { new Size(640, 520), new Size(360, 300) })
        {
            using var plan = Sketch(new("도류화 유도선", lanes, d => d == S,
                Deceleration: d => d == S ? 60 : 0, Acceleration: d => d == E ? 50 : 0,
                Preview: d => d == S ? R : SignalTurn.None));
            plan.Size = size;
            plan.ShowGuidePaths = true;
            using var bitmap = new Bitmap(size.Width, size.Height);
            var bounds = new Rectangle(Point.Empty, size);
            plan.DrawToBitmap(bitmap, bounds);
            var legs = (Array)typeof(SignalPlanSketch).GetField("legs", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plan)!;
            RoadArm Arm(SignalDirection direction)
            {
                var leg = legs.Cast<object>().Single(item => Equals(item.GetType().GetProperty("Direction")!.GetValue(item), direction));
                return (RoadArm)leg.GetType().GetProperty("Arm")!.GetValue(leg)!;
            }
            var source = Arm(S);
            var curve = RoadPlanGeometry.RightTurn(source, Arm(E), 60, 50).Curve;
            var middle = Point.Round(new((curve[0].X + 3 * curve[1].X + 3 * curve[2].X + curve[3].X) / 8,
                (curve[0].Y + 3 * curve[1].Y + 3 * curve[2].Y + curve[3].Y) / 8));
            var radius = (int)Math.Ceiling(source.LaneWidth * .5f);
            bool GuideAtMiddle(Func<Color, bool> isInk) =>
                Enumerable.Range(middle.Y - radius, radius * 2 + 1).Any(y =>
                    Enumerable.Range(middle.X - radius, radius * 2 + 1).Any(x => isInk(bitmap.GetPixel(x, y))));
            if (!GuideAtMiddle(color => color.R >= 210 && color.G is >= 110 and <= 170 && color.B < 70))
                throw new InvalidOperationException($"{size.Width}px 현시 우회전 유도선이 도류화 차로 중앙에 없습니다.");
            bitmap.Save(Path.Combine(folder, $"plan-channelized-right-guide-{size.Width}.png"));

            plan.ShowGuidePaths = false;
            plan.SelectedTrafficMovement = () => new(S, R, E);
            plan.DrawToBitmap(bitmap, bounds);
            var ink = (DesktopTheme.CustomColors ? SignalPlanSketch.TrafficGuideInk : SystemColors.Highlight).ToArgb();
            if (!GuideAtMiddle(color => color.ToArgb() == ink))
                throw new InvalidOperationException($"{size.Width}px 교통량 우회전 유도선이 도류화 차로 중앙에 없습니다.");
            bitmap.Save(Path.Combine(folder, $"plan-channelized-right-traffic-{size.Width}.png"));
        }
    }

    // Clicks the middle of every inbound lane and every leg name and compares what the plan reports.
    private static int CheckClicks(TextWriter log, Case test)
    {
        using var plan = Sketch(test);
        plan.Size = new Size(640, 520);
        using (var bitmap = new Bitmap(640, 520)) plan.DrawToBitmap(bitmap, new Rectangle(0, 0, 640, 520));
        (SignalDirection, int?)? reported = null;
        plan.LaneSelected += (direction, lane) => reported = (direction, lane);
        plan.ApproachSelected += direction => reported = (direction, null);
        var legs = (Array)typeof(SignalPlanSketch).GetField("legs", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plan)!;
        var mouseUp = typeof(SignalPlanSketch).GetMethod("OnMouseUp", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var badge = typeof(SignalPlanSketch).GetMethod("BadgeBounds", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var errors = 0;
        foreach (var leg in legs)
        {
            var direction = (SignalDirection)leg.GetType().GetProperty("Direction")!.GetValue(leg)!;
            var arm = (RoadArm)leg.GetType().GetProperty("Arm")!.GetValue(leg)!;
            var targets = Enumerable.Range(0, arm.LaneCount)
                .Select(lane => ((int?)lane, Point.Round(arm.Map(-arm.LaneWidth * (lane + 0.5f), (arm.Junction + arm.End) / 2))))
                .Append(((int?)null, Point.Round(Center((RectangleF)badge.Invoke(plan, [leg])!))));
            foreach (var (lane, point) in targets)
            {
                reported = null;
                mouseUp.Invoke(plan, [new MouseEventArgs(MouseButtons.Left, 1, point.X, point.Y, 0)]);
                var ok = reported == (direction, lane);
                if (!ok) errors++;
                log.WriteLine($"클릭 {test.Name} {direction} {(lane is int n ? $"{n + 1}차로" : "이름표")} → {reported?.Item1}" +
                    $" {(reported?.Item2 is int m ? $"{m + 1}차로" : reported is null ? "없음" : "접근로")} {(ok ? "일치" : "불일치")}");
            }
        }
        return errors;

        static PointF Center(RectangleF r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);
    }

    private static void CaptureWindow(TextWriter log, string folder, string file)
    {
        var windows = new AnalysisWindows();
        using Form window = SignalFiles.IsSignal(file) ? new SignalWindow(windows, null)
            : RoundaboutFiles.IsRoundabout(file) ? new RoundaboutWindow(windows, file) : new UnsignalizedWindow(file, windows);
        window.StartPosition = FormStartPosition.Manual;
        window.Location = new Point(0, 0);
        window.Show();
        if (window is SignalWindow signal) signal.Open(file);
        var stem = Path.GetFileNameWithoutExtension(file);
        foreach (var size in new[] { new Size(1280, 860), new Size(820, 620) })
        {
            window.Size = size;
            var outer = Descendants(window).OfType<TabControl>().First();
            for (var i = 0; i < outer.TabPages.Count; i++)
            {
                outer.SelectedIndex = i;
                Pump();
                var inner = Descendants(outer.TabPages[i]).OfType<TabControl>().FirstOrDefault();
                if (inner is null)
                {
                    Save(window, Path.Combine(folder, $"window-{stem}-{size.Width}-{i}.png"));
                    continue;
                }
                for (var j = 0; j < inner.TabPages.Count; j++)
                {
                    inner.SelectedIndex = j;
                    Pump();
                    Save(window, Path.Combine(folder, $"window-{stem}-{size.Width}-{i}-{j}.png"));
                }
            }
            if (window is not SignalWindow) continue;
            var strip = (LaneRoadStrip)typeof(SignalWindow).GetField("laneStrip", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(window)!;
            log.WriteLine($"{stem} {size.Width}: 차로 띠 {strip.AccessibleDescription}");
        }
        window.Close();
    }

    // Message boxes opened while a file loads would block the run; they are logged and closed.
    private static System.Threading.Timer DismissDialogs(TextWriter log)
    {
        var thread = GetCurrentThreadId();
        return new System.Threading.Timer(_ =>
        {
            EnumThreadWindows(thread, (window, _) =>
            {
                var type = new StringBuilder(64);
                GetClassName(window, type, type.Capacity);
                if (type.ToString() != "#32770" || !IsWindowVisible(window)) return true;
                var text = new StringBuilder();
                EnumChildWindows(window, (child, _) =>
                {
                    var part = new StringBuilder(1024);
                    GetWindowText(child, part, part.Capacity);
                    if (part.Length > 0) text.Append(part).Append(" / ");
                    return true;
                }, IntPtr.Zero);
                log.WriteLine($"대화상자 닫음: {text}");
                PostMessage(window, 0x0010, IntPtr.Zero, IntPtr.Zero);
                return true;
            }, IntPtr.Zero);
        }, null, 1000, 1000);
    }

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint thread, EnumWindowsProc callback, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc callback, IntPtr parameter);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder text, int capacity);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var inner in Descendants(child)) yield return inner;
        }
    }

    private static void Pump()
    {
        for (var i = 0; i < 5; i++)
        {
            Application.DoEvents();
            Thread.Sleep(30);
        }
    }

    private static void Save(Control control, string path)
    {
        using var bitmap = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
        control.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
        bitmap.Save(path);
    }

    private static int Guard(TextWriter log, string name, Action action)
    {
        try { action(); log.WriteLine($"확인: {name}"); return 0; }
        catch (Exception error) { log.WriteLine($"예외: {name}: {error}"); return 1; }
    }
}
