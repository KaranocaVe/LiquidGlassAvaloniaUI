using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using LiquidGlassAvaloniaUI.Geometry;
using SkiaSharp;

namespace LiquidGlassAvaloniaUI.Rendering;

/// <summary>
/// Resolved Apple iOS 27 CoreAnimation <c>UIGlassEffect</c> chrome parameters for a surface.
/// Matches <c>sdegenaar/liquid_glass_widgets/lib/src/engine/glass_face_optics.dart</c> 1:1.
/// </summary>
internal readonly struct LiquidGlassChromeParams
{
    public float Thickness { get; init; }
    public float RefractiveIndex { get; init; }
    public float EdgeAbsorption { get; init; }

    public float FrostSigmaDip { get; init; }
    public float FrostOpacity { get; init; }
    public float FrostClamp { get; init; }
    public float BlurWeight { get; init; }
    public bool HasFrost { get; init; }

    public float FaceBlack { get; init; }
    public float FaceWhite { get; init; }
    public float FaceMaxLuma { get; init; }
    public float FaceFillAlpha { get; init; }
    public float FaceChroma { get; init; }
    public float BleedStrength { get; init; }
    public float BleedSign { get; init; }

    public bool ClearBodyMode { get; init; }
    public bool IsClearGlass { get; init; }
    public Color GlassColor { get; init; }
    public float Saturation { get; init; }

    public float RimShade { get; init; }
    public float RimLight { get; init; }
    public float RimShadeEnds { get; init; }
    public float LightDirX { get; init; }
    public float LightDirY { get; init; }

    public float ShadowAlpha { get; init; }
    public float ShadowSigmaDip { get; init; }
    public float ShadowOffsetY { get; init; }

    public float TouchPosX { get; init; }
    public float TouchPosY { get; init; }
    public float TouchIntensity { get; init; }

    public static LiquidGlassChromeParams Resolve(
        bool isDark,
        double shortestSide,
        Color? customTint = null,
        bool isProminent = false,
        bool isClearGlass = false,
        bool isOverlayPlatter = false,
        float touchX = 0f,
        float touchY = 0f,
        float touchIntensity = 0f)
    {
        float h = (float)Math.Clamp(shortestSide > 0 ? shortestSide : 44.0, 24.0, 160.0);
        float largeT = Math.Clamp((h - 64.0f) / 96.0f, 0.0f, 1.0f);
        float darkCapT = Math.Clamp((h - 64.0f) / 40.0f, 0.0f, 1.0f);
        float effThickness = MathF.Min(32.0f, MathF.Max(8.0f, (float)shortestSide * 0.75f)) / 3.0f;
        float shadowScale = 1.0f - 0.45f * largeT;

        if (isProminent)
        {
            Color fill = customTint ?? (isDark ? Color.FromRgb(0x0A, 0x84, 0xFF) : Color.FromRgb(0x00, 0x7A, 0xFF));
            if (fill.A == 255)
                fill = Color.FromArgb(245, fill.R, fill.G, fill.B);

            return new LiquidGlassChromeParams
            {
                Thickness = effThickness,
                RefractiveIndex = 1.18f,
                EdgeAbsorption = 0.02f,
                FrostSigmaDip = 0f,
                FrostOpacity = 0f,
                FrostClamp = 0f,
                BlurWeight = 1f,
                HasFrost = false,
                FaceBlack = 0f,
                FaceWhite = 0f,
                FaceMaxLuma = 1f,
                FaceFillAlpha = 0f,
                FaceChroma = 1f,
                BleedStrength = 0f,
                BleedSign = 0f,
                ClearBodyMode = true,
                IsClearGlass = false,
                GlassColor = fill,
                Saturation = 1.06f,
                RimShade = isDark ? 0.30f : 0.45f,
                RimLight = isDark ? 1.15f : 1.05f,
                RimShadeEnds = 0.0f,
                LightDirX = 0f,
                LightDirY = -1f,
                ShadowAlpha = isDark ? 0.14f * shadowScale : 0.06f * shadowScale,
                ShadowSigmaDip = 6.0f,
                ShadowOffsetY = 5.0f,
                TouchPosX = touchX,
                TouchPosY = touchY,
                TouchIntensity = touchIntensity
            };
        }

        if (isClearGlass)
        {
            return new LiquidGlassChromeParams
            {
                Thickness = MathF.Min(28.0f, MathF.Max(8.0f, (float)shortestSide * 0.75f)) / 3.0f,
                RefractiveIndex = 1.24f,
                EdgeAbsorption = 0.0f,
                FrostSigmaDip = 1.8f,
                FrostOpacity = 0.0f,
                FrostClamp = 0.0f,
                BlurWeight = 1.0f,
                HasFrost = false,
                FaceBlack = 0f,
                FaceWhite = 0f,
                FaceMaxLuma = 1f,
                FaceFillAlpha = 0f,
                FaceChroma = 1f,
                BleedStrength = 0f,
                BleedSign = 0f,
                ClearBodyMode = true,
                IsClearGlass = true,
                GlassColor = customTint ?? Colors.Transparent,
                Saturation = 1.06f,
                RimShade = 1.0f,
                RimLight = 1.0f,
                RimShadeEnds = 0.0f,
                LightDirX = 0f,
                LightDirY = -1f,
                ShadowAlpha = 0f,
                ShadowSigmaDip = 0f,
                ShadowOffsetY = 0f,
                TouchPosX = touchX,
                TouchPosY = touchY,
                TouchIntensity = touchIntensity
            };
        }

        if (isDark)
        {
            return new LiquidGlassChromeParams
            {
                Thickness = effThickness,
                RefractiveIndex = 1.24f,
                EdgeAbsorption = 0.035f,
                FrostSigmaDip = 8.0f,
                FrostOpacity = isOverlayPlatter ? 1.0f : (0.65f + (1.0f - 0.65f) * largeT),
                FrostClamp = -0.45f,
                BlurWeight = 2.5f,
                HasFrost = true,
                FaceBlack = 0.125f,
                FaceWhite = 1.125f,
                FaceMaxLuma = 0.60f + (0.35f - 0.60f) * darkCapT,
                FaceFillAlpha = 0.0f,
                FaceChroma = 1.30f,
                BleedStrength = 0.80f * largeT,
                BleedSign = -1.0f,
                ClearBodyMode = false,
                IsClearGlass = false,
                GlassColor = customTint ?? Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF),
                Saturation = 1.4f,
                RimShade = 1.0f,
                RimLight = 1.15f,
                RimShadeEnds = 0.0f,
                LightDirX = 0f,
                LightDirY = 1f, // -pi/2 -> -sin(-pi/2) = +1 (bottom lit)
                ShadowAlpha = isOverlayPlatter ? 0.34f : 0.0f,
                ShadowSigmaDip = isOverlayPlatter ? 16.0f : 0.0f,
                ShadowOffsetY = isOverlayPlatter ? 10.0f : 0.0f,
                TouchPosX = touchX,
                TouchPosY = touchY,
                TouchIntensity = touchIntensity
            };
        }

        // iOS 27 Light Mode (CoreAnimation UIGlassEffect.Style.regular)
        return new LiquidGlassChromeParams
        {
            Thickness = effThickness,
            RefractiveIndex = 1.24f,
            EdgeAbsorption = 0.035f,
            FrostSigmaDip = 8.0f,
            FrostOpacity = isOverlayPlatter ? 1.0f : (0.50f + (1.0f - 0.50f) * largeT),
            FrostClamp = 0.40f,
            BlurWeight = 0.8f,
            HasFrost = true,
            FaceBlack = 0.40f,
            FaceWhite = 0.97f,
            FaceMaxLuma = 0.97f,
            FaceFillAlpha = 0.20f,
            FaceChroma = 1.20f,
            BleedStrength = 0.50f * largeT,
            BleedSign = 1.0f,
            ClearBodyMode = false,
            IsClearGlass = false,
            GlassColor = customTint ?? Color.FromArgb(0x87, 0xF8, 0xF8, 0xF8),
            Saturation = 2.1f,
            RimShade = 1.0f,
            RimLight = 1.0f,
            RimShadeEnds = 0.30f,
            LightDirX = 0f,
            LightDirY = -1f, // +pi/2 -> -sin(+pi/2) = -1 (top lit)
            ShadowAlpha = isOverlayPlatter ? 0.12f : (0.042f * shadowScale),
            ShadowSigmaDip = isOverlayPlatter ? 14.0f : 6.2f,
            ShadowOffsetY = isOverlayPlatter ? 10.0f : 7.0f,
            TouchPosX = touchX,
            TouchPosY = touchY,
            TouchIntensity = touchIntensity
        };
    }
}

/// <summary>
/// Draws the soft exterior-clipped iOS 27 drop shadow for a <see cref="GlassChromeSurface"/>.
/// </summary>
internal sealed class LiquidGlassChromeShadowOperation : ICustomDrawOperation
{
    private readonly Rect _bounds;
    private readonly Size _shapeSize;
    private readonly float _radius;
    private readonly float _alpha;
    private readonly float _sigmaDip;
    private readonly float _offsetY;

    public LiquidGlassChromeShadowOperation(
        Rect bounds,
        Size shapeSize,
        float radius,
        float alpha,
        float sigmaDip,
        float offsetY)
    {
        _bounds = bounds;
        _shapeSize = shapeSize;
        _radius = radius;
        _alpha = alpha;
        _sigmaDip = sigmaDip;
        _offsetY = offsetY;
    }

    public Rect Bounds => _bounds;
    public void Dispose() { }
    public bool Equals(ICustomDrawOperation? other) => false;
    public bool HitTest(Point p) => false;

    public void Render(ImmediateDrawingContext context)
    {
        if (_alpha <= 0.001f || _sigmaDip <= 0.01f || _shapeSize.Width <= 0 || _shapeSize.Height <= 0)
            return;

        var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
        if (leaseFeature is null)
            return;

        using var lease = leaseFeature.Lease();
        SKCanvas canvas = lease.SkCanvas;

        float w = (float)_shapeSize.Width;
        float h = (float)_shapeSize.Height;
        float r = MathF.Min(_radius, MathF.Min(w, h) * 0.5f);

        using var shapeRRect = new SKRoundRect(SKRect.Create(0, 0, w, h), r, r);
        using var shiftedRRect = new SKRoundRect(SKRect.Create(0, _offsetY, w, h), r, r);
        using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, _sigmaDip);
        using var paint = new SKPaint
        {
            Color = new SKColor(0, 0, 0, (byte)Math.Clamp(_alpha * 255f, 0f, 255f)),
            MaskFilter = blur,
            IsAntialias = true
        };

        canvas.Save();
        // Clip strictly OUTSIDE the glass silhouette so translucent glass never darkens from its own shadow.
        canvas.ClipRoundRect(shapeRRect, SKClipOperation.Difference, antialias: true);
        canvas.DrawRoundRect(shiftedRRect, paint);
        canvas.Restore();
    }
}

/// <summary>
/// Zero-copy GPU draw operation running <c>LiquidGlassChrome.sksl</c> (Apple iOS 27 CoreAnimation glassFace).
/// </summary>
internal sealed class LiquidGlassChromeDrawOperation : ICustomDrawOperation
{
    private readonly Rect _bounds;
    private readonly LiquidGlassShapeDescriptor _shape;
    private readonly LiquidGlassChromeParams _params;
    private readonly LiquidGlassBlurEngine _blurEngine;

    public LiquidGlassChromeDrawOperation(
        Rect bounds,
        LiquidGlassShapeDescriptor shape,
        LiquidGlassChromeParams parameters,
        LiquidGlassBlurEngine blurEngine)
    {
        _bounds = bounds;
        _shape = shape;
        _params = parameters;
        _blurEngine = blurEngine;
    }

    public Rect Bounds => _bounds;
    public void Dispose() { }
    public bool Equals(ICustomDrawOperation? other) => false;
    public bool HitTest(Point p) => false;

    public void Render(ImmediateDrawingContext context)
    {
        if (_bounds.Width <= 0 || _bounds.Height <= 0)
            return;

        long t0 = Stopwatch.GetTimestamp();
        var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
        if (leaseFeature is null)
            return;

        SKRuntimeEffect? effect = LiquidGlassShaderRegistry.Chrome;
        if (effect is null)
            return;

        using var lease = leaseFeature.Lease();
        SKCanvas canvas = lease.SkCanvas;
        SKSurface? surface = lease.SkSurface;
        GRContext? grContext = lease.GrContext;
        if (surface is null)
            return;

        float marginDip = MathF.Max(_params.FrostSigmaDip * 3.0f + 12.0f, 20.0f);

        long tSnap0 = Stopwatch.GetTimestamp();
        if (!LiquidGlassBackdropReader.TryCapture(surface, canvas, _bounds, marginDip, out var capture))
            return;
        long tSnap1 = Stopwatch.GetTimestamp();

        using (capture)
        {
            long tBlur0 = Stopwatch.GetTimestamp();
            using SKImage? blurredImage = _params.FrostSigmaDip > 0.05f
                ? _blurEngine.BlurSigma(capture.Image, _params.FrostSigmaDip, capture.Dpr, grContext)
                : null;
            long tBlur1 = Stopwatch.GetTimestamp();

            long tComp0 = Stopwatch.GetTimestamp();

            using SKShader sharpShader = SKShader.CreateImage(
                capture.Image,
                SKShaderTileMode.Clamp,
                SKShaderTileMode.Clamp,
                new SKSamplingOptions(SKFilterMode.Linear),
                capture.SnapshotToLocal);

            SKShader? ownedBlurredShader = null;
            SKShader blurredShader = sharpShader;
            if (blurredImage is not null)
            {
                float sx = (float)capture.Image.Width / blurredImage.Width;
                float sy = (float)capture.Image.Height / blurredImage.Height;
                SKMatrix blurToLocal = SKMatrix.Concat(capture.SnapshotToLocal, SKMatrix.CreateScale(sx, sy));
                ownedBlurredShader = SKShader.CreateImage(
                    blurredImage,
                    SKShaderTileMode.Clamp,
                    SKShaderTileMode.Clamp,
                    new SKSamplingOptions(SKFilterMode.Linear),
                    blurToLocal);
                blurredShader = ownedBlurredShader;
            }

            try
            {
                using var uniforms = new SKRuntimeEffectUniforms(effect);
                uniforms["u_dpr"] = capture.Dpr;
                uniforms["u_center"] = new[] { _shape.CenterX, _shape.CenterY };
                uniforms["u_halfSize"] = new[] { _shape.HalfWidth, _shape.HalfHeight };
                uniforms["u_radius"] = _shape.Radius;
                uniforms["u_isCircle"] = _shape.IsCircle ? 1.0f : 0.0f;
                uniforms["u_cornerHorizontal"] = _shape.CornerHorizontal.ToFloat4();
                uniforms["u_cornerVertical"] = _shape.CornerVertical.ToFloat4();

                uniforms["u_thickness"] = _params.Thickness;
                uniforms["u_refractiveIndex"] = _params.RefractiveIndex;
                uniforms["u_edgeAbsorption"] = _params.EdgeAbsorption;

                uniforms["u_frost"] = new[]
                {
                    _params.FrostOpacity,
                    _params.FrostClamp,
                    _params.BlurWeight,
                    _params.HasFrost ? 1.0f : 0.0f
                };

                uniforms["u_face"] = new[]
                {
                    _params.FaceBlack,
                    _params.FaceWhite,
                    _params.FaceMaxLuma,
                    _params.FaceFillAlpha
                };

                uniforms["u_faceExtra"] = new[]
                {
                    _params.FaceChroma,
                    _params.BleedStrength,
                    _params.BleedSign,
                    _params.ClearBodyMode ? 1.0f : 0.0f
                };

                var c = _params.GlassColor;
                uniforms["u_glassColor"] = new[] { c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f };
                uniforms["u_saturation"] = _params.Saturation;

                uniforms["u_rimConfig"] = new[]
                {
                    _params.RimShade,
                    _params.RimLight,
                    _params.RimShadeEnds,
                    _params.IsClearGlass ? 1.0f : 0.0f
                };
                uniforms["u_lightDir"] = new[] { _params.LightDirX, _params.LightDirY };
                uniforms["u_touchPos"] = new[] { _params.TouchPosX, _params.TouchPosY };
                uniforms["u_touchIntensity"] = _params.TouchIntensity;

                using var children = new SKRuntimeEffectChildren(effect);
                children["u_bg"] = sharpShader;
                children["u_blurredBg"] = blurredShader;

                using SKShader? finalShader = effect.ToShader(uniforms, children);
                if (finalShader is null)
                    return;

                using var paint = new SKPaint
                {
                    Shader = finalShader,
                    BlendMode = SKBlendMode.SrcOver,
                    IsAntialias = false
                };

                canvas.DrawRect(
                    SKRect.Create((float)_bounds.X, (float)_bounds.Y, (float)_bounds.Width, (float)_bounds.Height),
                    paint);
            }
            finally
            {
                ownedBlurredShader?.Dispose();
            }

            long tComp1 = Stopwatch.GetTimestamp();
            LiquidGlassDiagnostics.RecordGlassDraw();
            LiquidGlassDiagnostics.RecordTimings(
                Stopwatch.GetElapsedTime(t0, tComp1).TotalMilliseconds,
                Stopwatch.GetElapsedTime(tSnap0, tSnap1).TotalMilliseconds,
                Stopwatch.GetElapsedTime(tBlur0, tBlur1).TotalMilliseconds,
                Stopwatch.GetElapsedTime(tComp0, tComp1).TotalMilliseconds);
        }
    }
}
