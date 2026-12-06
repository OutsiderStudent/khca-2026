using System.Reflection;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class LaneMeasure
{
    private static string? active;
    private static string activeSize = "";
    private static readonly Dictionary<(int Approach, int Lane), string> rows = new();

    internal static void RecordRoundabout(int approach, int lane, RoundaboutBearing? bearing, float width,
        float reach, RectangleF box, SignalTurn stored, SignalTurn displayed, float head, bool drawn, float standardHead, string fallbackReason)
    {
        if (active is null) return;
        var useCompact = fallbackReason != "none";
        var status = drawn ? "drawn" : head > 0 ? "head_below_3px" : stored == SignalTurn.None ? "no_marking" : "no_space";
        rows[(approach, lane)] = FormattableString.Invariant(
            $"{active},{activeSize},{approach + 1},{bearing},{lane + 1},{RoadMarkings.Directions(stored)},{RoadMarkings.Directions(displayed)},{width:F3},{reach:F3},{box.Width:F3},{box.Height:F3},{head:F3},{status},{standardHead:F3},{(useCompact ? "compact" : "standard")},{fallbackReason}");
    }

    internal static void Run(string output)
    {
        Directory.CreateDirectory(output);
        using var windows = new AnalysisWindows();
        AppMessage.Automatic = (_, buttons) => buttons == MessageBoxButtons.OKCancel ? DialogResult.OK : DialogResult.Yes;
        windows.Start(null);
        var workspace = (WorkspaceWindow)windows.MainForm!;
        workspace.Shown += async (_, _) =>
        {
            var csv = new StringBuilder("case,viewport,approach,lane_bearing,lane,stored_turns,drawn_turns,lane_width_px,line_to_end_px,marking_box_width_px,marking_box_height_px,min_head_px,status,standard_head_px,renderer,fallback_reason\n");
            try
            {
                var area = Screen.FromControl(workspace).WorkingArea;
                workspace.WindowState = FormWindowState.Normal;
                var failures = new List<string>();
                foreach (var size in new[] { new Size(1024, 720), new Size(1280, 800) })
                {
                    workspace.Bounds = new Rectangle(area.Location, size);
                    if (workspace.DeviceDpi != 96 || !area.Contains(workspace.Bounds))
                        throw new InvalidOperationException($"Unexpected desktop {area}, DPI {workspace.DeviceDpi}, window {workspace.Bounds}");
                    activeSize = $"{size.Width}x{size.Height}";
                    var sixLeg = new RoundaboutInput
                    {
                        Name = "6지 회전교차로 합성 검증", Form = RoundaboutForm.TwoLanes, Diameter = 45,
                        Approaches = Enumerable.Range(0, 6).Select(i => new RoundaboutApproach(
                            $"접근로 {i + 1}", 2, 2, 0, RoundaboutBypass.None,
                            [new((i + 3) % 6, 90, 10), new((i + 5) % 6, 55, 5)])).ToArray(),
                    };
                    foreach (var (name, sample) in new (string, RoundaboutInput?)[]
                        { ("new", null), ("example-1", RoundaboutExamples.Load(1)), ("example-2", RoundaboutExamples.Load(2)), ("six-leg", sixLeg) })
                    {
                        string? file = null;
                        if (sample is not null)
                        {
                            file = Path.Combine(output, $"{activeSize}-{name}.khcm26");
                            RoundaboutFiles.Write(file, sample with { SurveyDate = new DateOnly(2026, 12, 5), SurveyTime = new TimeOnly(9, 15) });
                        }
                        if (file is null && workspace.ActiveAnalysis is RoundaboutWindow)
                            workspace.NewDocument();
                        else
                            windows.ShowRoundabout(file);
                        await Task.Delay(100);
                        var junction = (RoundaboutWindow)workspace.ActiveAnalysis!;
                        var plan = DesktopTheme.Descendants(junction).OfType<RoundaboutPlan>().Single(p => p.Visible);
                        const BindingFlags privateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
                        object? Invoke(string method, params object[] args) =>
                            typeof(RoundaboutWindow).GetMethod(method, privateInstance)!.Invoke(junction, args);
                        RoundaboutInput Input() => (RoundaboutInput)Invoke("ReadInput")!;
                        var original = Input();
                        RoundaboutResult? baseline = sample is null ? null : RoundaboutAnalysis.Calculate(original);

                        void Observe(string state, int expectedCount)
                        {
                            var current = Input();
                            if (current.Approaches.Count != expectedCount) throw new InvalidOperationException($"{name}-{state}: approaches {current.Approaches.Count}");
                            active = name + "-" + state;
                            rows.Clear();
                            Cursor.Position = workspace.PointToScreen(new Point(5, 5));
                            workspace.Activate();
                            workspace.Refresh();
                            plan.Refresh();
                            Application.DoEvents();
                            var expected = current.Approaches.Where(a => a.Operation != RoundaboutApproachOperation.ExitOnly).Sum(a => a.EntryLanes);
                            if (rows.Count != expected)
                                failures.Add($"{activeSize} {active}: expected {expected} entry lanes, measured {rows.Count}");
                            foreach (var approach in rows.GroupBy(row => row.Key.Approach))
                                if (approach.Select(row => row.Value.Split(',')[14]).Distinct().Count() != 1)
                                    failures.Add($"{activeSize} {active} approach {approach.Key + 1}: mixed renderers");
                            foreach (var row in rows.OrderBy(x => x.Key))
                            {
                                csv.AppendLine(row.Value);
                                var fields = row.Value.Split(',');
                                if (fields[15] is not ("none" or "no_fit" or "standard_too_small") || fields[12] != "drawn" || !float.TryParse(fields[11], System.Globalization.CultureInfo.InvariantCulture, out var head) || head < 3)
                                    failures.Add(row.Value);
                            }
                            active = null;
                            Image(workspace, Path.Combine(output, $"{activeSize}-{name}-{state}.png"));
                            File.WriteAllText(Path.Combine(output, "lane-measurements.csv"), csv.ToString());
                        }

                        if (name == "six-leg")
                        {
                            Observe("6-base", 6);
                            Invoke("RemoveApproach", 5);
                            Observe("5-delete", 5);
                            Invoke("RemoveApproach", 4);
                            Observe("4-delete", 4);
                            Invoke("RestoreApproach");
                            Observe("5-restore", 5);
                            Invoke("RestoreApproach");
                            Observe("6-restore", 6);
                            continue;
                        }

                        if (name is "example-1" or "example-2")
                        {
                            var expected = name == "example-1" ? 59.0284396356 : 17.4584107640;
                            var expectedLos = name == "example-1" ? "F" : "C";
                            if (Math.Abs(baseline!.Delay - expected) > 5e-10 || baseline.Los != expectedLos)
                                failures.Add($"{name}: baseline {baseline.Delay:F10} {baseline.Los}");
                        }
                        Observe("4-base", 4);
                        if (name == "new" && size.Width == 1280)
                        {
                            await CheckDefaultTooltip(workspace, plan, output);
                        }

                        void AddAndCheck(RoundaboutBearing bearing)
                        {
                            Invoke("AddApproach", bearing);
                            var current = Input();
                            var added = current.Approaches.Single(a => a.Bearing == bearing);
                            var lane = added.Lanes!.Single();
                            if (added.Movements.Count != 0 || !lane.UTurn || lane.Destinations.Count != current.Approaches.Count - 1)
                                failures.Add($"{name}: {bearing} lacks blank-document lane defaults");
                            if (baseline is not null)
                            {
                                var result = RoundaboutAnalysis.Calculate(current);
                                if (Math.Abs(result.Delay - baseline.Delay) > 5e-10 || result.Los != baseline.Los)
                                    failures.Add($"{name}: added leg changed delay/LOS from {baseline.Delay:F4} {baseline.Los} to {result.Delay:F4} {result.Los}");
                                File.AppendAllLines(Path.Combine(output, "topology-checks.txt"),
                                    [$"{activeSize} {name} {bearing}: {result.Delay:F10} {result.Los}"]);
                            }
                        }
                        AddAndCheck(RoundaboutBearing.Northeast);
                        Observe("5-add", 5);
                        AddAndCheck(RoundaboutBearing.Southwest);
                        Observe("6-add", 6);
                        // Keep the deletion test on the original cardinal network.
                        Invoke("ApplyPlan", original, 0);
                        var west = original.Approaches.ToList().FindIndex(road => road.Bearing == RoundaboutBearing.West);
                        Invoke("RemoveApproach", west);
                        Observe("3-delete", 3);
                        if (name == "example-1")
                            CheckStraightPicker(workspace, junction, output, activeSize);
                        Invoke("RestoreApproach");
                        Observe("4-restore", 4);
                        if (baseline is not null)
                        {
                            var restored = RoundaboutAnalysis.Calculate(Input());
                            if (Math.Abs(restored.Delay - baseline.Delay) > 5e-10 || restored.Los != baseline.Los)
                                failures.Add($"{name}: restored topology changed delay/LOS");
                        }
                    }
                }
                if (failures.Count > 0)
                    throw new InvalidOperationException(string.Join(Environment.NewLine, failures));
                Environment.Exit(0);
            }
            catch (Exception error)
            {
                File.WriteAllText(Path.Combine(output, "lane-measurements.csv"), csv.ToString());
                File.WriteAllText(Path.Combine(output, "error.txt"), error.ToString());
                Environment.Exit(1);
            }
        };
        Application.Run(windows);
    }

    private static async Task CheckDefaultTooltip(WorkspaceWindow workspace, RoundaboutPlan plan, string output)
    {
        const BindingFlags privateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        var arms = (Array)typeof(RoundaboutPlan).GetField("arms", privateInstance)!.GetValue(plan)!;
        var armTuple = arms.GetValue(0)!;
        var arm = (RoadArm)armTuple.GetType().GetField("Item1")!.GetValue(armTuple)!;
        var local = Point.Round(arm.Map(-arm.LaneWidth / 2, (arm.End + arm.Junction) / 2));
        Cursor.Position = plan.PointToScreen(local);
        await Task.Delay(780);
        var hints = typeof(RoundaboutPlan).GetField("markingHints", privateInstance)!.GetValue(plan)!;
        var tip = (ToolTip)hints.GetType().GetField("tip", privateInstance)!.GetValue(hints)!;
        if (tip.GetToolTip(plan) != "좌·직·우·유턴")
            throw new InvalidOperationException("Displayed roundabout lane must retain the complete direction tooltip.");
        Image(workspace, Path.Combine(output, "new-tooltip.png"));
    }

    private static void CheckStraightPicker(WorkspaceWindow workspace, RoundaboutWindow junction, string output, string size)
    {
        const BindingFlags privateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        var input = (RoundaboutInput)typeof(RoundaboutWindow).GetMethod("ReadInput", privateInstance)!.Invoke(junction, null)!;
        var approach = input.Approaches.ToList().FindIndex(road => road.Bearing == RoundaboutBearing.South);
        typeof(RoundaboutWindow).GetMethod("SelectApproach", privateInstance)!.Invoke(junction, [approach]);
        var strip = DesktopTheme.Descendants(junction).OfType<LaneRoadStrip>().Single();
        var scroll = DesktopTheme.Descendants(junction).OfType<Panel>().Single(panel => panel.Name == "roundaboutInputScroll");
        scroll.ScrollControlIntoView(strip);
        Application.DoEvents();
        Image(workspace, Path.Combine(output, $"{size}-straight-card.png"));
        using var timer = new System.Windows.Forms.Timer { Interval = 200 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            Image(workspace, Path.Combine(output, $"{size}-straight-picker.png"));
            Application.OpenForms.OfType<LaneMarkingDialog>().Single().Close();
        };
        timer.Start();
        typeof(RoundaboutWindow).GetMethod("OpenLaneMarking", privateInstance)!.Invoke(junction, [approach, 0]);
    }

    private static void Image(WorkspaceWindow workspace, string file)
    {
        using var image = new Bitmap(workspace.Width, workspace.Height);
        using var painter = Graphics.FromImage(image);
        painter.CopyFromScreen(workspace.Bounds.Location, Point.Empty, workspace.Bounds.Size);
        image.Save(file);
    }
}
