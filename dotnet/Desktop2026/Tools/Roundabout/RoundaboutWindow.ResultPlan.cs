using System.Text.RegularExpressions;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private RoundaboutPlan resultPlan = null!;
    private bool resultPlanCurrent;
    private Action? refreshResultPlan;
    private readonly Panel resultScroll = new ResultScrollPanel() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly TableLayoutPanel resultContent = InputStack();
    private readonly List<(DataGridView Grid, string[] Keys, ResultRow[] Rows)> resultTables = [];
    private Control resultPlanCard = null!;
    private KeyFigures? keyFigures;
    private DataGridView? approachResults;
    private bool resultFolded;

    private sealed record ResultRow(int? Approach, RoundaboutLaneResult? Lane, string[] Cells);

    private Control BuildResultPlan()
    {
        var view = Choice(["서비스수준", "평균제어지체", "포화도", "보정 교통량"]);
        view.Width = 176;
        view.AccessibleName = "도면 결과 표시";
        view.SelectedIndex = 0;
        var displayedMetric = view.SelectedIndex;
        resultPlan = new RoundaboutPlan(PlanLegs,
            () => circulation.SelectedIndex == 0 ? (kind.SelectedIndex == 2 ? 2 : 1) : circulation.SelectedIndex,
            () => kind.SelectedIndex == 0,
            () => resultPlanCurrent ? approachResults?.CurrentRow?.Index : null)
        {
            AccessibleName = "회전교차로 분석 결과 도면", Dock = DockStyle.Top,
            PlanHint = "",
        };
        RoundaboutApproachResult? Value(int index) =>
            resultPlanCurrent && evaluated is { } result && index < result.Approaches.Count ? result.Approaches[index] : null;
        resultPlan.BadgeValue = index =>
        {
            if (Value(index) is not { } approach) return null;
            if (approach.Lanes.Count == 0) return "진출 전용";
            if (evaluated?.Volume == 0 && displayedMetric is 0 or 1) return "미산정";
            return displayedMetric switch
            {
                0 => approach.Los,
                1 => $"{Delay(approach.Delay)} 초/대",
                2 => ResultNumber.Format(approach.Saturation, 3, ResultMeasure.LowerInclusive),
                3 => $"{Show(ResultLanes(approach).Sum(lane => lane.Demand))} pcph",
                _ => null,
            };
        };
        resultPlan.BadgeFill = index => displayedMetric == 0 && evaluated?.Volume > 0 ? DesktopTheme.GradeColor(Value(index)?.Los) : null;
        MotionClock? resultScrollMotion = null;
        var scrollFrom = 0;
        var scrollTo = 0;
        var smoothScroll = false;
        void ScrollFrame()
        {
            if (!smoothScroll) return;
            var progress = resultScrollMotion!.At(MotionClock.Normal, 0, MotionClock.Out);
            resultScroll.AutoScrollPosition = new Point(-resultScroll.AutoScrollPosition.X,
                scrollFrom + (int)Math.Round((scrollTo - scrollFrom) * progress));
            smoothScroll = progress < 1;
        }
        resultScroll.MouseWheel += (_, _) => smoothScroll = false;
        resultScroll.Scroll += (_, e) => { if (e.Type != ScrollEventType.EndScroll) smoothScroll = false; };
        resultScroll.Disposed += (_, _) => resultScrollMotion?.Dispose();
        resultPlan.ApproachSelected += index =>
        {
            if (approachResults is not { } grid || index >= grid.Rows.Count) return;
            smoothScroll = false;
            scrollFrom = -resultScroll.AutoScrollPosition.Y;
            grid.CurrentCell = grid.Rows[index].Cells[0];
            resultScroll.ScrollControlIntoView(grid);
            grid.Focus();
            scrollTo = -resultScroll.AutoScrollPosition.Y;
            if (MotionClock.Allowed && scrollFrom != scrollTo)
            {
                resultScrollMotion ??= new MotionClock(ScrollFrame, animateTabs: true, owner: resultScroll);
                resultScrollMotion.Start(MotionClock.Normal);
                smoothScroll = true;
                ScrollFrame();
            }
            if (grid is PresentationGrid resultGrid) resultGrid.HighlightLinkedRow(index);
        };
        var fold = new RoundedButton { Text = "도면 접기", AutoSize = true };
        var commands = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Controls = { view, fold } };
        var drawingHint = new Label { Text = "접근로를 누르면 접근로별 결과 행으로 이동합니다.",
            AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(4, 4, 4, 4) };
        var drawingClip = new Panel { Dock = DockStyle.Top, Controls = { resultPlan }, Margin = Padding.Empty };
        resultPlanCard = new RoundedGroupBox { Text = "서비스수준 도면", Dock = DockStyle.Top, AutoSize = true,
            Controls = { drawingClip, drawingHint, commands } };
        var notice = new Panel { Dock = DockStyle.Top, Height = 0, Visible = false,
            BackColor = DesktopTheme.CustomColors ? Color.FromArgb(0xFF, 0xF4, 0xE0) : SystemColors.Info };
        var icon = new PictureBox { Dock = DockStyle.Left, Width = 32, SizeMode = PictureBoxSizeMode.CenterImage,
            Image = SystemIcons.Warning.ToBitmap() };
        icon.Disposed += (_, _) => icon.Image?.Dispose();
        var rerun = new RoundedButton { Text = "다시 분석 (F5)", AccessibleName = "다시 분석 (F5)", Dock = DockStyle.Right, AutoSize = true };
        rerun.Click += (_, _) => runCommand.PerformClick();
        notice.Controls.AddRange([new Label { Text = "입력이 바뀌었습니다. F5로 다시 분석하세요",
            AccessibleName = "결과 갱신 안내", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, icon, rerun]);
        resultContent.Padding = new Padding(8);
        resultScroll.Controls.Add(resultContent);
        var page = new Panel { Dock = DockStyle.Fill, Controls = { resultScroll, notice } };
        void LayoutDrawing()
        {
            resultPlan.Height = page.ClientSize.Width < DesktopTheme.Px(this, 850) ? DesktopTheme.Px(this, 220) :
                Math.Clamp(page.ClientSize.Width / 3, DesktopTheme.Px(this, 320), DesktopTheme.Px(this, 512));
            drawingClip.Height = resultFolded ? 0 : resultPlan.Height;
            drawingClip.Visible = drawingHint.Visible = !resultFolded;
            fold.Text = resultFolded ? "도면 펼치기" : "도면 접기";
        }
        var noticeStale = false;
        var noticeFrom = 0d;
        MotionClock noticeMotion = null!;
        double NoticeFraction() => noticeFrom + ((noticeStale ? 1d : 0d) - noticeFrom) *
            noticeMotion.At(MotionClock.Normal, 0, MotionClock.Out);
        void LayoutNotice()
        {
            notice.Height = (int)Math.Round(DesktopTheme.Px(notice, 40) * NoticeFraction());
            notice.Visible = noticeStale || notice.Height > 0;
        }
        noticeMotion = new MotionClock(LayoutNotice, animateTabs: true, owner: page);
        notice.Disposed += (_, _) => noticeMotion.Dispose();

        void Update()
        {
            var stale = evaluated is not null && !resultPlanCurrent;
            if (noticeStale != stale)
            {
                noticeFrom = NoticeFraction();
                noticeStale = stale;
                noticeMotion.Start(MotionClock.Normal);
                LayoutNotice();
            }
            if (keyFigures is not null) keyFigures.PreviousResult = stale;
            resultPlan.Stale = stale;
            LayoutDrawing();
            resultPlan.Invalidate();
            foreach (var (grid, _, _) in resultTables) grid.Invalidate();
        }
        refreshResultPlan = Update;
        view.SelectedIndexChanged += (_, _) => resultPlan.TransitionBadgeValues(() => displayedMetric = view.SelectedIndex);
        fold.Click += (_, _) =>
        {
            resultFolded = !resultFolded;
            LayoutDrawing();
        };
        page.SizeChanged += (_, _) => Update();
        edits.Changed += () =>
        {
            if (!resultPlanCurrent) return;
            resultPlanCurrent = false;
            Update();
        };
        return page;
    }

    private void ClearResultCards()
    {
        resultContent.Controls.Remove(resultPlanCard);
        foreach (Control control in resultContent.Controls.Cast<Control>().ToArray()) control.Dispose();
        resultTables.Clear();
        keyFigures = null;
        approachResults = null;
    }

    private static IEnumerable<RoundaboutLaneResult> ResultLanes(RoundaboutApproachResult approach) =>
        approach.Bypass is { } bypass ? approach.Lanes.Append(bypass) : approach.Lanes;

    private void PresentResults(RoundaboutInput input, RoundaboutResult result)
    {
        ClearResultCards();
        string DisplayDelay(double delay) => result.Volume == 0 ? "미산정" : Delay(delay);
        string DisplayGrade(string grade) => result.Volume == 0 ? "미산정" : grade;
        (string Label, string Value)[] headline = [("교차로 교통량 (대/시)", Show(result.Volume, "#,0.##")),
            ("평균제어지체 (초/대)", DisplayDelay(result.Delay)), ("서비스수준", DisplayGrade(RoundaboutAnalysis.LosText(result)))];
        keyFigures = new KeyFigures(headline)
        {
            PlainCardSpacing = true,
            OpenCalculation = i => ShowCalculation(new(null, null, []), new[] { "교차로 교통량", "평균제어지체", "서비스수준" }[i]),
        };
        keyFigures.EnableKeyboardCalculation();
        resultContent.Controls.Add(keyFigures);
        string Direction(int index) => RoundaboutPlan.DirectionLabel(input.Approaches[index].Bearing ?? RoundaboutPlan.DefaultBearings(input.Approaches.Count)[index]);
        string LabelFor(int index) => DisplayApproach(Direction(index), input.Approaches[index].Name);
        var betaNotice = RoundaboutFiles.KhcsDisabledBypassNotice(input, "베타 비교를", LabelFor);
        var info = result.CalculationNotices.Select(notice => notice.Origin is int origin && notice.Destination is int destination
            ? $"{notice.Summary}({Direction(origin)}→{Direction(destination)})" : notice.Summary).Distinct().ToList();
        if (betaNotice is not null) info.Add("KHCS 베타 비교 불가");
        RoundedButton? details = null;
        if (info.Count > 0)
        {
            details = new RoundedButton { Text = "자세히", Dock = DockStyle.Right, Width = DesktopTheme.Px(this, 72) };
            var message = new Label { Text = string.Join(" · ", info), AccessibleName = "계산 조건 안내",
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            var banner = new Panel { Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 40), Padding = new Padding(8, 4, 4, 4),
                BackColor = DesktopTheme.CustomColors ? Color.FromArgb(0xE9, 0xF2, 0xF9) : SystemColors.Info,
                Controls = { message, details } };
            resultContent.Controls.Add(banner);
        }
        resultContent.Controls.Add(new Label { Text = "2026 도로용량편람", AutoSize = true, ForeColor = DesktopTheme.Muted });

        var adjusted = result.Approaches.SelectMany(ResultLanes).Sum(lane => lane.Demand);
        AddResultTable("교차로 요약", ["교통량\n(대/시)", "평균제어지체\n(초/대)", "서비스수준"],
            ["교차로 교통량", "평균제어지체", "서비스수준"],
            [new(null, null, [$"{Show(result.Volume, "#,0.##")}\n보정 {Show(adjusted)} pcph", DisplayDelay(result.Delay), DisplayGrade(RoundaboutAnalysis.LosText(result))])]);
        resultContent.Controls.Add(resultPlanCard);
        var approaches = new List<ResultRow>();
        var laneRows = new List<ResultRow>();
        var conflictRows = new List<ResultRow>();
        for (var index = 0; index < result.Approaches.Count; index++)
        {
            var approach = result.Approaches[index];
            var label = DisplayApproach(Direction(index), approach.Name);
            var lanesOf = ResultLanes(approach).ToArray();
            approaches.Add(new(index, null, [label, Show(lanesOf.Sum(lane => lane.Vehicles)),
                ResultNumber.Format(approach.Saturation, 3, ResultMeasure.LowerInclusive), DisplayDelay(approach.Delay), DisplayGrade(approach.Los)]));
            foreach (var lane in lanesOf)
            {
                var bypass = ReferenceEquals(lane, approach.Bypass);
                laneRows.Add(new(index, lane, [label, lane.Lane, Show(lane.Vehicles), ResultNumber.Format(lane.CapacityVehicles, 1, ResultMeasure.Supply),
                    ResultNumber.Format(lane.Saturation, 3, ResultMeasure.LowerInclusive), DisplayDelay(lane.Delay), DisplayGrade(lane.Los)]));
                conflictRows.Add(new(index, lane, [label, lane.Lane, Show(bypass ? approach.InitialBypassConflict : approach.InitialConflict),
                    Show(bypass ? approach.BypassCapacityConflict : approach.CapacityConflict),
                    Show(bypass ? approach.BypassPedestrianFactor : approach.PedestrianFactor, "N3"), ResultNumber.Format(lane.CapacityVehicles, 1, ResultMeasure.Supply)]));
            }
        }
        approachResults = AddResultTable("접근로별 결과",
            ["접근로", "교통량\n(대/시)", "최대 포화도", "평균제어지체\n(초/대)", "서비스수준"],
            ["접근로 교통량", "접근로 교통량", "최대 포화도", "평균제어지체", "서비스수준"], approaches.ToArray(), 0);
        approachResults.CurrentCellChanged += (_, _) => resultPlan.Invalidate();
        AddResultTable("차로별 결과",
            ["접근로", "차로", "교통량\n(대/시)", "용량\n(대/시)", "포화도", "평균제어지체\n(초/대)", "서비스수준"],
            ["진입 또는 우회 수요", "진입 또는 우회 수요", "진입 또는 우회 수요", "용량 (대/시)", "포화도", "평균제어지체", "서비스수준"],
            laneRows.ToArray(), 0);
        AddResultTable("상충교통류·용량 상세",
            ["접근로", "차로", "제한 전\n상충교통류율\n(pcph)", "적용 상충량\n(pcph)", "보행상충계수", "용량\n(대/시)"],
            ["진입 또는 우회 수요", "진입 또는 우회 수요", "제한 전 상충교통류율", "용량에 적용한 상충량", "보행상충계수", "용량 (대/시)"],
            conflictRows.ToArray(), 0);
        var notes = new List<string> { "과포화인 경우 진입량을 용량으로 제한한 뒤 상충교통류율을 다시 계산합니다." };
        if (input.Approaches.Any(road => road.Operation != RoundaboutApproachOperation.Both))
            notes.Add(RoundaboutAnalysisSheet.KhcsOperationNotice);
        notes.AddRange(result.Notices.Select(note => Regex.Replace(note, @"접근로 ([1-6])(?: → ([1-6]))?", match =>
        {
            var origin = match.Groups[1].Value[0] - '1';
            return match.Groups[2].Success ? $"{LabelFor(origin)} → {LabelFor(match.Groups[2].Value[0] - '1')}" : LabelFor(origin);
        })));
        notes.AddRange(TrafficNotices(input, result));
        if (betaNotice is not null) notes.Add(betaNotice);
        var note = new Label { Text = string.Join(Environment.NewLine, notes.Distinct()), AccessibleName = "계산 조건 상세 주석",
            AutoSize = true, Padding = new Padding(16, 8, 16, 16) };
        resultContent.Controls.Add(note);
        if (details is not null) details.Click += (_, _) => resultScroll.ScrollControlIntoView(note);
        note.MaximumSize = new Size(Math.Max(1, resultScroll.ClientSize.Width - 24), 0);
        resultScroll.ClientSizeChanged += UpdateNote;
        note.Disposed += (_, _) => resultScroll.ClientSizeChanged -= UpdateNote;
        void UpdateNote(object? sender, EventArgs e) => note.MaximumSize = new Size(Math.Max(1, resultScroll.ClientSize.Width - 24), 0);
        AnalysisPresentation.Publish(this, "2026 도로용량편람", headline);
    }

    internal static IEnumerable<string> TrafficNotices(RoundaboutInput input, RoundaboutResult result)
    {
        if (result.Volume == 0)
            yield return "분석에 적용된 교통량이 0대/시입니다. 교통량이 없어 지체와 서비스수준을 미산정으로 표시합니다.";

        for (var origin = 0; origin < input.Approaches.Count; origin++)
        {
            var approach = input.Approaches[origin];
            var destination = (origin + input.Approaches.Count - 1) % input.Approaches.Count;
            if (approach.Bypass == RoundaboutBypass.None || approach.Operation == RoundaboutApproachOperation.ExitOnly ||
                input.Approaches[destination].Operation == RoundaboutApproachOperation.EntryOnly) continue;
            var movements = approach.AnalysisMovements().Where(movement => movement.Destination == destination).ToArray();
            var bypass = movements.Where(movement => movement.Bypass).Sum(movement => movement.Passenger + movement.Heavy);
            var circulating = movements.Where(movement => !movement.Bypass).Sum(movement => movement.Passenger + movement.Heavy);
            if (bypass > 0 && circulating > 0)
                yield return $"AP{origin + 1}에서 {KoreanParticle.Direction($"AP{destination + 1}")} 진출하는 교통량은 " +
                    $"우회로 {bypass:#,0.##}대/시, 회전부 {circulating:#,0.##}대/시입니다. 두 경로를 각각 분석합니다.";
        }
    }

    private DataGridView AddResultTable(string title, string[] headers, string[] keys, ResultRow[] rows, int? wrap = null)
    {
        var card = AnalysisResultTable.Card(title, headers, rows.Select(row => row.Cells).ToArray(), wrap, hideIdleSelection: true);
        var grid = card.Controls.OfType<DataGridView>().Single();
        grid.AccessibleName = title;
        // Adding the card applies the common table formatting before the document's previous-result override.
        resultContent.Controls.Add(card);
        grid.CellFormatting += (_, e) =>
        {
            if (resultPlanCurrent || !DesktopTheme.CustomColors || e.ColumnIndex < 0 || e.CellStyle is null) return;
            e.CellStyle.SelectionBackColor = DesktopTheme.Divider;
            e.CellStyle.SelectionForeColor = DesktopTheme.DisabledText;
            if (keys[e.ColumnIndex] == "서비스수준")
            {
                e.CellStyle.BackColor = DesktopTheme.DisabledFill;
                e.CellStyle.ForeColor = DesktopTheme.DisabledText;
            }
        };
        grid.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0) ShowCalculation(rows[e.RowIndex], keys[e.ColumnIndex]);
        };
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || grid.CurrentCell is not { } cell) return;
            e.Handled = e.SuppressKeyPress = true;
            ShowCalculation(rows[cell.RowIndex], keys[cell.ColumnIndex]);
        };
        resultTables.Add((grid, keys, rows));
        return grid;
    }

    private void ShowCalculation(ResultRow row, string key)
    {
        if (evaluatedInput is not { } input || evaluated is not { } result) return;
        var explanation = Explain(input, result, row.Approach, row.Lane, key);
        if (!resultPlanCurrent) explanation = explanation with { Title = explanation.Title + " · 이전 결과" };
        CalculationDialog.Show(this, explanation);
    }

    internal IEnumerable<(string Table, string Key, string? SelectedStep)> ResultHighlights()
    {
        if (evaluatedInput is not { } input || evaluated is not { } result) yield break;
        foreach (var (grid, keys, rows) in resultTables)
            foreach (var key in keys)
                if (rows.FirstOrDefault() is { } row)
                {
                    var explanation = Explain(input, result, row.Approach, row.Lane, key);
                    yield return (grid.AccessibleName ?? "", key,
                        explanation.Highlight >= 0 ? explanation.Steps[explanation.Highlight].Quantity : null);
                }
    }
}
