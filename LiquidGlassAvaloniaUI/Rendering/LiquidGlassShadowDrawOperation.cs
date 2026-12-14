using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using LiquidGlassAvaloniaUI.Geometry;
using SkiaSharp;

namespace LiquidGlassAvaloniaUI.Rendering;

/// <summary>
/// Pre-backdrop SDF cast shadow operation rendered BEFORE the glass backdrop visual
/// so the glass snapshot naturally captures and refracts its own cast shadow without bloating
/// the backdrop AABB (avoiding false neighbor cascade invalidations).
/// </summary>
internal sealed class LiquidGlassShadowDrawOperation : ICustomDrawOperation
{
    private readonly Rect _bounds;
    private readonly LiquidGlassShapeDescriptor[] _shapes;
    private readonly int _shapeCount;
    private readonly float _mergeRate;
    private readonly LiquidGlassRenderParams _params;

    public LiquidGlassShadowDrawOperation(
        Rect bounds,
        LiquidGlassShapeDescriptor[] shapes,
        int shapeCount,
        float mergeRate,
        LiquidGlassRenderParams parameters)
    {
        _bounds = bounds;
        _shapes = shapes;
        _shapeCount = Math.Clamp(shapeCount, 0, 8);
        _mergeRate = mergeRate;
        _params = parameters;
    }

    public Rect Bounds => _bounds;
    public void Dispose() { }
    public bool Equals(ICustomDrawOperation? other) => false;
    public bool HitTest(Point p) => false;

    public void Render(ImmediateDrawingContext context)
    {
        if (_shapeCount == 0
            || _params.ShadowIntensity <= 0.0005f
            || _params.ShadowExpand <= 0.0005f
            || _params.ShadowColor.A == 0)
        {
            return;
        }

        var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
        if (leaseFeature is null)
            return;

        var effect = LiquidGlassShaderRegistry.Shadow;
        if (effect is null)
            return;

        using var lease = leaseFeature.Lease();
        var canvas = lease.SkCanvas;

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

            cornerH[b + 0] = s.CornerHorizontal.B;
            cornerH[b + 1] = s.CornerHorizontal.C;
            cornerH[b + 2] = s.CornerHorizontal.D;
            cornerH[b + 3] = s.CornerHorizontal.ExtraExtent;

            cornerV[b + 0] = s.CornerVertical.B;
            cornerV[b + 1] = s.CornerVertical.C;
            cornerV[b + 2] = s.CornerVertical.D;
            cornerV[b + 3] = s.CornerVertical.ExtraExtent;
        }

        using var uniforms = new SKRuntimeEffectUniforms(effect);
        uniforms["u_shapeCount"] = _shapeCount;
        uniforms["u_shapeRects"] = rects;
        uniforms["u_shapeRadii"] = radii;
        uniforms["u_cornerH"] = cornerH;
        uniforms["u_cornerV"] = cornerV;
        uniforms["u_mergeRate"] = _mergeRate;
        uniforms["u_shadowExpand"] = _params.ShadowExpand;
        uniforms["u_shadowFactor"] = _params.ShadowIntensity;
        uniforms["u_shadowOffset"] = new[] { (float)_params.ShadowOffset.X, (float)_params.ShadowOffset.Y };

        var sc = _params.ShadowColor;
        uniforms["u_shadowColor"] = new[] { sc.R / 255f, sc.G / 255f, sc.B / 255f, sc.A / 255f };

        using var children = new SKRuntimeEffectChildren(effect);
        using var shader = effect.ToShader(uniforms, children);
        if (shader is null)
            return;

        using var paint = new SKPaint
        {
            Shader = shader,
            BlendMode = SKBlendMode.SrcOver,
            IsAntialias = false
        };

        canvas.DrawRect(
            SKRect.Create((float)_bounds.X, (float)_bounds.Y, (float)_bounds.Width, (float)_bounds.Height),
            paint);
        LiquidGlassDiagnostics.RecordShadowDraw();
    }
}
