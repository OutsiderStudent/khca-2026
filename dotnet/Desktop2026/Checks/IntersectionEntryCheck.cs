using System.Reflection;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class IntersectionEntryCheck
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    internal static void Run(string folder, Action<bool, string> require)
    {
        using var windows = new AnalysisWindows();
        windows.ShowRoundabout();
        var workspace = (WorkspaceWindow)windows.MainForm!;
        var roundabout = workspace.ActiveAnalysis!;
        Application.DoEvents();
        var firstStrip = Field<LaneRoadStrip>(roundabout, "laneStrip");
        var firstCard = DesktopTheme.Descendants(roundabout).OfType<RoundedGroupBox>()
            .Single(card => card.AccessibleName == "차로 구성");
        require(Field<TabControl>(roundabout, "approachTabs").SelectedIndex == 0 &&
            firstCard.Visible && firstCard.Width > 0 && firstCard.Height > 0 &&
            firstStrip.Visible && firstStrip.Width > 0 && firstStrip.Height > 0, "첫 도구 회전교차로 SB 차로 구성");
        CheckLaneCard(roundabout);
        CheckEmpty(roundabout);
        CheckVolume(roundabout, "traffic");

        windows.ShowUnsignalized();
        var junction = workspace.ActiveAnalysis!;
        CheckLaneCard(junction);
        var volumes = Field<VolumeEntryGrid>(junction, "approachVolumes");
        var tabs = Field<TabControl>(junction, "approachTabs");
        Reveal(volumes);
        foreach (var origin in new[] { Approach.North, Approach.East, Approach.South, Approach.West })
        {
            tabs.SelectedTab = tabs.TabPages.Cast<TabPage>().Single(page => Equals(page.Tag, origin));
            volumes.Focus();
            volumes.CurrentCell = volumes[0, 0];
            foreach (var value in new[] { 50, 200, origin == Approach.South ? 45 : 55 })
            {
                require(volumes.BeginEdit(true) || volumes.IsCurrentCellInEditMode, "비신호 소형 행 편집");
                ((TextBox)volumes.EditingControl!).Text = value.ToString();
                typeof(VolumeEntryGrid).GetMethod("ProcessDialogKey", Private)!.Invoke(volumes,
                    [volumes.CurrentCell!.ColumnIndex == 2 ? Keys.Enter : Keys.Tab]);
            }
        }
        require(workspace.AnalyzeForExport(junction) != null &&
            typeof(UnsignalizedWindow).GetField("result", Private)!.GetValue(junction) is UnsignalizedResult { Observed: 1210 },
            "SB→WB→NB→EB 소형 입력 후 NB 우회전 45 포함 1,210대");
        var drawing = DesktopTheme.Descendants(junction).OfType<IntersectionPlan>().First();
        Reveal(drawing);
        drawing.Refresh();
        require(drawing.PaintFailures == 0 && DesktopTheme.Descendants(drawing).OfType<SignalPlanSketch>().Single().PaintFailures == 0,
            "비신호 교통량 입력·분석 후 입력 도면 다시 그리기");

        CheckVolume(junction, "approachVolumes");
        windows.ShowSignal();
        CheckLaneCard(workspace.ActiveAnalysis!);
        var blank = SignalExamples.FourLegBlank();
        var badFile = Path.Combine(folder, "현시오류-신호.khca26");
        SignalFiles.Write(badFile, blank with
        {
            Stages = blank.Stages.Select(stage => stage with { Green = 0, MinimumGreen = 0 }).ToArray()
        });
        windows.ShowSignal(badFile);
        var invalid = workspace.ActiveAnalysis!;
        var failures = new List<string>();
        require(workspace.PrepareAllSheets([invalid], failures).Count == 0 && failures.Count == 1 &&
            failures[0].Contains("신호교차로") && failures[0].Contains("녹색"),
            "신호 새 분석의 현시 오류는 모두 내보내기 실패 목록에 이름과 이유 표시");
        var file = Path.Combine(folder, "교통량-신호.khca26");
        SignalFiles.Write(file, blank);
        windows.ShowSignal(file);
        var signal = workspace.ActiveAnalysis!;
        CheckEmpty(signal);
        CheckVolume(signal, "volumeMatrix");
        CheckClosingResults(folder, require);

        void CheckEmpty(Form form)
        {
            var previous = AppMessage.Automatic;
            var messages = new List<string>();
            AnalysisSheet? sheet;
            try
            {
                AppMessage.Automatic = (text, buttons) =>
                {
                    messages.Add(text.ReplaceLineEndings(" "));
                    return previous?.Invoke(text, buttons) ?? DialogResult.OK;
                };
                sheet = workspace.AnalyzeForExport(form);
            }
            finally { AppMessage.Automatic = previous; }
            require(sheet != null, $"{form.Text} AnalyzeForExport null={sheet is null} · 입력 검증 {string.Join(" / ", messages)}");
            var metrics = AnalysisPresentation.Get(form)!.Metrics;
            require(metrics.Any(metric => metric.Label == "서비스수준" && metric.Value == "미산정") &&
                metrics.Any(metric => metric.Label.Contains("지체") && metric.Value == "미산정"),
                $"{form.Text} 교통량 0 서비스수준·지체 미산정");
        }

        void CheckLaneCard(Form form)
        {
            var strip = Field<LaneRoadStrip>(form, form is UnsignalizedWindow ? "approachStrip" : "laneStrip");
            Reveal(strip);
            if (form is SignalWindow)
            {
                // 새 신호 분석은 차로가 없어 노면 영역이 접혀 있을 수 있다.
                var card = strip.Parent;
                while (card != null && card is not RoundedGroupBox) card = card.Parent;
                require(card is { Visible: true, Width: > 0, Height: > 0 } &&
                    DesktopTheme.Descendants(card).OfType<Label>().Any(label =>
                        label.AccessibleName == "현재 차로 수" && label.Visible && label.Text == "0"),
                    "신호교차로 새 분석 차로 구성 카드 표시 및 차로 수 0");
                return;
            }
            require(strip.Visible && strip.Width > 0 && strip.Height > 0, $"{form.Text} 새 분석 차로 구성 표시");
            if (form is not RoundaboutWindow) return;
            using var image = new Bitmap(strip.Width, strip.Height);
            strip.DrawToBitmap(image, strip.ClientRectangle);
            require(image.GetPixel(0, 0).ToArgb() == (DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window).ToArgb(),
                "회전 차로 그림 여백의 카드 배경색");
        }

        void CheckVolume(Form form, string field)
        {
            var grid = Field<VolumeEntryGrid>(form, field);
            Reveal(grid);
            var approaches = Field<TabControl>(form, form is SignalWindow ? "trafficDirections" : "approachTabs");
            var start = approaches.SelectedIndex;
            var last = grid.ColumnCount - 1;
            var bottom = grid.RowCount - 1;
            void EnterValue(string value)
            {
                grid.Focus();
                grid.CurrentCell = grid[last, bottom];
                require(grid.BeginEdit(true) || grid.IsCurrentCellInEditMode, $"{form.Text} 마지막 칸 편집");
                ((TextBox)grid.EditingControl!).Text = value;
            }
            bool Stored(int value) => Convert.ToDouble(grid[last, bottom].Value) == value;
            EnterValue("2");
            typeof(VolumeEntryGrid).GetMethod("ProcessDialogKey", Private)!.Invoke(grid, [Keys.Enter]);
            require(!grid.IsCurrentCellInEditMode && Stored(2), $"{form.Text} 마지막 칸 Enter");
            EnterValue("10");
            approaches.SelectedIndex = (start + 1) % approaches.TabCount;
            approaches.SelectedIndex = start;
            require(Stored(10), $"{form.Text} 접근로 복귀 후 교통량 유지");
            EnterValue("12");
            require(workspace.AnalyzeForExport(form) != null, $"{form.Text} 마지막 칸 편집 중 분석 실행");
            Reveal(grid);
            approaches.SelectedIndex = (start + 1) % approaches.TabCount;
            approaches.SelectedIndex = start;
            require(Stored(12), $"{form.Text} 분석 후 마지막 칸 유지");
        }
    }

    private static void CheckClosingResults(string folder, Action<bool, string> require)
    {
        using var context = new AnalysisWindows();
        context.Start(null);
        using var host = (WorkspaceWindow)context.MainForm!;
        var panel = Field<ResultSidebar>(host, "sidebar");
        var signal = Path.Combine(folder, "닫기-신호.khca26");
        var stop = Path.Combine(folder, "닫기-비신호.khca26");
        var circle = Path.Combine(folder, "닫기-회전.khca26");
        // 두 갈래 Protected 예제에는 직진 진출로가 없어 화면 입력 검증에서 거부된다.
        SignalFiles.Write(signal, SignalExamples.ManualIntersection());
        UnsignalizedFiles.Write(stop, UnsignalizedExamples.Load(1));
        RoundaboutFiles.Write(circle, RoundaboutExamples.Load(1));

        void AnalyzeAndClose(Action open)
        {
            open();
            var form = host.ActiveAnalysis!;
            var previous = AppMessage.Automatic;
            var messages = new List<string>();
            AnalysisSheet? sheet;
            try
            {
                AppMessage.Automatic = (text, buttons) =>
                {
                    messages.Add(text.ReplaceLineEndings(" "));
                    return previous?.Invoke(text, buttons) ?? DialogResult.OK;
                };
                sheet = host.AnalyzeForExport(form);
            }
            finally { AppMessage.Automatic = previous; }
            var tool = typeof(WorkspaceWindow).GetField("currentTool", Private)!.GetValue(host);
            var state = AnalysisPresentation.Get(form);
            var result = state is null ? default : panel.InspectResult(state);
            var info = $"{form.Text} currentTool={tool}, ActiveAnalysis={host.ActiveAnalysis?.Text}, " +
                $"AnalyzeForExport null={sheet is null}, 입력 안내={string.Join(" / ", messages)}, " +
                $"Grade={state?.Grade}, Metrics={string.Join(", ", state?.Metrics ?? [])}, Basis={state?.Basis}, " +
                $"hasGradeState={result.HasGrade}, lastMetrics 일치={result.SameMetrics}, 행={result.Rows}, 카드={result.Details}";
            require(sheet != null, $"분석 반환값 · {info}");
            require(state != null, $"결과 상태 · {info}");
            require(tool as Type == form.GetType() && host.ActiveAnalysis == form, $"현재 도구와 탭 · {info}");
            require(result.HasGrade, $"등급 표시 · {info}");
            require(result.SameMetrics, $"지표 갱신 · {info}");
            require(result.Rows > 0, $"지표 행 · {info}");
            require(result.MatchingCard, $"활성 카드 등급과 지표 · {info}");
            form.Close();
            Application.DoEvents();
            require(host.ActiveAnalysis is null && panel.IsResultEmpty, "마지막 탭을 닫으면 오른쪽 결과 초기화");
        }

        context.ShowSignal(signal);
        AnalyzeAndClose(() => context.ShowRoundabout(circle));
        require(host.FindDocument(signal) != null, "회전 탭을 닫아도 신호 탭 유지");
        AnalyzeAndClose(() => context.ShowSignal(signal));
        foreach (Action open in new Action[] { () => context.ShowSignal(signal),
                     () => context.ShowUnsignalized(stop), () => context.ShowRoundabout(circle) })
        {
            AnalyzeAndClose(open);
            AnalyzeAndClose(open);
        }
    }

    private static T Field<T>(Form form, string name) where T : Control =>
        (T)form.GetType().GetField(name, Private)!.GetValue(form)!;

    private static void Reveal(Control control)
    {
        var pages = new Stack<TabPage>();
        for (var node = control.Parent; node != null; node = node.Parent)
            if (node is TabPage page) pages.Push(page);
        foreach (var page in pages) ((TabControl)page.Parent!).SelectedTab = page;
        Application.DoEvents();
    }
}
