using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunHighwayCorridorChecks(string[] args)
    {
        Near(DensityUsingPrintedSpeeds(2350, 5483, 5, 36.49, 92.02), 24.80, .01, "편람 예제 2 인쇄 풀이");
        Near(2322d / (55 * 2), 21.11, .01, "편람 예제 3 인쇄 풀이");

        foreach (var distance in new[] { 499, 500, 501 })
        {
            var diverge = new CorridorSegment
            {
                Kind = CorridorKind.Diverge, Main = 4800, Exit = 800, NeighborDistance = distance, NeighborDemand = 650,
            };
            var merge = new CorridorSegment
            {
                Kind = CorridorKind.Merge, Main = 4000, Entry = 650, NeighborDistance = distance, NeighborDemand = 800,
            };
            var normal = new CorridorInput { Segments = [diverge, merge] };
            var result = CorridorAnalysis.Calculate(normal);
            for (var i = 0; i < 2; i++)
            {
                var segment = normal.Segments[i];
                var isMerge = segment.Kind == CorridorKind.Merge;
                var connector = new ConnectorInput
                {
                    Type = isMerge ? ConnectorType.Merge : ConnectorType.Diverge, Phf = 1,
                    Main = new(segment.Main), Ramp = new(isMerge ? segment.Entry : segment.Exit), Distance = distance,
                    Adjacent = new(segment.NeighborDemand),
                };
                var independent = ConnectorAnalysis.Calculate(connector);
                var adjacent = ConnectorAnalysis.Calculate(connector with { HasAdjacentRamp = true });
                var row = result.Rows[i];
                if (distance <= 500)
                {
                    Check(row.ConnectorComparison is { } comparison && comparison.UseAdjacent == !isMerge &&
                        comparison.Adjacent.Name == (isMerge ? "상류 분류 연계" : "하류 합류 연계"), "노면 표시 500m 포함 및 연결로 방향");
                    Near(row.ConnectorComparison!.Isolated.Density, independent.Density!.Value, 1e-8, "독립 접속부 원식 계산");
                    Near(row.ConnectorComparison.Adjacent.Density, adjacent.Density!.Value, 1e-8, "인접 접속부 원식 계산");
                    Near(row.Density, Math.Max(independent.Density.Value, adjacent.Density.Value), 1e-8, "정상류 접속부의 열악 조건 적용");
                    var connectorDesignComparison = CorridorAnalysis.Calculate(normal with { Mode = CorridorMode.Design });
                    Check(connectorDesignComparison.Rows[i].ConnectorComparison == row.ConnectorComparison && connectorDesignComparison.Rows[i].RequiredLanes.HasValue,
                        "설계에서도 독립·인접 조건 비교");
                }
                else
                {
                    Check(row.ConnectorComparison is null && result.Warnings.Any(note => note.Contains("500m 초과")),
                        "501m 독립 접속부 분류");
                    Near(row.Density, independent.Density!.Value, 1e-8, "500m 초과에서 독립 밀도");
                }
            }
        }

        var mixedGrades = CorridorAnalysis.Calculate(new()
        {
            Segments = [new CorridorSegment
            {
                Kind = CorridorKind.Diverge, Main = 4800, Exit = 800, NeighborDistance = 150, NeighborDemand = 1700,
                IndependentDensity = 10, IndependentLos = "B",
            }],
        });
        Check(mixedGrades.Rows[0].ConnectorComparison is { Isolated.Los: "C", Adjacent.Los: "D", UseAdjacent: true } &&
            mixedGrades.Los == "D", "더 열악한 인접 조건이 기존 참고값과 독립 조건보다 우선");
        var corridorDesign = CorridorAnalysis.Calculate(CorridorExamples.Load(1));
        Near(corridorDesign.Rows[1].Density, 13.0, .08, "편람 3.3절 독립 합류 A");
        Near(corridorDesign.Rows[3].Density, 11.16, .03, "편람 3.3절 엇갈림 B–C");
        Near(corridorDesign.Rows[5].Density, 12.1, .08, "편람 3.3절 독립 분류 D");
        Check(corridorDesign.Rows[1].Los == "C" && corridorDesign.Rows[3].Los == "B" && corridorDesign.Rows[5].Los == "C",
            "편람 3.3절 접속부·엇갈림 서비스수준");
        Check(corridorDesign.Rows.All(row => row.RequiredLanes == 3), "표 5-2 목표 LOS C 최소 본선 차로");
        var expectedCritical = corridorDesign.Rows.Where(row => row.Los == "C").Select(row => row.Index);
        Check(corridorDesign.Los == "C" && corridorDesign.CriticalSegments.SequenceEqual(expectedCritical),
            "제5장 설계 예제 소구간 최저 등급 종합");

        var sideRoadDesign = CorridorExamples.Load(3);
        var sideRoadResult = CorridorAnalysis.Calculate(sideRoadDesign);
        var sideRoadRows = sideRoadResult.Rows.Skip(3).Take(3).ToArray();
        Check(sideRoadRows.Select(row => row.Los).SequenceEqual(["B", "B", "C"]),
            "편람 3.3절 그림 5-4(b) 측도 진입부·엇갈림부·진출부 서비스수준");
        Near(sideRoadRows[0].Density, 11.4, .06, "측도 진입 분류부 밀도");
        Check(sideRoadRows[1] is { Demand: 1100, Density: null, Capacity: 3000 },
            "측도–연결로의 관측속도 없는 교통량 기준 분석");
        Near(sideRoadRows[2].Density, 12.7, .06, "측도 진출 합류부 밀도");
        Check(sideRoadRows[2].Demand == 3500 && sideRoadResult.Los == corridorDesign.Los &&
            !sideRoadResult.Warnings.Any(note => note.Contains("진입 수요가 다릅니다")), "측도 설계안의 본선 교통량 보존 및 두 대안 비교");
        var inconsistentSideRoad = sideRoadDesign.Segments.ToArray();
        inconsistentSideRoad[5] = inconsistentSideRoad[5] with { Main = 2910 };
        Check(CorridorAnalysis.Calculate(sideRoadDesign with { Segments = inconsistentSideRoad }).Warnings.Any(
            note => note.StartsWith("소구간 4 → 6") && note.Contains("진입 수요가 다릅니다")),
            "측도 엇갈림 행을 건너뛰어 본선 유출입 불일치 확인");
        var noSideDemand = CorridorAnalysis.Calculate(new() { Segments = [sideRoadRows[1].Segment with { Entry = 0, Exit = 0 }] });
        Check(noSideDemand.Rows[0] is { Demand: 0, Capacity: 3000, Los: "A" }, "측도 교통량 0에서 연결로 용량 보존");
        var emptyWeave = new CorridorSegment { Kind = CorridorKind.Weaving, LengthM = 250 };
        var emptyConnector = new CorridorSegment { Kind = CorridorKind.Diverge, ConnectorSide = ConnectorSide.Left };
        foreach (var (segment, message) in new (CorridorSegment, string)[]
        {
            (emptyWeave with { MainDown = 2 }, "A1·A2·B1·B2"),
            (emptyConnector with { Lanes = 5 }, "좌측 접속"),
            (emptyConnector with { Speed = 80 }, "본선은 90~120km/h"),
        })
        {
            try
            {
                CorridorAnalysis.Calculate(new() { Segments = [segment] });
                throw new Exception("무수요 소구간의 편람 적용 기준을 누락했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.StartsWith("소구간 1") && error.Message.Contains(message)) { }
        }
        var noTrafficWithReference = CorridorAnalysis.Calculate(new()
        {
            Segments = [emptyConnector with { IndependentDensity = 19, IndependentLos = "D" }, emptyWeave],
        });
        Check(noTrafficWithReference.Rows.All(row => row is { Demand: 0, Density: 0, Los: "A" }) && noTrafficWithReference.Los == "A",
            "정상 형상의 교통량 0 소구간은 과거 참고값과 관계없이 밀도 0과 LOS A");
        foreach (var (kind, length, warns) in new (CorridorKind, decimal, bool)[]
        {
            (CorridorKind.Weaving, 199.99m, true), (CorridorKind.Weaving, 200, false),
            (CorridorKind.Weaving, 750, false), (CorridorKind.Weaving, 750.01m, true),
            (CorridorKind.RampRamp, 149.99m, true), (CorridorKind.RampRamp, 150, false),
        })
        {
            var result = CorridorAnalysis.Calculate(new() { Segments = [emptyWeave with { Kind = kind, LengthM = length }] });
            Check(result.Warnings.Any(message => message.Contains("제5장") && message.Contains("영향권")) == warns,
                $"제5장 {kind} 영향권 {length}m 경계 확인");
        }
        var congestion = CorridorExamples.Load(2);
        var corridorCongestion = CorridorAnalysis.Calculate(congestion);
        Near(corridorCongestion.BottleneckDischarge, 6138, 1e-9, "편람 5.5절 7% 용량 감소");
        Near(corridorCongestion.Rows[5].WaveSpeed, -23.9, .05, "초기 후진 충격파");
        Near(corridorCongestion.Rows[4].AdjustedFlow, 5115, 1e-9, "1대1 합류 본선 통과량 조정");
        Near(corridorCongestion.Rows[4].WaveSpeed, -4.63, .025, "추가 감소 후 충격파");
        Near(corridorCongestion.Rows[2].WaveSpeed, -10.54, .02, "상류 수요 변화에 따른 충격파");
        Check(corridorCongestion.Rows.Select(row => row.IndependentLos).SequenceEqual(["E","E","E","C","E","F","F"]), "표 5-5 개별 분석 LOS");
        Check(corridorCongestion.Rows.Select(row => row.Los).SequenceEqual(["E","E","E","F","F","F","E"]), "표 5-4 연계 분석 LOS");
        var referenceDensities = new[] { 19.9, 21.8, 26.7, 35.8, 44.9, 34.2, 24.5 };
        for (var i = 0; i < referenceDensities.Length; i++)
            Near(corridorCongestion.Rows[i].Density, referenceDensities[i], .16, $"표 5-3 소구간 {i + 1} 보정 밀도");
        Check(corridorCongestion.CriticalSegments.SequenceEqual([4, 5, 6]), "최저 서비스수준 구간");
        Near(corridorCongestion.Rows[2].QueueLengthM, 1005, 10, "15분에서 상류 소구간 3의 충격파 침투 길이");
        try
        {
            CorridorAnalysis.Calculate(congestion with { PeakQuarterRates = [6500, 6701, 6650, 5700] });
            throw new Exception("복수 과포화 시간대 허용");
        }
        catch (InvalidDataException) { }
        var thresholdCheck = CorridorAnalysis.Calculate(congestion with { PeakQuarterRates = [6500, 6701, 6300, 5700] });
        Check(thresholdCheck.Rows[2].Density == corridorCongestion.Rows[2].Density, "첨두 15분 용량 초과 1회");
        var peakBoundary = new CorridorInput
        {
            Mode = CorridorMode.Congestion,
            Segments = [new CorridorSegment { Main = 6600.01m, MainCapacity = 6600 }],
            PeakQuarterRates = [6500, 6600.01m, 6600, 6500],
        };
        Near(CorridorAnalysis.Calculate(peakBoundary).BottleneckDischarge, 6138, 1e-9, "병목 용량과 같은 기간은 초과에서 제외");
        foreach (var (rates, message) in new (decimal[], string)[]
        {
            ([6500, 6600, 6599.99m, 6500], "모두 병목 용량 이하"),
            ([6500, 6600.01m, 6600.01m, 6500], "둘 이상이 용량"),
            ([6500, 6701, 6600, 6500], "최대값과 선택 병목의 수요"),
        })
        {
            try
            {
                CorridorAnalysis.Calculate(peakBoundary with { PeakQuarterRates = rates });
                throw new Exception("간소화 혼잡류 적용 범위 밖의 첨두 입력을 계산했습니다.");
            }
            catch (InvalidDataException ex) when (ex.Message.Contains(message, StringComparison.Ordinal)) { }
        }

        const decimal quarterEpsilon = .00000000000001m;
        foreach (var (capacity, inputCapacity, kind, spillback) in new[]
        {
            (6600m, (decimal?)null, CorridorKind.Basic, false),
            (4100.00000000000001m, (decimal?)4100.00000000000001m, CorridorKind.Basic, false),
            (4500.00000000000001m, (decimal?)4500.00000000000001m, CorridorKind.Merge, false),
            (3600.00000000000001m, (decimal?)4000m, CorridorKind.Basic, true),
        })
        {
            var below = capacity - quarterEpsilon;
            var above = capacity + quarterEpsilon;
            foreach (var (demand, rates, rejection) in new (decimal, decimal[], string?)[]
            {
                (above, [below, capacity, above, capacity], null),
                (above, [below, above, above, capacity], "둘 이상이 용량"),
                (above, [below, capacity, below, capacity], "모두 병목 용량 이하"),
                (capacity, [below, capacity, above, below], "병목을 대상으로"),
                (below, [below, capacity, above, below], "병목을 대상으로"),
            })
            {
                var entry = kind == CorridorKind.Merge ? 600 : 0;
                var selected = new CorridorSegment { Main = demand - entry, Entry = entry, Kind = kind, MainCapacity = inputCapacity };
                var input = new CorridorInput
                {
                    Mode = CorridorMode.Congestion, PeakQuarterRates = rates,
                    Segments = spillback
                        ? [selected, new() { Kind = CorridorKind.Diverge, Main = demand, Exit = 800,
                            EffectiveExitRampCapacity = 820, SpillbackNodeCapacity = capacity }]
                        : [selected],
                };
                if (rejection is null)
                {
                    var result = CorridorAnalysis.Calculate(input);
                    var discharge = spillback ? capacity : capacity * .93m;
                    Near(result.BottleneckDischarge, (double)discharge, 1e-10, "첨두 경계의 병목 유출량");
                    Check(result.Rows[0].QueueLengthM > 0, "병목 수요가 정밀하게 초과하는 경우 분석");
                }
                else
                {
                    try
                    {
                        CorridorAnalysis.Calculate(input);
                        throw new Exception("첨두 시간대 용량 경계의 적용 범위를 벗어난 입력을 허용했습니다.");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains(rejection, StringComparison.Ordinal)) { }
                }
            }
        }
        foreach (var difference in new[] { 1 - quarterEpsilon, 1m, 1 + quarterEpsilon })
        {
            var quarters = peakBoundary with { PeakQuarterRates = [6500, 6600.01m + difference, 6600, 6500] };
            if (difference < 1)
                Check(CorridorAnalysis.Calculate(quarters).BottleneckDischarge == 6138, "최대 15분 수요 차이 1 미만");
            else
            {
                try
                {
                    CorridorAnalysis.Calculate(quarters);
                    throw new Exception("최대 15분 수요 차이 1 이상을 허용했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("최대값과 선택 병목의 수요", StringComparison.Ordinal)) { }
            }
        }
        Console.WriteLine("제5장 첨두 15분 수요 23건 · 산정·직접 입력·역류 용량 경계와 초과 기간 집계");

        var editedMainline = new CorridorSegment { Main = 6600, MainCapacity = 6600, IndependentDensity = 21, IndependentLos = "E" };
        var revisedMainlineResult = CorridorAnalysis.Calculate(new()
        {
            Segments = [editedMainline, editedMainline with { Main = 6600.01m }],
        });
        Check(revisedMainlineResult.Rows[0] is { Los: "E", Density: 21 } && revisedMainlineResult.Rows[1] is { Los: "F", Density: null } &&
            revisedMainlineResult is { Los: "F" } && revisedMainlineResult.CriticalSegments.SequenceEqual([2]),
            "용량 초과가 개별 참고 LOS보다 우선하며 노선 최저 등급과 지배 구간에 반영");

        var spillbackUpstream = new CorridorSegment { Main = 4200, MainCapacity = 6600, IndependentDensity = 10, IndependentLos = "C" };
        var spillbackDiverge = new CorridorSegment
        {
            Kind = CorridorKind.Diverge, Main = 4200, Exit = 1000,
            EffectiveExitRampCapacity = 1000, SpillbackNodeCapacity = 4000,
        };
        foreach (var (demand, capacity, message) in new (int Demand, int Capacity, string Message)[]
        {
            (949, 6600, "여유 구간"), (950, 4000, "간헐적 본선 침해"), (1000, 4000, "간헐적 본선 침해"),
            (1001, 4000, "역류 가능성"),
        })
        {
            var model = new CorridorInput { Segments = [spillbackUpstream, spillbackDiverge with { Exit = demand }] };
            var result = CorridorAnalysis.Calculate(model);
            Near(result.Rows[0].Capacity, capacity, 1e-9, "그림 5-10 분류 수요/용량 경계의 상류 용량");
            Check(result.Rows[0].IndependentDensity == 10 && result.Rows[0].IndependentLos == "C",
                "역류 보정 전 개별 분석을 비교 기준으로 유지");
            Check(result.Warnings.Any(note => note.Contains(message)) &&
                result.Rows[0].Los == (capacity == 4000 ? "F" : "C"), "역류 검토 구간과 상류 등급");
            Near(result.Rows[1].Capacity, 6600, 1e-9, "분류 노드 용량이 분류 구간 하류 용량을 변경하지 않음");
        }
        var noNodeCapacity = CorridorAnalysis.Calculate(new CorridorInput
        {
            Segments = [spillbackUpstream, spillbackDiverge with { SpillbackNodeCapacity = null }],
        });
        Check(noNodeCapacity.Rows[0].Capacity == 6600 && noNodeCapacity.Warnings.Any(note => note.Contains("역류 시 본선 용량")),
            "조사 용량이 없으면 역류 검토 결과만 표시");
        var firstDiverge = CorridorAnalysis.Calculate(new CorridorInput { Segments = [spillbackDiverge] });
        Check(firstDiverge.Rows[0].Capacity == 6600 && firstDiverge.Warnings.Any(note => note.Contains("상류 본선 노드")),
            "분석 범위 밖의 역류 노드 용량 제외");
        var transferAfterExit = CorridorAnalysis.Calculate(new CorridorInput
        {
            Segments =
            [
                spillbackUpstream with { Kind = CorridorKind.Diverge, Main = 5000, Exit = 800 },
                spillbackDiverge,
            ],
        });
        Near(transferAfterExit.Rows[0].Capacity, 4800, 1e-9, "상류 노드 전달량의 분류 수요 차감 환산");
        var separatedSpillback = CorridorAnalysis.Calculate(new()
        {
            Segments = [spillbackUpstream, sideRoadRows[1].Segment, spillbackDiverge],
        });
        Check(separatedSpillback.Rows[0].Capacity == 4000 && separatedSpillback.Rows[1].Capacity == 3000 &&
            separatedSpillback.Warnings.Any(note => note.StartsWith("소구간 1 → 3")),
            "측도와 별개로 본선 상류 노드에 역류 보정 적용");
        var spillbackCongestion = new CorridorInput
        {
            Mode = CorridorMode.Congestion, PeakQuarterRates = [3900, 4200, 3950, 3800],
            Segments = [spillbackUpstream, spillbackDiverge],
        };
        var spillbackResult = CorridorAnalysis.Calculate(spillbackCongestion);
        Near(spillbackResult.BottleneckDischarge, 4000, 1e-9, "역류 상류 노드 용량에 감소율 중복 적용 방지");
        Near(spillbackResult.Rows[1].AdjustedFlow, 4000, 1e-9, "분류부 하류 연계분석으로 실질 유출량 전달");
        Check(spillbackResult.Rows[0].QueueLengthM > 0 && spillbackResult.Rows[0].Los == "F", "역류 노드 병목과 상류 대기행렬");

        var downstreamRoute = new CorridorInput
        {
            Mode = CorridorMode.Congestion, PeakQuarterRates = [3900, 4200, 3950, 3800],
            Segments =
            [
                new() { Main = 4200, MainCapacity = 4000 },
                new() { Main = 4200, Kind = CorridorKind.Diverge, Exit = 600 },
                new() { Main = 3600, Kind = CorridorKind.Weaving, LengthM = 250, Entry = 400, Exit = 500, RampThrough = 150 },
                new() { Main = 3500 },
            ],
        };
        var linkedDownstream = CorridorAnalysis.Calculate(downstreamRoute);
        Near(linkedDownstream.BottleneckDischarge, 3720, 1e-9, "하류 연계 병목 유출");
        var downstreamFlows = new[] { 3720d, 3720, 3520, 3020 };
        for (var i = 0; i < downstreamFlows.Length; i++)
            Near(linkedDownstream.Rows[i].AdjustedFlow, downstreamFlows[i], 1e-9, $"하류 분류·엇갈림 소구간 {i + 1} 조정 교통량");
        var linkedWeave = WeavingAnalysis.Calculate(new WeavingInput
        {
            MainUp = 3, MainDown = 3, RampUp = 1, RampDown = 1, Length = 250, Phf = 1,
            MainThrough = 2770, Entry = 250, Exit = 350, RampThrough = 150,
        });
        Near(linkedDownstream.Rows[2].Density, linkedWeave.Selected.Density!.Value, 1e-9, "하류 엇갈림 이동류별 조정 교통량과 밀도");
        Check(linkedDownstream.Rows[2].AdjustedWeavingMovements == new CorridorWeavingMovements(2770, 250, 350, 150),
            "하류 엇갈림과 다음 구간에 전달되는 본선 진출량");
        foreach (var rampThrough in new[] { 0m, 150m, 275m })
        foreach (var rampEntry in new[] { 0m, 150m })
        foreach (var offset in new[] { -.01m, 0m, .01m })
        {
            const decimal arriving = 3120;
            var rampExit = arriving + offset;
            var weave = downstreamRoute.Segments[2] with
            {
                Entry = rampEntry + rampThrough, Exit = rampExit + rampThrough, RampThrough = rampThrough,
                ObservedWeaving = 45, ObservedNonweaving = 80,
            };
            var route = downstreamRoute with
            {
                Segments = [downstreamRoute.Segments[0], downstreamRoute.Segments[1], weave,
                    downstreamRoute.Segments[3] with { Main = weave.Main + rampEntry - rampExit }],
            };
            if (offset > 0)
            {
                try
                {
                    CorridorAnalysis.Calculate(route);
                    throw new Exception("하류 본선 진입량보다 큰 유출 수요를 허용했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("하류 소구간 3") &&
                    error.Message.Contains("본선 유출 이동류")) { }
                continue;
            }
            var linked = CorridorAnalysis.Calculate(route);
            var movements = new CorridorWeavingMovements(arriving - rampExit, rampEntry, rampExit, rampThrough);
            Check(linked.Rows[2].AdjustedWeavingMovements == movements, "하류 엇갈림 이동류 보존");
            Near(linked.Rows[2].AdjustedFlow, (double)(arriving + rampEntry + rampThrough), 1e-9, "하류 엇갈림 전체 조정 수요");
            Near(linked.Rows[3].AdjustedFlow, (double)movements.MainLeaving, 1e-9, "연결로 통과량을 제외한 하류 본선 진입");
            var direct = WeavingAnalysis.Calculate(new()
            {
                MainUp = 3, MainDown = 3, RampUp = 1, RampDown = 1, Phf = 1, Length = 250,
                MainThrough = movements.MainThrough, Entry = movements.RampEntry, Exit = movements.RampExit, RampThrough = movements.RampThrough,
                ObservedWeaving = 45, ObservedNonweaving = 80,
            });
            Near(linked.Rows[2].Density, direct.Selected.Density!.Value, 1e-9, "하류 엇갈림 제4장 이동류 직접 대조");
            Check(linked.Rows[2].Los == direct.Selected.Los, "하류 엇갈림 제4장 LOS 직접 대조");
        }
        foreach (var (referenceDensity, expectedLos) in new[] { (15m, "C"), (22m, "D"), (22.01m, "E"), (27m, "E") })
        {
            var segments = downstreamRoute.Segments.ToArray();
            segments[1] = segments[1] with { DischargeDensity = referenceDensity };
            segments[2] = segments[2] with { DischargeDensity = referenceDensity };
            var linked = CorridorAnalysis.Calculate(downstreamRoute with { Segments = segments });
            Check(linked.Rows[1].Los == expectedLos && linked.Rows[2].Los == expectedLos &&
                linked.Rows[1].Density == (double)referenceDensity && linked.Rows[2].Density == (double)referenceDensity,
                "하류 참고밀도를 소구간별 서비스수준 표로 판정");
        }
        try
        {
            var segments = downstreamRoute.Segments.ToArray();
            segments[2] = segments[2] with { DischargeDensity = 27.01m };
            CorridorAnalysis.Calculate(downstreamRoute with { Segments = segments });
            throw new Exception("하류 엇갈림 기준 밀도 초과를 허용했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("소구간 3") &&
            error.Message.Contains("병목 유출량을 적용해도 F")) { }
        Console.WriteLine("제5장 하류 엇갈림 이동류 경계 18건 및 시설별 하류 참고밀도 5건 대조");
        var overloadedExit = downstreamRoute with
        {
            Segments = [downstreamRoute.Segments[0], downstreamRoute.Segments[1] with { Exit = 1800, DischargeDensity = 10 }],
        };
        try
        {
            CorridorAnalysis.Calculate(overloadedExit);
            throw new Exception("하류 분류 연결로의 용량 도달 판정을 참고 밀도가 덮어썼습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("병목 유출량을 적용해도 F")) { }

        // Equal entry and exit on the weave leave the downstream mainline rate equal to its upstream entry rate.
        var upstreamWeave = new CorridorSegment
        {
            Kind = CorridorKind.Weaving, LengthM = 250, Entry = 500, Exit = 500, RampThrough = 150,
            WaveDensity = 20, IndependentDensity = 20, IndependentLos = "D",
        };
        CorridorResult AnalyzeUpstreamWeave(decimal outflow) => CorridorAnalysis.Calculate(new()
        {
            Mode = CorridorMode.Congestion, Bottleneck = 2, PeakQuarterRates = [3500, 4200, 3600, 3400],
            Segments =
            [
                upstreamWeave with { Main = outflow },
                new() { Kind = CorridorKind.Merge, Main = outflow, Entry = 4200 - outflow, MainCapacity = 4000 },
            ],
        });
        // The queue fills the merge, so the 1:1 merge rule leaves 3720 - 3720 / (2 * 3) = 3100 for the upstream lanes.
        foreach (var outflow in new[] { 3099.99m, 3100m })
        {
            var upstream = AnalyzeUpstreamWeave(outflow).Rows[0];
            Check(upstream is { QueueLengthM: 0, WaveSpeed: null, Los: "D" }, "엇갈림 본선 유출이 병목 통과량 이하이면 충격파가 진입하지 않음");
        }
        var queuedWeave = AnalyzeUpstreamWeave(3180).Rows[0];
        var congestedDensityAtWeave = 120 - 3100d / 6600 * (120 - 28);
        var upstreamWeaveSpeed = (3180 - 3100d) / 3 / (congestedDensityAtWeave - 20);
        var remainingWeaveMinutes = 15 - 500 * .06 / (4000d / 3 / (120 - 28));
        Near(queuedWeave.WaveSpeed, -upstreamWeaveSpeed, 1e-9, "엇갈림 종점 본선 유출량을 사용한 충격파 속도");
        Near(queuedWeave.QueueLengthM, remainingWeaveMinutes * upstreamWeaveSpeed / .06, 1e-9, "첨두 15분 종료의 엇갈림 대기행렬 길이");
        var nextUpstreamResult = CorridorAnalysis.Calculate(new()
        {
            Mode = CorridorMode.Congestion, Bottleneck = 3, PeakQuarterRates = [3500, 4200, 3600, 3400],
            Segments =
            [
                new() { Main = 3320, WaveDensity = 20 },
                upstreamWeave with { Main = 3320 },
                new() { Kind = CorridorKind.Merge, Main = 3320, Entry = 880, MainCapacity = 4000 },
            ],
        });
        var nextUpstreamSpeed = (3320 - 3100d) / 3 / (congestedDensityAtWeave - 20);
        var nextUpstreamArrival = 15 - remainingWeaveMinutes + 250 * .06 / nextUpstreamSpeed;
        Near(nextUpstreamResult.Rows[1].QueueLengthM, 250, 1e-9, "충격파가 엇갈림 구간 전체에 도달");
        Near(nextUpstreamResult.Rows[0].ArrivalMinute, nextUpstreamArrival, 1e-9, "엇갈림 통과 후 상류 기본구간 진입시간");
        Near(nextUpstreamResult.Rows[0].QueueLengthM, (15 - nextUpstreamArrival) * nextUpstreamSpeed / .06, 1e-9,
            "엇갈림 통과 후 상류 기본구간 대기행렬 길이");

        foreach (var (capacity, exactLength) in new[] { (4920m, 8200m), (4980m, 8300m) })
        foreach (var difference in new[] { -.0001m, 0m, .0001m })
        {
            const double jamDensity = 103;
            var length = exactLength + difference;
            var origin = new CorridorSegment { Main = 5100, MainCapacity = capacity, LengthM = length, Lanes = 2, MainDown = 2 };
            var upstream = new CorridorSegment
            {
                Main = 4200, MainCapacity = 4400, IndependentDensity = 25, IndependentLos = "E", WaveDensity = 25,
                Lanes = 2, MainDown = 2,
            };
            var single = new CorridorInput
            {
                Mode = CorridorMode.Congestion, CapacityDrop = 20, JamDensity = (decimal)jamDensity,
                PeakQuarterRates = [3900, 5100, 4000, 3950], Segments = [origin],
            };
            var linked = CorridorAnalysis.Calculate(single with { Bottleneck = 2, Segments = [upstream, origin] });
            var isolated = CorridorAnalysis.Calculate(single);
            var traversal = 15 * (double)(length / exactLength);
            var filled = Math.Min(traversal, 15);
            var waveSpeed = (double)capacity / (2 * (jamDensity - 28));
            var share = (15 * filled - filled * filled / 2) / (15 * traversal);
            var queueDensity = jamDensity - .8 * (jamDensity - 28);
            Near(linked.Rows[1].WaveSpeed, -waveSpeed, 1e-12, "충격파 속도");
            Near(linked.Rows[1].QueueLengthM, (double)Math.Min(length, exactLength), 1e-9, "15분 종료 대기행렬");
            Near(linked.Rows[1].Share, share, 1e-12, "충격파 시공간 점유율");
            Near(linked.Rows[1].Density, 28 * (1 - share) + queueDensity * share, 1e-10, "충격파 시공간 가중 밀도");
            Check(isolated.Warnings.Any(note => note.StartsWith("충격파가 노선 상류 경계까지 도달")) == (difference <= 0),
                "노선 상류 경계 도달 안내");
            if (difference >= 0)
                Check(linked.Rows[0] is { WaveSpeed: null, ArrivalMinute: null, QueueLengthM: 0, Density: 25, Los: "E" },
                    "15분에 도달하거나 늦으면 다음 소구간에는 충격파가 진입하지 않음");
            else
            {
                var discharge = (double)capacity * .8;
                var upstreamQueueDensity = jamDensity - discharge / 4400 * (jamDensity - 28);
                var upstreamWave = (4200 - discharge) / 2 / (upstreamQueueDensity - 25);
                Near(linked.Rows[0].ArrivalMinute, traversal, 1e-12, "15분 직전 상류 진입 시점");
                Near(linked.Rows[0].QueueLengthM, (15 - traversal) * upstreamWave / .06, 1e-10, "15분 직전 상류 침투 길이");
                Check(linked.Rows[0].QueueLengthM > 0, "실제로 발생한 작은 대기행렬은 유지");
            }
        }
        foreach (var difference in new[] { -.001m, 0m, .001m })
        {
            var upstream = new CorridorSegment
            {
                Main = 3200, MainCapacity = 4000, Lanes = 2, MainDown = 2,
                IndependentDensity = 18, IndependentLos = "D", WaveDensity = 18,
            };
            var middle = upstream with { LengthM = 2000 + difference };
            var origin = upstream with { MainCapacity = 3000, LengthM = 1000, IndependentDensity = null, IndependentLos = null };
            var linked = CorridorAnalysis.Calculate(new()
            {
                Mode = CorridorMode.Congestion, CapacityDrop = 20, JamDensity = 103, Bottleneck = 3,
                PeakQuarterRates = [2750, 3200, 2700, 2650], Segments = [upstream, middle, origin],
            });
            Near(linked.Rows[1].ArrivalMinute, 3, 1e-12, "중간 소구간 경계 진입");
            Near(linked.Rows[1].QueueLengthM, (double)Math.Min(middle.LengthM, 2000), 1e-9, "두 구간 누적 종료 대기행렬");
            Near(linked.Rows[0].QueueLengthM, (double)Math.Max(0, -difference), 1e-9, "두 구간 도달 시간 누적");
            Check(linked.Rows[0].ArrivalMinute.HasValue == (difference < 0), "세 번째 소구간 진입 여부");
            if (difference == 0)
                Near(linked.Rows[1].Density, 34, 1e-10, "시공간 점유율 40%의 밀도");
        }
        Console.WriteLine("제5장 충격파 15분 경계 15건 · 상류 도달 표시, 진입 시간, 대기행렬 및 가중 밀도");

        foreach (var lanes in new[] { 2, 3 })
        foreach (var ramp in new[] { 0m, 599.99m, 600m, 600.01m })
        foreach (var length in new[] { 4999m, 5000m, 5001m })
        {
            const double jam = 103;
            var capacity = 1500 * lanes;
            var demand = capacity + 200;
            var upstreamDemand = demand - ramp;
            var isolated = new CorridorSegment
            {
                Main = upstreamDemand, MainCapacity = 6000, Lanes = lanes, MainDown = lanes,
                WaveDensity = 25, IndependentDensity = 25, IndependentLos = "E",
            };
            var result = CorridorAnalysis.Calculate(new()
            {
                Mode = CorridorMode.Congestion, Bottleneck = 2, CapacityDrop = 20, JamDensity = (decimal)jam,
                PeakQuarterRates = [capacity - 100, demand, capacity - 50, capacity - 150],
                Segments = [isolated, new() { Kind = CorridorKind.Merge, Main = upstreamDemand, Entry = ramp,
                    MainCapacity = capacity, Lanes = lanes, MainDown = lanes, LengthM = length }],
            });
            var downstream = capacity * .8;
            var time = (double)length * 3 / 1000;
            Near(result.BottleneckDischarge, downstream, 1e-9, "합류 병목 하류 통과량");
            Near(result.Rows[1].QueueLengthM, (double)Math.Min(length, 5000), 1e-9, "합류부 내 대기행렬");
            if (length >= 5000)
            {
                Check(result.Rows[0] is { ArrivalMinute: null, WaveSpeed: null, QueueLengthM: 0, Density: 25 },
                    "합류부 전체가 15분 전에 혼잡해지지 않으면 상류 진입 없음");
                continue;
            }
            var upstream = downstream - (double)Math.Min(ramp, 600);
            var queuedDensity = jam - upstream / 6000 * (jam - 28);
            var wave = ((double)upstreamDemand - upstream) / lanes / (queuedDensity - 25);
            var queue = (15 - time) * wave / .06;
            var share = queue / (double)isolated.LengthM * (15 - time) / 30;
            Near(result.Rows[0].AdjustedFlow, upstream, 1e-9, "일대일 합류 수용량과 상류 통과량");
            Near(result.Rows[0].ArrivalMinute, time, 1e-12, "합류부 시점 도달 시간");
            Near(result.Rows[0].WaveSpeed, -wave, 1e-10, "일대일 합류 이후 충격파 속도");
            Near(result.Rows[0].QueueLengthM, queue, 1e-9, "일대일 합류 이후 대기행렬");
            Near(result.Rows[0].Density, 25 * (1 - share) + queuedDensity * share, 1e-10, "일대일 합류 이후 가중 밀도");
        }
        var consecutiveMerges = CorridorAnalysis.Calculate(new()
        {
            Mode = CorridorMode.Congestion, Bottleneck = 3, CapacityDrop = 20, JamDensity = 103,
            PeakQuarterRates = [3900, 4800, 4050, 4000],
            Segments =
            [
                new() { Main = 3900, MainCapacity = 6000, WaveDensity = 25 },
                new() { Kind = CorridorKind.Merge, Main = 3900, Entry = 300, MainCapacity = 6000,
                    LengthM = 200, WaveDensity = 25 },
                new() { Kind = CorridorKind.Merge, Main = 4200, Entry = 600, MainCapacity = 4500, LengthM = 500 },
            ],
        });
        Near(consecutiveMerges.BottleneckDischarge, 3600, 1e-9, "연속 합류의 병목 유출");
        Near(consecutiveMerges.Rows[1].AdjustedFlow, 3000, 1e-9, "첫 합류에서 600 수용");
        Near(consecutiveMerges.Rows[0].AdjustedFlow, 2700, 1e-9, "둘째 합류에서 실제 수요 300 수용");
        Near(consecutiveMerges.Rows[0].ArrivalMinute, 1.5 + 200 * .06 / (400d / 40.5), 1e-12, "연속 합류의 충격파 도달");
        Console.WriteLine("제5장 일대일 합류 25건 · 수용량 경계, 소구간 전체 혼잡 시점 및 연속 합류 대조");

        foreach (var mergeOrigin in new[] { false, true })
        foreach (var kind in new[] { CorridorKind.Basic, CorridorKind.Merge, CorridorKind.Diverge, CorridorKind.Weaving })
        foreach (var difference in new[] { -.01m, -.00000000000001m, 0m, .00000000000001m, .01m })
        {
            const decimal transferred = 3000;
            var outflow = transferred + difference;
            var rampEntry = kind switch { CorridorKind.Merge => 250, CorridorKind.Weaving => 400, _ => 0 };
            var rampExit = kind switch { CorridorKind.Diverge => 200, CorridorKind.Weaving => 500, _ => 0 };
            var upstream = new CorridorSegment
            {
                Kind = kind, Main = outflow - rampEntry + rampExit, Entry = rampEntry, Exit = rampExit,
                RampThrough = kind == CorridorKind.Weaving ? 150 : 0, MainCapacity = 6600,
                WaveDensity = 20, IndependentDensity = 20, IndependentLos = kind == CorridorKind.Basic ? "E" : "D",
            };
            var origin = new CorridorSegment
            {
                Kind = mergeOrigin ? CorridorKind.Merge : CorridorKind.Basic,
                Main = mergeOrigin ? 3100 : 4200, Entry = mergeOrigin ? 1600 : 0,
                MainCapacity = mergeOrigin ? 4500 : 3750, LengthM = 250,
            };
            var linked = CorridorAnalysis.Calculate(new()
            {
                Mode = CorridorMode.Congestion, Bottleneck = 2, CapacityDrop = 20, JamDensity = 103,
                Segments = [upstream, origin],
            });
            var row = linked.Rows[0];
            if (difference <= 0)
            {
                Check(row is { WaveSpeed: null, ArrivalMinute: null, QueueLengthM: 0, Density: 20 },
                    "종점 수요가 상류 전달량 이하이면 충격파 정지");
                continue;
            }
            var expectedDensity = 103 - 3000d / 6600 * 75;
            var wave = (double)difference / 3 / (expectedDensity - 20);
            var arrival = origin.MainCapacity == 4500 ? .75 : .9;
            var queue = (15 - arrival) * wave / .06;
            Check(row.QueueLengthM > 0 && row.WaveSpeed < 0, "입력된 실제 초과량만큼 상류 전파");
            Near(row.AdjustedFlow, (double)transferred, 1e-12, "본선 상류 전달량");
            Near(row.ArrivalMinute, arrival, 1e-12, "본선 상류 도달 시각");
            Near(row.QueueLengthM, queue, Math.Max(queue * 1e-10, 1e-20), "상류 전파 길이");
        }
        foreach (var difference in new[] { -.00000000000001m, 0m, .00000000000001m })
        {
            var linked = CorridorAnalysis.Calculate(new()
            {
                Mode = CorridorMode.Congestion, Bottleneck = 2,
                Segments =
                [
                    new() { Main = 3600 + difference, WaveDensity = 20 },
                    new() { Main = 4100, MainCapacity = 4200, LengthM = 250 },
                    new() { Kind = CorridorKind.Diverge, Main = 4100, Exit = 800,
                        EffectiveExitRampCapacity = 820, SpillbackNodeCapacity = 3600 },
                ],
            });
            Check(linked.BottleneckDischarge == 3600 && (linked.Rows[0].QueueLengthM > 0) == (difference > 0),
                "역류 시 정밀한 상류 노드 상한에 따른 전파 경계");
        }
        Console.WriteLine("제5장 병목 통과량과 상류 종점 수요 43건 · 동률·미세 초과와 충격파 전파");

        var corridorImportFolder = Directory.CreateTempSubdirectory("khcm26-corridor-import-");
        try
        {
            var connectorPath = Path.Combine(corridorImportFolder.FullName, "connector.khcm26");
            var overCapacityPath = Path.Combine(corridorImportFolder.FullName, "slope-over-capacity.khcm26");
            HighwayFiles.Write(overCapacityPath, HighwayExamples.Load(2) with { Volume = 5000 });
            var overCapacitySegment = CorridorFiles.ImportSegment(overCapacityPath);
            var overCapacityCorridor = CorridorAnalysis.Calculate(new() { Segments = [overCapacitySegment] });
            Check(overCapacitySegment is { IndependentLos: "F", IndependentDensity: null } &&
                overCapacityCorridor.Rows[0] is { Los: "F", Density: null }, "제2장 LOS F 가져오기에서 28을 측정 밀도로 전달하지 않음");
            var directOverCapacity = CorridorAnalysis.Calculate(new() { Segments = [new CorridorSegment { Main = 7000 }] });
            Check(directOverCapacity.Rows[0] is { Los: "F", Density: null }, "제5장 기본구간 직접 입력 과포화 밀도");
            var weavingPath = Path.Combine(corridorImportFolder.FullName, "weaving.khcm26");
            var corridorPath = Path.Combine(corridorImportFolder.FullName, "corridor.khcm26");
            CorridorFiles.Write(corridorPath, spillbackCongestion);
            var loadedSpillback = CorridorFiles.Read(corridorPath);
            Check(loadedSpillback.Segments.SequenceEqual(spillbackCongestion.Segments), "제5장 분류 실질 용량과 역류 노드 용량 보존");
            Near(CorridorAnalysis.Calculate(loadedSpillback).BottleneckDischarge, 4000, 1e-9, "제5장 역류 노드 재열기 및 재계산");

            var workZone = HighwayExamples.Load(6) with { Phf = .85m, LaneWidth = 3.5m, ShoulderClearance = 1.5m };
            var workZoneCapacity = HighwayAnalysis.Calculate(workZone with { MiddlePercent = 0 }).Capacity;
            var workZonePath = Path.Combine(corridorImportFolder.FullName, "work-zone.khcm26");
            var officialWorkZonePath = Path.Combine(corridorImportFolder.FullName, "work-zone.khcs");
            HighwayFiles.Write(workZonePath, workZone);
            HighwayFiles.WriteOfficial(officialWorkZonePath, workZone);
            var importedCapacity = CorridorFiles.ImportSpillbackCapacity(workZonePath);
            Near((double)importedCapacity, workZoneCapacity, 1e-8, "제2장 공사구간 용량의 승용차 환산");
            Check(importedCapacity == CorridorFiles.ImportSpillbackCapacity(officialWorkZonePath), "KHCS와 자체 파일의 공사구간 용량 일치");
            var peak = decimal.Ceiling(importedCapacity) + 100;
            CorridorFiles.Write(corridorPath, spillbackCongestion with
            {
                PeakQuarterRates = [peak - 200, peak, peak - 170, peak - 250],
                Segments = [
                    spillbackUpstream with { Main = peak },
                    spillbackDiverge with { Main = peak, SpillbackNodeCapacity = importedCapacity },
                ],
            });
            var savedWorkZone = CorridorFiles.Read(corridorPath);
            Check(savedWorkZone.Segments[1].SpillbackNodeCapacity == importedCapacity, "재열기 후 공사구간 용량 원정밀도 보존");
            var workZoneSpillback = CorridorAnalysis.Calculate(savedWorkZone);
            Near(workZoneSpillback.BottleneckDischarge, workZoneCapacity, 1e-8, "공사구간 용량을 역류 병목 통과량으로 적용");
            Near(workZoneSpillback.Rows[1].AdjustedFlow, workZoneCapacity, 1e-8, "공사구간 용량이 하류 분류 수요에 반영");
            HighwayFiles.Write(workZonePath, workZone with { WorkZone = false });
            try
            {
                CorridorFiles.ImportSpillbackCapacity(workZonePath);
                throw new Exception("일반 기본구간의 용량을 공사구간 용량으로 가져옴");
            }
            catch (InvalidDataException error) { Check(error.Message.Contains("공사구간 조건"), "일반 기본구간 선택 안내"); }

            var leftConnector = ConnectorExamples.Load(2) with
            {
                Side = ConnectorSide.Left, Distance = 600, Main = new(2600, 13), Ramp = new(450, 6),
            };
            ConnectorFiles.Write(connectorPath, leftConnector);
            var leftSegment = CorridorFiles.ImportSegment(connectorPath);
            Check(leftSegment.ConnectorSide == ConnectorSide.Left && leftSegment.NeighborDistance == 600 &&
                leftSegment.NeighborDemand > 0, "제5장 좌측 접속과 500m 초과 거리 및 인접 수요 보존");
            var leftConnectorResult = ConnectorAnalysis.Calculate(leftConnector);
            var recomputedLeft = CorridorAnalysis.Calculate(new CorridorInput
            {
                Segments = [leftSegment with { IndependentDensity = null, IndependentLos = null }],
            });
            Near(recomputedLeft.Rows[0].Density, leftConnectorResult.Density!.Value, 1e-8, "제3장의 좌측 접속 보정을 제5장 재계산에 유지");
            Check(recomputedLeft.Rows[0].ConnectorComparison is null && recomputedLeft.Warnings.Any(note => note.Contains("500m 초과")),
                "500m 초과 보존값은 제5장 밀도에 미적용");
            var linkedLeft = CorridorAnalysis.Calculate(new CorridorInput
            {
                Mode = CorridorMode.Congestion,
                Segments = [new CorridorSegment { Main = 3600, MainCapacity = 3500 }, leftSegment],
            });
            var directDownstream = ConnectorAnalysis.Calculate(leftConnector with
            {
                HasAdjacentRamp = false, Phf = 1, Main = new(3255), Ramp = new(leftSegment.Entry),
            });
            Near(linkedLeft.Rows[1].AdjustedFlow, 3255 + (double)leftSegment.Entry, 1e-8, "제5장 병목 유출을 하류 좌측 합류 수요에 적용");
            Near(linkedLeft.Rows[1].Density, directDownstream.Density!.Value, 1e-8, "하류 연계계산과 제3장 좌측 합류 직접 계산 대조");

            var fiveLaneConnector = ConnectorExamples.Load(2) with { MainLanes = 5 };
            ConnectorFiles.Write(connectorPath, fiveLaneConnector);
            var fiveLaneResult = ConnectorAnalysis.Calculate(fiveLaneConnector);
            Check(fiveLaneResult.Checks[0].Capacity == 8800 && CorridorFiles.ImportSegment(connectorPath).MainCapacity == 11000,
                "제5장 물리적 본선 5차로 용량과 제3장 유효 4차로 용량 구분");

            var measuredWeaving = WeavingExamples.Load(2) with { ObservedWeaving = 45, ObservedNonweaving = 80 };
            WeavingFiles.Write(weavingPath, measuredWeaving);
            var measuredSegment = CorridorFiles.ImportSegment(weavingPath);
            Check(measuredSegment.ObservedWeaving == 45 && measuredSegment.ObservedNonweaving == 80,
                "제5장 엇갈림·비엇갈림 관측속도 가져오기");
            CorridorFiles.Write(corridorPath, new CorridorInput
            {
                Segments = [leftSegment, measuredSegment with { IndependentDensity = null, IndependentLos = null }],
            });
            var reopenedCorridor = CorridorFiles.Read(corridorPath);
            Check(reopenedCorridor.Segments[0].ConnectorSide == ConnectorSide.Left &&
                reopenedCorridor.Segments[1].ObservedWeaving == 45 && reopenedCorridor.Segments[1].ObservedNonweaving == 80,
                "제5장 가져온 조건의 프로젝트 저장·재열기");
            var reopenedCorridorResult = CorridorAnalysis.Calculate(reopenedCorridor);
            Near(reopenedCorridorResult.Rows[1].Density, WeavingAnalysis.Calculate(measuredWeaving).Selected.Density!.Value, 1e-8,
                "제4장 관측속도 적용 결과의 제5장 재계산");

            var laneAddition = leftConnector with
            {
                ChangesMainlineLanes = true, PairedJunctionDistance = 751, MainLanes = 3, RampLanes = 1,
                Phf = 1, MainSpeed = 100, RampSpeed = 60, Main = new(2600), Ramp = new(500),
            };
            ConnectorFiles.Write(connectorPath, laneAddition);
            var addedLane = CorridorFiles.ImportSegment(connectorPath);
            Check(addedLane is { ChangesMainlineLanes: true, Kind: CorridorKind.Merge, Lanes: 3, MainDown: 4 },
                "부록 B.4 1차로 추가 형상 보존");
            var addedLaneResult = CorridorAnalysis.Calculate(new() { Segments = [addedLane] });
            var basicAfterAddition = HighwayAnalysis.Calculate(new() { Volume = 3100, Phf = 1, Lanes = 4 });
            Near(addedLaneResult.Rows[0].Capacity, basicAfterAddition.Capacity, 1e-8, "차로 추가 후 기본구간 용량");
            Near(addedLaneResult.Rows[0].Density, basicAfterAddition.Density, 1e-8, "차로 추가 후 기본구간 밀도");
            var designAfterAddition = CorridorAnalysis.Calculate(new() { Mode = CorridorMode.Design, Segments = [addedLane] });
            Check(designAfterAddition.Rows[0].RequiredLanes.HasValue, "차로 추가 후 기본구간 최소 차로 수");

            ConnectorFiles.Write(connectorPath, laneAddition with { Type = ConnectorType.Diverge, MainLanes = 2, Ramp = new(1800) });
            var droppedLane = CorridorFiles.ImportSegment(connectorPath);
            Check(droppedLane is { ChangesMainlineLanes: true, Kind: CorridorKind.Diverge, Lanes: 2, MainDown: 1 },
                "부록 B.4 1차로 축소 형상 보존");
            CorridorFiles.Write(corridorPath, new CorridorInput { Segments = [addedLane, droppedLane] });
            var savedLaneChanges = CorridorFiles.Read(corridorPath);
            Check(savedLaneChanges.Segments.SequenceEqual([addedLane, droppedLane]), "제5장 차로 추가·축소 저장 및 재열기");
            var laneChanges = CorridorAnalysis.Calculate(savedLaneChanges);
            Near(laneChanges.Rows[1].Density, HighwayAnalysis.Calculate(new() { Volume = 2600, Phf = 1, Lanes = 2 }).Density, 1e-8,
                "차로 축소 전 본선 기본구간 밀도");
            Check(laneChanges is { Los: "F" } && laneChanges.Rows[1].Los == "F" &&
                laneChanges.Warnings.Any(x => x.Contains("하류 차로 수")), "연결로 용량 도달 판정과 이웃 구간 차로 수 불일치");
            var gradeBeforeDrop = HighwayAnalysis.Calculate(new() { Volume = 2600, Phf = 1, Lanes = 2 }).Grade;
            foreach (var (rampFlow, expected) in new (decimal Flow, string Grade)[] { (1799, gradeBeforeDrop), (1801, "F") })
            {
                var laneDropBoundary = CorridorAnalysis.Calculate(new() { Segments = [droppedLane with { Exit = rampFlow }] });
                Check(laneDropBoundary.Los == expected, "차로 축소의 연결로 용량 바로 아래·위");
            }
            try
            {
                CorridorAnalysis.Calculate(new() { Mode = CorridorMode.Congestion, Segments = [
                    new CorridorSegment { Main = 4000, MainCapacity = 3500 }, addedLane,
                ] });
                throw new Exception("본선 차로 변경이 있는 노선에서 간소화 연계분석을 실행함");
            }
            catch (InvalidDataException error) { Check(error.Message.Contains("차로 수가 일정"), "차로 변경의 혼잡 연계 적용 범위"); }
            var majorInput = new ConnectorInput
            {
                Type = ConnectorType.Merge, Phf = .8m, Main = new(2400, 20), Ramp = new(800, 10),
                Major = new(new(3, 100, 6000), new(2, 80), new(4, 120, 4200)),
            };
            ConnectorFiles.Write(connectorPath, majorInput);
            var majorMerge = CorridorFiles.ImportSegment(connectorPath);
            var chapterThreeMajorMerge = ConnectorAnalysis.Calculate(majorInput);
            Check(majorMerge.Major == majorInput.Major && majorMerge.Main == (decimal)chapterThreeMajorMerge.Main.Peak,
                "부록 B.5 도로별 형상과 첨두환산승용차교통류율 가져오기");
            var majorMergeResult = CorridorAnalysis.Calculate(new() { Mode = CorridorMode.Design, Segments = [majorMerge] });
            Check(majorMergeResult is { Los: "", CriticalSegments.Count: 0 } &&
                majorMergeResult.Rows[0] is { Density: null, RequiredLanes: null } && majorMergeResult.Rows[0].RoadChecks.Count == 3,
                "부록 B.5 합류는 도로별 용량 검사만 제공");
            for (var i = 0; i < 3; i++)
            {
                var actual = majorMergeResult.Rows[0].RoadChecks[i];
                var reference = chapterThreeMajorMerge.Checks[i];
                Near(actual.Flow, reference.Flow, 1e-8, "부록 B.5 합류 도로별 환산 수요");
                Near(actual.Capacity, reference.Capacity, 1e-8, "부록 B.5 합류 도로별 용량");
            }
            var mergeAtCapacity = CorridorAnalysis.Calculate(new() { Segments = [majorMerge with { Main = 3000, Entry = 1200 }] });
            Check(!mergeAtCapacity.Rows[0].RoadChecks[2].Pass && mergeAtCapacity.Rows[0].RoadChecks[2].Capacity == 4200,
                "부록 B.5 합류 후 본선 용량 도달 경계");

            var majorDivergeInput = majorInput with
            {
                Type = ConnectorType.Diverge, Main = new(3600), Ramp = new(1200), Phf = 1,
                Major = new(new(4, 100), new(2, 80, 1199), new(3, 100)),
            };
            ConnectorFiles.Write(connectorPath, majorDivergeInput);
            var majorDiverge = CorridorFiles.ImportSegment(connectorPath);
            CorridorFiles.Write(corridorPath, new()
            {
                Segments = [majorDiverge, new CorridorSegment { Main = 2400, Lanes = 3 }],
            });
            var savedMajor = CorridorFiles.Read(corridorPath);
            Check(savedMajor.Segments[0] == majorDiverge, "부록 B.5 자체 프로젝트 저장 및 재열기");
            var divergeChecks = CorridorAnalysis.Calculate(savedMajor);
            Near(divergeChecks.Rows[0].Density, .0109 * 3600 / 4, 1e-8, "부록 B.5 식 3B-5 분류 상류 400m 밀도");
            Check(divergeChecks.CriticalSegments.SequenceEqual([2]) && !divergeChecks.Rows[0].RoadChecks[2].Pass &&
                divergeChecks.Rows[0].RoadChecks[1].Flow == 2400 && divergeChecks.Rows[0].RoadChecks[0].Capacity == 8800,
                "부록 B.5 분류 후 본선 수요·도로 용량 검사와 노선 LOS 분리");
            Check(!divergeChecks.Warnings.Any(note => note.Contains("차로 수가 다릅니다") || note.Contains("진입 수요가 다릅니다")),
                "부록 B.5 분류 본선 하류 노드 연결");
            var majorSpillback = CorridorAnalysis.Calculate(new()
            {
                Segments = [majorDiverge, spillbackDiverge with { Main = 2400, SpillbackNodeCapacity = 2000 }],
            });
            Check(majorSpillback.Rows[0].RoadChecks[1] is { Capacity: 2000, Flow: 2400, Pass: false } &&
                majorSpillback.Rows[0].RoadChecks[0].Capacity == 8800 && majorSpillback.Rows[0].Capacity == 3200,
                "후속 분류부 역류 상한을 고속도로 간 분류의 본선 하류 도로에 적용");
            try
            {
                CorridorAnalysis.Calculate(savedMajor with { Mode = CorridorMode.Congestion });
                throw new Exception("고속도로 간 접속부에 간소화 혼잡 연계분석 적용");
            }
            catch (InvalidDataException error) { Check(error.Message.Contains("적용 범위 밖"), "부록 B.5 간소화 혼잡 범위 확인"); }

            ConnectorFiles.Write(connectorPath, laneAddition with { PairedJunctionDistance = 750 });
            try
            {
                CorridorFiles.ImportSegment(connectorPath);
                throw new Exception("연계 엇갈림 절차를 일반 합류부로 가져옴");
            }
            catch (InvalidDataException error) { Check(error.Message.Contains("엇갈림"), "제5장 750m 포함 경계의 엇갈림 분석 안내"); }
        }
        finally { corridorImportFolder.Delete(true); }
        if (args.Length == 1)
        {
            for (var i = 1; i <= 3; i++)
            {
                var path = Path.Combine(args[0], $"corridor-example-{i}.khcm26");
                var model = CorridorExamples.Load(i);
                CorridorFiles.Write(path, model);
                var loaded = CorridorFiles.Read(path);
                Check(CorridorFiles.IsCorridor(path) && model.Segments.SequenceEqual(loaded.Segments) &&
                    CorridorAnalysis.Calculate(model).Los == CorridorAnalysis.Calculate(loaded).Los, "종합분석 프로젝트 재열기");
            }
        }
        Console.WriteLine($"제5장 설계·혼잡 검증 통과 · 설계 {corridorDesign.Los} · 연계 {string.Join(",", corridorCongestion.Rows.Select(row => row.Los))} · 대기행렬 {corridorCongestion.QueueLengthM:F1}m");

        if (args.Length == 1)
        {
            var importedBasic = CorridorFiles.ImportSegment(Path.Combine(args[0], "highway-example-1.khcm26"));
            Near((double)importedBasic.Main, 2000 / .95 * 1.1, 1e-8, "기본구간 환산 단위 재사용");
            var importedConnector = CorridorFiles.ImportSegment(Path.Combine(args[0], "connector-example-1.khcm26"));
            var importedWeaving = CorridorFiles.ImportSegment(Path.Combine(args[0], "weaving-example-2.khcm26"));
            var mergedInputs = CorridorAnalysis.Calculate(new() { Segments = [importedBasic, importedConnector, importedWeaving] });
            Near(mergedInputs.Rows[1].ConnectorComparison?.Adjacent.Density, 16.3462219641, 1e-8, "연결로 파일의 인접 조건 밀도 유지");
            Near(mergedInputs.Rows[2].Demand, 7833.333333333334, 1e-8, "엇갈림 시간 교통량 재구성");
            Near(mergedInputs.Rows[2].Density, 20.56742825008912, 1e-8, "엇갈림 개별 밀도 유지");
        }
    }
}
