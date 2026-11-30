using GeometryTrainer.Core.Models;
using GeometryTrainer.Core.Services;

namespace GeometryTrainer.Tests;

public sealed class TrainingTests
{
    [Theory]
    [InlineData(Difficulty.Easy, 4)]
    [InlineData(Difficulty.Easy, 24)]
    [InlineData(Difficulty.Normal, 12)]
    [InlineData(Difficulty.Hard, 4)]
    [InlineData(Difficulty.Hard, 24)]
    public void ExerciseTargetsFitTheGridAndDoNotMatchTheCurrentAnswer(Difficulty difficulty, int size)
    {
        var generator = new ExerciseGenerator(new Random(42));
        var settings = new AppSettings(Difficulty: difficulty, GridSize: size);
        var current = new RectangleShape(3, 3);
        var formats = new HashSet<(ExerciseKind, ExerciseFormat)>();

        for (int i = 0; i < 30; i++)
        {
            var exercise = generator.Create(settings, current, i);
            formats.Add((exercise.Kind, exercise.Format));
            Assert.True(generator.IsAvailable(exercise, settings));
            Assert.False(exercise.IsCorrect(current));
            if (exercise.Puzzle is { } puzzle)
            {
                Assert.Equal(3, puzzle.Options.Distinct().Count());
                Assert.False(puzzle.Options.SequenceEqual(puzzle.Figures.Select(figure => figure.Measure(exercise.Kind))));
            }
            else
            {
                Assert.True(exercise.IsCorrect(Solve(exercise, size)));
            }
        }
        Assert.Equal(6, formats.Count);
    }

    [Fact]
    public void ExercisesAcceptAlternativeDimensionsWithTheSameMeasurement()
    {
        var perimeter = new Exercise(ExerciseKind.Perimeter, 16);
        Assert.True(perimeter.IsCorrect(new RectangleShape(3, 5)));
        Assert.True(perimeter.IsCorrect(new RectangleShape(4, 4)));
        var area = new Exercise(ExerciseKind.Area, 12);
        Assert.True(area.IsCorrect(new RectangleShape(3, 4)));
        Assert.True(area.IsCorrect(new RectangleShape(2, 6)));
    }

    [Fact]
    public void OpeningQuestionsCoverAllThreeReferenceExamples()
    {
        var generator = new ExerciseGenerator(new Random(7));
        var settings = new AppSettings();
        var startingShape = new RectangleShape(2, 2);
        var first = generator.Create(settings, startingShape, 0);
        Assert.Equal(new Exercise(ExerciseKind.Perimeter, 16, ExerciseFormat.Square), first);
        Assert.Equal(first, generator.Create(settings, new RectangleShape(4, 4), 0));
        Assert.False(first.IsCorrect(new RectangleShape(3, 5)));
        Assert.True(first.IsCorrect(new RectangleShape(4, 4)));

        Assert.Equal(new Exercise(ExerciseKind.Area, 12), generator.Create(settings, startingShape, 1));
        var third = generator.Create(settings, startingShape, 2);
        Assert.Equal(ExerciseFormat.Matching, third.Format);
        Assert.Equal(new long[] { 14, 16, 12 }, third.Puzzle!.Options);
    }

    [Fact]
    public void MatchingCanRetryAndResumeWithPartialPairs()
    {
        var settings = new AppSettings(Mode: TrainerMode.Testing);
        var generator = new ExerciseGenerator(new Random(1));
        var session = new TrainingSession(generator);
        var shape = new RectangleShape(2, 2);
        session.EnsureExercise(settings, shape);
        for (int i = 0; i < 2; i++)
        {
            Assert.True(session.Check(Solve(session.Current!, settings.GridSize)));
            session.Next(settings, shape);
        }
        session.AssignPair(0, 12);
        session.AssignPair(1, 12);
        Assert.Null(session.GetPair(0));
        Assert.False(session.MayCheck);

        using var file = new TemporaryState();
        file.Store.Save(session.Capture(settings, GridRectangle.Centered(2, 2, settings.GridSize)));
        session = new TrainingSession(generator);
        session.Restore(file.Store.Load());
        Assert.Equal(12, session.GetPair(1));
        session.AssignPair(0, 16);
        session.AssignPair(2, 14);
        Assert.False(session.Check(new RectangleShape(2, 2)));
        Assert.Equal(1, session.CorrectPairs);

        session.AssignPair(0, 12);
        session.AssignPair(1, 16);
        Assert.True(session.Check(new RectangleShape(2, 2)));
        Assert.Equal(25, session.Scores.Score);
        Assert.Equal(3, session.Scores.Completed);
    }

    [Theory]
    [InlineData(RectangleSide.Left, -2, 0, 3, 6, 3)]
    [InlineData(RectangleSide.Top, 9, 2, 5, 4, 1)]
    [InlineData(RectangleSide.Right, 20, 2, 3, 10, 3)]
    [InlineData(RectangleSide.Bottom, 8, 2, 3, 4, 5)]
    public void SideDragChangesOnlyTheSelectedEdge(
        RectangleSide side, int position, int left, int top, int width, int height)
    {
        var rectangle = new GridRectangle(2, 3, 4, 3);
        Assert.Equal(new GridRectangle(left, top, width, height), rectangle.ResizeSide(side, position, 12));
    }

    [Fact]
    public void BothDragModesKeepSquareExercisesSquareAndInsideTheGrid()
    {
        var square = new GridRectangle(2, 6, 3, 3);
        Assert.Equal(new GridRectangle(2, 2, 10, 10), square.ResizeSide(RectangleSide.Right, 30, 12, true));
        Assert.Equal(new GridRectangle(2, 6, 6, 6), square.ResizeCorner(RectangleCorner.BottomRight, 30, 30, 12, true));
    }

    [Fact]
    public void CheckAndNextPreserveAttemptsAndPreventDuplicateScoring()
    {
        var settings = new AppSettings(Mode: TrainerMode.Testing);
        var shape = new RectangleShape(6, 4);
        var session = new TrainingSession(new ExerciseGenerator(new Random(3)));
        session.EnsureExercise(settings, shape);
        var first = session.Current!;

        Assert.False(session.Check(shape));
        session.Next(settings, shape);
        Assert.Same(first, session.Current);
        Assert.Equal(1, session.Scores.Incorrect);
        Assert.Equal(0, session.Scores.Score);

        var answer = Solve(first, settings.GridSize);
        Assert.True(session.Check(answer));
        Assert.Null(session.Check(answer));
        Assert.Equal(1, session.Scores.Completed);
        Assert.Equal(1, session.Scores.Correct);
        Assert.Equal(1, session.Scores.Incorrect);
        Assert.Equal(5, session.Scores.Score);

        session.Next(settings, answer);
        Assert.False(session.IsSolved);
        Assert.NotEqual(first.Kind, session.Current!.Kind);
        Assert.True(session.Check(Solve(session.Current, settings.GridSize)));
        Assert.Equal(15, session.Scores.Score);
    }

    [Fact]
    public void AFullSeriesCanBeReviewedBeforeStartingAFreshSeries()
    {
        var settings = new AppSettings(Mode: TrainerMode.Testing);
        var session = new TrainingSession(new ExerciseGenerator(new Random(7)));
        var answer = new RectangleShape(6, 4);
        session.EnsureExercise(settings, answer);
        for (int i = 0; i < ScoreManager.SeriesLength; i++)
        {
            if (i > 0) session.Next(settings, answer);
            if (session.Current!.Puzzle is { } puzzle)
            {
                for (int figure = 0; figure < puzzle.Figures.Length; figure++)
                    session.AssignPair(figure, puzzle.Figures[figure].Measure(session.Current.Kind));
            }
            else
            {
                answer = Solve(session.Current, settings.GridSize);
            }
            Assert.True(session.Check(answer));
        }
        Assert.Equal(10, session.Scores.Completed);
        Assert.Equal(100, session.Scores.Score);
        Assert.True(session.Passed);
        Assert.False(session.Failed);
        Assert.Equal(10, session.Answers.Count);
        Assert.Null(session.Check(answer));
        session.Next(settings, answer);
        Assert.True(session.Passed);
        using var file = new TemporaryState();
        file.Store.Save(session.Capture(settings, GridRectangle.Centered(answer.Width, answer.Height, settings.GridSize)));
        session.Restore(file.Store.Load());
        Assert.True(session.Passed);
        Assert.All(session.Answers, entry => Assert.NotNull(entry.Pairs is null ? (object?)entry.Dimensions : entry.Pairs));
        session.StartRound(settings, answer);
        Assert.Equal(2, session.RoundNumber);
        Assert.Equal(0, session.Scores.Score);
        Assert.Equal(0, session.Scores.Completed);
        Assert.Empty(session.Answers);
        Assert.NotNull(session.Current);
        Assert.False(session.IsSolved);
    }

    [Fact]
    public void FourthMistakeEndsTheRoundAndRetryRestoresAllAttempts()
    {
        var settings = new AppSettings(Mode: TrainerMode.Testing);
        var session = new TrainingSession(new ExerciseGenerator(new Random(5)));
        var wrong = new RectangleShape(2, 2);
        session.EnsureExercise(settings, wrong);
        Assert.False(session.Check(wrong));
        Assert.True(session.Check(Solve(session.Current!, settings.GridSize)));
        session.Next(settings, wrong);
        Assert.False(session.Check(wrong));
        Assert.False(session.Check(wrong));
        Assert.False(session.IsFinished);
        Assert.False(session.Check(wrong));
        Assert.True(session.Failed);
        Assert.False(session.MayCheck);
        Assert.Equal(4, session.Scores.Incorrect);
        Assert.Equal(1, session.Scores.Completed);
        Assert.Equal(new MatchFigure(2, 2), session.Answers[1].Dimensions);
        Assert.Null(session.Check(Solve(session.Current!, settings.GridSize)));
        using var file = new TemporaryState();
        file.Store.Save(session.Capture(settings, GridRectangle.Centered(2, 2, settings.GridSize)));
        session.Restore(file.Store.Load());
        Assert.True(session.Failed);
        Assert.Equal(2, session.Answers.Count);
        session.StartRound(settings, wrong);
        Assert.Equal(1, session.RoundNumber);
        Assert.Empty(session.Answers);
        Assert.True(session.MayCheck);
        Assert.Equal(0, session.Scores.Incorrect);
    }

    [Theory]
    [InlineData(RectangleCorner.TopLeft, 1, 2, 1, 2, 5, 4)]
    [InlineData(RectangleCorner.TopRight, 8, 1, 2, 1, 6, 5)]
    [InlineData(RectangleCorner.BottomRight, 9, 8, 2, 3, 7, 5)]
    [InlineData(RectangleCorner.BottomLeft, 0, 7, 0, 3, 6, 4)]
    [InlineData(RectangleCorner.TopLeft, 20, 20, 5, 5, 1, 1)]
    [InlineData(RectangleCorner.BottomRight, 20, -8, 2, 3, 10, 1)]
    public void EachCornerResizesAgainstItsOppositeAndStaysInsideTheGrid(
        RectangleCorner corner, int x, int y, int left, int top, int width, int height)
    {
        var rectangle = new GridRectangle(2, 3, 4, 3);
        var resized = rectangle.ResizeCorner(corner, x, y, 12);
        Assert.Equal(new GridRectangle(left, top, width, height), resized);
        Assert.True(resized.Fits(12));
    }

    [Fact]
    public void JsonRoundTripResumesSettingsRectangleAndCurrentSeries()
    {
        var settings = new AppSettings(TrainerMode.Testing, AppTheme.Dark, Difficulty.Hard, 20, false);
        var rectangle = new GridRectangle(1, 3, 6, 4);
        var shape = new RectangleShape(rectangle.Width, rectangle.Height);
        var session = new TrainingSession(new ExerciseGenerator(new Random(13)));
        session.EnsureExercise(settings, shape);
        Assert.False(session.Check(shape));
        var answer = Solve(session.Current!, settings.GridSize);
        Assert.True(session.Check(answer));
        session.Next(settings, shape);
        Assert.False(session.Check(shape));
        var state = session.Capture(settings, rectangle);

        using var file = new TemporaryState();
        file.Store.Save(state);
        file.Store.Save(state);
        var loaded = file.Store.Load();
        var resumed = new TrainingSession(new ExerciseGenerator());
        resumed.Restore(loaded);
        Assert.Equal(settings, loaded.Settings);
        Assert.Equal(rectangle, loaded.Rectangle);
        Assert.Equal(session.Current, resumed.Current);
        Assert.Equal(1, resumed.Scores.Completed);
        Assert.Equal(2, resumed.Scores.Incorrect);
        Assert.Equal(5, resumed.Scores.Score);
        Assert.Equal(1, resumed.Scores.CurrentMistakes);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("{\"Version\":99}")]
    [InlineData("null")]
    public void InvalidOrUnsupportedStateIsRejected(string json)
    {
        using var file = new TemporaryState();
        File.WriteAllText(file.Path, json);
        var error = Record.Exception(() => file.Store.Load());
        Assert.True(error is InvalidDataException or System.Text.Json.JsonException);
    }

    [Fact]
    public void InvalidStateCannotOverwriteAValidSave()
    {
        var state = new TrainingSession(new ExerciseGenerator()).Capture(
            new AppSettings(), GridRectangle.Centered(6, 4, 12));
        using var file = new TemporaryState();
        file.Store.Save(state);
        Assert.Throws<InvalidDataException>(() => file.Store.Save(state with { Rectangle = new(0, 0, 13, 1) }));
        Assert.Equal(state.Rectangle, file.Store.Load().Rectangle);
    }

    [Fact]
    public void OlderSavesKeepPreferencesAndStartANewRound()
    {
        using var file = new TemporaryState();
        File.WriteAllText(file.Path, """
            {
                "Version": 1,
                "Settings": {
                    "Mode": "Testing",
                    "Theme": "Light",
                    "Difficulty": "Normal",
                    "GridSize": 12,
                    "DraggingEnabled": false
                },
                "Rectangle": { "Left": 0, "Top": 0, "Width": 6, "Height": 4 },
                "Exercise": { "Kind": "Area", "Target": 12 },
                "ExerciseSolved": false,
                "Score": { "MistakesBeforeEachSuccess": [0], "CurrentMistakes": 1 }
            }
            """);
        var state = file.Store.Load();
        Assert.Equal(TrainerMode.Testing, state.Settings.Mode);
        Assert.Equal(new Exercise(ExerciseKind.Perimeter, 16, ExerciseFormat.Square), state.Exercise);
        Assert.False(state.Settings.DragByPoints);
        var session = new TrainingSession(new ExerciseGenerator());
        session.Restore(state);
        Assert.Equal(0, session.Scores.Completed);
        Assert.True(session.Check(new RectangleShape(4, 4)));
    }

    private static RectangleShape Solve(Exercise exercise, int size)
    {
        for (int width = 1; width <= size; width++)
        for (int height = 1; height <= size; height++)
        {
            var shape = new RectangleShape(width, height);
            if (exercise.IsCorrect(shape)) return shape;
        }
        throw new InvalidOperationException("The generated exercise has no solution.");
    }

    private sealed class TemporaryState : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"GeometryTrainer-{Guid.NewGuid():N}.json");
        public JsonStateStore Store => new(Path);
        public void Dispose() => File.Delete(Path);
    }
}
