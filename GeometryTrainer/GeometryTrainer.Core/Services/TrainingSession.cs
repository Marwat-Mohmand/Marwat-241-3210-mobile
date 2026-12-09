// Import the rectangle, exercise, and settings types used by the geometry trainer.
using GeometryTrainer.Core.Models;

// Put this file’s types in the GeometryTrainer.Core.Services namespace.
namespace GeometryTrainer.Core.Services;

// Manage the current exercise, answer history, and round progress independently of the desktop window.
public sealed class TrainingSession(ExerciseGenerator generator)
{
    // Keep `new long?[MatchingPuzzle.PairCount]` in `pairs` for this class to reuse.
    private readonly long?[] pairs = new long?[MatchingPuzzle.PairCount];
    // Keep an empty collection in `answers` for this class to reuse.
    private readonly List<RoundAnswer> answers = [];

    // Expose `Current` for reading and keep changes inside this class.
    public Exercise? Current { get; private set; }
    // Expose `IsSolved` for reading and keep changes inside this class.
    public bool IsSolved { get; private set; }
    // Start `Scores` with a new value of the expected type.
    public ScoreManager Scores { get; } = new();
    // Expose `Scores.Completed == ScoreManager.SeriesLength` through `Passed`.
    public bool Passed => Scores.Completed == ScoreManager.SeriesLength;
    // Expose `Scores.Incorrect >= ScoreManager.MistakeLimit` through `Failed`.
    public bool Failed => Scores.Incorrect >= ScoreManager.MistakeLimit;
    // Expose `Passed || Failed` through `IsFinished`.
    public bool IsFinished => Passed || Failed;
    // Start `RoundNumber` with `1`.
    public int RoundNumber { get; private set; } = 1;
    // Expose the result of calling `AsReadOnly` through `Answers`.
    public IReadOnlyList<RoundAnswer> Answers => answers.AsReadOnly();

    // Create the current question when the session does not already have one.
    public void EnsureExercise(AppSettings settings, RectangleShape shape) =>
        // Set `Current` to the result of calling `Create` with `settings`, `shape`,
        // `Scores.Completed + (RoundNumber == 1 ? 0 : 6)` if it is null.
        Current ??= generator.Create(settings, shape, Scores.Completed + (RoundNumber == 1 ? 0 : 6));

    // Expose `Current is not null && !IsSolved && !IsFinished && (Current.Format != Exerc…` through `MayCheck`.
    public bool MayCheck => Current is not null && !IsSolved && !IsFinished
        // Also require that `Current.Format` differs from `ExerciseFormat.Matching` or `All` returns true.
        && (Current.Format != ExerciseFormat.Matching || pairs.All(value => value.HasValue));
    // Use `pairs[figureIndex]`.
    public long? GetPair(int figureIndex) => pairs[figureIndex];
    // Expose `Current?.Puzzle?.CountCorrect(Current.Kind, pairs)`, falling back to `0` if it is null through `CorrectPairs`.
    public int CorrectPairs => Current?.Puzzle?.CountCorrect(Current.Kind, pairs) ?? 0;

    // Assign the selected value to its figure in a matching exercise.
    public void AssignPair(int figureIndex, long value)
    {
        // Stop here if `IsSolved` is true or `IsFinished` is true or `Current?.Puzzle` matches `not { } puzzle` or
        // `figureIndex` is below `0` or `figureIndex` is at least `pairs.Length` or `Contains` returns false.
        if (IsSolved || IsFinished || Current?.Puzzle is not { } puzzle || figureIndex < 0 || figureIndex >= pairs.Length
            // Also match when `Contains` returns false.
            || !puzzle.Options.Contains(value))
            // Leave this method because `IsSolved` is true or `IsFinished` is true or `Current?.Puzzle` matches
            // `not { } puzzle` or `figureIndex` is below `0` or `figureIndex` is at least `pairs.Length` or `Contains`
            // returns false.
            return;
        // Keep the result of calling `IndexOf` with `pairs`, `(long?)value` in `previous`.
        var previous = Array.IndexOf(pairs, (long?)value);
        // Run this branch if `previous` is at least `0`.
        if (previous >= 0) pairs[previous] = null;
        // Set `pairs[figureIndex]` to `value`.
        pairs[figureIndex] = value;
    }

    // Remove the current matching selections so the student can try again.
    public void ClearPairs()
    {
        // Run this branch if `IsSolved` is false and `IsFinished` is false.
        if (!IsSolved && !IsFinished) Array.Clear(pairs);
    }

    // Evaluate the student’s answer and record a success or a mistake.
    public bool? Check(RectangleShape shape)
    {
        // If `Current` is null or `MayCheck` is false, return null.
        if (Current is null || !MayCheck) return null;
        // Set `IsSolved` to `CorrectPairs == MatchingPuzzle.PairCount` or the result of calling `IsCorrect` with `shape`
        // based on the condition.
        IsSolved = Current.Format == ExerciseFormat.Matching
            // Use `CorrectPairs == MatchingPuzzle.PairCount` when the condition is true.
            ? CorrectPairs == MatchingPuzzle.PairCount : Current.IsCorrect(shape);
        // Call `Record` with `IsSolved`.
        Scores.Record(IsSolved);
        // Run this branch if `IsSolved` is true or `Failed` is true.
        if (IsSolved || Failed)
            // Add a new `RoundAnswer` or a new `RoundAnswer` based on the condition to `answers`.
            answers.Add(Current.Puzzle is null
                // Use a new `RoundAnswer` when the condition is true.
                ? new RoundAnswer(Current, new MatchFigure(shape.Width, shape.Height), null)
                // Use a new `RoundAnswer` when the condition is false.
                : new RoundAnswer(Current, null, pairs.ToArray()));
        // Return `IsSolved`.
        return IsSolved;
    }

    // Prepare the next question after the current one is solved.
    public void Next(AppSettings settings, RectangleShape shape)
    {
        // Stop here if `IsSolved` is false or `IsFinished` is true.
        if (!IsSolved || IsFinished) return;
        // Set `Current` to null.
        Current = null;
        // Set `IsSolved` to `false`.
        IsSolved = false;
        // Empty `pairs`.
        Array.Clear(pairs);
        // Call `EnsureExercise` with `settings`, `shape`.
        EnsureExercise(settings, shape);
    }

    // Prepare another round after the previous round has ended.
    public void StartRound(AppSettings settings, RectangleShape shape)
    {
        // Stop here if `IsFinished` is false.
        if (!IsFinished) return;
        // Keep `RoundNumber` plus `1` or `RoundNumber` based on the condition in `round`.
        int round = Passed && RoundNumber < int.MaxValue ? RoundNumber + 1 : RoundNumber;
        // Call `Reset`.
        Reset();
        // Set `RoundNumber` to `round`.
        RoundNumber = round;
        // Call `EnsureExercise` with `settings`, `shape`.
        EnsureExercise(settings, shape);
    }

    // Clear the current round’s exercise, selections, and scoring history.
    public void Reset()
    {
        // Set `RoundNumber` to `1`.
        RoundNumber = 1;
        // Set `Current` to null.
        Current = null;
        // Set `IsSolved` to `false`.
        IsSolved = false;
        // Call `Restore` with `new([], 0)`.
        Scores.Restore(new([], 0));
        // Empty `answers`.
        answers.Clear();
        // Empty `pairs`.
        Array.Clear(pairs);
    }

    // Take a copy of the active quiz state for writing to disk.
    public TrainingState Capture(AppSettings settings, GridRectangle rectangle, GridRectangle? testingRectangle = null) =>
        // Create value of the expected type.
        new(TrainingState.CurrentVersion, settings, rectangle, Current, IsSolved, Scores.Snapshot(),
            // Supply null or the result of calling `ToArray` based on the condition as part of the surrounding call or data.
            Current?.Puzzle is null ? null : pairs.ToArray(), testingRectangle, answers.ToArray(), RoundNumber);

    // Validate a saved round before restoring its exercise, answers, and scores.
    public void Restore(TrainingState state)
    {
        // Call `Validate` with `state`, `generator`.
        Validate(state, generator);
        // Set `Current` to `state.Exercise`.
        Current = state.Exercise;
        // Set `IsSolved` to `state.ExerciseSolved`.
        IsSolved = state.ExerciseSolved;
        // Call `Restore` with `state.Score`.
        Scores.Restore(state.Score);
        // Set `RoundNumber` to `state.RoundNumber`.
        RoundNumber = state.RoundNumber;
        // Empty `answers`.
        answers.Clear();
        // Append the supplied items to `answers`.
        answers.AddRange(state.Answers!);
        // Empty `pairs`.
        Array.Clear(pairs);
        // Run this branch if `state.PairAnswers` matches `{ } pairAnswers`.
        if (state.PairAnswers is { } pairAnswers) pairAnswers.CopyTo(pairs, 0);
    }

    // Check that every saved setting, score, exercise, and answer belongs to a valid round.
    internal static void Validate(TrainingState state, ExerciseGenerator generator)
    {
        // Call `ThrowIfNull` with `state`.
        ArgumentNullException.ThrowIfNull(state);
        // Reject the input if `state.Version` differs from `TrainingState.CurrentVersion` or `state.Settings` matches
        // `not { IsValid: true }` or `Fits` returns false or `state.TestingRectangle` matches `{ } testingRectangle` and
        // `Fits` returns false.
        if (state.Version != TrainingState.CurrentVersion || state.Settings is not { IsValid: true }
            // Also match when `Fits` returns false.
            || !state.Rectangle.Fits(state.Settings.GridSize)
            // Also match when `state.TestingRectangle` matches `{ } testingRectangle` and `Fits` returns false.
            || (state.TestingRectangle is { } testingRectangle && !testingRectangle.Fits(state.Settings.GridSize)))
            // Signal the problem by throwing a new `InvalidDataException` using
            // `"Invalid state version, settings or dimensions."`.
            throw new InvalidDataException("Invalid state version, settings or dimensions.");

        // Reject the input if `state.Score` matches `not { MistakesBeforeEachSuccess: not null } score` or
        // `score.CurrentMistakes` is below `0` or `score.MistakesBeforeEachSuccess.Length` is greater than
        // `ScoreManager.SeriesLength` or `Any` returns true.
        if (state.Score is not { MistakesBeforeEachSuccess: not null } score
            // Also match when `score.CurrentMistakes` is below `0`.
            || score.CurrentMistakes < 0 || score.MistakesBeforeEachSuccess.Length > ScoreManager.SeriesLength
            // Also match when `Any` returns true.
            || score.MistakesBeforeEachSuccess.Any(count => count < 0))
            // Signal the problem by throwing a new `InvalidDataException` using `"Invalid scores."`.
            throw new InvalidDataException("Invalid scores.");

        // Keep `score.MistakesBeforeEachSuccess.Length` in `completed`.
        int completed = score.MistakesBeforeEachSuccess.Length;
        // Keep `score.MistakesBeforeEachSuccess.Sum(count => (long)count)` plus `score.CurrentMistakes` in `mistakes`.
        long mistakes = score.MistakesBeforeEachSuccess.Sum(count => (long)count) + score.CurrentMistakes;
        // Keep `mistakes == ScoreManager.MistakeLimit` in `failed`.
        bool failed = mistakes == ScoreManager.MistakeLimit;
        // Reject the input if `mistakes` is greater than `ScoreManager.MistakeLimit` or `failed` is true and
        // `score.CurrentMistakes` equals `0` or `state.RoundNumber` is below `1` or `state.Answers` is null or
        // `state.Answers.Length` differs from `completed` plus `(failed ? 1 : 0)`.
        if (mistakes > ScoreManager.MistakeLimit || (failed && score.CurrentMistakes == 0)
            // Also match when `state.RoundNumber` is below `1`.
            || state.RoundNumber < 1 || state.Answers is null || state.Answers.Length != completed + (failed ? 1 : 0))
            // Signal the problem by throwing a new `InvalidDataException` using `"Invalid round results."`.
            throw new InvalidDataException("Invalid round results.");
        // Reject the input if `state.Exercise` is null and `state.Settings.Mode` equals `TrainerMode.Testing` or `completed`
        // differs from `0` or `score.CurrentMistakes` differs from `0` or `state.ExerciseSolved` is true or `state.Exercise`
        // is not null and `IsAvailable` returns false or `state.ExerciseSolved` is true and `completed` equals `0` or
        // `score.CurrentMistakes` differs from `0` or `state.ExerciseSolved` is false and `completed` equals
        // `ScoreManager.SeriesLength`.
        if ((state.Exercise is null && (state.Settings.Mode == TrainerMode.Testing || completed != 0
                // Also match when `score.CurrentMistakes` differs from `0`.
                || score.CurrentMistakes != 0 || state.ExerciseSolved))
            // Also match when `state.Exercise` is not null and `IsAvailable` returns false.
            || (state.Exercise is not null && !generator.IsAvailable(state.Exercise, state.Settings))
            // Also match when `state.ExerciseSolved` is true and `completed` equals `0` or `score.CurrentMistakes` differs
            // from `0`.
            || (state.ExerciseSolved && (completed == 0 || score.CurrentMistakes != 0))
            // Also match when `state.ExerciseSolved` is false and `completed` equals `ScoreManager.SeriesLength`.
            || (!state.ExerciseSolved && completed == ScoreManager.SeriesLength))
            // Signal the problem by throwing a new `InvalidDataException` using `"Invalid exercise progress."`.
            throw new InvalidDataException("Invalid exercise progress.");

        // Run this branch if `state.Exercise?.Puzzle` matches `{ } puzzle`.
        if (state.Exercise?.Puzzle is { } puzzle)
        {
            // Reject the input if `state.PairAnswers` matches `not { Length: MatchingPuzzle.PairCount } answers` or `Any`
            // returns true or the result of calling `Count` differs from the result of calling `Count` or
            // `state.ExerciseSolved` is true and the result of calling `CountCorrect` with `state.Exercise.Kind`, `answers`
            // differs from `MatchingPuzzle.PairCount`.
            if (state.PairAnswers is not { Length: MatchingPuzzle.PairCount } answers
                // Also match when `Any` returns true.
                || answers.OfType<long>().Any(value => !puzzle.Options.Contains(value))
                // Also match when the result of calling `Count` differs from the result of calling `Count`.
                || answers.OfType<long>().Distinct().Count() != answers.OfType<long>().Count()
                // Also match when `state.ExerciseSolved` is true and the result of calling `CountCorrect` with
                // `state.Exercise.Kind`, `answers` differs from `MatchingPuzzle.PairCount`.
                || (state.ExerciseSolved && puzzle.CountCorrect(state.Exercise.Kind, answers) != MatchingPuzzle.PairCount))
                // Signal the problem by throwing a new `InvalidDataException` using `"Invalid matching answers."`.
                throw new InvalidDataException("Invalid matching answers.");
        }
        // Otherwise, test whether `state.PairAnswers` is not null.
        else if (state.PairAnswers is not null)
        {
            // Signal the problem by throwing a new `InvalidDataException` using
            // `"Matching answers require a matching exercise."`.
            throw new InvalidDataException("Matching answers require a matching exercise.");
        }

        // Step through `index` while `index` is below `state.Answers.Length`.
        for (int index = 0; index < state.Answers.Length; index++)
        {
            // Keep `state.Answers[index]` in `answer`.
            var answer = state.Answers[index];
            // Reject the input if `answer?.Exercise` is null or `IsAvailable` returns false or the result of calling
            // `IsCorrectSubmission` with `answer`, `state.Settings.GridSize` differs from `index < completed`.
            if (answer?.Exercise is null || !generator.IsAvailable(answer.Exercise, state.Settings)
                // Also match when the result of calling `IsCorrectSubmission` with `answer`, `state.Settings.GridSize`
                // differs from `index < completed`.
                || IsCorrectSubmission(answer, state.Settings.GridSize) != (index < completed))
                // Signal the problem by throwing a new `InvalidDataException` using `"Invalid answer history."`.
                throw new InvalidDataException("Invalid answer history.");
        }
    }

    // Validate the stored answer and compare it with its exercise target.
    private static bool IsCorrectSubmission(RoundAnswer answer, int gridSize)
    {
        // Run this branch if `answer.Exercise.Puzzle` matches `{ } puzzle`.
        if (answer.Exercise.Puzzle is { } puzzle)
        {
            // Reject the input if `answer.Dimensions` is not null or `answer.Pairs` matches
            // `not { Length: MatchingPuzzle.PairCount } answers` or `Any` returns true or the result of calling `Count`
            // differs from `MatchingPuzzle.PairCount`.
            if (answer.Dimensions is not null || answer.Pairs is not { Length: MatchingPuzzle.PairCount } answers
                // Also match when `Any` returns true.
                || answers.Any(value => !value.HasValue || !puzzle.Options.Contains(value.Value))
                // Also match when the result of calling `Count` differs from `MatchingPuzzle.PairCount`.
                || answers.Distinct().Count() != MatchingPuzzle.PairCount)
                // Signal the problem by throwing a new `InvalidDataException` using `"Invalid submitted pairs."`.
                throw new InvalidDataException("Invalid submitted pairs.");
            // Return `puzzle.CountCorrect(answer.Exercise.Kind, answers) == MatchingPuzzle.PairCount`.
            return puzzle.CountCorrect(answer.Exercise.Kind, answers) == MatchingPuzzle.PairCount;
        }

        // Reject the input if `answer.Pairs` is not null or `answer.Dimensions` matches
        // `not { Width: > 0, Height: > 0 } figure` or `figure.Width` is greater than `gridSize` or `figure.Height` is
        // greater than `gridSize`.
        if (answer.Pairs is not null || answer.Dimensions is not { Width: > 0, Height: > 0 } figure
            // Also match when `figure.Width` is greater than `gridSize`.
            || figure.Width > gridSize || figure.Height > gridSize)
            // Signal the problem by throwing a new `InvalidDataException` using `"Invalid submitted dimensions."`.
            throw new InvalidDataException("Invalid submitted dimensions.");
        // Return the result of calling `IsCorrect` with `new RectangleShape(figure.Width, figure.Height)`.
        return answer.Exercise.IsCorrect(new RectangleShape(figure.Width, figure.Height));
    }
}
