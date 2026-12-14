using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Media;
using LiquidGlassAvaloniaUI.Geometry;
using LiquidGlassAvaloniaUI.Rendering;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// A container that renders up to 8 descendant <see cref="LiquidGlassItem"/> shapes (or explicit
/// <see cref="CustomShapes"/>) in a shared SDF smooth-min (<c>smin</c>) pass, enabling true Apple
/// Liquid Glass blob merging, continuous refraction across concave necks, and unified cast shadows.
/// </summary>
public class LiquidGlassContainer : LiquidGlassControlBase
{
    public static readonly StyledProperty<double> MergeRadiusProperty =
        AvaloniaProperty.Register<LiquidGlassContainer, double>(nameof(MergeRadius), 36.0);

    static LiquidGlassContainer()
    {
        TemplateProperty.OverrideDefaultValue<LiquidGlassContainer>(CreateDefaultTemplate());
    }

    private readonly LiquidGlassBlurEngine _blurEngine = new();
    private readonly List<LiquidGlassItem> _items = new();
    private readonly LiquidGlassShapeDescriptor[] _shapeBuffer = new LiquidGlassShapeDescriptor[8];

    private GroupShadowHost? _shadowHost;
    private GroupOpticalHost? _opticalHost;

    // Cached primary rounded-rect contour for exact dark-edge phase
    private (float W, float H, float R, float S) _contourKey;
    private ContinuousCornerMath.ContourData _cachedContour = new(new float[ContinuousCornerMath.MaxContourPoints * 4], 0, 0.01f);

    private IReadOnlyList<LiquidGlassShapeDescriptor>? _customShapes;

    /// <summary>
    /// SDF smooth-minimum (<c>smin</c>) liquid fusion radius in DIPs. Set to 0 for sharp non-merging union.
    /// </summary>
    public double MergeRadius
    {
        get => GetValue(MergeRadiusProperty);
        set => SetValue(MergeRadiusProperty, value);
    }

    /// <summary>
    /// Optional programmatic shapes (up to 8) rendered directly without needing child <see cref="LiquidGlassItem"/> controls.
    /// Call <see cref="InvalidateGlass"/> after mutating the collection.
    /// </summary>
    public IReadOnlyList<LiquidGlassShapeDescriptor>? CustomShapes
    {
        get => _customShapes;
        set
        {
            _customShapes = value;
            InvalidateGlassLayers();
        }
    }

    /// <summary>
    /// Forces the shared shadow and optical liquid glass layers to re-render on the next frame.
    /// </summary>
    public void InvalidateGlass() => InvalidateGlassLayers();

    internal void RegisterItem(LiquidGlassItem item)
    {
        if (!_items.Contains(item))
            _items.Add(item);
        InvalidateGlassLayers();
    }

    internal void UnregisterItem(LiquidGlassItem item)
    {
        if (_items.Remove(item))
            InvalidateGlassLayers();
    }

    internal void NotifyItemChanged() => InvalidateGlassLayers();

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _shadowHost = e.NameScope.Find<GroupShadowHost>("PART_ShadowHost");
        _opticalHost = e.NameScope.Find<GroupOpticalHost>("PART_OpticalHost");

        if (_shadowHost is not null) _shadowHost.Owner = this;
        if (_opticalHost is not null) _opticalHost.Owner = this;

        InvalidateGlassLayers();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _blurEngine.Dispose();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        InvalidateGlassLayers();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MergeRadiusProperty)
            InvalidateGlassLayers();
    }

    protected override void InvalidateGlassLayers()
    {
        _shadowHost?.InvalidateVisual();
        _opticalHost?.InvalidateVisual();
    }

    private int CollectShapes(out Rect unionBounds, out int primaryRectIndex)
    {
        unionBounds = default;
        primaryRectIndex = -1;
        int count = 0;

        if (_customShapes is { Count: > 0 } custom)
        {
            for (int i = 0; i < custom.Count && count < 8; i++)
            {
                var s = custom[i];
                if (s.HalfWidth <= 0 || s.HalfHeight <= 0)
                    continue;
                _shapeBuffer[count] = s;
                if (primaryRectIndex < 0 && !s.IsCircle)
                    primaryRectIndex = count;
                var r = new Rect(s.CenterX - s.HalfWidth, s.CenterY - s.HalfHeight, s.HalfWidth * 2, s.HalfHeight * 2);
                unionBounds = count == 0 ? r : unionBounds.Union(r);
                count++;
            }
            return count;
        }

        for (int i = 0; i < _items.Count && count < 8; i++)
        {
            if (!_items[i].TryBuildDescriptor(this, out var s))
                continue;
            _shapeBuffer[count] = s;
            if (primaryRectIndex < 0 && !s.IsCircle)
                primaryRectIndex = count;
            var r = new Rect(s.CenterX - s.HalfWidth, s.CenterY - s.HalfHeight, s.HalfWidth * 2, s.HalfHeight * 2);
            unionBounds = count == 0 ? r : unionBounds.Union(r);
            count++;
        }

        return count;
    }

    private void EnsurePrimaryContour(int primaryRectIndex)
    {
        if (primaryRectIndex < 0)
        {
            _cachedContour = new ContinuousCornerMath.ContourData(
                new float[ContinuousCornerMath.MaxContourPoints * 4], 0, 0.01f);
            return;
        }

        ref readonly var s = ref _shapeBuffer[primaryRectIndex];
        float w = s.HalfWidth * 2f;
        float h = s.HalfHeight * 2f;
        var key = (MathF.Round(w, 1), MathF.Round(h, 1), MathF.Round(s.Radius, 1), MathF.Round(s.Smoothing, 3));
        if (key == _contourKey && _cachedContour.Count > 0)
            return;

        _contourKey = key;
        _cachedContour = ContinuousCornerMath.BuildRectangleContour(w, h, s.Radius, s.Smoothing);
    }

    internal void RenderShadow(DrawingContext context, Size size)
    {
        if (size.Width <= 0 || size.Height <= 0)
            return;

        var p = ResolveRenderParams();
        if (p.ShadowIntensity <= 0.0005f || p.ShadowExpand <= 0.0005f || p.ShadowColor.A == 0)
            return;

        int count = CollectShapes(out var unionBounds, out _);
        if (count == 0)
            return;

        double mergePad = Math.Max(0.0, MergeRadius) * 0.5;
        double pad = p.ShadowExpand * 4.5 + Math.Max(Math.Abs(p.ShadowOffset.X), Math.Abs(p.ShadowOffset.Y)) + mergePad + 4.0;
        var shadowBounds = unionBounds.Inflate(pad);
        context.Custom(new LiquidGlassShadowDrawOperation(
            shadowBounds,
            (LiquidGlassShapeDescriptor[])_shapeBuffer.Clone(),
            count,
            (float)Math.Max(0.0, MergeRadius),
            p));
    }

    internal void RenderOptical(DrawingContext context, Size size)
    {
        if (size.Width <= 0 || size.Height <= 0)
            return;

        int count = CollectShapes(out var unionBounds, out int primaryRectIndex);
        if (count == 0)
            return;

        EnsurePrimaryContour(primaryRectIndex);
        var p = ResolveRenderParams();
        double mergePad = Math.Max(0.0, MergeRadius) * 0.5 + 3.0;
        var drawBounds = unionBounds.Inflate(mergePad);

        context.Custom(new LiquidGlassDrawOperation(
            drawBounds,
            (LiquidGlassShapeDescriptor[])_shapeBuffer.Clone(),
            count,
            (float)Math.Max(0.0, MergeRadius),
            primaryRectIndex,
            _cachedContour,
            p,
            _blurEngine));
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<LiquidGlassContainer>((parent, scope) =>
        {
            var shadowHost = new GroupShadowHost
            {
                Name = "PART_ShadowHost",
                IsHitTestVisible = false,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var opticalHost = new GroupOpticalHost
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

            return new Grid
            {
                ClipToBounds = false,
                Children = { shadowHost, opticalHost, presenter }
            };
        });

    private sealed class GroupShadowHost : Control
    {
        public LiquidGlassContainer? Owner { get; set; }

        public override void Render(DrawingContext context)
        {
            Owner?.RenderShadow(context, Bounds.Size);
        }
    }

    private sealed class GroupOpticalHost : Control
    {
        public LiquidGlassContainer? Owner { get; set; }

        public GroupOpticalHost()
        {
            BackdropEffect = new BlurEffect { Radius = 0.001 };
            BackdropEffectCache = new VolatileBackdropEffectCache();
            // Subtree tracks ONLY the tight union AABB of active glass shapes (never empty container space or shadow pad).
            BackdropEffectBoundsSource = BackdropEffectBoundsSource.Subtree;
        }

        public override void Render(DrawingContext context)
        {
            Owner?.RenderOptical(context, Bounds.Size);
        }
    }
}
