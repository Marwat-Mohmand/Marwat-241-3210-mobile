// Import the rectangle, exercise, and settings types used by the geometry trainer.
using GeometryTrainer.Core.Models;

// Put this file’s types in the GeometryTrainer.Core.Services namespace.
namespace GeometryTrainer.Core.Services;

// Keep the code that handles exercise generator together in this class.
public sealed class ExerciseGenerator(Random? random = null)
{
    // Keep `random`, falling back to `Random.Shared` if it is null in `random` for this class to reuse.
    private readonly Random random = random ?? Random.Shared;

    // Pick the question format and a valid target for this difficulty and grid.
    public Exercise Create(AppSettings settings, RectangleShape current, int index, bool includeMatching = true)
    {
        // Set `var (kind, format)` to the value chosen for `index % 6` or the value chosen for `index % 4` based on the
        // condition.
        var (kind, format) = includeMatching
            // Use the value chosen for `index % 6` when the condition is true.
            ? (index % 6) switch
            {
                // For `0`, use `(ExerciseKind.Perimeter, ExerciseFormat.Square)`.
                0 => (ExerciseKind.Perimeter, ExerciseFormat.Square),
                // For `1`, use `(ExerciseKind.Area, ExerciseFormat.Rectangle)`.
                1 => (ExerciseKind.Area, ExerciseFormat.Rectangle),
                // For `2`, use `(ExerciseKind.Perimeter, ExerciseFormat.Matching)`.
                2 => (ExerciseKind.Perimeter, ExerciseFormat.Matching),
                // For `3`, use `(ExerciseKind.Perimeter, ExerciseFormat.Rectangle)`.
                3 => (ExerciseKind.Perimeter, ExerciseFormat.Rectangle),
                // For `4`, use `(ExerciseKind.Area, ExerciseFormat.Square)`.
                4 => (ExerciseKind.Area, ExerciseFormat.Square),
                // For the remaining cases, use `(ExerciseKind.Area, ExerciseFormat.Matching)`.
                _ => (ExerciseKind.Area, ExerciseFormat.Matching)
            }
            // Use the value chosen for `index % 4` when the condition is false.
            : (index % 4) switch
            {
                // For `0`, use `(ExerciseKind.Perimeter, ExerciseFormat.Square)`.
                0 => (ExerciseKind.Perimeter, ExerciseFormat.Square),
                // For `1`, use `(ExerciseKind.Area, ExerciseFormat.Rectangle)`.
                1 => (ExerciseKind.Area, ExerciseFormat.Rectangle),
                // For `2`, use `(ExerciseKind.Perimeter, ExerciseFormat.Rectangle)`.
                2 => (ExerciseKind.Perimeter, ExerciseFormat.Rectangle),
                // For the remaining cases, use `(ExerciseKind.Area, ExerciseFormat.Square)`.
                _ => (ExerciseKind.Area, ExerciseFormat.Square)
            };
        // Keep the result of calling `ToArray` in `groups`.
        var groups = Figures(settings, format).GroupBy(figure => figure.Measure(kind)).ToArray();
        // If `includeMatching` is true and `index` equals `2` and `settings.Difficulty` equals `Difficulty.Normal` and
        // `settings.GridSize` is at least `6`, return a new value of the expected type.
        if (includeMatching && index == 2 && settings.Difficulty == Difficulty.Normal && settings.GridSize >= 6)
            // Return a new value of the expected type.
            return new(kind, 0, format, new MatchingPuzzle([new(4, 2), new(6, 2), new(5, 2)], [14, 16, 12]));

        // Run this branch if `format` equals `ExerciseFormat.Matching`.
        if (format == ExerciseFormat.Matching)
        {
            // Call `Shuffle` with `groups`.
            random.Shuffle(groups);
            // Keep the result of calling `ToArray` in `figures`.
            var figures = groups.Take(MatchingPuzzle.PairCount).Select(PickFigure).ToArray();
            // Keep the result of calling `ToArray` in `options`.
            var options = figures.Select(figure => figure.Measure(kind)).ToArray();
            // Call `Shuffle` with `options`.
            random.Shuffle(options);
            // Run this branch if `SequenceEqual` returns true.
            if (options.SequenceEqual(figures.Select(figure => figure.Measure(kind))))
                // Set `(options[0], options[1])` to `(options[1], options[0])`.
                (options[0], options[1]) = (options[1], options[0]);
            // Return a new value of the expected type.
            return new(kind, 0, format, new MatchingPuzzle(figures, options));
        }

        // Run this branch if `includeMatching` is true and `index` matches `0 or 1`.
        if (includeMatching && index is 0 or 1)
        {
            // Keep `16` or `12` based on the condition in `introductoryTarget`.
            int introductoryTarget = index == 0 ? 16 : 12;
            // If `Any` returns true, return a new value of the expected type using `kind`, `introductoryTarget`, `format`.
            if (groups.Any(group => group.Key == introductoryTarget))
                // Return a new value of the expected type using `kind`, `introductoryTarget`, `format`.
                return new(kind, introductoryTarget, format);
        }
        // Keep the result of calling `ToArray` in `available`.
        var available = groups.Where(group => !new Exercise(kind, group.Key, format).IsCorrect(current)).ToArray();
        // Return a new value of the expected type using `kind`, `available[random.Next(available.Length)].Key`, `format`.
        return new(kind, available[random.Next(available.Length)].Key, format);
    }

    // Find example dimensions that satisfy an exercise’s target.
    public MatchFigure FindExample(Exercise exercise, AppSettings settings) =>
        // Call `MinBy` with a callback.
        Figures(settings, exercise.Format)
            // On that result, keep the items that match `figure.Measure(exercise.Kind) == exercise.Target`.
            .Where(figure => figure.Measure(exercise.Kind) == exercise.Target)
            // On that result, call `MinBy` with a callback.
            .MinBy(figure => Math.Abs(figure.Width - figure.Height))
        ?? throw new ArgumentException("The exercise has no answer on this grid.", nameof(exercise));

    // Check whether the question can be played with the current settings.
    public bool IsAvailable(Exercise exercise, AppSettings settings)
    {
        // If `IsDefined` returns false or `IsDefined` returns false, return `false`.
        if (!Enum.IsDefined(exercise.Kind) || !Enum.IsDefined(exercise.Format)) return false;
        // Keep the result of calling `ToHashSet` in `figures`.
        var figures = Figures(settings, exercise.Format).ToHashSet();
        // If `exercise.Format` differs from `ExerciseFormat.Matching`, return
        // `exercise.Puzzle is null && figures.Any(figure => figure.Measure(exercise.Ki…`.
        if (exercise.Format != ExerciseFormat.Matching)
            // Return `exercise.Puzzle is null && figures.Any(figure => figure.Measure(exercise.Ki…`.
            return exercise.Puzzle is null && figures.Any(figure => figure.Measure(exercise.Kind) == exercise.Target);

        // If `exercise.Target` differs from `0` or `exercise.Puzzle` matches
        // `not { Figures.Length: MatchingPuzzle.PairCount, Options.Length: MatchingPuz…`, return `false`.
        if (exercise.Target != 0 || exercise.Puzzle is not
            {
                // Use `Figures.Length`.
                Figures.Length: MatchingPuzzle.PairCount,
                // Use `Options.Length`.
                Options.Length: MatchingPuzzle.PairCount
            } puzzle)
            // Return `false`.
            return false;
        // If `Any` returns true, return `false`.
        if (puzzle.Figures.Any(figure => figure is null || !figures.Contains(figure))) return false;
        // Keep the result of calling `ToHashSet` in `expected`.
        var expected = puzzle.Figures.Select(figure => figure.Measure(exercise.Kind)).ToHashSet();
        // Return `expected.Count == MatchingPuzzle.PairCount && expected.SetEquals(puzzle.Opt…`.
        return expected.Count == MatchingPuzzle.PairCount && expected.SetEquals(puzzle.Options);
    }

    // Choose a figure from the available dimensions using the exercise generator’s random source.
    private MatchFigure PickFigure(IEnumerable<MatchFigure> options)
    {
        // Keep the result of calling `ToArray` in `figures`.
        var figures = options.ToArray();
        // Return `figures[random.Next(figures.Length)]`.
        return figures[random.Next(figures.Length)];
    }

    // Figures when this method is called.
    private static IEnumerable<MatchFigure> Figures(AppSettings settings, ExerciseFormat format)
    {
        // Reject the input if `settings.IsValid` is false.
        if (!settings.IsValid) throw new ArgumentException("Invalid settings.", nameof(settings));
        // Keep the value chosen for `settings.Difficulty` in `maximum`.
        int maximum = settings.Difficulty switch
        {
            // For `Difficulty.Easy`, use the result of calling `Min` with `5`, `settings.GridSize`.
            Difficulty.Easy => Math.Min(5, settings.GridSize),
            // For `Difficulty.Normal`, use the result of calling `Min` with `9`, `settings.GridSize`.
            Difficulty.Normal => Math.Min(9, settings.GridSize),
            // For the remaining cases, use `settings.GridSize`.
            _ => settings.GridSize
        };
        // Smaller squares remain valid at every level, even on the smallest grid.
        int minimum = settings.Difficulty == Difficulty.Hard && format != ExerciseFormat.Square
            // Use the result of calling `Min` with `3`, `maximum - 1` when the condition is true.
            ? Math.Min(3, maximum - 1) : 1;
        // Step through `width` while `width` is at most `maximum`.
        for (int width = minimum; width <= maximum; width++)
        {
            // Keep `width` or `minimum` based on the condition in `firstHeight`.
            int firstHeight = format == ExerciseFormat.Square ? width : minimum;
            // Keep `width` or `maximum` based on the condition in `lastHeight`.
            int lastHeight = format == ExerciseFormat.Square ? width : maximum;
            // Retain the original rectangle target range when reading existing saves.
            for (int height = firstHeight; height <= lastHeight; height++)
                // Run this statement as part of the current operation.
                yield return new(width, height);
        }
    }
}
