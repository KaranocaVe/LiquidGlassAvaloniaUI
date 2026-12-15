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
/// Apple iOS 27 Liquid Glass slider (<c>6</c> pt track, <c>37 × 24</c> pt resting pill thumb).
/// Uses zero shaders at rest; on press or drag (or when <see cref="IsLensLifted"/> is true),
/// the thumb lifts and expands <c>1.55×</c> (<c>57.35 × 37.20</c> pt) into a crystal-clear
/// <c>_UILiquidLensView</c> with paraxial refraction, dark-mode smoked lift, vertical cos³
/// specular lobes, and native inner shadow.
/// </summary>
public class GlassSlider : TemplatedControl
{
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<GlassSlider, double>(
            nameof(Value),
            0.5,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<GlassSlider, double>(nameof(Minimum), 0.0);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<GlassSlider, double>(nameof(Maximum), 1.0);

    public static readonly StyledProperty<int> DivisionsProperty =
        AvaloniaProperty.Register<GlassSlider, int>(nameof(Divisions), 0);

    public static readonly StyledProperty<Color?> ActiveColorProperty =
        AvaloniaProperty.Register<GlassSlider, Color?>(nameof(ActiveColor), null);

    public static readonly StyledProperty<Color?> InactiveColorProperty =
        AvaloniaProperty.Register<GlassSlider, Color?>(nameof(InactiveColor), null);

    public static readonly StyledProperty<bool> IsLensLiftedProperty =
        AvaloniaProperty.Register<GlassSlider, bool>(nameof(IsLensLifted), false);

    public static readonly RoutedEvent<RoutedEventArgs> ValueChangedEvent =
        RoutedEvent.Register<GlassSlider, RoutedEventArgs>(nameof(ValueChanged), RoutingStrategies.Bubble);

    // Exact iOS 27 _UISliderGlassVisualElement dimensions (1.55x expansion)
    private const double ControlHeight = 40.0;
    private const double TrackHeight = 6.0;
    private const double RestThumbW = 37.0;
    private const double RestThumbH = 24.0;
    private const double LiftScale = 1.55;

    static GlassSlider()
    {
        FocusableProperty.OverrideDefaultValue<GlassSlider>(true);
        ClipToBoundsProperty.OverrideDefaultValue<GlassSlider>(false);
        CursorProperty.OverrideDefaultValue<GlassSlider>(new Cursor(StandardCursorType.Hand));
        HeightProperty.OverrideDefaultValue<GlassSlider>(ControlHeight);
        MinWidthProperty.OverrideDefaultValue<GlassSlider>(120.0);
        TemplateProperty.OverrideDefaultValue<GlassSlider>(CreateDefaultTemplate());
    }

    private Border? _inactiveTrack;
    private Border? _activeTrack;
    private Border? _restingThumb;
    private GlassLensOverlay? _liftedLens;

    private SpringScalar _normSpring = new(stiffness: 650.0, dampingRatio: 0.84, epsilon: 0.0005);
    private SpringScalar _liftSpring = new(stiffness: 420.0, dampingRatio: 0.72, epsilon: 0.002);
    private bool _springRunning;
    private TimeSpan _lastFrameTime;

    private int? _activePointerId;
    private TopLevel? _hookedTopLevel;

    public GlassSlider()
    {
        _normSpring.Snap(ComputeNormalized(Value));
        _liftSpring.Snap(0.0);
    }

    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public int Divisions
    {
        get => GetValue(DivisionsProperty);
        set => SetValue(DivisionsProperty, value);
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

    public event EventHandler<RoutedEventArgs>? ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    private double ComputeNormalized(double val)
    {
        double span = Maximum - Minimum;
        if (span <= 1e-9) return 0.0;
        return Math.Clamp((val - Minimum) / span, 0.0, 1.0);
    }

    private double SnapValue(double raw)
    {
        double clamped = Math.Clamp(raw, Minimum, Maximum);
        if (Divisions > 0 && Maximum > Minimum)
        {
            double step = (Maximum - Minimum) / Divisions;
            double idx = Math.Round((clamped - Minimum) / step);
            clamped = Math.Clamp(Minimum + idx * step, Minimum, Maximum);
        }
        return clamped;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _inactiveTrack = e.NameScope.Find<Border>("PART_InactiveTrack");
        _activeTrack = e.NameScope.Find<Border>("PART_ActiveTrack");
        _restingThumb = e.NameScope.Find<Border>("PART_RestingThumb");
        _liftedLens = e.NameScope.Find<GlassLensOverlay>("PART_LiftedLens");

        _normSpring.Snap(ComputeNormalized(Value));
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

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateVisuals();
    }

    private void OnThemeChanged(object? sender, EventArgs e) => UpdateVisuals();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ValueProperty || change.Property == MinimumProperty || change.Property == MaximumProperty)
        {
            double norm = ComputeNormalized(Value);
            _normSpring.Target = norm;
            if (_activePointerId is null && TopLevel.GetTopLevel(this) is null)
                _normSpring.Snap(norm);
            else if (TopLevel.GetTopLevel(this) is not null)
                StartSpringLoop();

            UpdateVisuals();
            if (change.Property == ValueProperty)
                RaiseEvent(new RoutedEventArgs(ValueChangedEvent, this));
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
        if (!IsEnabled || Maximum <= Minimum) return;

        double step = Divisions > 0 ? (Maximum - Minimum) / Divisions : (Maximum - Minimum) / 10.0;
        switch (e.Key)
        {
            case Key.Right:
            case Key.Up:
                SetCurrentValue(ValueProperty, SnapValue(Value + step));
                e.Handled = true;
                break;
            case Key.Left:
            case Key.Down:
                SetCurrentValue(ValueProperty, SnapValue(Value - step));
                e.Handled = true;
                break;
            case Key.Home:
                SetCurrentValue(ValueProperty, Minimum);
                e.Handled = true;
                break;
            case Key.End:
                SetCurrentValue(ValueProperty, Maximum);
                e.Handled = true;
                break;
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsEnabled || _activePointerId is not null) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        _activePointerId = e.Pointer.Id;
        _liftSpring.Target = 1.0;
        UpdateFromPointer(e.GetPosition(this).X);
        HookTopLevel();
        e.Pointer.Capture(this);
        StartSpringLoop();
        e.Handled = true;
    }

    private void OnTopLevelPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_activePointerId is null || e.Pointer.Id != _activePointerId.Value) return;
        UpdateFromPointer(e.GetPosition(this).X);
        StartSpringLoop();
    }

    private void OnTopLevelPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_activePointerId is null || e.Pointer.Id != _activePointerId.Value) return;
        EndDrag();
        if (ReferenceEquals(e.Pointer.Captured, this))
            e.Pointer.Capture(null);
    }

    private void OnTopLevelPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_activePointerId is not null)
            EndDrag();
    }

    private void EndDrag()
    {
        if (_activePointerId is null) return;
        _activePointerId = null;
        UnhookTopLevel();
        _liftSpring.Target = IsLensLifted ? 1.0 : 0.0;
        StartSpringLoop();
    }

    private void UpdateFromPointer(double localX)
    {
        double w = Bounds.Width;
        double pad = RestThumbW * 0.5;
        double usable = Math.Max(1.0, w - pad * 2.0);
        double norm = Math.Clamp((localX - pad) / usable, 0.0, 1.0);
        double raw = Minimum + norm * (Maximum - Minimum);
        double snapped = SnapValue(raw);
        if (Math.Abs(snapped - Value) > 1e-9)
            SetCurrentValue(ValueProperty, snapped);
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
            _normSpring.Snap(_normSpring.Target);
            _liftSpring.Snap(_liftSpring.Target);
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

        bool active = _normSpring.Step(dt) | _liftSpring.Step(dt);
        UpdateVisuals();

        if (active && TopLevel.GetTopLevel(this) is { } tl)
            tl.RequestAnimationFrame(OnAnimationFrame);
        else
            _springRunning = false;
    }

    private void UpdateVisuals()
    {
        bool dark = GlassPalette.IsDark(this);
        Opacity = IsEnabled ? 1.0 : 0.5;

        double totalW = Bounds.Width > 0 ? Bounds.Width : 220.0;
        double totalH = Bounds.Height > 0 ? Bounds.Height : ControlHeight;
        double pad = RestThumbW * 0.5;
        double usable = Math.Max(1.0, totalW - pad * 2.0);
        double norm = Math.Clamp(_normSpring.Value, 0.0, 1.0);
        double lift = Math.Clamp(_liftSpring.Value, 0.0, 1.0);

        double trackTop = (totalH - TrackHeight) * 0.5;
        double thumbCenterX = pad + norm * usable;
        double thumbCenterY = totalH * 0.5;

        if (_inactiveTrack is not null)
        {
            _inactiveTrack.Background = new SolidColorBrush(InactiveColor ?? GlassPalette.SliderInactiveTrack(dark));
            _inactiveTrack.BorderThickness = new Thickness(0.5);
            _inactiveTrack.BorderBrush = new SolidColorBrush(dark
                ? Color.FromArgb(24, 255, 255, 255)
                : Color.FromArgb(18, 0, 0, 0));
            _inactiveTrack.Width = totalW;
            _inactiveTrack.Height = TrackHeight;
            Canvas.SetLeft(_inactiveTrack, 0);
            Canvas.SetTop(_inactiveTrack, trackTop);
        }

        if (_activeTrack is not null)
        {
            _activeTrack.IsVisible = norm > 0.0005;
            _activeTrack.Background = new SolidColorBrush(ActiveColor ?? GlassPalette.Accent(dark));
            _activeTrack.Width = Math.Clamp(thumbCenterX, TrackHeight, totalW);
            _activeTrack.Height = TrackHeight;
            Canvas.SetLeft(_activeTrack, 0);
            Canvas.SetTop(_activeTrack, trackTop);
        }

        // Velocity-driven subtle horizontal jelly stretch during fast drags
        double velStretch = Math.Clamp(Math.Abs(_normSpring.Velocity) * 1.4 * lift, 0.0, 5.5);
        double scale = 1.0 + (LiftScale - 1.0) * lift;
        double thumbW = RestThumbW * scale + velStretch;
        double thumbH = Math.Max(RestThumbH, RestThumbH * scale - velStretch * 0.25);

        if (_restingThumb is not null)
        {
            double solidAlpha = Math.Clamp(1.0 - lift * 1.40, 0.0, 1.0);
            _restingThumb.IsVisible = solidAlpha > 0.01;
            _restingThumb.Opacity = solidAlpha;
            _restingThumb.Width = thumbW;
            _restingThumb.Height = thumbH;
            _restingThumb.CornerRadius = new CornerRadius(thumbH * 0.5);
            Canvas.SetLeft(_restingThumb, thumbCenterX - thumbW * 0.5);
            Canvas.SetTop(_restingThumb, thumbCenterY - thumbH * 0.5);
        }

        if (_liftedLens is not null)
        {
            bool showLens = lift > 0.02;
            _liftedLens.IsVisible = showLens;
            if (showLens)
            {
                _liftedLens.Width = thumbW;
                _liftedLens.Height = thumbH;
                _liftedLens.CornerRadiusDip = thumbH * 0.5;
                _liftedLens.Opacity = 1.0;
                _liftedLens.Configure(LiquidGlassLensParams.ForSlider(dark, (float)lift));
                Canvas.SetLeft(_liftedLens, thumbCenterX - thumbW * 0.5);
                Canvas.SetTop(_liftedLens, thumbCenterY - thumbH * 0.5);
            }
        }
    }

    internal void SetAnimationStateForTest(double norm, double lift)
    {
        _normSpring.Snap(Math.Clamp(norm, 0.0, 1.0));
        _liftSpring.Snap(Math.Clamp(lift, 0.0, 1.0));
        UpdateVisuals();
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassSlider>((_, scope) =>
        {
            var inactive = new Border
            {
                Name = "PART_InactiveTrack",
                Height = TrackHeight,
                CornerRadius = new CornerRadius(TrackHeight * 0.5),
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var active = new Border
            {
                Name = "PART_ActiveTrack",
                Height = TrackHeight,
                CornerRadius = new CornerRadius(TrackHeight * 0.5),
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var resting = new Border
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

            var lens = new GlassLensOverlay
            {
                Name = "PART_LiftedLens",
                CornerRadiusDip = 20.0,
                IsVisible = false
            }.RegisterInNameScope(scope);

            // Z-order: tracks -> crystal lens -> white resting thumb ON TOP (dissolves cleanly without contaminating lens backdrop!)
            return new Canvas
            {
                ClipToBounds = false,
                Background = Brushes.Transparent,
                Children = { inactive, active, lens, resting }
            };
        });
}
