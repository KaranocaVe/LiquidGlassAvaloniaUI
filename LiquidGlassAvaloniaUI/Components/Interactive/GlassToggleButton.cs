using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 27 Liquid Glass toggle pill button backed by <see cref="GlassChromeSurface"/>
/// (mirrors SwiftUI <c>.toggleStyle(.button)</c>). Switches cleanly between regular iOS 27
/// frost (<see cref="GlassButtonStyle.Regular"/>) when off and prominent tinted accent
/// (<see cref="GlassButtonStyle.Prominent"/>) when on with VSync spring press feedback.
/// </summary>
public class GlassToggleButton : GlassButton
{
    public static readonly StyledProperty<bool> IsCheckedProperty =
        AvaloniaProperty.Register<GlassToggleButton, bool>(
            nameof(IsChecked),
            false,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<Color?> ActiveColorProperty =
        AvaloniaProperty.Register<GlassToggleButton, Color?>(nameof(ActiveColor), null);

    public static readonly RoutedEvent<RoutedEventArgs> IsCheckedChangedEvent =
        RoutedEvent.Register<GlassToggleButton, RoutedEventArgs>(
            nameof(IsCheckedChanged),
            RoutingStrategies.Bubble);

    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>
    /// Optional prominent glass tint used when <see cref="IsChecked"/> is <c>true</c>.
    /// Falls back to <see cref="GlassButton.TintColor"/>, <see cref="GlassButton.AccentColor"/>,
    /// and then <see cref="GlassPalette.Accent"/>.
    /// </summary>
    public Color? ActiveColor
    {
        get => GetValue(ActiveColorProperty);
        set => SetValue(ActiveColorProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? IsCheckedChanged
    {
        add => AddHandler(IsCheckedChangedEvent, value);
        remove => RemoveHandler(IsCheckedChangedEvent, value);
    }

    protected override Color ResolveProminentColor(bool dark) =>
        ActiveColor ?? base.ResolveProminentColor(dark);

    protected override void OnClick()
    {
        SetCurrentValue(IsCheckedProperty, !IsChecked);
        base.OnClick();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        SyncButtonStyle();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsCheckedProperty)
        {
            SyncButtonStyle();
            RaiseEvent(new RoutedEventArgs(IsCheckedChangedEvent, this));
        }
        else if (change.Property == ActiveColorProperty)
        {
            UpdateVisualAppearance();
        }
    }

    private void SyncButtonStyle()
    {
        var uncheckedStyle = this.FindAncestorOfType<GlassButtonGroup>() is not null
            ? GlassButtonStyle.Transparent
            : GlassButtonStyle.Regular;

        SetValue(
            ButtonStyleProperty,
            IsChecked ? GlassButtonStyle.Prominent : uncheckedStyle,
            BindingPriority.Style);
        UpdateVisualAppearance();
    }
}
