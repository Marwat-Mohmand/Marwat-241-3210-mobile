// Import geometry calculations and the services that manage exercises or save state.
using GeometryTrainer.Core.Services;

// Put this file’s types in the GeometryTrainer.Core.Models namespace.
namespace GeometryTrainer.Core.Models;

// Give each measurement a name so the program can choose the right formula.
public enum ExerciseKind { Perimeter, Area }
// Name the different ways the student can answer a question.
public enum ExerciseFormat { Rectangle, Square, Matching }

// Store one quiz question with its measurement, target, format, and optional matching data. Sealed prevents inheritance from
// this record.
public sealed record Exercise(ExerciseKind Kind, long Target,
    // Default to a rectangle exercise. The optional puzzle is null for shape-building questions.
    ExerciseFormat Format = ExerciseFormat.Rectangle, MatchingPuzzle? Puzzle = null)
{
    // Check that the submitted shape meets the exercise’s shape and measurement rules.
    public bool IsCorrect(RectangleShape shape) =>
        // Use this check for shape-building questions. Matching questions have a separate checker.
        Format != ExerciseFormat.Matching
        // Require equal width and height when the question asks for a square.
        && (Format != ExerciseFormat.Square || shape.Width == shape.Height)
        // Compare the measured perimeter or area with the exercise target.
        && Measure(Kind, shape) == Target;

    // Use the appropriate perimeter or area formula for the requested measurement.
    internal static long Measure(ExerciseKind kind, RectangleShape shape) => kind switch
    {
        // For `ExerciseKind.Perimeter`, use the result of calling `CalculatePerimeter` with `shape`.
        ExerciseKind.Perimeter => GeometryCalculator.CalculatePerimeter(shape),
        // For `ExerciseKind.Area`, use the result of calling `CalculateArea` with `shape`.
        ExerciseKind.Area => GeometryCalculator.CalculateArea(shape),
        // Reject an unsupported measurement kind. nameof(kind) adds the parameter’s name to the exception.
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}

// Store the width and height of one figure in a matching question.
public sealed record MatchFigure(int Width, int Height)
{
    // Use the appropriate perimeter or area formula for the requested measurement.
    public long Measure(ExerciseKind kind) => Exercise.Measure(kind, new RectangleShape(Width, Height));
}

// Store the figures and the available answers for one matching question.
public sealed record MatchingPuzzle(MatchFigure[] Figures, long[] Options)
{
    // Expect three figures and answers in each matching puzzle.
    public const int PairCount = 3;

    // Count the figures whose selected answer matches their measured value.
    public int CountCorrect(ExerciseKind kind, IReadOnlyList<long?> answers) =>
        // Measure each figure and compare it with the answer at the same index, then count the correct pairs.
        Figures.Where((figure, index) => figure.Measure(kind) == answers[index]).Count();
}
