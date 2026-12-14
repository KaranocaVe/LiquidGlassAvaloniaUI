using System;
using Avalonia;
using SkiaSharp;

namespace LiquidGlassAvaloniaUI.Rendering;

/// <summary>
/// Zero-copy GPU backdrop reader using SkiaSharp 3.119's <see cref="SKSurface.Snapshot(SKRectI)"/>.
/// Captures only the padded device-pixel bounding box needed for refraction and blur.
/// </summary>
internal static class LiquidGlassBackdropReader
{
    public readonly struct BackdropCapture : IDisposable
    {
        public BackdropCapture(SKImage image, SKMatrix snapshotToLocal, float dpr)
        {
            Image = image;
            SnapshotToLocal = snapshotToLocal;
            Dpr = dpr;
        }

        public SKImage Image { get; }
        public SKMatrix SnapshotToLocal { get; }
        public float Dpr { get; }

        public void Dispose() => Image.Dispose();
    }

    public static bool TryCapture(
        SKSurface surface,
        SKCanvas canvas,
        Rect localGlassBounds,
        float marginDip,
        out BackdropCapture capture)
    {
        capture = default;
        if (localGlassBounds.Width <= 0 || localGlassBounds.Height <= 0)
            return false;

        SKMatrix totalMatrix = canvas.TotalMatrix;
        if (!totalMatrix.TryInvert(out SKMatrix invMatrix))
            return false;

        float det = MathF.Abs(totalMatrix.ScaleX * totalMatrix.ScaleY - totalMatrix.SkewX * totalMatrix.SkewY);
        float dpr = det > 1e-6f ? MathF.Sqrt(det) : 1.0f;

        var sampleLocal = SKRect.Create(
            (float)localGlassBounds.X - marginDip,
            (float)localGlassBounds.Y - marginDip,
            (float)localGlassBounds.Width + marginDip * 2.0f,
            (float)localGlassBounds.Height + marginDip * 2.0f);

        SKRect mapped = totalMatrix.MapRect(sampleLocal);
        int x0 = Math.Max(0, (int)MathF.Floor(mapped.Left));
        int y0 = Math.Max(0, (int)MathF.Floor(mapped.Top));
        int x1 = Math.Max(x0 + 1, (int)MathF.Ceiling(mapped.Right));
        int y1 = Math.Max(y0 + 1, (int)MathF.Ceiling(mapped.Bottom));

        var request = new SKRectI(x0, y0, x1, y1);
        SKImage? snapshot = surface.Snapshot(request);
        if (snapshot is null)
            return false;

        if (snapshot.IsTextureBacked)
            LiquidGlassDiagnostics.RecordGpuSnapshot();
        else
            LiquidGlassDiagnostics.RecordCpuSnapshot();

        // Snapshot pixel (0,0) maps to device pixel (x0, y0), then through invMatrix to local DIP space.
        SKMatrix snapToLocal = SKMatrix.Concat(invMatrix, SKMatrix.CreateTranslation(x0, y0));
        capture = new BackdropCapture(snapshot, snapToLocal, dpr);
        return true;
    }
}
