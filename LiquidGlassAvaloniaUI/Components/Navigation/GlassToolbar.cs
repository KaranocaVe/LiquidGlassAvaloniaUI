using System;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Floating Apple iOS 27 pill toolbar backed by an interactive <see cref="GlassChromeSurface"/>
/// (default <c>52pt</c> height, capsule <c>CornerRadius(999)</c>), with optional full-bleed
/// top hairline mode when <see cref="TemplatedControl.CornerRadius"/> is zero.
/// </summary>
public class GlassToolbar : TemplatedControl
{
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<GlassToolbar, double>(nameof(Spacing), 10.0);

    public static readonly StyledProperty<HorizontalAlignment> HorizontalContentAlignmentProperty =
        AvaloniaProperty.Register<GlassToolbar, HorizontalAlignment>(
            nameof(HorizontalContentAlignment),
            HorizontalAlignment.Center);

    public static readonly StyledProperty<bool> ShowTopDividerProperty =
        AvaloniaProperty.Register<GlassToolbar, bool>(nameof(ShowTopDivider), true);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassToolbar, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    static GlassToolbar()
    {
        MinHeightProperty.OverrideDefaultValue<GlassToolbar>(52.0);
        PaddingProperty.OverrideDefaultValue<GlassToolbar>(new Thickness(14, 4));
        CornerRadiusProperty.OverrideDefaultValue<GlassToolbar>(new CornerRadius(999));
        ClipToBoundsProperty.OverrideDefaultValue<GlassToolbar>(false);
        TemplateProperty.OverrideDefaultValue<GlassToolbar>(CreateDefaultTemplate());
    }

    private GlassChromeSurface? _glassSurface;
    private Border? _solidSurface;
    private Border? _topDivider;
    private StackPanel? _itemsPanel;

    public GlassToolbar()
    {
        Items.CollectionChanged += OnItemsCollectionChanged;
    }

    [Content]
    public AvaloniaList<Control> Items { get; } = new();

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public HorizontalAlignment HorizontalContentAlignment
    {
        get => GetValue(HorizontalContentAlignmentProperty);
        set => SetValue(HorizontalContentAlignmentProperty, value);
    }

    public bool ShowTopDivider
    {
        get => GetValue(ShowTopDividerProperty);
        set => SetValue(ShowTopDividerProperty, value);
    }

    public GlassSurfaceStyle? SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_itemsPanel is not null)
            _itemsPanel.Children.Clear();

        base.OnApplyTemplate(e);
        _glassSurface = e.NameScope.Find<GlassChromeSurface>("PART_GlassSurface");
        _solidSurface = e.NameScope.Find<Border>("PART_SolidSurface");
        _topDivider = e.NameScope.Find<Border>("PART_TopDivider");
        _itemsPanel = e.NameScope.Find<StackPanel>("PART_ItemsPanel");

        SyncItemsPanel();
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

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SyncItemsPanel();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CornerRadiusProperty
            || change.Property == ShowTopDividerProperty
            || change.Property == SpacingProperty
            || change.Property == HorizontalContentAlignmentProperty
            || change.Property == SurfaceStyleProperty
            || change.Property == GlassTheme.SurfaceStyleProperty)
        {
            UpdateVisualAppearance();
        }
    }

    private void SyncItemsPanel()
    {
        if (_itemsPanel is null)
            return;

        _itemsPanel.Children.Clear();
        for (int i = 0; i < Items.Count; i++)
            _itemsPanel.Children.Add(Items[i]);
    }

    private void UpdateVisualAppearance()
    {
        bool dark = GlassPalette.IsDark(this);
        var style = SurfaceStyle ?? GlassTheme.GetSurfaceStyle(this);
        bool useGlass = style == GlassSurfaceStyle.Glass;
        var cr = CornerRadius;
        bool isFullBleed = cr.TopLeft <= 0 && cr.TopRight <= 0 && cr.BottomRight <= 0 && cr.BottomLeft <= 0;

        if (_itemsPanel is not null)
        {
            if (useGlass)
            {
                if (_solidSurface?.Child == _itemsPanel)
                    _solidSurface.Child = null;
                if (_glassSurface is not null && !ReferenceEquals(_glassSurface.Content, _itemsPanel))
                    _glassSurface.Content = _itemsPanel;
            }
            else
            {
                if (_glassSurface is not null && ReferenceEquals(_glassSurface.Content, _itemsPanel))
                    _glassSurface.Content = null;
                if (_solidSurface is not null && _solidSurface.Child != _itemsPanel)
                    _solidSurface.Child = _itemsPanel;
            }
        }

        if (_glassSurface is not null)
        {
            _glassSurface.IsVisible = useGlass;
            if (useGlass)
            {
                _glassSurface.CornerRadius = CornerRadius;
                _glassSurface.CornerSmoothing = 1.0;
                _glassSurface.IsInteractive = true;
                _glassSurface.IsProminent = false;
                _glassSurface.IsClearGlass = false;
                _glassSurface.GlassTint = null;
            }
        }

        if (_solidSurface is not null)
        {
            _solidSurface.IsVisible = !useGlass;
            if (!useGlass)
            {
                _solidSurface.CornerRadius = CornerRadius;
                _solidSurface.Background = new SolidColorBrush(GlassPalette.SolidElevated(dark));
            }
        }

        if (_topDivider is not null)
        {
            _topDivider.IsVisible = ShowTopDivider && isFullBleed;
            _topDivider.Background = new SolidColorBrush(GlassPalette.Divider(dark));
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassToolbar>((parent, scope) =>
        {
            var itemsPanel = new StackPanel
            {
                Name = "PART_ItemsPanel",
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                ClipToBounds = false,
                [!StackPanel.SpacingProperty] = new TemplateBinding(SpacingProperty),
                [!StackPanel.HorizontalAlignmentProperty] = new TemplateBinding(HorizontalContentAlignmentProperty)
            }.RegisterInNameScope(scope);

            var glassSurface = new GlassChromeSurface
            {
                Name = "PART_GlassSurface",
                IsInteractive = true,
                ClipToBounds = false,
                [!GlassChromeSurface.PaddingProperty] = new TemplateBinding(PaddingProperty),
                Content = itemsPanel
            }.RegisterInNameScope(scope);

            var solidSurface = new Border
            {
                Name = "PART_SolidSurface",
                IsVisible = false,
                [!Border.PaddingProperty] = new TemplateBinding(PaddingProperty)
            }.RegisterInNameScope(scope);

            var topDivider = new Border
            {
                Name = "PART_TopDivider",
                Height = 0.5,
                VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            return new Grid
            {
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { glassSurface, solidSurface, topDivider }
            };
        });
}
