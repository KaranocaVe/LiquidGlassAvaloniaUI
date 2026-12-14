using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Crisp adaptive hairline divider supporting horizontal and vertical orientations,
/// leading/trailing insets, and automatic Light/Dark palette updates.
/// </summary>
public class GlassDivider : Control
{
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<GlassDivider, Orientation>(
            nameof(Orientation),
            Orientation.Horizontal);

    public static readonly StyledProperty<double> ThicknessProperty =
        AvaloniaProperty.Register<GlassDivider, double>(nameof(Thickness), 0.75);

    public static readonly StyledProperty<double> IndentProperty =
        AvaloniaProperty.Register<GlassDivider, double>(nameof(Indent), 0.0);

    public static readonly StyledProperty<double> EndIndentProperty =
        AvaloniaProperty.Register<GlassDivider, double>(nameof(EndIndent), 0.0);

    public static readonly StyledProperty<IBrush?> DividerBrushProperty =
        AvaloniaProperty.Register<GlassDivider, IBrush?>(nameof(DividerBrush), null);

    static GlassDivider()
    {
        IsHitTestVisibleProperty.OverrideDefaultValue<GlassDivider>(false);
        AffectsMeasure<GlassDivider>(OrientationProperty, ThicknessProperty);
        AffectsRender<GlassDivider>(
            OrientationProperty,
            ThicknessProperty,
            IndentProperty,
            EndIndentProperty,
            DividerBrushProperty);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public double Thickness
    {
        get => GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    public double Indent
    {
        get => GetValue(IndentProperty);
        set => SetValue(IndentProperty, value);
    }

    public double EndIndent
    {
        get => GetValue(EndIndentProperty);
        set => SetValue(EndIndentProperty, value);
    }

    public IBrush? DividerBrush
    {
        get => GetValue(DividerBrushProperty);
        set => SetValue(DividerBrushProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeVariantChanged;
        InvalidateVisual();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => InvalidateVisual();

    protected override Size MeasureOverride(Size availableSize)
    {
        double t = Math.Max(0.0, Thickness);
        return Orientation == Orientation.Horizontal
            ? new Size(0.0, t)
            : new Size(t, 0.0);
    }

    public override void Render(DrawingContext context)
    {
        double t = Math.Max(0.0, Thickness);
        if (t <= 0.0)
            return;

        IBrush brush = DividerBrush ?? new SolidColorBrush(GlassPalette.Divider(GlassPalette.IsDark(this)));

        if (Orientation == Orientation.Horizontal)
        {
            double x0 = Math.Max(0.0, Indent);
            double x1 = Bounds.Width - Math.Max(0.0, EndIndent);
            if (x1 <= x0)
                return;
            double y = (Bounds.Height - t) * 0.5;
            context.DrawRectangle(brush, null, new Rect(x0, y, x1 - x0, t));
        }
        else
        {
            double y0 = Math.Max(0.0, Indent);
            double y1 = Bounds.Height - Math.Max(0.0, EndIndent);
            if (y1 <= y0)
                return;
            double x = (Bounds.Width - t) * 0.5;
            context.DrawRectangle(brush, null, new Rect(x, y0, t, y1 - y0));
        }
    }
}
