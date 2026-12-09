// Import the rectangle, exercise, and settings types used by the geometry trainer.
using GeometryTrainer.Core.Models;
// Import geometry calculations and the services that manage exercises or save state.
using GeometryTrainer.Core.Services;

// Put this file’s types in the GeometryTrainer.Tests namespace.
namespace GeometryTrainer.Tests;

// Collect the automated checks for training.
public sealed class TrainingTests
{
    // Tell xUnit to run this test separately for each set of inputs.
    [Theory]
    // Run the theory with `Difficulty.Easy`, `4`.
    [InlineData(Difficulty.Easy, 4)]
    // Run the theory with `Difficulty.Easy`, `24`.
    [InlineData(Difficulty.Easy, 24)]
    // Run the theory with `Difficulty.Normal`, `12`.
    [InlineData(Difficulty.Normal, 12)]
    // Run the theory with `Difficulty.Hard`, `4`.
    [InlineData(Difficulty.Hard, 4)]
    // Run the theory with `Difficulty.Hard`, `24`.
    [InlineData(Difficulty.Hard, 24)]
    // Verify that exercise targets fit the grid and do not match the current answer.
    public void ExerciseTargetsFitTheGridAndDoNotMatchTheCurrentAnswer(Difficulty difficulty, int size)
    {
        // Keep a new `ExerciseGenerator` in `generator`.
        var generator = new ExerciseGenerator(new Random(42));
        // Keep a new `AppSettings` using `difficulty`, `size` in `settings`.
        var settings = new AppSettings(Difficulty: difficulty, GridSize: size);
        // Keep a new `RectangleShape` using `3`, `3` in `current`.
        var current = new RectangleShape(3, 3);
        // Keep a new `HashSet<(ExerciseKind, ExerciseFormat)>` in `formats`.
        var formats = new HashSet<(ExerciseKind, ExerciseFormat)>();

        // Step through `i` while `i` is below `30`.
        for (int i = 0; i < 30; i++)
        {
            // Keep the result of calling `Create` with `settings`, `current`, `i` in `exercise`.
            var exercise = generator.Create(settings, current, i);
            // Add `(exercise.Kind, exercise.Format)` to `formats`.
            formats.Add((exercise.Kind, exercise.Format));
            // Verify that `IsAvailable` returns true.
            Assert.True(generator.IsAvailable(exercise, settings));
            // Verify that `exercise.IsCorrect(current)` is false.
            Assert.False(exercise.IsCorrect(current));
            // Run this branch if `exercise.Puzzle` matches `{ } puzzle`.
            if (exercise.Puzzle is { } puzzle)
            {
                // Check that the result of calling `Count` equals the expected `3`.
                Assert.Equal(3, puzzle.Options.Distinct().Count());
                // Verify that `puzzle.Options.SequenceEqual(puzzle.Figures.Select(figure => figure.Measure…` is false.
                Assert.False(puzzle.Options.SequenceEqual(puzzle.Figures.Select(figure => figure.Measure(exercise.Kind))));
            }
            // Run this branch when the earlier condition is false.
            else
            {
                // Verify that `IsCorrect` returns true.
                Assert.True(exercise.IsCorrect(Solve(exercise, size)));
            }
        }
        // Check that `formats.Count` equals the expected `6`.
        Assert.Equal(6, formats.Count);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that exercises accept alternative dimensions with the same measurement.
    public void ExercisesAcceptAlternativeDimensionsWithTheSameMeasurement()
    {
        // Keep a new `Exercise` using `ExerciseKind.Perimeter`, `16` in `perimeter`.
        var perimeter = new Exercise(ExerciseKind.Perimeter, 16);
        // Verify that `IsCorrect` returns true.
        Assert.True(perimeter.IsCorrect(new RectangleShape(3, 5)));
        // Verify that `IsCorrect` returns true.
        Assert.True(perimeter.IsCorrect(new RectangleShape(4, 4)));
        // Keep a new `Exercise` using `ExerciseKind.Area`, `12` in `area`.
        var area = new Exercise(ExerciseKind.Area, 12);
        // Verify that `IsCorrect` returns true.
        Assert.True(area.IsCorrect(new RectangleShape(3, 4)));
        // Verify that `IsCorrect` returns true.
        Assert.True(area.IsCorrect(new RectangleShape(2, 6)));
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that opening questions cover all three reference examples.
    public void OpeningQuestionsCoverAllThreeReferenceExamples()
    {
        // Keep a new `ExerciseGenerator` in `generator`.
        var generator = new ExerciseGenerator(new Random(7));
        // Keep a new `AppSettings` in `settings`.
        var settings = new AppSettings();
        // Keep a new `RectangleShape` using `2`, `2` in `startingShape`.
        var startingShape = new RectangleShape(2, 2);
        // Keep the result of calling `Create` with `settings`, `startingShape`, `0` in `first`.
        var first = generator.Create(settings, startingShape, 0);
        // Check that `first` equals the expected a new `Exercise` using `ExerciseKind.Perimeter`, `16`,
        // `ExerciseFormat.Square`.
        Assert.Equal(new Exercise(ExerciseKind.Perimeter, 16, ExerciseFormat.Square), first);
        // Check that the result of calling `Create` with `settings`, `new RectangleShape(4, 4)`, `0` equals the expected
        // `first`.
        Assert.Equal(first, generator.Create(settings, new RectangleShape(4, 4), 0));
        // Verify that `first.IsCorrect(new RectangleShape(3, 5))` is false.
        Assert.False(first.IsCorrect(new RectangleShape(3, 5)));
        // Verify that `IsCorrect` returns true.
        Assert.True(first.IsCorrect(new RectangleShape(4, 4)));

        // Check that the result of calling `Create` with `settings`, `startingShape`, `1` equals the expected a new
        // `Exercise` using `ExerciseKind.Area`, `12`.
        Assert.Equal(new Exercise(ExerciseKind.Area, 12), generator.Create(settings, startingShape, 1));
        // Keep the result of calling `Create` with `settings`, `startingShape`, `2` in `third`.
        var third = generator.Create(settings, startingShape, 2);
        // Check that `third.Format` equals the expected `ExerciseFormat.Matching`.
        Assert.Equal(ExerciseFormat.Matching, third.Format);
        // Check that `third.Puzzle!.Options` equals the expected `new long[] { 14, 16, 12 }`.
        Assert.Equal(new long[] { 14, 16, 12 }, third.Puzzle!.Options);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that matching can retry and resume with partial pairs.
    public void MatchingCanRetryAndResumeWithPartialPairs()
    {
        // Keep a new `AppSettings` using `TrainerMode.Testing` in `settings`.
        var settings = new AppSettings(Mode: TrainerMode.Testing);
        // Keep a new `ExerciseGenerator` in `generator`.
        var generator = new ExerciseGenerator(new Random(1));
        // Keep a new `TrainingSession` using `generator` in `session`.
        var session = new TrainingSession(generator);
        // Keep a new `RectangleShape` using `2`, `2` in `shape`.
        var shape = new RectangleShape(2, 2);
        // Call `EnsureExercise` with `settings`, `shape`.
        session.EnsureExercise(settings, shape);
        // Step through `i` while `i` is below `2`.
        for (int i = 0; i < 2; i++)
        {
            // Verify that `Check` returns true.
            Assert.True(session.Check(Solve(session.Current!, settings.GridSize)));
            // Call `Next` with `settings`, `shape`.
            session.Next(settings, shape);
        }
        // Call `AssignPair` with `0`, `12`.
        session.AssignPair(0, 12);
        // Call `AssignPair` with `1`, `12`.
        session.AssignPair(1, 12);
        // Verify that the result of calling `GetPair` with `0` is null.
        Assert.Null(session.GetPair(0));
        // Verify that `session.MayCheck` is false.
        Assert.False(session.MayCheck);

        // Use `file` for a new `TemporaryState` and dispose of it when the scope ends.
        using var file = new TemporaryState();
        // Call `Save` with `session.Capture(settings, GridRectangle.Centered(2, 2, settings.GridSize))`.
        file.Store.Save(session.Capture(settings, GridRectangle.Centered(2, 2, settings.GridSize)));
        // Set `session` to a new `TrainingSession` using `generator`.
        session = new TrainingSession(generator);
        // Call `Restore` with `file.Store.Load()`.
        session.Restore(file.Store.Load());
        // Check that the result of calling `GetPair` with `1` equals the expected `12`.
        Assert.Equal(12, session.GetPair(1));
        // Call `AssignPair` with `0`, `16`.
        session.AssignPair(0, 16);
        // Call `AssignPair` with `2`, `14`.
        session.AssignPair(2, 14);
        // Verify that `session.Check(new RectangleShape(2, 2))` is false.
        Assert.False(session.Check(new RectangleShape(2, 2)));
        // Check that `session.CorrectPairs` equals the expected `1`.
        Assert.Equal(1, session.CorrectPairs);

        // Call `AssignPair` with `0`, `12`.
        session.AssignPair(0, 12);
        // Call `AssignPair` with `1`, `16`.
        session.AssignPair(1, 16);
        // Verify that `Check` returns true.
        Assert.True(session.Check(new RectangleShape(2, 2)));
        // Check that `session.Scores.Score` equals the expected `25`.
        Assert.Equal(25, session.Scores.Score);
        // Check that `session.Scores.Completed` equals the expected `3`.
        Assert.Equal(3, session.Scores.Completed);
    }

    // Tell xUnit to run this test separately for each set of inputs.
    [Theory]
    // Run the theory with `RectangleSide.Left`, `-2`, `0`, `3`, `6`, `3`.
    [InlineData(RectangleSide.Left, -2, 0, 3, 6, 3)]
    // Run the theory with `RectangleSide.Top`, `9`, `2`, `5`, `4`, `1`.
    [InlineData(RectangleSide.Top, 9, 2, 5, 4, 1)]
    // Run the theory with `RectangleSide.Right`, `20`, `2`, `3`, `10`, `3`.
    [InlineData(RectangleSide.Right, 20, 2, 3, 10, 3)]
    // Run the theory with `RectangleSide.Bottom`, `8`, `2`, `3`, `4`, `5`.
    [InlineData(RectangleSide.Bottom, 8, 2, 3, 4, 5)]
    // Verify that side drag changes only the selected edge.
    public void SideDragChangesOnlyTheSelectedEdge(
        // Accept `side` as an input.
        RectangleSide side, int position, int left, int top, int width, int height)
    {
        // Keep a new `GridRectangle` in `rectangle`.
        var rectangle = new GridRectangle(2, 3, 4, 3);
        // Check that the result of calling `ResizeSide` with `side`, `position`, `12` equals the expected a new
        // `GridRectangle`.
        Assert.Equal(new GridRectangle(left, top, width, height), rectangle.ResizeSide(side, position, 12));
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that both drag modes keep square exercises square and inside the grid.
    public void BothDragModesKeepSquareExercisesSquareAndInsideTheGrid()
    {
        // Keep a new `GridRectangle` in `square`.
        var square = new GridRectangle(2, 6, 3, 3);
        // Check that the result of calling `ResizeSide` with `RectangleSide.Right`, `30`, `12` and the remaining inputs
        // equals the expected a new `GridRectangle`.
        Assert.Equal(new GridRectangle(2, 2, 10, 10), square.ResizeSide(RectangleSide.Right, 30, 12, true));
        // Check that the result of calling `ResizeCorner` with `RectangleCorner.BottomRight`, `30`, `30` and the remaining
        // inputs equals the expected a new `GridRectangle`.
        Assert.Equal(new GridRectangle(2, 6, 6, 6), square.ResizeCorner(RectangleCorner.BottomRight, 30, 30, 12, true));
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that check and next preserve attempts and prevent duplicate scoring.
    public void CheckAndNextPreserveAttemptsAndPreventDuplicateScoring()
    {
        // Keep a new `AppSettings` using `TrainerMode.Testing` in `settings`.
        var settings = new AppSettings(Mode: TrainerMode.Testing);
        // Keep a new `RectangleShape` using `6`, `4` in `shape`.
        var shape = new RectangleShape(6, 4);
        // Keep a new `TrainingSession` in `session`.
        var session = new TrainingSession(new ExerciseGenerator(new Random(3)));
        // Call `EnsureExercise` with `settings`, `shape`.
        session.EnsureExercise(settings, shape);
        // Keep `session.Current!` in `first`.
        var first = session.Current!;

        // Verify that `session.Check(shape)` is false.
        Assert.False(session.Check(shape));
        // Call `Next` with `settings`, `shape`.
        session.Next(settings, shape);
        // Call `Same` with `first`, `session.Current`.
        Assert.Same(first, session.Current);
        // Check that `session.Scores.Incorrect` equals the expected `1`.
        Assert.Equal(1, session.Scores.Incorrect);
        // Check that `session.Scores.Score` equals the expected `0`.
        Assert.Equal(0, session.Scores.Score);

        // Keep the result of calling `Solve` with `first`, `settings.GridSize` in `answer`.
        var answer = Solve(first, settings.GridSize);
        // Verify that `Check` returns true.
        Assert.True(session.Check(answer));
        // Verify that the result of calling `Check` with `answer` is null.
        Assert.Null(session.Check(answer));
        // Check that `session.Scores.Completed` equals the expected `1`.
        Assert.Equal(1, session.Scores.Completed);
        // Check that `session.Scores.Correct` equals the expected `1`.
        Assert.Equal(1, session.Scores.Correct);
        // Check that `session.Scores.Incorrect` equals the expected `1`.
        Assert.Equal(1, session.Scores.Incorrect);
        // Check that `session.Scores.Score` equals the expected `5`.
        Assert.Equal(5, session.Scores.Score);

        // Call `Next` with `settings`, `answer`.
        session.Next(settings, answer);
        // Verify that `session.IsSolved` is false.
        Assert.False(session.IsSolved);
        // Call `NotEqual` with `first.Kind`, `session.Current!.Kind`.
        Assert.NotEqual(first.Kind, session.Current!.Kind);
        // Verify that `Check` returns true.
        Assert.True(session.Check(Solve(session.Current, settings.GridSize)));
        // Check that `session.Scores.Score` equals the expected `15`.
        Assert.Equal(15, session.Scores.Score);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that a full series can be reviewed before starting a fresh series.
    public void AFullSeriesCanBeReviewedBeforeStartingAFreshSeries()
    {
        // Keep a new `AppSettings` using `TrainerMode.Testing` in `settings`.
        var settings = new AppSettings(Mode: TrainerMode.Testing);
        // Keep a new `TrainingSession` in `session`.
        var session = new TrainingSession(new ExerciseGenerator(new Random(7)));
        // Keep a new `RectangleShape` using `6`, `4` in `answer`.
        var answer = new RectangleShape(6, 4);
        // Call `EnsureExercise` with `settings`, `answer`.
        session.EnsureExercise(settings, answer);
        // Step through `i` while `i` is below `ScoreManager.SeriesLength`.
        for (int i = 0; i < ScoreManager.SeriesLength; i++)
        {
            // Run this branch if `i` is greater than `0`.
            if (i > 0) session.Next(settings, answer);
            // Run this branch if `session.Current!.Puzzle` matches `{ } puzzle`.
            if (session.Current!.Puzzle is { } puzzle)
            {
                // Step through `figure` while `figure` is below `puzzle.Figures.Length`.
                for (int figure = 0; figure < puzzle.Figures.Length; figure++)
                    // Call `AssignPair` with `figure`, `puzzle.Figures[figure].Measure(session.Current.Kind)`.
                    session.AssignPair(figure, puzzle.Figures[figure].Measure(session.Current.Kind));
            }
            // Run this branch when the earlier condition is false.
            else
            {
                // Set `answer` to the result of calling `Solve` with `session.Current`, `settings.GridSize`.
                answer = Solve(session.Current, settings.GridSize);
            }
            // Verify that `Check` returns true.
            Assert.True(session.Check(answer));
        }
        // Check that `session.Scores.Completed` equals the expected `10`.
        Assert.Equal(10, session.Scores.Completed);
        // Check that `session.Scores.Score` equals the expected `100`.
        Assert.Equal(100, session.Scores.Score);
        // Verify that `session.Passed` is true.
        Assert.True(session.Passed);
        // Verify that `session.Failed` is false.
        Assert.False(session.Failed);
        // Check that `session.Answers.Count` equals the expected `10`.
        Assert.Equal(10, session.Answers.Count);
        // Verify that the result of calling `Check` with `answer` is null.
        Assert.Null(session.Check(answer));
        // Call `Next` with `settings`, `answer`.
        session.Next(settings, answer);
        // Verify that `session.Passed` is true.
        Assert.True(session.Passed);
        // Use `file` for a new `TemporaryState` and dispose of it when the scope ends.
        using var file = new TemporaryState();
        // Call `Save` with `session.Capture(settings, GridRectangle.Centered(answer.Width, answer.Heigh…`.
        file.Store.Save(session.Capture(settings, GridRectangle.Centered(answer.Width, answer.Height, settings.GridSize)));
        // Call `Restore` with `file.Store.Load()`.
        session.Restore(file.Store.Load());
        // Verify that `session.Passed` is true.
        Assert.True(session.Passed);
        // Apply the assertion to each item in `session.Answers`.
        Assert.All(session.Answers, entry => Assert.NotNull(entry.Pairs is null ? (object?)entry.Dimensions : entry.Pairs));
        // Call `StartRound` with `settings`, `answer`.
        session.StartRound(settings, answer);
        // Check that `session.RoundNumber` equals the expected `2`.
        Assert.Equal(2, session.RoundNumber);
        // Check that `session.Scores.Score` equals the expected `0`.
        Assert.Equal(0, session.Scores.Score);
        // Check that `session.Scores.Completed` equals the expected `0`.
        Assert.Equal(0, session.Scores.Completed);
        // Verify that `session.Answers` has no entries.
        Assert.Empty(session.Answers);
        // Require a value for `session.Current`.
        Assert.NotNull(session.Current);
        // Verify that `session.IsSolved` is false.
        Assert.False(session.IsSolved);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that fourth mistake ends the round and retry restores all attempts.
    public void FourthMistakeEndsTheRoundAndRetryRestoresAllAttempts()
    {
        // Keep a new `AppSettings` using `TrainerMode.Testing` in `settings`.
        var settings = new AppSettings(Mode: TrainerMode.Testing);
        // Keep a new `TrainingSession` in `session`.
        var session = new TrainingSession(new ExerciseGenerator(new Random(5)));
        // Keep a new `RectangleShape` using `2`, `2` in `wrong`.
        var wrong = new RectangleShape(2, 2);
        // Call `EnsureExercise` with `settings`, `wrong`.
        session.EnsureExercise(settings, wrong);
        // Verify that `session.Check(wrong)` is false.
        Assert.False(session.Check(wrong));
        // Verify that `Check` returns true.
        Assert.True(session.Check(Solve(session.Current!, settings.GridSize)));
        // Call `Next` with `settings`, `wrong`.
        session.Next(settings, wrong);
        // Verify that `session.Check(wrong)` is false.
        Assert.False(session.Check(wrong));
        // Verify that `session.Check(wrong)` is false.
        Assert.False(session.Check(wrong));
        // Verify that `session.IsFinished` is false.
        Assert.False(session.IsFinished);
        // Verify that `session.Check(wrong)` is false.
        Assert.False(session.Check(wrong));
        // Verify that `session.Failed` is true.
        Assert.True(session.Failed);
        // Verify that `session.MayCheck` is false.
        Assert.False(session.MayCheck);
        // Check that `session.Scores.Incorrect` equals the expected `4`.
        Assert.Equal(4, session.Scores.Incorrect);
        // Check that `session.Scores.Completed` equals the expected `1`.
        Assert.Equal(1, session.Scores.Completed);
        // Check that `session.Answers[1].Dimensions` equals the expected a new `MatchFigure` using `2`, `2`.
        Assert.Equal(new MatchFigure(2, 2), session.Answers[1].Dimensions);
        // Verify that the result of calling `Check` with `Solve(session.Current!, settings.GridSize)` is null.
        Assert.Null(session.Check(Solve(session.Current!, settings.GridSize)));
        // Use `file` for a new `TemporaryState` and dispose of it when the scope ends.
        using var file = new TemporaryState();
        // Call `Save` with `session.Capture(settings, GridRectangle.Centered(2, 2, settings.GridSize))`.
        file.Store.Save(session.Capture(settings, GridRectangle.Centered(2, 2, settings.GridSize)));
        // Call `Restore` with `file.Store.Load()`.
        session.Restore(file.Store.Load());
        // Verify that `session.Failed` is true.
        Assert.True(session.Failed);
        // Check that `session.Answers.Count` equals the expected `2`.
        Assert.Equal(2, session.Answers.Count);
        // Call `StartRound` with `settings`, `wrong`.
        session.StartRound(settings, wrong);
        // Check that `session.RoundNumber` equals the expected `1`.
        Assert.Equal(1, session.RoundNumber);
        // Verify that `session.Answers` has no entries.
        Assert.Empty(session.Answers);
        // Verify that `session.MayCheck` is true.
        Assert.True(session.MayCheck);
        // Check that `session.Scores.Incorrect` equals the expected `0`.
        Assert.Equal(0, session.Scores.Incorrect);
    }

    // Tell xUnit to run this test separately for each set of inputs.
    [Theory]
    // Run the theory with `RectangleCorner.TopLeft`, `1`, `2`, `1`, `2`, `5`, `4`.
    [InlineData(RectangleCorner.TopLeft, 1, 2, 1, 2, 5, 4)]
    // Run the theory with `RectangleCorner.TopRight`, `8`, `1`, `2`, `1`, `6`, `5`.
    [InlineData(RectangleCorner.TopRight, 8, 1, 2, 1, 6, 5)]
    // Run the theory with `RectangleCorner.BottomRight`, `9`, `8`, `2`, `3`, `7`, `5`.
    [InlineData(RectangleCorner.BottomRight, 9, 8, 2, 3, 7, 5)]
    // Run the theory with `RectangleCorner.BottomLeft`, `0`, `7`, `0`, `3`, `6`, `4`.
    [InlineData(RectangleCorner.BottomLeft, 0, 7, 0, 3, 6, 4)]
    // Run the theory with `RectangleCorner.TopLeft`, `20`, `20`, `5`, `5`, `1`, `1`.
    [InlineData(RectangleCorner.TopLeft, 20, 20, 5, 5, 1, 1)]
    // Run the theory with `RectangleCorner.BottomRight`, `20`, `-8`, `2`, `3`, `10`, `1`.
    [InlineData(RectangleCorner.BottomRight, 20, -8, 2, 3, 10, 1)]
    // Verify that each corner resizes against its opposite and stays inside the grid.
    public void EachCornerResizesAgainstItsOppositeAndStaysInsideTheGrid(
        // Accept `corner` as an input.
        RectangleCorner corner, int x, int y, int left, int top, int width, int height)
    {
        // Keep a new `GridRectangle` in `rectangle`.
        var rectangle = new GridRectangle(2, 3, 4, 3);
        // Keep the result of calling `ResizeCorner` with `corner`, `x`, `y` and the remaining inputs in `resized`.
        var resized = rectangle.ResizeCorner(corner, x, y, 12);
        // Check that `resized` equals the expected a new `GridRectangle`.
        Assert.Equal(new GridRectangle(left, top, width, height), resized);
        // Verify that `Fits` returns true.
        Assert.True(resized.Fits(12));
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that json round trip resumes settings rectangle and current series.
    public void JsonRoundTripResumesSettingsRectangleAndCurrentSeries()
    {
        // Keep a new `AppSettings` in `settings`.
        var settings = new AppSettings(TrainerMode.Testing, AppTheme.Dark, Difficulty.Hard, 20, false);
        // Keep a new `GridRectangle` in `rectangle`.
        var rectangle = new GridRectangle(1, 3, 6, 4);
        // Keep a new `RectangleShape` using `rectangle.Width`, `rectangle.Height` in `shape`.
        var shape = new RectangleShape(rectangle.Width, rectangle.Height);
        // Keep a new `TrainingSession` in `session`.
        var session = new TrainingSession(new ExerciseGenerator(new Random(13)));
        // Call `EnsureExercise` with `settings`, `shape`.
        session.EnsureExercise(settings, shape);
        // Verify that `session.Check(shape)` is false.
        Assert.False(session.Check(shape));
        // Keep the result of calling `Solve` with `session.Current!`, `settings.GridSize` in `answer`.
        var answer = Solve(session.Current!, settings.GridSize);
        // Verify that `Check` returns true.
        Assert.True(session.Check(answer));
        // Call `Next` with `settings`, `shape`.
        session.Next(settings, shape);
        // Verify that `session.Check(shape)` is false.
        Assert.False(session.Check(shape));
        // Keep the result of calling `Capture` with `settings`, `rectangle` in `state`.
        var state = session.Capture(settings, rectangle);

        // Use `file` for a new `TemporaryState` and dispose of it when the scope ends.
        using var file = new TemporaryState();
        // Call `Save` with `state`.
        file.Store.Save(state);
        // Call `Save` with `state`.
        file.Store.Save(state);
        // Keep the result of calling `Load` in `loaded`.
        var loaded = file.Store.Load();
        // Keep a new `TrainingSession` in `resumed`.
        var resumed = new TrainingSession(new ExerciseGenerator());
        // Call `Restore` with `loaded`.
        resumed.Restore(loaded);
        // Check that `loaded.Settings` equals the expected `settings`.
        Assert.Equal(settings, loaded.Settings);
        // Check that `loaded.Rectangle` equals the expected `rectangle`.
        Assert.Equal(rectangle, loaded.Rectangle);
        // Check that `resumed.Current` equals the expected `session.Current`.
        Assert.Equal(session.Current, resumed.Current);
        // Check that `resumed.Scores.Completed` equals the expected `1`.
        Assert.Equal(1, resumed.Scores.Completed);
        // Check that `resumed.Scores.Incorrect` equals the expected `2`.
        Assert.Equal(2, resumed.Scores.Incorrect);
        // Check that `resumed.Scores.Score` equals the expected `5`.
        Assert.Equal(5, resumed.Scores.Score);
        // Check that `resumed.Scores.CurrentMistakes` equals the expected `1`.
        Assert.Equal(1, resumed.Scores.CurrentMistakes);
    }

    // Tell xUnit to run this test separately for each set of inputs.
    [Theory]
    // Run the theory with `"{"`.
    [InlineData("{")]
    // Run the theory with `"{}"`.
    [InlineData("{}")]
    // Run the theory with `"{\"Version\":99}"`.
    [InlineData("{\"Version\":99}")]
    // Run the theory with `"null"`.
    [InlineData("null")]
    // Verify that invalid or unsupported state is rejected.
    public void InvalidOrUnsupportedStateIsRejected(string json)
    {
        // Use `file` for a new `TemporaryState` and dispose of it when the scope ends.
        using var file = new TemporaryState();
        // Call `WriteAllText` with `file.Path`, `json`.
        File.WriteAllText(file.Path, json);
        // Keep the result of calling `Exception` with a callback in `error`.
        var error = Record.Exception(() => file.Store.Load());
        // Verify that `error` matches `InvalidDataException or System.Text.Json.JsonException`.
        Assert.True(error is InvalidDataException or System.Text.Json.JsonException);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that invalid state cannot overwrite a valid save.
    public void InvalidStateCannotOverwriteAValidSave()
    {
        // Keep the result of calling `Capture` with `new AppSettings()`, `GridRectangle.Centered(6, 4, 12)` in `state`.
        var state = new TrainingSession(new ExerciseGenerator()).Capture(
            // Supply a new `AppSettings` as part of the surrounding call or data.
            new AppSettings(), GridRectangle.Centered(6, 4, 12));
        // Use `file` for a new `TemporaryState` and dispose of it when the scope ends.
        using var file = new TemporaryState();
        // Call `Save` with `state`.
        file.Store.Save(state);
        // Verify that the callback throws the expected exception.
        Assert.Throws<InvalidDataException>(() => file.Store.Save(state with { Rectangle = new(0, 0, 13, 1) }));
        // Check that `file.Store.Load().Rectangle` equals the expected `state.Rectangle`.
        Assert.Equal(state.Rectangle, file.Store.Load().Rectangle);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that older saves keep preferences and start a new round.
    public void OlderSavesKeepPreferencesAndStartANewRound()
    {
        // Use `file` for a new `TemporaryState` and dispose of it when the scope ends.
        using var file = new TemporaryState();
        // Call `WriteAllText` with `file.Path`,
        // `""" { "Version": 1, "Settings": { "Mode": "Testing", "Theme": "Light", "Dif…`.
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
        // Keep the result of calling `Load` in `state`.
        var state = file.Store.Load();
        // Check that `state.Settings.Mode` equals the expected `TrainerMode.Testing`.
        Assert.Equal(TrainerMode.Testing, state.Settings.Mode);
        // Check that `state.Exercise` equals the expected a new `Exercise` using `ExerciseKind.Perimeter`, `16`,
        // `ExerciseFormat.Square`.
        Assert.Equal(new Exercise(ExerciseKind.Perimeter, 16, ExerciseFormat.Square), state.Exercise);
        // Verify that `state.Settings.DragByPoints` is false.
        Assert.False(state.Settings.DragByPoints);
        // Keep a new `TrainingSession` in `session`.
        var session = new TrainingSession(new ExerciseGenerator());
        // Call `Restore` with `state`.
        session.Restore(state);
        // Check that `session.Scores.Completed` equals the expected `0`.
        Assert.Equal(0, session.Scores.Completed);
        // Verify that `Check` returns true.
        Assert.True(session.Check(new RectangleShape(4, 4)));
    }

    // Verify that solve.
    private static RectangleShape Solve(Exercise exercise, int size)
    {
        // Step through `width` while `width` is at most `size`.
        for (int width = 1; width <= size; width++)
        // Step through `height` while `height` is at most `size`.
        for (int height = 1; height <= size; height++)
        {
            // Keep a new `RectangleShape` using `width`, `height` in `shape`.
            var shape = new RectangleShape(width, height);
            // If `IsCorrect` returns true, return `shape`.
            if (exercise.IsCorrect(shape)) return shape;
        }
        // Signal the problem by throwing a new `InvalidOperationException` using
        // `"The generated exercise has no solution."`.
        throw new InvalidOperationException("The generated exercise has no solution.");
    }

    // Collect the automated checks for temporary state.
    private sealed class TemporaryState : IDisposable
    {
        // Start `Path` with the result of calling `Combine` with `System.IO.Path.GetTempPath()`,
        // `$"GeometryTrainer-{Guid.NewGuid():N}.json"`.
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"GeometryTrainer-{Guid.NewGuid():N}.json");
        // Expose a new value of the expected type using `Path` through `Store`.
        public JsonStateStore Store => new(Path);
        // Verify that dispose.
        public void Dispose() => File.Delete(Path);
    }
}
