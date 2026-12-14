using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using LiquidGlassAvaloniaUI.Geometry;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// A glass shape item hosted inside a <see cref="LiquidGlassContainer"/> that merges seamlessly
/// with sibling items via SDF smooth-min (<c>smin</c>). Supports optional spring-physics dragging
/// and velocity-driven squash/stretch deformation.
/// </summary>
public class LiquidGlassItem : ContentControl
{
    public static readonly StyledProperty<double> CornerSmoothingProperty =
        AvaloniaProperty.Register<LiquidGlassItem, double>(nameof(CornerSmoothing), 1.0);

    public static readonly StyledProperty<bool> IsCircleProperty =
        AvaloniaProperty.Register<LiquidGlassItem, bool>(nameof(IsCircle), false);

    public static readonly StyledProperty<bool> IsDraggableProperty =
        AvaloniaProperty.Register<LiquidGlassItem, bool>(nameof(IsDraggable), false);

    /// <summary>
    /// Velocity-driven squash/stretch deformation factor when dragged (0..50, matching liquid-glass-studio's springSizeFactor).
    /// </summary>
    public static readonly StyledProperty<double> SpringSizeFactorProperty =
        AvaloniaProperty.Register<LiquidGlassItem, double>(nameof(SpringSizeFactor), 0.0);

    public static readonly StyledProperty<Vector> DragOffsetProperty =
        AvaloniaProperty.Register<LiquidGlassItem, Vector>(nameof(DragOffset), default);

    static LiquidGlassItem()
    {
        CornerRadiusProperty.OverrideDefaultValue<LiquidGlassItem>(new CornerRadius(28));
        ClipToBoundsProperty.OverrideDefaultValue<LiquidGlassItem>(false);
        BackgroundProperty.OverrideDefaultValue<LiquidGlassItem>(Brushes.Transparent);
    }

    private LiquidGlassContainer? _container;
    private Point _lastArrangedPosition;
    private int? _activePointerId;
    private TopLevel? _hookedTopLevel;
    private Point _pointerDownInContainer;
    private Vector _dragStartOffset;

    private SpringScalar _posX = new(stiffness: 210.0, dampingRatio: 0.78, epsilon: 0.15);
    private SpringScalar _posY = new(stiffness: 210.0, dampingRatio: 0.78, epsilon: 0.15);
    private SpringScalar _stretchX = new(stiffness: 180.0, dampingRatio: 0.62, epsilon: 0.05);
    private SpringScalar _stretchY = new(stiffness: 180.0, dampingRatio: 0.62, epsilon: 0.05);
    private bool _springRunning;
    private TimeSpan _lastFrameTime;

    public LiquidGlassItem()
    {
        AddHandler(PointerPressedEvent, OnSelfPointerPressed, RoutingStrategies.Tunnel, true);
    }

    public double CornerSmoothing
    {
        get => GetValue(CornerSmoothingProperty);
        set => SetValue(CornerSmoothingProperty, value);
    }

    public bool IsCircle
    {
        get => GetValue(IsCircleProperty);
        set => SetValue(IsCircleProperty, value);
    }

    public bool IsDraggable
    {
        get => GetValue(IsDraggableProperty);
        set => SetValue(IsDraggableProperty, value);
    }

    public double SpringSizeFactor
    {
        get => GetValue(SpringSizeFactorProperty);
        set => SetValue(SpringSizeFactorProperty, value);
    }

    public Vector DragOffset
    {
        get => GetValue(DragOffsetProperty);
        set => SetValue(DragOffsetProperty, value);
    }

    internal double DynamicWidthDelta => _stretchX.Value;
    internal double DynamicHeightDelta => _stretchY.Value;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _container = this.FindAncestorOfType<LiquidGlassContainer>();
        _container?.RegisterItem(this);

        var offset = DragOffset;
        _posX.Snap(offset.X);
        _posY.Snap(offset.Y);
        ApplyDragTransform();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        UnhookTopLevel();
        _activePointerId = null;
        _springRunning = false;
        _container?.UnregisterItem(this);
        _container = null;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void ArrangeCore(Rect finalRect)
    {
        base.ArrangeCore(finalRect);
        if (Bounds.Position != _lastArrangedPosition)
        {
            _lastArrangedPosition = Bounds.Position;
            _container?.NotifyItemChanged();
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        _container?.NotifyItemChanged();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == DragOffsetProperty)
        {
            var offset = DragOffset;
            if (!_springRunning)
            {
                _posX.Snap(offset.X);
                _posY.Snap(offset.Y);
                ApplyDragTransform();
            }
            _container?.NotifyItemChanged();
        }
        else if (change.Property == CornerRadiusProperty
                 || change.Property == CornerSmoothingProperty
                 || change.Property == IsCircleProperty
                 || change.Property == IsVisibleProperty
                 || change.Property == RenderTransformProperty
                 || change.Property == MarginProperty
                 || change.Property == Canvas.LeftProperty
                 || change.Property == Canvas.TopProperty)
        {
            _container?.NotifyItemChanged();
        }
    }

    internal bool TryBuildDescriptor(LiquidGlassContainer container, out LiquidGlassShapeDescriptor descriptor)
    {
        descriptor = default;
        if (!IsVisible || Bounds.Width <= 0 || Bounds.Height <= 0)
            return false;

        Point? center = this.TranslatePoint(new Point(Bounds.Width * 0.5, Bounds.Height * 0.5), container);
        if (center is null)
            return false;

        double w = Math.Max(8.0, Bounds.Width + DynamicWidthDelta);
        double h = Math.Max(8.0, Bounds.Height + DynamicHeightDelta);
        var cr = CornerRadius;
        double rawR = Math.Max(Math.Max(cr.TopLeft, cr.TopRight), Math.Max(cr.BottomLeft, cr.BottomRight));
        double r = IsCircle ? Math.Min(w, h) * 0.5 : ContinuousCornerMath.ClampRadius(w, h, rawR);

        if (IsCircle)
        {
            double d = Math.Min(w, h);
            descriptor = LiquidGlassShapeDescriptor.Create(center.Value.X, center.Value.Y, d, d, d * 0.5, 0.0);
        }
        else
        {
            descriptor = LiquidGlassShapeDescriptor.Create(center.Value.X, center.Value.Y, w, h, r, Math.Clamp(CornerSmoothing, 0.0, 1.0));
        }

        return true;
    }

    // --- Smooth Spring Dragging ---

    private void OnSelfPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsDraggable || _activePointerId is not null)
            return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        if (IsCircle && Bounds.Width > 0 && Bounds.Height > 0)
        {
            var localPt = e.GetPosition(this);
            double dx = localPt.X - Bounds.Width * 0.5;
            double dy = localPt.Y - Bounds.Height * 0.5;
            double r = Math.Min(Bounds.Width, Bounds.Height) * 0.5 + 2.0;
            if (dx * dx + dy * dy > r * r)
                return;
        }

        Visual reference = (Visual?)_container ?? (Visual?)TopLevel.GetTopLevel(this) ?? this;
        _activePointerId = e.Pointer.Id;
        _pointerDownInContainer = e.GetPosition(reference);
        _dragStartOffset = new Vector(_posX.Value, _posY.Value);
        HookTopLevel();
        e.Handled = true;
    }

    private void OnTopLevelPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_activePointerId is null || e.Pointer.Id != _activePointerId.Value)
            return;

        Visual reference = (Visual?)_container ?? _hookedTopLevel ?? (Visual)this;
        Point current = e.GetPosition(reference);
        Vector delta = current - _pointerDownInContainer;
        _posX.Target = _dragStartOffset.X + delta.X;
        _posY.Target = _dragStartOffset.Y + delta.Y;
        StartSpringLoop();
    }

    private void OnTopLevelPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_activePointerId is null || e.Pointer.Id != _activePointerId.Value)
            return;
        EndDrag();
    }

    private void OnTopLevelPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_activePointerId is not null)
            EndDrag();
    }

    private void EndDrag()
    {
        _activePointerId = null;
        UnhookTopLevel();
        _stretchX.Target = 0.0;
        _stretchY.Target = 0.0;
        StartSpringLoop();
    }

    private void HookTopLevel()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null || ReferenceEquals(topLevel, _hookedTopLevel))
            return;

        UnhookTopLevel();
        _hookedTopLevel = topLevel;
        topLevel.AddHandler(PointerMovedEvent, OnTopLevelPointerMoved, RoutingStrategies.Tunnel, true);
        topLevel.AddHandler(PointerReleasedEvent, OnTopLevelPointerReleased, RoutingStrategies.Tunnel, true);
        topLevel.AddHandler(PointerCaptureLostEvent, OnTopLevelPointerCaptureLost, RoutingStrategies.Tunnel, true);
    }

    private void UnhookTopLevel()
    {
        if (_hookedTopLevel is null)
            return;
        _hookedTopLevel.RemoveHandler(PointerMovedEvent, OnTopLevelPointerMoved);
        _hookedTopLevel.RemoveHandler(PointerReleasedEvent, OnTopLevelPointerReleased);
        _hookedTopLevel.RemoveHandler(PointerCaptureLostEvent, OnTopLevelPointerCaptureLost);
        _hookedTopLevel = null;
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

        bool active = _posX.Step(dt) | _posY.Step(dt);

        double factor = Math.Clamp(SpringSizeFactor, 0.0, 50.0);
        if (factor > 0.01)
        {
            // Area-preserving velocity squash/stretch matching liquid-glass-studio's springSizeFactor
            double vx = Math.Abs(_posX.Velocity);
            double vy = Math.Abs(_posY.Velocity);
            double speedStretchX = Math.Clamp((vx - vy * 0.5) * 0.003 * factor, -Bounds.Width * 0.25, Bounds.Width * 0.35);
            double speedStretchY = Math.Clamp((vy - vx * 0.5) * 0.003 * factor, -Bounds.Height * 0.25, Bounds.Height * 0.35);
            _stretchX.Target = speedStretchX;
            _stretchY.Target = speedStretchY;
        }
        else
        {
            _stretchX.Target = 0.0;
            _stretchY.Target = 0.0;
        }

        active |= _stretchX.Step(dt) | _stretchY.Step(dt);

        ApplyDragTransform();
        SetCurrentValue(DragOffsetProperty, new Vector(_posX.Value, _posY.Value));
        _container?.NotifyItemChanged();

        if (active && TopLevel.GetTopLevel(this) is { } topLevel)
            topLevel.RequestAnimationFrame(OnAnimationFrame);
        else
            _springRunning = false;
    }

    private void ApplyDragTransform()
    {
        if (Math.Abs(_posX.Value) < 0.01 && Math.Abs(_posY.Value) < 0.01)
            RenderTransform = null;
        else
            RenderTransform = new TranslateTransform(_posX.Value, _posY.Value);
    }
}
