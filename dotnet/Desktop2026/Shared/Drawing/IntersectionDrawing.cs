namespace Khcm.Desktop;

// Keep transient drawing failures out of WinForms' permanent paint-error state.
internal abstract class IntersectionDrawing : Control
{
    internal int PaintFailures { get; private set; }
    private bool retryPending;

    protected sealed override void OnPaintBackground(PaintEventArgs e)
    {
        try { base.OnPaintBackground(e); }
        catch (Exception error) { RecordFailure(error); }
    }

    protected sealed override void OnPaint(PaintEventArgs e)
    {
        try
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
            var state = e.Graphics.Save();
            try
            {
                base.OnPaint(e);
                DrawIntersection(e);
            }
            finally { e.Graphics.Restore(state); }
            retryPending = false;
        }
        catch (Exception error) { RecordFailure(error); }
    }

    private void RecordFailure(Exception error)
    {
        PaintFailures++;
        if (retryPending || IsDisposed || Disposing || !IsHandleCreated) return;
        retryPending = true;
        UnhandledErrors.WriteAppError(error);
        // One deferred retry. A permanent failure waits for a normal repaint.
        try { BeginInvoke((Action)(() => { if (!IsDisposed && IsHandleCreated) Invalidate(); })); }
        catch (InvalidOperationException) when (!IsHandleCreated || IsDisposed || Disposing) { retryPending = false; }
    }

    protected abstract void DrawIntersection(PaintEventArgs e);
}
