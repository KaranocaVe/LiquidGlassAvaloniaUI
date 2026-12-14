using System;
using Avalonia.Media;
using SkiaSharp;

namespace LiquidGlassAvaloniaUI.Rendering;

/// <summary>
/// Cached platform UI sans-serif typefaces for crisp Skia offscreen rendering inside
/// <c>LiquidGlassContentWarp.sksl</c> (lifted <see cref="GlassTabBar"/> and <see cref="GlassSegmentedControl"/> lenses).
/// </summary>
internal static class GlassSkiaText
{
    private static SKTypeface? s_regular;
    private static SKTypeface? s_medium;
    private static SKTypeface? s_semiBold;

    public static SKTypeface Regular => s_regular ??= Resolve(SKFontStyleWeight.Normal);
    public static SKTypeface Medium => s_medium ??= Resolve(SKFontStyleWeight.Medium);
    public static SKTypeface SemiBold => s_semiBold ??= Resolve(SKFontStyleWeight.SemiBold);

    private static SKTypeface Resolve(SKFontStyleWeight weight)
    {
        var style = new SKFontStyle((int)weight, (int)SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);
        string[] candidates =
        {
            ".AppleSystemUIFont",
            "SF Pro Text",
            "Helvetica Neue",
            "Segoe UI",
            "Inter",
            "Liberation Sans"
        };

        foreach (string family in candidates)
        {
            var tf = SKTypeface.FromFamilyName(family, style);
            if (tf is not null && !string.Equals(tf.FamilyName, "LastResort", StringComparison.OrdinalIgnoreCase))
                return tf;
            tf?.Dispose();
        }

        return SKTypeface.Default;
    }

    public static SKColor ToSkColor(Color c) => new(c.R, c.G, c.B, c.A);

    public static float MeasureWidth(string text, float fontSize, SKTypeface typeface)
    {
        if (string.IsNullOrEmpty(text))
            return 0f;

        using var font = new SKFont(typeface, fontSize)
        {
            Subpixel = true,
            Edging = SKFontEdging.SubpixelAntialias,
            LinearMetrics = true
        };
        return font.MeasureText(text);
    }

    public static void DrawCenteredText(
        SKCanvas canvas,
        string text,
        float cx,
        float cy,
        float fontSize,
        SKTypeface typeface,
        SKColor color)
    {
        if (string.IsNullOrEmpty(text))
            return;

        using var font = new SKFont(typeface, fontSize)
        {
            Subpixel = true,
            Edging = SKFontEdging.SubpixelAntialias,
            LinearMetrics = true
        };
        using var paint = new SKPaint
        {
            Color = color,
            IsAntialias = true
        };

        font.GetFontMetrics(out SKFontMetrics fm);
        float textW = font.MeasureText(text, paint);
        float baselineY = cy - (fm.Ascent + fm.Descent) * 0.5f;
        canvas.DrawText(text, cx - textW * 0.5f, baselineY, font, paint);
    }
}
