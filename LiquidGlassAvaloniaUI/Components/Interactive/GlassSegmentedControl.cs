using System;
using System.Collections.Specialized;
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
/// A single segment entry inside <see cref="GlassSegmentedControl"/>.
/// </summary>
public class GlassSegmentItem : AvaloniaObject
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<GlassSegmentItem, string?>(nameof(Label));

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<GlassSegmentItem, object?>(nameof(Icon));

    public static readonly StyledProperty<bool> IsEnabledProperty =
        AvaloniaProperty.Register<GlassSegmentItem, bool>(nameof(IsEnabled), true);

    public static readonly StyledProperty<object?> TagProperty =
        AvaloniaProperty.Register<GlassSegmentItem, object?>(nameof(Tag));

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

    public bool IsEnabled
    {
        get => GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    public object? Tag
    {
        get => GetValue(TagProperty);
        set => SetValue(TagProperty, value);
    }
}

/// <summary>
/// Apple iOS 27 Liquid Glass segmented control (<c>32</c> pt capsule track).
/// Renders a crisp zero-shader resting pill indicator; when pressed or dragged (or when
/// <see cref="IsLensLifted"/> is true), the indicator lifts into a crystal <c>_UILiquidLensView</c>
/// with native outward backdrop warp, 5-tap spectral chromatic aberration, and inward content warp.
/// </summary>
public class GlassSegmentedControl : TemplatedControl
{
    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<GlassSegmentedControl, int>(
            nameof(SelectedIndex),
            0,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassSegmentedControl, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    public static readonly StyledProperty<bool> IsLensLiftedProperty =
        AvaloniaProperty.Register<GlassSegmentedControl, bool>(nameof(IsLensLifted), false);

    public static readonly RoutedEvent<RoutedEventArgs> SelectionChangedEvent =
        RoutedEvent.Register<GlassSegmentedControl, RoutedEventArgs>(nameof(SelectionChanged), RoutingStrategies.Bubble);

    // Exact iOS 27 UISegmentedControl lifted lens dimensions (32pt track -> 40pt lifted capsule)
    private const double TrackPad = 2.0;
    private const double LiftExpandX = 6.0;
    private const double LiftExpandY = 6.0;

    static GlassSegmentedControl()
    {
        FocusableProperty.OverrideDefaultValue<GlassSegmentedControl>(true);
        ClipToBoundsProperty.OverrideDefaultValue<GlassSegmentedControl>(false);
        CursorProperty.OverrideDefaultValue<GlassSegmentedControl>(new Cursor(StandardCursorType.Hand));
        HeightProperty.OverrideDefaultValue<GlassSegmentedControl>(32.0);
        CornerRadiusProperty.OverrideDefaultValue<GlassSegmentedControl>(new CornerRadius(999));
        TemplateProperty.OverrideDefaultValue<GlassSegmentedControl>(CreateDefaultTemplate());
    }

    private Border? _trackBg;
    private Border? _restingPill;
    private UniformGrid? _labelsGrid;
    private GlassLensOverlay? _liftedLens;

    private SpringScalar _indexSpring = new(stiffness: 340.0, dampingRatio: 0.72, epsilon: 0.002);
    private SpringScalar _liftSpring = new(stiffness: 420.0, dampingRatio: 0.70, epsilon: 0.002);
    private bool _springRunning;
    private TimeSpan _lastFrameTime;

    private int? _activePointerId;
    private TopLevel? _hookedTopLevel;
    private double _dragStartX;
    private bool _hasDragged;
    private double _tapBloomRemaining;

    public GlassSegmentedControl()
    {
        Items.CollectionChanged += OnItemsChanged;
        _indexSpring.Snap(0.0);
        _liftSpring.Snap(0.0);
    }

    [Content]
    public AvaloniaList<object> Items { get; } = new();

    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public GlassSurfaceStyle? SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    public bool IsLensLifted
    {
        get => GetValue(IsLensLiftedProperty);
        set => SetValue(IsLensLiftedProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildLabels();
        UpdateVisuals();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _trackBg = e.NameScope.Find<Border>("PART_Track");
        _restingPill = e.NameScope.Find<Border>("PART_RestingPill");
        _labelsGrid = e.NameScope.Find<UniformGrid>("PART_LabelsGrid");
        _liftedLens = e.NameScope.Find<GlassLensOverlay>("PART_LiftedLens");

        RebuildLabels();
        _indexSpring.Snap(Math.Clamp(SelectedIndex, 0, Math.Max(0, Items.Count - 1)));
        _liftSpring.Snap(IsLensLifted ? 1.0 : 0.0);
        UpdateVisuals();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeChanged;
        UpdateLabelStyles();
        UpdateVisuals();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeChanged;
        UnhookTopLevel();
        _activePointerId = null;
        _springRunning = false;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateVisuals();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        RebuildLabels();
        UpdateVisuals();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SelectedIndexProperty)
        {
            int clamped = Items.Count > 0 ? Math.Clamp(SelectedIndex, 0, Items.Count - 1) : 0;
            _indexSpring.Target = clamped;
            if (TopLevel.GetTopLevel(this) is not null)
                StartSpringLoop();
            else
                _indexSpring.Snap(clamped);

            UpdateLabelStyles();
            UpdateVisuals();
            RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, this));
        }
        else if (change.Property == IsLensLiftedProperty)
        {
            double target = (IsLensLifted || _activePointerId is not null) ? 1.0 : 0.0;
            _liftSpring.Target = target;
            if (TopLevel.GetTopLevel(this) is not null && !IsLensLifted)
                StartSpringLoop();
            else
                _liftSpring.Snap(target);
            UpdateLabelStyles();
            UpdateVisuals();
        }
        else if (change.Property == SurfaceStyleProperty
                 || change.Property == GlassTheme.SurfaceStyleProperty
                 || change.Property == IsEnabledProperty)
        {
            if (VisualRoot is not null)
            {
                UpdateLabelStyles();
                UpdateVisuals();
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled || Items.Count == 0) return;

        if (e.Key == Key.Right && SelectedIndex < Items.Count - 1)
        {
            SetCurrentValue(SelectedIndexProperty, SelectedIndex + 1);
            e.Handled = true;
        }
        else if (e.Key == Key.Left && SelectedIndex > 0)
        {
            SetCurrentValue(SelectedIndexProperty, SelectedIndex - 1);
            e.Handled = true;
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsEnabled || Items.Count == 0 || _activePointerId is not null) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        Point pt = e.GetPosition(this);
        _activePointerId = e.Pointer.Id;
        _dragStartX = pt.X;
        _hasDragged = false;
        _tapBloomRemaining = 0.0;
        _liftSpring.Target = 1.0;

        int tapped = HitIndex(pt.X);
        if (IsItemEnabled(tapped))
            SetCurrentValue(SelectedIndexProperty, tapped);

        HookTopLevel();
        e.Pointer.Capture(this);
        StartSpringLoop();
        e.Handled = true;
    }

    private void OnTopLevelPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_activePointerId is null || e.Pointer.Id != _activePointerId.Value || Items.Count == 0) return;

        Point pt = e.GetPosition(this);
        if (Math.Abs(pt.X - _dragStartX) >= 4.0)
            _hasDragged = true;

        if (_hasDragged)
        {
            double segW = Math.Max(1.0, (Bounds.Width - TrackPad * 2.0) / Items.Count);
            double rawIdx = (pt.X - TrackPad) / segW - 0.5;
            double maxIdx = Items.Count - 1.0;
            double clamped = Math.Clamp(rawIdx, 0.0, maxIdx);
            double over = rawIdx - clamped;
            double rubber = Math.Sign(over) * Math.Min(0.28, Math.Abs(over) * 0.35);

            _indexSpring.Target = clamped + rubber;
            int nearest = (int)Math.Round(clamped);
            if (nearest != SelectedIndex && IsItemEnabled(nearest))
                SetCurrentValue(SelectedIndexProperty, nearest);
            StartSpringLoop();
        }
    }

    private void OnTopLevelPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_activePointerId is null || e.Pointer.Id != _activePointerId.Value) return;
        EndInteraction();
        if (ReferenceEquals(e.Pointer.Captured, this))
            e.Pointer.Capture(null);
    }

    private void OnTopLevelPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_activePointerId is not null)
            EndInteraction();
    }

    private void EndInteraction()
    {
        if (_activePointerId is null) return;
        bool wasTap = !_hasDragged;
        _activePointerId = null;
        _hasDragged = false;
        UnhookTopLevel();
        _indexSpring.Target = Items.Count > 0 ? Math.Clamp(SelectedIndex, 0, Items.Count - 1) : 0;
        if (wasTap && !IsLensLifted)
        {
            _tapBloomRemaining = 0.14;
            _liftSpring.Target = 1.0;
        }
        else
        {
            _tapBloomRemaining = 0.0;
            _liftSpring.Target = IsLensLifted ? 1.0 : 0.0;
        }
        StartSpringLoop();
    }

    private int HitIndex(double localX)
    {
        if (Items.Count <= 1 || Bounds.Width <= TrackPad * 2.0) return 0;
        double segW = (Bounds.Width - TrackPad * 2.0) / Items.Count;
        return Math.Clamp((int)Math.Floor((localX - TrackPad) / segW), 0, Items.Count - 1);
    }

    private bool IsItemEnabled(int index)
    {
        if (index < 0 || index >= Items.Count) return false;
        return Items[index] is not GlassSegmentItem item || item.IsEnabled;
    }

    private bool CanWarpAllSegments()
    {
        if (Items.Count == 0) return false;
        for (int i = 0; i < Items.Count; i++)
        {
            object raw = Items[i];
            if (raw is GlassSegmentItem seg)
            {
                if (seg.Icon is not (null or GlassSymbol or string))
                    return false;
            }
            else if (raw is Control)
            {
                return false;
            }
        }
        return true;
    }

    private void RebuildLabels()
    {
        if (_labelsGrid is null) return;

        _labelsGrid.Children.Clear();
        _labelsGrid.Columns = Math.Max(1, Items.Count);

        for (int i = 0; i < Items.Count; i++)
        {
            object raw = Items[i];
            string? text = raw is GlassSegmentItem seg ? seg.Label : raw?.ToString();
            object? icon = raw is GlassSegmentItem seg2 ? seg2.Icon : null;
            bool enabled = raw is not GlassSegmentItem seg3 || seg3.IsEnabled;

            Control cell;
            if (icon is not null && !string.IsNullOrEmpty(text))
            {
                cell = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new ContentPresenter { Content = icon, VerticalAlignment = VerticalAlignment.Center },
                        new TextBlock { Text = text, FontSize = 13.0, VerticalAlignment = VerticalAlignment.Center }
                    }
                };
            }
            else if (icon is not null)
            {
                cell = new ContentPresenter
                {
                    Content = icon,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            else
            {
                cell = new TextBlock
                {
                    Text = text ?? string.Empty,
                    FontSize = 13.0,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
            }

            cell.IsHitTestVisible = false;
            cell.Opacity = enabled ? 1.0 : 0.38;
            _labelsGrid.Children.Add(cell);
        }

        UpdateLabelStyles();
    }

    private void UpdateLabelStyles()
    {
        if (_labelsGrid is null) return;

        bool dark = GlassPalette.IsDark(this);
        var selectedBrush = new SolidColorBrush(GlassPalette.Label(dark));
        var unselectedBrush = new SolidColorBrush(GlassPalette.Label(dark));
        double lift = Math.Clamp(_liftSpring.Value, 0.0, 1.0);
        bool lensActive = lift > 0.02 && CanWarpAllSegments();
        int selected = Items.Count > 0 ? Math.Clamp(SelectedIndex, 0, Items.Count - 1) : -1;

        for (int i = 0; i < _labelsGrid.Children.Count && i < Items.Count; i++)
        {
            bool sel = i == selected;
            bool enabled = IsItemEnabled(i);
            var child = _labelsGrid.Children[i];
            child.Opacity = enabled ? ((!lensActive && sel) ? 1.0 : 0.85) : 0.38;

            if (child is TextBlock tb)
            {
                tb.Foreground = (!lensActive && sel) ? selectedBrush : unselectedBrush;
                tb.FontWeight = (!lensActive && sel) ? FontWeight.SemiBold : FontWeight.Medium;
            }
            else if (child is StackPanel sp)
            {
                foreach (var sub in sp.Children)
                {
                    if (sub is TextBlock stb)
                    {
                        stb.Foreground = (!lensActive && sel) ? selectedBrush : unselectedBrush;
                        stb.FontWeight = (!lensActive && sel) ? FontWeight.SemiBold : FontWeight.Medium;
                    }
                }
            }
        }
    }

    private void HookTopLevel()
    {
        var tl = TopLevel.GetTopLevel(this);
        if (tl is null || ReferenceEquals(tl, _hookedTopLevel)) return;
        UnhookTopLevel();
        _hookedTopLevel = tl;
        tl.AddHandler(PointerMovedEvent, OnTopLevelPointerMoved, RoutingStrategies.Tunnel, true);
        tl.AddHandler(PointerReleasedEvent, OnTopLevelPointerReleased, RoutingStrategies.Tunnel, true);
        tl.AddHandler(PointerCaptureLostEvent, OnTopLevelPointerCaptureLost, RoutingStrategies.Tunnel, true);
    }

    private void UnhookTopLevel()
    {
        if (_hookedTopLevel is null) return;
        _hookedTopLevel.RemoveHandler(PointerMovedEvent, OnTopLevelPointerMoved);
        _hookedTopLevel.RemoveHandler(PointerReleasedEvent, OnTopLevelPointerReleased);
        _hookedTopLevel.RemoveHandler(PointerCaptureLostEvent, OnTopLevelPointerCaptureLost);
        _hookedTopLevel = null;
    }

    private void StartSpringLoop()
    {
        if (_springRunning) return;
        var tl = TopLevel.GetTopLevel(this);
        if (tl is null || !IsEffectivelyVisible)
        {
            _indexSpring.Snap(_indexSpring.Target);
            _liftSpring.Snap(_liftSpring.Target);
            UpdateLabelStyles();
            UpdateVisuals();
            return;
        }

        _springRunning = true;
        _lastFrameTime = TimeSpan.Zero;
        tl.RequestAnimationFrame(OnAnimationFrame);
    }

    private void OnAnimationFrame(TimeSpan frameTime)
    {
        if (!_springRunning) return;

        double dt = _lastFrameTime == TimeSpan.Zero
            ? 1.0 / 60.0
            : Math.Clamp((frameTime - _lastFrameTime).TotalSeconds, 0.001, 0.05);
        _lastFrameTime = frameTime;

        bool active = false;
        if (_tapBloomRemaining > 0.0)
        {
            _tapBloomRemaining -= dt;
            active = true;
            if (_tapBloomRemaining <= 0.0 && _activePointerId is null && !IsLensLifted)
                _liftSpring.Target = 0.0;
        }

        active |= _indexSpring.Step(dt) | _liftSpring.Step(dt);
        UpdateLabelStyles();
        UpdateVisuals();

        if (active && TopLevel.GetTopLevel(this) is { } tl)
            tl.RequestAnimationFrame(OnAnimationFrame);
        else
            _springRunning = false;
    }

    private void UpdateVisuals()
    {
        bool dark = GlassPalette.IsDark(this);
        Opacity = IsEnabled ? 1.0 : 0.5;

        double totalW = Bounds.Width > 0 ? Bounds.Width : 240.0;
        double totalH = Bounds.Height > 0 ? Bounds.Height : 32.0;
        int count = Math.Max(1, Items.Count);

        if (_trackBg is not null)
        {
            _trackBg.Background = new SolidColorBrush(GlassPalette.SegmentedTrack(dark));
            _trackBg.CornerRadius = CornerRadius;
            _trackBg.BorderThickness = new Thickness(1.0);
            _trackBg.BorderBrush = new SolidColorBrush(GlassPalette.SolidWellBorder(dark));
        }

        double innerW = Math.Max(1.0, totalW - TrackPad * 2.0);
        double segW = innerW / count;
        double pillH = Math.Max(8.0, totalH - TrackPad * 2.0);

        double idx = _indexSpring.Value;
        double lift = Math.Clamp(_liftSpring.Value, 0.0, 1.0);
        double velStretch = Math.Clamp(Math.Abs(_indexSpring.Velocity) * 4.5, 0.0, 14.0);

        double centerX = TrackPad + (idx + 0.5) * segW;
        double centerY = totalH * 0.5;

        bool showLens = Items.Count > 0 && lift > 0.02;
        bool canWarp = showLens && CanWarpAllSegments();

        if (_restingPill is not null)
        {
            _restingPill.IsVisible = Items.Count > 0 && !showLens;
            _restingPill.Opacity = 1.0;
            _restingPill.Width = segW;
            _restingPill.Height = pillH;
            _restingPill.CornerRadius = new CornerRadius(pillH * 0.5);
            _restingPill.Background = new SolidColorBrush(GlassPalette.SegmentedRestingPill(dark));
            _restingPill.BorderThickness = new Thickness(dark ? 0.75 : 0.5);
            _restingPill.BorderBrush = new SolidColorBrush(dark
                ? Color.FromArgb(46, 255, 255, 255)
                : Color.FromArgb(16, 0, 0, 0));
            _restingPill.BoxShadow = dark
                ? new BoxShadows(new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = 1,
                    Blur = 4,
                    Color = Color.FromArgb(44, 0, 0, 0)
                })
                : new BoxShadows(new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = 1.5,
                    Blur = 6,
                    Color = Color.FromArgb(32, 0, 0, 0)
                });
            Canvas.SetLeft(_restingPill, centerX - segW * 0.5);
            Canvas.SetTop(_restingPill, centerY - pillH * 0.5);
        }

        if (_liftedLens is not null)
        {
            _liftedLens.IsVisible = showLens;
            if (showLens)
            {
                double lensW = segW + (LiftExpandX * 2.0) * lift + velStretch;
                double lensH = pillH + (LiftExpandY * 2.0) * lift - velStretch * 0.14;
                double lensLeft = centerX - lensW * 0.5;
                double lensTop = centerY - lensH * 0.5;

                _liftedLens.Width = lensW;
                _liftedLens.Height = lensH;
                _liftedLens.CornerRadiusDip = lensH * 0.5;
                _liftedLens.Opacity = 1.0;

                // Inverse-clip _labelsGrid outside the lifted lens capsule so base labels never
                // double up or collide with world-space warped labels while dragging across segments!
                if (_labelsGrid is not null)
                {
                    if (canWarp)
                    {
                        double holeR = Math.Max(1.0, (lensH - 1.0) * 0.5);
                        var excludeGroup = new GeometryGroup { FillRule = FillRule.EvenOdd };
                        excludeGroup.Children.Add(new RectangleGeometry(new Rect(-32, -32, innerW + 64, pillH + 64)));
                        excludeGroup.Children.Add(new RectangleGeometry(
                            new Rect(lensLeft - TrackPad + 0.5, lensTop - TrackPad + 0.5, Math.Max(2.0, lensW - 1.0), Math.Max(2.0, lensH - 1.0)),
                            holeR,
                            holeR));
                        _labelsGrid.Clip = excludeGroup;
                    }
                    else
                    {
                        _labelsGrid.Clip = null;
                    }
                }

                Action<SKCanvas, float, float>? warpDraw = null;
                if (canWarp)
                {
                    SKColor fg = GlassSkiaText.ToSkColor(GlassPalette.Label(dark));
                    float fontSize = (float)(13.0 * (1.0 + 0.06 * lift));
                    double restPillFade = Math.Clamp(1.0 - lift * 2.6, 0.0, 1.0);
                    Color basePillCol = GlassPalette.SegmentedRestingPill(dark);
                    SKColor pillCol = new(basePillCol.R, basePillCol.G, basePillCol.B, (byte)(basePillCol.A * restPillFade));

                    var segSnapshots = new (string? Text, GlassIconKind? IconKind, bool Enabled, float Cx, float Cy)[Items.Count];
                    float fixedCy = (float)(totalH * 0.5 - lensTop);
                    for (int i = 0; i < Items.Count; i++)
                    {
                        object raw = Items[i];
                        segSnapshots[i] = (
                            raw is GlassSegmentItem seg ? seg.Label : raw?.ToString(),
                            raw is GlassSegmentItem { Icon: GlassSymbol sym } ? sym.Kind : null,
                            IsItemEnabled(i),
                            (float)(TrackPad + (i + 0.5) * segW - lensLeft),
                            fixedCy);
                    }

                    warpDraw = (canvas, lw, lh) =>
                    {
                        if (pillCol.Alpha > 1)
                        {
                            using var pillPaint = new SKPaint { Color = pillCol, IsAntialias = true };
                            canvas.DrawRoundRect(SKRect.Create(0, 0, lw, lh), lh * 0.5f, lh * 0.5f, pillPaint);
                        }

                        for (int i = 0; i < segSnapshots.Length; i++)
                        {
                            var s = segSnapshots[i];
                            if (s.Cx < -segW || s.Cx > lw + segW)
                                continue;

                            SKColor itemFg = s.Enabled ? fg : fg.WithAlpha((byte)(fg.Alpha * 0.38f));
                            if (s.IconKind.HasValue && !string.IsNullOrEmpty(s.Text))
                            {
                                float iconSize = 14f;
                                float gap = 5f;
                                float textW = GlassSkiaText.MeasureWidth(s.Text, fontSize, GlassSkiaText.SemiBold);
                                float totalW = iconSize + gap + textW;
                                float iconCx = s.Cx - totalW * 0.5f + iconSize * 0.5f;
                                float textCx = s.Cx + totalW * 0.5f - textW * 0.5f;
                                GlassIcons.DrawOnSkia(canvas, s.IconKind.Value, iconCx, s.Cy, iconSize, itemFg);
                                GlassSkiaText.DrawCenteredText(canvas, s.Text, textCx, s.Cy, fontSize, GlassSkiaText.SemiBold, itemFg);
                            }
                            else if (s.IconKind.HasValue)
                            {
                                GlassIcons.DrawOnSkia(canvas, s.IconKind.Value, s.Cx, s.Cy, 15f, itemFg);
                            }
                            else if (!string.IsNullOrEmpty(s.Text))
                            {
                                GlassSkiaText.DrawCenteredText(canvas, s.Text, s.Cx, s.Cy, fontSize, GlassSkiaText.SemiBold, itemFg);
                            }
                        }
                    };
                }

                _liftedLens.Configure(LiquidGlassLensParams.ForSegmentedControl(dark, (float)lift), warpDraw);
                Canvas.SetLeft(_liftedLens, lensLeft);
                Canvas.SetTop(_liftedLens, lensTop);
            }
            else if (_labelsGrid is not null)
            {
                _labelsGrid.Clip = null;
            }
        }
    }

    internal void SetAnimationStateForTest(double fractionalIndex, double lift)
    {
        _indexSpring.Snap(fractionalIndex);
        _liftSpring.Snap(Math.Clamp(lift, 0.0, 1.0));
        UpdateLabelStyles();
        UpdateVisuals();
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassSegmentedControl>((_, scope) =>
        {
            var track = new Border
            {
                Name = "PART_Track",
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var restingPill = new Border
            {
                Name = "PART_RestingPill",
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var pillCanvas = new Canvas
            {
                ClipToBounds = false,
                IsHitTestVisible = false,
                Children = { restingPill }
            };

            var labelsGrid = new UniformGrid
            {
                Name = "PART_LabelsGrid",
                Rows = 1,
                Margin = new Thickness(TrackPad),
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var liftedLens = new GlassLensOverlay
            {
                Name = "PART_LiftedLens",
                CornerRadiusDip = 999.0,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var lensCanvas = new Canvas
            {
                ClipToBounds = false,
                IsHitTestVisible = false,
                Children = { liftedLens }
            };

            return new Grid
            {
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { track, pillCanvas, labelsGrid, lensCanvas }
            };
        });
}
