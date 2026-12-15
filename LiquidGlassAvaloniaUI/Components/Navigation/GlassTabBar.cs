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
using SkiaSharp;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Represents a single tab entry inside a <see cref="GlassTabBar"/>.
/// </summary>
public class GlassTabItem : AvaloniaObject
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<GlassTabItem, string?>(nameof(Label), null);

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<GlassTabItem, object?>(nameof(Icon), null);

    public static readonly StyledProperty<int> BadgeCountProperty =
        AvaloniaProperty.Register<GlassTabItem, int>(nameof(BadgeCount), 0);

    public static readonly StyledProperty<object?> TagProperty =
        AvaloniaProperty.Register<GlassTabItem, object?>(nameof(Tag), null);

    public static readonly StyledProperty<bool> IsEnabledProperty =
        AvaloniaProperty.Register<GlassTabItem, bool>(nameof(IsEnabled), true);

    internal event EventHandler? Changed;

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public int BadgeCount
    {
        get => GetValue(BadgeCountProperty);
        set => SetValue(BadgeCountProperty, value);
    }

    public object? Tag
    {
        get => GetValue(TagProperty);
        set => SetValue(TagProperty, value);
    }

    public bool IsEnabled
    {
        get => GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>
/// Event arguments raised when the active tab changes in a <see cref="GlassTabBar"/>.
/// </summary>
public sealed class GlassTabSelectionChangedEventArgs : EventArgs
{
    public GlassTabSelectionChangedEventArgs(int oldIndex, int newIndex, GlassTabItem? selectedItem)
    {
        OldIndex = oldIndex;
        NewIndex = newIndex;
        SelectedItem = selectedItem;
    }

    public int OldIndex { get; }
    public int NewIndex { get; }
    public GlassTabItem? SelectedItem { get; }
}

/// <summary>
/// Signature Apple iOS 27 floating Liquid Glass tab bar.
/// Uses <see cref="GlassChromeSurface"/> (CoreAnimation <c>glassFace</c> directional frost) for the
/// floating pill and detached Search/Compose orb, and lifts the selection pill on press/drag (or when
/// <see cref="IsLensLifted"/> is true) into an overhanging <c>_UILiquidLensView</c> magnifying lens
/// with outward backdrop warp, 5-tap spectral chromatic aberration, and <c>1.16×</c> warped selected content.
/// </summary>
public class GlassTabBar : TemplatedControl
{
    private const double CompactHeight = 44.0;
    private const double MinimizedDiameter = 52.0;
    private const double TrackPadding = 4.0;
    // Exact iOS 27 sleek lifted capsule expansion (+11pt H per side, +6pt V per side -> 66pt lens overhanging 62pt bar by 2pt each side)
    private const double LensExpandHorizontal = 11.0;
    private const double LensExpandVertical = 12.0;
    private const double ExtraOrbSpacing = 10.0;

    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<GlassTabBar, int>(
            nameof(SelectedIndex),
            0,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> BarHeightProperty =
        AvaloniaProperty.Register<GlassTabBar, double>(nameof(BarHeight), 62.0);

    public static readonly StyledProperty<bool> IsCompactProperty =
        AvaloniaProperty.Register<GlassTabBar, bool>(nameof(IsCompact), false);

    public static readonly StyledProperty<bool> IsMinimizedProperty =
        AvaloniaProperty.Register<GlassTabBar, bool>(
            nameof(IsMinimized),
            false,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<Color?> AccentColorProperty =
        AvaloniaProperty.Register<GlassTabBar, Color?>(nameof(AccentColor), null);

    public static readonly StyledProperty<object?> ExtraButtonContentProperty =
        AvaloniaProperty.Register<GlassTabBar, object?>(nameof(ExtraButtonContent), null);

    public static readonly StyledProperty<ICommand?> ExtraButtonCommandProperty =
        AvaloniaProperty.Register<GlassTabBar, ICommand?>(nameof(ExtraButtonCommand), null);

    public static readonly StyledProperty<object?> ExtraButtonCommandParameterProperty =
        AvaloniaProperty.Register<GlassTabBar, object?>(nameof(ExtraButtonCommandParameter), null);

    public static readonly StyledProperty<double> MergeRadiusProperty =
        AvaloniaProperty.Register<GlassTabBar, double>(nameof(MergeRadius), 0.0);

    public static readonly StyledProperty<bool> IsLensLiftedProperty =
        AvaloniaProperty.Register<GlassTabBar, bool>(
            nameof(IsLensLifted),
            false,
            defaultBindingMode: BindingMode.TwoWay);

    static GlassTabBar()
    {
        ClipToBoundsProperty.OverrideDefaultValue<GlassTabBar>(false);
        HorizontalAlignmentProperty.OverrideDefaultValue<GlassTabBar>(HorizontalAlignment.Center);
        TemplateProperty.OverrideDefaultValue<GlassTabBar>(CreateDefaultTemplate());
    }

    public event EventHandler<GlassTabSelectionChangedEventArgs>? SelectionChanged;
    public event EventHandler? ExtraButtonClick;
    public event EventHandler? MinimizedTapped;

    private readonly List<TabSlotVisual> _slotVisuals = new();

    private Grid? _barOuterGrid;
    private GlassChromeSurface? _barChrome;
    private GlassChromeSurface? _extraOrbChrome;
    private Grid? _trackHost;
    private UniformGrid? _tabsGrid;
    private Border? _restingPill;
    private GlassLensOverlay? _liftedLens;
    private Grid? _minimizedHost;
    private Border? _minimizedOverlay;
    private ContentPresenter? _minimizedIconPresenter;
    private Grid? _extraOrbHit;
    private Border? _extraOrbOverlay;
    private ContentPresenter? _extraOrbPresenter;

    // Physics springs (VSync driven)
    private SpringScalar _indicatorXSpring = new(stiffness: 380.0, dampingRatio: 0.82, epsilon: 0.15);
    private SpringScalar _liftSpring = new(stiffness: 400.0, dampingRatio: 0.74, epsilon: 0.005);
    private SpringScalar _stretchSpring = new(stiffness: 260.0, dampingRatio: 0.68, epsilon: 0.05);
    private SpringScalar _minimizeSpring = new(stiffness: 300.0, dampingRatio: 0.78, epsilon: 0.004);
    private SpringScalar _extraScaleSpring = new(stiffness: 420.0, dampingRatio: 0.62, epsilon: 0.001);

    private bool _springRunning;
    private TimeSpan _lastFrameTime;
    private bool _hasPositionedIndicator;
    private bool _isAttached;
    private double _lastExpandedBarWidth;

    private int? _activeTabPointerId;
    private TopLevel? _hookedTopLevel;
    private bool _isDraggingTabs;
    private double _pressStartX;
    private DateTime _pressStartTime;
    private bool _hasDraggedTabs;
    private double _tapBloomRemaining;
    private double _tapBloomMaxRemaining;

    private int? _extraPointerId;
    private bool _isExtraOver;
    private bool _isExtraPressed;

    private bool _isMinimizedOver;
    private bool _isMinimizedPressed;

    public GlassTabBar()
    {
        Items.CollectionChanged += OnItemsCollectionChanged;
        _extraScaleSpring.Snap(1.0);
    }

    [Content]
    public AvaloniaList<GlassTabItem> Items { get; } = new();

    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public double BarHeight
    {
        get => GetValue(BarHeightProperty);
        set => SetValue(BarHeightProperty, value);
    }

    public bool IsCompact
    {
        get => GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    public bool IsMinimized
    {
        get => GetValue(IsMinimizedProperty);
        set => SetValue(IsMinimizedProperty, value);
    }

    public Color? AccentColor
    {
        get => GetValue(AccentColorProperty);
        set => SetValue(AccentColorProperty, value);
    }

    public object? ExtraButtonContent
    {
        get => GetValue(ExtraButtonContentProperty);
        set => SetValue(ExtraButtonContentProperty, value);
    }

    public ICommand? ExtraButtonCommand
    {
        get => GetValue(ExtraButtonCommandProperty);
        set => SetValue(ExtraButtonCommandProperty, value);
    }

    public object? ExtraButtonCommandParameter
    {
        get => GetValue(ExtraButtonCommandParameterProperty);
        set => SetValue(ExtraButtonCommandParameterProperty, value);
    }

    public double MergeRadius
    {
        get => GetValue(MergeRadiusProperty);
        set => SetValue(MergeRadiusProperty, value);
    }

    public bool IsLensLifted
    {
        get => GetValue(IsLensLiftedProperty);
        set => SetValue(IsLensLiftedProperty, value);
    }

    private double ExpandedHeight => IsCompact
        ? (IsSet(BarHeightProperty) ? Math.Max(36.0, BarHeight) : CompactHeight)
        : Math.Max(40.0, BarHeight);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        UnhookTemplateEvents();
        base.OnApplyTemplate(e);

        _barOuterGrid = e.NameScope.Find<Grid>("PART_BarOuterGrid");
        _barChrome = e.NameScope.Find<GlassChromeSurface>("PART_BarChrome");
        _extraOrbChrome = e.NameScope.Find<GlassChromeSurface>("PART_ExtraOrbChrome");
        _trackHost = e.NameScope.Find<Grid>("PART_TrackHost");
        _tabsGrid = e.NameScope.Find<UniformGrid>("PART_TabsGrid");
        _restingPill = e.NameScope.Find<Border>("PART_RestingPill");
        _liftedLens = e.NameScope.Find<GlassLensOverlay>("PART_LiftedLens");
        _minimizedHost = e.NameScope.Find<Grid>("PART_MinimizedHost");
        _minimizedOverlay = e.NameScope.Find<Border>("PART_MinimizedOverlay");
        _minimizedIconPresenter = e.NameScope.Find<ContentPresenter>("PART_MinimizedIconPresenter");
        _extraOrbHit = e.NameScope.Find<Grid>("PART_ExtraOrbHit");
        _extraOrbOverlay = e.NameScope.Find<Border>("PART_ExtraOrbOverlay");
        _extraOrbPresenter = e.NameScope.Find<ContentPresenter>("PART_ExtraOrbPresenter");

        HookTemplateEvents();

        _liftSpring.Snap(IsLensLifted ? 1.0 : 0.0);
        _minimizeSpring.Snap(IsMinimized ? 1.0 : 0.0);
        _hasPositionedIndicator = false;

        RebuildTabSlots();
        UpdateBarStructureAndTheme();
        SyncIndicatorLayout(snapX: true);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        ActualThemeVariantChanged += OnThemeVariantChanged;
        UpdateBarStructureAndTheme();
        UpdateSlotStyles();
        SyncIndicatorLayout(snapX: !_hasPositionedIndicator);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _isAttached = false;
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        UnhookTopLevel();
        _activeTabPointerId = null;
        _isDraggingTabs = false;
        _extraPointerId = null;
        _springRunning = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e)
    {
        UpdateBarStructureAndTheme();
        UpdateSlotStyles();
        ApplyIndicatorVisuals();
    }

    private void HookTemplateEvents()
    {
        if (_barOuterGrid is not null)
            _barOuterGrid.PointerPressed += OnTrackPointerPressed;

        if (_trackHost is not null)
            _trackHost.SizeChanged += OnTrackHostSizeChanged;

        if (_minimizedHost is not null)
        {
            _minimizedHost.PointerEntered += OnMinimizedPointerEntered;
            _minimizedHost.PointerExited += OnMinimizedPointerExited;
            _minimizedHost.PointerPressed += OnMinimizedPointerPressed;
            _minimizedHost.PointerReleased += OnMinimizedPointerReleased;
        }

        if (_extraOrbHit is not null)
        {
            _extraOrbHit.PointerEntered += OnExtraPointerEntered;
            _extraOrbHit.PointerExited += OnExtraPointerExited;
            _extraOrbHit.PointerPressed += OnExtraPointerPressed;
            _extraOrbHit.PointerReleased += OnExtraPointerReleased;
            _extraOrbHit.PointerCaptureLost += OnExtraPointerCaptureLost;
        }
    }

    private void UnhookTemplateEvents()
    {
        if (_barOuterGrid is not null)
            _barOuterGrid.PointerPressed -= OnTrackPointerPressed;

        if (_trackHost is not null)
            _trackHost.SizeChanged -= OnTrackHostSizeChanged;

        if (_minimizedHost is not null)
        {
            _minimizedHost.PointerEntered -= OnMinimizedPointerEntered;
            _minimizedHost.PointerExited -= OnMinimizedPointerExited;
            _minimizedHost.PointerPressed -= OnMinimizedPointerPressed;
            _minimizedHost.PointerReleased -= OnMinimizedPointerReleased;
        }

        if (_extraOrbHit is not null)
        {
            _extraOrbHit.PointerEntered -= OnExtraPointerEntered;
            _extraOrbHit.PointerExited -= OnExtraPointerExited;
            _extraOrbHit.PointerPressed -= OnExtraPointerPressed;
            _extraOrbHit.PointerReleased -= OnExtraPointerReleased;
            _extraOrbHit.PointerCaptureLost -= OnExtraPointerCaptureLost;
        }
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
            foreach (object? o in e.OldItems)
                if (o is GlassTabItem oldItem) oldItem.Changed -= OnTabItemChanged;

        if (e.NewItems is not null)
            foreach (object? n in e.NewItems)
                if (n is GlassTabItem newItem) newItem.Changed += OnTabItemChanged;

        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                Items[i].Changed -= OnTabItemChanged;
                Items[i].Changed += OnTabItemChanged;
            }
        }

        RebuildTabSlots();
        UpdateBarStructureAndTheme();
        SyncIndicatorLayout(snapX: true);
    }

    private void OnTabItemChanged(object? sender, EventArgs e)
    {
        RebuildTabSlots();
        UpdateMinimizedIcon();
        UpdateSlotStyles();
        ApplyIndicatorVisuals();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SelectedIndexProperty)
        {
            int oldIdx = change.GetOldValue<int>();
            int newIdx = change.GetNewValue<int>();
            UpdateSlotStyles();
            UpdateMinimizedIcon();

            if (!_isDraggingTabs)
                MoveIndicatorToIndex(newIdx, snap: !_hasPositionedIndicator);
            else
                ApplyIndicatorVisuals();

            if (oldIdx != newIdx)
            {
                GlassTabItem? selected = newIdx >= 0 && newIdx < Items.Count ? Items[newIdx] : null;
                SelectionChanged?.Invoke(this, new GlassTabSelectionChangedEventArgs(oldIdx, newIdx, selected));
            }
        }
        else if (change.Property == IsCompactProperty || change.Property == BarHeightProperty)
        {
            RebuildTabSlots();
            UpdateBarStructureAndTheme();
            SyncIndicatorLayout(snapX: true);
        }
        else if (change.Property == IsMinimizedProperty)
        {
            bool minimized = IsMinimized;
            if (minimized && _barOuterGrid is not null && _barOuterGrid.Bounds.Width > MinimizedDiameter + 4.0)
                _lastExpandedBarWidth = _barOuterGrid.Bounds.Width;

            if (minimized && _isDraggingTabs)
                EndTabDrag();

            _minimizeSpring.Target = minimized ? 1.0 : 0.0;
            if (!_isAttached || TopLevel.GetTopLevel(this) is null)
            {
                _minimizeSpring.Snap(_minimizeSpring.Target);
                UpdateBarStructureAndTheme();
            }
            else
            {
                UpdateBarStructureAndTheme();
                StartSpringLoop();
            }
        }
        else if (change.Property == IsLensLiftedProperty)
        {
            double target = IsLensLifted ? 1.0 : 0.0;
            _liftSpring.Target = target;

            if (!_isDraggingTabs && (!_isAttached || !_hasPositionedIndicator || TopLevel.GetTopLevel(this) is null))
            {
                _liftSpring.Snap(target);
                UpdateSlotStyles();
                ApplyIndicatorVisuals();
            }
            else
            {
                StartSpringLoop();
            }
        }
        else if (change.Property == AccentColorProperty)
        {
            UpdateSlotStyles();
            UpdateMinimizedIcon();
            ApplyIndicatorVisuals();
        }
        else if (change.Property == ExtraButtonContentProperty || change.Property == MergeRadiusProperty)
        {
            UpdateBarStructureAndTheme();
        }
    }

    private void OnTrackHostSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width > 0 && e.NewSize.Height > 0)
            SyncIndicatorLayout(snapX: !_hasPositionedIndicator || !_isDraggingTabs);
    }

    private bool CanWarpAllTabItems()
    {
        for (int i = 0; i < Items.Count; i++)
        {
            if (Items[i].Icon is not (null or GlassSymbol or string))
                return false;
        }
        return Items.Count > 0;
    }

    private void RebuildTabSlots()
    {
        if (_minimizedIconPresenter is not null)
            _minimizedIconPresenter.Content = null;

        for (int i = 0; i < _slotVisuals.Count; i++)
            _slotVisuals[i].IconPresenter.Content = null;

        _slotVisuals.Clear();
        if (_tabsGrid is null) return;

        _tabsGrid.Children.Clear();
        int count = Items.Count;
        _tabsGrid.Rows = 1;
        _tabsGrid.Columns = Math.Max(1, count);
        bool compact = IsCompact;
        bool minimized = IsMinimized;

        for (int i = 0; i < count; i++)
        {
            GlassTabItem item = Items[i];

            var iconPresenter = new ContentPresenter
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = compact ? 15.0 : 20.0,
                IsHitTestVisible = false,
                Content = minimized ? null : item.Icon
            };

            var badgeText = new TextBlock
            {
                FontSize = 10.0,
                FontWeight = FontWeight.SemiBold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Text = FormatBadge(item.BadgeCount)
            };

            var badgeBorder = new Border
            {
                MinWidth = 17.0,
                Height = 17.0,
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(4.5, 0),
                IsHitTestVisible = false,
                IsVisible = item.BadgeCount > 0,
                Child = badgeText
            };

            var labelText = new TextBlock
            {
                Text = item.Label ?? string.Empty,
                FontSize = compact ? 13.0 : 10.5,
                TextTrimming = TextTrimming.CharacterEllipsis,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsVisible = !string.IsNullOrEmpty(item.Label),
                IsHitTestVisible = false
            };

            Control slotRoot;
            if (compact)
            {
                var row = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 5.0,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(16, 0),
                    IsHitTestVisible = false
                };
                if (item.Icon is not null) row.Children.Add(iconPresenter);
                if (!string.IsNullOrEmpty(item.Label)) row.Children.Add(labelText);
                if (item.BadgeCount > 0)
                {
                    badgeBorder.VerticalAlignment = VerticalAlignment.Center;
                    row.Children.Add(badgeBorder);
                }

                slotRoot = new Border
                {
                    Background = Brushes.Transparent,
                    MinWidth = 68.0,
                    Child = row
                };
            }
            else
            {
                var iconBadgeGrid = new Grid
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    ClipToBounds = false,
                    IsVisible = item.Icon is not null || item.BadgeCount > 0,
                    IsHitTestVisible = false
                };
                iconBadgeGrid.Children.Add(iconPresenter);

                badgeBorder.HorizontalAlignment = HorizontalAlignment.Right;
                badgeBorder.VerticalAlignment = VerticalAlignment.Top;
                badgeBorder.Margin = new Thickness(0, -4, -10, 0);
                iconBadgeGrid.Children.Add(badgeBorder);

                var stack = new StackPanel
                {
                    Orientation = Orientation.Vertical,
                    Spacing = 3.0,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(8, 2),
                    ClipToBounds = false,
                    IsHitTestVisible = false,
                    Children = { iconBadgeGrid, labelText }
                };

                slotRoot = new Border
                {
                    Background = Brushes.Transparent,
                    MinWidth = 76.0,
                    ClipToBounds = false,
                    Child = stack
                };
            }

            _tabsGrid.Children.Add(slotRoot);
            _slotVisuals.Add(new TabSlotVisual(slotRoot, iconPresenter, labelText, badgeBorder, badgeText));
        }

        UpdateMinimizedIcon();
        UpdateSlotStyles();
    }

    private static string FormatBadge(int count) => count > 99 ? "99+" : count.ToString();

    private void UpdateMinimizedIcon()
    {
        if (_minimizedIconPresenter is null) return;

        bool minimized = IsMinimized;
        if (!minimized)
        {
            _minimizedIconPresenter.Content = null;
            for (int i = 0; i < _slotVisuals.Count && i < Items.Count; i++)
            {
                if (!ReferenceEquals(_slotVisuals[i].IconPresenter.Content, Items[i].Icon))
                    _slotVisuals[i].IconPresenter.Content = Items[i].Icon;
            }
            return;
        }

        for (int i = 0; i < _slotVisuals.Count; i++)
            _slotVisuals[i].IconPresenter.Content = null;

        int idx = Items.Count > 0 ? Math.Clamp(SelectedIndex, 0, Items.Count - 1) : -1;
        GlassTabItem? active = idx >= 0 ? Items[idx] : null;
        object? icon = active?.Icon;
        if (icon is null && active?.Label is { Length: > 0 } label)
            icon = label.Substring(0, 1);

        bool dark = GlassPalette.IsDark(this);
        Color accent = AccentColor ?? GlassPalette.AccentForeground(dark);
        _minimizedIconPresenter.Foreground = new SolidColorBrush(accent);
        _minimizedIconPresenter.Content = icon;
    }

    private void UpdateSlotStyles()
    {
        bool dark = GlassPalette.IsDark(this);
        Color accent = AccentColor ?? GlassPalette.AccentForeground(dark);
        Color inactiveColor = GlassPalette.Label(dark);
        Color badgeRed = GlassPalette.Red(dark);

        int selected = Items.Count > 0 ? Math.Clamp(SelectedIndex, 0, Items.Count - 1) : -1;
        IBrush activeBrush = new SolidColorBrush(accent);
        IBrush inactiveBrush = new SolidColorBrush(inactiveColor);
        IBrush badgeBrush = new SolidColorBrush(badgeRed);

        double effLift = Math.Max(Math.Clamp(_liftSpring.Value, 0.0, 1.0), IsLensLifted && !_springRunning ? 1.0 : 0.0);
        bool lensActive = effLift > 0.02 && CanWarpAllTabItems();

        for (int i = 0; i < _slotVisuals.Count && i < Items.Count; i++)
        {
            GlassTabItem item = Items[i];
            TabSlotVisual slot = _slotVisuals[i];
            bool isSelected = i == selected;

            // While the lifted lens is active, _tabsGrid renders the unselected outer layer
            // (inverse-clipped outside the lens), while the lens renders all tabs inside it in accent color.
            IBrush fg = (!lensActive && isSelected) ? activeBrush : inactiveBrush;
            slot.IconPresenter.Foreground = fg;
            slot.LabelText.Foreground = fg;
            slot.LabelText.FontWeight = (!lensActive && isSelected) ? FontWeight.SemiBold : FontWeight.Medium;
            slot.BadgeBorder.Background = badgeBrush;
            slot.BadgeBorder.IsVisible = item.BadgeCount > 0;
            slot.BadgeText.Text = FormatBadge(item.BadgeCount);
            slot.Root.Opacity = item.IsEnabled ? 1.0 : 0.38;
        }
    }

    private void UpdateBarStructureAndTheme()
    {
        bool dark = GlassPalette.IsDark(this);
        bool minimized = IsMinimized;
        bool hasExtra = ExtraButtonContent is not null && !minimized;
        double expandedH = ExpandedHeight;

        if (_barOuterGrid is not null)
        {
            double t = Math.Clamp(_minimizeSpring.Value, 0.0, 1.0);
            if (t <= 0.005)
            {
                _barOuterGrid.Width = double.NaN;
                _barOuterGrid.Height = expandedH;
            }
            else if (t >= 0.995)
            {
                _barOuterGrid.Width = MinimizedDiameter;
                _barOuterGrid.Height = MinimizedDiameter;
            }
            else
            {
                double fromW = _lastExpandedBarWidth > MinimizedDiameter
                    ? _lastExpandedBarWidth
                    : Math.Max(MinimizedDiameter, Items.Count * 74.0 + 8.0);
                _barOuterGrid.Width = fromW + (MinimizedDiameter - fromW) * t;
                _barOuterGrid.Height = expandedH + (MinimizedDiameter - expandedH) * t;
            }
        }

        if (_trackHost is not null)
        {
            double t = Math.Clamp(_minimizeSpring.Value, 0.0, 1.0);
            _trackHost.IsVisible = !minimized;
            _trackHost.Opacity = minimized ? 0.0 : Math.Clamp(1.0 - t * 1.8, 0.0, 1.0);
        }

        if (_minimizedHost is not null)
        {
            double t = Math.Clamp(_minimizeSpring.Value, 0.0, 1.0);
            _minimizedHost.IsVisible = minimized;
            _minimizedHost.Opacity = minimized ? Math.Clamp(t * 1.5, 0.0, 1.0) : 0.0;
            UpdateMinimizedOverlay(dark);
        }

        if (_extraOrbChrome is not null)
        {
            _extraOrbChrome.IsVisible = hasExtra;
            _extraOrbChrome.Width = expandedH;
            _extraOrbChrome.Height = expandedH;
            _extraOrbChrome.Margin = hasExtra ? new Thickness(ExtraOrbSpacing, 0, 0, 0) : default;
        }

        if (_extraOrbPresenter is not null)
            _extraOrbPresenter.Foreground = new SolidColorBrush(GlassPalette.Label(dark));

        UpdateExtraOrbOverlay(dark);

        if (_restingPill is not null)
        {
            _restingPill.Background = new SolidColorBrush(
                dark ? Color.FromArgb(34, 255, 255, 255) : Color.FromArgb(22, 0, 0, 0));
            _restingPill.BorderThickness = new Thickness(dark ? 0.75 : 0.0);
            _restingPill.BorderBrush = dark
                ? new SolidColorBrush(Color.FromArgb(38, 255, 255, 255))
                : Brushes.Transparent;
        }

        UpdateMinimizedIcon();
    }

    private void UpdateExtraOrbOverlay(bool dark)
    {
        if (_extraOrbOverlay is null) return;
        _extraOrbOverlay.Background = _isExtraPressed
            ? new SolidColorBrush(GlassPalette.PressOverlay(dark))
            : _isExtraOver
                ? new SolidColorBrush(GlassPalette.HoverOverlay(dark))
                : Brushes.Transparent;
    }

    private void UpdateMinimizedOverlay(bool dark)
    {
        if (_minimizedOverlay is null) return;
        _minimizedOverlay.Background = _isMinimizedPressed
            ? new SolidColorBrush(GlassPalette.PressOverlay(dark))
            : _isMinimizedOver
                ? new SolidColorBrush(GlassPalette.HoverOverlay(dark))
                : Brushes.Transparent;
    }

    // --- Indicator & Lifted Magnifying Lens Geometry ---

    private bool TryGetSlotMetrics(out double trackWidth, out double trackHeight, out double slotWidth)
    {
        trackWidth = 0;
        trackHeight = 0;
        slotWidth = 0;

        if (_trackHost is null || Items.Count == 0) return false;
        trackWidth = _trackHost.Bounds.Width;
        trackHeight = _trackHost.Bounds.Height;
        if (trackWidth <= 0 || trackHeight <= 0) return false;

        slotWidth = trackWidth / Items.Count;
        return slotWidth > 0;
    }

    private void SyncIndicatorLayout(bool snapX)
    {
        if (!TryGetSlotMetrics(out _, out _, out double slotWidth))
        {
            if (_restingPill is not null) _restingPill.IsVisible = false;
            if (_liftedLens is not null) _liftedLens.IsVisible = false;
            return;
        }

        int idx = Math.Clamp(SelectedIndex, 0, Items.Count - 1);
        double targetX = idx * slotWidth;
        if (snapX)
        {
            _indicatorXSpring.Snap(targetX);
            _hasPositionedIndicator = true;
        }
        else
        {
            _indicatorXSpring.Target = targetX;
        }

        UpdateSlotStyles();
        ApplyIndicatorVisuals();
    }

    private void MoveIndicatorToIndex(int index, bool snap)
    {
        if (!TryGetSlotMetrics(out _, out _, out double slotWidth)) return;

        int clamped = Math.Clamp(index, 0, Items.Count - 1);
        double targetX = clamped * slotWidth;
        if (snap || TopLevel.GetTopLevel(this) is null)
        {
            _indicatorXSpring.Snap(targetX);
            _hasPositionedIndicator = true;
            ApplyIndicatorVisuals();
        }
        else
        {
            _indicatorXSpring.Target = targetX;
            _hasPositionedIndicator = true;
            StartSpringLoop();
        }
    }

    private void ApplyIndicatorVisuals()
    {
        if (IsMinimized || !TryGetSlotMetrics(out double trackWidth, out double trackHeight, out double slotWidth))
        {
            if (_restingPill is not null) _restingPill.IsVisible = false;
            if (_liftedLens is not null) _liftedLens.IsVisible = false;
            if (_tabsGrid is not null) _tabsGrid.Clip = null;
            return;
        }

        bool dark = GlassPalette.IsDark(this);
        double maxX = Math.Max(0.0, trackWidth - slotWidth);
        // Allow gentle rubber-band overhang during drag while keeping base pill clamped cleanly.
        double x = _indicatorXSpring.Value;
        double lift = Math.Clamp(_liftSpring.Value, 0.0, 1.0);
        double effLift = Math.Max(lift, IsLensLifted && !_springRunning ? 1.0 : 0.0);
        double stretch = Math.Max(0.0, _stretchSpring.Value);
        bool showLens = effLift > 0.02;
        bool canWarp = showLens && CanWarpAllTabItems();

        if (_restingPill is not null)
        {
            // Hide resting pill while lens is active so the lens backdrop never captures a ghost of the resting pill.
            _restingPill.IsVisible = !showLens;
            _restingPill.Opacity = 1.0;
            _restingPill.Width = slotWidth;
            _restingPill.Height = trackHeight;
            Canvas.SetLeft(_restingPill, Math.Clamp(x, 0.0, maxX));
            Canvas.SetTop(_restingPill, 0.0);
        }

        if (_liftedLens is not null)
        {
            _liftedLens.IsVisible = showLens;
            if (showLens)
            {
                double baseExpandH = IsCompact ? 5.0 : LensExpandHorizontal;
                double baseExpandV = IsCompact ? 8.0 : LensExpandVertical;
                double expandW = (baseExpandH * 2.0) * effLift + stretch;
                double expandH = Math.Max(0.0, baseExpandV * effLift - stretch * 0.14);

                double lensW = slotWidth + expandW;
                double lensH = trackHeight + expandH;
                double lensLeft = x - expandW * 0.5;
                double lensTop = -expandH * 0.5;

                // Keep lifted lens cleanly aligned with the outer bar capsule ends (preventing double-border
                // rim refraction on the first/last tab) while preserving subtle rubber overhang while dragging.
                double maxOverhang = _isDraggingTabs ? TrackPadding + 4.0 : TrackPadding;
                double minLeft = -maxOverhang;
                double maxLeft = Math.Max(minLeft, trackWidth + maxOverhang - lensW);
                lensLeft = Math.Clamp(lensLeft, minLeft, maxLeft);

                _liftedLens.Width = lensW;
                _liftedLens.Height = lensH;
                _liftedLens.CornerRadiusDip = lensH * 0.5;
                _liftedLens.Opacity = 1.0;
                Canvas.SetLeft(_liftedLens, lensLeft);
                Canvas.SetTop(_liftedLens, lensTop);

                // Inverse-clip _tabsGrid strictly OUTSIDE the lifted lens capsule so unselected glyphs
                // never bleed into the crystal lens or overlap the magnified world-space warped tabs!
                if (_tabsGrid is not null)
                {
                    if (canWarp)
                    {
                        double holeR = Math.Max(1.0, (lensH - 1.0) * 0.5);
                        var excludeGroup = new GeometryGroup { FillRule = FillRule.EvenOdd };
                        excludeGroup.Children.Add(new RectangleGeometry(new Rect(-32, -32, trackWidth + 64, trackHeight + 64)));
                        excludeGroup.Children.Add(new RectangleGeometry(
                            new Rect(lensLeft + 0.5, lensTop + 0.5, Math.Max(2.0, lensW - 1.0), Math.Max(2.0, lensH - 1.0)),
                            holeR,
                            holeR));
                        _tabsGrid.Clip = excludeGroup;
                    }
                    else
                    {
                        _tabsGrid.Clip = null;
                    }
                }

                // Render ALL tabs at their true fixed bar coordinates inside the moving crystal lens
                // (each magnified 1.16x around its own slot center, in AccentColor), warped through LiquidGlassContentWarp.sksl!
                Action<SKCanvas, float, float>? warpDraw = null;
                if (canWarp)
                {
                    Color accent = AccentColor ?? GlassPalette.AccentForeground(dark);
                    SKColor skAccent = GlassSkiaText.ToSkColor(accent);
                    SKColor skBadge = GlassSkiaText.ToSkColor(GlassPalette.Red(dark));
                    bool compact = IsCompact;
                    float mag = 1.0f + 0.16f * (float)effLift;
                    double restPillFade = Math.Clamp(1.0 - effLift * 3.0, 0.0, 1.0);
                    SKColor restPillCol = dark
                        ? new SKColor(255, 255, 255, (byte)(34 * restPillFade))
                        : new SKColor(0, 0, 0, (byte)(22 * restPillFade));

                    // Snapshot immutable per-slot descriptors for thread-safe draw operation capture.
                    var snapshots = new (GlassIconKind? IconKind, string? IconText, string? Label, int Badge, bool Enabled, float Cx, float Cy)[Items.Count];
                    float fixedCy = (float)(trackHeight * 0.5 - lensTop);
                    for (int i = 0; i < Items.Count; i++)
                    {
                        var it = Items[i];
                        snapshots[i] = (
                            it.Icon is GlassSymbol sym ? sym.Kind : null,
                            it.Icon as string,
                            it.Label,
                            it.BadgeCount,
                            it.IsEnabled,
                            (float)((i + 0.5) * slotWidth - lensLeft),
                            fixedCy);
                    }

                    warpDraw = (canvas, lw, lh) =>
                    {
                        if (restPillCol.Alpha > 1)
                        {
                            using var pillPaint = new SKPaint { Color = restPillCol, IsAntialias = true };
                            canvas.DrawRoundRect(SKRect.Create(0, 0, lw, lh), lh * 0.5f, lh * 0.5f, pillPaint);
                        }

                        for (int i = 0; i < snapshots.Length; i++)
                        {
                            var s = snapshots[i];
                            if (s.Cx < -slotWidth || s.Cx > lw + slotWidth)
                                continue;

                            SKColor fg = s.Enabled ? skAccent : skAccent.WithAlpha((byte)(skAccent.Alpha * 0.38f));

                            if (compact)
                            {
                                float iconSize = 15.0f * mag;
                                float fontSize = 13.0f * mag;
                                if (s.IconKind.HasValue && !string.IsNullOrEmpty(s.Label))
                                {
                                    float gap = 5.0f * mag;
                                    float textW = GlassSkiaText.MeasureWidth(s.Label, fontSize, GlassSkiaText.SemiBold);
                                    float totalW = iconSize + gap + textW;
                                    float iconCx = s.Cx - totalW * 0.5f + iconSize * 0.5f;
                                    float textCx = s.Cx + totalW * 0.5f - textW * 0.5f;
                                    GlassIcons.DrawOnSkia(canvas, s.IconKind.Value, iconCx, s.Cy, iconSize, fg);
                                    GlassSkiaText.DrawCenteredText(canvas, s.Label, textCx, s.Cy, fontSize, GlassSkiaText.SemiBold, fg);
                                }
                                else if (s.IconKind.HasValue)
                                {
                                    GlassIcons.DrawOnSkia(canvas, s.IconKind.Value, s.Cx, s.Cy, iconSize, fg);
                                }
                                else if (!string.IsNullOrEmpty(s.Label))
                                {
                                    GlassSkiaText.DrawCenteredText(canvas, s.Label, s.Cx, s.Cy, fontSize, GlassSkiaText.SemiBold, fg);
                                }
                            }
                            else
                            {
                                float iconSize = 20.0f * mag;
                                float fontSize = 10.5f * mag;
                                bool hasIcon = s.IconKind.HasValue || !string.IsNullOrEmpty(s.IconText);
                                bool hasLabel = !string.IsNullOrEmpty(s.Label);
                                // Positioned squarely inside the undistorted flat vertical core (y in [14..52]) so centered
                                // icons, badges, and labels never smear into the top/bottom bevel rim!
                                float iconCy = hasLabel ? s.Cy - 7.5f * mag : s.Cy;
                                float labelCy = hasIcon ? s.Cy + 11.5f * mag : s.Cy;

                                if (s.IconKind.HasValue)
                                    GlassIcons.DrawOnSkia(canvas, s.IconKind.Value, s.Cx, iconCy, iconSize, fg);
                                else if (!string.IsNullOrEmpty(s.IconText))
                                    GlassSkiaText.DrawCenteredText(canvas, s.IconText, s.Cx, iconCy, 18.0f * mag, GlassSkiaText.Medium, fg);

                                if (hasLabel)
                                    GlassSkiaText.DrawCenteredText(canvas, s.Label!, s.Cx, labelCy, fontSize, GlassSkiaText.SemiBold, fg);

                                if (s.Badge > 0)
                                {
                                    string badgeStr = FormatBadge(s.Badge);
                                    float bx = s.Cx + 10.0f * mag;
                                    float by = iconCy - 5.5f * mag;
                                    float bw = s.Badge > 9 ? 20f : 15f;
                                    float bh = 15f;
                                    using var badgePaint = new SKPaint { Color = skBadge, IsAntialias = true };
                                    canvas.DrawRoundRect(SKRect.Create(bx - bw * 0.5f, by - bh * 0.5f, bw, bh), bh * 0.5f, bh * 0.5f, badgePaint);
                                    GlassSkiaText.DrawCenteredText(canvas, badgeStr, bx, by, 9.5f, GlassSkiaText.SemiBold, SKColors.White);
                                }
                            }
                        }
                    };
                }

                _liftedLens.Configure(LiquidGlassLensParams.ForTabBar(dark, (float)effLift), warpDraw);
            }
            else if (_tabsGrid is not null)
            {
                _tabsGrid.Clip = null;
            }
        }
    }

    // --- Pointer Interaction: Tap & Continuous Drag-to-Select ---

    private void OnTrackPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (IsMinimized || Items.Count == 0 || _activeTabPointerId is not null) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (_trackHost is null || !TryGetSlotMetrics(out _, out _, out double slotWidth)) return;

        Point pt = e.GetPosition(_trackHost);
        int hitIdx = Math.Clamp((int)(pt.X / slotWidth), 0, Items.Count - 1);

        _activeTabPointerId = e.Pointer.Id;
        _isDraggingTabs = true;
        _pressStartX = pt.X;
        _pressStartTime = DateTime.UtcNow;
        _hasDraggedTabs = false;
        _tapBloomRemaining = 0.0;
        _tapBloomMaxRemaining = 0.0;

        if (Items[hitIdx].IsEnabled)
            SetCurrentValue(SelectedIndexProperty, hitIdx);

        // Center cleanly on the pressed tab until the user actually drags >= 4pt horizontally.
        _indicatorXSpring.Target = hitIdx * slotWidth;
        _hasPositionedIndicator = true;

        SetCurrentValue(IsLensLiftedProperty, true);
        _liftSpring.Target = 1.0;

        HookTopLevel();
        e.Pointer.Capture(_barOuterGrid ?? (IInputElement)_trackHost);
        StartSpringLoop();
        e.Handled = true;
    }

    private void OnTopLevelPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_activeTabPointerId is null || e.Pointer.Id != _activeTabPointerId.Value) return;
        if (_trackHost is null || !TryGetSlotMetrics(out double trackWidth, out _, out double slotWidth)) return;

        Point pt = e.GetPosition(_trackHost);
        if (!_hasDraggedTabs && Math.Abs(pt.X - _pressStartX) >= 4.0)
            _hasDraggedTabs = true;

        if (!_hasDraggedTabs)
            return;

        double maxX = Math.Max(0.0, trackWidth - slotWidth);
        double rawX = pt.X - slotWidth * 0.5;
        double clampedX = Math.Clamp(rawX, 0.0, maxX);
        double over = rawX - clampedX;
        double rubber = Math.Sign(over) * Math.Min(6.0, Math.Abs(over) * 0.18);
        _indicatorXSpring.Target = clampedX + rubber;

        int hoveredIdx = Math.Clamp((int)(pt.X / slotWidth), 0, Items.Count - 1);
        if (hoveredIdx != SelectedIndex && Items[hoveredIdx].IsEnabled)
            SetCurrentValue(SelectedIndexProperty, hoveredIdx);

        StartSpringLoop();
    }

    private void OnTopLevelPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_activeTabPointerId is null || e.Pointer.Id != _activeTabPointerId.Value) return;
        EndTabDrag();
        if (ReferenceEquals(e.Pointer.Captured, _barOuterGrid) || ReferenceEquals(e.Pointer.Captured, _trackHost))
            e.Pointer.Capture(null);
    }

    private void OnTopLevelPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_activeTabPointerId is not null)
            EndTabDrag();
    }

    private void EndTabDrag()
    {
        if (_activeTabPointerId is null) return;

        double heldSeconds = (DateTime.UtcNow - _pressStartTime).TotalSeconds;
        bool wasQuickTap = !_hasDraggedTabs && heldSeconds < 0.18;

        _activeTabPointerId = null;
        _isDraggingTabs = false;
        _hasDraggedTabs = false;
        UnhookTopLevel();

        if (TryGetSlotMetrics(out _, out _, out double slotWidth))
        {
            int idx = Math.Clamp(SelectedIndex, 0, Items.Count - 1);
            _indicatorXSpring.Target = idx * slotWidth;
        }

        _stretchSpring.Target = 0.0;
        if (wasQuickTap)
        {
            // Keep the crystal lens lifted smoothly while gliding to the tapped tab, then settle cleanly.
            _tapBloomRemaining = 0.14;
            _tapBloomMaxRemaining = 0.32;
            _liftSpring.Target = 1.0;
        }
        else
        {
            _tapBloomRemaining = 0.0;
            _tapBloomMaxRemaining = 0.0;
            SetCurrentValue(IsLensLiftedProperty, false);
            _liftSpring.Target = 0.0;
        }
        StartSpringLoop();
    }

    private void HookTopLevel()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null || ReferenceEquals(topLevel, _hookedTopLevel)) return;
        UnhookTopLevel();
        _hookedTopLevel = topLevel;
        topLevel.AddHandler(PointerMovedEvent, OnTopLevelPointerMoved, RoutingStrategies.Tunnel, true);
        topLevel.AddHandler(PointerReleasedEvent, OnTopLevelPointerReleased, RoutingStrategies.Tunnel, true);
        topLevel.AddHandler(PointerCaptureLostEvent, OnTopLevelPointerCaptureLost, RoutingStrategies.Tunnel, true);
    }

    private void UnhookTopLevel()
    {
        if (_hookedTopLevel is null) return;
        _hookedTopLevel.RemoveHandler(PointerMovedEvent, OnTopLevelPointerMoved);
        _hookedTopLevel.RemoveHandler(PointerReleasedEvent, OnTopLevelPointerReleased);
        _hookedTopLevel.RemoveHandler(PointerCaptureLostEvent, OnTopLevelPointerCaptureLost);
        _hookedTopLevel = null;
    }

    // --- Minimized Orb Pointer Handling ---

    private void OnMinimizedPointerEntered(object? sender, PointerEventArgs e)
    {
        _isMinimizedOver = true;
        UpdateMinimizedOverlay(GlassPalette.IsDark(this));
    }

    private void OnMinimizedPointerExited(object? sender, PointerEventArgs e)
    {
        _isMinimizedOver = false;
        _isMinimizedPressed = false;
        UpdateMinimizedOverlay(GlassPalette.IsDark(this));
    }

    private void OnMinimizedPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsMinimized || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _isMinimizedPressed = true;
        UpdateMinimizedOverlay(GlassPalette.IsDark(this));
        e.Handled = true;
    }

    private void OnMinimizedPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_isMinimizedPressed) return;
        _isMinimizedPressed = false;
        UpdateMinimizedOverlay(GlassPalette.IsDark(this));

        if (_minimizedHost is not null)
        {
            Point pt = e.GetPosition(_minimizedHost);
            if (pt.X >= 0 && pt.Y >= 0 && pt.X <= _minimizedHost.Bounds.Width && pt.Y <= _minimizedHost.Bounds.Height)
            {
                SetCurrentValue(IsMinimizedProperty, false);
                MinimizedTapped?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
            }
        }
    }

    // --- Extra Orb Pointer Handling ---

    private void OnExtraPointerEntered(object? sender, PointerEventArgs e)
    {
        _isExtraOver = true;
        UpdateExtraOrbOverlay(GlassPalette.IsDark(this));
    }

    private void OnExtraPointerExited(object? sender, PointerEventArgs e)
    {
        _isExtraOver = false;
        if (!_isExtraPressed)
            UpdateExtraOrbOverlay(GlassPalette.IsDark(this));
    }

    private void OnExtraPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (ExtraButtonContent is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _extraPointerId = e.Pointer.Id;
        _isExtraPressed = true;
        _extraScaleSpring.Target = 0.92;
        UpdateExtraOrbOverlay(GlassPalette.IsDark(this));
        StartSpringLoop();
        e.Handled = true;
    }

    private void OnExtraPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_extraPointerId is null || e.Pointer.Id != _extraPointerId.Value) return;
        _extraPointerId = null;
        _isExtraPressed = false;
        _extraScaleSpring.Target = 1.0;
        UpdateExtraOrbOverlay(GlassPalette.IsDark(this));
        StartSpringLoop();

        if (_extraOrbHit is not null)
        {
            Point pt = e.GetPosition(_extraOrbHit);
            if (pt.X >= 0 && pt.Y >= 0 && pt.X <= _extraOrbHit.Bounds.Width && pt.Y <= _extraOrbHit.Bounds.Height)
            {
                var cmd = ExtraButtonCommand;
                var param = ExtraButtonCommandParameter;
                if (cmd is not null && cmd.CanExecute(param))
                    cmd.Execute(param);

                ExtraButtonClick?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
            }
        }
    }

    private void OnExtraPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _extraPointerId = null;
        _isExtraPressed = false;
        _extraScaleSpring.Target = 1.0;
        UpdateExtraOrbOverlay(GlassPalette.IsDark(this));
        StartSpringLoop();
    }

    // --- VSync Spring Loop ---

    private void StartSpringLoop()
    {
        if (_springRunning) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null || !IsEffectivelyVisible)
        {
            _indicatorXSpring.Snap(_indicatorXSpring.Target);
            _liftSpring.Snap(_liftSpring.Target);
            _stretchSpring.Snap(_stretchSpring.Target);
            _minimizeSpring.Snap(_minimizeSpring.Target);
            _extraScaleSpring.Snap(_extraScaleSpring.Target);
            UpdateBarStructureAndTheme();
            UpdateSlotStyles();
            ApplyIndicatorVisuals();
            return;
        }

        _springRunning = true;
        _lastFrameTime = TimeSpan.Zero;
        topLevel.RequestAnimationFrame(OnAnimationFrame);
    }

    private void OnAnimationFrame(TimeSpan frameTime)
    {
        if (!_springRunning) return;

        double dt = _lastFrameTime == TimeSpan.Zero
            ? 1.0 / 60.0
            : Math.Clamp((frameTime - _lastFrameTime).TotalSeconds, 0.001, 0.05);
        _lastFrameTime = frameTime;

        bool active = false;
        if (_tapBloomMaxRemaining > 0.0)
        {
            _tapBloomRemaining = Math.Max(0.0, _tapBloomRemaining - dt);
            _tapBloomMaxRemaining = Math.Max(0.0, _tapBloomMaxRemaining - dt);
            active = true;

            bool nearTarget = !TryGetSlotMetrics(out _, out _, out double slotW)
                              || Math.Abs(_indicatorXSpring.Value - _indicatorXSpring.Target) <= slotW * 0.25;
            if ((_tapBloomRemaining <= 0.0 && nearTarget) || _tapBloomMaxRemaining <= 0.0)
            {
                _tapBloomRemaining = 0.0;
                _tapBloomMaxRemaining = 0.0;
                if (_activeTabPointerId is null)
                {
                    SetCurrentValue(IsLensLiftedProperty, false);
                    _liftSpring.Target = 0.0;
                }
            }
        }

        active |= _indicatorXSpring.Step(dt) | _liftSpring.Step(dt);

        if (TryGetSlotMetrics(out _, out _, out double slotWidth))
        {
            double speedStretch = Math.Clamp(Math.Abs(_indicatorXSpring.Velocity) * 0.018, 0.0, slotWidth * 0.28);
            _stretchSpring.Target = _liftSpring.Value > 0.05 ? speedStretch : 0.0;
        }
        else
        {
            _stretchSpring.Target = 0.0;
        }

        active |= _stretchSpring.Step(dt);

        double prevMinimize = _minimizeSpring.Value;
        bool minimizeActive = _minimizeSpring.Step(dt);
        bool minimizeChanged = minimizeActive || Math.Abs(_minimizeSpring.Value - prevMinimize) > 1e-6;
        active |= minimizeActive;

        double prevExtraScale = _extraScaleSpring.Value;
        bool extraScaleActive = _extraScaleSpring.Step(dt);
        bool extraScaleChanged = extraScaleActive || Math.Abs(_extraScaleSpring.Value - prevExtraScale) > 1e-6;
        active |= extraScaleActive;

        if (minimizeChanged)
            UpdateBarStructureAndTheme();

        if (_extraOrbChrome is not null && extraScaleChanged)
        {
            double s = _extraScaleSpring.Value;
            _extraOrbChrome.RenderTransform = Math.Abs(s - 1.0) < 0.0005 ? null : new ScaleTransform(s, s);
        }

        UpdateSlotStyles();
        ApplyIndicatorVisuals();

        if (active && TopLevel.GetTopLevel(this) is { } topLevel)
            topLevel.RequestAnimationFrame(OnAnimationFrame);
        else
            _springRunning = false;
    }

    internal void SetAnimationStateForTest(double fractionalIndex, double lift)
    {
        if (TryGetSlotMetrics(out _, out _, out double slotWidth))
        {
            _indicatorXSpring.Snap(fractionalIndex * slotWidth);
            _hasPositionedIndicator = true;
        }
        _liftSpring.Snap(Math.Clamp(lift, 0.0, 1.0));
        UpdateSlotStyles();
        ApplyIndicatorVisuals();
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassTabBar>((_, scope) =>
        {
            var restingPill = new Border
            {
                Name = "PART_RestingPill",
                CornerRadius = new CornerRadius(999),
                IsHitTestVisible = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var restingCanvas = new Canvas
            {
                IsHitTestVisible = false,
                ClipToBounds = false,
                Children = { restingPill }
            };

            var tabsGrid = new UniformGrid
            {
                Name = "PART_TabsGrid",
                Rows = 1,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var liftedLens = new GlassLensOverlay
            {
                Name = "PART_LiftedLens",
                CornerRadiusDip = 999.0,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var lensCanvas = new Canvas
            {
                IsHitTestVisible = false,
                ClipToBounds = false,
                Children = { liftedLens }
            };

            var trackHost = new Grid
            {
                Name = "PART_TrackHost",
                Margin = new Thickness(TrackPadding),
                Background = Brushes.Transparent,
                Cursor = new Cursor(StandardCursorType.Hand),
                ClipToBounds = false,
                Children = { restingCanvas, tabsGrid, lensCanvas }
            }.RegisterInNameScope(scope);

            var minimizedOverlay = new Border
            {
                Name = "PART_MinimizedOverlay",
                CornerRadius = new CornerRadius(999),
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var minimizedIconPresenter = new ContentPresenter
            {
                Name = "PART_MinimizedIconPresenter",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 20.0,
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var minimizedHost = new Grid
            {
                Name = "PART_MinimizedHost",
                Background = Brushes.Transparent,
                Cursor = new Cursor(StandardCursorType.Hand),
                IsVisible = false,
                Children = { minimizedOverlay, minimizedIconPresenter }
            }.RegisterInNameScope(scope);

            // Frosted iOS 27 chrome sits BEHIND trackHost so the lifted lens can overhang the 62pt bar unclipped!
            var barChrome = new GlassChromeSurface
            {
                Name = "PART_BarChrome",
                CornerRadius = new CornerRadius(999),
                CornerSmoothing = 1.0,
                IsInteractive = false,
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var barOuterGrid = new Grid
            {
                Name = "PART_BarOuterGrid",
                Background = Brushes.Transparent,
                Cursor = new Cursor(StandardCursorType.Hand),
                ClipToBounds = false,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { barChrome, trackHost, minimizedHost }
            }.RegisterInNameScope(scope);
            Grid.SetColumn(barOuterGrid, 0);

            var extraOrbOverlay = new Border
            {
                Name = "PART_ExtraOrbOverlay",
                CornerRadius = new CornerRadius(999),
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var extraOrbPresenter = new ContentPresenter
            {
                Name = "PART_ExtraOrbPresenter",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 20.0,
                IsHitTestVisible = false,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(ExtraButtonContentProperty)
            }.RegisterInNameScope(scope);

            var extraOrbHit = new Grid
            {
                Name = "PART_ExtraOrbHit",
                Background = Brushes.Transparent,
                Cursor = new Cursor(StandardCursorType.Hand),
                ClipToBounds = false,
                Children = { extraOrbOverlay, extraOrbPresenter }
            }.RegisterInNameScope(scope);

            var extraOrbChrome = new GlassChromeSurface
            {
                Name = "PART_ExtraOrbChrome",
                CornerRadius = new CornerRadius(999),
                CornerSmoothing = 1.0,
                IsInteractive = true,
                RenderTransformOrigin = RelativePoint.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsVisible = false,
                Content = extraOrbHit
            }.RegisterInNameScope(scope);
            Grid.SetColumn(extraOrbChrome, 1);

            return new Grid
            {
                ColumnDefinitions = ColumnDefinitions.Parse("*,Auto"),
                ClipToBounds = false,
                Children = { barOuterGrid, extraOrbChrome }
            };
        });

    private sealed class TabSlotVisual
    {
        public TabSlotVisual(
            Control root,
            ContentPresenter iconPresenter,
            TextBlock labelText,
            Border badgeBorder,
            TextBlock badgeText)
        {
            Root = root;
            IconPresenter = iconPresenter;
            LabelText = labelText;
            BadgeBorder = badgeBorder;
            BadgeText = badgeText;
        }

        public Control Root { get; }
        public ContentPresenter IconPresenter { get; }
        public TextBlock LabelText { get; }
        public Border BadgeBorder { get; }
        public TextBlock BadgeText { get; }
    }
}
