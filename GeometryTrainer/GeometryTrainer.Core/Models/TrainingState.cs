namespace GeometryTrainer.Core.Models;

public sealed record ScoreSnapshot(int[] MistakesBeforeEachSuccess, int CurrentMistakes);

public sealed record RoundAnswer(Exercise Exercise, MatchFigure? Dimensions, long?[]? Pairs);

public sealed record TrainingState(
    int Version,
    AppSettings Settings,
    GridRectangle Rectangle,
    Exercise? Exercise,
    bool ExerciseSolved,
    ScoreSnapshot Score,
    long?[]? PairAnswers = null,
    GridRectangle? TestingRectangle = null,
    RoundAnswer[]? Answers = null,
    int RoundNumber = 1)
{
    public const int CurrentVersion = 2;
}
