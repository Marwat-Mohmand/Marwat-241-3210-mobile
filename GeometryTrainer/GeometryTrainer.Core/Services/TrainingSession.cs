using GeometryTrainer.Core.Models;

namespace GeometryTrainer.Core.Services;

public sealed class TrainingSession(ExerciseGenerator generator)
{
    private readonly long?[] pairs = new long?[MatchingPuzzle.PairCount];

    public Exercise? Current { get; private set; }
    public bool IsSolved { get; private set; }
    public ScoreManager Scores { get; } = new();

    public void EnsureExercise(AppSettings settings, RectangleShape shape) =>
        Current ??= generator.Create(settings, shape, Scores.Completed);

    public bool MayCheck => Current is not null && !IsSolved
        && (Current.Format != ExerciseFormat.Matching || pairs.All(value => value.HasValue));
    public long? GetPair(int figureIndex) => pairs[figureIndex];
    public int CorrectPairs => Current?.Puzzle?.CountCorrect(Current.Kind, pairs) ?? 0;

    public void AssignPair(int figureIndex, long value)
    {
        if (IsSolved || Current?.Puzzle is not { } puzzle || figureIndex < 0 || figureIndex >= pairs.Length
            || !puzzle.Options.Contains(value))
            return;
        var previous = Array.IndexOf(pairs, (long?)value);
        if (previous >= 0) pairs[previous] = null;
        pairs[figureIndex] = value;
    }

    public void ClearPairs()
    {
        if (!IsSolved) Array.Clear(pairs);
    }

    public bool? Check(RectangleShape shape)
    {
        if (Current is null || !MayCheck) return null;
        IsSolved = Current.Format == ExerciseFormat.Matching
            ? CorrectPairs == MatchingPuzzle.PairCount : Current.IsCorrect(shape);
        Scores.Record(IsSolved);
        return IsSolved;
    }

    public void Next(AppSettings settings, RectangleShape shape)
    {
        if (!IsSolved) return;
        if (Scores.Completed == ScoreManager.SeriesLength) Reset();
        Current = generator.Create(settings, shape, Scores.Completed);
        IsSolved = false;
        Array.Clear(pairs);
    }

    public void Reset()
    {
        Current = null;
        IsSolved = false;
        Scores.Restore(new([], 0));
        Array.Clear(pairs);
    }

    public TrainingState Capture(AppSettings settings, GridRectangle rectangle, GridRectangle? testingRectangle = null) =>
        new(TrainingState.CurrentVersion, settings, rectangle, Current, IsSolved, Scores.Snapshot(),
            Current?.Puzzle is null ? null : pairs.ToArray(), testingRectangle);

    public void Restore(TrainingState state)
    {
        Validate(state, generator);
        Current = state.Exercise;
        IsSolved = state.ExerciseSolved;
        Scores.Restore(state.Score);
        Array.Clear(pairs);
        if (state.PairAnswers is { } answers) answers.CopyTo(pairs, 0);
    }

    internal static void Validate(TrainingState state, ExerciseGenerator generator)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != TrainingState.CurrentVersion || state.Settings is not { IsValid: true }
            || !state.Rectangle.Fits(state.Settings.GridSize)
            || (state.TestingRectangle is { } testingRectangle && !testingRectangle.Fits(state.Settings.GridSize)))
            throw new InvalidDataException("Invalid state version, settings or dimensions.");

        if (state.Score is not { MistakesBeforeEachSuccess: not null } score
            || score.CurrentMistakes < 0 || score.MistakesBeforeEachSuccess.Length > ScoreManager.SeriesLength
            || score.MistakesBeforeEachSuccess.Any(count => count < 0))
            throw new InvalidDataException("Invalid scores.");

        int completed = score.MistakesBeforeEachSuccess.Length;
        if ((state.Exercise is null && (state.Settings.Mode == TrainerMode.Testing || completed != 0
                || score.CurrentMistakes != 0 || state.ExerciseSolved))
            || (state.Exercise is not null && !generator.IsAvailable(state.Exercise, state.Settings))
            || (state.ExerciseSolved && (completed == 0 || score.CurrentMistakes != 0))
            || (!state.ExerciseSolved && completed == ScoreManager.SeriesLength))
            throw new InvalidDataException("Invalid exercise progress.");

        if (state.Exercise?.Puzzle is { } puzzle)
        {
            if (state.PairAnswers is not { Length: MatchingPuzzle.PairCount } answers
                || answers.OfType<long>().Any(value => !puzzle.Options.Contains(value))
                || answers.OfType<long>().Distinct().Count() != answers.OfType<long>().Count()
                || (state.ExerciseSolved && puzzle.CountCorrect(state.Exercise.Kind, answers) != MatchingPuzzle.PairCount))
                throw new InvalidDataException("Invalid matching answers.");
        }
        else if (state.PairAnswers is not null)
        {
            throw new InvalidDataException("Matching answers require a matching exercise.");
        }
    }
}
