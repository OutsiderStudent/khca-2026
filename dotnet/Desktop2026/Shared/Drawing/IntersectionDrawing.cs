namespace Khcm.Desktop;

// Keep transient drawing failures out of WinForms' permanent paint-error state.
internal abstract class IntersectionDrawing : Control
{
    internal int PaintFailures { get; private set; }
    private bool retryPending;

    protected sealed override void OnPaint(PaintEventArgs e)
    {
        var state = e.Graphics.Save();
        try
        {
            base.OnPaint(e);
            DrawIntersection(e);
            retryPending = false;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            PaintFailures++;
            if (retryPending || IsDisposed || !IsHandleCreated) return;
            retryPending = true;
            UnhandledErrors.WriteAppError(error);
            // Retry once after layout. Further paints are driven by normal invalidations.
            Invalidate();
        }
        finally { e.Graphics.Restore(state); }
    }

    protected abstract void DrawIntersection(PaintEventArgs e);
}
