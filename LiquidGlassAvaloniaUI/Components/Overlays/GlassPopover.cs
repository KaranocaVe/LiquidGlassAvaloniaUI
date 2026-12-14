using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Anchored floating Apple iOS 26/27 Liquid Glass popover hosting inline <see cref="TriggerContent"/>
/// and presenting <see cref="ContentControl.Content"/> inside a transparent overlay <see cref="Popup"/>
/// backed by a 24pt G² <see cref="GlassChromeSurface"/> with overlay platter calibration.
/// </summary>
public class GlassPopover : ContentControl
{
    public static readonly StyledProperty<object?> TriggerContentProperty =
        AvaloniaProperty.Register<GlassPopover, object?>(nameof(TriggerContent), null);

    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<GlassPopover, bool>(
            nameof(IsOpen),
            false,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> PopoverWidthProperty =
        AvaloniaProperty.Register<GlassPopover, double>(nameof(PopoverWidth), 280.0);

    public static readonly StyledProperty<GlassPlacement> PlacementProperty =
        AvaloniaProperty.Register<GlassPopover, GlassPlacement>(nameof(Placement), GlassPlacement.Bottom);

    static GlassPopover()
    {
        CornerRadiusProperty.OverrideDefaultValue<GlassPopover>(new CornerRadius(24));
        PaddingProperty.OverrideDefaultValue<GlassPopover>(new Thickness(16));
        HorizontalContentAlignmentProperty.OverrideDefaultValue<GlassPopover>(HorizontalAlignment.Stretch);
        VerticalContentAlignmentProperty.OverrideDefaultValue<GlassPopover>(VerticalAlignment.Stretch);
        ClipToBoundsProperty.OverrideDefaultValue<GlassPopover>(false);
        TemplateProperty.OverrideDefaultValue<GlassPopover>(CreateDefaultTemplate());
    }

    public event EventHandler? Opened;
    public event EventHandler? Closed;

    private Border? _triggerHost;
    private Popup? _popup;
    private GlassChromeSurface? _glassSurface;
    private ContentPresenter? _popoverContentPresenter;

    private SpringScalar _popSpring = new(stiffness: 420.0, dampingRatio: 0.72, epsilon: 0.002);
    private bool _springRunning;
    private TimeSpan _lastFrameTime;
    private bool _applyingTemplate;
    private TopLevel? _hookedTopLevel;

    public object? TriggerContent
    {
        get => GetValue(TriggerContentProperty);
        set => SetValue(TriggerContentProperty, value);
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public double PopoverWidth
    {
        get => GetValue(PopoverWidthProperty);
        set => SetValue(PopoverWidthProperty, value);
    }

    public GlassPlacement Placement
    {
        get => GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        UnhookTemplateEvents();

        base.OnApplyTemplate(e);
        _triggerHost = e.NameScope.Find<Border>("PART_TriggerHost");
        _popup = e.NameScope.Find<Popup>("PART_Popup");
        _glassSurface = e.NameScope.Find<GlassChromeSurface>("PART_GlassSurface");
        _popoverContentPresenter = e.NameScope.Find<ContentPresenter>("PART_PopoverContentPresenter");

        if (_popup is not null)
            _popup.PlacementTarget = this;

        HookTemplateEvents();

        _applyingTemplate = true;
        try
        {
            SyncPopoverVisuals();
        }
        finally
        {
            _applyingTemplate = false;
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeVariantChanged;
        SyncPopoverVisuals();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        UnhookEscapeKey();
        _springRunning = false;
        if (_popup is not null && _popup.IsOpen)
            _popup.IsOpen = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => UpdateGlassTheme();

    private void HookTemplateEvents()
    {
        if (_triggerHost is not null)
        {
            _triggerHost.PointerPressed += OnTriggerPointerPressed;
            _triggerHost.AddHandler(Button.ClickEvent, OnTriggerButtonClicked, RoutingStrategies.Bubble);
        }

        if (_popup is not null)
        {
            _popup.Opened += OnPopupOpened;
            _popup.Closed += OnPopupClosed;
        }
    }

    private void UnhookTemplateEvents()
    {
        if (_triggerHost is not null)
        {
            _triggerHost.PointerPressed -= OnTriggerPointerPressed;
            _triggerHost.RemoveHandler(Button.ClickEvent, OnTriggerButtonClicked);
        }

        if (_popup is not null)
        {
            _popup.Opened -= OnPopupOpened;
            _popup.Closed -= OnPopupClosed;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsOpenProperty)
        {
            if (_popup is not null && _popup.IsOpen != IsOpen)
                _popup.IsOpen = IsOpen;
        }
        else if (change.Property == PopoverWidthProperty
                 || change.Property == PlacementProperty
                 || change.Property == CornerRadiusProperty
                 || change.Property == ContentProperty
                 || change.Property == ContentTemplateProperty
                 || change.Property == PaddingProperty
                 || change.Property == HorizontalContentAlignmentProperty
                 || change.Property == VerticalContentAlignmentProperty)
        {
            SyncPopoverVisuals();
        }
    }

    private void SyncPopoverVisuals()
    {
        UpdateGlassTheme();

        if (_popoverContentPresenter is not null)
        {
            _popoverContentPresenter.Content = Content;
            _popoverContentPresenter.ContentTemplate = ContentTemplate;
            _popoverContentPresenter.Padding = Padding;
            _popoverContentPresenter.HorizontalContentAlignment = HorizontalContentAlignment;
            _popoverContentPresenter.VerticalContentAlignment = VerticalContentAlignment;
        }

        if (_popup is not null)
        {
            _popup.Placement = GlassPullDownButton.MapPlacement(Placement);
            (_popup.HorizontalOffset, _popup.VerticalOffset) = GlassPullDownButton.ResolvePlacementOffset(Placement, 8.0);
            if (_popup.IsOpen != IsOpen)
                _popup.IsOpen = IsOpen;
        }
    }

    private void UpdateGlassTheme()
    {
        bool dark = GlassPalette.IsDark(this);

        if (_glassSurface is not null)
        {
            _glassSurface.Width = PopoverWidth > 0 && !double.IsNaN(PopoverWidth) ? PopoverWidth : double.NaN;
            _glassSurface.CornerRadius = CornerRadius;
            _glassSurface.CornerSmoothing = 1.0;
            _glassSurface.IsOverlayPlatter = true;
        }

        if (_popoverContentPresenter is not null)
            _popoverContentPresenter.Foreground = new SolidColorBrush(GlassPalette.Label(dark));
    }

    private void OnTriggerPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Handled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        SetCurrentValue(IsOpenProperty, !IsOpen);
        e.Handled = true;
    }

    private void OnTriggerButtonClicked(object? sender, RoutedEventArgs e)
    {
        if (e.Handled)
            return;

        // If the trigger button has its own Command, allow the caller's command to control IsOpen.
        if (e.Source is Button btn && btn.Command is not null)
            return;

        SetCurrentValue(IsOpenProperty, !IsOpen);
        e.Handled = true;
    }

    private void OnPopupOpened(object? sender, EventArgs e)
    {
        SetCurrentValue(IsOpenProperty, true);
        UpdateGlassTheme();
        HookEscapeKey();

        if (_applyingTemplate || TopLevel.GetTopLevel(this) is null)
        {
            _popSpring.Snap(1.0);
            ApplyPopAnimation();
        }
        else
        {
            _popSpring.Snap(0.0);
            _popSpring.Target = 1.0;
            ApplyPopAnimation();
            StartSpringLoop();
        }

        Opened?.Invoke(this, EventArgs.Empty);
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        UnhookEscapeKey();
        _springRunning = false;
        if (IsOpen)
            SetCurrentValue(IsOpenProperty, false);
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void HookEscapeKey()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null || ReferenceEquals(topLevel, _hookedTopLevel))
            return;

        UnhookEscapeKey();
        _hookedTopLevel = topLevel;
        topLevel.AddHandler(InputElement.KeyDownEvent, OnTopLevelKeyDown, RoutingStrategies.Tunnel, true);
    }

    private void UnhookEscapeKey()
    {
        if (_hookedTopLevel is null)
            return;
        _hookedTopLevel.RemoveHandler(InputElement.KeyDownEvent, OnTopLevelKeyDown);
        _hookedTopLevel = null;
    }

    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        if (!IsOpen || e.Key != Key.Escape)
            return;

        SetCurrentValue(IsOpenProperty, false);
        e.Handled = true;
    }

    // --- VSync Pop-in Animation ---

    private void StartSpringLoop()
    {
        if (_springRunning)
            return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        _springRunning = true;
        _lastFrameTime = TimeSpan.Zero;
        topLevel.RequestAnimationFrame(OnAnimationFrame);
    }

    private void OnAnimationFrame(TimeSpan frameTime)
    {
        if (!_springRunning)
            return;

        double dt = _lastFrameTime == TimeSpan.Zero
            ? 1.0 / 60.0
            : Math.Clamp((frameTime - _lastFrameTime).TotalSeconds, 0.001, 0.05);
        _lastFrameTime = frameTime;

        bool active = _popSpring.Step(dt);
        ApplyPopAnimation();

        if (active && TopLevel.GetTopLevel(this) is { } topLevel)
            topLevel.RequestAnimationFrame(OnAnimationFrame);
        else
            _springRunning = false;
    }

    private void ApplyPopAnimation()
    {
        if (_glassSurface is null)
            return;

        double p = Math.Clamp(_popSpring.Value, 0.0, 1.15);
        double scale = 0.92 + 0.08 * p;
        _glassSurface.Opacity = Math.Clamp(p * 1.35, 0.0, 1.0);
        _glassSurface.RenderTransform = Math.Abs(scale - 1.0) < 0.0005
            ? null
            : new ScaleTransform(scale, scale);
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassPopover>((parent, scope) =>
        {
            var triggerPresenter = new ContentPresenter
            {
                Name = "PART_TriggerPresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(TriggerContentProperty)
            }.RegisterInNameScope(scope);

            var triggerHost = new Border
            {
                Name = "PART_TriggerHost",
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Child = triggerPresenter
            }.RegisterInNameScope(scope);

            var popoverContentPresenter = new ContentPresenter
            {
                Name = "PART_PopoverContentPresenter"
            }.RegisterInNameScope(scope);

            var glassSurface = new GlassChromeSurface
            {
                Name = "PART_GlassSurface",
                CornerRadius = new CornerRadius(24),
                CornerSmoothing = 1.0,
                IsOverlayPlatter = true,
                RenderTransformOrigin = RelativePoint.Center,
                ClipToBounds = false,
                Content = popoverContentPresenter
            }.RegisterInNameScope(scope);

            var popupHost = new Border
            {
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Child = glassSurface
            };

            var popup = new Popup
            {
                Name = "PART_Popup",
                Placement = PlacementMode.Bottom,
                IsLightDismissEnabled = true,
                OverlayDismissEventPassThrough = false,
                WindowManagerAddShadowHint = false,
                ShouldUseOverlayLayer = true,
                Child = popupHost
            }.RegisterInNameScope(scope);

            return new Grid
            {
                ClipToBounds = false,
                Children = { triggerHost, popup }
            };
        });
}
