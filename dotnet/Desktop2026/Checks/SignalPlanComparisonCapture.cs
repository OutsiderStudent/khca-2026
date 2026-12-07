namespace Khcm.Desktop;

internal static class SignalPlanComparisonCapture
{
    internal static void Run(string output, string fixture)
    {
        Directory.CreateDirectory(output);
        using var windows = new AnalysisWindows();
        AppMessage.Automatic = (_, buttons) => buttons == MessageBoxButtons.OKCancel ? DialogResult.OK : DialogResult.Yes;
        windows.Start(null);
        var workspace = (WorkspaceWindow)windows.MainForm!;
        workspace.Shown += async (_, _) =>
        {
            try
            {
                await Task.Yield();
                var area = Screen.FromControl(workspace).WorkingArea;
                workspace.WindowState = FormWindowState.Normal;
                workspace.Bounds = new Rectangle(area.Location, new Size(1442, 932));
                if (workspace.DeviceDpi != 96 || workspace.Size != new Size(1442, 932) || !area.Contains(workspace.Bounds))
                    throw new InvalidOperationException($"1442×932 직접 캡처에 필요한 Windows 화면: {area}, DPI {workspace.DeviceDpi}");
                windows.ShowSignal(fixture);
                var view = workspace.ActiveAnalysis!;
                var tabs = DesktopTheme.Descendants(view).OfType<TabControl>().First();
                tabs.SelectedTab = tabs.TabPages.Cast<TabPage>().Single(page => page.Text == "접근로·차로");
                Cursor.Position = workspace.PointToScreen(new Point(5, 5));
                workspace.Activate();
                await Task.Delay(400);
                var plan = DesktopTheme.Descendants(view).OfType<SignalPlanSketch>().Single(control => control.Visible);
                Save(workspace.Bounds, "workspace.png");
                Save(plan.RectangleToScreen(plan.ClientRectangle), "plan.png");
                File.WriteAllText(Path.Combine(output, "log.txt"), "Windows 직접 캡처 · 1442×932 · DPI 96");
                Environment.Exit(0);
            }
            catch (Exception error)
            {
                File.WriteAllText(Path.Combine(output, "log.txt"), error.ToString());
                Environment.Exit(1);
            }

            void Save(Rectangle bounds, string name)
            {
                using var image = new Bitmap(bounds.Width, bounds.Height);
                using var graphics = Graphics.FromImage(image);
                graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                image.Save(Path.Combine(output, name));
            }
        };
        Application.Run(windows);
    }
}
