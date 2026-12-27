namespace Khcm.Desktop;

// A drawing between the commands and the rows. It shows the same values as the table.
internal sealed partial class FacilityTableView
{
    private RoadDrawing? drawing;
    private Button? drawingToggle;
    // Null follows the room there is.
    private bool? drawingWanted;

    internal void AddDrawing(RoadDrawing control)
    {
        drawing = control;
        control.Dock = DockStyle.Top;
        Controls.Add(control);
        Controls.SetChildIndex(control, Controls.GetChildIndex(commands));
        drawingToggle = commands.Add("도면 숨기기", "도", false, () =>
        {
            drawingWanted = !drawing.Visible;
            FitDrawing();
        });
        FitDrawing();
    }

    // Fits the drawing, the notices and the legend to the height so that rows of the table stay in view.
    private void FitDrawing()
    {
        if (IsDisposed || Parent is null) return;
        // The page holds the table and the notices. Room is kept for the notices so that the drawing does not come and go with them.
        var page = Parent.ClientSize.Height - Parent.Padding.Vertical;
        int Needed(int height, int rows, int lines, bool key) =>
            Px(height + 68 + (Span > 1 ? 36 * Span : 40) * rows + 24 + TableNotices.LogicalHeight(lines) + (key ? 40 : 0)) + commands.Height;
        // The drawing comes first: it gets lower, then the notices share one line, then the legend goes, then the table keeps fewer rows.
        (bool Low, int Rows, int Lines, bool Key)[] steps = [(false, 4, 2, true), (true, 4, 2, true), (true, 4, 1, true), (true, 4, 0, true),
            (true, 4, 0, false), (true, 3, 0, false), (true, 2, 0, false), (true, 1, 0, false)];
        int Step(RoadDrawing? shown) => Array.FindIndex(steps, step => page >= Needed(shown?.HeightFor(step.Low) ?? 0, step.Rows, step.Lines, step.Key));
        var show = drawing is not null && (drawingWanted ?? (Step(drawing) >= 0 && ClientSize.Width >= Px(RoadDrawing.MinimumWidth)));
        var used = steps[Step(show ? drawing : null) is >= 0 and var step ? step : ^1];
        notices.Lines = used.Lines;
        legend.Visible = used.Key;
        if (drawing is null || drawingToggle is null) return;
        drawing.Low = used.Low;
        drawing.Height = Px(drawing.LogicalHeight);
        if (drawing.Visible != show) drawing.Visible = show;
        var caption = show ? "도면 숨기기" : "도면 보기";
        if (drawingToggle.AccessibleName == caption) return;
        drawingToggle.AccessibleName = caption;
        commands.Fit();
    }
}
