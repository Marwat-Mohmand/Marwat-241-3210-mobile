// Import Avalonia’s base application, properties, and layout types.
using Avalonia;

// Put this file’s types in the StudentFinance.Desktop namespace.
namespace StudentFinance.Desktop;

// Provide the entry point that starts the Avalonia desktop application.
internal static class Program
{
    // Start the desktop application on an STA thread so Windows UI features can work.
    [STAThread]
    // Start the application and hand control to Avalonia’s desktop event loop.
    private static void Main(string[] args) =>
        // Call `StartWithClassicDesktopLifetime` with `args`.
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    // Configure Avalonia with the platform backend, bundled font, and logging.
    public static AppBuilder BuildAvaloniaApp() =>
        // Call `LogToTrace`.
        AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace();
}
