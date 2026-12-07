using System.Reflection;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class SignalResultPhaseScreenCheck
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const SignalDirection NB = SignalDirection.Northbound, SB = SignalDirection.Southbound;
    private const SignalTurn T = SignalTurn.Through, L = SignalTurn.Left, R = SignalTurn.Right, U = SignalTurn.UTurn;

    internal static void Capture(WorkspaceWindow workspace, string folder)
    {
        var open = workspace.SnapshotTargets().Single(target => target.Name == nameof(SignalWindow)).Open;
        var fixtures = Path.Combine(Directory.GetCurrentDirectory(), "dotnet", "Verification2026", "Fixtures");
        var manual = new (string Name, SignalInput Input)[]
        {
            ("handbook-1", SignalExamples.ManualIntersection()),
            ("handbook-2", SignalExamples.ManualCombinedLeft(true)),
            ("handbook-3-existing", SignalExamples.ManualExample3(false)),
            ("handbook-3-improved", SignalExamples.ManualExample3(true)),
            ("three-legs", SignalFiles.Read(Path.Combine(fixtures, "Cardinal", "arrival-three-default.khcs"))),
            ("five-legs", SignalFiles.Read(Path.Combine(fixtures, "FiveLeg", "beta-timed-five.khcs"))),
            ("six-legs", SignalFiles.Read(Path.Combine(fixtures, "FiveLeg", "six.khcs"))),
        };
        workspace.WindowState = FormWindowState.Normal;
        workspace.Location = Screen.FromControl(workspace).WorkingArea.Location;
        Cursor.Position = new Point(1, 1);
        var report = new List<string> { "case,width,phase,origin_clock,exit_clock,turn,permissive" };
        foreach (var size in new[] { new Size(1024, 720), new Size(1280, 800) })
        {
            workspace.Size = size;
            open();
            var signal = (SignalWindow)workspace.ActiveAnalysis!;
            foreach (var (name, input) in manual)
            {
                Load(input);
                var read = (SignalInput)Call("ReadInput", [])!;
                Call("ShowResult", [read, SignalAnalysis.Calculate(read)]);
                var grid = DesktopTheme.Descendants(signal).OfType<DataGridView>()
                    .Single(item => item.AccessibleName == "신호 현시와 주기");
                var view = (Panel)typeof(SignalWindow).GetField("resultView", Private)!.GetValue(signal)!;
                view.Controls.OfType<Panel>().Single().ScrollControlIntoView(grid.Parent!);
                Pump();
                CheckAndSave(name, size, grid, read);
            }

            var blank = SignalExamples.FourLegBlank();
            SignalStage Stage(params SignalPermission[] items) => new() { Permissions = items };
            SignalInput Example(SignalStage stage, Func<SignalApproach, SignalApproach>? configure = null) => blank with
            {
                Stages = [stage, .. blank.Stages.Skip(1)],
                Approaches = blank.Approaches.Select(approach => configure?.Invoke(approach) ??
                    approach with { Lanes = approach.Lanes.Where(lane => !lane.Turns.HasFlag(R)).ToArray() }).ToArray(),
            };

            var visual = new (string Name, SignalInput Input)[]
            {
                ("opposing-through", Example(Stage(new(NB, T), new(SB, T)))),
                ("permissive-opposing-left", Example(Stage(new(NB, T | L), new(SB, T | L)), approach => approach with
                    { PermissiveLeft = true, Lanes = [new(L), new(T)] })),
                ("protected-left", Example(Stage(new SignalPermission(NB, L)))),
                ("combined-left", Example(Stage(new(NB, L | T), new(SB, L)), approach => approach with
                    { CombinedLeft = true, Lanes = [new(L), new(T)] })),
                ("right-signal", Example(Stage(new(NB, T | R), new(SB, T)), approach => approach with
                    { DedicatedRightSignal = approach.Direction == NB, Lanes = [new(T), new(R)] })),
                ("right-on-red", Example(Stage(new SignalPermission(NB, T)) with { HighlightedConditionalRights = [SB] },
                    approach => approach with { Lanes = [new(T | R)], RightTiming = new(8, 5) })),
                ("u-turn", Example(Stage(new SignalPermission(NB, U)), approach => approach with { Lanes = [new(U), new(T)] })),
            };
            foreach (var (name, input) in visual)
            {
                Load(input);
                // A visual fixture uses the product's result-grid painting with controlled stage assignments.
                var gridCard = AnalysisResultTable.Card("현시도 표시 검증", ["신호 현시", "1현시 (초)", "2현시 (초)", "3현시 (초)", "4현시 (초)", "주기 (초)"],
                    [["녹색\n황색\n전적색", "30\n3\n0", "30\n3\n0", "30\n3\n0", "30\n3\n0", "132"]]);
                using var host = new ThemedDialog("신호 현시와 주기") { ClientSize = new Size(DesktopTheme.Px(workspace, 620), 255) };
                host.Controls.Add(gridCard);
                gridCard.Dock = DockStyle.None;
                gridCard.Bounds = new Rectangle(16, 46, host.ClientSize.Width - 32, 190);
                gridCard.BringToFront();
                var grid = gridCard.Controls.OfType<DataGridView>().Single();
                Call("PaintResultPhaseTimes", [grid, 4]);
                using var timer = new System.Windows.Forms.Timer { Interval = 120 };
                Exception? failure = null;
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    try { CheckAndSave(name, size, grid, input); }
                    catch (Exception error) { failure = error; }
                    finally { host.Close(); }
                };
                timer.Start();
                host.ShowDialog(workspace);
                if (failure is not null) throw new InvalidOperationException(name, failure);
            }

            object? Call(string name, object?[] args) => typeof(SignalWindow).GetMethod(name, Private)!.Invoke(signal, args);
            void Load(SignalInput input)
            {
                Call("LoadInput", [input, null]);
                Pump();
            }
        }
        File.WriteAllLines(Path.Combine(folder, "phase-movements.csv"), report);

        void CheckAndSave(string name, Size size, DataGridView grid, SignalInput input)
        {
            Require(grid.Columns.Count == input.Stages.Count + 2, name + ": 현시와 주기 열");
            Require(grid.Parent!.Controls.OfType<Label>().Any(label => label.Text == ResultPhaseDiagram.Legend),
                name + ": 범례");
            if (input.Stages.Count <= 4)
                Require(grid.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) <= grid.ClientSize.Width,
                    name + ": 4현시 표 가로 맞춤");
            var output = Path.Combine(folder, $"{size.Width}x{size.Height}");
            Directory.CreateDirectory(output);
            using var frame = Screenshot(workspace.Bounds);
            frame.Save(Path.Combine(output, name + ".png"));
            for (var phase = 0; phase < input.Stages.Count; phase++)
            {
                var cell = grid[phase + 1, 0];
                var moves = (List<ResultPhaseDiagram.Movement>)cell.Tag!;
                Require(cell.AccessibilityObject.Description == ResultPhaseDiagram.Describe(phase + 1, moves),
                    name + ": 접근성 설명");
                if (input.FiveLegGeometry is null)
                    Require(moves.ToHashSet().SetEquals(Expected(input, phase)), $"{name}: {phase + 1}현시 이동 목록");
                else
                    Require(moves.All(move => input.FiveLegGeometry.Legs.Any(leg => leg.Clock == move.From) &&
                        input.FiveLegGeometry.Legs.Any(leg => leg.Clock == move.To)), $"{name}: {phase + 1}현시 입·출 방위");
                report.AddRange(moves.Select(move => $"{name},{size.Width},{phase + 1},{move.From},{move.To},{move.Turn},{move.Permissive}"));
                var b = grid.GetCellDisplayRectangle(phase + 1, 0, false);
                var pad = DesktopTheme.Px(grid, 5);
                var pictogram = DesktopTheme.Px(grid, ResultPhaseDiagram.LogicalSize);
                var side = Math.Min(pictogram, b.Width - 2 * pad);
                var at = grid.PointToScreen(new Point(b.Left + (b.Width - side) / 2, b.Top + (pictogram - side) / 2 + pad));
                var clip = new Rectangle(at, new Size(side, side));
                using var crop = Screenshot(clip);
                using var zoom = new Bitmap(side * 4, side * 4);
                using var graphics = Graphics.FromImage(zoom);
                graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                graphics.DrawImage(crop, new Rectangle(Point.Empty, zoom.Size));
                zoom.Save(Path.Combine(output, $"{name}-phase-{phase + 1}-400.png"));
            }
        }
    }

    private static IEnumerable<ResultPhaseDiagram.Movement> Expected(SignalInput input, int phase)
    {
        var stage = input.Stages[phase];
        foreach (var a in input.Approaches)
        {
            var from = a.Direction switch { NB => 6, SB => 0, SignalDirection.Eastbound => 9, _ => 3 };
            var turns = stage.For(a.Direction);
            if (turns.HasFlag(T)) yield return new(from, (from + 6) % 12, T);
            if (turns.HasFlag(L))
                yield return new(from, (from + 3) % 12, L, a.PermissiveLeft || a.CombinedLeft && turns.HasFlag(T));
            var rightAllowed = turns.HasFlag(R) || !a.DedicatedRightSignal && a.Lanes.Any(lane => lane.Turns.HasFlag(R)) &&
                (turns.HasFlag(T) || !a.ProhibitRightOnRed && stage.HighlightedConditionalRights?.Contains(a.Direction) == true);
            if (rightAllowed) yield return new(from, (from + 9) % 12, R, !a.DedicatedRightSignal);
            if (turns.HasFlag(U)) yield return new(from, from, U);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Pump()
    {
        for (var i = 0; i < 4; i++) { Application.DoEvents(); Thread.Sleep(20); }
    }

    private static Bitmap Screenshot(Rectangle bounds)
    {
        Require(Screen.PrimaryScreen!.Bounds.Contains(bounds), $"화면 밖 캡처: {bounds}");
        var image = new Bitmap(bounds.Width, bounds.Height);
        using var graphics = Graphics.FromImage(image);
        graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        return image;
    }
}
