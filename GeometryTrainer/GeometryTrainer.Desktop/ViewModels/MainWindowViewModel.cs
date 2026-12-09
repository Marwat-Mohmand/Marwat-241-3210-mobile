// Import the JSON serializer or JSON error types used by the app.
using System.Text.Json;
// Import ICommand so interface controls can call view-model actions.
using System.Windows.Input;
// Import theme variants and styling types for the interface.
using Avalonia.Styling;
// Import the report writer and its question data type.
using GeometryTrainer.Desktop.Reports;
// Import the rectangle, exercise, and settings types used by the geometry trainer.
using GeometryTrainer.Core.Models;
// Import geometry calculations and the services that manage exercises or save state.
using GeometryTrainer.Core.Services;

// Put this file’s types in the GeometryTrainer.Desktop.ViewModels namespace.
namespace GeometryTrainer.Desktop.ViewModels;

// Connect the geometry model and quiz session to the properties and commands used in XAML.
public sealed class MainWindowViewModel : ViewModelBase
{
    // Start with a six-by-four rectangle that can raise change events.
    private readonly RectangleShape rectangle = new(6, 4);
    // Keep a new value of the expected type in `generator` for this class to reuse.
    private readonly ExerciseGenerator generator = new();
    // Keep track of session between method calls.
    private readonly TrainingSession session;
    // Keep track of store between method calls.
    private readonly JsonStateStore store;
    // Keep a new value of the expected type in `settings` for this class to reuse.
    private AppSettings settings = new();
    // Keep the active rectangle’s position and size in grid cells.
    private GridRectangle gridRectangle = GridRectangle.Centered(6, 4, 12);
    // Remember the shape and position to restore in learning mode.
    private GridRectangle learningRectangle = GridRectangle.Centered(6, 4, 12);
    // Remember the quiz rectangle when the student switches modes.
    private GridRectangle? testingRectangle;
    // Keep a new value of the expected type using `ExerciseKind.Area`, `24` in `example` for this class to reuse.
    private Exercise example = new(ExerciseKind.Area, 24);
    // Keep a new value of the expected type using `6`, `4` in `exampleSolution` for this class to reuse.
    private MatchFigure exampleSolution = new(6, 4);
    // Keep track of example index between method calls.
    private int exampleIndex;
    // Keep track of displayed puzzle between method calls.
    private MatchingPuzzle? displayedPuzzle;
    // Use -1 to mean no matching figure is currently selected.
    private int selectedFigure = -1;
    // Remember the result of the last matching check for feedback.
    private int? lastCorrectPairs;
    // Keep track of dialog between method calls.
    private string? dialog;
    // Keep an empty string in `stateMessage` for this class to reuse.
    private string stateMessage = "";
    // Prevent a control refresh from being treated as a new student edit.
    private bool updatingState;

    // Set up a new `MainWindowViewModel` instance and connect its starting values or handlers.
    public MainWindowViewModel(JsonStateStore? store = null)
    {
        // Set `session` to a new `TrainingSession` using `generator`.
        session = new TrainingSession(generator);
        // Set `this.store` to `store`, falling back to a new `JsonStateStore` if it is null.
        this.store = store ?? new JsonStateStore(Path.Combine(
            // Call `GetFolderPath` with `Environment.SpecialFolder.LocalApplicationData`.
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            // Supply this text to the surrounding call or data entry.
            "GeometryTrainer", "state.json"));
        // Register a callback for `rectangle.Changed` that runs when the event is raised.
        rectangle.Changed += (_, _) => NotifyRectangle();
        // Set `ResetCommand` to a new `RelayCommand` using `ResetExerciseRectangle`.
        ResetCommand = new RelayCommand(ResetExerciseRectangle);
        // Set `ShowExampleCommand` to a new `RelayCommand` using `ShowExample`.
        ShowExampleCommand = new RelayCommand(ShowExample);
        // Set `NextExampleCommand` to a new `RelayCommand` using `NextExample`.
        NextExampleCommand = new RelayCommand(NextExample);
        // Set `DragPointsCommand` to a new `RelayCommand`.
        DragPointsCommand = new RelayCommand(() => SetDragMode(true));
        // Set `DragSidesCommand` to a new `RelayCommand`.
        DragSidesCommand = new RelayCommand(() => SetDragMode(false));
        // Set `ClearPairsCommand` to a new `RelayCommand` using `ClearPairs`.
        ClearPairsCommand = new RelayCommand(ClearPairs);
        // Set `ShowHelpCommand` to a new `RelayCommand`.
        ShowHelpCommand = new RelayCommand(() => OpenDialog("help"));
        // Set `CloseHelpCommand` to a new `RelayCommand` using `CloseDialog`.
        CloseHelpCommand = new RelayCommand(CloseDialog);
        // Set `ShowLearningCommand` to a new `RelayCommand`.
        ShowLearningCommand = new RelayCommand(() => SelectMode(TrainerMode.Learning));
        // Set `ShowTestingCommand` to a new `RelayCommand`.
        ShowTestingCommand = new RelayCommand(() => SelectMode(TrainerMode.Testing));
        // Set `SettingsCommand` to a new `RelayCommand` using `OpenSettings`.
        SettingsCommand = new RelayCommand(OpenSettings);
        // Set `ApplySettingsCommand` to a new `RelayCommand` using `ApplySettings`.
        ApplySettingsCommand = new RelayCommand(ApplySettings);
        // Set `SaveCommand` to a new `RelayCommand` using `Save`.
        SaveCommand = new RelayCommand(Save);
        // Set `LoadCommand` to a new `RelayCommand` using `Load`.
        LoadCommand = new RelayCommand(Load);
        // Run this branch if `this.store.Exists` is true.
        if (this.store.Exists) Load();
    }

    // NumericUpDown and Slider both bind to the same two properties.
    public int RectangleWidth
    {
        // Read the actual width from the geometry model.
        get => rectangle.Width;
        // Apply a student edit unless the view model is already syncing controls. A square updates both sides together.
        set { if (!updatingState) SetDimensions(value, IsSquareTask ? value : rectangle.Height); }
    }

    // Give other code access to `RectangleHeight` through this property.
    public int RectangleHeight
    {
        // Read the actual height from the geometry model.
        get => rectangle.Height;
        // Apply a student edit unless the view model is already syncing controls. A square updates both sides together.
        set { if (!updatingState) SetDimensions(IsSquareTask ? value : rectangle.Width, value); }
    }

    // Expose the result of calling `CalculatePerimeter` with `rectangle` through `Perimeter`.
    public long Perimeter => GeometryCalculator.CalculatePerimeter(rectangle);
    // Expose the result of calling `CalculateArea` with `rectangle` through `Area`.
    public long Area => GeometryCalculator.CalculateArea(rectangle);
    // Expose formatted text using `RectangleWidth`, `RectangleHeight` through `DimensionsText`.
    public string DimensionsText => $"{RectangleWidth} × {RectangleHeight}";
    // Expose formatted text using `RectangleWidth`, `RectangleHeight`, `Perimeter` through `PerimeterCalculation`.
    public string PerimeterCalculation => $"2 × ({RectangleWidth} + {RectangleHeight}) = {Perimeter}";
    // Expose formatted text using `RectangleWidth`, `RectangleHeight`, `Area` through `AreaCalculation`.
    public string AreaCalculation => $"{RectangleWidth} × {RectangleHeight} = {Area}";
    // Expose formatted text using `Area` through `CellCountText`.
    public string CellCountText => $"Внутри фигуры — {Area} ед.²";
    // Expose formatted text using `GridSize`, `GridSize` through `GridSizeText`.
    public string GridSizeText => $"Сетка {GridSize} × {GridSize}";
    // Expose `settings.GridSize` through `GridSize`.
    public int GridSize => settings.GridSize;
    // Expose the rectangle the grid should draw.
    public GridRectangle GridSelection => gridRectangle;
    // Expose `settings.Mode == TrainerMode.Learning` through `IsLearning`.
    public bool IsLearning => settings.Mode == TrainerMode.Learning;
    // Expose the opposite of `IsLearning` through `IsTesting`.
    public bool IsTesting => !IsLearning;
    // Expose `settings.Theme == AppTheme.Dark` through `IsDarkTheme`.
    public bool IsDarkTheme => settings.Theme == AppTheme.Dark;
    // Map the trainer’s theme choice to Avalonia’s light or dark variant.
    public ThemeVariant RequestedTheme => IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
    // Expose `dialog == "help"` through `IsHelpOpen`.
    public bool IsHelpOpen => dialog == "help";
    // Expose `dialog == "settings"` through `IsSettingsOpen`.
    public bool IsSettingsOpen => dialog == "settings";
    // Expose `dialog is not null` through `IsDialogOpen`.
    public bool IsDialogOpen => dialog is not null;
    // Allow input while no dialog or report save is active.
    public bool CanInteract => !IsDialogOpen && !IsSavingReport;
    // Expose `IsTesting && session.Current?.Format == ExerciseFormat.Matching` through `IsMatching`.
    public bool IsMatching => IsTesting && session.Current?.Format == ExerciseFormat.Matching;
    // Expose the opposite of `IsMatching` through `ShowsGrid`.
    public bool ShowsGrid => !IsMatching;
    // Expose `(IsLearning ? example : session.Current)?.Format == ExerciseFormat.Square` through `IsSquareTask`.
    public bool IsSquareTask => (IsLearning ? example : session.Current)?.Format == ExerciseFormat.Square;
    // Expose the opposite of `IsSquareTask` through `ShowsHeightInput`.
    public bool ShowsHeightInput => !IsSquareTask;
    // Expose `IsLearning && ShowsHeightInput` through `ShowsLearningHeightSlider`.
    public bool ShowsLearningHeightSlider => IsLearning && ShowsHeightInput;
    // Expose `"Сторона квадрата"` or `"Ширина"` based on the condition through `WidthLabel`.
    public string WidthLabel => IsSquareTask ? "Сторона квадрата" : "Ширина";
    // Expose `"Квадрат"` or `"Фигура"` based on the condition through `GridTitle`.
    public string GridTitle => IsSquareTask ? "Квадрат" : "Фигура";
    // Expose `ShowsGrid && (IsLearning || (!session.IsSolved && !session.IsFinished))` through `CanEditRectangle`.
    public bool CanEditRectangle => ShowsGrid && (IsLearning || (!session.IsSolved && !session.IsFinished));
    // Enable checking when the quiz session accepts a submission.
    public bool CanCheck => IsTesting && session.MayCheck;
    // Allow the student to advance after a correct answer while the round is still active.
    public bool CanGoNext => IsTesting && session.IsSolved && !session.IsFinished;
    // Show the results once the current quiz round is finished.
    public bool ShowsRoundResult => IsTesting && session.IsFinished;
    // Expose the opposite of `ShowsRoundResult` through `ShowsActivities`.
    public bool ShowsActivities => !ShowsRoundResult;
    // Expose `IsTesting && session.Passed` through `RoundPassed`.
    public bool RoundPassed => IsTesting && session.Passed;
    // Expose `CanCheck || CanGoNext || ShowsRoundResult` through `CanUseQuizAction`.
    public bool CanUseQuizAction => CanCheck || CanGoNext || ShowsRoundResult;
    // Expose `"Следующие 10 вопросов"` or `"Попробовать снова"` based on the condition or `"Далее"` or `"Проверить"` based
    // on the condition based on the condition through `QuizActionLabel`.
    public string QuizActionLabel => ShowsRoundResult ? RoundPassed ? "Следующие 10 вопросов" : "Попробовать снова"
        // Use `"Далее"` or `"Проверить"` based on the condition when the condition is false.
        : CanGoNext ? "Далее" : "Проверить";
    // Expose formatted text using `session.RoundNumber`, `Completed`, `SeriesLength` or formatted text using
    // `Math.Clamp(Completed + (CanGoNext ? 0 : 1), 1, SeriesLength)`, `SeriesLength` based on the condition through
    // `QuizQuestion`.
    public string QuizQuestion => ShowsRoundResult
        // Use formatted text using `session.RoundNumber`, `Completed`, `SeriesLength` when the condition is true.
        ? $"Раунд {session.RoundNumber} · Решено {Completed} из {SeriesLength}"
        // Use formatted text using `Math.Clamp(Completed + (CanGoNext ? 0 : 1), 1, SeriesLength)`, `SeriesLength` when the
        // condition is false.
        : $"Вопрос {Math.Clamp(Completed + (CanGoNext ? 0 : 1), 1, SeriesLength)} из {SeriesLength}";
    // Expose the value chosen for `session.Current?.Format` through `QuizTitle`.
    public string QuizTitle => session.Current?.Format switch
    {
        // For `ExerciseFormat.Matching`, use `"Найди пары"`.
        ExerciseFormat.Matching => "Найди пары",
        // For `ExerciseFormat.Square`, use `"Измени размеры квадрата"`.
        ExerciseFormat.Square when session.Current?.Kind == ExerciseKind.Perimeter => "Измени размеры квадрата",
        // For `ExerciseFormat.Square`, use `"Построй квадрат"`.
        ExerciseFormat.Square => "Построй квадрат",
        // For the remaining cases, use `"Построй прямоугольник"`.
        _ => "Построй прямоугольник"
    };
    // Expose the value chosen for `(IsMatching, session.Current?.Kind)` through `QuizInstruction`.
    public string QuizInstruction => (IsMatching, session.Current?.Kind) switch
    {
        // For `(true, ExerciseKind.Area)`, use `"Сопоставь каждую фигуру с её площадью."`.
        (true, ExerciseKind.Area) => "Сопоставь каждую фигуру с её площадью.",
        // For `(true, _)`, use `"Сопоставь каждую фигуру с её периметром."`.
        (true, _) => "Сопоставь каждую фигуру с её периметром.",
        // For `(false, ExerciseKind.Area)`, use `"Площадь фигуры должна быть равна указанному числу."`.
        (false, ExerciseKind.Area) => "Площадь фигуры должна быть равна указанному числу.",
        // For the remaining cases, use `"Периметр фигуры должен быть равен указанному числу."`.
        _ => "Периметр фигуры должен быть равен указанному числу."
    };
    // Expose `session.Current?.Target.ToString()`, falling back to an empty string if it is null through `QuizTarget`.
    public string QuizTarget => session.Current?.Target.ToString() ?? "";
    // Expose `"Целевая площадь"` or `"Целевой периметр"` based on the condition through `QuizTargetLabel`.
    public string QuizTargetLabel => session.Current?.Kind == ExerciseKind.Area ? "Целевая площадь" : "Целевой периметр";
    // Expose `"кв. ед."` or `"ед. длины"` based on the condition through `QuizTargetUnit`.
    public string QuizTargetUnit => session.Current?.Kind == ExerciseKind.Area ? "кв. ед." : "ед. длины";
    // Expose `ScoreManager.MistakeLimit` minus `(int)Incorrect` through `MistakesLeft`.
    public int MistakesLeft => ScoreManager.MistakeLimit - (int)Incorrect;
    // Expose `(double)MistakesLeft` divided by `ScoreManager.MistakeLimit` through `HeartOpacity`.
    public double HeartOpacity => (double)MistakesLeft / ScoreManager.MistakeLimit;
    // Expose formatted text using `MistakesLeft`, `ScoreManager.MistakeLimit` through `MistakesLeftText`.
    public string MistakesLeftText => $"{MistakesLeft} из {ScoreManager.MistakeLimit}";
    // Expose formatted text using `MistakesLeftText` through `MistakesLeftHint`.
    public string MistakesLeftHint => $"Запас попыток: {MistakesLeftText}";
    // Expose `"Поздравляем! Тест пройден!"` or `"Попытки закончились"` based on the condition through `RoundTitle`.
    public string RoundTitle => RoundPassed ? "Поздравляем! Тест пройден!" : "Попытки закончились";
    // Expose `"Ты решил все 10 задач. Сохрани ответы или переходи к следующим десяти вопр…` or formatted text using
    // `Completed`, `SeriesLength` based on the condition through `RoundDescription`.
    public string RoundDescription => RoundPassed
        // Use `"Ты решил все 10 задач. Сохрани ответы или переходи к следующим десяти вопр…` when the condition is true.
        ? "Ты решил все 10 задач. Сохрани ответы или переходи к следующим десяти вопросам."
        // Use formatted text using `Completed`, `SeriesLength` when the condition is false.
        : $"Решено задач: {Completed} из {SeriesLength}. В отчёт попадут решённые задачи и твои ответы.";
    // Expose `!ShowsRoundResult && !CanGoNext && (IsMatching ? lastCorrectPairs.HasValue …` through `HasQuizError`.
    public bool HasQuizError => !ShowsRoundResult && !CanGoNext &&
        // Use `lastCorrectPairs.HasValue` or `session.Scores.CurrentMistakes > 0` based on the condition.
        (IsMatching ? lastCorrectPairs.HasValue : session.Scores.CurrentMistakes > 0);
    // Expose the result of calling `Describe` with `example` through `PracticePrompt`.
    public string PracticePrompt => Describe(example);
    // Expose formatted text using `exampleSolution.Width`, `exampleSolution.Height`, `exampleSolution.Width` or formatted
    // text using `exampleSolution.Width`, `exampleSolution.Height`, `exampleSolution.Width` based on the condition through
    // `PracticeAnswer`.
    public string PracticeAnswer => example.Kind == ExerciseKind.Perimeter
        // Use formatted text using `exampleSolution.Width`, `exampleSolution.Height`, `exampleSolution.Width` when the
        // condition is true.
        ? $"Ответ: {exampleSolution.Width} × {exampleSolution.Height}.  P = 2 × ({exampleSolution.Width} + {exampleSolution.Height}) = {example.Target} ед."
        // Use formatted text using `exampleSolution.Width`, `exampleSolution.Height`, `exampleSolution.Width` when the
        // condition is false.
        : $"Ответ: {exampleSolution.Width} × {exampleSolution.Height}.  S = {exampleSolution.Width} × {exampleSolution.Height} = {example.Target} ед.²";
    // Expose `"Эта фигура подходит. Попробуй изменить её или перейти к новому примеру."` or
    // `"Сравни расчёт под фигурой с ответом или верни решение."` based on the condition through `PracticeFeedback`.
    public string PracticeFeedback => example.IsCorrect(rectangle)
        // Use `"Эта фигура подходит. Попробуй изменить её или перейти к новому примеру."` when the condition is true.
        ? "Эта фигура подходит. Попробуй изменить её или перейти к новому примеру."
        // Use `"Сравни расчёт под фигурой с ответом или верни решение."` when the condition is false.
        : "Сравни расчёт под фигурой с ответом или верни решение.";
    // Expose `"Потяни за синюю точку в углу."` or `"Потяни за синюю метку на стороне."` based on the condition through
    // `DragHint`.
    public string DragHint => DragsPoints ? "Потяни за синюю точку в углу." : "Потяни за синюю метку на стороне.";
    // Start `MatchingFigures` with an empty collection.
    public IReadOnlyList<MatchingFigureViewModel> MatchingFigures { get; private set; } = [];
    // Start `MatchingOptions` with an empty collection.
    public IReadOnlyList<MatchingOptionViewModel> MatchingOptions { get; private set; } = [];
    // Expose `IsMatching && !session.IsSolved && !session.IsFinished` through `CanEditPairs`.
    public bool CanEditPairs => IsMatching && !session.IsSolved && !session.IsFinished;
    // Expose `"Периметр"` or `"Площадь"` based on the condition through `MatchingUnit`.
    public string MatchingUnit => session.Current?.Kind == ExerciseKind.Perimeter ? "Периметр" : "Площадь";

    // Create readable question text from the current exercise.
    private static string Describe(Exercise task) => (task.Format, task.Kind) switch
    {
        // For `(ExerciseFormat.Matching, ExerciseKind.Perimeter)`, use `"Найди пары: фигура и её периметр."`.
        (ExerciseFormat.Matching, ExerciseKind.Perimeter) => "Найди пары: фигура и её периметр.",
        // For `(ExerciseFormat.Matching, _)`, use `"Найди пары: фигура и её площадь."`.
        (ExerciseFormat.Matching, _) => "Найди пары: фигура и её площадь.",
        // For `(ExerciseFormat.Square, ExerciseKind.Perimeter)`, use formatted text using `task.Target`.
        (ExerciseFormat.Square, ExerciseKind.Perimeter) => $"Измени размеры квадрата, чтобы его периметр стал {task.Target} ед.",
        // For `(ExerciseFormat.Square, _)`, use formatted text using `task.Target`.
        (ExerciseFormat.Square, _) => $"Построй квадрат площадью {task.Target} ед.².",
        // For `(_, ExerciseKind.Perimeter)`, use formatted text using `task.Target`.
        (_, ExerciseKind.Perimeter) => $"Построй прямоугольник с периметром {task.Target} ед.",
        // For the remaining cases, use formatted text using `task.Target`.
        _ => $"Построй прямоугольник площадью {task.Target} ед.²."
    };
    // Expose an empty string or `"Правильно! Молодец!"` or `MatchingFeedback` or `"Попробуйте ещё раз."` or
    // `"Измени размеры и проверь ответ."` based on the condition based on the condition based on the condition based on the
    // condition through `Feedback`.
    public string Feedback => session.IsFinished ? ""
        // Use `"Правильно! Молодец!"` or `MatchingFeedback` or `"Попробуйте ещё раз."` or
        // `"Измени размеры и проверь ответ."` based on the condition based on the condition based on the condition when the
        // condition is false.
        : session.IsSolved ? "Правильно! Молодец!"
        // Use `MatchingFeedback` or `"Попробуйте ещё раз."` or `"Измени размеры и проверь ответ."` based on the condition
        // based on the condition when the condition is false.
        : IsMatching ? MatchingFeedback
        // Use `"Попробуйте ещё раз."` or `"Измени размеры и проверь ответ."` based on the condition when the condition is
        // false.
        : session.Scores.CurrentMistakes > 0 ? "Попробуйте ещё раз." : "Измени размеры и проверь ответ.";
    // Expose formatted text using `correct`, `MatchingPuzzle.PairCount` or formatted text using `selectedFigure + 1` or
    // `"Выбери фигуру, затем её значение. Проверь все три пары."` based on the condition based on the condition through
    // `MatchingFeedback`.
    private string MatchingFeedback => lastCorrectPairs is { } correct
        // Use formatted text using `correct`, `MatchingPuzzle.PairCount` when the condition is true.
        ? $"Верных пар: {correct} из {MatchingPuzzle.PairCount}. Попробуйте ещё раз."
        // Use formatted text using `selectedFigure + 1` or `"Выбери фигуру, затем её значение. Проверь все три пары."` based
        // on the condition when the condition is false.
        : selectedFigure >= 0 ? $"Выбери ответ для фигуры {selectedFigure + 1}."
        // Use `"Выбери фигуру, затем её значение. Проверь все три пары."` when the condition is false.
        : "Выбери фигуру, затем её значение. Проверь все три пары.";
    // Expose `session.Scores.Completed` through `Completed`.
    public int Completed => session.Scores.Completed;
    // Expose `session.Scores.Correct` through `Correct`.
    public int Correct => session.Scores.Correct;
    // Expose `session.Scores.Incorrect` through `Incorrect`.
    public long Incorrect => session.Scores.Incorrect;
    // Expose `session.Scores.Score` through `Score`.
    public int Score => session.Scores.Score;
    // Expose `ScoreManager.SeriesLength` through `SeriesLength`.
    public int SeriesLength => ScoreManager.SeriesLength;
    // Expose `stateMessage.Length > 0` through `HasStateMessage`.
    public bool HasStateMessage => stateMessage.Length > 0;
    // Expose `stateMessage` through `StateMessage`.
    public string StateMessage => stateMessage;
    // Start `SettingsMessage` with an empty string.
    public string SettingsMessage { get; private set; } = "";
    // Start `ThemeOptions` with `["Светлая", "Тёмная"]`.
    public string[] ThemeOptions { get; } = ["Светлая", "Тёмная"];
    // Start `DifficultyOptions` with `["Лёгкая", "Обычная", "Сложная"]`.
    public string[] DifficultyOptions { get; } = ["Лёгкая", "Обычная", "Сложная"];
    // Start `ModeOptions` with `["Режим обучения", "Проверка знаний"]`.
    public string[] ModeOptions { get; } = ["Режим обучения", "Проверка знаний"];
    // Give other code access to `DraftTheme` through this property.
    public int DraftTheme { get; set; }
    // Give other code access to `DraftDifficulty` through this property.
    public int DraftDifficulty { get; set; }
    // Give other code access to `DraftMode` through this property.
    public int DraftMode { get; set; }
    // Start `DraftGridSize` with an empty string.
    public string DraftGridSize { get; set; } = "";
    // Expose `settings.DragByPoints` through `DragsPoints`.
    public bool DragsPoints => settings.DragByPoints;
    // Expose the opposite of `DragsPoints` through `DragsSides`.
    public bool DragsSides => !DragsPoints;

    // Give other code access to `ResetCommand` through this property.
    public ICommand ResetCommand { get; }
    // Give other code access to `ShowExampleCommand` through this property.
    public ICommand ShowExampleCommand { get; }
    // Give other code access to `NextExampleCommand` through this property.
    public ICommand NextExampleCommand { get; }
    // Give other code access to `DragPointsCommand` through this property.
    public ICommand DragPointsCommand { get; }
    // Give other code access to `DragSidesCommand` through this property.
    public ICommand DragSidesCommand { get; }
    // Give other code access to `ClearPairsCommand` through this property.
    public ICommand ClearPairsCommand { get; }
    // Give other code access to `ShowHelpCommand` through this property.
    public ICommand ShowHelpCommand { get; }
    // Give other code access to `CloseHelpCommand` through this property.
    public ICommand CloseHelpCommand { get; }
    // Give other code access to `ShowLearningCommand` through this property.
    public ICommand ShowLearningCommand { get; }
    // Give other code access to `ShowTestingCommand` through this property.
    public ICommand ShowTestingCommand { get; }
    // Give other code access to `SettingsCommand` through this property.
    public ICommand SettingsCommand { get; }
    // Give other code access to `ApplySettingsCommand` through this property.
    public ICommand ApplySettingsCommand { get; }
    // Give other code access to `SaveCommand` through this property.
    public ICommand SaveCommand { get; }
    // Give other code access to `LoadCommand` through this property.
    public ICommand LoadCommand { get; }

    // Change the rectangle width by the requested number of cells.
    public void AdjustWidth(int delta) => RectangleWidth = Math.Clamp(RectangleWidth + delta, 1, GridSize);
    // Change the rectangle height by the requested number of cells.
    public void AdjustHeight(int delta) => RectangleHeight = Math.Clamp(RectangleHeight + delta, 1, GridSize);

    // Apply the proposed dimensions within the grid’s size limits.
    private void SetDimensions(int width, int height)
    {
        // Reject the input if `width` is below `1` or `width` is greater than `GridSize`.
        if (width < 1 || width > GridSize)
            // Signal the problem by throwing a new `ArgumentOutOfRangeException`.
            throw new ArgumentOutOfRangeException(nameof(width), $"Ширина должна быть от 1 до {GridSize}.");
        // Reject the input if `height` is below `1` or `height` is greater than `GridSize`.
        if (height < 1 || height > GridSize)
            // Signal the problem by throwing a new `ArgumentOutOfRangeException`.
            throw new ArgumentOutOfRangeException(nameof(height), $"Высота должна быть от 1 до {GridSize}.");
        // Replace the selected shape on the grid.
        SetSelection(new GridRectangle(
            // Call `Min` with `gridRectangle.Left`, `GridSize - width`.
            Math.Min(gridRectangle.Left, GridSize - width),
            // Call `Min` with `gridRectangle.Top`, `GridSize - height`.
            Math.Min(gridRectangle.Top, GridSize - height), width, height));
    }

    // Accept a new rectangle selected by pointer dragging on the grid.
    public void ResizeFromGrid(GridRectangle selection)
    {
        // Run this branch if `CanEditRectangle` is true and `CanInteract` is true and `Fits` returns true and `IsSquareTask`
        // is false or `selection.Width` equals `selection.Height`.
        if (CanEditRectangle && CanInteract && selection.Fits(GridSize)
            // Also require that `IsSquareTask` is false or `selection.Width` equals `selection.Height`.
            && (!IsSquareTask || selection.Width == selection.Height))
            // Replace the selected shape on the grid.
            SetSelection(selection);
    }

    // Synchronize the model and interface to the selected grid rectangle.
    private void SetSelection(GridRectangle selection)
    {
        // Stop here if `selection` equals `gridRectangle`.
        if (selection == gridRectangle) return;
        // Keep `selection.Width != RectangleWidth || selection.Height != RectangleHeight` in `sizeChanged`.
        bool sizeChanged = selection.Width != RectangleWidth || selection.Height != RectangleHeight;
        // Set `gridRectangle` to `selection`.
        gridRectangle = selection;
        // Call `Resize` with `selection.Width`, `selection.Height`.
        rectangle.Resize(selection.Width, selection.Height);
        // Run this branch if `sizeChanged` is false.
        if (!sizeChanged) Notify(nameof(GridSelection));
    }

    // Choose whether students drag the rectangle by corners or sides.
    private void SetDragMode(bool points)
    {
        // Set `settings` to `settings with { DragByPoints = points }`.
        settings = settings with { DragByPoints = points };
        // Tell bound UI controls to reread the name `DragsPoints`.
        Notify(nameof(DragsPoints));
        // Tell bound UI controls to reread the name `DragsSides`.
        Notify(nameof(DragsSides));
        // Tell bound UI controls to reread the name `DragHint`.
        Notify(nameof(DragHint));
    }

    // Reset the shape for the current exercise.
    private void ResetExerciseRectangle()
    {
        // Stop here if `session.Current` matches `not { Puzzle: null } task`.
        if (session.Current is not { Puzzle: null } task) return;
        // Keep `3` or `2` based on the condition in `side`.
        int side = task.IsCorrect(new RectangleShape(2, 2)) ? 3 : 2;
        // Replace the selected shape on the grid.
        SetSelection(GridRectangle.Centered(side, side, GridSize));
    }

    // Select or apply the current guided example and its solution.
    private void ShowExample() =>
        // Replace the selected shape on the grid.
        SetSelection(GridRectangle.Centered(exampleSolution.Width, exampleSolution.Height, GridSize));

    // Select or apply the current guided example and its solution.
    private void NextExample()
    {
        // Set `example` to the result of calling `Create` with `settings`, `rectangle`, `exampleIndex++` and the remaining
        // inputs.
        example = generator.Create(settings, rectangle, exampleIndex++, includeMatching: false);
        // Set `exampleSolution` to the result of calling `FindExample` with `example`, `settings`.
        exampleSolution = generator.FindExample(example, settings);
        // Call `ShowExample`.
        ShowExample();
        // Refresh the properties that depend on the current exercise or settings.
        NotifyAll();
    }

    // Switch between the guided example and the quiz while saving each mode’s current selection.
    private void SelectMode(TrainerMode mode)
    {
        // Stop here if `settings.Mode` equals `mode`.
        if (settings.Mode == mode) return;
        // Run this branch if `IsLearning` is true.
        if (IsLearning) learningRectangle = gridRectangle;
        // Run this branch when the earlier condition is false.
        else testingRectangle = gridRectangle;
        // Set `settings` to `settings with { Mode = mode }`.
        settings = settings with { Mode = mode };
        // Run this branch if `IsTesting` is true.
        if (IsTesting)
        {
            // Call `EnsureExercise` with `settings`, `rectangle`.
            session.EnsureExercise(settings, rectangle);
            // Run this branch if `testingRectangle` matches `{ } saved`.
            if (testingRectangle is { } saved) SetSelection(saved);
            // Run this branch when the earlier condition is false.
            else ResetExerciseRectangle();
        }
        // Run this branch when the earlier condition is false.
        else
        {
            // Replace the selected shape on the grid.
            SetSelection(learningRectangle);
        }
        // Refresh the properties that depend on the current exercise or settings.
        NotifyAll();
    }

    /// <returns>True when the next exercise is shown.</returns>
    public bool RunQuizAction()
    {
        // If `CanInteract` is false, return `false`.
        if (!CanInteract) return false;
        // Run this branch if `CanGoNext` is true or `ShowsRoundResult` is true.
        if (CanGoNext || ShowsRoundResult)
        {
            // Run this branch if `ShowsRoundResult` is true.
            if (ShowsRoundResult) session.StartRound(settings, rectangle);
            // Run this branch when the earlier condition is false.
            else session.Next(settings, rectangle);
            // Show an empty string as feedback in the window.
            SetReportMessage("");
            // Call `ResetExerciseRectangle`.
            ResetExerciseRectangle();
            // Refresh the properties that depend on the current exercise or settings.
            NotifyAll();
            // Return `true`.
            return true;
        }
        // If `CanCheck` is false, return `false`.
        if (!CanCheck) return false;
        // Run this branch if the result of calling `Check` with `rectangle` equals `false` and `IsMatching` is true.
        if (session.Check(rectangle) == false && IsMatching) lastCorrectPairs = session.CorrectPairs;
        // Refresh the properties that depend on the current exercise or settings.
        NotifyAll();
        // Return `false`.
        return false;
    }

    // Remove the current matching selections so the student can try again.
    private void ClearPairs()
    {
        // Call `ClearPairs`.
        session.ClearPairs();
        // Set `selectedFigure` to `-1`.
        selectedFigure = -1;
        // Set `lastCorrectPairs` to null.
        lastCorrectPairs = null;
        // Refresh the properties that depend on the current exercise or settings.
        NotifyAll();
    }

    // Record which figure should receive the next matching answer.
    private void SelectFigure(int index)
    {
        // Stop here if `CanEditPairs` is false.
        if (!CanEditPairs) return;
        // Set `selectedFigure` to `index`.
        selectedFigure = index;
        // Set `lastCorrectPairs` to null.
        lastCorrectPairs = null;
        // Refresh the properties that depend on the current exercise or settings.
        NotifyAll();
    }

    // Assign the selected value to its figure in a matching exercise.
    private void AssignFigure(long value)
    {
        // Stop here if `selectedFigure` is below `0` or `CanEditPairs` is false.
        if (selectedFigure < 0 || !CanEditPairs) return;
        // Call `AssignPair` with `selectedFigure`, `value`.
        session.AssignPair(selectedFigure, value);
        // Set `selectedFigure` to `-1`.
        selectedFigure = -1;
        // Set `lastCorrectPairs` to null.
        lastCorrectPairs = null;
        // Refresh the properties that depend on the current exercise or settings.
        NotifyAll();
    }

    // Update the figure cards, highlighted selection, and available answer options.
    private void RefreshMatching()
    {
        // Run this branch if `ReferenceEquals` returns false.
        if (!ReferenceEquals(displayedPuzzle, session.Current?.Puzzle))
        {
            // Set `displayedPuzzle` to `session.Current?.Puzzle`.
            displayedPuzzle = session.Current?.Puzzle;
            // Set `selectedFigure` to `-1`.
            selectedFigure = -1;
            // Set `lastCorrectPairs` to null.
            lastCorrectPairs = null;
            // Set `MatchingFigures` to `displayedPuzzle?.Figures.Select((figure, index) => new MatchingFigureViewMo…`,
            // falling back to an empty collection if it is null.
            MatchingFigures = displayedPuzzle?.Figures.Select((figure, index) =>
                // Create `MatchingFigureViewModel`.
                new MatchingFigureViewModel(index, figure, new RelayCommand(() => SelectFigure(index)))).ToArray() ?? [];
            // Set `MatchingOptions` to `displayedPuzzle?.Options.Select(value => new MatchingOptionViewModel(Format…`,
            // falling back to an empty collection if it is null.
            MatchingOptions = displayedPuzzle?.Options.Select(value =>
                // Create `MatchingOptionViewModel`.
                new MatchingOptionViewModel(FormatMeasurement(value), new RelayCommand(() => AssignFigure(value)))).ToArray() ?? [];
        }
        // Stop here if `displayedPuzzle` is null.
        if (displayedPuzzle is null) return;

        // Step through `i` while `i` is below `MatchingFigures.Count`.
        for (int i = 0; i < MatchingFigures.Count; i++)
        {
            // Keep the result of calling `GetPair` with `i` in `value`.
            var value = session.GetPair(i);
            // Call `Update` with `i == selectedFigure`, `value.HasValue ? FormatMeasurement(value.Value) : "Выбрать ответ"`.
            MatchingFigures[i].Update(i == selectedFigure, value.HasValue ? FormatMeasurement(value.Value) : "Выбрать ответ");
        }
        // Step through `option` while `option` is below `MatchingOptions.Count`.
        for (int option = 0; option < MatchingOptions.Count; option++)
        {
            // Keep `displayedPuzzle.Options[option]` in `value`.
            var value = displayedPuzzle.Options[option];
            // Keep the result of calling `FirstOrDefault` with a callback, `-1` in `figureIndex`.
            int figureIndex = Enumerable.Range(0, MatchingFigures.Count).FirstOrDefault(i => session.GetPair(i) == value, -1);
            // Call `Update` with `CanEditPairs && selectedFigure >= 0`,
            // `figureIndex >= 0 ? $"Фигура {figureIndex + 1}" : "Свободный ответ"`.
            MatchingOptions[option].Update(CanEditPairs && selectedFigure >= 0,
                // Supply formatted text using `figureIndex + 1` or `"Свободный ответ"` based on the condition as part of the
                // surrounding call or data.
                figureIndex >= 0 ? $"Фигура {figureIndex + 1}" : "Свободный ответ");
        }
    }

    // Call `FormatMeasurement` with `session.Current?.Kind ?? ExerciseKind.Perimeter`, `value`.
    private string FormatMeasurement(long value) =>
        // Call `FormatMeasurement` with `session.Current?.Kind ?? ExerciseKind.Perimeter`, `value`.
        FormatMeasurement(session.Current?.Kind ?? ExerciseKind.Perimeter, value);

    // Use formatted text using `value` or formatted text using `value` based on the condition.
    private static string FormatMeasurement(ExerciseKind kind, long value) =>
        // Use formatted text using `value` or formatted text using `value` based on the condition.
        kind == ExerciseKind.Perimeter ? $"{value} ед." : $"{value} ед.²";

    // Build a report from questions solved in the finished round.
    public byte[] CreateRoundReport()
    {
        // Reject the input if `ShowsRoundResult` is false.
        if (!ShowsRoundResult) throw new InvalidOperationException("Round is still in progress.");
        // A failed round also records the last wrong submission after the solved questions.
        var questions = session.Answers.Take(Completed).Select(DescribeSolvedAnswer).ToArray();
        // Return the result of calling `Create` with `session.RoundNumber`, `RoundPassed`, `Score` and the remaining inputs.
        return RoundPdfReport.Create(session.RoundNumber, RoundPassed, Score, Incorrect, questions);
    }

    // Expose `IsSavingReport` for reading and keep changes inside this class.
    public bool IsSavingReport { get; private set; }
    // Start `ReportMessage` with an empty string.
    public string ReportMessage { get; private set; } = "";
    // Expose `ReportMessage.Length > 0` through `HasReportMessage`.
    public bool HasReportMessage => ReportMessage.Length > 0;

    // Track whether a report write is in progress so it cannot be started twice.
    public void SetReportSaving(bool saving)
    {
        // Set `IsSavingReport` to `saving`.
        IsSavingReport = saving;
        // Tell bound UI controls to reread the name `CanInteract`.
        Notify(nameof(CanInteract));
    }

    // Set a new export status message for the screen.
    public void SetReportMessage(string message)
    {
        // Set `ReportMessage` to `message`.
        ReportMessage = message;
        // Tell bound UI controls to reread the name `ReportMessage`.
        Notify(nameof(ReportMessage));
        // Tell bound UI controls to reread the name `HasReportMessage`.
        Notify(nameof(HasReportMessage));
    }

    // Prepare the prompt and answer details used in the PDF report.
    private static ReportQuestion DescribeSolvedAnswer(RoundAnswer answer)
    {
        // Keep `answer.Exercise` in `task`.
        var task = answer.Exercise;
        // Keep the result of calling `Describe` with `task` in `prompt`.
        string prompt = Describe(task);
        // Run this branch if `task.Puzzle` matches `{ } puzzle`.
        if (task.Puzzle is { } puzzle)
        {
            // Keep the result of calling `Join` with `", "`,
            // `puzzle.Options.Select(value => FormatMeasurement(task.Kind, value))` in `choices`.
            string choices = string.Join(", ", puzzle.Options.Select(value => FormatMeasurement(task.Kind, value)));
            // Keep the result of calling `Select` with a callback in `lines`.
            var lines = puzzle.Figures.Select((figure, i) =>
                // Calculate `$"Фигура {i + 1} ({figure.Width} × {figure.Height}): " + $"твой ответ {Form…` plus
                // `$"верный ответ {FormatMeasurement(task.Kind, figure.Measure(task.Kind))}"`.
                $"Фигура {i + 1} ({figure.Width} × {figure.Height}): " +
                // Use formatted text using `FormatMeasurement(task.Kind, answer.Pairs![i]!.Value)`.
                $"твой ответ {FormatMeasurement(task.Kind, answer.Pairs![i]!.Value)}, " +
                // Use formatted text using `FormatMeasurement(task.Kind, figure.Measure(task.Kind))`.
                $"верный ответ {FormatMeasurement(task.Kind, figure.Measure(task.Kind))}");
            // Return a new value of the expected type.
            return new(prompt, [$"Варианты: {choices}", .. lines]);
        }

        // Keep `answer.Dimensions!` in `submitted`.
        var submitted = answer.Dimensions!;
        // Return a new value of the expected type.
        return new(prompt,
        [
            // Supply formatted text using `submitted.Width`, `submitted.Height`,
            // `FormatMeasurement(task.Kind, submitted.Measure(task.Kind))` as part of the surrounding call or data.
            $"Твой ответ: {submitted.Width} × {submitted.Height} ({FormatMeasurement(task.Kind, submitted.Measure(task.Kind))})",
            // Supply formatted text using `submitted.Width`, `submitted.Height`, `DescribeCalculation(task.Kind, submitted)`
            // as part of the surrounding call or data.
            $"Верный ответ: {submitted.Width} × {submitted.Height}. {DescribeCalculation(task.Kind, submitted)}"
        ]);
    }

    // Format the measurement formula with the actual side lengths and result.
    private static string DescribeCalculation(ExerciseKind kind, MatchFigure solution) =>
        // Use formatted text using `solution.Width`, `solution.Height`, `solution.Measure(kind)` or formatted text using
        // `solution.Width`, `solution.Height`, `solution.Measure(kind)` based on the condition.
        kind == ExerciseKind.Perimeter
            // Use formatted text using `solution.Width`, `solution.Height`, `solution.Measure(kind)` when the condition is
            // true.
            ? $"P = 2 × ({solution.Width} + {solution.Height}) = {solution.Measure(kind)}."
            // Use formatted text using `solution.Width`, `solution.Height`, `solution.Measure(kind)` when the condition is
            // false.
            : $"S = {solution.Width} × {solution.Height} = {solution.Measure(kind)}.";

    // Open the requested help or settings panel.
    public void OpenHelp()
    {
        // Run this branch if `CanInteract` is true.
        if (CanInteract) OpenDialog("help");
    }

    // Open the requested help or settings panel.
    private void OpenDialog(string name)
    {
        // Set `dialog` to `name`.
        dialog = name;
        // Refresh the properties that depend on the current exercise or settings.
        NotifyAll();
    }

    // Dismiss the open panel and restore normal quiz controls.
    public void CloseDialog()
    {
        // Stop here if `IsDialogOpen` is false.
        if (!IsDialogOpen) return;
        // Set `dialog` to null.
        dialog = null;
        // Refresh the properties that depend on the current exercise or settings.
        NotifyAll();
    }

    // Copy the current choices to the settings form before showing it.
    private void OpenSettings()
    {
        // Set `DraftTheme` to `(int)settings.Theme`.
        DraftTheme = (int)settings.Theme;
        // Set `DraftDifficulty` to `(int)settings.Difficulty`.
        DraftDifficulty = (int)settings.Difficulty;
        // Set `DraftMode` to `(int)settings.Mode`.
        DraftMode = (int)settings.Mode;
        // Set `DraftGridSize` to the result of calling `ToString`.
        DraftGridSize = GridSize.ToString();
        // Set `SettingsMessage` to an empty string.
        SettingsMessage = "";
        // Call `OpenDialog` with `"settings"`.
        OpenDialog("settings");
    }

    // Validate and apply changes from the settings form.
    private void ApplySettings()
    {
        // Run this branch if `TryParse` returns false.
        if (!int.TryParse(DraftGridSize, out int size))
        {
            // Show the settings message `"Введи размер сетки целым числом от 4 до 24."`.
            SetSettingsMessage("Введи размер сетки целым числом от 4 до 24.");
            // Leave this method because `TryParse` returns false.
            return;
        }
        // Keep a new `AppSettings` in `updated`.
        var updated = new AppSettings((TrainerMode)DraftMode, (AppTheme)DraftTheme, (Difficulty)DraftDifficulty,
            // Supply `size` as part of the surrounding call or data.
            size, DragsPoints);
        // Run this branch if `updated.IsValid` is false.
        if (!updated.IsValid)
        {
            // Show the settings message `"Выбери параметры и размер сетки от 4 до 24."`.
            SetSettingsMessage("Выбери параметры и размер сетки от 4 до 24.");
            // Leave this method because `updated.IsValid` is false.
            return;
        }

        // Keep `updated.GridSize != GridSize || updated.Difficulty != settings.Difficulty` in `startsNewSeries`.
        bool startsNewSeries = updated.GridSize != GridSize || updated.Difficulty != settings.Difficulty;
        // Run this branch if `startsNewSeries` is true.
        if (startsNewSeries)
        {
            // Set `settings` to `updated`.
            settings = updated;
            // Call `Reset`.
            session.Reset();
            // Show an empty string as feedback in the window.
            SetReportMessage("");
            // Call `ResetExample`.
            ResetExample();
            // Call `UpdateGrid` with `learningRectangle`.
            UpdateGrid(learningRectangle);
            // Run this branch if `IsTesting` is true.
            if (IsTesting)
            {
                // Call `EnsureExercise` with `settings`, `rectangle`.
                session.EnsureExercise(settings, rectangle);
                // Call `ResetExerciseRectangle`.
                ResetExerciseRectangle();
            }
        }
        // Run this branch when the earlier condition is false.
        else
        {
            // Set `settings` to `updated with { Mode = settings.Mode }`.
            settings = updated with { Mode = settings.Mode };
            // Call `SelectMode` with `updated.Mode`.
            SelectMode(updated.Mode);
        }
        // Set `stateMessage` to `"Настройки применены. Начата новая серия."` or `"Настройки применены."` based on the
        // condition.
        stateMessage = startsNewSeries ? "Настройки применены. Начата новая серия." : "Настройки применены.";
        // Call `CloseDialog`.
        CloseDialog();
    }

    // Capture the current geometry state and write it to the saved-state file.
    private void Save()
    {
        // Try to write the file and let the handlers report any failure.
        try
        {
            // Call `Save` with `session.Capture(settings, gridRectangle, IsLearning ? testingRectangle : null)`.
            store.Save(session.Capture(settings, gridRectangle, IsLearning ? testingRectangle : null));
            // Set `stateMessage` to `"Состояние сохранено."`.
            stateMessage = "Состояние сохранено.";
            // Show the settings message `stateMessage`.
            SetSettingsMessage(stateMessage);
            // Tell bound UI controls to reread the name `StateMessage`.
            Notify(nameof(StateMessage));
            // Tell bound UI controls to reread the name `HasStateMessage`.
            Notify(nameof(HasStateMessage));
        }
        // Handle Exception when `ex` matches `IOException or UnauthorizedAccessException or InvalidDataException`.
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            // Show the settings message `"Не удалось сохранить состояние. Проверь доступ к папке приложения."`.
            SetSettingsMessage("Не удалось сохранить состояние. Проверь доступ к папке приложения.");
        }
    }

    // Load the saved exercise and preferences, then refresh the view model.
    private void Load()
    {
        // Try to read the saved file and handle the cases where it is unavailable.
        try
        {
            // Keep the result of calling `Load` in `state`.
            var state = store.Load();
            // Call `Restore` with `state`.
            session.Restore(state);
            // Show an empty string as feedback in the window.
            SetReportMessage("");
            // Set `settings` to `state.Settings`.
            settings = state.Settings;
            // Call `ResetExample`.
            ResetExample();
            // Set `testingRectangle` to `state.TestingRectangle`.
            testingRectangle = state.TestingRectangle;
            // Run this branch if `IsLearning` is true.
            if (IsLearning) learningRectangle = state.Rectangle;
            // Call `UpdateGrid` with `state.Rectangle`.
            UpdateGrid(state.Rectangle);
            // Set `stateMessage` to `"Сохранённое состояние загружено."`.
            stateMessage = "Сохранённое состояние загружено.";
            // Set `dialog` to null.
            dialog = null;
            // Refresh the properties that depend on the current exercise or settings.
            NotifyAll();
        }
        // Use the described fallback when there is no saved file to open.
        catch (FileNotFoundException)
        {
            // Call `ReportLoadError` with `"Сохранённого состояния ещё нет."`.
            ReportLoadError("Сохранённого состояния ещё нет.");
        }
        // Use the described fallback when the save folder does not exist yet.
        catch (DirectoryNotFoundException)
        {
            // Call `ReportLoadError` with `"Сохранённого состояния ещё нет."`.
            ReportLoadError("Сохранённого состояния ещё нет.");
        }
        // Handle Exception when `ex` matches `IOException or UnauthorizedAccessException or JsonException or InvalidDataE…`.
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            // Call `ReportLoadError` with `"Не удалось загрузить состояние. Проверь файл state.json."`.
            ReportLoadError("Не удалось загрузить состояние. Проверь файл state.json.");
        }
    }

    // Report load error when this method is called.
    private void ReportLoadError(string message)
    {
        // Set `stateMessage` to `message`.
        stateMessage = message;
        // Show the settings message `message`.
        SetSettingsMessage(message);
        // Tell bound UI controls to reread the name `StateMessage`.
        Notify(nameof(StateMessage));
        // Tell bound UI controls to reread the name `HasStateMessage`.
        Notify(nameof(HasStateMessage));
    }

    // Set settings message when this method is called.
    private void SetSettingsMessage(string message)
    {
        // Set `SettingsMessage` to `message`.
        SettingsMessage = message;
        // Tell bound UI controls to reread the name `SettingsMessage`.
        Notify(nameof(SettingsMessage));
    }

    // Notify Avalonia about values derived from the current rectangle.
    private void NotifyRectangle()
    {
        // Tell bound UI controls to reread the name `RectangleWidth`.
        Notify(nameof(RectangleWidth)); Notify(nameof(RectangleHeight));
        // Tell bound UI controls to reread the name `Perimeter`.
        Notify(nameof(Perimeter)); Notify(nameof(Area)); Notify(nameof(DimensionsText));
        // Tell bound UI controls to reread the name `PerimeterCalculation`.
        Notify(nameof(PerimeterCalculation)); Notify(nameof(AreaCalculation));
        // Tell bound UI controls to reread the name `CellCountText`.
        Notify(nameof(CellCountText));
        // Tell bound UI controls to reread the name `GridSelection`.
        Notify(nameof(GridSelection));
        // Tell bound UI controls to reread the name `PracticeFeedback`.
        Notify(nameof(PracticeFeedback));
    }

    // Select or apply the current guided example and its solution.
    private void ResetExample()
    {
        // Set `exampleIndex` to `0`.
        exampleIndex = 0;
        // Set `exampleSolution` to a new value of the expected type.
        exampleSolution = new(Math.Min(6, GridSize), 4);
        // Set `example` to a new value of the expected type.
        example = new(ExerciseKind.Area, exampleSolution.Measure(ExerciseKind.Area));
        // Set `learningRectangle` to the result of calling `Centered` with `exampleSolution.Width`,
        // `exampleSolution.Height`, `GridSize`.
        learningRectangle = GridRectangle.Centered(exampleSolution.Width, exampleSolution.Height, GridSize);
        // Set `testingRectangle` to null.
        testingRectangle = null;
    }

    // Refresh the stored rectangle and its visible grid selection.
    private void UpdateGrid(GridRectangle selection)
    {
        // Set `updatingState` to `true`.
        updatingState = true;
        // Run the operation inside a try block so exceptions can be handled below.
        try
        {
            // Tell bound UI controls to reread the name `GridSize`.
            Notify(nameof(GridSize));
            // Replace the selected shape on the grid.
            SetSelection(selection);
        }
        // Run this cleanup whether the operation succeeds or throws an exception.
        finally
        {
            // Set `updatingState` to `false`.
            updatingState = false;
        }
    }

    // Refresh the UI bindings that depend on the session or settings.
    private void NotifyAll()
    {
        // Refresh the matching cards and answer options.
        RefreshMatching();
        // Tell bound UI controls to reread `string.Empty`.
        Notify(string.Empty);
    }
}
