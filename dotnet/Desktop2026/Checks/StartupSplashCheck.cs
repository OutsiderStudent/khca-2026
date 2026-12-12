using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal static class StartupSplashCheck
{
    internal static void Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var splash = new StartupSplash();
        foreach (var dpi in new[] { 96, 144 })
        {
            using var image = splash.RenderSurface(dpi, StartupSplash.Duration);
            var partial = 0;
            var softShadow = 0;
            for (var y = 0; y < image.Height; y++)
                for (var x = 0; x < image.Width; x++)
                {
                    var pixel = image.GetPixel(x, y);
                    if (pixel.A is > 0 and < 255 && pixel.R is > 100 and < 255) partial++;
                    if (pixel.A is > 0 and < 64 && pixel.R == 0) softShadow++;
                }
            if (image.GetPixel(0, 0).A != 0 || partial < 8 || softShadow < 100)
                throw new InvalidOperationException($"스플래시 알파 검증 실패 {dpi} DPI: 모서리 {partial}, 그림자 {softShadow}");
            image.Save(Path.Combine(folder, $"splash-{dpi}dpi.png"), System.Drawing.Imaging.ImageFormat.Png);
            using var detail = new Bitmap(240, 240);
            using var graphics = Graphics.FromImage(detail);
            graphics.Clear(Color.LightGray);
            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            var edge = (int)(40 * dpi / 96d);
            graphics.DrawImage(image, new Rectangle(0, 0, 240, 240), new Rectangle(0, 0, edge, edge), GraphicsUnit.Pixel);
            detail.Save(Path.Combine(folder, $"splash-corner-{dpi}dpi.png"), System.Drawing.Imaging.ImageFormat.Png);
        }

        var reduced = AppSettings.ReduceMotion;
        AppSettings.ReduceMotion = true;
        try
        {
            Exception? failure = null;
            using var background = new Form
            {
                ClientSize = new Size(750, 440),
                BackColor = Color.FromArgb(228, 231, 236),
                StartPosition = FormStartPosition.CenterScreen,
            };
            background.Show();
            splash.StartPosition = FormStartPosition.CenterParent;
            using var capture = new System.Windows.Forms.Timer { Interval = 200 };
            capture.Tick += (_, _) =>
            {
                capture.Stop();
                try
                {
                    // CAPTUREBLT includes the per-pixel-alpha window in the desktop capture.
                    var bounds = splash.Bounds;
                    using var bitmap = new Bitmap(bounds.Width, bounds.Height);
                    using var graphics = Graphics.FromImage(bitmap);
                    using var desktop = Graphics.FromHwnd(IntPtr.Zero);
                    var source = desktop.GetHdc();
                    var destination = graphics.GetHdc();
                    try
                    {
                        if (!BitBlt(destination, 0, 0, bounds.Width, bounds.Height, source,
                                bounds.X, bounds.Y, 0x40CC0020))
                            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    }
                    finally
                    {
                        graphics.ReleaseHdc(destination);
                        desktop.ReleaseHdc(source);
                    }
                    bitmap.Save(Path.Combine(folder, $"splash-window-{splash.DeviceDpi}dpi.png"),
                        System.Drawing.Imaging.ImageFormat.Png);
                }
                catch (Exception error) { failure = error; }
                finally { splash.Close(); }
            };
            capture.Start();
            splash.ShowDialog(background);
            if (failure is not null) throw failure;
            if (!Directory.EnumerateFiles(folder, "splash-window-*.png").Any())
                throw new InvalidOperationException("시작 창의 Windows 직접 캡처를 완료하지 못했습니다.");
            Console.WriteLine("PASS · 96·144 DPI 알파, 모서리 확대, 모션 줄이기 실제 레이어드 창");
        }
        finally { AppSettings.ReduceMotion = reduced; }
    }

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BitBlt(IntPtr destination, int x, int y, int width, int height, IntPtr source,
        int sourceX, int sourceY, uint operation);
}
