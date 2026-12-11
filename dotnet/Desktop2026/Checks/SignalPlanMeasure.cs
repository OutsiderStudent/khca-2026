using System.Numerics;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class SignalPlanMeasure
{
    private sealed record Mark(SignalDirection Direction, int Lane, SignalTurn Stored, bool Drawn, float Head, PlanMarking.Choice Choice);
    private sealed record Road(SignalDirection Direction, int Input, int Marked, int Drawn, int Stop, int Upstream, bool Taper, bool Slip);
    private sealed record Case(string Tool, string Name, string File);
    private sealed record Shoulder(PointF Start, PointF End, float PenWidth, Color Strip, Color Pavement, bool Corner);
    private static List<Shoulder>? shoulders;
    private static Dictionary<(int Approach, int Lane), Mark>? marks;
    private static Dictionary<int, Road>? roads;
    private static Dictionary<int, bool>? islands;

    internal static void RecordShoulder(PointF start, PointF end, float width, Color strip, Color pavement, bool corner)
    {
        shoulders?.Add(new(start, end, width, strip, pavement, corner));
    }
    internal static bool MeasuringIslands => islands is not null;

    internal static void RecordIsland(int approach, PointF[] perimeter, PointF[] centreline)
    {
        if (islands is null) return;
        using var fill = new System.Drawing.Drawing2D.GraphicsPath();
        if (perimeter.Length >= 3) fill.AddPolygon(perimeter);
        islands[approach] = perimeter.Length >= 3 && centreline.All(point => !fill.IsVisible(point));
    }

    internal static void RecordLane(int approach, SignalDirection direction, int lane, SignalTurn stored,
        bool drawn, float head, PlanMarking.Choice choice)
    {
        if (marks is not null) marks[(approach, lane)] = new(direction, lane, stored, drawn, head, choice);
    }

    internal static void RecordRoad(int approach, SignalDirection direction, int input, int marked, int drawn, int stop, int upstream, bool taper, bool slip)
    {
        if (roads is not null) roads[approach] = new(direction, input, marked, drawn, stop, upstream, taper, slip);
    }

    internal static void Run(string output)
    {
        Directory.CreateDirectory(output);
        var figures = new StringBuilder("tool,case,viewport,approach,lane,turns,drawn,head_px,renderer,fallback_reason\n");
        var counts = new StringBuilder("tool,case,viewport,approach,input,visible,stopline,upstream,taper,channelized_roads\n");
        var thickness = new StringBuilder("tool,case,viewport,corner_sample,approach_px,corner_px,difference_px\n");
        var errors = new List<string>();
        using var windows = new AnalysisWindows();
        AppMessage.Automatic = (_, buttons) => buttons == MessageBoxButtons.OKCancel ? DialogResult.OK : DialogResult.Yes;
        windows.Start(null);
        var workspace = (WorkspaceWindow)windows.MainForm!;
        workspace.Shown += async (_, _) =>
        {
            try
            {
                await Task.Yield();
                var cases = Cases(output).ToArray();
                var area = Screen.FromControl(workspace).WorkingArea;
                workspace.WindowState = FormWindowState.Normal;
                foreach (var size in new[] { new Size(1024, 720), new Size(1280, 800), new Size(1440, 900) })
                {
                    workspace.Bounds = new Rectangle(area.Location, size);
                    if (workspace.DeviceDpi != 96 || !area.Contains(workspace.Bounds) || workspace.Size != size)
                        throw new InvalidOperationException($"96 DPI Windows 화면 {size} 필요: {area}, {workspace.Bounds}, DPI {workspace.DeviceDpi}");
                    foreach (var item in cases)
                    {
                        if (item.Tool == "signal") windows.ShowSignal(item.File);
                        else windows.ShowUnsignalized(item.File);
                        var window = workspace.ActiveAnalysis!;
                        if (item.Tool == "signal")
                        {
                            var tabs = DesktopTheme.Descendants(window).OfType<TabControl>().First();
                            tabs.SelectedTab = tabs.TabPages.Cast<TabPage>().Single(tab => tab.Text == "접근로·차로");
                            var target = item.Name.StartsWith("synthetic-", StringComparison.Ordinal) ? "EB" :
                                IsBayCase(item) ? "WB" : "";
                            var approachTabs = DesktopTheme.Descendants(tabs.SelectedTab).OfType<TabControl>()
                                .FirstOrDefault(control => control.Visible && control.TabPages.Cast<TabPage>().Any(tab => tab.Text == target));
                            if (approachTabs is not null)
                                approachTabs.SelectedTab = approachTabs.TabPages.Cast<TabPage>().Single(tab => tab.Text == target);
                        }
                        await Task.Delay(80);
                        Cursor.Position = workspace.PointToScreen(new Point(5, 5));
                        workspace.Activate();
                        var plan = DesktopTheme.Descendants(window).OfType<SignalPlanSketch>().Single(candidate => candidate.Visible);
                        Observe(plan, workspace, item, size);
                    }
                }
            }
            catch (Exception error) { errors.Add(error.ToString()); }
            File.WriteAllText(Path.Combine(output, "plan-markings.csv"), figures.ToString());
            File.WriteAllText(Path.Combine(output, "right-turn-bay.csv"), counts.ToString());
            File.WriteAllText(Path.Combine(output, "shoulder-thickness.csv"), thickness.ToString());
            File.WriteAllLines(Path.Combine(output, "log.txt"), errors.Count == 0 ? ["통과: 노면표시·도면 차로 수·측대 두께"] : errors);
            Environment.Exit(errors.Count == 0 ? 0 : 1);
        };
        Application.Run(windows);

        void Observe(SignalPlanSketch plan, WorkspaceWindow frame, Case item, Size size)
        {
            var scope = $"{item.Tool},{item.Name},{size.Width}x{size.Height}";
            var observedMarks = new Dictionary<(int Approach, int Lane), Mark>();
            var observedRoads = new Dictionary<int, Road>();
            var observedIslands = new Dictionary<int, bool>();
            var observedShoulders = new List<Shoulder>();
            shoulders = observedShoulders;
            marks = observedMarks;
            roads = observedRoads;
            islands = observedIslands;
            try { plan.Refresh(); }
            finally { marks = null; roads = null; islands = null; shoulders = null; }
            if (observedRoads.Count < 3) errors.Add($"{scope}: 도면 접근로 {observedRoads.Count}");
            foreach (var (index, road) in observedRoads.OrderBy(pair => pair.Key))
            {
                var slots = observedMarks.Where(pair => pair.Key.Approach == index).Select(pair => pair.Value).ToArray();
                if (slots.Length != road.Drawn || road.Marked != slots.Count(mark => mark.Drawn) ||
                    slots.Where(mark => mark.Stored != SignalTurn.None).Select(mark => mark.Choice.Renderer).Distinct().Count() > 1)
                    errors.Add($"{scope},{road.Direction}: 차로 수 또는 렌더러 불일치");
                foreach (var mark in slots.Where(mark => mark.Stored != SignalTurn.None))
                {
                    figures.AppendLine(FormattableString.Invariant($"{scope},{mark.Direction},{mark.Lane + 1},{RoadMarkings.Directions(mark.Stored)},{mark.Drawn},{mark.Head:F3},{mark.Choice.Renderer},{mark.Choice.Reason}"));
                    if (!mark.Drawn || !float.IsFinite(mark.Head) || mark.Head < RoadMarkings.MinimumPlanHead - .0001f)
                        errors.Add($"{scope},{mark.Direction},{mark.Lane + 1}: 화살촉 {mark.Head:F3}px");
                }
                if (IsBayCase(item))
                {
                    var checkedRoad = road.Direction == SignalDirection.Westbound;
                    var taper = checkedRoad && item.Name.Contains("-85-");
                    var slip = checkedRoad && item.Name.EndsWith("-on", StringComparison.Ordinal);
                    var exclusive = item.Name.Contains("-exclusive-");
                    var visible = road.Input + (taper && !exclusive ? 1 : 0);
                    var stop = visible - (slip && (exclusive || taper) ? 1 : 0);
                    var upstream = road.Input - (taper && exclusive ? 1 : 0);
                    if (road.Drawn != visible || road.Stop != stop || road.Upstream != upstream || road.Taper != taper || road.Slip != slip)
                        errors.Add($"{scope},{road.Direction}: 표시 {road.Drawn}/{visible}, 정지선 {road.Stop}/{stop}, 상류 {road.Upstream}/{upstream}, 테이퍼 {road.Taper}/{taper}, 도류화 {road.Slip}/{slip}");
                    if (slip && !observedIslands.GetValueOrDefault(index))
                        errors.Add($"{scope},{road.Direction}: 교통섬이 없거나 우회전 차로 중심선을 덮습니다.");
                    counts.AppendLine($"{scope},{road.Direction},{road.Input},{road.Drawn},{road.Stop},{road.Upstream},{road.Taper},{(road.Slip ? 1 : 0)}");
                }
            }
            using var crop = Capture(plan.RectangleToScreen(plan.ClientRectangle));
            if (size.Width is 1024 or 1280)
            {
                var measured = observedShoulders.Select(shoulder => (shoulder.Corner, Width: ShoulderWidth(crop, plan.BackColor, shoulder)))
                    .Where(result => result.Width.HasValue).ToArray();
                var approaches = measured.Where(segment => !segment.Corner).Select(segment => segment.Width!.Value).ToArray();
                var corners = measured.Where(segment => segment.Corner).Select(segment => segment.Width!.Value).ToArray();
                if (approaches.Length == 0 || corners.Length == 0)
                    errors.Add($"{scope}: 측대 실측 지점 부족 ({approaches.Length}/{corners.Length})");
                else
                {
                    var approach = approaches.Average();
                    for (var index = 0; index < corners.Length; index++)
                    {
                        var corner = corners[index];
                        var difference = Math.Abs(approach - corner);
                        thickness.AppendLine(FormattableString.Invariant($"{scope},{index + 1},{approach:F3},{corner:F3},{difference:F3}"));
                        if (approach < 0.65 || corner < 0.65 || difference > 1)
                            errors.Add(FormattableString.Invariant($"{scope}: 측대 접근로 {approach:F3}px, 모서리 {corner:F3}px (차이 {difference:F3}px)"));
                    }
                }
            }
            if (size.Width == 1440 && !item.Name.StartsWith("synthetic-", StringComparison.Ordinal)) return;
            var target = Path.Combine(output, IsBayCase(item)
                ? "right-turn-bay" : "plan-markings", $"{size.Width}x{size.Height}");
            Directory.CreateDirectory(target);
            using var image = Capture(frame.Bounds);
            image.Save(Path.Combine(target, item.Name + ".png"));
            // Enlarge the same desktop crop used to measure the shoulders.
            using var zoom = new Bitmap(crop.Width * 4, crop.Height * 4);
            using var graphics = Graphics.FromImage(zoom);
            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            graphics.DrawImage(crop, new Rectangle(Point.Empty, zoom.Size));
            zoom.Save(Path.Combine(target, item.Name + "-400.png"));
        }
    }

    private static double? ShoulderWidth(Bitmap bitmap, Color outside, Shoulder shoulder)
    {
        var delta = new Vector2(shoulder.End.X - shoulder.Start.X, shoulder.End.Y - shoulder.Start.Y);
        var length = delta.Length();
        if (length < 14) return null;
        var direction = delta / length;
        var normal = new Vector2(-direction.Y, direction.X);
        var radius = shoulder.PenWidth / 2 + 1.5f;
        var first = length * .25f;
        var sampleCount = (int)(length * .5f);
        var start = new Vector2(shoulder.Start.X, shoulder.Start.Y);
        var visible = new bool[sampleCount];
        for (var i = 0; i < visible.Length; i++)
        {
            var point = start + direction * (first + i + .5f);
            var offset = normal * (radius + 1);
            var a = Sample(point + offset);
            var b = Sample(point - offset);
            // A hull edge at a diagonal road mouth can be covered by the approach pavement.
            // Identify exposed shoulders by sampling both sides beyond the stroke.
            visible[i] = a == outside.ToArgb() && b == shoulder.Pavement.ToArgb() ||
                b == outside.ToArgb() && a == shoulder.Pavement.ToArgb();
        }
        var measuredLength = visible.Count(exposed => exposed);
        if (measuredLength < 6) return null;

        var left = Math.Max(0, (int)Math.Floor(Math.Min(shoulder.Start.X, shoulder.End.X) - radius));
        var right = Math.Min(bitmap.Width, (int)Math.Ceiling(Math.Max(shoulder.Start.X, shoulder.End.X) + radius));
        var top = Math.Max(0, (int)Math.Floor(Math.Min(shoulder.Start.Y, shoulder.End.Y) - radius));
        var bottom = Math.Min(bitmap.Height, (int)Math.Ceiling(Math.Max(shoulder.Start.Y, shoulder.End.Y) + radius));
        // Solve for the stroke's coverage separately from the pavement and background at antialiased edges.
        var field = Rgb(outside);
        var paint = Rgb(shoulder.Strip) - field;
        var road = Rgb(shoulder.Pavement) - field;
        var paintOnly = paint - road * (Vector3.Dot(paint, road) / road.LengthSquared());
        var weight = Vector3.Dot(paint, paintOnly);
        var area = 0d;
        for (var y = top; y < bottom; y++)
            for (var x = left; x < right; x++)
            {
                var offset = new Vector2(x + .5f, y + .5f) - start;
                var along = Vector2.Dot(offset, direction) - first;
                if (along < 0 || along >= visible.Length || !visible[(int)along] ||
                    Math.Abs(Vector2.Dot(offset, normal)) > radius) continue;
                var color = Rgb(bitmap.GetPixel(x, y)) - field;
                area += Math.Clamp(Vector3.Dot(color, paintOnly) / weight, 0, 1);
            }
        return area / measuredLength;

        int? Sample(Vector2 point) => point.X >= 0 && point.X < bitmap.Width && point.Y >= 0 && point.Y < bitmap.Height
            ? bitmap.GetPixel((int)point.X, (int)point.Y).ToArgb() : null;
        static Vector3 Rgb(Color color) => new(color.R, color.G, color.B);
    }

    private static bool IsBayCase(Case item) => item.Name.Contains("-exclusive-") || item.Name.Contains("-shared-");

    private static Bitmap Capture(Rectangle bounds)
    {
        var bitmap = new Bitmap(bounds.Width, bounds.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        return bitmap;
    }

    private static IEnumerable<Case> Cases(string output)
    {
        var fixtures = Path.Combine(Directory.GetCurrentDirectory(), "dotnet", "Verification2026", "Fixtures");
        foreach (var (name, input) in new[] { ("signal-handbook-1", SignalExamples.ManualIntersection()),
            ("signal-handbook-2", SignalExamples.ManualCombinedLeft(true)), ("signal-handbook-3-existing", SignalExamples.ManualExample3(false)),
            ("signal-handbook-3-improved", SignalExamples.ManualExample3(true)) })
        {
            var file = Path.Combine(output, name + ".khca26");
            SignalFiles.Write(file, input);
            yield return new("signal", name, file);
        }
        yield return new("signal", "signal-three", Path.Combine(fixtures, "Cardinal", "arrival-three-default.khcs"));
        yield return new("signal", "signal-five", Path.Combine(fixtures, "FiveLeg", "beta-timed-five.khcs"));
        yield return new("signal", "signal-six", Path.Combine(fixtures, "FiveLeg", "six.khcs"));
        var bayFolder = Path.Combine(fixtures, "SignalRightBay");
        var widened = SignalFiles.Read(Path.Combine(bayFolder, "4-exclusive-85-off.khcm26"));
        var widenedFile = Path.Combine(output, "signal-shoulder-widened" + HighwayFiles.ProjectExtension);
        SignalFiles.Write(widenedFile, widened with
        {
            Name = "합성 4지 감속·가속차로",
            Approaches = widened.Approaches.Select(approach => approach.Direction == SignalDirection.Westbound
                ? approach with { Drawing = new SignalApproachDrawing(false, 60, 85) } : approach).ToArray(),
        });
        yield return new("signal", "signal-shoulder-widened", widenedFile);
        foreach (var file in Directory.EnumerateFiles(bayFolder, "*.khcm26").Order())
            yield return new("signal", Path.GetFileNameWithoutExtension(file), file);
        foreach (var number in Enumerable.Range(1, 3))
        {
            var name = $"unsignalized-handbook-{number}";
            var file = Path.Combine(output, name + ".khca26");
            UnsignalizedFiles.Write(file, UnsignalizedExamples.Load(number));
            yield return new("unsignalized", name, file);
        }
    }
}
