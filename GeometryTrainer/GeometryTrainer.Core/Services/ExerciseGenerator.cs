using GeometryTrainer.Core.Models;

namespace GeometryTrainer.Core.Services;

public sealed class ExerciseGenerator(Random? random = null)
{
    private readonly Random random = random ?? Random.Shared;

    public Exercise Create(AppSettings settings, RectangleShape current, int index, bool includeMatching = true)
    {
        var (kind, format) = includeMatching
            ? (index % 6) switch
            {
                0 => (ExerciseKind.Perimeter, ExerciseFormat.Square),
                1 => (ExerciseKind.Area, ExerciseFormat.Rectangle),
                2 => (ExerciseKind.Perimeter, ExerciseFormat.Matching),
                3 => (ExerciseKind.Perimeter, ExerciseFormat.Rectangle),
                4 => (ExerciseKind.Area, ExerciseFormat.Square),
                _ => (ExerciseKind.Area, ExerciseFormat.Matching)
            }
            : (index % 4) switch
            {
                0 => (ExerciseKind.Perimeter, ExerciseFormat.Square),
                1 => (ExerciseKind.Area, ExerciseFormat.Rectangle),
                2 => (ExerciseKind.Perimeter, ExerciseFormat.Rectangle),
                _ => (ExerciseKind.Area, ExerciseFormat.Square)
            };
        var groups = Figures(settings, format).GroupBy(figure => figure.Measure(kind)).ToArray();
        if (includeMatching && index == 2 && settings.Difficulty == Difficulty.Normal && settings.GridSize >= 6)
            return new(kind, 0, format, new MatchingPuzzle([new(4, 2), new(6, 2), new(5, 2)], [14, 16, 12]));

        if (format == ExerciseFormat.Matching)
        {
            random.Shuffle(groups);
            var figures = groups.Take(MatchingPuzzle.PairCount).Select(PickFigure).ToArray();
            var options = figures.Select(figure => figure.Measure(kind)).ToArray();
            random.Shuffle(options);
            if (options.SequenceEqual(figures.Select(figure => figure.Measure(kind))))
                (options[0], options[1]) = (options[1], options[0]);
            return new(kind, 0, format, new MatchingPuzzle(figures, options));
        }

        if (includeMatching && index is 0 or 1)
        {
            int introductoryTarget = index == 0 ? 16 : 12;
            if (groups.Any(group => group.Key == introductoryTarget))
                return new(kind, introductoryTarget, format);
        }
        var available = groups.Where(group => !new Exercise(kind, group.Key, format).IsCorrect(current)).ToArray();
        return new(kind, available[random.Next(available.Length)].Key, format);
    }

    public MatchFigure FindExample(Exercise exercise, AppSettings settings) =>
        Figures(settings, exercise.Format)
            .Where(figure => figure.Measure(exercise.Kind) == exercise.Target)
            .MinBy(figure => Math.Abs(figure.Width - figure.Height))
        ?? throw new ArgumentException("The exercise has no answer on this grid.", nameof(exercise));

    public bool IsAvailable(Exercise exercise, AppSettings settings)
    {
        if (!Enum.IsDefined(exercise.Kind) || !Enum.IsDefined(exercise.Format)) return false;
        var figures = Figures(settings, exercise.Format).ToHashSet();
        if (exercise.Format != ExerciseFormat.Matching)
            return exercise.Puzzle is null && figures.Any(figure => figure.Measure(exercise.Kind) == exercise.Target);

        if (exercise.Target != 0 || exercise.Puzzle is not
            {
                Figures.Length: MatchingPuzzle.PairCount,
                Options.Length: MatchingPuzzle.PairCount
            } puzzle)
            return false;
        if (puzzle.Figures.Any(figure => figure is null || !figures.Contains(figure))) return false;
        var expected = puzzle.Figures.Select(figure => figure.Measure(exercise.Kind)).ToHashSet();
        return expected.Count == MatchingPuzzle.PairCount && expected.SetEquals(puzzle.Options);
    }

    private MatchFigure PickFigure(IEnumerable<MatchFigure> options)
    {
        var figures = options.ToArray();
        return figures[random.Next(figures.Length)];
    }

    private static IEnumerable<MatchFigure> Figures(AppSettings settings, ExerciseFormat format)
    {
        if (!settings.IsValid) throw new ArgumentException("Invalid settings.", nameof(settings));
        int maximum = settings.Difficulty switch
        {
            Difficulty.Easy => Math.Min(5, settings.GridSize),
            Difficulty.Normal => Math.Min(9, settings.GridSize),
            _ => settings.GridSize
        };
        // Smaller squares remain valid at every level, even on the smallest grid.
        int minimum = settings.Difficulty == Difficulty.Hard && format != ExerciseFormat.Square
            ? Math.Min(3, maximum - 1) : 1;
        for (int width = minimum; width <= maximum; width++)
        {
            int firstHeight = format == ExerciseFormat.Square ? width : minimum;
            int lastHeight = format == ExerciseFormat.Square ? width : maximum;
            // Retain the original rectangle target range when reading existing saves.
            for (int height = firstHeight; height <= lastHeight; height++)
                yield return new(width, height);
        }
    }
}
