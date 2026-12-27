using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;


internal sealed partial class SignalWindow
{
    private static SignalInput NewSignalInput()
    {
        var input = SignalExamples.FourLegBlank(lanes: false);
        return input with
        {
            Approaches = input.Approaches.Select(a => a with { AutomaticOpposingLanes = true, RightTiming = null }).ToArray(),
            Stages = input.Stages.Select(stage => stage with { Green = 0, Yellow = SignalStage.DefaultYellowSeconds, AllRed = 0, MinimumGreen = 0 }).ToArray(),
        };
    }

    private void LoadInput(SignalInput input, string? file)
    {
        resultTableValues.Clear();
        bulkPhfUndo = null;
        permissiveNoticeDirection = null;
        permissiveNotice.Hide();
        fourLegBeforeDiagonal = null;
        ApplyInput(input, file, input.FiveLegGeometry is null ? inputPage : lanePage);
    }

    private void LoadTopology(SignalInput input, int clock, bool added)
    {
        var precedingPlan = fiveLegTemplate is null ? sketch : fiveSketch;
        using var departure = added ? null : precedingPlan?.CaptureDepartingApproach(clock);
        bulkPhfUndo = null;
        const int setRedraw = 0x000B;
        var selectedPage = tabs.SelectedTab ?? lanePage;
        var direction = fiveLegTemplate?.FiveLegGeometry is { } old
            ? old.Legs.FirstOrDefault(leg => leg.Id == FiveLegTab(fiveLegTabs))?.Direction
            : LaneTabDirection;
        var previousEditor = fiveLegTemplate is null ? laneEditor : fiveLaneEditor;
        var offset = previousEditor?.AutoScrollPosition ?? Point.Empty;
        var tabHandle = tabs.IsHandleCreated && tabs.Visible ? tabs.Handle : IntPtr.Zero;
        if (tabHandle != IntPtr.Zero) SendTabMessage(tabHandle, setRedraw, IntPtr.Zero, IntPtr.Zero);
        tabs.SuspendLayout();
        try
        {
            ApplyInput(input, path, selectedPage);
            if (input.FiveLegGeometry is null) fourLegBeforeDiagonal = null;
            if (direction is { } selected)
            {
                if (input.FiveLegGeometry is { } geometry)
                {
                    if (geometry.Legs.FirstOrDefault(leg => leg.Direction == selected) is { } surviving)
                        selectFiveLeg?.Invoke(surviving.Id);
                }
                else SelectLaneDirection(selected);
            }
        }
        finally
        {
            tabs.ResumeLayout(performLayout: true);
            if (selectedPage == lanePage && (fiveLegTemplate is null ? laneEditor : fiveLaneEditor) is { } editor)
                editor.AutoScrollPosition = new Point(-offset.X, -offset.Y);
            if (tabHandle != IntPtr.Zero && tabs.IsHandleCreated && tabs.Handle == tabHandle)
            {
                SendTabMessage(tabHandle, setRedraw, (IntPtr)1, IntPtr.Zero);
                tabs.Invalidate(invalidateChildren: true);
            }
        }
        var currentPlan = fiveLegTemplate is null ? sketch : fiveSketch;
        currentPlan?.DisplayApproachChange(clock, added, departure);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendTabMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    private void SetTopologyViews(bool multiLeg)
    {
        foreach (var (cardinal, multi) in new[]
        {
            (cardinalLaneView, fiveLaneView), (cardinalPhaseView, fivePhaseView), (cardinalTrafficView, fiveTrafficView),
        })
        {
            cardinal.Visible = !multiLeg;
            multi.Visible = multiLeg;
        }
        EnsureCardinalMovementEditor();
    }

    private void ApplyInput(SignalInput input, string? file, TabPage selectedPage)
    {
        phaseCards?.ClearTimingHighlight();
        fiveCards?.ClearTimingHighlight();
        loading = true;
        loadingFile = true;
        crossingBaseline = null;
        timingEntry = null;
        try
        {
            fiveLegTemplate = input.FiveLegGeometry is null ? null : input;
            optimizeDelay.Enabled = fiveLegTemplate is null;
            unassignedQueues = input.Approaches.Where(a => a.UnassignedInitialQueue.HasValue)
                .ToDictionary(a => a.Direction, a => a.UnassignedInitialQueue!.Value);
            rightGeometries = input.Approaches.Where(a => a.RightTiming?.Geometry is not null)
                .ToDictionary(a => a.Direction, a => a.RightTiming!.Geometry!);
            queueImportNote.Text = QueueImportMessage(input);
            queueImportNote.Visible = queueImportNote.Text.Length > 0;
            LoadSurveyOptions(input);
            LoadBasic(input);
            if (fiveLegTemplate is not null)
            {
                ShowFiveLegInput(input);
                SetTopologyViews(multiLeg: true);
                fiveCards?.RefreshCards();
                loadingFile = false;
                if (input.AutomaticPedestrianGreen) RefreshFiveLegViews();
                else RefreshSelectedPedestrianTimes(true);
                path = file;
                dirty = false;
                ClearResult();
                tabs.SelectedTab = selectedPage;
                SetStatus("접근로별 단독현시의 차로·교통량·신호시간을 입력하세요.");
                return;
            }
            SetTopologyViews(multiLeg: false);
            legacyBusApproaches = input.Approaches.Where(a => a.LegacyRightBusLane).Select(a => a.Direction).ToHashSet();
            emptyLegs.Clear();
            emptyLegs.UnionWith(input.Approaches.Where(a => a.Lanes.Count == 0).Select(a => a.Direction));
            lanes.Rows.Clear();
            phaseCards?.ResetTimeEdits();
            phases.Rows.Clear();
            foreach (var direction in Directions)
            {
                var approach = input.Approaches.SingleOrDefault(a => a.Direction == direction) ?? new SignalApproach { Direction = direction, AutomaticOpposingLanes = true };
                foreach (var lane in approach.Lanes) AddLane(direction, lane);
                var row = traffic.Rows[(int)direction];
                row.Cells[8].Tag = null;
                object?[] values = [approach.Name, approach.Left.Cars, approach.Left.Heavy, approach.Through.Cars, approach.Through.Heavy,
                    approach.Phf.ToString("0.00###############"), F(approach.Grade), F(approach.LeftRadius),
                    approach.AutomaticOpposingLanes ? "" : approach.OpposingLanes, approach.UpstreamSaturation is double v ? F(v) : "",
                    approach.GreenArrival is double arrival ? F(arrival) : ""];
                for (var i = 0; i < values.Length; i++) row.Cells[i + 1].Value = values[i];
                row.Cells[LeftModeColumn].Value = approach.CombinedLeft ? CombinedLeft : approach.PermissiveLeft ? PermissiveLeft : ProtectedLeft;
                row.Cells[LeftBusColumn].Value = approach.Left.Buses;
                row.Cells[ThroughBusColumn].Value = approach.Through.Buses;
                uTurnTraffic[1, (int)direction].Value = approach.UTurn.Cars;
                uTurnTraffic[2, (int)direction].Value = approach.UTurn.Heavy;
                uTurnTraffic[UTurnBusColumn, (int)direction].Value = approach.UTurn.Buses;
                var uTurnMode = (DataGridViewComboBoxCell)uTurnTraffic[UTurnModeColumn, (int)direction];
                if (approach.UTurnTiming is { IncludesProtectedLeft: false } && !uTurnMode.Items.Contains(UTurnPedestrianGreen))
                    uTurnMode.Items.Insert(1, UTurnPedestrianGreen);
                if (approach.DedicatedUTurnSignal && !uTurnMode.Items.Contains(UTurnDedicated)) uTurnMode.Items.Add(UTurnDedicated);
                uTurnMode.Value = approach.DedicatedUTurnSignal ? UTurnDedicated : approach.UTurnTiming switch
                    { null => UTurnLeftGreen, { IncludesProtectedLeft: true } => UTurnBothGreens, _ => UTurnPedestrianGreen };
                uTurnTraffic[4, (int)direction].Value = approach.UTurnTiming is { } uTurnTiming ? F(uTurnTiming.PedestrianGreenStart) : "";
                uTurnTraffic[5, (int)direction].Value = approach.UTurnTiming is { } uTurnPlan ? F(uTurnPlan.PedestrianGreenDuration) : "";
                uTurnTraffic[UTurnZoneColumn, (int)direction].Value = approach.UTurnTiming is { } zone ? F(zone.ZoneMetres) : "";
                uTurnTraffic[UTurnAuxColumn, (int)direction].Value = approach.UTurnTiming is { AuxiliaryMetres: > 0 } aux ? F(aux.AuxiliaryMetres) : "";
                var rightRow = rightTraffic.Rows[(int)direction];
                rightRow.Cells[1].Value = approach.Right.Cars;
                rightRow.Cells[2].Value = approach.Right.Heavy;
                rightRow.Cells[RightBusColumn].Value = approach.Right.Buses;
                rightRow.Cells[3].Value = approach.RightTiming is { PedestrianGreenDuration: > 0 } timing ? F(timing.PedestrianGreenStart) : "";
                rightRow.Cells[4].Value = approach.RightTiming is { PedestrianGreenDuration: > 0 } plan ? F(plan.PedestrianGreenDuration) : "";
                LoadSurveyedCrosswalk(rightRow, approach.SurveyedCrosswalkTiming, approach.PedestrianPhasesUnassigned);
                var auxiliary = approach.RightTiming?.Geometry?.AuxiliaryMetres ?? approach.RightTiming?.StorageMetres ?? 0;
                var island = approach.RightTiming?.Geometry?.IslandMetres ?? 0;
                rightRow.Cells[5].Value = auxiliary != 0 ? F(auxiliary) : "";
                rightRow.Cells[RightAuxiliaryQueueColumn].Value = approach.RightTiming?.Geometry is { AuxiliaryInitialQueue: > 0 } bay
                    ? F(bay.AuxiliaryInitialQueue) : "";
                rightRow.Cells[RightAuxiliaryWidthColumn].Value = approach.RightTiming?.Geometry?.AuxiliaryLaneWidth is double bayWidth
                    ? F(bayWidth) : "";
                rightRow.Cells[RightIslandColumn].Value = island != 0 ? F(island) : "";
                // Files without drawing data: a leg with an island wait space is drawn channelised.
                rightRow.Cells[RightChannelizedColumn].Value = approach.Drawing?.Channelized ?? island > 0 ? Channelized : NotChannelized;
                rightRow.Cells[ExitAccelerationColumn].Value = approach.Drawing is { AccelerationMetres: > 0 } drawn ? F(drawn.AccelerationMetres) : "";
                rightRow.Cells[DecelerationDrawingColumn].Value = approach.Drawing is { DecelerationMetres: > 0 } slowed ? F(slowed.DecelerationMetres) : "";
                rightRow.Cells[CrosswalkColumn].Tag = approach.CrosswalkSignalized;
                rightRow.Cells[CrosswalkColumn].Value = approach.CrosswalkMetres > 0 ? F(approach.CrosswalkMetres) : "";
                rightRow.Cells[RightModeColumn].Value = LoadRightOperation(input, approach, RedRight);
                LoadRightOperationOverride(rightRow.Cells[RightModeColumn], approach);
                rightRow.Cells[KhcsRightGreenColumn].Value = approach.KhcsRightSignalGreen is double green ? F(green) : "";
            }
            foreach (var stage in input.Stages) AddStage(stage);
            RefreshViews();
            phaseCards?.RefreshCards();
            loadingFile = false;
            if (input.AutomaticPedestrianGreen) RefreshViews();
            else RefreshSelectedPedestrianTimes(false);
            path = file;
            dirty = false;
            ClearResult();
            tabs.SelectedTab = selectedPage;
            var opened = file is null ? "편람 예제 발췌 또는 교차로 조건을 입력하세요." : $"{Path.GetFileName(file)} 열기 완료 · 입력값을 확인하세요.";
            if (CalculationLimit(input) is { } limit)
                opened += " · " + limit;
            SetStatus(opened);
        }
        finally { loading = false; loadingFile = false; }
    }

    internal void Open(string? requested = null)
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        Guard(() =>
        {
            if (DiamondFiles.ReadSinglePointSignalDraft(file) is { } draft)
            {
                ApplyOpenedSignal(file, draft, singlePointDraft: true);
                return;
            }
            if (!SignalFiles.IsSignal(file)) { windows.Start(file); return; }
            ApplyOpenedSignal(file, SignalFiles.ReadForAnalysis(file));
        });
    }

    internal void OpenPreparedSignal(string file, SignalInput input, bool singlePointDraft) =>
        Guard(() => ApplyOpenedSignal(file, input, singlePointDraft));

    private void ApplyOpenedSignal(string file, SignalInput input, bool singlePointDraft = false)
    {
        if (!ConfirmLeave()) return;
        if (singlePointDraft)
        {
            LoadInput(input, null);
            windows.RememberImportedSource(this, file);
            SetStatus($"{Path.GetFileName(file)} · 1점 교차형 기본정보 가져오기 완료. 접근로·교통량·현시를 입력하세요.");
            return;
        }

        var imported = !HighwayFiles.IsProjectPath(file);
        LoadInput(input, imported ? null : file);
        RecentFiles.AddOpened(file);
        if (input.Approaches.Any(a => a.UnassignedInitialQueue.HasValue))
            SetStatus($"{Path.GetFileName(file)} 열기 완료 · 차로 구성에서 초기대기 합계를 배정하세요.");
        else if (imported)
            SetStatus($"{Path.GetFileName(file)} 가져오기 완료 · {CalculationLimit(input) ?? ".khca26으로 저장할 수 있습니다."}");
        if (MissingVolumeMessage() is { } missing)
            AppMessage.Show(this, missing, "교통량 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private bool Save(bool saveAs = false)
    {
        var location = path;
        // The tab and the file are named after the intersection (user decision 2026-12-01): the first save suggests
        // 교차로명, and after 교차로명 changes the next save writes a file of the new name beside the old one, which is kept.
        var intersection = string.Concat(name.Text.Trim().Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        var chooseFolder = false;
        if (location is null || saveAs)
        {
            using var dialog = SaveLocation.CreateDialog(Program.SaveProjectFilter, "khca26", intersection);
            if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return false;
            location = dialog.FileName;
            chooseFolder = true;
        }
        else if (!HighwayFiles.IsLegacyProjectPath(location) && intersection.Length > 0 && !string.Equals(Path.GetFileNameWithoutExtension(location), intersection, StringComparison.OrdinalIgnoreCase))
        {
            var renamed = Path.Combine(Path.GetDirectoryName(location) ?? "", intersection + HighwayFiles.ProjectExtension);
            if (File.Exists(renamed) && AppMessage.Show(this, $"같은 이름의 파일이 있습니다. 덮어쓸까요?\n{renamed}", "저장",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return false;
            location = renamed;
        }

        if (ProjectSavePath.Resolve(this, location, out var migration) is not { } target) return false;
        location = target;
        return Guard(() =>
        {
            var input = ReadInput();
            SignalFiles.Write(location, input);
            if (fiveLegTemplate is null)
            {
                foreach (var approach in input.Approaches.Where(a => a.UnassignedInitialQueue is null))
                    unassignedQueues.Remove(approach.Direction);
            }
            else
            {
                foreach (var (leg, approach) in fiveLegTemplate.FiveLegGeometry!.Legs.Zip(input.Approaches)
                    .Where(pair => pair.Second.UnassignedInitialQueue is null))
                    unassignedQueues.Remove(leg.Direction);
            }
            var queueNote = fiveLegTemplate is null ? queueImportNote : fiveQueueImportNote;
            if (queueNote is not null)
            {
                queueNote.Text = QueueImportMessage(input);
                queueNote.Visible = queueNote.Text.Length > 0;
            }
            path = location;
            if (chooseFolder) SaveLocation.RememberFile(location);
            RecentFiles.Add(location);
            dirty = false;
            SetStatus(migration + "저장 완료");
        });
    }
    private bool ConfirmLeave() => !dirty || AppMessage.AskToSaveChanges(this) switch
    {
        DialogResult.Yes => Save(),
        DialogResult.No => true,
        _ => false,
    };

    private void Export()
    {
        if (csv is not { } rows) return;
        using var dialog = SaveLocation.CreateDialog("CSV|*.csv", "csv");
        if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
        Guard(() =>
        {
            WriteCsv(dialog.FileName, rows);
            SaveLocation.RememberFile(dialog.FileName);
            SetStatus("결과 CSV 저장 완료");
        });
    }

    // The delay of the through traffic of each approach, while the shown result is the result of the current input.
    internal IReadOnlyList<(string Approach, double Delay)> ThroughDelays() => explainedResult is not { } result ? [] :
        [.. from approach in result.Approaches
            let through = approach.Directions?.FirstOrDefault(item => item.Turn == SignalTurn.Through)
            where through?.Delay is { } delay && double.IsFinite(delay)
            select (approach.Name, through.Delay!.Value)];

    internal AnalysisSheet? BuildAnalysisSheet() => emptySignalSheet ?? (explainedInput is { } input && explainedResult is { } result && csv is not null
        ? SignalAnalysisSheet.Build(input, result) : null);

    private Task RunBatch() => AnalysisBatchCommand.Run<SignalInput, SignalResult>(
        this, batch, "신호교차로", SignalBatch.Files,
        (folder, files, progress, cancellation) => SignalBatch.Run(folder,
            files: files, progress: progress, cancellation: cancellation), SetStatus,
        items => (Parent?.FindForm() as WorkspaceWindow)?.SetBatchResults(this, items
            .Where(item => item.Result is not null).Select(item => (item.File,
                item.Input?.Name is { Length: > 0 } title ? title : Path.GetFileNameWithoutExtension(item.File), item.Result!.Los,
                new[] { ("교통량 (대/시)", Volume(item.Result.Volume)),
                    ("평균접근지체 (초/대)", ResultNumber.Format(item.Result.Delay, 1, ResultMeasure.LowerInclusive)) }))));

    internal AnalysisSheet? AnalyzeForExport(bool quiet = false) =>
        AppMessage.RunForAnalysisSheet(this, TryRun, quiet) ? BuildAnalysisSheet() : null;

    private async void ExportSheet()
    {
        if (AnalysisSheetExport.Cancel(sheetExport)) return;
        try
        {
            if (AnalyzeForExport() is not { } sheet) return;
            if (await AnalysisSheetExport.SaveAsync(this, sheet, explainedInput!.Name.Length > 0 ? explainedInput.Name : "신호교차로", sheetExport) is { } written &&
                !IsDisposed)
                SetStatus($"분석지 저장 완료 · {Path.GetFileName(written)}");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            if (!IsDisposed) AppMessage.Show(this, error.Message, "분석지 내보내기", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static void WriteCsv(string fileName, IEnumerable<string[]> rows) =>
        File.WriteAllLines(fileName, rows.Select(row => string.Join(',', row.Select(
            field => "\"" + field.Replace("\"", "\"\"") + "\""))), new UTF8Encoding(true));
}
