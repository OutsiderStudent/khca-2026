using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class SignalGuidePathDialog : ThemedDialog
{
    private const string StoreCaption = "유도선 확정";
    private readonly ComboBox origins = ChoiceBox("진입 접근로", 95);
    private readonly ComboBox laneNumbers = ChoiceBox("진입 차로", 82);
    private readonly ComboBox laneChoices = ChoiceBox("차로별 허용 이동류", 226);
    private readonly ComboBox movements = ChoiceBox("편집할 유도선", 192);
    private readonly NumericUpDown exitLane = new() { Minimum = 1, Maximum = 8, Width = 64, AccessibleName = "진출 차로" };
    private readonly ListBox connections = new() { Dock = DockStyle.Right, Width = 272, AccessibleName = "선택 접근로의 유도선" };
    private readonly Label status = new() { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(16, 4, 16, 4) };
    private readonly GuideCanvas canvas;
    private readonly List<SignalGuidePoint> bends = [];
    private readonly List<SignalGuidePath> paths;
    private readonly SignalFiveLegGeometry geometry;
    private readonly Dictionary<int, string[]> observed;
    private GuideConnection[] previewPaths = [];
    private SignalGuidePath? editing;
    private bool syncing;
    private bool pathEdited;

    private int SelectedOrigin => (origins.SelectedItem as OriginChoice)?.Leg.Id ?? 0;
    private int SelectedLane => laneNumbers.SelectedIndex + 1;

    public IReadOnlyList<SignalGuidePath> Paths => paths.Where(path =>
        Lanes.TryGetValue(path.Movement.From, out var lanes) && path.Movement.FromLane >= 1 && path.Movement.FromLane <= lanes.Length &&
        lanes[path.Movement.FromLane - 1].Allows(path.Movement.Kind) &&
        geometry.GuideDestinations(path.Movement.From, path.Movement.FromLane).Contains(path.Movement)).ToArray();
    public Dictionary<int, FiveLegLaneMovement[]> Lanes { get; }

    public SignalGuidePathDialog(SignalInput input, int? selectedOrigin = null) : base("차로별 이동류")
    {
        geometry = input.FiveLegGeometry!;
        paths = geometry.GuidePaths?.ToList() ?? [];
        Lanes = geometry.Legs.ToDictionary(leg => leg.Id, leg => input.Approaches.Single(a => a.Direction == leg.Direction)
            .Lanes.Select((lane, index) => ExistingChoice(leg.Id, index + 1, lane.Turns)).ToArray());
        observed = geometry.Legs.ToDictionary(leg => leg.Id, leg => ObservedKinds(leg, input));
        ClientSize = new Size(1024, 696);
        MinimumSize = new Size(816, 552);

        canvas = new GuideCanvas(geometry.Legs, Lanes, () => SelectedOrigin, () => SelectedLane, () => previewPaths, Draft)
            { Dock = DockStyle.Fill, TabStop = false };
        canvas.LaneClicked += (from, lane) => GuardPending(() => SelectLane(from, lane));
        canvas.ConnectionClicked += connection => GuardPending(() => BeginPath(connection));
        canvas.BendAdded += point =>
        {
            if (movements.SelectedIndex < 0 || bends.Count >= 24) return;
            bends.Add(point);
            pathEdited = true;
            canvas.Invalidate();
        };
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 8, 8, 0) };
        toolbar.Controls.AddRange([Caption("접근로"), origins, Caption("차로"), laneNumbers, Caption("허용 이동류"), laneChoices]);
        AddButton(toolbar, "빈 차로 자동 맞춤", SuggestLanes);
        var pathToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 0, 8, 0) };
        pathToolbar.Controls.AddRange([Caption("유도선"), movements, Caption("진출 차로"), exitLane]);
        AddButton(pathToolbar, "점 되돌리기", () =>
        {
            if (bends.Count == 0) return;
            bends.RemoveAt(bends.Count - 1);
            pathEdited = true;
            canvas.Invalidate();
        });
        AddButton(pathToolbar, "경로 초기화", () =>
        {
            if (movements.SelectedIndex < 0) return;
            bends.Clear();
            pathEdited = true;
            canvas.Invalidate();
        });
        AddButton(pathToolbar, "편집 취소", ResetPath);
        AddButton(pathToolbar, StoreCaption, StorePath);
        AddButton(pathToolbar, "다른 진출 차로 추가", () => GuardPending(() =>
        {
            if (movements.SelectedItem is not MovementChoice movement) return;
            var used = paths.Where(path => path.Movement == movement.Movement).Select(path => path.ToLane).ToHashSet();
            var next = Enumerable.Range(1, (int)exitLane.Maximum).FirstOrDefault(number => !used.Contains(number));
            if (next == 0) { status.Text = "이 이동류는 진출 차로를 모두 지정했습니다."; return; }
            editing = null;
            bends.Clear();
            Sync(() => { exitLane.Value = next; connections.SelectedIndex = -1; });
            pathEdited = true;
            canvas.Invalidate();
        }));
        AddButton(pathToolbar, "확정선 삭제", () =>
        {
            if (editing is null) return;
            paths.Remove(editing);
            ResetPath();
            RefreshConnections();
        });
        var help = new SpacedLabel
        {
            Dock = DockStyle.Top, Height = 56, Padding = new Padding(16, 4, 16, 0),
            Text = "진입 차로를 누르고 허용 이동류를 고르세요. 회색 점선은 차로 입력으로 그린 안내선, 실선은 확정한 유도선입니다.\n유도선을 선택하고 교차로 안쪽에 경로점을 찍거나 진출 차로를 바꾼 뒤 ‘유도선 확정’을 누르세요.",
        };
        AcceptButton = AddButton(Buttons, "적용", () => GuardPending(() => DialogResult = DialogResult.OK), primary: true);
        CancelButton = AddButton(Buttons, "취소", () => DialogResult = DialogResult.Cancel);
        var content = new Panel { Dock = DockStyle.Fill };
        content.Controls.AddRange([canvas, connections, status, help, pathToolbar, toolbar]);
        Body.AutoSize = false;
        Body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Body.Controls.Add(content, 0, 0);

        foreach (var leg in geometry.Legs.Where(leg => leg.HasEntry).OrderBy(leg => leg.Clock))
            origins.Items.Add(new OriginChoice(leg));
        origins.SelectedIndexChanged += (_, _) =>
        {
            if (syncing) return;
            if (pathEdited) { RestoreSelection(); PendingNotice(); return; }
            SelectLane(SelectedOrigin, 1);
        };
        laneNumbers.SelectedIndexChanged += (_, _) =>
        {
            if (syncing) return;
            if (pathEdited) { RestoreSelection(); PendingNotice(); return; }
            SelectLane(SelectedOrigin, SelectedLane);
        };
        laneChoices.SelectedIndexChanged += (_, _) =>
        {
            if (syncing || SelectedLane == 0 || laneChoices.SelectedItem is not FiveLegLaneMovement selected) return;
            var activeLanes = Lanes[SelectedOrigin];
            if (pathEdited) { Sync(() => laneChoices.SelectedItem = activeLanes[SelectedLane - 1]); PendingNotice(); return; }
            activeLanes[SelectedLane - 1] = selected;
            SelectLane(SelectedOrigin, SelectedLane);
        };
        movements.SelectedIndexChanged += (_, _) =>
        {
            if (syncing) return;
            if (pathEdited) { RestoreSelection(); PendingNotice(); return; }
            if (movements.SelectedItem is not MovementChoice choice) return;
            var current = previewPaths.FirstOrDefault(path => path.Path.Movement == choice.Movement);
            if (current is not null) BeginPath(current);
        };
        exitLane.ValueChanged += (_, _) =>
        {
            if (syncing || movements.SelectedIndex < 0) return;
            pathEdited = true;
            canvas.Invalidate();
        };
        connections.SelectedIndexChanged += (_, _) =>
        {
            if (syncing || connections.SelectedItem is not GuideConnection connection) return;
            if (pathEdited) { RestoreSelection(); PendingNotice(); return; }
            BeginPath(connection);
        };
        var defaultOrigin = geometry.Legs.FirstOrDefault(leg => leg.Id == selectedOrigin && leg.HasEntry) ??
            geometry.Legs.OrderBy(leg => leg.Clock).FirstOrDefault(leg => leg.HasEntry);
        SelectLane(defaultOrigin?.Id ?? 0, 1);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var owner = Owner?.TopLevelControl as Form ?? Owner;
        var work = Screen.FromControl(owner ?? this).WorkingArea;
        var area = owner is null ? work : Rectangle.Intersect(owner.Bounds, work);
        if (area.Width <= 0 || area.Height <= 0) area = work;
        MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
        var size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
        Bounds = new Rectangle(new Point(area.Left + (area.Width - size.Width) / 2, area.Top + (area.Height - size.Height) / 2), size);
    }

    private FiveLegLaneMovement ExistingChoice(int from, int lane, SignalTurn turns)
    {
        if (!turns.HasFlag(SignalTurn.Through)) return new(turns);
        var mark = geometry.Branches.FirstOrDefault(item => item.From == from && item.Lane == lane);
        if (mark is null) return new(turns, SignalThroughRoutes.Main);
        return new(turns, (mark.Left ? SignalThroughRoutes.Left : SignalThroughRoutes.None) |
            (mark.Right ? SignalThroughRoutes.Right : SignalThroughRoutes.None) |
            (mark.Main ? SignalThroughRoutes.Main : SignalThroughRoutes.None));
    }

    private string[] ObservedKinds(SignalFileLeg leg, SignalInput input)
    {
        var approach = input.Approaches.Single(a => a.Direction == leg.Direction);
        return geometry.GuideDestinations(leg.Id, 1).Where(move =>
        {
            var demand = move.Kind switch
            {
                "L" => approach.Left, "T" => approach.Through, "R" => approach.Right,
                "TL" => approach.BranchDemand?.Left, "TR" => approach.BranchDemand?.Right, _ => null,
            };
            return demand is { Total: > 0 } || geometry.Movements.Any(row =>
                row.From == move.From && row.To == move.To && row.Kind == move.Kind &&
                row.Active && (row.Cars > 0 || row.Heavy > 0));
        }).Select(move => move.Kind).ToArray();
    }

    private void SuggestLanes() => GuardPending(() =>
    {
        int? firstOrigin = null;
        int? firstLane = null;
        var count = 0;
        foreach (var origin in geometry.Legs.Where(leg => leg.HasEntry).OrderBy(leg => leg.Clock))
        {
            var lanes = Lanes[origin.Id];
            var suggestions = FiveLegLaneMovement.Suggest(lanes, observed[origin.Id]);
            foreach (var (index, choice) in suggestions)
            {
                lanes[index] = choice;
                if (firstOrigin is null || origin.Id == SelectedOrigin && firstOrigin != SelectedOrigin)
                {
                    firstOrigin = origin.Id;
                    firstLane = index + 1;
                }
            }
            count += suggestions.Count;
        }
        if (firstOrigin is null)
        {
            status.Text = "교통량만으로 일치하는 빈 차로를 정하기 어렵습니다. 도면에서 차로를 골라 허용 이동류를 지정하세요.";
            return;
        }
        SelectLane(firstOrigin.Value, firstLane.GetValueOrDefault(1));
        status.Text = $"{count}개 빈 차로에 제안했습니다. 도면과 현장 노면표시를 확인한 뒤 적용하세요.";
    });

    private void SelectLane(int from, int lane)
    {
        ResetPath();
        Sync(() =>
        {
            if (geometry.Legs.FirstOrDefault(leg => leg.Id == from && leg.HasEntry) is { } origin)
                origins.SelectedItem = new OriginChoice(origin);
            laneNumbers.Items.Clear();
            if (Lanes.TryGetValue(SelectedOrigin, out var available))
            {
                for (var i = 1; i <= available.Length; i++) laneNumbers.Items.Add($"{i}차로");
                if (available.Length > 0) laneNumbers.SelectedIndex = Math.Clamp(lane - 1, 0, available.Length - 1);
            }
            laneChoices.Items.Clear();
            if (SelectedLane > 0)
            {
                var kinds = geometry.GuideDestinations(from, SelectedLane).Select(move => move.Kind).ToHashSet();
                var current = Lanes[from][SelectedLane - 1];
                foreach (var choice in FiveLegLaneMovement.Choices.Where(choice =>
                    choice == current || FiveLegLaneMovement.MovementKinds.All(kind => !choice.Allows(kind) || kinds.Contains(kind))))
                    laneChoices.Items.Add(choice);
                if (laneChoices.Items.Contains(current)) laneChoices.SelectedItem = current;
            }
            laneChoices.Enabled = SelectedLane > 0;
        });
        RefreshConnections();
        status.Text = SelectedLane == 0 ? "이 접근로의 차로 수를 먼저 입력하세요."
            : $"미지정 {Lanes[from].Count(choice => choice.Turns == SignalTurn.None)}개 · 안내선의 진출 차로는 확정 전까지 추정입니다.";
    }

    private void RefreshConnections()
    {
        var selected = paths.Where(path => path.Movement.From == SelectedOrigin).ToLookup(path => path.Movement);
        var routes = new List<GuideConnection>();
        if (Lanes.TryGetValue(SelectedOrigin, out var lanes))
            for (var i = 0; i < lanes.Length; i++)
                foreach (var move in geometry.GuideDestinations(SelectedOrigin, i + 1).Where(move => lanes[i].Allows(move.Kind)))
                    if (selected.Contains(move)) routes.AddRange(selected[move].Select(path => new GuideConnection(path, true)));
                    else routes.Add(new(new SignalGuidePath(move, 1, SuggestedBends(move, 1)), false));
        previewPaths = routes.ToArray();
        Sync(() =>
        {
            connections.Items.Clear();
            connections.Items.AddRange(previewPaths);
            movements.Items.Clear();
            foreach (var move in previewPaths.Where(path => path.Path.Movement.FromLane == SelectedLane)
                .Select(path => path.Path.Movement).Distinct())
                movements.Items.Add(new MovementChoice(move));
            exitLane.Enabled = movements.Items.Count > 0;
        });
        canvas.Invalidate();
    }

    private void BeginPath(GuideConnection connection)
    {
        var path = connection.Path;
        if (SelectedOrigin != path.Movement.From || SelectedLane != path.Movement.FromLane)
            SelectLane(path.Movement.From, path.Movement.FromLane);
        editing = connection.Confirmed ? path : null;
        pathEdited = false;
        bends.Clear();
        if (connection.Confirmed) bends.AddRange(path.Bends);
        Sync(() =>
        {
            movements.SelectedItem = new MovementChoice(path.Movement);
            exitLane.Value = path.ToLane;
            connections.SelectedItem = connection;
        });
        canvas.Invalidate();
    }

    private SignalGuidePath? Draft()
    {
        if (movements.SelectedItem is not MovementChoice choice) return null;
        var to = (int)exitLane.Value;
        return new(choice.Movement, to, bends.Count == 0 && (editing is null || pathEdited)
            ? SuggestedBends(choice.Movement, to) : bends.ToArray());
    }

    private void StorePath()
    {
        if (Draft() is not { } draft) return;
        var index = paths.FindIndex(path => path.Movement == draft.Movement && path.ToLane == draft.ToLane);
        if (index >= 0) paths[index] = draft;
        else paths.Add(draft);
        if (editing is not null && (editing.Movement != draft.Movement || editing.ToLane != draft.ToLane)) paths.Remove(editing);
        RefreshConnections();
        BeginPath(previewPaths.First(path => ReferenceEquals(path.Path, draft)));
    }

    private void ResetPath()
    {
        editing = null;
        pathEdited = false;
        bends.Clear();
        Sync(() =>
        {
            movements.SelectedIndex = -1;
            connections.SelectedIndex = -1;
            exitLane.Value = 1;
        });
        canvas.Invalidate();
    }

    private void RestoreSelection()
    {
        // An unfinished line belongs to the movement currently shown, even when a native list selects another item.
        Sync(() =>
        {
            origins.SelectedItem = originBeforeChange;
            laneNumbers.SelectedIndex = laneBeforeChange;
            movements.SelectedItem = movementBeforeChange;
            connections.SelectedItem = connectionBeforeChange;
        });
    }

    private object? originBeforeChange, movementBeforeChange, connectionBeforeChange;
    private int laneBeforeChange;

    private void Sync(Action action)
    {
        syncing = true;
        try { action(); }
        finally { syncing = false; }
        originBeforeChange = origins.SelectedItem;
        laneBeforeChange = laneNumbers.SelectedIndex;
        movementBeforeChange = movements.SelectedItem;
        connectionBeforeChange = connections.SelectedItem;
    }

    private void GuardPending(Action action)
    {
        if (pathEdited) PendingNotice();
        else action();
    }

    private void PendingNotice() => status.Text = "편집 중인 경로를 유도선으로 확정한 뒤 계속하세요.";

    private static SignalGuidePoint[] SuggestedBends(SignalGuideMovement move, int toLane)
    {
        var start = SignalGuidePath.Anchor(move.FromClock, move.FromLane, entry: true);
        var end = SignalGuidePath.Anchor(move.ToClock, toLane, entry: false);
        return [Point(.25), Point(.5), Point(.75)];

        SignalGuidePoint Point(double t)
        {
            var s = 1 - t;
            var bulge = move.Kind == "R" ? .73 : .31;
            return new((s * s * s + 3 * bulge * s * s * t) * start.X + (t * t * t + 3 * bulge * s * t * t) * end.X,
                (s * s * s + 3 * bulge * s * s * t) * start.Y + (t * t * t + 3 * bulge * s * t * t) * end.Y);
        }
    }

    private static ComboBox ChoiceBox(string name, int width) => new()
        { DropDownStyle = ComboBoxStyle.DropDownList, Width = width, AccessibleName = name };
    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(4, 8, 4, 0) };
    private static Button AddButton(FlowLayoutPanel panel, string text, Action action, bool primary = false)
    {
        var button = primary ? new AccentButton() : new RoundedButton();
        button.Text = text;
        button.AutoSize = true;
        button.Margin = new Padding(4);
        button.MinimumSize = new Size(0, DesktopTheme.ControlHeight);
        button.MaximumSize = new Size(0, DesktopTheme.ControlHeight);
        button.Click += (_, _) => action();
        panel.Controls.Add(button);
        return button;
    }

    private sealed record OriginChoice(SignalFileLeg Leg)
    {
        public override string ToString() => $"{SignalDrawingMap.LegDirectionLabel(Leg.Clock)} · {Leg.Id}번";
    }

    private sealed record MovementChoice(SignalGuideMovement Movement)
    {
        public override string ToString() => $"{(Movement.Kind == "T" ? "주 직진" : Movement.DirectionLabel)} → {Movement.To}번 {SignalDrawingMap.LegDirectionLabel(Movement.ToClock)}";
    }

    private sealed record GuideConnection(SignalGuidePath Path, bool Confirmed)
    {
        public override string ToString() => $"{Path.Movement.FromLane}차로 · {new MovementChoice(Path.Movement)}" +
            (Confirmed ? $" {Path.ToLane}차로" : " · 안내");
    }

    private sealed class GuideCanvas : Control
    {
        private readonly IReadOnlyList<SignalFileLeg> legs;
        private readonly IReadOnlyDictionary<int, FiveLegLaneMovement[]> lanes;
        private readonly Func<int> selectedOrigin, selectedLane;
        private readonly Func<GuideConnection[]> paths;
        private readonly Func<SignalGuidePath?> draft;
        public event Action<int, int>? LaneClicked;
        public event Action<GuideConnection>? ConnectionClicked;
        public event Action<SignalGuidePoint>? BendAdded;

        public GuideCanvas(IReadOnlyList<SignalFileLeg> legs, IReadOnlyDictionary<int, FiveLegLaneMovement[]> lanes,
            Func<int> selectedOrigin, Func<int> selectedLane, Func<GuideConnection[]> paths, Func<SignalGuidePath?> draft)
        {
            this.legs = legs;
            this.lanes = lanes;
            this.selectedOrigin = selectedOrigin;
            this.selectedLane = selectedLane;
            this.paths = paths;
            this.draft = draft;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = DesktopTheme.CustomColors ? DesktopTheme.Background : SystemColors.Window;
            AccessibleName = "교차로 유도선 도면";
        }

        private float Radius => Math.Max(1, Math.Min(ClientSize.Width, ClientSize.Height) * .35f);
        private PointF ToPixels(SignalGuidePoint point) => new(ClientSize.Width / 2f + Radius * (float)point.X,
            ClientSize.Height / 2f + Radius * (float)point.Y);

        private PointF LanePoint(SignalFileLeg leg, int lane)
        {
            var angle = leg.Clock * Math.PI / 6;
            var x = Math.Sin(angle);
            var y = -Math.Cos(angle);
            var offset = (lane - .5) * .056;
            return ToPixels(new(x * 1.13 + y * offset, y * 1.13 - x * offset));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var laneHit = legs.Where(leg => leg.HasEntry).SelectMany(leg => Enumerable.Range(1, lanes[leg.Id].Length)
                .Select(lane => (leg.Id, Lane: lane, Distance: DistanceSquared(LanePoint(leg, lane), e.Location))))
                .OrderBy(item => item.Distance).FirstOrDefault();
            if (laneHit.Lane > 0 && laneHit.Distance < 150) { LaneClicked?.Invoke(laneHit.Id, laneHit.Lane); return; }
            var point = new SignalGuidePoint((e.X - ClientSize.Width / 2f) / Radius, (e.Y - ClientSize.Height / 2f) / Radius);
            if (point.X * point.X + point.Y * point.Y >= 1) return;
            if (draft() is null)
            {
                var best = paths().Select(connection =>
                {
                    var pixels = connection.Path.Points().Select(ToPixels).ToArray();
                    return (Connection: connection, Distance: pixels.Zip(pixels.Skip(1), (a, b) => NearSegment(a, b, e.Location)).Min());
                }).OrderBy(item => item.Distance).FirstOrDefault();
                if (best.Connection is not null && best.Distance < 81) ConnectionClicked?.Invoke(best.Connection);
            }
            else BendAdded?.Invoke(point);
        }

        private static float DistanceSquared(PointF a, PointF b) => (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y);

        private static float NearSegment(PointF a, PointF b, PointF point)
        {
            var t = Math.Clamp(((point.X - a.X) * (b.X - a.X) + (point.Y - a.Y) * (b.Y - a.Y)) /
                Math.Max(1, DistanceSquared(a, b)), 0, 1);
            return DistanceSquared(new PointF(a.X + t * (b.X - a.X), a.Y + t * (b.Y - a.Y)), point);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var graphic = e.Graphics;
            graphic.SmoothingMode = SmoothingMode.AntiAlias;
            var r = Radius;
            using var boundary = new Pen(DesktopTheme.InputBorder);
            using var junction = new SolidBrush(DesktopTheme.Surface);
            var circle = new RectangleF(ClientSize.Width / 2f - r, ClientSize.Height / 2f - r, 2 * r, 2 * r);
            graphic.FillEllipse(junction, circle);
            graphic.DrawEllipse(boundary, circle);
            using var labelInk = new SolidBrush(Theme.WindowText);
            using var road = new Pen(Theme.Tone(Color.FromArgb(221, 227, 232)), .48f * r);
            using var divider = new Pen(Color.FromArgb(150, 133, 90));
            using var laneConnector = new Pen(DesktopTheme.InputBorder);
            using var laneLabel = new Font(Font.FontFamily, Math.Max(6, Font.Size * .7f), FontStyle.Bold);
            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            foreach (var leg in legs)
            {
                var angle = leg.Clock * Math.PI / 6;
                PointF Radial(double distance) => ToPixels(new(Math.Sin(angle) * distance, -Math.Cos(angle) * distance));
                graphic.DrawLine(road, Radial(1), Radial(1.22));
                graphic.DrawLine(divider, Radial(1), Radial(1.22));
                var label = $"{SignalDrawingMap.LegDirectionLabel(leg.Clock)} ({leg.Id})";
                var labelSize = graphic.MeasureString(label, Font);
                var position = Radial(1.32);
                var inset = LogicalToDeviceUnits(3); // grid-exempt: 도면·아이콘 내부 선 및 선택 영역
                var x = Math.Min(ClientSize.Width / 2f, labelSize.Width / 2f + inset);
                var y = Math.Min(ClientSize.Height / 2f, labelSize.Height / 2f + inset);
                position.X = Math.Clamp(position.X, x, ClientSize.Width - x);
                position.Y = Math.Clamp(position.Y, y, ClientSize.Height - y);
                graphic.DrawString(label, Font, labelInk, position, center);
                if (!leg.HasEntry) continue;
                for (var lane = 1; lane <= lanes[leg.Id].Length; lane++)
                {
                    var marker = LanePoint(leg, lane);
                    var active = leg.Id == selectedOrigin() && lane == selectedLane();
                    using var brush = new SolidBrush(active ? DesktopTheme.Accent : DesktopTheme.Surface);
                    var size = Math.Clamp(.027f * r, 3, 9);
                    var anchor = ToPixels(SignalGuidePath.Anchor(leg.Clock, lane, entry: true));
                    graphic.DrawLine(laneConnector, anchor, marker);
                    graphic.FillEllipse(brush, marker.X - size, marker.Y - size, size * 2, size * 2);
                    graphic.DrawEllipse(boundary, marker.X - size, marker.Y - size, size * 2, size * 2);
                    if (active || r >= 140)
                        graphic.DrawString(lane.ToString(), laneLabel, active ? Brushes.White : labelInk, marker, center);
                }
            }
            foreach (var connection in paths())
                DrawPath(connection.Path, connection.Confirmed ? DesktopTheme.AccentText : DesktopTheme.Muted,
                    connection.Confirmed ? DashStyle.Solid : DashStyle.Dot, false);
            if (draft() is { } activePath) DrawPath(activePath, DesktopTheme.Accent, DashStyle.Dash, true);

            void DrawPath(SignalGuidePath path, Color color, DashStyle style, bool editing)
            {
                var pixels = path.Points().Select(ToPixels).ToArray();
                using var arrow = new AdjustableArrowCap(4, 5);
                using var line = new Pen(color, editing ? 2.8f : 1.8f) { CustomEndCap = arrow, DashStyle = style };
                graphic.DrawLines(line, pixels);
                if (!editing) return;
                using var dot = new SolidBrush(color);
                foreach (var point in pixels)
                    graphic.FillEllipse(dot, point.X - 3, point.Y - 3, 6, 6);
            }
        }
    }
}
