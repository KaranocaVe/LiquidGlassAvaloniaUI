using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Geometry;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 27 <c>UIGlassEffect</c> CoreAnimation frosted chrome surface used by the
/// Liquid Glass UI Component Suite (buttons, bars, dialogs, menus, sheets, popovers).
/// Preserves the v2 core <see cref="LiquidGlassSurface"/> untouched for studio optical lenses.
/// </summary>
public class GlassChromeSurface : ContentControl
{
    public static readonly StyledProperty<double> CornerSmoothingProperty =
        AvaloniaProperty.Register<GlassChromeSurface, double>(nameof(CornerSmoothing), 1.0);

    public static readonly StyledProperty<Color?> GlassTintProperty =
        AvaloniaProperty.Register<GlassChromeSurface, Color?>(nameof(GlassTint), null);

    public static readonly StyledProperty<bool> IsProminentProperty =
        AvaloniaProperty.Register<GlassChromeSurface, bool>(nameof(IsProminent), false);

    public static readonly StyledProperty<bool> IsClearGlassProperty =
        AvaloniaProperty.Register<GlassChromeSurface, bool>(nameof(IsClearGlass), false);

    public static readonly StyledProperty<bool> IsOverlayPlatterProperty =
        AvaloniaProperty.Register<GlassChromeSurface, bool>(nameof(IsOverlayPlatter), false);

    public static readonly StyledProperty<bool> IsInteractiveProperty =
        AvaloniaProperty.Register<GlassChromeSurface, bool>(nameof(IsInteractive), false);

    static GlassChromeSurface()
    {
        CornerRadiusProperty.OverrideDefaultValue<GlassChromeSurface>(new CornerRadius(22));
        TemplateProperty.OverrideDefaultValue<GlassChromeSurface>(CreateDefaultTemplate());
    }

    private readonly LiquidGlassBlurEngine _blurEngine = new();

    private ShadowHostControl? _shadowHost;
    private ChromeOpticalHost? _opticalHost;
    private Panel? _contentClipHost;

    private (double W, double H, double R, double S) _geomKey;
    private LiquidGlassShapeDescriptor _cachedShape;
    private Avalonia.Media.Geometry? _cachedClip;

    private float _touchX;
    private float _touchY;
    private float _touchIntensity;

    public GlassChromeSurface()
    {
        ClipToBounds = false;
        AddHandler(PointerPressedEvent, OnPointerPressedGlint, RoutingStrategies.Tunnel, true);
        AddHandler(PointerMovedEvent, OnPointerMovedGlint, RoutingStrategies.Tunnel, true);
        AddHandler(PointerReleasedEvent, OnPointerReleasedGlint, RoutingStrategies.Tunnel, true);
        AddHandler(PointerExitedEvent, OnPointerExitedGlint, RoutingStrategies.Tunnel, true);
    }

    public double CornerSmoothing
    {
        get => GetValue(CornerSmoothingProperty);
        set => SetValue(CornerSmoothingProperty, value);
    }

    public Color? GlassTint
    {
        get => GetValue(GlassTintProperty);
        set => SetValue(GlassTintProperty, value);
    }

    public bool IsProminent
    {
        get => GetValue(IsProminentProperty);
        set => SetValue(IsProminentProperty, value);
    }

    public bool IsClearGlass
    {
        get => GetValue(IsClearGlassProperty);
        set => SetValue(IsClearGlassProperty, value);
    }

    public bool IsOverlayPlatter
    {
        get => GetValue(IsOverlayPlatterProperty);
        set => SetValue(IsOverlayPlatterProperty, value);
    }

    public bool IsInteractive
    {
        get => GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _shadowHost = e.NameScope.Find<ShadowHostControl>("PART_ShadowHost");
        _opticalHost = e.NameScope.Find<ChromeOpticalHost>("PART_OpticalHost");
        _contentClipHost = e.NameScope.Find<Panel>("PART_ContentClipHost");

        if (_shadowHost is not null) _shadowHost.Owner = this;
        if (_opticalHost is not null) _opticalHost.Owner = this;

        UpdateContentClip();
        InvalidateLayers();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeVariantChanged;
        InvalidateLayers();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        _blurEngine.Dispose();
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => InvalidateLayers();

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateContentClip();
        InvalidateLayers();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == CornerRadiusProperty || change.Property == CornerSmoothingProperty)
        {
            UpdateContentClip();
            InvalidateLayers();
        }
        else if (change.Property == GlassTintProperty
              || change.Property == IsProminentProperty
              || change.Property == IsClearGlassProperty
              || change.Property == IsOverlayPlatterProperty)
        {
            InvalidateLayers();
        }
    }

    private void OnPointerPressedGlint(object? sender, PointerPressedEventArgs e)
    {
        if (!IsInteractive) return;
        var pt = e.GetPosition(this);
        _touchX = (float)pt.X;
        _touchY = (float)pt.Y;
        _touchIntensity = 0.85f;
        InvalidateLayers();
    }

    private void OnPointerMovedGlint(object? sender, PointerEventArgs e)
    {
        if (!IsInteractive || _touchIntensity <= 0.01f) return;
        var pt = e.GetPosition(this);
        _touchX = (float)pt.X;
        _touchY = (float)pt.Y;
        InvalidateLayers();
    }

    private void OnPointerReleasedGlint(object? sender, PointerReleasedEventArgs e)
    {
        if (_touchIntensity <= 0.01f) return;
        _touchIntensity = 0f;
        InvalidateLayers();
    }

    private void OnPointerExitedGlint(object? sender, PointerEventArgs e)
    {
        if (_touchIntensity <= 0.01f) return;
        _touchIntensity = 0f;
        InvalidateLayers();
    }

    private void InvalidateLayers()
    {
        _shadowHost?.InvalidateVisual();
        _opticalHost?.InvalidateVisual();
    }

    private double ResolveEffectiveRadius(double width, double height)
    {
        var cr = CornerRadius;
        double raw = Math.Max(Math.Max(cr.TopLeft, cr.TopRight), Math.Max(cr.BottomLeft, cr.BottomRight));
        return ContinuousCornerMath.ClampRadius(width, height, raw);
    }

    private void EnsureGeometryCache(double width, double height)
    {
        double radius = ResolveEffectiveRadius(width, height);
        // Apple SwiftUI Capsule() uses pure semicircular endcaps (smoothing = 0) when radius hits half the short side;
        // RoundedRectangle(..., style: .continuous) uses true G² squircle smoothing.
        bool isFullCapsule = radius >= Math.Min(width, height) * 0.5 - 0.25;
        double smoothing = isFullCapsule ? 0.0 : Math.Clamp(CornerSmoothing, 0.0, 1.0);
        var key = (Math.Round(width, 2), Math.Round(height, 2), Math.Round(radius, 2), Math.Round(smoothing, 3));
        if (key == _geomKey && _cachedClip is not null)
            return;

        _geomKey = key;
        _cachedShape = LiquidGlassShapeDescriptor.Create(width * 0.5, height * 0.5, width, height, radius, smoothing);
        _cachedClip = ContinuousCornerMath.BuildClipGeometry(width, height, radius, smoothing);
    }

    private void UpdateContentClip()
    {
        if (_contentClipHost is null || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        EnsureGeometryCache(Bounds.Width, Bounds.Height);
        _contentClipHost.Clip = _cachedClip;
    }

    private LiquidGlassChromeParams ResolveParams(Size size)
    {
        bool isDark = GlassPalette.IsDark(this);
        double shortestSide = Math.Min(size.Width, size.Height);
        return LiquidGlassChromeParams.Resolve(
            isDark,
            shortestSide,
            GlassTint,
            IsProminent,
            IsClearGlass,
            IsOverlayPlatter,
            _touchX,
            _touchY,
            _touchIntensity);
    }

    internal void RenderShadow(DrawingContext context, Size size)
    {
        if (size.Width <= 0 || size.Height <= 0)
            return;

        var p = ResolveParams(size);
        if (p.ShadowAlpha <= 0.001f || p.ShadowSigmaDip <= 0.01f)
            return;

        EnsureGeometryCache(size.Width, size.Height);
        double pad = p.ShadowSigmaDip * 3.5 + Math.Abs(p.ShadowOffsetY) + 4.0;
        var shadowBounds = new Rect(-pad, -pad, size.Width + pad * 2.0, size.Height + pad * 2.0);
        context.Custom(new LiquidGlassChromeShadowOperation(
            shadowBounds,
            size,
            _cachedShape,
            p.ShadowAlpha,
            p.ShadowSigmaDip,
            p.ShadowOffsetY));
    }

    internal void RenderOptical(DrawingContext context, Size size)
    {
        if (size.Width <= 0 || size.Height <= 0)
            return;

        EnsureGeometryCache(size.Width, size.Height);
        var p = ResolveParams(size);
        var opBounds = new Rect(-2, -2, size.Width + 4, size.Height + 4);
        context.Custom(new LiquidGlassChromeDrawOperation(opBounds, _cachedShape, p, _blurEngine));
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassChromeSurface>((_, scope) =>
        {
            var shadowHost = new ShadowHostControl
            {
                Name = "PART_ShadowHost",
                IsHitTestVisible = false,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var opticalHost = new ChromeOpticalHost
            {
                Name = "PART_OpticalHost",
                IsHitTestVisible = false,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var presenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(ContentProperty),
                [!ContentPresenter.ContentTemplateProperty] = new TemplateBinding(ContentTemplateProperty),
                [!ContentPresenter.HorizontalContentAlignmentProperty] = new TemplateBinding(HorizontalContentAlignmentProperty),
                [!ContentPresenter.VerticalContentAlignmentProperty] = new TemplateBinding(VerticalContentAlignmentProperty),
                [!ContentPresenter.PaddingProperty] = new TemplateBinding(PaddingProperty)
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
                Children = { shadowHost, opticalHost, contentClipHost }
            };
        });

    private sealed class ShadowHostControl : Control
    {
        public GlassChromeSurface? Owner { get; set; }
        public override void Render(DrawingContext context) => Owner?.RenderShadow(context, Bounds.Size);
    }

    private sealed class ChromeOpticalHost : Control
    {
        public GlassChromeSurface? Owner { get; set; }

        public ChromeOpticalHost()
        {
            BackdropEffect = new BlurEffect { Radius = 0.001 };
            BackdropEffectCache = new VolatileBackdropEffectCache();
            BackdropEffectBoundsSource = BackdropEffectBoundsSource.Layout;
        }

        public override void Render(DrawingContext context) => Owner?.RenderOptical(context, Bounds.Size);
    }
}
