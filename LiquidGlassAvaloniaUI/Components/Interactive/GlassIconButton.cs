using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Circular or rounded-square 44×44 Liquid Glass icon button backed by <see cref="GlassChromeSurface"/>,
/// matching Apple iOS 27 navigation and toolbar chrome controls with tactile squash spring feedback.
/// </summary>
public class GlassIconButton : GlassButton
{
    public static readonly StyledProperty<GlassIconButtonShape> IconShapeProperty =
        AvaloniaProperty.Register<GlassIconButton, GlassIconButtonShape>(
            nameof(IconShape),
            GlassIconButtonShape.Circle);

    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<GlassIconButton, double>(nameof(Size), 44.0);

    static GlassIconButton()
    {
        PressScaleProperty.OverrideDefaultValue<GlassIconButton>(0.94);
        PaddingProperty.OverrideDefaultValue<GlassIconButton>(new Thickness(0));
        HorizontalContentAlignmentProperty.OverrideDefaultValue<GlassIconButton>(HorizontalAlignment.Center);
        VerticalContentAlignmentProperty.OverrideDefaultValue<GlassIconButton>(VerticalAlignment.Center);
    }

    public GlassIconButton()
    {
        ApplyIconGeometry();
    }

    public GlassIconButtonShape IconShape
    {
        get => GetValue(IconShapeProperty);
        set => SetValue(IconShapeProperty, value);
    }

    /// <summary>Width and height of the icon button in DIPs (default 44).</summary>
    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    protected override void ApplySizeDefaults()
    {
        // Icon button uses explicit Size property instead of text button padding/minHeight.
        ApplyIconGeometry();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconShapeProperty || change.Property == SizeProperty)
        {
            ApplyIconGeometry();
            UpdateVisualAppearance();
        }
        else if (change.Property == ContentProperty)
        {
            CenterSymbolIfNeeded();
        }
    }

    private void CenterSymbolIfNeeded()
    {
        if (Content is GlassSymbol symbol)
        {
            symbol.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center, BindingPriority.Style);
            symbol.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center, BindingPriority.Style);
        }
    }

    private void ApplyIconGeometry()
    {
        double sz = Size;
        SetValue(WidthProperty, sz, BindingPriority.Style);
        SetValue(HeightProperty, sz, BindingPriority.Style);
        SetValue(MinWidthProperty, sz, BindingPriority.Style);
        SetValue(MinHeightProperty, sz, BindingPriority.Style);
        SetValue(FontSizeProperty, sz * 0.45, BindingPriority.Style);
        SetValue(
            CornerRadiusProperty,
            IconShape == GlassIconButtonShape.Circle ? new CornerRadius(999) : new CornerRadius(12),
            BindingPriority.Style);
    }
}
