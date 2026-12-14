using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using SkiaSharp;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Built-in crisp Apple SF-inspired vector icons (20×20 coordinate space) for Liquid Glass UI components.
/// Works seamlessly with Avalonia's visual tree and renders directly to Skia <see cref="SKPath"/>
/// inside <see cref="GlassTabBar"/>'s lifted refractive content-warp shader.
/// </summary>
public enum GlassIconKind
{
    SlidersHorizontal,
    Layers,
    Sparkles,
    Gear,
    Eye,
    EyeSlash,
    Moon,
    Sun,
    Heart,
    Ellipsis,
    Search,
    Close,
    Plus,
    Minus,
    Checkmark,
    ChevronLeft,
    ChevronRight,
    ArrowUp,
    Lock,
    Home,
    Radio,
    MusicLibrary,
    Compose,
    FilterLines,
    Mail,
    Bag,
    Paperclip,
    Trash,
    Star,
    Bell,
    Play,
    Forward,
    Info,
    Warning,
    Error,
    Success,
    Share,
    Folder
}

/// <summary>
/// Lightweight vector icon control that renders a crisp <see cref="GlassIconKind"/>,
/// automatically inherits <see cref="TextElement.ForegroundProperty"/>, and provides
/// direct Skia rendering for <see cref="GlassTabBar"/>'s optical content warp.
/// </summary>
public sealed class GlassSymbol : Control
{
    public static readonly StyledProperty<GlassIconKind> KindProperty =
        AvaloniaProperty.Register<GlassSymbol, GlassIconKind>(nameof(Kind), GlassIconKind.Sparkles);

    public static readonly StyledProperty<double> IconSizeProperty =
        AvaloniaProperty.Register<GlassSymbol, double>(nameof(IconSize), 20.0);

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<GlassSymbol>();

    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<GlassSymbol, double>(nameof(StrokeThickness), 1.85);

    static GlassSymbol()
    {
        AffectsRender<GlassSymbol>(KindProperty, IconSizeProperty, ForegroundProperty, StrokeThicknessProperty);
        AffectsMeasure<GlassSymbol>(IconSizeProperty);
    }

    public GlassSymbol()
    {
        IsHitTestVisible = false;
    }

    public GlassSymbol(GlassIconKind kind, double size = 20.0, IBrush? foreground = null)
        : this()
    {
        Kind = kind;
        IconSize = size;
        if (foreground is not null)
            Foreground = foreground;
    }

    public GlassIconKind Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public double IconSize
    {
        get => GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public double StrokeThickness
    {
        get => GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double s = Math.Max(4.0, IconSize);
        return new Size(s, s);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        double w = Bounds.Width > 0 ? Bounds.Width : IconSize;
        double h = Bounds.Height > 0 ? Bounds.Height : IconSize;
        double size = Math.Min(w, h);
        if (size <= 0.5)
            return;

        IBrush brush = Foreground ?? Brushes.Black;
        var spec = GlassIcons.GetSpec(Kind);
        double scale = size / 20.0;
        double ox = (w - size) * 0.5;
        double oy = (h - size) * 0.5;

        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(ox, oy)))
        {
            if (spec.FilledGeometry is not null)
            {
                context.DrawGeometry(brush, null, spec.FilledGeometry);
            }
            if (spec.StrokeGeometry is not null)
            {
                double sw = spec.DefaultStrokeWidth > 0 ? spec.DefaultStrokeWidth : StrokeThickness;
                var pen = new Pen(brush, sw, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
                context.DrawGeometry(null, pen, spec.StrokeGeometry);
            }
        }
    }
}

/// <summary>
/// Crisp zero-dependency SF-inspired vector icon library used across Liquid Glass components,
/// Studio Demo, and Skia optical content-warp pipelines.
/// </summary>
public static class GlassIcons
{
    internal sealed class IconSpec
    {
        public string? FillSvg { get; }
        public string? StrokeSvg { get; }
        public double DefaultStrokeWidth { get; }

        private Avalonia.Media.Geometry? _fillGeom;
        private Avalonia.Media.Geometry? _strokeGeom;
        private SKPath? _fillSkPath;
        private SKPath? _strokeSkPath;

        public IconSpec(string? fillSvg, string? strokeSvg, double defaultStrokeWidth = 1.85)
        {
            FillSvg = fillSvg;
            StrokeSvg = strokeSvg;
            DefaultStrokeWidth = defaultStrokeWidth;
        }

        public Avalonia.Media.Geometry? FilledGeometry =>
            FillSvg is null ? null : (_fillGeom ??= Avalonia.Media.Geometry.Parse(FillSvg));

        public Avalonia.Media.Geometry? StrokeGeometry =>
            StrokeSvg is null ? null : (_strokeGeom ??= Avalonia.Media.Geometry.Parse(StrokeSvg));

        public SKPath? FilledSkPath =>
            FillSvg is null ? null : (_fillSkPath ??= SKPath.ParseSvgPathData(FillSvg));

        public SKPath? StrokeSkPath =>
            StrokeSvg is null ? null : (_strokeSkPath ??= SKPath.ParseSvgPathData(StrokeSvg));
    }

    private static readonly Dictionary<GlassIconKind, IconSpec> s_specs = new()
    {
        // iOS 27 Tab Bar: Controls (slider.horizontal.3)
        [GlassIconKind.SlidersHorizontal] = new(
            fillSvg: null,
            strokeSvg: "M 2.5,5.5 L 6.2,5.5 M 10.2,5.5 L 17.5,5.5 M 8.2,3.6 A 1.9,1.9 0 1 0 8.2,7.4 A 1.9,1.9 0 1 0 8.2,3.6 Z " +
                       "M 2.5,10 L 11.4,10 M 15.4,10 L 17.5,10 M 13.4,8.1 A 1.9,1.9 0 1 0 13.4,11.9 A 1.9,1.9 0 1 0 13.4,8.1 Z " +
                       "M 2.5,14.5 L 5.2,14.5 M 9.2,14.5 L 17.5,14.5 M 7.2,12.6 A 1.9,1.9 0 1 0 7.2,16.4 A 1.9,1.9 0 1 0 7.2,12.6 Z",
            defaultStrokeWidth: 1.55),

        // iOS 27 Tab Bar: Surfaces (square.3.layers.3d.top.filled)
        [GlassIconKind.Layers] = new(
            fillSvg: "M 10,2.6 L 17.4,6.4 L 10,10.2 L 2.6,6.4 Z",
            strokeSvg: "M 3.2,10.2 L 10,13.7 L 16.8,10.2 M 3.2,13.7 L 10,17.2 L 16.8,13.7",
            defaultStrokeWidth: 1.75),

        // iOS 27 Tab Bar: Lenses (sparkles)
        [GlassIconKind.Sparkles] = new(
            fillSvg: "M 10.6,2.2 C 11.1,6.5 12.6,8.0 16.9,8.5 C 12.6,9.0 11.1,10.5 10.6,14.8 C 10.1,10.5 8.6,9.0 4.3,8.5 C 8.6,8.0 10.1,6.5 10.6,2.2 Z " +
                     "M 5.2,12.2 C 5.5,14.1 6.2,14.8 8.1,15.1 C 6.2,15.4 5.5,16.1 5.2,18.0 C 4.9,16.1 4.2,15.4 2.3,15.1 C 4.2,14.8 4.9,14.1 5.2,12.2 Z " +
                     "M 15.5,13.2 C 15.7,14.4 16.2,14.9 17.4,15.1 C 16.2,15.3 15.7,15.8 15.5,17.0 C 15.3,15.8 14.8,15.3 13.6,15.1 C 14.8,14.9 15.3,14.4 15.5,13.2 Z",
            strokeSvg: null),

        // iOS 27 Tab Bar: Settings (gearshape.fill — symmetrically centered at 10,10)
        [GlassIconKind.Gear] = new(
            fillSvg: "M 8.6,1.8 L 11.4,1.8 L 11.9,3.7 C 12.5,3.9 13.0,4.1 13.5,4.4 L 15.2,3.4 L 17.2,5.4 L 16.2,7.1 C 16.5,7.6 16.7,8.1 16.9,8.7 L 18.8,9.2 L 18.8,11.8 L 16.9,12.3 C 16.7,12.9 16.5,13.4 16.2,13.9 L 17.2,15.6 L 15.2,17.6 L 13.5,16.6 C 13.0,16.9 12.5,17.1 11.9,17.3 L 11.4,19.2 L 8.6,19.2 L 8.1,17.3 C 7.5,17.1 7.0,16.9 6.5,16.6 L 4.8,17.6 L 2.8,15.6 L 3.8,13.9 C 3.5,13.4 3.3,12.9 3.1,12.3 L 1.2,11.8 L 1.2,9.2 L 3.1,8.7 C 3.3,8.1 3.5,7.6 3.8,7.1 L 2.8,5.4 L 4.8,3.4 L 6.5,4.4 C 7.0,4.1 7.5,3.9 8.1,3.7 Z " +
                     "M 10,7.3 A 3.2,3.2 0 1 0 10,13.7 A 3.2,3.2 0 1 0 10,7.3 Z",
            strokeSvg: null),

        // Eye (filled almond with clear pupil — parity top-left button)
        [GlassIconKind.Eye] = new(
            fillSvg: "M 10,4.8 C 5.6,4.8 2.4,8.2 1.6,10 C 2.4,11.8 5.6,15.2 10,15.2 C 14.4,15.2 17.6,11.8 18.4,10 C 17.6,8.2 14.4,4.8 10,4.8 Z " +
                     "M 10,7.2 A 2.8,2.8 0 1 0 10,12.8 A 2.8,2.8 0 1 0 10,7.2 Z " +
                     "M 10,8.5 A 1.5,1.5 0 1 1 10,11.5 A 1.5,1.5 0 1 1 10,8.5 Z",
            strokeSvg: null),

        [GlassIconKind.EyeSlash] = new(
            fillSvg: null,
            strokeSvg: "M 2,10 C 4.5,5.5 15.5,5.5 18,10 C 15.5,14.5 4.5,14.5 2,10 Z M 3.5,3.5 L 16.5,16.5",
            defaultStrokeWidth: 1.8),

        // Moon (moon.fill — crisp crescent)
        [GlassIconKind.Moon] = new(
            fillSvg: "M 12.2,2.8 C 7.9,3.1 4.6,6.7 4.6,11.0 C 4.6,15.5 8.2,19.0 12.7,19.0 C 14.7,19.0 16.5,18.2 17.9,16.9 C 13.7,17.2 10.3,13.9 10.3,9.7 C 10.3,7.1 11.4,4.7 13.3,3.1 C 12.9,2.9 12.6,2.8 12.2,2.8 Z",
            strokeSvg: null),

        // Sun (sun.max.fill)
        [GlassIconKind.Sun] = new(
            fillSvg: "M 10,6.2 A 3.8,3.8 0 1 0 10,13.8 A 3.8,3.8 0 1 0 10,6.2 Z",
            strokeSvg: "M 10,2.2 L 10,4.2 M 10,15.8 L 10,17.8 M 2.2,10 L 4.2,10 M 15.8,10 L 17.8,10 " +
                       "M 4.5,4.5 L 5.9,5.9 M 14.1,14.1 L 15.5,15.5 M 15.5,4.5 L 14.1,5.9 M 5.9,14.1 L 4.5,15.5",
            defaultStrokeWidth: 1.7),

        // Heart (heart.fill)
        [GlassIconKind.Heart] = new(
            fillSvg: "M 10,17.4 C 9.6,17.1 2.4,12.3 2.4,7.5 C 2.4,4.8 4.4,2.8 6.9,2.8 C 8.3,2.8 9.4,3.5 10,4.5 C 10.6,3.5 11.7,2.8 13.1,2.8 C 15.6,2.8 17.6,4.8 17.6,7.5 C 17.6,12.3 10.4,17.1 10,17.4 Z",
            strokeSvg: null),

        // Ellipsis (•••)
        [GlassIconKind.Ellipsis] = new(
            fillSvg: "M 4.5,8.6 A 1.4,1.4 0 1 0 4.5,11.4 A 1.4,1.4 0 1 0 4.5,8.6 Z " +
                     "M 10,8.6 A 1.4,1.4 0 1 0 10,11.4 A 1.4,1.4 0 1 0 10,8.6 Z " +
                     "M 15.5,8.6 A 1.4,1.4 0 1 0 15.5,11.4 A 1.4,1.4 0 1 0 15.5,8.6 Z",
            strokeSvg: null),

        // Search
        [GlassIconKind.Search] = new(
            fillSvg: null,
            strokeSvg: "M 9,3.2 A 5.8,5.8 0 1 0 9,14.8 A 5.8,5.8 0 1 0 9,3.2 Z M 13.3,13.3 L 17.4,17.4",
            defaultStrokeWidth: 1.9),

        [GlassIconKind.Close] = new(null, "M 5.2,5.2 L 14.8,14.8 M 14.8,5.2 L 5.2,14.8", 2.0),
        [GlassIconKind.Plus] = new(null, "M 10,4.2 L 10,15.8 M 4.2,10 L 15.8,10", 2.0),
        [GlassIconKind.Minus] = new(null, "M 4.2,10 L 15.8,10", 2.0),
        [GlassIconKind.Checkmark] = new(null, "M 4.2,10.4 L 8.2,14.5 L 16.0,5.6", 2.2),
        [GlassIconKind.ChevronLeft] = new(null, "M 12.6,4.2 L 6.8,10 L 12.6,15.8", 2.0),
        [GlassIconKind.ChevronRight] = new(null, "M 7.4,4.2 L 13.2,10 L 7.4,15.8", 2.0),
        [GlassIconKind.ArrowUp] = new(null, "M 10,15.8 L 10,4.4 M 5.2,9.2 L 10,4.4 L 14.8,9.2", 2.0),
        [GlassIconKind.Lock] = new(
            null,
            "M 5.2,9.2 L 14.8,9.2 A 1.5,1.5 0 0 1 16.3,10.7 L 16.3,16.3 A 1.5,1.5 0 0 1 14.8,17.8 L 5.2,17.8 A 1.5,1.5 0 0 1 3.7,16.3 L 3.7,10.7 A 1.5,1.5 0 0 1 5.2,9.2 Z M 7.2,9.2 L 7.2,6.5 A 2.8,2.8 0 0 1 12.8,6.5 L 12.8,9.2",
            1.75),

        // Apple Music Home (house.fill)
        [GlassIconKind.Home] = new(
            fillSvg: "M 10,2.5 L 17.5,8.8 L 17.5,16.5 A 1.3,1.3 0 0 1 16.2,17.8 L 12.2,17.8 L 12.2,12.5 L 7.8,12.5 L 7.8,17.8 L 3.8,17.8 A 1.3,1.3 0 0 1 2.5,16.5 L 2.5,8.8 Z",
            strokeSvg: null),

        // Apple Music Radio (dot.radiowaves.left.and.right)
        [GlassIconKind.Radio] = new(
            fillSvg: "M 10,8.4 A 1.6,1.6 0 1 0 10,11.6 A 1.6,1.6 0 1 0 10,8.4 Z",
            strokeSvg: "M 10,11.5 L 10,17.5 M 6.8,6.8 A 4.5,4.5 0 0 0 6.8,13.2 M 13.2,6.8 A 4.5,4.5 0 0 1 13.2,13.2 M 4.3,4.5 A 7.8,7.8 0 0 0 4.3,15.5 M 15.7,4.5 A 7.8,7.8 0 0 1 15.7,15.5",
            defaultStrokeWidth: 1.55),

        // Apple Music Library (music.note.house / square.stack.fill)
        [GlassIconKind.MusicLibrary] = new(
            fillSvg: "M 5.4,5.5 L 14.6,5.5 A 1.8,1.8 0 0 1 16.4,7.3 L 16.4,15.7 A 1.8,1.8 0 0 1 14.6,17.5 L 5.4,17.5 A 1.8,1.8 0 0 1 3.6,15.7 L 3.6,7.3 A 1.8,1.8 0 0 1 5.4,5.5 Z",
            strokeSvg: "M 6.0,3.2 L 14.0,3.2",
            defaultStrokeWidth: 1.6),

        // Apple Mail Compose (square.and.pencil)
        [GlassIconKind.Compose] = new(
            null,
            "M 12.2,3.8 L 5.2,3.8 A 1.8,1.8 0 0 0 3.4,5.6 L 3.4,14.8 A 1.8,1.8 0 0 0 5.2,16.6 L 14.4,16.6 A 1.8,1.8 0 0 0 16.2,14.8 L 16.2,7.8 M 15.8,3.6 L 16.8,4.6 L 9.8,11.6 L 7.6,12.2 L 8.2,10.0 Z",
            1.65),

        // Apple Mail Filter (line.3.horizontal.decrease)
        [GlassIconKind.FilterLines] = new(
            null,
            "M 3.5,6.2 L 16.5,6.2 M 5.8,10.0 L 14.2,10.0 M 8.2,13.8 L 11.8,13.8",
            1.85),

        [GlassIconKind.Mail] = new(
            null,
            "M 3.2,5.5 L 16.8,5.5 A 1.4,1.4 0 0 1 18.2,6.9 L 18.2,14.1 A 1.4,1.4 0 0 1 16.8,15.5 L 3.2,15.5 A 1.4,1.4 0 0 1 1.8,14.1 L 1.8,6.9 A 1.4,1.4 0 0 1 3.2,5.5 Z M 2.5,6.5 L 10,11.4 L 17.5,6.5",
            1.65),

        [GlassIconKind.Bag] = new(
            fillSvg: "M 4.5,7.2 L 15.5,7.2 A 1.5,1.5 0 0 1 17.0,8.7 L 17.0,15.8 A 1.8,1.8 0 0 1 15.2,17.6 L 4.8,17.6 A 1.8,1.8 0 0 1 3.0,15.8 L 3.0,8.7 A 1.5,1.5 0 0 1 4.5,7.2 Z",
            strokeSvg: "M 7.2,7.2 L 7.2,5.6 A 2.8,2.8 0 0 1 12.8,5.6 L 12.8,7.2",
            defaultStrokeWidth: 1.7),

        [GlassIconKind.Paperclip] = new(
            null,
            "M 14.8,6.8 L 8.2,13.4 A 2.2,2.2 0 1 1 5.1,10.3 L 11.8,3.6 A 3.4,3.4 0 1 1 16.6,8.4 L 9.8,15.2 A 4.5,4.5 0 0 1 3.4,8.8 L 9.2,3.0",
            1.55),

        [GlassIconKind.Trash] = new(
            null,
            "M 3.8,5.6 L 16.2,5.6 M 7.6,5.6 L 7.6,3.6 L 12.4,3.6 L 12.4,5.6 M 5.2,5.6 L 6.0,16.4 A 1.2,1.2 0 0 0 7.2,17.5 L 12.8,17.5 A 1.2,1.2 0 0 0 14.0,16.4 L 14.8,5.6 M 8.4,8.8 L 8.4,14.4 M 11.6,8.8 L 11.6,14.4",
            1.65),

        [GlassIconKind.Star] = new(
            fillSvg: "M 10,2.4 L 12.3,7.1 L 17.5,7.8 L 13.7,11.5 L 14.6,16.7 L 10,14.2 L 5.4,16.7 L 6.3,11.5 L 2.5,7.8 L 7.7,7.1 Z",
            strokeSvg: null),

        [GlassIconKind.Bell] = new(
            fillSvg: "M 10,2.5 A 4.8,4.8 0 0 0 5.2,7.3 L 5.2,11.6 L 3.4,14.0 L 16.6,14.0 L 14.8,11.6 L 14.8,7.3 A 4.8,4.8 0 0 0 10,2.5 Z M 8.0,15.2 A 2.0,2.0 0 0 0 12.0,15.2 Z",
            strokeSvg: null),

        [GlassIconKind.Play] = new(
            fillSvg: "M 5.6,3.8 L 16.2,10.0 L 5.6,16.2 Z",
            strokeSvg: null),

        [GlassIconKind.Forward] = new(
            fillSvg: "M 2.8,5.2 L 10.2,10.0 L 2.8,14.8 Z M 10.2,5.2 L 17.6,10.0 L 10.2,14.8 Z",
            strokeSvg: null),

        [GlassIconKind.Info] = new(null, "M 10,2.5 A 7.5,7.5 0 1 0 10,17.5 A 7.5,7.5 0 1 0 10,2.5 Z M 10,9 L 10,14 M 10,6.2 L 10,6.5", 1.85),
        [GlassIconKind.Warning] = new(null, "M 10,3 L 18,17 L 2,17 Z M 10,8 L 10,12.2 M 10,14.5 L 10,14.8", 1.85),
        [GlassIconKind.Error] = new(null, "M 10,2.5 A 7.5,7.5 0 1 0 10,17.5 A 7.5,7.5 0 1 0 10,2.5 Z M 7,7 L 13,13 M 13,7 L 7,13", 1.85),
        [GlassIconKind.Success] = new(null, "M 10,2.5 A 7.5,7.5 0 1 0 10,17.5 A 7.5,7.5 0 1 0 10,2.5 Z M 6.5,10.2 L 9,12.7 L 14,7.3", 1.85),

        [GlassIconKind.Share] = new(
            null,
            "M 10,12.2 L 10,3.2 M 6.5,6.6 L 10,3.2 L 13.5,6.6 M 5.2,9.2 L 4.0,9.2 A 1.4,1.4 0 0 0 2.6,10.6 L 2.6,16.0 A 1.4,1.4 0 0 0 4.0,17.4 L 16.0,17.4 A 1.4,1.4 0 0 0 17.4,16.0 L 17.4,10.6 A 1.4,1.4 0 0 0 16.0,9.2 L 14.8,9.2",
            1.7),

        [GlassIconKind.Folder] = new(
            null,
            "M 2.8,5.2 A 1.4,1.4 0 0 1 4.2,3.8 L 8.2,3.8 L 10.0,5.8 L 15.8,5.8 A 1.4,1.4 0 0 1 17.2,7.2 L 17.2,15.0 A 1.4,1.4 0 0 1 15.8,16.4 L 4.2,16.4 A 1.4,1.4 0 0 1 2.8,15.0 Z",
            1.7)
    };

    internal static IconSpec GetSpec(GlassIconKind kind) =>
        s_specs.TryGetValue(kind, out var spec) ? spec : s_specs[GlassIconKind.Sparkles];

    /// <summary>
    /// Creates a crisp vector <see cref="GlassSymbol"/> control for the requested icon.
    /// </summary>
    public static GlassSymbol Create(GlassIconKind kind, double size = 20.0, IBrush? foreground = null) =>
        new(kind, size, foreground);

    /// <summary>
    /// Renders a <see cref="GlassIconKind"/> directly onto a Skia <see cref="SKCanvas"/> centered at
    /// (<paramref name="cx"/>, <paramref name="cy"/>) with diameter <paramref name="size"/>.
    /// Used by <see cref="GlassTabBar"/>'s lifted optical content-warp pass.
    /// </summary>
    internal static void DrawOnSkia(SKCanvas canvas, GlassIconKind kind, float cx, float cy, float size, SKColor color)
    {
        var spec = GetSpec(kind);
        float scale = size / 20.0f;

        canvas.Save();
        canvas.Translate(cx - size * 0.5f, cy - size * 0.5f);
        canvas.Scale(scale, scale);

        if (spec.FilledSkPath is { } fillPath)
        {
            using var fillPaint = new SKPaint
            {
                Color = color,
                Style = SKPaintStyle.Fill,
                IsAntialias = true
            };
            fillPath.FillType = SKPathFillType.EvenOdd;
            canvas.DrawPath(fillPath, fillPaint);
        }

        if (spec.StrokeSkPath is { } strokePath)
        {
            using var strokePaint = new SKPaint
            {
                Color = color,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = (float)(spec.DefaultStrokeWidth > 0 ? spec.DefaultStrokeWidth : 1.85),
                StrokeCap = SKStrokeCap.Round,
                StrokeJoin = SKStrokeJoin.Round,
                IsAntialias = true
            };
            canvas.DrawPath(strokePath, strokePaint);
        }

        canvas.Restore();
    }

    // Backwards-compatible internal helpers used by existing controls
    internal static GlassSymbol ChevronRight(double size, IBrush brush) => new(GlassIconKind.ChevronRight, size, brush);
    internal static GlassSymbol ChevronLeft(double size, IBrush brush) => new(GlassIconKind.ChevronLeft, size, brush);
    internal static GlassSymbol Search(double size, IBrush brush) => new(GlassIconKind.Search, size, brush);
    internal static GlassSymbol Close(double size, IBrush brush) => new(GlassIconKind.Close, size, brush);
    internal static GlassSymbol Minus(double size, IBrush brush) => new(GlassIconKind.Minus, size, brush);
    internal static GlassSymbol Plus(double size, IBrush brush) => new(GlassIconKind.Plus, size, brush);
    internal static GlassSymbol Checkmark(double size, IBrush brush) => new(GlassIconKind.Checkmark, size, brush);
    internal static GlassSymbol Lock(double size, IBrush brush) => new(GlassIconKind.Lock, size, brush);
    internal static GlassSymbol Eye(double size, IBrush brush) => new(GlassIconKind.Eye, size, brush);
    internal static GlassSymbol EyeSlash(double size, IBrush brush) => new(GlassIconKind.EyeSlash, size, brush);

    internal static GlassSymbol ToastIcon(GlassToastType type, double size, IBrush brush) => type switch
    {
        GlassToastType.Success => new(GlassIconKind.Success, size, brush),
        GlassToastType.Error => new(GlassIconKind.Error, size, brush),
        GlassToastType.Warning => new(GlassIconKind.Warning, size, brush),
        GlassToastType.Info => new(GlassIconKind.Info, size, brush),
        _ => new(GlassIconKind.Info, size, brush)
    };
}
