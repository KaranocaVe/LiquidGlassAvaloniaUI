using System;
using System.Collections.Generic;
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
/// Represents an interactive menu item inside a <see cref="GlassMenu"/> or <see cref="GlassPullDownButton"/>.
/// </summary>
public class GlassMenuItem : AvaloniaObject
{
    public static readonly StyledProperty<string?> HeaderProperty =
        AvaloniaProperty.Register<GlassMenuItem, string?>(nameof(Header), null);

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<GlassMenuItem, string?>(nameof(Subtitle), null);

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<GlassMenuItem, object?>(nameof(Icon), null);

    public static readonly StyledProperty<string?> InputGestureProperty =
        AvaloniaProperty.Register<GlassMenuItem, string?>(nameof(InputGesture), null);

    public static readonly StyledProperty<bool> IsDestructiveProperty =
        AvaloniaProperty.Register<GlassMenuItem, bool>(nameof(IsDestructive), false);

    public static readonly StyledProperty<bool> IsCheckedProperty =
        AvaloniaProperty.Register<GlassMenuItem, bool>(nameof(IsChecked), false);

    public static readonly StyledProperty<bool> IsEnabledProperty =
        AvaloniaProperty.Register<GlassMenuItem, bool>(nameof(IsEnabled), true);

    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<GlassMenuItem, ICommand?>(nameof(Command), null);

    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<GlassMenuItem, object?>(nameof(CommandParameter), null);

    public event EventHandler? Click;
    internal event EventHandler? Changed;

    public string? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public string? Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string? InputGesture
    {
        get => GetValue(InputGestureProperty);
        set => SetValue(InputGestureProperty, value);
    }

    public bool IsDestructive
    {
        get => GetValue(IsDestructiveProperty);
        set => SetValue(IsDestructiveProperty, value);
    }

    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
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
        if (!IsEnabled)
            return;

        Click?.Invoke(this, EventArgs.Empty);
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
/// Renders a subtle 0.5px horizontal divider inside a <see cref="GlassMenu"/>.
/// </summary>
public sealed class GlassMenuDivider : GlassMenuItem
{
}

/// <summary>
/// Renders an 11pt uppercase section header inside a <see cref="GlassMenu"/>.
/// </summary>
public sealed class GlassMenuLabel : GlassMenuItem
{
}

/// <summary>
/// Floating Apple iOS 26/27 Liquid Glass menu platter (250pt wide, 30pt G² continuous corners,
/// backed by <see cref="GlassChromeSurface"/>) hosting 44pt interactive rows with rounded hover/press
/// capsules, checkmarks, subtitles, right-aligned shortcuts, icons, destructive red tint, dividers,
/// and uppercase section labels.
/// </summary>
public class GlassMenu : TemplatedControl
{
    public static readonly StyledProperty<double> MenuWidthProperty =
        AvaloniaProperty.Register<GlassMenu, double>(nameof(MenuWidth), 250.0);

    public static readonly StyledProperty<Color?> AccentColorProperty =
        AvaloniaProperty.Register<GlassMenu, Color?>(nameof(AccentColor), null);

    static GlassMenu()
    {
        CornerRadiusProperty.OverrideDefaultValue<GlassMenu>(new CornerRadius(30));
        ClipToBoundsProperty.OverrideDefaultValue<GlassMenu>(false);
        TemplateProperty.OverrideDefaultValue<GlassMenu>(CreateDefaultTemplate());
    }

    public event EventHandler<GlassMenuItem>? ItemClicked;

    private readonly List<ContentPresenter> _activeIconPresenters = new();
    private AvaloniaList<GlassMenuItem>? _externalItems;
    private GlassChromeSurface? _glassSurface;
    private StackPanel? _itemsHost;

    public GlassMenu()
    {
        Items.CollectionChanged += OnItemsCollectionChanged;
    }

    [Content]
    public AvaloniaList<GlassMenuItem> Items { get; } = new();

    public double MenuWidth
    {
        get => GetValue(MenuWidthProperty);
        set => SetValue(MenuWidthProperty, value);
    }

    public Color? AccentColor
    {
        get => GetValue(AccentColorProperty);
        set => SetValue(AccentColorProperty, value);
    }

    private AvaloniaList<GlassMenuItem> EffectiveItems => _externalItems ?? Items;

    internal void BindExternalItems(AvaloniaList<GlassMenuItem>? source)
    {
        if (ReferenceEquals(_externalItems, source))
            return;

        UnsubscribeItemList(EffectiveItems);
        _externalItems = source;
        SubscribeItemList(EffectiveItems);
        RebuildRows();
    }

    private void SubscribeItemList(AvaloniaList<GlassMenuItem> list)
    {
        list.CollectionChanged -= OnItemsCollectionChanged;
        list.CollectionChanged += OnItemsCollectionChanged;
        for (int i = 0; i < list.Count; i++)
        {
            list[i].Changed -= OnMenuItemChanged;
            list[i].Changed += OnMenuItemChanged;
        }
    }

    private void UnsubscribeItemList(AvaloniaList<GlassMenuItem> list)
    {
        list.CollectionChanged -= OnItemsCollectionChanged;
        for (int i = 0; i < list.Count; i++)
            list[i].Changed -= OnMenuItemChanged;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _glassSurface = e.NameScope.Find<GlassChromeSurface>("PART_GlassSurface");
        _itemsHost = e.NameScope.Find<StackPanel>("PART_ItemsHost");

        UpdateSurfaceTheme();
        RebuildRows();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeVariantChanged;
        UpdateSurfaceTheme();
        RebuildRows();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e)
    {
        UpdateSurfaceTheme();
        RebuildRows();
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (object? oldObj in e.OldItems)
            {
                if (oldObj is GlassMenuItem oldItem)
                    oldItem.Changed -= OnMenuItemChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (object? newObj in e.NewItems)
            {
                if (newObj is GlassMenuItem newItem)
                    newItem.Changed += OnMenuItemChanged;
            }
        }

        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            var list = EffectiveItems;
            for (int i = 0; i < list.Count; i++)
            {
                list[i].Changed -= OnMenuItemChanged;
                list[i].Changed += OnMenuItemChanged;
            }
        }

        RebuildRows();
    }

    private void OnMenuItemChanged(object? sender, EventArgs e) => RebuildRows();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == MenuWidthProperty || change.Property == CornerRadiusProperty)
            UpdateSurfaceTheme();
        else if (change.Property == AccentColorProperty)
            RebuildRows();
    }

    private void UpdateSurfaceTheme()
    {
        if (_glassSurface is null)
            return;

        _glassSurface.Width = MenuWidth;
        _glassSurface.CornerRadius = CornerRadius;
        _glassSurface.CornerSmoothing = 1.0;
        _glassSurface.IsOverlayPlatter = true;
    }

    private void RebuildRows()
    {
        // Detach any visual icons before clearing rows so Control icons can be cleanly re-attached.
        for (int i = 0; i < _activeIconPresenters.Count; i++)
            _activeIconPresenters[i].Content = null;
        _activeIconPresenters.Clear();

        if (_itemsHost is null)
            return;

        _itemsHost.Children.Clear();

        var list = EffectiveItems;
        if (list.Count == 0)
            return;

        bool dark = GlassPalette.IsDark(this);
        Color labelColor = GlassPalette.Label(dark);
        Color secondaryColor = GlassPalette.SecondaryLabel(dark);
        Color dividerColor = GlassPalette.Divider(dark);
        Color redColor = GlassPalette.Red(dark);
        Color accentColor = AccentColor ?? GlassPalette.Accent(dark);

        bool hasAnyChecked = false;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] is not GlassMenuDivider and not GlassMenuLabel && list[i].IsChecked)
            {
                hasAnyChecked = true;
                break;
            }
        }

        IBrush labelBrush = new SolidColorBrush(labelColor);
        IBrush secondaryBrush = new SolidColorBrush(secondaryColor);
        IBrush dividerBrush = new SolidColorBrush(dividerColor);
        IBrush redBrush = new SolidColorBrush(redColor);
        IBrush accentBrush = new SolidColorBrush(accentColor);

        for (int i = 0; i < list.Count; i++)
        {
            GlassMenuItem item = list[i];

            if (item is GlassMenuDivider)
            {
                _itemsHost.Children.Add(new Border
                {
                    Height = 0.5,
                    Margin = new Thickness(12, 5),
                    Background = dividerBrush,
                    IsHitTestVisible = false
                });
                continue;
            }

            if (item is GlassMenuLabel)
            {
                _itemsHost.Children.Add(new TextBlock
                {
                    Text = (item.Header ?? string.Empty).ToUpperInvariant(),
                    FontSize = 11.0,
                    FontWeight = FontWeight.SemiBold,
                    LetterSpacing = 0.6,
                    Foreground = secondaryBrush,
                    Margin = new Thickness(12, 8, 12, 4),
                    IsHitTestVisible = false
                });
                continue;
            }

            _itemsHost.Children.Add(BuildInteractiveRow(
                item,
                dark,
                hasAnyChecked,
                labelBrush,
                secondaryBrush,
                redBrush,
                accentBrush,
                redColor));
        }
    }

    private Control BuildInteractiveRow(
        GlassMenuItem item,
        bool dark,
        bool hasAnyChecked,
        IBrush labelBrush,
        IBrush secondaryBrush,
        IBrush redBrush,
        IBrush accentBrush,
        Color redColor)
    {
        IBrush primaryFg = item.IsDestructive ? redBrush : labelBrush;
        IBrush checkBrush = item.IsDestructive ? redBrush : accentBrush;

        var rowGrid = new Grid
        {
            ColumnDefinitions = ColumnDefinitions.Parse("Auto,*,Auto,Auto"),
            ColumnSpacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center
        };

        if (hasAnyChecked)
        {
            var checkSlot = new Border
            {
                Width = 16.0,
                Height = 16.0,
                VerticalAlignment = VerticalAlignment.Center,
                Child = item.IsChecked ? GlassIcons.Checkmark(13.0, checkBrush) : null
            };
            Grid.SetColumn(checkSlot, 0);
            rowGrid.Children.Add(checkSlot);
        }

        var textStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 1.0,
            VerticalAlignment = VerticalAlignment.Center
        };
        textStack.Children.Add(new TextBlock
        {
            Text = item.Header ?? string.Empty,
            FontSize = 15.0,
            FontWeight = item.IsChecked ? FontWeight.Medium : FontWeight.Normal,
            Foreground = primaryFg,
            TextTrimming = TextTrimming.CharacterEllipsis
        });

        if (!string.IsNullOrEmpty(item.Subtitle))
        {
            textStack.Children.Add(new TextBlock
            {
                Text = item.Subtitle,
                FontSize = 12.0,
                Foreground = secondaryBrush,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
        }

        Grid.SetColumn(textStack, 1);
        rowGrid.Children.Add(textStack);

        if (!string.IsNullOrEmpty(item.InputGesture))
        {
            var gestureText = new TextBlock
            {
                Text = item.InputGesture,
                FontSize = 13.0,
                Foreground = secondaryBrush,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0)
            };
            Grid.SetColumn(gestureText, 2);
            rowGrid.Children.Add(gestureText);
        }

        if (item.Icon is not null)
        {
            var iconPresenter = new ContentPresenter
            {
                Content = item.Icon,
                Foreground = primaryFg,
                FontSize = 16.0,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            _activeIconPresenters.Add(iconPresenter);
            Grid.SetColumn(iconPresenter, 3);
            rowGrid.Children.Add(iconPresenter);
        }

        var rowBorder = new Border
        {
            MinHeight = 44.0,
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(12, 8),
            Background = Brushes.Transparent,
            Opacity = item.IsEnabled ? 1.0 : 0.40,
            IsHitTestVisible = item.IsEnabled,
            Cursor = item.IsEnabled ? new Cursor(StandardCursorType.Hand) : null,
            Child = rowGrid
        };

        if (item.IsEnabled)
        {
            IBrush hoverBrush = new SolidColorBrush(
                item.IsDestructive ? GlassPalette.WithAlpha(redColor, (byte)(dark ? 42 : 24)) : GlassPalette.HoverOverlay(dark));
            IBrush pressBrush = new SolidColorBrush(
                item.IsDestructive ? GlassPalette.WithAlpha(redColor, (byte)(dark ? 68 : 44)) : GlassPalette.PressOverlay(dark));

            bool isOver = false;
            bool isPressed = false;

            rowBorder.PointerEntered += (_, _) =>
            {
                isOver = true;
                rowBorder.Background = isPressed ? pressBrush : hoverBrush;
            };

            rowBorder.PointerExited += (_, _) =>
            {
                isOver = false;
                if (!isPressed)
                    rowBorder.Background = Brushes.Transparent;
            };

            rowBorder.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(rowBorder).Properties.IsLeftButtonPressed)
                    return;
                isPressed = true;
                rowBorder.Background = pressBrush;
                e.Handled = true;
            };

            rowBorder.PointerReleased += (_, e) =>
            {
                if (!isPressed)
                    return;

                isPressed = false;
                rowBorder.Background = isOver ? hoverBrush : Brushes.Transparent;

                Point pt = e.GetPosition(rowBorder);
                if (pt.X >= 0 && pt.Y >= 0 && pt.X <= rowBorder.Bounds.Width && pt.Y <= rowBorder.Bounds.Height)
                {
                    item.Invoke();
                    ItemClicked?.Invoke(this, item);
                    e.Handled = true;
                }
            };

            rowBorder.PointerCaptureLost += (_, _) =>
            {
                isPressed = false;
                rowBorder.Background = isOver ? hoverBrush : Brushes.Transparent;
            };
        }

        return rowBorder;
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassMenu>((parent, scope) =>
        {
            var itemsHost = new StackPanel
            {
                Name = "PART_ItemsHost",
                Orientation = Orientation.Vertical,
                Spacing = 2.0,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var glassSurface = new GlassChromeSurface
            {
                Name = "PART_GlassSurface",
                CornerRadius = new CornerRadius(30),
                CornerSmoothing = 1.0,
                IsOverlayPlatter = true,
                Padding = new Thickness(8),
                ClipToBounds = false,
                Content = itemsHost
            }.RegisterInNameScope(scope);

            return glassSurface;
        });
}

/// <summary>
/// Apple iOS 26/27 Liquid Glass pull-down button wrapping a <see cref="GlassButton"/> trigger
/// that opens an anchored transparent overlay <see cref="Popup"/> hosting a floating <see cref="GlassMenu"/>.
/// Selecting an item executes its command/event and dismisses the menu automatically.
/// </summary>
public class GlassPullDownButton : TemplatedControl
{
    public static readonly StyledProperty<object?> LabelProperty =
        AvaloniaProperty.Register<GlassPullDownButton, object?>(nameof(Label), null);

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<GlassPullDownButton, object?>(nameof(Icon), null);

    public static readonly StyledProperty<GlassButtonStyle> ButtonStyleProperty =
        AvaloniaProperty.Register<GlassPullDownButton, GlassButtonStyle>(nameof(ButtonStyle), GlassButtonStyle.Regular);

    public static readonly StyledProperty<GlassButtonSize> ButtonSizeProperty =
        AvaloniaProperty.Register<GlassPullDownButton, GlassButtonSize>(nameof(ButtonSize), GlassButtonSize.Medium);

    public static readonly StyledProperty<Color?> AccentColorProperty =
        AvaloniaProperty.Register<GlassPullDownButton, Color?>(nameof(AccentColor), null);

    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<GlassPullDownButton, bool>(
            nameof(IsOpen),
            false,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> MenuWidthProperty =
        AvaloniaProperty.Register<GlassPullDownButton, double>(nameof(MenuWidth), 250.0);

    public static readonly StyledProperty<GlassPlacement> PlacementProperty =
        AvaloniaProperty.Register<GlassPullDownButton, GlassPlacement>(nameof(Placement), GlassPlacement.Bottom);

    static GlassPullDownButton()
    {
        ClipToBoundsProperty.OverrideDefaultValue<GlassPullDownButton>(false);
        TemplateProperty.OverrideDefaultValue<GlassPullDownButton>(CreateDefaultTemplate());
    }

    public event EventHandler? Opened;
    public event EventHandler? Closed;

    private GlassButton? _triggerButton;
    private ContentPresenter? _iconPresenter;
    private ContentPresenter? _labelPresenter;
    private Popup? _popup;
    private GlassMenu? _menu;

    private SpringScalar _popSpring = new(stiffness: 420.0, dampingRatio: 0.72, epsilon: 0.002);
    private bool _springRunning;
    private TimeSpan _lastFrameTime;
    private bool _applyingTemplate;
    private TopLevel? _hookedTopLevel;

    [Content]
    public AvaloniaList<GlassMenuItem> Items { get; } = new();

    public object? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public GlassButtonStyle ButtonStyle
    {
        get => GetValue(ButtonStyleProperty);
        set => SetValue(ButtonStyleProperty, value);
    }

    public GlassButtonSize ButtonSize
    {
        get => GetValue(ButtonSizeProperty);
        set => SetValue(ButtonSizeProperty, value);
    }

    public Color? AccentColor
    {
        get => GetValue(AccentColorProperty);
        set => SetValue(AccentColorProperty, value);
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public double MenuWidth
    {
        get => GetValue(MenuWidthProperty);
        set => SetValue(MenuWidthProperty, value);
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
        _triggerButton = e.NameScope.Find<GlassButton>("PART_TriggerButton");
        _iconPresenter = e.NameScope.Find<ContentPresenter>("PART_IconPresenter");
        _labelPresenter = e.NameScope.Find<ContentPresenter>("PART_LabelPresenter");
        _popup = e.NameScope.Find<Popup>("PART_Popup");
        _menu = e.NameScope.Find<GlassMenu>("PART_Menu");

        if (_popup is not null)
            _popup.PlacementTarget = this;

        if (_menu is not null)
            _menu.BindExternalItems(Items);

        HookTemplateEvents();
        _applyingTemplate = true;
        try
        {
            SyncTriggerAndPopup();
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
        SyncTriggerAndPopup();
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

    private void OnThemeVariantChanged(object? sender, EventArgs e) => SyncTriggerAndPopup();

    private void HookTemplateEvents()
    {
        if (_triggerButton is not null)
            _triggerButton.Click += OnTriggerButtonClick;
        if (_popup is not null)
        {
            _popup.Opened += OnPopupOpened;
            _popup.Closed += OnPopupClosed;
        }
        if (_menu is not null)
            _menu.ItemClicked += OnMenuItemClicked;
    }

    private void UnhookTemplateEvents()
    {
        if (_triggerButton is not null)
            _triggerButton.Click -= OnTriggerButtonClick;
        if (_popup is not null)
        {
            _popup.Opened -= OnPopupOpened;
            _popup.Closed -= OnPopupClosed;
        }
        if (_menu is not null)
            _menu.ItemClicked -= OnMenuItemClicked;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsOpenProperty)
        {
            if (_popup is not null && _popup.IsOpen != IsOpen)
                _popup.IsOpen = IsOpen;
        }
        else if (change.Property == LabelProperty
                 || change.Property == IconProperty
                 || change.Property == ButtonStyleProperty
                 || change.Property == ButtonSizeProperty
                 || change.Property == AccentColorProperty
                 || change.Property == MenuWidthProperty
                 || change.Property == PlacementProperty)
        {
            SyncTriggerAndPopup();
        }
    }

    private void SyncTriggerAndPopup()
    {
        if (_iconPresenter is not null)
            _iconPresenter.IsVisible = Icon is not null;

        if (_labelPresenter is not null)
            _labelPresenter.IsVisible = Label is not null;

        if (_triggerButton is not null)
        {
            _triggerButton.ButtonStyle = ButtonStyle;
            _triggerButton.ButtonSize = ButtonSize;
            _triggerButton.AccentColor = AccentColor;
        }

        if (_menu is not null)
        {
            _menu.MenuWidth = MenuWidth;
            _menu.AccentColor = AccentColor;
        }

        if (_popup is not null)
        {
            _popup.Placement = MapPlacement(Placement);
            (_popup.HorizontalOffset, _popup.VerticalOffset) = ResolvePlacementOffset(Placement, 8.0);
            if (_popup.IsOpen != IsOpen)
                _popup.IsOpen = IsOpen;
        }
    }

    private void OnTriggerButtonClick(object? sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsOpenProperty, !IsOpen);
    }

    private void OnMenuItemClicked(object? sender, GlassMenuItem item)
    {
        SetCurrentValue(IsOpenProperty, false);
    }

    private void OnPopupOpened(object? sender, EventArgs e)
    {
        SetCurrentValue(IsOpenProperty, true);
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
        if (_menu is null)
            return;

        double p = Math.Clamp(_popSpring.Value, 0.0, 1.15);
        double scale = 0.92 + 0.08 * p;
        _menu.Opacity = Math.Clamp(p * 1.35, 0.0, 1.0);
        _menu.RenderTransform = Math.Abs(scale - 1.0) < 0.0005
            ? null
            : new ScaleTransform(scale, scale);
    }

    internal static PlacementMode MapPlacement(GlassPlacement placement) => placement switch
    {
        GlassPlacement.Top => PlacementMode.Top,
        GlassPlacement.Left => PlacementMode.Left,
        GlassPlacement.Right => PlacementMode.Right,
        _ => PlacementMode.Bottom
    };

    internal static (double Horizontal, double Vertical) ResolvePlacementOffset(GlassPlacement placement, double gap) => placement switch
    {
        GlassPlacement.Top => (0.0, -gap),
        GlassPlacement.Left => (-gap, 0.0),
        GlassPlacement.Right => (gap, 0.0),
        _ => (0.0, gap)
    };

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassPullDownButton>((parent, scope) =>
        {
            var iconPresenter = new ContentPresenter
            {
                Name = "PART_IconPresenter",
                VerticalAlignment = VerticalAlignment.Center,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(IconProperty)
            }.RegisterInNameScope(scope);

            var labelPresenter = new ContentPresenter
            {
                Name = "PART_LabelPresenter",
                VerticalAlignment = VerticalAlignment.Center,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(LabelProperty)
            }.RegisterInNameScope(scope);

            var triggerContent = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6.0,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Children = { iconPresenter, labelPresenter }
            };

            var triggerButton = new GlassButton
            {
                Name = "PART_TriggerButton",
                Content = triggerContent
            }.RegisterInNameScope(scope);

            var menu = new GlassMenu
            {
                Name = "PART_Menu",
                RenderTransformOrigin = RelativePoint.Center
            }.RegisterInNameScope(scope);

            var popupHost = new Border
            {
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Child = menu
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
                Children = { triggerButton, popup }
            };
        });
}
