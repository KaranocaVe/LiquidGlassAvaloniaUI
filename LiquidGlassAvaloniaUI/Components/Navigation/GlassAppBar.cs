using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Floating Apple iOS 27 navigation bar supporting leading/trailing circular &amp; pill action slots,
/// crisp 17pt SemiBold title &amp; subtitle typography, centered or leading-aligned titles, and an optional
/// frosted <see cref="GlassChromeSurface"/> chrome backdrop (<see cref="ShowChromeBar"/>).
/// </summary>
public class GlassAppBar : TemplatedControl
{
    public static readonly StyledProperty<object?> TitleProperty =
        AvaloniaProperty.Register<GlassAppBar, object?>(nameof(Title), null);

    public static readonly StyledProperty<object?> SubtitleProperty =
        AvaloniaProperty.Register<GlassAppBar, object?>(nameof(Subtitle), null);

    public static readonly StyledProperty<object?> LeadingProperty =
        AvaloniaProperty.Register<GlassAppBar, object?>(nameof(Leading), null);

    public static readonly StyledProperty<object?> TrailingProperty =
        AvaloniaProperty.Register<GlassAppBar, object?>(nameof(Trailing), null);

    public static readonly StyledProperty<bool> CenterTitleProperty =
        AvaloniaProperty.Register<GlassAppBar, bool>(nameof(CenterTitle), true);

    public static readonly StyledProperty<bool> ShowChromeBarProperty =
        AvaloniaProperty.Register<GlassAppBar, bool>(nameof(ShowChromeBar), false);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassAppBar, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    static GlassAppBar()
    {
        MinHeightProperty.OverrideDefaultValue<GlassAppBar>(52.0);
        PaddingProperty.OverrideDefaultValue<GlassAppBar>(new Thickness(12, 4));
        CornerRadiusProperty.OverrideDefaultValue<GlassAppBar>(new CornerRadius(0));
        ClipToBoundsProperty.OverrideDefaultValue<GlassAppBar>(false);
        TemplateProperty.OverrideDefaultValue<GlassAppBar>(CreateDefaultTemplate());
    }

    private GlassChromeSurface? _glassBackdrop;
    private Border? _solidBackdrop;
    private Border? _bottomHairline;
    private ContentPresenter? _leadingPresenter;
    private ContentPresenter? _trailingPresenter;
    private StackPanel? _titleStack;
    private ContentPresenter? _titlePresenter;
    private ContentPresenter? _subtitlePresenter;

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

    public bool CenterTitle
    {
        get => GetValue(CenterTitleProperty);
        set => SetValue(CenterTitleProperty, value);
    }

    /// <summary>
    /// When true, renders a frosted <see cref="GlassChromeSurface"/> backdrop behind the bar.
    /// When false, floats cleanly so leading/title/trailing glass pills sit directly over content.
    /// </summary>
    public bool ShowChromeBar
    {
        get => GetValue(ShowChromeBarProperty);
        set => SetValue(ShowChromeBarProperty, value);
    }

    public GlassSurfaceStyle? SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _glassBackdrop = e.NameScope.Find<GlassChromeSurface>("PART_GlassBackdrop");
        _solidBackdrop = e.NameScope.Find<Border>("PART_SolidBackdrop");
        _bottomHairline = e.NameScope.Find<Border>("PART_BottomHairline");
        _leadingPresenter = e.NameScope.Find<ContentPresenter>("PART_LeadingPresenter");
        _trailingPresenter = e.NameScope.Find<ContentPresenter>("PART_TrailingPresenter");
        _titleStack = e.NameScope.Find<StackPanel>("PART_TitleStack");
        _titlePresenter = e.NameScope.Find<ContentPresenter>("PART_TitlePresenter");
        _subtitlePresenter = e.NameScope.Find<ContentPresenter>("PART_SubtitlePresenter");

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

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TitleProperty
            || change.Property == SubtitleProperty
            || change.Property == LeadingProperty
            || change.Property == TrailingProperty
            || change.Property == CenterTitleProperty
            || change.Property == ShowChromeBarProperty
            || change.Property == SurfaceStyleProperty
            || change.Property == GlassTheme.SurfaceStyleProperty
            || change.Property == CornerRadiusProperty
            || change.Property == ForegroundProperty)
        {
            UpdateVisualAppearance();
        }
    }

    private void UpdateVisualAppearance()
    {
        bool dark = GlassPalette.IsDark(this);
        bool showChrome = ShowChromeBar;
        var surfaceStyle = SurfaceStyle ?? GlassTheme.GetSurfaceStyle(this);
        bool useGlass = showChrome && surfaceStyle == GlassSurfaceStyle.Glass;
        bool useSolid = showChrome && !useGlass;
        var cr = CornerRadius;
        bool isFullBleedBar = cr.TopLeft <= 0 && cr.TopRight <= 0 && cr.BottomRight <= 0 && cr.BottomLeft <= 0;

        if (_glassBackdrop is not null)
        {
            _glassBackdrop.IsVisible = useGlass;
            if (useGlass)
            {
                _glassBackdrop.CornerRadius = CornerRadius;
                _glassBackdrop.CornerSmoothing = 1.0;
                _glassBackdrop.IsProminent = false;
                _glassBackdrop.IsClearGlass = false;
                _glassBackdrop.GlassTint = null;
                _glassBackdrop.IsInteractive = false;
            }
        }

        if (_solidBackdrop is not null)
        {
            _solidBackdrop.IsVisible = useSolid;
            if (useSolid)
            {
                _solidBackdrop.CornerRadius = CornerRadius;
                _solidBackdrop.Background = new SolidColorBrush(GlassPalette.SolidElevated(dark));
            }
        }

        if (_bottomHairline is not null)
        {
            _bottomHairline.IsVisible = showChrome && isFullBleedBar;
            _bottomHairline.Background = new SolidColorBrush(GlassPalette.Divider(dark));
        }

        IBrush primaryBrush = IsSet(ForegroundProperty) && Foreground is not null
            ? Foreground
            : new SolidColorBrush(GlassPalette.Label(dark));
        IBrush secondaryBrush = new SolidColorBrush(GlassPalette.SecondaryLabel(dark));

        if (_leadingPresenter is not null)
        {
            _leadingPresenter.IsVisible = Leading is not null;
            _leadingPresenter.Margin = Leading is not null && !CenterTitle
                ? new Thickness(0, 0, 10, 0)
                : default;
            _leadingPresenter.Foreground = primaryBrush;
        }

        if (_trailingPresenter is not null)
        {
            _trailingPresenter.IsVisible = Trailing is not null;
            _trailingPresenter.Margin = Trailing is not null && !CenterTitle
                ? new Thickness(10, 0, 0, 0)
                : default;
            _trailingPresenter.Foreground = primaryBrush;
        }

        if (_titleStack is not null)
        {
            _titleStack.IsVisible = Title is not null || Subtitle is not null;
            if (CenterTitle)
            {
                Grid.SetColumn(_titleStack, 0);
                Grid.SetColumnSpan(_titleStack, 3);
                _titleStack.HorizontalAlignment = HorizontalAlignment.Center;
            }
            else
            {
                Grid.SetColumn(_titleStack, 1);
                Grid.SetColumnSpan(_titleStack, 1);
                _titleStack.HorizontalAlignment = HorizontalAlignment.Left;
            }
        }

        if (_titlePresenter is not null)
        {
            _titlePresenter.IsVisible = Title is not null;
            _titlePresenter.Foreground = primaryBrush;
            _titlePresenter.HorizontalAlignment = CenterTitle
                ? HorizontalAlignment.Center
                : HorizontalAlignment.Left;
        }

        if (_subtitlePresenter is not null)
        {
            _subtitlePresenter.IsVisible = Subtitle is not null;
            _subtitlePresenter.Foreground = secondaryBrush;
            _subtitlePresenter.HorizontalAlignment = CenterTitle
                ? HorizontalAlignment.Center
                : HorizontalAlignment.Left;
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassAppBar>((parent, scope) =>
        {
            var glassBackdrop = new GlassChromeSurface
            {
                Name = "PART_GlassBackdrop",
                IsHitTestVisible = false,
                IsVisible = false,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var solidBackdrop = new Border
            {
                Name = "PART_SolidBackdrop",
                IsHitTestVisible = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var bottomHairline = new Border
            {
                Name = "PART_BottomHairline",
                Height = 0.5,
                VerticalAlignment = VerticalAlignment.Bottom,
                IsHitTestVisible = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var leadingPresenter = new ContentPresenter
            {
                Name = "PART_LeadingPresenter",
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                ZIndex = 1,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(LeadingProperty)
            }.RegisterInNameScope(scope);
            Grid.SetColumn(leadingPresenter, 0);

            var titlePresenter = new ContentPresenter
            {
                Name = "PART_TitlePresenter",
                FontSize = 17.0,
                FontWeight = FontWeight.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(TitleProperty)
            }.RegisterInNameScope(scope);

            var subtitlePresenter = new ContentPresenter
            {
                Name = "PART_SubtitlePresenter",
                FontSize = 12.0,
                FontWeight = FontWeight.Normal,
                VerticalAlignment = VerticalAlignment.Center,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(SubtitleProperty)
            }.RegisterInNameScope(scope);

            var titleStack = new StackPanel
            {
                Name = "PART_TitleStack",
                Orientation = Orientation.Vertical,
                Spacing = 1.0,
                VerticalAlignment = VerticalAlignment.Center,
                ZIndex = 0,
                Children = { titlePresenter, subtitlePresenter }
            }.RegisterInNameScope(scope);

            var trailingPresenter = new ContentPresenter
            {
                Name = "PART_TrailingPresenter",
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                ZIndex = 1,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(TrailingProperty)
            }.RegisterInNameScope(scope);
            Grid.SetColumn(trailingPresenter, 2);

            var contentGrid = new Grid
            {
                ClipToBounds = false,
                ColumnDefinitions = ColumnDefinitions.Parse("Auto,*,Auto"),
                [!Grid.MarginProperty] = new TemplateBinding(PaddingProperty),
                Children = { leadingPresenter, titleStack, trailingPresenter }
            };

            return new Grid
            {
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { glassBackdrop, solidBackdrop, bottomHairline, contentGrid }
            };
        });
}
