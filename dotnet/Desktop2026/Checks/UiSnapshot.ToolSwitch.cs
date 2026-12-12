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
        var bounds = content.RectangleToScreen(content.ClientRectangle);
        if (!Screen.FromControl(workspace).Bounds.Contains(bounds))
            throw new InvalidOperationException($"전환 화면이 CI 데스크톱을 벗어납니다: {bounds}");
        using var before = CaptureRegion();
        second.Open();
        workspace.Refresh();
        await Task.Delay(150);
        using var after = CaptureRegion();
        first.Open();
        workspace.Refresh();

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
        var frames = Task.Run(() =>
        {
            var partial = 0;
            for (var frame = 0; frame < 12; frame++)
            {
                using var sample = CaptureRegion();
                if (frame == 0) captureStarted.Set();
                var (distanceFirst, distanceSecond) = (0, 0);
                foreach (var (at, a, b) in comparison)
                {
                    var value = sample.GetPixel(at.X, at.Y);
                    if (Difference(a, value) > 115) distanceFirst++;
                    if (Difference(b, value) > 115) distanceSecond++;
                }

                if (Math.Min(distanceFirst, distanceSecond) > comparison.Count / 5)
                    partial++;
                sample.Save(Path.Combine(folder, $"tool-switch-{frame:D2}.png"));
                Thread.Sleep(7);
            }
            return partial;
        });
        if (!captureStarted.Wait(TimeSpan.FromSeconds(3)))
            throw new InvalidOperationException("전환 시작 전 프레임을 캡처하지 못했습니다.");
        var clock = Stopwatch.StartNew();
        second.Open();
        workspace.Refresh();
        clock.Stop();
        var invalid = await frames;
        log.AppendLine(FormattableString.Invariant(
            $"{first.Title} → {second.Title} · {clock.Elapsed.TotalMilliseconds:F1}ms · 비교점 {comparison.Count} · 불완전 프레임 {invalid}/12"));
        if (invalid != 0) throw new InvalidOperationException("도구 전환 중 완성된 두 화면과 다른 프레임이 표시됐습니다.");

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
