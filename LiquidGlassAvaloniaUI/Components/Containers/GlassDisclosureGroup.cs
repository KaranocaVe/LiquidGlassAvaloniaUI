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
using LiquidGlassAvaloniaUI.Geometry;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 26/27 collapsible disclosure group featuring an interactive header row,
/// VSync spring-animated 0° → 90° rotating chevron, and smooth height-revealing body.
/// </summary>
public class GlassDisclosureGroup : ContentControl
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<GlassDisclosureGroup, object?>(nameof(Header), null);

    public static readonly StyledProperty<object?> SubtitleProperty =
        AvaloniaProperty.Register<GlassDisclosureGroup, object?>(nameof(Subtitle), null);

    public static readonly StyledProperty<object?> LeadingProperty =
        AvaloniaProperty.Register<GlassDisclosureGroup, object?>(nameof(Leading), null);

    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<GlassDisclosureGroup, bool>(
            nameof(IsExpanded),
            defaultValue: false,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsStandaloneProperty =
        AvaloniaProperty.Register<GlassDisclosureGroup, bool>(nameof(IsStandalone), false);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassDisclosureGroup, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    static GlassDisclosureGroup()
    {
        PaddingProperty.OverrideDefaultValue<GlassDisclosureGroup>(new Thickness(16, 10, 16, 14));
        ClipToBoundsProperty.OverrideDefaultValue<GlassDisclosureGroup>(false);
        TemplateProperty.OverrideDefaultValue<GlassDisclosureGroup>(CreateDefaultTemplate());
    }

    private GlassChromeSurface? _glassSurface;
    private Border? _solidShadow;
    private Border? _solidSurface;
    private Panel? _contentClipHost;
    private Grid? _headerRow;
    private Border? _headerOverlay;
    private ContentPresenter? _leadingPresenter;
    private ContentPresenter? _headerPresenter;
    private ContentPresenter? _subtitlePresenter;
    private ContentControl? _chevronHost;
    private ClipRevealDecorator? _bodyReveal;
    private GlassDivider? _bodyDivider;

    private SpringScalar _chevronSpring = new(stiffness: 380.0, dampingRatio: 0.72, epsilon: 0.05);
    private SpringScalar _expandSpring = new(stiffness: 340.0, dampingRatio: 0.88, epsilon: 0.002);
    private bool _springRunning;
    private TimeSpan _lastFrameTime;
    private bool _isAttached;
    private bool _isHeaderPointerOver;
    private bool _isHeaderPressed;

    private (double W, double H, double R) _clipKey;
    private Avalonia.Media.Geometry? _cachedClip;

    public GlassDisclosureGroup()
    {
        _chevronSpring.Snap(0.0);
        _expandSpring.Snap(0.0);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public object? Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public object? Leading
    {
        get => GetValue(LeadingProperty);
        set => SetValue(LeadingProperty, value);
    }

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public bool IsStandalone
    {
        get => GetValue(IsStandaloneProperty);
        set => SetValue(IsStandaloneProperty, value);
    }

    public GlassSurfaceStyle? SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    protected GlassSurfaceStyle ResolveEffectiveSurfaceStyle() =>
        SurfaceStyle ?? GlassTheme.GetSurfaceStyle(this);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        UnhookHeaderRow();

        _glassSurface = e.NameScope.Find<GlassChromeSurface>("PART_GlassSurface");
        _solidShadow = e.NameScope.Find<Border>("PART_SolidShadow");
        _solidSurface = e.NameScope.Find<Border>("PART_SolidSurface");
        _contentClipHost = e.NameScope.Find<Panel>("PART_ContentClipHost");
        _headerRow = e.NameScope.Find<Grid>("PART_HeaderRow");
        _headerOverlay = e.NameScope.Find<Border>("PART_HeaderOverlay");
        _leadingPresenter = e.NameScope.Find<ContentPresenter>("PART_LeadingPresenter");
        _headerPresenter = e.NameScope.Find<ContentPresenter>("PART_HeaderPresenter");
        _subtitlePresenter = e.NameScope.Find<ContentPresenter>("PART_SubtitlePresenter");
        _chevronHost = e.NameScope.Find<ContentControl>("PART_ChevronHost");
        _bodyReveal = e.NameScope.Find<ClipRevealDecorator>("PART_BodyReveal");
        _bodyDivider = e.NameScope.Find<GlassDivider>("PART_BodyDivider");

        HookHeaderRow();

        if (!_isAttached)
        {
            _chevronSpring.Snap(IsExpanded ? 90.0 : 0.0);
            _expandSpring.Snap(IsExpanded ? 1.0 : 0.0);
        }

        ApplyAnimationValues();
        UpdateClip();
        UpdateVisualAppearance();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        ActualThemeVariantChanged += OnThemeVariantChanged;
        _chevronSpring.Snap(IsExpanded ? 90.0 : 0.0);
        _expandSpring.Snap(IsExpanded ? 1.0 : 0.0);
        ApplyAnimationValues();
        UpdateVisualAppearance();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        _isAttached = false;
        _springRunning = false;
        _isHeaderPointerOver = false;
        _isHeaderPressed = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => UpdateVisualAppearance();

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateClip();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsExpandedProperty)
        {
            double targetAngle = IsExpanded ? 90.0 : 0.0;
            double targetReveal = IsExpanded ? 1.0 : 0.0;

            if (_isAttached && TopLevel.GetTopLevel(this) is not null)
            {
                _chevronSpring.Target = targetAngle;
                _expandSpring.Target = targetReveal;
                if (_bodyReveal is not null && IsExpanded)
                    _bodyReveal.IsVisible = true;
                StartSpringLoop();
            }
            else
            {
                _chevronSpring.Snap(targetAngle);
                _expandSpring.Snap(targetReveal);
                ApplyAnimationValues();
            }
        }
        else if (change.Property == HeaderProperty
                 || change.Property == SubtitleProperty
                 || change.Property == LeadingProperty
                 || change.Property == IsStandaloneProperty
                 || change.Property == SurfaceStyleProperty
                 || change.Property == GlassTheme.SurfaceStyleProperty
                 || change.Property == CornerRadiusProperty
                 || change.Property == ForegroundProperty
                 || change.Property == IsEnabledProperty)
        {
            UpdateClip();
            UpdateVisualAppearance();
        }
    }

    private void HookHeaderRow()
    {
        if (_headerRow is null)
            return;
        _headerRow.PointerEntered += OnHeaderPointerEntered;
        _headerRow.PointerExited += OnHeaderPointerExited;
        _headerRow.PointerPressed += OnHeaderPointerPressed;
        _headerRow.PointerReleased += OnHeaderPointerReleased;
        _headerRow.PointerCaptureLost += OnHeaderPointerCaptureLost;
        _headerRow.KeyDown += OnHeaderKeyDown;
    }

    private void UnhookHeaderRow()
    {
        if (_headerRow is null)
            return;
        _headerRow.PointerEntered -= OnHeaderPointerEntered;
        _headerRow.PointerExited -= OnHeaderPointerExited;
        _headerRow.PointerPressed -= OnHeaderPointerPressed;
        _headerRow.PointerReleased -= OnHeaderPointerReleased;
        _headerRow.PointerCaptureLost -= OnHeaderPointerCaptureLost;
        _headerRow.KeyDown -= OnHeaderKeyDown;
    }

    private void OnHeaderPointerEntered(object? sender, PointerEventArgs e)
    {
        _isHeaderPointerOver = true;
        UpdateHeaderOverlay();
    }

    private void OnHeaderPointerExited(object? sender, PointerEventArgs e)
    {
        _isHeaderPointerOver = false;
        UpdateHeaderOverlay();
    }

    private void OnHeaderPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Handled || !IsEnabled || _headerRow is null)
            return;

        if (e.GetCurrentPoint(_headerRow).Properties.IsLeftButtonPressed)
        {
            _isHeaderPressed = true;
            e.Pointer.Capture(_headerRow);
            UpdateHeaderOverlay();
            e.Handled = true;
        }
    }

    private void OnHeaderPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_isHeaderPressed || _headerRow is null)
            return;

        _isHeaderPressed = false;
        if (ReferenceEquals(e.Pointer.Captured, _headerRow))
            e.Pointer.Capture(null);
        UpdateHeaderOverlay();

        if (IsEnabled && new Rect(_headerRow.Bounds.Size).Contains(e.GetPosition(_headerRow)))
        {
            e.Handled = true;
            SetCurrentValue(IsExpandedProperty, !IsExpanded);
        }
    }

    private void OnHeaderPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_isHeaderPressed)
        {
            _isHeaderPressed = false;
            UpdateHeaderOverlay();
        }
    }

    private void OnHeaderKeyDown(object? sender, KeyEventArgs e)
    {
        if (!e.Handled && IsEnabled && (e.Key == Key.Enter || e.Key == Key.Space))
        {
            e.Handled = true;
            SetCurrentValue(IsExpandedProperty, !IsExpanded);
        }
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

        bool active = _chevronSpring.Step(dt);
        active |= _expandSpring.Step(dt);

        ApplyAnimationValues();

        if (active && TopLevel.GetTopLevel(this) is { } topLevel)
            topLevel.RequestAnimationFrame(OnAnimationFrame);
        else
            _springRunning = false;
    }

    private void ApplyAnimationValues()
    {
        if (_chevronHost is not null)
            _chevronHost.RenderTransform = new RotateTransform(_chevronSpring.Value);

        if (_bodyReveal is not null)
        {
            double p = Math.Clamp(_expandSpring.Value, 0.0, 1.0);
            _bodyReveal.RevealProgress = p;
            _bodyReveal.Opacity = Math.Clamp(p * 1.25, 0.0, 1.0);
            _bodyReveal.IsVisible = p > 0.002 || IsExpanded;
        }
    }

    private CornerRadius ResolveEffectiveCornerRadius()
    {
        if (IsSet(CornerRadiusProperty))
            return CornerRadius;
        return IsStandalone ? new CornerRadius(24) : new CornerRadius(0);
    }

    private void UpdateClip()
    {
        if (!IsStandalone)
        {
            if (_contentClipHost is not null) _contentClipHost.Clip = null;
            if (_solidSurface is not null) _solidSurface.Clip = null;
            return;
        }

        double w = Bounds.Width;
        double h = Bounds.Height;
        if (w <= 0 || h <= 0)
            return;

        var cr = ResolveEffectiveCornerRadius();
        double raw = Math.Max(Math.Max(cr.TopLeft, cr.TopRight), Math.Max(cr.BottomLeft, cr.BottomRight));
        double r = ContinuousCornerMath.ClampRadius(w, h, raw);
        var key = (Math.Round(w, 2), Math.Round(h, 2), Math.Round(r, 2));
        if (key != _clipKey || _cachedClip is null)
        {
            _clipKey = key;
            _cachedClip = ContinuousCornerMath.BuildClipGeometry(w, h, r, 1.0);
        }

        if (_contentClipHost is not null)
            _contentClipHost.Clip = _cachedClip;
    }

    private void UpdateHeaderOverlay()
    {
        if (_headerOverlay is null)
            return;

        bool dark = GlassPalette.IsDark(this);
        if (!IsEnabled)
            _headerOverlay.Background = Brushes.Transparent;
        else if (_isHeaderPressed)
            _headerOverlay.Background = new SolidColorBrush(GlassPalette.PressOverlay(dark));
        else if (_isHeaderPointerOver)
            _headerOverlay.Background = new SolidColorBrush(GlassPalette.HoverOverlay(dark));
        else
            _headerOverlay.Background = Brushes.Transparent;
    }

    private void UpdateVisualAppearance()
    {
        bool dark = GlassPalette.IsDark(this);
        bool enabled = IsEnabled;
        bool standalone = IsStandalone;
        var surfaceStyle = ResolveEffectiveSurfaceStyle();
        var radius = ResolveEffectiveCornerRadius();

        bool useGlass = standalone && surfaceStyle == GlassSurfaceStyle.Glass;
        bool useSolid = standalone && surfaceStyle == GlassSurfaceStyle.Solid;

        if (_glassSurface is not null)
        {
            _glassSurface.IsVisible = useGlass;
            if (useGlass)
            {
                _glassSurface.CornerRadius = radius;
                _glassSurface.CornerSmoothing = 1.0;
                _glassSurface.IsOverlayPlatter = true;
            }
        }

        if (_solidShadow is not null)
        {
            _solidShadow.IsVisible = useSolid;
            if (useSolid)
            {
                _solidShadow.CornerRadius = radius;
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
            _solidSurface.IsVisible = useSolid;
            if (useSolid)
            {
                _solidSurface.CornerRadius = radius;
                _solidSurface.Background = new SolidColorBrush(GlassPalette.SolidCard(dark));
                _solidSurface.BorderThickness = new Thickness(1.0);
                _solidSurface.BorderBrush = new SolidColorBrush(GlassPalette.SolidCardBorder(dark));
            }
        }

        UpdateHeaderOverlay();

        var labelBrush = IsSet(ForegroundProperty) && Foreground is not null
            ? Foreground
            : new SolidColorBrush(GlassPalette.Label(dark));
        var secondaryBrush = new SolidColorBrush(GlassPalette.SecondaryLabel(dark));

        if (_leadingPresenter is not null)
        {
            _leadingPresenter.IsVisible = Leading is not null;
            _leadingPresenter.Foreground = labelBrush;
        }

        if (_headerPresenter is not null)
        {
            _headerPresenter.IsVisible = Header is not null;
            _headerPresenter.Foreground = labelBrush;
        }

        if (_subtitlePresenter is not null)
        {
            _subtitlePresenter.IsVisible = Subtitle is not null;
            _subtitlePresenter.Foreground = secondaryBrush;
        }

        if (_chevronHost is not null)
            _chevronHost.Content = GlassIcons.ChevronRight(14, secondaryBrush);

        if (_bodyDivider is not null)
        {
            _bodyDivider.Indent = Leading is not null ? 56.0 : 16.0;
            _bodyDivider.EndIndent = 16.0;
        }

        if (_headerRow is not null)
        {
            _headerRow.Opacity = enabled ? 1.0 : 0.48;
            _headerRow.Cursor = enabled ? new Cursor(StandardCursorType.Hand) : Cursor.Default;
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassDisclosureGroup>((parent, scope) =>
        {
            var glass = new GlassChromeSurface
            {
                Name = "PART_GlassSurface",
                IsHitTestVisible = false,
                ClipToBounds = false,
                IsVisible = false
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

            var headerOverlay = new Border
            {
                Name = "PART_HeaderOverlay",
                Background = Brushes.Transparent,
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var leading = new ContentPresenter
            {
                Name = "PART_LeadingPresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(LeadingProperty),
                MinWidth = 28,
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var header = new ContentPresenter
            {
                Name = "PART_HeaderPresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(HeaderProperty),
                FontSize = 15.5,
                FontWeight = FontWeight.Medium,
                VerticalAlignment = VerticalAlignment.Center
            }.RegisterInNameScope(scope);

            var subtitle = new ContentPresenter
            {
                Name = "PART_SubtitlePresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(SubtitleProperty),
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var headerTextStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 2,
                Children = { header, subtitle }
            };

            var chevron = new ContentControl
            {
                Name = "PART_ChevronHost",
                Margin = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransformOrigin = RelativePoint.Center,
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            Grid.SetColumn(leading, 0);
            Grid.SetColumn(headerTextStack, 1);
            Grid.SetColumn(chevron, 2);

            var headerInner = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                Margin = new Thickness(16, 12),
                Children = { leading, headerTextStack, chevron }
            };

            var headerRow = new Grid
            {
                Name = "PART_HeaderRow",
                Background = Brushes.Transparent,
                MinHeight = 44,
                Focusable = true,
                Cursor = new Cursor(StandardCursorType.Hand),
                Children = { headerOverlay, headerInner }
            }.RegisterInNameScope(scope);

            var bodyDivider = new GlassDivider
            {
                Name = "PART_BodyDivider",
                Indent = 16,
                EndIndent = 16
            }.RegisterInNameScope(scope);

            var bodyPresenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(ContentProperty),
                [!ContentPresenter.ContentTemplateProperty] = new TemplateBinding(ContentTemplateProperty),
                [!ContentPresenter.PaddingProperty] = new TemplateBinding(PaddingProperty),
                [!ContentPresenter.HorizontalContentAlignmentProperty] = new TemplateBinding(HorizontalContentAlignmentProperty),
                [!ContentPresenter.VerticalContentAlignmentProperty] = new TemplateBinding(VerticalContentAlignmentProperty)
            }.RegisterInNameScope(scope);

            var bodyStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Children = { bodyDivider, bodyPresenter }
            };

            var bodyReveal = new ClipRevealDecorator
            {
                Name = "PART_BodyReveal",
                ClipToBounds = true,
                IsVisible = false,
                Child = bodyStack
            }.RegisterInNameScope(scope);

            var mainStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Children = { headerRow, bodyReveal }
            };

            var contentClipHost = new Panel
            {
                Name = "PART_ContentClipHost",
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { mainStack }
            }.RegisterInNameScope(scope);

            return new Grid
            {
                ClipToBounds = false,
                Children = { glass, solidShadow, solidSurface, contentClipHost }
            };
        });

    private sealed class ClipRevealDecorator : Decorator
    {
        public static readonly StyledProperty<double> RevealProgressProperty =
            AvaloniaProperty.Register<ClipRevealDecorator, double>(nameof(RevealProgress), 0.0);

        static ClipRevealDecorator()
        {
            AffectsMeasure<ClipRevealDecorator>(RevealProgressProperty);
            AffectsArrange<ClipRevealDecorator>(RevealProgressProperty);
        }

        public double RevealProgress
        {
            get => GetValue(RevealProgressProperty);
            set => SetValue(RevealProgressProperty, value);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double p = Math.Clamp(RevealProgress, 0.0, 1.0);
            if (Child is null || p <= 0.0005)
                return default;

            Child.Measure(availableSize);
            var desired = Child.DesiredSize;
            return new Size(desired.Width, desired.Height * p);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            double p = Math.Clamp(RevealProgress, 0.0, 1.0);
            if (Child is null || p <= 0.0005)
                return finalSize;

            double fullHeight = Math.Max(finalSize.Height, Child.DesiredSize.Height);
            Child.Arrange(new Rect(0, 0, finalSize.Width, fullHeight));
            return finalSize;
        }
    }
}
