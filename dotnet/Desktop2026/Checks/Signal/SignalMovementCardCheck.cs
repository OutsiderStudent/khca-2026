namespace Khcm.Desktop;

internal static class SignalMovementCardCheck
{
    internal static int Run(string output, string fixtures, bool captureOnly)
    {
        Directory.CreateDirectory(output);
        using var log = new StreamWriter(Path.Combine(output, "log.txt")) { AutoFlush = true };
        using var windows = new AnalysisWindows();
        windows.Start(null);
        var workspace = (WorkspaceWindow)windows.MainForm!;
        var exitCode = 1;
        workspace.BeginInvoke((Action)RunChecks);
        Application.Run(windows);
        return exitCode;

        async void RunChecks()
        {
            try
            {
                workspace.WindowState = FormWindowState.Normal;
                workspace.Location = Screen.FromControl(workspace).WorkingArea.Location;
                workspace.Size = new Size(1280, 800);
                await Task.Delay(150);
                foreach (var (legs, fixture) in new[]
                {
                    (4, "Cardinal/four-separate.khcs"),
                    (3, "Cardinal/three-separate.khcs"),
                    (5, "FiveLeg/five-ordinary-od.khcs"),
                    (6, "FiveLeg/six.khcs"),
                })
                {
                    windows.ShowSignal(Path.Combine(fixtures, fixture));
                    var document = (SignalWindow)workspace.ActiveAnalysis!;
                    var tabs = DesktopTheme.Descendants(document).OfType<TabControl>().First(tab =>
                        tab.TabPages.Cast<TabPage>().Any(page => page.Text == "현시 시간·이동"));
                    tabs.SelectedTab = tabs.TabPages.Cast<TabPage>().Single(page => page.Text == "현시 시간·이동");
                    var page = tabs.SelectedTab!;
                    foreach (var size in new[] { new Size(1024, 720), new Size(1280, 800) })
                    {
                        workspace.Size = size;
                        await Task.Delay(150);
                        if (document.Parent is { } host) document.Bounds = host.ClientRectangle;
                        document.PerformLayout();
                        tabs.Focus();
                        foreach (var scroller in DesktopTheme.Descendants(page).OfType<ScrollableControl>().Where(view => view.AutoScroll))
                            scroller.AutoScrollPosition = Point.Empty;
                        await Task.Delay(100);
                        Photo($"{legs}-leg-phase-cards-{size.Width}x{size.Height}", size);
                        var card = DesktopTheme.Descendants(page).OfType<RoundedGroupBox>().FirstOrDefault(box =>
                            box.Visible && (box.AccessibleName == "이동 설정" || box.Text == "선택 현시 이동류"));
                        var matrix = DesktopTheme.Descendants(card ?? (Control)page).OfType<TableLayoutPanel>()
                            .Single(table => table.Visible && (table.AccessibleName == "진입 → 진출 이동 허용" ||
                                table.ColumnCount == legs + 1 && table.RowCount == legs + 1));
                        var target = (Control?)card ?? matrix.Parent!;
                        // Move focus off the phase time editors before scrolling; their focus restoration
                        // can otherwise scroll the active card back into view in a short window.
                        tabs.Focus();
                        await Task.Delay(120);
                        var scrollers = new List<ScrollableControl>();
                        for (var ancestor = target.Parent; ancestor is not null; ancestor = ancestor.Parent)
                            if (ancestor is ScrollableControl { AutoScroll: true } view) scrollers.Add(view);
                        foreach (var view in scrollers)
                        {
                            var top = view.PointToClient(target.PointToScreen(Point.Empty)).Y;
                            var requested = Math.Max(0, top - view.AutoScrollPosition.Y - 3);
                            if (legs == 6) requested += 8;
                            view.AutoScrollPosition = new Point(-view.AutoScrollPosition.X, requested);
                            log.WriteLine($"프레임 · {legs}지 {size.Width}px · {view.GetType().Name} " +
                                $"높이 {view.ClientSize.Height}/{view.DisplayRectangle.Height} · 이동 {requested}/{-view.AutoScrollPosition.Y}");
                        }
                        await Task.Delay(100);
                        Photo($"{legs}-leg-{size.Width}x{size.Height}", size);
                        if (!captureOnly) VerifyCard(card!, matrix, legs, Require);
                        log.WriteLine($"{legs}지 {size.Width}×{size.Height} 통과");
                    }
                }
                exitCode = 0;
            }
            catch (Exception error) { log.WriteLine(error); }
            finally { windows.ExitThread(); }
        }

        void Require(bool ok, string test)
        {
            if (!ok) throw new InvalidOperationException(test);
            log.WriteLine("통과 · " + test);
        }

        void Photo(string name, Size size)
        {
            var bounds = workspace.Bounds;
            Require(workspace.Size == size && workspace.DeviceDpi == 96 &&
                Screen.FromControl(workspace).Bounds.Contains(bounds), "Windows 크기·배율과 실제 작업 창 위치");
            ScreenCaptureGuard.RequireNoUnexpectedDialog(bounds);
            using var bitmap = new Bitmap(bounds.Width, bounds.Height);
            using (var graphics = Graphics.FromImage(bitmap))
                graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
            bitmap.Save(Path.Combine(output, name + ".png"));
            log.WriteLine($"저장 · {name}");
        }
    }

    private static void VerifyCard(RoundedGroupBox card, TableLayoutPanel matrix, int legs, Action<bool, string> require)
    {
        var children = DesktopTheme.Descendants(card).ToArray();
        var text = children.OfType<Label>().Single(label => label.Text == "이동 칸을 선택하세요.");
        var legend = children.OfType<FlowLayoutPanel>().Single(panel => panel.AccessibleName == "이동 설정 범례");
        var bounds = card.RectangleToScreen(card.DisplayRectangle);
        require(bounds.Contains(text.RectangleToScreen(text.ClientRectangle)) &&
            text.Width >= TextRenderer.MeasureText(text.Text, text.Font).Width,
            $"안내 문구 한 줄 (카드 {bounds}, 문구 {text.RectangleToScreen(text.ClientRectangle)}, 표 {matrix.Size})");
        require(legend.Controls.Cast<Control>().All(chip => bounds.Contains(chip.RectangleToScreen(chip.ClientRectangle)) &&
            legend.ClientRectangle.Contains(chip.Bounds)), "범례 칩 전체 표시");
        var switches = children.OfType<ToggleSwitch>().ToArray();
        require(switches.Length == 2 &&
            switches.All(toggle => bounds.Contains(toggle.RectangleToScreen(toggle.ClientRectangle))) &&
            switches[0].PointToScreen(Point.Empty).Y == switches[1].PointToScreen(Point.Empty).Y, "두 토글 한 줄");
        var (planCard, plan) = card.Parent!.Controls.OfType<RoundedGroupBox>().Where(group => group != card)
            .SelectMany(group => group.Controls.OfType<SignalPlanSketch>().Select(sketch => (group, sketch))).Single();
        require(planCard.Left > card.Left && planCard.DisplayRectangle.Contains(plan.Bounds), "이동 카드 오른쪽 도면을 카드 안에 표시");
        require(Math.Abs(planCard.Top - card.Top) <= 1 && Math.Abs(planCard.Bottom - card.Bottom) <= 1, "도면 카드와 이동 설정 카드 위·아래 끝 일치");

        var diagonals = Enumerable.Range(1, legs).Select(i => matrix.GetControlFromPosition(i, i)).ToArray();
        require(diagonals.All(cell => cell is Label { Text: "—", TabStop: false, CanSelect: false }), "대각선은 클릭·포커스 제외");
        var visited = new HashSet<Control>();
        Control? current = null;
        while (matrix.SelectNextControl(current, forward: true, tabStopOnly: true, nested: false, wrap: false))
        {
            current = matrix.Controls.Cast<Control>().Single(cell => cell.Focused);
            require(visited.Add(current) && !diagonals.Contains(current), "Tab 순서에서 대각선 건너뜀");
        }
        require(visited.Count > 1, "실제 이동 칸 포커스 이동");
    }
}
