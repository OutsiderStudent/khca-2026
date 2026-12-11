using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal partial class ThemedDialog
{
    private EntrancePreview? entrancePreview;

    private void StartEntrancePreview()
    {
        var capture = new Bitmap(Width, Height);
        try { DrawToBitmap(capture, new Rectangle(Point.Empty, Size)); }
        catch (Exception error) when (error is ArgumentException or ExternalException or InvalidOperationException)
        {
            capture.Dispose();
            return;
        }
        var preview = new EntrancePreview(capture) { Bounds = Bounds, Opacity = 0 };
        entrancePreview = preview;
        // Keep the real, focused dialog available to the mouse and keyboard. The preview only paints.
        Opacity = 1d / 255;
        try { preview.Show(this); }
        catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            EndEntrancePreview(restoreVisible: true);
        }
    }

    private void DrawEntrance()
    {
        if (fadingOut) return;
        var progress = entrance.At(MotionClock.Normal, 0, MotionClock.Out);
        if (entrancePreview is not { } preview)
        {
            Opacity = progress;
            return;
        }
        if (progress >= 1 || Bounds != preview.Bounds)
        {
            EndEntrancePreview(restoreVisible: true);
            OnEntrancePreviewCompleted();
            return;
        }
        preview.Draw(progress);
    }

    private void EndEntrancePreview(bool restoreVisible)
    {
        if (entrancePreview is not { } preview) return;
        entrancePreview = null;
        if (restoreVisible) Opacity = 1;
        preview.Dispose();
    }

    internal double? SnapshotEntranceScale => entrancePreview?.ScaleFactor;

    protected virtual void OnEntrancePreviewCompleted() { }

    private sealed class EntrancePreview : Form
    {
        private readonly Bitmap capture;

        internal EntrancePreview(Bitmap capture)
        {
            this.capture = capture;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.Magenta;
            TransparencyKey = BackColor;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                const int NoActivate = 0x08000000, ToolWindow = 0x80, Transparent = 0x20;
                var value = base.CreateParams;
                value.ExStyle |= NoActivate | ToolWindow | Transparent;
                return value;
            }
        }

        internal double ScaleFactor { get; private set; } = .96;

        internal void Draw(double progress)
        {
            ScaleFactor = .96 + .04 * progress;
            Opacity = progress;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            var width = (int)Math.Round(ClientSize.Width * ScaleFactor);
            var height = (int)Math.Round(ClientSize.Height * ScaleFactor);
            e.Graphics.DrawImage(capture, new Rectangle((ClientSize.Width - width) / 2, (ClientSize.Height - height) / 2, width, height));
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0084) m.Result = new IntPtr(-1); // WM_NCHITTEST / HTTRANSPARENT
            else base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) capture.Dispose();
            base.Dispose(disposing);
        }
    }
}
