using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Legacy beta.48 artwork for lane cards and the marking picker. Plans use RoadMarkings.
internal static class CardMarking
{
    private static readonly Image?[] Markings = LoadMarkings();
    // Painted part of each marking image: the images are 70×61 with margins, wider than a lane is long.
    private static readonly RectangleF[] MarkingBounds = Markings.Select(Bounds).ToArray();

    internal static void DrawMarking(Graphics graphics, SignalTurn turns, RectangleF box, Color? ink = null)
    {
        if (SignalDrawingMap.MarkingCode(turns) is int code && code > 0 && Markings[code] is { } symbol)
        {
            var source = MarkingBounds[code];
            const float lengthen = 1.5f;
            var scale = Math.Min(box.Width / source.Width, box.Height / (source.Height * lengthen));
            var width = source.Width * scale;
            var height = source.Height * scale * lengthen;
            var x = box.X + (box.Width - width) / 2;
            var y = box.Bottom - height;
            // Rotated half a turn: the image points up, traffic here runs towards larger y.
            using var tint = ink.HasValue ? new ImageAttributes() : null;
            if (tint is not null && ink is { } foreground)
                tint.SetColorMatrix(new ColorMatrix
                {
                    Matrix00 = 0, Matrix11 = 0, Matrix22 = 0,
                    Matrix40 = foreground.R / 255f, Matrix41 = foreground.G / 255f, Matrix42 = foreground.B / 255f,
                });
            graphics.DrawImage(symbol, [new PointF(x + width, y + height), new PointF(x, y + height), new PointF(x + width, y)],
                source, GraphicsUnit.Pixel, tint);
        }
        else if (turns != SignalTurn.None)
            DrawVectorMarking(graphics, turns, box, ink ?? Color.WhiteSmoke);
    }

    private static RectangleF Bounds(Image? image)
    {
        if (image is not Bitmap bitmap) return RectangleF.Empty;
        int left = bitmap.Width, top = bitmap.Height, right = -1, bottom = -1;
        for (var y = 0; y < bitmap.Height; y++)
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).A < 40) continue;
                left = Math.Min(left, x); right = Math.Max(right, x);
                top = Math.Min(top, y); bottom = Math.Max(bottom, y);
            }
        return right < 0 ? new RectangleF(0, 0, bitmap.Width, bitmap.Height) : RectangleF.FromLTRB(left, top, right + 1, bottom + 1);
    }

    // Movements the marking images do not cover (U-turn only, right with U-turn...). Local coordinates:
    // the vehicle drives towards smaller y; its left is +x because the plan is mirrored for drawing.
    private static void DrawVectorMarking(Graphics graphics, SignalTurn turns, RectangleF box, Color ink)
    {
        // Arrow heads stay inside the lane: inset the box by the head size.
        box = RectangleF.Inflate(box, -box.Width * 0.2f, -box.Height * 0.06f);
        using var tip = new AdjustableArrowCap(2.4f, 2.6f);
        using var pen = new Pen(ink, Math.Max(1f, box.Width * 0.14f)) { CustomEndCap = tip };
        // Traffic runs from the upstream end (small y) towards the stop line (large y).
        var cx = box.X + box.Width / 2;
        var start = new PointF(cx, box.Y);
        var turn = box.Bottom - box.Height * 0.4f;
        var after = box.Bottom - box.Height * 0.2f;
        if (turns.HasFlag(SignalTurn.Through)) graphics.DrawLine(pen, start, new PointF(cx, box.Bottom));
        if (turns.HasFlag(SignalTurn.Left)) graphics.DrawLines(pen, [start, new PointF(cx, turn), new PointF(box.Right, after)]);
        if (turns.HasFlag(SignalTurn.Right)) graphics.DrawLines(pen, [start, new PointF(cx, turn), new PointF(box.X, after)]);
        if (turns.HasFlag(SignalTurn.UTurn))
        {
            var back = box.Right - box.Width * 0.1f;
            graphics.DrawLines(pen, [start, new PointF(cx, after), new PointF(back, after), new PointF(back, box.Y + box.Height * 0.45f)]);
        }
    }

    private static Image?[] LoadMarkings()
    {
        var result = new Image?[13];
        var assembly = typeof(CardMarking).Assembly;
        for (var type = 3; type < result.Length; type++)
        {
            using var stream = assembly.GetManifestResourceStream($"RoadMarkings.arrow{type}.png");
            if (stream is null) continue;
            using var bitmap = new Bitmap(stream);
            result[type] = new Bitmap(bitmap);
        }
        return result;
    }
}
