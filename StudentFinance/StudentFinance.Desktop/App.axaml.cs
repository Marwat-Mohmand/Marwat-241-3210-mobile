// Import Avalonia’s base application, properties, and layout types.
using Avalonia;
// Import the desktop lifetime that owns the main window.
using Avalonia.Controls.ApplicationLifetimes;
// Import Avalonia’s XAML loader for the app resources.
using Avalonia.Markup.Xaml;
// Import the finance models and services for transactions, accounts, and files.
using StudentFinance.Core;

// Put this file’s types in the StudentFinance.Desktop namespace.
namespace StudentFinance.Desktop;

// Load the app’s XAML resources and create its main window once Avalonia is ready.
public partial class App : Application
{
    // Load the styles and resources declared in App.axaml.
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    // Set up the main desktop window after the UI framework has initialized.
    public override void OnFrameworkInitializationCompleted()
    {
        // Run this branch if `ApplicationLifetime` is a `IClassicDesktopStyleApplicationLifetime` available as `desktop`.
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Keep the result of calling `Combine` with
            // `Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)`, `"StudentFinance"` in `data`.
            string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StudentFinance");
            // Set `desktop.MainWindow` to a new `MainWindow`.
            desktop.MainWindow = new MainWindow(new AccountStore(data));
        }
        // Call `OnFrameworkInitializationCompleted`.
        base.OnFrameworkInitializationCompleted();
    }
}
