using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed record TimelineApproach(SignalDirection Direction, SignalTurn Markings, bool PermissiveLeft,
    bool CombinedLeft, bool DedicatedRight, bool DedicatedUTurn, SignalUTurnTiming? UTurn, SignalRightTiming? Right);

internal sealed class SignalTimeline : Control
{
    private enum Indication { Green, Yellow, AllRed, Permissive, Pedestrian, RedRight }
    private sealed record Span(double Start, double End, Indication Indication);
    private sealed record Movement(SignalDirection Approach, SignalTurn Turn, List<Span> Spans);
    private static readonly SignalTurn[] Turns = [SignalTurn.UTurn, SignalTurn.Left, SignalTurn.Through, SignalTurn.Right];
    private static readonly (Indication Kind, string Label)[] Legend =
    [
        (Indication.Green, "녹색"), (Indication.Yellow, "황색"), (Indication.AllRed, "전적색"),
        (Indication.Permissive, "비보호 좌회전"), (Indication.Pedestrian, "보행녹색 유턴"),
        (Indication.RedRight, "적색 우회전(조건부)"),
    ];
    private IReadOnlyList<SignalStage> stages = [];
    private double[] boundaries = [];
    private double axisCycle;
    private List<Movement> movements = [];
    private bool valid;
    private int selected = -1;
    public event Action<int>? PhaseSelected;
    public int ContentHeight => RowTop + movements.Count * Font.Height + Font.Height + 12;
    public string AxisCaption { get; set; } = "현시·시간(초)";

    public SignalTimeline()
    {
        AccessibleName = "접근로별 신호시간표";
        TabStop = true;
        SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public void SetPlan(IReadOnlyList<SignalStage> plan, IReadOnlyList<TimelineApproach> approaches, bool valid, double? axisLimit = null)
    {
        stages = plan;
        this.valid = valid;
        boundaries = new double[plan.Count + 1];
        for (var i = 0; i < plan.Count; i++)
            boundaries[i + 1] = boundaries[i] + plan[i].Green + plan[i].Yellow + plan[i].AllRed;
        axisCycle = Math.Max(boundaries[^1], axisLimit ?? boundaries[^1]);
        movements = valid && boundaries[^1] > 0 ? BuildMovements(approaches) : [];
        Invalidate();
    }

    public void SelectPhase(int index)
    {
        selected = index;
        AccessibleDescription = index >= 0 ? $"{index + 1}현시 선택됨. 방향키로 현시 이동." : "방향키로 현시 이동.";
        Invalidate();
    }

    private List<Movement> BuildMovements(IReadOnlyList<TimelineApproach> approaches)
    {
        var cycle = boundaries[^1];
        var rows = new List<Movement>();
        foreach (var approach in approaches)
        {
            var pedestrian = Window(approach.UTurn?.PedestrianGreenStart, approach.UTurn?.PedestrianGreenDuration, cycle);
            var rightPedestrian = Window(approach.Right?.PedestrianGreenStart, approach.Right?.PedestrianGreenDuration, cycle);
            foreach (var turn in Turns.Where(turn => approach.Markings.HasFlag(turn)))
            {
                var spans = new List<Span>();
                for (var i = 0; i < stages.Count; i++)
                {
                    var stage = stages[i];
                    var mask = stage.For(approach.Direction);
                    var start = boundaries[i];
                    var end = start + stage.Green;
                    var yellowEnd = end + stage.Yellow;
                    var served = turn switch
                    {
                        SignalTurn.UTurn when !approach.DedicatedUTurn =>
                            approach.UTurn?.IncludesProtectedLeft != false && mask.HasFlag(SignalTurn.Left),
                        SignalTurn.Right when !approach.DedicatedRight => mask.HasFlag(SignalTurn.Through),
                        _ => mask.HasFlag(turn),
                    };
                    if (served)
                    {
                        var permissive = turn is SignalTurn.Left or SignalTurn.UTurn && !approach.DedicatedUTurn &&
                            (approach.PermissiveLeft || approach.CombinedLeft && mask.HasFlag(SignalTurn.Through));
                        spans.Add(new(start, end, permissive ? Indication.Permissive : Indication.Green));
                        if (stage.Yellow > 0 && !permissive && !stage.ShowsRedDuringYellow(approach.Direction))
                        {
                            var continued = (turn == SignalTurn.Through || turn == SignalTurn.Right && !approach.DedicatedRight) &&
                                SignalAnalysis.ThroughGreenContinues(stages, approach.Direction, i);
                            spans.Add(new(end, yellowEnd, continued ? Indication.Green : Indication.Yellow));
                        }
                    }
                    else if (turn == SignalTurn.Right && !approach.DedicatedRight && (rightPedestrian.Length > 0 || approach.Right?.NoPedestrianConflict == true))
                    {
                        var cursor = start;
                        foreach (var (from, to) in rightPedestrian)
                        {
                            if (from >= yellowEnd) break;
                            if (to <= cursor) continue;
                            if (from > cursor) spans.Add(new(cursor, from, Indication.RedRight));
                            cursor = to;
                        }
                        if (cursor < yellowEnd) spans.Add(new(cursor, yellowEnd, Indication.RedRight));
                    }
                }
                if (turn == SignalTurn.UTurn && !approach.DedicatedUTurn)
                    spans.AddRange(pedestrian.Select(window => new Span(window.Start, window.End, Indication.Pedestrian)));
                rows.Add(new(approach.Direction, turn, spans));
            }
        }
        return rows;
    }

    private static (double Start, double End)[] Window(double? start, double? duration, double cycle)
    {
        if (start is not double from || duration is not double length || from < 0 || from >= cycle ||
            length <= 0 || length >= cycle || !double.IsFinite(from + length)) return [];
        return from + length <= cycle ? [(from, from + length)] : [(0, from + length - cycle), (from, cycle)];
    }

    private int PlotLeft => Math.Max(100, Font.Height * 8);
    private int PlotWidth => Math.Max(1, ClientSize.Width - PlotLeft - 14);
    private int RowTop => 30 + Font.Height;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var contrast = SystemInformation.HighContrast;
        var ink = contrast ? SystemColors.WindowText : Theme.Tone(Color.FromArgb(33, 56, 72));
        var border = contrast ? SystemColors.WindowFrame : Theme.Tone(Color.FromArgb(202, 220, 223));
        var background = contrast ? SystemColors.Window : Theme.Tone(Color.FromArgb(247, 250, 250));
        RoundedChrome.Draw(g, ClientRectangle, DeviceDpi, background, border);
        Font labelFont = Font;
        using var compact = new Font(Font.FontFamily, Math.Max(7, Font.Size - 1), FontStyle.Regular, Font.Unit);
        if (!valid || stages.Count == 0 || boundaries[^1] <= 0)
        {
            CenteredText.Draw(g, "현시 시간(녹색·황색·전적색)을 확인하세요.", labelFont,
                new Rectangle(12, 10, ClientSize.Width - 24, Font.Height), ink, TextFormatFlags.SingleLine);
            return;
        }

        var cycle = boundaries[^1];
        var left = PlotLeft;
        var width = PlotWidth;
        int X(double time) => left + (int)Math.Round(time * width / axisCycle);
        var rowTop = RowTop;
        var rowHeight = Math.Clamp((ClientSize.Height - rowTop - labelFont.Height - 12) / Math.Max(1, movements.Count), 9, 25);
        var rowBottom = rowTop + rowHeight * movements.Count;
        using var divider = new Pen(border);
        using var neutral = new SolidBrush(contrast ? SystemColors.Control : Theme.Tone(Color.FromArgb(224, 231, 234)));
        using var selection = new Pen(contrast ? SystemColors.Highlight : Theme.Tone(Color.FromArgb(23, 89, 145)), Focused ? 2 : 1);
        var fills = Legend.ToDictionary(k => k.Kind, k => CreateFill(k.Kind, contrast));
        try
        {
            void PaintSpan(double from, double to, int y, int height, Indication indication)
            {
                if (to > from)
                    g.FillRectangle(fills[indication], X(from), y, Math.Max(1, X(to) - X(from)), height);
            }
            CenteredText.Draw(g, AxisCaption, labelFont, new Rectangle(10, 6, left - 12, Font.Height), ink,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            for (var i = 0; i < stages.Count; i++)
            {
                var start = boundaries[i];
                var greenEnd = start + stages[i].Green;
                var yellowEnd = greenEnd + stages[i].Yellow;
                PaintSpan(start, greenEnd, 22, 5, Indication.Green);
                PaintSpan(greenEnd, yellowEnd, 22, 5, Indication.Yellow);
                PaintSpan(yellowEnd, boundaries[i + 1], 22, 5, Indication.AllRed);
                var phaseWidth = Math.Max(1, X(boundaries[i + 1]) - X(start));
                var title = phaseWidth > 38 ? $"{i + 1}현시" : $"{i + 1}";
                CenteredText.Draw(g, title, i == selected ? labelFont : compact,
                    new Rectangle(X(start), 4, phaseWidth, 18), ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }
            var targetStep = axisCycle / Math.Max(2, width / 65);
            var magnitude = Math.Pow(10, Math.Floor(Math.Log10(targetStep)));
            var step = new[] { 1d, 2, 5, 10 }.First(n => n * magnitude >= targetStep) * magnitude;
            for (var tick = 0d; tick < axisCycle - step * .55; tick += step)
                CenteredText.Draw(g, tick.ToString("0.##"), compact,
                    new Rectangle(X(tick), 29, 60, compact.Height), ink, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            var endLabel = axisCycle.ToString("0.##");
            CenteredText.Draw(g, endLabel, compact, new Rectangle(X(axisCycle) - 64, 29, 64, compact.Height), ink,
                TextFormatFlags.Right | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);

            for (var i = 0; i < movements.Count; i++)
            {
                var row = movements[i];
                var y = rowTop + rowHeight * i;
                var firstOfApproach = i == 0 || movements[i - 1].Approach != row.Approach;
                if (firstOfApproach)
                {
                    if (i > 0) g.DrawLine(divider, 9, y, X(cycle), y);
                    CenteredText.Draw(g, SignalDrawingMap.DirectionLabel(row.Approach), rowHeight < Font.Height ? compact : labelFont,
                        new Rectangle(10, y, left - 49, rowHeight), ink, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                CenteredText.Draw(g, SignalAnalysis.TurnName(row.Turn), rowHeight < Font.Height ? compact : labelFont,
                    new Rectangle(left - 43, y, 35, rowHeight), ink, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                var height = Math.Max(4, rowHeight - 5);
                g.FillRectangle(neutral, left, y + 2, X(cycle) - left, height);
                foreach (var span in row.Spans)
                    PaintSpan(span.Start, span.End, y + 2, height, span.Indication);
            }
            foreach (var boundary in boundaries)
                g.DrawLine(divider, X(boundary), 21, X(boundary), rowBottom);
            if (selected >= 0 && selected < stages.Count)
                g.DrawRectangle(selection, X(boundaries[selected]), 3,
                    Math.Max(1, X(boundaries[selected + 1]) - X(boundaries[selected])), rowBottom - 2);

            var legendX = 10;
            var visibleKinds = movements.SelectMany(row => row.Spans).Select(span => span.Indication).ToHashSet();
            visibleKinds.Add(Indication.Green);
            if (stages.Any(stage => stage.Yellow > 0)) visibleKinds.Add(Indication.Yellow);
            if (stages.Any(stage => stage.AllRed > 0)) visibleKinds.Add(Indication.AllRed);
            foreach (var (kind, label) in Legend)
            {
                if (!visibleKinds.Contains(kind)) continue;
                var y = Math.Min(rowBottom + 6, ClientSize.Height - Font.Height - 3);
                var labelWidth = TextRenderer.MeasureText(label, compact).Width + 6;
                g.FillRectangle(fills[kind], legendX, y + 3, 10, 8);
                CenteredText.Draw(g, label, compact, new Rectangle(legendX + 14, y, labelWidth, compact.Height), ink,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                legendX += labelWidth + 18;
            }
        }
        finally
        {
            foreach (var fill in fills.Values) fill.Dispose();
        }
    }

    private static Brush CreateFill(Indication indication, bool contrast)
    {
        if (contrast && indication != Indication.Green)
            return new HatchBrush(indication switch
            {
                Indication.Yellow => HatchStyle.ForwardDiagonal,
                Indication.AllRed => HatchStyle.Cross,
                Indication.Permissive => HatchStyle.BackwardDiagonal,
                Indication.Pedestrian => HatchStyle.DottedGrid,
                _ => HatchStyle.Horizontal,
            }, Theme.WindowText, Theme.Window);
        return new SolidBrush(contrast ? SystemColors.Highlight : indication switch
        {
            Indication.Green => Color.FromArgb(19, 114, 86),
            Indication.Yellow => Color.FromArgb(234, 181, 57),
            Indication.AllRed => Color.FromArgb(174, 65, 67),
            Indication.Permissive => Color.FromArgb(177, 97, 32),
            Indication.Pedestrian => Color.FromArgb(47, 112, 175),
            _ => Color.FromArgb(136, 106, 155),
        });
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !valid || stages.Count == 0 || e.X < PlotLeft || e.X > PlotLeft + PlotWidth) return;
        Focus();
        var time = (e.X - PlotLeft) * axisCycle / PlotWidth;
        if (time > boundaries[^1] && axisCycle > boundaries[^1]) return;
        var ending = Array.FindIndex(boundaries, b => b > time);
        PhaseSelected?.Invoke(ending > 0 ? ending - 1 : stages.Count - 1);
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Home or Keys.End || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!valid || stages.Count == 0) return;
        var next = e.KeyCode switch
        {
            Keys.Left => Math.Max(0, selected - 1),
            Keys.Right => Math.Min(stages.Count - 1, selected + 1),
            Keys.Home => 0,
            Keys.End => stages.Count - 1,
            _ => -1,
        };
        if (next < 0) return;
        PhaseSelected?.Invoke(next);
        e.Handled = true;
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
}
