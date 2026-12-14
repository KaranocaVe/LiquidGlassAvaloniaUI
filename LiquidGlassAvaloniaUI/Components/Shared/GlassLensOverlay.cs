using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Rendering;
using SkiaSharp;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Interactive lifted crystal lens overlay (<c>_UILiquidLensView</c>) used by
/// <see cref="GlassSwitch"/>, <see cref="GlassSlider"/>, <see cref="GlassSegmentedControl"/>,
/// and <see cref="GlassTabBar"/>.
/// </summary>
internal sealed class GlassLensOverlay : Panel
{
    public static readonly StyledProperty<double> CornerRadiusDipProperty =
        AvaloniaProperty.Register<GlassLensOverlay, double>(nameof(CornerRadiusDip), 9999.0);

    private readonly OuterShadowControl _outerShadow;
    private readonly LensOpticalControl _lensHost;
    private LiquidGlassLensParams _params;
    private Action<SKCanvas, float, float>? _renderContent;

    public GlassLensOverlay()
    {
        ClipToBounds = false;
        IsHitTestVisible = false;

        _outerShadow = new OuterShadowControl { Owner = this, ClipToBounds = false, IsHitTestVisible = false };
        _lensHost = new LensOpticalControl { Owner = this, ClipToBounds = false, IsHitTestVisible = false };

        Children.Add(_outerShadow);
        Children.Add(_lensHost);
    }

    public double CornerRadiusDip
    {
        get => GetValue(CornerRadiusDipProperty);
        set => SetValue(CornerRadiusDipProperty, value);
    }

    public void Configure(LiquidGlassLensParams parameters, Action<SKCanvas, float, float>? renderContent = null)
    {
        _params = parameters;
        _renderContent = renderContent;
        InvalidateLens();
    }

    public void InvalidateLens()
    {
        _outerShadow.InvalidateVisual();
        _lensHost.InvalidateVisual();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        InvalidateLens();
    }

    internal void RenderOuterShadow(DrawingContext context, Size size)
    {
        if (size.Width <= 0 || size.Height <= 0 || _params.InnerShadowOpacity <= 0.001f)
            return;

        float r = (float)Math.Min(CornerRadiusDip, Math.Min(size.Width, size.Height) * 0.5);
        var bounds = new Rect(-24, -18, size.Width + 48, size.Height + 48);
        context.Custom(new LiquidGlassLensOuterShadowOperation(bounds, size, r, _params.InnerShadowOpacity));
    }

    internal void RenderLens(DrawingContext context, Size size)
    {
        if (size.Width <= 0 || size.Height <= 0)
            return;

        float r = (float)Math.Min(CornerRadiusDip, Math.Min(size.Width, size.Height) * 0.5);
        var bounds = new Rect(-2, -2, size.Width + 4, size.Height + 4);
        context.Custom(new LiquidGlassLensDrawOperation(bounds, size, r, _params, _renderContent));
    }

    private sealed class OuterShadowControl : Control
    {
        public GlassLensOverlay? Owner { get; set; }
        public override void Render(DrawingContext context) => Owner?.RenderOuterShadow(context, Bounds.Size);
    }

    private sealed class LensOpticalControl : Control
    {
        public GlassLensOverlay? Owner { get; set; }

        public LensOpticalControl()
        {
            BackdropEffect = new BlurEffect { Radius = 0.001 };
            BackdropEffectCache = new VolatileBackdropEffectCache();
            BackdropEffectBoundsSource = BackdropEffectBoundsSource.Layout;
        }

        public override void Render(DrawingContext context) => Owner?.RenderLens(context, Bounds.Size);
    }
}
