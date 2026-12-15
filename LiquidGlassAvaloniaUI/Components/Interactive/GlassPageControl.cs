using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 27 <see cref="GlassChromeSurface"/> pagination capsule displaying interactive indicator dots.
/// Tapping advances to the next page (or steps backward when tapping the leading half).
/// </summary>
public class GlassPageControl : TemplatedControl
{
    public static readonly StyledProperty<int> PageCountProperty =
        AvaloniaProperty.Register<GlassPageControl, int>(nameof(PageCount), 4);

    public static readonly StyledProperty<int> CurrentPageProperty =
        AvaloniaProperty.Register<GlassPageControl, int>(
            nameof(CurrentPage),
            0,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> DotSizeProperty =
        AvaloniaProperty.Register<GlassPageControl, double>(nameof(DotSize), 7.5);

    public static readonly StyledProperty<Color?> ActiveColorProperty =
        AvaloniaProperty.Register<GlassPageControl, Color?>(nameof(ActiveColor), null);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassPageControl, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    public static readonly RoutedEvent<RoutedEventArgs> CurrentPageChangedEvent =
        RoutedEvent.Register<GlassPageControl, RoutedEventArgs>(nameof(CurrentPageChanged), RoutingStrategies.Bubble);

    static GlassPageControl()
    {
        FocusableProperty.OverrideDefaultValue<GlassPageControl>(true);
        HeightProperty.OverrideDefaultValue<GlassPageControl>(36.0);
        CornerRadiusProperty.OverrideDefaultValue<GlassPageControl>(new CornerRadius(999));
        PaddingProperty.OverrideDefaultValue<GlassPageControl>(new Thickness(14, 0));
        CursorProperty.OverrideDefaultValue<GlassPageControl>(new Cursor(StandardCursorType.Hand));
        ClipToBoundsProperty.OverrideDefaultValue<GlassPageControl>(false);
        TemplateProperty.OverrideDefaultValue<GlassPageControl>(CreateDefaultTemplate());
    }

    private GlassChromeSurface? _glass;
    private Border? _solidBg;
    private StackPanel? _dotsPanel;

    public int PageCount
    {
        get => GetValue(PageCountProperty);
        set => SetValue(PageCountProperty, value);
    }

    public int CurrentPage
    {
        get => GetValue(CurrentPageProperty);
        set => SetValue(CurrentPageProperty, value);
    }

    public double DotSize
    {
        get => GetValue(DotSizeProperty);
        set => SetValue(DotSizeProperty, value);
    }

    public Color? ActiveColor
    {
        get => GetValue(ActiveColorProperty);
        set => SetValue(ActiveColorProperty, value);
    }

    public GlassSurfaceStyle? SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? CurrentPageChanged
    {
        add => AddHandler(CurrentPageChangedEvent, value);
        remove => RemoveHandler(CurrentPageChangedEvent, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _glass = e.NameScope.Find<GlassChromeSurface>("PART_Glass");
        _solidBg = e.NameScope.Find<Border>("PART_SolidBg");
        _dotsPanel = e.NameScope.Find<StackPanel>("PART_Dots");
        RebuildDots();
        UpdateChrome();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeChanged;
        RebuildDots();
        UpdateChrome();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        RebuildDots();
        UpdateChrome();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PageCountProperty || change.Property == DotSizeProperty || change.Property == ActiveColorProperty)
        {
            RebuildDots();
        }
        else if (change.Property == CurrentPageProperty)
        {
            RebuildDots();
            RaiseEvent(new RoutedEventArgs(CurrentPageChangedEvent, this));
        }
        else if (change.Property == SurfaceStyleProperty
                 || change.Property == GlassTheme.SurfaceStyleProperty
                 || change.Property == CornerRadiusProperty)
        {
            UpdateChrome();
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsEnabled || PageCount <= 1 || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        double x = e.GetPosition(this).X;
        double mid = Bounds.Width * 0.5;
        int next = x < mid
            ? (CurrentPage - 1 + PageCount) % PageCount
            : (CurrentPage + 1) % PageCount;
        SetCurrentValue(CurrentPageProperty, next);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled || PageCount <= 1)
            return;

        if (e.Key == Key.Right || e.Key == Key.Space || e.Key == Key.Enter)
        {
            SetCurrentValue(CurrentPageProperty, (CurrentPage + 1) % PageCount);
            e.Handled = true;
        }
        else if (e.Key == Key.Left)
        {
            SetCurrentValue(CurrentPageProperty, (CurrentPage - 1 + PageCount) % PageCount);
            e.Handled = true;
        }
    }

    private void UpdateChrome()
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
    }

    private void RebuildDots()
    {
        if (_dotsPanel is null)
            return;

        _dotsPanel.Children.Clear();
        int count = Math.Clamp(PageCount, 0, 20);
        int active = count > 0 ? Math.Clamp(CurrentPage, 0, count - 1) : 0;
        bool dark = GlassPalette.IsDark(this);

        var activeBrush = new SolidColorBrush(ActiveColor ?? GlassPalette.Label(dark));
        var inactiveBrush = new SolidColorBrush(GlassPalette.TertiaryLabel(dark));
        double sz = Math.Max(4.0, DotSize);

        for (int i = 0; i < count; i++)
        {
            bool isSel = i == active;
            double d = isSel ? sz : sz * 0.78;
            _dotsPanel.Children.Add(new Ellipse
            {
                Width = d,
                Height = d,
                Fill = isSel ? activeBrush : inactiveBrush,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            });
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassPageControl>((parent, scope) =>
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

            var dots = new StackPanel
            {
                Name = "PART_Dots",
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }.RegisterInNameScope(scope);

            var pad = new Border
            {
                [!Border.PaddingProperty] = new TemplateBinding(PaddingProperty),
                Child = dots
            };

            return new Grid
            {
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { glass, solid, pad }
            };
        });
}
