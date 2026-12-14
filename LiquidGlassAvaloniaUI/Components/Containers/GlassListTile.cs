using System;
using System.Windows.Input;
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

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 26/27 settings/list row tile supporting leading icon/avatar, title, subtitle,
/// trailing content, optional disclosure chevron, interactive click/command activation,
/// and optional standalone glass or solid card framing.
/// </summary>
public class GlassListTile : TemplatedControl
{
    public static readonly StyledProperty<object?> TitleProperty =
        AvaloniaProperty.Register<GlassListTile, object?>(nameof(Title), null);

    public static readonly StyledProperty<object?> SubtitleProperty =
        AvaloniaProperty.Register<GlassListTile, object?>(nameof(Subtitle), null);

    public static readonly StyledProperty<object?> LeadingProperty =
        AvaloniaProperty.Register<GlassListTile, object?>(nameof(Leading), null);

    public static readonly StyledProperty<object?> TrailingProperty =
        AvaloniaProperty.Register<GlassListTile, object?>(nameof(Trailing), null);

    public static readonly StyledProperty<bool> ShowChevronProperty =
        AvaloniaProperty.Register<GlassListTile, bool>(nameof(ShowChevron), false);

    public static readonly StyledProperty<bool> IsClickableProperty =
        AvaloniaProperty.Register<GlassListTile, bool>(nameof(IsClickable), false);

    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<GlassListTile, ICommand?>(nameof(Command), null);

    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<GlassListTile, object?>(nameof(CommandParameter), null);

    public static readonly StyledProperty<bool> IsStandaloneProperty =
        AvaloniaProperty.Register<GlassListTile, bool>(nameof(IsStandalone), false);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassListTile, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    public static readonly RoutedEvent<RoutedEventArgs> ClickEvent =
        RoutedEvent.Register<GlassListTile, RoutedEventArgs>(nameof(Click), RoutingStrategies.Bubble);

    static GlassListTile()
    {
        PaddingProperty.OverrideDefaultValue<GlassListTile>(new Thickness(16, 12));
        MinHeightProperty.OverrideDefaultValue<GlassListTile>(44.0);
        ClipToBoundsProperty.OverrideDefaultValue<GlassListTile>(false);
        TemplateProperty.OverrideDefaultValue<GlassListTile>(CreateDefaultTemplate());
    }

    private LiquidGlassSurface? _glassSurface;
    private Border? _solidBg;
    private Border? _stateOverlay;
    private ContentPresenter? _leadingPresenter;
    private ContentPresenter? _titlePresenter;
    private ContentPresenter? _subtitlePresenter;
    private ContentPresenter? _trailingPresenter;
    private ContentControl? _chevronHost;
    private Grid? _contentGrid;

    private int _clickHandlerCount;
    private bool _isPressed;

    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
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

    public object? Trailing
    {
        get => GetValue(TrailingProperty);
        set => SetValue(TrailingProperty, value);
    }

    public bool ShowChevron
    {
        get => GetValue(ShowChevronProperty);
        set => SetValue(ShowChevronProperty, value);
    }

    public bool IsClickable
    {
        get => GetValue(IsClickableProperty);
        set => SetValue(IsClickableProperty, value);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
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

    public event EventHandler<RoutedEventArgs>? Click
    {
        add
        {
            AddHandler(ClickEvent, value);
            if (value is not null)
                _clickHandlerCount++;
            UpdateInteractiveState();
        }
        remove
        {
            RemoveHandler(ClickEvent, value);
            if (value is not null)
                _clickHandlerCount = Math.Max(0, _clickHandlerCount - 1);
            UpdateInteractiveState();
        }
    }

    private bool EffectiveIsClickable =>
        IsEnabled && (IsClickable || Command is not null || _clickHandlerCount > 0);

    protected GlassSurfaceStyle ResolveEffectiveSurfaceStyle() =>
        SurfaceStyle ?? GlassTheme.GetSurfaceStyle(this);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _glassSurface = e.NameScope.Find<LiquidGlassSurface>("PART_GlassSurface");
        _solidBg = e.NameScope.Find<Border>("PART_SolidBackground");
        _stateOverlay = e.NameScope.Find<Border>("PART_StateOverlay");
        _leadingPresenter = e.NameScope.Find<ContentPresenter>("PART_LeadingPresenter");
        _titlePresenter = e.NameScope.Find<ContentPresenter>("PART_TitlePresenter");
        _subtitlePresenter = e.NameScope.Find<ContentPresenter>("PART_SubtitlePresenter");
        _trailingPresenter = e.NameScope.Find<ContentPresenter>("PART_TrailingPresenter");
        _chevronHost = e.NameScope.Find<ContentControl>("PART_ChevronHost");
        _contentGrid = e.NameScope.Find<Grid>("PART_ContentGrid");

        UpdateInteractiveState();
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
        _isPressed = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => UpdateVisualAppearance();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsClickableProperty
            || change.Property == CommandProperty
            || change.Property == IsEnabledProperty)
        {
            UpdateInteractiveState();
            UpdateVisualAppearance();
        }
        else if (change.Property == TitleProperty
                 || change.Property == SubtitleProperty
                 || change.Property == LeadingProperty
                 || change.Property == TrailingProperty
                 || change.Property == ShowChevronProperty
                 || change.Property == IsStandaloneProperty
                 || change.Property == SurfaceStyleProperty
                 || change.Property == GlassTheme.SurfaceStyleProperty
                 || change.Property == CornerRadiusProperty
                 || change.Property == ForegroundProperty
                 || change.Property == IsPointerOverProperty)
        {
            UpdateVisualAppearance();
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || !EffectiveIsClickable)
            return;

        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _isPressed = true;
            e.Pointer.Capture(this);
            UpdateStateOverlay();
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_isPressed)
            return;

        _isPressed = false;
        if (ReferenceEquals(e.Pointer.Captured, this))
            e.Pointer.Capture(null);
        UpdateStateOverlay();

        if (EffectiveIsClickable && new Rect(Bounds.Size).Contains(e.GetPosition(this)))
        {
            e.Handled = true;
            InvokeClick();
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_isPressed)
        {
            _isPressed = false;
            UpdateStateOverlay();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && EffectiveIsClickable && (e.Key == Key.Enter || e.Key == Key.Space))
        {
            e.Handled = true;
            InvokeClick();
        }
    }

    private void InvokeClick()
    {
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        if (Command is { } command && command.CanExecute(CommandParameter))
            command.Execute(CommandParameter);
    }

    private void UpdateInteractiveState()
    {
        bool clickable = EffectiveIsClickable;
        SetValue(CursorProperty, clickable ? new Cursor(StandardCursorType.Hand) : Cursor.Default, BindingPriority.Style);
        SetValue(FocusableProperty, clickable, BindingPriority.Style);
        if (!clickable)
            _isPressed = false;
        UpdateStateOverlay();
    }

    private CornerRadius ResolveEffectiveCornerRadius()
    {
        if (IsSet(CornerRadiusProperty))
            return CornerRadius;
        return IsStandalone ? new CornerRadius(14) : new CornerRadius(0);
    }

    private void UpdateStateOverlay()
    {
        if (_stateOverlay is null)
            return;

        bool dark = GlassPalette.IsDark(this);
        _stateOverlay.CornerRadius = ResolveEffectiveCornerRadius();

        if (!EffectiveIsClickable)
        {
            _stateOverlay.Background = Brushes.Transparent;
        }
        else if (_isPressed)
        {
            _stateOverlay.Background = new SolidColorBrush(GlassPalette.PressOverlay(dark));
        }
        else if (IsPointerOver)
        {
            _stateOverlay.Background = new SolidColorBrush(GlassPalette.HoverOverlay(dark));
        }
        else
        {
            _stateOverlay.Background = Brushes.Transparent;
        }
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
                GlassPalette.ApplyChromeTheme(_glassSurface, dark, isOverlay: false);
                _glassSurface.ShadowIntensity = dark ? 0.18 : 0.10;
                _glassSurface.ShadowExpand = 14.0;
                _glassSurface.ShadowOffset = new Vector(0, 4.0);
            }
        }

        if (_solidBg is not null)
        {
            _solidBg.IsVisible = useSolid;
            if (useSolid)
            {
                _solidBg.CornerRadius = radius;
                _solidBg.Background = new SolidColorBrush(GlassPalette.SolidCard(dark));
                _solidBg.BorderThickness = new Thickness(0.75);
                _solidBg.BorderBrush = new SolidColorBrush(
                    dark ? Color.FromArgb(26, 255, 255, 255) : Color.FromArgb(14, 0, 0, 0));
                _solidBg.BoxShadow = new BoxShadows(new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = dark ? 4 : 2,
                    Blur = dark ? 14 : 10,
                    Spread = 0,
                    Color = dark ? Color.FromArgb(72, 0, 0, 0) : Color.FromArgb(18, 0, 0, 0)
                });
            }
        }

        UpdateStateOverlay();

        var labelBrush = IsSet(ForegroundProperty) && Foreground is not null
            ? Foreground
            : new SolidColorBrush(GlassPalette.Label(dark));
        var secondaryBrush = new SolidColorBrush(GlassPalette.SecondaryLabel(dark));
        var tertiaryBrush = new SolidColorBrush(GlassPalette.TertiaryLabel(dark));

        if (_leadingPresenter is not null)
        {
            _leadingPresenter.IsVisible = Leading is not null;
            _leadingPresenter.Foreground = labelBrush;
        }

        if (_titlePresenter is not null)
        {
            _titlePresenter.IsVisible = Title is not null;
            _titlePresenter.Foreground = labelBrush;
        }

        if (_subtitlePresenter is not null)
        {
            _subtitlePresenter.IsVisible = Subtitle is not null;
            _subtitlePresenter.Foreground = secondaryBrush;
        }

        if (_trailingPresenter is not null)
        {
            _trailingPresenter.IsVisible = Trailing is not null;
            _trailingPresenter.Foreground = secondaryBrush;
        }

        if (_chevronHost is not null)
        {
            _chevronHost.IsVisible = ShowChevron;
            if (ShowChevron)
                _chevronHost.Content = GlassIcons.ChevronRight(14, tertiaryBrush);
        }

        if (_contentGrid is not null)
            _contentGrid.Opacity = enabled ? 1.0 : 0.48;
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassListTile>((parent, scope) =>
        {
            var glass = new LiquidGlassSurface
            {
                Name = "PART_GlassSurface",
                IsHitTestVisible = false,
                ClipToBounds = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var solidBg = new Border
            {
                Name = "PART_SolidBackground",
                IsHitTestVisible = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var stateOverlay = new Border
            {
                Name = "PART_StateOverlay",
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

            var title = new ContentPresenter
            {
                Name = "PART_TitlePresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(TitleProperty),
                FontSize = 15.5,
                FontWeight = FontWeight.Medium,
                VerticalAlignment = VerticalAlignment.Center
            }.RegisterInNameScope(scope);

            var subtitle = new ContentPresenter
            {
                Name = "PART_SubtitlePresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(SubtitleProperty),
                FontSize = 12.5,
                FontWeight = FontWeight.Normal,
                VerticalAlignment = VerticalAlignment.Center,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var textStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 2,
                Children = { title, subtitle }
            };

            var trailing = new ContentPresenter
            {
                Name = "PART_TrailingPresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(TrailingProperty),
                Margin = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var chevron = new ContentControl
            {
                Name = "PART_ChevronHost",
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            Grid.SetColumn(leading, 0);
            Grid.SetColumn(textStack, 1);
            Grid.SetColumn(trailing, 2);
            Grid.SetColumn(chevron, 3);

            var contentGrid = new Grid
            {
                Name = "PART_ContentGrid",
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"),
                [!Layoutable.MarginProperty] = new TemplateBinding(PaddingProperty),
                Children = { leading, textStack, trailing, chevron }
            }.RegisterInNameScope(scope);

            return new Grid
            {
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { glass, solidBg, stateOverlay, contentGrid }
            };
        });
}
