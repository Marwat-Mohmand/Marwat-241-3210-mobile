// Import the interface and event types that report changes to properties.
using System.ComponentModel;
// Import compiler attributes such as CallerMemberName.
using System.Runtime.CompilerServices;

// Put this file’s types in the GeometryTrainer.Desktop.ViewModels namespace.
namespace GeometryTrainer.Desktop.ViewModels;

// Share the property-change notification code used by the view models. Other view models inherit from this abstract base
// class.
public abstract class ViewModelBase : INotifyPropertyChanged
{
    // Let the UI subscribe to property changes. The question mark marks the event as nullable when it has no listeners.
    public event PropertyChangedEventHandler? PropertyChanged;
    // Tell the UI which property changed. CallerMemberName supplies the property’s name when its setter calls Notify without
    // an argument.
    protected void Notify([CallerMemberName] string? propertyName = null) =>
        // Raise the event only if something is listening. Send the view model and the name of the changed property.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
