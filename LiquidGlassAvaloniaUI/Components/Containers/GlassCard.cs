using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Geometry;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 26/27 Liquid Glass container card supporting both live refractive glass
/// (<see cref="GlassSurfaceStyle.Glass"/>) and zero-shader Apple-native opaque solid fill
/// (<see cref="GlassSurfaceStyle.Solid"/>). Automatically propagates <see cref="GlassTheme.SurfaceStyleProperty"/>
/// to all descendant Liquid Glass controls.
/// </summary>
public class GlassCard : ContentControl
{
    public static readonly StyledProperty<GlassSurfaceStyle> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassCard, GlassSurfaceStyle>(
            nameof(SurfaceStyle),
            GlassSurfaceStyle.Glass);

    public static readonly StyledProperty<LiquidGlassPreset> PresetProperty =
        AvaloniaProperty.Register<GlassCard, LiquidGlassPreset>(
            nameof(Preset),
            LiquidGlassPreset.Regular);

    public static readonly StyledProperty<double> CornerSmoothingProperty =
        AvaloniaProperty.Register<GlassCard, double>(nameof(CornerSmoothing), 1.0);

    public static readonly StyledProperty<Color?> TintProperty =
        AvaloniaProperty.Register<GlassCard, Color?>(nameof(Tint), null);

    static GlassCard()
    {
        PaddingProperty.OverrideDefaultValue<GlassCard>(new Thickness(16));
        ClipToBoundsProperty.OverrideDefaultValue<GlassCard>(false);
        TemplateProperty.OverrideDefaultValue<GlassCard>(CreateDefaultTemplate());
    }

    private GlassChromeSurface? _glassSurface;
    private Border? _solidShadow;
    private Border? _solidSurface;
    private Panel? _contentClipHost;

    private (double W, double H, double R, double S) _clipKey;
    private Avalonia.Media.Geometry? _cachedClip;

    public GlassCard()
    {
        GlassTheme.SetSurfaceStyle(this, SurfaceStyle);
        ApplyCornerRadiusDefault();
    }

    public GlassSurfaceStyle SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    public LiquidGlassPreset Preset
    {
        get => GetValue(PresetProperty);
        set => SetValue(PresetProperty, value);
    }

    public double CornerSmoothing
    {
        get => GetValue(CornerSmoothingProperty);
        set => SetValue(CornerSmoothingProperty, value);
    }

    public Color? Tint
    {
        get => GetValue(TintProperty);
        set => SetValue(TintProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _glassSurface = e.NameScope.Find<GlassChromeSurface>("PART_GlassSurface");
        _solidShadow = e.NameScope.Find<Border>("PART_SolidShadow");
        _solidSurface = e.NameScope.Find<Border>("PART_SolidSurface");
        _contentClipHost = e.NameScope.Find<Panel>("PART_ContentClipHost");

        UpdateContentClip();
        UpdateVisualAppearance();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeVariantChanged;
        UpdateVisualAppearance();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => UpdateVisualAppearance();

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateContentClip();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SurfaceStyleProperty)
        {
            GlassTheme.SetSurfaceStyle(this, SurfaceStyle);
            ApplyCornerRadiusDefault();
            UpdateContentClip();
            UpdateVisualAppearance();
        }
        else if (change.Property == CornerRadiusProperty || change.Property == CornerSmoothingProperty)
        {
            UpdateContentClip();
            UpdateVisualAppearance();
        }
        else if (change.Property == PresetProperty || change.Property == TintProperty)
        {
            UpdateVisualAppearance();
        }
    }

    private void ApplyCornerRadiusDefault()
    {
        double defaultRadius = SurfaceStyle == GlassSurfaceStyle.Solid ? 26.0 : 24.0;
        SetValue(CornerRadiusProperty, new CornerRadius(defaultRadius), BindingPriority.Style);
    }

    private double ResolveEffectiveRadius(double width, double height)
    {
        var cr = CornerRadius;
        double raw = Math.Max(Math.Max(cr.TopLeft, cr.TopRight), Math.Max(cr.BottomLeft, cr.BottomRight));
        return ContinuousCornerMath.ClampRadius(width, height, raw);
    }

    private void UpdateContentClip()
    {
        double w = Bounds.Width;
        double h = Bounds.Height;
        if (w <= 0 || h <= 0)
            return;

        double r = ResolveEffectiveRadius(w, h);
        double s = Math.Clamp(CornerSmoothing, 0.0, 1.0);
        var key = (Math.Round(w, 2), Math.Round(h, 2), Math.Round(r, 2), Math.Round(s, 3));
        if (key != _clipKey || _cachedClip is null)
        {
            _clipKey = key;
            _cachedClip = ContinuousCornerMath.BuildClipGeometry(w, h, r, s);
        }

        if (_contentClipHost is not null)
            _contentClipHost.Clip = _cachedClip;
    }

    private void UpdateVisualAppearance()
    {
        bool dark = GlassPalette.IsDark(this);
        bool useGlass = SurfaceStyle == GlassSurfaceStyle.Glass;

        if (_glassSurface is not null)
        {
            _glassSurface.IsVisible = useGlass;
            if (useGlass)
            {
                _glassSurface.CornerRadius = CornerRadius;
                _glassSurface.CornerSmoothing = CornerSmoothing;
                _glassSurface.IsClearGlass = Preset == LiquidGlassPreset.Clear || Preset == LiquidGlassPreset.Lens;
                _glassSurface.IsOverlayPlatter = Preset == LiquidGlassPreset.Frosted || Preset == LiquidGlassPreset.Regular;
                _glassSurface.GlassTint = Tint ?? (Preset == LiquidGlassPreset.Dark && !dark
                    ? Color.FromArgb(0x9A, 0x1C, 0x1E, 0x24)
                    : null);
            }
        }

        if (_solidShadow is not null)
        {
            _solidShadow.IsVisible = !useGlass;
            if (!useGlass)
            {
                _solidShadow.CornerRadius = CornerRadius;
                _solidShadow.Background = new SolidColorBrush(GlassPalette.SolidCard(dark));
                _solidShadow.BoxShadow = new BoxShadows(new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = dark ? 6 : 3,
                    Blur = dark ? 18 : 14,
                    Spread = 0,
                    Color = dark ? Color.FromArgb(64, 0, 0, 0) : Color.FromArgb(14, 0, 0, 0)
                });
            }
        }

        if (_solidSurface is not null)
        {
            _solidSurface.IsVisible = !useGlass;
            if (!useGlass)
            {
                _solidSurface.CornerRadius = CornerRadius;
                _solidSurface.Background = new SolidColorBrush(GlassPalette.SolidCard(dark));
                _solidSurface.BorderThickness = new Thickness(1.0);
                _solidSurface.BorderBrush = new SolidColorBrush(GlassPalette.SolidCardBorder(dark));
            }
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassCard>((parent, scope) =>
        {
            var glass = new GlassChromeSurface
            {
                Name = "PART_GlassSurface",
                IsHitTestVisible = false,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var solidShadow = new Border
            {
                Name = "PART_SolidShadow",
                Margin = new Thickness(0.5),
                IsHitTestVisible = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var solidSurface = new Border
            {
                Name = "PART_SolidSurface",
                IsHitTestVisible = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var presenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(ContentProperty),
                [!ContentPresenter.ContentTemplateProperty] = new TemplateBinding(ContentTemplateProperty),
                [!ContentPresenter.PaddingProperty] = new TemplateBinding(PaddingProperty),
                [!ContentPresenter.HorizontalContentAlignmentProperty] = new TemplateBinding(HorizontalContentAlignmentProperty),
                [!ContentPresenter.VerticalContentAlignmentProperty] = new TemplateBinding(VerticalContentAlignmentProperty)
            }.RegisterInNameScope(scope);

            var contentClipHost = new Panel
            {
                Name = "PART_ContentClipHost",
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { presenter }
            }.RegisterInNameScope(scope);

            return new Grid
            {
                ClipToBounds = false,
                Children = { glass, solidShadow, solidSurface, contentClipHost }
            };
        });
}
