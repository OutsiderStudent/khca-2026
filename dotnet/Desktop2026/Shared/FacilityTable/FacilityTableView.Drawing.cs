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

    private void FitDrawing()
    {
        if (drawing is null || drawingToggle is null || IsDisposed) return;
        // The page holds the table and the notices. Room is kept for the notices so that the drawing does not come and go with them.
        var page = Parent?.ClientSize.Height - Parent?.Padding.Vertical ?? ClientSize.Height;
        int Needed(int height, int rows, int lines, bool key) =>
            Px(height + 68 + (Span > 1 ? 36 * Span : 40) * rows + 24 + TableNotices.LogicalHeight(lines) + (key ? 40 : 0)) + commands.Height;
        // The drawing comes first: it gets lower, then the notices keep one line, then the legend goes, then the table keeps one row.
        (bool Low, int Rows, int Lines, bool Key)[] steps = [(false, 3, 2, true), (true, 3, 2, true), (true, 3, 1, true), (true, 2, 1, false), (true, 1, 1, false)];
        bool Fits((bool Low, int Rows, int Lines, bool Key) step) => page >= Needed(drawing.HeightFor(step.Low), step.Rows, step.Lines, step.Key);
        var step = Array.FindIndex(steps, Fits);
        var show = drawingWanted ?? (step >= 0 && ClientSize.Width >= Px(RoadDrawing.MinimumWidth));
        var used = show ? steps[step >= 0 ? step : ^1] : steps[0];
        drawing.Low = used.Low;
        drawing.Height = Px(drawing.LogicalHeight);
        notices.Lines = used.Lines;
        legend.Visible = used.Key;
        if (drawing.Visible != show) drawing.Visible = show;
        var caption = show ? "도면 숨기기" : "도면 보기";
        if (drawingToggle.AccessibleName == caption) return;
        drawingToggle.AccessibleName = caption;
        commands.Fit();
    }
}
