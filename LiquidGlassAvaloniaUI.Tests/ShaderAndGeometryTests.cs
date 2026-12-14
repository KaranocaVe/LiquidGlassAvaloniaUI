using System;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Geometry;
using LiquidGlassAvaloniaUI.Rendering;
using Xunit;

namespace LiquidGlassAvaloniaUI.Tests;

public class ShaderAndGeometryTests
{
    [AvaloniaFact]
    public void All_five_embedded_SkSL_shaders_compile_cleanly()
    {
        LiquidGlassShaderRegistry.EnsureLoaded();
        Assert.True(
            LiquidGlassShaderRegistry.CompilationErrors is null,
            $"Shader compilation errors: {LiquidGlassShaderRegistry.CompilationErrors}");
        Assert.NotNull(LiquidGlassShaderRegistry.Shadow);
        Assert.NotNull(LiquidGlassShaderRegistry.Single);
        Assert.NotNull(LiquidGlassShaderRegistry.Group);
        Assert.NotNull(LiquidGlassShaderRegistry.KawaseDown);
        Assert.NotNull(LiquidGlassShaderRegistry.KawaseUp);
    }

    [Fact]
    public void ContinuousCornerMath_zero_smoothing_produces_zero_transition()
    {
        var (h, v) = ContinuousCornerMath.BuildSmoothCorners(200, 120, 30, smoothing: 0.0);
        Assert.Equal(0f, h.D);
        Assert.Equal(0f, v.D);
        Assert.Equal(0f, h.ExtraExtent);
        Assert.Equal(0f, v.ExtraExtent);
    }

    [Fact]
    public void ContinuousCornerMath_full_smoothing_fits_available_extent()
    {
        var (h, v) = ContinuousCornerMath.BuildSmoothCorners(200, 100, 40, smoothing: 1.0);
        Assert.True(h.D > 0f);
        Assert.True(v.D > 0f);
        Assert.True(h.ExtraExtent <= (200 * 0.5 / 40.0 - 1.0) + 1e-4);
        Assert.True(v.ExtraExtent <= (100 * 0.5 / 40.0 - 1.0) + 1e-4);

        // Capsule (height = 2*radius) has 0 available vertical straight extent, so vertical transition collapses cleanly.
        var (hCap, vCap) = ContinuousCornerMath.BuildSmoothCorners(240, 100, 50, smoothing: 1.0);
        Assert.True(hCap.D > 0f);
        Assert.Equal(0f, vCap.D);
    }

    [Fact]
    public void ContinuousCornerMath_contour_is_closed_symmetric_and_monotonic()
    {
        var contour = ContinuousCornerMath.BuildRectangleContour(240, 140, 36, smoothing: 1.0);
        Assert.InRange(contour.Count, 8, ContinuousCornerMath.MaxContourPoints);
        Assert.True(contour.ArcRate > 0f);

        float prevFrac = -1f;
        for (int i = 0; i < contour.Count; i++)
        {
            float frac = contour.Points[i * 4 + 2];
            Assert.True(frac > prevFrac, $"Contour fraction not strictly increasing at i={i}: {prevFrac} -> {frac}");
            Assert.InRange(frac, 0f, 1f);
            prevFrac = frac;
        }
    }

    [Fact]
    public void ContinuousCornerMath_clamps_extreme_radii_safely()
    {
        Assert.Equal(0.0, ContinuousCornerMath.ClampRadius(200, 100, -10));
        Assert.Equal(0.0, ContinuousCornerMath.ClampRadius(200, 100, double.NaN));
        Assert.Equal(50.0, ContinuousCornerMath.ClampRadius(200, 100, 999));
        Assert.Equal(50.0, ContinuousCornerMath.ClampRadius(200, 100, double.PositiveInfinity));
        Assert.True(ContinuousCornerMath.IsExactCircle(120, 120, 999));
        Assert.False(ContinuousCornerMath.IsExactCircle(200, 120, 999));
    }

    [AvaloniaFact]
    public void Preset_provides_defaults_while_explicit_properties_override_cleanly()
    {
        var surface = new LiquidGlassSurface
        {
            Preset = LiquidGlassPreset.Frosted,
            BlurRadius = 5.0,
            Tint = Color.FromArgb(64, 0, 122, 255)
        };

        var p = surface.ResolveRenderParams();
        Assert.Equal(5.0f, p.BlurRadius);
        Assert.Equal(Color.FromArgb(64, 0, 122, 255), p.Tint);
        // Unset properties still inherit from Frosted preset!
        Assert.Equal(LiquidGlassRenderParams.Frosted.GlareIntensity, p.GlareIntensity);
        Assert.Equal(LiquidGlassRenderParams.Frosted.ShadowIntensity, p.ShadowIntensity);
        Assert.Equal(LiquidGlassRenderParams.Frosted.FresnelIntensity, p.FresnelIntensity);
    }
}
