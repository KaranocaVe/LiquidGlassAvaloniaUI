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
using Avalonia.VisualTree;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Compact selectable and optionally deletable Apple iOS 27 <see cref="GlassChromeSurface"/>
/// capsule chip for tags, filters, and tokens.
/// </summary>
public class GlassChip : TemplatedControl
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<GlassChip, string?>(nameof(Label));

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<GlassChip, object?>(nameof(Icon));

    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<GlassChip, bool>(nameof(IsSelected), false, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsSelectableProperty =
        AvaloniaProperty.Register<GlassChip, bool>(nameof(IsSelectable), true);

    public static readonly StyledProperty<bool> IsDeletableProperty =
        AvaloniaProperty.Register<GlassChip, bool>(nameof(IsDeletable), false);

    public static readonly StyledProperty<Color?> AccentColorProperty =
        AvaloniaProperty.Register<GlassChip, Color?>(nameof(AccentColor), null);

    public static readonly StyledProperty<Color?> SelectedColorProperty =
        AvaloniaProperty.Register<GlassChip, Color?>(nameof(SelectedColor), null);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassChip, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    public static readonly RoutedEvent<RoutedEventArgs> ClickEvent =
        RoutedEvent.Register<GlassChip, RoutedEventArgs>(nameof(Click), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<RoutedEventArgs> DeletedEvent =
        RoutedEvent.Register<GlassChip, RoutedEventArgs>(nameof(Deleted), RoutingStrategies.Bubble);

    static GlassChip()
    {
        FocusableProperty.OverrideDefaultValue<GlassChip>(true);
        CornerRadiusProperty.OverrideDefaultValue<GlassChip>(new CornerRadius(999));
        PaddingProperty.OverrideDefaultValue<GlassChip>(new Thickness(12, 6));
        CursorProperty.OverrideDefaultValue<GlassChip>(new Cursor(StandardCursorType.Hand));
        ClipToBoundsProperty.OverrideDefaultValue<GlassChip>(false);
        TemplateProperty.OverrideDefaultValue<GlassChip>(CreateDefaultTemplate());
    }

    private GlassChromeSurface? _glass;
    private Border? _solidBg;
    private TextBlock? _labelBlock;
    private ContentPresenter? _iconHost;
    private Button? _deleteBtn;
    private bool _pressed;

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public bool IsSelectable
    {
        get => GetValue(IsSelectableProperty);
        set => SetValue(IsSelectableProperty, value);
    }

    public bool IsDeletable
    {
        get => GetValue(IsDeletableProperty);
        set => SetValue(IsDeletableProperty, value);
    }

    public Color? AccentColor
    {
        get => GetValue(AccentColorProperty);
        set => SetValue(AccentColorProperty, value);
    }

    /// <summary>
    /// Optional prominent tint color used when <see cref="IsSelected"/> is <c>true</c>.
    /// Falls back to <see cref="AccentColor"/> and then <see cref="GlassPalette.Accent"/>.
    /// </summary>
    public Color? SelectedColor
    {
        get => GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public GlassSurfaceStyle? SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    public event EventHandler<RoutedEventArgs>? Deleted
    {
        add => AddHandler(DeletedEvent, value);
        remove => RemoveHandler(DeletedEvent, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _glass = e.NameScope.Find<GlassChromeSurface>("PART_Glass");
        _solidBg = e.NameScope.Find<Border>("PART_SolidBg");
        _labelBlock = e.NameScope.Find<TextBlock>("PART_Label");
        _iconHost = e.NameScope.Find<ContentPresenter>("PART_Icon");
        _deleteBtn = e.NameScope.Find<Button>("PART_Delete");

        if (_deleteBtn is not null)
            _deleteBtn.Click += (_, _) => RaiseEvent(new RoutedEventArgs(DeletedEvent, this));

        UpdateAppearance();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeChanged;
        UpdateAppearance();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeChanged(object? sender, EventArgs e) => UpdateAppearance();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsSelectedProperty
            || change.Property == LabelProperty
            || change.Property == IconProperty
            || change.Property == IsDeletableProperty
            || change.Property == AccentColorProperty
            || change.Property == SelectedColorProperty
            || change.Property == SurfaceStyleProperty
            || change.Property == GlassTheme.SurfaceStyleProperty
            || change.Property == CornerRadiusProperty
            || change.Property == IsPointerOverProperty
            || change.Property == IsEnabledProperty)
        {
            UpdateAppearance();
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsEnabled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        if (_deleteBtn is not null && e.Source is Visual v && _deleteBtn.IsVisualAncestorOf(v))
            return;

        _pressed = true;
        RenderTransformOrigin = RelativePoint.Center;
        RenderTransform = new ScaleTransform(0.96, 0.96);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_pressed)
            return;
        _pressed = false;
        RenderTransform = null;

        if (IsEnabled && new Rect(Bounds.Size).Contains(e.GetPosition(this)))
        {
            if (IsSelectable)
                SetCurrentValue(IsSelectedProperty, !IsSelected);
            RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        }
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _pressed = false;
        RenderTransform = null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled)
            return;
        if (e.Key == Key.Space || e.Key == Key.Enter)
        {
            if (IsSelectable)
                SetCurrentValue(IsSelectedProperty, !IsSelected);
            RaiseEvent(new RoutedEventArgs(ClickEvent, this));
            e.Handled = true;
        }
    }

    private void UpdateAppearance()
    {
        bool dark = GlassPalette.IsDark(this);
        var style = SurfaceStyle ?? GlassTheme.GetSurfaceStyle(this);
        bool useGlass = style == GlassSurfaceStyle.Glass;
        Color accent = SelectedColor ?? AccentColor ?? GlassPalette.Accent(dark);
        bool selected = IsSelected;

        Opacity = IsEnabled ? 1.0 : 0.48;

        if (_glass is not null)
        {
            _glass.IsVisible = useGlass;
            if (useGlass)
            {
                _glass.CornerRadius = CornerRadius;
                _glass.CornerSmoothing = 1.0;
                _glass.IsInteractive = true;
                _glass.IsClearGlass = false;
                _glass.IsProminent = selected;
                _glass.GlassTint = selected ? accent : null;
            }
        }

        if (_solidBg is not null)
        {
            _solidBg.IsVisible = !useGlass;
            _solidBg.CornerRadius = CornerRadius;
            _solidBg.Background = new SolidColorBrush(selected ? accent : GlassPalette.SolidWell(dark));
            _solidBg.BorderThickness = new Thickness(1.0);
            _solidBg.BorderBrush = new SolidColorBrush(selected
                ? Color.FromArgb(44, 255, 255, 255)
                : GlassPalette.SolidWellBorder(dark));
        }

        Color fgColor = selected ? GlassPalette.ContrastForeground(accent) : GlassPalette.Label(dark);
        var fgBrush = new SolidColorBrush(fgColor);

        if (_labelBlock is not null)
        {
            _labelBlock.Text = Label;
            _labelBlock.IsVisible = !string.IsNullOrEmpty(Label);
            _labelBlock.Foreground = fgBrush;
        }

        if (_iconHost is not null)
        {
            _iconHost.IsVisible = Icon is not null;
            _iconHost.Foreground = fgBrush;
        }

        if (_deleteBtn is not null)
        {
            _deleteBtn.IsVisible = IsDeletable;
            var closeIcon = GlassIcons.Close(12, new SolidColorBrush(GlassPalette.WithAlpha(fgColor, 185)));
            closeIcon.HorizontalAlignment = HorizontalAlignment.Center;
            closeIcon.VerticalAlignment = VerticalAlignment.Center;
            _deleteBtn.Content = closeIcon;
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassChip>((parent, scope) =>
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

            var iconHost = new ContentPresenter
            {
                Name = "PART_Icon",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(IconProperty),
                VerticalAlignment = VerticalAlignment.Center
            }.RegisterInNameScope(scope);

            var label = new TextBlock
            {
                Name = "PART_Label",
                FontSize = 13.5,
                FontWeight = FontWeight.Medium,
                VerticalAlignment = VerticalAlignment.Center
            }.RegisterInNameScope(scope);

            var deleteBtn = new Button
            {
                Name = "PART_Delete",
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Width = 18,
                Height = 18,
                CornerRadius = new CornerRadius(9),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = new Cursor(StandardCursorType.Hand)
            }.RegisterInNameScope(scope);

            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { iconHost, label, deleteBtn }
            };

            var pad = new Border
            {
                [!Border.PaddingProperty] = new TemplateBinding(PaddingProperty),
                Child = row
            };

            return new Grid
            {
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { glass, solid, pad }
            };
        });
}
