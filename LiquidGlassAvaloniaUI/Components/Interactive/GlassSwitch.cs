using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 27 Liquid Glass switch (<c>63 × 28</c> pt track, <c>37 × 24</c> pt resting pill).
/// Uses zero active shaders at rest; on press or horizontal drag (or when <see cref="IsLensLifted"/> is true),
/// the thumb lifts into a crystal-clear <c>58 × 38.33</c> pt <c>_UILiquidLensView</c> with Apple's exact
/// concave platter pinch, outer 0.7pt track meniscus catch, dark-mode diffuse lift, vertical cos³ specular
/// lobes, and top inner shadow.
/// </summary>
public class GlassSwitch : TemplatedControl
{
    public static readonly StyledProperty<bool> IsCheckedProperty =
        AvaloniaProperty.Register<GlassSwitch, bool>(
            nameof(IsChecked),
            false,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<Color?> ActiveColorProperty =
        AvaloniaProperty.Register<GlassSwitch, Color?>(nameof(ActiveColor), null);

    public static readonly StyledProperty<Color?> InactiveColorProperty =
        AvaloniaProperty.Register<GlassSwitch, Color?>(nameof(InactiveColor), null);

    public static readonly StyledProperty<bool> IsLensLiftedProperty =
        AvaloniaProperty.Register<GlassSwitch, bool>(nameof(IsLensLifted), false);

    public static readonly RoutedEvent<RoutedEventArgs> IsCheckedChangedEvent =
        RoutedEvent.Register<GlassSwitch, RoutedEventArgs>(nameof(IsCheckedChanged), RoutingStrategies.Bubble);

    // Exact iOS 27 UISwitchModernVisualElement geometry
    private const double TrackWidth = 63.0;
    private const double TrackHeight = 28.0;
    private const double RestThumbW = 37.0;
    private const double RestThumbH = 24.0;
    private const double RestInset = 2.0;
    private const double LiftThumbW = 58.0;
    private const double LiftThumbH = 38.33;
    private const double MaxRubberBand = 12.0;

    static GlassSwitch()
    {
        FocusableProperty.OverrideDefaultValue<GlassSwitch>(true);
        ClipToBoundsProperty.OverrideDefaultValue<GlassSwitch>(false);
        CursorProperty.OverrideDefaultValue<GlassSwitch>(new Cursor(StandardCursorType.Hand));
        WidthProperty.OverrideDefaultValue<GlassSwitch>(TrackWidth);
        HeightProperty.OverrideDefaultValue<GlassSwitch>(TrackHeight);
        TemplateProperty.OverrideDefaultValue<GlassSwitch>(CreateDefaultTemplate());
    }

    private Border? _track;
    private Border? _restingThumb;
    private GlassLensOverlay? _liftedLens;

    private SpringScalar _posSpring = new(stiffness: 340.0, dampingRatio: 0.78, epsilon: 0.002);
    private SpringScalar _liftSpring = new(stiffness: 420.0, dampingRatio: 0.72, epsilon: 0.002);
    private SpringScalar _rubberSpring = new(stiffness: 380.0, dampingRatio: 0.70, epsilon: 0.05);

    private bool _springRunning;
    private TimeSpan _lastFrameTime;
    private double _tapBloomRemaining;

    private int? _activePointerId;
    private TopLevel? _hookedTopLevel;
    private Point _pressStart;
    private double _dragStartPos;
    private double _dragTotalDist;
    private double _lastDragX;
    private double _lastDragVel;
    private DateTime _lastDragTime;

    public GlassSwitch()
    {
        _posSpring.Snap(0.0);
        _liftSpring.Snap(0.0);
        _rubberSpring.Snap(0.0);
    }

    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    public Color? ActiveColor
    {
        get => GetValue(ActiveColorProperty);
        set => SetValue(ActiveColorProperty, value);
    }

    public Color? InactiveColor
    {
        get => GetValue(InactiveColorProperty);
        set => SetValue(InactiveColorProperty, value);
    }

    public bool IsLensLifted
    {
        get => GetValue(IsLensLiftedProperty);
        set => SetValue(IsLensLiftedProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? IsCheckedChanged
    {
        add => AddHandler(IsCheckedChangedEvent, value);
        remove => RemoveHandler(IsCheckedChangedEvent, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _track = e.NameScope.Find<Border>("PART_Track");
        _restingThumb = e.NameScope.Find<Border>("PART_RestingThumb");
        _liftedLens = e.NameScope.Find<GlassLensOverlay>("PART_LiftedLens");

        _posSpring.Snap(IsChecked ? 1.0 : 0.0);
        _liftSpring.Snap(IsLensLifted ? 1.0 : 0.0);
        UpdateVisuals();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeChanged;
        UpdateVisuals();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeChanged;
        UnhookTopLevel();
        _activePointerId = null;
        _springRunning = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeChanged(object? sender, EventArgs e) => UpdateVisuals();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsCheckedProperty)
        {
            if (_activePointerId is null)
            {
                _posSpring.Target = IsChecked ? 1.0 : 0.0;
                if (TopLevel.GetTopLevel(this) is not null)
                    StartSpringLoop();
                else
                    _posSpring.Snap(_posSpring.Target);
            }
            UpdateVisuals();
            RaiseEvent(new RoutedEventArgs(IsCheckedChangedEvent, this));
        }
        else if (change.Property == IsLensLiftedProperty)
        {
            double target = (IsLensLifted || _activePointerId is not null) ? 1.0 : 0.0;
            _liftSpring.Target = target;
            if (TopLevel.GetTopLevel(this) is not null && !IsLensLifted)
                StartSpringLoop();
            else
                _liftSpring.Snap(target);
            UpdateVisuals();
        }
        else if (change.Property == ActiveColorProperty
                 || change.Property == InactiveColorProperty
                 || change.Property == IsEnabledProperty)
        {
            UpdateVisuals();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled) return;
        if (e.Key == Key.Space || e.Key == Key.Enter)
        {
            SetCurrentValue(IsCheckedProperty, !IsChecked);
            e.Handled = true;
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsEnabled || _activePointerId is not null) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        _activePointerId = e.Pointer.Id;
        _pressStart = e.GetPosition(this);
        _lastDragX = _pressStart.X;
        _lastDragTime = DateTime.UtcNow;
        _lastDragVel = 0;
        _dragStartPos = _posSpring.Value;
        _dragTotalDist = 0;

        _liftSpring.Target = 1.0;
        HookTopLevel();
        e.Pointer.Capture(this);
        StartSpringLoop();
        e.Handled = true;
    }

    private void OnTopLevelPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_activePointerId is null || e.Pointer.Id != _activePointerId.Value) return;

        Point pt = e.GetPosition(this);
        double dx = pt.X - _pressStart.X;
        _dragTotalDist = Math.Max(_dragTotalDist, Math.Abs(dx));

        var now = DateTime.UtcNow;
        double dt = Math.Max(0.004, (now - _lastDragTime).TotalSeconds);
        _lastDragVel = (pt.X - _lastDragX) / dt;
        _lastDragX = pt.X;
        _lastDragTime = now;

        double runway = TrackWidth - RestThumbW - RestInset * 2.0;
        if (_dragTotalDist >= 3.0)
        {
            double raw = _dragStartPos + dx / runway;
            double clamped = Math.Clamp(raw, 0.0, 1.0);
            _posSpring.Snap(clamped);

            double overhangPx = (raw - clamped) * runway;
            double absOver = Math.Abs(overhangPx);
            double rubber = absOver > 0.01
                ? Math.Sign(overhangPx) * MaxRubberBand * (1.0 - 1.0 / (1.0 + 0.55 * absOver / MaxRubberBand))
                : 0.0;
            _rubberSpring.Target = rubber;
            UpdateVisuals();
            StartSpringLoop();
        }
    }

    private void OnTopLevelPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_activePointerId is null || e.Pointer.Id != _activePointerId.Value) return;
        CompleteGesture(cancelled: false);
        if (ReferenceEquals(e.Pointer.Captured, this))
            e.Pointer.Capture(null);
    }

    private void OnTopLevelPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_activePointerId is not null)
            CompleteGesture(cancelled: true);
    }

    private void CompleteGesture(bool cancelled)
    {
        if (_activePointerId is null) return;
        _activePointerId = null;
        UnhookTopLevel();

        bool nextState = IsChecked;
        bool wasTap = false;
        if (!cancelled)
        {
            if (_dragTotalDist < 5.0 && Math.Abs(_lastDragVel) <= 200.0)
            {
                nextState = !IsChecked;
                wasTap = true;
            }
            else if (Math.Abs(_lastDragVel) > 200.0)
                nextState = _lastDragVel > 0;
            else
                nextState = _posSpring.Target >= 0.5;
        }

        _posSpring.Target = nextState ? 1.0 : 0.0;
        _rubberSpring.Target = 0.0;
        if (wasTap && !IsLensLifted)
        {
            // Apple UISwitch quick-tap liquid crystal bloom pulse (0 -> 1 -> 0) synchronized with jump!
            _tapBloomRemaining = 0.16;
            _liftSpring.Target = 1.0;
        }
        else
        {
            _tapBloomRemaining = 0.0;
            _liftSpring.Target = IsLensLifted ? 1.0 : 0.0;
        }

        if (nextState != IsChecked)
            SetCurrentValue(IsCheckedProperty, nextState);

        StartSpringLoop();
    }

    private void HookTopLevel()
    {
        var tl = TopLevel.GetTopLevel(this);
        if (tl is null || ReferenceEquals(tl, _hookedTopLevel)) return;
        UnhookTopLevel();
        _hookedTopLevel = tl;
        tl.AddHandler(PointerMovedEvent, OnTopLevelPointerMoved, RoutingStrategies.Tunnel, true);
        tl.AddHandler(PointerReleasedEvent, OnTopLevelPointerReleased, RoutingStrategies.Tunnel, true);
        tl.AddHandler(PointerCaptureLostEvent, OnTopLevelPointerCaptureLost, RoutingStrategies.Tunnel, true);
    }

    private void UnhookTopLevel()
    {
        if (_hookedTopLevel is null) return;
        _hookedTopLevel.RemoveHandler(PointerMovedEvent, OnTopLevelPointerMoved);
        _hookedTopLevel.RemoveHandler(PointerReleasedEvent, OnTopLevelPointerReleased);
        _hookedTopLevel.RemoveHandler(PointerCaptureLostEvent, OnTopLevelPointerCaptureLost);
        _hookedTopLevel = null;
    }

    private void StartSpringLoop()
    {
        if (_springRunning) return;
        var tl = TopLevel.GetTopLevel(this);
        if (tl is null || !IsEffectivelyVisible)
        {
            _posSpring.Snap(_posSpring.Target);
            _liftSpring.Snap(_liftSpring.Target);
            _rubberSpring.Snap(_rubberSpring.Target);
            UpdateVisuals();
            return;
        }

        _springRunning = true;
        _lastFrameTime = TimeSpan.Zero;
        tl.RequestAnimationFrame(OnAnimationFrame);
    }

    private void OnAnimationFrame(TimeSpan frameTime)
    {
        if (!_springRunning) return;

        double dt = _lastFrameTime == TimeSpan.Zero
            ? 1.0 / 60.0
            : Math.Clamp((frameTime - _lastFrameTime).TotalSeconds, 0.001, 0.05);
        _lastFrameTime = frameTime;

        bool active = false;
        if (_tapBloomRemaining > 0.0)
        {
            _tapBloomRemaining -= dt;
            active = true;
            if (_tapBloomRemaining <= 0.0 && _activePointerId is null && !IsLensLifted)
                _liftSpring.Target = 0.0;
        }

        active |= _posSpring.Step(dt) | _liftSpring.Step(dt) | _rubberSpring.Step(dt);
        UpdateVisuals();

        if (active && TopLevel.GetTopLevel(this) is { } tl)
            tl.RequestAnimationFrame(OnAnimationFrame);
        else
            _springRunning = false;
    }

    private void UpdateVisuals()
    {
        bool dark = GlassPalette.IsDark(this);
        double pos = Math.Clamp(_posSpring.Value, 0.0, 1.0);
        double lift = Math.Clamp(_liftSpring.Value, 0.0, 1.0);
        double rubber = _rubberSpring.Value;

        Opacity = IsEnabled ? 1.0 : 0.5;

        if (_track is not null)
        {
            Color offCol = InactiveColor ?? GlassPalette.SwitchInactiveTrack(dark);
            Color onCol = ActiveColor ?? GlassPalette.Green(dark);
            _track.Background = new SolidColorBrush(LerpColor(offCol, onCol, pos));
        }

        // Exact iOS 27 pressed inset (2.0 -> 1.8333 pt) and symmetric 58 x 38.33 pt lens expansion
        double pressedInset = RestInset - 0.1667 * lift;
        double effectiveTravel = TrackWidth - RestThumbW - pressedInset * 2.0;
        double centerX = pressedInset + RestThumbW * 0.5 + pos * effectiveTravel + rubber * 0.65;
        double centerY = TrackHeight * 0.5;

        double w = RestThumbW + (LiftThumbW - RestThumbW) * lift;
        double h = RestThumbH + (LiftThumbH - RestThumbH) * lift;

        if (_restingThumb is not null)
        {
            double solidAlpha = Math.Clamp(1.0 - lift * 1.45, 0.0, 1.0);
            _restingThumb.IsVisible = solidAlpha > 0.01;
            _restingThumb.Opacity = solidAlpha;
            _restingThumb.Width = w;
            _restingThumb.Height = h;
            _restingThumb.CornerRadius = new CornerRadius(h * 0.5);
            Canvas.SetLeft(_restingThumb, centerX - w * 0.5);
            Canvas.SetTop(_restingThumb, centerY - h * 0.5);
        }

        if (_liftedLens is not null)
        {
            bool showLens = lift > 0.02;
            _liftedLens.IsVisible = showLens;
            if (showLens)
            {
                double stablePinch = 1.0 - (1.0 - lift) * (1.0 - lift);
                _liftedLens.Width = w;
                _liftedLens.Height = h;
                _liftedLens.CornerRadiusDip = h * 0.5;
                _liftedLens.Opacity = 1.0;
                _liftedLens.Configure(LiquidGlassLensParams.ForSwitch(dark, (float)stablePinch));
                Canvas.SetLeft(_liftedLens, centerX - w * 0.5);
                Canvas.SetTop(_liftedLens, centerY - h * 0.5);
            }
        }
    }

    private static Color LerpColor(Color a, Color b, double t) => Color.FromArgb(
        (byte)Math.Round(a.A + (b.A - a.A) * t),
        (byte)Math.Round(a.R + (b.R - a.R) * t),
        (byte)Math.Round(a.G + (b.G - a.G) * t),
        (byte)Math.Round(a.B + (b.B - a.B) * t));

    internal void SetAnimationStateForTest(double pos, double lift)
    {
        _posSpring.Snap(Math.Clamp(pos, 0.0, 1.0));
        _liftSpring.Snap(Math.Clamp(lift, 0.0, 1.0));
        UpdateVisuals();
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassSwitch>((_, scope) =>
        {
            var track = new Border
            {
                Name = "PART_Track",
                Width = TrackWidth,
                Height = TrackHeight,
                CornerRadius = new CornerRadius(TrackHeight * 0.5)
            }.RegisterInNameScope(scope);

            var restingThumb = new Border
            {
                Name = "PART_RestingThumb",
                Width = RestThumbW,
                Height = RestThumbH,
                CornerRadius = new CornerRadius(RestThumbH * 0.5),
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromArgb(22, 0, 0, 0)),
                BorderThickness = new Thickness(0.5),
                BoxShadow = new BoxShadows(new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = 2,
                    Blur = 6,
                    Color = Color.FromArgb(56, 0, 0, 0)
                }),
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var liftedLens = new GlassLensOverlay
            {
                Name = "PART_LiftedLens",
                Width = LiftThumbW,
                Height = LiftThumbH,
                CornerRadiusDip = LiftThumbH * 0.5,
                IsVisible = false
            }.RegisterInNameScope(scope);

            // Z-order: track -> crystal lens -> white resting thumb ON TOP (so white thumb dissolves smoothly without contaminating the lens backdrop!)
            return new Canvas
            {
                Width = TrackWidth,
                Height = TrackHeight,
                ClipToBounds = false,
                Background = Brushes.Transparent,
                Children = { track, liftedLens, restingThumb }
            };
        });
}
