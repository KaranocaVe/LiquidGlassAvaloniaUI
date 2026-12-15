using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Calibrated Apple iOS 26/27 Light and Dark semantic colors, contrast helpers,
/// and CoreAnimation chrome configuration shared across all Liquid Glass UI components.
/// </summary>
internal static class GlassPalette
{
    public static readonly Color AccentBlue = Color.FromRgb(0, 122, 255);
    public static readonly Color AccentBlueDark = Color.FromRgb(18, 138, 255);
    public static readonly Color AccentBlueForegroundDark = Color.FromRgb(104, 194, 255);
    public static readonly Color SystemGreen = Color.FromRgb(52, 199, 89);
    public static readonly Color SystemGreenDark = Color.FromRgb(48, 209, 88);
    public static readonly Color SystemRed = Color.FromRgb(255, 59, 48);
    public static readonly Color SystemRedDark = Color.FromRgb(255, 69, 58);
    public static readonly Color SystemOrange = Color.FromRgb(255, 149, 0);
    public static readonly Color SystemOrangeDark = Color.FromRgb(255, 159, 10);
    public static readonly Color SystemPink = Color.FromRgb(255, 45, 85);
    public static readonly Color SystemPinkDark = Color.FromRgb(255, 55, 95);

    public static bool IsDark(Visual? visual) =>
        visual?.ActualThemeVariant == ThemeVariant.Dark;

    public static Color Accent(bool dark) => dark ? AccentBlueDark : AccentBlue;
    public static Color AccentForeground(bool dark) => dark ? AccentBlueForegroundDark : AccentBlue;
    public static Color Green(bool dark) => dark ? SystemGreenDark : SystemGreen;
    public static Color Red(bool dark) => dark ? SystemRedDark : SystemRed;
    public static Color Orange(bool dark) => dark ? SystemOrangeDark : SystemOrange;

    // Labels (Apple UIKit system label tokens, tuned for high legibility on smoked glass & solid cards)
    public static Color Label(bool dark) =>
        dark ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(255, 0, 0, 0);

    public static Color SecondaryLabel(bool dark) =>
        dark ? Color.FromArgb(182, 235, 238, 248) : Color.FromArgb(166, 52, 54, 62);

    public static Color TertiaryLabel(bool dark) =>
        dark ? Color.FromArgb(96, 235, 238, 248) : Color.FromArgb(90, 60, 60, 67);

    public static Color SectionHeaderOnGlass(bool dark) =>
        dark ? Color.FromArgb(232, 240, 245, 255) : Color.FromArgb(215, 24, 30, 42);

    // Solid surfaces (iOS 26/27 grouped card & well tokens with crisp architectural hairlines)
    public static Color SolidCard(bool dark) =>
        dark ? Color.FromRgb(28, 28, 32) : Colors.White;

    public static Color SolidCardBorder(bool dark) =>
        dark ? Color.FromArgb(30, 255, 255, 255) : Color.FromArgb(18, 0, 0, 0);

    public static Color SolidElevated(bool dark) =>
        dark ? Color.FromRgb(44, 44, 48) : Color.FromRgb(242, 242, 247);

    public static Color SolidWell(bool dark) =>
        dark ? Color.FromArgb(74, 120, 122, 134) : Color.FromArgb(28, 118, 118, 128);

    public static Color SolidWellBorder(bool dark) =>
        dark ? Color.FromArgb(32, 255, 255, 255) : Color.FromArgb(20, 0, 0, 0);

    public static Color RecessedGlassWell(bool dark) =>
        dark ? Color.FromArgb(68, 8, 12, 22) : Color.FromArgb(118, 255, 255, 255);

    public static Color RecessedGlassBorder(bool dark) =>
        dark ? Color.FromArgb(44, 255, 255, 255) : Color.FromArgb(165, 255, 255, 255);

    public static Color AlertNeutralCapsule(bool dark) =>
        dark ? Color.FromArgb(72, 120, 120, 128) : Color.FromArgb(42, 118, 118, 128);

    public static Color AlertNeutralCapsulePressed(bool dark) =>
        dark ? Color.FromArgb(100, 120, 120, 128) : Color.FromArgb(52, 118, 118, 128);

    public static Color SegmentedTrack(bool dark) =>
        dark ? Color.FromArgb(74, 118, 122, 136) : Color.FromArgb(34, 118, 118, 128);

    public static Color SegmentedRestingPill(bool dark) =>
        dark ? Color.FromArgb(94, 238, 242, 252) : Colors.White;

    public static Color SwitchInactiveTrack(bool dark) =>
        dark ? Color.FromArgb(88, 120, 120, 128) : Color.FromArgb(88, 120, 120, 128);

    public static Color SliderInactiveTrack(bool dark) =>
        dark ? Color.FromArgb(52, 255, 255, 255) : Color.FromArgb(36, 120, 120, 128);

    public static Color Divider(bool dark) =>
        dark ? Color.FromArgb(44, 255, 255, 255) : Color.FromArgb(24, 0, 0, 0);

    public static Color HoverOverlay(bool dark) =>
        dark ? Color.FromArgb(22, 255, 255, 255) : Color.FromArgb(12, 0, 0, 0);

    public static Color PressOverlay(bool dark) =>
        dark ? Color.FromArgb(38, 255, 255, 255) : Color.FromArgb(22, 0, 0, 0);

    public static Color ModalScrim(bool dark) =>
        dark ? Color.FromArgb(119, 0, 0, 0) : Color.FromArgb(53, 0, 0, 0);

    public static Color GrabHandle(bool dark) =>
        dark ? Color.FromArgb(95, 255, 255, 255) : Color.FromArgb(56, 0, 0, 0);

    public static Color ChromeGlassTint(bool dark) =>
        dark ? Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x87, 0xF8, 0xF8, 0xF8);

    public static Color OverlayGlassTint(bool dark) =>
        dark ? Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x87, 0xF8, 0xF8, 0xF8);

    /// <summary>
    /// Computes crisp black or white foreground based on relative WCAG luminance (threshold 0.55 matching iOS).
    /// </summary>
    public static Color ContrastForeground(Color background)
    {
        double lum = (0.2126 * background.R + 0.7152 * background.G + 0.0722 * background.B) / 255.0;
        return lum > 0.55 ? Color.FromRgb(18, 22, 30) : Colors.White;
    }

    public static Color TintedForeground(Color tint, bool dark)
    {
        if (!dark)
            return Color.FromRgb(tint.R, tint.G, tint.B);

        // Lift tinted accent 46% toward crisp white in Dark Mode so tinted glass pills read with luminous clarity.
        byte r = (byte)Math.Clamp(Math.Round(tint.R + (255 - tint.R) * 0.46), 0, 255);
        byte g = (byte)Math.Clamp(Math.Round(tint.G + (255 - tint.G) * 0.46), 0, 255);
        byte b = (byte)Math.Clamp(Math.Round(tint.B + (255 - tint.B) * 0.46), 0, 255);
        return Color.FromRgb(r, g, b);
    }

    public static Color WithAlpha(Color color, byte alpha) =>
        Color.FromArgb(alpha, color.R, color.G, color.B);

    /// <summary>
    /// Legacy helper preserved for <see cref="LiquidGlassContainer"/> opt-in <c>smin</c> merge mode.
    /// </summary>
    public static void ApplyChromeTheme(LiquidGlassSurface glass, bool dark, bool isOverlay = false)
    {
        glass.BlurRadius = isOverlay ? 24.0 : 14.0;
        glass.RefractionThickness = isOverlay ? 22.0 : 18.0;
        glass.RefractionDistance = isOverlay ? 0.045 : 0.04;
        glass.IndexOfRefraction = 1.24;
        glass.Dispersion = 2.0;
        glass.Tint = dark ? Color.FromArgb(95, 22, 24, 30) : Color.FromArgb(148, 250, 251, 255);
        glass.FresnelIntensity = dark ? 0.22 : 0.16;
        glass.GlareIntensity = dark ? 0.65 : 0.55;
        glass.DarkEdgeIntensity = dark ? 0.18 : 0.22;
        glass.ShadowIntensity = isOverlay ? (dark ? 0.30 : 0.14) : (dark ? 0.18 : 0.08);
        glass.ShadowExpand = isOverlay ? 24.0 : 12.0;
        glass.ShadowOffset = isOverlay ? new Vector(0, 10.0) : new Vector(0, 7.0);
    }

    public static Color ToastSemanticColor(GlassToastType type, bool dark) => type switch
    {
        GlassToastType.Success => Green(dark),
        GlassToastType.Error => Red(dark),
        GlassToastType.Warning => Orange(dark),
        GlassToastType.Info => Accent(dark),
        _ => Label(dark)
    };
}
