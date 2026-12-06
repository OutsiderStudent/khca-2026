using System.Reflection;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class LaneMeasure
{
    private static string? active;
    private static readonly Dictionary<(int Approach, int Lane), string> rows = new();

    internal static void RecordRoundabout(int approach, int lane, RoundaboutBearing? bearing, float width,
        float reach, RectangleF box, SignalTurn stored, SignalTurn displayed, float head, bool drawn)
    {
        if (active is null) return;
        var status = drawn ? "drawn" : head > 0 ? "head_below_3px" : stored == SignalTurn.None ? "no_marking" : "no_space";
        rows[(approach, lane)] = FormattableString.Invariant(
            $"{active},{approach + 1},{bearing},{lane + 1},{RoadMarkings.Directions(stored)},{RoadMarkings.Directions(displayed)},{width:F3},{reach:F3},{box.Width:F3},{box.Height:F3},{head:F3},{status}");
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
                var area = Screen.FromControl(workspace).WorkingArea;
                workspace.WindowState = FormWindowState.Normal;
                workspace.Bounds = new Rectangle(area.Location, new Size(1280, 800));
                if (workspace.DeviceDpi != 96 || !area.Contains(workspace.Bounds))
                    throw new InvalidOperationException($"Unexpected desktop {area}, DPI {workspace.DeviceDpi}, window {workspace.Bounds}");
                var csv = new StringBuilder("case,approach,lane_bearing,lane,stored_turns,drawn_turns,lane_width_px,line_to_end_px,marking_box_width_px,marking_box_height_px,min_head_px,status\n");
                var six = new RoundaboutInput
                {
                    Name = "6지 회전교차로 합성 검증", Form = RoundaboutForm.TwoLanes, Diameter = 45,
                    Approaches = Enumerable.Range(0, 6).Select(i => new RoundaboutApproach(
                        $"접근로 {i + 1}", 2, 2, 0, i == 0 ? RoundaboutBypass.Yield : RoundaboutBypass.None,
                        i == 0 ? [new(3, 90, 10), new(5, 55, 5), new(5, 20, 5, true)] :
                            [new((i + 3) % 6, 90, 10), new((i + 5) % 6, 55, 5)])).ToArray(),
                };
                foreach (var (name, input, expected) in new (string, RoundaboutInput?, int)[]
                    { ("new", null, 4), ("example-1", RoundaboutExamples.Load(1), 4), ("example-2", RoundaboutExamples.Load(2), 8), ("six-leg", six, 12) })
                {
                    string? file = null;
                    if (input is not null)
                    {
                        file = Path.Combine(output, name + ".khcm26");
                        RoundaboutFiles.Write(file, input with { SurveyDate = new DateOnly(2026, 12, 5), SurveyTime = new TimeOnly(9, 15) });
                    }
                    windows.ShowRoundabout(file);
                    await Task.Delay(180);
                    var junction = (RoundaboutWindow)workspace.ActiveAnalysis!;
                    var plan = DesktopTheme.Descendants(junction).OfType<RoundaboutPlan>().Single(p => p.Visible);
                    active = name;
                    rows.Clear();
                    workspace.Activate();
                    workspace.Refresh();
                    plan.Refresh();
                    Application.DoEvents();
                    if (rows.Count != expected)
                        throw new InvalidOperationException($"{name}: expected {expected} entry lanes, measured {rows.Count}");
                    foreach (var row in rows.OrderBy(x => x.Key))
                        csv.AppendLine(row.Value);
                    File.WriteAllText(Path.Combine(output, "lane-measurements.csv"), csv.ToString());
                    active = null;
                    Cursor.Position = workspace.PointToScreen(new Point(5, 5));
                    Image(workspace, Path.Combine(output, name + ".png"));
                    if (name == "new")
                        await CheckDefaultPicker(workspace, junction, plan, output);
                }
                var badDefaults = csv.ToString().Split('\n').Where(line => line.StartsWith("new,", StringComparison.Ordinal) &&
                    (!line.Contains(",좌·직·우·유턴,좌·직·우,") || !line.TrimEnd().EndsWith(",drawn", StringComparison.Ordinal))).ToArray();
                if (badDefaults.Length > 0)
                    throw new InvalidOperationException("Some default markings did not draw: " + string.Join(Environment.NewLine, badDefaults));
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

    private static async Task CheckDefaultPicker(WorkspaceWindow workspace, RoundaboutWindow junction, RoundaboutPlan plan, string output)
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

        void CheckPicker(string file, string summary, int selectedCount, SignalTurn? pick)
        {
            Cursor.Position = workspace.PointToScreen(new Point(5, 5));
            using var timer = new System.Windows.Forms.Timer { Interval = 240 };
            Exception? failure = null;
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                var dialog = Application.OpenForms.OfType<LaneMarkingDialog>().SingleOrDefault();
                if (dialog is null)
                {
                    failure = new InvalidOperationException("The actual lane picker did not open.");
                    return;
                }
                try
                {
                    var controls = DesktopTheme.Descendants(dialog).ToArray();
                    var choices = controls.Where(c => c.GetType().Name == "Tile").ToArray();
                    var selected = choices.Count(card => (bool)card.GetType().GetProperty("Selected", privateInstance)!.GetValue(card)!);
                    if (selectedCount == 0 && choices.Any(c => c.Focused || c.ContainsFocus))
                        throw new InvalidOperationException("An unmatched roundabout value must open without a focused card.");
                    if (choices.Length != 10 || selected != selectedCount ||
                        !controls.OfType<Label>().Any(label => label.Text.Contains(summary, StringComparison.Ordinal) &&
                            label.Text.Contains("진출로별 상세 선택은 차로 구성의 '진출로별 상세'에서 하세요.", StringComparison.Ordinal)))
                        throw new InvalidOperationException($"Picker {file}: {choices.Length} cards, {selected} selected, expected {summary}");
                    Image(workspace, Path.Combine(output, file));
                    if (pick is SignalTurn turns) dialog.Pick(turns);
                }
                catch (Exception error) { failure = error; }
                finally { dialog.Close(); }
            };
            timer.Start();
            typeof(RoundaboutWindow).GetMethod("OpenLaneMarking", privateInstance)!.Invoke(junction, [0, 0]);
            if (failure is not null) throw failure;
        }
        CheckPicker("picker-roundabout.png", "현재: 좌·직·우·유턴 (직접 지정)", 0, SignalTurn.Left | SignalTurn.UTurn);
        CheckPicker("picker-selected-roundabout.png", "1차로 좌·유턴", 1, SignalTurn.UTurn);
        CheckPicker("picker-uturn-roundabout.png", "1차로 유턴", 1, null);
    }

    private static void Image(WorkspaceWindow workspace, string file)
    {
        using var image = new Bitmap(workspace.Width, workspace.Height);
        using var painter = Graphics.FromImage(image);
        painter.CopyFromScreen(workspace.Bounds.Location, Point.Empty, workspace.Bounds.Size);
        image.Save(file);
    }
}
