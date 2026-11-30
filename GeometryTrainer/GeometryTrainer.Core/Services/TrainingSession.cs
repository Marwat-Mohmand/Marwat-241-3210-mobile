using GeometryTrainer.Core.Models;

namespace GeometryTrainer.Core.Services;

public sealed class TrainingSession(ExerciseGenerator generator)
{
    private readonly long?[] pairs = new long?[MatchingPuzzle.PairCount];
    private readonly List<RoundAnswer> answers = [];

    public Exercise? Current { get; private set; }
    public bool IsSolved { get; private set; }
    public ScoreManager Scores { get; } = new();
    public bool Passed => Scores.Completed == ScoreManager.SeriesLength;
    public bool Failed => Scores.Incorrect >= ScoreManager.MistakeLimit;
    public bool IsFinished => Passed || Failed;
    public int RoundNumber { get; private set; } = 1;
    public IReadOnlyList<RoundAnswer> Answers => answers.AsReadOnly();

    public void EnsureExercise(AppSettings settings, RectangleShape shape) =>
        Current ??= generator.Create(settings, shape, Scores.Completed + (RoundNumber == 1 ? 0 : 6));

    public bool MayCheck => Current is not null && !IsSolved && !IsFinished
        && (Current.Format != ExerciseFormat.Matching || pairs.All(value => value.HasValue));
    public long? GetPair(int figureIndex) => pairs[figureIndex];
    public int CorrectPairs => Current?.Puzzle?.CountCorrect(Current.Kind, pairs) ?? 0;

    public void AssignPair(int figureIndex, long value)
    {
        if (IsSolved || IsFinished || Current?.Puzzle is not { } puzzle || figureIndex < 0 || figureIndex >= pairs.Length
            || !puzzle.Options.Contains(value))
            return;
        var previous = Array.IndexOf(pairs, (long?)value);
        if (previous >= 0) pairs[previous] = null;
        pairs[figureIndex] = value;
    }

    public void ClearPairs()
    {
        if (!IsSolved && !IsFinished) Array.Clear(pairs);
    }

    public bool? Check(RectangleShape shape)
    {
        if (Current is null || !MayCheck) return null;
        IsSolved = Current.Format == ExerciseFormat.Matching
            ? CorrectPairs == MatchingPuzzle.PairCount : Current.IsCorrect(shape);
        Scores.Record(IsSolved);
        if (IsSolved || Failed)
            answers.Add(Current.Puzzle is null
                ? new RoundAnswer(Current, new MatchFigure(shape.Width, shape.Height), null)
                : new RoundAnswer(Current, null, pairs.ToArray()));
        return IsSolved;
    }

    public void Next(AppSettings settings, RectangleShape shape)
    {
        if (!IsSolved || IsFinished) return;
        Current = null;
        IsSolved = false;
        Array.Clear(pairs);
        EnsureExercise(settings, shape);
    }

    public void StartRound(AppSettings settings, RectangleShape shape)
    {
        if (!IsFinished) return;
        int round = Passed && RoundNumber < int.MaxValue ? RoundNumber + 1 : RoundNumber;
        Reset();
        RoundNumber = round;
        EnsureExercise(settings, shape);
    }

    public void Reset()
    {
        RoundNumber = 1;
        Current = null;
        IsSolved = false;
        Scores.Restore(new([], 0));
        answers.Clear();
        Array.Clear(pairs);
    }

    public TrainingState Capture(AppSettings settings, GridRectangle rectangle, GridRectangle? testingRectangle = null) =>
        new(TrainingState.CurrentVersion, settings, rectangle, Current, IsSolved, Scores.Snapshot(),
            Current?.Puzzle is null ? null : pairs.ToArray(), testingRectangle, answers.ToArray(), RoundNumber);

    public void Restore(TrainingState state)
    {
        Validate(state, generator);
        Current = state.Exercise;
        IsSolved = state.ExerciseSolved;
        Scores.Restore(state.Score);
        RoundNumber = state.RoundNumber;
        answers.Clear();
        answers.AddRange(state.Answers!);
        Array.Clear(pairs);
        if (state.PairAnswers is { } pairAnswers) pairAnswers.CopyTo(pairs, 0);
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
        long mistakes = score.MistakesBeforeEachSuccess.Sum(count => (long)count) + score.CurrentMistakes;
        bool failed = mistakes == ScoreManager.MistakeLimit;
        if (mistakes > ScoreManager.MistakeLimit || (failed && score.CurrentMistakes == 0)
            || state.RoundNumber < 1 || state.Answers is null || state.Answers.Length != completed + (failed ? 1 : 0))
            throw new InvalidDataException("Invalid round results.");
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

        for (int index = 0; index < state.Answers.Length; index++)
        {
            var answer = state.Answers[index];
            if (answer?.Exercise is null || !generator.IsAvailable(answer.Exercise, state.Settings)
                || IsCorrectSubmission(answer, state.Settings.GridSize) != (index < completed))
                throw new InvalidDataException("Invalid answer history.");
        }
    }

    private static bool IsCorrectSubmission(RoundAnswer answer, int gridSize)
    {
        if (answer.Exercise.Puzzle is { } puzzle)
        {
            if (answer.Dimensions is not null || answer.Pairs is not { Length: MatchingPuzzle.PairCount } answers
                || answers.Any(value => !value.HasValue || !puzzle.Options.Contains(value.Value))
                || answers.Distinct().Count() != MatchingPuzzle.PairCount)
                throw new InvalidDataException("Invalid submitted pairs.");
            return puzzle.CountCorrect(answer.Exercise.Kind, answers) == MatchingPuzzle.PairCount;
        }

        if (answer.Pairs is not null || answer.Dimensions is not { Width: > 0, Height: > 0 } figure
            || figure.Width > gridSize || figure.Height > gridSize)
            throw new InvalidDataException("Invalid submitted dimensions.");
        return answer.Exercise.IsCorrect(new RectangleShape(figure.Width, figure.Height));
    }
}
