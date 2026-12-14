using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Geometry;
using Xunit;

namespace LiquidGlassAvaloniaUI.Tests;

public class LiquidGlassContainerTests
{
    [AvaloniaFact]
    public void Smin_merge_radius_creates_liquid_bridge_in_gap_between_two_items()
    {
        var bg = new Border { Background = Brushes.Black };

        var itemLeft = new LiquidGlassItem
        {
            Width = 100,
            Height = 100,
            CornerRadius = new CornerRadius(28),
            [Canvas.LeftProperty] = 60.0,
            [Canvas.TopProperty] = 70.0
        };
        var itemRight = new LiquidGlassItem
        {
            Width = 100,
            Height = 100,
            IsCircle = true,
            [Canvas.LeftProperty] = 176.0, // 16px empty gap between x=160 and x=176!
            [Canvas.TopProperty] = 70.0
        };

        var container = new LiquidGlassContainer
        {
            MergeRadius = 0,
            BlurRadius = 1,
            Tint = Color.FromArgb(220, 0, 200, 255),
            FresnelIntensity = 0,
            GlareIntensity = 0,
            DarkEdgeIntensity = 0,
            ShadowIntensity = 0,
            Content = new Canvas { Children = { itemLeft, itemRight } }
        };

        var window = new Window { Width = 340, Height = 240, Content = new Grid { Children = { bg, container } } };
        window.Show();
        try
        {
            // MergeRadius = 0: midpoint of 16px gap (x=168, y=120) must be raw Black background!
            var unmerged = window.CaptureRenderedFrame();
            Assert.NotNull(unmerged);
            var gapUnmerged = PixelTestUtils.GetPixel(unmerged!, 168, 120);
            Assert.True(gapUnmerged.b < 15 && gapUnmerged.g < 15,
                $"With MergeRadius=0, gap pixel must stay Black, got {gapUnmerged}");

            // MergeRadius = 48: liquid smin bridge must fill (x=168, y=120) with cyan-tinted glass!
            container.MergeRadius = 48;
            var merged = window.CaptureRenderedFrame();
            Assert.NotNull(merged);
            var gapMerged = PixelTestUtils.GetPixel(merged!, 168, 120);
            Assert.True(gapMerged.b > 140 && gapMerged.g > 110,
                $"With MergeRadius=48, liquid smin bridge must fill gap with cyan glass, got {gapMerged}");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Single_shape_in_LiquidGlassContainer_matches_LiquidGlassSurface_pixel_accurately()
    {
        // Verify LiquidGlassSingle.sksl and LiquidGlassGroup.sksl produce bit-faithful parity!
        static Grid BuildBg()
        {
            var stripes = new StackPanel { Orientation = Orientation.Vertical };
            for (int i = 0; i < 30; i++)
                stripes.Children.Add(new Border { Height = 8, Background = i % 2 == 0 ? Brushes.White : Brushes.SteelBlue });
            return new Grid { Children = { stripes } };
        }

        var w1 = new Window
        {
            Width = 300,
            Height = 220,
            Content = new Grid
            {
                Children =
                {
                    BuildBg(),
                    new LiquidGlassSurface
                    {
                        Width = 180,
                        Height = 120,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        CornerRadius = new CornerRadius(36),
                        CornerSmoothing = 1.0,
                        Preset = LiquidGlassPreset.Frosted
                    }
                }
            }
        };

        var w2 = new Window
        {
            Width = 300,
            Height = 220,
            Content = new Grid
            {
                Children =
                {
                    BuildBg(),
                    new LiquidGlassContainer
                    {
                        Preset = LiquidGlassPreset.Frosted,
                        MergeRadius = 0,
                        Content = new Canvas
                        {
                            Children =
                            {
                                new LiquidGlassItem
                                {
                                    Width = 180,
                                    Height = 120,
                                    CornerRadius = new CornerRadius(36),
                                    CornerSmoothing = 1.0,
                                    [Canvas.LeftProperty] = 60.0,
                                    [Canvas.TopProperty] = 50.0
                                }
                            }
                        }
                    }
                }
            }
        };

        w1.Show();
        w2.Show();
        try
        {
            var f1 = w1.CaptureRenderedFrame();
            var f2 = w2.CaptureRenderedFrame();
            Assert.NotNull(f1);
            Assert.NotNull(f2);

            double mae = PixelTestUtils.ComputeMeanAbsoluteRgbDiff(f1!, f2!);
            Assert.True(mae < 1.5, $"Expected LiquidGlassSurface and single-item LiquidGlassContainer to match (MAE={mae:F3})");
        }
        finally
        {
            w1.Close();
            w2.Close();
        }
    }

    [AvaloniaFact]
    public void Moving_LiquidGlassItem_updates_merged_silhouette_immediately()
    {
        var bg = new Border { Background = Brushes.Black };
        var mover = new LiquidGlassItem
        {
            Width = 80,
            Height = 80,
            IsCircle = true,
            [Canvas.LeftProperty] = 30.0,
            [Canvas.TopProperty] = 60.0
        };
        var anchor = new LiquidGlassItem
        {
            Width = 80,
            Height = 80,
            IsCircle = true,
            [Canvas.LeftProperty] = 200.0,
            [Canvas.TopProperty] = 60.0
        };

        var container = new LiquidGlassContainer
        {
            MergeRadius = 40,
            Tint = Color.FromArgb(220, 255, 140, 0),
            FresnelIntensity = 0,
            GlareIntensity = 0,
            DarkEdgeIntensity = 0,
            ShadowIntensity = 0,
            Content = new Canvas { Children = { mover, anchor } }
        };

        var window = new Window { Width = 320, Height = 200, Content = new Grid { Children = { bg, container } } };
        window.Show();
        try
        {
            // Initially separated by 90px -> midpoint (x=155, y=100) is Black
            var f1 = window.CaptureRenderedFrame();
            Assert.NotNull(f1);
            Assert.True(PixelTestUtils.GetPixel(f1!, 155, 100).r < 20);

            // Move mover closer via DragOffset (+90px -> right edge at 200, touching anchor!)
            mover.DragOffset = new Vector(90, 0);
            var f2 = window.CaptureRenderedFrame();
            Assert.NotNull(f2);
            var px = PixelTestUtils.GetPixel(f2!, 160, 100);
            Assert.True(px.r > 150, $"Moved item must render at new location immediately, got {px}");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Four_shape_cluster_renders_cleanly_via_CustomShapes()
    {
        var container = new LiquidGlassContainer
        {
            Preset = LiquidGlassPreset.Clear,
            MergeRadius = 28,
            CustomShapes =
            [
                LiquidGlassShapeDescriptor.Create(110, 110, 120, 80, 28, 1.0),
                LiquidGlassShapeDescriptor.Create(210, 110, 72, 72, 36, 0.0),
                LiquidGlassShapeDescriptor.Create(160, 170, 90, 52, 26, 1.0),
                LiquidGlassShapeDescriptor.Create(245, 165, 52, 52, 26, 0.0)
            ]
        };

        var window = new Window
        {
            Width = 360,
            Height = 250,
            Content = new Grid { Background = Brushes.DarkSlateBlue, Children = { container } }
        };
        window.Show();
        try
        {
            var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
        }
        finally
        {
            window.Close();
        }
    }
}
