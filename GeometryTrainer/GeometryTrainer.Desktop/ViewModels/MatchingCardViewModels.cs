using System.Windows.Input;
using GeometryTrainer.Core.Models;

namespace GeometryTrainer.Desktop.ViewModels;

public sealed class MatchingFigureViewModel(int index, MatchFigure figure, ICommand selectCommand) : ViewModelBase
{
    public string Label => $"Фигура {index + 1}";
    public int Width => figure.Width;
    public int Height => figure.Height;
    public GridRectangle PreviewShape { get; } = new(0, 0, figure.Width, figure.Height);
    public string Dimensions => $"{Width} × {Height}";
    public string AccessibleName => $"{Label}, {Width} на {Height}";
    public ICommand SelectCommand => selectCommand;
    public bool Selected { get; private set; }
    public string PairText { get; private set; } = "Выбрать ответ";

    public void Update(bool selected, string pairText)
    {
        Selected = selected;
        PairText = pairText;
        Notify(string.Empty);
    }
}

public sealed class MatchingOptionViewModel(string label, ICommand assignCommand) : ViewModelBase
{
    public string Label => label;
    public ICommand AssignCommand => assignCommand;
    public bool CanAssign { get; private set; }
    public string AssignedTo { get; private set; } = "Свободный ответ";

    public void Update(bool canAssign, string assignedTo)
    {
        CanAssign = canAssign;
        AssignedTo = assignedTo;
        Notify(string.Empty);
    }
}
