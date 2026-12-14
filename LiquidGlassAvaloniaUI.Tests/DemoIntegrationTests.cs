using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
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

            // 4. UI Showcase tab (Tahoe backdrop: stacked glass + interactive pills + liquid dock)
            vm.ActiveBackdrop = StudioBackdrop.Tahoe;
            vm.ActiveTab = StudioTab.Showcase;
            var showcaseFrame = window.CaptureRenderedFrame();
            Assert.NotNull(showcaseFrame);
            SaveIfSet(showcaseFrame!, visualDir, "demo-04-showcase.png");

            // 5. Presets Gallery tab (Sunburst backdrop: all 6 presets)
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

    private static void SaveIfSet(Avalonia.Media.Imaging.WriteableBitmap frame, string? dir, string fileName)
    {
        if (string.IsNullOrWhiteSpace(dir))
            return;
#pragma warning disable CS0618
        frame.Save(Path.Combine(dir, fileName));
#pragma warning restore CS0618
    }
}
