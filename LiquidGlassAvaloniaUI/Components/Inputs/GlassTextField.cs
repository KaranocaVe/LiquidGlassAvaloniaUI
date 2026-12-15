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
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 26/27 Liquid Glass text input wrapping a borderless <see cref="TextBox"/> inside an
/// adaptive glass or solid recessed well with optional prefix, suffix, clear button, and focus ring.
/// </summary>
public class GlassTextField : TemplatedControl
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<GlassTextField, string?>(
            nameof(Text),
            defaultValue: null,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string?> WatermarkProperty =
        AvaloniaProperty.Register<GlassTextField, string?>(nameof(Watermark), null);

    public static readonly StyledProperty<object?> PrefixProperty =
        AvaloniaProperty.Register<GlassTextField, object?>(nameof(Prefix), null);

    public static readonly StyledProperty<object?> SuffixProperty =
        AvaloniaProperty.Register<GlassTextField, object?>(nameof(Suffix), null);

    public static readonly StyledProperty<bool> ShowClearButtonProperty =
        AvaloniaProperty.Register<GlassTextField, bool>(nameof(ShowClearButton), false);

    public static readonly StyledProperty<bool> AcceptsReturnProperty =
        AvaloniaProperty.Register<GlassTextField, bool>(nameof(AcceptsReturn), false);

    public static readonly StyledProperty<TextWrapping> TextWrappingProperty =
        AvaloniaProperty.Register<GlassTextField, TextWrapping>(nameof(TextWrapping), TextWrapping.NoWrap);

    public static readonly StyledProperty<char> PasswordCharProperty =
        AvaloniaProperty.Register<GlassTextField, char>(nameof(PasswordChar), '\0');

    public static readonly StyledProperty<bool> RevealPasswordProperty =
        AvaloniaProperty.Register<GlassTextField, bool>(nameof(RevealPassword), false);

    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<GlassTextField, bool>(nameof(IsReadOnly), false);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassTextField, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    public static readonly StyledProperty<Color?> AccentColorProperty =
        AvaloniaProperty.Register<GlassTextField, Color?>(nameof(AccentColor), null);

    static GlassTextField()
    {
        CornerRadiusProperty.OverrideDefaultValue<GlassTextField>(new CornerRadius(14));
        PaddingProperty.OverrideDefaultValue<GlassTextField>(new Thickness(12, 8));
        MinHeightProperty.OverrideDefaultValue<GlassTextField>(42.0);
        FontSizeProperty.OverrideDefaultValue<GlassTextField>(15.0);
        ClipToBoundsProperty.OverrideDefaultValue<GlassTextField>(false);
        TemplateProperty.OverrideDefaultValue<GlassTextField>(CreateDefaultTemplate());
    }

    private GlassChromeSurface? _glassSurface;
    private Border? _solidBg;
    private Border? _focusBorder;
    private ContentPresenter? _prefixPresenter;
    private TextBox? _textBox;
    private Button? _clearButton;
    private ContentPresenter? _suffixPresenter;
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

    public object? Prefix
    {
        get => GetValue(PrefixProperty);
        set => SetValue(PrefixProperty, value);
    }

    public object? Suffix
    {
        get => GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    public bool ShowClearButton
    {
        get => GetValue(ShowClearButtonProperty);
        set => SetValue(ShowClearButtonProperty, value);
    }

    public bool AcceptsReturn
    {
        get => GetValue(AcceptsReturnProperty);
        set => SetValue(AcceptsReturnProperty, value);
    }

    public TextWrapping TextWrapping
    {
        get => GetValue(TextWrappingProperty);
        set => SetValue(TextWrappingProperty, value);
    }

    public char PasswordChar
    {
        get => GetValue(PasswordCharProperty);
        set => SetValue(PasswordCharProperty, value);
    }

    public bool RevealPassword
    {
        get => GetValue(RevealPasswordProperty);
        set => SetValue(RevealPasswordProperty, value);
    }

    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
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

    protected TextBox? InnerTextBox => _textBox;

    protected GlassSurfaceStyle ResolveEffectiveSurfaceStyle() =>
        SurfaceStyle ?? GlassTheme.GetSurfaceStyle(this);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_textBox is not null)
            _textBox.PropertyChanged -= OnInnerTextBoxPropertyChanged;
        if (_clearButton is not null)
            _clearButton.Click -= OnClearButtonClick;

        _glassSurface = e.NameScope.Find<GlassChromeSurface>("PART_GlassSurface");
        _solidBg = e.NameScope.Find<Border>("PART_SolidBackground");
        _focusBorder = e.NameScope.Find<Border>("PART_FocusBorder");
        _prefixPresenter = e.NameScope.Find<ContentPresenter>("PART_PrefixPresenter");
        _textBox = e.NameScope.Find<TextBox>("PART_TextBox");
        _clearButton = e.NameScope.Find<Button>("PART_ClearButton");
        _suffixPresenter = e.NameScope.Find<ContentPresenter>("PART_SuffixPresenter");

        if (_textBox is not null)
        {
            SyncAllPropertiesToTextBox();
            _textBox.PropertyChanged += OnInnerTextBoxPropertyChanged;
        }

        if (_clearButton is not null)
            _clearButton.Click += OnClearButtonClick;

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
                 || change.Property == AcceptsReturnProperty
                 || change.Property == TextWrappingProperty
                 || change.Property == PasswordCharProperty
                 || change.Property == RevealPasswordProperty
                 || change.Property == IsReadOnlyProperty
                 || change.Property == FontSizeProperty
                 || change.Property == FontFamilyProperty
                 || change.Property == FontWeightProperty)
        {
            SyncAllPropertiesToTextBox();
            UpdateVisualAppearance();
        }
        else if (change.Property == PrefixProperty
                 || change.Property == SuffixProperty
                 || change.Property == ShowClearButtonProperty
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

    private void SyncAllPropertiesToTextBox()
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
        _textBox.AcceptsReturn = AcceptsReturn;
        _textBox.TextWrapping = TextWrapping;
        _textBox.PasswordChar = PasswordChar;
        _textBox.RevealPassword = RevealPassword;
        _textBox.IsReadOnly = IsReadOnly;
        _textBox.FontSize = FontSize;
        _textBox.FontFamily = FontFamily;
        _textBox.FontWeight = FontWeight;
        _textBox.VerticalContentAlignment = AcceptsReturn ? VerticalAlignment.Top : VerticalAlignment.Center;
        _textBox.VerticalAlignment = AcceptsReturn ? VerticalAlignment.Stretch : VerticalAlignment.Center;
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

    private void OnClearButtonClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        SetCurrentValue(TextProperty, string.Empty);
        _textBox?.Focus();
    }

    private void UpdateClearButtonVisibility()
    {
        if (_clearButton is not null)
            _clearButton.IsVisible = ShowClearButton && !IsReadOnly && IsEnabled && !string.IsNullOrEmpty(Text);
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

    protected virtual void UpdateVisualAppearance()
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

        if (_textBox is not null)
        {
            _textBox.Foreground = labelBrush;
            _textBox.PlaceholderForeground = secondaryBrush;
            _textBox.CaretBrush = new SolidColorBrush(accent);
            _textBox.SelectionBrush = new SolidColorBrush(GlassPalette.WithAlpha(accent, 88));
            _textBox.SelectionForegroundBrush = labelBrush;
            _textBox.Opacity = enabled ? 1.0 : 0.48;
            _textBox.VerticalContentAlignment = AcceptsReturn ? VerticalAlignment.Top : VerticalAlignment.Center;
            _textBox.VerticalAlignment = AcceptsReturn ? VerticalAlignment.Stretch : VerticalAlignment.Center;
        }

        if (_prefixPresenter is not null)
        {
            _prefixPresenter.IsVisible = Prefix is not null;
            _prefixPresenter.Foreground = secondaryBrush;
            _prefixPresenter.Opacity = enabled ? 1.0 : 0.48;
        }

        if (_suffixPresenter is not null)
        {
            _suffixPresenter.IsVisible = Suffix is not null;
            _suffixPresenter.Foreground = secondaryBrush;
            _suffixPresenter.Opacity = enabled ? 1.0 : 0.48;
        }

        if (_clearButton is not null)
        {
            _clearButton.Background = new SolidColorBrush(GlassPalette.TertiaryLabel(dark));
            _clearButton.Content = GlassIcons.Close(9, new SolidColorBrush(GlassPalette.SolidCard(dark)));
            UpdateClearButtonVisibility();
        }
    }

    internal static TextBox CreateBorderlessTextBox(string name)
    {
        var tb = new TextBox
        {
            Name = name,
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            Padding = new Thickness(0),
            MinHeight = 0,
            MinWidth = 0,
            VerticalAlignment = VerticalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };

        // Strip FluentTheme / SimpleTheme chrome across all pointer and focus states.
        tb.Resources["TextControlBackground"] = Brushes.Transparent;
        tb.Resources["TextControlBackgroundPointerOver"] = Brushes.Transparent;
        tb.Resources["TextControlBackgroundFocused"] = Brushes.Transparent;
        tb.Resources["TextControlBackgroundDisabled"] = Brushes.Transparent;
        tb.Resources["TextControlBorderBrush"] = Brushes.Transparent;
        tb.Resources["TextControlBorderBrushPointerOver"] = Brushes.Transparent;
        tb.Resources["TextControlBorderBrushFocused"] = Brushes.Transparent;
        tb.Resources["TextControlBorderBrushDisabled"] = Brushes.Transparent;
        tb.Resources["TextControlBorderThemeThickness"] = new Thickness(0);
        tb.Resources["TextControlBorderThemeThicknessFocused"] = new Thickness(0);

        tb.Styles.Add(ConfigureBorderlessStyle(new Style(x => x.OfType<TextBox>().Template().OfType<Border>())));
        tb.Styles.Add(ConfigureBorderlessStyle(new Style(x => x.OfType<TextBox>().Class(":pointerover").Template().OfType<Border>())));
        tb.Styles.Add(ConfigureBorderlessStyle(new Style(x => x.OfType<TextBox>().Class(":focus").Template().OfType<Border>())));
        tb.Styles.Add(ConfigureBorderlessStyle(new Style(x => x.OfType<TextBox>().Class(":disabled").Template().OfType<Border>())));

        return tb;
    }

    private static Style ConfigureBorderlessStyle(Style style)
    {
        style.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Border.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(0)));
        return style;
    }

    internal static Button CreateClearCircleButton(string name) => new()
    {
        Name = name,
        Width = 18,
        Height = 18,
        MinWidth = 18,
        MinHeight = 18,
        Padding = new Thickness(0),
        Focusable = false,
        Cursor = new Cursor(StandardCursorType.Hand),
        VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Center,
        IsVisible = false,
        Template = new FuncControlTemplate<Button>((btn, _) => new Border
        {
            Width = 18,
            Height = 18,
            CornerRadius = new CornerRadius(999),
            [!Border.BackgroundProperty] = new TemplateBinding(TemplatedControl.BackgroundProperty),
            Child = new ContentPresenter
            {
                [!ContentPresenter.ContentProperty] = new TemplateBinding(ContentControl.ContentProperty),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        })
    };

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassTextField>((parent, scope) =>
        {
            var glass = new GlassChromeSurface
            {
                Name = "PART_GlassSurface",
                IsHitTestVisible = false,
                IsInteractive = true,
                CornerRadius = new CornerRadius(14),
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

            var prefix = new ContentPresenter
            {
                Name = "PART_PrefixPresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(PrefixProperty),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
                IsVisible = false
            }.RegisterInNameScope(scope);

            var textBox = CreateBorderlessTextBox("PART_TextBox").RegisterInNameScope(scope);

            var clearButton = CreateClearCircleButton("PART_ClearButton").RegisterInNameScope(scope);
            clearButton.Margin = new Thickness(6, 0, 0, 0);

            var suffix = new ContentPresenter
            {
                Name = "PART_SuffixPresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(SuffixProperty),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0),
                IsVisible = false
            }.RegisterInNameScope(scope);

            Grid.SetColumn(prefix, 0);
            Grid.SetColumn(textBox, 1);
            Grid.SetColumn(clearButton, 2);
            Grid.SetColumn(suffix, 3);

            var contentGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"),
                [!Layoutable.MarginProperty] = new TemplateBinding(PaddingProperty),
                Children = { prefix, textBox, clearButton, suffix }
            };

            return new Grid
            {
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { glass, solidBg, contentGrid, focusBorder }
            };
        });
}
