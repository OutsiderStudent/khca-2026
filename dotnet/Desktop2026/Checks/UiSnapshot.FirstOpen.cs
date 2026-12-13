using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmFlush();

    private static async Task CheckFirstOpenFrames(int dpi, string folder, StringBuilder log)
    {
        foreach (var maximized in new[] { false, true })
        {
            using var windows = new AnalysisWindows();
            windows.Start(null);
            using var host = (WorkspaceWindow)windows.MainForm!;
            using var bounds = new CaptureBounds(host);
            host.WindowState = FormWindowState.Normal;
            host.Location = Screen.FromControl(host).WorkingArea.Location;
            bounds.Resize(new Size(host.LogicalToDeviceUnits(1024), host.LogicalToDeviceUnits(720)));
            if (maximized) host.WindowState = FormWindowState.Maximized;
            host.Activate();
            Cursor.Position = Screen.FromControl(host).Bounds.Location;
            await Task.Yield();
            if (host.DeviceDpi != dpi)
                throw new InvalidOperationException($"시작 화면의 배율이 {dpi} DPI가 아닙니다.");

            var targets = host.SnapshotTargets().Where(t => t.Name != "GradeWindow").ToArray();
            if (targets.Length != 14) throw new InvalidOperationException("첫 열기 검사 도구 14개가 필요합니다.");
            var state = maximized ? "maximized" : "restored";
            CheckFrame("start", null);
            foreach (var target in targets)
            {
                target.Open();
                CheckFrame(target.Name + "-first", target.Name);
            }
            foreach (var target in targets)
            {
                target.Open();
                CheckFrame(target.Name + "-return", target.Name);
            }
            log.AppendLine($"첫 열기·복귀 화면 · {dpi} DPI · {state} · 14개 도구 통과");

            void CheckFrame(string label, string? expectedTool)
            {
                var active = host.ActiveAnalysis;
                if (active?.GetType().Name != expectedTool)
                    throw new InvalidOperationException($"전환 대상 불일치 {label}");
                var toolbar = host.SnapshotToolbar() ?? throw new InvalidOperationException("도구 모음이 없습니다.");
                var visibleItems = toolbar.Items.Cast<ToolStripItem>().Count(i => i.Available);
                if (visibleItems < (active is null ? 2 : 5))
                    throw new InvalidOperationException($"도구 모음 항목 누락: {label}");
                if (active != null && !host.Text.StartsWith(host.ToolTitle(active.GetType()), StringComparison.Ordinal))
                    throw new InvalidOperationException($"창 제목 불일치: {host.Text}");

                // Capture the first composited image after the navigation action.
                // A forced repaint afterwards is the native control-rendered reference.
                var content = Member<Panel>(host, "content");
                var regions = new Dictionary<string, Rectangle>
                {
                    ["tools"] = toolbar.RectangleToScreen(toolbar.ClientRectangle),
                    ["heading-tabs"] = content.RectangleToScreen(new Rectangle(
                        0, 0, content.ClientSize.Width, Math.Min(content.ClientSize.Height, host.LogicalToDeviceUnits(112))))
                };
                DwmFlush();
                foreach (var (part, region) in regions)
                {
                    var area = Rectangle.Intersect(region, Screen.FromControl(host).Bounds);
                    if (area.Width < 50 || area.Height < 12)
                        throw new InvalidOperationException($"화면 검사 영역 누락: {label} · {part}");
                    using var actual = Capture(area);
                    // Store both regions before refreshing either one.
                    actual.Save(Path.Combine(folder, $"open-{dpi}-{state}-{label}-{part}.png"), ImageFormat.Png);
                }

                host.Refresh();
                DwmFlush();
                foreach (var (part, region) in regions)
                {
                    var path = Path.Combine(folder, $"open-{dpi}-{state}-{label}-{part}.png");
                    var area = Rectangle.Intersect(region, Screen.FromControl(host).Bounds);
                    using var actual = new Bitmap(path);
                    using var reference = Capture(area);
                    int differences = 0, samples = 0;
                    for (var y = 2; y < area.Height - 2; y += 2)
                        for (var x = 2; x < area.Width - 2; x += 2)
                        {
                            var a = actual.GetPixel(x,y);
                            var b = reference.GetPixel(x,y);
                            if (Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B) > 100) differences++;
                            samples++;
                        }
                    if (differences > Math.Max(18, samples * .005))
                    {
                        reference.Save(Path.Combine(folder, $"reference-{dpi}-{state}-{label}-{part}.png"));
                        throw new InvalidOperationException($"첫 프레임 렌더 불일치 {dpi}/{state}/{label}/{part}: {differences}/{samples}");
                    }
                }
            }
        }

        static Bitmap Capture(Rectangle area)
        {
            var image = new Bitmap(area.Width, area.Height);
            using var g = Graphics.FromImage(image);
            g.CopyFromScreen(area.Location, Point.Empty, area.Size);
            return image;
        }
    }
}
