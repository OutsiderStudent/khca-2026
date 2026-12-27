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
        TablePaint.OutlineOn(this, control);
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
        drawing.Height = Px(drawing.LogicalHeight);
        // The commands, the headings, two rows and the legend stay in view.
        var fits = ClientSize.Height >= Px(drawing.LogicalHeight + 232) && ClientSize.Width >= Px(RoadDrawing.MinimumWidth);
        var show = drawingWanted ?? fits;
        if (drawing.Visible != show) drawing.Visible = show;
        var caption = show ? "도면 숨기기" : "도면 보기";
        if (drawingToggle.AccessibleName == caption) return;
        drawingToggle.AccessibleName = caption;
        commands.Fit();
    }
}
