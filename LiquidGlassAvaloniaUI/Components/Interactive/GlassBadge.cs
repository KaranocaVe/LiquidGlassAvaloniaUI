using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Overlays an Apple iOS 27 <see cref="GlassChromeSurface"/> numeric notification pill or compact
/// status dot badge on the corner of any child control (with zero-shader Solid fallback).
/// </summary>
public class GlassBadge : ContentControl
{
    public static readonly StyledProperty<int> CountProperty =
        AvaloniaProperty.Register<GlassBadge, int>(nameof(Count), 0);

    public static readonly StyledProperty<int> MaxCountProperty =
        AvaloniaProperty.Register<GlassBadge, int>(nameof(MaxCount), 99);

    public static readonly StyledProperty<bool> ShowZeroProperty =
        AvaloniaProperty.Register<GlassBadge, bool>(nameof(ShowZero), false);

    public static readonly StyledProperty<bool> IsDotProperty =
        AvaloniaProperty.Register<GlassBadge, bool>(nameof(IsDot), false);

    public static readonly StyledProperty<Color?> BadgeColorProperty =
        AvaloniaProperty.Register<GlassBadge, Color?>(nameof(BadgeColor), null);

    public static readonly StyledProperty<bool> ShowBadgeProperty =
        AvaloniaProperty.Register<GlassBadge, bool>(nameof(ShowBadge), true);

    public static readonly StyledProperty<GlassSurfaceStyle?> SurfaceStyleProperty =
        AvaloniaProperty.Register<GlassBadge, GlassSurfaceStyle?>(nameof(SurfaceStyle), null);

    static GlassBadge()
    {
        ClipToBoundsProperty.OverrideDefaultValue<GlassBadge>(false);
        TemplateProperty.OverrideDefaultValue<GlassBadge>(CreateDefaultTemplate());
    }

    private Grid? _badgeHost;
    private GlassChromeSurface? _badgeGlass;
    private Border? _badgeSolid;
    private TextBlock? _badgeText;

    public int Count
    {
        get => GetValue(CountProperty);
        set => SetValue(CountProperty, value);
    }

    public int MaxCount
    {
        get => GetValue(MaxCountProperty);
        set => SetValue(MaxCountProperty, value);
    }

    public bool ShowZero
    {
        get => GetValue(ShowZeroProperty);
        set => SetValue(ShowZeroProperty, value);
    }

    public bool IsDot
    {
        get => GetValue(IsDotProperty);
        set => SetValue(IsDotProperty, value);
    }

    public Color? BadgeColor
    {
        get => GetValue(BadgeColorProperty);
        set => SetValue(BadgeColorProperty, value);
    }

    public bool ShowBadge
    {
        get => GetValue(ShowBadgeProperty);
        set => SetValue(ShowBadgeProperty, value);
    }

    public GlassSurfaceStyle? SurfaceStyle
    {
        get => GetValue(SurfaceStyleProperty);
        set => SetValue(SurfaceStyleProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _badgeHost = e.NameScope.Find<Grid>("PART_BadgeHost");
        _badgeGlass = e.NameScope.Find<GlassChromeSurface>("PART_BadgeGlass");
        _badgeSolid = e.NameScope.Find<Border>("PART_BadgePill");
        _badgeText = e.NameScope.Find<TextBlock>("PART_BadgeText");
        UpdateBadge();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeChanged;
        UpdateBadge();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeChanged(object? sender, EventArgs e) => UpdateBadge();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == CountProperty
            || change.Property == MaxCountProperty
            || change.Property == ShowZeroProperty
            || change.Property == IsDotProperty
            || change.Property == BadgeColorProperty
            || change.Property == ShowBadgeProperty
            || change.Property == SurfaceStyleProperty
            || change.Property == GlassTheme.SurfaceStyleProperty)
        {
            UpdateBadge();
        }
    }

    private void UpdateBadge()
    {
        if (_badgeHost is null || _badgeText is null)
            return;

        bool dark = GlassPalette.IsDark(this);
        bool visible = ShowBadge && (IsDot || Count > 0 || ShowZero);
        _badgeHost.IsVisible = visible;
        if (!visible)
            return;

        var surfaceStyle = SurfaceStyle ?? GlassTheme.GetSurfaceStyle(this);
        bool useGlass = surfaceStyle == GlassSurfaceStyle.Glass;
        Color fill = BadgeColor ?? (IsDot ? GlassPalette.Green(dark) : GlassPalette.Red(dark));

        if (_badgeGlass is not null)
        {
            _badgeGlass.IsVisible = useGlass;
            if (useGlass)
            {
                _badgeGlass.CornerRadius = new CornerRadius(999);
                _badgeGlass.CornerSmoothing = 1.0;
                _badgeGlass.IsProminent = true;
                _badgeGlass.IsClearGlass = false;
                _badgeGlass.GlassTint = fill;
            }
        }

        if (_badgeSolid is not null)
        {
            _badgeSolid.IsVisible = !useGlass;
            if (!useGlass)
            {
                _badgeSolid.Background = new SolidColorBrush(fill);
                _badgeSolid.CornerRadius = new CornerRadius(999);
                _badgeSolid.BorderBrush = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255));
                _badgeSolid.BorderThickness = new Thickness(IsDot ? 1.5 : 1.0);
                _badgeSolid.BoxShadow = new BoxShadows(new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = 2,
                    Blur = 6,
                    Color = GlassPalette.WithAlpha(fill, 90)
                });
            }
        }

        if (IsDot)
        {
            _badgeHost.Width = 12;
            _badgeHost.Height = 12;
            _badgeHost.MinWidth = 12;
            _badgeHost.MinHeight = 12;
            _badgeHost.Margin = new Thickness(0, -2, -2, 0);
            _badgeText.IsVisible = false;
        }
        else
        {
            string label = Count > MaxCount ? $"{MaxCount}+" : Count.ToString();
            _badgeText.Text = label;
            _badgeText.Foreground = new SolidColorBrush(GlassPalette.ContrastForeground(fill));
            _badgeText.Margin = label.Length > 1 ? new Thickness(6, 0) : new Thickness(0);
            _badgeText.IsVisible = true;

            _badgeHost.Width = double.NaN;
            _badgeHost.Height = 20;
            _badgeHost.MinWidth = label.Length > 1 ? 24 : 20;
            _badgeHost.MinHeight = 20;
            _badgeHost.Margin = new Thickness(0, -5, -5, 0);
        }
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassBadge>((parent, scope) =>
        {
            var presenter = new ContentPresenter
            {
                [!ContentPresenter.ContentProperty] = new TemplateBinding(ContentProperty),
                [!ContentPresenter.ContentTemplateProperty] = new TemplateBinding(ContentTemplateProperty)
            };

            var badgeGlass = new GlassChromeSurface
            {
                Name = "PART_BadgeGlass",
                IsHitTestVisible = false,
                ClipToBounds = false
            }.RegisterInNameScope(scope);

            var badgeSolid = new Border
            {
                Name = "PART_BadgePill",
                IsHitTestVisible = false,
                IsVisible = false
            }.RegisterInNameScope(scope);

            var badgeText = new TextBlock
            {
                Name = "PART_BadgeText",
                FontSize = 11,
                FontWeight = FontWeight.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            }.RegisterInNameScope(scope);

            var badgeHost = new Grid
            {
                Name = "PART_BadgeHost",
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false,
                ClipToBounds = false,
                Children = { badgeGlass, badgeSolid, badgeText }
            }.RegisterInNameScope(scope);

            return new Grid
            {
                ClipToBounds = false,
                Children = { presenter, badgeHost }
            };
        });
}
