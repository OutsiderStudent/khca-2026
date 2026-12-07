using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Khcm.Edition2026;

internal static class SignalDesktopCheck
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Contains("--require-native-windows-x64", StringComparer.Ordinal))
            VerifyNativeWindowsHost();

        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        ApplicationConfiguration.Initialize();
        var desktop = Assembly.Load("KHCA-2026");
        using var windows = (ApplicationContext)Activator.CreateInstance(desktop.GetType("Khcm.Desktop.AnalysisWindows", true)!, true)!;

        Form Open(string path)
        {
            var form = (Form)Activator.CreateInstance(desktop.GetType("Khcm.Desktop.SignalWindow", true)!, Members,
                null, [windows, path], null)!;
            form.Show();
            Application.DoEvents();
            return form;
        }

        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");
        using (var form = Open(Path.Combine(fixtures, "five.khcs")))
        {
            Near(SignalAnalysis.Calculate(Read(form)).Delay, 45.064545467171136, "5지 KHCS 열기");
            Run(form);
            Command(form, "새 5지 분석");
            Check(Read(form).FiveLegGeometry!.Legs.Count == 5, "5지 새 분석");
        }
        Console.WriteLine("Five-leg KHCS open, analyze, create passed");

        using (var form = Open(Path.Combine(fixtures, "branch-phase-five-partial.khcs")))
        {
            SelectPhaseTab(form);
            var phases = Field<DataGridView>(form, "fivePhases");
            Check(phases.Columns[10].Visible && phases.Columns[14].Visible && (string)phases[10, 1].Value == "접근로 1" &&
                (string)phases[15, 1].Value == "15", "5지 본 현시와 동시 분기 시간 표시");
            Command(form, "KHCS 기종점 반영 비교");
            Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("61.6") && row.Contains("D")), "5지 동시 분기 비교 지체");
        }
        Console.WriteLine("Five-leg main phase with concurrent partial greens open and comparison passed");

        var folder = Directory.CreateTempSubdirectory("khcm-signal-desktop-");
        try
        {
            var arrivalProject = Path.Combine(folder.FullName, "arrival-four-green-over.khcm26");
            using (var form = Open(Path.Combine(fixtures, "arrival-four-green-over.khcs")))
            {
                var input = Read(form);
                Near(input.Approaches.Single(approach => approach.Direction == SignalDirection.Westbound).GreenArrival,
                    .98, "식 8-10 경계의 도착률 입력");
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("14.3") && row.Contains("A")),
                    "식 8-10 경계의 베타 결과 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, arrivalProject);
                Command(form, "저장");
            }
            using (var form = Open(arrivalProject))
            {
                var input = Read(form);
                Near(input.Extension, 5, "식 8-10 경계의 진입신호연장 보존");
                Near(input.Approaches.Single(approach => approach.Direction == SignalDirection.Westbound).GreenArrival,
                    .98, "식 8-10 경계의 도착률 재열기");
                var exchange = Path.ChangeExtension(arrivalProject, "khcs");
                SignalFiles.WriteOfficial(exchange, input);
                Near(SignalAnalysis.CalculateKhcsBetaComparison(SignalFiles.Read(exchange)).Delay,
                    14.332290864212858, "식 8-10 경계의 KHCS 파일 교환");
            }
            Console.WriteLine("Progression boundary KHCS open, comparison display, save, reopen and exchange passed");

            var guidesProject = Path.Combine(folder.FullName, "five-guide-paths.khcm26");
            using (var form = Open(Path.Combine(fixtures, "five.khcs")))
            {
                GuideDialog(form, dialog =>
                {
                    var canvas = Field<Control>(dialog, "canvas");
                    Check(canvas.ClientSize.Width >= 300 && canvas.ClientSize.Height >= 250, "유도선 삽도 크기");
                    var move = Field<ComboBox>(dialog, "movements");
                    Check(move.Items.Count > 0, "유도선 이동류 선택 가능");
                    Field<NumericUpDown>(dialog, "exitLane").Value = 2;
                    var point = new MouseEventArgs(MouseButtons.Left, 1, canvas.Width / 2, canvas.Height / 2, 0);
                    canvas.GetType().GetMethod("OnMouseDown", Members)!.Invoke(canvas, [point]);
                    Button(dialog, "유도선 추가·수정");
                    Button(dialog, "적용");
                });
                Check(Read(form).FiveLegGeometry!.GuidePaths!.Single() is { ToLane: 2, Bends.Count: 1 },
                    "편집 화면의 유도선 적용");
                form.GetType().GetField("path", Members)!.SetValue(form, guidesProject);
                Command(form, "저장");
            }
            using (var form = Open(guidesProject))
            {
                var before = Read(form).FiveLegGeometry!.GuidePaths!.Single();
                GuideDialog(form, dialog =>
                {
                    var entries = Field<ListBox>(dialog, "saved");
                    Check(entries.Items.Count == 1, "유도선 목록 재열기");
                    entries.SelectedIndex = 0;
                    Check(Field<NumericUpDown>(dialog, "exitLane").Value == 2, "저장된 진출 차로 표시");
                    Button(dialog, "선택 삭제");
                    Button(dialog, "취소");
                });
                var after = Read(form).FiveLegGeometry!.GuidePaths!.Single();
                Check(after.Movement == before.Movement && after.ToLane == 2 && after.Bends.SequenceEqual(before.Bends),
                    "유도선 편집 취소 시 이전 경로 유지");
                Run(form);
            }
            Console.WriteLine("Five-leg lane guide drawing, save, reopen, cancel and analysis passed");

            var permissiveProject = Path.Combine(folder.FullName, "permissive.khcm26");
            using (var form = Open(Path.Combine(fixtures, "permissive-arrival-opposing-queued.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "비보호 좌회전 베타 결과 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, permissiveProject);
                Command(form, "저장");
            }
            using (var form = Open(permissiveProject))
            {
                var input = Read(form);
                Check(input.Approaches.Single(approach => approach.Direction == SignalDirection.Westbound).PermissiveLeft &&
                    input.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound).Lanes[0].Queue == 3,
                    "비보호 좌회전과 대향 초기대기 저장·재열기");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 14.9046658792736, "재열기 후 비보호 좌회전 베타 지체");
            }
            Console.WriteLine("KHCS permissive left comparison, save and reopen passed");

            var combinedProject = Path.Combine(folder.FullName, "combined-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-lagging-left-queue.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                var csv = Field<List<string[]>>(form, "csv");
                Check(csv.Any(row => row.Contains("보호 좌회전") && row.Contains("보호 후행") && row.Contains("4.9")) &&
                    csv.Any(row => row.Contains("비보호 좌회전") && row.Contains("보호 후행") && row.Contains("27.4")),
                    "보호·비보호 제어지체 및 현시 순서 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, combinedProject);
                Command(form, "저장");
            }
            using (var form = Open(combinedProject))
            {
                var input = Read(form);
                Check(input.Approaches.Single(approach => approach.CombinedLeft).Lanes[0].Queue == 6,
                    "겸용 좌회전과 초기대기 저장·재열기");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 30.880050018406155, "재열기 후 겸용 좌회전 베타 지체");
            }
            Console.WriteLine("KHCS protected-permissive left comparison, save and reopen passed");

            var multiCombinedProject = Path.Combine(folder.FullName, "multi-combined-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-sandwich-prot.khcs")))
            {
                var input = Read(form);
                Check(input.Stages.Count == 4 && input.Stages.Count(stage =>
                    stage.For(SignalDirection.Westbound).HasFlag(SignalTurn.Left)) == 3, "겸용 좌회전 세 구간 입력 유지");
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row =>
                    row.Contains("비보호 좌회전") && row.Contains("보호 후행") && row.Contains("28.6")), "분리된 비보호 녹색의 제어지체 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, multiCombinedProject);
                Command(form, "저장");
            }
            using (var form = Open(multiCombinedProject))
            {
                var result = SignalAnalysis.CalculateKhcsBetaComparison(Read(form));
                Near(result.Approaches.Single(approach => approach.PermissiveLeft?.Combined is not null)
                    .PermissiveLeft!.Combined!.Permissive.ControlDelay, 28.610135037138885, "다중 구간 저장·재열기 후 비보호 지체");
            }
            Console.WriteLine("KHCS multi-window protected-permissive left comparison and project round trip passed");

            var allRedProject = Path.Combine(folder.FullName, "combined-all-red.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-red-lead-perm-red.khcs")))
            {
                Check(Read(form).Stages[1].AllRed == 1, "분리된 비보호 녹색 사이 전적색 열기");
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row =>
                    row.Contains("비보호 좌회전") && row.Contains("보호 선행") && row.Contains("2.7")), "전적색 포함 사례의 비보호 지체 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, allRedProject);
                Command(form, "저장");
            }
            using (var form = Open(allRedProject))
            {
                var input = Read(form);
                Check(input.Stages[1].AllRed == 1 && input.Cycle == 100, "재열기 후 전적색과 전체 신호 주기 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 31.846816164492964, "전적색 저장·재열기 후 교차로 지체");
            }
            Console.WriteLine("KHCS combined left with all-red comparison and project round trip passed");

            var threeLegLeftProject = Path.Combine(folder.FullName, "three-leg-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "left-three-eastbound-dedicated-right.khcs")))
            {
                var input = Read(form);
                Check(input.Approaches.Count == 3 && input.Approaches.Single(a => a.CombinedLeft).Direction == SignalDirection.Eastbound &&
                    input.Approaches.Single(a => a.DedicatedRightSignal).Direction == SignalDirection.Westbound,
                    "3지 겸용 좌회전과 대향 우회전 전용신호의 방향");
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("비보호 좌회전") && row.Contains("보호 선행")),
                    "3지 겸용 좌회전 이동류 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, threeLegLeftProject);
                Command(form, "저장");
            }
            using (var form = Open(threeLegLeftProject))
                Near(SignalAnalysis.CalculateKhcsBetaComparison(Read(form)).Delay, 26.946491928068088,
                    "3지 겸용 좌회전과 대향 우회전 저장·재열기 후 교차로 지체");
            Console.WriteLine("KHCS three-leg combined left and opposing dedicated right comparison and reopen passed");

            var sharedCombinedProject = Path.Combine(folder.FullName, "shared-combined-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-shared-leading-red-plus-queue.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                var csv = Field<List<string[]>>(form, "csv");
                Check(csv.Any(row => row.Contains("비보호 좌회전") && row.Contains("보호 선행") && row.Contains("2.3")),
                    "직·우 공용차로가 있는 겸용 좌회전의 제어지체 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, sharedCombinedProject);
                Command(form, "저장");
            }
            using (var form = Open(sharedCombinedProject))
            {
                var input = Read(form);
                var combined = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(combined.Lanes[^1] == new SignalLane(SignalTurn.Through | SignalTurn.Right, 2.87, 6) &&
                    combined.RightTiming is { PedestrianGreenStart: 56, PedestrianGreenDuration: 15 },
                    "재열기 후 직·우 표시, 차로폭, 초기대기 및 보행녹색 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 28.75800921695, "겸용 좌회전 및 직·우 공용차로의 교차로 지체");
            }
            Console.WriteLine("KHCS combined left with shared through-right comparison and reopen passed");

            var opposingSharedProject = Path.Combine(folder.FullName, "opposing-shared.khcm26");
            using (var form = Open(Path.Combine(fixtures, "opposing-shared-leading-green-plus-over.khcs")))
            {
                Run(form);
                Check(Field<List<string[]>>(form, "csv").Any(row => row.SequenceEqual(new[] { "산정 기준", "2026 도로용량편람" })),
                    "기본 분석의 편람 기준 표시");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("비보호 좌회전") && row.Contains("240.2")),
                    "대향 공용차로가 우회전 전용으로 쓰이는 경우의 편람 용량 표시");
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.SequenceEqual(new[] { "산정 기준", "KHCS 베타 비교" })),
                    "베타 비교 결과의 기준 표시");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("비보호 좌회전") && row.Contains("276.1")),
                    "대향 직·우 공용차로를 포함한 비보호 좌회전 용량 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, opposingSharedProject);
                Command(form, "저장");
            }
            using (var form = Open(opposingSharedProject))
            {
                var input = Read(form);
                var opposing = input.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Check(opposing.ProhibitRightOnRed && opposing.Lanes[^1] == new SignalLane(SignalTurn.Through | SignalTurn.Right, 2.92, 9),
                    "재열기 후 대향 직·우 차로 및 적색 우회전 금지 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 222.01109180108165, "대향 직·우 차로 재열기 후 교차로 지체");
                Run(form);
                Near(SignalAnalysis.Calculate(input).Approaches.Single(approach => approach.PermissiveLeft?.Combined is not null).PermissiveLeft!.Capacity,
                    240.23805416954852, "대향 직·우 차로 재열기 후 편람 비보호 용량");
            }
            Console.WriteLine("Manual and KHCS opposing shared through-right comparison and reopen passed");

            var observedQueueProject = Path.Combine(folder.FullName, "opposing-observed-through-queue.khcm26");
            using (var form = Open(opposingSharedProject))
            {
                var lanes = Field<DataGridView>(form, "lanes");
                var queueColumn = lanes.Columns.Cast<DataGridViewColumn>().Single(column => column.HeaderText == "직진 초기대기 (선택)");
                var opposingLane = lanes.Rows.Cast<DataGridViewRow>().Single(row => Equals(row.Tag, SignalDirection.Eastbound) &&
                    Equals(row.Cells[2].Value, SignalAnalysis.TurnName(SignalTurn.Through | SignalTurn.Right)));
                Check(queueColumn.Visible && !opposingLane.Cells[queueColumn.Index].ReadOnly &&
                    lanes.Rows.Cast<DataGridViewRow>().Any(row => row.Cells[queueColumn.Index].ReadOnly), "공용차로에만 직진 초기대기 입력 허용");
                var right = Field<DataGridView>(form, "rightTraffic");
                right[1, (int)SignalDirection.Eastbound].Value = "80";
                right[2, (int)SignalDirection.Eastbound].Value = "0";
                opposingLane.Cells[queueColumn.Index].Value = 3.25.ToString(CultureInfo.CurrentCulture);
                Run(form);
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("비보호 좌회전") && row.Contains("203.8")),
                    "공용차로 직진 초기대기 입력 후 변경된 비보호 용량 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, observedQueueProject);
                Command(form, "저장");
            }
            using (var form = Open(observedQueueProject))
            {
                var input = Read(form);
                var lane = input.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound).Lanes[^1];
                Check(lane is { Queue: 9, ThroughQueue: 3.25 }, "재열기 후 초기대기 합계와 관측 직진값 보존");
                Run(form);
                Near(SignalAnalysis.Calculate(input).Approaches.Single(approach => approach.PermissiveLeft is not null).PermissiveLeft!.Capacity,
                    203.8098412604209, "재열기 후 관측 직진 초기대기를 적용한 비보호 용량");
            }
            Console.WriteLine("Observed through queue input, clearance, save and reopen passed");

            var sharedLeftProject = Path.Combine(folder.FullName, "shared-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "shared-left-combined-single-queue.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("비보호 좌회전") && row.Contains("6.7")),
                    "좌·직 공용차로 비보호 이동류 결과 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, sharedLeftProject);
                Command(form, "저장");
            }
            using (var form = Open(sharedLeftProject))
            {
                var input = Read(form);
                var lane = input.Approaches.Single(approach => approach.CombinedLeft).Lanes.Single();
                Check(lane == new SignalLane(SignalTurn.Left | SignalTurn.Through, 2.92, 6), "좌·직 노면표시와 초기대기 저장·재열기");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 30.953793872685893, "좌·직 공용차로 재열기 후 교차로 지체");
            }
            Console.WriteLine("KHCS permissive left on a shared left-through lane, comparison and reopen passed");

            var twoSharedProject = Path.Combine(folder.FullName, "two-shared-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-low-through.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("비보호 좌회전") && row.Contains("275.4")),
                    "좌·직 공용차로 두 개의 비보호 지체 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, twoSharedProject);
                Command(form, "저장");
            }
            using (var form = Open(twoSharedProject))
            {
                var input = Read(form);
                var lanes = input.Approaches.Single(approach => approach.CombinedLeft).Lanes;
                Check(lanes.Count == 2 && lanes[0].Width == 2.50 && lanes[1].Width == 2.85 &&
                    lanes.All(lane => lane.Turns == (SignalTurn.Left | SignalTurn.Through)), "두 공용차로 노면표시 및 폭 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 159.26706071046561, "두 공용차로 저장·재열기 후 교차로 지체");
            }
            Console.WriteLine("KHCS combined left on two shared lanes, comparison and reopen passed");

            var threeSharedProject = Path.Combine(folder.FullName, "three-shared-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-three-high-through.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("168.1") && row.Contains("F")),
                    "좌·직 공용차로 세 개의 교차로 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, threeSharedProject);
                Command(form, "저장");
            }
            using (var form = Open(threeSharedProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Lanes.Count == 3 && approach.UnassignedInitialQueue == 15, "세 공용차로의 접근로 초기대기 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 168.14714781539655, "세 공용차로 저장·재열기 후 교차로 지체");
            }
            Console.WriteLine("KHCS combined left on three shared lanes, comparison and reopen passed");

            var fourSharedProject = Path.Combine(folder.FullName, "four-shared-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-four-high-through.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("156.0") && row.Contains("F")),
                    "좌·직 공용차로 네 개의 교차로 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, fourSharedProject);
                Command(form, "저장");
            }
            using (var form = Open(fourSharedProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Lanes.Count == 4 && approach.UnassignedInitialQueue == 18, "네 공용차로의 접근로 초기대기 합계 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 156.06085464828132, "네 공용차로 저장·재열기 후 교차로 지체");
            }
            Console.WriteLine("KHCS combined left on four shared lanes, comparison and reopen passed");

            var eightSharedProject = Path.Combine(folder.FullName, "eight-shared-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-many-8-balanced.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("47.1") && row.Contains("C")),
                    "좌·직 공용차로 여덟 개의 교차로 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, eightSharedProject);
                Command(form, "저장");
            }
            using (var form = Open(eightSharedProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Lanes.Count == 8 && approach.UnassignedInitialQueue == 44, "여덟 공용차로의 접근로 초기대기 합계 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 47.158367692443619, "여덟 공용차로 저장·재열기 후 교차로 지체");
            }
            Console.WriteLine("KHCS combined left on eight shared lanes, comparison and reopen passed");

            var eightSharedThroughProject = Path.Combine(folder.FullName, "eight-shared-through-only.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-many-8-single-through-leading-06.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("31.1") && row.Contains("C")),
                    "공용차로 여덟 개의 직진 단독 수요에서 교차로 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, eightSharedThroughProject);
                Command(form, "저장");
            }
            using (var form = Open(eightSharedThroughProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(a => a.CombinedLeft);
                Check(approach.Lanes.Count == 8 && approach.Left.IsEmpty() && approach.Through.Total == 1.74 &&
                    approach.LeftRadius == 19 && approach.Phf == .96, "공용차로와 관측 직진 수요 및 회전반경 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 31.195405914074581, "공용차로 여덟 개의 직진 단독 수요 재열기 후 지체");
            }
            Console.WriteLine("KHCS single through demand on eight shared lanes, comparison and reopen passed");

            var opposingLanesProject = Path.Combine(folder.FullName, "multi-opposing-through-only.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-many-5-single-through-lag-opposing-2-case-2.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("31.4") && row.Contains("C")),
                    "대향 직진 두 차로의 공용차로 직진 단독 수요 결과 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, opposingLanesProject);
                Command(form, "저장");
            }
            using (var form = Open(opposingLanesProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(a => a.CombinedLeft);
                Check(approach.Lanes.Count == 5 && approach.OpposingLanes == 2 && approach.Left.IsEmpty() &&
                    approach.Through.Total == 1.23, "대향 차로 수와 관측 교통량 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 31.412723169614555, "대향 직진 두 차로의 저장·재열기 후 지체");
            }
            Console.WriteLine("KHCS single through demand with two opposing lanes, comparison and reopen passed");

            var eightThroughAboveThresholdProject = Path.Combine(folder.FullName, "eight-through-above-threshold.khcm26");
            using (var form = Open(Path.Combine(fixtures, "equal-equivalent-8-through-lead-load-7-3.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("52.2") && row.Contains("D")),
                    "공용차로 여덟 개에서 직진 단독 고수요 조건의 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, eightThroughAboveThresholdProject);
                Command(form, "저장");
            }
            using (var form = Open(eightThroughAboveThresholdProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(a => a.CombinedLeft);
                Check(approach.Lanes.Count == 8 && approach.Left.IsEmpty() && approach.Through.Total == 3700 &&
                    approach.LeftRadius == 22, "고수요 직진 단독 조건의 교통량과 회전반경 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 52.2810597420561, "고수요 직진 단독 조건의 재열기 후 지체");
            }
            Console.WriteLine("KHCS through demand above the inferred limit on eight lanes, comparison and reopen passed");

            var sharedEquilibriumProject = Path.Combine(folder.FullName, "shared-equilibrium-boundary.khcm26");
            using (var form = Open(Path.Combine(fixtures, "equal-through-exact-7-lag-0-6-1.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("31.4") && row.Contains("C")),
                    "공용차로 배분 경계의 교차로 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, sharedEquilibriumProject);
                Command(form, "저장");
            }
            using (var form = Open(sharedEquilibriumProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(a => a.CombinedLeft);
                Check(approach.Lanes.Count == 7 && approach.Left.IsEmpty() && approach.Through.Total == 3,
                    "공용차로 배분 경계의 관측 교통량 보존");
                var result = SignalAnalysis.CalculateKhcsBetaComparison(input);
                Near(result.Delay, 31.400391201860241, "공용차로 배분 경계 재열기 후 지체");
                Near(result.Approaches.Single(a => a.Direction == approach.Direction).LaneAllocation![^1].Left,
                    .4285714285714287, "일곱째 차로의 계산상 좌회전 배분");
            }
            Console.WriteLine("KHCS shared-lane equilibrium boundary, comparison and reopen passed");

            var splitSharedProject = Path.Combine(folder.FullName, "shared-lane-single-demand-split.khcm26");
            using (var form = Open(Path.Combine(fixtures, "single-demand-split-8-through-sandwich-prot.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("32.0") && row.Contains("C")),
                    "보호현시가 나뉜 직진 단독 수요의 교차로 지체 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, splitSharedProject);
                Command(form, "저장");
            }
            using (var form = Open(splitSharedProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(a => a.CombinedLeft);
                Check(approach.Lanes.Count == 8 && approach.Left.IsEmpty() && approach.Through.Total == 223 &&
                    input.Stages.Count == 4, "분리 보호현시와 관측 교통량 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 32.002185725994629, "분리 보호현시 재열기 후 지체");
            }
            Console.WriteLine("KHCS single demand with split protected greens on eight shared lanes passed");

            var mixedEquilibriumProject = Path.Combine(folder.FullName, "mixed-lane-equilibrium.khcm26");
            using (var form = Open(Path.Combine(fixtures, "mixed-equilibrium-lxtxl-lag-7.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("30.3") && row.Contains("C")),
                    "전용차로 사이에 공용차로가 있는 배치의 결과 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, mixedEquilibriumProject);
                Command(form, "저장");
            }
            using (var form = Open(mixedEquilibriumProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(a => a.CombinedLeft);
                var sharedTurns = SignalTurn.Left | SignalTurn.Through;
                Check(approach.Lanes.Select(lane => lane.Turns).SequenceEqual(
                    new[] { SignalTurn.Left, sharedTurns, SignalTurn.Through, sharedTurns, SignalTurn.Left }) &&
                    approach.Left.Total == 155 && approach.Through.Total == 380, "혼합 배치의 차로 순서와 관측 교통량 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 30.316375688640171, "혼합 배치 재열기 후 지체");
            }
            Console.WriteLine("KHCS alternating shared and exclusive lane arrangement passed");

            var exclusiveEquilibriumProject = Path.Combine(folder.FullName, "exclusive-combined-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "exclusive-left-equilibrium-lltt-lag-1.khcs")))
            {
                Run(form);
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("30.2") && row.Contains("C")),
                    "편람 부록 D의 다중 좌회전 전용차로 결과 표시");
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("30.3") && row.Contains("C")),
                    "좌회전·직진 전용차로의 차로별 초기 대기 반영 결과 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, exclusiveEquilibriumProject);
                Command(form, "저장");
            }
            using (var form = Open(exclusiveEquilibriumProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(a => a.CombinedLeft);
                Check(approach.Lanes.Select(lane => lane.Queue).SequenceEqual(new[] { 4d, 7d, 10d, 2d }),
                    "전용차로별 초기 대기차량 보존");
                var result = SignalAnalysis.CalculateKhcsBetaComparison(input);
                var groups = result.Approaches.Single(a => a.Direction == approach.Direction).Groups;
                Check(groups.Single(group => group.Turns == SignalTurn.Left).Lanes.SequenceEqual(new[] { 1, 2 }) &&
                    groups.Single(group => group.Turns == SignalTurn.Through).Lanes.SequenceEqual(new[] { 3, 4 }),
                    "좌회전과 직진 전용차로군 구분");
                Near(result.Delay, 30.3280735579432, "다중 좌회전 전용차로 재열기 후 지체");
                Run(form);
                Near(SignalAnalysis.Calculate(input).Delay, 30.26445810490476, "다중 좌회전 전용차로 재열기 후 편람 지체");
            }
            Console.WriteLine("Appendix D and KHCS exclusive combined left lanes and lane-level queue passed");

            var mixedLeftProject = Path.Combine(folder.FullName, "mixed-shared-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-mixed-l-lt-t-heavy-through.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("110.3") && row.Contains("F")),
                    "겸용 좌회전의 전용·공용차로 혼합 조건에서 교차로 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, mixedLeftProject);
                Command(form, "저장");
            }
            using (var form = Open(mixedLeftProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Lanes.Select(lane => lane.Turns).SequenceEqual(
                    new[] { SignalTurn.Left, SignalTurn.Left | SignalTurn.Through, SignalTurn.Through }) &&
                    approach.UnassignedInitialQueue == 12, "전용·공용차로 배치와 접근로 초기대기 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 110.32154483629085, "전용·공용차로 저장·재열기 후 교차로 지체");
            }
            Console.WriteLine("KHCS combined left on mixed shared and exclusive lanes, comparison and reopen passed");

            var twoMixedSharedProject = Path.Combine(folder.FullName, "two-mixed-shared-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-mixed-l-lt-lt-t-heavy-through.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("109.5") && row.Contains("F")),
                    "전용차로 사이 좌·직 공용차로 두 개의 교차로 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, twoMixedSharedProject);
                Command(form, "저장");
            }
            using (var form = Open(twoMixedSharedProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Lanes.Count == 4 && approach.Lanes.Count(lane => lane.Turns == (SignalTurn.Left | SignalTurn.Through)) == 2 &&
                    approach.UnassignedInitialQueue == 14, "두 공용차로와 접근로 초기대기 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 109.53517725589144, "공용차로 두 개 저장·재열기 후 지체");
            }
            Console.WriteLine("KHCS combined left on two mixed shared lanes, comparison and reopen passed");

            var threeMixedSharedProject = Path.Combine(folder.FullName, "three-mixed-shared-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-mixed-l-lt-lt-lt-t-heavy-through.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("44.9") && row.Contains("C")),
                    "전용차로 사이 공용차로 세 개의 교차로 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, threeMixedSharedProject);
                Command(form, "저장");
            }
            using (var form = Open(threeMixedSharedProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Lanes.Count == 5 && approach.Lanes.Count(lane => lane.Turns == (SignalTurn.Left | SignalTurn.Through)) == 3 &&
                    approach.UnassignedInitialQueue == 15, "공용차로 세 개와 접근로 초기 대기차량 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 44.954023747034142, "공용차로 세 개 저장·재열기 후 지체");
            }
            Console.WriteLine("KHCS combined left on three mixed shared lanes, comparison and reopen passed");

            var fourMixedSharedProject = Path.Combine(folder.FullName, "four-mixed-shared-left.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-mixed-l-4lt-t-heavy-through.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("38.2") && row.Contains("C")),
                    "전용차로 사이 공용차로 네 개의 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, fourMixedSharedProject);
                Command(form, "저장");
            }
            using (var form = Open(fourMixedSharedProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Lanes.Count == 6 && approach.Lanes.Count(lane => lane.Turns == (SignalTurn.Left | SignalTurn.Through)) == 4 &&
                    approach.UnassignedInitialQueue == 15, "공용차로 네 개와 접근로 초기 대기차량 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 38.248392020233553, "공용차로 네 개 저장·재열기 후 지체");
            }
            Console.WriteLine("KHCS combined left on four mixed shared lanes, comparison and reopen passed");

            var singleDemandProject = Path.Combine(folder.FullName, "mixed-single-demand.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-two-lane-boundary-queue-01.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("31.1") && row.Contains("C")),
                    "한쪽 수요만 있는 혼합차로의 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, singleDemandProject);
                Command(form, "저장");
            }
            using (var form = Open(singleDemandProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Left.Total == 0 && approach.Through.Total == 1 && approach.UnassignedInitialQueue == 4,
                    "베타 비교 후 관측 교통량과 대기차량 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 31.198467725664987, "한쪽 수요 저장·재열기 후 지체");
            }
            Console.WriteLine("KHCS combined left with one observed movement, comparison and reopen passed");

            var fiveLaneSingleDemandProject = Path.Combine(folder.FullName, "five-lane-single-demand.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-mixed-2l-lt-2t-single-1.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("31.1") && row.Contains("C")),
                    "좌회전만 있는 혼합 5차로의 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, fiveLaneSingleDemandProject);
                Command(form, "저장");
            }
            using (var form = Open(fiveLaneSingleDemandProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Lanes.Count == 5 && approach.Left.Total == 1 && approach.Through.IsEmpty() &&
                    approach.UnassignedInitialQueue == 3, "혼합 5차로 관측 교통량과 대기차량 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 31.193838815537877, "혼합 5차로 재열기 후 지체");
            }
            Console.WriteLine("KHCS combined left with one observed movement on five lanes, comparison and reopen passed");

            var twoCommonLeftOnlyProject = Path.Combine(folder.FullName, "two-common-left-only.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-mixed-l-lt-lt-left-only-22.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("184.2") && row.Contains("F")),
                    "공용차로 두 개에서 좌회전 단독 수요의 지체와 서비스수준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, twoCommonLeftOnlyProject);
                Command(form, "저장");
            }
            using (var form = Open(twoCommonLeftOnlyProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Lanes.Count == 3 && approach.Left.Total == 1620 && approach.Through.IsEmpty() &&
                    approach.UnassignedInitialQueue == 15, "공용차로 두 개의 관측 좌회전 교통량과 초기대기 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 184.27356752539026, "공용차로 두 개의 좌회전 단독 수요 재열기 후 지체");
            }
            Console.WriteLine("KHCS left-only demand across two shared lanes, comparison and reopen passed");

            var twoCommonWithTailProject = Path.Combine(folder.FullName, "two-common-with-tail.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-mixed-l-lt-lt-t-left-only-tail-4.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("31.2") && row.Contains("C")),
                    "직진 전용차로와 공용차로 두 개가 있는 좌회전 단독 수요의 지체 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, twoCommonWithTailProject);
                Command(form, "저장");
            }
            using (var form = Open(twoCommonWithTailProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Lanes.Count == 4 && approach.Left.Total == .6 && approach.Through.IsEmpty() &&
                    approach.UnassignedInitialQueue == 10, "계산상 직진 배정 뒤 관측 교통량과 초기대기 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 31.20038573531145, "직진 전용차로 혼합 배치 재열기 후 지체");
            }
            Console.WriteLine("KHCS left-only demand with two shared lanes and a through lane, comparison and reopen passed");

            var twoCommonThroughOnlyProject = Path.Combine(folder.FullName, "two-common-through-only.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lag-mixed-l-lt-lt-through-only-04.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("31.2") && row.Contains("C")),
                    "좌회전 전용차로와 공용차로 두 개가 있는 직진 단독 수요의 지체 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, twoCommonThroughOnlyProject);
                Command(form, "저장");
            }
            using (var form = Open(twoCommonThroughOnlyProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(approach => approach.CombinedLeft);
                Check(approach.Lanes.Count == 3 && approach.Left.IsEmpty() && approach.Through.Total == .95 &&
                    approach.UnassignedInitialQueue == 9, "계산상 좌회전 배정 뒤 관측 교통량과 초기대기 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 31.202205184102954, "공용차로 두 개의 직진 단독 수요 재열기 후 지체");
            }
            Console.WriteLine("KHCS through-only demand with a left lane and two shared lanes, comparison and reopen passed");

            var throughTailProject = Path.Combine(folder.FullName, "two-common-through-tail.khcm26");
            using (var form = Open(Path.Combine(fixtures, "combined-multi-lane-lead-mixed-l-lt-lt-t-through-tail-16-04.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("31.1") && row.Contains("C")),
                    "좌·직 공용차로와 직진 전용차로의 직진 단독 수요 지체 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, throughTailProject);
                Command(form, "저장");
            }
            using (var form = Open(throughTailProject))
            {
                var input = Read(form);
                var approach = input.Approaches.Single(a => a.CombinedLeft);
                Check(approach.Lanes.Count == 4 && approach.Lanes[^1].Turns == SignalTurn.Through &&
                    approach.Left.IsEmpty() && approach.Through.Total == 1.04, "직진 전용차로와 관측 교통량 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 31.198993277842096, "직진 단독 수요 재열기 후 지체");
            }
            Console.WriteLine("KHCS through-only demand with two shared lanes and a through lane, comparison and reopen passed");

            var rightTimingProject = Path.Combine(folder.FullName, "retained-right-timing.khcm26");
            using (var form = Open(Path.Combine(fixtures, "dedicated-timing-applied-beta.khcs")))
            {
                var rightInputs = Field<DataGridView>(form, "rightTraffic");
                var retainedGreen = rightInputs.Columns.Cast<DataGridViewColumn>().Single(column => column.HeaderText == "KHCS 우회전 녹색 (초)");
                var east = rightInputs[retainedGreen.Index, (int)SignalDirection.Eastbound];
                Check(!east.ReadOnly && (string?)east.Value == "19" && Read(form).Stages[^1].Green == 5,
                    "현시 녹색 5초와 접근로 KHCS 우회전 녹색 19초를 각각 표시");
                Command(form, "KHCS 베타 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "별도 우회전 녹색의 베타 결과 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, rightTimingProject);
                Command(form, "저장");
            }
            using (var form = Open(rightTimingProject))
            {
                var input = Read(form);
                Check(input.Approaches.Single(approach => approach.DedicatedRightSignal).KhcsRightSignalGreen == 19,
                    "별도 우회전 녹색의 자체 프로젝트 재열기");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 17.318945367312296, "재열기 후 베타 교차로 지체");
            }

            using (var form = Open(Path.Combine(fixtures, "split-arrival-long-order-a.khcs")))
            {
                var original = Read(form).Stages.Select(stage => stage.Green).ToArray();
                TimingDialog(form, dialog =>
                {
                    var apply = Controls(dialog).OfType<Button>().Single(button => button.Text == "신호 현시 적용");
                    Check(!apply.Enabled, "최소녹색 미충족 시 적용 비활성");
                    Controls(dialog).OfType<CheckBox>().Single(box => box.Text == "최소녹색 우선 배분").Checked = true;
                    Check(apply.Enabled && dialog.Tag is SignalKhcsFixedTimingComparison { Candidate: not null },
                        "최소녹색 우선 배분의 후보 표시");
                    Button(dialog, "닫기");
                });
                Check(Read(form).Stages.Select(stage => stage.Green).SequenceEqual(original), "후보 창 취소 시 기존 현시 보존");
            }
            var optimizedProject = Path.Combine(folder.FullName, "khcs-optimized.khcm26");
            using (var form = Open(Path.Combine(fixtures, "dedicated-arrival-three-split.khcs")))
            {
                TimingDialog(form, dialog => Button(dialog, "신호 현시 적용"));
                var candidate = Read(form);
                Check(candidate.Stages.Select(stage => stage.Green).SequenceEqual(new double[] { 50, 18, 15, 5 }) &&
                    candidate.Approaches.Single(approach => approach.DedicatedRightSignal).KhcsRightSignalGreen == 19,
                    "최적화 녹색과 KHCS 우회전 녹색을 화면에 함께 적용");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "최적화 적용 뒤 베타 비교 결과 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, optimizedProject);
                Command(form, "저장");
            }
            using (var form = Open(optimizedProject))
                Near(SignalAnalysis.CalculateKhcsBetaComparison(Read(form)).Delay, 17.318945367312296,
                    "최적화 자체 프로젝트 저장·재열기 후 베타 지체");
            Console.WriteLine("KHCS fixed-cycle optimization selection, cancellation, application and reopen passed");

            var crossingProject = Path.Combine(folder.FullName, "crossing-retimed.khcm26");
            using (var form = Open(Path.Combine(fixtures, "retime-continuous-rtor-exclusive.khcs")))
            {
                TimingDialog(form, dialog =>
                {
                    Controls(dialog).OfType<CheckBox>().Single(box => box.Text == "최소녹색 우선 배분").Checked = true;
                    var crossings = Controls(dialog).OfType<TabPage>().Single(tab => tab.Text == "보행녹색 비교");
                    Check(crossings.Controls.OfType<DataGridView>().Single().Rows.Count == 1, "보행녹색 비교 화면");
                    Button(dialog, "신호 현시 적용");
                });
                var input = Read(form);
                var pedestrian = input.Approaches.Single(approach => approach.RightTiming is not null).RightTiming!;
                Check(pedestrian is { PedestrianGreenStart: 54, PedestrianGreenDuration: 21 } && input.Stages[2].AllRed == 1.5,
                    "보행녹색 재배치와 전적색 보존");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "보행녹색 적용 후 분석 결과 표시");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("KHCS 고정 주기 최적화")),
                    "최적화 지체 산정 기준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, crossingProject);
                Command(form, "저장");
            }
            using (var form = Open(crossingProject))
            {
                var input = Read(form);
                Check(input.Approaches.Single(approach => approach.RightTiming is not null).RightTiming is
                    { PedestrianGreenStart: 54, PedestrianGreenDuration: 21 } && input.Stages[2].AllRed == 1.5,
                    "재열기 후 보행녹색과 전적색 보존");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 33.770771918138223, "재열기 후 보행녹색 후보 지체");
                var exchange = Path.Combine(folder.FullName, "crossing-retimed.khcs");
                SignalFiles.WriteOfficial(exchange, input);
                var exchanged = SignalFiles.Read(exchange);
                Check(exchanged.Approaches.Single(approach => approach.RightTiming is not null).RightTiming is
                    { PedestrianGreenStart: 54, PedestrianGreenDuration: 21 } && exchanged.Stages[2].AllRed == 1.5,
                    "KHCS 교환 파일의 보행녹색과 전적색 보존");
            }
            Console.WriteLine("KHCS fixed-cycle crosswalk retiming, application, save and reopen passed");

            var bayQueueProject = Path.Combine(folder.FullName, "right-bay-queue.khcm26");
            using (var form = Open(Path.Combine(fixtures, "promoted-arrival-1750-aux.khcs")))
            {
                var grid = Field<DataGridView>(form, "rightTraffic");
                var column = grid.Columns.Cast<DataGridViewColumn>().Single(item => item.HeaderText == "부가차로 초기대기 (대)");
                var cell = grid[column.Index, (int)SignalDirection.Eastbound];
                Check(!cell.ReadOnly && Convert.ToDouble(cell.Value) == 6, "우회전 부가차로 초기대기 열기 및 편집");
                cell.Value = 0;
                Near(SignalAnalysis.CalculateKhcsBetaComparison(Read(form)).Delay, 167.47730222447174, "부가차로 대기 제거 후 분석");
                cell.Value = 6;
                var widthColumn = grid.Columns.Cast<DataGridViewColumn>().Single(item => item.HeaderText == "부가차로 폭 (m)");
                var width = grid[widthColumn.Index, (int)SignalDirection.Eastbound];
                Check(!width.ReadOnly, "우회전 부가차로 폭 입력");
                width.Value = 2.7;
                Command(form, "KHCS 베타 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "부가차로 불러온 뒤 분석 결과 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, bayQueueProject);
                Command(form, "저장");
            }
            using (var form = Open(bayQueueProject))
            {
                var input = Read(form);
                var stored = input.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Check(stored.RightTiming?.Geometry is { AuxiliaryInitialQueue: 6, AuxiliaryLaneWidth: 2.7 } &&
                    stored.GreenArrival == .71 && stored.Lanes.All(lane => lane.Queue == 0), "부가차로 대기와 도착률 저장·재열기");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 218.66370146073388, "부가차로 폭과 초기대기 저장 후 지체");
                var exchange = Path.Combine(folder.FullName, "right-bay-queue.khcs");
                SignalFiles.WriteOfficial(exchange, input);
                Near(SignalAnalysis.CalculateKhcsBetaComparison(SignalFiles.Read(exchange)).Delay, 218.66370146073388, "부가차로 KHCS 재열기 후 지체");
            }
            Console.WriteLine("Promoted right bay width and initial queue edit, KHCS comparison, save and reopen passed");

            var sharedBayProject = Path.Combine(folder.FullName, "shared-right-bay-queue.khcm26");
            using (var form = Open(Path.Combine(fixtures, "bay-shared-queue-overflow-aux-arrival.khcs")))
            {
                var grid = Field<DataGridView>(form, "rightTraffic");
                var column = grid.Columns.Cast<DataGridViewColumn>().Single(item => item.HeaderText == "부가차로 초기대기 (대)");
                var cell = grid[column.Index, (int)SignalDirection.Eastbound];
                Check(!cell.ReadOnly && Convert.ToDouble(cell.Value) == 6.25, "공용차로와 연결된 부가차로의 초기대기 표시");
                cell.Value = 0;
                Near(SignalAnalysis.CalculateKhcsBetaComparison(Read(form)).Delay, 442.56389420105188,
                    "부가차로 대기 변경 뒤 베타 지체");
                cell.Value = 6.25;
                Command(form, "KHCS 베타 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "공용차로 부가차로 분석 결과 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, sharedBayProject);
                Command(form, "저장");
            }
            using (var form = Open(sharedBayProject))
            {
                var input = Read(form);
                var east = input.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Check(east.RightTiming?.Geometry is { AuxiliaryInitialQueue: 6.25, AuxiliaryLaneWidth: 2.7 } &&
                    east.GreenArrival == .71 && east.Lanes.Select(lane => lane.Queue).SequenceEqual([4d, 8d]),
                    "공용차로 부가차로의 초기대기·폭과 도착률 재열기");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 442.56389420105188,
                    "공용차로 부가차로의 저장·재열기 후 베타 지체");
            }
            Console.WriteLine("Shared right bay fractional queue edit, KHCS comparison, save and reopen passed");

            var greenRightProject = Path.Combine(folder.FullName, "green-only-right.khcm26");
            using (var form = Open(Path.Combine(fixtures, "no-rtor-exclusive-no-ped.khcs")))
            {
                var grid = Field<DataGridView>(form, "rightTraffic");
                var column = grid.Columns.Cast<DataGridViewColumn>().Single(item => item.HeaderText == "우회전 운영");
                var cell = (DataGridViewComboBoxCell)grid[column.Index, (int)SignalDirection.Eastbound];
                Check(Equals(cell.Value, "적색 우회전 금지"), "보행녹색 없이 적색 우회전 금지 입력 열기");
                cell.Value = "적색 우회전";
                cell.Value = "적색 우회전 금지";
                Command(form, "KHCS 베타 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "적색 우회전 금지 결과 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, greenRightProject);
                Command(form, "저장");
            }
            using (var form = Open(greenRightProject))
            {
                var input = Read(form);
                var east = input.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Check(east is { ProhibitRightOnRed: true, DedicatedRightSignal: false, RightTiming: null },
                    "적색 우회전 금지 설정 재열기");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 28.3391742633142, "적색 우회전 금지 결과 재계산");
            }
            Console.WriteLine("No right on red mode without pedestrian timing, KHCS comparison, save and reopen passed");

            foreach (var (sample, arrival, betaDelay) in new[]
            {
                ("no-rtor-lrt-queue-arrival", .71, 42.235646464240205),
                ("no-rtor-unequal-xx-heavy-arrival", .81, 490.10776493839683),
                ("no-rtor-zero-xxx-bay-11", .61, 46.406941394076469),
                ("xxx-holdout-19", .61, 55.949370567641836),
                ("xx-edge-holdout-0-3", .81, 109.48740985655421),
                ("xxx-edge-arrival-1", .71, 49.6255262132402),
            })
            {
                var mixedGreenRightProject = Path.Combine(folder.FullName, sample + ".khcm26");
                using (var form = Open(Path.Combine(fixtures, sample + ".khcs")))
                {
                    Command(form, "KHCS 베타 비교");
                    Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과",
                        "좌·직 및 직·우 공용차로의 적색 우회전 금지 결과 표시");
                    form.GetType().GetField("path", Members)!.SetValue(form, mixedGreenRightProject);
                    Command(form, "저장");
                }
                using (var form = Open(mixedGreenRightProject))
                {
                    var input = Read(form);
                    var east = input.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                    Check(east.ProhibitRightOnRed && east.GreenArrival == arrival &&
                        east.Lanes.Any(lane => lane.Turns == (SignalTurn.Left | SignalTurn.Through)) &&
                        east.Lanes.Any(lane => lane.Turns == (SignalTurn.Through | SignalTurn.Right)) &&
                        east.Lanes.Sum(lane => lane.Queue) > 0, "공용차로 노면표시·도착률·초기대기 보존");
                    Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, betaDelay, "혼합 공용차로 저장 후 베타 지체");
                }
            }
            Console.WriteLine("Mixed shared lanes without right on red, KHCS comparison, save and reopen passed");

            var uTurnProject = Path.Combine(folder.FullName, "optimized-uturn.khcm26");
            using (var form = Open(Path.Combine(fixtures, "dedicated-over.khcs")))
            {
                TimingDialog(form, dialog =>
                {
                    Check(Controls(dialog).OfType<Label>().Any(text => text.Text.Contains("평균지체가 현재안보다 큽니다")),
                        "유턴 전용신호 후보 지체 증가 표시");
                    Button(dialog, "신호 현시 적용");
                });
                var input = Read(form);
                var east = input.Approaches.Single(approach => approach.DedicatedUTurnSignal);
                Check(input.Stages[0].Green == 5 && input.Stages[0].For(east.Direction) == SignalTurn.UTurn &&
                    east.UTurn == new SignalVolume(350, 10), "유턴 전용현시 적용과 교통량 보존");
                form.GetType().GetField("path", Members)!.SetValue(form, uTurnProject);
                Command(form, "저장");
            }
            using (var form = Open(uTurnProject))
            {
                var east = Read(form).Approaches.Single(approach => approach.DedicatedUTurnSignal);
                Check(east.UTurn == new SignalVolume(350, 10), "유턴 전용현시 프로젝트 재열기");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(Read(form)).Delay, 725.43301733147973, "유턴 전용현시 재열기 지체");
            }
            Console.WriteLine("KHCS dedicated U-turn timing comparison, application, save and reopen passed");

            foreach (var (fixture, expectedTiming, expectedDelay) in new[]
            {
                ("four-ped-only-queued", new SignalUTurnTiming(106, 14, false), 29.478534818482107),
                ("four-two-greens-queued", new SignalUTurnTiming(106, 14), 33.966035903608748),
                ("four-aux-uturn-queued", new SignalUTurnTiming(106, 14, ZoneMetres: 14, AuxiliaryMetres: 21), 36.30447551874957),
                ("four-lag-aux-queued", new SignalUTurnTiming(106, 14, ZoneMetres: 14, AuxiliaryMetres: 21), 35.061372218205804),
                ("four-simultaneous-aux-queued", new SignalUTurnTiming(106, 14, ZoneMetres: 14, AuxiliaryMetres: 21), 33.5896896968382),
                ("aux-zero-u-queued", new SignalUTurnTiming(104, 16, ZoneMetres: 14, AuxiliaryMetres: 21), 35.599934804413522),
                ("aux-zero-l-queued", new SignalUTurnTiming(104, 16, ZoneMetres: 14, AuxiliaryMetres: 21), 33.658857729362623),
                ("both-zero-aux-queued", new SignalUTurnTiming(104, 16, ZoneMetres: 14, AuxiliaryMetres: 21), 22.896600066441732),
                ("split-uturn-lagging-aux", new SignalUTurnTiming(106, 14, ZoneMetres: 14, AuxiliaryMetres: 21), 38.467598844323895),
                ("split-uturn-continuous-aux", new SignalUTurnTiming(106, 14, ZoneMetres: 14, AuxiliaryMetres: 21), 34.3325805018123),
                ("aux-39", new SignalUTurnTiming(104, 16, ZoneMetres: 14, AuxiliaryMetres: 39), 35.189454603822263),
                ("shared-41", new SignalUTurnTiming(104, 16, ZoneMetres: 41), 36.335165226694933),
                ("uturn-split-with-right-arrow", new SignalUTurnTiming(106, 14, ZoneMetres: 14, AuxiliaryMetres: 21), 34.989194557591411),
                ("uturn-aux-with-right-arrow", new SignalUTurnTiming(106, 14, ZoneMetres: 14, AuxiliaryMetres: 21), 31.323519028307775),
                ("shared-uturn-rtor-queued", new SignalUTurnTiming(106, 14, ZoneMetres: 14, AuxiliaryMetres: 21), 30.851631658114464),
                ("two-shared-lanes-queued", new SignalUTurnTiming(106, 14, ZoneMetres: 14, AuxiliaryMetres: 21), 36.05014533984113),
            })
            {
                var pedestrianUTurnProject = Path.Combine(folder.FullName, fixture + ".khcm26");
                using (var form = Open(Path.Combine(fixtures, fixture + ".khcs")))
                {
                    var expectedQueue = Read(form).Approaches.Single(approach => approach.UTurnTiming is not null).Lanes[0].Queue;
                    TimingDialog(form, dialog =>
                    {
                        Controls(dialog).OfType<CheckBox>().Single(box => box.Text == "최소녹색 우선 배분").Checked = true;
                        var crossings = Controls(dialog).OfType<TabPage>().Single(tab => tab.Text == "보행녹색 비교");
                        Check(crossings.Controls.OfType<DataGridView>().Single().Rows.Count == 1, "유턴 보행녹색 비교 표시");
                        Button(dialog, "신호 현시 적용");
                    });
                    var east = Read(form).Approaches.Single(approach => approach.UTurnTiming is not null);
                    Check(east.UTurnTiming == expectedTiming && east.Lanes[0].Queue == expectedQueue,
                        "유턴 보행녹색, 차로 초기대기와 기하구조 입력 보존");
                    form.GetType().GetField("path", Members)!.SetValue(form, pedestrianUTurnProject);
                    Command(form, "저장");
                }
                using (var form = Open(pedestrianUTurnProject))
                {
                    var input = Read(form);
                    Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, expectedDelay, "보행 유턴 후보 재열기 지체");
                    var exchange = Path.ChangeExtension(pedestrianUTurnProject, "khcs");
                    SignalFiles.WriteOfficial(exchange, input);
                    Check(SignalFiles.Read(exchange).Approaches.Single(approach => approach.UTurnTiming is not null)
                        .UTurnTiming == expectedTiming, "유턴 보행녹색과 기하구조 KHCS 파일 보존");
                    var east = input.Approaches.Single(approach => approach.UTurnTiming is not null);
                    if (fixture is "shared-uturn-rtor-queued" or "two-shared-lanes-queued")
                    {
                        var stored = SignalFiles.Read(exchange).Approaches.Single(approach => approach.Direction == east.Direction);
                        Check(east.RightTiming is { PedestrianGreenStart: 106, PedestrianGreenDuration: 14 } &&
                            east.RightTiming == stored.RightTiming && east.Lanes[^1].Queue == 8 && stored.Lanes[^1].Queue == 8,
                            "적색 우회전의 보행녹색과 초기대기 보존");
                    }
                    if (fixture == "uturn-split-with-right-arrow")
                    {
                        var stored = SignalFiles.Read(exchange).Approaches.Single(approach => approach.Direction == east.Direction);
                        Check(east.DedicatedRightSignal && east.KhcsRightSignalGreen == 22 && input.Stages[0].Green == 21 &&
                            stored.DedicatedRightSignal && stored.KhcsRightSignalGreen == 22,
                            "분리 직진의 우회전 전용녹색 보존");
                    }
                    if (east.UTurn.IsEmpty() || east.Left.IsEmpty())
                    {
                        Command(form, "KHCS 베타 비교");
                        var table = Controls(form).OfType<DataGridView>().Single(grid =>
                            grid.Columns.Cast<DataGridViewColumn>().Any(column => column.HeaderText == "제어지체 (초/대)"));
                        double DisplayedDelay(string movement) => Convert.ToDouble(table.Rows.Cast<DataGridViewRow>()
                            .Single(row => Equals(row.Cells[1].Value, movement)).Cells[7].Value);
                        if (east.UTurn.IsEmpty())
                            Near(DisplayedDelay("보행녹색 유턴"), 2, "수요 0 유턴의 베타 제어지체 표시");
                        if (east.Left.IsEmpty())
                            Near(DisplayedDelay("보호 좌회전"), east.UTurn.IsEmpty() ? 56.8 : 87.7, "수요 0 좌회전의 베타 제어지체 표시");
                    }
                    if (fixture == "shared-41")
                    {
                        Command(form, "KHCS 베타 비교");
                        var table = Controls(form).OfType<DataGridView>().Single(grid =>
                            grid.Columns.Count == 7 && grid.Columns[1].HeaderText == "이동류" &&
                            grid.Columns[5].HeaderText == "배정 용량 (pcph)");
                        var left = table.Rows.Cast<DataGridViewRow>().Single(row => Equals(row.Cells[1].Value, "좌회전"));
                        Near(Convert.ToDouble(left.Cells[2].Value), 175, "좌회전 조사 교통량 보존");
                        Near(Convert.ToDouble(left.Cells[3].Value), 0, "베타 차로 재구성에 따른 좌회전 배정 교통량 표시");
                    }
                }
                Console.WriteLine($"KHCS {fixture} U-turn timing comparison, application, save and reopen passed");
            }

            var multilegTiming = Path.Combine(folder.FullName, "optimized-six.khcm26");
            using (var form = Open(Path.Combine(fixtures, "branch-phase-partial-repeated.khcs")))
            {
                TimingDialog(form, dialog =>
                {
                    var apply = Controls(dialog).OfType<Button>().Single(button => button.Text == "신호 현시 적용");
                    Check(!apply.Enabled, "6지 최소녹색 미충족 후보 적용 비활성");
                    Controls(dialog).OfType<CheckBox>().Single(box => box.Text == "최소녹색 우선 배분").Checked = true;
                    Check(apply.Enabled, "6지 최소녹색 우선 후보 적용 활성");
                    Button(dialog, "신호 현시 적용");
                });
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "6지 현시 적용 후 결과 표시");
                SelectPhaseTab(form);
                var phases = Field<DataGridView>(form, "fivePhases");
                Check((string)phases[2, 0].Value == "15" && (string)phases[12, 0].Value == "0" && (string)phases[13, 0].Value == "6",
                    "최적화한 본 현시와 동시 분기 구간을 입력 표에 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, multilegTiming);
                Command(form, "저장");
            }
            using (var form = Open(multilegTiming))
            {
                var input = Read(form);
                Check(input.Stages[0].ConcurrentLeftWindows?.SequenceEqual([new(0, 6)]) == true && input.Stages[^1].AllRed == 1,
                    "6지 동시 분기 후보와 전적색 저장·재열기");
                Near(SignalAnalysis.CalculateKhcsBetaComparison(input).Delay, 78.854341538154188, "6지 최적화 저장 후 베타 지체");
            }
            Console.WriteLine("Six-leg KHCS fixed-cycle branch retiming, application, save and reopen passed");

            var recordedTimingProject = Path.Combine(folder.FullName, "optimized-recorded-six.khcm26");
            using (var form = Open(Path.Combine(fixtures, "different-green-shared.khcs")))
            {
                var records = Read(form).FiveLegGeometry!.Movements.ToArray();
                TimingDialog(form, dialog =>
                {
                    Controls(dialog).OfType<CheckBox>().Single(box => box.Text == "최소녹색 우선 배분").Checked = true;
                    Check(dialog.Tag is SignalKhcsFixedTimingComparison { Candidate: not null }, "기종점 반영 최적화 후보 표시");
                    Button(dialog, "신호 현시 적용");
                }, "KHCS 기종점 반영 고정 주기");
                var input = Read(form);
                Check(input.Stages.Select(stage => stage.Green).SequenceEqual(new double[] { 15, 28, 31, 34, 36, 39, 15 }) &&
                    input.FiveLegGeometry!.Movements.SequenceEqual(records), "기종점 기록을 유지하고 새 현시 적용");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("KHCS 기종점 반영 고정 주기 최적화")),
                    "기종점 반영 결과 산정 기준 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, recordedTimingProject);
                Command(form, "저장");
            }
            using (var form = Open(recordedTimingProject))
                Near(SignalAnalysis.CalculateKhcsRecordedBranchComparison(Read(form)).Delay, 83.3439924011381,
                    "기종점 반영 현시 재열기 후 베타 지체");
            Console.WriteLine("Six-leg KHCS recorded-OD optimization, application, save and reopen passed");

            var directTimingProject = Path.Combine(folder.FullName, "optimized-direct-six.khcm26");
            var directTimingInput = SignalFiles.Read(Path.Combine(fixtures, "six.khcs"));
            SignalFiles.Write(directTimingProject, directTimingInput with
            {
                Approaches = [directTimingInput.Approaches[0] with
                {
                    Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through, 2.9),
                        new(SignalTurn.Through), new(SignalTurn.Right)],
                }, .. directTimingInput.Approaches.Skip(1)],
                Stages = [directTimingInput.Stages[0] with { ThroughLeftWindow = new(6, 18), ThroughRightWindow = new(0, 24) },
                    .. directTimingInput.Stages.Skip(1)],
                FiveLegGeometry = directTimingInput.FiveLegGeometry! with
                {
                    Movements = [],
                    Branches = [new(1, 3, true, false), new(1, 4, false, true)],
                },
            });
            using (var form = Open(directTimingProject))
            {
                var volumes = Field<DataGridView>(form, "fiveVolumes");
                volumes[7, 0].Value = true;
                volumes[8, 0].Value = 50;
                volumes[9, 0].Value = 5;
                volumes[10, 0].Value = 75;
                TimingDialog(form, dialog =>
                {
                    Controls(dialog).OfType<CheckBox>().Single(box => box.Text == "최소녹색 우선 배분").Checked = true;
                    Check(dialog.Tag is SignalKhcsFixedTimingComparison { Candidate: not null }, "직접 분기 수요 후보 비교");
                    Button(dialog, "신호 현시 적용");
                }, "KHCS 기종점 반영 고정 주기");
                var input = Read(form);
                Check(input.Stages[0].Green == 15 && input.Approaches[0].BranchDemand == new SignalBranchDemand(new(50, 5), new(75)) &&
                    input.FiveLegGeometry!.Movements.Count == 0, "직접 입력과 원래 기종점을 유지하고 새 현시 적용");
                Command(form, "저장");
            }
            using (var form = Open(directTimingProject))
                Near(SignalAnalysis.CalculateKhcsRecordedBranchComparison(Read(form)).Delay, 73.3761164180276,
                    "직접 분기 수요 현시 재열기 후 베타 지체");
            Console.WriteLine("Six-leg direct branch input, KHCS timing comparison, save and reopen passed");

            var aggregate = Path.Combine(folder.FullName, "six-timed.khcm26");
            using (var form = Open(Path.Combine(fixtures, "six-timed.khcs")))
            {
                SelectPhaseTab(form);
                var phases = Field<DataGridView>(form, "fivePhases");
                Check(Read(form).Stages[0].ThroughRightWindow == new SignalBranchWindow(15, 15), "6지 KHCS 분기 시간 화면 입력");
                phases.Rows[0].Cells[7].Value = "16.5";
                phases.Rows[0].Cells[8].Value = "12";
                phases.CurrentCell = phases[8, 0];
                Check(Field<Label>(form, "fiveCycle").Text.Contains("직진 통합 계산"), "분기 시간의 적용 범위 안내");
                form.GetType().GetField("path", Members)!.SetValue(form, aggregate);
                Command(form, "저장");
                Run(form);
            }
            using (var form = Open(aggregate))
            {
                var input = Read(form);
                Check(input.Stages[0].ThroughRightWindow == new SignalBranchWindow(16.5, 12), "6지 분기 시간 저장·재열기");
                Near(SignalAnalysis.Calculate(input).Delay, 70.07039816743071, "6지 직진 통합 계산 베타 지체");
                Run(form);
            }
            Console.WriteLine("Six-leg aggregate branch timing open, edit, save, reopen and analyze passed");

            var repeated = Path.Combine(folder.FullName, "six-repeat.khcm26");
            using (var form = Open(Path.Combine(fixtures, "six-repeat.khcs")))
            {
                SelectPhaseTab(form);
                var phases = Field<DataGridView>(form, "fivePhases");
                Check((string)phases[5, 0].Value == "0 / 15" && (string)phases[6, 0].Value == "5.5 / 3.5",
                    "같은 분기의 여러 녹색 입력 표시");
                phases[5, 0].Value = "0 / 14.5";
                phases[6, 0].Value = "5.5 / 4";
                form.GetType().GetField("path", Members)!.SetValue(form, repeated);
                Command(form, "저장");
            }
            using (var form = Open(repeated))
            {
                Check(Read(form).Stages[0].AdditionalThroughLeftWindows?.SequenceEqual([new(14.5, 4)]) == true,
                    "같은 분기의 여러 녹색 입력 저장·재열기");
                Run(form);
            }
            Console.WriteLine("Six-leg repeated branch timing open, edit, save, reopen and analyze passed");

            using (var form = Open(Path.Combine(fixtures, "six-od-marked.khcs")))
            {
                Command(form, "KHCS 베타 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "다지 베타 비교 결과 화면 전환");
                var results = Field<List<string[]>>(form, "csv");
                Check(results.Any(row => row.Contains("좌측 분기 직진") && row.Contains("96.6")) &&
                    results.Any(row => row.Contains("우측 분기 직진") && row.Contains("130.0")), "다지 베타 비교 분기 용량");
                Command(form, "KHCS 기종점 반영 비교");
                results = Field<List<string[]>>(form, "csv");
                Check(results.Any(row => row.Contains("KHCS 기종점 반영 비교")) &&
                    results.Any(row => row.Contains("좌측 분기 직진") && row.Contains("110.4")) &&
                    results.Any(row => row.Contains("우측 분기 직진") && row.Contains("53.2")) &&
                    results.Any(row => row.Contains("73.2") && row.Contains("E")), "다지 기종점 반영 비교 수요와 지체");
            }
            Console.WriteLine("Six-leg beta comparison button and movement table passed");

            var ordinaryOd = Path.Combine(folder.FullName, "ordinary-od.khcm26");
            using (var form = Open(Path.Combine(fixtures, "five-ordinary-od.khcs")))
            {
                var od = Field<DataGridView>(form, "fiveOd");
                var through = od.Rows.Cast<DataGridViewRow>().Single(row => row.Tag is SignalFileMovement { From: 1, Kind: "T" });
                Check(!through.Cells[3].ReadOnly && !through.Cells[4].ReadOnly, "주 직진 기종점 교통량 편집 가능");
                Check(Field<ToolStripButton>(form, "betaRecordedBranches").Available, "독립 기종점 비교 버튼 표시");
                through.Cells[3].Value = "245";
                Field<DataGridView>(form, "fiveVolumes").Rows[0].Cells[3].Value = "95";
                form.GetType().GetField("path", Members)!.SetValue(form, ordinaryOd);
                Command(form, "저장");
            }
            using (var form = Open(ordinaryOd))
            {
                var input = Read(form);
                var exchanged = Path.ChangeExtension(ordinaryOd, "khcs");
                SignalFiles.WriteOfficial(exchanged, input);
                var reopened = SignalFiles.Read(exchanged);
                Check(reopened.Approaches[0].Through.Cars == 95 && reopened.FiveLegGeometry!.Movements.Any(
                    move => move is { From: 1, Kind: "T", Cars: 245, Heavy: 6 }), "집계와 기종점 편집을 각각 보존");
                Command(form, "KHCS 기종점 반영 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "독립 기종점으로 분석 결과 표시");
            }
            Console.WriteLine("Ordinary OD and aggregate volume editing and exchange passed");

            var editedOd = Path.Combine(folder.FullName, "edited-od.khcm26");
            using (var form = Open(Path.Combine(fixtures, "different-green-shared.khcs")))
            {
                var grid = Field<DataGridView>(form, "fiveOd");
                var left = grid.Rows.Cast<DataGridViewRow>().Single(row => row.Tag is SignalFileMovement { From: 1, Kind: "TL" });
                var right = grid.Rows.Cast<DataGridViewRow>().Single(row => row.Tag is SignalFileMovement { From: 1, Kind: "TR" });
                Check(left.Cells[0].ReadOnly && !left.Cells[3].ReadOnly && left.Cells[5].ReadOnly, "기종점 식별·사용 표시와 수정 가능한 분기 수요");
                left.Cells[3].Value = left.Cells[4].Value = right.Cells[3].Value = "0";
                Check(!Field<ToolStripButton>(form, "betaRecordedBranches").Available, "기종점 분기 수요 0에서 비교 버튼 숨김");
                left.Cells[3].Value = "75";
                left.Cells[4].Value = "10";
                Check(Field<ToolStripButton>(form, "betaRecordedBranches").Available, "분기 수요 수정 후 비교 버튼 표시");
                form.GetType().GetField("path", Members)!.SetValue(form, editedOd);
                Command(form, "저장");
            }
            using (var form = Open(editedOd))
            {
                var input = Read(form);
                Check(input.Approaches[0].Through.Cars == 90 && input.FiveLegGeometry!.Movements.Any(move =>
                    move is { From: 1, Kind: "TL", Cars: 75, Heavy: 10 }), "분기 수요 변경과 집계 교통량 보존");
                Command(form, "KHCS 기종점 반영 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "수정된 기종점으로 분석 결과 표시");
                var result = SignalAnalysis.CalculateKhcsRecordedBranchComparison(input);
                Near(result.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == "THLOG").Demand, 93, "수정된 기종점 보정교통량");
                var exchanged = Path.Combine(folder.FullName, "edited-od.khcs");
                SignalFiles.WriteOfficial(exchanged, input);
                Check(SignalFiles.Read(exchanged).FiveLegGeometry!.Movements.Any(move => move is { From: 1, Kind: "TR", Cars: 0 }),
                    "제외한 분기 수요의 KHCS 파일 교환");
            }
            Console.WriteLine("Six-leg recorded OD volume edit, save, reopen, comparison and export passed");

            var createdOd = Path.Combine(folder.FullName, "created-od.khcm26");
            using (var form = Open(Path.Combine(fixtures, "five.khcs")))
            {
                Command(form, "새 6지 분석");
                var grid = Field<DataGridView>(form, "fiveOd");
                var page = (TabPage)grid.Parent!;
                ((TabControl)page.Parent!).SelectedTab = page;
                Check(grid.Rows.Count == 0, "새 교차로에서 빈 기종점 입력 시작");
                var traffic = Field<DataGridView>(form, "fiveVolumes");
                traffic.Rows[0].Cells[3].Value = "90";
                Button(form, "기종점 행 추가");
                Check(grid.Rows.Count == 30 && grid.Rows.Cast<DataGridViewRow>().Any(row =>
                    row.Tag is SignalFileMovement { From: 1, Kind: "T", Cars: 90 }), "새 6지 교차로의 기종점 행과 초기 집계값");
                var right = grid.Rows.Cast<DataGridViewRow>().Single(row => row.Tag is SignalFileMovement { From: 1, Kind: "TR" });
                right.Cells[3].Value = "25";
                right.Cells[4].Value = "5";
                var phases = Field<DataGridView>(form, "fivePhases");
                phases.Rows[0].Cells[7].Value = "5";
                phases.Rows[0].Cells[8].Value = "15";
                form.GetType().GetField("path", Members)!.SetValue(form, createdOd);
                Command(form, "저장");
            }
            using (var form = Open(createdOd))
            {
                var input = Read(form);
                Check(input.FiveLegGeometry!.Movements.Any(move => move is { From: 1, Kind: "TR", Cars: 25, Heavy: 5 }) &&
                    input.Approaches[0].Through.Cars == 90, "새 분기 기종점과 집계 교통량 저장·재열기");
                Command(form, "KHCS 기종점 반영 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "새 기종점 비교 결과 표시");
                var result = SignalAnalysis.CalculateKhcsRecordedBranchComparison(input);
                Near(result.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == "THROG").Demand, 34, "새 기종점 보정교통량");

                var roads = Field<DataGridView>(form, "fiveRoads");
                roads.Rows[3].Cells[2].Value = "8시";
                roads.Rows[4].Cells[2].Value = "6시";
                var grid = Field<DataGridView>(form, "fiveOd");
                var oldExit = grid.Rows.Cast<DataGridViewRow>().Single(row => row.Tag is SignalFileMovement { From: 1, To: 5, Kind: "TR" });
                Check((string?)oldExit.Cells[1].Value == "갈래 5 · 6시", "변경한 갈래 방위를 기종점에 표시");
                var page = (TabPage)grid.Parent!;
                var sections = (TabControl)page.Parent!;
                Field<TabControl>(form, "tabs").SelectedTab = (TabPage)sections.Parent!;
                sections.SelectedTab = page;
                Button(form, "기종점 행 추가");
                var newExit = grid.Rows.Cast<DataGridViewRow>().Single(row => row.Tag is SignalFileMovement { From: 1, To: 4, Kind: "TR" });
                Check((string?)newExit.Cells[3].Value == "0" && (string?)oldExit.Cells[3].Value == "25", "새 진출로 추가와 기존 교통량 보존");
                Button(form, "기종점 행 추가");
                var changed = Read(form);
                Check(changed.FiveLegGeometry!.Movements.Count(move => move is { From: 1, To: 4, Kind: "TR" }) == 1, "기종점 반복 갱신 시 중복 방지");
                var exchange = Path.Combine(folder.FullName, "changed-exit.khcs");
                File.WriteAllText(exchange, "existing export");
                try
                {
                    SignalFiles.WriteOfficial(exchange, changed);
                    throw new InvalidOperationException("현재 진출로와 다른 분기 교통량이 있는 파일을 내보냈습니다.");
                }
                catch (InvalidDataException error)
                {
                    Check(error.Message.Contains("분기 수요") && File.ReadAllText(exchange) == "existing export", "기종점 불일치 안내와 기존 파일 보존");
                }
                oldExit.Cells[3].Value = oldExit.Cells[4].Value = "0";
                newExit.Cells[3].Value = "25";
                newExit.Cells[4].Value = "5";
                SignalFiles.WriteOfficial(exchange, Read(form));
                var exchanged = SignalFiles.Read(exchange);
                Check(exchanged.FiveLegGeometry!.Movements.Any(move => move is { From: 1, To: 4, Kind: "TR", Cars: 25, Heavy: 5 }),
                    "새 진출로에 확인 후 입력한 교통량 교환");
                Near(SignalAnalysis.CalculateKhcsRecordedBranchComparison(exchanged).ImportedMovementResults!
                    .Single(row => row.ApproachId == 1 && row.Code == "THROG").Demand, 34, "변경한 진출로의 보정교통량");
            }
            Console.WriteLine("New six-leg OD generation, entry, save, reopen and comparison passed");

            using (var form = Open(Path.Combine(fixtures, "beta-od-multi-mixed.khcs")))
            {
                var original = Read(form).FiveLegGeometry!.Branches.ToArray();
                Command(form, "KHCS 기종점 반영 비교");
                var results = Field<List<string[]>>(form, "csv");
                Check(results.Any(row => row.Contains("좌측 분기 직진") && row.Contains("193.3")) &&
                    results.Any(row => row.Contains("우측 분기 직진") && row.Contains("260.0")), "6지 복수 직진 차로 분기 용량");
                Check(Read(form).FiveLegGeometry!.Branches.SequenceEqual(original), "기종점 반영 비교 후 입력 차로 표기 보존");
            }
            Console.WriteLine("Six-leg multi-lane recorded-branch comparison passed");

            using (var form = Open(Path.Combine(fixtures, "beta-queue-unassigned.khcs")))
            {
                Check(Read(form).Approaches[0].UnassignedInitialQueue == 7 &&
                    Read(form).Approaches[0].Lanes.All(lane => lane.Queue == 0), "6지 접근로 합계 그대로 열기");
                Command(form, "KHCS 베타 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "6지 접근로 초기대기 베타 비교 화면");
                var results = Field<List<string[]>>(form, "csv");
                Check(results.Any(row => row.Contains("좌측 분기 직진") && row.Contains("92.7")), "6지 접근로 초기대기 분기 지체");
            }
            Console.WriteLine("Six-leg unassigned queue beta comparison passed");

            using (var form = Open(Path.Combine(fixtures, "beta-od-combined-unassigned.khcs")))
            {
                Check(Read(form).Approaches[0] is { GreenArrival: .4, UnassignedInitialQueue: 7 }, "6지 기종점·도착률·초기대기 입력");
                Command(form, "KHCS 기종점 반영 비교");
                var results = Field<List<string[]>>(form, "csv");
                Check(results.Any(row => row.Contains("71.3") && row.Contains("E")) &&
                    results.Any(row => row.Contains("좌측 분기 직진") && row.Contains("110.4")), "6지 복합 조건 기종점 반영 결과");
                Check(Read(form).Approaches[0] is { GreenArrival: .4, UnassignedInitialQueue: 7 }, "기종점 비교 후 도착률·초기대기 보존");
            }
            Console.WriteLine("Six-leg recorded branches with arrival and queue comparison passed");

            using (var form = Open(Path.Combine(fixtures, "branch-phase-standalone.khcs")))
            {
                SelectPhaseTab(form);
                var phases = Field<DataGridView>(form, "fivePhases");
                Check(phases.Rows.Count == 7 && (string)phases[9, 6].Value == "직진(좌) 전용" &&
                    string.IsNullOrEmpty((string)phases[5, 0].Value), "6지 KHCS 분기 전용 현시와 본 현시 표시");
                Command(form, "KHCS 기종점 반영 비교");
                var results = Field<List<string[]>>(form, "csv");
                Check(results.Any(row => row.Contains("81.6") && row.Contains("E")) &&
                    results.Any(row => row.Contains("좌측 분기 직진") && row.Contains("524.8")), "6지 분기 전용 현시 비교 결과");
            }
            Console.WriteLine("Six-leg separate branch phase KHCS open and comparison passed");

            using (var form = Open(Path.Combine(fixtures, "branch-phase-concurrent-standalone.khcs")))
            {
                SelectPhaseTab(form);
                var phases = Field<DataGridView>(form, "fivePhases");
                Check(phases.Rows.Count == 7 && (string)phases[9, 6].Value == "직진(좌) 전용" &&
                    (string)phases[10, 6].Value == "접근로 4" && (string)phases[11, 6].Value == "직진(좌) 전용",
                    "6지 동시 분기 현시와 두 접근로 표시");
                Command(form, "KHCS 기종점 반영 비교");
                var results = Field<List<string[]>>(form, "csv");
                Check(results.Any(row => row.Contains("82.5") && row.Contains("E")), "6지 동시 분기 KHCS 비교 지체");
            }
            Console.WriteLine("Six-leg concurrent branch phase KHCS open and comparison passed");

            using (var form = Open(Path.Combine(fixtures, "branch-phase-mixed-main1.khcs")))
            {
                SelectPhaseTab(form);
                var phases = Field<DataGridView>(form, "fivePhases");
                phases.CurrentCell = phases[9, 0];
                Check((string)phases[9, 0].Value == "본 현시" && (string)phases[10, 0].Value == "접근로 4" &&
                    Read(form).FiveLegGeometry!.Phases[0].ConcurrentBranch == new SignalBranchPhasePermission(4, SignalThroughRoutes.Left),
                    "6지 본 현시와 다른 접근로 분기의 동시 허용 화면");
                Command(form, "KHCS 기종점 반영 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("84.2") && row.Contains("E")),
                    "6지 본 현시와 동시 분기의 KHCS 비교 지체");
            }
            Console.WriteLine("Six-leg main phase with concurrent split KHCS open and comparison passed");

            var partialPath = Path.Combine(folder.FullName, "partial-concurrent.khcm26");
            using (var form = Open(Path.Combine(fixtures, "branch-phase-partial-repeated.khcs")))
            {
                SelectPhaseTab(form);
                var phases = Field<DataGridView>(form, "fivePhases");
                Check((string)phases[12, 0].Value == "0 / 15" && (string)phases[13, 0].Value == "6 / 9", "동시 분기 일부 녹색 화면");
                phases[12, 0].Value = "1 / 15";
                phases[13, 0].Value = "5 / 9";
                form.GetType().GetField("path", Members)!.SetValue(form, partialPath);
                Command(form, "저장");
            }
            using (var form = Open(partialPath))
            {
                Check(Read(form).Stages[0].ConcurrentLeftWindows?.SequenceEqual([new(1, 5), new(15, 9)]) == true,
                    "동시 분기 일부 녹색 편집·저장·재열기");
                Command(form, "KHCS 기종점 반영 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "동시 분기 일부 녹색 베타 비교");
            }
            Console.WriteLine("Six-leg concurrent partial greens edit, save, reopen and comparison passed");

            var coordinated = Path.Combine(folder.FullName, "six-arrival.khcm26");
            using (var form = Open(Path.Combine(fixtures, "beta-arrival-middle.khcs")))
            {
                Check(Read(form).Approaches[0].GreenArrival == .4, "6지 녹색신호 도착률 가져오기");
                Command(form, "KHCS 베타 비교");
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("67.2") && row.Contains("D")), "6지 연동 비교 결과");
                Field<DataGridView>(form, "fiveRoads")[9, 0].Value = "0.45";
                form.GetType().GetField("path", Members)!.SetValue(form, coordinated);
                Command(form, "저장");
            }
            using (var form = Open(coordinated))
            {
                Check(Read(form).Approaches[0].GreenArrival == .45, "6지 편집 도착률 저장·재열기");
                Command(form, "KHCS 베타 비교");
                Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "6지 연동 비교 화면");
                Field<DataGridView>(form, "fiveRoads")[10, 0].Value = "1.4";
                Command(form, "저장");
                Run(form);
                var resultRows = Field<List<string[]>>(form, "csv");
                Check(resultRows.Any(row => row.Contains("상류 포화도 직접 입력")) &&
                    resultRows.Any(row => row.Length == 3 && row[1] == "1.4" && row[2] == "1"), "6지 직접 상류 포화도 입력·적용값 표");
            }
            Console.WriteLine("Six-leg green-arrival edit, save, reopen and beta comparison passed");
            using (var form = Open(coordinated))
            {
                Check(Read(form).Approaches[0].UpstreamSaturation == 1.4, "6지 상류 포화도 직접 입력 저장·재열기");
                Run(form);
            }
            Console.WriteLine("Six-leg direct upstream saturation edit, save, reopen and analysis passed");

            var project = Path.Combine(folder.FullName, "concurrent.khcm26");
            using (var form = Open(Path.Combine(fixtures, "six.khcs")))
            {
                Near(SignalAnalysis.Calculate(Read(form)).Delay, 70.07039816743071, "6지 KHCS 열기");
                SelectPhaseTab(form);
                var roads = Field<DataGridView>(form, "fiveRoads");
                var lanes = Field<DataGridView>(form, "fiveLanes");
                var volumes = Field<DataGridView>(form, "fiveVolumes");
                var phases = Field<DataGridView>(form, "fivePhases");

                void EnableLeftBranch(int approachIndex, int cars, int heavy)
                {
                    var throughLane = lanes.Rows[3 * approachIndex + 1];
                    throughLane.Cells[4].Value = true;
                    var volume = volumes.Rows[approachIndex];
                    volume.Cells[3].Value = "0";
                    volume.Cells[4].Value = "0";
                    volume.Cells[7].Value = true;
                    volume.Cells[8].Value = cars;
                    volume.Cells[9].Value = heavy;
                }

                roads.Rows[0].Cells[3].Value = "0.92";
                roads.Rows[0].Cells[4].Value = "2";
                lanes.Rows[1].Cells[3].Value = "2.9";
                EnableLeftBranch(0, 40, 2);
                EnableLeftBranch(3, 60, 3);
                phases.Rows[0].Cells[5].Value = "6";
                phases.Rows[0].Cells[6].Value = "18";
                var exchange = Path.Combine(folder.FullName, "direct-branch.khcs");
                SignalFiles.WriteOfficial(exchange, Read(form));
                var exchanged = SignalFiles.Read(exchange);
                Check(exchanged.FiveLegGeometry!.Movements.Any(move => move.From == 1 && move.Kind == "TL" && move.Cars == 40 && move.Heavy == 2) &&
                    exchanged.Stages[0].ThroughLeftWindow == new SignalBranchWindow(6, 18), "6지 화면에서 직접 입력한 분기 수요와 녹색의 KHCS 저장");

                phases.CurrentCell = phases[1, 5];
                Button(form, "별도 현시 추가");
                Check(phases.Rows.Count == 7, "분기 전용 현시 추가");
                phases.Rows[6].Cells[1].Value = "접근로 1";
                phases.Rows[6].Cells[10].Value = "접근로 4";
                phases.Rows[6].Cells[11].Value = "직진(좌) 전용";
                phases.CurrentCell = phases[9, 6];
                AssertPreview(form);
                Button(form, "별도 현시 추가");
                Check(phases.Rows.Count == 8, "같은 분기의 복수 현시");
                Button(form, "별도 현시 삭제");
                Check(phases.Rows.Count == 7, "분기 전용 현시 삭제");
                phases.CurrentCell = phases[9, 6];
                Button(form, "별도 현시 추가");
                form.GetType().GetField("path", Members)!.SetValue(form, project);
                Command(form, "저장");
                Check(File.Exists(project), "저장 명령 파일 작성");
            }
            using (var form = Open(project))
            {
                var input = Read(form);
                Check(input.FiveLegGeometry!.Phases[6].ConcurrentBranch == new SignalBranchPhasePermission(4, SignalThroughRoutes.Left),
                    "동시 분기 재열기");
                Check(input is { Cycle: 234 } && input.Stages[0].ThroughLeftWindow == new SignalBranchWindow(6, 18) &&
                    input.Approaches[0] is { Phf: .92, Grade: 2, BranchDemand.Left.Cars: 40, BranchDemand.Left.Heavy: 2 } &&
                    input.Approaches[0].Lanes[1].Width == 2.9, "입력과 복수 녹색의 저장·재열기");
                var result = SignalAnalysis.Calculate(input);
                var first = result.Approaches[0].Groups.Single(g => g.ThroughRoutes == SignalThroughRoutes.Left);
                var fourth = result.Approaches[3].Groups.Single(g => g.ThroughRoutes == SignalThroughRoutes.Left);
                Near(first.Green, 47.1, "본 현시 안 녹색과 두 전용 현시");
                Near(fourth.Green, 14.7, "동시 분기의 유효 녹색");
                Near(first.Capacity, 2200 * .965 * .976 * 47.1 / 234, "분기 용량");
                Near(fourth.Capacity, 2200 * 14.7 / 234, "동시 분기 용량");
                SelectPhaseTab(form);
                var phases = Field<DataGridView>(form, "fivePhases");
                phases.CurrentCell = phases[9, 6];
                AssertPreview(form);
                Run(form);
                Check(Field<List<string[]>>(form, "csv").Any(row => row.Contains("좌측 분기 직진")), "분기 결과 표");
                Command(form, "새 6지 분석");
                Check(Read(form).FiveLegGeometry is { Legs.Count: 6, Movements.Count: 0 }, "6지 새 분석");
            }
            Console.WriteLine("Six-leg KHCS open, edit lanes and flows, add/remove phases, concurrent branch preview, save, reopen, analyze, create passed");
        }
        finally { folder.Delete(true); }
    }

    private static void VerifyNativeWindowsHost()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.X64 ||
            RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException("이 검증에는 실제 Windows x64 실행 환경이 필요합니다.");

        var ntdll = NativeLibrary.Load("ntdll.dll");
        try
        {
            if (NativeLibrary.TryGetExport(ntdll, "wine_get_version", out _))
                throw new PlatformNotSupportedException("Wine 실행 결과는 실제 Windows x64 검증에 포함하지 않습니다.");
        }
        finally { NativeLibrary.Free(ntdll); }
        Console.WriteLine($"Native Windows x64 · {RuntimeInformation.OSDescription} · process {RuntimeInformation.ProcessArchitecture}");
    }

    private static void AssertPreview(Form form)
    {
        var preview = form.GetType().GetMethod("FiveBranchPreview", Members)!;
        bool Highlight(SignalDirection direction, int lane) => (bool)preview.Invoke(form, [direction, lane])!;
        Check(Highlight(SignalDirection.Southbound, 1) && Highlight(SignalDirection.Northbound, 1) &&
            !Highlight(SignalDirection.Southbound, 0) && !Highlight(SignalDirection.ExitClock2, 1), "동시 분기 삽도의 강조 차로");
        var sketch = Field<Control>(form, "fivePhaseSketch");
        Check(sketch.Width >= 410 && sketch.Height >= 170, "현시 삽도 표시 크기");
        using var bitmap = new Bitmap(sketch.Width, sketch.Height);
        sketch.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
    }

    private static void SelectPhaseTab(Form form)
    {
        var phases = Field<DataGridView>(form, "fivePhases");
        var phasePage = (TabPage)phases.Parent!;
        var sections = (TabControl)phasePage.Parent!;
        Field<TabControl>(form, "tabs").SelectedTab = (TabPage)sections.Parent!;
        sections.SelectedTab = phasePage;
        Application.DoEvents();
    }

    private static void GuideDialog(Form form, Action<Form> inspect)
    {
        var guideTab = Controls(form).OfType<TabPage>().Single(page => page.Text == "차로별 유도선");
        var sections = (TabControl)guideTab.Parent!;
        Field<TabControl>(form, "tabs").SelectedTab = (TabPage)sections.Parent!;
        sections.SelectedTab = guideTab;
        Application.DoEvents();
        Exception? failure = null;
        form.BeginInvoke(new Action(() =>
        {
            var dialog = Application.OpenForms.Cast<Form>().Single(window => window.Text == "차로별 유도선");
            try { inspect(dialog); }
            catch (Exception error)
            {
                failure = error;
                dialog.DialogResult = DialogResult.Cancel;
            }
        }));
        Button(form, "도면에서 유도선 편집");
        if (failure is not null) throw new InvalidOperationException("차로별 유도선 화면", failure);
    }

    private static void Run(Form form)
    {
        Command(form, "분석 실행");
        Check(Field<TabControl>(form, "tabs").SelectedTab?.Text == "분석 결과", "분석 결과 화면 전환");
    }

    private static T Field<T>(Form form, string name) => (T)form.GetType().GetField(name, Members)!.GetValue(form)!;
    private static SignalInput Read(Form form) => (SignalInput)form.GetType().GetMethod("ReadInput", Members)!.Invoke(form, null)!;

    private static IEnumerable<Control> Controls(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(child => Controls(child).Prepend(child));

    private static void Button(Form form, string label) => Controls(form).OfType<Button>().Single(button => button.Text == label).PerformClick();
    private static void Command(Form form, string label) => Controls(form).OfType<ToolStrip>()
        .SelectMany(strip => strip.Items.Cast<ToolStripItem>()).Single(item => item.Text == label).PerformClick();

    private static void TimingDialog(Form form, Action<Form> inspect, string mode = "KHCS 베타 고정 주기")
    {
        var strip = Controls(form).OfType<ToolStrip>().SelectMany(tool => tool.Items.OfType<ToolStripDropDownButton>())
            .Single(button => button.Text == "신호 최적화");
        Exception? failure = null;
        form.BeginInvoke(new Action(() =>
        {
            var dialog = Application.OpenForms.Cast<Form>().Single(window => window.Text == $"신호 최적화 · {mode}");
            try { inspect(dialog); }
            catch (Exception error)
            {
                failure = error;
                dialog.DialogResult = DialogResult.Cancel;
            }
        }));
        strip.DropDownItems.Cast<ToolStripItem>().Single(item => item.Text == mode).PerformClick();
        if (failure is not null) throw new InvalidOperationException("KHCS 고정 주기 최적화 화면", failure);
    }

    private static void Near(double? actual, double expected, string operation) =>
        Check(actual is double value && Math.Abs(value - expected) < 1e-9, $"{operation} ({actual} / {expected})");

    private static void Check(bool condition, string operation)
    {
        if (!condition) throw new InvalidOperationException(operation);
    }
}
