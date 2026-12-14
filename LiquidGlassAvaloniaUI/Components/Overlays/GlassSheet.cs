using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 26/27 floating Liquid Glass modal bottom sheet with dimmed backdrop scrim,
/// <see cref="GlassSheetDetent"/> sizing presets (<c>Fitted</c>, <c>Medium</c>, <c>Large</c>),
/// <see cref="GlassSurfaceStyle"/> (<c>Glass</c> or elevated <c>Solid</c>) support,
/// interactive 36×5 grab handle with rubber-band drag-down dismissal (&gt;25% pull) and spring bounce,
/// VSync slide-up animation, and Escape key dismissal.
/// </summary>
public class GlassSheet : ContentControl
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<GlassSheet, bool>(
            nameof(IsOpen),
            false,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<GlassSheet, object?>(nameof(Header), null);

    public static readonly StyledProperty<GlassSheetDetent> DetentProperty =
        AvaloniaProperty.Register<GlassSheet, GlassSheetDetent>(nameof(Detent), GlassSheetDetent.Medium);

    public static readonly StyledProperty<bool> ShowGrabHandleProperty =
        AvaloniaProperty.Register<GlassSheet, bool>(nameof(ShowGrabHandle), true);

    public static readonly StyledProperty<bool> DismissOnBackdropClickProperty =
        AvaloniaProperty.Register<GlassSheet, bool>(nameof(DismissOnBackdropClick), true);

    public static readonly StyledProperty<bool> DismissOnDragDownProperty =
        AvaloniaProperty.Register<GlassSheet, bool>(nameof(DismissOnDragDown), true);

    public static readonly StyledProperty<GlassSurfaceStyle> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassSheet, GlassSurfaceStyle>(nameof(SurfaceStyle), GlassSurfaceStyle.Glass);

    static GlassSheet()
    {
        CornerRadiusProperty.OverrideDefaultValue<GlassSheet>(new CornerRadius(38));
        PaddingProperty.OverrideDefaultValue<GlassSheet>(new Thickness(20, 12, 20, 20));
        HorizontalAlignmentProperty.OverrideDefaultValue<GlassSheet>(HorizontalAlignment.Stretch);
        VerticalAlignmentProperty.OverrideDefaultValue<GlassSheet>(VerticalAlignment.Stretch);
        HorizontalContentAlignmentProperty.OverrideDefaultValue<GlassSheet>(HorizontalAlignment.Stretch);
        VerticalContentAlignmentProperty.OverrideDefaultValue<GlassSheet>(VerticalAlignment.Stretch);
        ClipToBoundsProperty.OverrideDefaultValue<GlassSheet>(false);
        TemplateProperty.OverrideDefaultValue<GlassSheet>(CreateDefaultTemplate());
    }

    public event EventHandler? Opened;
    public event EventHandler? Closed;

    private Grid? _rootOverlay;
    private Border? _scrim;
    private Grid? _sheetHost;
    private GlassChromeSurface? _glassSurface;
    private Border? _solidCard;
    private Border? _grabArea;
    private Border? _grabHandle;
    private StackPanel? _headerHost;
    private ContentPresenter? _headerPresenter;
    private Border? _headerDivider;
    private ContentPresenter? _contentPresenter;

    // VSync spring state
    private SpringScalar _slideSpring = new(stiffness: 320.0, dampingRatio: 0.80, epsilon: 0.002);
    private SpringScalar _dragSpring = new(stiffness: 360.0, dampingRatio: 0.72, epsilon: 0.2);
    private bool _springRunning;
    private TimeSpan _lastFrameTime;
    private bool _isAttached;

    // Interactive drag-down state
    private int? _dragPointerId;
    private double _dragStartY;
    private double _currentDragY;
    private double _lastPointerY;
    private DateTime _lastPointerUtc;
    private double _dragVelocityY;
    private TopLevel? _hookedDragTopLevel;
    private TopLevel? _hookedKeyTopLevel;

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public GlassSheetDetent Detent
    {
        get => GetValue(DetentProperty);
        set => SetValue(DetentProperty, value);
    }

    public bool ShowGrabHandle
    {
        get => GetValue(ShowGrabHandleProperty);
        set => SetValue(ShowGrabHandleProperty, value);
    }

    public bool DismissOnBackdropClick
    {
        get => GetValue(DismissOnBackdropClickProperty);
        set => SetValue(DismissOnBackdropClickProperty, value);
    }

    public bool DismissOnDragDown
    {
        get => GetValue(DismissOnDragDownProperty);
        set => SetValue(DismissOnDragDownProperty, value);
    }

    public GlassSurfaceStyle SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        UnhookTemplateEvents();

        base.OnApplyTemplate(e);
        _rootOverlay = e.NameScope.Find<Grid>("PART_RootOverlay");
        _scrim = e.NameScope.Find<Border>("PART_Scrim");
        _sheetHost = e.NameScope.Find<Grid>("PART_SheetHost");
        _glassSurface = e.NameScope.Find<GlassChromeSurface>("PART_GlassSurface");
        _solidCard = e.NameScope.Find<Border>("PART_SolidCard");
        _grabArea = e.NameScope.Find<Border>("PART_GrabArea");
        _grabHandle = e.NameScope.Find<Border>("PART_GrabHandle");
        _headerHost = e.NameScope.Find<StackPanel>("PART_HeaderHost");
        _headerPresenter = e.NameScope.Find<ContentPresenter>("PART_HeaderPresenter");
        _headerDivider = e.NameScope.Find<Border>("PART_HeaderDivider");
        _contentPresenter = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");

        HookTemplateEvents();

        _slideSpring.Snap(IsOpen ? 1.0 : 0.0);
        _dragSpring.Snap(0.0);
        UpdateVisualAppearance();
        UpdateDetentSizing();
        ApplyAnimationState();

        if (IsOpen && _isAttached)
            HookEscapeKey();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        ActualThemeVariantChanged += OnThemeVariantChanged;
        UpdateVisualAppearance();
        UpdateDetentSizing();

        if (IsOpen)
        {
            _slideSpring.Snap(1.0);
            _dragSpring.Snap(0.0);
            ApplyAnimationState();
            HookEscapeKey();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _isAttached = false;
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        UnhookDragTopLevel();
        UnhookEscapeKey();
        _dragPointerId = null;
        _springRunning = false;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateDetentSizing();
        ApplyAnimationState();
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => UpdateVisualAppearance();

    private void HookTemplateEvents()
    {
        if (_scrim is not null)
            _scrim.PointerPressed += OnScrimPointerPressed;
        if (_grabArea is not null)
            _grabArea.PointerPressed += OnDragHandlePointerPressed;
        if (_headerHost is not null)
            _headerHost.PointerPressed += OnDragHandlePointerPressed;
        if (_sheetHost is not null)
            _sheetHost.SizeChanged += OnSheetHostSizeChanged;
    }

    private void UnhookTemplateEvents()
    {
        if (_scrim is not null)
            _scrim.PointerPressed -= OnScrimPointerPressed;
        if (_grabArea is not null)
            _grabArea.PointerPressed -= OnDragHandlePointerPressed;
        if (_headerHost is not null)
            _headerHost.PointerPressed -= OnDragHandlePointerPressed;
        if (_sheetHost is not null)
            _sheetHost.SizeChanged -= OnSheetHostSizeChanged;
    }

    private void OnSheetHostSizeChanged(object? sender, SizeChangedEventArgs e) => ApplyAnimationState();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsOpenProperty)
        {
            bool open = IsOpen;
            if (open)
            {
                if (_rootOverlay is not null)
                {
                    _rootOverlay.IsVisible = true;
                    _rootOverlay.IsHitTestVisible = true;
                }

                _dragPointerId = null;
                UnhookDragTopLevel();
                _dragSpring.Snap(0.0);
                _currentDragY = 0.0;

                HookEscapeKey();
                _slideSpring.Target = 1.0;

                if (!_isAttached || TopLevel.GetTopLevel(this) is null)
                {
                    _slideSpring.Snap(1.0);
                    ApplyAnimationState();
                }
                else
                {
                    StartSpringLoop();
                }

                Opened?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                UnhookEscapeKey();
                UnhookDragTopLevel();
                _dragPointerId = null;
                _slideSpring.Target = 0.0;

                if (!_isAttached || TopLevel.GetTopLevel(this) is null)
                {
                    _slideSpring.Snap(0.0);
                    _dragSpring.Snap(0.0);
                    ApplyAnimationState();
                }
                else
                {
                    StartSpringLoop();
                }

                Closed?.Invoke(this, EventArgs.Empty);
            }
        }
        else if (change.Property == DetentProperty)
        {
            UpdateDetentSizing();
        }
        else if (change.Property == HeaderProperty
                 || change.Property == ShowGrabHandleProperty
                 || change.Property == SurfaceStyleProperty
                 || change.Property == CornerRadiusProperty
                 || change.Property == DismissOnDragDownProperty)
        {
            UpdateVisualAppearance();
        }
    }

    private void UpdateDetentSizing()
    {
        if (_sheetHost is null)
            return;

        double hostH = Bounds.Height;
        switch (Detent)
        {
            case GlassSheetDetent.Fitted:
                _sheetHost.Height = double.NaN;
                _sheetHost.MaxHeight = hostH > 0 ? Math.Max(180.0, hostH * 0.90) : double.PositiveInfinity;
                break;

            case GlassSheetDetent.Large:
                _sheetHost.Height = hostH > 0 ? Math.Max(320.0, hostH * 0.88) : 560.0;
                _sheetHost.MaxHeight = hostH > 0 ? Math.Max(320.0, hostH * 0.94) : double.PositiveInfinity;
                break;

            default: // Medium
                _sheetHost.Height = hostH > 0 ? Math.Max(240.0, hostH * 0.50) : 360.0;
                _sheetHost.MaxHeight = hostH > 0 ? Math.Max(240.0, hostH * 0.90) : double.PositiveInfinity;
                break;
        }
    }

    private void UpdateVisualAppearance()
    {
        bool dark = GlassPalette.IsDark(this);
        bool useGlass = SurfaceStyle == GlassSurfaceStyle.Glass;

        if (_scrim is not null)
            _scrim.Background = new SolidColorBrush(GlassPalette.ModalScrim(dark));

        if (_sheetHost is not null)
            GlassTheme.SetSurfaceStyle(_sheetHost, SurfaceStyle);

        if (_glassSurface is not null)
        {
            _glassSurface.IsVisible = useGlass;
            if (useGlass)
            {
                _glassSurface.CornerRadius = CornerRadius;
                _glassSurface.CornerSmoothing = 1.0;
                _glassSurface.IsOverlayPlatter = true;
            }
        }

        if (_solidCard is not null)
        {
            _solidCard.IsVisible = !useGlass;
            _solidCard.CornerRadius = CornerRadius;
            if (!useGlass)
            {
                _solidCard.Background = new SolidColorBrush(GlassPalette.SolidCard(dark));
                _solidCard.BorderThickness = new Thickness(0);
                _solidCard.BorderBrush = Brushes.Transparent;
                _solidCard.BoxShadow = new BoxShadows(new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = 12,
                    Blur = 32,
                    Spread = 0,
                    Color = dark ? Color.FromArgb(140, 0, 0, 0) : Color.FromArgb(36, 0, 0, 0)
                });
            }
        }

        if (_grabArea is not null)
        {
            _grabArea.IsVisible = ShowGrabHandle;
            _grabArea.Cursor = DismissOnDragDown ? new Cursor(StandardCursorType.SizeNorthSouth) : null;
        }

        if (_grabHandle is not null)
            _grabHandle.Background = new SolidColorBrush(GlassPalette.GrabHandle(dark));

        if (_headerHost is not null)
            _headerHost.IsVisible = Header is not null;

        if (_headerPresenter is not null)
            _headerPresenter.Foreground = new SolidColorBrush(GlassPalette.Label(dark));

        if (_headerDivider is not null)
            _headerDivider.Background = new SolidColorBrush(GlassPalette.Divider(dark));

        if (_contentPresenter is not null)
            _contentPresenter.Foreground = new SolidColorBrush(GlassPalette.Label(dark));
    }

    // --- Backdrop & Escape Dismissal ---

    private void OnScrimPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsOpen || !DismissOnBackdropClick)
            return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        SetCurrentValue(IsOpenProperty, false);
        e.Handled = true;
    }

    private void HookEscapeKey()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null || ReferenceEquals(topLevel, _hookedKeyTopLevel))
            return;

        UnhookEscapeKey();
        _hookedKeyTopLevel = topLevel;
        topLevel.AddHandler(InputElement.KeyDownEvent, OnTopLevelKeyDown, RoutingStrategies.Tunnel, true);
    }

    private void UnhookEscapeKey()
    {
        if (_hookedKeyTopLevel is null)
            return;
        _hookedKeyTopLevel.RemoveHandler(InputElement.KeyDownEvent, OnTopLevelKeyDown);
        _hookedKeyTopLevel = null;
    }

    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        if (!IsOpen || e.Key != Key.Escape)
            return;

        SetCurrentValue(IsOpenProperty, false);
        e.Handled = true;
    }

    // --- Interactive Grab-Handle Drag Down with Spring Bounce / Dismiss ---

    private void OnDragHandlePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsOpen || !DismissOnDragDown || _dragPointerId is not null)
            return;
        if (e.Handled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        Visual reference = (Visual?)TopLevel.GetTopLevel(this) ?? this;
        _dragPointerId = e.Pointer.Id;
        _dragStartY = e.GetPosition(reference).Y;
        _lastPointerY = _dragStartY;
        _lastPointerUtc = DateTime.UtcNow;
        _currentDragY = 0.0;
        _dragVelocityY = 0.0;
        _dragSpring.Snap(0.0);

        HookDragTopLevel();
        e.Handled = true;
    }

    private void OnDragPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragPointerId is null || e.Pointer.Id != _dragPointerId.Value)
            return;

        Visual reference = (Visual?)_hookedDragTopLevel ?? this;
        double currentY = e.GetPosition(reference).Y;
        DateTime now = DateTime.UtcNow;
        double dt = (now - _lastPointerUtc).TotalSeconds;
        if (dt > 0.001)
            _dragVelocityY = (currentY - _lastPointerY) / dt;
        _lastPointerY = currentY;
        _lastPointerUtc = now;

        double rawDelta = currentY - _dragStartY;
        _currentDragY = rawDelta >= 0.0
            ? rawDelta
            : -24.0 * Math.Tanh(-rawDelta / 120.0);

        _dragSpring.Snap(_currentDragY);
        ApplyAnimationState();
    }

    private void OnDragPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_dragPointerId is null || e.Pointer.Id != _dragPointerId.Value)
            return;
        FinishDrag();
    }

    private void OnDragPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_dragPointerId is not null)
            FinishDrag();
    }

    private void FinishDrag()
    {
        _dragPointerId = null;
        UnhookDragTopLevel();

        double sheetH = ResolveSheetTravelHeight();
        double dismissThreshold = Math.Max(64.0, sheetH * 0.25);

        if (_currentDragY > dismissThreshold || (_currentDragY > 36.0 && _dragVelocityY > 650.0))
        {
            // Continue sliding seamlessly from the release offset without jumping back.
            double travel = sheetH + 32.0;
            double remainingProgress = Math.Clamp(1.0 - _currentDragY / travel, 0.0, 1.0);
            _slideSpring.Snap(remainingProgress);
            _dragSpring.Snap(0.0);
            _currentDragY = 0.0;
            SetCurrentValue(IsOpenProperty, false);
        }
        else
        {
            _dragSpring.Snap(_currentDragY);
            _dragSpring.Target = 0.0;
            _currentDragY = 0.0;
            StartSpringLoop();
        }
    }

    private void HookDragTopLevel()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null || ReferenceEquals(topLevel, _hookedDragTopLevel))
            return;

        UnhookDragTopLevel();
        _hookedDragTopLevel = topLevel;
        topLevel.AddHandler(PointerMovedEvent, OnDragPointerMoved, RoutingStrategies.Tunnel, true);
        topLevel.AddHandler(PointerReleasedEvent, OnDragPointerReleased, RoutingStrategies.Tunnel, true);
        topLevel.AddHandler(PointerCaptureLostEvent, OnDragPointerCaptureLost, RoutingStrategies.Tunnel, true);
    }

    private void UnhookDragTopLevel()
    {
        if (_hookedDragTopLevel is null)
            return;
        _hookedDragTopLevel.RemoveHandler(PointerMovedEvent, OnDragPointerMoved);
        _hookedDragTopLevel.RemoveHandler(PointerReleasedEvent, OnDragPointerReleased);
        _hookedDragTopLevel.RemoveHandler(PointerCaptureLostEvent, OnDragPointerCaptureLost);
        _hookedDragTopLevel = null;
    }

    // --- VSync Slide & Bounce Animation ---

    private double ResolveSheetTravelHeight()
    {
        if (_sheetHost is not null && _sheetHost.Bounds.Height > 20.0)
            return _sheetHost.Bounds.Height;
        if (Bounds.Height > 20.0)
            return Bounds.Height * 0.5;
        return 360.0;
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

        bool active = _slideSpring.Step(dt);
        if (_dragPointerId is null)
            active |= _dragSpring.Step(dt);

        ApplyAnimationState();

        if (active && TopLevel.GetTopLevel(this) is { } topLevel)
            topLevel.RequestAnimationFrame(OnAnimationFrame);
        else
            _springRunning = false;
    }

    private void ApplyAnimationState()
    {
        double p = Math.Clamp(_slideSpring.Value, 0.0, 1.08);
        bool visible = IsOpen || p > 0.004;

        IsHitTestVisible = IsOpen;
        if (_rootOverlay is not null)
        {
            _rootOverlay.IsVisible = visible;
            _rootOverlay.IsHitTestVisible = IsOpen;
        }

        double travel = ResolveSheetTravelHeight() + 32.0;
        double dragY = _dragSpring.Value;
        double translateY = (1.0 - p) * travel + dragY;

        if (_scrim is not null)
        {
            double dragFade = 1.0 - Math.Clamp(Math.Max(0.0, dragY) / travel, 0.0, 0.75);
            _scrim.Opacity = Math.Clamp(p * dragFade, 0.0, 1.0);
        }

        if (_sheetHost is not null)
        {
            _sheetHost.RenderTransform = Math.Abs(translateY) < 0.05
                ? null
                : new TranslateTransform(0.0, translateY);
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassSheet>((parent, scope) =>
        {
            var scrim = new Border
            {
                Name = "PART_Scrim",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            }.RegisterInNameScope(scope);

            var glassSurface = new GlassChromeSurface
            {
                Name = "PART_GlassSurface",
                IsHitTestVisible = false,
                CornerRadius = new CornerRadius(38),
                CornerSmoothing = 1.0,
                IsOverlayPlatter = true,
                ClipToBounds = false
            }.RegisterInNameScope(scope);
            Grid.SetRowSpan(glassSurface, 3);

            var solidCard = new Border
            {
                Name = "PART_SolidCard",
                IsHitTestVisible = false,
                CornerRadius = new CornerRadius(38),
                IsVisible = false
            }.RegisterInNameScope(scope);
            Grid.SetRowSpan(solidCard, 3);

            var grabHandle = new Border
            {
                Name = "PART_GrabHandle",
                Width = 36.0,
                Height = 5.0,
                CornerRadius = new CornerRadius(999),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var grabArea = new Border
            {
                Name = "PART_GrabArea",
                Height = 28.0,
                Background = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Child = grabHandle
            }.RegisterInNameScope(scope);
            Grid.SetRow(grabArea, 0);

            var headerPresenter = new ContentPresenter
            {
                Name = "PART_HeaderPresenter",
                FontSize = 17.0,
                FontWeight = FontWeight.SemiBold,
                Margin = new Thickness(20, 4, 20, 12),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(HeaderProperty)
            }.RegisterInNameScope(scope);

            var headerDivider = new Border
            {
                Name = "PART_HeaderDivider",
                Height = 0.5,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var headerHost = new StackPanel
            {
                Name = "PART_HeaderHost",
                Orientation = Orientation.Vertical,
                Background = Brushes.Transparent,
                IsVisible = false,
                Children = { headerPresenter, headerDivider }
            }.RegisterInNameScope(scope);
            Grid.SetRow(headerHost, 1);

            var contentPresenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(ContentProperty),
                [!ContentPresenter.ContentTemplateProperty] = new TemplateBinding(ContentTemplateProperty),
                [!ContentPresenter.PaddingProperty] = new TemplateBinding(PaddingProperty),
                [!ContentPresenter.HorizontalContentAlignmentProperty] = new TemplateBinding(HorizontalContentAlignmentProperty),
                [!ContentPresenter.VerticalContentAlignmentProperty] = new TemplateBinding(VerticalContentAlignmentProperty)
            }.RegisterInNameScope(scope);
            Grid.SetRow(contentPresenter, 2);

            var sheetHost = new Grid
            {
                Name = "PART_SheetHost",
                RowDefinitions = RowDefinitions.Parse("Auto,Auto,*"),
                Margin = new Thickness(10, 0, 10, 10),
                MaxWidth = 580.0,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Bottom,
                ClipToBounds = false,
                Children = { glassSurface, solidCard, grabArea, headerHost, contentPresenter }
            }.RegisterInNameScope(scope);

            var rootOverlay = new Grid
            {
                Name = "PART_RootOverlay",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                ClipToBounds = false,
                IsVisible = false,
                Children = { scrim, sheetHost }
            }.RegisterInNameScope(scope);

            return rootOverlay;
        });
}
