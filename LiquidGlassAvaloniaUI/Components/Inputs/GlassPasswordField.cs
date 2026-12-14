using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace LiquidGlassAvaloniaUI;

/// <summary>
/// Apple iOS 26/27 Liquid Glass password field built on <see cref="GlassTextField"/>,
/// with a default lock prefix icon, bullet masking (<c>'•'</c>), and an interactive
/// eye / eye-slash toggle button for <see cref="GlassTextField.RevealPassword"/>.
/// </summary>
public class GlassPasswordField : GlassTextField
{
    static GlassPasswordField()
    {
        PasswordCharProperty.OverrideDefaultValue<GlassPasswordField>('•');
        CornerRadiusProperty.OverrideDefaultValue<GlassPasswordField>(new CornerRadius(14));
    }

    private readonly ContentControl _lockIconHost;
    private readonly GlassIconButton _revealButton;

    public GlassPasswordField()
    {
        _lockIconHost = new ContentControl
        {
            IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        _revealButton = new GlassIconButton
        {
            Size = 28,
            ButtonStyle = GlassButtonStyle.Transparent,
            Focusable = false,
            VerticalAlignment = VerticalAlignment.Center
        };
        _revealButton.Click += OnRevealButtonClick;

        // Style priority allows callers to override Prefix or Suffix in XAML or code cleanly.
        SetValue(PrefixProperty, _lockIconHost, BindingPriority.Style);
        SetValue(SuffixProperty, _revealButton, BindingPriority.Style);

        UpdatePasswordIcons();
    }

    private void OnRevealButtonClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        SetCurrentValue(RevealPasswordProperty, !RevealPassword);
        InnerTextBox?.Focus();
    }

    protected override void UpdateVisualAppearance()
    {
        base.UpdateVisualAppearance();
        UpdatePasswordIcons();
    }

    private void UpdatePasswordIcons()
    {
        bool dark = GlassPalette.IsDark(this);
        var brush = new SolidColorBrush(GlassPalette.SecondaryLabel(dark));
        _lockIconHost.Content = GlassIcons.Lock(15, brush);
        _revealButton.Content = RevealPassword
            ? GlassIcons.EyeSlash(16, brush)
            : GlassIcons.Eye(16, brush);
    }
}
