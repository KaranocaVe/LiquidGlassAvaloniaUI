using Avalonia;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Optional Avalonia <see cref="AppBuilder"/> helpers for LiquidGlassAvaloniaUI v2.
/// Controls work out of the box without calling this method; it simply configures a generous
/// Skia GPU resource cache for multi-surface glass scenes.
/// </summary>
public static class LiquidGlassAppBuilderExtensions
{
    public static AppBuilder UseLiquidGlassDefaults(
        this AppBuilder builder,
        long skiaMaxGpuResourceSizeBytes = 256L * 1024L * 1024L)
    {
        return builder.With(new SkiaOptions
        {
            MaxGpuResourceSizeBytes = skiaMaxGpuResourceSizeBytes
        });
    }
}
