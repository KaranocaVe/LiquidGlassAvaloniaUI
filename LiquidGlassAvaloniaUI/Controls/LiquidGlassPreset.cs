using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Curated material presets for <see cref="LiquidGlassSurface"/> and <see cref="LiquidGlassContainer"/>.
/// Individual properties explicitly set on a control override the selected preset cleanly.
/// </summary>
public enum LiquidGlassPreset
{
    /// <summary>Crystal-clear Apple Liquid Glass calibrated 1:1 to liquid-glass-studio defaults (BlurRadius = 1).</summary>
    Clear,

    /// <summary>Balanced translucent Liquid Glass suited for cards, pills, and navigation controls.</summary>
    Regular,

    /// <summary>Silky frosted Liquid Glass with high blur, crisp specular bevel, and dark-edge separation.</summary>
    Frosted,

    /// <summary>Smoked dark-mode Liquid Glass.</summary>
    Dark,

    /// <summary>High-refraction optical magnifier lens with sharp unblurred edge meniscus (BlurEdge = false).</summary>
    Lens,

    /// <summary>Subtle low-distortion glass for dense toolbars, inspectors, and sidebars.</summary>
    Subtle
}

internal static class LiquidGlassPresetResolver
{
    public static LiquidGlassRenderParams Resolve(LiquidGlassPreset preset) =>
        LiquidGlassRenderParams.ForPreset(preset);
}
