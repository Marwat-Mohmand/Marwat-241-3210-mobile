// Import Avalonia’s base application, properties, and layout types.
using Avalonia;
// Make basic .NET types such as exceptions and event helpers available by their short names.
using System;
// Import tools for parsing and formatting numbers and dates by culture.
using System.Globalization;

// Put this file’s types in the GeometryTrainer.Desktop namespace.
namespace GeometryTrainer.Desktop;

// Provide the entry point that starts the Avalonia desktop application.
class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    // Start the application and hand control to Avalonia’s desktop event loop.
    public static void Main(string[] args)
    {
        // Set `CultureInfo.DefaultThreadCurrentCulture` to the result of calling `GetCultureInfo` with `"ru-RU"`.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
        // Set `CultureInfo.DefaultThreadCurrentUICulture` to the result of calling `GetCultureInfo` with `"ru-RU"`.
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");
        // Call `StartWithClassicDesktopLifetime` with `args`.
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        // Call `LogToTrace`.
        => AppBuilder.Configure<App>()
            // On that result, call `UsePlatformDetect`.
            .UsePlatformDetect()
            // On that result, call `WithInterFont`.
            .WithInterFont()
            // On that result, call `LogToTrace`.
            .LogToTrace();
}
