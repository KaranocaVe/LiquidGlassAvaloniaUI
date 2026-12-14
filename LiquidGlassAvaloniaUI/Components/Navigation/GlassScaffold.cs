using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Full-bleed Apple iOS 26/27 floating chrome layout shell hosting main page <see cref="ContentControl.Content"/>,
/// a floating <see cref="TopBar"/>, a floating <see cref="BottomBar"/>, and a top-layer
/// <see cref="OverlayContent"/> slot for <see cref="GlassDialog"/>, <see cref="GlassSheet"/>, and toasts.
/// </summary>
public class GlassScaffold : ContentControl
{
    public static readonly StyledProperty<object?> TopBarProperty =
        AvaloniaProperty.Register<GlassScaffold, object?>(nameof(TopBar), null);

    public static readonly StyledProperty<object?> BottomBarProperty =
        AvaloniaProperty.Register<GlassScaffold, object?>(nameof(BottomBar), null);

    public static readonly StyledProperty<object?> OverlayContentProperty =
        AvaloniaProperty.Register<GlassScaffold, object?>(nameof(OverlayContent), null);

    public static readonly StyledProperty<bool> ExtendBodyBehindBarsProperty =
        AvaloniaProperty.Register<GlassScaffold, bool>(nameof(ExtendBodyBehindBars), true);

    public static readonly StyledProperty<Thickness> TopBarMarginProperty =
        AvaloniaProperty.Register<GlassScaffold, Thickness>(nameof(TopBarMargin), new Thickness(0));

    public static readonly StyledProperty<Thickness> BottomBarMarginProperty =
        AvaloniaProperty.Register<GlassScaffold, Thickness>(nameof(BottomBarMargin), new Thickness(16, 0, 16, 16));

    static GlassScaffold()
    {
        HorizontalContentAlignmentProperty.OverrideDefaultValue<GlassScaffold>(HorizontalAlignment.Stretch);
        VerticalContentAlignmentProperty.OverrideDefaultValue<GlassScaffold>(VerticalAlignment.Stretch);
        ClipToBoundsProperty.OverrideDefaultValue<GlassScaffold>(false);
        TemplateProperty.OverrideDefaultValue<GlassScaffold>(CreateDefaultTemplate());
    }

    private ContentPresenter? _bodyPresenter;
    private ContentPresenter? _topBarPresenter;
    private ContentPresenter? _bottomBarPresenter;
    private ContentPresenter? _overlayPresenter;

    public object? TopBar
    {
        get => GetValue(TopBarProperty);
        set => SetValue(TopBarProperty, value);
    }

    public object? BottomBar
    {
        get => GetValue(BottomBarProperty);
        set => SetValue(BottomBarProperty, value);
    }

    public object? OverlayContent
    {
        get => GetValue(OverlayContentProperty);
        set => SetValue(OverlayContentProperty, value);
    }

    /// <summary>
    /// When true (default), main page content extends full-bleed behind <see cref="TopBar"/>
    /// and <see cref="BottomBar"/> so floating Liquid Glass chrome refracts live content beneath it.
    /// </summary>
    public bool ExtendBodyBehindBars
    {
        get => GetValue(ExtendBodyBehindBarsProperty);
        set => SetValue(ExtendBodyBehindBarsProperty, value);
    }

    public Thickness TopBarMargin
    {
        get => GetValue(TopBarMarginProperty);
        set => SetValue(TopBarMarginProperty, value);
    }

    public Thickness BottomBarMargin
    {
        get => GetValue(BottomBarMarginProperty);
        set => SetValue(BottomBarMarginProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _bodyPresenter = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");
        _topBarPresenter = e.NameScope.Find<ContentPresenter>("PART_TopBarPresenter");
        _bottomBarPresenter = e.NameScope.Find<ContentPresenter>("PART_BottomBarPresenter");
        _overlayPresenter = e.NameScope.Find<ContentPresenter>("PART_OverlayPresenter");

        UpdateLayoutSlots();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeVariantChanged;
        UpdateLayoutSlots();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= OnThemeVariantChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e) => UpdateLayoutSlots();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TopBarProperty
            || change.Property == BottomBarProperty
            || change.Property == OverlayContentProperty
            || change.Property == ExtendBodyBehindBarsProperty)
        {
            UpdateLayoutSlots();
        }
    }

    private void UpdateLayoutSlots()
    {
        if (_bodyPresenter is not null)
        {
            if (ExtendBodyBehindBars)
            {
                Grid.SetRow(_bodyPresenter, 0);
                Grid.SetRowSpan(_bodyPresenter, 3);
            }
            else
            {
                Grid.SetRow(_bodyPresenter, 1);
                Grid.SetRowSpan(_bodyPresenter, 1);
            }
        }

        if (_topBarPresenter is not null)
            _topBarPresenter.IsVisible = TopBar is not null;

        if (_bottomBarPresenter is not null)
            _bottomBarPresenter.IsVisible = BottomBar is not null;

        if (_overlayPresenter is not null)
            _overlayPresenter.IsVisible = OverlayContent is not null;
    }

    private static IControlTemplate CreateDefaultTemplate() =>
        new FuncControlTemplate<GlassScaffold>((parent, scope) =>
        {
            var bodyPresenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                ZIndex = 0,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(ContentProperty),
                [!ContentPresenter.ContentTemplateProperty] = new TemplateBinding(ContentTemplateProperty),
                [!ContentPresenter.PaddingProperty] = new TemplateBinding(PaddingProperty),
                [!ContentPresenter.HorizontalContentAlignmentProperty] = new TemplateBinding(HorizontalContentAlignmentProperty),
                [!ContentPresenter.VerticalContentAlignmentProperty] = new TemplateBinding(VerticalContentAlignmentProperty)
            }.RegisterInNameScope(scope);
            Grid.SetRow(bodyPresenter, 0);
            Grid.SetRowSpan(bodyPresenter, 3);

            var topBarPresenter = new ContentPresenter
            {
                Name = "PART_TopBarPresenter",
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                ZIndex = 10,
                ClipToBounds = false,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(TopBarProperty),
                [!ContentPresenter.MarginProperty] = new TemplateBinding(TopBarMarginProperty)
            }.RegisterInNameScope(scope);
            Grid.SetRow(topBarPresenter, 0);

            var bottomBarPresenter = new ContentPresenter
            {
                Name = "PART_BottomBarPresenter",
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                ZIndex = 10,
                ClipToBounds = false,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(BottomBarProperty),
                [!ContentPresenter.MarginProperty] = new TemplateBinding(BottomBarMarginProperty)
            }.RegisterInNameScope(scope);
            Grid.SetRow(bottomBarPresenter, 2);

            var overlayPresenter = new ContentPresenter
            {
                Name = "PART_OverlayPresenter",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch,
                ZIndex = 100,
                ClipToBounds = false,
                [!ContentPresenter.ContentProperty] = new TemplateBinding(OverlayContentProperty)
            }.RegisterInNameScope(scope);
            Grid.SetRow(overlayPresenter, 0);
            Grid.SetRowSpan(overlayPresenter, 3);

            return new Grid
            {
                RowDefinitions = RowDefinitions.Parse("Auto,*,Auto"),
                ClipToBounds = false,
                [!Panel.BackgroundProperty] = new TemplateBinding(BackgroundProperty),
                Children = { bodyPresenter, topBarPresenter, bottomBarPresenter, overlayPresenter }
            };
        });
}
