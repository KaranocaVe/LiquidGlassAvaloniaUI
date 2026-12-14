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
using LiquidGlassAvaloniaUI.Geometry;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// A physically-based Apple Liquid Glass surface control powered by Avalonia 12.2's compositor
/// backdrop invalidation and zero-copy Skia GPU surface snapshots.
/// </summary>
public class LiquidGlassSurface : LiquidGlassControlBase
{
    public static readonly StyledProperty<double> CornerSmoothingProperty =
        AvaloniaProperty.Register<LiquidGlassSurface, double>(nameof(CornerSmoothing), 1.0);

    public static readonly StyledProperty<bool> IsInteractiveProperty =
        AvaloniaProperty.Register<LiquidGlassSurface, bool>(nameof(IsInteractive), false);

    public static readonly StyledProperty<double> InteractiveScaleDipProperty =
        AvaloniaProperty.Register<LiquidGlassSurface, double>(nameof(InteractiveScaleDip), 5.0);

    static LiquidGlassSurface()
    {
        CornerRadiusProperty.OverrideDefaultValue<LiquidGlassSurface>(new CornerRadius(28));
        TemplateProperty.OverrideDefaultValue<LiquidGlassSurface>(CreateDefaultTemplate());
    }

    private readonly LiquidGlassBlurEngine _blurEngine = new();

    private ShadowHostControl? _shadowHost;
    private OpticalHostControl? _opticalHost;
    private Panel? _contentClipHost;

    // Cached G2 geometry & contour keyed by (Width, Height, radius, smoothing)
    private (double W, double H, double R, double S) _geomKey;
    private LiquidGlassShapeDescriptor _cachedShape;
    private ContinuousCornerMath.ContourData _cachedContour = new(new float[ContinuousCornerMath.MaxContourPoints * 4], 0, 0.01f);
    private Avalonia.Media.Geometry? _cachedClip;

    // Native VSync spring state for IsInteractive press/drag deformation
    private int? _activePointerId;
    private TopLevel? _hookedTopLevel;
    private Point _pressStart;
    private SpringScalar _pressSpring = new(stiffness: 340.0, dampingRatio: 0.56, epsilon: 0.001);
    private SpringScalar _dragXSpring = new(stiffness: 340.0, dampingRatio: 0.56, epsilon: 0.15);
    private SpringScalar _dragYSpring = new(stiffness: 340.0, dampingRatio: 0.56, epsilon: 0.15);
    private bool _springLoopRunning;
    private TimeSpan _lastFrameTime;

    public LiquidGlassSurface()
    {
        RenderTransformOrigin = RelativePoint.Center;
        AddHandler(PointerPressedEvent, OnSelfPointerPressed, RoutingStrategies.Tunnel, true);
    }

    /// <summary>
    /// Continuous corner smoothing factor (0 = circular arc, 1 = Apple G² cubic curvature transition). Default: 1.0.
    /// </summary>
    public double CornerSmoothing
    {
        get => GetValue(CornerSmoothingProperty);
        set => SetValue(CornerSmoothingProperty, value);
    }

    /// <summary>
    /// Enables tactile spring press and elastic drag deformation synchronized to display VSync.
    /// </summary>
    public bool IsInteractive
    {
        get => GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    /// <summary>
    /// Maximum elastic expansion in DIPs when pressed while <see cref="IsInteractive"/> is true.
    /// </summary>
    public double InteractiveScaleDip
    {
        get => GetValue(InteractiveScaleDipProperty);
        set => SetValue(InteractiveScaleDipProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _shadowHost = e.NameScope.Find<ShadowHostControl>("PART_ShadowHost");
        _opticalHost = e.NameScope.Find<OpticalHostControl>("PART_OpticalHost");
        _contentClipHost = e.NameScope.Find<Panel>("PART_ContentClipHost");

        if (_shadowHost is not null) _shadowHost.Owner = this;
        if (_opticalHost is not null) _opticalHost.Owner = this;

        UpdateContentClip();
        InvalidateGlassLayers();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        UnhookTopLevel();
        _activePointerId = null;
        _springLoopRunning = false;
        _blurEngine.Dispose();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateContentClip();
        InvalidateGlassLayers();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CornerRadiusProperty || change.Property == CornerSmoothingProperty)
        {
            UpdateContentClip();
            InvalidateGlassLayers();
        }
        else if (change.Property == IsInteractiveProperty && !IsInteractive)
        {
            UnhookTopLevel();
            _activePointerId = null;
            RenderTransform = null;
        }
    }

    protected override void InvalidateGlassLayers()
    {
        _shadowHost?.InvalidateVisual();
        _opticalHost?.InvalidateVisual();
    }

    private double ResolveEffectiveRadius(double width, double height)
    {
        var cr = CornerRadius;
        double raw = Math.Max(Math.Max(cr.TopLeft, cr.TopRight), Math.Max(cr.BottomLeft, cr.BottomRight));
        return ContinuousCornerMath.ClampRadius(width, height, raw);
    }

    private void EnsureGeometryCache(double width, double height)
    {
        double radius = ResolveEffectiveRadius(width, height);
        double smoothing = Math.Clamp(CornerSmoothing, 0.0, 1.0);
        var key = (Math.Round(width, 2), Math.Round(height, 2), Math.Round(radius, 2), Math.Round(smoothing, 3));
        if (key == _geomKey && _cachedClip is not null)
            return;

        _geomKey = key;
        _cachedShape = LiquidGlassShapeDescriptor.Create(width * 0.5, height * 0.5, width, height, radius, smoothing);
        _cachedContour = _cachedShape.IsCircle
            ? new ContinuousCornerMath.ContourData(new float[ContinuousCornerMath.MaxContourPoints * 4], 0, _cachedShape.ArcRate)
            : ContinuousCornerMath.BuildRectangleContour(width, height, radius, smoothing);
        _cachedClip = ContinuousCornerMath.BuildClipGeometry(width, height, radius, smoothing);
    }

    private void UpdateContentClip()
    {
        if (_contentClipHost is null || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        EnsureGeometryCache(Bounds.Width, Bounds.Height);
        _contentClipHost.Clip = _cachedClip;
    }

    internal void RenderShadow(DrawingContext context, Size size)
    {
        if (size.Width <= 0 || size.Height <= 0)
            return;

        var p = ResolveRenderParams();
        if (p.ShadowIntensity <= 0.0005f || p.ShadowExpand <= 0.0005f || p.ShadowColor.A == 0)
            return;

        EnsureGeometryCache(size.Width, size.Height);

        double pad = p.ShadowExpand * 4.5 + Math.Max(Math.Abs(p.ShadowOffset.X), Math.Abs(p.ShadowOffset.Y)) + 4.0;
        var shadowBounds = new Rect(-pad, -pad, size.Width + pad * 2.0, size.Height + pad * 2.0);
        context.Custom(new LiquidGlassShadowDrawOperation(shadowBounds, [_cachedShape], 1, 0f, p));
    }

    internal void RenderOptical(DrawingContext context, Size size)
    {
        if (size.Width <= 0 || size.Height <= 0)
            return;

        EnsureGeometryCache(size.Width, size.Height);

        var p = ResolveRenderParams();
        // Tight 2 DIP AA fringe pad so BackdropEffectBoundsSource.Layout stays completely isolated from neighbors.
        var opBounds = new Rect(-2, -2, size.Width + 4, size.Height + 4);
        context.Custom(new LiquidGlassDrawOperation(
            opBounds,
            [_cachedShape],
            shapeCount: 1,
            mergeRate: 0f,
            contourShapeIndex: 0,
            _cachedContour,
            p,
            _blurEngine));
    }

    // --- Interactive VSync Spring Deformation ---

    private void OnSelfPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsInteractive || _activePointerId is not null)
            return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        _activePointerId = e.Pointer.Id;
        _pressStart = e.GetPosition(this);
        _pressSpring.Target = 1.0;
        _dragXSpring.Snap(0.0);
        _dragYSpring.Snap(0.0);

        HookTopLevel();
        StartSpringLoop();
    }

    private void OnTopLevelPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_activePointerId is null || e.Pointer.Id != _activePointerId.Value)
            return;

        Point current = e.GetPosition(this);
        _dragXSpring.Target = current.X - _pressStart.X;
        _dragYSpring.Target = current.Y - _pressStart.Y;
        StartSpringLoop();
    }

    private void OnTopLevelPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_activePointerId is null || e.Pointer.Id != _activePointerId.Value)
            return;
        EndInteraction();
    }

    private void OnTopLevelPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_activePointerId is not null)
            EndInteraction();
    }

    private void EndInteraction()
    {
        _activePointerId = null;
        UnhookTopLevel();
        _pressSpring.Target = 0.0;
        _dragXSpring.Target = 0.0;
        _dragYSpring.Target = 0.0;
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
        if (_springLoopRunning)
            return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        _springLoopRunning = true;
        _lastFrameTime = TimeSpan.Zero;
        topLevel.RequestAnimationFrame(OnAnimationFrame);
    }

    private void OnAnimationFrame(TimeSpan frameTime)
    {
        if (!_springLoopRunning)
            return;

        double dt = _lastFrameTime == TimeSpan.Zero
            ? 1.0 / 60.0
            : Math.Clamp((frameTime - _lastFrameTime).TotalSeconds, 0.001, 0.05);
        _lastFrameTime = frameTime;

        bool active = _pressSpring.Step(dt);
        active |= _dragXSpring.Step(dt);
        active |= _dragYSpring.Step(dt);

        ApplySpringDeformation();

        if (active && TopLevel.GetTopLevel(this) is { } topLevel)
            topLevel.RequestAnimationFrame(OnAnimationFrame);
        else
            _springLoopRunning = false;
    }

    private void ApplySpringDeformation()
    {
        if (!IsInteractive || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            RenderTransform = null;
            return;
        }

        double w = Bounds.Width;
        double h = Bounds.Height;
        double minDim = Math.Min(w, h);
        double maxDim = Math.Max(w, h);
        double progress = Math.Clamp(_pressSpring.Value, 0.0, 1.5);
        double maxScale = Math.Max(0.0, InteractiveScaleDip);

        double baseScale = 1.0 + (maxScale / Math.Max(minDim, 1.0)) * progress;
        double dx = _dragXSpring.Value;
        double dy = _dragYSpring.Value;

        double tx = minDim * Math.Tanh(0.05 * dx / Math.Max(minDim, 1.0));
        double ty = minDim * Math.Tanh(0.05 * dy / Math.Max(minDim, 1.0));

        double dragScale = maxScale / Math.Max(minDim, 1.0);
        double angle = Math.Atan2(dy, dx);
        double sx = baseScale + dragScale * Math.Abs(Math.Cos(angle) * dx / Math.Max(maxDim, 1.0)) * Math.Min(w / h, 1.0);
        double sy = baseScale + dragScale * Math.Abs(Math.Sin(angle) * dy / Math.Max(maxDim, 1.0)) * Math.Min(h / w, 1.0);

        if (Math.Abs(tx) < 0.01 && Math.Abs(ty) < 0.01 && Math.Abs(sx - 1.0) < 0.0005 && Math.Abs(sy - 1.0) < 0.0005)
            RenderTransform = null;
        else
            RenderTransform = new MatrixTransform(Matrix.CreateScale(sx, sy) * Matrix.CreateTranslation(tx, ty));
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<LiquidGlassSurface>((parent, scope) =>
        {
            var shadowHost = new ShadowHostControl
            {
                Name = "PART_ShadowHost",
                IsHitTestVisible = false,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var opticalHost = new OpticalHostControl
            {
                Name = "PART_OpticalHost",
                IsHitTestVisible = false,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var presenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                [!ContentPresenter.ContentProperty] = new TemplateBinding(ContentProperty),
                [!ContentPresenter.ContentTemplateProperty] = new TemplateBinding(ContentTemplateProperty),
                [!ContentPresenter.HorizontalContentAlignmentProperty] = new TemplateBinding(HorizontalContentAlignmentProperty),
                [!ContentPresenter.VerticalContentAlignmentProperty] = new TemplateBinding(VerticalContentAlignmentProperty),
                [!ContentPresenter.PaddingProperty] = new TemplateBinding(PaddingProperty),
            }.RegisterInNameScope(scope);

            var contentClipHost = new Panel
            {
                Name = "PART_ContentClipHost",
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Children = { presenter }
            }.RegisterInNameScope(scope);

            return new Grid
            {
                ClipToBounds = false,
                Children = { shadowHost, opticalHost, contentClipHost }
            };
        });

    private sealed class ShadowHostControl : Control
    {
        public LiquidGlassSurface? Owner { get; set; }

        public override void Render(DrawingContext context)
        {
            Owner?.RenderShadow(context, Bounds.Size);
        }
    }

    private sealed class OpticalHostControl : Control
    {
        public LiquidGlassSurface? Owner { get; set; }

        public OpticalHostControl()
        {
            // Avalonia 12.2 compositor backdrop trigger:
            // - Guarantees ServerCompositionTarget provides a readable GPU SKSurface
            // - Enables BackdropVolatilePass whole-AABB dirty-rect expansion & glass-over-glass cascade
            // - Radius = 0.001 DIP (sigma ~ 0.0005) preserves bit-exact sharp pixels on the canvas
            // - BoundsSource = Layout keeps backdrop AABB tight to the glass, decoupled from outer cast shadow
            BackdropEffect = new BlurEffect { Radius = 0.001 };
            BackdropEffectCache = new VolatileBackdropEffectCache();
            BackdropEffectBoundsSource = BackdropEffectBoundsSource.Layout;
        }

        public override void Render(DrawingContext context)
        {
            Owner?.RenderOptical(context, Bounds.Size);
        }
    }
}
