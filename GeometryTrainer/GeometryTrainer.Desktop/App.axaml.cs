// Import Avalonia’s base application, properties, and layout types.
using Avalonia;
// Import the desktop lifetime that owns the main window.
using Avalonia.Controls.ApplicationLifetimes;
// Import Avalonia’s XAML loader for the app resources.
using Avalonia.Markup.Xaml;
// Import the view-model types that expose quiz state and actions to the window.
using GeometryTrainer.Desktop.ViewModels;
// Import the Avalonia views that make up the desktop interface.
using GeometryTrainer.Desktop.Views;

// Put this file’s types in the GeometryTrainer.Desktop namespace.
namespace GeometryTrainer.Desktop;

// Load the app’s XAML resources and create its main window once Avalonia is ready.
public partial class App : Application
{
    // Load the styles and resources declared in App.axaml.
    public override void Initialize()
    {
        // Call `Load` with `this`.
        AvaloniaXamlLoader.Load(this);
    }

    // Set up the main desktop window after the UI framework has initialized.
    public override void OnFrameworkInitializationCompleted()
    {
        // Run this branch if `ApplicationLifetime` is a `IClassicDesktopStyleApplicationLifetime` available as `desktop`.
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Set `desktop.MainWindow` to a new `MainWindow`.
            desktop.MainWindow = new MainWindow { DataContext = new MainWindowViewModel() };
        }

        // Call `OnFrameworkInitializationCompleted`.
        base.OnFrameworkInitializationCompleted();
    }
}
