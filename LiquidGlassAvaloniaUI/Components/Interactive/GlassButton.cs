using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 27 Liquid Glass button backed by CoreAnimation <see cref="GlassChromeSurface"/>,
/// supporting <see cref="GlassButtonStyle"/> variants (<c>Regular</c>, <c>Prominent</c>,
/// <c>Tinted</c>, <c>Clear</c>, <c>Transparent</c>), HIG size presets, automatic Light/Dark &amp;
/// <see cref="GlassTheme.SurfaceStyleProperty"/> adaptation, and VSync tactile spring press feedback.
/// </summary>
public class GlassButton : Button
{
    public static readonly StyledProperty<GlassButtonStyle> ButtonStyleProperty =
        AvaloniaProperty.Register<GlassButton, GlassButtonStyle>(nameof(ButtonStyle), GlassButtonStyle.Regular);

    public static readonly StyledProperty<GlassButtonSize> ButtonSizeProperty =
        AvaloniaProperty.Register<GlassButton, GlassButtonSize>(nameof(ButtonSize), GlassButtonSize.Medium);

    public static readonly StyledProperty<Color?> AccentColorProperty =
        AvaloniaProperty.Register<GlassButton, Color?>(nameof(AccentColor), null);

    public static readonly StyledProperty<Color?> TintColorProperty =
        AvaloniaProperty.Register<GlassButton, Color?>(nameof(TintColor), null);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassButton, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    public static readonly StyledProperty<double> CornerSmoothingProperty =
        AvaloniaProperty.Register<GlassButton, double>(nameof(CornerSmoothing), 1.0);

    public static readonly StyledProperty<bool> IsSpringInteractiveProperty =
        AvaloniaProperty.Register<GlassButton, bool>(nameof(IsSpringInteractive), true);

    public static readonly StyledProperty<double> PressScaleProperty =
        AvaloniaProperty.Register<GlassButton, double>(nameof(PressScale), 0.96);

    static GlassButton()
    {
        CornerRadiusProperty.OverrideDefaultValue<GlassButton>(new CornerRadius(999));
        HorizontalContentAlignmentProperty.OverrideDefaultValue<GlassButton>(HorizontalAlignment.Center);
        VerticalContentAlignmentProperty.OverrideDefaultValue<GlassButton>(VerticalAlignment.Center);
        ClipToBoundsProperty.OverrideDefaultValue<GlassButton>(false);
        CursorProperty.OverrideDefaultValue<GlassButton>(new Cursor(StandardCursorType.Hand));
        TemplateProperty.OverrideDefaultValue<GlassButton>(CreateDefaultTemplate());
    }

    private GlassChromeSurface? _glassSurface;
    private Border? _solidBg;
    private Border? _stateOverlay;
    private ContentPresenter? _presenter;

    private SpringScalar _scaleSpring = new(stiffness: 420.0, dampingRatio: 0.60, epsilon: 0.0005);
    private bool _springRunning;
    private TimeSpan _lastFrameTime;

    public GlassButton()
    {
        RenderTransformOrigin = RelativePoint.Center;
        _scaleSpring.Snap(1.0);
        ApplySizeDefaults();
    }

    public GlassButtonStyle ButtonStyle
    {
        get => GetValue(ButtonStyleProperty);
        set => SetValue(ButtonStyleProperty, value);
    }

    public GlassButtonSize ButtonSize
    {
        get => GetValue(ButtonSizeProperty);
        set => SetValue(ButtonSizeProperty, value);
    }

    public Color? AccentColor
    {
        get => GetValue(AccentColorProperty);
        set => SetValue(AccentColorProperty, value);
    }

    /// <summary>
    /// Optional explicit glass tint override forwarded to <see cref="GlassChromeSurface.GlassTint"/>.
    /// Leave <c>null</c> for pure iOS 27 Light/Dark frost on <see cref="GlassButtonStyle.Regular"/>.
    /// </summary>
    public Color? TintColor
    {
        get => GetValue(TintColorProperty);
        set => SetValue(TintColorProperty, value);
    }

    public GlassSurfaceStyle? SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    public double CornerSmoothing
    {
        get => GetValue(CornerSmoothingProperty);
        set => SetValue(CornerSmoothingProperty, value);
    }

    public bool IsSpringInteractive
    {
        get => GetValue(IsSpringInteractiveProperty);
        set => SetValue(IsSpringInteractiveProperty, value);
    }

    /// <summary>
    /// Target scale while pressed (default 0.96 for crisp iOS 27 tactile press feedback).
    /// </summary>
    public double PressScale
    {
        get => GetValue(PressScaleProperty);
        set => SetValue(PressScaleProperty, value);
    }

    protected GlassSurfaceStyle ResolveEffectiveSurfaceStyle() =>
        SurfaceStyle ?? GlassTheme.GetSurfaceStyle(this);

    protected virtual Color ResolveProminentColor(bool dark) =>
        TintColor ?? AccentColor ?? GlassPalette.Accent(dark);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _glassSurface = e.NameScope.Find<GlassChromeSurface>("PART_GlassSurface");
        _solidBg = e.NameScope.Find<Border>("PART_SolidBackground");
        _stateOverlay = e.NameScope.Find<Border>("PART_StateOverlay");
        _presenter = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");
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
        _springRunning = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => UpdateVisualAppearance();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ButtonSizeProperty)
        {
            ApplySizeDefaults();
            UpdateVisualAppearance();
        }
        else if (change.Property == ButtonStyleProperty
                 || change.Property == AccentColorProperty
                 || change.Property == TintColorProperty
                 || change.Property == SurfaceStyleProperty
                 || change.Property == GlassTheme.SurfaceStyleProperty
                 || change.Property == CornerRadiusProperty
                 || change.Property == CornerSmoothingProperty
                 || change.Property == ForegroundProperty
                 || change.Property == IsPointerOverProperty
                 || change.Property == IsPressedProperty
                 || change.Property == IsEnabledProperty)
        {
            UpdateVisualAppearance();

            if (change.Property == IsPressedProperty && IsSpringInteractive)
            {
                _scaleSpring.Target = IsPressed ? PressScale : 1.0;
                StartSpringLoop();
            }
        }
    }

    protected virtual void ApplySizeDefaults()
    {
        switch (ButtonSize)
        {
            case GlassButtonSize.Small:
                SetValue(MinHeightProperty, 32.0, BindingPriority.Style);
                SetValue(PaddingProperty, new Thickness(12, 0), BindingPriority.Style);
                SetValue(FontSizeProperty, 13.5, BindingPriority.Style);
                break;
            case GlassButtonSize.Large:
                SetValue(MinHeightProperty, 50.0, BindingPriority.Style);
                SetValue(PaddingProperty, new Thickness(22, 0), BindingPriority.Style);
                SetValue(FontSizeProperty, 16.5, BindingPriority.Style);
                break;
            default:
                SetValue(MinHeightProperty, 44.0, BindingPriority.Style);
                SetValue(PaddingProperty, new Thickness(18, 0), BindingPriority.Style);
                SetValue(FontSizeProperty, 15.0, BindingPriority.Style);
                break;
        }
    }

    protected virtual void UpdateVisualAppearance()
    {
        bool dark = GlassPalette.IsDark(this);
        bool enabled = IsEnabled;
        var surfaceStyle = ResolveEffectiveSurfaceStyle();
        Color accent = AccentColor ?? GlassPalette.Accent(dark);
        Color prominentColor = ResolveProminentColor(dark);
        var style = ButtonStyle;

        bool useGlass = surfaceStyle == GlassSurfaceStyle.Glass && style != GlassButtonStyle.Transparent;

        if (_glassSurface is not null)
        {
            _glassSurface.IsVisible = useGlass;
            if (useGlass)
            {
                _glassSurface.CornerRadius = CornerRadius;
                _glassSurface.CornerSmoothing = CornerSmoothing;
                _glassSurface.IsInteractive = true;

                switch (style)
                {
                    case GlassButtonStyle.Prominent:
                        _glassSurface.IsProminent = enabled;
                        _glassSurface.IsClearGlass = false;
                        _glassSurface.GlassTint = enabled ? prominentColor : null;
                        break;

                    case GlassButtonStyle.Tinted:
                        _glassSurface.IsProminent = false;
                        _glassSurface.IsClearGlass = false;
                        _glassSurface.GlassTint = TintColor
                            ?? GlassPalette.WithAlpha(accent, (byte)(enabled ? (dark ? 132 : 92) : 52));
                        break;

                    case GlassButtonStyle.Clear:
                        _glassSurface.IsProminent = false;
                        _glassSurface.IsClearGlass = true;
                        _glassSurface.GlassTint = TintColor;
                        break;

                    default: // Regular
                        _glassSurface.IsProminent = false;
                        _glassSurface.IsClearGlass = false;
                        _glassSurface.GlassTint = TintColor;
                        break;
                }
            }
        }

        if (_solidBg is not null)
        {
            _solidBg.IsVisible = !useGlass && style != GlassButtonStyle.Transparent;
            _solidBg.CornerRadius = CornerRadius;

            if (_solidBg.IsVisible)
            {
                Color fill = style switch
                {
                    GlassButtonStyle.Prominent => enabled ? prominentColor : GlassPalette.SolidWell(dark),
                    GlassButtonStyle.Tinted => TintColor ?? GlassPalette.WithAlpha(accent, (byte)(enabled ? (dark ? 66 : 42) : 24)),
                    GlassButtonStyle.Clear => dark ? Color.FromArgb(20, 255, 255, 255) : Color.FromArgb(12, 0, 0, 0),
                    _ => GlassPalette.SolidWell(dark)
                };
                Color border = style switch
                {
                    GlassButtonStyle.Prominent => enabled ? Color.FromArgb(44, 255, 255, 255) : GlassPalette.SolidWellBorder(dark),
                    GlassButtonStyle.Tinted => GlassPalette.WithAlpha(accent, (byte)(enabled ? (dark ? 115 : 85) : 40)),
                    GlassButtonStyle.Clear => GlassPalette.SolidWellBorder(dark),
                    _ => GlassPalette.SolidWellBorder(dark)
                };
                _solidBg.Background = new SolidColorBrush(fill);
                _solidBg.BorderThickness = new Thickness(1.0);
                _solidBg.BorderBrush = new SolidColorBrush(border);
            }
        }

        if (_stateOverlay is not null)
        {
            _stateOverlay.CornerRadius = CornerRadius;
            if (!enabled)
            {
                _stateOverlay.Background = Brushes.Transparent;
            }
            else if (IsPressed)
            {
                Color c = style == GlassButtonStyle.Prominent
                    ? Color.FromArgb(46, 255, 255, 255)
                    : GlassPalette.PressOverlay(dark);
                _stateOverlay.Background = new SolidColorBrush(c);
            }
            else if (IsPointerOver)
            {
                Color c = style == GlassButtonStyle.Prominent
                    ? Color.FromArgb(24, 255, 255, 255)
                    : GlassPalette.HoverOverlay(dark);
                _stateOverlay.Background = new SolidColorBrush(c);
            }
            else
            {
                _stateOverlay.Background = Brushes.Transparent;
            }
        }

        if (_presenter is not null)
        {
            _presenter.Opacity = enabled ? 1.0 : 0.48;
            if (!IsSet(ForegroundProperty))
            {
                Color tintBase = TintColor ?? accent;
                Color tintedFg = GlassPalette.TintedForeground(tintBase, dark);
                Color fg = style switch
                {
                    GlassButtonStyle.Prominent when enabled => GlassPalette.ContrastForeground(prominentColor),
                    GlassButtonStyle.Tinted => tintedFg,
                    _ => GlassPalette.Label(dark)
                };
                _presenter.Foreground = new SolidColorBrush(fg);
            }
            else
            {
                _presenter.Foreground = Foreground;
            }
        }

        SetValue(
            FontWeightProperty,
            style == GlassButtonStyle.Prominent ? FontWeight.SemiBold : FontWeight.Medium,
            BindingPriority.Style);
    }

    private void StartSpringLoop()
    {
        if (_springRunning)
            return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        _springRunning = true;
        _lastFrameTime = TimeSpan.Zero;
        topLevel.RequestAnimationFrame(OnAnimationFrame);
    }

    private void OnAnimationFrame(TimeSpan frameTime)
    {
        if (!_springRunning)
            return;

        double dt = _lastFrameTime == TimeSpan.Zero
            ? 1.0 / 60.0
            : Math.Clamp((frameTime - _lastFrameTime).TotalSeconds, 0.001, 0.05);
        _lastFrameTime = frameTime;

        bool active = _scaleSpring.Step(dt);
        double s = _scaleSpring.Value;
        RenderTransform = Math.Abs(s - 1.0) < 0.0005 ? null : new ScaleTransform(s, s);

        if (active && TopLevel.GetTopLevel(this) is { } topLevel)
            topLevel.RequestAnimationFrame(OnAnimationFrame);
        else
            _springRunning = false;
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassButton>((parent, scope) =>
        {
            var glass = new GlassChromeSurface
            {
                Name = "PART_GlassSurface",
                IsInteractive = true,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var solidBg = new Border
            {
                Name = "PART_SolidBackground",
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var overlay = new Border
            {
                Name = "PART_StateOverlay",
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var presenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                IsHitTestVisible = false,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(ContentProperty),
                [!ContentPresenter.ContentTemplateProperty] = new TemplateBinding(ContentTemplateProperty),
                [!ContentPresenter.PaddingProperty] = new TemplateBinding(PaddingProperty),
                [!ContentPresenter.HorizontalContentAlignmentProperty] = new TemplateBinding(HorizontalContentAlignmentProperty),
                [!ContentPresenter.VerticalContentAlignmentProperty] = new TemplateBinding(VerticalContentAlignmentProperty),
                RecognizesAccessKey = true
            }.RegisterInNameScope(scope);

            return new Grid
            {
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { glass, solidBg, overlay, presenter }
            };
        });
}
