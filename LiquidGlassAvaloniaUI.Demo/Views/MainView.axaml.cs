using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using LiquidGlassAvaloniaUI.Demo.ViewModels;

namespace LiquidGlassAvaloniaUI.Demo.Views;

public partial class MainView : UserControl
{
    private readonly DispatcherTimer _telemetryTimer;
    private readonly Stopwatch _fpsWatch = Stopwatch.StartNew();
    private long _lastGlassDraws;
    private double _lastFpsTime;

    public MainView()
    {
        InitializeComponent();

        _telemetryTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(750)
        };
        _telemetryTimer.Tick += OnTelemetryTick;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private StudioViewModel? ViewModel => DataContext as StudioViewModel;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _lastGlassDraws = LiquidGlassDiagnostics.Snapshot.GlassDraws;
        _lastFpsTime = _fpsWatch.Elapsed.TotalSeconds;
        _telemetryTimer.Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _telemetryTimer.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnTelemetryTick(object? sender, EventArgs e)
    {
        if (ViewModel is not { } vm || !vm.IsStudioTab || !vm.IsInspectorOpen)
            return;

        var snap = LiquidGlassDiagnostics.Snapshot;
        double now = _fpsWatch.Elapsed.TotalSeconds;
        double dt = Math.Max(0.05, now - _lastFpsTime);
        long drawsDelta = snap.GlassDraws - _lastGlassDraws;
        _lastGlassDraws = snap.GlassDraws;
        _lastFpsTime = now;

        // Avoid waking up the compositor / re-rendering Inspector glass when completely idle.
        if (drawsDelta <= 0)
            return;

        string blurMode = snap.BlurKawasePasses > 0
            ? "Dual-Kawase"
            : snap.BlurGaussianPasses > 0
                ? "Gaussian"
                : "Bypass";

        string backend = snap.GpuSnapshots >= snap.CpuSnapshots ? "GPU Zero-Copy" : "CPU Raster";
        double drawsPerSec = drawsDelta / dt;

        vm.TelemetryHeadline = $"{snap.LastTotalRenderMs:0.00} ms/glass  ·  {drawsPerSec:0} draws/s";
        vm.TelemetryDetail = $"{backend} ({snap.GpuSnapshots}g/{snap.CpuSnapshots}c)  ·  Blur: {blurMode}";
    }

    private void OnTabClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } vm || sender is not Button { Tag: string tag })
            return;

        vm.ActiveTab = tag switch
        {
            "Showcase" => StudioTab.Showcase,
            "Presets" => StudioTab.Presets,
            _ => StudioTab.Studio
        };
    }

    private void OnBackdropClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } vm || sender is not Button { Tag: string tag })
            return;

        vm.ActiveBackdrop = tag switch
        {
            "Sunburst" => StudioBackdrop.Sunburst,
            "CloudLily" => StudioBackdrop.CloudLily,
            "HalfSplit" => StudioBackdrop.HalfSplit,
            "OpticalStripes" => StudioBackdrop.OpticalStripes,
            _ => StudioBackdrop.Tahoe
        };
    }

    private void OnPresetClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } vm || sender is not Button { Tag: string tag })
            return;

        if (Enum.TryParse<LiquidGlassPreset>(tag, out var preset))
            vm.ApplyPreset(preset);
    }

    private void OnOpenPresetInStudioClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } vm || sender is not Button { Tag: string tag })
            return;

        if (Enum.TryParse<LiquidGlassPreset>(tag, out var preset))
        {
            vm.ApplyPreset(preset);
            vm.ActiveTab = StudioTab.Studio;
            vm.IsInspectorOpen = true;
        }
    }

    private void OnTintSwatchClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } vm || sender is not Button { Tag: string tag })
            return;

        switch (tag)
        {
            case "Clear":
                vm.SetTintSwatch(Colors.White, 0);
                break;
            case "White":
                vm.SetTintSwatch(Colors.White, 36);
                break;
            case "Dark":
                vm.SetTintSwatch(Color.FromRgb(16, 20, 28), 100);
                break;
            case "Blue":
                vm.SetTintSwatch(Color.FromRgb(42, 130, 255), 52);
                break;
            case "Rose":
                vm.SetTintSwatch(Color.FromRgb(255, 88, 138), 48);
                break;
        }
    }

    private void OnToggleInspectorClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
            vm.IsInspectorOpen = !vm.IsInspectorOpen;
    }

    private void OnToggleTypographyClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
            vm.ShowTypography = !vm.ShowTypography;
    }

    private void OnResetPositionsClick(object? sender, RoutedEventArgs e)
    {
        if (this.FindControl<LiquidGlassItem>("PrimaryGlassItem") is { } primary)
            primary.DragOffset = default;
        if (this.FindControl<LiquidGlassItem>("OrbGlassItem") is { } orb)
            orb.DragOffset = default;
        if (this.FindControl<LiquidGlassItem>("DropletGlassItem") is { } droplet)
            droplet.DragOffset = default;
        if (this.FindControl<LiquidGlassItem>("DockOrbItem") is { } dockOrb)
            dockOrb.DragOffset = default;
    }
}
