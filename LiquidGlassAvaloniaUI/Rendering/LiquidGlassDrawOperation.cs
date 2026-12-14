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
/// Zero-copy GPU optical draw operation for both single-shape (<c>LiquidGlassSingle.sksl</c>)
/// and multi-shape smin fusion (<c>LiquidGlassGroup.sksl</c>) Liquid Glass rendering.
/// </summary>
internal sealed class LiquidGlassDrawOperation : ICustomDrawOperation
{
    private readonly Rect _bounds;
    private readonly LiquidGlassShapeDescriptor[] _shapes;
    private readonly int _shapeCount;
    private readonly float _mergeRate;
    private readonly int _contourShapeIndex;
    private readonly ContinuousCornerMath.ContourData _contour;
    private readonly LiquidGlassRenderParams _params;
    private readonly LiquidGlassBlurEngine _blurEngine;

    public LiquidGlassDrawOperation(
        Rect bounds,
        LiquidGlassShapeDescriptor[] shapes,
        int shapeCount,
        float mergeRate,
        int contourShapeIndex,
        ContinuousCornerMath.ContourData contour,
        LiquidGlassRenderParams parameters,
        LiquidGlassBlurEngine blurEngine)
    {
        _bounds = bounds;
        _shapes = shapes;
        _shapeCount = Math.Clamp(shapeCount, 0, 8);
        _mergeRate = mergeRate;
        _contourShapeIndex = contourShapeIndex;
        _contour = contour;
        _params = parameters;
        _blurEngine = blurEngine;
    }

    public Rect Bounds => _bounds;
    public void Dispose() { }
    public bool Equals(ICustomDrawOperation? other) => false;
    public bool HitTest(Point p) => false;

    public void Render(ImmediateDrawingContext context)
    {
        if (_shapeCount == 0 || _bounds.Width <= 0 || _bounds.Height <= 0)
            return;

        long t0 = Stopwatch.GetTimestamp();
        var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
        if (leaseFeature is null)
            return;

        bool isSingle = _shapeCount == 1;
        SKRuntimeEffect? effect = isSingle ? LiquidGlassShaderRegistry.Single : LiquidGlassShaderRegistry.Group;
        if (effect is null)
            return;

        using var lease = leaseFeature.Lease();
        SKCanvas canvas = lease.SkCanvas;
        SKSurface? surface = lease.SkSurface;
        GRContext? grContext = lease.GrContext;
        if (surface is null)
            return;

        // Margin needed for peak Snell refraction pull + chromatic dispersion + blur kernel.
        float peakRefDip = _params.RefractionDistance * 1414.213562f * (1.0f + 0.02f * _params.Dispersion);
        float marginDip = MathF.Max(peakRefDip + _params.BlurRadius * 1.5f + 8.0f, 16.0f);

        long tSnap0 = Stopwatch.GetTimestamp();
        if (!LiquidGlassBackdropReader.TryCapture(surface, canvas, _bounds, marginDip, out var capture))
            return;
        long tSnap1 = Stopwatch.GetTimestamp();

        using (capture)
        {
            long tBlur0 = Stopwatch.GetTimestamp();
            using SKImage? blurredImage = _blurEngine.Blur(capture.Image, _params.BlurRadius, capture.Dpr, grContext);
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
                PopulateCommonUniforms(uniforms, capture.Dpr);

                if (isSingle)
                    PopulateSingleUniforms(uniforms, in _shapes[0]);
                else
                    PopulateGroupUniforms(uniforms);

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

    private void PopulateCommonUniforms(SKRuntimeEffectUniforms u, float dpr)
    {
        u["u_dpr"] = dpr;

        var tint = _params.Tint;
        u["u_tint"] = new[] { tint.R / 255f, tint.G / 255f, tint.B / 255f, tint.A / 255f };
        u["u_refThickness"] = _params.RefractionThickness;
        u["u_refDistance"] = _params.RefractionDistance;
        u["u_refFactor"] = _params.IndexOfRefraction;
        u["u_refDispersion"] = _params.Dispersion;
        u["u_blurEdge"] = _params.BlurEdge ? 1 : 0;

        u["u_refFresnelRange"] = _params.FresnelRange;
        u["u_refFresnelFactor"] = _params.FresnelIntensity;
        u["u_refFresnelHardness"] = _params.FresnelHardness;

        u["u_glareRange"] = _params.GlareRange;
        u["u_glareConvergence"] = _params.GlareConvergence;
        u["u_glareOppositeFactor"] = _params.GlareOppositeIntensity;
        u["u_glareFactor"] = _params.GlareIntensity;
        u["u_glareHardness"] = _params.GlareHardness;
        u["u_glareAngle"] = _params.GlareAngleDegrees * (MathF.PI / 180.0f);

        u["u_darkEdgeWidth"] = _params.DarkEdgeWidth;
        u["u_darkEdgeFactor"] = _params.DarkEdgeIntensity;
        u["u_darkEdgeSoftness"] = _params.DarkEdgeSoftness;
        u["u_darkEdgeFade"] = _params.DarkEdgeFade;
        u["u_darkEdgeRange"] = _params.DarkEdgeRange;
        u["u_darkEdgeLighting"] = _params.DarkEdgeLighting;
        u["u_contourCount"] = _contour.Count;
        u["u_contourPoints"] = _contour.Points;
    }

    private static void PopulateSingleUniforms(SKRuntimeEffectUniforms u, in LiquidGlassShapeDescriptor s)
    {
        u["u_center"] = new[] { s.CenterX, s.CenterY };
        u["u_halfSize"] = new[] { s.HalfWidth, s.HalfHeight };
        u["u_radius"] = s.Radius;
        u["u_isCircle"] = s.IsCircle ? 1.0f : 0.0f;
        u["u_cornerHorizontal"] = s.CornerHorizontal.ToFloat4();
        u["u_cornerVertical"] = s.CornerVertical.ToFloat4();
    }

    private void PopulateGroupUniforms(SKRuntimeEffectUniforms u)
    {
        var rects = new float[8 * 4];
        var radii = new float[8 * 4];
        var cornerH = new float[8 * 4];
        var cornerV = new float[8 * 4];

        for (int i = 0; i < _shapeCount; i++)
        {
            ref readonly var s = ref _shapes[i];
            int b = i * 4;
            rects[b + 0] = s.CenterX;
            rects[b + 1] = s.CenterY;
            rects[b + 2] = s.HalfWidth;
            rects[b + 3] = s.HalfHeight;

            radii[b + 0] = s.Radius;
            radii[b + 1] = s.IsCircle ? 1.0f : 0.0f;
            radii[b + 2] = s.ArcRate;

            cornerH[b + 0] = s.CornerHorizontal.B;
            cornerH[b + 1] = s.CornerHorizontal.C;
            cornerH[b + 2] = s.CornerHorizontal.D;
            cornerH[b + 3] = s.CornerHorizontal.ExtraExtent;

            cornerV[b + 0] = s.CornerVertical.B;
            cornerV[b + 1] = s.CornerVertical.C;
            cornerV[b + 2] = s.CornerVertical.D;
            cornerV[b + 3] = s.CornerVertical.ExtraExtent;
        }

        u["u_shapeCount"] = _shapeCount;
        u["u_shapeRects"] = rects;
        u["u_shapeRadii"] = radii;
        u["u_cornerH"] = cornerH;
        u["u_cornerV"] = cornerV;
        u["u_mergeRate"] = _mergeRate;
        u["u_contourShapeIndex"] = _contourShapeIndex;
    }
}
