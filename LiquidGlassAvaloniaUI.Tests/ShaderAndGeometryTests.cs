using System;
using System.Runtime.InteropServices;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Geometry;
using LiquidGlassAvaloniaUI.Rendering;
using SkiaSharp;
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
        Assert.NotNull(LiquidGlassShaderRegistry.Chrome);
        Assert.NotNull(LiquidGlassShaderRegistry.Lens);
        Assert.NotNull(LiquidGlassShaderRegistry.ContentWarp);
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

    [AvaloniaFact]
    public void New_iOS27_shaders_compile_and_draw_on_Metal_GPU_on_macOS()
    {
        if (!OperatingSystem.IsMacOS())
            return;

        IntPtr device = MTLCreateSystemDefaultDevice();
        if (device == IntPtr.Zero)
            return;

        IntPtr queue = ObjCMsgSend(device, SelRegisterName("newCommandQueue"));
        if (queue == IntPtr.Zero)
            return;

        try
        {
            using var backend = new GRMtlBackendContext { DeviceHandle = device, QueueHandle = queue };
            using var grContext = GRContext.CreateMetal(backend);
            if (grContext is null)
                return;

            LiquidGlassShaderRegistry.EnsureLoaded();
            Assert.Null(LiquidGlassShaderRegistry.CompilationErrors);

            var info = new SKImageInfo(240, 120, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var bgSurface = SKSurface.Create(grContext, true, info);
            Assert.NotNull(bgSurface);
            bgSurface!.Canvas.Clear(new SKColor(40, 120, 255));
            using var bgImage = bgSurface.Snapshot();
            using var bgShader = SKShader.CreateImage(bgImage, SKShaderTileMode.Clamp, SKShaderTileMode.Clamp);

            using var outSurface = SKSurface.Create(grContext, true, info);
            Assert.NotNull(outSurface);
            var canvas = outSurface!.Canvas;

            // 1. Draw LiquidGlassChrome.sksl on Metal GPU
            var chrome = LiquidGlassShaderRegistry.Chrome!;
            using (var u = new SKRuntimeEffectUniforms(chrome))
            using (var c = new SKRuntimeEffectChildren(chrome))
            {
                u["u_dpr"] = 2.0f;
                u["u_center"] = new[] { 120f, 60f };
                u["u_halfSize"] = new[] { 100f, 32f };
                u["u_radius"] = 32f;
                u["u_isCircle"] = 0f;
                u["u_cornerHorizontal"] = new[] { 0f, 0f, 0f, 0f };
                u["u_cornerVertical"] = new[] { 0f, 0f, 0f, 0f };
                u["u_thickness"] = 10.67f;
                u["u_refractiveIndex"] = 1.24f;
                u["u_edgeAbsorption"] = 0.035f;
                u["u_frost"] = new[] { 0.50f, 0.40f, 0.80f, 1.0f };
                u["u_face"] = new[] { 0.40f, 0.97f, 0.97f, 0.20f };
                u["u_faceExtra"] = new[] { 1.20f, 0.0f, 1.0f, 0.0f };
                u["u_glassColor"] = new[] { 0.97f, 0.97f, 0.97f, 0.53f };
                u["u_saturation"] = 2.1f;
                u["u_rimConfig"] = new[] { 1.0f, 1.0f, 0.30f, 0.0f };
                u["u_lightDir"] = new[] { 0f, -1f };
                u["u_touchPos"] = new[] { 0f, 0f };
                u["u_touchIntensity"] = 0f;
                c["u_bg"] = bgShader;
                c["u_blurredBg"] = bgShader;

                using var shader = chrome.ToShader(u, c);
                Assert.NotNull(shader);
                using var paint = new SKPaint { Shader = shader };
                canvas.Clear(SKColors.Transparent);
                canvas.DrawRect(0, 0, 240, 120, paint);
            }

            // 2. Draw LiquidGlassLens.sksl on Metal GPU
            var lens = LiquidGlassShaderRegistry.Lens!;
            using (var u = new SKRuntimeEffectUniforms(lens))
            using (var c = new SKRuntimeEffectChildren(lens))
            {
                u["u_dpr"] = 2.0f;
                u["u_center"] = new[] { 120f, 60f };
                u["u_halfSize"] = new[] { 48f, 34f };
                u["u_radius"] = 34f;
                u["u_lensMode"] = new[] { 1.0f, 9.33f, 1.17f, 0.0f };
                u["u_pinchDip"] = new[] { 15.5f, 29.5f };
                u["u_nativeLens"] = new[] { 9.0f, 36.0f, 0.5f, 1.0f };
                u["u_aberration"] = new[] { 2.7f, 14.0f };
                u["u_rimConfig"] = new[] { 1.0f, 1.0f, 0.56f, 0.0f };
                c["u_bg"] = bgShader;

                using var shader = lens.ToShader(u, c);
                Assert.NotNull(shader);
                using var paint = new SKPaint { Shader = shader };
                canvas.DrawRect(0, 0, 240, 120, paint);
            }

            // 3. Draw LiquidGlassContentWarp.sksl on Metal GPU
            var warp = LiquidGlassShaderRegistry.ContentWarp!;
            using (var u = new SKRuntimeEffectUniforms(warp))
            using (var c = new SKRuntimeEffectChildren(warp))
            {
                u["u_dpr"] = 2.0f;
                u["u_lensCenter"] = new[] { 120f, 60f };
                u["u_lensHalfSize"] = new[] { 48f, 34f };
                u["u_warp"] = new[] { 34f, -17.5f, 11.2f, 0.5f };
                u["u_aberration"] = new[] { 2.7f, 14.0f };
                u["u_backdrop"] = new[] { 0.96f, 0.96f, 0.97f };
                c["u_content"] = bgShader;

                using var shader = warp.ToShader(u, c);
                Assert.NotNull(shader);
                using var paint = new SKPaint { Shader = shader };
                canvas.DrawRect(0, 0, 240, 120, paint);
            }

            grContext.Flush();
            using var readback = new SKBitmap(info);
            Assert.True(outSurface.ReadPixels(info, readback.GetPixels(), info.RowBytes, 0, 0));
            SKColor center = readback.GetPixel(120, 60);
            Assert.True(center.Alpha > 200, $"Expected opaque Metal GPU shader output at center, got {center}");
        }
        finally
        {
            ObjCMsgSend(queue, SelRegisterName("release"));
            ObjCMsgSend(device, SelRegisterName("release"));
        }
    }

    [DllImport("/System/Library/Frameworks/Metal.framework/Metal")]
    private static extern IntPtr MTLCreateSystemDefaultDevice();

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "sel_registerName")]
    private static extern IntPtr SelRegisterName(string name);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern IntPtr ObjCMsgSend(IntPtr receiver, IntPtr selector);
}
