using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class SignalWorkflowCheck
{
    private static async Task CheckSharedPermissiveAndPhf(SignalWindow signal, WorkspaceWindow workspace,
        string output, Action<bool, string> require)
    {
        const SignalTurn pair = SignalTurn.Left | SignalTurn.Through;
        const SignalDirection nb = SignalDirection.Northbound;
        var tabs = Field<TabControl>(signal, "tabs");
        var phase = Field<TabPage>(signal, "phasePage");
        var traffic = Field<TabPage>(signal, "trafficPage");
        var baseInput = SignalExamples.FourLegBlank();
        var input = baseInput with
        {
            Name = "좌직 공용 합성",
            Approaches = baseInput.Approaches.Select(a => a with
            {
                Lanes = [new(pair), new(SignalTurn.Through | SignalTurn.Right)],
                PermissiveLeft = true, Left = new(135), Through = new(305), Right = new(120), Phf = .87,
                RightTiming = new(0, 0) { NoPedestrianConflict = true },
            }).ToArray(),
            Stages = new[] { true, false }.Select(vertical => new SignalStage
            {
                Green = 27, Yellow = 3,
                Permissions = baseInput.Approaches.Where(a => vertical ==
                    (a.Direction is SignalDirection.Northbound or SignalDirection.Southbound))
                    .Select(a => new SignalPermission(a.Direction, pair)).ToArray(),
            }).ToArray(),
        };

        CheckSharedLeftRightReport(baseInput, require);
        var result = SignalAnalysis.Calculate(input);
        var report = SignalAnalysisSheet.Build(input, result);
        var uniformByMovement = report.Blocks
            .SkipWhile(block => block is not SheetHeading { Text: "○ 이동류 평균균일지체 dU (초/대)" })
            .OfType<SheetTable>().First().Rows;
        var earlyRed = uniformByMovement.Single(row => row[1].Text == "RTOR1");
        var lateRed = uniformByMovement.Single(row => row[0].Text == "RTOR2");
        require(earlyRed.Skip(2).All(cell => cell.BlankInExcel) &&
            Enumerable.Range(0, 4).All(index => lateRed[2 + index * 2].Value is double delay && delay == 5),
            "좌·직 비보호 합성 분석지 · 없는 선행 적색 구간의 균일지체는 공란, 후행 적색 구간은 표시");
        var rows = report.Blocks.OfType<SheetTable>().SelectMany(table => table.Rows).ToArray();
        foreach (var (label, format) in new[] { ("접근경사 (%)", "0.0"), ("경사 보정계수 fG", "0.00"), ("차로폭 보정계수 fw", "0.00") })
            require(rows.Single(row => row[0].Text == label).Skip(1).All(cell => cell.Format == format),
                $"신호 분석지 · {label}의 불필요한 소수 자리 생략");
        var precise = input with
        {
            Approaches = input.Approaches.Select((approach, index) => index == 0
                ? approach with { Grade = 1.25, Lanes = [approach.Lanes[0] with { Width = 2.9 }, approach.Lanes[1]] } : approach).ToArray(),
        };
        var preciseRows = SignalAnalysisSheet.Build(precise, SignalAnalysis.Calculate(precise)).Blocks
            .OfType<SheetTable>().SelectMany(table => table.Rows).ToArray();
        foreach (var (label, format, value) in new[]
        {
            ("접근경사 (%)", "0.00", 1.25), ("경사 보정계수 fG", "0.000", .985), ("차로폭 보정계수 fw", "0.000", .965),
        })
        {
            var cells = preciseRows.Single(row => row[0].Text == label).Skip(1).ToArray();
            require(cells.All(cell => cell.Format == format) && cells.Any(cell => cell.Value is double number && number == value),
                $"신호 분석지 · {label}에 필요한 계산 자릿수 보존");
        }
        require(rows.Any(row => row.Count == 10 && row[1].Text == "LTPM" &&
            Enumerable.Range(0, 4).All(index => row[3 + index * 2].Value is double value && value == input.Cycle)),
            "좌·직 비보호 합성 분석지 · 순수 비보호 좌회전의 분석주기 표시");
        var throughByApproach = result.Approaches.Select(approach => approach.ReportSharedThrough).ToArray();
        var throughRows = rows.Where(row => row.Count == 10 && row[1].Text == "THOG").ToArray();
        require(throughByApproach.Length == 4 && throughByApproach.All(move => move is { Demand: > 0, Capacity: > 0, UniformDelay: > 0 }),
            "좌·직 비보호 합성 · 직·우 공용차로 직진 수요, 용량, 균일지체 계산");
        foreach (var (caption, measure) in new (string, Func<SignalRightMovement, double>)[]
        {
            ("수요", move => move.Demand), ("용량", move => move.Capacity), ("균일지체", move => move.UniformDelay),
        })
            require(throughRows.Any(row => throughByApproach.Select((move, index) =>
                move is not null && row[3 + index * 2].Value is double value &&
                value == Math.Round(measure(move), 1, MidpointRounding.AwayFromZero)).All(match => match)),
                $"좌·직 비보호 합성 분석지 · 직·우 공용차로 직진 {caption} 표시");
        var leftLaneThrough = result.Approaches.Select(approach => approach.LaneAllocation![0].Through).ToArray();
        require(leftLaneThrough.All(demand => demand > 0) && throughRows.Any(row =>
                leftLaneThrough.Select((demand, index) => row[2 + index * 2].Value is double value &&
                    value == Math.Round(demand, 1, MidpointRounding.AwayFromZero)).All(match => match)),
            "좌·직 비보호 합성 분석지 · 좌·직 차로의 실제 직진 배분량 표시");
        var throughGroups = result.Approaches.Select(approach => approach.Groups.Single(group => group.Turns == SignalTurn.Through)).ToArray();
        require(throughRows.Any(row => throughGroups.Select((group, index) =>
                row[2 + index * 2].Value is double leftCapacity && row[3 + index * 2].Value is double rightCapacity &&
                Math.Abs(leftCapacity + rightCapacity - group.Capacity) < .11).All(match => match)),
            "좌·직 비보호 합성 분석지 · 두 차로의 직진 용량 합계가 차로군과 일치");
        require(throughRows.Any(row => throughGroups.Select((group, index) =>
                row[2 + index * 2].Value is double leftDelay && row[3 + index * 2].Value is double rightDelay &&
                Math.Abs((leftDelay * leftLaneThrough[index] + rightDelay * throughByApproach[index]!.Demand) /
                    group.Demand - group.UniformDelay) < .051).All(match => match)),
            "좌·직 비보호 합성 분석지 · 차로별 직진 균일지체의 가중평균이 차로군과 일치");
        var split = input with { Approaches = input.Approaches.Select(approach => approach.Direction == SignalDirection.Westbound
            ? approach with { Left = new(375) } : approach).ToArray() };
        var splitResult = SignalAnalysis.Calculate(split);
        var splitRows = SignalAnalysisSheet.Build(split, splitResult).Blocks
            .OfType<SheetTable>().SelectMany(table => table.Rows).ToArray();
        var westLeftLane = 3;
        require(splitResult.Approaches.Single(approach => approach.Direction == SignalDirection.Westbound)
                .LaneAllocation![0] is { Left: > 0, Through: 0 } &&
            splitRows.Single(row => row[0].Text == "실질적 차로이용")[westLeftLane].Text == "좌" &&
            splitRows.Single(row => row[0].Text == "차로 / 진행방향")[westLeftLane].Text == "1차로\n좌·직",
            "좌·직 비보호 합성 분석지 · 좌회전만 배분된 차로의 실질 이용과 노면표시 구분");
        var delayGroups = rows.Single(row => row[0].Text == "평균증분지체");
        require(delayGroups.Skip(1).All(cell => cell.IsNumber) && delayGroups.Skip(1).Sum(cell => cell.ColumnSpan) == 8,
            "좌·직 비보호 합성 분석지 · 차로군별 증분지체와 차로 열을 빠짐없이 표시");
        foreach (var label in new[] { "연동보정계수\nPF", "평균대기행렬지체\ndQ" })
            require(rows.Single(row => row[0].Text == label).Skip(1).All(cell => cell.BlankInExcel),
                $"좌·직 비보호 합성 분석지 · 입력이 없는 {label.Split('\n')[1]} 공란");
        var survey = SignalAnalysisSheet.Build(input with { SurveyWindow = new("", "09:15") }, result)
            .Blocks.OfType<SheetFields>().SelectMany(block => block.Items).Single(field => field.Label == "조사일시").Value;
        require(survey.EndsWith(" 09:15", StringComparison.Ordinal) && !survey.Contains('~'),
            "분석지 · 조사시간 한쪽 입력에서 빈 구간 구분자 생략");
        foreach (var label in new[] { "우 (RTOG)", "우 (RTOR)" })
            require(rows.Single(row => row[0].Text == label).Skip(1).Any(cell => cell.IsNumber && !cell.BlankInExcel),
                $"좌·직 비보호 합성 분석지 · {label} 차로별 배분 표시");

        var formatted = FacilityPrintNumbers.Format(report);
        var printFields = formatted.ForPrint().Blocks.OfType<SheetTable>().SelectMany(table => table.Rows);
        static int PhfCells(IEnumerable<IReadOnlyList<SheetCell>> source) =>
            source.Where(row => row.Count > 0 && row[0].Text.StartsWith("첨두시간계수", StringComparison.Ordinal))
                .SelectMany(row => row.Skip(1)).Count(cell => cell.Format == "0.00" && cell.DisplayText(grouped: true) == "0.87");
        require(PhfCells(rows) >= 4 && PhfCells(printFields) >= 4, "PHF 0.87의 Excel·PDF 공용 표시 정밀도");
        var printSheet = formatted.ForPrint();
        using (var fonts = new SheetFonts(printSheet))
        {
            var tables = SheetPages.Layout(printSheet, fonts).SelectMany(page => page.Items)
                .OfType<SheetPages.TableItem>().ToArray();
            require(tables.Length > 0 && tables.All(table =>
                table.ColumnX[0] >= fonts.SideMargin - .05f &&
                table.ColumnX[^1] <= fonts.PageWidth - fonts.SideMargin + .05f),
                "신호 PDF의 표가 Excel과 같은 인쇄 여백에 들어감");
        }
        AnalysisSheetExport.Write(report, Path.Combine(output, "phf-087.xlsx"));
        AnalysisSheetExport.Write(report, Path.Combine(output, "phf-087.pdf"));

        var originalBounds = workspace.Bounds;
        var scratch = Directory.CreateTempSubdirectory("khca-phf-window-");
        try
        {
            foreach (var size in new[] { new Size(1024, 720), new Size(1280, 800) })
            {
                var gallery = Subfolder(output, $"{size.Width}x{size.Height}");
                var project = Path.Combine(scratch.FullName, input.Name + ".khca26");
                SignalFiles.Write(project, input);
                workspace.Size = size;
                Call(signal, "LoadInput", input, project);
                tabs.SelectedTab = phase;
                Call(signal, "SelectPhase", 0);
                await Task.Delay(160);
                require(workspace.Size == size, $"비보호·PHF 캡처 {size.Width}×{size.Height}");
                Capture(workspace.Bounds, Path.Combine(gallery, "01-permissive-before.png"));
                var left = Tile("NB 좌회전");
                for (Control? parent = left.Parent; parent != null; parent = parent.Parent)
                    if (parent is ScrollableControl { AutoScroll: true } scroll) scroll.ScrollControlIntoView(left);
                workspace.Activate();
                await Task.Delay(100);
                // The movement matrix is below the timing cards. Native ScrollControlIntoView
                // can reset to the focused timing card when the window activates.
                left.Focus();
                phase.AutoScrollPosition = new Point(0, phase.VerticalScroll.Maximum);
                await Task.Delay(80);
                Point VisibleCenter()
                {
                    var tile = Tile("NB 좌회전");
                    var area = Screen.FromControl(tile).WorkingArea;
                    var chain = new List<string>();
                    for (Control? parent = tile; parent != null; parent = parent.Parent)
                    {
                        var bounds = parent.RectangleToScreen(parent.ClientRectangle);
                        chain.Add($"{parent.GetType().Name} {bounds.Top}..{bounds.Bottom}");
                        area.Intersect(bounds);
                    }
                    if (area.Width < 2 || area.Height < 2)
                        throw new InvalidOperationException($"NB 좌회전 화면 밖 · {string.Join(" / ", chain)} · {phase.AutoScrollPosition} {phase.DisplayRectangle}");
                    return new Point(area.Left + area.Width / 2, area.Top + area.Height / 2);
                }
                Cursor.Position = VisibleCenter();
                await Task.Delay(80);
                Cursor.Position = VisibleCenter();
                var clicked = false;
                Tile("NB 좌회전").Click += (_, _) => clicked = true;
                MouseButton(0x0002, 0, 0, 0, UIntPtr.Zero);
                MouseButton(0x0004, 0, 0, 0, UIntPtr.Zero);
                await Task.Delay(150);
                for (var tick = 0; tick < 20 && !clicked; tick++) await Task.Delay(25);
                require(clicked, $"NB 좌회전 실제 클릭 전달 · {Cursor.Position}");
                var stopped = Read();
                require(stopped.Stages[0].For(nb) == SignalTurn.None && stopped.Stages[0].For(SignalDirection.Southbound) == pair,
                    "좌회전 클릭 · 같은 접근로의 좌·직만 함께 정지");
                try
                {
                    SignalAnalysis.Calculate(stopped);
                    require(false, "엇갈린 대향 녹색 분석 차단");
                }
                catch (InvalidDataException ex) { require(ex.Message.Contains("1현시"), "엇갈린 대향 녹색은 분석할 때 1현시 안내"); }
                var hint = DesktopTheme.Descendants(phase).OfType<Label>().Single(label => label.Visible &&
                    label.Text == "비보호 좌회전은 직진과 함께 켜고 꺼집니다");
                var unlink = Button(phase, "비보호 해제");
                require(workspace.Bounds.Contains(hint.RectangleToScreen(hint.ClientRectangle)) &&
                    workspace.Bounds.Contains(unlink.RectangleToScreen(unlink.ClientRectangle)),
                    "비보호 안내와 해제 버튼이 창 안에 표시");
                Cursor.Position = workspace.PointToScreen(new Point(12, 12));
                Capture(workspace.Bounds, Path.Combine(gallery, "02-permissive-pair-off.png"));

                await Press(Tile("NB 직진"), " ");
                require(Read().Stages[0].For(nb) == pair, "직진 Space · 좌·직 함께 허용");
                await Press(Tile("NB 좌회전"), "{ENTER}");
                require(Read().Stages[0].For(nb) == SignalTurn.None, "좌회전 Enter · 좌·직 함께 정지");
                await Press(Tile("NB 직진"), "{ENTER}");
                await Press(Button(phase, "비보호 해제"), " ");
                await Press(Tile("NB 좌회전"), " ");
                var independent = Read();
                require(independent.Stages[0].For(nb) == SignalTurn.Through &&
                    !independent.Approaches.Single(a => a.Direction == nb).PermissiveLeft,
                    "비보호 해제 후 좌회전만 정지");
                require((bool)Call(signal, "Save", false)!, "현시 변경 저장");
                signal.Open(project);
                await Task.Delay(120);
                var reopened = Read();
                require(reopened.Stages[0].For(nb) == SignalTurn.Through &&
                    !reopened.Approaches.Single(a => a.Direction == nb).PermissiveLeft &&
                    reopened.Approaches.Where(a => a.Direction != nb).All(a => a.PermissiveLeft),
                    "현시와 접근로별 비보호 상태 재열기");

                tabs.SelectedTab = traffic;
                await Task.Delay(150);
                var bulk = BulkField();
                require(bulk.Text == "0.87", "모든 접근로의 공통 PHF 표시");
                Capture(workspace.Bounds, Path.Combine(gallery, "03-phf-before.png"));
                bulk.Text = "0.91";
                await Press(bulk, "{ENTER}");
                require(Read().Approaches.All(a => a.Phf == .91), "Enter로 모든 접근로 PHF 적용");
                Capture(workspace.Bounds, Path.Combine(gallery, "04-phf-applied.png"));
                await Press(Button(traffic, "일괄 적용 취소"), " ");
                require(Read().Approaches.All(a => a.Phf == .87), "Space로 PHF 일괄 적용 한 번에 취소");

                var individual = DesktopTheme.Descendants(traffic).OfType<ReferenceField>()
                    .Single(field => field.Visible && field.FullLabel == "첨두시간계수 (PHF)").EditorControl;
                individual.Text = "0.93";
                require(bulk.Text.Length == 0 && bulk.PlaceholderText == "접근로별" &&
                    Read().Approaches.Count(a => a.Phf == .93) == 1, "접근로별 값과 혼합 표시");
                bulk.Text = "0.92";
                await Press(bulk, "{ENTER}");
                require((bool)Call(signal, "Save", false)!, "PHF 일괄 적용 저장");
                signal.Open(project);
                await Task.Delay(120);
                require(Read().Approaches.All(a => a.Phf == .92), "PHF 접근로별 값 재열기");
            }
            foreach (var legs in new[] { 5, 6 })
            {
                var topology = SignalFiveLegGeometry.NewSingleApproachPlan(legs);
                Call(signal, "LoadInput", topology, null);
                tabs.SelectedTab = traffic;
                await Task.Delay(150);
                var bulk = BulkField();
                bulk.Text = "0.89";
                await Press(bulk, "{ENTER}");
                require(Read().Approaches.All(a => a.Phf == .89), $"{legs}지 PHF 모든 진입 접근로 적용");
                await Press(Button(traffic, "일괄 적용 취소"), " ");
                require(Read().Approaches.Zip(topology.Approaches).All(pair => pair.First.Phf == pair.Second.Phf),
                    $"{legs}지 PHF 일괄 적용 취소");
            }
        }
        finally
        {
            workspace.Bounds = originalBounds;
            scratch.Delete(recursive: true);
        }

        Control Tile(string name) => DesktopTheme.Descendants(phase).Single(control =>
            control.Visible && control.AccessibleName == name);
        static Button Button(Control host, string name) => DesktopTheme.Descendants(host).OfType<Button>()
            .Single(button => button.Visible && button.Text == name);
        TextBox BulkField() => DesktopTheme.Descendants(traffic).OfType<TextBox>()
            .Single(box => box.Visible && box.AccessibleName == "PHF 일괄 적용");
        SignalInput Read() => (SignalInput)Call(signal, "ReadInput")!;
        async Task Press(Control control, string keys)
        {
            require(control.Focus(), $"키 입력 포커스 · {control.AccessibleName ?? control.Text}");
            SendKeys.SendWait(keys);
            await Task.Delay(150);
        }
    }

    private static void CheckSharedLeftRightReport(SignalInput seed, Action<bool, string> require)
    {
        const SignalDirection south = SignalDirection.Southbound;
        const SignalTurn shared = SignalTurn.Left | SignalTurn.Right;
        var input = seed with
        {
            Approaches = seed.Approaches.Select(a => a.Direction == south
                ? new SignalApproach { Direction = south, Lanes = [new(shared, Queue: 3)], Left = new(40), Right = new(75),
                    RightTiming = new(0, 0) { NoPedestrianConflict = true } }
                : new SignalApproach { Direction = a.Direction, Lanes = [new(SignalTurn.Through)], Through = new(90) }).ToArray(),
            Stages = seed.Approaches.Select(a => new SignalStage
            {
                Green = 22, Yellow = 3,
                Permissions = [new(a.Direction, a.Direction == south ? SignalTurn.Left : SignalTurn.Through)],
            }).ToArray(),
        };
        var result = SignalAnalysis.Calculate(input);
        var sheet = SignalAnalysisSheet.Build(input, result);
        var tables = sheet.Blocks.OfType<SheetTable>().ToArray();
        var markings = tables.SelectMany(table => table.Rows).Single(row => row[0].Text == "차로 / 진행방향");
        var column = Array.FindIndex(markings.ToArray(), cell => cell.Text == "1차로\n좌·우");
        require(column >= 1 && markings.All(cell => !cell.Text.Contains("좌·직·우", StringComparison.Ordinal)),
            "좌·우 합성 분석지 · 계산 내부의 직진 차로 표기를 노면표시에 쓰지 않음");
        if (column < 1) return;
        var potential = sheet.Blocks
            .SkipWhile(block => block is not SheetHeading { Text: "○ 이동류 승용차환산 잠재 용량 cpce (승용차/시)" })
            .OfType<SheetTable>().First().Rows;
        // Movement rows split the leading caption into a turn label and a movement code.
        var left = potential.Single(row => row[1].Text == "LTOG")[column + 1];
        var through = potential.Single(row => row[1].Text == "THOG")[column + 1];
        require(through.BlankInExcel && left.IsNumber && !left.BlankInExcel &&
            Convert.ToDouble(left.Value) > 0,
            "좌·우 합성 분석지 · 직진은 공란이고 녹색 좌회전 잠재 용량은 표시");
        var detailed = tables.Single(table => table.Rows.Any(row => row[0].Text == "평균대기행렬지체\ndQ")).Rows;
        var approach = Array.FindIndex(detailed[0].ToArray(), cell => cell.Text == SignalAnalysis.DirectionName(south));
        require(approach > 0, "좌·우 합성 분석지 · 접근로별 지체 표에 남향 열이 있음");
        if (approach <= 0) return;
        var directionStart = 1 + (approach - 1) * 3;
        var group = result.Approaches.Single(item => item.Direction == south).Groups.Single();
        foreach (var (label, delay) in new[] { ("평균증분지체\ndI", group.IncrementalDelay), ("평균대기행렬지체\ndQ", group.QueueDelay) })
        {
            var row = detailed.Single(item => item[0].Text == label);
            require(new[] { row[directionStart], row[directionStart + 2] }.All(cell =>
                !cell.BlankInExcel && cell.Value is double value &&
                value == Math.Round(delay, 1, MidpointRounding.AwayFromZero)),
                $"좌·우 합성 분석지 · {label.Split('\n')[1]}에 분석된 차로군 값 표시");
        }
    }

}
