// Import ICommand so interface controls can call view-model actions.
using System.Windows.Input;

// Put this file’s types in the GeometryTrainer.Desktop.ViewModels namespace.
namespace GeometryTrainer.Desktop.ViewModels;

// Wrap a C# action in an ICommand so an Avalonia button can trigger it.
public sealed class RelayCommand(Action action) : ICommand
{
    // Allow the bound button to call this command.
    public bool CanExecute(object? parameter) => true;
    // Run the action that was provided when the command was created.
    public void Execute(object? parameter) => action();
    public event EventHandler? CanExecuteChanged { add { } remove { } }
}
