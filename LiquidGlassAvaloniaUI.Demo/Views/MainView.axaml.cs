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
        UpdateResponsiveLayout(Bounds.Width);
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateResponsiveLayout(e.NewSize.Width);
    }

    private void UpdateResponsiveLayout(double width)
    {
        if (width <= 0)
            return;

        if (this.FindControl<Control>("BrandPill") is { } brandPill)
            brandPill.IsVisible = width >= 920;

        bool stackHeader = width < 780;
        if (this.FindControl<Grid>("ComponentsHeaderGrid") is { } headerGrid
            && this.FindControl<Control>("ComponentsHeaderTitle") is { } headerTitle
            && this.FindControl<Control>("ComponentsAppearanceBar") is { } appearanceBar)
        {
            if (stackHeader)
            {
                headerGrid.ColumnDefinitions = ColumnDefinitions.Parse("*");
                headerGrid.RowDefinitions = RowDefinitions.Parse("Auto,10,Auto");
                Grid.SetColumn(headerTitle, 0);
                Grid.SetRow(headerTitle, 0);
                Grid.SetColumn(appearanceBar, 0);
                Grid.SetRow(appearanceBar, 2);
                appearanceBar.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
            }
            else
            {
                headerGrid.ColumnDefinitions = ColumnDefinitions.Parse("*,Auto");
                headerGrid.RowDefinitions = RowDefinitions.Parse("Auto");
                Grid.SetColumn(headerTitle, 0);
                Grid.SetRow(headerTitle, 0);
                Grid.SetColumn(appearanceBar, 1);
                Grid.SetRow(appearanceBar, 0);
                appearanceBar.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
            }
        }

        bool narrow = width < 880;
        if (this.FindControl<Grid>("ComponentsColumnsGrid") is { } colsGrid
            && this.FindControl<Control>("ComponentsLeftColumn") is { } leftCol
            && this.FindControl<Control>("ComponentsRightColumn") is { } rightCol)
        {
            if (narrow)
            {
                colsGrid.ColumnDefinitions = ColumnDefinitions.Parse("*");
                colsGrid.RowDefinitions = RowDefinitions.Parse("Auto,16,Auto");
                Grid.SetColumn(leftCol, 0);
                Grid.SetRow(leftCol, 0);
                Grid.SetColumn(rightCol, 0);
                Grid.SetRow(rightCol, 2);
            }
            else
            {
                colsGrid.ColumnDefinitions = ColumnDefinitions.Parse("*,22,*");
                colsGrid.RowDefinitions = RowDefinitions.Parse("Auto");
                Grid.SetColumn(leftCol, 0);
                Grid.SetRow(leftCol, 0);
                Grid.SetColumn(rightCol, 2);
                Grid.SetRow(rightCol, 0);
            }
        }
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

    private void OnPresetClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } vm || sender is not Control { Tag: string tag })
            return;

        if (Enum.TryParse<LiquidGlassPreset>(tag, out var preset))
            vm.ApplyPreset(preset);
    }

    private void OnOpenPresetInStudioClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } vm || sender is not Control { Tag: string tag })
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
        if (ViewModel is not { } vm || sender is not Control { Tag: string tag })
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

    private void OnOpenDialogClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
            vm.IsDialogOpen = true;
    }

    private void OnMenuOpenDialogClick(object? sender, EventArgs e)
    {
        if (ViewModel is { } vm)
            vm.IsDialogOpen = true;
    }

    private void OnOpenSheetClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
            vm.IsSheetOpen = true;
    }

    private void TriggerSuccessToast()
    {
        if (ViewModel is { } vm)
        {
            vm.ToastType = GlassToastType.Success;
            vm.ToastMessage = "Triggered floating Liquid Glass toast notification!";
            vm.IsToastOpen = false;
            vm.IsToastOpen = true;
        }
    }

    private void OnShowToastClick(object? sender, RoutedEventArgs e) => TriggerSuccessToast();

    private void OnMenuToastClick(object? sender, EventArgs e) => TriggerSuccessToast();

    private void OnToastDismissClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
            vm.IsToastOpen = false;
    }

    private void OnToggleTabMinimizeClick(object? sender, EventArgs e)
    {
        if (ViewModel is { } vm)
            vm.TabBarMinimized = !vm.TabBarMinimized;
    }

    private void OnCycleBackdropClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
            vm.CycleBackdrop();
    }

    private void OnDialogResetClicked(object? sender, EventArgs e)
    {
        if (ViewModel is { } vm)
        {
            vm.NotificationsEnabled = true;
            vm.LowPowerEnabled = false;
            vm.ContinuousSlider = 0.50;
            vm.SteppedSlider = 0.75;
            vm.SelectedSegment = 0;
            vm.StepperValue = 4;
            vm.ToastType = GlassToastType.Info;
            vm.ToastMessage = "All component states reset to defaults.";
            vm.IsToastOpen = false;
            vm.IsToastOpen = true;
        }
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
