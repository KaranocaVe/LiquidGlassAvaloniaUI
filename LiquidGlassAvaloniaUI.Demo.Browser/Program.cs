using System.Threading.Tasks;
using Avalonia;
using Avalonia.Browser;
using LiquidGlassAvaloniaUI;

namespace LiquidGlassAvaloniaUI.Demo.Browser;

internal sealed partial class Program
{
    private static Task Main(string[] args) => BuildAvaloniaApp()
        .WithInterFont()
        .UseLiquidGlassDefaults()
        .LogToTrace()
        .StartBrowserAppAsync("out");

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>();
}
