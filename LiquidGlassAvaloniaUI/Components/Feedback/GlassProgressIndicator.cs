using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 26/27 Liquid Glass determinate and indeterminate progress indicator supporting
/// linear glowing pill bars and circular rounded-cap progress rings with VSync animation.
/// </summary>
public class GlassProgressIndicator : Control
{
    public static readonly StyledProperty<GlassProgressVariant> VariantProperty =
        AvaloniaProperty.Register<GlassProgressIndicator, GlassProgressVariant>(
            nameof(Variant),
            GlassProgressVariant.Linear);

    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<GlassProgressIndicator, double>(nameof(Value), 0.0);

    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<GlassProgressIndicator, double>(nameof(Minimum), 0.0);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<GlassProgressIndicator, double>(nameof(Maximum), 1.0);

    public static readonly StyledProperty<bool> IsIndeterminateProperty =
        AvaloniaProperty.Register<GlassProgressIndicator, bool>(nameof(IsIndeterminate), false);

    public static readonly StyledProperty<Color?> AccentColorProperty =
        AvaloniaProperty.Register<GlassProgressIndicator, Color?>(nameof(AccentColor), null);

    public static readonly StyledProperty<Color?> TrackColorProperty =
        AvaloniaProperty.Register<GlassProgressIndicator, Color?>(nameof(TrackColor), null);

    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<GlassProgressIndicator, double>(nameof(StrokeThickness), 3.0);

    public static readonly StyledProperty<double> BarHeightProperty =
        AvaloniaProperty.Register<GlassProgressIndicator, double>(nameof(BarHeight), 6.0);

    static GlassProgressIndicator()
    {
        ClipToBoundsProperty.OverrideDefaultValue<GlassProgressIndicator>(false);
        IsHitTestVisibleProperty.OverrideDefaultValue<GlassProgressIndicator>(false);
        AffectsMeasure<GlassProgressIndicator>(VariantProperty, StrokeThicknessProperty, BarHeightProperty);
        AffectsRender<GlassProgressIndicator>(
            VariantProperty,
            ValueProperty,
            MinimumProperty,
            MaximumProperty,
            IsIndeterminateProperty,
            AccentColorProperty,
            TrackColorProperty,
            StrokeThicknessProperty,
            BarHeightProperty);
    }

    private bool _animRunning;
    private TimeSpan _lastFrameTime;
    private double _phase;

    public GlassProgressVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public bool IsIndeterminate
    {
        get => GetValue(IsIndeterminateProperty);
        set => SetValue(IsIndeterminateProperty, value);
    }

    public Color? AccentColor
    {
        get => GetValue(AccentColorProperty);
        set => SetValue(AccentColorProperty, value);
    }

    public Color? TrackColor
    {
        get => GetValue(TrackColorProperty);
        set => SetValue(TrackColorProperty, value);
    }

    public double StrokeThickness
    {
        get => GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public double BarHeight
    {
        get => GetValue(BarHeightProperty);
        set => SetValue(BarHeightProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeVariantChanged;
        EffectiveViewportChanged += OnEffectiveViewportChanged;
        UpdateAnimationLoopState();
        InvalidateVisual();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        EffectiveViewportChanged -= OnEffectiveViewportChanged;
        _animRunning = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => InvalidateVisual();

    private void OnEffectiveViewportChanged(object? sender, Avalonia.Layout.EffectiveViewportChangedEventArgs e) =>
        UpdateAnimationLoopState();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsIndeterminateProperty || change.Property == IsVisibleProperty)
            UpdateAnimationLoopState();
    }

    private void UpdateAnimationLoopState()
    {
        if (IsIndeterminate && IsEffectivelyVisible)
            StartAnimationLoop();
        else
            _animRunning = false;
    }

    private void StartAnimationLoop()
    {
        if (_animRunning)
            return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        _animRunning = true;
        _lastFrameTime = TimeSpan.Zero;
        topLevel.RequestAnimationFrame(OnAnimationFrame);
    }

    private void OnAnimationFrame(TimeSpan frameTime)
    {
        if (!_animRunning || !IsIndeterminate || !IsEffectivelyVisible)
        {
            _animRunning = false;
            return;
        }

        double dt = _lastFrameTime == TimeSpan.Zero
            ? 1.0 / 60.0
            : Math.Clamp((frameTime - _lastFrameTime).TotalSeconds, 0.001, 0.05);
        _lastFrameTime = frameTime;

        double period = Variant == GlassProgressVariant.Circular ? 0.95 : 1.35;
        _phase = (_phase + dt / period) % 1.0;
        InvalidateVisual();

        if (TopLevel.GetTopLevel(this) is { } topLevel)
            topLevel.RequestAnimationFrame(OnAnimationFrame);
        else
            _animRunning = false;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Variant == GlassProgressVariant.Circular)
        {
            const double defaultDiameter = 32.0;
            bool finiteW = !double.IsInfinity(availableSize.Width);
            bool finiteH = !double.IsInfinity(availableSize.Height);
            double d = finiteW && finiteH
                ? Math.Min(availableSize.Width, availableSize.Height)
                : finiteW
                    ? Math.Min(availableSize.Width, defaultDiameter)
                    : finiteH
                        ? Math.Min(availableSize.Height, defaultDiameter)
                        : defaultDiameter;
            d = Math.Max(d, Math.Max(12.0, StrokeThickness * 2.0 + 4.0));
            return new Size(d, d);
        }

        double w = double.IsInfinity(availableSize.Width) ? 160.0 : availableSize.Width;
        double h = Math.Max(2.0, BarHeight);
        return new Size(w, h);
    }

    public override void Render(DrawingContext context)
    {
        if (IsIndeterminate && !_animRunning && IsEffectivelyVisible)
            StartAnimationLoop();

        bool dark = GlassPalette.IsDark(this);
        Color accent = AccentColor ?? GlassPalette.Accent(dark);
        Color track = TrackColor ?? GlassPalette.SliderInactiveTrack(dark);

        double range = Maximum - Minimum;
        double fraction = range > 1e-9 ? Math.Clamp((Value - Minimum) / range, 0.0, 1.0) : 0.0;

        if (Variant == GlassProgressVariant.Circular)
            RenderCircular(context, dark, accent, track, fraction);
        else
            RenderLinear(context, dark, accent, track, fraction);
    }

    private void RenderLinear(DrawingContext context, bool dark, Color accent, Color track, double fraction)
    {
        double w = Bounds.Width;
        double h = Bounds.Height;
        if (w <= 0.5 || h <= 0.5)
            return;

        double barH = Math.Clamp(BarHeight, 2.0, Math.Max(2.0, h));
        double y = (h - barH) * 0.5;
        double r = barH * 0.5;

        var trackRect = new Rect(0, y, w, barH);
        var trackRim = new Pen(
            new SolidColorBrush(dark ? Color.FromArgb(24, 255, 255, 255) : Color.FromArgb(18, 0, 0, 0)),
            0.5);
        context.DrawRectangle(new SolidColorBrush(track), trackRim, trackRect, r, r);

        var accentBrush = new SolidColorBrush(accent);
        var glowShadows = new BoxShadows(new BoxShadow
        {
            OffsetX = 0,
            OffsetY = 0,
            Blur = dark ? 10 : 7,
            Spread = 0,
            Color = GlassPalette.WithAlpha(accent, (byte)(dark ? 118 : 76))
        });

        var sheenBrush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(92, 255, 255, 255), 0.0),
                new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.65)
            }
        };

        if (IsIndeterminate)
        {
            double segW = Math.Clamp(w * 0.30, Math.Min(w, barH * 2.0), w);
            double eased = 0.5 - 0.5 * Math.Cos(Math.PI * _phase);
            double rawX = -segW + eased * (w + segW);
            double x0 = Math.Max(0.0, rawX);
            double x1 = Math.Min(w, rawX + segW);
            double drawW = x1 - x0;
            if (drawW > 0.5)
            {
                double pillR = Math.Min(r, drawW * 0.5);
                var segRect = new Rect(x0, y, drawW, barH);
                context.DrawRectangle(accentBrush, null, segRect, pillR, pillR, glowShadows);
                context.DrawRectangle(sheenBrush, null, segRect, pillR, pillR);
            }
        }
        else
        {
            double fillW = w * fraction;
            if (fillW > 0.5)
            {
                double pillR = Math.Min(r, fillW * 0.5);
                var fillRect = new Rect(0, y, fillW, barH);
                context.DrawRectangle(accentBrush, null, fillRect, pillR, pillR, glowShadows);
                context.DrawRectangle(sheenBrush, null, fillRect, pillR, pillR);
            }
        }
    }

    private void RenderCircular(DrawingContext context, bool dark, Color accent, Color track, double fraction)
    {
        double size = Math.Min(Bounds.Width, Bounds.Height);
        if (size <= 2.0)
            return;

        double stroke = Math.Clamp(StrokeThickness, 1.0, size * 0.35);
        double radius = Math.Max(1.0, (size - stroke) * 0.5);
        var center = new Point(Bounds.Width * 0.5, Bounds.Height * 0.5);

        context.DrawEllipse(null, new Pen(new SolidColorBrush(track), stroke), center, radius, radius);

        double startDeg = IsIndeterminate ? (-90.0 + _phase * 360.0) : -90.0;
        double sweepDeg = IsIndeterminate ? 95.0 : (fraction * 360.0);
        if (sweepDeg <= 0.2)
            return;

        var glowPen = new Pen(
            new SolidColorBrush(GlassPalette.WithAlpha(accent, (byte)(dark ? 78 : 50))),
            stroke + 3.0,
            lineCap: PenLineCap.Round);
        var mainPen = new Pen(
            new SolidColorBrush(accent),
            stroke,
            lineCap: PenLineCap.Round);

        if (sweepDeg >= 359.5)
        {
            context.DrawEllipse(null, glowPen, center, radius, radius);
            context.DrawEllipse(null, mainPen, center, radius, radius);
            return;
        }

        double startRad = startDeg * (Math.PI / 180.0);
        double endRad = (startDeg + sweepDeg) * (Math.PI / 180.0);
        var p0 = new Point(center.X + radius * Math.Cos(startRad), center.Y + radius * Math.Sin(startRad));
        var p1 = new Point(center.X + radius * Math.Cos(endRad), center.Y + radius * Math.Sin(endRad));

        var arc = new StreamGeometry();
        using (var ctx = arc.Open())
        {
            ctx.BeginFigure(p0, false);
            ctx.ArcTo(
                p1,
                new Size(radius, radius),
                0.0,
                sweepDeg > 180.0,
                SweepDirection.Clockwise,
                true);
            ctx.EndFigure(false);
        }

        context.DrawGeometry(null, glowPen, arc);
        context.DrawGeometry(null, mainPen, arc);
    }
}
