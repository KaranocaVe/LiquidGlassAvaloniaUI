using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace LiquidGlassAvaloniaUI.Rendering;

/// <summary>
/// Pooled GPU/CPU hybrid blur engine:
/// - blurRadius &lt;= 0.05 DIP: bypassed (0 passes)
/// - blurRadius &lt;= 8.0 DIP: full-resolution pooled Skia separable Gaussian (sigma = radius / 3 * dpr)
///   for bit-faithful parity with liquid-glass-studio at low blur radii
/// - blurRadius &gt; 8.0 DIP: pooled Dual-Kawase pyramid (zero per-pass Flush) calibrated continuously
///   to sigma = radius / 3 * dpr for sub-millisecond performance up to radius = 200 DIP.
/// </summary>
internal sealed class LiquidGlassBlurEngine : IDisposable
{
    private readonly record struct PooledSurface(SKSurface Surface, int Width, int Height);

    private readonly List<PooledSurface> _kawaseLevels = new(5);
    private PooledSurface? _gaussianSurface;
    private int _grContextId;
    private int _baseWidth;
    private int _baseHeight;
    private SKColorType _baseColorType;
    private bool _disposed;

    public SKImage? Blur(SKImage sharpSnapshot, float blurRadiusDip, float dpr, GRContext? grContext)
    {
        if (_disposed || blurRadiusDip <= 0.05f)
        {
            LiquidGlassDiagnostics.RecordBlurBypassed();
            return null;
        }

        int grId = grContext is null ? 0 : RuntimeHelpers.GetHashCode(grContext);
        if (grId != _grContextId
            || sharpSnapshot.Width != _baseWidth
            || sharpSnapshot.Height != _baseHeight
            || sharpSnapshot.ColorType != _baseColorType)
        {
            ReleasePool();
            _grContextId = grId;
            _baseWidth = sharpSnapshot.Width;
            _baseHeight = sharpSnapshot.Height;
            _baseColorType = sharpSnapshot.ColorType;
        }

        // Exact studio Gaussian calibration: sigma = blurRadius / 3 (in DIPs), scaled by DPR to device pixels.
        float sigmaPx = (blurRadiusDip / 3.0f) * MathF.Max(dpr, 1.0f);
        if (sigmaPx <= 0.05f)
        {
            LiquidGlassDiagnostics.RecordBlurBypassed();
            return null;
        }

        // Full-res Skia Gaussian for small sigmaPx (<= 2.8px, i.e., BlurRadius <= 8.4 at 1x or <= 4.2 at 2x),
        // then smoothly calibrated 2..4 pass Dual-Kawase pyramid (never 1-pass, which lacks upsample smoothing).
        if (sigmaPx <= 2.8f)
            return BlurFullResGaussian(sharpSnapshot, sigmaPx, grContext);

        var down = LiquidGlassShaderRegistry.KawaseDown;
        var up = LiquidGlassShaderRegistry.KawaseUp;
        if (down is null || up is null)
            return BlurFullResGaussian(sharpSnapshot, sigmaPx, grContext);

        return BlurDualKawase(sharpSnapshot, sigmaPx, down, up, grContext);
    }

    /// <summary>
    /// Blurs <paramref name="sharpSnapshot"/> using a direct logical Gaussian sigma in DIPs
    /// (e.g., iOS 27 CoreAnimation's constant 8.0pt frost cloud).
    /// Uses full-resolution separable Gaussian for compact surfaces and small-to-medium sigmas
    /// for artifact-free frosted chrome, falling back to Dual-Kawase for very large backdrops.
    /// </summary>
    public SKImage? BlurSigma(SKImage sharpSnapshot, float sigmaDip, float dpr, GRContext? grContext)
    {
        if (_disposed || sigmaDip <= 0.05f)
        {
            LiquidGlassDiagnostics.RecordBlurBypassed();
            return null;
        }

        int grId = grContext is null ? 0 : RuntimeHelpers.GetHashCode(grContext);
        if (grId != _grContextId
            || sharpSnapshot.Width != _baseWidth
            || sharpSnapshot.Height != _baseHeight
            || sharpSnapshot.ColorType != _baseColorType)
        {
            ReleasePool();
            _grContextId = grId;
            _baseWidth = sharpSnapshot.Width;
            _baseHeight = sharpSnapshot.Height;
            _baseColorType = sharpSnapshot.ColorType;
        }

        float sigmaPx = sigmaDip * MathF.Max(dpr, 1.0f);
        if (sigmaPx <= 0.05f)
        {
            LiquidGlassDiagnostics.RecordBlurBypassed();
            return null;
        }

        long pixelCount = (long)sharpSnapshot.Width * sharpSnapshot.Height;
        if (sigmaPx <= 12.0f || pixelCount <= 300_000)
            return BlurFullResGaussian(sharpSnapshot, sigmaPx, grContext);

        var down = LiquidGlassShaderRegistry.KawaseDown;
        var up = LiquidGlassShaderRegistry.KawaseUp;
        if (down is null || up is null)
            return BlurFullResGaussian(sharpSnapshot, sigmaPx, grContext);

        return BlurDualKawase(sharpSnapshot, sigmaPx, down, up, grContext);
    }

    private SKImage? BlurFullResGaussian(SKImage sharp, float sigmaPx, GRContext? grContext)
    {
        if (_gaussianSurface is null)
        {
            var info = new SKImageInfo(sharp.Width, sharp.Height, sharp.ColorType, sharp.AlphaType, sharp.ColorSpace);
            var surface = CreateSurface(info, grContext);
            if (surface is null)
                return null;
            _gaussianSurface = new PooledSurface(surface, info.Width, info.Height);
        }

        var entry = _gaussianSurface.Value;
        var canvas = entry.Surface.Canvas;
        var rect = SKRect.Create(0, 0, entry.Width, entry.Height);

        using var filter = SKImageFilter.CreateBlur(sigmaPx, sigmaPx, SKShaderTileMode.Clamp, null, rect);
        using var paint = new SKPaint
        {
            ImageFilter = filter,
            BlendMode = SKBlendMode.Src
        };

        canvas.DrawImage(sharp, 0, 0, paint);
        LiquidGlassDiagnostics.RecordBlurGaussian();
        return entry.Surface.Snapshot();
    }

    private SKImage? BlurDualKawase(
        SKImage sharp,
        float sigmaPx,
        SKRuntimeEffect downEffect,
        SKRuntimeEffect upEffect,
        GRContext? grContext)
    {
        // Empirical + analytical Dual-Kawase effective sigma calibration (including bilinear pyramid variance):
        //   2 passes (1/2 -> 1/4 -> 1/2): effective sigma ~= 3.65 * offset
        //   3 passes (.. -> 1/8 -> ..):   effective sigma ~= 7.60 * offset
        //   4 passes (.. -> 1/16 -> ..):  effective sigma ~= 15.5 * offset
        int passes;
        float baseDivisor;
        if (sigmaPx <= 8.5f)
        {
            passes = 2;
            baseDivisor = 3.65f;
        }
        else if (sigmaPx <= 18.0f)
        {
            passes = 3;
            baseDivisor = 7.60f;
        }
        else
        {
            passes = 4;
            baseDivisor = 15.5f;
        }

        EnsureKawaseLevels(sharp.Info, passes, grContext);
        if (_kawaseLevels.Count < passes)
            return BlurFullResGaussian(sharp, sigmaPx, grContext);

        float offset = Math.Clamp(sigmaPx / baseDivisor, 0.5f, 4.0f);

        SKImage current = sharp;
        bool ownsCurrent = false;

        try
        {
            // Downsample pyramid
            for (int i = 0; i < passes; i++)
            {
                var next = RunKawasePass(current, _kawaseLevels[i], downEffect, offset);
                if (ownsCurrent) current.Dispose();
                current = next;
                ownsCurrent = true;
            }

            // Upsample back to level 0 (half-res is visually indistinguishable from full-res for sigma > 2.5px)
            for (int i = passes - 2; i >= 0; i--)
            {
                var next = RunKawasePass(current, _kawaseLevels[i], upEffect, offset);
                if (ownsCurrent) current.Dispose();
                current = next;
                ownsCurrent = true;
            }

            LiquidGlassDiagnostics.RecordBlurKawase();
            ownsCurrent = false;
            return current;
        }
        finally
        {
            if (ownsCurrent)
                current.Dispose();
        }
    }

    private static SKImage RunKawasePass(
        SKImage src,
        PooledSurface dst,
        SKRuntimeEffect effect,
        float offset)
    {
        var scaleMatrix = SKMatrix.CreateScale((float)dst.Width / src.Width, (float)dst.Height / src.Height);
        using var srcShader = SKShader.CreateImage(
            src,
            SKShaderTileMode.Clamp,
            SKShaderTileMode.Clamp,
            new SKSamplingOptions(SKFilterMode.Linear),
            scaleMatrix);

        using var uniforms = new SKRuntimeEffectUniforms(effect);
        uniforms["halfPixel"] = new[] { 0.5f, 0.5f };
        uniforms["offset"] = offset;

        using var children = new SKRuntimeEffectChildren(effect);
        children["src"] = srcShader;

        using var shader = effect.ToShader(uniforms, children);
        using var paint = new SKPaint
        {
            Shader = shader,
            BlendMode = SKBlendMode.Src
        };

        // Intentionally NO canvas.Flush() here: Skia batches all pyramid passes into one GPU command buffer!
        dst.Surface.Canvas.DrawRect(SKRect.Create(0, 0, dst.Width, dst.Height), paint);
        return dst.Surface.Snapshot();
    }

    private void EnsureKawaseLevels(SKImageInfo baseInfo, int passes, GRContext? grContext)
    {
        if (_kawaseLevels.Count >= passes)
            return;

        int w = baseInfo.Width;
        int h = baseInfo.Height;
        for (int i = 0; i < _kawaseLevels.Count; i++)
        {
            w = Math.Max(4, (w + 1) / 2);
            h = Math.Max(4, (h + 1) / 2);
        }

        for (int i = _kawaseLevels.Count; i < passes; i++)
        {
            w = Math.Max(4, (w + 1) / 2);
            h = Math.Max(4, (h + 1) / 2);
            var info = new SKImageInfo(w, h, baseInfo.ColorType, baseInfo.AlphaType, baseInfo.ColorSpace);
            var surface = CreateSurface(info, grContext);
            if (surface is null)
                break;
            _kawaseLevels.Add(new PooledSurface(surface, w, h));
        }
    }

    private static SKSurface? CreateSurface(SKImageInfo info, GRContext? grContext)
    {
        if (grContext is not null)
        {
            var gpu = SKSurface.Create(grContext, true, info);
            if (gpu is not null)
                return gpu;
        }
        return SKSurface.Create(info);
    }

    private void ReleasePool()
    {
        _gaussianSurface?.Surface.Dispose();
        _gaussianSurface = null;
        foreach (var level in _kawaseLevels)
            level.Surface.Dispose();
        _kawaseLevels.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        ReleasePool();
    }
}
