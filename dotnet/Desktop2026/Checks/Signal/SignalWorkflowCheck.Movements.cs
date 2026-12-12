using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class SignalWorkflowCheck
{
    private static async Task CheckMissingMovements(AnalysisWindows windows, WorkspaceWindow workspace, string output,
        Action<bool, string> check)
    {
        var evidence = Subfolder(output, "blocked-movements");
        var csv = new List<string> { "tool,legs,missing_or_closed,origin,movement,blocked" };
        var table = new[]
        {
            (SignalDirection.Southbound, new[] { (SignalDirection.Northbound, 2), (SignalDirection.Eastbound, 1), (SignalDirection.Westbound, 3) }),
            (SignalDirection.Westbound, new[] { (SignalDirection.Eastbound, 2), (SignalDirection.Southbound, 1), (SignalDirection.Northbound, 3) }),
            (SignalDirection.Northbound, new[] { (SignalDirection.Southbound, 2), (SignalDirection.Westbound, 1), (SignalDirection.Eastbound, 3) }),
            (SignalDirection.Eastbound, new[] { (SignalDirection.Westbound, 2), (SignalDirection.Northbound, 1), (SignalDirection.Southbound, 3) }),
        };
        var template = SignalExamples.FourLegBlank();
        SignalInput Without(SignalDirection missing) => template with
        {
            Approaches = template.Approaches.Where(approach => approach.Direction != missing).ToArray(),
            Stages = template.Stages.Where(stage => stage.For(missing) == SignalTurn.None).ToArray(),
        };
        windows.ShowSignal();
        var signal = (SignalWindow)workspace.ActiveAnalysis!;
        var tabs = Field<TabControl>(signal, "tabs");
        var trafficPage = Field<TabPage>(signal, "trafficPage");
        var grid = Field<TrafficVolumeGrid>(signal, "volumeMatrix");
        var showDirection = typeof(SignalWindow).GetMethod("SelectTrafficDirection", Private)!;
        Field<SplitContainer>(workspace, "layout").SplitterDistance = DesktopTheme.NavigationWidth;
        Call(workspace, "UpdateSidebar");

        foreach (var (missing, movements) in table)
        {
            Call(signal, "LoadInput", Without(missing), null);
            tabs.SelectedTab = trafficPage;
            foreach (var (origin, expected) in movements)
            {
                showDirection.Invoke(signal, [origin]);
                await Task.Yield();
                foreach (var column in grid.Columns.Cast<DataGridViewColumn>().Where(column => column.Visible))
                {
                    var movement = column.Index;
                    var blocked = Enumerable.Range(0, 3).All(row => grid[movement, row].ReadOnly && Equals(grid[movement, row].Value, "—"));
                    csv.Add($"signal,3,{SignalDrawingMap.DirectionLabel(missing)},{SignalDrawingMap.DirectionLabel(origin)},{movement},{blocked}");
                    check(blocked == (movement == expected), $"3지 {missing} 없음 · {origin} 이동 {movement} · 차종 3종");
                }
            }
        }
        Call(signal, "LoadInput", Without(SignalDirection.Northbound), null);
        tabs.SelectedTab = trafficPage;
        showDirection.Invoke(signal, [SignalDirection.Eastbound]);
        grid.Focus();
        grid.CurrentCell = grid[2, 0];
        Call(grid, "ProcessDataGridViewKey", new KeyEventArgs(Keys.Tab));
        check(grid.CurrentCell?.RowIndex == 1 && grid.CurrentCell.ColumnIndex == 1,
            "없는 EB 우회전 칸과 숨겨진 유턴 열을 건너뛰고 다음 행 좌회전으로 이동");
        grid.CurrentCell = grid[3, 0];
        Clipboard.SetText("29");
        Call(grid, "ProcessDataGridViewKey", new KeyEventArgs(Keys.Control | Keys.V));
        _ = SendCharacter(grid.Handle, 0x0102, new IntPtr('9'), new IntPtr(1));
        check(!grid.BeginEdit(false) && Equals(grid[3, 0].Value, "—") && !grid.ShowCellToolTips &&
            grid.Columns[3].HeaderCell.ToolTipText.Contains("남측 갈래", StringComparison.Ordinal), "없는 이동류 키보드·붙여넣기 차단과 열 설명");
        grid.ResetBlockedSelection();
        await Task.Delay(200);
        Capture(workspace.Bounds, Path.Combine(evidence, "01-three-leg-eastbound.png"));

        var withDemand = template with
        {
            Name = "접근로 삭제 합성",
            Approaches = template.Approaches.Select(approach => approach.Direction switch
            {
                SignalDirection.Eastbound => approach with { Right = new(50, 5, 3) },
                SignalDirection.Westbound => approach with { Left = new(120, 3) },
                _ => approach,
            }).ToArray(),
        };
        Call(signal, "LoadInput", withDemand, null);
        tabs.SelectedTab = trafficPage;
        showDirection.Invoke(signal, [SignalDirection.Eastbound]);
        var before = AppMessage.Automatic;
        string? question = null;
        AppMessage.Automatic = (text, _) => { question = text; return DialogResult.Cancel; };
        Call(signal, "RemoveApproach", SignalDirection.Northbound);
        check(question?.Contains("EB 우회전 58대/시", StringComparison.Ordinal) == true &&
            question.Contains("WB 좌회전 123대/시", StringComparison.Ordinal) &&
            ((SignalInput)Call(signal, "ReadInput")!).Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound).Right.Total == 58,
            "4→3지 삭제 확인 목록과 취소 시 58대/시 유지");
        AppMessage.Automatic = null;
        using (var timer = new System.Windows.Forms.Timer { Interval = 120 })
        {
            timer.Tick += (_, _) =>
            {
                if (Form.ActiveForm is not AppMessage.MessageDialog dialog) return;
                timer.Stop();
                Capture(workspace.Bounds, Path.Combine(evidence, "02-confirm-delete.png"), dialog);
                ((Button)dialog.AcceptButton!).PerformClick();
            };
            try { timer.Start(); Call(signal, "RemoveApproach", SignalDirection.Northbound); }
            finally { AppMessage.Automatic = before; }
        }
        var deleted = (SignalInput)Call(signal, "ReadInput")!;
        check(deleted.Approaches.Count == 3 &&
            deleted.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound).Right.IsEmpty() &&
            deleted.Approaches.Single(approach => approach.Direction == SignalDirection.Westbound).Left.IsEmpty(),
            "삭제 확인 후 진출 갈래가 사라진 두 교통량만 0");
        Field<ComboBox>(signal, "addDirection").SelectedIndex = (int)SignalDirection.Northbound;
        Call(signal, "AddLane");
        showDirection.Invoke(signal, [SignalDirection.Eastbound]);
        check(!grid[3, 0].ReadOnly && Equals(grid[3, 0].Value, "0"), "NB 복원 즉시 EB 우회전 입력 가능");

        var old = Without(SignalDirection.Northbound) with
        {
            Name = "없는 이동류 합성",
            Approaches = withDemand.Approaches.Where(approach => approach.Direction != SignalDirection.Northbound).ToArray(),
        };
        var project = Path.Combine(output, "synthetic-no-exit-north.khca26");
        SignalFiles.Write(project, old);
        string? notice = null;
        AppMessage.Automatic = (text, buttons) =>
        {
            if (buttons == MessageBoxButtons.YesNoCancel) return DialogResult.No;
            notice = text;
            return DialogResult.OK;
        };
        signal.Open(project);
        tabs.SelectedTab = trafficPage;
        showDirection.Invoke(signal, [SignalDirection.Eastbound]);
        check(notice?.Contains("갈래가 없는 이동류에 교통량이 있습니다.", StringComparison.Ordinal) == true &&
            Equals(grid[3, 0].Value, "50") && grid[3, 0].ErrorText.Length > 0 && Call(signal, "TryRun") is false,
            "기존 파일 열기 값 유지, 입력 오류 표시, 동일 목록으로 분석 중단");
        AppMessage.Automatic = null;
        using (var timer = new System.Windows.Forms.Timer { Interval = 120 })
        {
            timer.Tick += (_, _) =>
            {
                if (Form.ActiveForm is not AppMessage.MessageDialog dialog) return;
                timer.Stop();
                Capture(workspace.Bounds, Path.Combine(evidence, "03-file-open-error.png"), dialog);
                ((Button)dialog.AcceptButton!).PerformClick();
            };
            try { timer.Start(); signal.Open(project); }
            finally { AppMessage.Automatic = before; }
        }
        tabs.SelectedTab = trafficPage;
        showDirection.Invoke(signal, [SignalDirection.Eastbound]);
        for (var row = 0; row < 3; row++) Correct(3, row);
        showDirection.Invoke(signal, [SignalDirection.Westbound]);
        Correct(1, 0);
        Correct(1, 2);
        var remaining = (string?)Call(signal, "MissingVolumeMessage");
        var original = SignalFiles.Read(project).Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound).Right.Total;
        check(remaining is null && original == 58,
            $"직접 0으로 고치면 오류 해제. 원본 파일 {original:0.##}대/시 · 남은 오류 {remaining ?? "없음"}");

        showDirection.Invoke(signal, [SignalDirection.Eastbound]);
        grid[1, 0].Value = "29";
        workspace.Width = 1144;
        var target = grid.GetCellDisplayRectangle(1, 0, cutOverflow: false);
        Cursor.Position = grid.PointToScreen(new Point(target.Left + target.Width / 2, target.Top + target.Height / 2));
        await Task.Delay(850);
        Capture(workspace.Bounds, Path.Combine(evidence, "04-1144-traffic-cell-hover.png"));
        workspace.Width = 1280;

        foreach (var count in new[] { 5, 6 })
        {
            var draft = SignalFiveLegGeometry.NewSingleApproachPlan(count);
            var geometry = draft.FiveLegGeometry!;
            var exit = geometry.Legs[0];
            var changed = geometry with { Legs = geometry.Legs.Select(leg => leg == exit ? leg with { HasExit = false } : leg).ToArray() };
            Call(signal, "LoadInput", draft with { FiveLegGeometry = changed }, null);
            tabs.SelectedTab = trafficPage;
            var selectors = Field<TabControl>(signal, "fiveTrafficTabs");
            var matrix = Field<TrafficVolumeGrid>(signal, "fiveVolumeMatrix");
            string[] kinds = ["L", "T", "R", "TL", "TR"];
            var hasBlocked = false;
            foreach (TabPage page in selectors.TabPages.Cast<TabPage>().Where(page => page.Tag is int))
            {
                selectors.SelectedTab = page;
                var approach = (int)page.Tag!;
                var available = changed.GuideDestinations(approach, 1).Select(movement => movement.Kind).ToHashSet();
                foreach (var (kind, column) in kinds.Select((kind, index) => (kind, index)))
                {
                    var blocked = matrix[column, 0].ReadOnly;
                    hasBlocked |= blocked && column < 3;
                    csv.Add($"signal,{count},{exit.Id},{approach},{kind},{blocked}");
                    check(blocked == !available.Contains(kind), $"{count}지 접근로 {approach} {kind} 진출만 차단");
                }
            }
            check(hasBlocked, $"{count}지 진출로를 닫으면 본선 이동 한 개 이상 차단");
        }

        var unsignalizedInput = UnsignalizedInput.Empty() with { Missing = Approach.South };
        var file = Path.Combine(output, "existing-unsignalized-three.khca26");
        UnsignalizedFiles.Write(file, unsignalizedInput);
        windows.ShowUnsignalized(file);
        var unsignalized = (UnsignalizedWindow)workspace.ActiveAnalysis!;
        var unSignalSelect = Field<TabControl>(unsignalized, "approachTabs");
        unSignalSelect.SelectedTab = unSignalSelect.TabPages.Cast<TabPage>().Single(page => Equals(page.Tag, Approach.West));
        var unSignalGrid = Field<DataGridView>(unsignalized, "approachVolumes");
        var expectedRight = UnsignalizedInput.Exit(Approach.West, Turn.Right) == Approach.South;
        check(expectedRight && unSignalGrid[2, 0].ReadOnly && unSignalGrid[2, 1].ReadOnly, "기존 비신호 3지 우회전 입력 차단 유지");

        windows.ShowRoundabout();
        var roundabout = workspace.ActiveAnalysis!;
        Call(roundabout, "RemoveApproach", 3);
        var roundTraffic = Field<DataGridView>(roundabout, "traffic");
        check(roundTraffic.Columns.Cast<DataGridViewColumn>().Select(column => ((int, bool))column.Tag!)
            .Where(key => !key.Item2).Select(key => key.Item1).SequenceEqual([0, 1, 2]), "회전교차로 기존 3개 진출로 행렬 확인");
        File.WriteAllLines(Path.Combine(evidence, "movement-availability.csv"), csv);

        void Correct(int movement, int vehicle)
        {
            grid.CurrentCell = grid[movement, vehicle];
            check(grid.BeginEdit(true) && grid.EditingControl is TextBox,
                $"오류 칸 {movement}/{vehicle}의 기존 값 0 수정 가능");
            ((TextBox)grid.EditingControl!).Text = "0";
            check(grid.EndEdit(), $"오류 칸 {movement}/{vehicle} 0 입력 적용");
        }
    }
}
