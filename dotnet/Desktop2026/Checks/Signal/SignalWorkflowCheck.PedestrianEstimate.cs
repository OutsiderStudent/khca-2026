using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class SignalWorkflowCheck
{
    private static SignalInput PedestrianEstimateExample()
    {
        const SignalDirection sb = SignalDirection.Southbound, wb = SignalDirection.Westbound, eb = SignalDirection.Eastbound;
        const SignalTurn left = SignalTurn.Left, through = SignalTurn.Through, right = SignalTurn.Right;
        SignalLane[] Lanes(params SignalTurn[] turns) => turns.Select(turn => new SignalLane(turn)).ToArray();
        SignalStage Phase(double green, params SignalPermission[] permissions) =>
            new() { Green = green, Permissions = permissions };
        return new SignalInput
        {
            Name = "3지 · 직진 없는 SB 횡단보도",
            AutomaticPedestrianGreen = true,
            Stages = [Phase(57, new SignalPermission(sb, left)), Phase(65, new(eb, through), new(wb, through)),
                Phase(29, new SignalPermission(eb, left | through))],
            Approaches =
            [
                new() { Direction = sb, CrosswalkMetres = 22, CrosswalkSignalized = true, OpposingLanes = 2,
                    Lanes = Lanes(left, left, left, right), Left = new(240), Right = new(530), Drawing = new(Channelized: true) },
                new() { Direction = wb, Lanes = Lanes(through, through, through, right), Through = new(400), Right = new(120),
                    RightTiming = new(0, 0) { NoPedestrianConflict = true } },
                new() { Direction = eb, CrosswalkMetres = 25, CrosswalkSignalized = true, Lanes = Lanes(left, left, through, through), Left = new(100), Through = new(400) },
            ],
        };
    }

    private static async Task CheckPedestrianEstimate(AnalysisWindows windows, WorkspaceWindow workspace, string output, Action<bool, string> require)
    {
        const SignalDirection sb = SignalDirection.Southbound, eb = SignalDirection.Eastbound;
        var three = PedestrianEstimateExample();
        var crossing = SignalCrosswalk.EstimatedGreen(three, three.Approaches[0]);
        require(crossing == (60, 29), "3지 SB 보행녹색 60초 시작·29초 지속");
        var timed = three with
        {
            Approaches = [three.Approaches[0] with { RightTiming = new(60, 29) }, .. three.Approaches.Skip(1)],
        };
        var result = SignalAnalysis.Calculate(timed);
        var report = SignalAnalysisSheet.Build(timed, result);
        var tables = report.Blocks.OfType<SheetTable>().ToArray();
        var leftRows = tables.SelectMany(table => table.Placed.GroupBy(cell => cell.Row)
            .Where(row => row.Any(cell => cell.Column == 1 && cell.Cell.Text == "LTOG"))).ToArray();
        var completeRows = leftRows.Count(row => new[] { 2, 3, 10, 11, 12 }
            .All(column => row.Any(cell => cell.Column == column && cell.Cell.IsNumber)));
        require(completeRows >= 6, "2·3차로 보호 좌회전 분석지 · 교통량·포화교통류율·잠재용량·용량·포화도·균일지체");
        var channelization = tables.SelectMany(table => table.Placed.GroupBy(cell => cell.Row))
            .Single(row => row.Any(cell => cell.Cell.Text == "도류화시설"));
        require(channelization.First(cell => cell.Column == 10).Cell.Text == "없음", "도면 전용 도류화는 분석지에서 없음");
        var folder = Subfolder(output, "pedestrian-estimate");
        File.WriteAllLines(Path.Combine(folder, "protected-left-cells.csv"),
            new[] { "section,row,column,value" }.Concat(tables.SelectMany((table, index) => table.Placed
                .Where(cell => cell.Cell.IsNumber && table.Placed.Any(code => code.Row == cell.Row &&
                    code.Column == 1 && code.Cell.Text == "LTOG"))
                .Select(cell => FormattableString.Invariant($"{index},{cell.Row},{cell.Column},{cell.Cell.Value}")))));
        AnalysisSheetExport.Write(report, Path.Combine(folder, "synthetic-160.xlsx"));
        SignalFiles.WriteOfficial(Path.Combine(folder, "synthetic-160.khcs"), timed);
        var exported = SignalFiles.Read(Path.Combine(folder, "synthetic-160.khcs")).Approaches.Single(a => a.Direction == sb);
        require(exported.RightTiming is { PedestrianGreenStart: 60, PedestrianGreenDuration: 29 } &&
            exported.RightTiming.Geometry is null && exported.Drawing?.Channelized != true,
            "합성 3지 KHCS 교환 · 보행시간 60·29와 도면 전용 도류화 미포함");

        var excel = Subfolder(output, "excel-sheet");
        var stem = timed.Approaches[0];
        var queued = timed with
        {
            Approaches = [stem with
            {
                Lanes = stem.Lanes.Select((lane, index) => lane with
                    { Queue = index < 3 ? 6 + index * 3 : 0 }).ToArray(),
            }, .. timed.Approaches.Skip(1)],
        };
        var workbook = Path.Combine(excel, "synthetic-signal-160.xlsx");
        var queuedSheet = SignalAnalysisSheet.Build(queued, SignalAnalysis.Calculate(queued));
        AnalysisSheetExport.Write(queuedSheet, workbook);
        AnalysisSheetExport.Write(queuedSheet, Path.ChangeExtension(workbook, ".pdf"));
        using (var package = System.IO.Compression.ZipFile.OpenRead(workbook))
        using (var worksheet = package.GetEntry("xl/worksheets/sheet1.xml")!.Open())
        {
            var xml = System.Xml.Linq.XDocument.Load(worksheet);
            var ns = xml.Root!.Name.Namespace;
            var text = xml.Descendants(ns + "t").Select(cell => cell.Value).ToArray();
            int blankStatuses = text.Count(value => value is "해당 없음" or "미산정" or "미입력" ||
                value.StartsWith("해당 없음:", StringComparison.Ordinal));
            var cells = xml.Descendants(ns + "c").ToDictionary(cell => (string)cell.Attribute("r")!);
            var zeroCells = cells.Where(pair => (string?)pair.Value.Element(ns + "v") == "0").Select(pair => pair.Key).ToArray();
            string[] expectedBlankZero = [
                "D14", "E14", "I14", "B15", "C15", "D15", "E15", "F15", "G15", "H15", "I15", "J15",
                "D17", "E17", "I17", "B18", "C18", "D18", "E18", "F18", "G18", "H18", "I18", "J18",
                "B19", "C19", "D19", "E19", "F19", "G19", "H19", "I19", "J19", "D21", "E21", "I21",
                "G66", "L67", "B68", "I180", "M180",
                "B181", "D181", "F181", "I181", "M181", "B182", "D182", "F182", "I182", "M182",
                "B188", "C188", "D188", "E188", "F188", "G188", "H188", "I188", "J188",
                "D194", "E194", "I194", "G197", "J197", "B198", "C198", "F198", "G198", "J198",
            ];
            string[] expectedNumericZero = ["E48", "F48", "C79", "G79", "K79", "J103", "J112", "J121"];
            require(zeroCells.ToHashSet().SetEquals(expectedNumericZero) &&
                expectedBlankZero.All(address => cells.TryGetValue(address, out var cell) && !cell.HasElements),
                "합성 3지 Excel · 초기대기 및 대기행렬지체 0은 빈칸, 접근경사와 유효신호 등 실제 0은 숫자로 보존");
            File.WriteAllLines(Path.Combine(excel, "zero-cells.csv"),
                new[] { "cell,previous_value,expected,actual" }
                    .Concat(expectedBlankZero.Select(address => $"{address},0,blank,blank"))
                    .Concat(zeroCells.Select(address => $"{address},0,0,0")));
            var zeroes = zeroCells.Length;
            var queueRow = xml.Descendants(ns + "row").Single(row =>
                row.Descendants(ns + "t").Any(cell => cell.Value == "초기대기행렬"));
            var queues = queueRow.Descendants(ns + "v").Select(cell => cell.Value).ToArray();
            var merged = xml.Descendants(ns + "mergeCell").Count();
            var size = (string?)xml.Descendants(ns + "dimension").Single().Attribute("ref");
            require(blankStatuses == 0 && zeroes > 0 && queues.Contains("9") && !queues.Contains("27") && merged > 100,
                "3지 Excel · 미산정 빈칸, 실제 0 보존, SB 보호 좌회전 초기대기 합 27대 → 차로당 9대");
            File.WriteAllLines(Path.Combine(excel, "comparison.csv"),
                ["source,dimension,merged_ranges,unavailable_text,numeric_zero_cells,sb_initial_queue_per_lane",
                    $"KHCA,{size},{merged},{blankStatuses},{zeroes},9",
                    "KHCS 사용자 전달 구조,A1:P205,198,미실행,미실행,미실행"]);
        }

        var four = SignalExamples.FourLegBlank();
        four = four with
        {
            Name = "4지 · 횡단보도 없는 적색 우회전",
            Approaches = four.Approaches.Select(a => a with
            {
                Through = new(180), Right = new(70), RightTiming = null, CrosswalkMetres = 0, CrosswalkSignalized = null,
            }).ToArray(),
        };
        var six = SignalFiveLegGeometry.NewSingleApproachPlan(6);
        six = six with
        {
            Name = "6지 · 횡단보도 없는 적색 우회전",
            Approaches = six.Approaches.Select(a => a with { Left = new(30), Through = new(160), Right = new(70),
                RightTiming = null }).ToArray(),
        };
        require(SignalAnalysis.Calculate(four).Delay.HasValue && SignalAnalysis.Calculate(six).Delay.HasValue,
            "4·6지 횡단보도 없는 적색 우회전 분석");
        windows.ShowSignal();
        var signal = (SignalWindow)workspace.ActiveAnalysis!;
        foreach (var (input, name) in new[] { (three, "01-three-leg"), (four, "02-four-no-crosswalk"), (six, "03-six-no-crosswalk") })
        {
            Call(signal, "LoadInput", input, null);
            Field<TabControl>(signal, "tabs").SelectedTab = Field<TabPage>(signal, "phasePage");
            await Task.Delay(250);
            var opened = (SignalInput)Call(signal, "ReadInput")!;
            if (input == three)
                require(opened.AutomaticPedestrianGreen &&
                    opened.Approaches.Single(a => a.Direction == sb).RightTiming is
                        { PedestrianGreenStart: 60, PedestrianGreenDuration: 29 },
                    "3지 현시 탭에서 SB 보행녹색 자동 추정 입력 동기화");
            else
                require(DesktopTheme.Descendants(signal).Any(control => control.Visible &&
                    control.AccessibleDescription?.Contains("보행 차단 없이 적색 우회전", StringComparison.Ordinal) == true),
                    $"{opened.Approaches.Count}지 신호 운영에서 횡단보도 없는 경우 적용 모드 표시");
            Capture(workspace.Bounds, Path.Combine(folder, name + ".png"));
        }
        var autoFolder = Subfolder(output, "auto-pedestrian");
        Call(signal, "LoadInput", three, null);
        var autoTabs = Field<TabControl>(signal, "tabs");
        autoTabs.SelectedTab = Field<TabPage>(signal, "phasePage");
        var cards = Field<PhaseCardStrip>(signal, "phaseCards");
        var autoRows = Field<DataGridView>(signal, "rightTraffic").Rows;
        await Task.Delay(250);
        var autoInput = (SignalInput)Call(signal, "ReadInput")!;
        require(autoInput.AutomaticPedestrianGreen && autoInput.Stages.All(stage => stage.PedestrianCrossings is null or { Count: 0 }) &&
            Call(signal, "CurrentCrosswalkTiming", autoRows[(int)sb]) is SignalCrosswalkTiming(60, 29) &&
            Call(signal, "CurrentCrosswalkTiming", autoRows[(int)eb]) is SignalCrosswalkTiming(0, 32),
            "현시 지정 없이 160초 3지 · 자동 SB 60·29 / EB 0·32");
        var buttons = DesktopTheme.Descendants(cards).OfType<Button>().Select(button => button.AccessibleName ?? "").ToArray();
        require(buttons.Any(name => name.StartsWith("SB ", StringComparison.Ordinal) && name.Contains("60초에 시작, 29초 지속")) &&
            buttons.Any(name => name.StartsWith("EB ", StringComparison.Ordinal) && name.Contains("0초에 시작, 32초 지속")) &&
            Call(signal, "IsPedestrianGreen", sb, false, 1, Call(signal, "PhaseWindows", false)) is true &&
            Call(signal, "IsPedestrianGreen", eb, false, 0, Call(signal, "PhaseWindows", false)) is true, "2현시 SB 및 1현시 EB 보행 유도선과 자동 추정 표기");
        Capture(workspace.Bounds, Path.Combine(autoFolder, "01-phase-cards.png"));
        autoTabs.SelectedTab = Field<TabPage>(signal, "trafficPage");
        Call(signal, "SelectTrafficDirection", sb);
        await Task.Delay(200);
        require(autoInput.Approaches.Single(a => a.Direction == sb).RightTiming is { PedestrianGreenStart: 60, PedestrianGreenDuration: 29 },
            "현시 카드 SB 보행녹색 입력 60·29");
        Capture(workspace.Bounds, Path.Combine(autoFolder, "02-sb-traffic.png"));
        require(Call(signal, "TryRun") is true, "자동 추정 입력으로 분석 완료");
        await Task.Delay(200);
        require(autoTabs.SelectedTab == Field<TabPage>(signal, "resultPage") && SignalAnalysis.Calculate(autoInput).Delay is double,
            "자동 추정 3지 분석 실행");
        Capture(workspace.Bounds, Path.Combine(autoFolder, "03-analysis-result.png"));

        var assigned = three with
        {
            Name = "합성 3지 · 현시 지정 최소 보행시간",
            Approaches = three.Approaches.Select(a => a.Direction == eb
                ? a with { CrosswalkMetres = 25, CrosswalkSignalized = true } : a).ToArray(),
            Stages = [three.Stages[0] with { PedestrianCrossings = [eb] },
                three.Stages[1] with { PedestrianCrossings = [sb] }, three.Stages[2]],
        };
        Call(signal, "LoadInput", assigned, null);
        var signalTabs = Field<TabControl>(signal, "tabs");
        signalTabs.SelectedTab = Field<TabPage>(signal, "phasePage");
        var rightRows = Field<DataGridView>(signal, "rightTraffic").Rows;
        await Task.Delay(250);
        require(Call(signal, "CurrentCrosswalkTiming", rightRows[(int)sb]) is SignalCrosswalkTiming(60, 29) &&
            Call(signal, "CurrentCrosswalkTiming", rightRows[(int)eb]) is SignalCrosswalkTiming(0, 32),
            "현시 지정 최소 보행시간 UI와 분석 입력 · SB 60·29, EB 0·32");
        Capture(workspace.Bounds, Path.Combine(folder, "04-assigned-minimum.png"));
        Call(signal, "LoadInput", assigned with
        {
            Approaches = [assigned.Approaches[0] with { CrosswalkMetres = 0 }, .. assigned.Approaches.Skip(1)],
        }, null);
        signalTabs.SelectedTab = Field<TabPage>(signal, "phasePage");
        await Task.Delay(250);
        require(Call(signal, "CurrentCrosswalkTiming", rightRows[(int)sb]) is SignalCrosswalkTiming(60, 65),
            "길이 미입력 현시 지정 UI · SB 녹색 전체 65초");
        Capture(workspace.Bounds, Path.Combine(folder, "05-assigned-full-green.png"));
    }
}
