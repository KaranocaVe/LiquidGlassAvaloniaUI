using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 27 paired <c>− / +</c> <see cref="GlassChromeSurface"/> stepper (<c>94 × 34</c> pt capsule)
/// with vector <see cref="GlassSymbol"/> icons, tactile press feedback, boundary dimming,
/// optional wrapping, and hold auto-repeat.
/// </summary>
public class GlassStepper : TemplatedControl
{
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<GlassStepper, double>(nameof(Value), 0.0, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<GlassStepper, double>(nameof(Minimum), 0.0);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<GlassStepper, double>(nameof(Maximum), 100.0);

    public static readonly StyledProperty<double> StepProperty =
        AvaloniaProperty.Register<GlassStepper, double>(nameof(Step), 1.0);

    public static readonly StyledProperty<bool> WrapsProperty =
        AvaloniaProperty.Register<GlassStepper, bool>(nameof(Wraps), false);

    public static readonly StyledProperty<bool> AutoRepeatProperty =
        AvaloniaProperty.Register<GlassStepper, bool>(nameof(AutoRepeat), true);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassStepper, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    public static readonly RoutedEvent<RoutedEventArgs> ValueChangedEvent =
        RoutedEvent.Register<GlassStepper, RoutedEventArgs>(nameof(ValueChanged), RoutingStrategies.Bubble);

    static GlassStepper()
    {
        WidthProperty.OverrideDefaultValue<GlassStepper>(94.0);
        HeightProperty.OverrideDefaultValue<GlassStepper>(34.0);
        CornerRadiusProperty.OverrideDefaultValue<GlassStepper>(new CornerRadius(999));
        ClipToBoundsProperty.OverrideDefaultValue<GlassStepper>(false);
        TemplateProperty.OverrideDefaultValue<GlassStepper>(CreateDefaultTemplate());
    }

    private GlassChromeSurface? _glass;
    private Border? _solidBg;
    private Border? _divider;
    private Border? _decBtn;
    private Border? _incBtn;
    private GlassSymbol? _decIcon;
    private GlassSymbol? _incIcon;
    private DispatcherTimer? _repeatTimer;
    private int _repeatDir;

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

    public double Step
    {
        get => GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    public bool Wraps
    {
        get => GetValue(WrapsProperty);
        set => SetValue(WrapsProperty, value);
    }

    public bool AutoRepeat
    {
        get => GetValue(AutoRepeatProperty);
        set => SetValue(AutoRepeatProperty, value);
    }

    public GlassSurfaceStyle? SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    private bool CanDecrement => IsEnabled && (Wraps || Value > Minimum + 1e-9);
    private bool CanIncrement => IsEnabled && (Wraps || Value < Maximum - 1e-9);

    public void Decrement()
    {
        if (!CanDecrement)
            return;
        double next = Value - Step;
        if (next < Minimum - 1e-9)
            next = Wraps ? Maximum : Minimum;
        SetCurrentValue(ValueProperty, Math.Round(Math.Clamp(next, Minimum, Maximum), 6));
    }

    public void Increment()
    {
        if (!CanIncrement)
            return;
        double next = Value + Step;
        if (next > Maximum + 1e-9)
            next = Wraps ? Minimum : Maximum;
        SetCurrentValue(ValueProperty, Math.Round(Math.Clamp(next, Minimum, Maximum), 6));
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _glass = e.NameScope.Find<GlassChromeSurface>("PART_Glass");
        _solidBg = e.NameScope.Find<Border>("PART_SolidBg");
        _divider = e.NameScope.Find<Border>("PART_Divider");
        _decBtn = e.NameScope.Find<Border>("PART_Dec");
        _incBtn = e.NameScope.Find<Border>("PART_Inc");
        _decIcon = _decBtn?.Child as GlassSymbol;
        _incIcon = _incBtn?.Child as GlassSymbol;

        HookSide(_decBtn, -1);
        HookSide(_incBtn, +1);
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
        StopRepeat();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeChanged(object? sender, EventArgs e) => UpdateVisuals();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty)
        {
            UpdateVisuals();
            RaiseEvent(new RoutedEventArgs(ValueChangedEvent, this));
        }
        else if (change.Property == MinimumProperty
                 || change.Property == MaximumProperty
                 || change.Property == WrapsProperty
                 || change.Property == SurfaceStyleProperty
                 || change.Property == GlassTheme.SurfaceStyleProperty
                 || change.Property == CornerRadiusProperty
                 || change.Property == IsEnabledProperty)
        {
            UpdateVisuals();
        }
    }

    private void HookSide(Border? side, int dir)
    {
        if (side is null)
            return;

        side.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(side).Properties.IsLeftButtonPressed)
                return;
            if ((dir < 0 && !CanDecrement) || (dir > 0 && !CanIncrement))
                return;

            side.RenderTransformOrigin = RelativePoint.Center;
            side.RenderTransform = new ScaleTransform(0.88, 0.88);
            if (dir < 0) Decrement(); else Increment();

            if (AutoRepeat)
                StartRepeat(dir);
            e.Handled = true;
        };

        side.PointerReleased += (_, _) =>
        {
            side.RenderTransform = null;
            StopRepeat();
        };

        side.PointerCaptureLost += (_, _) =>
        {
            side.RenderTransform = null;
            StopRepeat();
        };
    }

    private void StartRepeat(int dir)
    {
        StopRepeat();
        _repeatDir = dir;
        _repeatTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        _repeatTimer.Tick += OnRepeatTick;
        _repeatTimer.Start();
    }

    private void OnRepeatTick(object? sender, EventArgs e)
    {
        if (_repeatTimer is null)
            return;
        _repeatTimer.Interval = TimeSpan.FromMilliseconds(100);
        if (_repeatDir < 0) Decrement(); else Increment();
    }

    private void StopRepeat()
    {
        if (_repeatTimer is not null)
        {
            _repeatTimer.Stop();
            _repeatTimer.Tick -= OnRepeatTick;
            _repeatTimer = null;
        }
    }

    private void UpdateVisuals()
    {
        bool dark = GlassPalette.IsDark(this);
        var style = SurfaceStyle ?? GlassTheme.GetSurfaceStyle(this);
        bool useGlass = style == GlassSurfaceStyle.Glass;

        if (_glass is not null)
        {
            _glass.IsVisible = useGlass;
            if (useGlass)
            {
                _glass.CornerRadius = CornerRadius;
                _glass.CornerSmoothing = 1.0;
                _glass.IsInteractive = true;
                _glass.IsProminent = false;
                _glass.IsClearGlass = false;
                _glass.GlassTint = null;
            }
        }

        if (_solidBg is not null)
        {
            _solidBg.IsVisible = !useGlass;
            _solidBg.CornerRadius = CornerRadius;
            _solidBg.Background = new SolidColorBrush(GlassPalette.SolidWell(dark));
            _solidBg.BorderThickness = new Thickness(1.0);
            _solidBg.BorderBrush = new SolidColorBrush(GlassPalette.SolidWellBorder(dark));
        }

        if (_divider is not null)
            _divider.Background = new SolidColorBrush(GlassPalette.Divider(dark));

        var fg = new SolidColorBrush(GlassPalette.Label(dark));
        if (_decBtn is not null)
        {
            _decBtn.Opacity = CanDecrement ? 1.0 : 0.30;
            if (_decIcon is null)
            {
                _decIcon = GlassIcons.Minus(15, fg);
                _decIcon.HorizontalAlignment = HorizontalAlignment.Center;
                _decIcon.VerticalAlignment = VerticalAlignment.Center;
                _decBtn.Child = _decIcon;
            }
            else
            {
                _decIcon.Foreground = fg;
            }
        }

        if (_incBtn is not null)
        {
            _incBtn.Opacity = CanIncrement ? 1.0 : 0.30;
            if (_incIcon is null)
            {
                _incIcon = GlassIcons.Plus(15, fg);
                _incIcon.HorizontalAlignment = HorizontalAlignment.Center;
                _incIcon.VerticalAlignment = VerticalAlignment.Center;
                _incBtn.Child = _incIcon;
            }
            else
            {
                _incIcon.Foreground = fg;
            }
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassStepper>((parent, scope) =>
        {
            var glass = new GlassChromeSurface
            {
                Name = "PART_Glass",
                IsInteractive = true,
                IsHitTestVisible = false,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var solid = new Border
            {
                Name = "PART_SolidBg",
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var minusIcon = GlassIcons.Minus(15, Brushes.Black);
            minusIcon.HorizontalAlignment = HorizontalAlignment.Center;
            minusIcon.VerticalAlignment = VerticalAlignment.Center;

            var dec = new Border
            {
                Name = "PART_Dec",
                Background = Brushes.Transparent,
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = minusIcon
            }.RegisterInNameScope(scope);

            var div = new Border
            {
                Name = "PART_Divider",
                Width = 1.0,
                Margin = new Thickness(0, 7),
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var plusIcon = GlassIcons.Plus(15, Brushes.Black);
            plusIcon.HorizontalAlignment = HorizontalAlignment.Center;
            plusIcon.VerticalAlignment = VerticalAlignment.Center;

            var inc = new Border
            {
                Name = "PART_Inc",
                Background = Brushes.Transparent,
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = plusIcon
            }.RegisterInNameScope(scope);

            var row = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto,*")
            };
            Grid.SetColumn(dec, 0);
            Grid.SetColumn(div, 1);
            Grid.SetColumn(inc, 2);
            row.Children.Add(dec);
            row.Children.Add(div);
            row.Children.Add(inc);

            return new Grid
            {
                ClipToBounds = false,
                Children = { glass, solid, row }
            };
        });
}
