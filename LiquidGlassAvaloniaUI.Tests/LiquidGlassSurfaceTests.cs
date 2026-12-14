using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using LiquidGlassAvaloniaUI.Rendering;
using Xunit;

namespace LiquidGlassAvaloniaUI.Tests;

public class LiquidGlassSurfaceTests
{
    [AvaloniaFact]
    public void Background_change_updates_glass_on_first_frame_with_zero_lag()
    {
        var bg = new Border { Background = Brushes.LimeGreen };
        var glass = new LiquidGlassSurface
        {
            Width = 150,
            Height = 100,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            BlurRadius = 6,
            Tint = Colors.Transparent,
            FresnelIntensity = 0,
            GlareIntensity = 0,
            DarkEdgeIntensity = 0,
            ShadowIntensity = 0
        };

        var window = new Window { Width = 300, Height = 200, Content = new Grid { Children = { bg, glass } } };
        window.Show();
        try
        {
            var f1 = window.CaptureRenderedFrame();
            Assert.NotNull(f1);
            var c1 = PixelTestUtils.GetPixel(f1!, 150, 100);
            Assert.True(c1.g > 180 && c1.r < 60, $"Frame 1 expected green through glass, got {c1}");

            // Mutate ONLY background — never invalidate glass!
            bg.Background = Brushes.Crimson;
            var f2 = window.CaptureRenderedFrame();
            Assert.NotNull(f2);
            var c2 = PixelTestUtils.GetPixel(f2!, 150, 100);
            Assert.True(c2.r > 180 && c2.g < 60, $"Frame 2 expected immediate crimson through glass, got {c2}");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Decoupled_shadow_prevents_false_neighbor_cascade_while_updating_full_halo()
    {
        var bg = new Border { Background = Brushes.Black };
        var leftPatch = new Border
        {
            Width = 40,
            Height = 100,
            Margin = new Thickness(40, 60, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Background = Brushes.Lime
        };

        // Two glasses separated by only 40px, BOTH with large ShadowExpand=25 (shadow pad ~120px!).
        // Because ShadowHost is decoupled from OpticalHost (BoundsSource=Layout), their backdrop AABBs do NOT overlap!
        var glassA = new LiquidGlassSurface
        {
            Width = 160,
            Height = 100,
            Margin = new Thickness(40, 60, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            BlurRadius = 24,
            BlurEdge = true,
            ShadowIntensity = 0.20,
            ShadowExpand = 25,
            Tint = Colors.Transparent,
            FresnelIntensity = 0,
            GlareIntensity = 0,
            DarkEdgeIntensity = 0
        };

        var glassB = new LiquidGlassSurface
        {
            Width = 120,
            Height = 100,
            Margin = new Thickness(240, 60, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            BlurRadius = 24,
            ShadowIntensity = 0.20,
            ShadowExpand = 25
        };

        var window = new Window
        {
            Width = 420,
            Height = 240,
            Content = new Grid { Children = { bg, leftPatch, glassA, glassB } }
        };
        window.Show();
        try
        {
            _ = window.CaptureRenderedFrame();
            _ = window.CaptureRenderedFrame();
            LiquidGlassDiagnostics.Reset();

            // Change ONLY leftPatch behind glassA
            leftPatch.Background = Brushes.Red;
            var f2 = window.CaptureRenderedFrame();
            Assert.NotNull(f2);

            // Only glassA should redraw (1 glass draw, NOT 2!)
            var diag = LiquidGlassDiagnostics.Snapshot;
            Assert.Equal(1, diag.GlassDraws);

            // And glassA's blur halo 6px to the right of leftPatch (x = 86, well inside sigma=8px blur halo!)
            // must reflect fresh Red, not stale Lime!
            var haloPx = PixelTestUtils.GetPixel(f2!, 86, 110);
            Assert.True(haloPx.r > haloPx.g + 15, $"Expected fresh Red blur halo at x=86, got {haloPx}");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Glass_over_glass_stacking_captures_lower_glass_and_cascades_invalidation()
    {
        var bg = new Border { Background = Brushes.Navy };
        var bottomGlass = new LiquidGlassSurface
        {
            Width = 220,
            Height = 150,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            BlurRadius = 4,
            Tint = Color.FromArgb(200, 255, 220, 0),
            FresnelIntensity = 0,
            GlareIntensity = 0,
            DarkEdgeIntensity = 0,
            ShadowIntensity = 0
        };
        var topGlass = new LiquidGlassSurface
        {
            Width = 100,
            Height = 80,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            BlurRadius = 4,
            Tint = Colors.Transparent,
            FresnelIntensity = 0,
            GlareIntensity = 0,
            DarkEdgeIntensity = 0,
            ShadowIntensity = 0
        };

        var window = new Window
        {
            Width = 320,
            Height = 220,
            Content = new Grid { Children = { bg, bottomGlass, topGlass } }
        };
        window.Show();
        try
        {
            var f1 = window.CaptureRenderedFrame();
            Assert.NotNull(f1);
            var c1 = PixelTestUtils.GetPixel(f1!, 160, 110);
            Assert.True(c1.r > 140 && c1.g > 120, $"Top glass must see bottom glass's yellow tint, got {c1}");

            LiquidGlassDiagnostics.Reset();
            bg.Background = Brushes.Magenta;
            var f2 = window.CaptureRenderedFrame();
            Assert.NotNull(f2);

            Assert.Equal(2, LiquidGlassDiagnostics.Snapshot.GlassDraws);
            var c2 = PixelTestUtils.GetPixel(f2!, 160, 110);
            Assert.True(c2.r > c1.r + 15, $"Background change must cascade through both stacked glasses ({c1} -> {c2})");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Blur_reduces_contrast_monotonically_across_gaussian_and_kawase_handoff()
    {
        var stripes = new StackPanel { Orientation = Orientation.Horizontal };
        for (int i = 0; i < 90; i++)
            stripes.Children.Add(new Border { Width = 6, Background = i % 2 == 0 ? Brushes.Black : Brushes.White });

        var glass = new LiquidGlassSurface
        {
            Width = 260,
            Height = 140,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(12),
            RefractionThickness = 0,
            RefractionDistance = 0,
            Tint = Colors.Transparent,
            FresnelIntensity = 0,
            GlareIntensity = 0,
            DarkEdgeIntensity = 0,
            ShadowIntensity = 0
        };

        var window = new Window { Width = 440, Height = 240, Content = new Grid { Children = { stripes, glass } } };
        window.Show();
        try
        {
            double MeasureContrast(double blurRadius)
            {
                glass.BlurRadius = blurRadius;
                var frame = window.CaptureRenderedFrame();
                Assert.NotNull(frame);
                return PixelTestUtils.ComputeHorizontalContrast(frame!, y: 120, x0: 120, x1: 320, step: 3);
            }

            double c0 = MeasureContrast(0);
            double c4 = MeasureContrast(4);
            double c8 = MeasureContrast(8);   // upper bound of full-res Gaussian (sigma=2.67px)
            double c9 = MeasureContrast(9);   // entry of Dual-Kawase (sigma=3.0px)
            double c24 = MeasureContrast(24);
            double c48 = MeasureContrast(48);

            Assert.True(c4 < c0 * 0.96, $"Expected blur=4 ({c4:F1}) < blur=0 ({c0:F1})");
            Assert.True(c8 < c4 * 0.85, $"Expected blur=8 ({c8:F1}) < blur=4 ({c4:F1})");
            // Smooth handoff between blur=8 (Gaussian) and blur=9 (Kawase): monotonic & close!
            Assert.True(c9 <= c8 + 4.0 && Math.Abs(c9 - c8) < c0 * 0.15,
                $"Gaussian->Kawase handoff jump/inversion: c8={c8:F1}, c9={c9:F1} (c0={c0:F1})");
            Assert.True(c24 < c9 * 0.75, $"Expected blur=24 ({c24:F1}) < blur=9 ({c9:F1})");
            Assert.True(c48 <= c24 + 1.5, $"Expected blur=48 ({c48:F1}) <= blur=24 ({c24:F1})");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Snell_refraction_and_dispersion_separate_rgb_at_curved_rim_not_center()
    {
        var stripes = new StackPanel { Orientation = Orientation.Vertical };
        for (int i = 0; i < 40; i++)
            stripes.Children.Add(new Border { Height = 8, Background = i % 2 == 0 ? Brushes.White : Brushes.Black });

        var glass = new LiquidGlassSurface
        {
            Width = 220,
            Height = 160,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(40),
            BlurRadius = 1,
            RefractionThickness = 24,
            RefractionDistance = 0.06,
            IndexOfRefraction = 1.45,
            Dispersion = 14,
            Tint = Colors.Transparent,
            FresnelIntensity = 0,
            GlareIntensity = 0,
            DarkEdgeIntensity = 0,
            ShadowIntensity = 0
        };

        var window = new Window { Width = 360, Height = 260, Content = new Grid { Children = { stripes, glass } } };
        window.Show();
        try
        {
            var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);

            // Sample top refractive meniscus band (within 12px of top edge of glass at y=50..62)
            int maxRimChroma = 0;
            for (int y = 52; y <= 66; y++)
            {
                for (int x = 110; x <= 250; x += 4)
                {
                    var p = PixelTestUtils.GetPixel(frame!, x, y);
                    int chroma = Math.Max(Math.Abs(p.r - p.b), Math.Max(Math.Abs(p.r - p.g), Math.Abs(p.g - p.b)));
                    if (chroma > maxRimChroma) maxRimChroma = chroma;
                }
            }

            // Sample flat center of glass (grayscale stripes -> zero chromatic separation)
            int maxCenterChroma = 0;
            for (int y = 120; y <= 140; y++)
            {
                var p = PixelTestUtils.GetPixel(frame!, 180, y);
                int chroma = Math.Max(Math.Abs(p.r - p.b), Math.Max(Math.Abs(p.r - p.g), Math.Abs(p.g - p.b)));
                if (chroma > maxCenterChroma) maxCenterChroma = chroma;
            }

            Assert.True(maxRimChroma > 35, $"Expected strong RGB dispersion at meniscus rim over grayscale stripes, got maxChroma={maxRimChroma}");
            Assert.True(maxCenterChroma <= 3, $"Expected grayscale flat center (no dispersion), got maxCenterChroma={maxCenterChroma}");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Continuous_corner_clip_constrains_child_content_to_glass_silhouette()
    {
        var bg = new Border { Background = Brushes.Blue };
        var glass = new LiquidGlassSurface
        {
            Width = 160,
            Height = 160,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(64),
            CornerSmoothing = 1.0,
            ShadowIntensity = 0,
            Content = new Border { Background = Brushes.Red }
        };

        var window = new Window { Width = 240, Height = 240, Content = new Grid { Children = { bg, glass } } };
        window.Show();
        try
        {
            var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);

            // Top-left corner outside the continuous radius (glass starts at (40,40), pixel (44,44) is outside R=64!)
            var outsideCorner = PixelTestUtils.GetPixel(frame!, 44, 44);
            var insideCenter = PixelTestUtils.GetPixel(frame!, 120, 120);

            Assert.True(outsideCorner.b > 200 && outsideCorner.r < 30,
                $"Child content must be clipped by continuous corner at (44,44), expected Blue got {outsideCorner}");
            Assert.True(insideCenter.r > 200 && insideCenter.b < 30,
                $"Child content inside center must be visible Red, got {insideCenter}");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Shadow_darkens_outside_glass_with_zero_bounding_box_seam()
    {
        var bg = new Border { Background = Brushes.White };
        var glass = new LiquidGlassSurface
        {
            Width = 140,
            Height = 90,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(24),
            ShadowIntensity = 0.40,
            ShadowExpand = 20,
            ShadowOffset = new Vector(0, 10)
        };

        var window = new Window { Width = 420, Height = 340, Content = new Grid { Children = { bg, glass } } };
        window.Show();
        try
        {
            var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);

            // Just below glass bottom edge (glass y=125..215): pixel (210, 224) must be darkened by shadow
            var underShadow = PixelTestUtils.GetPixel(frame!, 210, 224);
            Assert.True(underShadow.r < 235, $"Expected soft shadow below glass, got {underShadow}");

            // Far outside shadow pad (y=20): must be pure white (255,255,255) with zero seam!
            var farWhite = PixelTestUtils.GetPixel(frame!, 210, 20);
            Assert.Equal((255, 255, 255, 255), farWhite);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Edge_clamping_transforms_and_all_presets_render_without_error()
    {
        var presets = Enum.GetValues<LiquidGlassPreset>();
        var panel = new WrapPanel { ItemSpacing = 12, LineSpacing = 12 };
        foreach (var preset in presets)
        {
            panel.Children.Add(new LiquidGlassSurface
            {
                Width = 100,
                Height = 70,
                Preset = preset,
                CornerRadius = new CornerRadius(20),
                RenderTransform = preset == LiquidGlassPreset.Lens ? new RotateTransform(10) : null
            });
        }

        // Also add a zero-size and corner-clamped glass
        panel.Children.Add(new LiquidGlassSurface { Width = 0, Height = 0 });

        var window = new Window
        {
            Width = 420,
            Height = 240,
            Content = new Grid { Background = Brushes.SteelBlue, Children = { panel } }
        };
        window.Show();
        try
        {
            var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            Assert.True(LiquidGlassShaderRegistry.CompilationErrors is null);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void BlurEdge_false_keeps_outer_rim_sharper_than_BlurEdge_true()
    {
        var stripes = new StackPanel { Orientation = Orientation.Horizontal };
        for (int i = 0; i < 80; i++)
            stripes.Children.Add(new Border { Width = 6, Background = i % 2 == 0 ? Brushes.Black : Brushes.White });

        var glass = new LiquidGlassSurface
        {
            Width = 220,
            Height = 140,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(24),
            BlurRadius = 24,
            BlurEdge = true,
            RefractionThickness = 24,
            RefractionDistance = 0.02,
            IndexOfRefraction = 1.25,
            Dispersion = 0,
            Tint = Colors.Transparent,
            FresnelIntensity = 0,
            GlareIntensity = 0,
            DarkEdgeIntensity = 0,
            ShadowIntensity = 0
        };

        var window = new Window { Width = 360, Height = 240, Content = new Grid { Children = { stripes, glass } } };
        window.Show();
        try
        {
            var blurredEdgeFrame = window.CaptureRenderedFrame();
            Assert.NotNull(blurredEdgeFrame);
            // Sample along the upper refractive bevel (y = 55, inside glass top edge y = 50)
            double blurredRimContrast = PixelTestUtils.ComputeHorizontalContrast(blurredEdgeFrame!, y: 55, x0: 110, x1: 250, step: 2);

            glass.BlurEdge = false;
            var sharpEdgeFrame = window.CaptureRenderedFrame();
            Assert.NotNull(sharpEdgeFrame);
            double sharpRimContrast = PixelTestUtils.ComputeHorizontalContrast(sharpEdgeFrame!, y: 55, x0: 110, x1: 250, step: 2);

            Assert.True(sharpRimContrast > blurredRimContrast * 1.35,
                $"Expected BlurEdge=false rim contrast ({sharpRimContrast:F1}) > BlurEdge=true ({blurredRimContrast:F1})");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void DarkEdge_darkens_perimeter_on_bright_white_background()
    {
        var bg = new Border { Background = Brushes.White };
        var glass = new LiquidGlassSurface
        {
            Width = 200,
            Height = 120,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(32),
            BlurRadius = 0,
            RefractionThickness = 10,
            RefractionDistance = 0.01,
            Dispersion = 0,
            Tint = Colors.Transparent,
            FresnelIntensity = 0,
            GlareIntensity = 0,
            DarkEdgeIntensity = 0.0,
            DarkEdgeWidth = 2.0,
            DarkEdgeRange = 0.9,
            ShadowIntensity = 0
        };

        var window = new Window { Width = 300, Height = 200, Content = new Grid { Children = { bg, glass } } };
        window.Show();
        try
        {
            var noDarkEdge = window.CaptureRenderedFrame();
            Assert.NotNull(noDarkEdge);

            glass.DarkEdgeIntensity = 0.9;
            var withDarkEdge = window.CaptureRenderedFrame();
            Assert.NotNull(withDarkEdge);

            // Scan around the glass top-edge perimeter (y = 39..44, x = 80..220) for darkest luminance
            int minLumaOff = 255;
            int minLumaOn = 255;
            for (int y = 39; y <= 44; y++)
            {
                for (int x = 80; x <= 220; x++)
                {
                    var pOff = PixelTestUtils.GetPixel(noDarkEdge!, x, y);
                    var pOn = PixelTestUtils.GetPixel(withDarkEdge!, x, y);
                    int lOff = (pOff.r + pOff.g + pOff.b) / 3;
                    int lOn = (pOn.r + pOn.g + pOn.b) / 3;
                    if (lOff < minLumaOff) minLumaOff = lOff;
                    if (lOn < minLumaOn) minLumaOn = lOn;
                }
            }

            Assert.True(minLumaOn < minLumaOff - 25,
                $"Expected DarkEdgeIntensity=0.9 to darken bright perimeter significantly (off={minLumaOff}, on={minLumaOn})");
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void Preset_override_semantics_only_override_explicitly_set_properties()
    {
        var glass = new LiquidGlassSurface
        {
            Preset = LiquidGlassPreset.Frosted,
            BlurRadius = 12.0
        };

        var resolved = glass.ResolveRenderParams();
        Assert.Equal(12.0f, resolved.BlurRadius);
        Assert.Equal(LiquidGlassRenderParams.Frosted.Tint, resolved.Tint);
        Assert.Equal(LiquidGlassRenderParams.Frosted.GlareIntensity, resolved.GlareIntensity);
        Assert.Equal(LiquidGlassRenderParams.Frosted.ShadowIntensity, resolved.ShadowIntensity);

        // Switching preset keeps explicit BlurRadius=12 while adopting Dark's Tint & Shadow
        glass.Preset = LiquidGlassPreset.Dark;
        var darkResolved = glass.ResolveRenderParams();
        Assert.Equal(12.0f, darkResolved.BlurRadius);
        Assert.Equal(LiquidGlassRenderParams.Dark.Tint, darkResolved.Tint);
        Assert.Equal(LiquidGlassRenderParams.Dark.ShadowIntensity, darkResolved.ShadowIntensity);
    }

    [Fact]
    public void SpringScalar_converges_smoothly_and_stays_stable_under_large_dt()
    {
        var spring = new SpringScalar(stiffness: 300.0, dampingRatio: 0.72, epsilon: 0.01);
        spring.Snap(0.0);
        spring.Target = 100.0;

        bool active = true;
        int steps = 0;
        while (active && steps < 240)
        {
            active = spring.Step(1.0 / 60.0);
            Assert.True(double.IsFinite(spring.Value) && double.IsFinite(spring.Velocity));
            steps++;
        }

        Assert.False(active);
        Assert.Equal(100.0, spring.Value, precision: 6);
        Assert.Equal(0.0, spring.Velocity, precision: 6);
        Assert.True(steps is > 10 and < 180, $"Expected natural convergence window, took {steps} frames");

        // Large dt frame hitch (0.25s) must sub-step without exploding
        var hitchSpring = new SpringScalar(stiffness: 400.0, dampingRatio: 0.55, epsilon: 0.01);
        hitchSpring.Target = 50.0;
        for (int i = 0; i < 20; i++)
        {
            hitchSpring.Step(0.25);
            Assert.True(Math.Abs(hitchSpring.Value) < 120.0, $"Spring diverged under large dt: {hitchSpring.Value}");
        }
        Assert.InRange(hitchSpring.Value, 49.5, 50.5);
    }
}

internal static class PixelTestUtils
{
    public static (byte r, byte g, byte b, byte a) GetPixel(WriteableBitmap bitmap, int x, int y)
    {
        bool isRgba = bitmap.Format == PixelFormat.Rgba8888;
        using var fb = bitmap.Lock();
        unsafe
        {
            byte* p = (byte*)fb.Address + y * fb.RowBytes + x * 4;
            return isRgba ? (p[0], p[1], p[2], p[3]) : (p[2], p[1], p[0], p[3]);
        }
    }

    public static double ComputeHorizontalContrast(WriteableBitmap bitmap, int y, int x0, int x1, int step)
    {
        double sum = 0;
        int count = 0;
        var prev = GetPixel(bitmap, x0, y);
        for (int x = x0 + step; x <= x1; x += step)
        {
            var cur = GetPixel(bitmap, x, y);
            double lPrev = 0.2126 * prev.r + 0.7152 * prev.g + 0.0722 * prev.b;
            double lCur = 0.2126 * cur.r + 0.7152 * cur.g + 0.0722 * cur.b;
            sum += Math.Abs(lCur - lPrev);
            count++;
            prev = cur;
        }
        return count > 0 ? sum / count : 0.0;
    }

    public static double ComputeMeanAbsoluteRgbDiff(WriteableBitmap a, WriteableBitmap b)
    {
        int w = Math.Min(a.PixelSize.Width, b.PixelSize.Width);
        int h = Math.Min(a.PixelSize.Height, b.PixelSize.Height);
        double sum = 0;
        long n = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                var pa = GetPixel(a, x, y);
                var pb = GetPixel(b, x, y);
                sum += (Math.Abs(pa.r - pb.r) + Math.Abs(pa.g - pb.g) + Math.Abs(pa.b - pb.b)) / 3.0;
                n++;
            }
        }
        return n > 0 ? sum / n : 0.0;
    }
}
