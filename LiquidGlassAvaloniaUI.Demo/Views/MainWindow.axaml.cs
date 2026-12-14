using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LiquidGlassAvaloniaUI.Demo.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
