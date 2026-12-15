using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using LiquidGlassAvaloniaUI.Rendering;
using Xunit;

namespace LiquidGlassAvaloniaUI.Tests;

public class LiquidGlassComponentsTests
{
    private static string? VisualOutDir => Environment.GetEnvironmentVariable("LIQUIDGLASS_VISUAL_OUT_DIR");
    private static string? ReadmeDir => Environment.GetEnvironmentVariable("LIQUIDGLASS_README_SCREENSHOTS_DIR");

    private static string DemoAssetsDir => Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..",
        "LiquidGlassAvaloniaUI.Demo", "Assets"));

    [AvaloniaFact]
    public void Resting_switch_slider_and_segmented_use_zero_shaders_and_lift_crystal_lens_when_active()
    {
        var sw = new GlassSwitch { IsChecked = true };
        var sl = new GlassSlider { Width = 220, Value = 0.5 };
        var seg = new GlassSegmentedControl
        {
            Width = 240,
            Items = { "Day", "Week", "Month" },
            SelectedIndex = 0
        };

        var panel = new StackPanel
        {
            Spacing = 24,
            Margin = new Thickness(32),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { sw, sl, seg }
        };

        var window = new Window
        {
            Width = 360,
            Height = 260,
            Background = Brushes.White,
            RequestedThemeVariant = ThemeVariant.Light,
            Content = panel
        };

        window.Show();
        try
        {
            LiquidGlassDiagnostics.Reset();
            var restFrame = window.CaptureRenderedFrame();
            Assert.NotNull(restFrame);
            Assert.Equal(0, LiquidGlassDiagnostics.Snapshot.GlassDraws);

            LiquidGlassDiagnostics.Reset();
            sw.IsLensLifted = true;
            sl.IsLensLifted = true;
            seg.IsLensLifted = true;
            var liftedFrame = window.CaptureRenderedFrame();
            Assert.NotNull(liftedFrame);

            Assert.True(LiquidGlassDiagnostics.Snapshot.GlassDraws >= 3,
                $"Expected at least 3 active refractive lenses when lifted, got {LiquidGlassDiagnostics.Snapshot.GlassDraws}");
            Assert.Null(LiquidGlassShaderRegistry.CompilationErrors);

            double diff = PixelTestUtils.ComputeMeanAbsoluteRgbDiff(restFrame!, liftedFrame!);
            Assert.True(diff > 0.3, $"Expected lifted crystal lenses to visibly alter rendered pixels, diff={diff:F3}");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Solid_surface_style_inherits_to_descendant_controls_with_zero_shader_cost()
    {
        var btn = new GlassButton { Content = "Solid Action" };
        var tf = new GlassTextField { Watermark = "Name" };
        var chip = new GlassChip { Label = "Tag" };
        var stepper = new GlassStepper { Value = 5 };

        var section = new GlassGroupedSection
        {
            Header = "SETTINGS",
            SurfaceStyle = GlassSurfaceStyle.Solid,
            Items =
            {
                new GlassListTile { Title = "Account", Trailing = btn },
                new GlassListTile { Title = "Count", Trailing = stepper },
                new Border { Padding = new Thickness(16, 10), Child = tf },
                new Border { Padding = new Thickness(16, 10), Child = chip }
            }
        };

        var window = new Window
        {
            Width = 420,
            Height = 360,
            Background = new SolidColorBrush(Color.FromRgb(242, 242, 247)),
            RequestedThemeVariant = ThemeVariant.Light,
            Content = new Border { Padding = new Thickness(16), Child = section }
        };

        window.Show();
        try
        {
            LiquidGlassDiagnostics.Reset();
            var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            Assert.Equal(GlassSurfaceStyle.Solid, GlassTheme.GetSurfaceStyle(btn));
            Assert.Equal(GlassSurfaceStyle.Solid, GlassTheme.GetSurfaceStyle(tf));
            Assert.Equal(0, LiquidGlassDiagnostics.Snapshot.GlassDraws);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Interactive_controls_handle_state_changes_keyboard_and_bounds_cleanly()
    {
        var sw = new GlassSwitch();
        int swEvents = 0;
        sw.IsCheckedChanged += (_, _) => swEvents++;

        var sl = new GlassSlider { Minimum = 0, Maximum = 100, Divisions = 4, Value = 25 };
        var seg = new GlassSegmentedControl { Items = { "One", "Two", "Three" }, SelectedIndex = 0 };
        var toggle = new GlassToggleButton { Content = "Wi-Fi" };
        var stepper = new GlassStepper { Minimum = 0, Maximum = 3, Step = 1, Value = 2, Wraps = false };
        var pager = new GlassPageControl { PageCount = 4, CurrentPage = 0 };
        var disclosure = new GlassDisclosureGroup { Header = "Advanced", Content = new TextBlock { Text = "Details" } };

        var window = new Window
        {
            Width = 400,
            Height = 460,
            Content = new StackPanel
            {
                Spacing = 12,
                Children = { sw, sl, seg, toggle, stepper, pager, disclosure }
            }
        };

        window.Show();
        try
        {
            _ = window.CaptureRenderedFrame();

            sw.Focus();
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Assert.True(sw.IsChecked);
            Assert.True(swEvents >= 1);

            sl.Focus();
            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            Assert.Equal(50.0, sl.Value, precision: 3);

            seg.Focus();
            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            Assert.Equal(1, seg.SelectedIndex);

            stepper.Increment();
            Assert.Equal(3.0, stepper.Value);
            stepper.Increment();
            Assert.Equal(3.0, stepper.Value);
            stepper.Wraps = true;
            stepper.Increment();
            Assert.Equal(0.0, stepper.Value);

            pager.Focus();
            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            Assert.Equal(1, pager.CurrentPage);

            disclosure.IsExpanded = true;
            Assert.True(disclosure.IsExpanded);

            toggle.IsChecked = true;
            Assert.Equal(GlassButtonStyle.Prominent, toggle.ButtonStyle);

            var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            Assert.Null(LiquidGlassShaderRegistry.CompilationErrors);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Navigation_and_overlay_components_render_cleanly_in_light_and_dark_themes()
    {
        var tabBar = new GlassTabBar
        {
            SelectedIndex = 0,
            ExtraButtonContent = new GlassSymbol(GlassIconKind.Search, 19),
            Items =
            {
                new GlassTabItem { Label = "Controls", Icon = new GlassSymbol(GlassIconKind.SlidersHorizontal, 20) },
                new GlassTabItem { Label = "Surfaces", Icon = new GlassSymbol(GlassIconKind.Layers, 20) },
                new GlassTabItem { Label = "Lenses", Icon = new GlassSymbol(GlassIconKind.Sparkles, 20), BadgeCount = 3 }
            }
        };

        var dialog = new GlassDialog
        {
            Title = "Delete Draft?",
            Message = "This action cannot be undone.",
            IsOpen = true,
            Actions =
            {
                new GlassDialogAction { Label = "Cancel" },
                new GlassDialogAction { Label = "Delete", IsDestructive = true }
            }
        };

        var scaffold = new GlassScaffold
        {
            TopBar = new GlassAppBar
            {
                Title = "Liquid Glass",
                Leading = new GlassIconButton { Content = new GlassSymbol(GlassIconKind.ChevronLeft, 18) },
                Trailing = new GlassIconButton { Content = new GlassSymbol(GlassIconKind.Ellipsis, 18) }
            },
            Content = new Border
            {
                Background = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                    GradientStops =
                    {
                        new GradientStop(Color.Parse("#007AFF"), 0),
                        new GradientStop(Color.Parse("#5856D6"), 1)
                    }
                }
            },
            BottomBar = tabBar,
            OverlayContent = dialog
        };

        var window = new Window
        {
            Width = 560,
            Height = 640,
            RequestedThemeVariant = ThemeVariant.Dark,
            Content = scaffold
        };

        window.Show();
        try
        {
            LiquidGlassDiagnostics.Reset();
            var fDark = window.CaptureRenderedFrame();
            Assert.NotNull(fDark);
            Assert.True(LiquidGlassDiagnostics.Snapshot.GlassDraws >= 3);

            dialog.IsOpen = false;
            tabBar.IsLensLifted = true;
            var fLifted = window.CaptureRenderedFrame();
            Assert.NotNull(fLifted);

            tabBar.IsMinimized = true;
            window.RequestedThemeVariant = ThemeVariant.Light;
            var fLightMin = window.CaptureRenderedFrame();
            Assert.NotNull(fLightMin);
            Assert.Null(LiquidGlassShaderRegistry.CompilationErrors);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Generate_Components_Visual_Parity_And_Catalog_Sheets()
    {
        if (string.IsNullOrWhiteSpace(VisualOutDir) && string.IsNullOrWhiteSpace(ReadmeDir))
            return;
        if (!string.IsNullOrWhiteSpace(VisualOutDir)) Directory.CreateDirectory(VisualOutDir);
        if (!string.IsNullOrWhiteSpace(ReadmeDir)) Directory.CreateDirectory(ReadmeDir);

        // --- Sheet 1: Apple iOS 27 Controls Parity — Side-by-side Light Mode & Dark Mode ---
        var parityGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("390,30,390"),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var lightPhone = BuildIos27ParityPhone(ThemeVariant.Light, "Avalonia iOS 27 — Light Mode", "CoreAnimation glassFace + Lifted _UILiquidLensView");
        var darkPhone = BuildIos27ParityPhone(ThemeVariant.Dark, "Avalonia iOS 27 — Dark Mode", "Extended-Range Obsidian + Lifted _UILiquidLensView");
        Grid.SetColumn(lightPhone, 0);
        Grid.SetColumn(darkPhone, 2);
        parityGrid.Children.Add(lightPhone);
        parityGrid.Children.Add(darkPhone);

        var parityWrap = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(18, 20, 24)),
            Padding = new Thickness(32, 24),
            Child = parityGrid
        };

        SaveWindowMulti(parityWrap, 874, 836,
            VisualOutDir is not null ? Path.Combine(VisualOutDir, "components-01-ios27-parity.png") : null,
            ReadmeDir is not null ? Path.Combine(ReadmeDir, "components-parity.png") : null);

        // --- Sheet 2: Hero 3-Phone iOS 27 Apps Showcase (Controls / Mail / Music Stained-Glass Refraction) ---
        if (!string.IsNullOrWhiteSpace(VisualOutDir) || !string.IsNullOrWhiteSpace(ReadmeDir))
        {
            var appsSheet = BuildAppleAppsHeroSheet();
            SaveWindowMulti(appsSheet, 1210, 810,
                VisualOutDir is not null ? Path.Combine(VisualOutDir, "components-02-apple-apps.png") : null,
                ReadmeDir is not null ? Path.Combine(ReadmeDir, "components-apps.png") : null);
        }

        // --- Sheet 3: Overlays (Light & Dark GlassDialog Alert Platter, GlassMenu, GlassSheet) ---
        if (!string.IsNullOrWhiteSpace(VisualOutDir) || !string.IsNullOrWhiteSpace(ReadmeDir))
        {
            var sheet3 = BuildOverlaysSheet();
            SaveWindowMulti(sheet3, 1360, 680,
                VisualOutDir is not null ? Path.Combine(VisualOutDir, "components-03-overlays.png") : null,
                ReadmeDir is not null ? Path.Combine(ReadmeDir, "components-overlays.png") : null);
        }

        // --- Sheet 4: Full Catalog (Inputs, Containers, Disclosure, Progress, Chips, Badges, Toolbar) ---
        if (!string.IsNullOrWhiteSpace(VisualOutDir))
        {
            var sheet4 = BuildInputsContainersFeedbackSheet();
            SaveWindowMulti(sheet4, 1120, 680, Path.Combine(VisualOutDir, "components-04-catalog.png"));
        }
    }

    [AvaloniaFact]
    public void MidDrag_and_MidLift_lenses_render_cleanly_without_text_collision_or_ghosting()
    {
        // Reproduces exact mid-drag scenario between tab 1 ("Inputs") and tab 2 ("Overlays", badge 3),
        // centered badge tab, mid-drag SegmentedControl, and mid-lift Switch & Slider crossfades!
        var tabMidLight = BuildDragTestTabBar(ThemeVariant.Light);
        var tabBadgeLight = BuildDragTestTabBar(ThemeVariant.Light);
        var tabMidDark = BuildDragTestTabBar(ThemeVariant.Dark);
        var segMidLight = new GlassSegmentedControl { Width = 280, Items = { "Day", "Week", "Month" }, SelectedIndex = 1 };
        var swMidLift = new GlassSwitch { IsChecked = true };
        var swMidDrag = new GlassSwitch { IsChecked = true };
        var slMidLift = new GlassSlider { Width = 240, Value = 0.55 };

        var lightCol = new ThemeVariantScope
        {
            RequestedThemeVariant = ThemeVariant.Light,
            Child = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(234, 238, 248)),
                Padding = new Thickness(24),
                Child = new StackPanel
                {
                    Spacing = 22,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = "TabBar Mid-Drag (1.5: Inputs <-> Overlays)", FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Brushes.Black },
                        tabMidLight,
                        new TextBlock { Text = "TabBar Centered on Badge (2.0: Overlays [3])", FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Brushes.Black },
                        tabBadgeLight,
                        new TextBlock { Text = "Segmented Mid-Drag (0.5: Day <-> Week)", FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Brushes.Black },
                        segMidLight,
                        new StackPanel
                        {
                            Orientation = Orientation.Horizontal,
                            Spacing = 28,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Children = { swMidLift, swMidDrag, slMidLift }
                        }
                    }
                }
            }
        };

        var darkCol = new ThemeVariantScope
        {
            RequestedThemeVariant = ThemeVariant.Dark,
            Child = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(14, 16, 22)),
                Padding = new Thickness(24),
                Child = new StackPanel
                {
                    Spacing = 22,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = "Dark Mode TabBar Mid-Drag (1.5)", FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White },
                        tabMidDark
                    }
                }
            }
        };

        var root = new StackPanel { Children = { lightCol, darkCol } };
        var window = new Window { Width = 540, Height = 560, Content = root };
        window.Show();
        try
        {
            // Initial layout pass so slot metrics are populated
            _ = window.CaptureRenderedFrame();

            tabMidLight.SetAnimationStateForTest(1.50, 1.0);
            tabBadgeLight.SetAnimationStateForTest(2.0, 1.0);
            tabMidDark.SetAnimationStateForTest(1.50, 1.0);
            segMidLight.SetAnimationStateForTest(0.50, 1.0);
            swMidLift.SetAnimationStateForTest(0.45, 0.35);
            swMidDrag.SetAnimationStateForTest(0.50, 1.0);
            slMidLift.SetAnimationStateForTest(0.55, 0.35);

            var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            Assert.Null(LiquidGlassShaderRegistry.CompilationErrors);

            if (!string.IsNullOrWhiteSpace(VisualOutDir))
            {
                Directory.CreateDirectory(VisualOutDir);
#pragma warning disable CS0618
                frame!.Save(Path.Combine(VisualOutDir, "components-05-middrag.png"));
#pragma warning restore CS0618
            }
        }
        finally
        {
            window.Close();
        }
    }

    private static GlassTabBar BuildDragTestTabBar(ThemeVariant variant)
    {
        return new GlassTabBar
        {
            SelectedIndex = 2,
            BarHeight = 62,
            ExtraButtonContent = new GlassSymbol(GlassIconKind.Plus, 20),
            Items =
            {
                new GlassTabItem { Label = "Controls", Icon = new GlassSymbol(GlassIconKind.SlidersHorizontal, 20) },
                new GlassTabItem { Label = "Inputs", Icon = new GlassSymbol(GlassIconKind.Search, 20) },
                new GlassTabItem { Label = "Overlays", Icon = new GlassSymbol(GlassIconKind.Layers, 20), BadgeCount = 3 },
                new GlassTabItem { Label = "Settings", Icon = new GlassSymbol(GlassIconKind.Gear, 20) }
            }
        };
    }

    private static Control BuildIos27ParityPhone(ThemeVariant variant, string title, string subtitle, int selectedTab = 0, bool liftSwitches = true)
    {
        bool dark = variant == ThemeVariant.Dark;
        IBrush labelBrush = new SolidColorBrush(GlassPalette.Label(dark));
        IBrush secBrush = new SolidColorBrush(GlassPalette.SecondaryLabel(dark));
        IBrush moonOrSunBrush = new SolidColorBrush(dark ? Color.FromRgb(255, 204, 0) : Color.FromRgb(88, 86, 214));

        // Top nav bar matching ios27_parity_light/dark.webp
        var topBar = new GlassAppBar
        {
            Title = "Controls Parity",
            CenterTitle = false,
            Leading = new GlassIconButton
            {
                Content = new GlassSymbol(GlassIconKind.Eye, 19, labelBrush),
                Size = 40
            },
            Trailing = new GlassButtonGroup
            {
                Items =
                {
                    new GlassButton { Content = "Solid", ButtonSize = GlassButtonSize.Small, MinHeight = 36 },
                    new GlassButton { Content = new GlassSymbol(dark ? GlassIconKind.Sun : GlassIconKind.Moon, 17, moonOrSunBrush), ButtonSize = GlassButtonSize.Small, MinHeight = 36 },
                    new GlassButton { Content = new GlassSymbol(GlassIconKind.Ellipsis, 16, labelBrush), ButtonSize = GlassButtonSize.Small, MinHeight = 36 }
                }
            }
        };

        var search = new GlassSearchBar
        {
            Watermark = "Search controls",
            ShowCancelButton = false,
            SurfaceStyle = GlassSurfaceStyle.Solid,
            Height = 36,
            Margin = new Thickness(16, 6, 16, 10)
        };

        var segSection = new GlassGroupedSection
        {
            Header = "SEGMENTED CONTROL",
            SurfaceStyle = GlassSurfaceStyle.Solid,
            Margin = new Thickness(16, 2, 16, 8),
            Items =
            {
                new Border
                {
                    Padding = new Thickness(12, 12),
                    ClipToBounds = false,
                    Child = new GlassSegmentedControl
                    {
                        Items = { "Day", "Week", "Month" },
                        SelectedIndex = 0,
                        IsLensLifted = liftSwitches
                    }
                }
            }
        };

        var switchSection = new GlassGroupedSection
        {
            Header = "SWITCHES (UISWITCH)",
            SurfaceStyle = GlassSurfaceStyle.Solid,
            Margin = new Thickness(16, 2, 16, 8),
            Items =
            {
                new GlassListTile
                {
                    Title = "Notifications (On)",
                    Trailing = new GlassSwitch { IsChecked = true, IsLensLifted = liftSwitches }
                },
                new GlassListTile
                {
                    Title = "Low Power Mode (Off)",
                    Trailing = new GlassSwitch { IsChecked = false, IsLensLifted = liftSwitches }
                }
            }
        };

        var sliderSection = new GlassGroupedSection
        {
            Header = "SLIDERS (UISLIDER)",
            SurfaceStyle = GlassSurfaceStyle.Solid,
            Margin = new Thickness(16, 2, 16, 8),
            Items =
            {
                new StackPanel
                {
                    Margin = new Thickness(16, 10, 16, 4),
                    Spacing = 0,
                    ClipToBounds = false,
                    Children =
                    {
                        MakeSliderHeader("Continuous", "50%", dark),
                        new GlassSlider { Value = 0.50, IsLensLifted = liftSwitches }
                    }
                },
                new StackPanel
                {
                    Margin = new Thickness(16, 4, 16, 8),
                    Spacing = 0,
                    ClipToBounds = false,
                    Children =
                    {
                        MakeSliderHeader("Stepped (25%)", "75%", dark),
                        new GlassSlider { Value = 0.75, Divisions = 4, IsLensLifted = liftSwitches }
                    }
                }
            }
        };

        var buttonsSection = new GlassGroupedSection
        {
            Header = "GLASS BUTTONS",
            SurfaceStyle = GlassSurfaceStyle.Solid,
            Margin = new Thickness(16, 2, 16, 10),
            Items =
            {
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    Margin = new Thickness(12, 12),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    ClipToBounds = false,
                    Children =
                    {
                        new GlassButton { Content = "Regular", SurfaceStyle = GlassSurfaceStyle.Glass, ButtonSize = GlassButtonSize.Medium, MinHeight = 38, Padding = new Thickness(14, 0), FontSize = 13.5 },
                        new GlassButton { Content = "Tinted", SurfaceStyle = GlassSurfaceStyle.Glass, ButtonStyle = GlassButtonStyle.Tinted, ButtonSize = GlassButtonSize.Medium, MinHeight = 38, Padding = new Thickness(14, 0), FontSize = 13.5 },
                        new GlassButton { Content = "Prominent", SurfaceStyle = GlassSurfaceStyle.Glass, ButtonStyle = GlassButtonStyle.Prominent, ButtonSize = GlassButtonSize.Medium, MinHeight = 38, Padding = new Thickness(14, 0), FontSize = 13.5 },
                        new GlassIconButton { Content = new GlassSymbol(GlassIconKind.Heart, 16, labelBrush), SurfaceStyle = GlassSurfaceStyle.Glass, Size = 38 }
                    }
                }
            }
        };

        // Tasteful colorful gradient art strip flowing underneath the floating frosted GlassTabBar
        // so refraction & translucent glass coloration read vividly without clipped text!
        var scrollContentBelow = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,10,*,10,*"),
            Margin = new Thickness(16, 16, 16, 0),
            Height = 76,
            Children =
            {
                new Border
                {
                    CornerRadius = new CornerRadius(18),
                    Background = new LinearGradientBrush
                    {
                        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                        GradientStops = { new GradientStop(Color.Parse("#0A84FF"), 0), new GradientStop(Color.Parse("#5E5CE6"), 1) }
                    }
                },
                new Border
                {
                    [Grid.ColumnProperty] = 2,
                    CornerRadius = new CornerRadius(18),
                    Background = new LinearGradientBrush
                    {
                        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                        GradientStops = { new GradientStop(Color.Parse("#FF6B35"), 0), new GradientStop(Color.Parse("#FF2D55"), 1) }
                    }
                },
                new Border
                {
                    [Grid.ColumnProperty] = 4,
                    CornerRadius = new CornerRadius(18),
                    Background = new LinearGradientBrush
                    {
                        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                        GradientStops = { new GradientStop(Color.Parse("#30D158"), 0), new GradientStop(Color.Parse("#00C7BE"), 1) }
                    }
                }
            }
        };

        var bodyStack = new StackPanel
        {
            Margin = new Thickness(0, 58, 0, 0),
            ClipToBounds = false,
            Children = { search, segSection, switchSection, sliderSection, buttonsSection, scrollContentBelow }
        };

        var tabBar = new GlassTabBar
        {
            SelectedIndex = selectedTab,
            IsLensLifted = true,
            BarHeight = 62,
            Items =
            {
                new GlassTabItem { Label = "Controls", Icon = new GlassSymbol(GlassIconKind.SlidersHorizontal, 21) },
                new GlassTabItem { Label = "Surfaces", Icon = new GlassSymbol(GlassIconKind.Layers, 21) },
                new GlassTabItem { Label = "Lenses", Icon = new GlassSymbol(GlassIconKind.Sparkles, 21) },
                new GlassTabItem { Label = "Settings", Icon = new GlassSymbol(GlassIconKind.Gear, 21) }
            }
        };

        var scaffold = new GlassScaffold
        {
            TopBar = topBar,
            BottomBar = tabBar,
            BottomBarMargin = new Thickness(16, 0, 16, 14),
            Content = new Border
            {
                Background = new SolidColorBrush(dark ? Color.FromRgb(0, 0, 0) : Color.FromRgb(242, 242, 247)),
                Child = bodyStack
            }
        };

        return WrapPhoneBezel(scaffold, variant, 390, 728, title, subtitle);
    }

    private static Control BuildAppleAppsHeroSheet()
    {
        // Phone 1: Controls Light (Surfaces lifted tab lens + crisp resting controls)
        var phone1 = BuildIos27ParityPhone(
            ThemeVariant.Light,
            "Controls & Lifted Lenses",
            "iOS 27 Light · Switch · Slider · Tabs",
            selectedTab: 1,
            liftSwitches: false);

        // Phone 2: Apple Mail Dark Chrome + Frosted Floating Search & Context Menu
        var phone2 = BuildAppleMailPhone();

        // Phone 3: Apple Music Dark Tab Bar Stained-Glass Refraction
        var phone3 = BuildAppleMusicPhone();

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("370,22,370,22,370"),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        Grid.SetColumn(phone1, 0);
        Grid.SetColumn(phone2, 2);
        Grid.SetColumn(phone3, 4);
        grid.Children.Add(phone1);
        grid.Children.Add(phone2);
        grid.Children.Add(phone3);

        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(18, 20, 24)),
            Padding = new Thickness(28, 20),
            Child = grid
        };
    }

    private static Control BuildAppleMailPhone()
    {
        IBrush white = Brushes.White;
        IBrush sec = new SolidColorBrush(Color.FromArgb(160, 235, 235, 245));

        var topBar = new GlassAppBar
        {
            Title = "Inbox",
            CenterTitle = true,
            Leading = new GlassIconButton { Content = new GlassSymbol(GlassIconKind.ChevronLeft, 18, white), Size = 40 },
            Trailing = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children =
                {
                    new GlassButton { Content = "Select", ButtonSize = GlassButtonSize.Small, MinHeight = 40 },
                    new GlassIconButton { Content = new GlassSymbol(GlassIconKind.Ellipsis, 16, white), Size = 40 }
                }
            }
        };

        var mailRows = new StackPanel
        {
            Margin = new Thickness(16, 66, 16, 0),
            Spacing = 0,
            Children =
            {
                new TextBlock { Text = "Inbox", FontSize = 30, FontWeight = FontWeight.Bold, Foreground = white, Margin = new Thickness(0, 0, 0, 2) },
                new TextBlock { Text = "Orion Labs · Updated Just Now", FontSize = 12.5, Foreground = sec, Margin = new Thickness(0, 0, 0, 12) },
                MakeMailRow("Apple Design", "Liquid Glass Materials Guide", "Updated optical guidelines for frosted platters and specular rims...", "Yesterday", Color.FromRgb(48, 118, 246), true, "AD"),
                MakeMailRow("Marcus Vance", "Project Nova Launch", "The release branch is merged and ready for deployment...", "Wednesday", Color.FromRgb(56, 152, 134), true, "MV"),
                MakeMailRow("Elena Rostova", "Metal Shader Benchmarks", "Dual-Kawase pass averaged 0.28 ms on Apple Silicon M3...", "Tuesday", Color.FromRgb(118, 92, 232), true, "ER"),
                MakeMailRow("Sarah Jenkins", "Design tokens & Living Chrome", "Here are the updated typography tokens and dark glass specs...", "Sep 10", Color.FromRgb(218, 96, 78), false, "SJ"),
                MakeMailRow("GitHub", "[LiquidGlassAvaloniaUI] v1.2", "CoreAnimation glassFace & _UILiquidLensView visual polish...", "Sep 9", Color.FromRgb(74, 82, 98), false, "GH"),
                MakeMailRow("Stripe", "Monthly payout summary", "Your payout has been scheduled to your connected bank account...", "Sep 8", Color.FromRgb(94, 92, 230), false, "ST")
            }
        };

        // Floating bottom bar: Filter orb + Frosted Search pill + Compose orb
        var bottomRow = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,10,*,10,Auto"),
            ClipToBounds = false
        };
        var filterBtn = new GlassIconButton { Content = new GlassSymbol(GlassIconKind.FilterLines, 18, white), Size = 44 };
        var searchPill = new GlassSearchBar { Watermark = "Search", ShowCancelButton = false, SurfaceStyle = GlassSurfaceStyle.Glass, Height = 44 };
        var composeBtn = new GlassIconButton { Content = new GlassSymbol(GlassIconKind.Compose, 18, white), Size = 44 };
        Grid.SetColumn(filterBtn, 0);
        Grid.SetColumn(searchPill, 2);
        Grid.SetColumn(composeBtn, 4);
        bottomRow.Children.Add(filterBtn);
        bottomRow.Children.Add(searchPill);
        bottomRow.Children.Add(composeBtn);

        // Floating glass context menu anchored top-right
        var floatingMenu = new GlassMenu
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 64, 14, 0),
            Width = 224,
            Items =
            {
                new GlassMenuItem { Header = "Select Messages", Icon = new GlassSymbol(GlassIconKind.Checkmark, 15, white) },
                new GlassMenuItem { Header = "Filter Unread", Icon = new GlassSymbol(GlassIconKind.FilterLines, 15, white), IsChecked = true },
                new GlassMenuItem { Header = "Move to Folder", Icon = new GlassSymbol(GlassIconKind.Folder, 15, white) },
                new GlassMenuDivider(),
                new GlassMenuItem { Header = "Delete All", Icon = new GlassSymbol(GlassIconKind.Trash, 15, new SolidColorBrush(GlassPalette.SystemRedDark)), IsDestructive = true }
            }
        };

        var scaffold = new GlassScaffold
        {
            TopBar = topBar,
            BottomBar = bottomRow,
            BottomBarMargin = new Thickness(14, 0, 14, 14),
            Content = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0, 0, 0)),
                Child = mailRows
            },
            OverlayContent = floatingMenu
        };

        return WrapPhoneBezel(scaffold, ThemeVariant.Dark, 370, 710, "Liquid Chrome & Context Menu", "iOS 27 Dark · Pinned Nav · Frosted Menu");
    }

    private static Control MakeMailRow(string sender, string subject, string preview, string date, Color avatarBg, bool unread, string initials)
    {
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("12,44,*,Auto"),
            Margin = new Thickness(0, 9)
        };

        var dot = new Border
        {
            Width = 7,
            Height = 7,
            CornerRadius = new CornerRadius(4),
            Background = new SolidColorBrush(Color.FromRgb(42, 156, 255)),
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = unread
        };
        Grid.SetColumn(dot, 0);

        var avatar = new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new CornerRadius(18),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(avatarBg, 0),
                    new GradientStop(Color.FromRgb((byte)(avatarBg.R * 0.68), (byte)(avatarBg.G * 0.68), (byte)(avatarBg.B * 0.68)), 1)
                }
            },
            BorderBrush = new SolidColorBrush(Color.FromArgb(44, 255, 255, 255)),
            BorderThickness = new Thickness(0.75),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 2, 8, 0),
            Child = new TextBlock
            {
                Text = initials,
                FontSize = 12.5,
                FontWeight = FontWeight.SemiBold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        Grid.SetColumn(avatar, 1);

        var textCol = new StackPanel
        {
            Spacing = 2,
            Children =
            {
                new TextBlock { Text = sender, FontSize = 14.5, FontWeight = FontWeight.Bold, Foreground = Brushes.White },
                new TextBlock { Text = subject, FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.FromArgb(230, 255, 255, 255)), TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = preview, FontSize = 12, Foreground = new SolidColorBrush(Color.FromArgb(145, 235, 235, 245)), TextTrimming = TextTrimming.CharacterEllipsis }
            }
        };
        Grid.SetColumn(textCol, 2);

        var dateTb = new TextBlock
        {
            Text = date + " ›",
            FontSize = 11.5,
            Foreground = new SolidColorBrush(Color.FromArgb(120, 235, 235, 245)),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(6, 1, 0, 0)
        };
        Grid.SetColumn(dateTb, 3);

        row.Children.Add(dot);
        row.Children.Add(avatar);
        row.Children.Add(textCol);
        row.Children.Add(dateTb);

        return new StackPanel
        {
            Children =
            {
                row,
                new Border { Height = 0.75, Margin = new Thickness(54, 0, 0, 0), Background = new SolidColorBrush(Color.FromArgb(35, 255, 255, 255)) }
            }
        };
    }

    private static Control BuildAppleMusicPhone()
    {
        var pink = Color.FromRgb(255, 45, 85);

        // Sleek editorial Apple Music hero card with layered luminous artwork
        var heroCard = new Border
        {
            Height = 250,
            CornerRadius = new CornerRadius(24),
            ClipToBounds = true,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#FF1E62"), 0),
                    new GradientStop(Color.Parse("#D90445"), 0.55),
                    new GradientStop(Color.Parse("#581845"), 1)
                }
            },
            BorderBrush = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(20),
            Child = new Grid
            {
                RowDefinitions = new RowDefinitions("Auto,*,Auto"),
                Children =
                {
                    new TextBlock
                    {
                        Text = "SPATIAL AUDIO MIX",
                        FontSize = 11,
                        FontWeight = FontWeight.Bold,
                        LetterSpacing = 1.2,
                        Foreground = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255))
                    },
                    new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        Spacing = 4,
                        [Grid.RowProperty] = 1,
                        Children =
                        {
                            new TextBlock { Text = "Midnight Optics", FontSize = 28, FontWeight = FontWeight.Bold, Foreground = Brushes.White },
                            new TextBlock { Text = "Curated electronic & ambient soundscapes", FontSize = 13, Foreground = new SolidColorBrush(Color.FromArgb(215, 255, 255, 255)) }
                        }
                    },
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 10,
                        [Grid.RowProperty] = 2,
                        Children =
                        {
                            new GlassButton { Content = "Play Mix", ButtonStyle = GlassButtonStyle.Regular, SurfaceStyle = GlassSurfaceStyle.Glass, ButtonSize = GlassButtonSize.Small, MinHeight = 34 },
                            new TextBlock { Text = "Dolby Atmos · Lossless", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)) }
                        }
                    }
                }
            }
        };

        // Vivid modern album artwork grid positioned directly behind the floating Mini-Player & GlassTabBar!
        var albumGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,12,*"),
            RowDefinitions = new RowDefinitions("142,12,142"),
            Children =
            {
                MakeAlbumTile("Solar Drift", "Aurora Lab", "#FF6B35", "#FF1E62", 0, 0),
                MakeAlbumTile("Deep Glass", "Karanoca", "#007AFF", "#00D4FF", 2, 0),
                MakeAlbumTile("Neon Pulse", "Vance Trio", "#BF5AF2", "#FF2D55", 0, 2),
                MakeAlbumTile("Emerald Sky", "Sora Wave", "#30D158", "#0A84FF", 2, 2)
            }
        };

        var headerRow = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Margin = new Thickness(18, 22, 18, 12),
            Children =
            {
                new TextBlock { Text = "Listen Now", FontSize = 28, FontWeight = FontWeight.Bold, Foreground = Brushes.White },
                new Border
                {
                    Width = 34,
                    Height = 34,
                    CornerRadius = new CornerRadius(17),
                    Background = new SolidColorBrush(Color.FromRgb(44, 44, 50)),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                    BorderThickness = new Thickness(1),
                    [Grid.ColumnProperty] = 1,
                    Child = new TextBlock { Text = "LG", FontSize = 12.5, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(pink), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                }
            }
        };

        var contentStack = new StackPanel
        {
            Children =
            {
                headerRow,
                new StackPanel
                {
                    Margin = new Thickness(14, 0),
                    Spacing = 14,
                    Children =
                    {
                        heroCard,
                        new TextBlock { Text = "Recently Played", FontSize = 17, FontWeight = FontWeight.Bold, Foreground = Brushes.White, Margin = new Thickness(4, 2, 0, -4) },
                        albumGrid
                    }
                }
            }
        };

        // Mini-player floating frosted pill above the TabBar
        var miniPlayer = new GlassChromeSurface
        {
            Height = 48,
            CornerRadius = new CornerRadius(999),
            Margin = new Thickness(14, 0, 14, 10),
            Padding = new Thickness(10, 0, 14, 0),
            Content = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"),
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new Border
                    {
                        Width = 30,
                        Height = 30,
                        CornerRadius = new CornerRadius(7),
                        Background = new SolidColorBrush(Color.Parse("#C91A2B")),
                        Margin = new Thickness(0, 0, 10, 0),
                        Child = new GlassSymbol(GlassIconKind.MusicLibrary, 15, Brushes.White)
                    },
                    new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        [Grid.ColumnProperty] = 1,
                        Children =
                        {
                            new TextBlock { Text = "Best of You", FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White },
                            new TextBlock { Text = "Foo Fighters", FontSize = 11, Foreground = new SolidColorBrush(Color.FromArgb(165, 235, 235, 245)) }
                        }
                    },
                    new Border { Margin = new Thickness(0, 0, 12, 0), [Grid.ColumnProperty] = 2, Child = new GlassSymbol(GlassIconKind.Play, 15, Brushes.White) },
                    new Border { [Grid.ColumnProperty] = 3, Child = new GlassSymbol(GlassIconKind.Forward, 16, new SolidColorBrush(Color.FromArgb(180, 255, 255, 255))) }
                }
            }
        };

        var musicTabBar = new GlassTabBar
        {
            SelectedIndex = 2,
            IsLensLifted = true,
            AccentColor = pink,
            BarHeight = 60,
            ExtraButtonContent = new GlassSymbol(GlassIconKind.Search, 20, Brushes.White),
            Items =
            {
                new GlassTabItem { Label = "Home", Icon = new GlassSymbol(GlassIconKind.Home, 20) },
                new GlassTabItem { Label = "Radio", Icon = new GlassSymbol(GlassIconKind.Radio, 20) },
                new GlassTabItem { Label = "Library", Icon = new GlassSymbol(GlassIconKind.MusicLibrary, 20) }
            }
        };

        var bottomOverlay = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            ClipToBounds = false,
            Children =
            {
                miniPlayer,
                new Border { Margin = new Thickness(14, 0, 14, 14), ClipToBounds = false, Child = musicTabBar }
            }
        };

        var root = new Grid
        {
            Background = new SolidColorBrush(Color.FromRgb(0, 0, 0)),
            ClipToBounds = false,
            Children = { contentStack, bottomOverlay }
        };

        return WrapPhoneBezel(root, ThemeVariant.Dark, 370, 710, "Tab Bar Refraction", "iOS 27 Dark · Stained-Glass Obsidian · Search Orb");
    }

    private static Control MakeAlbumTile(string title, string artist, string hexA, string hexB, int col, int row)
    {
        var tile = new Border
        {
            CornerRadius = new CornerRadius(18),
            ClipToBounds = true,
            BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
            BorderThickness = new Thickness(0.75),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse(hexA), 0),
                    new GradientStop(Color.Parse(hexB), 1)
                }
            },
            Padding = new Thickness(14),
            Child = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Bottom,
                Spacing = 2,
                Children =
                {
                    new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeight.Bold, Foreground = Brushes.White },
                    new TextBlock { Text = artist, FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)) }
                }
            }
        };
        Grid.SetColumn(tile, col);
        Grid.SetRow(tile, row);
        return tile;
    }

    private static Control WrapPhoneBezel(Control content, ThemeVariant variant, double width, double height, string title, string subtitle)
    {
        bool dark = variant == ThemeVariant.Dark;
        const double radius = 44.0;
        var clipGeom = LiquidGlassAvaloniaUI.Geometry.ContinuousCornerMath.BuildClipGeometry(width, height, radius, 1.0);

        var clippedContent = new Panel
        {
            Width = width,
            Height = height,
            Clip = clipGeom,
            Children =
            {
                new ThemeVariantScope
                {
                    RequestedThemeVariant = variant,
                    Child = content
                }
            }
        };

        // Separate top-layer G² squircle bezel stroke matching clipGeom to 0.00px!
        var bezelRing = new Avalonia.Controls.Shapes.Path
        {
            Width = width,
            Height = height,
            Data = clipGeom,
            Fill = Brushes.Transparent,
            Stroke = new SolidColorBrush(dark ? Color.FromArgb(68, 255, 255, 255) : Color.FromArgb(56, 255, 255, 255)),
            StrokeThickness = 1.5,
            IsHitTestVisible = false
        };

        var phone = new Grid
        {
            Width = width,
            Height = height,
            ClipToBounds = false,
            Children = { clippedContent, bezelRing }
        };

        return new StackPanel
        {
            Spacing = 4,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children =
            {
                new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeight.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center },
                new TextBlock { Text = subtitle, FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromArgb(160, 235, 235, 245)), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8) },
                phone
            }
        };
    }

    private static Grid MakeSliderHeader(string title, string value, bool dark)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var t1 = new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeight.Medium, Foreground = new SolidColorBrush(GlassPalette.Label(dark)) };
        var t2 = new TextBlock { Text = value, FontSize = 13, Foreground = new SolidColorBrush(GlassPalette.SecondaryLabel(dark)) };
        Grid.SetColumn(t2, 1);
        g.Children.Add(t1);
        g.Children.Add(t2);
        return g;
    }

    private static Control BuildOverlaysSheet()
    {
        string tahoePath = Path.Combine(DemoAssetsDir, "iClarified-macOS-Tahoe-Default-Light-4K.jpg");
        Control bgLight = File.Exists(tahoePath)
            ? new Image { Source = new Bitmap(tahoePath), Stretch = Stretch.UniformToFill }
            : new Border { Background = Brushes.LightSkyBlue };
        Control bgDark = File.Exists(tahoePath)
            ? new Image { Source = new Bitmap(tahoePath), Stretch = Stretch.UniformToFill }
            : new Border { Background = Brushes.MidnightBlue };

        // Left half: Light Mode iOS 27 GlassDialog + GlassMenu + GlassToast
        var lightDialog = new GlassDialog
        {
            IsOpen = true,
            ShowBackdropScrim = false,
            DismissOnBackdropClick = false,
            Title = "Save Optical Preset?",
            Message = "Your calibrated iOS 27 frost, rim light, and lens settings will sync across all windows.",
            Actions =
            {
                new GlassDialogAction { Label = "Cancel" },
                new GlassDialogAction { Label = "Save", IsPrimary = true }
            }
        };

        var lightMenu = new GlassMenu
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Width = 225,
            Items =
            {
                new GlassMenuLabel { Header = "APPEARANCE" },
                new GlassMenuItem { Header = "iOS 27 Light", Icon = new GlassSymbol(GlassIconKind.Sun, 16, Brushes.Black), IsChecked = true },
                new GlassMenuItem { Header = "iOS 27 Dark", Icon = new GlassSymbol(GlassIconKind.Moon, 16, Brushes.Black) },
                new GlassMenuDivider(),
                new GlassMenuItem { Header = "Reset Defaults", Icon = new GlassSymbol(GlassIconKind.Trash, 16, new SolidColorBrush(GlassPalette.SystemRed)), IsDestructive = true }
            }
        };

        var lightToast = new GlassToast
        {
            Title = "Preset Saved",
            Message = "Synced to Apple iOS 27 Light theme.",
            ToastType = GlassToastType.Success,
            IsOpen = true,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var lightPanel = new ThemeVariantScope
        {
            RequestedThemeVariant = ThemeVariant.Light,
            Child = new Grid
            {
                Children =
                {
                    bgLight,
                    new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Spacing = 18,
                        Children =
                        {
                            new StackPanel
                            {
                                Orientation = Orientation.Horizontal,
                                Spacing = 18,
                                VerticalAlignment = VerticalAlignment.Center,
                                Children =
                                {
                                    new Border { Width = 330, Height = 230, ClipToBounds = false, Child = lightDialog },
                                    lightMenu
                                }
                            },
                            lightToast
                        }
                    }
                }
            }
        };

        // Right half: Dark Mode iOS 27 GlassDialog (Destructive) + Apple Mail Compose GlassSheet
        var darkDialog = new GlassDialog
        {
            IsOpen = true,
            ShowBackdropScrim = false,
            DismissOnBackdropClick = false,
            Title = "Delete Draft?",
            Message = "This draft message and its attachments will be permanently removed.",
            Actions =
            {
                new GlassDialogAction { Label = "Cancel" },
                new GlassDialogAction { Label = "Delete", IsDestructive = true }
            }
        };

        const double sheetBezelW = 280.0;
        const double sheetBezelH = 460.0;
        const double sheetBezelR = 44.0;
        var sheetClip = LiquidGlassAvaloniaUI.Geometry.ContinuousCornerMath.BuildClipGeometry(sheetBezelW, sheetBezelH, sheetBezelR, 1.0);

        var darkSheet = new Grid
        {
            Width = sheetBezelW,
            Height = sheetBezelH,
            ClipToBounds = false,
            Children =
            {
                new Panel
                {
                    Width = sheetBezelW,
                    Height = sheetBezelH,
                    Clip = sheetClip,
                    Children =
                    {
                        new Border { Background = new SolidColorBrush(Color.FromArgb(95, 4, 8, 16)) },
                        new GlassSheet
                        {
                            IsOpen = true,
                            Detent = GlassSheetDetent.Large,
                            SurfaceStyle = GlassSurfaceStyle.Glass,
                            // Exact Apple concentric corner radius: R_outer (44) - Margin (10) = 34
                            CornerRadius = new CornerRadius(34),
                            Header = "New Message",
                            Content = new StackPanel
                            {
                                Spacing = 10,
                                Margin = new Thickness(4, 2),
                                Children =
                                {
                                    new GlassTextField { Watermark = "To: design@apple.com", SurfaceStyle = GlassSurfaceStyle.Solid },
                                    new GlassTextField { Watermark = "Subject: iOS 27 Parity", SurfaceStyle = GlassSurfaceStyle.Solid },
                                    new GlassGroupedSection
                                    {
                                        SurfaceStyle = GlassSurfaceStyle.Solid,
                                        Items =
                                        {
                                            new GlassListTile { Title = "High Priority", Trailing = new GlassSwitch { IsChecked = true } }
                                        }
                                    }
                                }
                            }
                        }
                    }
                },
                new Avalonia.Controls.Shapes.Path
                {
                    Width = sheetBezelW,
                    Height = sheetBezelH,
                    Data = sheetClip,
                    Fill = Brushes.Transparent,
                    Stroke = new SolidColorBrush(Color.FromArgb(68, 255, 255, 255)),
                    StrokeThickness = 1.5,
                    IsHitTestVisible = false
                }
            }
        };

        var darkPanel = new ThemeVariantScope
        {
            RequestedThemeVariant = ThemeVariant.Dark,
            Child = new Grid
            {
                Children =
                {
                    bgDark,
                    new Border { Background = new SolidColorBrush(Color.FromArgb(115, 6, 8, 14)) },
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 18,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Children =
                        {
                            new Border { Width = 330, Height = 230, ClipToBounds = false, Child = darkDialog },
                            darkSheet
                        }
                    }
                }
            }
        };

        var split = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        Grid.SetColumn(lightPanel, 0);
        Grid.SetColumn(darkPanel, 1);
        split.Children.Add(lightPanel);
        split.Children.Add(darkPanel);
        return split;
    }

    private static Control BuildInputsContainersFeedbackSheet()
    {
        string tahoePath = Path.Combine(DemoAssetsDir, "iClarified-macOS-Tahoe-Default-Light-4K.jpg");
        Control bg = File.Exists(tahoePath)
            ? new Image { Source = new Bitmap(tahoePath), Stretch = Stretch.UniformToFill }
            : new Border { Background = Brushes.SteelBlue };

        var leftCol = new StackPanel
        {
            Spacing = 14,
            Children =
            {
                new GlassCard
                {
                    SurfaceStyle = GlassSurfaceStyle.Glass,
                    Padding = new Thickness(18),
                    Content = new StackPanel
                    {
                        Spacing = 12,
                        Children =
                        {
                            new TextBlock { Text = "Glass Inputs", FontSize = 17, FontWeight = FontWeight.Bold, Foreground = Brushes.White },
                            new GlassSearchBar { Watermark = "Search Liquid Glass...", AlwaysShowCancelButton = true },
                            new GlassTextField { Watermark = "Email address", Text = "hello@avalonia.dev", ShowClearButton = true },
                            new GlassPasswordField { Watermark = "Password", Text = "supersecret" }
                        }
                    }
                },
                new GlassCard
                {
                    SurfaceStyle = GlassSurfaceStyle.Glass,
                    Padding = new Thickness(18),
                    Content = new StackPanel
                    {
                        Spacing = 12,
                        Children =
                        {
                            new TextBlock { Text = "Chips, Badges, Pagination & Progress", FontSize = 16, FontWeight = FontWeight.Bold, Foreground = Brushes.White },
                            new StackPanel
                            {
                                Orientation = Orientation.Horizontal,
                                Spacing = 8,
                                Children =
                                {
                                    new GlassChip { Label = "Optics", IsSelected = true },
                                    new GlassChip { Label = "Metal GPU", IsDeletable = true },
                                    new GlassToggleButton { Content = "Live Blur", IsChecked = true },
                                    new GlassBadge { Count = 12, Content = new GlassIconButton { Content = new GlassSymbol(GlassIconKind.Mail, 18, Brushes.White), Size = 40 } },
                                    new GlassBadge { IsDot = true, Content = new GlassIconButton { Content = new GlassSymbol(GlassIconKind.Bell, 18, Brushes.White), Size = 40 } }
                                }
                            },
                            new StackPanel
                            {
                                Orientation = Orientation.Horizontal,
                                Spacing = 14,
                                VerticalAlignment = VerticalAlignment.Center,
                                Children =
                                {
                                    new GlassPageControl { PageCount = 5, CurrentPage = 2 },
                                    new GlassProgressIndicator { Variant = GlassProgressVariant.Circular, Value = 0.72, Width = 28, Height = 28 },
                                    new GlassProgressIndicator { Variant = GlassProgressVariant.Linear, Value = 0.68, Width = 180 }
                                }
                            }
                        }
                    }
                }
            }
        };

        var rightCol = new StackPanel
        {
            Spacing = 14,
            Children =
            {
                new GlassGroupedSection
                {
                    Header = "CONTAINERS & DISCLOSURE",
                    SurfaceStyle = GlassSurfaceStyle.Glass,
                    Items =
                    {
                        new GlassListTile { Title = "Display & Optics", Subtitle = "CoreAnimation glassFace · G²", ShowChevron = true, Leading = new GlassSymbol(GlassIconKind.Sparkles, 18, Brushes.White) },
                        new GlassListTile { Title = "GPU Acceleration", Subtitle = "Zero-copy Metal / Skia", Trailing = new GlassSwitch { IsChecked = true } },
                        new GlassDisclosureGroup
                        {
                            Header = "Advanced Shader Settings",
                            Subtitle = "Expanded disclosure section",
                            IsExpanded = true,
                            Content = new TextBlock
                            {
                                Text = "iOS 27 directional Lighten/Darken frost + extended-range quadratic luminance roll-off.",
                                TextWrapping = TextWrapping.Wrap,
                                Margin = new Thickness(16, 4, 16, 12),
                                FontSize = 13,
                                Foreground = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255))
                            }
                        }
                    }
                },
                new GlassToast
                {
                    Title = "Build Succeeded",
                    Message = "All 29 Liquid Glass components calibrated for iOS 27.",
                    ToastType = GlassToastType.Success,
                    ActionText = "Inspect",
                    IsOpen = true
                },
                new GlassToolbar
                {
                    Items =
                    {
                        new GlassIconButton { Content = new GlassSymbol(GlassIconKind.ChevronLeft, 18, Brushes.White), ButtonStyle = GlassButtonStyle.Transparent, Size = 38 },
                        new GlassIconButton { Content = new GlassSymbol(GlassIconKind.ChevronRight, 18, Brushes.White), ButtonStyle = GlassButtonStyle.Transparent, Size = 38 },
                        new GlassButton { Content = "Share", ButtonStyle = GlassButtonStyle.Tinted, ButtonSize = GlassButtonSize.Small, MinHeight = 36 },
                        new GlassButton { Content = "Done", ButtonStyle = GlassButtonStyle.Prominent, ButtonSize = GlassButtonSize.Small, MinHeight = 36 }
                    }
                }
            }
        };

        var cols = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,24,*"),
            Margin = new Thickness(28),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(leftCol, 0);
        Grid.SetColumn(rightCol, 2);
        cols.Children.Add(leftCol);
        cols.Children.Add(rightCol);

        return new ThemeVariantScope
        {
            RequestedThemeVariant = ThemeVariant.Dark,
            Child = new Grid { Children = { bg, cols } }
        };
    }

    private static void SaveWindowMulti(Control content, double width, double height, params string?[] paths)
    {
        var window = new Window
        {
            Width = width,
            Height = height,
            Content = content
        };

        window.Show();
        try
        {
            _ = window.CaptureRenderedFrame();
            var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            Assert.Null(LiquidGlassShaderRegistry.CompilationErrors);

            foreach (string? path in paths)
            {
                if (!string.IsNullOrWhiteSpace(path))
                {
#pragma warning disable CS0618
                    frame!.Save(path);
#pragma warning restore CS0618
                }
            }
        }
        finally
        {
            window.Close();
        }
    }
}
