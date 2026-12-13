using System.Diagnostics;
using System.Text;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureToolSwitch(WorkspaceWindow workspace, string folder, StringBuilder log)
    {
        workspace.WindowState = FormWindowState.Normal;
        var desktop = Screen.FromControl(workspace).WorkingArea;
        workspace.Size = new Size(Math.Min(1280, desktop.Width), Math.Min(800, desktop.Height));
        workspace.Location = desktop.Location;
        workspace.Activate();
        foreach (var item in workspace.MainMenuStrip!.Items.OfType<ToolStripMenuItem>())
        {
            item.AccessibilityObject.DoDefaultAction();
            if (!item.DropDown.Visible)
                throw new InvalidOperationException($"접근성 호출로 {item.Text} 메뉴를 열지 못했습니다.");
            item.HideDropDown();
        }
        log.AppendLine("주 메뉴 접근성 기본 동작으로 열기 확인");
        var tools = workspace.SnapshotTargets().ToDictionary(target => target.Name);
        var first = tools[nameof(ConnectorWindow)];
        var second = tools[nameof(WeavingWindow)];
        var content = Member<Panel>(workspace, "content");
        first.Open();
        workspace.Refresh();
        await Task.Delay(150);
        var toolbar = Member<Panel>(workspace, "toolsHost");
        var bounds = Rectangle.Union(content.RectangleToScreen(content.ClientRectangle),
            toolbar.RectangleToScreen(toolbar.ClientRectangle));
        if (!Screen.FromControl(workspace).Bounds.Contains(bounds))
            throw new InvalidOperationException($"전환 화면이 CI 데스크톱을 벗어납니다: {bounds}");
        using var before = CaptureRegion();
        var waiting = false;
        workspace.SwitchCheckpoint = phase =>
        {
            if (phase == "waiting")
            {
                using var frame = CaptureRegion();
                frame.Save(Path.Combine(folder, "first-open-waiting.png"));
                waiting = true;
            }
            if (phase == "create" && !waiting) throw new InvalidOperationException("첫 프레임에 불러오는 중 덮개가 없습니다.");
        };
        try { second.Open(); }
        finally { workspace.SwitchCheckpoint = null; }
        if (!waiting) throw new InvalidOperationException("본문 생성 전에 그린 안내 프레임이 없습니다.");
        workspace.Refresh();
        await Task.Delay(150);
        using var after = CaptureRegion();
        first.Open();
        workspace.Refresh();
        await Task.Delay(150);

        // Only use points where the completed pages differ visibly. This excludes the unchanging
        // background and lets the test reject blank or mixed frames even if switching is very fast.
        var comparison = new List<(Point At, Color First, Color Second)>();
        for (var y = 12; y < before.Height - 12; y += 5)
            for (var x = 12; x < before.Width - 12; x += 5)
            {
                var a = before.GetPixel(x, y);
                var b = after.GetPixel(x, y);
                if (Difference(a, b) >= 110) comparison.Add((new Point(x, y), a, b));
            }
        if (comparison.Count < 40) throw new InvalidOperationException("완성된 화면 간 비교점이 부족합니다.");

        using var captureStarted = new ManualResetEventSlim();
        using var switchFinished = new ManualResetEventSlim();
        var frames = Task.Run(() =>
        {
            var distances = new (int First, int Second)[12];
            for (var frame = 0; frame < 12; frame++)
            {
                if (frame == distances.Length - 1 && !switchFinished.Wait(TimeSpan.FromSeconds(5)))
                    throw new InvalidOperationException("도구 전환이 끝나지 않았습니다.");
                using var sample = CaptureRegion();
                if (frame == 0) captureStarted.Set();
                var (distanceFirst, distanceSecond) = (0, 0);
                foreach (var (at, a, b) in comparison)
                {
                    var value = sample.GetPixel(at.X, at.Y);
                    if (Difference(a, value) > 115) distanceFirst++;
                    if (Difference(b, value) > 115) distanceSecond++;
                }

                distances[frame] = (distanceFirst, distanceSecond);
                sample.Save(Path.Combine(folder, $"tool-switch-{frame:D2}.png"));
                Thread.Sleep(7);
            }
            return distances;
        });
        if (!captureStarted.Wait(TimeSpan.FromSeconds(3)))
            throw new InvalidOperationException("전환 시작 전 프레임을 캡처하지 못했습니다.");
        var clock = Stopwatch.StartNew();
        second.Open();
        // A navigation click does not invalidate every child again after uncovering.
        // Paint outstanding regions only. The capture thread spans the entire switch.
        workspace.Update();
        clock.Stop();
        switchFinished.Set();
        var distances = await frames;
        var threshold = comparison.Count / 5;
        var invalid = distances.Count(distance => Math.Min(distance.First, distance.Second) > threshold);
        log.AppendLine("프레임별 비교 오차 (이전/이후) · " +
            string.Join(", ", distances.Select(distance => $"{distance.First}/{distance.Second}")));
        if (distances[0].First > threshold || distances[^1].Second > threshold)
            throw new InvalidOperationException("전환 전후의 완성된 화면을 모두 프레임에 담지 못했습니다.");
        log.AppendLine(FormattableString.Invariant(
            $"{first.Title} → {second.Title} · {clock.Elapsed.TotalMilliseconds:F1}ms · 비교점 {comparison.Count} · 불완전 프레임 {invalid}/12"));
        if (invalid != 0) throw new InvalidOperationException("도구 전환 중 완성된 두 화면과 다른 프레임이 표시됐습니다.");

        workspace.Size = new Size(930, 700);
        workspace.Activate();
        await Task.Delay(200);
        if (!workspace.SnapshotCompactNavigation)
            throw new InvalidOperationException("축소 도구 목록으로 전환되지 않았습니다.");
        foreach (var leave in new Action[] { workspace.SnapshotLeaveNavigation, first.Open })
        {
            workspace.SnapshotLeaveNavigation();
            workspace.SnapshotHoverTool(nameof(ConnectorWindow));
            for (var attempt = 0; attempt < 20 && !MotionToolTip.HasVisibleNativeTip(); attempt++)
                await Task.Delay(25);
            if (!MotionToolTip.HasVisibleNativeTip())
                throw new InvalidOperationException("도구 목록 툴팁이 열리지 않았습니다.");
            leave();
            if (MotionToolTip.HasVisibleNativeTip())
                throw new InvalidOperationException("포인터 이탈 또는 도구 전환 뒤 툴팁이 남았습니다.");
        }
        log.AppendLine("도구 목록 툴팁 · 포인터 이탈 및 도구 전환 후 잔류 없음");

        Bitmap CaptureRegion()
        {
            var image = new Bitmap(bounds.Width, bounds.Height);
            using var graphics = Graphics.FromImage(image);
            graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
            return image;
        }

        static int Difference(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
    }
}
