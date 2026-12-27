using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Khcm.Edition2026;

namespace Khcm.Desktop;


internal sealed partial class SignalWindow
{
    private static readonly JsonSerializerOptions SignalSnapshotOptions = new()
    {
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };
    private const string EmptyTrafficNotice = "교통량이 없어 지체와 서비스수준을 미산정으로 표시합니다.";
    private AnalysisSheet? emptySignalSheet;
    private byte[]? analyzedSignalInput;
    private int analysisGeneration;
    private Dictionary<string, (string[] Headers, string[][] Rows)> resultTableValues = new(StringComparer.Ordinal);
    private IReadOnlyDictionary<string, (string[] Headers, string[][] Rows)>? previousResultTableValues;

    private void ClearResult()
    {
        analysisGeneration++;
        emptySignalSheet = null;
        analyzedSignalInput = null;
        if (csv is null && resultPrompt.Visible) return;
        csv = null;
        AnalysisPresentation.Set(this, null, null);
        export.Enabled = false;
        EmptyResults();
        resultView.Hide();
        resultPrompt.Show();
    }
    private void EmptyResults()
    {
        while (resultLayout.Controls.Count > 0) resultLayout.Controls[0].Dispose();
    }

    internal void RunImmediately() => TryRun();

    private bool TryRun()
    {
        if (!PrepareAnalysis(out var request)) return false;
        return request is not { } input ||
            Guard(() => PublishAnalysis(input.Input, input.Snapshot, SignalAnalysis.Calculate(input.Input)));
    }

    internal Task RunInteractive(AnalysisRunButton command, Func<SignalInput, SignalResult> calculate)
    {
        if (!command.Enabled || !PrepareAnalysis(out var input) || input is not { } request) return Task.CompletedTask;
        var generation = analysisGeneration;
        return command.Calculate(this, () => calculate(request.Input), () => generation == analysisGeneration,
            result => PublishAnalysis(request.Input, request.Snapshot, result), Guard);
    }

    private bool PrepareAnalysis(out (SignalInput Input, byte[] Snapshot)? request)
    {
        (SignalInput Input, byte[] Snapshot)? captured = null;
        var ready = ConfirmBasicTiming() && ConfirmTrafficConditions() && Guard(() => captured = CaptureAnalysisInput());
        request = captured;
        return ready;
    }

    private (SignalInput Input, byte[] Snapshot)? CaptureAnalysisInput()
    {
        if (!(fiveLegTemplate is null ? volumeMatrix.EndEdit() : fiveVolumeMatrix?.EndEdit() != false))
            throw new InvalidDataException("교통량·기타에서 선택한 칸의 값을 확인하세요.");
        if (MissingVolumeMessage() is { } missing) throw new InvalidDataException(missing);
        var input = ReadInput();
        if (input.FiveLegGeometry is null && input.Approaches.FirstOrDefault(approach =>
                !approach.Right.IsEmpty() && !approach.Lanes.Any(lane => lane.Turns.HasFlag(SignalTurn.Right))) is { } missingRightLane)
            throw new InvalidDataException($"{SignalDrawingMap.DirectionLabel(missingRightLane.Direction)} 접근로에 우회전 교통량을 입력했습니다. 접근로·차로에서 우회전 차로(우 또는 직·우)를 지정하세요.");
        CheckPhaseTimes(ranges: true);
        // Lists and timing records may be rebuilt by the editor without a change in their contents.
        var snapshot = JsonSerializer.SerializeToUtf8Bytes(input, SignalSnapshotOptions);
        if (analyzedSignalInput is { } previous && snapshot.AsSpan().SequenceEqual(previous))
        {
            // ClearResult invalidates both the input snapshot and the displayed tables.
            SelectCompletedResult();
            return null;
        }
        if (input.Approaches.Count > 0 && input.Stages.Count > 0 &&
            input.Stages.All(stage => stage.Green > 0 && stage.MinimumGreen <= stage.Green) &&
            input.Approaches.All(a => a.Left.IsEmpty() && a.Through.IsEmpty() && a.Right.IsEmpty() && a.UTurn.IsEmpty()))
        {
            ShowEmptyTraffic(input);
            analyzedSignalInput = snapshot;
            return null;
        }
        return (input, snapshot);
    }

    // No traffic-weighted delay exists. Do not fabricate lane capacities or a calculated LOS.
    private void ShowEmptyTraffic(SignalInput input)
    {
        analysisGeneration++;
        resultPrompt.Hide();
        resultView.Show();
        EmptyResults();
        resultTableValues.Clear();
        explainedInput = null;
        explainedResult = null;
        csv = [[input.Name]];
        var cycle = DisplayCycle(input.Cycle);
        (string Label, string Value)[] metrics = [
            ("교통량 (대/시)", "0"), ("평균접근지체 (초/대)", "미산정"),
            ("서비스수준", "미산정"), ("신호 주기 (초)", cycle)];
        resultLayout.Controls.Add(new KeyFigures(metrics.Take(3).ToArray()) { PlainCardSpacing = true, Margin = new Padding(3, 0, 3, 16) });
        resultLayout.Controls.Add(WrappedNote(EmptyTrafficNotice));
        AddResult("교차로 요약", ["교통량 (대/시)", "평균접근지체 (초/대)", "서비스수준"],
            [["0", "미산정", "미산정"]]);
        emptySignalSheet = new AnalysisSheet("신호교차로 용량·서비스수준 분석", input.Name,
            [new SheetFields([("교통량 (대/시)", "0"), ("신호 주기 (초)", cycle)]),
             new SheetResult("교차로 평균접근지체 미산정   ·   서비스수준 (LOS) 미산정")]);
        AnalysisPresentation.Set(this, null, "2026 도로용량편람", metrics);
        SelectCompletedResult();
    }

    private void PublishAnalysis(SignalInput input, byte[] snapshot, SignalResult result)
    {
        ShowResult(input, result);
        analyzedSignalInput = snapshot;
    }

    private void ShowResult(SignalInput input, SignalResult result)
    {
        analysisGeneration++;
        // Optimization also renders results here. Only the regular analysis command populates the cache.
        emptySignalSheet = null;
        analyzedSignalInput = null;
        previousResultTableValues = resultTableValues;
        resultTableValues = new(StringComparer.Ordinal);
        resultLayout.SuspendLayout();
        try { RenderResult(input, result); }
        finally
        {
            previousResultTableValues = null;
            resultLayout.ResumeLayout(performLayout: true);
        }
    }

    private void RenderResult(SignalInput input, SignalResult result)
    {
        resultPrompt.Hide();
        resultView.Show();
        EmptyResults();
        csv = [[input.Name]];
        var cycleDisplay = DisplayCycle(result.Cycle);
        string DisplayDelay(double? delay) => result.Volume == 0 ? "미산정" : ResultNumber.Format(delay, 1, ResultMeasure.LowerInclusive);
        string DisplayGrade(string? grade) => result.Volume == 0 ? "미산정" : grade ?? "—";
        (string Label, string Value)[] metrics = [
            ("교통량 (대/시)", Volume(result.Volume)), ("평균접근지체 (초/대)", DisplayDelay(result.Delay)),
            ("서비스수준", DisplayGrade(result.Los)), ("신호 주기 (초)", cycleDisplay)];
        resultLayout.Controls.Add(new KeyFigures(metrics.Take(3).ToArray()) { PlainCardSpacing = true, Margin = new Padding(3, 0, 3, 16) });
        AnalysisPresentation.Set(this, result.Volume == 0 ? null : result.Los, "2026 도로용량편람", metrics);
        {
            // The page title already names the handbook, as on the other junction pages.
            csv.Add(["산정 기준", "2026 도로용량편람"]);
            if (input.Approaches.Any(approach => approach.CrosswalkMetres > 0 &&
                    SignalCrosswalk.AssignedGreen(input, approach) is not null))
            {
                resultLayout.Controls.Add(WrappedNote(SignalCrosswalk.AssignedMinimumNote));
                csv.Add(["현시 지정 보행녹색", SignalCrosswalk.AssignedMinimumNote]);
            }
            if (result.LeftRightLanes.Count > 0)
            {
                var extended = $"편람 확장 적용 · {string.Join("·", result.LeftRightLanes.Select(SignalDrawingMap.DirectionLabel))} 좌·우 공용차로는 편람에 산정 절차가 없어 좌·직·우 공용차로 계산식에 직진 0대를 적용했습니다.";
                csv.Add(["편람 확장 적용", extended]);
                resultLayout.Controls.Add(Note(extended));
            }
            // Entered phases shorter than a crosswalk needs (user decision 2026-12-01): analysed as entered, reported here.
            if (PedestrianShortfallText(input) is { } shortfall)
            {
                csv.Add(["보행시간 부족", shortfall]);
                resultLayout.Controls.Add(Note(shortfall));
            }
        }
        // 교차로 요약 (user request 2026-11-30): volume, delay and LOS on one line, the adjusted volume small under
        // the volume, and the phases with their times and the cycle on the next line. Numbers open their steps.
        explainedInput = input;
        explainedResult = result;
        AddResult("교차로 요약", ["교통량 (대/시)", "평균접근지체 (초/대)", "서비스수준"],
            [[$"{Volume(result.Volume)}\n보정 {Volume(result.Approaches.Sum(a => a.Demand))} pcph", DisplayDelay(result.Delay), DisplayGrade(result.Los)]],
            (_, column) => CalculationDialog.Show(this, IntersectionExplanation(result, column)));
        // With the phase pictogram of each phase above its times (user request 2026-12-01).
        var phaseTable = AddResult("신호 현시와 주기", ["신호 현시", .. input.Stages.Select((_, i) => $"{i + 1}현시 (초)"), "주기 (초)"],
            [[string.Join("\n", PhaseCardStrip.TimeNames.Take(3)), .. input.Stages.Select(s => $"{F(s.Green)}\n{F(s.Yellow)}\n{F(s.AllRed)}"), cycleDisplay]],
            (_, column) => CalculationDialog.Show(this, IntersectionExplanation(result, "신호 주기")));
        if (phaseTable is not null) PaintResultPhaseTimes(phaseTable, input.Stages.Count);
        AddResult("접근로별 결과", ["접근로", "교통량 (대/시)", "평균접근지체 (초/대)", "서비스수준", "승용차환산 용량 (pcph)"],
            result.Approaches.Select(a => new[] { ApproachName(a), $"{Volume(a.Volume)}\n보정 {Volume(a.Demand)} pcph", DisplayDelay(a.Delay), DisplayGrade(a.Los), ResultNumber.Format(a.Capacity, 1, ResultMeasure.Supply) }).ToArray(),
            (row, column) => CalculationDialog.Show(this, ApproachExplanation(result.Approaches[row], column)));
        if (SignalAnalysis.HasSplitProtectedGreen(input))
            resultLayout.Controls.Add(Note("분리 보호녹색은 구간마다 출발손실과 진입연장을 적용하고 각 적색의 대기를 반영합니다. KHCS 베타와 용량·지체가 다를 수 있습니다."));
        if (SignalAnalysis.UsesUnequalSharedLaneGreens(input))
            resultLayout.Controls.Add(Note("좌·직 공용차로의 녹색이 다르면 KHCS 방식으로 좌회전·직진 교통량을 배분하고 각 이동의 녹색시간을 적용합니다. 표 8-37의 동시현시 조건을 확장한 계산입니다."));
        if (SignalAnalysis.UsesRightDelayBySignal(input))
            resultLayout.Controls.Add(Note("보행녹색으로 차단되지 않는 우회전 전용차로는 녹색·적색 이동류별로 지체를 산정합니다. 무신호 횡단보도의 보행자 양보 대기는 별도로 반영하지 않습니다."));
        if (SignalAnalysis.HasSplitSharedArrival(input))
            resultLayout.Controls.Add(Note("분리된 공통 녹색에서 좌회전과 직진에 같은 도착률을 적용하고, 표시 녹색과 그 밖의 시간에 각각 일정한 간격으로 도착하는 것으로 계산합니다."));
        else if (SignalAnalysis.HasSplitThroughArrival(input))
            resultLayout.Controls.Add(Note("직진 도착률은 표시 녹색과 그 밖의 시간에 각각 일정한 도착 간격을 적용합니다."));
        const SignalTurn leftThrough = SignalTurn.Left | SignalTurn.Through;
        const SignalTurn throughRight = SignalTurn.Through | SignalTurn.Right;
        if (input.Approaches.Any(approach =>
            approach.Lanes.Count(lane => lane.Turns == leftThrough) > 1 &&
            approach.Lanes.All(lane => lane.Turns is SignalTurn.Left or SignalTurn.Through or leftThrough or SignalTurn.Right or throughRight) &&
            result.Approaches.Any(output => output.Direction == approach.Direction && output.LaneAllocation is not null)))
            resultLayout.Controls.Add(Note("복수 좌·직 공용차로의 평형 해가 여러 개이면 차로마다 좌회전 환산부하의 비율을 같게 배분합니다."));
        if (input.FiveLegGeometry is { } geometry && result.ImportedMovementResults is { } movements)
        {
            if (geometry.HasRecordedDemand(input.Approaches)) resultLayout.Controls.Add(Note(
                geometry.IncludeCommonRecordedBranches && !geometry.HasExplicitProtectedPlan
                    ? "기종점의 직진 분기 중 주 직진과 같은 녹색·차로를 사용하는 수요를 계산에 포함합니다. 다른 시간이나 차로를 쓰는 분기는 분기별 분석에서 지정하세요."
                    : BranchDemandNote));
            if (geometry.Phases.Any(phase => phase.BranchOnly != SignalThroughRoutes.None &&
                input.Approaches.Single(approach => approach.Direction == geometry.Legs.Single(leg => leg.Id == phase.From).Direction)
                    .BranchDemand is null))
                resultLayout.Controls.Add(Note("분기 전용 현시를 편람 기준 용량에 반영하려면 해당 접근로에서 분기별 분석과 분기 수요를 지정하세요."));
            var upstreamValues = input.Approaches.Where(approach => approach.UpstreamSaturation.HasValue &&
                result.Approaches.Any(row => row.Direction == approach.Direction)).Select(approach =>
            {
                var name = ApproachName(result.Approaches.Single(row => row.Direction == approach.Direction));
                var entered = approach.UpstreamSaturation!.Value;
                return new[] { name, F(entered), F(Math.Min(1, entered)) };
            }).ToArray();
            if (upstreamValues.Length > 0)
                AddResult("상류 포화도 직접 입력", ["접근로", "입력값", "증분지체 산정 적용값"], upstreamValues);
            if (geometry.Phases.Zip(input.Stages).Any(pair =>
                (pair.Second.ThroughLeftWindow is not null || pair.Second.ThroughRightWindow is not null ||
                    pair.Second.AdditionalThroughLeftWindows is { Count: > 0 } || pair.Second.AdditionalThroughRightWindows is { Count: > 0 }) &&
                geometry.Branches.Any(mark => mark.From == pair.First.From) &&
                input.Approaches.Single(approach => approach.Direction == geometry.Legs.Single(leg => leg.Id == pair.First.From).Direction)
                    .BranchDemand is null))
                resultLayout.Controls.Add(Note("직진 통합 계산에서 분기 차로 표시와 별도 녹색을 함께 썼습니다. 분기별 분석과 분기 수요를 지정하면 편람 기준으로 나누어 계산합니다."));
            if (input.Approaches.Any(a => a.Lanes.Any(lane => lane.Turns == SignalTurn.Right && lane.Queue > 0)))
                resultLayout.Controls.Add(Note("우회전 초기대기 지체에는 편람 표 8-45를 적용했습니다."));
            if (result.Approaches.SelectMany(a => a.Groups).Any(g => g.ThroughRoutes is not
                (SignalThroughRoutes.None or SignalThroughRoutes.Main or SignalThroughRoutes.Left or SignalThroughRoutes.Right)))
                resultLayout.Controls.Add(Note("공용차로의 이동류별 용량은 보정교통량 비율로 배분합니다. 공용차로 수요가 0이면 균등하게 표시합니다."));
            var names = geometry.Legs.Where(leg => leg.HasEntry).ToDictionary(leg => leg.Id,
                leg => ApproachName(result.Approaches.Single(a => a.Direction == leg.Direction)));
            AddResult("이동류별 결과", ["접근로", "이동류", "보정교통량 (pcph)", "용량 (pcph)", "평균접근지체 (초/대)"],
                movements.Select(move => new[] { names[move.ApproachId], move.Code switch
                {
                    "LTOG" => "보호 좌회전", "THOG" => "직진", "THLOG" => "좌측 분기 직진", "THROG" => "우측 분기 직진",
                    "RTOG" => "녹색 우회전", _ => "적색 우회전",
                }, Volume(move.Demand), ResultNumber.Format(move.Capacity, 1, ResultMeasure.Supply), ResultNumber.Format(move.Delay, 1, ResultMeasure.LowerInclusive) }).ToArray());
        }
        static string LaneNames(SignalApproachResult approach, SignalLaneGroup group) =>
            string.Join(", ", group.Lanes.Select(lane => approach.LaneAllocation?.Any(a => a.Lane == lane && a.Auxiliary) == true
                ? "우회전 부가차로" : lane.ToString()));
        static string LaneDirection(SignalApproachResult approach, SignalLaneGroup group)
        {
            if (group.ThroughRoutes != SignalThroughRoutes.None)
                return string.Join("·", new[] { (SignalThroughRoutes.Main, "직진"), (SignalThroughRoutes.Left, "직진(좌)"),
                    (SignalThroughRoutes.Right, "직진(우)") }.Where(item => group.ThroughRoutes.HasFlag(item.Item1)).Select(item => item.Item2));
            if (group.Turns == SignalTurn.Left && approach.PermissiveLeft is { } left)
                return left.Combined is null ? "좌(비보호)" : "좌(겸용)";
            return SignalAnalysis.TurnName(group.Turns);
        }
        AddResult("차로군별 결과", ["접근로", "차로·방향", "교통량 (대/시)", "평균접근지체 (초/대)", "서비스수준", "용량 (pcph)",
            "포화도", "균일지체", "증분지체", "대기행렬지체"],
            result.Approaches.SelectMany(a => a.Groups.Select(g => new[] { ApproachName(a),
                $"{LaneNames(a, g)} · {LaneDirection(a, g)}", $"{Volume(g.Volume)}\n보정 {Volume(g.Demand)} pcph", DisplayDelay(g.Delay), DisplayGrade(g.Los),
                ResultNumber.Format(g.Capacity, 1, ResultMeasure.Supply), double.IsPositiveInfinity(g.Saturation) ? "—" : ResultNumber.Format(g.Saturation, 2, ResultMeasure.LowerInclusive, grouped: false), Display(g.UniformDelay), Display(g.IncrementalDelay), Display(g.QueueDelay) })).ToArray(),
            (row, column) =>
            {
                var (approach, group) = result.Approaches.SelectMany(a => a.Groups.Select(g => (a, g))).ElementAt(row);
                CalculationDialog.Show(this, GroupExplanation(approach, group, column));
            });
        var allocations = result.Approaches.SelectMany(a => (a.LaneAllocation ?? []).Select(lane => new[]
        {
            ApproachName(a), lane.Auxiliary ? "우회전 부가차로" : $"{lane.Lane}차로", SignalAnalysis.TurnName(lane.Turns),
            Volume(lane.Left), Volume(lane.Through), Volume(lane.Right), Volume(lane.SharedGreenRight),
        })).ToArray();
        if (allocations.Length > 0)
            AddResult("차로별 수요 배분", ["접근로", "차로", "분석상 이용 방향",
                "좌회전 (pcph)", "직진 (pcph)", "우회전 합계 (pcph)", "공용 녹색 우회전 (pcph)"], allocations);
        var directions = result.Approaches.SelectMany(a => (a.Directions ?? []).Select(d => new[]
        {
            ApproachName(a), d.Turn switch { SignalTurn.Left => "좌회전", SignalTurn.Through => "직진", SignalTurn.UTurn => "유턴", _ => "우회전" },
            Volume(d.Demand), DisplayDelay(d.Delay), DisplayGrade(d.Delay is double delay ? SignalAnalysis.Los(delay) : null), ResultNumber.Format(d.Capacity, 1, ResultMeasure.Supply),
        })).ToArray();
        if (directions.Length > 0)
            AddResult("접근로 방향별 결과", ["접근로", "이동 방향", "보정교통량 (pcph)",
                "평균접근지체 (초/대)", "서비스수준", "용량 (pcph)"], directions);
        var permitted = result.Approaches.Where(a => a.PermissiveLeft is not null).Select(a =>
        {
            var p = a.PermissiveLeft!;
            return new[] { ApproachName(a), Volume(p.OpposingDemand), p.OpposingLanes.ToString(), Display(p.CriticalGap),
                double.IsPositiveInfinity(p.QueueClearance) ? "미해소" : Display(p.QueueClearance), Display(p.EffectiveGreen), ResultNumber.Format(p.Capacity, 1, ResultMeasure.Supply) };
        }).ToArray();
        if (permitted.Length > 0)
            AddResult("비보호 좌회전 결과", ["접근로", "대향 직진 (pcph)", "대향 직진 차로 수", "임계간격 (초)",
                "대향 대기행렬 해소 (초)", "유효녹색 (초)", "좌회전 용량 (pcph)"], permitted);
        var combined = result.Approaches.Where(a => a.PermissiveLeft?.Combined is not null).SelectMany(a =>
        {
            var left = a.PermissiveLeft!.Combined!;
            var movements = left.ProtectedLeads ? new[] { left.Protected, left.Permissive } : [left.Permissive, left.Protected];
            return movements.Select(m => new[]
            {
                ApproachName(a), m.Name, Volume(m.Demand), Display(m.AnalysisCycle), Display(m.EffectiveGreen),
                ResultNumber.Format(m.Capacity, 1, ResultMeasure.Supply), m.Demand > 0 || m.ControlDelay.HasValue ? Display(m.UniformDelay) : "—",
                m.ControlDelay is double delay ? Display(delay) : "—", left.ProtectedLeads ? "보호 선행" : "보호 후행",
            });
        }).ToArray();
        if (combined.Length > 0)
            AddResult("보호·비보호 좌회전 이동류", ["접근로", "이동류", "보정교통량 (pcph)", "분석주기 (초)",
                "유효녹색 (초)", "용량 (pcph)", "균일지체 (초/대)", "제어지체 (초/대)", "현시 순서"], combined);
        var uTurnResults = result.Approaches.SelectMany(a =>
        {
            var source = input.Approaches.Single(p => p.Direction == a.Direction);
            return a.Groups.Where(g => g.SharedUTurn is not null || g.Turns == (SignalTurn.UTurn | SignalTurn.Left)).SelectMany(g =>
                new[] { (Name: "유턴", Volume: source.UTurn), (Name: "좌회전", Volume: source.Left) }.Select(m =>
                {
                    var direction = m.Name == "유턴" ? g.SharedUTurn?.UTurn : g.SharedUTurn?.Left;
                    var demand = direction?.Demand ?? m.Volume.Equivalent(source.Phf);
                    var green = direction?.Turn == SignalTurn.UTurn ? null : (double?)g.Green;
                    return new[] { ApproachName(a), m.Name, Volume(m.Volume.Total), Volume(demand), Display(green),
                        g.Demand > 0 ? ResultNumber.Format(direction?.Capacity ?? g.Capacity * demand / g.Demand, 1, ResultMeasure.Supply) : "—",
                        ResultNumber.Format(direction?.Delay ?? (demand > 0 ? g.Delay : null), 1, ResultMeasure.LowerInclusive) };
                }));
        }).ToArray();
        if (uTurnResults.Length > 0)
            AddResult("유·좌 공용차로 이동류", ["접근로", "이동류", "교통량 (대/시)", "보정교통량 (pcph)",
                "유효녹색 (초)", "배정 용량 (pcph)", "평균접근지체 (초/대)"], uTurnResults);
        var exclusiveUTurns = result.Approaches.SelectMany(a => a.Groups.Where(g => g.Turns == SignalTurn.UTurn)
            .Select(g => new[] { ApproachName(a), Volume(g.Volume), g.Demand > 0 ? DisplayDelay(g.Delay) : "—", DisplayGrade(g.Los),
                Volume(g.Demand), Display(g.Green), ResultNumber.Format(g.Capacity, 1, ResultMeasure.Supply) })).ToArray();
        if (exclusiveUTurns.Length > 0)
            AddResult("유턴 전용차로 결과", ["접근로", "교통량 (대/시)", "평균접근지체 (초/대)", "서비스수준",
                "보정교통량 (pcph)", "유효녹색 (초)", "용량 (pcph)"], exclusiveUTurns);
        var uTurnWindows = result.Approaches.SelectMany(a => a.Groups.SelectMany(g => g.UTurnMovements ?? [])
            .Concat(a.UngroupedUTurnMovements ?? []).Select(m => (Approach: ApproachName(a), Movement: m))).ToArray();
        if (uTurnWindows.Length > 0)
        {
            var showControlDelay = uTurnWindows.Any(row => row.Movement.ControlDelay.HasValue);
            string[] columns = ["접근로", "허용 신호", "보정교통량 (pcph)", "유효녹색 (초)",
                "적용 분석주기 (초)", "용량 (pcph)", "균일지체 (초/대)"];
            AddResult("유턴 허용 신호별 결과", showControlDelay ? [.. columns, "제어지체 (초/대)"] : columns,
                uTurnWindows.Select(row =>
                {
                    var movement = row.Movement;
                    string[] values = [row.Approach, movement.Name, Volume(movement.Demand), Display(movement.EffectiveGreen),
                        Display(movement.AnalysisCycle), ResultNumber.Format(movement.Capacity, 1, ResultMeasure.Supply),
                        movement.Demand > 0 ? Display(movement.UniformDelay) : "—"];
                    return showControlDelay ? [.. values, movement.ControlDelay is double delay ? Display(delay) : "—"] : values;
                }).ToArray());
        }
        var uTurnLimits = result.Approaches.SelectMany(a => a.Groups.Where(g => g.SharedUTurn is not null)
            .Select(g => new[] { ApproachName(a), Display(g.SharedUTurn!.LeftStorage), g.SharedUTurn.LimitingFactor })).ToArray();
        if (uTurnLimits.Length > 0)
            AddResult("유·좌 공용차로 보행녹색 제약", ["접근로", "유턴을 막지 않는 좌회전 대기공간 (승용차)", "유턴 수요 제한 요인"], uTurnLimits);
        var arrivalRates = input.Approaches.Where(a => a.GreenArrival.HasValue).ToDictionary(a => a.Direction, a => a.GreenArrival!.Value);
        if (arrivalRates.Count > 0)
        {
            var progressionRows = result.Approaches.Where(a => arrivalRates.ContainsKey(a.Direction)).SelectMany(a =>
            {
                string[] Row(string direction, double? factor) =>
                    [ApproachName(a), direction, F(arrivalRates[a.Direction]), factor?.ToString("0.000") ?? "—"];
                if (a.Directions?.Any(direction => direction.ProgressionFactor.HasValue) == true)
                    return a.Directions.Select(direction => Row(SignalAnalysis.TurnName(direction.Turn), direction.ProgressionFactor));
                return a.Groups.Where(g => g.Turns != SignalTurn.UTurn &&
                    (g.RightTurn is null or { Dedicated: true } || g.Turns.HasFlag(SignalTurn.Through))).Select(g =>
                    Row($"{LaneNames(a, g)} · {LaneDirection(a, g)}", g.Demand > 0 ? g.ProgressionFactor : null));
            }).ToArray();
            AddResult("녹색신호 도착률과 연동 보정", ["접근로", "차로·방향", "직진 녹색신호 도착률", "연동보정계수"], progressionRows);
        }
        foreach (var (title, shared, dedicated) in new[]
        {
            ("우회전 전용신호 결과", false, true),
            ("우회전 전용차로 세부 결과", false, false),
            ("직·우 공용차로 이동류 결과", true, false),
        })
        {
            var rightGroups = result.Approaches.SelectMany(approach => approach.Groups
                .Where(group => group.RightTurn?.Dedicated == dedicated && group.Turns.HasFlag(SignalTurn.Through) == shared)
                .Select(group => (Approach: approach, Right: group.RightTurn!))).ToArray();
                        var rightMovements = rightGroups.SelectMany(group => group.Right.Movements
                .Select(m => new[] { ApproachName(group.Approach), m.Name, Display(m.EffectiveGreen),
                    Volume(m.Demand), ResultNumber.Format(m.Capacity, 1, ResultMeasure.Supply), m.Demand > 0 ? Display(m.UniformDelay) : "—",
                    m.Demand > 0 ? Display(m.AccessDelay) : "—", group.Right.ConditionLabel })).ToArray();
            if (rightMovements.Length > 0)
            {
                AddResult(title,
                    ["접근로", "이동류", "유효 진입시간 (초)", "보정교통량 (pcph)", "용량 (pcph)", "균일지체 (초/대)",
                        "접근지체 (초/대)", "산정 조건"], rightMovements, wrapColumn: 1);
                if (dedicated)
                    resultLayout.Controls.Add(Note("편람 식 8-5에 따라 우회전 적색 대기를 반영합니다. KHCS 베타와 지체가 다를 수 있습니다."));
                else if (shared)
                    resultLayout.Controls.Add(Note("직·우 공용차로의 적색 우회전 용량은 편람 표 8-47·8-51·8-55~8-59에 따라 앞선 직진차량에 막히기 전 적색에 통과하는 교통량을 적용합니다. KHCS 베타에 표시되는 적색 우회전 용량과 다를 수 있습니다."));
            }
        }
        var directionRows = result.Approaches.Where(a => a.Directions is null).SelectMany(a => a.Groups.Where(g => g.SharedDelay is not null).SelectMany(g =>
            new[] { (Turn: SignalTurn.Through, Label: "직진", Delay: g.SharedDelay!.Through),
                (Turn: SignalTurn.Right, Label: "우회전", Delay: g.SharedDelay!.Right) }.Select(d =>
            {
                var flows = g.RightTurn!.Movements.Where(m => m.Turn == d.Turn).ToArray();
                return new[] { ApproachName(a), d.Label, Volume(flows.Sum(m => m.Demand)), ResultNumber.Format(flows.Sum(m => m.Capacity), 1, ResultMeasure.Supply),
                    DisplayDelay(d.Delay), DisplayGrade(d.Delay is double delay ? SignalAnalysis.Los(delay) : null) };
            }))).ToArray();
        if (directionRows.Length > 0)
            AddResult("직·우 공용차로 방향별 접근지체", ["접근로", "이동 방향", "보정교통량 (pcph)", "용량 (pcph)", "평균접근지체 (초/대)", "서비스수준"], directionRows);
        SelectCompletedResult();
    }

    private void SelectCompletedResult()
    {
        export.Enabled = true;
        tabs.SelectedTab = resultPage;
        SetStatus(emptySignalSheet is null ? "분석 완료 · 신호교차로 운영분석" : EmptyTrafficNotice);
    }

    internal static string ApproachLabel(SignalApproachResult approach) => ApproachName(approach);
    internal static IReadOnlyList<SignalDirection> ApproachOrder => TabOrder;

    private static (int Diagram, int Line, int Padding) PhaseRowMetrics(DataGridView table)
    {
        var padding = DesktopTheme.Px(table, 8);
        return (DesktopTheme.Px(table, 64), Math.Max(DesktopTheme.Px(table, 24), table.Font.Height + padding), padding);
    }

    internal static int MinimumPhaseResultHeight(DataGridView table)
    {
        var (diagram, line, padding) = PhaseRowMetrics(table);
        return diagram + 3 * line + 2 * padding;
    }

    private void PaintResultPhaseTimes(DataGridView table, int phaseCount)
    {
        var manyLegs = fiveLegTemplate is not null;
        var rows = (manyLegs ? fivePhases : phases).Rows.Cast<DataGridViewRow>().ToArray();
        if (table is PresentationGrid phaseGrid)
            phaseGrid.MinimumResultRowHeight = () => MinimumPhaseResultHeight(table);
        table.CellPainting += (_, e) =>
        {
            if (e.RowIndex != 0 || e.ColumnIndex < 0 || e.ColumnIndex > phaseCount || e.Graphics is not { } g) return;
            e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
            var bounds = e.CellBounds;
            var (pictogram, lineHeight, pad) = PhaseRowMetrics(table);
            if (e.ColumnIndex > 0 && e.ColumnIndex <= rows.Length && bounds.Width > 2 * pad &&
                rows[e.ColumnIndex - 1].DataGridView is not null)
            {
                var side = Math.Min(pictogram, bounds.Width - 2 * pad);
                var diagram = new RectangleF(bounds.X + (bounds.Width - side) / 2f, bounds.Y + (pictogram - side) / 2f + pad, side, side);
                if (manyLegs) DrawFivePhaseArrows(g, diagram, rows[e.ColumnIndex - 1]);
                else DrawPhaseArrows(g, diagram, rows[e.ColumnIndex - 1]);
            }
            var font = e.CellStyle?.Font ?? table.Font;
            var ink = !DesktopTheme.CustomColors && e.State.HasFlag(DataGridViewElementStates.Selected)
                ? SystemColors.HighlightText : DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText;
            var lines = (e.FormattedValue?.ToString() ?? "").Split('\n');
            for (var i = 0; i < Math.Min(3, lines.Length); i++)
            {
                var line = new Rectangle(bounds.X, bounds.Y + pictogram + pad + i * lineHeight, bounds.Width, lineHeight);
                var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
                if (e.ColumnIndex == 0)
                {
                    var dot = DesktopTheme.Px(table, 8);
                    using var brush = new SolidBrush(DesktopTheme.CustomColors ? PhaseCardStrip.TimeColors[i] : ink);
                    g.FillEllipse(brush, line.X + pad, line.Y + (line.Height - dot) / 2, dot, dot);
                    line.X += 2 * pad + dot;
                    line.Width -= 3 * pad + dot;
                    flags |= TextFormatFlags.Left | TextFormatFlags.EndEllipsis;
                }
                else flags |= TextFormatFlags.HorizontalCenter;
                TextRenderer.DrawText(g, lines[i], font, line, ink, flags);
            }
            e.Handled = true;
        };
        void Fit()
        {
            if (table.Rows.Count == 0) return;
            var minimum = MinimumPhaseResultHeight(table);
            var row = table.Rows[0];
            if (row.MinimumHeight != minimum) row.MinimumHeight = minimum;
            if (row.Height != minimum) row.Height = minimum;
            var needsScrollbar = table.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) > table.ClientSize.Width;
            var height = table.ColumnHeadersHeight + row.Height + 3 +
                (needsScrollbar ? SystemInformation.HorizontalScrollBarHeight : 0);
            if (table.Height != height) table.Height = height;
        }
        var fitPending = false;
        void QueueFit()
        {
            if (fitPending || table.IsDisposed || !table.IsHandleCreated || !table.Visible) return;
            fitPending = true;
            // SizeChanged can run while the grid is still resizing its fill columns.
            table.BeginInvoke(() =>
            {
                try
                {
                    if (!table.IsDisposed && table.IsHandleCreated && table.Visible) Fit();
                }
                finally { fitPending = false; }
            });
        }

        table.HandleCreated += (_, _) => QueueFit();
        table.VisibleChanged += (_, _) => QueueFit();
        table.SizeChanged += (_, _) => QueueFit();
        table.FontChanged += (_, _) => QueueFit();
        table.DpiChangedAfterParent += (_, _) => QueueFit();
        table.ColumnHeadersHeightChanged += (_, _) => QueueFit();
        QueueFit();
    }

    private static string ApproachName(SignalApproachResult approach) => string.IsNullOrEmpty(approach.Name)
        ? SignalDrawingMap.DirectionLabel(approach.Direction) : approach.Name;

    private DataGridView? AddResult(string title, string[] headers, string[][] rows, Action<int, string>? explain = null, int? wrapColumn = null)
    {
        csv!.Add([title]);
        csv.Add(headers);
        csv.AddRange(rows.Select(row => row.Select(cell => cell.Replace('\n', ' ')).ToArray()));
        var table = AnalysisResultTable.Card(title, headers, rows, wrapColumn, hideIdleSelection: true);
        var grid = table.Controls.OfType<PresentationGrid>().FirstOrDefault();
        if (explain is not null && grid is not null) CalculationDialog.Bind(grid, explain);
        resultLayout.Controls.Add(table);
        if (title is "교차로 요약" or "접근로별 결과")
        {
            resultTableValues[title] = (headers, rows);
            if (grid is not null && previousResultTableValues?.TryGetValue(title, out var previous) == true)
                grid.TrackRebuiltRows(previous.Headers, previous.Rows, keyColumns: title == "교차로 요약" ? 0 : 1);
        }
        return grid;
    }

    internal static string? PedestrianShortfallText(SignalInput input)
    {
        var shortfalls = SignalCrosswalk.Shortfalls(input);
        if (shortfalls.Count == 0) return null;
        var name = new Func<SignalDirection, string>(direction =>
            input.Approaches.FirstOrDefault(a => a.Direction == direction)?.Name is { Length: > 0 } named ? named : SignalDrawingMap.DirectionLabel(direction));
        return "보행시간 부족 · " + string.Join(", ", shortfalls.Select(item =>
            $"{name(item.Direction)} 횡단보도 필요 {item.Required:0}초 / 확보 {item.Available:0.#}초")) +
            " (입력한 현시로 분석했습니다. 7초 + 횡단보도 길이 / 보행속도 기준)";
    }
}
