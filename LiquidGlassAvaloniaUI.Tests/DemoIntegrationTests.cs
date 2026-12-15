using System;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using LiquidGlassAvaloniaUI.Demo.ViewModels;
using LiquidGlassAvaloniaUI.Demo.Views;
using LiquidGlassAvaloniaUI.Rendering;
using Xunit;

namespace LiquidGlassAvaloniaUI.Tests;

public class DemoIntegrationTests
{
    [AvaloniaFact]
    public void Demo_MainView_renders_all_tabs_backdrops_and_presets_without_error()
    {
        var vm = new StudioViewModel();
        var view = new MainView { DataContext = vm };
        var window = new Window
        {
            Width = 1280,
            Height = 800,
            Content = view
        };

        string? visualDir = Environment.GetEnvironmentVariable("LIQUIDGLASS_VISUAL_OUT_DIR");
        string? readmeDir = Environment.GetEnvironmentVariable("LIQUIDGLASS_README_SCREENSHOTS_DIR");
        if (!string.IsNullOrWhiteSpace(visualDir)) Directory.CreateDirectory(visualDir);
        if (!string.IsNullOrWhiteSpace(readmeDir)) Directory.CreateDirectory(readmeDir);

        window.Show();
        try
        {
            // 1. Studio tab (default Tahoe backdrop + smin merging rect & orb + Inspector sidebar)
            var studioFrame = window.CaptureRenderedFrame();
            Assert.NotNull(studioFrame);
            Assert.Null(LiquidGlassShaderRegistry.CompilationErrors);

            // Verify Demo dogfoods Liquid Glass controls across Studio Inspector & floating chrome
            Assert.Empty(view.GetVisualDescendants().OfType<Slider>());
            Assert.Empty(view.GetVisualDescendants().OfType<CheckBox>());
            Assert.True(view.GetVisualDescendants().OfType<GlassSlider>().Count() >= 20);
            Assert.True(view.GetVisualDescendants().OfType<GlassSwitch>().Count() >= 3);

            SaveIfSet(studioFrame!, visualDir, "demo-01-studio.png");
            SaveIfSet(studioFrame!, readmeDir, "studio-demo.png");

            // 2. Studio tab with HalfSplit backdrop + Clear preset
            vm.ActiveBackdrop = StudioBackdrop.HalfSplit;
            vm.ApplyPreset(LiquidGlassPreset.Clear);
            var splitFrame = window.CaptureRenderedFrame();
            Assert.NotNull(splitFrame);
            SaveIfSet(splitFrame!, visualDir, "demo-02-studio-split.png");

            // 3. Studio tab with OpticalStripes backdrop + 3rd droplet + Lens preset
            vm.ActiveBackdrop = StudioBackdrop.OpticalStripes;
            vm.ShowDroplet = true;
            vm.ApplyPreset(LiquidGlassPreset.Lens);
            var stripesFrame = window.CaptureRenderedFrame();
            Assert.NotNull(stripesFrame);
            SaveIfSet(stripesFrame!, visualDir, "demo-03-studio-stripes.png");

            // 4. Components Gallery tab (All 4 Theme × Surface combinations + Live Overlays!)
            vm.ActiveBackdrop = StudioBackdrop.Tahoe;
            vm.ActiveTab = StudioTab.Components;
            Assert.False(vm.ComponentsSolidCards);
            Assert.False(vm.ShowBackdropTypography);
            Assert.False(vm.ShowBottomBackdropBar);

            vm.ComponentsLightMode = false;
            vm.ComponentsSolidCards = false;
            var componentsDarkGlassFrame = window.CaptureRenderedFrame();
            Assert.NotNull(componentsDarkGlassFrame);
            SaveIfSet(componentsDarkGlassFrame!, visualDir, "demo-06-components-dark-glass.png");

            vm.ComponentsSolidCards = true;
            var componentsDarkSolidFrame = window.CaptureRenderedFrame();
            Assert.NotNull(componentsDarkSolidFrame);
            SaveIfSet(componentsDarkSolidFrame!, visualDir, "demo-06b-components-dark-solid.png");
            vm.ComponentsSolidCards = false;

            // Open Toast overlay and assert compact pill height (< 120 DIPs, never stretched vertically!)
            vm.ToastType = GlassToastType.Success;
            vm.ToastMessage = "Triggered floating Liquid Glass toast notification!";
            vm.IsToastOpen = true;
            var toastFrame = window.CaptureRenderedFrame();
            Assert.NotNull(toastFrame);
            var toastCtrl = view.GetVisualDescendants().OfType<GlassToast>().FirstOrDefault();
            Assert.NotNull(toastCtrl);
            Assert.InRange(toastCtrl!.Bounds.Height, 44.0, 120.0);
            SaveIfSet(toastFrame!, visualDir, "demo-08-toast.png");
            vm.IsToastOpen = false;

            // Open Dialog overlay
            vm.IsDialogOpen = true;
            var dialogFrame = window.CaptureRenderedFrame();
            Assert.NotNull(dialogFrame);
            SaveIfSet(dialogFrame!, visualDir, "demo-09-dialog.png");
            vm.IsDialogOpen = false;

            // Open Sheet overlay
            vm.IsSheetOpen = true;
            var sheetFrame = window.CaptureRenderedFrame();
            Assert.NotNull(sheetFrame);
            SaveIfSet(sheetFrame!, visualDir, "demo-10-sheet.png");
            vm.IsSheetOpen = false;

            vm.ComponentsLightMode = true;
            vm.ComponentsSolidCards = false;
            var componentsLightGlassFrame = window.CaptureRenderedFrame();
            Assert.NotNull(componentsLightGlassFrame);
            SaveIfSet(componentsLightGlassFrame!, visualDir, "demo-07-components-light-glass.png");

            vm.ComponentsSolidCards = true;
            var componentsLightSolidFrame = window.CaptureRenderedFrame();
            Assert.NotNull(componentsLightSolidFrame);
            SaveIfSet(componentsLightSolidFrame!, visualDir, "demo-07b-components-light-solid.png");

            // Narrow responsive viewport verification (720×480): BrandPill hides, single-column layout activates, zero overlap!
            vm.ComponentsLightMode = false;
            vm.ComponentsSolidCards = false;
            window.Width = 720;
            window.Height = 480;
            var narrowFrame = window.CaptureRenderedFrame();
            Assert.NotNull(narrowFrame);
            var brandPill = view.FindControl<Control>("BrandPill");
            Assert.NotNull(brandPill);
            Assert.False(brandPill!.IsVisible);
            SaveIfSet(narrowFrame!, visualDir, "demo-11-components-narrow-720.png");

            window.Width = 1280;
            window.Height = 800;

            // 5. UI Showcase tab (Tahoe backdrop: stacked glass + interactive pills + liquid dock)
            vm.ActiveBackdrop = StudioBackdrop.Tahoe;
            vm.ActiveTab = StudioTab.Showcase;
            var showcaseFrame = window.CaptureRenderedFrame();
            Assert.NotNull(showcaseFrame);
            SaveIfSet(showcaseFrame!, visualDir, "demo-04-showcase.png");

            // 6. Presets Gallery tab (Sunburst backdrop: all 6 presets)
            vm.ActiveBackdrop = StudioBackdrop.Sunburst;
            vm.ActiveTab = StudioTab.Presets;
            var presetsFrame = window.CaptureRenderedFrame();
            Assert.NotNull(presetsFrame);
            SaveIfSet(presetsFrame!, visualDir, "demo-05-presets.png");

            Assert.Null(LiquidGlassShaderRegistry.CompilationErrors);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Top_GlassTabBar_click_and_drag_switches_tabs_cleanly()
    {
        var vm = new StudioViewModel();
        var view = new MainView { DataContext = vm };
        var window = new Window
        {
            Width = 1280,
            Height = 800,
            Content = view
        };

        string? visualDir = Environment.GetEnvironmentVariable("LIQUIDGLASS_TOPBAR_DEBUG_DIR");
        if (!string.IsNullOrWhiteSpace(visualDir)) Directory.CreateDirectory(visualDir);

        window.Show();
        try
        {
            window.CaptureRenderedFrame();
            var topTabBar = view.GetVisualDescendants().OfType<GlassTabBar>().First(t => t.IsCompact);
            var barOrigin = topTabBar.TranslatePoint(new Avalonia.Point(0, 0), window)!.Value;
            double w = topTabBar.Bounds.Width;
            double h = topTabBar.Bounds.Height;
            double slotW = (w - 8.0) / 4.0;

            // 1. Click "Components" (index 1)
            var pt1 = new Avalonia.Point(barOrigin.X + 4.0 + slotW * 1.5, barOrigin.Y + h * 0.5);
            window.MouseDown(pt1, Avalonia.Input.MouseButton.Left);
            var fPress1 = window.CaptureRenderedFrame();
            SaveIfSet(fPress1!, visualDir, "top-01-press-components.png");
            Assert.Equal(StudioTab.Components, vm.ActiveTab);
            Assert.Equal(1, topTabBar.SelectedIndex);

            window.MouseUp(pt1, Avalonia.Input.MouseButton.Left);
            var fRel1 = window.CaptureRenderedFrame();
            SaveIfSet(fRel1!, visualDir, "top-02-release-components.png");

            // 2. Drag from "Components" (1) to halfway between "Components" & "Showcase" (1.5)
            window.MouseDown(pt1, Avalonia.Input.MouseButton.Left);
            var ptMid = new Avalonia.Point(barOrigin.X + 4.0 + slotW * 1.85, barOrigin.Y + h * 0.5);
            window.MouseMove(ptMid);
            topTabBar.SetAnimationStateForTest(1.45, 1.0);
            var fMid = window.CaptureRenderedFrame();
            SaveIfSet(fMid!, visualDir, "top-03-mid-drag.png");

            // Complete drag to "Showcase" (2) and verify lens lowers immediately without re-lifting!
            var pt2 = new Avalonia.Point(barOrigin.X + 4.0 + slotW * 2.5, barOrigin.Y + h * 0.5);
            window.MouseMove(pt2);
            window.MouseUp(pt2, Avalonia.Input.MouseButton.Left);
            Assert.False(topTabBar.IsLensLifted);
            var fShowcase = window.CaptureRenderedFrame();
            SaveIfSet(fShowcase!, visualDir, "top-04-after-drag-showcase.png");
            Assert.Equal(StudioTab.Showcase, vm.ActiveTab);
            Assert.Equal(2, topTabBar.SelectedIndex);

            // 3. Click "Presets" (3)
            var pt3 = new Avalonia.Point(barOrigin.X + 4.0 + slotW * 3.5, barOrigin.Y + h * 0.5);
            window.MouseDown(pt3, Avalonia.Input.MouseButton.Left);
            topTabBar.SetAnimationStateForTest(3.0, 1.0);
            var fPresetsLifted = window.CaptureRenderedFrame();
            SaveIfSet(fPresetsLifted!, visualDir, "top-05-presets-lifted.png");
            window.MouseUp(pt3, Avalonia.Input.MouseButton.Left);
            Assert.Equal(StudioTab.Presets, vm.ActiveTab);
        }
        finally
        {
            window.Close();
        }
    }

    private static void SaveIfSet(Avalonia.Media.Imaging.WriteableBitmap frame, string? dir, string fileName)
    {
        if (string.IsNullOrWhiteSpace(dir))
            return;
#pragma warning disable CS0618
        frame.Save(Path.Combine(dir, fileName));
#pragma warning restore CS0618
    }
}
