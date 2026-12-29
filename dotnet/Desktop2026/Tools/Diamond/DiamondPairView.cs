using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// 결합부 from two signalised junctions: the junctions and their distance, the volumes between them, and the signals that are on together.
// Everything is painted on one canvas. A white box is typed in place.
internal sealed class DiamondPairView : Panel, IResultTable, IThemeParts
{
    // The junction that a side was taken from, while its tab is open.
    private WeakReference<SignalWindow>?[] sources = new WeakReference<SignalWindow>?[2];
    private readonly bool[] stale = new bool[2];
    private readonly DiamondPairCanvas canvas;
    private readonly ResultCardPanel panel = new();
    // Undo brings back where the junctions came from too.
    private readonly Stack<(DiamondPairInput Input, WeakReference<SignalWindow>?[] Sources)> undone = new(), done = new();
    private DiamondRoute[] routes = [];

    IEnumerable<Control> IThemeParts.ThemeParts => [panel];
    internal DiamondPairInput Input { get; private set; } = new();
    internal DiamondPairResult Result { get; private set; } = DiamondPair.Analyze(new());
    // The route whose movements are marked. 0 stands for the whole junction.
    internal int Selected { get; private set; }
    internal event Action? Edited;
    internal event Action<string>? Status;

    internal DiamondPairView()
    {
        Dock = DockStyle.Fill;
        // The canvas always has the width of the view, so only the height scrolls.
        HorizontalScroll.Maximum = 0;
        HorizontalScroll.Enabled = HorizontalScroll.Visible = false;
        AutoScroll = true;
        BackColor = DesktopTheme.Background;
        AccessibleName = "신호교차로 두 개로 결합부 분석";
        canvas = new(this);
        Controls.Add(canvas);
        panel.Selected += row => { Selected = row; Present(); canvas.Invalidate(); };
        ClientSizeChanged += (_, _) => canvas.Fit();
        VisibleChanged += (_, _) => { if (Visible) CheckSources(); };
        Disposed += (_, _) => { if (!panel.IsDisposed) panel.Dispose(); };
    }

    public void ShowPanel(Panel? host) => panel.Mount(host);
    public void FocusTable() => canvas.Focus();
    protected override void OnLayout(LayoutEventArgs e)
    {
        // Before the scroll bars are measured.
        if (canvas is not null && canvas.Width > ClientSize.Width) canvas.Width = ClientSize.Width;
        base.OnLayout(e);
    }

    // The canvas scrolls by its own items.
    protected override Point ScrollToControl(Control activeControl) => AutoScrollPosition;

    internal void Say(string message) => Status?.Invoke(message);
    internal bool Pending => canvas.Editing;
    internal void Finish() => canvas.Finish();
    internal bool IsStale(int side) => stale[side];
    internal SignalInput? Junction(int side) => side == 0 ? Input.First : Input.Second;
    internal string JunctionName(int side) => Junction(side) is not { } signal ? "" : signal.Name.Trim() is { Length: > 0 } name ? name : $"이름 없는 교차로 {side + 1}";

    // What the two names share, or both of them.
    internal string Title
    {
        get
        {
            string first = Input.First?.Name.Trim() ?? "", second = Input.Second?.Name.Trim() ?? "";
            if (first.Length == 0 || second.Length == 0) return first + second;
            var shared = string.Join(" ", first.Split(' ').Zip(second.Split(' ')).TakeWhile(pair => pair.First == pair.Second).Select(pair => pair.First));
            return shared.Length > 0 ? shared : $"{first}–{second}";
        }
    }

    internal void LoadInput(DiamondPairInput input)
    {
        canvas.Cancel();
        done.Clear();
        undone.Clear();
        sources = new WeakReference<SignalWindow>?[2];
        Array.Clear(stale);
        AutoScrollPosition = Point.Empty;
        Take(input);
    }

    internal void Change(DiamondPairInput input) => Change(input, sources);

    private void Change(DiamondPairInput input, WeakReference<SignalWindow>?[] from)
    {
        var before = (Input, sources);
        sources = from;
        if (input == Input) return;
        done.Push(before);
        undone.Clear();
        Take(input);
        Edited?.Invoke();
        Status?.Invoke(Result.Result is not null ? "결합부를 분석했습니다. 2026 도로용량편람" : Result.Message);
    }

    internal void Step(bool back)
    {
        var (from, to) = back ? (done, undone) : (undone, done);
        if (from.Count == 0) return;
        to.Push((Input, sources));
        (var input, sources) = from.Pop();
        Take(input);
        CheckSources();
        Edited?.Invoke();
        Status?.Invoke(back ? "되돌렸습니다." : "다시 적용했습니다.");
    }

    private void Take(DiamondPairInput input)
    {
        Input = input;
        Result = DiamondPair.Analyze(input);
        routes = Result.Result is { } result ? result.Routes.Where(route => route.Demand > 0).OrderBy(route => "IJEHADFCGBKLMN".IndexOf(route.Code[0])).ToArray() : [];
        if (Selected > routes.Length) Selected = 0;
        Present();
        canvas.Fit();
    }

    internal bool Marked(DiamondPairGreen row) => Selected > 0 && Selected <= routes.Length &&
        routes[Selected - 1].Path.Any(group => group.Leg == row.Leg && group.Turns.HasFlag(row.Turn)) && Moves(routes[Selected - 1].Code, row);

    // A shared lane group holds movements of other routes too.
    private static bool Moves(string code, DiamondPairGreen row) => (row.Leg, row.Turn) switch
    {
        (DiamondLeg.WestRoad, SignalTurn.Through) => code is "E" or "I", (DiamondLeg.WestRoad, _) => code == "F",
        (DiamondLeg.EastRoad, SignalTurn.Through) => code is "H" or "J", (DiamondLeg.EastRoad, _) => code == "G",
        (DiamondLeg.EastLink, SignalTurn.Left) => code is "E" or "N", (DiamondLeg.EastLink, _) => code is "D" or "I",
        (DiamondLeg.WestLink, SignalTurn.Left) => code is "H" or "M", (DiamondLeg.WestLink, _) => code is "A" or "J",
        (DiamondLeg.NorthRamp, SignalTurn.Left) => code is "D" or "N", (DiamondLeg.NorthRamp, SignalTurn.Through) => code == "L", (DiamondLeg.NorthRamp, _) => code == "C",
        (DiamondLeg.SouthRamp, SignalTurn.Left) => code is "A" or "M", (DiamondLeg.SouthRamp, SignalTurn.Through) => code == "K", _ => code == "B",
    };

    // The directions of travel along the road, from junction 1 to 2 and back.
    internal string Forward => Road(DiamondLeg.WestRoad, DiamondLeg.EastLink, "동향");
    internal string Back => Road(DiamondLeg.EastRoad, DiamondLeg.WestLink, "서향");
    private string Road(DiamondLeg leg, DiamondLeg other, string missing) => Result.Greens.FirstOrDefault(row => row.Leg == leg || row.Leg == other)?.Road ?? missing;

    private string RouteName(string code) => code switch
    {
        "A" => $"연결로 → {Back}", "B" => $"연결로 → {Forward} (교차로 2)", "C" => $"연결로 → {Back} (교차로 1)", "D" => $"연결로 → {Forward}",
        "E" => $"{Forward} → 연결로 좌회전", "F" => $"{Forward} → 연결로 우회전", "G" => $"{Back} → 연결로 우회전", "H" => $"{Back} → 연결로 좌회전",
        "I" => $"{Forward} 직진 통과", "J" => $"{Back} 직진 통과", "K" => "교차로 2 연결로 직진", "L" => "교차로 1 연결로 직진", _ => "연결로 유턴",
    } + $" ({code})";

    private static string Seconds(double? value) => ResultNumber.Format(value, 1, ResultMeasure.LowerInclusive) + "초";

    private void Present()
    {
        var name = Title is { Length: > 0 } title ? title : "새 결합부";
        if (Result.Result is not { } result) { panel.Present(0, name, [new(0, name, null, false, [], Result.Message)]); return; }
        var worst = result.Groups.MaxBy(group => group.Saturation)!;
        var slow = routes.MaxBy(route => route.Delay)!;
        panel.Present(Selected, name,
        [
            new(0, name, result.Los, false,
            [
                ("평균 제어지체", Seconds(result.Delay)), ("가장 높은 V/c", ResultNumber.Format(worst.Saturation, 2, ResultMeasure.LowerInclusive)),
                ("가장 긴 이동류", $"{slow.Code} {Seconds(slow.Delay)}"), ("보정교통량", $"{result.Demand:#,0}대/시"),
            ], ""),
            .. routes.Select((route, i) => new ResultCard(i + 1, RouteName(route.Code), route.Los, false, [("지체", Seconds(route.Delay))], "")),
        ]);
    }

    // An open junction can change after it was taken. The view says so and lets the user take it again.
    private void CheckSources()
    {
        for (var side = 0; side < 2; side++)
        {
            var before = stale[side];
            stale[side] = sources[side] is { } source && source.TryGetTarget(out var form) && !form.IsDisposed && Junction(side) is { } taken &&
                form.TryReadForPair() is { } now && !DiamondPairFiles.Same(now, taken);
            if (before == stale[side]) continue;
            canvas.Fit(); // the link to take it again is a new place to press
            canvas.Invalidate();
        }
    }

    internal void Refresh(int side)
    {
        if (sources[side] is { } source && source.TryGetTarget(out var form) && !form.IsDisposed) Pick(side, form.ReadForPair(), form);
    }

    internal void ShowChoices(int side, Point at)
    {
        var menu = MenuRenderer.Context();
        var open = TopLevelControl is WorkspaceWindow workspace ? workspace.Open<SignalWindow>().ToArray() : [];
        foreach (var form in open)
        {
            var text = ((IAnalysisDocument)form).DocumentName is { Length: > 0 } name ? name : ((IAnalysisDocument)form).DocumentPath is { } path ? Path.GetFileNameWithoutExtension(path) : "이름 없는 신호교차로";
            menu.Items.Add(new ToolStripMenuItem($"{text.Replace("&", "&&")} (열린 탭)", null, (_, _) => AppMessage.TryInputAction(FindForm()!, () => Pick(side, form.ReadForPair(), form)))
                { Checked = sources[side] is { } source && source.TryGetTarget(out var taken) && taken == form });
        }
        if (open.Length == 0) menu.Items.Add(new ToolStripMenuItem("열려 있는 신호교차로가 없습니다") { Enabled = false });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("파일에서 고르기...", null, (_, _) => Browse(side));
        if (Junction(side) is not null) menu.Items.Add("비우기", null, (_, _) => { stale[side] = false; Change(Replace(side, null), From(side, null)); });
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(canvas, at);
    }

    private void Browse(int side)
    {
        using var dialog = new OpenFileDialog { Filter = "신호교차로 파일|*.khca26;*.khcs", Title = $"교차로 {side + 1} 고르기" };
        if (dialog.ShowDialog(TopLevelControl) == DialogResult.OK) PickFile(side, dialog.FileName);
    }

    internal void PickFile(int side, string file) => AppMessage.TryInputAction(FindForm()!, () =>
    {
        if (!SignalFiles.IsSignal(file)) throw new InvalidDataException("신호교차로 분석 파일만 고를 수 있습니다. 비신호교차로와 회전교차로는 편람 9장의 분석 대상이 아닙니다.");
        Pick(side, SignalFiles.Read(file), null);
    });

    // The values that were typed for a junction belong to that junction.
    private DiamondPairInput Replace(int side, SignalInput? signal)
    {
        // Another plan needs another count of the vehicles on the link.
        var plan = Junction(side) is { } before && signal is not null && DiamondPairFiles.SamePlan(before, signal);
        var kept = Input.Movements.Where(item => DiamondPair.AtFirst(item.Leg) != (side == 0));
        var own = Input.Movements.Where(item => DiamondPair.AtFirst(item.Leg) == (side == 0)).Select(item => new DiamondPairMovement(item.Leg, item.Turn) { Standing = item.Standing });
        var movements = kept.Concat(own).Select(item => plan ? item : item with { Standing = null }).ToArray();
        return side == 0 ? Input with { First = signal, Movements = movements } : Input with { Second = signal, Movements = movements };
    }

    private WeakReference<SignalWindow>?[] From(int side, SignalWindow? form)
    {
        var next = sources.ToArray();
        next[side] = form is null ? null : new(form);
        return next;
    }

    internal void Pick(int side, SignalInput signal, SignalWindow? form)
    {
        stale[side] = false;
        Change(Replace(side, signal), From(side, form));
        canvas.Invalidate();
        if (Result.Issue == DiamondPairIssue.Cycle)
            AppMessage.Show(TopLevelControl, Result.Message, "신호 주기를 확인하세요", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    internal void SetDistance(double metres)
    {
        Change(Input with { Distance = metres });
        if (Result.Issue == DiamondPairIssue.TooFar)
            AppMessage.Show(TopLevelControl, Result.Message, "결합부 분석 대상이 아닙니다", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!canvas.Editing && keyData is (Keys.Control | Keys.Z) or (Keys.Control | Keys.Y)) { Step(keyData == (Keys.Control | Keys.Z)); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    internal AnalysisSheet Sheet()
    {
        Finish();
        return Result is { Input: { } input, Result: { } result } ? HighwayReports.Diamond(input with { Name = Title }, result, pair: Result with { Input = null, Message = Offset }).Sheet()
            : throw new InvalidDataException(Result.Message);
    }

    private string Offset => $"교차로 2가 교차로 1보다 {Input.Offset.ToString("0.#", CultureInfo.InvariantCulture)}초 늦게 시작";
}
