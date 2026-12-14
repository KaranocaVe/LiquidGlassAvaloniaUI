using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 26/27 floating Liquid Glass toast notification pill with semantic severity icons,
/// optional accent action button, configurable auto-dismiss timer, and VSync spring slide/fade transitions.
/// </summary>
public class GlassToast : TemplatedControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<GlassToast, string?>(nameof(Title), null);

    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<GlassToast, string?>(nameof(Message), null);

    public static readonly StyledProperty<GlassToastType> ToastTypeProperty =
        AvaloniaProperty.Register<GlassToast, GlassToastType>(nameof(ToastType), GlassToastType.Info);

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<GlassToast, object?>(nameof(Icon), null);

    public static readonly StyledProperty<string?> ActionTextProperty =
        AvaloniaProperty.Register<GlassToast, string?>(nameof(ActionText), null);

    public static readonly StyledProperty<ICommand?> ActionCommandProperty =
        AvaloniaProperty.Register<GlassToast, ICommand?>(nameof(ActionCommand), null);

    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<GlassToast, bool>(
            nameof(IsOpen),
            defaultValue: true,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<TimeSpan> AutoDismissDurationProperty =
        AvaloniaProperty.Register<GlassToast, TimeSpan>(nameof(AutoDismissDuration), TimeSpan.Zero);

    public static readonly StyledProperty<GlassPlacement> PlacementProperty =
        AvaloniaProperty.Register<GlassToast, GlassPlacement>(nameof(Placement), GlassPlacement.Bottom);

    public static readonly RoutedEvent<RoutedEventArgs> ActionClickedEvent =
        RoutedEvent.Register<GlassToast, RoutedEventArgs>(nameof(ActionClicked), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<RoutedEventArgs> DismissedEvent =
        RoutedEvent.Register<GlassToast, RoutedEventArgs>(nameof(Dismissed), RoutingStrategies.Bubble);

    static GlassToast()
    {
        CornerRadiusProperty.OverrideDefaultValue<GlassToast>(new CornerRadius(999));
        MinHeightProperty.OverrideDefaultValue<GlassToast>(48.0);
        MaxWidthProperty.OverrideDefaultValue<GlassToast>(420.0);
        HorizontalAlignmentProperty.OverrideDefaultValue<GlassToast>(HorizontalAlignment.Center);
        VerticalAlignmentProperty.OverrideDefaultValue<GlassToast>(VerticalAlignment.Bottom);
        ClipToBoundsProperty.OverrideDefaultValue<GlassToast>(false);
        TemplateProperty.OverrideDefaultValue<GlassToast>(CreateDefaultTemplate());
    }

    private Grid? _rootGrid;
    private GlassChromeSurface? _glassSurface;
    private ContentControl? _iconHost;
    private TextBlock? _titleText;
    private TextBlock? _messageText;
    private GlassButton? _actionButton;

    private SpringScalar _presenceSpring = new(stiffness: 360.0, dampingRatio: 0.72, epsilon: 0.002);
    private bool _springRunning;
    private TimeSpan _lastFrameTime;
    private bool _isAttached;
    private DispatcherTimer? _dismissTimer;

    public GlassToast()
    {
        _presenceSpring.Snap(1.0);
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public GlassToastType ToastType
    {
        get => GetValue(ToastTypeProperty);
        set => SetValue(ToastTypeProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string? ActionText
    {
        get => GetValue(ActionTextProperty);
        set => SetValue(ActionTextProperty, value);
    }

    public ICommand? ActionCommand
    {
        get => GetValue(ActionCommandProperty);
        set => SetValue(ActionCommandProperty, value);
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>
    /// Optional duration after which the toast closes automatically when opened.
    /// Defaults to <see cref="TimeSpan.Zero"/> (stays open until closed manually).
    /// </summary>
    public TimeSpan AutoDismissDuration
    {
        get => GetValue(AutoDismissDurationProperty);
        set => SetValue(AutoDismissDurationProperty, value);
    }

    public GlassPlacement Placement
    {
        get => GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? ActionClicked
    {
        add => AddHandler(ActionClickedEvent, value);
        remove => RemoveHandler(ActionClickedEvent, value);
    }

    public event EventHandler<RoutedEventArgs>? Dismissed
    {
        add => AddHandler(DismissedEvent, value);
        remove => RemoveHandler(DismissedEvent, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_actionButton is not null)
            _actionButton.Click -= OnActionButtonClick;

        _rootGrid = e.NameScope.Find<Grid>("PART_Root");
        _glassSurface = e.NameScope.Find<GlassChromeSurface>("PART_GlassSurface");
        _iconHost = e.NameScope.Find<ContentControl>("PART_IconHost");
        _titleText = e.NameScope.Find<TextBlock>("PART_TitleText");
        _messageText = e.NameScope.Find<TextBlock>("PART_MessageText");
        _actionButton = e.NameScope.Find<GlassButton>("PART_ActionButton");

        if (_actionButton is not null)
            _actionButton.Click += OnActionButtonClick;

        if (!_isAttached)
            _presenceSpring.Snap(IsOpen ? 1.0 : 0.0);

        SyncPlacementAlignment();
        UpdateVisualAppearance();
        ApplyPresenceTransform();
    }

    private void SyncPlacementAlignment()
    {
        HorizontalAlignment hAlign;
        VerticalAlignment vAlign;
        switch (Placement)
        {
            case GlassPlacement.Top:
                hAlign = HorizontalAlignment.Center;
                vAlign = VerticalAlignment.Top;
                break;
            case GlassPlacement.Left:
                hAlign = HorizontalAlignment.Left;
                vAlign = VerticalAlignment.Center;
                break;
            case GlassPlacement.Right:
                hAlign = HorizontalAlignment.Right;
                vAlign = VerticalAlignment.Center;
                break;
            default:
                hAlign = HorizontalAlignment.Center;
                vAlign = VerticalAlignment.Bottom;
                break;
        }

        SetValue(HorizontalAlignmentProperty, hAlign, BindingPriority.Style);
        SetValue(VerticalAlignmentProperty, vAlign, BindingPriority.Style);
        if (_rootGrid is not null)
        {
            _rootGrid.HorizontalAlignment = hAlign;
            _rootGrid.VerticalAlignment = vAlign;
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        ActualThemeVariantChanged += OnThemeVariantChanged;
        _presenceSpring.Snap(IsOpen ? 1.0 : 0.0);
        UpdateVisualAppearance();
        ApplyPresenceTransform();
        ResetAutoDismissTimer();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        _isAttached = false;
        _springRunning = false;
        StopAutoDismissTimer();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => UpdateVisualAppearance();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsOpenProperty)
        {
            bool wasOpen = change.GetOldValue<bool>();
            bool nowOpen = IsOpen;

            if (nowOpen)
            {
                _presenceSpring.Target = 1.0;
                if (_rootGrid is not null)
                {
                    _rootGrid.IsVisible = true;
                    _rootGrid.IsHitTestVisible = true;
                }

                if (_isAttached && TopLevel.GetTopLevel(this) is not null)
                    StartSpringLoop();
                else
                {
                    _presenceSpring.Snap(1.0);
                    ApplyPresenceTransform();
                }

                ResetAutoDismissTimer();
            }
            else
            {
                StopAutoDismissTimer();
                _presenceSpring.Target = 0.0;
                if (_rootGrid is not null)
                    _rootGrid.IsHitTestVisible = false;

                if (_isAttached && TopLevel.GetTopLevel(this) is not null)
                    StartSpringLoop();
                else
                {
                    _presenceSpring.Snap(0.0);
                    ApplyPresenceTransform();
                }

                if (wasOpen)
                    RaiseEvent(new RoutedEventArgs(DismissedEvent, this));
            }
        }
        else if (change.Property == AutoDismissDurationProperty)
        {
            ResetAutoDismissTimer();
        }
        else if (change.Property == PlacementProperty)
        {
            SyncPlacementAlignment();
            ApplyPresenceTransform();
        }
        else if (change.Property == TitleProperty
                 || change.Property == MessageProperty
                 || change.Property == ToastTypeProperty
                 || change.Property == IconProperty
                 || change.Property == ActionTextProperty
                 || change.Property == CornerRadiusProperty
                 || change.Property == ForegroundProperty)
        {
            UpdateVisualAppearance();
        }
    }

    private void OnActionButtonClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        RaiseEvent(new RoutedEventArgs(ActionClickedEvent, this));
        if (ActionCommand is { } cmd && cmd.CanExecute(null))
            cmd.Execute(null);
    }

    private void ResetAutoDismissTimer()
    {
        StopAutoDismissTimer();
        if (!_isAttached || !IsOpen || AutoDismissDuration <= TimeSpan.Zero)
            return;

        if (_dismissTimer is null)
        {
            _dismissTimer = new DispatcherTimer();
            _dismissTimer.Tick += OnDismissTimerTick;
        }

        _dismissTimer.Interval = AutoDismissDuration;
        _dismissTimer.Start();
    }

    private void StopAutoDismissTimer() => _dismissTimer?.Stop();

    private void OnDismissTimerTick(object? sender, EventArgs e)
    {
        StopAutoDismissTimer();
        if (IsOpen)
            SetCurrentValue(IsOpenProperty, false);
    }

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

        bool active = _presenceSpring.Step(dt);
        ApplyPresenceTransform();

        if (active && TopLevel.GetTopLevel(this) is { } topLevel)
            topLevel.RequestAnimationFrame(OnAnimationFrame);
        else
            _springRunning = false;
    }

    private void ApplyPresenceTransform()
    {
        if (_rootGrid is null)
            return;

        double p = _presenceSpring.Value;
        double opacity = p >= 0.96 ? 1.0 : Math.Clamp(p, 0.0, 1.0);
        double offset = 24.0 * (1.0 - p);
        double scale = 0.94 + 0.06 * p;

        (double tx, double ty) = Placement switch
        {
            GlassPlacement.Top => (0.0, -offset),
            GlassPlacement.Left => (-offset, 0.0),
            GlassPlacement.Right => (offset, 0.0),
            _ => (0.0, offset)
        };

        IsHitTestVisible = IsOpen;
        _rootGrid.Opacity = opacity;
        _rootGrid.IsVisible = IsOpen || p > 0.003;
        _rootGrid.IsHitTestVisible = IsOpen;

        if (Math.Abs(p - 1.0) < 0.001)
            _rootGrid.RenderTransform = null;
        else
            _rootGrid.RenderTransform = new MatrixTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(tx, ty));
    }

    private void UpdateVisualAppearance()
    {
        bool dark = GlassPalette.IsDark(this);
        Color semanticColor = GlassPalette.ToastSemanticColor(ToastType, dark);
        var semanticBrush = new SolidColorBrush(semanticColor);

        if (_glassSurface is not null)
        {
            _glassSurface.CornerRadius = CornerRadius;
            _glassSurface.CornerSmoothing = 1.0;
            _glassSurface.IsOverlayPlatter = true;
        }

        if (_iconHost is not null)
        {
            _iconHost.Content = Icon ?? GlassIcons.ToastIcon(ToastType, 20, semanticBrush);
            _iconHost.Foreground = semanticBrush;
            _iconHost.IsVisible = true;
        }

        bool hasTitle = !string.IsNullOrEmpty(Title);
        bool hasMessage = !string.IsNullOrEmpty(Message);

        var labelBrush = IsSet(ForegroundProperty) && Foreground is not null
            ? Foreground
            : new SolidColorBrush(GlassPalette.Label(dark));
        var secondaryBrush = new SolidColorBrush(GlassPalette.SecondaryLabel(dark));

        if (_titleText is not null)
        {
            _titleText.Text = Title;
            _titleText.IsVisible = hasTitle;
            _titleText.Foreground = labelBrush;
        }

        if (_messageText is not null)
        {
            _messageText.Text = Message;
            _messageText.IsVisible = hasMessage;
            _messageText.FontSize = hasTitle ? 13.0 : 14.0;
            _messageText.FontWeight = hasTitle ? FontWeight.Normal : FontWeight.Medium;
            _messageText.Foreground = hasTitle ? secondaryBrush : labelBrush;
        }

        if (_actionButton is not null)
        {
            bool hasAction = !string.IsNullOrEmpty(ActionText);
            _actionButton.IsVisible = hasAction;
            _actionButton.Content = ActionText;
            _actionButton.AccentColor = ToastType == GlassToastType.Neutral
                ? GlassPalette.Accent(dark)
                : semanticColor;
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassToast>((parent, scope) =>
        {
            var glass = new GlassChromeSurface
            {
                Name = "PART_GlassSurface",
                IsHitTestVisible = false,
                CornerRadius = new CornerRadius(999),
                CornerSmoothing = 1.0,
                IsOverlayPlatter = true,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var iconHost = new ContentControl
            {
                Name = "PART_IconHost",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0),
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var titleText = new TextBlock
            {
                Name = "PART_TitleText",
                FontSize = 14.0,
                FontWeight = FontWeight.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var messageText = new TextBlock
            {
                Name = "PART_MessageText",
                FontSize = 13.0,
                TextWrapping = TextWrapping.Wrap,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var textStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 2,
                Children = { titleText, messageText }
            };

            var actionButton = new GlassButton
            {
                Name = "PART_ActionButton",
                ButtonStyle = GlassButtonStyle.Tinted,
                ButtonSize = GlassButtonSize.Small,
                Margin = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                IsVisible = false
            }.RegisterInNameScope(scope);

            Grid.SetColumn(iconHost, 0);
            Grid.SetColumn(textStack, 1);
            Grid.SetColumn(actionButton, 2);

            var contentGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                Margin = new Thickness(18, 10),
                Children = { iconHost, textStack, actionButton }
            };

            return new Grid
            {
                Name = "PART_Root",
                Background = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                RenderTransformOrigin = RelativePoint.Center,
                ClipToBounds = false,
                Children = { glass, contentGrid }
            }.RegisterInNameScope(scope);
        });
}
