using System;
using System.Collections.Specialized;
using System.Windows.Input;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Represents an action button displayed at the bottom of a <see cref="GlassDialog"/>.
/// </summary>
public class GlassDialogAction : AvaloniaObject
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<GlassDialogAction, string?>(nameof(Label), null);

    public static readonly StyledProperty<bool> IsPrimaryProperty =
        AvaloniaProperty.Register<GlassDialogAction, bool>(nameof(IsPrimary), false);

    public static readonly StyledProperty<bool> IsDestructiveProperty =
        AvaloniaProperty.Register<GlassDialogAction, bool>(nameof(IsDestructive), false);

    public static readonly StyledProperty<bool> IsEnabledProperty =
        AvaloniaProperty.Register<GlassDialogAction, bool>(nameof(IsEnabled), true);

    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<GlassDialogAction, ICommand?>(nameof(Command), null);

    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<GlassDialogAction, object?>(nameof(CommandParameter), null);

    public event EventHandler? Clicked;
    internal event EventHandler? Changed;

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public bool IsPrimary
    {
        get => GetValue(IsPrimaryProperty);
        set => SetValue(IsPrimaryProperty, value);
    }

    public bool IsDestructive
    {
        get => GetValue(IsDestructiveProperty);
        set => SetValue(IsDestructiveProperty, value);
    }

    public bool IsEnabled
    {
        get => GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    internal void Invoke()
    {
        Clicked?.Invoke(this, EventArgs.Empty);
        var cmd = Command;
        var param = CommandParameter;
        if (cmd is not null && cmd.CanExecute(param))
            cmd.Execute(param);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>
/// Apple iOS 26/27 Liquid Glass modal alert platter (<c>UIAlertController</c> / <c>GlassAlertPlatter</c> parity)
/// with dimmed scrim, 34pt G² CoreAnimation frosted <see cref="GlassChromeSurface"/> card,
/// leading-aligned 17pt SemiBold title, 15pt secondary message, optional custom body content,
/// 48pt filled capsule action rows (2 horizontal side-by-side, 1 or 3+ stacked vertically),
/// VSync spring entrance animation, and Escape key dismissal.
/// </summary>
public class GlassDialog : TemplatedControl
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<GlassDialog, bool>(
            nameof(IsOpen),
            false,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<GlassDialog, string?>(nameof(Title), null);

    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<GlassDialog, string?>(nameof(Message), null);

    public static readonly StyledProperty<object?> BodyContentProperty =
        AvaloniaProperty.Register<GlassDialog, object?>(nameof(BodyContent), null);

    public static readonly StyledProperty<double> DialogWidthProperty =
        AvaloniaProperty.Register<GlassDialog, double>(nameof(DialogWidth), 320.0);

    public static readonly StyledProperty<bool> DismissOnBackdropClickProperty =
        AvaloniaProperty.Register<GlassDialog, bool>(nameof(DismissOnBackdropClick), true);

    public static readonly StyledProperty<bool> ShowBackdropScrimProperty =
        AvaloniaProperty.Register<GlassDialog, bool>(nameof(ShowBackdropScrim), true);

    public static readonly StyledProperty<Color?> AccentColorProperty =
        AvaloniaProperty.Register<GlassDialog, Color?>(nameof(AccentColor), null);

    static GlassDialog()
    {
        CornerRadiusProperty.OverrideDefaultValue<GlassDialog>(new CornerRadius(34));
        HorizontalAlignmentProperty.OverrideDefaultValue<GlassDialog>(HorizontalAlignment.Stretch);
        VerticalAlignmentProperty.OverrideDefaultValue<GlassDialog>(VerticalAlignment.Stretch);
        ClipToBoundsProperty.OverrideDefaultValue<GlassDialog>(false);
        TemplateProperty.OverrideDefaultValue<GlassDialog>(CreateDefaultTemplate());
    }

    public event EventHandler? Opened;
    public event EventHandler? Closed;

    private Grid? _rootOverlay;
    private Border? _scrim;
    private GlassChromeSurface? _cardSurface;
    private StackPanel? _headerStack;
    private TextBlock? _titleBlock;
    private TextBlock? _messageBlock;
    private ContentPresenter? _bodyPresenter;
    private Panel? _actionsHost;

    private SpringScalar _openSpring = new(stiffness: 380.0, dampingRatio: 0.74, epsilon: 0.002);
    private bool _springRunning;
    private TimeSpan _lastFrameTime;
    private bool _isAttached;
    private TopLevel? _hookedTopLevel;

    public GlassDialog()
    {
        Actions.CollectionChanged += OnActionsCollectionChanged;
    }

    [Content]
    public AvaloniaList<GlassDialogAction> Actions { get; } = new();

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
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

    public object? BodyContent
    {
        get => GetValue(BodyContentProperty);
        set => SetValue(BodyContentProperty, value);
    }

    public double DialogWidth
    {
        get => GetValue(DialogWidthProperty);
        set => SetValue(DialogWidthProperty, value);
    }

    public bool DismissOnBackdropClick
    {
        get => GetValue(DismissOnBackdropClickProperty);
        set => SetValue(DismissOnBackdropClickProperty, value);
    }

    public bool ShowBackdropScrim
    {
        get => GetValue(ShowBackdropScrimProperty);
        set => SetValue(ShowBackdropScrimProperty, value);
    }

    public Color? AccentColor
    {
        get => GetValue(AccentColorProperty);
        set => SetValue(AccentColorProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_scrim is not null)
            _scrim.PointerPressed -= OnScrimPointerPressed;

        base.OnApplyTemplate(e);
        _rootOverlay = e.NameScope.Find<Grid>("PART_RootOverlay");
        _scrim = e.NameScope.Find<Border>("PART_Scrim");
        _cardSurface = e.NameScope.Find<GlassChromeSurface>("PART_CardSurface");
        _headerStack = e.NameScope.Find<StackPanel>("PART_HeaderStack");
        _titleBlock = e.NameScope.Find<TextBlock>("PART_TitleBlock");
        _messageBlock = e.NameScope.Find<TextBlock>("PART_MessageBlock");
        _bodyPresenter = e.NameScope.Find<ContentPresenter>("PART_BodyPresenter");
        _actionsHost = e.NameScope.Find<Panel>("PART_ActionsHost");

        if (_scrim is not null)
            _scrim.PointerPressed += OnScrimPointerPressed;

        _openSpring.Snap(IsOpen ? 1.0 : 0.0);
        UpdateVisualAppearance();
        RebuildActions();
        ApplyAnimationState();

        if (IsOpen && _isAttached)
            HookEscapeKey();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        ActualThemeVariantChanged += OnThemeVariantChanged;
        UpdateVisualAppearance();
        RebuildActions();

        if (IsOpen)
        {
            _openSpring.Snap(1.0);
            ApplyAnimationState();
            HookEscapeKey();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _isAttached = false;
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        UnhookEscapeKey();
        _springRunning = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e)
    {
        UpdateVisualAppearance();
        RebuildActions();
    }

    private void OnActionsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (object? oldObj in e.OldItems)
            {
                if (oldObj is GlassDialogAction oldAction)
                    oldAction.Changed -= OnActionChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (object? newObj in e.NewItems)
            {
                if (newObj is GlassDialogAction newAction)
                    newAction.Changed += OnActionChanged;
            }
        }

        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            for (int i = 0; i < Actions.Count; i++)
            {
                Actions[i].Changed -= OnActionChanged;
                Actions[i].Changed += OnActionChanged;
            }
        }

        RebuildActions();
    }

    private void OnActionChanged(object? sender, EventArgs e) => RebuildActions();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsOpenProperty)
        {
            bool open = IsOpen;
            if (open)
            {
                if (_rootOverlay is not null)
                {
                    _rootOverlay.IsVisible = true;
                    _rootOverlay.IsHitTestVisible = true;
                }

                HookEscapeKey();
                _openSpring.Target = 1.0;

                if (!_isAttached || TopLevel.GetTopLevel(this) is null)
                {
                    _openSpring.Snap(1.0);
                    ApplyAnimationState();
                }
                else
                {
                    StartSpringLoop();
                }

                Opened?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                UnhookEscapeKey();
                _openSpring.Target = 0.0;

                if (!_isAttached || TopLevel.GetTopLevel(this) is null)
                {
                    _openSpring.Snap(0.0);
                    ApplyAnimationState();
                }
                else
                {
                    StartSpringLoop();
                }

                Closed?.Invoke(this, EventArgs.Empty);
            }
        }
        else if (change.Property == TitleProperty
                 || change.Property == MessageProperty
                 || change.Property == BodyContentProperty
                 || change.Property == DialogWidthProperty
                 || change.Property == CornerRadiusProperty
                 || change.Property == ShowBackdropScrimProperty)
        {
            UpdateVisualAppearance();
        }
        else if (change.Property == AccentColorProperty)
        {
            RebuildActions();
        }
    }

    private void UpdateVisualAppearance()
    {
        bool dark = GlassPalette.IsDark(this);
        bool hasTitle = !string.IsNullOrEmpty(Title);
        bool hasMessage = !string.IsNullOrEmpty(Message);
        bool hasBody = BodyContent is not null;
        bool hasHeader = hasTitle || hasMessage || hasBody;
        bool hasActions = Actions.Count > 0;

        if (_scrim is not null)
        {
            _scrim.IsVisible = ShowBackdropScrim;
            _scrim.Background = ShowBackdropScrim
                ? new SolidColorBrush(GlassPalette.ModalScrim(dark))
                : Brushes.Transparent;
        }

        if (_cardSurface is not null)
        {
            if (DialogWidth > 0 && !double.IsNaN(DialogWidth))
            {
                _cardSurface.Width = DialogWidth;
                _cardSurface.MinWidth = Math.Min(280.0, DialogWidth);
                _cardSurface.MaxWidth = DialogWidth;
            }
            else
            {
                _cardSurface.Width = double.NaN;
                _cardSurface.MinWidth = 280.0;
                _cardSurface.MaxWidth = 320.0;
            }

            _cardSurface.CornerRadius = CornerRadius;
            _cardSurface.CornerSmoothing = 1.0;
            _cardSurface.IsOverlayPlatter = true;
        }

        if (_headerStack is not null)
        {
            _headerStack.IsVisible = hasHeader;
            _headerStack.Margin = hasActions
                ? new Thickness(30, 22, 30, 6)
                : new Thickness(30, 22, 30, 22);
        }

        if (_titleBlock is not null)
        {
            _titleBlock.IsVisible = hasTitle;
            _titleBlock.Foreground = new SolidColorBrush(GlassPalette.Label(dark));
        }

        if (_messageBlock is not null)
        {
            _messageBlock.IsVisible = hasMessage;
            _messageBlock.Margin = hasTitle ? new Thickness(0, 7.5, 0, 0) : default;
            _messageBlock.Foreground = new SolidColorBrush(GlassPalette.SecondaryLabel(dark));
        }

        if (_bodyPresenter is not null)
        {
            _bodyPresenter.IsVisible = hasBody;
            _bodyPresenter.Margin = (hasTitle || hasMessage) ? new Thickness(0, 8, 0, 0) : default;
            _bodyPresenter.Foreground = new SolidColorBrush(GlassPalette.SecondaryLabel(dark));
        }

        if (_actionsHost is not null)
        {
            _actionsHost.Margin = hasHeader
                ? new Thickness(16, 14, 16, 16)
                : new Thickness(16, 20, 16, 16);
        }
    }

    private void RebuildActions()
    {
        if (_actionsHost is null)
            return;

        _actionsHost.Children.Clear();
        int count = Actions.Count;
        _actionsHost.IsVisible = count > 0;
        UpdateVisualAppearance();
        if (count == 0)
            return;

        bool dark = GlassPalette.IsDark(this);

        if (count == 2)
        {
            var rowGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(1, GridUnitType.Star),
                    new ColumnDefinition(1, GridUnitType.Star)
                },
                ColumnSpacing = 8.0,
                ClipToBounds = false
            };

            for (int i = 0; i < 2; i++)
            {
                var btn = CreateActionButton(Actions[i], dark);
                Grid.SetColumn(btn, i);
                rowGrid.Children.Add(btn);
            }

            _actionsHost.Children.Add(rowGrid);
        }
        else
        {
            var stack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Spacing = 8.0,
                ClipToBounds = false
            };

            for (int i = 0; i < count; i++)
                stack.Children.Add(CreateActionButton(Actions[i], dark));

            _actionsHost.Children.Add(stack);
        }
    }

    private Button CreateActionButton(GlassDialogAction action, bool dark)
    {
        bool enabled = action.IsEnabled;
        bool isProminentFill = enabled && action.IsPrimary && !action.IsDestructive;

        Color restBg;
        Color hoverBg;
        Color pressBg;
        Color fgColor;

        if (isProminentFill)
        {
            Color fill = AccentColor ?? GlassPalette.Accent(dark);
            restBg = fill;
            hoverBg = GlassPalette.WithAlpha(fill, (byte)Math.Round(fill.A * 0.85));
            pressBg = GlassPalette.WithAlpha(fill, (byte)Math.Round(fill.A * 0.40));
            fgColor = GlassPalette.ContrastForeground(fill);
        }
        else
        {
            restBg = GlassPalette.AlertNeutralCapsule(dark);
            hoverBg = dark
                ? Color.FromArgb(84, 120, 120, 128)
                : Color.FromArgb(40, 118, 118, 128);
            pressBg = GlassPalette.AlertNeutralCapsulePressed(dark);

            if (!enabled)
                fgColor = GlassPalette.TertiaryLabel(dark);
            else if (action.IsDestructive)
                fgColor = GlassPalette.Red(dark);
            else
                fgColor = GlassPalette.Label(dark);
        }

        IBrush restBrush = new SolidColorBrush(restBg);
        IBrush hoverBrush = new SolidColorBrush(hoverBg);
        IBrush pressBrush = new SolidColorBrush(pressBg);
        IBrush fgBrush = new SolidColorBrush(fgColor);
        FontWeight weight = action.IsPrimary ? FontWeight.SemiBold : FontWeight.Medium;
        string text = action.Label ?? string.Empty;

        var button = new Button
        {
            Height = 48.0,
            MinHeight = 48.0,
            MinWidth = 0.0,
            Padding = new Thickness(0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(999),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = restBrush,
            Foreground = fgBrush,
            FontSize = 17.0,
            FontWeight = weight,
            IsEnabled = enabled,
            Cursor = enabled ? new Cursor(StandardCursorType.Hand) : null,
            Template = new FuncControlTemplate<Button>((_, _) => new Border
            {
                Height = 48.0,
                MinHeight = 48.0,
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(16, 0),
                [!Border.BackgroundProperty] = new TemplateBinding(TemplatedControl.BackgroundProperty),
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 17.0,
                    FontWeight = weight,
                    Foreground = fgBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                }
            })
        };

        if (enabled)
        {
            button.PropertyChanged += (_, args) =>
            {
                if (args.Property == Button.IsPressedProperty || args.Property == InputElement.IsPointerOverProperty)
                {
                    button.Background = button.IsPressed
                        ? pressBrush
                        : (button.IsPointerOver ? hoverBrush : restBrush);
                }
            };
        }

        button.Click += (_, _) =>
        {
            action.Invoke();
            SetCurrentValue(IsOpenProperty, false);
        };

        return button;
    }

    private void OnScrimPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsOpen || !DismissOnBackdropClick)
            return;

        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        SetCurrentValue(IsOpenProperty, false);
        e.Handled = true;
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

    // --- VSync Spring Entrance/Exit Animation ---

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

        bool active = _openSpring.Step(dt);
        ApplyAnimationState();

        if (active && TopLevel.GetTopLevel(this) is { } topLevel)
            topLevel.RequestAnimationFrame(OnAnimationFrame);
        else
            _springRunning = false;
    }

    private void ApplyAnimationState()
    {
        double p = Math.Clamp(_openSpring.Value, 0.0, 1.15);
        bool visible = IsOpen || p > 0.005;

        IsHitTestVisible = IsOpen;
        if (_rootOverlay is not null)
        {
            _rootOverlay.IsVisible = visible;
            _rootOverlay.IsHitTestVisible = IsOpen;
        }

        if (_scrim is not null)
            _scrim.Opacity = Math.Clamp(p, 0.0, 1.0);

        if (_cardSurface is not null)
        {
            double clampedOpacity = p >= 0.95 ? 1.0 : Math.Clamp(p * 1.25, 0.0, 1.0);
            double scale = 0.90 + 0.10 * p;
            _cardSurface.Opacity = clampedOpacity;
            _cardSurface.RenderTransform = Math.Abs(scale - 1.0) < 0.0005
                ? null
                : new ScaleTransform(scale, scale);
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassDialog>((parent, scope) =>
        {
            var scrim = new Border
            {
                Name = "PART_Scrim",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            }.RegisterInNameScope(scope);

            var titleBlock = new TextBlock
            {
                Name = "PART_TitleBlock",
                FontSize = 17.0,
                FontWeight = FontWeight.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                HorizontalAlignment = HorizontalAlignment.Left,
                [!TextBlock.TextProperty] = new TemplateBinding(TitleProperty)
            }.RegisterInNameScope(scope);

            var messageBlock = new TextBlock
            {
                Name = "PART_MessageBlock",
                FontSize = 15.0,
                LineHeight = 20.0,
                TextWrapping = TextWrapping.Wrap,
                HorizontalAlignment = HorizontalAlignment.Left,
                [!TextBlock.TextProperty] = new TemplateBinding(MessageProperty)
            }.RegisterInNameScope(scope);

            var bodyPresenter = new ContentPresenter
            {
                Name = "PART_BodyPresenter",
                FontSize = 15.0,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                IsVisible = false,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(BodyContentProperty)
            }.RegisterInNameScope(scope);

            var headerStack = new StackPanel
            {
                Name = "PART_HeaderStack",
                Orientation = Orientation.Vertical,
                Spacing = 0.0,
                Margin = new Thickness(30, 22, 30, 6),
                Children = { titleBlock, messageBlock, bodyPresenter }
            }.RegisterInNameScope(scope);

            var actionsHost = new Panel
            {
                Name = "PART_ActionsHost",
                Margin = new Thickness(16, 14, 16, 16),
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var contentStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Spacing = 0.0,
                ClipToBounds = false,
                Children = { headerStack, actionsHost }
            };

            var cardSurface = new GlassChromeSurface
            {
                Name = "PART_CardSurface",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransformOrigin = RelativePoint.Center,
                CornerRadius = new CornerRadius(34),
                CornerSmoothing = 1.0,
                IsOverlayPlatter = true,
                ClipToBounds = false,
                Content = contentStack
            }.RegisterInNameScope(scope);

            var rootOverlay = new Grid
            {
                Name = "PART_RootOverlay",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                ClipToBounds = false,
                IsVisible = false,
                Children = { scrim, cardSurface }
            }.RegisterInNameScope(scope);

            return rootOverlay;
        });
}
