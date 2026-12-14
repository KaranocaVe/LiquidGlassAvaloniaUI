using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using LiquidGlassAvaloniaUI.Geometry;
using Xunit;

namespace LiquidGlassAvaloniaUI.Tests;

/// <summary>
/// Generates high-resolution visual verification & README showcase screenshots when
/// <c>LIQUIDGLASS_VISUAL_OUT_DIR</c> is set.
/// </summary>
public class VisualComparisonGenerator
{
    private static string? OutputDir => Environment.GetEnvironmentVariable("LIQUIDGLASS_VISUAL_OUT_DIR");
    private static string? ReadmeDir => Environment.GetEnvironmentVariable("LIQUIDGLASS_README_SCREENSHOTS_DIR");

    private static string DemoAssetsDir => Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..",
        "LiquidGlassAvaloniaUI.Demo", "Assets"));

    [AvaloniaFact]
    public void Generate_Studio_Parity_Comparison_Sheet()
    {
        if (string.IsNullOrWhiteSpace(OutputDir) && string.IsNullOrWhiteSpace(ReadmeDir))
            return;
        if (!string.IsNullOrWhiteSpace(OutputDir)) Directory.CreateDirectory(OutputDir);
        if (!string.IsNullOrWhiteSpace(ReadmeDir)) Directory.CreateDirectory(ReadmeDir);

        string? refDir = Environment.GetEnvironmentVariable("LIQUIDGLASS_REF_DIR");

        // Panel 1: Exact title.png pill over light/dark horizon (height=110 so horizon refracts into BOTH top & bottom rims!)
        var p1Bg = new Grid
        {
            RowDefinitions = new RowDefinitions("*,*"),
            Children =
            {
                new Border { Background = new SolidColorBrush(Color.FromRgb(230, 230, 230)), [Grid.RowProperty] = 0 },
                new Border { Background = new SolidColorBrush(Color.FromRgb(76, 76, 76)), [Grid.RowProperty] = 1 },
            }
        };
        var p1Glass = new LiquidGlassSurface
        {
            Width = 260,
            Height = 112,
            CornerRadius = new CornerRadius(999),
            CornerSmoothing = 1.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Preset = LiquidGlassPreset.Clear
        };
        var panel1 = new Grid { Width = 480, Height = 360, ClipToBounds = true, Children = { p1Bg, p1Glass } };

        // Panel 2: Exact screen-shot-1.png stripes + smin merged LiquidGlassContainer (using LiquidGlassItem!)
        var stripes = new StackPanel { Orientation = Orientation.Vertical };
        for (int i = 0; i < 36; i++)
            stripes.Children.Add(new Border { Height = 10, Background = i % 2 == 0 ? Brushes.White : new SolidColorBrush(Color.FromRgb(180, 180, 180)) });
        var p2Container = new LiquidGlassContainer
        {
            Preset = LiquidGlassPreset.Clear,
            MergeRadius = 36,
            RefractionThickness = 20.69,
            IndexOfRefraction = 1.39,
            Dispersion = 10.32,
            FresnelIntensity = 0.70,
            FresnelRange = 35,
            GlareAngle = 45,
            DarkEdgeIntensity = 0.40,
            ShadowIntensity = 0.25,
            ShadowOffset = new Vector(5, 8),
            Content = new Canvas
            {
                Children =
                {
                    new LiquidGlassItem
                    {
                        Width = 160,
                        Height = 160,
                        CornerRadius = new CornerRadius(32),
                        [Canvas.LeftProperty] = 212.0,
                        [Canvas.TopProperty] = 58.0
                    },
                    new LiquidGlassItem
                    {
                        Width = 170,
                        Height = 170,
                        IsCircle = true,
                        [Canvas.LeftProperty] = 97.0,
                        [Canvas.TopProperty] = 150.0
                    }
                }
            }
        };
        var panel2 = new Grid { Width = 480, Height = 360, ClipToBounds = true, Children = { stripes, p2Container } };

        // Panel 3: High-contrast dispersion rim over pure black (uses bg-timcook.png when LIQUIDGLASS_REF_DIR is provided,
        // or a crisp studio spotlight composition for portable README screenshots)
        string timPath = refDir is not null ? Path.Combine(refDir, "bg-timcook.png") : "";
        Control p3Bg = File.Exists(timPath)
            ? new Image { Source = new Bitmap(timPath), Stretch = Stretch.UniformToFill }
            : new Grid
            {
                Background = Brushes.Black,
                Children =
                {
                    new Border
                    {
                        Width = 340,
                        Height = 340,
                        CornerRadius = new CornerRadius(170),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Background = new RadialGradientBrush
                        {
                            GradientStops =
                            {
                                new GradientStop(Color.FromRgb(255, 255, 255), 0.0),
                                new GradientStop(Color.FromRgb(180, 210, 255), 0.42),
                                new GradientStop(Color.FromRgb(30, 50, 90), 0.72),
                                new GradientStop(Color.FromRgb(0, 0, 0), 1.0)
                            }
                        }
                    },
                    new TextBlock
                    {
                        Text = "DISPERSION",
                        FontSize = 54,
                        FontWeight = FontWeight.Black,
                        Foreground = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 90, 0, 0)
                    }
                }
            };
        var p3Glass = new LiquidGlassSurface
        {
            Width = 280,
            Height = 260,
            CornerRadius = new CornerRadius(46),
            CornerSmoothing = 1.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, -45, 0, 0),
            Preset = LiquidGlassPreset.Clear,
            Dispersion = 9,
            FresnelIntensity = 0.25,
            GlareIntensity = 0.95
        };
        var panel3 = new Grid { Width = 480, Height = 360, ClipToBounds = true, Background = Brushes.Black, Children = { p3Bg, p3Glass } };

        // Panel 4: Exact screen-shot-2.png frosted smin blob over photo
        string bldgPath = refDir is not null ? Path.Combine(refDir, "bg-buildings.png") : Path.Combine(DemoAssetsDir, "background.jpg");
        Control p4Bg = File.Exists(bldgPath)
            ? new Image { Source = new Bitmap(bldgPath), Stretch = Stretch.UniformToFill }
            : new Border { Background = Brushes.DarkOrange };
        var p4Container = new LiquidGlassContainer
        {
            Preset = LiquidGlassPreset.Frosted,
            MergeRadius = 36,
            Tint = Color.FromArgb(0, 255, 255, 255),
            Content = new Canvas
            {
                Children =
                {
                    new LiquidGlassItem
                    {
                        Width = 180,
                        Height = 175,
                        CornerRadius = new CornerRadius(31),
                        [Canvas.LeftProperty] = 72.0,
                        [Canvas.TopProperty] = 92.0
                    },
                    new LiquidGlassItem
                    {
                        Width = 172,
                        Height = 172,
                        IsCircle = true,
                        [Canvas.LeftProperty] = 242.0,
                        [Canvas.TopProperty] = 94.0
                    }
                }
            }
        };
        var panel4 = new Grid { Width = 480, Height = 360, ClipToBounds = true, Children = { p4Bg, p4Container } };

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("480,480"),
            RowDefinitions = new RowDefinitions("360,360"),
            Children = { panel1, panel2, panel3, panel4 }
        };
        Grid.SetColumn(panel1, 0); Grid.SetRow(panel1, 0);
        Grid.SetColumn(panel2, 1); Grid.SetRow(panel2, 0);
        Grid.SetColumn(panel3, 0); Grid.SetRow(panel3, 1);
        Grid.SetColumn(panel4, 1); Grid.SetRow(panel4, 1);

        SaveWindowMulti(grid, 960, 720,
            OutputDir is not null ? Path.Combine(OutputDir, "01-studio-parity.png") : null,
            ReadmeDir is not null ? Path.Combine(ReadmeDir, "studio-parity.png") : null);
    }

    [AvaloniaFact]
    public void Generate_Presets_And_BlurCurve_And_UI_Showcase_Sheets()
    {
        if (string.IsNullOrWhiteSpace(OutputDir) && string.IsNullOrWhiteSpace(ReadmeDir))
            return;
        if (!string.IsNullOrWhiteSpace(OutputDir)) Directory.CreateDirectory(OutputDir);
        if (!string.IsNullOrWhiteSpace(ReadmeDir)) Directory.CreateDirectory(ReadmeDir);

        string tahoePath = Path.Combine(DemoAssetsDir, "iClarified-macOS-Tahoe-Default-Light-4K.jpg");
        Control MakeWallpaper() => File.Exists(tahoePath)
            ? new Image { Source = new Bitmap(tahoePath), Stretch = Stretch.UniformToFill }
            : new Border { Background = Brushes.CornflowerBlue };

        // --- Sheet 2: All 6 Presets Showcase ---
        var presetGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*,*"),
            RowDefinitions = new RowDefinitions("*,*"),
            Margin = new Thickness(32),
            ColumnSpacing = 26,
            RowSpacing = 26
        };
        var presets = Enum.GetValues<LiquidGlassPreset>();
        for (int i = 0; i < presets.Length; i++)
        {
            var preset = presets[i];
            var card = new LiquidGlassSurface
            {
                Preset = preset,
                CornerRadius = new CornerRadius(32),
                Padding = new Thickness(22),
                Content = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Spacing = 6,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = preset.ToString(),
                            FontSize = 24,
                            FontWeight = FontWeight.Bold,
                            Foreground = preset == LiquidGlassPreset.Dark ? Brushes.White : new SolidColorBrush(Color.FromRgb(20, 26, 36))
                        },
                        new TextBlock
                        {
                            Text = $"LiquidGlassPreset.{preset}",
                            FontSize = 13,
                            Foreground = preset == LiquidGlassPreset.Dark ? new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)) : new SolidColorBrush(Color.FromArgb(180, 20, 26, 36))
                        }
                    }
                }
            };
            Grid.SetColumn(card, i % 3);
            Grid.SetRow(card, i / 3);
            presetGrid.Children.Add(card);
        }

        // Put crisp high-contrast stripes/text ribbon behind middle of presets so refraction is clearly visible
        var ribbon = new TextBlock
        {
            Text = "LIQUID GLASS v2 • SNELL OPTICS • CIE LCH • G² CONTINUOUS CORNERS • ZERO-COPY GPU",
            FontSize = 44,
            FontWeight = FontWeight.Black,
            Foreground = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        SaveWindowMulti(new Grid { Children = { MakeWallpaper(), ribbon, presetGrid } }, 1080, 560,
            OutputDir is not null ? Path.Combine(OutputDir, "02-presets.png") : null,
            ReadmeDir is not null ? Path.Combine(ReadmeDir, "presets.png") : null);

        // --- Sheet 3: Blur Continuity Strip (0, 1, 4, 8, 9, 14, 24, 48) ---
        var blurBg = new StackPanel { Orientation = Orientation.Horizontal };
        for (int i = 0; i < 140; i++)
            blurBg.Children.Add(new Border { Width = 8, Background = i % 2 == 0 ? new SolidColorBrush(Color.FromRgb(30, 130, 240)) : new SolidColorBrush(Color.FromRgb(255, 195, 40)) });
        var blurRow = new UniformGrid { Rows = 1, Columns = 8, Margin = new Thickness(18) };
        double[] radii = [0, 1, 4, 8, 9, 14, 24, 48];
        foreach (double r in radii)
        {
            blurRow.Children.Add(new LiquidGlassSurface
            {
                Margin = new Thickness(8),
                CornerRadius = new CornerRadius(24),
                BlurRadius = r,
                BlurEdge = true,
                RefractionThickness = 16,
                RefractionDistance = 0.04,
                Content = new TextBlock
                {
                    Text = $"r = {r}",
                    FontSize = 18,
                    FontWeight = FontWeight.Bold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            });
        }
        SaveWindowMulti(new Grid { Children = { blurBg, blurRow } }, 1120, 220,
            OutputDir is not null ? Path.Combine(OutputDir, "03-blur-continuity.png") : null,
            ReadmeDir is not null ? Path.Combine(ReadmeDir, "blur-continuity.png") : null);

        // --- Sheet 4: Real-world iOS 26 / macOS Tahoe UI Composition (Hero Showcase for README!) ---
        var heroContent = new Grid();
        heroContent.Children.Add(MakeWallpaper());

        // Crisp background desktop app mock cards behind the floating glass
        var mockBg = new StackPanel
        {
            Margin = new Thickness(56, 44, 56, 0),
            Spacing = 18,
            Children =
            {
                new TextBlock
                {
                    Text = "LiquidGlassAvaloniaUI 2.0",
                    FontSize = 46,
                    FontWeight = FontWeight.Bold,
                    Foreground = Brushes.White
                },
                new TextBlock
                {
                    Text = "True Snell refraction · Chromatic dispersion · CIE LCH specular · Apple G² corners · SDF liquid fusion",
                    FontSize = 18,
                    FontWeight = FontWeight.Medium,
                    Foreground = new SolidColorBrush(Color.FromArgb(230, 255, 255, 255))
                },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 18,
                    Margin = new Thickness(0, 14, 0, 0),
                    Children =
                    {
                        MakeColorTile("Photos", Color.FromRgb(255, 92, 57), Color.FromRgb(255, 179, 64)),
                        MakeColorTile("Music", Color.FromRgb(250, 45, 108), Color.FromRgb(166, 40, 240)),
                        MakeColorTile("Maps", Color.FromRgb(26, 179, 133), Color.FromRgb(36, 134, 246)),
                        MakeColorTile("Weather", Color.FromRgb(32, 128, 250), Color.FromRgb(88, 204, 255)),
                        MakeColorTile("Studio", Color.FromRgb(35, 42, 58), Color.FromRgb(84, 96, 122)),
                    }
                }
            }
        };
        heroContent.Children.Add(mockBg);

        // Floating Frosted LiquidGlassSurface card + Stacked Clear pill badge
        var floatingCard = new LiquidGlassSurface
        {
            Width = 370,
            Height = 190,
            Margin = new Thickness(56, 235, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Preset = LiquidGlassPreset.Frosted,
            CornerRadius = new CornerRadius(36),
            Padding = new Thickness(26),
            Content = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 8,
                Children =
                {
                    new TextBlock { Text = "LiquidGlassSurface", FontSize = 22, FontWeight = FontWeight.Bold, Foreground = new SolidColorBrush(Color.FromRgb(20, 26, 38)) },
                    new TextBlock { Text = "Zero-copy GPU surface snapshot on Avalonia 12.2 with native compositor dirty-rect tracking.", FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Color.FromArgb(200, 20, 26, 38)) }
                }
            }
        };
        heroContent.Children.Add(floatingCard);

        var stackedPill = new LiquidGlassSurface
        {
            Width = 152,
            Height = 48,
            Margin = new Thickness(296, 392, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Preset = LiquidGlassPreset.Clear,
            CornerRadius = new CornerRadius(999),
            Content = new TextBlock
            {
                Text = "Stacked Glass",
                FontSize = 14,
                FontWeight = FontWeight.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(20, 26, 38)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        heroContent.Children.Add(stackedPill);

        // iOS 26 Liquid Tab Bar + Merging Action Orb using LiquidGlassContainer!
        var liquidDock = new LiquidGlassContainer
        {
            Preset = LiquidGlassPreset.Clear,
            BlurRadius = 6,
            MergeRadius = 30,
            Content = new Canvas
            {
                Children =
                {
                    new LiquidGlassItem
                    {
                        Width = 310,
                        Height = 76,
                        CornerRadius = new CornerRadius(999),
                        [Canvas.LeftProperty] = 520.0,
                        [Canvas.TopProperty] = 290.0,
                        Content = new StackPanel
                        {
                            Orientation = Orientation.Horizontal,
                            Spacing = 26,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                            Children =
                            {
                                new TextBlock { Text = "Explore", FontSize = 15, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White },
                                new TextBlock { Text = "Library", FontSize = 15, FontWeight = FontWeight.Medium, Foreground = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)) },
                                new TextBlock { Text = "Search", FontSize = 15, FontWeight = FontWeight.Medium, Foreground = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)) },
                            }
                        }
                    },
                    new LiquidGlassItem
                    {
                        Width = 76,
                        Height = 76,
                        IsCircle = true,
                        [Canvas.LeftProperty] = 842.0,
                        [Canvas.TopProperty] = 290.0,
                        Content = new TextBlock
                        {
                            Text = "+",
                            FontSize = 30,
                            FontWeight = FontWeight.Light,
                            Foreground = Brushes.White,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center
                        }
                    }
                }
            }
        };
        heroContent.Children.Add(liquidDock);

        SaveWindowMulti(heroContent, 1020, 500,
            OutputDir is not null ? Path.Combine(OutputDir, "04-hero-showcase.png") : null,
            ReadmeDir is not null ? Path.Combine(ReadmeDir, "showcase.png") : null);

        // --- Sheet 5: 4-Body Multi-Shape Liquid Cluster (dev visual verification) ---
        if (!string.IsNullOrWhiteSpace(OutputDir))
        {
            string sunburstPath = Path.Combine(DemoAssetsDir, "Wallpaper.png");
            Control clusterBg = File.Exists(sunburstPath)
                ? new Image { Source = new Bitmap(sunburstPath), Stretch = Stretch.UniformToFill }
                : MakeWallpaper();

            var clusterContainer = new LiquidGlassContainer
            {
                Preset = LiquidGlassPreset.Clear,
                BlurRadius = 3,
                MergeRadius = 42,
                Dispersion = 10,
                Content = new Canvas
                {
                    Children =
                    {
                        new LiquidGlassItem { Width = 220, Height = 130, CornerRadius = new CornerRadius(38), [Canvas.LeftProperty] = 280.0, [Canvas.TopProperty] = 145.0 },
                        new LiquidGlassItem { Width = 120, Height = 120, IsCircle = true, [Canvas.LeftProperty] = 505.0, [Canvas.TopProperty] = 125.0 },
                        new LiquidGlassItem { Width = 84, Height = 84, IsCircle = true, [Canvas.LeftProperty] = 205.0, [Canvas.TopProperty] = 215.0 },
                        new LiquidGlassItem { Width = 72, Height = 72, IsCircle = true, [Canvas.LeftProperty] = 435.0, [Canvas.TopProperty] = 265.0 }
                    }
                }
            };

            SaveWindow(new Grid { Children = { clusterBg, clusterContainer } }, 800, 420,
                Path.Combine(OutputDir, "05-multi-droplet-cluster.png"));
        }
    }

    private static Border MakeColorTile(string label, Color c1, Color c2) => new()
    {
        Width = 166,
        Height = 135,
        CornerRadius = new CornerRadius(24),
        Padding = new Thickness(16),
        Background = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(c1, 0), new GradientStop(c2, 1) }
        },
        Child = new TextBlock
        {
            Text = label,
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Bottom
        }
    };

    private static void SaveWindowMulti(Control content, double width, double height, params string?[] paths)
    {
        var window = new Window { Width = width, Height = height, Content = content };
        window.Show();
        try
        {
            var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            foreach (var p in paths)
            {
                if (!string.IsNullOrWhiteSpace(p))
                {
#pragma warning disable CS0618
                    frame!.Save(p);
#pragma warning restore CS0618
                }
            }
        }
        finally
        {
            window.Close();
        }
    }

    private static void SaveWindow(Control content, double width, double height, string path) =>
        SaveWindowMulti(content, width, height, path);
}
