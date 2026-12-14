using Avalonia;
using Avalonia.Media;

namespace LiquidGlassAvaloniaUI.Rendering;

/// <summary>
/// Immutable render-thread parameter bundle for the physical Liquid Glass pipeline.
/// Defaults are calibrated 1:1 to iyinchao/liquid-glass-studio's optical model.
/// </summary>
public readonly record struct LiquidGlassRenderParams(
    float BlurRadius,
    bool BlurEdge,
    float RefractionThickness,
    float RefractionDistance,
    float IndexOfRefraction,
    float Dispersion,
    Color Tint,
    float FresnelIntensity,
    float FresnelRange,
    float FresnelHardness,
    float GlareAngleDegrees,
    float GlareIntensity,
    float GlareRange,
    float GlareHardness,
    float GlareConvergence,
    float GlareOppositeIntensity,
    float DarkEdgeIntensity,
    float DarkEdgeWidth,
    float DarkEdgeRange,
    float DarkEdgeFade,
    float DarkEdgeSoftness,
    float DarkEdgeLighting,
    float ShadowIntensity,
    float ShadowExpand,
    Vector ShadowOffset,
    Color ShadowColor)
{
    /// <summary>
    /// Resolves the built-in optical parameters for a <see cref="LiquidGlassPreset"/>.
    /// </summary>
    public static LiquidGlassRenderParams ForPreset(LiquidGlassPreset preset) => preset switch
    {
        LiquidGlassPreset.Clear => Clear,
        LiquidGlassPreset.Regular => Regular,
        LiquidGlassPreset.Frosted => Frosted,
        LiquidGlassPreset.Dark => Dark,
        LiquidGlassPreset.Lens => Lens,
        LiquidGlassPreset.Subtle => Subtle,
        _ => Clear
    };

    /// <summary>
    /// Exact default calibration matching iyinchao/liquid-glass-studio (Clear Apple Liquid Glass).
    /// </summary>
    public static LiquidGlassRenderParams Clear { get; } = new(
        BlurRadius: 1.0f,
        BlurEdge: true,
        RefractionThickness: 20.0f,
        RefractionDistance: 0.05f,
        IndexOfRefraction: 1.40f,
        Dispersion: 7.0f,
        Tint: Color.FromArgb(0, 255, 255, 255),
        FresnelIntensity: 0.20f,
        FresnelRange: 30.0f,
        FresnelHardness: 0.20f,
        GlareAngleDegrees: -45.0f,
        GlareIntensity: 0.90f,
        GlareRange: 30.0f,
        GlareHardness: 0.20f,
        GlareConvergence: 0.50f,
        GlareOppositeIntensity: 0.80f,
        DarkEdgeIntensity: 0.60f,
        DarkEdgeWidth: 1.0f,
        DarkEdgeRange: 0.75f,
        DarkEdgeFade: 0.67f,
        DarkEdgeSoftness: 0.0f,
        DarkEdgeLighting: 0.25f,
        ShadowIntensity: 0.15f,
        ShadowExpand: 25.0f,
        ShadowOffset: new Vector(0.0, 10.0),
        ShadowColor: Colors.Black);

    /// <summary>
    /// Balanced translucent Liquid Glass suited for cards, controls, and bars over varied wallpapers.
    /// </summary>
    public static LiquidGlassRenderParams Regular { get; } = Clear with
    {
        BlurRadius = 10.0f,
        RefractionThickness = 22.0f,
        RefractionDistance = 0.045f,
        IndexOfRefraction = 1.42f,
        Dispersion = 5.5f,
        Tint = Color.FromArgb(24, 255, 255, 255),
        FresnelIntensity = 0.24f,
        GlareIntensity = 0.88f,
        DarkEdgeIntensity = 0.50f
    };

    /// <summary>
    /// Silky frosted Liquid Glass (high blur with razor-sharp specular bevel and dark-edge separation).
    /// </summary>
    public static LiquidGlassRenderParams Frosted { get; } = Clear with
    {
        BlurRadius = 24.0f,
        RefractionThickness = 22.0f,
        RefractionDistance = 0.05f,
        IndexOfRefraction = 1.40f,
        Dispersion = 7.0f,
        Tint = Color.FromArgb(32, 255, 255, 255),
        FresnelIntensity = 0.25f,
        GlareIntensity = 0.95f,
        DarkEdgeIntensity = 0.60f,
        ShadowIntensity = 0.20f
    };

    /// <summary>
    /// Smoked dark-mode Liquid Glass with crisp specular rim.
    /// </summary>
    public static LiquidGlassRenderParams Dark { get; } = Clear with
    {
        BlurRadius = 18.0f,
        RefractionThickness = 22.0f,
        RefractionDistance = 0.045f,
        IndexOfRefraction = 1.42f,
        Dispersion = 5.5f,
        Tint = Color.FromArgb(96, 16, 20, 28),
        FresnelIntensity = 0.22f,
        GlareIntensity = 0.78f,
        DarkEdgeIntensity = 0.35f,
        ShadowIntensity = 0.28f
    };

    /// <summary>
    /// High-refraction optical lens with sharp unblurred edge meniscus (BlurEdge = false).
    /// </summary>
    public static LiquidGlassRenderParams Lens { get; } = Clear with
    {
        BlurRadius = 6.0f,
        BlurEdge = false,
        RefractionThickness = 28.0f,
        RefractionDistance = 0.07f,
        IndexOfRefraction = 1.50f,
        Dispersion = 11.0f,
        FresnelIntensity = 0.30f,
        GlareIntensity = 0.95f,
        DarkEdgeIntensity = 0.55f
    };

    /// <summary>
    /// Subtle low-distortion glass for dense toolbars, inspectors, and sidebars.
    /// </summary>
    public static LiquidGlassRenderParams Subtle { get; } = Clear with
    {
        BlurRadius = 16.0f,
        RefractionThickness = 14.0f,
        RefractionDistance = 0.025f,
        IndexOfRefraction = 1.28f,
        Dispersion = 3.0f,
        Tint = Color.FromArgb(26, 255, 255, 255),
        FresnelIntensity = 0.16f,
        GlareIntensity = 0.65f,
        DarkEdgeIntensity = 0.40f,
        ShadowIntensity = 0.12f,
        ShadowExpand = 18.0f,
        ShadowOffset = new Vector(0.0, 6.0)
    };
}
