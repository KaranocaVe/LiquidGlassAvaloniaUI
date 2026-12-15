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
/// Groups multiple actions into a single unified Apple iOS 27 <see cref="GlassChromeSurface"/>
/// capsule platter (1 GPU backdrop snapshot for the entire cluster) with whisper-subtle 1px
/// vertical separators, matching the top-right <c>Solid | 🌙 | •••</c> navigation pill.
/// </summary>
public class GlassButtonGroup : TemplatedControl
{
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<GlassButtonGroup, Orientation>(nameof(Orientation), Orientation.Horizontal);

    public static readonly StyledProperty<bool> ShowDividersProperty =
        AvaloniaProperty.Register<GlassButtonGroup, bool>(nameof(ShowDividers), false);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassButtonGroup, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    public static readonly StyledProperty<double> ItemSpacingProperty =
        AvaloniaProperty.Register<GlassButtonGroup, double>(nameof(ItemSpacing), 2.0);

    static GlassButtonGroup()
    {
        MinHeightProperty.OverrideDefaultValue<GlassButtonGroup>(44.0);
        CornerRadiusProperty.OverrideDefaultValue<GlassButtonGroup>(new CornerRadius(999));
        PaddingProperty.OverrideDefaultValue<GlassButtonGroup>(new Thickness(4));
        ClipToBoundsProperty.OverrideDefaultValue<GlassButtonGroup>(false);
        TemplateProperty.OverrideDefaultValue<GlassButtonGroup>(CreateDefaultTemplate());
    }

    private GlassChromeSurface? _glass;
    private Border? _solidBg;
    private StackPanel? _itemsHost;

    public GlassButtonGroup()
    {
        Items.CollectionChanged += OnItemsChanged;
    }

    [Content]
    public AvaloniaList<Control> Items { get; } = new();

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public bool ShowDividers
    {
        get => GetValue(ShowDividersProperty);
        set => SetValue(ShowDividersProperty, value);
    }

    public GlassSurfaceStyle? SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    public double ItemSpacing
    {
        get => GetValue(ItemSpacingProperty);
        set => SetValue(ItemSpacingProperty, value);
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildItems();

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _glass = e.NameScope.Find<GlassChromeSurface>("PART_Glass");
        _solidBg = e.NameScope.Find<Border>("PART_SolidBg");
        _itemsHost = e.NameScope.Find<StackPanel>("PART_ItemsHost");
        RebuildItems();
        UpdateChrome();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeChanged;
        UpdateChrome();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        RebuildItems();
        UpdateChrome();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OrientationProperty || change.Property == ShowDividersProperty || change.Property == ItemSpacingProperty)
            RebuildItems();
        else if (change.Property == SurfaceStyleProperty || change.Property == GlassTheme.SurfaceStyleProperty || change.Property == CornerRadiusProperty)
            UpdateChrome();
    }

    private void UpdateChrome()
    {
        bool dark = GlassPalette.IsDark(this);
        var style = SurfaceStyle ?? GlassTheme.GetSurfaceStyle(this);
        bool useGlass = style == GlassSurfaceStyle.Glass;

        if (_itemsHost is not null)
        {
            if (useGlass)
            {
                if (_solidBg?.Child == _itemsHost)
                    _solidBg.Child = null;
                if (_glass is not null && !ReferenceEquals(_glass.Content, _itemsHost))
                    _glass.Content = _itemsHost;
            }
            else
            {
                if (_glass is not null && ReferenceEquals(_glass.Content, _itemsHost))
                    _glass.Content = null;
                if (_solidBg is not null && _solidBg.Child != _itemsHost)
                    _solidBg.Child = _itemsHost;
            }
        }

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

    private void RebuildItems()
    {
        if (_itemsHost is null)
            return;

        _itemsHost.Children.Clear();
        _itemsHost.Orientation = Orientation;
        _itemsHost.Spacing = ShowDividers ? 0 : ItemSpacing;

        bool dark = GlassPalette.IsDark(this);
        var divBrush = new SolidColorBrush(GlassPalette.Divider(dark));

        for (int i = 0; i < Items.Count; i++)
        {
            var child = Items[i];
            // Child GlassButtons inside a shared group default to Transparent so they share one glass surface.
            if (child is GlassButton gb)
            {
                if (gb is GlassToggleButton tb)
                {
                    if (!tb.IsChecked && !tb.IsSet(GlassButton.ButtonStyleProperty))
                        tb.SetValue(GlassButton.ButtonStyleProperty, GlassButtonStyle.Transparent, BindingPriority.Style);
                }
                else if (!gb.IsSet(GlassButton.ButtonStyleProperty))
                {
                    gb.SetValue(GlassButton.ButtonStyleProperty, GlassButtonStyle.Transparent, BindingPriority.Style);
                }

                if (gb is GlassIconButton ib)
                {
                    if (!ib.IsSet(GlassIconButton.SizeProperty))
                        ib.SetValue(GlassIconButton.SizeProperty, 36.0, BindingPriority.Style);
                }
                else if (gb.ButtonSize == GlassButtonSize.Medium && !gb.IsSet(HeightProperty))
                {
                    gb.SetValue(MinHeightProperty, 36.0, BindingPriority.Style);
                    gb.SetValue(PaddingProperty, new Thickness(14, 0), BindingPriority.Style);
                }
            }

            _itemsHost.Children.Add(child);

            if (ShowDividers && i < Items.Count - 1)
            {
                _itemsHost.Children.Add(Orientation == Orientation.Horizontal
                    ? new Border { Width = 1.0, Margin = new Thickness(2, 6), Background = divBrush, IsHitTestVisible = false }
                    : new Border { Height = 1.0, Margin = new Thickness(6, 2), Background = divBrush, IsHitTestVisible = false });
            }
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassButtonGroup>((parent, scope) =>
        {
            var itemsHost = new StackPanel
            {
                Name = "PART_ItemsHost",
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            }.RegisterInNameScope(scope);

            var glass = new GlassChromeSurface
            {
                Name = "PART_Glass",
                IsInteractive = true,
                ClipToBounds = false,
                [!GlassChromeSurface.PaddingProperty] = new TemplateBinding(PaddingProperty),
                Content = itemsHost
            }.RegisterInNameScope(scope);

            var solid = new Border
            {
                Name = "PART_SolidBg",
                IsVisible = false,
                [!Border.PaddingProperty] = new TemplateBinding(PaddingProperty)
            }.RegisterInNameScope(scope);

            return new Grid
            {
                ClipToBounds = false,
                Children = { glass, solid }
            };
        });
}
