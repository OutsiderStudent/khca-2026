using System.Reflection;
using Khcm.Edition2026;
using System.Text;

namespace Khcm.Desktop;

internal static class LaneMeasure
{
    private static string? active;
    private static readonly Dictionary<int, string> rows = new();

    private static readonly Dictionary<int, List<float>> heads = new();
    internal static void RecordHead(int index, float head)
    {
        if (active is not null && float.IsFinite(head) && heads.TryGetValue(index, out var list))
            list.Add(head);
    }

    internal static void Record(int index, int count, float width, float length, float markingWidth, float markingHeight, float clearance)
    {
        if (active is null || count == 0) return;
        heads[index] = [];
        rows[index] = FormattableString.Invariant($"{active},{index},{count},{width:F3},{length:F3},{markingWidth:F3},{markingHeight:F3},{clearance:F3},{length-clearance:F3}");
    }

    internal static void Run(string output)
    {
        Directory.CreateDirectory(output);
        using var windows = new AnalysisWindows();
        AppMessage.Automatic = (_, _) => DialogResult.OK;
        windows.Start(null);
        var workspace = (WorkspaceWindow)windows.MainForm!;
        workspace.Shown += async (_, _) =>
        {
            try
            {
                workspace.Bounds = new Rectangle(Screen.FromControl(workspace).WorkingArea.Location, new Size(1280, 800));
                var csv = new StringBuilder("tool,approach_index,entry_lanes,lane_width_px,line_to_end_px,current_marking_width_px,current_marking_height_px,current_clearance_px,usable_to_edge_px,head_min_px,head_max_px,omitted\n");
                foreach (var (_, name, open) in workspace.SnapshotTargets().Where(t => t.Name is nameof(SignalWindow) or nameof(UnsignalizedWindow) or nameof(RoundaboutWindow)))
                {
                    open();
                    await Task.Delay(160);
                    if (name == nameof(SignalWindow))
                    {
                        var tabs = DesktopTheme.Descendants(workspace.ActiveAnalysis!).OfType<TabControl>()
                            .First(t => t.TabPages.Cast<TabPage>().Any(p => p.Text == "접근로·차로"));
                        var page = tabs.TabPages.Cast<TabPage>().Single(p => p.Text == "접근로·차로");
                        tabs.SelectedTab = page;
                        await Task.Delay(100);
                        Image(workspace, Path.Combine(output, "SignalWindow-blank.png"));
                        typeof(SignalWindow).GetMethod("LoadInput", BindingFlags.Instance | BindingFlags.NonPublic)!
                            .Invoke(workspace.ActiveAnalysis, [SignalExamples.FourLegBlank(lanes: true), null]);
                        tabs.SelectedTab = page;
                    }
                    active = name;
                    rows.Clear();
                    workspace.Activate();
                    workspace.Refresh();
                    Application.DoEvents();
                    await Task.Delay(140);
                    var plans = DesktopTheme.Descendants(workspace.ActiveAnalysis!).Where(c => c is SignalPlanSketch or RoundaboutPlan).ToArray();
                    foreach (var plan in plans.Where(p => p.Visible && p.Width > 0 && p.Height > 0))
                    {
                        plan.Refresh();
                        using var measured = new Bitmap(plan.Width, plan.Height);
                        plan.DrawToBitmap(measured, plan.ClientRectangle);
                    }
                    var bounds = workspace.Bounds;
                    if (workspace.DeviceDpi != 96 || bounds.Size != new Size(1280, 800) || !Screen.FromControl(workspace).Bounds.Contains(bounds) ||
                        rows.Count != 4)
                        throw new InvalidOperationException($"{name} {bounds}, DPI {workspace.DeviceDpi}, {rows.Count} approaches, {string.Join(", ", plans.Select(p => $"{p.GetType().Name} {p.Visible} {p.Size}"))}");
                    foreach (var row in rows.OrderBy(r => r.Key))
                    {
                        var sizes = heads[row.Key];
                        if (sizes.Count == 0) throw new InvalidOperationException($"No heads measured for {name}, {row.Key}");
                        csv.AppendLine(row.Value + FormattableString.Invariant($",{sizes.Min():F3},{sizes.Max():F3},{sizes.Count(x => x < 3)}"));
                    }
                    Image(workspace, Path.Combine(output, name + ".png"));
                    active = null;
                    if (name == nameof(RoundaboutWindow))
                    {
                        var round = plans.OfType<RoundaboutPlan>().Single(p => p.Visible);
                        var arms = (Array)typeof(RoundaboutPlan).GetField("arms", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(round)!;
                        var armTuple = arms.GetValue(0)!;
                        var arm = (RoadArm)armTuple.GetType().GetField("Item1")!.GetValue(armTuple)!;
                        var local = Point.Round(arm.Map(-arm.LaneWidth / 2, (arm.End + arm.Junction) / 2));
                        Cursor.Position = round.PointToScreen(local);
                        await Task.Delay(800);
                        var hints = typeof(RoundaboutPlan).GetField("markingHints", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(round)!;
                        var tip = (ToolTip)hints.GetType().GetField("tip", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(hints)!;
                        if (tip.GetToolTip(round) != "좌·직·우·유턴")
                            throw new InvalidOperationException("Omitted roundabout lane must retain the complete direction tooltip.");
                        using var photo = new Bitmap(1280, 800);
                        using var painter = Graphics.FromImage(photo);
                        painter.CopyFromScreen(workspace.Bounds.Location, Point.Empty, workspace.Bounds.Size);
                        photo.Save(Path.Combine(output, "RoundaboutWindow-omitted-tooltip.png"));
                    }
                }
                File.WriteAllText(Path.Combine(output, "lane-measurements.csv"), csv.ToString());
                foreach (var (style, label) in new[] { (RoadMarkingStyle.General, "general"), (RoadMarkingStyle.Roundabout, "roundabout") })
                {
                    var target = style == RoadMarkingStyle.General ? nameof(SignalWindow) : nameof(RoundaboutWindow);
                    var current = workspace.SnapshotTargets().Single(t => t.Name == target);
                    current.Open();
                    await Task.Delay(120);
                    using var picker = new LaneMarkingDialog("SB", 1, 0, false,
                        [SignalTurn.UTurn, ..LaneMarkingDialog.StandardChoices],
                        _ => SignalTurn.Left | SignalTurn.Through, (_, _) => { }, style: style);
                    using var trigger = new System.Windows.Forms.Timer { Interval = 250 };
                    trigger.Tick += (_, _) =>
                    {
                        trigger.Stop();
                        using var image = new Bitmap(1280, 800);
                        using var painter = Graphics.FromImage(image);
                        painter.CopyFromScreen(workspace.Bounds.Location, Point.Empty, workspace.Bounds.Size);
                        image.Save(Path.Combine(output, $"picker-{label}.png"));
                        picker.Close();
                    };
                    trigger.Start();
                    picker.ShowDialog(workspace);
                }
                Environment.Exit(0);
            }
            catch (Exception error)
            {
                File.WriteAllText(Path.Combine(output, "error.txt"), error.ToString());
                Environment.Exit(1);
            }
        };
        Application.Run(windows);
    }
    private static void Image(WorkspaceWindow workspace, string file)
    {
        workspace.Activate();
        workspace.Refresh();
        Application.DoEvents();
        using var image = new Bitmap(1280, 800);
        using var painter = Graphics.FromImage(image);
        painter.CopyFromScreen(workspace.Bounds.Location, Point.Empty, workspace.Bounds.Size);
        image.Save(file);
    }
}
