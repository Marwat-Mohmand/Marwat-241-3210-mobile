namespace GeometryTrainer.Core.Models;

public sealed record ScoreSnapshot(int[] MistakesBeforeEachSuccess, int CurrentMistakes);

public sealed record TrainingState(
    int Version,
    AppSettings Settings,
    GridRectangle Rectangle,
    Exercise? Exercise,
    bool ExerciseSolved,
    ScoreSnapshot Score,
    long?[]? PairAnswers = null,
    GridRectangle? TestingRectangle = null)
{
    public const int CurrentVersion = 1;
}
