using GeometryTrainer.Core.Services;

namespace GeometryTrainer.Core.Models;

public enum ExerciseKind { Perimeter, Area }
public enum ExerciseFormat { Rectangle, Square, Matching }

public sealed record Exercise(ExerciseKind Kind, long Target,
    ExerciseFormat Format = ExerciseFormat.Rectangle, MatchingPuzzle? Puzzle = null)
{
    public bool IsCorrect(RectangleShape shape) =>
        Format != ExerciseFormat.Matching
        && (Format != ExerciseFormat.Square || shape.Width == shape.Height)
        && Measure(Kind, shape) == Target;

    internal static long Measure(ExerciseKind kind, RectangleShape shape) => kind switch
    {
        ExerciseKind.Perimeter => GeometryCalculator.CalculatePerimeter(shape),
        ExerciseKind.Area => GeometryCalculator.CalculateArea(shape),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}

public sealed record MatchFigure(int Width, int Height)
{
    public long Measure(ExerciseKind kind) => Exercise.Measure(kind, new RectangleShape(Width, Height));
}

public sealed record MatchingPuzzle(MatchFigure[] Figures, long[] Options)
{
    public const int PairCount = 3;

    public int CountCorrect(ExerciseKind kind, IReadOnlyList<long?> answers) =>
        Figures.Where((figure, index) => figure.Measure(kind) == answers[index]).Count();
}
