using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    // Before ClockChoices: static fields start in the order they are written.
    private static readonly int[] CompassClocks = [0, 2, 3, 4, 6, 8, 9, 10];
    private static readonly string[] ClockChoices = Enumerable.Range(0, 12).Select(ClockLabel).ToArray();
    private static readonly string[] FiveLaneChoices = ["—", "좌", "직", "우", "직·우"];
    private static readonly (SignalThroughRoutes Routes, string Text)[] FivePhaseModes =
        [(SignalThroughRoutes.None, "본 현시"), (SignalThroughRoutes.Left, "직진(좌) 전용"),
            (SignalThroughRoutes.Right, "직진(우) 전용"), (SignalThroughRoutes.Left | SignalThroughRoutes.Right, "직진(좌·우) 전용")];
    private const string NoConcurrentBranch = "없음";
    private const string FiveRightOnlyMode = "우회전 전용 현시";
    private const string FiveMainWithRightMode = "보호 좌·직 및 전용 우회전";
    private const string FiveProtectedMode = "접근로별 보호 이동";
    private const int FiveLaneQueueColumn = 7;
    private const int FiveBranchQueueColumn = 8;
    private const int FiveRightModeColumn = 11, FiveCrosswalkColumn = 21;
    private const string FiveRedRight = "적색 우회전 허용";
    private const string BranchDemandNote = "KHCS 베타는 파일을 열 때 기종점 기록이 아닌 집계 교통량을 사용합니다.";
    private DataGridView fiveRoads = null!, fiveLanes = null!, fiveVolumes = null!, fivePhases = null!;
    private DataGridView fiveOd = null!;
    private SignalPlanSketch fiveSketch = null!, fivePhaseSketch = null!;
    private Label fiveCycle = null!;
    private PhaseCardStrip? fiveCards;
    private Action? refreshFiveBoard;
    private IReadOnlyList<SignalGuidePath>? fiveGuidePaths;
    private readonly Dictionary<int, Dictionary<int, SignalTurn>> fiveProtected = [];
    private readonly Dictionary<(SignalDirection, SignalTurn), SignalDirection> fivePhaseDestinations = [];
    private readonly Dictionary<(SignalDirection, SignalThroughRoutes), SignalDirection> fiveBranchDestinations = [];

    // Legs by compass direction (user request 2026-11-30): the eight bearings are the choices for new legs; the
    // older clock positions 1, 5, 7 and 11 only show for files that use them.
    private static string ClockLabel(int clock) => CompassClocks.Contains(clock)
        ? SignalDrawingMap.LegDirectionLabel(clock) : $"{SignalDrawingMap.LegDirectionLabel(clock)} ({clock}시)";
    private static string LegLabel(int id) => $"접근로 {id}";
    private static int LegId(DataGridViewRow row) => (int)row.Tag!;

    private void ShowFiveLegInput(SignalInput input)
    {
        refreshFiveTabs = null;
        selectFiveLeg = null;
        refreshFiveBoard = null;
        fiveLegTabs = fiveTrafficTabs = null;
        foreach (var view in new[] { fiveLaneView, fivePhaseView, fiveTrafficView })
            while (view.Controls.Count > 0) view.Controls[0].Dispose();
        var geometry = input.FiveLegGeometry!;
        fiveGuidePaths = geometry.GuidePaths;
        fiveProtected.Clear();
        var byDirection = geometry.Legs.ToDictionary(leg => leg.Direction, leg => leg.Id);
        foreach (var (phase, stage) in geometry.Phases.Zip(input.Stages))
            if (phase.ExplicitProtected)
                fiveProtected.Add(phase.Number, stage.Permissions.ToDictionary(permission => byDirection[permission.Direction], permission => permission.Turns));
        var approachChoices = geometry.Legs.Select(leg => LegLabel(leg.Id)).ToArray();
        var approachByDirection = input.Approaches.ToDictionary(a => a.Direction);

        DataGridView InputGrid(params string[] headings)
        {
            var grid = Grid();
            foreach (var heading in headings) Column(grid, heading, readOnly: grid.Columns.Count == 0);
            grid.CellValueChanged += (_, _) => Changed();
            grid.CurrentCellDirtyStateChanged += (_, _) =>
            {
                if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewComboBoxCell or DataGridViewCheckBoxCell)
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            return grid;
        }

        fiveRoads = InputGrid("접근로", "접근로 도로명");
        ComboColumn(fiveRoads, "갈래 방위", CompassClocks.Select(ClockLabel).ToArray());
        Column(fiveRoads, "PHF");
        Column(fiveRoads, "경사 (%)");
        Column(fiveRoads, "좌회전 회전반경 (m)");
        Column(fiveRoads, "대향 차로수");
        Column(fiveRoads, "우회전 보행녹색 시작 (초)");
        Column(fiveRoads, "우회전 보행녹색 기간 (초)");
        Column(fiveRoads, "녹색신호 도착률 (0~1)");
        fiveRoads.Columns[9].HeaderCell.ToolTipText = "공란은 균일도착입니다.";
        Column(fiveRoads, "상류 포화도");
        fiveRoads.Columns[10].HeaderCell.ToolTipText = "공란이면 접근로 포화도를 사용합니다. 직접 입력값은 편람 기준 분석과 .khca26 프로젝트에 적용됩니다.";
        ComboColumn(fiveRoads, "우회전 통행 방법", [FiveRedRight, RedRightWithoutCrosswalk, NoRedRight, DedicatedRight]);
        Column(fiveRoads, RightSignalGreenLabel);
        fiveRoads.Columns[^1].HeaderCell.ToolTipText = "전용신호에 저장된 KHCS 녹색시간입니다. 공란이면 해당 접근로의 현시 녹색을 사용합니다.";
        Column(fiveRoads, "우회전 대기공간 (m)");
        Column(fiveRoads, "교통섬 대기공간 (m)");
        fiveRoads.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "교통섬" });
        Column(fiveRoads, "우회전 부가차로 길이 (m)");
        Column(fiveRoads, "우회전 부가차로 폭 (m)");
        Column(fiveRoads, "우회전 부가차로 초기대기 (대)");
        fiveRoads.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "진입 허용" });
        fiveRoads.Columns[^1].DisplayIndex = 3;
        fiveRoads.Columns[^1].HeaderCell.ToolTipText = "진입을 끄면 갈래는 진출로로 남고 이 접근로의 교통량은 분석에서 제외됩니다.";
        fiveRoads.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "진출 허용" });
        fiveRoads.Columns[^1].DisplayIndex = 4;
        fiveRoads.Columns[^1].HeaderCell.ToolTipText = "진출을 끄면 그 방향으로 나가는 이동류를 계산에서 제외합니다.";
        Column(fiveRoads, "횡단보도 길이 (m)");
        fiveRoads.Columns[FiveCrosswalkColumn].HeaderCell.ToolTipText =
            "이 갈래를 가로지르는 횡단보도 길이입니다. 평면도에 그리고, 보행신호 조사값이 없을 때 보행녹색(7초 + 길이/보행속도)을 정합니다.";
        fiveVolumes = InputGrid("접근로", "좌회전 승용차 (대/시)", "좌회전 화물차 (대/시)", "직진 승용차 (대/시)",
            "직진 화물차 (대/시)", "우회전 승용차 (대/시)", "우회전 화물차 (대/시)");
        fiveVolumes.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "분기별 분석" });
        foreach (var heading in new[] { "직진(좌) 승용차", "직진(좌) 화물차", "직진(우) 승용차", "직진(우) 화물차" })
            Column(fiveVolumes, heading + " (대/시)");
        foreach (var (heading, trucks) in new[] { ("좌회전", 2), ("직진", 4), ("우회전", 6), ("직진(좌)", 9), ("직진(우)", 11) })
        {
            Column(fiveVolumes, heading + " 버스 (대/시)");
            fiveVolumes.Columns[^1].DisplayIndex = fiveVolumes.Columns[trucks].DisplayIndex + 1;
        }
        fiveLanes = InputGrid("접근로", "차로");
        fiveLanes.Columns[1].ReadOnly = true;
        ComboColumn(fiveLanes, "노면 방향", FiveLaneChoices);
        Column(fiveLanes, "폭 (m)");
        fiveLanes.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "직진(좌)" });
        fiveLanes.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "직진(우)" });
        fiveLanes.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "분기 차로에서 주 직진 허용" });
        Column(fiveLanes, "초기 대기차량 (승용차 환산 대수)");
        fiveLanes.Columns[FiveLaneQueueColumn].DisplayIndex = 4;
        Column(fiveLanes, "방향별 초기대기");
        fiveLanes.Columns[FiveBranchQueueColumn].ReadOnly = true;
        fivePhases = InputGrid("현시");
        // Many columns (branch and concurrent green windows): readable widths and a horizontal scroll bar.
        fivePhases.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        fivePhases.ColumnAdded += (_, e) => e.Column.Width = DesktopTheme.Px(fivePhases, e.Column.Index == 0 ? 48 : 96);
        ComboColumn(fivePhases, "현시 접근로", approachChoices);
        foreach (var heading in new[] { "녹색 (초)", "황색 (초)", "전적색 (초)" }) Column(fivePhases, heading);
        foreach (var heading in new[] { "직진(좌) 시작 (초)", "직진(좌) 녹색 (초)", "직진(우) 시작 (초)", "직진(우) 녹색 (초)" })
            Column(fivePhases, heading);
        for (var column = 5; column <= 8; column++)
            fivePhases.Columns[column].HeaderCell.ToolTipText = "여러 구간은 두 칸 모두 /로 구분하세요. 예: 시작 0 / 15, 녹색 5.5 / 3.5";
        ComboColumn(fivePhases, "허용 이동", [.. FivePhaseModes.Select(mode => mode.Text), FiveRightOnlyMode, FiveMainWithRightMode, FiveProtectedMode]);
        ComboColumn(fivePhases, "동시 분기 접근로", [NoConcurrentBranch, .. approachChoices]);
        ComboColumn(fivePhases, "동시 분기 허용 이동", [NoConcurrentBranch, .. FivePhaseModes.Skip(1).Select(mode => mode.Text)]);
        foreach (var heading in new[] { "동시 직진(좌) 시작 (초)", "동시 직진(좌) 녹색 (초)", "동시 직진(우) 시작 (초)", "동시 직진(우) 녹색 (초)" })
        {
            Column(fivePhases, heading);
            fivePhases.Columns[^1].HeaderCell.ToolTipText = "공란은 본 현시 녹색 전체입니다. 일부만 허용할 때는 시작과 지속시간을 입력하세요. 여러 구간은 /로 구분합니다.";
        }
        for (var slot = 2; slot < geometry.Legs.Count; slot++)
        {
            ComboColumn(fivePhases, $"동시 분기 {slot} 접근로", [NoConcurrentBranch, .. approachChoices]);
            ComboColumn(fivePhases, $"동시 분기 {slot} 허용 이동", [NoConcurrentBranch, .. FivePhaseModes.Skip(1).Select(mode => mode.Text)]);
            foreach (var heading in new[] { "직진(좌) 시작", "직진(좌) 녹색", "직진(우) 시작", "직진(우) 녹색" })
            {
                Column(fivePhases, $"동시 분기 {slot} {heading} (초)");
                fivePhases.Columns[^1].HeaderCell.ToolTipText = "공란이면 현시 녹색 전체를 사용합니다. 여러 구간은 /로 구분하세요.";
            }
        }

        foreach (var leg in geometry.Legs)
        {
            var a = approachByDirection[leg.Direction];
            var rightGeometry = a.RightTiming?.Geometry;
            if (!CompassClocks.Contains(leg.Clock) && fiveRoads.Columns[2] is DataGridViewComboBoxColumn bearings &&
                !bearings.Items.Contains(ClockLabel(leg.Clock)))
                bearings.Items.Add(ClockLabel(leg.Clock));
            var road = fiveRoads.Rows[fiveRoads.Rows.Add(LegLabel(leg.Id), a.Name, ClockLabel(leg.Clock), a.Phf.ToString("0.00###############"),
                F(a.Grade), F(a.LeftRadius), a.AutomaticOpposingLanes ? "" : a.OpposingLanes,
                a.RightTiming is { NoPedestrianConflict: false } crossing ? F(crossing.PedestrianGreenStart) : "",
                a.RightTiming is { NoPedestrianConflict: false } pedestrian ? F(pedestrian.PedestrianGreenDuration) : "",
                a.GreenArrival is double arrival ? F(arrival) : "",
                a.UpstreamSaturation is double upstream ? F(upstream) : "",
                LoadRightOperation(input, a, FiveRedRight),
                a.KhcsRightSignalGreen is double rightGreen ? F(rightGreen) : "",
                rightGeometry?.AuxiliaryMetres ?? a.KhcsExclusiveRightStorage?.AuxiliaryMetres ?? 0,
                rightGeometry?.IslandMetres ?? a.KhcsExclusiveRightStorage?.IslandMetres ?? 0,
                rightGeometry is { IslandMetres: > 0 } || a.KhcsExclusiveRightStorage is { HasIsland: true },
                rightGeometry?.AuxiliaryLaneMetres, rightGeometry?.AuxiliaryLaneWidth,
                rightGeometry?.AuxiliaryLaneMetres is null ? null : rightGeometry.AuxiliaryInitialQueue, leg.HasEntry, leg.HasExit,
                a.CrosswalkMetres > 0 ? F(a.CrosswalkMetres) : "")];
            road.Tag = leg.Id;
            LoadRightOperationOverride(road.Cells[FiveRightModeColumn], a);
            road.Cells[FiveCrosswalkColumn].Tag = a.CrosswalkSignalized;
            LoadSurveyedCrosswalk(road, a.SurveyedCrosswalkTiming, a.PedestrianPhasesUnassigned);
            fiveVolumes.Rows[fiveVolumes.Rows.Add(LegLabel(leg.Id), a.Left.Cars, a.Left.Heavy, a.Through.Cars, a.Through.Heavy,
                a.Right.Cars, a.Right.Heavy, a.BranchDemand is not null,
                a.BranchDemand?.Left.Cars ?? 0, a.BranchDemand?.Left.Heavy ?? 0,
                a.BranchDemand?.Right.Cars ?? 0, a.BranchDemand?.Right.Heavy ?? 0, a.Left.Buses, a.Through.Buses,
                a.Right.Buses, a.BranchDemand?.Left.Buses ?? 0, a.BranchDemand?.Right.Buses ?? 0)].Tag = leg.Id;
            for (var i = 0; i < a.Lanes.Count; i++)
            {
                var branch = geometry.Branches.FirstOrDefault(b => b.From == leg.Id && b.Lane == i + 1);
                var lane = a.Lanes[i];
                var marking = i == a.Lanes.Count - 1 && rightGeometry is { ThroughMarking: true } ? SignalTurn.Through : lane.Turns;
                var row = fiveLanes.Rows[fiveLanes.Rows.Add(LegLabel(leg.Id), i + 1, SignalAnalysis.TurnName(marking), F(lane.Width),
                    branch?.Left ?? false, branch?.Right ?? false, branch?.Main ?? false, lane.Queue)];
                row.Tag = leg.Id;
                ShowFiveBranchQueue(row, lane.BranchQueue);
            }
        }
        foreach (var (phase, stage) in geometry.Phases.Zip(input.Stages))
        {
            var cells = new List<object> { fivePhases.Rows.Count + 1, LegLabel(phase.From), F(stage.Green), F(stage.Yellow), F(stage.AllRed),
                FormatWindowTimes(stage.ThroughLeftWindow, stage.AdditionalThroughLeftWindows, window => window.Start),
                FormatWindowTimes(stage.ThroughLeftWindow, stage.AdditionalThroughLeftWindows, window => window.Green),
                FormatWindowTimes(stage.ThroughRightWindow, stage.AdditionalThroughRightWindows, window => window.Start),
                FormatWindowTimes(stage.ThroughRightWindow, stage.AdditionalThroughRightWindows, window => window.Green),
                phase.ExplicitProtected ? FiveProtectedMode : phase.RightOnly ? FiveRightOnlyMode : stage.For(geometry.Legs.Single(leg => leg.Id == phase.From).Direction).HasFlag(SignalTurn.Right)
                    ? FiveMainWithRightMode : FivePhaseModes.Single(mode => mode.Routes == phase.BranchOnly).Text,
                phase.ConcurrentBranch is { } extra ? LegLabel(extra.From) : NoConcurrentBranch,
                phase.ConcurrentBranch is { } concurrent ? FivePhaseModes.Single(mode => mode.Routes == concurrent.Routes).Text : NoConcurrentBranch,
                FormatWindowTimes(null, stage.ConcurrentLeftWindows, window => window.Start),
                FormatWindowTimes(null, stage.ConcurrentLeftWindows, window => window.Green),
                FormatWindowTimes(null, stage.ConcurrentRightWindows, window => window.Start),
                FormatWindowTimes(null, stage.ConcurrentRightWindows, window => window.Green) };
            for (var slot = 0; slot < geometry.Legs.Count - 2; slot++)
            {
                var branch = phase.AdditionalConcurrentBranches?.ElementAtOrDefault(slot);
                cells.Add(branch is null ? NoConcurrentBranch : LegLabel(branch.From));
                cells.Add(branch is null ? NoConcurrentBranch : FivePhaseModes.Single(mode => mode.Routes == branch.Routes).Text);
                cells.Add(FormatWindowTimes(null, branch?.LeftWindows, window => window.Start));
                cells.Add(FormatWindowTimes(null, branch?.LeftWindows, window => window.Green));
                cells.Add(FormatWindowTimes(null, branch?.RightWindows, window => window.Start));
                cells.Add(FormatWindowTimes(null, branch?.RightWindows, window => window.Green));
            }
            fivePhases.Rows[fivePhases.Rows.Add(cells.ToArray())].Tag = (phase.Number, stage);
        }

        int? SelectedLeg() => FiveLegTab(fiveLegTabs);
        DataGridViewRow[] LaneRows(int id) => fiveLanes.Rows.Cast<DataGridViewRow>().Where(row => LegId(row) == id).ToArray();
        int? LegAt(SignalDirection direction) => fiveRoads.Rows.Cast<DataGridViewRow>().FirstOrDefault(row =>
            FiveClock(row) is var clock && clock >= 0 && SignalFiveLegGeometry.DirectionAt(clock) == direction)?.Tag as int?;
        void AddFiveLane(int id)
        {
            if (!fiveLanes.EndEdit()) return;
            var existing = LaneRows(id);
            if (existing.Length == 8) throw new InvalidDataException("접근로당 최대 8차로까지 입력하세요.");
            selectFiveLeg?.Invoke(id);
            var index = existing.Length > 0 ? existing[^1].Index + 1 : fiveLanes.Rows.Count;
            fiveLanes.Rows.Insert(index, LegLabel(id), existing.Length + 1, FiveLaneChoices[0], "3", false, false, false, 0);
            fiveLanes.Rows[index].Tag = id;
            fiveLanes.CurrentCell = fiveLanes[2, index];
            Changed();
        }
        void RemoveFiveLane(int id, int index)
        {
            if (!fiveLanes.EndEdit()) return;
            var existing = LaneRows(id);
            if (index < 0 || index >= existing.Length) return;
            if (existing.Length == 1) throw new InvalidDataException("접근로에 차로를 한 개 이상 유지하세요.");
            fiveLanes.Rows.Remove(existing[index]);
            if (fiveGuidePaths is { } paths)
            {
                var number = index + 1;
                var retained = paths.Where(path => path.Movement.From != id || path.Movement.FromLane != number)
                    .Select(path => path.Movement.From == id && path.Movement.FromLane > number
                        ? path with { Movement = path.Movement with { FromLane = path.Movement.FromLane - 1 } } : path).ToArray();
                fiveGuidePaths = retained.Length > 0 ? retained : null;
            }
            var remaining = LaneRows(id);
            for (var i = 0; i < remaining.Length; i++) remaining[i].Cells[1].Value = i + 1;
            Changed();
        }
        void MarkFiveLane(int id, int index, bool batch)
        {
            if (!fiveLanes.EndEdit()) return;
            var rows = LaneRows(id);
            if (rows.Length == 0 || LegRow(fiveRoads, id) is not { } road) return;
            selectFiveLeg?.Invoke(id);
            SignalTurn[] markings = [SignalTurn.None, SignalTurn.Left, SignalTurn.Through, SignalTurn.Right, SignalTurn.Through | SignalTurn.Right];
            using var dialog = new LaneMarkingDialog(Cell(road, 2), rows.Length, index, batch, markings,
                lane => FiveLaneTurn(rows[lane]), (lane, turn) =>
                {
                    rows[lane].Cells[2].Value = turn == SignalTurn.None ? FiveLaneChoices[0] : SignalAnalysis.TurnName(turn);
                    fiveLanes.CurrentCell = rows[lane].Cells[2];
                });
            dialog.ShowDialog(this);
        }
        var lanesBar = Bar();
        lanesBar.WrapContents = true;
        var editBranchQueue = Button(lanesBar, "방향별 초기대기 편집", () => Guard(EditFiveBranchQueue));
        void EditPhaseCards(Action edit)
        {
            loading = true;
            try
            {
                edit();
                foreach (DataGridViewRow phaseRow in fivePhases.Rows) phaseRow.Cells[0].Value = phaseRow.Index + 1;
            }
            finally { loading = false; }
            Changed();
        }
        void AddFivePhase()
        {
            if (fivePhases.Rows.Count >= 12) throw new InvalidDataException("현시는 최대 12개까지 입력하세요.");
            if (!fivePhases.EndEdit()) return;
            var row = fivePhases.CurrentRow;
            var index = row?.Index + 1 ?? fivePhases.Rows.Count;
            var from = row is null ? approachChoices[0] : Cell(row, 1);
            var used = fivePhases.Rows.Cast<DataGridViewRow>().Select(r => ((int Number, SignalStage Stage))r.Tag!).Select(r => r.Number).ToHashSet();
            var number = Enumerable.Range(0, 12).First(candidate => !used.Contains(candidate));
            EditPhaseCards(() =>
            {
                fiveProtected.Remove(number);
                fivePhases.Rows.Insert(index, index + 1, from, "0", F(SignalStage.DefaultYellowSeconds), "0", "", "", "", "", FiveProtectedMode,
                    NoConcurrentBranch, NoConcurrentBranch);
                fivePhases.Rows[index].Tag = (number, new SignalStage { Green = 0 });
                fivePhases.CurrentCell = fivePhases[2, index];
            });
        }
        void RemoveFivePhase()
        {
            if (fivePhases.CurrentRow is not { Tag: ValueTuple<int, SignalStage> key } row ||
                fivePhases.Rows.Count <= 1 || !fivePhases.EndEdit()) return;
            EditPhaseCards(() =>
            {
                fiveProtected.Remove(key.Item1);
                var index = row.Index;
                fivePhases.Rows.Remove(row);
                fivePhases.CurrentCell = fivePhases[2, Math.Min(index, fivePhases.Rows.Count - 1)];
            });
        }

        fiveSketch = new SignalPlanSketch(FiveSketchGeometry, legClock: FiveSketchClock) { Dock = DockStyle.Top, Height = 304 };
        ConfigureFiveExitLanes(fiveSketch);
        fiveSketch.Crosswalk = FiveCrosswalk;
        fiveSketch.HasCrosswalk = HasFiveCrosswalk;
        fiveSketch.CrosswalkEditRequested += direction => Guard(() => EditFiveCrosswalk(direction));
        if (geometry.Legs.Count == 5) fiveSketch.DiagonalAddRequested += clock => Guard(() => AddFiveLegDiagonal(clock));
        fiveSketch.ApproachRemoveRequested += direction => Guard(() => RemoveFiveLegApproach(direction));
        fiveSketch.ApproachCanRemove = direction => CanRemoveFiveApproach(direction);
        fiveSketch.LaneAddRequested += direction => Guard(() => { if (LegAt(direction) is int id) AddFiveLane(id); });
        fiveSketch.LaneRemoveRequested += (direction, index) => Guard(() => { if (LegAt(direction) is int id) RemoveFiveLane(id, index); });
        fivePhaseSketch = new SignalPlanSketch(FiveSketchGeometry, FivePreview,
            dedicatedRight: direction => LegAt(direction) is int id && LegRow(fiveRoads, id) is { } road && UsesDedicatedRight(road, five: true),
            legClock: FiveSketchClock, branchPreview: FiveBranchPreview)
            { ShowGuidePaths = true, BranchGuidePaths = FiveBranchGuidePaths,
                RightProhibitionPreview = direction => FiveRoadRow(direction) is { } road && IsRightOnRedProhibited(road, true),
                ConditionalRightPreview = direction => fivePhases.CurrentRow is { } phase && FiveRightHighlighted(phase, direction),
                MainPhaseTurns = (direction, index, turns) => LegAt(direction) is int id && LaneRows(id).ElementAtOrDefault(index) is { } lane
                    ? FiveMainLaneTurns(lane) : turns,
                GuideDestination = (direction, turn) => fivePhaseDestinations.TryGetValue((direction, turn), out var exit) ? exit : null };
        ConfigureFiveExitLanes(fivePhaseSketch);
        fivePhaseSketch.GuidePhase = () => fivePhases.CurrentRow;
        fivePhaseSketch.Crosswalk = FiveCrosswalk;
        fivePhaseSketch.HasCrosswalk = HasFiveCrosswalk;
        fivePhaseSketch.PedestrianGreenPreview = direction => IsPedestrianGreen(direction, true);
        fiveCycle = Note("");
        fiveCycle.Dock = DockStyle.Top;
        fivePhases.CurrentCellChanged += (_, _) => { if (!loading) RefreshFiveLegViews(); };
        var sections = new TabControl { Dock = DockStyle.Fill };
        sections.TabPages.Add(new TabPage("접근로") { Controls = { fiveRoads, fiveSketch } });
        var multiLanePage = new TabPage("차로 구성") { Controls = { fiveLanes, lanesBar } };
        var queueMessage = QueueImportMessage(input);
        fiveQueueImportNote = Note(queueMessage);
        fiveQueueImportNote.Dock = DockStyle.Top;
        fiveQueueImportNote.Visible = queueMessage.Length > 0;
        multiLanePage.Controls.Add(fiveQueueImportNote);
        sections.TabPages.Add(multiLanePage);
        DataGridViewRow? FindLane(SignalDirection direction, int index)
        {
            var road = fiveRoads.Rows.Cast<DataGridViewRow>().FirstOrDefault(row =>
                SignalFiveLegGeometry.DirectionAt(FiveClock(row)) == direction);
            return road is null ? null : fiveLanes.Rows.Cast<DataGridViewRow>()
                .Where(row => Equals(row.Tag, road.Tag)).ElementAtOrDefault(index);
        }
        fiveSketch.SelectedLane = (direction, index) => fiveLanes.CurrentRow is { } current && current == FindLane(direction, index);
        fiveSketch.LaneSelected += (direction, index) => Guard(() =>
        {
            if (LegAt(direction) is int id) MarkFiveLane(id, index, batch: false);
        });
        fiveLanes.CurrentCellChanged += (_, _) => fiveSketch.Invalidate();
        fiveSketch.SelectedApproach = direction => LegAt(direction) is int id && SelectedLeg() == id;
        fiveSketch.ApproachSelected += direction =>
        {
            if (fiveLanes.EndEdit() && LegAt(direction) is int id) selectFiveLeg?.Invoke(id);
        };
        var traffic = new TabPage("분석 교통량") { Controls = { fiveVolumes } };
        var branchHelp = Note("분기별 분석을 선택하고 ‘현시 시간·이동’의 ‘차로별 이동류’에서 차로마다 허용 방향을 지정하세요. 직진 칸에는 주 직진 수요를 입력하세요.");
        branchHelp.Dock = DockStyle.Top;
        traffic.Controls.Add(branchHelp);
        if (geometry.HasRecordedDemand(input.Approaches))
        {
            var branchNote = Note(BranchDemandNote);
            branchNote.Dock = DockStyle.Top;
            traffic.Controls.Add(branchNote);
        }
        sections.TabPages.Add(traffic);
        // Drop-down and phase cards as in the 3·4-leg editor (SignalWindow.Phases.cs); branch, concurrent and
        // partial green columns stay in the table.
        var fivePicker = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 96, AccessibleName = "편집할 현시", Margin = new Padding(0, 4, 8, 4) };
        fivePicker.Visible = false;
        fiveCards = new PhaseCardStrip(() => fivePhases.Rows.Count, FivePhaseCard, () => fivePhases.CurrentRow?.Index ?? -1,
            (index, field) => index < fivePhases.Rows.Count && field < 3 ? Convert.ToString(fivePhases[field + 2, index].Value) ?? "" : "",
            (index, field, text) =>
            {
                if (syncingPhase || field >= 3 || index >= fivePhases.Rows.Count) return;
                var cell = fivePhases[field + 2, index];
                if (Convert.ToString(cell.Value) != text) cell.Value = text;
            }, minimumGreen: false) { Dock = DockStyle.Top, Padding = new Padding(8, 4, 0, 0) };
        fiveCards.Dock = DockStyle.Fill;
        fiveCards.ReadTimeError = (index, field) => PhaseTimeProblem(fivePhases.Rows[index], field, ranges: true, firstColumn: 2);
        fiveCards.ReadPedestrianGreens = () => PhasePedestrianGreens(true);
        fiveCards.ReadPedestrianWarning = () => PhasePedestrianWarning(true);
        fiveCards.PedestrianEdgeAt = (index, box, position) => PhasePedestrianEdgeAt(index, box, position, true);
        var fiveCardRow = fiveCards.CreatePanel();
        fiveCardRow.Dock = DockStyle.Top;
        fiveCardRow.Controls.Add(fivePicker);
        var movements = BuildFivePhaseMovements(out var refreshMovements);
        void SelectFivePhase(int index)
        {
            if (index < 0 || index >= fivePhases.Rows.Count || !fivePhases.EndEdit()) return;
            var column = fivePhases.CurrentCell?.ColumnIndex is int current && current >= 1 ? current : 2;
            if (fivePhases.CurrentCell?.RowIndex != index) fivePhases.CurrentCell = fivePhases[column, index];
        }
        fiveCards.PhaseSelected += SelectFivePhase;
        // The card controls add and remove separate phases.
        fiveCards.MoveRequested += (from, to) => Guard(() => MoveFivePhase(from, to));
        fiveCards.AddRequested += () => Guard(AddFivePhase);
        fiveCards.RemoveRequested += index =>
        {
            SelectFivePhase(index);
            Guard(RemoveFivePhase);
        };
        fivePicker.SelectedIndexChanged += (_, _) => { if (!syncingPhase && fivePicker.SelectedIndex >= 0) SelectFivePhase(fivePicker.SelectedIndex); };
        refreshFiveBoard = () =>
        {
            syncingPhase = true;
            try
            {
                if (fivePicker.Items.Count != fivePhases.Rows.Count)
                {
                    fivePicker.Items.Clear();
                    for (var i = 0; i < fivePhases.Rows.Count; i++) fivePicker.Items.Add($"{i + 1}현시");
                }
                var current = fivePhases.CurrentRow?.Index ?? -1;
                if (fivePicker.SelectedIndex != current) fivePicker.SelectedIndex = current;
            }
            finally { syncingPhase = false; }
            fiveCards.RefreshCards();
            refreshMovements();
        };
        fivePhases.Dock = DockStyle.Top;
        fivePhases.Height = 248;
        var phasePageContent = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8) };
        var timingSection = PhaseSection(DockStyle.Top);
        timingSection.Controls.Add(fiveCardRow);
        var movementSection = PhaseSection(DockStyle.Top);
        movementSection.Controls.AddRange([fivePhases, fiveCycle, movements]);
        var gap = new Panel { Dock = DockStyle.Top, Height = DesktopTheme.Px(phasePageContent, 16) };
        phasePageContent.Controls.AddRange([movementSection, gap, timingSection]);
        sections.TabPages.Add(new TabPage("현시 시간·이동") { Controls = { phasePageContent } });
        fiveOd = InputGrid("출발 접근로", "진출 갈래", "이동류", "승용차 (대/시)", "중차량 (대/시)");
        fiveOd.Columns[1].ReadOnly = true;
        fiveOd.Columns[2].ReadOnly = true;
        fiveOd.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "사용", ReadOnly = true });
        var createOd = new Button { Text = "기종점 행 추가", AutoSize = true };
        createOd.Click += (_, _) => Guard(() =>
        {
            var current = ReadFiveMovementLayout(strictCounts: true);
            var extended = SignalFiles.AddMissingFiveLegMovements(current).FiveLegGeometry!;
            var added = extended.Movements.Skip(current.FiveLegGeometry!.Movements.Count).ToArray();
            if (added.Length == 0) return;
            AddMovementRows(extended, added);
            Changed();
            SetStatus();
        });
        AddMovementRows(geometry, geometry.Movements);
        var odBar = Bar();
        odBar.Controls.Add(createOd);
        var odNote = Note("기종점 행을 추가하면 현재 집계 교통량이 새 행에 입력됩니다. 이후 두 교통량을 각각 수정할 수 있습니다.");
        odNote.Dock = DockStyle.Top;
        sections.TabPages.Add(new TabPage("기종점 기록") { Controls = { fiveOd, odBar, odNote } });
        fiveRoads.CellValueChanged += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 2) return;
            var road = fiveRoads.Rows[e.RowIndex];
            foreach (DataGridViewRow row in fiveOd.Rows)
                if (row.Tag is SignalFileMovement move && move.To == LegId(road))
                    row.Cells[1].Value = $"갈래 {move.To} · {Cell(road, 2)}";
        };
        ArrangeFiveLegPages(sections, geometry, lanesBar, editBranchQueue,
            (id, index) => Guard(() => MarkFiveLane(id, index, batch: false)), (id, step) => Guard(() =>
            {
                if (step > 0) AddFiveLane(id);
                else RemoveFiveLane(id, LaneRows(id).Length - 1);
            }));
        RefreshFiveLegViews();
    }

    // "+ 대각선" on a 5-leg plan: a sixth leg (user decision 2026-12-01: up to 6 legs on the eight bearings). The
    // legs keep their lanes, volumes and right-turn data; the phases start again as one phase per approach.
    private SignalInput? fourLegBeforeDiagonal;
    // The five-leg entry right after the leg was added. While it is unchanged, removing the leg gives back the
    // 4-leg input as it was, with the shared lanes and right turns that five legs cannot hold.
    private byte[]? untouchedDiagonal;

    private byte[] DiagonalDraft() =>
        System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(ReadFiveLegDraft(allowUnmarked: true), SignalSnapshotOptions);

    private bool CanRemoveFiveApproach(SignalDirection direction)
    {
        var clocks = fiveRoads.Rows.Cast<DataGridViewRow>().Select(FiveClock).ToArray();
        if (clocks.Any(clock => clock < 0) || !clocks.Any(clock => SignalFiveLegGeometry.DirectionAt(clock) == direction)) return false;
        return clocks.Length == 6 || clocks.Length == 5 &&
            clocks.Where(clock => SignalFiveLegGeometry.DirectionAt(clock) != direction).Order().SequenceEqual([0, 3, 6, 9]);
    }

    // Removing the added diagonal leg of a five-leg plan whose other legs are the four compass legs returns to the
    // 3·4지 input: lanes, volumes and names as edited, phases as they were before the leg was added (or the single
    // phases, when the five-leg plan was opened from a file).
    private void RemoveFiveLegApproach(SignalDirection direction)
    {
        if (!CanRemoveFiveApproach(direction) || fiveVolumeMatrix?.EndEdit() == false) return;
        var current = ReadFiveLegDraft(allowUnmarked: true);
        if (current.FiveLegGeometry is null) return;
        if (fourLegBeforeDiagonal is { } original && untouchedDiagonal is { } added && current.FiveLegGeometry.Legs.Count == 5 &&
            current.FiveLegGeometry.Legs.FirstOrDefault(leg => leg.Direction == direction) is { } mistaken && DiagonalDraft().AsSpan().SequenceEqual(added))
        {
            LoadTopology(original, mistaken.Clock, added: false);
            fourLegBeforeDiagonal = null;
            untouchedDiagonal = null;
            Changed();
            SetStatus($"{SignalPlanSketch.DiagonalLabel(mistaken.Clock)} 접근로 삭제 · 추가하기 전 입력으로 돌아갔습니다.");
            return;
        }
        var (cleared, lost) = ClearFiveVolumesForRemoval(current, direction);
        if (lost.Length > 0 && AppMessage.Show(this,
            $"{SignalDrawingMap.LegDirectionLabel(FiveSketchClock(direction))} 접근로를 삭제하면 다음 교통량을 0으로 바꿉니다.\n{string.Join(", ", lost)}",
            "접근로 삭제", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        current = cleared;
        var geometry = current.FiveLegGeometry!;
        var removed = geometry.Legs.FirstOrDefault(leg => leg.Direction == direction);
        if (geometry.Legs.Count == 6 && removed is not null)
        {
            LoadTopology(SignalFiveLegGeometry.RemoveSixthLeg(current, direction), removed.Clock, added: false);
            Changed();
            SetStatus($"{ClockLabel(removed.Clock)} 접근로 삭제 · 남은 현시와 진출 방향을 확인하세요.");
            return;
        }
        var remaining = geometry.Legs.Where(leg => leg != removed).ToArray();
        if (geometry.Legs.Count != 5 || removed is null || remaining.Any(leg => !Directions.Contains(leg.Direction) || leg.Clock != SignalDrawingMap.CardinalClock(leg.Direction)))
        {
            AppMessage.Show(this, "동서남북 네 갈래가 남는 대각선 접근로만 삭제할 수 있습니다.", "접근로 삭제", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var before = fourLegBeforeDiagonal;
        var approaches = remaining.Select(leg =>
        {
            var edited = current.Approaches.Single(approach => approach.Direction == leg.Direction);
            return before?.Approaches.FirstOrDefault(approach => approach.Direction == leg.Direction) is { } old
                ? old with { Name = edited.Name, Lanes = edited.Lanes, Left = edited.Left, Through = edited.Through, Right = edited.Right,
                    OpposingLanes = edited.OpposingLanes, AutomaticOpposingLanes = edited.AutomaticOpposingLanes }
                : edited with { BranchDemand = null };
        }).ToArray();
        var stages = (geometry.HasExplicitProtectedPlan ? current.Stages : before?.Stages ?? current.Stages).Select(stage => stage with
        {
            Permissions = stage.Permissions.Where(permission => remaining.Any(leg => leg.Direction == permission.Direction)).ToArray(),
            ThroughLeftWindow = null, ThroughRightWindow = null, AdditionalThroughLeftWindows = null, AdditionalThroughRightWindows = null,
            ConcurrentLeftWindows = null, ConcurrentRightWindows = null,
        }).Where(stage => stage.Permissions.Count > 0).ToArray();
        LoadTopology(current with { Approaches = approaches, Stages = stages, FiveLegGeometry = null }, removed.Clock, added: false);
        fourLegBeforeDiagonal = null;
        Changed();
        SetStatus($"{SignalPlanSketch.DiagonalLabel(removed.Clock)} 접근로 삭제 · 4지 교차로 현시로 돌아갔습니다.");
    }

    private void AddFiveLegDiagonal(int clock)
    {
        var current = ReadFiveLegDraft(allowUnmarked: true);
        if (current.FiveLegGeometry is not { Legs.Count: 5 } geometry || geometry.Legs.Any(leg => leg.Clock == clock)) return;
        var label = SignalPlanSketch.DiagonalLabel(clock);
        var plan = SignalFiveLegGeometry.NewSingleApproachPlan(geometry.Legs.Select(leg => leg.Clock).Append(clock).Order().ToArray());
        var approaches = plan.Approaches.Select(approach =>
            current.Approaches.FirstOrDefault(old => old.Direction == approach.Direction) is { } old
                ? old with
                {
                    BranchDemand = null,
                    RightTiming = geometry.HasExplicitProtectedPlan || old.RightTiming?.NoPedestrianConflict == true ? old.RightTiming :
                        old.RightTiming is { PedestrianGreenDuration: > 0 } timing
                            ? timing with { PedestrianGreenStart = approach.RightTiming!.PedestrianGreenStart } : old.RightTiming,
                }
                : approach with { Name = label, AutomaticOpposingLanes = true, RightTiming = null, Lanes = [new SignalLane(SignalTurn.None)] }).ToArray();
        var mainTimings = geometry.Phases.Zip(current.Stages).Where(pair => pair.First.BranchOnly == SignalThroughRoutes.None && !pair.First.RightOnly)
            .GroupBy(pair => geometry.Legs.Single(leg => leg.Id == pair.First.From).Direction).ToDictionary(group => group.Key, group => group.First().Second);
        var stages = plan.Stages.Select(stage => mainTimings.TryGetValue(stage.Permissions[0].Direction, out var old)
            ? stage with { Green = old.Green, Yellow = old.Yellow, AllRed = old.AllRed, MinimumGreen = old.MinimumGreen }
            : stage with { Green = 0 }).ToArray();
        var newGeometry = plan.FiveLegGeometry!;
        if (geometry.HasExplicitProtectedPlan)
        {
            var pairs = geometry.Phases.Zip(current.Stages).Where(pair => pair.First.BranchOnly == SignalThroughRoutes.None).ToArray();
            var newLeg = newGeometry.Legs.Single(leg => leg.Clock == clock);
            var newNumber = Enumerable.Range(0, 12).FirstOrDefault(number => pairs.All(pair => pair.First.Number != number), -1);
            if (newNumber < 0) throw new InvalidDataException("새 접근로의 현시를 추가할 수 있도록 12개 현시 중 하나를 정리하세요.");
            var phasePlans = pairs.Select(pair => new SignalFilePhase(pair.First.Number,
                newGeometry.Legs.Single(leg => leg.Clock == geometry.Legs.Single(old => old.Id == pair.First.From).Clock).Id,
                false, false) { ExplicitProtected = pair.First.ExplicitProtected, RightOnly = pair.First.RightOnly }).ToArray();
            newGeometry = newGeometry with { Phases = [.. phasePlans, new SignalFilePhase(newNumber, newLeg.Id, false, false)] };
            stages = [.. pairs.Select(pair => pair.Second with
            {
                ThroughLeftWindow = null, ThroughRightWindow = null, AdditionalThroughLeftWindows = null, AdditionalThroughRightWindows = null,
                ConcurrentLeftWindows = null, ConcurrentRightWindows = null,
            }), plan.Stages.Single(stage => stage.For(newLeg.Direction) != SignalTurn.None)];
        }
        LoadTopology(current with { Approaches = approaches, Stages = stages, FiveLegGeometry = newGeometry }, clock, added: true);
        Changed();
        SetStatus($"{label} 접근로를 더해 6지 교차로로 바꿨습니다. 현시와 우회전 신호를 확인하세요.");
    }

    private void AddMovementRows(SignalFiveLegGeometry geometry, IEnumerable<SignalFileMovement> movements)
    {
        var byId = geometry.Legs.ToDictionary(leg => leg.Id);
        foreach (var move in movements)
        {
            var kind = move.Kind switch
            {
                "L" => "좌회전", "T" => "주 직진", "R" => "우회전", "TL" => "직진(좌)", "TR" => "직진(우)", _ => move.Kind,
            };
            var row = fiveOd.Rows[fiveOd.Rows.Add(LegLabel(move.From), $"갈래 {move.To} · {ClockLabel(byId[move.To].Clock)}",
                kind, F(move.Cars), F(move.Heavy), move.Active)];
            row.Tag = move;
            if (!move.Active || move.Kind is not ("L" or "T" or "R" or "TL" or "TR")) row.ReadOnly = true;
        }
    }

    private static SignalTurn FiveLaneTurn(DataGridViewRow row) => Cell(row, 2) switch
    {
        "좌" => SignalTurn.Left, "직" => SignalTurn.Through, "우" => SignalTurn.Right,
        "직·우" => SignalTurn.Through | SignalTurn.Right, _ => SignalTurn.None,
    };

    private static int FiveClock(DataGridViewRow row) => Array.IndexOf(ClockChoices, Cell(row, 2));

    private int FiveSketchClock(SignalDirection direction) => fiveRoads.Rows.Cast<DataGridViewRow>()
        .Select(FiveClock).First(clock => clock >= 0 && SignalFiveLegGeometry.DirectionAt(clock) == direction);

    private void ConfigureFiveExitLanes(SignalPlanSketch plan)
    {
        plan.OppositeExitLaneOverride = direction => FiveRoadRow(direction) is { } row ? ManualOpposingLanes(row, 6) : null;
        plan.HasExit = direction => FiveRoadRow(direction)?.Cells[20].Value is true;
        plan.Channelized = direction => FiveRoadRow(direction)?.Cells[15].Value is true;
        plan.Deceleration = direction =>
        {
            if (FiveRoadRow(direction) is not { } row) return 0;
            var lanes = fiveLanes.Rows.Cast<DataGridViewRow>().Where(lane => Equals(lane.Tag, LegId(row)));
            var hasOuterRight = lanes.LastOrDefault() is { } tail && FiveLaneTurn(tail) == SignalTurn.Right;
            if (TryTime(row, 16, out var length) && length > 0) return length;
            return hasOuterRight && TryTime(row, 13, out var exclusive) ? exclusive : 0;
        };
    }

    private Dictionary<SignalDirection, SignalTurn[]> FiveSketchGeometry()
    {
        var result = new Dictionary<SignalDirection, SignalTurn[]>();
        foreach (DataGridViewRow row in fiveRoads.Rows)
        {
            var clock = FiveClock(row);
            if (clock < 0) continue;
            var hasEntry = row.Cells[19].Value is true;
            var markings = hasEntry
                ? fiveLanes.Rows.Cast<DataGridViewRow>().Where(lane => lane.Tag is int id && id == LegId(row))
                    .Select(FiveLaneTurn).ToArray()
                : [];
            if (markings.Length > 0 || row.Cells[20].Value is true)
                result.TryAdd(SignalFiveLegGeometry.DirectionAt(clock), markings);
        }
        return result;
    }

    private SignalTurn FivePreview(SignalDirection direction)
    {
        if (fivePhases.CurrentRow is not { } phase) return SignalTurn.None;
        var clock = FiveSketchClock(direction);
        var road = fiveRoads.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => FiveClock(row) == clock);
        return road is null ? SignalTurn.None : FivePhaseTurns(phase, road);
    }

    private static void ShowFiveBranchQueue(DataGridViewRow row, SignalBranchQueue? queue)
    {
        var cell = row.Cells[FiveBranchQueueColumn];
        cell.Tag = queue;
        cell.Value = queue is null ? "" : $"주 {F(queue.Main)} · 좌 {F(queue.Left)} · 우 {F(queue.Right)}";
    }

    private void EditFiveBranchQueue()
    {
        if (fiveLanes.CurrentRow is not { } lane || !fiveLanes.EndEdit()) return;
        var saved = lane.Cells[FiveBranchQueueColumn].Tag as SignalBranchQueue;
        var through = FiveLaneTurn(lane) == SignalTurn.Through;
        var left = through && lane.Cells[4].Value is true;
        var right = through && lane.Cells[5].Value is true;
        var main = through && lane.Cells[6].Value is true && (left || right);
        if (!left && !right && saved is null)
            throw new InvalidDataException("차로 구성에서 직진(좌) 또는 직진(우)을 허용한 차로를 선택하세요.");

        using var dialog = new Form
        {
            Text = $"{Cell(lane, 0)} {Cell(lane, 1)}차로 · 방향별 초기대기",
            StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
            ClientSize = new System.Drawing.Size(535, 195), MinimizeBox = false, MaximizeBox = false,
        };
        var fields = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(8) };
        TextBox Add(string label, double amount, bool enabled)
        {
            var box = new TextBox { Text = F(amount), AccessibleName = label, Enabled = enabled, Width = 120 };
            fields.Controls.Add(Note(label));
            fields.Controls.Add(box);
            return box;
        }
        var mainBox = Add("주 직진 (승용차 환산 대수)", saved?.Main ?? 0, main);
        var leftBox = Add("직진(좌) (승용차 환산 대수)", saved?.Left ?? 0, left);
        var rightBox = Add("직진(우) (승용차 환산 대수)", saved?.Right ?? 0, right);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };
        dialog.AcceptButton = Button(actions, "적용", () => Guard(() =>
        {
            static double Read(TextBox box) => box.Enabled ? Parse(box.Text, box.AccessibleName!) : 0;
            var queue = new SignalBranchQueue(Read(mainBox), Read(leftBox), Read(rightBox));
            var total = queue.Main + queue.Left + queue.Right;
            if (queue.Main < 0 || queue.Left < 0 || queue.Right < 0 || total > 1000)
                throw new InvalidDataException("방향별 초기대기를 0 이상으로 입력하고 합계가 1,000 이하인지 확인하세요.");
            ShowFiveBranchQueue(lane, queue);
            lane.Cells[FiveLaneQueueColumn].Value = total;
            dialog.DialogResult = DialogResult.OK;
        }));
        ((Control)dialog.AcceptButton).Enabled = left || right;
        Button(actions, "방향별 입력 해제", () =>
        {
            ShowFiveBranchQueue(lane, null);
            dialog.DialogResult = DialogResult.OK;
        }).Enabled = saved is not null;
        dialog.CancelButton = Button(actions, "취소", () => dialog.DialogResult = DialogResult.Cancel);
        var help = Note("방향별 값을 적용하면 차로 전체 대기량을 합계로 갱신합니다.");
        help.Dock = DockStyle.Top;
        dialog.Controls.Add(fields);
        dialog.Controls.Add(help);
        dialog.Controls.Add(actions);
        DesktopTheme.Apply(dialog);
        if (dialog.ShowDialog(this) == DialogResult.OK) Changed();
    }

    private IEnumerable<(int Lane, SignalDirection Exit)> FiveBranchGuidePaths(SignalDirection direction) =>
        fivePhases.CurrentRow is { } phase ? FiveBranchGuidePaths(phase, direction) : [];

    private IEnumerable<(int Lane, SignalDirection Exit)> FiveBranchGuidePaths(DataGridViewRow phase, SignalDirection direction)
    {
        var clock = FiveSketchClock(direction);
        var road = fiveRoads.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => FiveClock(row) == clock);
        if (road is null || road.Cells[19].Value is not true) yield break;
        var name = Cell(road, 0);
        var routes = SignalThroughRoutes.None;
        if (name == Cell(phase, 1) && Cell(phase, 9) != FiveRightOnlyMode)
        {
            routes = FiveBranchOnly(phase);
            if (Cell(phase, 5).Length > 0 && Cell(phase, 6).Length > 0) routes |= SignalThroughRoutes.Left;
            if (Cell(phase, 7).Length > 0 && Cell(phase, 8).Length > 0) routes |= SignalThroughRoutes.Right;
        }
        if (FivePhaseTurns(phase, road).HasFlag(SignalTurn.Through))
        {
            foreach (var route in new[] { SignalThroughRoutes.Left, SignalThroughRoutes.Right })
                if (!fivePhases.Rows.Cast<DataGridViewRow>().Any(row => Cell(row, 1) == name && FiveBranchOnly(row).HasFlag(route)))
                    routes |= route;
        }
        for (var column = 10; column + 1 < fivePhases.ColumnCount; column += 6)
            if (name == Cell(phase, column))
                routes |= FivePhaseModes.FirstOrDefault(mode => mode.Text == Cell(phase, column + 1)).Routes;
        var lanes = fiveLanes.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, LegId(road))).ToArray();
        for (var index = 0; index < lanes.Length; index++)
        {
            var lane = lanes[index];
            if (FiveLaneTurn(lane) != SignalTurn.Through) continue;
            if (routes.HasFlag(SignalThroughRoutes.Left) && lane.Cells[4].Value is true &&
                fiveBranchDestinations.TryGetValue((direction, SignalThroughRoutes.Left), out var left))
                yield return (index, left);
            if (routes.HasFlag(SignalThroughRoutes.Right) && lane.Cells[5].Value is true &&
                fiveBranchDestinations.TryGetValue((direction, SignalThroughRoutes.Right), out var right))
                yield return (index, right);
        }
    }

    private bool FiveBranchPreview(SignalDirection direction, int laneIndex) =>
        FiveBranchGuidePaths(direction).Any(path => path.Lane == laneIndex);

    private void RefreshFiveLegViews()
    {
        RefreshFivePhaseDestinations();
        var seconds = 0d;
        foreach (DataGridViewRow row in fivePhases.Rows)
            for (var column = 2; column <= 4; column++)
                if (TryTime(row, column, out var time) && time >= 0) seconds += time;
        RefreshSelectedPedestrianTimes(true);
        EstimateFiveCrossingGreens();
        refreshFiveBoard?.Invoke();
        fiveCycle.Text = $"분기 시작은 본 현시의 녹색 시작을 기준으로 입력하세요. 구간이 여러 개면 시작과 녹색시간을 각각 /로 구분하세요.\n분기 전용 현시가 있으면 본 현시의 분기 녹색은 입력한 경우에만 사용합니다. 현시 변경 후 보행녹색을 확인하세요.";
        if (fivePhases.CurrentRow is { } selectedPhase && FiveBranchOnly(selectedPhase) != SignalThroughRoutes.None)
        {
            fiveCycle.Text += $"\n선택한 분기 전용 현시 · {Cell(selectedPhase, 1)} · {Cell(selectedPhase, 9)}. 기준 접근로가 녹색 일부를 사용할 때는 해당 방향의 시작과 녹색시간을 입력하세요.";
            if (Cell(selectedPhase, 10) is { Length: > 0 } concurrent && concurrent != NoConcurrentBranch)
                fiveCycle.Text += $"\n동시 분기 · {concurrent} · {Cell(selectedPhase, 11)}. 동시 분기 시간은 현시 녹색이 시작되는 시점부터 입력합니다. 공란이면 전체 녹색을 사용합니다.";
        }
        else if (fivePhases.CurrentRow is { } mixedPhase && Cell(mixedPhase, 10) is { Length: > 0 } extra && extra != NoConcurrentBranch)
        {
            fiveCycle.Text += $"\n본 현시와 동시 분기 · {extra} · {Cell(mixedPhase, 11)}. 시간 칸이 공란이면 녹색 전체를 사용합니다. KHCS 베타 비교에서 계산할 수 있습니다.";
        }
        else if (fivePhases.CurrentRow is { } mainPhase &&
            Enumerable.Range(5, 4).Any(column => !string.IsNullOrWhiteSpace(Cell(mainPhase, column))) &&
            fiveVolumes.Rows.Cast<DataGridViewRow>().Any(row => Cell(row, 0) == Cell(mainPhase, 1) && row.Cells[7].Value is not true))
        {
            fiveCycle.Text += "\n이 접근로는 직진 통합 계산을 사용합니다. 분기 녹색시간은 신호 계획에 저장됩니다.";
        }
        fiveSketch.Invalidate();
        fivePhaseSketch.Invalidate();
        refreshFiveTabs?.Invoke();
    }

    private PhaseCardStrip.Content FivePhaseCard(int index)
    {
        var row = fivePhases.Rows[index];
        var valid = Enumerable.Range(0, 3).All(field => PhaseTimeProblem(row, field, ranges: true, firstColumn: 2) is null) &&
            (Cell(row, 9) != FiveProtectedMode || FiveProtectedTurns(row).Count > 0);
        return new($"{index + 1}현시", (graphics, box) =>
            DrawPhaseCardDiagram(graphics, box, row.Index, five: true,
                (canvas, vehicleBox) => DrawFivePhaseArrows(canvas, vehicleBox, row)), valid, IsUnenteredPhase(row, 2, 3));
    }

    private static string FormatWindowTimes(SignalBranchWindow? first, IReadOnlyList<SignalBranchWindow>? additional,
        Func<SignalBranchWindow, double> selector) =>
        string.Join(" / ", (first is null ? [] : new[] { first }).Concat(additional ?? []).Select(window => F(selector(window))));

    private static SignalThroughRoutes FiveBranchOnly(DataGridViewRow row) =>
        FivePhaseModes.FirstOrDefault(mode => mode.Text == Cell(row, 9)).Routes;

    private static SignalBranchWindow[] ReadBranchWindows(DataGridViewRow row, int column)
    {
        var start = Cell(row, column);
        var green = Cell(row, column + 1);
        if (string.IsNullOrWhiteSpace(start) && string.IsNullOrWhiteSpace(green)) return [];
        var starts = start.Split('/', StringSplitOptions.TrimEntries);
        var greens = green.Split('/', StringSplitOptions.TrimEntries);
        if (starts.Length != greens.Length || starts.Contains("") || greens.Contains(""))
            throw new InvalidDataException($"{row.Index + 1}현시의 분기 시작과 녹색시간을 구간마다 하나씩 입력하세요.");
        return starts.Zip(greens, (s, g) => new SignalBranchWindow(Parse(s, "분기 시작"), Parse(g, "분기 녹색시간"))).ToArray();
    }

    private SignalInput ReadFiveLegInput() => ReadFiveLegDraft(allowUnmarked: false);

    private void EditFiveLaneMovements(int? selectedOrigin)
    {
        var model = ReadFiveMovementLayout();
        using var editor = new SignalGuidePathDialog(model, selectedOrigin);
        if (editor.ShowDialog(this) == DialogResult.OK) ApplyFiveMovementLayout(editor.Lanes, editor.Paths);
    }

    private SignalInput ReadFiveMovementLayout(bool strictCounts = false)
    {
        var geometry = fiveLegTemplate!.FiveLegGeometry!;
        foreach (var grid in new[] { fiveRoads, fiveLanes, fiveVolumes })
            if (!grid.EndEdit()) throw new InvalidDataException("편집 중인 접근로·차로와 교통량을 확인하세요.");
        var legs = ReadFiveLegs(geometry, fiveRoads.Rows.Cast<DataGridViewRow>().ToDictionary(LegId));
        var laneRows = fiveLanes.Rows.Cast<DataGridViewRow>().ToLookup(LegId);
        var volumeRows = fiveVolumes.Rows.Cast<DataGridViewRow>().ToDictionary(LegId);
        var branches = new List<SignalFileBranch>();
        var approaches = legs.Select(leg =>
        {
            var flow = volumeRows[leg.Id];
            SignalVolume Demand(int first, int bus) => new(Count(first), Count(first + 1), Count(bus));
            double Count(int column) => strictCounts ? Value(flow, column) : TryTime(flow, column, out var value) && value > 0 ? value : 0;
            var markings = laneRows[leg.Id].Select((lane, index) =>
            {
                if (FiveLaneBranch(lane, index + 1) is { } branch) branches.Add(branch);
                return new SignalLane(FiveLaneTurn(lane));
            }).ToArray();
            return new SignalApproach
            {
                Direction = leg.Direction, Lanes = markings, Left = Demand(1, 12), Through = Demand(3, 13), Right = Demand(5, 14),
                BranchDemand = leg.HasEntry && (!strictCounts || flow.Cells[7].Value is true) ? new(Demand(8, 15), Demand(10, 16)) : null,
            };
        }).ToArray();
        return new SignalInput { Approaches = approaches, FiveLegGeometry = geometry with
            { Legs = legs, Branches = branches, Movements = ReadFiveMovements(), GuidePaths = fiveGuidePaths } };
    }

    private static SignalFileBranch? FiveLaneBranch(DataGridViewRow lane, int number) =>
        lane.Cells[4].Value is true || lane.Cells[5].Value is true
            ? new(LegId(lane), number, lane.Cells[4].Value is true, lane.Cells[5].Value is true, lane.Cells[6].Value is true)
            : null;

    private void ApplyFiveMovementLayout(IReadOnlyDictionary<int, FiveLegLaneMovement[]> lanes, IReadOnlyList<SignalGuidePath> paths)
    {
        var rows = fiveLanes.Rows.Cast<DataGridViewRow>().ToLookup(LegId);
        var updates = 0;
        var splitQueues = 0;
        var removedLines = (fiveGuidePaths ?? []).Count(old => !paths.Any(path => path.Movement == old.Movement && path.ToLane == old.ToLane));
        var wasLoading = loading;
        loading = true;
        try
        {
            foreach (var (id, assignments) in lanes)
            {
                foreach (var (row, assignment) in rows[id].Zip(assignments))
                {
                    var left = assignment.HasBranch && assignment.Allows("TL");
                    var right = assignment.HasBranch && assignment.Allows("TR");
                    var main = assignment.HasBranch && assignment.Allows("T");
                    if (FiveLaneTurn(row) == assignment.Turns && (row.Cells[4].Value is true) == left &&
                        (row.Cells[5].Value is true) == right && (row.Cells[6].Value is true) == main) continue;
                    if (row.Cells[FiveBranchQueueColumn].Tag is SignalBranchQueue queue &&
                        (queue.Left > 0 && !left || queue.Right > 0 && !right || queue.Main > 0 && !assignment.Allows("T")))
                    {
                        row.Cells[FiveBranchQueueColumn].Tag = null;
                        row.Cells[FiveBranchQueueColumn].Value = "";
                        splitQueues++;
                    }
                    row.Cells[2].Value = assignment.Turns == SignalTurn.None ? FiveLaneChoices[0] : SignalAnalysis.TurnName(assignment.Turns);
                    row.Cells[4].Value = left;
                    row.Cells[5].Value = right;
                    row.Cells[6].Value = main;
                    if (assignment.HasBranch && LegRow(fiveVolumes, id) is { } volume) volume.Cells[7].Value = true;
                    updates++;
                }
            }
        }
        finally { loading = wasLoading; }
        if (updates == 0 && (fiveGuidePaths ?? []).SequenceEqual(paths)) return;
        fiveGuidePaths = paths.Count == 0 ? null : paths;
        Changed();
        var status = $"차로 이동류 {updates}개 수정 · 확정 유도선 {paths.Count}개";
        if (removedLines > 0) status += $" · 기존 연결 {removedLines}개 정리";
        if (splitQueues > 0) status += $" · {splitQueues}개 차로의 합계 대기 유지, 방향별 초기대기 재확인";
        SetStatus(removedLines > 0 || splitQueues > 0 ? status : null);
    }

    private SignalFileMovement[] ReadFiveMovements()
    {
        if (!fiveOd.EndEdit())
            throw new InvalidDataException("편집 중인 기종점 교통량을 확인하세요.");
        return fiveOd.Rows.Cast<DataGridViewRow>().Select(row =>
        {
            var movement = (SignalFileMovement)row.Tag!;
            return movement is { Active: true, Kind: "L" or "T" or "R" or "TL" or "TR" }
                ? movement with { Cars = Value(row, 3), Heavy = Value(row, 4) }
                : movement;
        }).ToArray();
    }

    private static SignalFileLeg[] ReadFiveLegs(SignalFiveLegGeometry geometry, IReadOnlyDictionary<int, DataGridViewRow> roadRows)
    {
        var legs = geometry.Legs.Select(leg =>
        {
            var clock = FiveClock(roadRows[leg.Id]);
            return leg with
            {
                Clock = clock, Direction = SignalFiveLegGeometry.DirectionAt(clock),
                HasEntry = roadRows[leg.Id].Cells[19].Value is true,
                HasExit = roadRows[leg.Id].Cells[20].Value is true,
            };
        }).ToArray();
        if (legs.Select(leg => leg.Clock).Distinct().Count() != legs.Length)
            throw new InvalidDataException("접근로의 갈래 방위를 서로 다르게 지정하세요.");
        return legs;
    }

    private SignalInput ReadFiveLegDraft(bool allowUnmarked)
    {
        var template = fiveLegTemplate!;
        var geometry = template.FiveLegGeometry!;
        foreach (var grid in new[] { fiveRoads, fiveVolumes, fiveLanes, fivePhases })
            if (!grid.EndEdit()) throw new InvalidDataException("편집 중인 교차로 입력값을 확인하세요.");
        var movements = ReadFiveMovements();
        var roadRows = fiveRoads.Rows.Cast<DataGridViewRow>().ToDictionary(LegId);
        var legs = ReadFiveLegs(geometry, roadRows);
        var volumes = fiveVolumes.Rows.Cast<DataGridViewRow>().ToDictionary(LegId);
        var lanes = fiveLanes.Rows.Cast<DataGridViewRow>().ToLookup(LegId);
        var branches = new List<SignalFileBranch>();
        var approaches = geometry.Legs.Zip(legs, (original, leg) =>
        {
            var row = roadRows[leg.Id];
            var flow = volumes[leg.Id];
            var laneInput = lanes[leg.Id].Select((lane, index) =>
            {
                var left = lane.Cells[4].Value is true;
                var right = lane.Cells[5].Value is true;
                var main = lane.Cells[6].Value is true;
                var marking = FiveLaneTurn(lane);
                if (marking == SignalTurn.None && !allowUnmarked) throw new InvalidDataException($"{LegLabel(leg.Id)}의 {index + 1}차로 노면 방향을 선택하세요.");
                if ((left || right || main) && marking != SignalTurn.Through)
                    throw new InvalidDataException($"{LegLabel(leg.Id)}의 분기 표기는 직진 차로에 지정하세요.");
                if (main && !left && !right)
                    throw new InvalidDataException($"{LegLabel(leg.Id)}의 {index + 1}차로에서 주 직진과 함께 사용할 분기를 선택하세요.");
                if (FiveLaneBranch(lane, index + 1) is { } branch) branches.Add(branch);
                return new SignalLane(marking, Value(lane, 3), Value(lane, FiveLaneQueueColumn))
                {
                    BranchQueue = lane.Cells[FiveBranchQueueColumn].Tag as SignalBranchQueue,
                };
            }).ToArray();
            SignalVolume Demand(int column, int busColumn) => new(Value(flow, column), Value(flow, column + 1), Value(flow, busColumn));
            var branchLeft = Demand(8, 15);
            var branchRight = Demand(10, 16);
            var analyzeBranches = flow.Cells[7].Value is true;
            if (!analyzeBranches && (!branchLeft.IsEmpty() || !branchRight.IsEmpty()))
                throw new InvalidDataException($"{LegLabel(leg.Id)}에서 분기별 분석을 선택하세요.");
            var rightMode = Cell(row, FiveRightModeColumn);
            var dedicatedRight = UsesDedicatedRight(row, five: true);
            var crosswalkSignalized = row.Cells[FiveCrosswalkColumn].Tag as bool?;
            var noPedestrianConflict = !dedicatedRight && rightMode != NoRedRight && UsesNoPedestrianConflict(row, five: true);
            var crosswalk = Cell(row, FiveCrosswalkColumn).Length == 0 ? 0 : Value(row, FiveCrosswalkColumn);
            var rightStorage = Cell(row, 13).Length == 0 ? 0 : Value(row, 13);
            var islandStorage = Cell(row, 14).Length == 0 ? 0 : Value(row, 14);
            var hasIsland = row.Cells[15].Value is true;
            if (laneInput.Length == 0) throw new InvalidDataException($"{LegLabel(leg.Id)}의 차로를 입력하세요.");
            var tail = laneInput[^1].Turns;
            var shared = SignalTurn.Through | SignalTurn.Right;
            double? auxiliaryLength = Cell(row, 16).Length == 0 ? null : Value(row, 16);
            double? auxiliaryWidth = Cell(row, 17).Length == 0 ? null : Value(row, 17);
            var auxiliaryQueue = Cell(row, 18).Length == 0 ? 0 : Value(row, 18);
            SignalRightGeometry? rightGeometry = null;
            if (auxiliaryLength.HasValue || hasIsland && tail.HasFlag(SignalTurn.Through))
            {
                if ((tail != SignalTurn.Through && tail != shared) ||
                    branches.Any(mark => mark.From == leg.Id && mark.Lane == laneInput.Length))
                    throw new InvalidDataException($"{LegLabel(leg.Id)} 우회전 부가차로·교통섬에 인접한 직진 또는 직·우 차로를 확인하세요.");
                rightGeometry = new(rightStorage, islandStorage, auxiliaryLength, tail == SignalTurn.Through, auxiliaryQueue, auxiliaryWidth);
                laneInput[^1] = laneInput[^1] with { Turns = shared };
            }
            else if (auxiliaryWidth.HasValue || auxiliaryQueue != 0)
                throw new InvalidDataException($"{LegLabel(leg.Id)} 우회전 부가차로 길이를 입력하세요.");
            var originalApproach = template.Approaches.Single(a => a.Direction == original.Direction);
            return originalApproach with
            {
                Direction = leg.Direction, Name = Cell(row, 1), Phf = Value(row, 3),
                Grade = Value(row, 4), LeftRadius = ReadLeftRadius(row, 5), OpposingLanes = ReadOpposingLanes(row, 6, fiveSketch, leg.Direction, 1),
                AutomaticOpposingLanes = Cell(row, 6).Length == 0,
                RightTiming = noPedestrianConflict
                    ? rightGeometry is null && originalApproach.RightTiming is null && crosswalkSignalized is null &&
                        row.Cells[FiveRightModeColumn].Tag is not true ? null
                        : new(0, 0, rightGeometry?.StorageMetres ?? 0, rightGeometry) { NoPedestrianConflict = true } :
                    rightGeometry is null && Cell(row, 7).Length == 0 && Cell(row, 8).Length == 0 ? null :
                        new(Value(row, 7), Value(row, 8), rightGeometry?.StorageMetres ?? 0, rightGeometry),
                ProhibitRightOnRed = !dedicatedRight && rightMode == NoRedRight,
                DedicatedRightSignal = dedicatedRight,
                KhcsRightSignalGreen = dedicatedRight && Cell(row, 12).Length > 0 ? Value(row, 12) : null,
                KhcsExclusiveRightStorage = rightGeometry is null && (rightStorage != 0 || islandStorage != 0 || hasIsland)
                    ? new(rightStorage, islandStorage, hasIsland) : null,
                GreenArrival = Cell(row, 9).Length == 0 ? null : Value(row, 9),
                UpstreamSaturation = Cell(row, 10).Length == 0 ? null : Value(row, 10),
                UnassignedInitialQueue = RemainingQueue(original.Direction, laneInput),
                Lanes = laneInput, Left = Demand(1, 12), Through = Demand(3, 13), Right = Demand(5, 14),
                BranchDemand = analyzeBranches ? new(branchLeft, branchRight) : null,
                CrosswalkMetres = crosswalk, CrosswalkSignalized = crosswalkSignalized,
                SurveyedCrosswalkTiming = ReadSurveyedCrosswalk(row),
                PedestrianPhasesUnassigned = PedestrianPhasesAreUnassigned(row),
            };
        }).ToArray();
        var assigned = fivePhases.Rows.Cast<DataGridViewRow>().Select(row => legs.SingleOrDefault(leg => LegLabel(leg.Id) == Cell(row, 1))
            ?? throw new InvalidDataException("현시의 접근로를 선택하세요.")).ToArray();
        var mainPhases = geometry.Phases.Where(phase => phase.BranchOnly == SignalThroughRoutes.None && !phase.RightOnly)
            .GroupBy(phase => phase.From).ToDictionary(group => group.Key, group => group.First());
        var explicitPlan = fivePhases.Rows.Cast<DataGridViewRow>().Any(row => Cell(row, 9) == FiveProtectedMode);
        var phases = fivePhases.Rows.Cast<DataGridViewRow>().Select((row, index) =>
        {
            var owner = assigned[index].Id;
            var branchOnly = FiveBranchOnly(row);
            var rightOnly = Cell(row, 9) == FiveRightOnlyMode;
            var explicitProtected = Cell(row, 9) == FiveProtectedMode;
            var number = ((int Number, SignalStage Stage))row.Tag!;
            var concurrent = ReadConcurrent(10);
            var additional = new List<SignalBranchPhasePermission>();
            for (var slot = 0; slot < legs.Length - 2; slot++)
            {
                var column = 16 + 6 * slot;
                var branch = ReadConcurrent(column);
                var left = ReadBranchWindows(row, column + 2);
                var right = ReadBranchWindows(row, column + 4);
                if (branch is not null)
                    additional.Add(branch with { LeftWindows = left.Length == 0 ? null : left, RightWindows = right.Length == 0 ? null : right });
                else if (left.Length + right.Length > 0)
                    throw new InvalidDataException($"{index + 1}현시의 추가 분기 시간에 해당하는 접근로를 지정하세요.");
            }
            var phase = branchOnly == SignalThroughRoutes.None && !rightOnly && mainPhases.TryGetValue(owner, out var main)
                ? main with { Number = number.Number, ConcurrentBranch = concurrent }
                : new SignalFilePhase(number.Number, owner, false, false, branchOnly, concurrent) { RightOnly = rightOnly };
            return phase with { ExplicitProtected = explicitProtected, AdditionalConcurrentBranches = additional.Count == 0 ? null : additional.ToArray() };

            SignalBranchPhasePermission? ReadConcurrent(int column)
            {
                var extraApproach = Cell(row, column);
                var extraMode = Cell(row, column + 1);
                if (extraApproach is "" or NoConcurrentBranch && extraMode is "" or NoConcurrentBranch) return null;
                var extraLeg = legs.SingleOrDefault(leg => LegLabel(leg.Id) == extraApproach);
                var routes = FivePhaseModes.FirstOrDefault(mode => mode.Text == extraMode).Routes;
                if (extraLeg is null || routes == SignalThroughRoutes.None)
                    throw new InvalidDataException($"{index + 1}현시의 동시 분기 접근로와 허용 이동을 함께 지정하세요.");
                return new(extraLeg.Id, routes);
            }
        }).ToArray();
        var mainOwners = phases.Where(phase => phase.BranchOnly == SignalThroughRoutes.None && !phase.RightOnly).Select(phase => phase.From).ToArray();
        if (!explicitPlan && (mainOwners.Length != legs.Length || mainOwners.Distinct().Count() != legs.Length))
            throw new InvalidDataException("접근로별 본 현시를 한 번씩 지정하세요.");
        var stages = fivePhases.Rows.Cast<DataGridViewRow>().Select((row, index) =>
        {
            var left = ReadBranchWindows(row, 5);
            var right = ReadBranchWindows(row, 7);
            var unserved = phases[index].KhcsUnservedMainBranches;
            if (left.Length > 0) unserved &= ~SignalThroughRoutes.Left;
            if (right.Length > 0) unserved &= ~SignalThroughRoutes.Right;
            if (unserved != phases[index].KhcsUnservedMainBranches)
                phases[index] = phases[index] with { KhcsUnservedMainBranches = unserved };
            var concurrentLeft = ReadBranchWindows(row, 12);
            var concurrentRight = ReadBranchWindows(row, 14);
            var direction = assigned[index].Direction;
            var mainRight = Cell(row, 9) == FiveMainWithRightMode ||
                approaches.Single(a => a.Direction == direction).DedicatedRightSignal &&
                !phases.Any(phase => phase.RightOnly && phase.From == assigned[index].Id);
            return ((ValueTuple<int, SignalStage>)row.Tag!).Item2 with
            {
                PedestrianCrossings = ReadPhaseCrossings(row, true)?.Where(crossing =>
                    approaches.Any(approach => approach.Direction == crossing && HasFiveCrosswalk(crossing) &&
                        approach.CrosswalkSignalized != false)).ToArray(),
                Green = Value(row, 2), Yellow = Value(row, 3), AllRed = Value(row, 4),
                ThroughLeftWindow = left.FirstOrDefault(), ThroughRightWindow = right.FirstOrDefault(),
                AdditionalThroughLeftWindows = left.Length > 1 ? left[1..] : null,
                AdditionalThroughRightWindows = right.Length > 1 ? right[1..] : null,
                ConcurrentLeftWindows = concurrentLeft.Length > 0 ? concurrentLeft : null,
                ConcurrentRightWindows = concurrentRight.Length > 0 ? concurrentRight : null,
                Permissions = phases[index].ExplicitProtected
                    ? FiveProtectedTurns(row).Select(pair => new SignalPermission(legs.Single(leg => leg.Id == pair.Key).Direction, pair.Value)).ToArray()
                    : phases[index].RightOnly ? [new(direction, SignalTurn.Right)] : phases[index].BranchOnly == SignalThroughRoutes.None
                    ? [new(direction, SignalTurn.Left | SignalTurn.Through | (mainRight ? SignalTurn.Right : SignalTurn.None))] : [],
            };
        }).ToArray();
        return ReadBasic(approaches) with { Stages = stages, FiveLegGeometry = geometry with
            { Legs = legs, Branches = branches, Phases = phases, Movements = movements, GuidePaths = fiveGuidePaths } };
    }
}
