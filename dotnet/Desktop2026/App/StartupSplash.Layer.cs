using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal sealed partial class StartupSplash
{
    private const int PanelWidth = 470;
    private const int PanelHeight = 260;
    private const int ShadowMargin = 18;

    private static int Scale(int value, int dpi) => (int)Math.Round(value * dpi / 96d);

    private static Rectangle PanelBounds(int dpi) =>
        new(Scale(ShadowMargin, dpi), Scale(ShadowMargin, dpi), Scale(PanelWidth, dpi), Scale(PanelHeight, dpi));

    private static Size SurfaceSize(int dpi) =>
        new(Scale(PanelWidth + 2 * ShadowMargin, dpi), Scale(PanelHeight + 2 * ShadowMargin, dpi));

    private static Bitmap DrawBackdrop(int dpi)
    {
        var size = SurfaceSize(dpi);
        var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
        bitmap.SetResolution(dpi, dpi);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var panel = PanelBounds(dpi);
        var radius = Scale(12, dpi);
        // The outer bands overlap at low opacity, spreading the shadow further below the panel.
        for (var spread = 12; spread >= 1; spread--)
        {
            var shadow = Rectangle.Inflate(panel, Scale(spread, dpi), Scale(spread, dpi));
            shadow.Offset(0, Scale(4, dpi));
            using var shape = RoundedRectangle(shadow, radius + Scale(spread, dpi));
            using var ink = new SolidBrush(Color.FromArgb(spread > 7 ? 2 : 4, Color.Black));
            graphics.FillPath(ink, shape);
        }
        using var face = RoundedRectangle(panel, radius);
        using (var surface = new SolidBrush(DesktopTheme.Surface)) graphics.FillPath(surface, face);
        return bitmap;
    }

    private static GraphicsPath RoundedRectangle(Rectangle rect, int radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(rect.Left, rect.Top, diameter, diameter, 180, 90);
        path.AddArc(rect.Right - diameter, rect.Top, diameter, diameter, 270, 90);
        path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    private void DrawSurface(Graphics graphics, Bitmap backdrop, int dpi, double time)
    {
        graphics.CompositingMode = CompositingMode.SourceCopy;
        graphics.DrawImageUnscaled(backdrop, 0, 0);
        graphics.CompositingMode = CompositingMode.SourceOver;
        var panel = PanelBounds(dpi);
        graphics.TranslateTransform(panel.Left, panel.Top);
        DrawFrame(graphics, time, panel.Size, dpi);
    }

    internal Bitmap RenderSurface(int dpi, double time)
    {
        using var backdrop = DrawBackdrop(dpi);
        var result = new Bitmap(backdrop.Width, backdrop.Height, PixelFormat.Format32bppPArgb);
        result.SetResolution(dpi, dpi);
        using var graphics = Graphics.FromImage(result);
        DrawSurface(graphics, backdrop, dpi, time);
        return result;
    }

    private sealed class SplashLayer : IDisposable
    {
        private readonly int dpi;
        private readonly Bitmap backdrop;
        private readonly Bitmap surface;
        private readonly IntPtr dc;
        private readonly IntPtr dib;
        private readonly IntPtr previous;

        internal SplashLayer(int dpi)
        {
            this.dpi = dpi;
            backdrop = DrawBackdrop(dpi);
            var size = SurfaceSize(dpi);
            var info = new BitmapHeader
            {
                HeaderSize = (uint)Marshal.SizeOf<BitmapHeader>(),
                Width = size.Width, Height = -size.Height, Planes = 1, BitCount = 32,
            };
            dc = CreateCompatibleDC(IntPtr.Zero);
            dib = CreateDIBSection(dc, ref info, 0, out var pixels, IntPtr.Zero, 0);
            if (dc == IntPtr.Zero || dib == IntPtr.Zero || pixels == IntPtr.Zero)
            {
                var error = Marshal.GetLastWin32Error();
                if (dib != IntPtr.Zero) DeleteObject(dib);
                if (dc != IntPtr.Zero) DeleteDC(dc);
                backdrop.Dispose();
                throw new Win32Exception(error);
            }
            previous = SelectObject(dc, dib);
            surface = new Bitmap(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppPArgb, pixels);
            surface.SetResolution(dpi, dpi);
        }

        internal void Draw(StartupSplash owner, double milliseconds)
        {
            using var graphics = Graphics.FromImage(surface);
            owner.DrawSurface(graphics, backdrop, dpi, milliseconds);
        }

        internal void Present(IntPtr window, Point location)
        {
            var size = new NativeSize(surface.Width, surface.Height);
            var destination = new NativePoint(location.X, location.Y);
            var source = new NativePoint(0, 0);
            var alpha = new Blend { ConstantAlpha = 255, AlphaFormat = 1 };
            if (!UpdateLayeredWindow(window, IntPtr.Zero, ref destination, ref size, dc, ref source,
                    0, ref alpha, 2)) // ULW_ALPHA
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        public void Dispose()
        {
            surface.Dispose();
            backdrop.Dispose();
            SelectObject(dc, previous);
            DeleteObject(dib);
            DeleteDC(dc);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapHeader
    {
        public uint HeaderSize;
        public int Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, ImageSize;
        public int XPelsPerMeter, YPelsPerMeter;
        public uint ColorsUsed, ColorsImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint(int x, int y) { public int X = x, Y = y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize(int width, int height) { public int Width = width, Height = height; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Blend { public byte Operation, Flags, ConstantAlpha, AlphaFormat; }

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateCompatibleDC(IntPtr dc);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapHeader header, uint usage,
        out IntPtr pixels, IntPtr section, uint offset);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr value);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr value);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr dc);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destinationDc,
        ref NativePoint destination, ref NativeSize size, IntPtr sourceDc, ref NativePoint source,
        uint colorKey, ref Blend blend, uint flags);
}
