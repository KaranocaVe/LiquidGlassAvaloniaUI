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
using Avalonia.VisualTree;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 26/27 Liquid Glass pill search bar (height 44, full capsule radius 999) backed by
/// <see cref="GlassChromeSurface"/> (or recessed <c>SolidWell</c> in solid mode), featuring a leading
/// search magnifier, borderless input, inline clear button, and contextual circular or labelled cancel button.
/// </summary>
public class GlassSearchBar : TemplatedControl
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<GlassSearchBar, string?>(
            nameof(Text),
            defaultValue: null,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string?> WatermarkProperty =
        AvaloniaProperty.Register<GlassSearchBar, string?>(nameof(Watermark), "Search");

    public static readonly StyledProperty<bool> ShowCancelButtonProperty =
        AvaloniaProperty.Register<GlassSearchBar, bool>(nameof(ShowCancelButton), true);

    public static readonly StyledProperty<bool> AlwaysShowCancelButtonProperty =
        AvaloniaProperty.Register<GlassSearchBar, bool>(nameof(AlwaysShowCancelButton), false);

    public static readonly StyledProperty<string?> CancelTextProperty =
        AvaloniaProperty.Register<GlassSearchBar, string?>(nameof(CancelText), null);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassSearchBar, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    public static readonly StyledProperty<Color?> AccentColorProperty =
        AvaloniaProperty.Register<GlassSearchBar, Color?>(nameof(AccentColor), null);

    public static readonly RoutedEvent<RoutedEventArgs> SubmittedEvent =
        RoutedEvent.Register<GlassSearchBar, RoutedEventArgs>(nameof(Submitted), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<RoutedEventArgs> CancelledEvent =
        RoutedEvent.Register<GlassSearchBar, RoutedEventArgs>(nameof(Cancelled), RoutingStrategies.Bubble);

    static GlassSearchBar()
    {
        HeightProperty.OverrideDefaultValue<GlassSearchBar>(44.0);
        CornerRadiusProperty.OverrideDefaultValue<GlassSearchBar>(new CornerRadius(999));
        FontSizeProperty.OverrideDefaultValue<GlassSearchBar>(15.0);
        ClipToBoundsProperty.OverrideDefaultValue<GlassSearchBar>(false);
        TemplateProperty.OverrideDefaultValue<GlassSearchBar>(CreateDefaultTemplate());
    }

    private GlassChromeSurface? _glassSurface;
    private Border? _solidBg;
    private Border? _focusBorder;
    private ContentControl? _searchIconHost;
    private TextBox? _textBox;
    private Button? _clearButton;
    private Panel? _cancelHost;
    private GlassIconButton? _cancelIconButton;
    private GlassButton? _cancelTextButton;
    private bool _isSyncingText;

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string? Watermark
    {
        get => GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    public bool ShowCancelButton
    {
        get => GetValue(ShowCancelButtonProperty);
        set => SetValue(ShowCancelButtonProperty, value);
    }

    public bool AlwaysShowCancelButton
    {
        get => GetValue(AlwaysShowCancelButtonProperty);
        set => SetValue(AlwaysShowCancelButtonProperty, value);
    }

    public string? CancelText
    {
        get => GetValue(CancelTextProperty);
        set => SetValue(CancelTextProperty, value);
    }

    public GlassSurfaceStyle? SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    public Color? AccentColor
    {
        get => GetValue(AccentColorProperty);
        set => SetValue(AccentColorProperty, value);
    }

    /// <summary>Raised when the user presses Enter inside the search input.</summary>
    public event EventHandler<RoutedEventArgs>? Submitted
    {
        add => AddHandler(SubmittedEvent, value);
        remove => RemoveHandler(SubmittedEvent, value);
    }

    /// <summary>Raised when the user taps Cancel or presses Escape to dismiss search.</summary>
    public event EventHandler<RoutedEventArgs>? Cancelled
    {
        add => AddHandler(CancelledEvent, value);
        remove => RemoveHandler(CancelledEvent, value);
    }

    protected GlassSurfaceStyle ResolveEffectiveSurfaceStyle() =>
        SurfaceStyle ?? GlassTheme.GetSurfaceStyle(this);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_textBox is not null)
        {
            _textBox.PropertyChanged -= OnInnerTextBoxPropertyChanged;
            _textBox.RemoveHandler(KeyDownEvent, OnInnerTextBoxKeyDown);
        }
        if (_clearButton is not null)
            _clearButton.Click -= OnClearClick;
        if (_cancelIconButton is not null)
            _cancelIconButton.Click -= OnCancelClick;
        if (_cancelTextButton is not null)
            _cancelTextButton.Click -= OnCancelClick;

        _glassSurface = e.NameScope.Find<GlassChromeSurface>("PART_GlassSurface");
        _solidBg = e.NameScope.Find<Border>("PART_SolidBackground");
        _focusBorder = e.NameScope.Find<Border>("PART_FocusBorder");
        _searchIconHost = e.NameScope.Find<ContentControl>("PART_SearchIconHost");
        _textBox = e.NameScope.Find<TextBox>("PART_TextBox");
        _clearButton = e.NameScope.Find<Button>("PART_ClearButton");
        _cancelHost = e.NameScope.Find<Panel>("PART_CancelHost");
        _cancelIconButton = e.NameScope.Find<GlassIconButton>("PART_CancelIconButton");
        _cancelTextButton = e.NameScope.Find<GlassButton>("PART_CancelTextButton");

        if (_textBox is not null)
        {
            SyncTextBoxProperties();
            _textBox.PropertyChanged += OnInnerTextBoxPropertyChanged;
            _textBox.AddHandler(KeyDownEvent, OnInnerTextBoxKeyDown, RoutingStrategies.Tunnel);
        }

        if (_clearButton is not null)
            _clearButton.Click += OnClearClick;
        if (_cancelIconButton is not null)
            _cancelIconButton.Click += OnCancelClick;
        if (_cancelTextButton is not null)
            _cancelTextButton.Click += OnCancelClick;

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
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => UpdateVisualAppearance();

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.Handled && IsEnabled && _textBox is not null && !_textBox.IsFocused)
            _textBox.Focus();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TextProperty)
        {
            if (!_isSyncingText && _textBox is not null && !string.Equals(_textBox.Text, Text, StringComparison.Ordinal))
            {
                _isSyncingText = true;
                try
                {
                    _textBox.Text = Text;
                }
                finally
                {
                    _isSyncingText = false;
                }
            }
            UpdateClearButtonVisibility();
        }
        else if (change.Property == WatermarkProperty
                 || change.Property == FontSizeProperty
                 || change.Property == FontFamilyProperty
                 || change.Property == FontWeightProperty)
        {
            SyncTextBoxProperties();
            UpdateVisualAppearance();
        }
        else if (change.Property == ShowCancelButtonProperty
                 || change.Property == AlwaysShowCancelButtonProperty
                 || change.Property == CancelTextProperty
                 || change.Property == CornerRadiusProperty
                 || change.Property == SurfaceStyleProperty
                 || change.Property == GlassTheme.SurfaceStyleProperty
                 || change.Property == AccentColorProperty
                 || change.Property == ForegroundProperty
                 || change.Property == IsKeyboardFocusWithinProperty
                 || change.Property == IsEnabledProperty)
        {
            UpdateVisualAppearance();
        }
    }

    private void SyncTextBoxProperties()
    {
        if (_textBox is null)
            return;

        _isSyncingText = true;
        try
        {
            if (!string.Equals(_textBox.Text, Text, StringComparison.Ordinal))
                _textBox.Text = Text;
        }
        finally
        {
            _isSyncingText = false;
        }

        _textBox.PlaceholderText = Watermark;
        _textBox.FontSize = FontSize;
        _textBox.FontFamily = FontFamily;
        _textBox.FontWeight = FontWeight;
    }

    private void OnInnerTextBoxPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TextBox.TextProperty && !_isSyncingText && _textBox is not null)
        {
            _isSyncingText = true;
            try
            {
                SetCurrentValue(TextProperty, _textBox.Text);
            }
            finally
            {
                _isSyncingText = false;
            }
            UpdateClearButtonVisibility();
        }
        else if (e.Property == InputElement.IsFocusedProperty)
        {
            UpdateVisualAppearance();
        }
    }

    private void OnInnerTextBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            RaiseEvent(new RoutedEventArgs(SubmittedEvent, this));
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            PerformCancel();
        }
    }

    private void OnClearClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        SetCurrentValue(TextProperty, string.Empty);
        _textBox?.Focus();
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        PerformCancel();
    }

    private void PerformCancel()
    {
        SetCurrentValue(TextProperty, string.Empty);
        TopLevel.GetTopLevel(this)?.FocusManager?.Focus(null);
        RaiseEvent(new RoutedEventArgs(CancelledEvent, this));
    }

    private void UpdateClearButtonVisibility()
    {
        if (_clearButton is not null)
            _clearButton.IsVisible = IsEnabled && !string.IsNullOrEmpty(Text);
    }

    private bool IsNestedInGlassContainer()
    {
        for (Visual? p = this.GetVisualParent(); p is not null; p = p.GetVisualParent())
        {
            if (p is GlassGroupedSection gs)
                return gs.SurfaceStyle == GlassSurfaceStyle.Glass;
            if (p is GlassCard gc)
                return gc.SurfaceStyle == GlassSurfaceStyle.Glass;
            if (p is GlassSheet sh)
                return sh.SurfaceStyle == GlassSurfaceStyle.Glass;
        }
        return false;
    }

    private void UpdateVisualAppearance()
    {
        bool dark = GlassPalette.IsDark(this);
        bool enabled = IsEnabled;
        bool focused = IsKeyboardFocusWithin || (_textBox?.IsFocused ?? false);
        var surfaceStyle = ResolveEffectiveSurfaceStyle();
        Color accent = AccentColor ?? GlassPalette.Accent(dark);
        bool wantsGlass = surfaceStyle == GlassSurfaceStyle.Glass;
        bool nestedGlassWell = wantsGlass && SurfaceStyle is null && IsNestedInGlassContainer();
        bool useGlassChrome = wantsGlass && !nestedGlassWell;

        if (_glassSurface is not null)
        {
            _glassSurface.IsVisible = useGlassChrome;
            if (useGlassChrome)
            {
                _glassSurface.CornerRadius = CornerRadius;
                _glassSurface.CornerSmoothing = 1.0;
                _glassSurface.IsInteractive = true;
            }
        }

        if (_solidBg is not null)
        {
            _solidBg.IsVisible = !useGlassChrome;
            _solidBg.CornerRadius = CornerRadius;
            if (!useGlassChrome)
            {
                _solidBg.Background = new SolidColorBrush(nestedGlassWell
                    ? GlassPalette.RecessedGlassWell(dark)
                    : GlassPalette.SolidWell(dark));
                _solidBg.BorderThickness = new Thickness(1.0);
                _solidBg.BorderBrush = new SolidColorBrush(nestedGlassWell
                    ? GlassPalette.RecessedGlassBorder(dark)
                    : GlassPalette.SolidWellBorder(dark));
            }
        }

        if (_focusBorder is not null)
        {
            _focusBorder.CornerRadius = CornerRadius;
            if (focused && enabled)
            {
                _focusBorder.BorderThickness = new Thickness(1.5);
                _focusBorder.BorderBrush = new SolidColorBrush(GlassPalette.WithAlpha(accent, 224));
                _focusBorder.BoxShadow = new BoxShadows(new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = 0,
                    Blur = 8,
                    Spread = 0,
                    Color = GlassPalette.WithAlpha(accent, 72)
                });
            }
            else
            {
                _focusBorder.BorderThickness = new Thickness(0);
                _focusBorder.BorderBrush = Brushes.Transparent;
                _focusBorder.BoxShadow = default;
            }
        }

        var secondaryBrush = new SolidColorBrush(GlassPalette.SecondaryLabel(dark));
        var labelBrush = IsSet(ForegroundProperty) && Foreground is not null
            ? Foreground
            : new SolidColorBrush(GlassPalette.Label(dark));

        if (_searchIconHost is not null)
        {
            _searchIconHost.Content = GlassIcons.Search(16, secondaryBrush);
            _searchIconHost.Opacity = enabled ? 1.0 : 0.48;
        }

        if (_textBox is not null)
        {
            _textBox.Foreground = labelBrush;
            _textBox.PlaceholderForeground = secondaryBrush;
            _textBox.CaretBrush = new SolidColorBrush(accent);
            _textBox.SelectionBrush = new SolidColorBrush(GlassPalette.WithAlpha(accent, 88));
            _textBox.SelectionForegroundBrush = labelBrush;
            _textBox.Opacity = enabled ? 1.0 : 0.48;
        }

        if (_clearButton is not null)
        {
            _clearButton.Background = new SolidColorBrush(GlassPalette.TertiaryLabel(dark));
            _clearButton.Content = GlassIcons.Close(9, new SolidColorBrush(GlassPalette.SolidCard(dark)));
            UpdateClearButtonVisibility();
        }

        bool showCancel = ShowCancelButton && (AlwaysShowCancelButton || focused);
        bool useTextCancel = !string.IsNullOrEmpty(CancelText);

        if (_cancelHost is not null)
            _cancelHost.IsVisible = showCancel;

        if (_cancelIconButton is not null)
        {
            _cancelIconButton.IsVisible = showCancel && !useTextCancel;
            _cancelIconButton.SurfaceStyle = SurfaceStyle;
            _cancelIconButton.Content = GlassIcons.Close(16, labelBrush);
        }

        if (_cancelTextButton is not null)
        {
            _cancelTextButton.IsVisible = showCancel && useTextCancel;
            _cancelTextButton.SurfaceStyle = SurfaceStyle;
            _cancelTextButton.Content = CancelText;
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassSearchBar>((parent, scope) =>
        {
            var glass = new GlassChromeSurface
            {
                Name = "PART_GlassSurface",
                IsHitTestVisible = false,
                IsInteractive = true,
                CornerRadius = new CornerRadius(999),
                CornerSmoothing = 1.0,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var solidBg = new Border
            {
                Name = "PART_SolidBackground",
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var focusBorder = new Border
            {
                Name = "PART_FocusBorder",
                Background = Brushes.Transparent,
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var searchIcon = new ContentControl
            {
                Name = "PART_SearchIconHost",
                IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            }.RegisterInNameScope(scope);

            var textBox = GlassTextField.CreateBorderlessTextBox("PART_TextBox").RegisterInNameScope(scope);

            var clearButton = GlassTextField.CreateClearCircleButton("PART_ClearButton").RegisterInNameScope(scope);
            clearButton.Margin = new Thickness(6, 0, 0, 0);

            Grid.SetColumn(searchIcon, 0);
            Grid.SetColumn(textBox, 1);
            Grid.SetColumn(clearButton, 2);

            var fieldContent = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                Margin = new Thickness(14, 0, 12, 0),
                Children = { searchIcon, textBox, clearButton }
            };

            var pillGrid = new Grid
            {
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { glass, solidBg, fieldContent, focusBorder }
            };

            var cancelIconButton = new GlassIconButton
            {
                Name = "PART_CancelIconButton",
                Size = 44,
                ButtonStyle = GlassButtonStyle.Regular,
                Focusable = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var cancelTextButton = new GlassButton
            {
                Name = "PART_CancelTextButton",
                Height = 44,
                ButtonStyle = GlassButtonStyle.Regular,
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(16, 0),
                Focusable = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var cancelHost = new Panel
            {
                Name = "PART_CancelHost",
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ClipToBounds = false,
                IsVisible = false,
                Children = { cancelIconButton, cancelTextButton }
            }.RegisterInNameScope(scope);

            Grid.SetColumn(pillGrid, 0);
            Grid.SetColumn(cancelHost, 1);

            return new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { pillGrid, cancelHost }
            };
        });
}
