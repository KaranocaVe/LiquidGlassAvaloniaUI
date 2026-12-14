using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Shared optical, lighting, dark-edge, and shadow properties for <see cref="LiquidGlassSurface"/>
/// and <see cref="LiquidGlassContainer"/>.
/// </summary>
public abstract class LiquidGlassControlBase : ContentControl
{
    public static readonly StyledProperty<LiquidGlassPreset> PresetProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, LiquidGlassPreset>(
            nameof(Preset),
            LiquidGlassPreset.Clear);

    // --- Material & Refraction ---

    public static readonly StyledProperty<double> BlurRadiusProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(BlurRadius),
            LiquidGlassRenderParams.Clear.BlurRadius);

    public static readonly StyledProperty<bool> BlurEdgeProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, bool>(
            nameof(BlurEdge),
            LiquidGlassRenderParams.Clear.BlurEdge);

    public static readonly StyledProperty<double> RefractionThicknessProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(RefractionThickness),
            LiquidGlassRenderParams.Clear.RefractionThickness);

    public static readonly StyledProperty<double> RefractionDistanceProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(RefractionDistance),
            LiquidGlassRenderParams.Clear.RefractionDistance);

    public static readonly StyledProperty<double> IndexOfRefractionProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(IndexOfRefraction),
            LiquidGlassRenderParams.Clear.IndexOfRefraction);

    public static readonly StyledProperty<double> DispersionProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(Dispersion),
            LiquidGlassRenderParams.Clear.Dispersion);

    public static readonly StyledProperty<Color> TintProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, Color>(
            nameof(Tint),
            LiquidGlassRenderParams.Clear.Tint);

    // --- Fresnel Reflection ---

    public static readonly StyledProperty<double> FresnelIntensityProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(FresnelIntensity),
            LiquidGlassRenderParams.Clear.FresnelIntensity);

    public static readonly StyledProperty<double> FresnelRangeProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(FresnelRange),
            LiquidGlassRenderParams.Clear.FresnelRange);

    public static readonly StyledProperty<double> FresnelHardnessProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(FresnelHardness),
            LiquidGlassRenderParams.Clear.FresnelHardness);

    // --- Directional Glare (CIE LCH) ---

    public static readonly StyledProperty<double> GlareAngleProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(GlareAngle),
            LiquidGlassRenderParams.Clear.GlareAngleDegrees);

    public static readonly StyledProperty<double> GlareIntensityProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(GlareIntensity),
            LiquidGlassRenderParams.Clear.GlareIntensity);

    public static readonly StyledProperty<double> GlareRangeProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(GlareRange),
            LiquidGlassRenderParams.Clear.GlareRange);

    public static readonly StyledProperty<double> GlareHardnessProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(GlareHardness),
            LiquidGlassRenderParams.Clear.GlareHardness);

    public static readonly StyledProperty<double> GlareConvergenceProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(GlareConvergence),
            LiquidGlassRenderParams.Clear.GlareConvergence);

    public static readonly StyledProperty<double> GlareOppositeIntensityProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(GlareOppositeIntensity),
            LiquidGlassRenderParams.Clear.GlareOppositeIntensity);

    // --- Dark Edge Rim ---

    public static readonly StyledProperty<double> DarkEdgeIntensityProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(DarkEdgeIntensity),
            LiquidGlassRenderParams.Clear.DarkEdgeIntensity);

    public static readonly StyledProperty<double> DarkEdgeWidthProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(DarkEdgeWidth),
            LiquidGlassRenderParams.Clear.DarkEdgeWidth);

    public static readonly StyledProperty<double> DarkEdgeRangeProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(DarkEdgeRange),
            LiquidGlassRenderParams.Clear.DarkEdgeRange);

    public static readonly StyledProperty<double> DarkEdgeFadeProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(DarkEdgeFade),
            LiquidGlassRenderParams.Clear.DarkEdgeFade);

    public static readonly StyledProperty<double> DarkEdgeSoftnessProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(DarkEdgeSoftness),
            LiquidGlassRenderParams.Clear.DarkEdgeSoftness);

    public static readonly StyledProperty<double> DarkEdgeLightingProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(DarkEdgeLighting),
            LiquidGlassRenderParams.Clear.DarkEdgeLighting);

    // --- Cast Shadow ---

    public static readonly StyledProperty<double> ShadowIntensityProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(ShadowIntensity),
            LiquidGlassRenderParams.Clear.ShadowIntensity);

    public static readonly StyledProperty<double> ShadowExpandProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, double>(
            nameof(ShadowExpand),
            LiquidGlassRenderParams.Clear.ShadowExpand);

    public static readonly StyledProperty<Vector> ShadowOffsetProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, Vector>(
            nameof(ShadowOffset),
            LiquidGlassRenderParams.Clear.ShadowOffset);

    public static readonly StyledProperty<Color> ShadowColorProperty =
        AvaloniaProperty.Register<LiquidGlassControlBase, Color>(
            nameof(ShadowColor),
            LiquidGlassRenderParams.Clear.ShadowColor);

    static LiquidGlassControlBase()
    {
        ClipToBoundsProperty.OverrideDefaultValue<LiquidGlassControlBase>(false);
    }

    public LiquidGlassPreset Preset
    {
        get => GetValue(PresetProperty);
        set => SetValue(PresetProperty, value);
    }

    /// <summary>Backdrop blur radius in DIPs (0..200). Studio default: 1.</summary>
    public double BlurRadius
    {
        get => GetValue(BlurRadiusProperty);
        set => SetValue(BlurRadiusProperty, value);
    }

    /// <summary>When false, the refraction rim smoothly blends from sharp backdrop at the outer edge to blurred interior.</summary>
    public bool BlurEdge
    {
        get => GetValue(BlurEdgeProperty);
        set => SetValue(BlurEdgeProperty, value);
    }

    /// <summary>Depth of the curved refractive bevel band in DIPs (0..80). Studio default: 20.</summary>
    public double RefractionThickness
    {
        get => GetValue(RefractionThicknessProperty);
        set => SetValue(RefractionThicknessProperty, value);
    }

    /// <summary>Normalized refraction displacement strength (0..0.2). Studio default: 0.05.</summary>
    public double RefractionDistance
    {
        get => GetValue(RefractionDistanceProperty);
        set => SetValue(RefractionDistanceProperty, value);
    }

    /// <summary>Optical index of refraction (IOR, 1.0..4.0). Studio default: 1.40.</summary>
    public double IndexOfRefraction
    {
        get => GetValue(IndexOfRefractionProperty);
        set => SetValue(IndexOfRefractionProperty, value);
    }

    /// <summary>RGB chromatic dispersion gain (0..50). Studio default: 7.</summary>
    public double Dispersion
    {
        get => GetValue(DispersionProperty);
        set => SetValue(DispersionProperty, value);
    }

    /// <summary>Optional glass body tint color (alpha controls tint strength).</summary>
    public Color Tint
    {
        get => GetValue(TintProperty);
        set => SetValue(TintProperty, value);
    }

    public double FresnelIntensity
    {
        get => GetValue(FresnelIntensityProperty);
        set => SetValue(FresnelIntensityProperty, value);
    }

    public double FresnelRange
    {
        get => GetValue(FresnelRangeProperty);
        set => SetValue(FresnelRangeProperty, value);
    }

    public double FresnelHardness
    {
        get => GetValue(FresnelHardnessProperty);
        set => SetValue(FresnelHardnessProperty, value);
    }

    /// <summary>Glare light direction in degrees (-180..180). Default: -45 (top-left / bottom-right specular).</summary>
    public double GlareAngle
    {
        get => GetValue(GlareAngleProperty);
        set => SetValue(GlareAngleProperty, value);
    }

    public double GlareIntensity
    {
        get => GetValue(GlareIntensityProperty);
        set => SetValue(GlareIntensityProperty, value);
    }

    public double GlareRange
    {
        get => GetValue(GlareRangeProperty);
        set => SetValue(GlareRangeProperty, value);
    }

    public double GlareHardness
    {
        get => GetValue(GlareHardnessProperty);
        set => SetValue(GlareHardnessProperty, value);
    }

    public double GlareConvergence
    {
        get => GetValue(GlareConvergenceProperty);
        set => SetValue(GlareConvergenceProperty, value);
    }

    public double GlareOppositeIntensity
    {
        get => GetValue(GlareOppositeIntensityProperty);
        set => SetValue(GlareOppositeIntensityProperty, value);
    }

    public double DarkEdgeIntensity
    {
        get => GetValue(DarkEdgeIntensityProperty);
        set => SetValue(DarkEdgeIntensityProperty, value);
    }

    public double DarkEdgeWidth
    {
        get => GetValue(DarkEdgeWidthProperty);
        set => SetValue(DarkEdgeWidthProperty, value);
    }

    public double DarkEdgeRange
    {
        get => GetValue(DarkEdgeRangeProperty);
        set => SetValue(DarkEdgeRangeProperty, value);
    }

    public double DarkEdgeFade
    {
        get => GetValue(DarkEdgeFadeProperty);
        set => SetValue(DarkEdgeFadeProperty, value);
    }

    public double DarkEdgeSoftness
    {
        get => GetValue(DarkEdgeSoftnessProperty);
        set => SetValue(DarkEdgeSoftnessProperty, value);
    }

    public double DarkEdgeLighting
    {
        get => GetValue(DarkEdgeLightingProperty);
        set => SetValue(DarkEdgeLightingProperty, value);
    }

    public double ShadowIntensity
    {
        get => GetValue(ShadowIntensityProperty);
        set => SetValue(ShadowIntensityProperty, value);
    }

    public double ShadowExpand
    {
        get => GetValue(ShadowExpandProperty);
        set => SetValue(ShadowExpandProperty, value);
    }

    public Vector ShadowOffset
    {
        get => GetValue(ShadowOffsetProperty);
        set => SetValue(ShadowOffsetProperty, value);
    }

    public Color ShadowColor
    {
        get => GetValue(ShadowColorProperty);
        set => SetValue(ShadowColorProperty, value);
    }

    /// <summary>
    /// Resolves effective optical parameters: starts from <see cref="Preset"/> and applies
    /// any property explicitly set on this control (via local value, style, or binding).
    /// </summary>
    internal LiquidGlassRenderParams ResolveRenderParams()
    {
        var p = LiquidGlassPresetResolver.Resolve(Preset);

        return new LiquidGlassRenderParams(
            BlurRadius: IsSet(BlurRadiusProperty) ? (float)Math.Clamp(BlurRadius, 0.0, 200.0) : p.BlurRadius,
            BlurEdge: IsSet(BlurEdgeProperty) ? BlurEdge : p.BlurEdge,
            RefractionThickness: IsSet(RefractionThicknessProperty) ? (float)Math.Clamp(RefractionThickness, 0.0, 200.0) : p.RefractionThickness,
            RefractionDistance: IsSet(RefractionDistanceProperty) ? (float)Math.Clamp(RefractionDistance, 0.0, 0.5) : p.RefractionDistance,
            IndexOfRefraction: IsSet(IndexOfRefractionProperty) ? (float)Math.Clamp(IndexOfRefraction, 1.001, 4.0) : p.IndexOfRefraction,
            Dispersion: IsSet(DispersionProperty) ? (float)Math.Clamp(Dispersion, 0.0, 50.0) : p.Dispersion,
            Tint: IsSet(TintProperty) ? Tint : p.Tint,
            FresnelIntensity: IsSet(FresnelIntensityProperty) ? (float)Math.Clamp(FresnelIntensity, 0.0, 1.5) : p.FresnelIntensity,
            FresnelRange: IsSet(FresnelRangeProperty) ? (float)Math.Clamp(FresnelRange, 0.1, 200.0) : p.FresnelRange,
            FresnelHardness: IsSet(FresnelHardnessProperty) ? (float)Math.Clamp(FresnelHardness, 0.0, 1.0) : p.FresnelHardness,
            GlareAngleDegrees: IsSet(GlareAngleProperty) ? (float)GlareAngle : p.GlareAngleDegrees,
            GlareIntensity: IsSet(GlareIntensityProperty) ? (float)Math.Clamp(GlareIntensity, 0.0, 2.0) : p.GlareIntensity,
            GlareRange: IsSet(GlareRangeProperty) ? (float)Math.Clamp(GlareRange, 0.1, 200.0) : p.GlareRange,
            GlareHardness: IsSet(GlareHardnessProperty) ? (float)Math.Clamp(GlareHardness, 0.0, 1.0) : p.GlareHardness,
            GlareConvergence: IsSet(GlareConvergenceProperty) ? (float)Math.Clamp(GlareConvergence, 0.0, 1.0) : p.GlareConvergence,
            GlareOppositeIntensity: IsSet(GlareOppositeIntensityProperty) ? (float)Math.Clamp(GlareOppositeIntensity, 0.0, 1.5) : p.GlareOppositeIntensity,
            DarkEdgeIntensity: IsSet(DarkEdgeIntensityProperty) ? (float)Math.Clamp(DarkEdgeIntensity, 0.0, 1.0) : p.DarkEdgeIntensity,
            DarkEdgeWidth: IsSet(DarkEdgeWidthProperty) ? (float)Math.Clamp(DarkEdgeWidth, 0.0, 20.0) : p.DarkEdgeWidth,
            DarkEdgeRange: IsSet(DarkEdgeRangeProperty) ? (float)Math.Clamp(DarkEdgeRange, 0.0, 1.0) : p.DarkEdgeRange,
            DarkEdgeFade: IsSet(DarkEdgeFadeProperty) ? (float)Math.Clamp(DarkEdgeFade, 0.0, 1.0) : p.DarkEdgeFade,
            DarkEdgeSoftness: IsSet(DarkEdgeSoftnessProperty) ? (float)Math.Clamp(DarkEdgeSoftness, 0.0, 10.0) : p.DarkEdgeSoftness,
            DarkEdgeLighting: IsSet(DarkEdgeLightingProperty) ? (float)Math.Clamp(DarkEdgeLighting, 0.0, 1.0) : p.DarkEdgeLighting,
            ShadowIntensity: IsSet(ShadowIntensityProperty) ? (float)Math.Clamp(ShadowIntensity, 0.0, 1.5) : p.ShadowIntensity,
            ShadowExpand: IsSet(ShadowExpandProperty) ? (float)Math.Clamp(ShadowExpand, 0.0, 150.0) : p.ShadowExpand,
            ShadowOffset: IsSet(ShadowOffsetProperty) ? ShadowOffset : p.ShadowOffset,
            ShadowColor: IsSet(ShadowColorProperty) ? ShadowColor : p.ShadowColor);
    }

    protected static bool IsOpticalProperty(AvaloniaProperty property) =>
        property == PresetProperty
        || property == BlurRadiusProperty
        || property == BlurEdgeProperty
        || property == RefractionThicknessProperty
        || property == RefractionDistanceProperty
        || property == IndexOfRefractionProperty
        || property == DispersionProperty
        || property == TintProperty
        || property == FresnelIntensityProperty
        || property == FresnelRangeProperty
        || property == FresnelHardnessProperty
        || property == GlareAngleProperty
        || property == GlareIntensityProperty
        || property == GlareRangeProperty
        || property == GlareHardnessProperty
        || property == GlareConvergenceProperty
        || property == GlareOppositeIntensityProperty
        || property == DarkEdgeIntensityProperty
        || property == DarkEdgeWidthProperty
        || property == DarkEdgeRangeProperty
        || property == DarkEdgeFadeProperty
        || property == DarkEdgeSoftnessProperty
        || property == DarkEdgeLightingProperty
        || property == ShadowIntensityProperty
        || property == ShadowExpandProperty
        || property == ShadowOffsetProperty
        || property == ShadowColorProperty;

    protected abstract void InvalidateGlassLayers();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (IsOpticalProperty(change.Property))
            InvalidateGlassLayers();
    }
}
