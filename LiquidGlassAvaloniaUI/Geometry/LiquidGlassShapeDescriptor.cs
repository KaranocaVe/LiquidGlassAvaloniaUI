using System;

namespace LiquidGlassAvaloniaUI.Geometry;

/// <summary>
/// Immutable descriptor of a single glass shape in container-local DIP coordinates.
/// </summary>
public readonly record struct LiquidGlassShapeDescriptor(
    float CenterX,
    float CenterY,
    float HalfWidth,
    float HalfHeight,
    float Radius,
    float Smoothing,
    bool IsCircle,
    float ArcRate,
    ContinuousCornerMath.CornerTransition CornerHorizontal,
    ContinuousCornerMath.CornerTransition CornerVertical)
{
    public static LiquidGlassShapeDescriptor Create(
        double centerX,
        double centerY,
        double width,
        double height,
        double radius,
        double smoothing)
    {
        double w = Math.Max(0.0, width);
        double h = Math.Max(0.0, height);
        double r = ContinuousCornerMath.ClampRadius(w, h, radius);
        double s = Math.Clamp(smoothing, 0.0, 1.0);
        bool isCircle = ContinuousCornerMath.IsExactCircle(w, h, r);

        if (isCircle)
        {
            float rf = (float)Math.Max(r, 0.5);
            return new LiquidGlassShapeDescriptor(
                (float)centerX,
                (float)centerY,
                rf,
                rf,
                rf,
                0.0f,
                IsCircle: true,
                ArcRate: 2.0f / (MathF.PI * rf),
                ContinuousCornerMath.CornerTransition.Zero,
                ContinuousCornerMath.CornerTransition.Zero);
        }

        var (ch, cv) = ContinuousCornerMath.BuildSmoothCorners(w, h, r, s);
        // Approximate quarter-perimeter arc rate for anti-aliasing in multi-shape mode
        double quarterPerim = Math.Max(1.0, (w + h) * 0.5 - r * (2.0 - Math.PI * 0.5));
        return new LiquidGlassShapeDescriptor(
            (float)centerX,
            (float)centerY,
            (float)(w * 0.5),
            (float)(h * 0.5),
            (float)r,
            (float)s,
            IsCircle: false,
            ArcRate: (float)(1.0 / quarterPerim),
            ch,
            cv);
    }
}
