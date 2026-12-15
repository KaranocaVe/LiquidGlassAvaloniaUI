using System;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;
using LiquidGlassAvaloniaUI.Geometry;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 26/27 inset grouped settings section with uppercase header, optional footer,
/// automatic inset <see cref="GlassDivider"/> injection between child items, G² corner clipping,
/// and <see cref="GlassTheme.SurfaceStyleProperty"/> propagation (defaulting to <see cref="GlassSurfaceStyle.Solid"/>).
/// </summary>
public class GlassGroupedSection : TemplatedControl
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<GlassGroupedSection, object?>(nameof(Header), null);

    public static readonly StyledProperty<object?> FooterProperty =
        AvaloniaProperty.Register<GlassGroupedSection, object?>(nameof(Footer), null);

    public static readonly StyledProperty<GlassSurfaceStyle> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassGroupedSection, GlassSurfaceStyle>(
            nameof(SurfaceStyle),
            GlassSurfaceStyle.Solid);

    public static readonly StyledProperty<bool> ShowDividersProperty =
        AvaloniaProperty.Register<GlassGroupedSection, bool>(nameof(ShowDividers), true);

    public static readonly StyledProperty<double> CornerSmoothingProperty =
        AvaloniaProperty.Register<GlassGroupedSection, double>(nameof(CornerSmoothing), 1.0);

    static GlassGroupedSection()
    {
        CornerRadiusProperty.OverrideDefaultValue<GlassGroupedSection>(new CornerRadius(24));
        ClipToBoundsProperty.OverrideDefaultValue<GlassGroupedSection>(false);
        TemplateProperty.OverrideDefaultValue<GlassGroupedSection>(CreateDefaultTemplate());
    }

    private ContentControl? _headerHost;
    private ContentControl? _footerHost;
    private Grid? _cardContainer;
    private GlassChromeSurface? _glassSurface;
    private Border? _solidShadow;
    private Border? _solidSurface;
    private Panel? _contentClipHost;
    private StackPanel? _itemsStack;

    private (double W, double H, double R, double S) _clipKey;
    private Avalonia.Media.Geometry? _cachedClip;

    public GlassGroupedSection()
    {
        GlassTheme.SetSurfaceStyle(this, SurfaceStyle);
        Items.CollectionChanged += OnItemsCollectionChanged;
    }

    /// <summary>Child controls hosted inside the grouped section card.</summary>
    [Content]
    public AvaloniaList<Control> Items { get; } = new();

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    public GlassSurfaceStyle SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    public bool ShowDividers
    {
        get => GetValue(ShowDividersProperty);
        set => SetValue(ShowDividersProperty, value);
    }

    public double CornerSmoothing
    {
        get => GetValue(CornerSmoothingProperty);
        set => SetValue(CornerSmoothingProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_cardContainer is not null)
            _cardContainer.SizeChanged -= OnCardContainerSizeChanged;
        if (_itemsStack is not null)
            _itemsStack.Children.Clear();

        _headerHost = e.NameScope.Find<ContentControl>("PART_HeaderHost");
        _footerHost = e.NameScope.Find<ContentControl>("PART_FooterHost");
        _cardContainer = e.NameScope.Find<Grid>("PART_CardContainer");
        _glassSurface = e.NameScope.Find<GlassChromeSurface>("PART_GlassSurface");
        _solidShadow = e.NameScope.Find<Border>("PART_SolidShadow");
        _solidSurface = e.NameScope.Find<Border>("PART_SolidSurface");
        _contentClipHost = e.NameScope.Find<Panel>("PART_ContentClipHost");
        _itemsStack = e.NameScope.Find<StackPanel>("PART_ItemsStack");

        if (_cardContainer is not null)
            _cardContainer.SizeChanged += OnCardContainerSizeChanged;

        RebuildItems();
        UpdateCardClip();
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

    private void OnCardContainerSizeChanged(object? sender, SizeChangedEventArgs e) => UpdateCardClip();

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildItems();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SurfaceStyleProperty)
        {
            GlassTheme.SetSurfaceStyle(this, SurfaceStyle);
            RebuildItems();
            UpdateVisualAppearance();
        }
        else if (change.Property == ShowDividersProperty)
        {
            RebuildItems();
        }
        else if (change.Property == CornerRadiusProperty || change.Property == CornerSmoothingProperty)
        {
            UpdateCardClip();
            UpdateVisualAppearance();
        }
        else if (change.Property == HeaderProperty || change.Property == FooterProperty)
        {
            UpdateHeaderFooter();
        }
    }

    private void RebuildItems()
    {
        if (_itemsStack is null)
            return;

        _itemsStack.Children.Clear();

        double endIndent = SurfaceStyle == GlassSurfaceStyle.Solid ? 16.0 : 0.0;
        int count = Items.Count;

        for (int i = 0; i < count; i++)
        {
            var item = Items[i];
            _itemsStack.Children.Add(item);

            if (ShowDividers && i < count - 1)
            {
                var next = Items[i + 1];
                if (item is GlassDivider || next is GlassDivider)
                    continue;

                bool hasLeading = (item is GlassListTile tile && tile.Leading is not null)
                                  || (item is GlassDisclosureGroup group && group.Leading is not null);
                double indent = hasLeading ? 56.0 : 16.0;

                _itemsStack.Children.Add(new GlassDivider
                {
                    Indent = indent,
                    EndIndent = endIndent
                });
            }
        }
    }

    private double ResolveEffectiveRadius(double width, double height)
    {
        var cr = CornerRadius;
        double raw = Math.Max(Math.Max(cr.TopLeft, cr.TopRight), Math.Max(cr.BottomLeft, cr.BottomRight));
        return ContinuousCornerMath.ClampRadius(width, height, raw);
    }

    private void UpdateCardClip()
    {
        if (_cardContainer is null)
            return;

        double w = _cardContainer.Bounds.Width;
        double h = _cardContainer.Bounds.Height;
        if (w <= 0 || h <= 0)
            return;

        double r = ResolveEffectiveRadius(w, h);
        double s = Math.Clamp(CornerSmoothing, 0.0, 1.0);
        var key = (Math.Round(w, 2), Math.Round(h, 2), Math.Round(r, 2), Math.Round(s, 3));
        if (key != _clipKey || _cachedClip is null)
        {
            _clipKey = key;
            _cachedClip = ContinuousCornerMath.BuildClipGeometry(w, h, r, s);
        }

        if (_contentClipHost is not null)
            _contentClipHost.Clip = _cachedClip;
    }

    private void UpdateHeaderFooter()
    {
        bool dark = GlassPalette.IsDark(this);
        bool useGlass = SurfaceStyle == GlassSurfaceStyle.Glass;
        var headerBrush = new SolidColorBrush(useGlass
            ? GlassPalette.SectionHeaderOnGlass(dark)
            : GlassPalette.SecondaryLabel(dark));
        var secondaryBrush = new SolidColorBrush(GlassPalette.SecondaryLabel(dark));

        if (_headerHost is not null)
        {
            _headerHost.IsVisible = Header is not null;
            if (Header is string headerText)
            {
                var tb = new TextBlock
                {
                    Text = headerText.ToUpperInvariant(),
                    FontSize = 11.5,
                    FontWeight = FontWeight.SemiBold,
                    LetterSpacing = 0.6,
                    Foreground = headerBrush,
                    TextWrapping = TextWrapping.Wrap
                };
                if (useGlass && dark)
                {
                    tb.Effect = new DropShadowEffect
                    {
                        BlurRadius = 6,
                        OffsetX = 0,
                        OffsetY = 1,
                        Color = Color.FromArgb(130, 0, 0, 0)
                    };
                }
                _headerHost.Content = tb;
            }
            else
            {
                _headerHost.Foreground = headerBrush;
                _headerHost.Content = Header;
            }
        }

        if (_footerHost is not null)
        {
            _footerHost.IsVisible = Footer is not null;
            if (Footer is string footerText)
            {
                _footerHost.Content = new TextBlock
                {
                    Text = footerText,
                    FontSize = 12.0,
                    Foreground = secondaryBrush,
                    TextWrapping = TextWrapping.Wrap
                };
            }
            else
            {
                _footerHost.Foreground = secondaryBrush;
                _footerHost.Content = Footer;
            }
        }
    }

    private void UpdateVisualAppearance()
    {
        bool dark = GlassPalette.IsDark(this);
        bool useGlass = SurfaceStyle == GlassSurfaceStyle.Glass;

        UpdateHeaderFooter();

        if (_glassSurface is not null)
        {
            _glassSurface.IsVisible = useGlass;
            if (useGlass)
            {
                _glassSurface.CornerRadius = CornerRadius;
                _glassSurface.CornerSmoothing = CornerSmoothing;
                _glassSurface.IsOverlayPlatter = true;
            }
        }

        if (_solidShadow is not null)
        {
            _solidShadow.IsVisible = !useGlass;
            if (!useGlass)
            {
                _solidShadow.CornerRadius = CornerRadius;
                _solidShadow.Background = new SolidColorBrush(GlassPalette.SolidCard(dark));
                _solidShadow.BoxShadow = new BoxShadows(new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = dark ? 6 : 3,
                    Blur = dark ? 18 : 14,
                    Spread = 0,
                    Color = dark ? Color.FromArgb(64, 0, 0, 0) : Color.FromArgb(14, 0, 0, 0)
                });
            }
        }

        if (_solidSurface is not null)
        {
            _solidSurface.IsVisible = !useGlass;
            if (!useGlass)
            {
                _solidSurface.CornerRadius = CornerRadius;
                _solidSurface.Background = new SolidColorBrush(GlassPalette.SolidCard(dark));
                _solidSurface.BorderThickness = new Thickness(1.0);
                _solidSurface.BorderBrush = new SolidColorBrush(GlassPalette.SolidCardBorder(dark));
            }
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassGroupedSection>((parent, scope) =>
        {
            var headerHost = new ContentControl
            {
                Name = "PART_HeaderHost",
                Margin = new Thickness(16, 0, 16, 6),
                FontSize = 12.0,
                FontWeight = FontWeight.SemiBold,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var glass = new GlassChromeSurface
            {
                Name = "PART_GlassSurface",
                IsHitTestVisible = false,
                ClipToBounds = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var solidShadow = new Border
            {
                Name = "PART_SolidShadow",
                Margin = new Thickness(0.5),
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var solidSurface = new Border
            {
                Name = "PART_SolidSurface",
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var itemsStack = new StackPanel
            {
                Name = "PART_ItemsStack",
                Orientation = Orientation.Vertical
            }.RegisterInNameScope(scope);

            var contentClipHost = new Panel
            {
                Name = "PART_ContentClipHost",
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { itemsStack }
            }.RegisterInNameScope(scope);

            var cardContainer = new Grid
            {
                Name = "PART_CardContainer",
                ClipToBounds = false,
                Children = { glass, solidShadow, solidSurface, contentClipHost }
            }.RegisterInNameScope(scope);

            var footerHost = new ContentControl
            {
                Name = "PART_FooterHost",
                Margin = new Thickness(16, 6, 16, 0),
                FontSize = 12.0,
                IsVisible = false
            }.RegisterInNameScope(scope);

            return new StackPanel
            {
                Orientation = Orientation.Vertical,
                ClipToBounds = false,
                Children = { headerHost, cardContainer, footerHost }
            };
        });
}
