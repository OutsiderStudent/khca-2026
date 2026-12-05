using System.Reflection;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class RoundaboutScreenCheck
{
    private static void ClickAccordion(Control root, string accessibleName) =>
        DesktopTheme.Descendants(root).OfType<RoundedButton>().Single(button => button.AccessibleName == accessibleName).PerformClick();

    private static void CheckCaptureScreens(AnalysisWindows context, string folder, TextWriter log, Action<bool, string> require)
    {
        var inputs = new[]
        {
            ("example-1", RoundaboutExamples.Load(1)),
            ("example-2", RoundaboutExamples.Load(2)),
            ("six-leg", new RoundaboutInput
            {
                Name = "6지 회전교차로 합성 검증",
                Form = RoundaboutForm.TwoLanes, Diameter = 45,
                Approaches = Enumerable.Range(0, 6).Select(i => new RoundaboutApproach(
                    $"접근로 {i + 1}", 2, 2, 0, RoundaboutBypass.None,
                    [new((i + 3) % 6, 90, 10), new((i + 5) % 6, 55, 5)])).ToArray(),
            }),
        };
        var workspace = (WorkspaceWindow)context.MainForm!;
        var area = Screen.FromControl(workspace).WorkingArea;
        log.WriteLine($"Windows 바탕화면 {Screen.FromControl(workspace).Bounds.Size}, 작업 영역 {area.Size}, DPI {workspace.DeviceDpi}");
        foreach (var size in new[] { new Size(1024, 720), new Size(1280, 800) })
        {
            var canCapture = area.Width >= size.Width && area.Height >= size.Height;
            if (!canCapture) log.WriteLine($"미실행: {size.Width}×{size.Height} 실제 데스크톱 캡처 (작업 영역 부족)");
            foreach (var (name, input) in inputs)
            {
                var file = Path.Combine(folder, $"{name}-{size.Width}-review.khcm26");
                RoundaboutFiles.Write(file, input);
                context.ShowRoundabout(file);
                var junction = (RoundaboutWindow)workspace.ActiveAnalysis!;
                workspace.WindowState = FormWindowState.Normal;
                workspace.Bounds = new Rectangle(area.Location, new Size(Math.Min(area.Width, size.Width), Math.Min(area.Height, size.Height)));
                workspace.Activate();
                Application.DoEvents();

                var tabs = DesktopTheme.Descendants(junction).OfType<TabControl>().First();
                var page = tabs.TabPages[0];
                var split = DesktopTheme.Descendants(page).OfType<RoundaboutSplit>().Single();
                var scroll = DesktopTheme.Descendants(page).OfType<Panel>().Single(panel => panel.Name == "roundaboutInputScroll");
                var card = DesktopTheme.Descendants(scroll).OfType<TabControl>().Single();
                var sketch = DesktopTheme.Descendants(page).OfType<RoundaboutPlan>().Single();
                var traffic = DesktopTheme.Descendants(scroll).OfType<DataGridView>().Single(grid => grid.AccessibleName == "기종점 교통량");
                var laneGrid = DesktopTheme.Descendants(scroll).OfType<DataGridView>().Single(grid => grid.AccessibleName == "차로별 허용 이동");
                var fold = DesktopTheme.Descendants(page).OfType<RoundedButton>().Single(button => button.Text == "도면 접기");

                void Capture(string state)
                {
                    if (!canCapture) return;
                    for (var i = 0; i < 5; i++) { Application.DoEvents(); Thread.Sleep(25); }
                    var bounds = workspace.Bounds;
                    require(bounds.Size == size && area.Contains(bounds), $"{name} {size} 실제 창 캡처 범위");
                    var destination = Path.Combine(folder, "windows-desktop", $"{size.Width}x{size.Height}", name);
                    Directory.CreateDirectory(destination);
                    using var bitmap = new Bitmap(bounds.Width, bounds.Height);
                    using var graphics = Graphics.FromImage(bitmap);
                    graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                    bitmap.Save(Path.Combine(destination, state + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                }

                Capture("01-input");
                var onKey = typeof(RoundaboutPlan).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!;
                sketch.Focus();
                onKey.Invoke(sketch, [new KeyEventArgs(Keys.Enter)]);
                Capture("04-approach-menu");
                foreach (var menu in Application.OpenForms.Cast<Form>().SelectMany(form =>
                    DesktopTheme.Descendants(form).Select(control => control.ContextMenuStrip)).Where(menu => menu is { Visible: true }))
                    menu!.Close();
                // The diagram handles Enter with a transient context menu, which closes on Escape.
                SendKeys.SendWait("{ESC}");
                Application.DoEvents();

                if (!split.IsSplit) fold.PerformClick();
                ClickAccordion(scroll, "분석 계수");
                var phf = DesktopTheme.Descendants(scroll).OfType<TextBox>().Single(field => field.AccessibleName == "PHF");
                scroll.ScrollControlIntoView(phf);
                Capture("05a-coefficients");
                ClickAccordion(scroll, "추가 제원");
                var roadWidth = DesktopTheme.Descendants(scroll).OfType<TextBox>().Single(field => field.AccessibleName == "접근로 폭 (m)");
                scroll.ScrollControlIntoView(roadWidth);
                Capture("05b-extra-geometry");
                ClickAccordion(scroll, "분석 계수");
                ClickAccordion(scroll, "추가 제원");
                if (!split.IsSplit) fold.PerformClick();

                card.SelectedIndex = 1;
                require(traffic.Rows.Count >= input.Approaches.Count, $"{name} 접힌 개요와 독립적인 기본 출발 접근로");
                var picker = DesktopTheme.Descendants(scroll).OfType<ComboBox>().Single(box => box.AccessibleName == "선택 접근로");
                require(picker.SelectedIndex == 0 && sketch.TabStop && picker.TabStop && traffic.TabStop,
                    $"{name} 도면·접근로 카드·교통량으로 키보드 진입 가능");
                traffic.CurrentCell = traffic.Rows[Math.Min(3, traffic.Rows.Count - 1)].Cells[1];
                traffic.Focus();
                traffic.BeginEdit(false);
                scroll.ScrollControlIntoView(traffic);
                var planBounds = sketch.RectangleToScreen(sketch.ClientRectangle);
                require(workspace.ClientRectangle.Contains(workspace.RectangleToClient(planBounds)) &&
                    sketch.TrafficMovement?.Invoke() is not null, $"{name} 교통량 셀 편집 중 도면과 경로");
                Capture("02-traffic");
                traffic.EndEdit();
                card.SelectedIndex = 2;
                scroll.ScrollControlIntoView(laneGrid);
                require(laneGrid.Rows.GetRowCount(DataGridViewElementStates.Visible) == input.Approaches[0].EntryLanes &&
                    !scroll.HorizontalScroll.Visible, $"{name} 선택 접근로 차로만 표시하고 가로 스크롤 없음");
                Capture("03-lanes");

                if (name == "six-leg")
                {
                    var before = junction.Bounds;
                    try
                    {
                        junction.Width += 850 - split.Width;
                        Application.DoEvents();
                        var tableWidth = laneGrid.Columns.GetColumnsWidth(DataGridViewElementStates.Visible);
                        require(split.IsSplit && tableWidth <= laneGrid.ClientSize.Width &&
                            laneGrid.Columns.Cast<DataGridViewColumn>().Count(column =>
                                column.Index >= 4 && column.Visible && column.ToolTipText.Length > 0) == 6,
                            $"850px 분할에서 6개 진출 열 수용 · 열 {tableWidth}px, 표 {laneGrid.ClientSize.Width}px");
                    }
                    finally { junction.Bounds = before; }
                }
                workspace.SnapshotCommand("분석 실행")!.PerformClick();
                Capture("06-result");
                var surveyTime = DesktopTheme.Descendants(page).OfType<ComboBox>().Single(box => box.AccessibleName == "조사시간대");
                surveyTime.Text = "10:20";
                Capture("07-stale-result");
            }
        }
    }
}
