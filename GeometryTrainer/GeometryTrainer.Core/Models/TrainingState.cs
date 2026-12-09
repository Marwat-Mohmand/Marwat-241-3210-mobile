// Put this file’s types in the GeometryTrainer.Core.Models namespace.
namespace GeometryTrainer.Core.Models;

// Group the score snapshot data into a record whose constructor parameters become properties.
public sealed record ScoreSnapshot(int[] MistakesBeforeEachSuccess, int CurrentMistakes);

// Keep the exercise and the submitted dimensions or matching pairs for a finished question.
public sealed record RoundAnswer(Exercise Exercise, MatchFigure? Dimensions, long?[]? Pairs);

// Capture the complete quiz state in a versioned structure that can be saved as JSON.
public sealed record TrainingState(
    // Expose `Version` as a record property.
    int Version,
    // Expose `Settings` as a record property.
    AppSettings Settings,
    // Expose `Rectangle` as a record property.
    GridRectangle Rectangle,
    // Expose `Exercise` as a record property.
    Exercise? Exercise,
    // Expose `ExerciseSolved` as a record property.
    bool ExerciseSolved,
    // Expose `Score` as a record property.
    ScoreSnapshot Score,
    // Expose `PairAnswers` as a record property with null as the default.
    long?[]? PairAnswers = null,
    // Expose `TestingRectangle` as a record property with null as the default.
    GridRectangle? TestingRectangle = null,
    // Expose `Answers` as a record property with null as the default.
    RoundAnswer[]? Answers = null,
    // Expose `RoundNumber` as a record property with `1` as the default.
    int RoundNumber = 1)
{
    // Use `2` as the fixed value for current version.
    public const int CurrentVersion = 2;
}
