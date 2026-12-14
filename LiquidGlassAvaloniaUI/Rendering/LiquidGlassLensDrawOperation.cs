using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace LiquidGlassAvaloniaUI.Rendering;

/// <summary>
/// Optical configuration for an Apple iOS 27 <c>_UILiquidLensView</c> lifted crystal lens.
/// Covers compact thumb lenses (Switch / Slider) and bar indicator magnifying lenses (TabBar / SegmentedControl).
/// </summary>
internal readonly struct LiquidGlassLensParams
{
    public bool IsBarLens { get; init; }
    public float Thickness { get; init; }
    public float RefractiveIndex { get; init; }
    public float PinchStrength { get; init; }
    public float PinchDipX { get; init; }
    public float PinchDipY { get; init; }

    public float BackdropDisplacement { get; init; }
    public float BackdropBevel { get; init; }
    public float Ovalization { get; init; }
    public float Lift { get; init; }

    public float Aberration { get; init; }
    public float AberrationBand { get; init; }

    public float ContentDisplacement { get; init; }
    public float ContentBevel { get; init; }
    public Color ContentBackdrop { get; init; }

    public float RimShade { get; init; }
    public float RimLight { get; init; }
    public float RimShadeEnds { get; init; }
    public bool IsDark { get; init; }

    public float InnerShadowOpacity { get; init; }

    public static LiquidGlassLensParams ForSwitch(bool isDark, float lift = 1.0f)
    {
        float l = Math.Clamp(lift, 0f, 1f);
        float rimFade = Math.Clamp(l * 1.6f, 0f, 1f);
        return new()
        {
            IsBarLens = false,
            Thickness = 28.0f / 3.0f,
            RefractiveIndex = 1.0f + 0.38f * l,
            PinchStrength = l,
            PinchDipX = 15.5f,
            PinchDipY = 29.5f,
            RimShade = 1.0f * rimFade,
            RimLight = 1.0f * rimFade,
            RimShadeEnds = 0.56f,
            IsDark = isDark,
            Lift = l,
            InnerShadowOpacity = 0.06f * l
        };
    }

    public static LiquidGlassLensParams ForSlider(bool isDark, float lift = 1.0f)
    {
        float l = Math.Clamp(lift, 0f, 1f);
        float rimFade = Math.Clamp(l * 1.6f, 0f, 1f);
        return new()
        {
            IsBarLens = false,
            Thickness = 28.0f / 3.0f,
            RefractiveIndex = 1.0f + 0.07f * l,
            PinchStrength = 0.0f,
            PinchDipX = 0f,
            PinchDipY = 0f,
            RimShade = 1.0f * rimFade,
            RimLight = 1.0f * rimFade,
            RimShadeEnds = 0.56f,
            IsDark = isDark,
            Lift = l,
            InnerShadowOpacity = 0.06f * l
        };
    }

    public static LiquidGlassLensParams ForTabBar(bool isDark, float lift = 1.0f)
    {
        float l = Math.Clamp(lift, 0f, 1f);
        float rimFade = Math.Clamp(l * 1.4f, 0f, 1f);
        return new()
        {
            IsBarLens = true,
            Thickness = 28.0f / 3.0f,
            RefractiveIndex = 1.17f,
            BackdropDisplacement = 9.0f * l,
            BackdropBevel = 36.0f,
            Ovalization = 0.5f,
            Lift = l,
            Aberration = 2.7f * l,
            AberrationBand = 14.0f,
            ContentDisplacement = -17.5f * l,
            ContentBevel = 11.2f,
            ContentBackdrop = isDark ? Color.FromRgb(0x20, 0x20, 0x24) : Color.FromRgb(0xF5, 0xF5, 0xF7),
            RimShade = 1.0f * rimFade,
            RimLight = 1.0f * rimFade,
            RimShadeEnds = 0.56f,
            IsDark = isDark,
            InnerShadowOpacity = 0.06f * l
        };
    }

    public static LiquidGlassLensParams ForSegmentedControl(bool isDark, float lift = 1.0f)
    {
        float l = Math.Clamp(lift, 0f, 1f);
        float rimFade = Math.Clamp(l * 1.4f, 0f, 1f);
        return new()
        {
            IsBarLens = true,
            Thickness = 28.0f / 3.0f,
            RefractiveIndex = 1.17f,
            BackdropDisplacement = 9.0f * l,
            BackdropBevel = 36.0f,
            Ovalization = 0.5f,
            Lift = l,
            Aberration = 1.7f * l,
            AberrationBand = 8.8f,
            ContentDisplacement = -17.5f * l,
            ContentBevel = 11.2f,
            ContentBackdrop = isDark ? Color.FromRgb(0x28, 0x28, 0x2C) : Color.FromRgb(0xF5, 0xF5, 0xF7),
            RimShade = 1.0f * rimFade,
            RimLight = 1.0f * rimFade,
            RimShadeEnds = 0.56f,
            IsDark = isDark,
            InnerShadowOpacity = 0.06f * l
        };
    }
}

/// <summary>
/// Draws the exterior-clipped drop shadow of a lifted <c>_UILiquidLensView</c>
/// (<c>offsetY = 7pt, sigma = 4.5pt, opacity = 0.06</c>).
/// </summary>
internal sealed class LiquidGlassLensOuterShadowOperation : ICustomDrawOperation
{
    private readonly Rect _bounds;
    private readonly Size _lensSize;
    private readonly float _radius;
    private readonly float _opacity;

    public LiquidGlassLensOuterShadowOperation(Rect bounds, Size lensSize, float radius, float opacity)
    {
        _bounds = bounds;
        _lensSize = lensSize;
        _radius = radius;
        _opacity = opacity;
    }

    public Rect Bounds => _bounds;
    public void Dispose() { }
    public bool Equals(ICustomDrawOperation? other) => false;
    public bool HitTest(Point p) => false;

    public void Render(ImmediateDrawingContext context)
    {
        if (_opacity <= 0.001f || _lensSize.Width <= 0 || _lensSize.Height <= 0)
            return;

        var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
        if (leaseFeature is null)
            return;

        using var lease = leaseFeature.Lease();
        SKCanvas canvas = lease.SkCanvas;

        float w = (float)_lensSize.Width;
        float h = (float)_lensSize.Height;
        float r = MathF.Min(_radius, MathF.Min(w, h) * 0.5f);

        using var shape = new SKRoundRect(SKRect.Create(0, 0, w, h), r, r);
        using var shifted = new SKRoundRect(SKRect.Create(0, 7.0f, w, h), r, r);
        using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4.5f);
        using var paint = new SKPaint
        {
            Color = new SKColor(0, 0, 0, (byte)Math.Clamp(_opacity * 255f, 0f, 255f)),
            MaskFilter = blur,
            IsAntialias = true
        };

        canvas.Save();
        canvas.ClipRoundRect(shape, SKClipOperation.Difference, antialias: true);
        canvas.DrawRoundRect(shifted, paint);
        canvas.Restore();
    }
}

/// <summary>
/// Draws an Apple iOS 27 <c>_UILiquidLensView</c>:
///   1. Crystal backdrop refraction / concave pinch / nativeLens + 5-tap spectral CA (<c>LiquidGlassLens.sksl</c>)
///   2. Optional offscreen magnified selected content warped through <c>LiquidGlassContentWarp.sksl</c>
///   3. Native top inner shadow (<c>offsetY = 7pt, sigma = 4.5pt, alpha = 0.06</c>, inset 1.25pt so top specular rim stays crisp)
/// </summary>
internal sealed class LiquidGlassLensDrawOperation : ICustomDrawOperation
{
    private readonly Rect _bounds;
    private readonly Size _lensSize;
    private readonly float _radius;
    private readonly LiquidGlassLensParams _params;
    private readonly Action<SKCanvas, float, float>? _renderContent;

    public LiquidGlassLensDrawOperation(
        Rect bounds,
        Size lensSize,
        float radius,
        LiquidGlassLensParams parameters,
        Action<SKCanvas, float, float>? renderContent = null)
    {
        _bounds = bounds;
        _lensSize = lensSize;
        _radius = radius;
        _params = parameters;
        _renderContent = renderContent;
    }

    public Rect Bounds => _bounds;
    public void Dispose() { }
    public bool Equals(ICustomDrawOperation? other) => false;
    public bool HitTest(Point p) => false;

    public void Render(ImmediateDrawingContext context)
    {
        if (_lensSize.Width <= 0 || _lensSize.Height <= 0)
            return;

        var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
        if (leaseFeature is null)
            return;

        SKRuntimeEffect? lensEffect = LiquidGlassShaderRegistry.Lens;
        if (lensEffect is null)
            return;

        using var lease = leaseFeature.Lease();
        SKCanvas canvas = lease.SkCanvas;
        SKSurface? surface = lease.SkSurface;
        GRContext? grContext = lease.GrContext;
        if (surface is null)
            return;

        float w = (float)_lensSize.Width;
        float h = (float)_lensSize.Height;
        float r = MathF.Min(_radius, MathF.Min(w, h) * 0.5f);
        float marginDip = MathF.Max(MathF.Max(_params.PinchDipY, _params.BackdropDisplacement) + 16.0f, 24.0f);

        if (!LiquidGlassBackdropReader.TryCapture(surface, canvas, _bounds, marginDip, out var capture))
            return;

        using (capture)
        {
            // Pass 1: Crystal lifted lens backdrop refraction (LiquidGlassLens.sksl)
            using SKShader bgShader = SKShader.CreateImage(
                capture.Image,
                SKShaderTileMode.Clamp,
                SKShaderTileMode.Clamp,
                new SKSamplingOptions(SKFilterMode.Linear),
                capture.SnapshotToLocal);

            using (var uniforms = new SKRuntimeEffectUniforms(lensEffect))
            using (var children = new SKRuntimeEffectChildren(lensEffect))
            {
                uniforms["u_dpr"] = capture.Dpr;
                uniforms["u_center"] = new[] { w * 0.5f, h * 0.5f };
                uniforms["u_halfSize"] = new[] { w * 0.5f, h * 0.5f };
                uniforms["u_radius"] = r;
                uniforms["u_lensMode"] = new[]
                {
                    _params.IsBarLens ? 1.0f : 0.0f,
                    _params.Thickness,
                    _params.RefractiveIndex,
                    _params.PinchStrength
                };
                uniforms["u_pinchDip"] = new[] { _params.PinchDipX, _params.PinchDipY };
                uniforms["u_nativeLens"] = new[]
                {
                    _params.BackdropDisplacement,
                    _params.BackdropBevel,
                    _params.Ovalization,
                    _params.Lift
                };
                uniforms["u_aberration"] = new[] { _params.Aberration, _params.AberrationBand };
                uniforms["u_rimConfig"] = new[]
                {
                    _params.RimShade,
                    _params.RimLight,
                    _params.RimShadeEnds,
                    _params.IsDark ? 1.0f : 0.0f
                };

                children["u_bg"] = bgShader;

                using SKShader? lensShader = lensEffect.ToShader(uniforms, children);
                if (lensShader is not null)
                {
                    using var paint = new SKPaint
                    {
                        Shader = lensShader,
                        BlendMode = SKBlendMode.SrcOver,
                        IsAntialias = false
                    };
                    canvas.DrawRect(SKRect.Create((float)_bounds.X, (float)_bounds.Y, (float)_bounds.Width, (float)_bounds.Height), paint);
                }
            }

            // Pass 2: Magnified selected content warped through LiquidGlassContentWarp.sksl
            if (_renderContent is not null)
            {
                RenderWarpedContent(canvas, grContext, w, h, r, capture.Dpr);
            }

            // Pass 3: Native _UILiquidLensView top inner shadow (inset 1.25pt inside the lens so specular rim stays crisp)
            if (_params.InnerShadowOpacity > 0.001f)
            {
                DrawInnerShadow(canvas, w, h, r, _params.InnerShadowOpacity);
            }

            LiquidGlassDiagnostics.RecordGlassDraw();
        }
    }

    private void RenderWarpedContent(
        SKCanvas targetCanvas,
        GRContext? grContext,
        float w,
        float h,
        float r,
        float dpr)
    {
        SKRuntimeEffect? warpEffect = LiquidGlassShaderRegistry.ContentWarp;
        if (warpEffect is null)
            return;

        int pxW = Math.Max(4, (int)MathF.Ceiling(w * dpr));
        int pxH = Math.Max(4, (int)MathF.Ceiling(h * dpr));
        var info = new SKImageInfo(pxW, pxH, SKColorType.Rgba8888, SKAlphaType.Premul);

        using SKSurface? offscreen = grContext is not null
            ? (SKSurface.Create(grContext, true, info) ?? SKSurface.Create(info))
            : SKSurface.Create(info);
        if (offscreen is null)
            return;

        var c = offscreen.Canvas;
        c.Clear(SKColors.Transparent);
        c.Save();
        c.Scale(dpr, dpr);
        _renderContent!(c, w, h);
        c.Restore();

        using SKImage contentImage = offscreen.Snapshot();
        var invScale = SKMatrix.CreateScale(1.0f / dpr, 1.0f / dpr);
        using SKShader contentShader = SKShader.CreateImage(
            contentImage,
            SKShaderTileMode.Clamp,
            SKShaderTileMode.Clamp,
            new SKSamplingOptions(SKFilterMode.Linear),
            invScale);

        using var uniforms = new SKRuntimeEffectUniforms(warpEffect);
        uniforms["u_dpr"] = dpr;
        uniforms["u_lensCenter"] = new[] { w * 0.5f, h * 0.5f };
        uniforms["u_lensHalfSize"] = new[] { w * 0.5f, h * 0.5f };
        uniforms["u_warp"] = new[]
        {
            r,
            _params.ContentDisplacement,
            _params.ContentBevel,
            _params.Ovalization
        };
        uniforms["u_aberration"] = new[] { _params.Aberration, _params.AberrationBand };
        var bg = _params.ContentBackdrop;
        uniforms["u_backdrop"] = new[] { bg.R / 255f, bg.G / 255f, bg.B / 255f };

        using var children = new SKRuntimeEffectChildren(warpEffect);
        children["u_content"] = contentShader;

        using SKShader? warpedShader = warpEffect.ToShader(uniforms, children);
        if (warpedShader is null)
            return;

        using var paint = new SKPaint
        {
            Shader = warpedShader,
            BlendMode = SKBlendMode.SrcOver,
            IsAntialias = false
        };
        targetCanvas.DrawRect(SKRect.Create(0, 0, w, h), paint);
    }

    private static void DrawInnerShadow(SKCanvas canvas, float w, float h, float r, float opacity)
    {
        float innerW = w - 2.5f;
        float innerH = h - 2.5f;
        if (innerW <= 2f || innerH <= 2f)
            return;

        float innerR = MathF.Max(0f, r - 1.25f);
        using var innerClip = new SKRoundRect(SKRect.Create(1.25f, 1.25f, innerW, innerH), innerR, innerR);

        float pad = 32f;
        using var hole = new SKPath { FillType = SKPathFillType.EvenOdd };
        hole.AddRect(SKRect.Create(-pad, -pad, w + pad * 2f, h + pad * 2f));
        hole.AddRoundRect(new SKRoundRect(SKRect.Create(0, 7.0f, w, h), r, r));

        using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4.5f);
        using var paint = new SKPaint
        {
            Color = new SKColor(0, 0, 0, (byte)Math.Clamp(opacity * 255f, 0f, 255f)),
            MaskFilter = blur,
            IsAntialias = true
        };

        canvas.Save();
        canvas.ClipRoundRect(innerClip, SKClipOperation.Intersect, antialias: true);
        canvas.DrawPath(hole, paint);
        canvas.Restore();
    }
}
