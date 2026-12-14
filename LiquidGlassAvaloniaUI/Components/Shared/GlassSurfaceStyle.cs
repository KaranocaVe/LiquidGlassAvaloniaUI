using Avalonia;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Controls whether a Liquid Glass component renders with refractive glass optics or an opaque
/// Apple-native solid fill (zero shader cost, recommended for scrolling grouped list cards).
/// </summary>
public enum GlassSurfaceStyle
{
    /// <summary>Live refractive/frosted Liquid Glass surface.</summary>
    Glass,

    /// <summary>Opaque iOS 26/27 native solid surface (zero shader overhead; lifted touch lenses remain refractive glass).</summary>
    Solid
}

/// <summary>
/// Visual treatment variants for <see cref="GlassButton"/>.
/// </summary>
public enum GlassButtonStyle
{
    /// <summary>Standard translucent Liquid Glass (or recessed solid fill inside a solid container).</summary>
    Regular,

    /// <summary>High-emphasis accent-tinted Liquid Glass with automatic luminance-contrasted foreground.</summary>
    Prominent,

    /// <summary>Subtly tinted translucent glass using <c>AccentColor</c>.</summary>
    Tinted,

    /// <summary>Crystal-clear low-blur glass ideal over vivid photography or video.</summary>
    Clear,

    /// <summary>Borderless/transparent glass shell showing highlight &amp; spring feedback on hover/press.</summary>
    Transparent
}

/// <summary>
/// Apple HIG sizing presets for <see cref="GlassButton"/> and <see cref="GlassIconButton"/>.
/// </summary>
public enum GlassButtonSize
{
    Small,
    Medium,
    Large
}

/// <summary>
/// Shape styles for <see cref="GlassIconButton"/>.
/// </summary>
public enum GlassIconButtonShape
{
    Circle,
    RoundedSquare
}

/// <summary>
/// Semantic severity styles for <see cref="GlassToast"/>.
/// </summary>
public enum GlassToastType
{
    Neutral,
    Info,
    Success,
    Warning,
    Error
}

/// <summary>
/// Visual styles for <see cref="GlassProgressIndicator"/>.
/// </summary>
public enum GlassProgressVariant
{
    Linear,
    Circular
}

/// <summary>
/// Placement options for <see cref="GlassToast"/> and <see cref="GlassPopover"/>.
/// </summary>
public enum GlassPlacement
{
    Top,
    Bottom,
    Left,
    Right
}

/// <summary>
/// Detent presets for <see cref="GlassSheet"/>.
/// </summary>
public enum GlassSheetDetent
{
    Fitted,
    Medium,
    Large
}

/// <summary>
/// Attached inheritable properties for configuring Liquid Glass component trees cleanly in XAML.
/// Setting <c>glass:GlassTheme.SurfaceStyle="Solid"</c> on a card or section automatically propagates
/// solid well styling to descendant inputs, buttons, and tiles while keeping lifted touch lenses refractive.
/// </summary>
public sealed class GlassTheme : AvaloniaObject
{
    public static readonly AttachedProperty<GlassSurfaceStyle> SurfaceStyleProperty =
        AvaloniaProperty.RegisterAttached<GlassTheme, AvaloniaObject, GlassSurfaceStyle>(
            "SurfaceStyle",
            GlassSurfaceStyle.Glass,
            inherits: true);

    public static GlassSurfaceStyle GetSurfaceStyle(AvaloniaObject element) =>
        element.GetValue(SurfaceStyleProperty);

    public static void SetSurfaceStyle(AvaloniaObject element, GlassSurfaceStyle value) =>
        element.SetValue(SurfaceStyleProperty, value);
}
