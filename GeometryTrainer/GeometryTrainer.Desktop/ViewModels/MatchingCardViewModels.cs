// Import ICommand so interface controls can call view-model actions.
using System.Windows.Input;
// Import the rectangle, exercise, and settings types used by the geometry trainer.
using GeometryTrainer.Core.Models;

// Put this file’s types in the GeometryTrainer.Desktop.ViewModels namespace.
namespace GeometryTrainer.Desktop.ViewModels;

// Keep the code that handles matching figure view model together in this class.
public sealed class MatchingFigureViewModel(int index, MatchFigure figure, ICommand selectCommand) : ViewModelBase
{
    // Expose formatted text using `index + 1` through `Label`.
    public string Label => $"Фигура {index + 1}";
    // Expose `figure.Width` through `Width`.
    public int Width => figure.Width;
    // Expose `figure.Height` through `Height`.
    public int Height => figure.Height;
    // Start `PreviewShape` with a new value of the expected type.
    public GridRectangle PreviewShape { get; } = new(0, 0, figure.Width, figure.Height);
    // Expose formatted text using `Width`, `Height` through `Dimensions`.
    public string Dimensions => $"{Width} × {Height}";
    // Expose formatted text using `Label`, `Width`, `Height` through `AccessibleName`.
    public string AccessibleName => $"{Label}, {Width} на {Height}";
    // Expose `selectCommand` through `SelectCommand`.
    public ICommand SelectCommand => selectCommand;
    // Expose `Selected` for reading and keep changes inside this class.
    public bool Selected { get; private set; }
    // Start `PairText` with `"Выбрать ответ"`.
    public string PairText { get; private set; } = "Выбрать ответ";

    // Update the values shown on this matching card and notify the interface.
    public void Update(bool selected, string pairText)
    {
        // Set `Selected` to `selected`.
        Selected = selected;
        // Set `PairText` to `pairText`.
        PairText = pairText;
        // Tell bound UI controls to reread `string.Empty`.
        Notify(string.Empty);
    }
}

// Keep the code that handles matching option view model together in this class.
public sealed class MatchingOptionViewModel(string label, ICommand assignCommand) : ViewModelBase
{
    // Expose `label` through `Label`.
    public string Label => label;
    // Expose `assignCommand` through `AssignCommand`.
    public ICommand AssignCommand => assignCommand;
    // Expose `CanAssign` for reading and keep changes inside this class.
    public bool CanAssign { get; private set; }
    // Start `AssignedTo` with `"Свободный ответ"`.
    public string AssignedTo { get; private set; } = "Свободный ответ";

    // Update the values shown on this matching card and notify the interface.
    public void Update(bool canAssign, string assignedTo)
    {
        // Set `CanAssign` to `canAssign`.
        CanAssign = canAssign;
        // Set `AssignedTo` to `assignedTo`.
        AssignedTo = assignedTo;
        // Tell bound UI controls to reread `string.Empty`.
        Notify(string.Empty);
    }
}
