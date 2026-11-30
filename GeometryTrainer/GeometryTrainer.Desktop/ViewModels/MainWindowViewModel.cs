using System.Text.Json;
using System.Windows.Input;
using Avalonia.Styling;
using GeometryTrainer.Desktop.Reports;
using GeometryTrainer.Core.Models;
using GeometryTrainer.Core.Services;

namespace GeometryTrainer.Desktop.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly RectangleShape rectangle = new(6, 4);
    private readonly ExerciseGenerator generator = new();
    private readonly TrainingSession session;
    private readonly JsonStateStore store;
    private AppSettings settings = new();
    private GridRectangle gridRectangle = GridRectangle.Centered(6, 4, 12);
    private GridRectangle learningRectangle = GridRectangle.Centered(6, 4, 12);
    private GridRectangle? testingRectangle;
    private Exercise example = new(ExerciseKind.Area, 24);
    private MatchFigure exampleSolution = new(6, 4);
    private int exampleIndex;
    private MatchingPuzzle? displayedPuzzle;
    private int selectedFigure = -1;
    private int? lastCorrectPairs;
    private string? dialog;
    private string stateMessage = "";
    private bool updatingState;

    public MainWindowViewModel(JsonStateStore? store = null)
    {
        session = new TrainingSession(generator);
        this.store = store ?? new JsonStateStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeometryTrainer", "state.json"));
        rectangle.Changed += (_, _) => NotifyRectangle();
        ResetCommand = new RelayCommand(ResetExerciseRectangle);
        ShowExampleCommand = new RelayCommand(ShowExample);
        NextExampleCommand = new RelayCommand(NextExample);
        DragPointsCommand = new RelayCommand(() => SetDragMode(true));
        DragSidesCommand = new RelayCommand(() => SetDragMode(false));
        ClearPairsCommand = new RelayCommand(ClearPairs);
        ShowHelpCommand = new RelayCommand(() => OpenDialog("help"));
        CloseHelpCommand = new RelayCommand(CloseDialog);
        ShowLearningCommand = new RelayCommand(() => SelectMode(TrainerMode.Learning));
        ShowTestingCommand = new RelayCommand(() => SelectMode(TrainerMode.Testing));
        SettingsCommand = new RelayCommand(OpenSettings);
        ApplySettingsCommand = new RelayCommand(ApplySettings);
        SaveCommand = new RelayCommand(Save);
        LoadCommand = new RelayCommand(Load);
        if (this.store.Exists) Load();
    }

    // NumericUpDown and Slider both bind to the same two properties.
    public int RectangleWidth
    {
        get => rectangle.Width;
        set { if (!updatingState) SetDimensions(value, IsSquareTask ? value : rectangle.Height); }
    }

    public int RectangleHeight
    {
        get => rectangle.Height;
        set { if (!updatingState) SetDimensions(IsSquareTask ? value : rectangle.Width, value); }
    }

    public long Perimeter => GeometryCalculator.CalculatePerimeter(rectangle);
    public long Area => GeometryCalculator.CalculateArea(rectangle);
    public string DimensionsText => $"{RectangleWidth} × {RectangleHeight}";
    public string PerimeterCalculation => $"2 × ({RectangleWidth} + {RectangleHeight}) = {Perimeter}";
    public string AreaCalculation => $"{RectangleWidth} × {RectangleHeight} = {Area}";
    public string CellCountText => $"Внутри фигуры — {Area} ед.²";
    public string GridSizeText => $"Сетка {GridSize} × {GridSize}";
    public int GridSize => settings.GridSize;
    public GridRectangle GridSelection => gridRectangle;
    public bool IsLearning => settings.Mode == TrainerMode.Learning;
    public bool IsTesting => !IsLearning;
    public bool IsDarkTheme => settings.Theme == AppTheme.Dark;
    public ThemeVariant RequestedTheme => IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
    public bool IsHelpOpen => dialog == "help";
    public bool IsSettingsOpen => dialog == "settings";
    public bool IsDialogOpen => dialog is not null;
    public bool CanInteract => !IsDialogOpen && !IsSavingReport;
    public bool IsMatching => IsTesting && session.Current?.Format == ExerciseFormat.Matching;
    public bool ShowsGrid => !IsMatching;
    public bool IsSquareTask => (IsLearning ? example : session.Current)?.Format == ExerciseFormat.Square;
    public bool ShowsHeightInput => !IsSquareTask;
    public bool ShowsLearningHeightSlider => IsLearning && ShowsHeightInput;
    public string WidthLabel => IsSquareTask ? "Сторона квадрата" : "Ширина";
    public string GridTitle => IsSquareTask ? "Квадрат" : "Фигура";
    public bool CanEditRectangle => ShowsGrid && (IsLearning || (!session.IsSolved && !session.IsFinished));
    public bool CanCheck => IsTesting && session.MayCheck;
    public bool CanGoNext => IsTesting && session.IsSolved && !session.IsFinished;
    public bool ShowsRoundResult => IsTesting && session.IsFinished;
    public bool ShowsActivities => !ShowsRoundResult;
    public bool RoundPassed => IsTesting && session.Passed;
    public bool CanUseQuizAction => CanCheck || CanGoNext || ShowsRoundResult;
    public string QuizActionLabel => ShowsRoundResult ? RoundPassed ? "Следующие 10 вопросов" : "Попробовать снова"
        : CanGoNext ? "Далее" : "Проверить";
    public string QuizQuestion => ShowsRoundResult
        ? $"Раунд {session.RoundNumber} · Решено {Completed} из {SeriesLength}"
        : $"Вопрос {Math.Clamp(Completed + (CanGoNext ? 0 : 1), 1, SeriesLength)} из {SeriesLength}";
    public string QuizTitle => session.Current?.Format switch
    {
        ExerciseFormat.Matching => "Найди пары",
        ExerciseFormat.Square when session.Current?.Kind == ExerciseKind.Perimeter => "Измени размеры квадрата",
        ExerciseFormat.Square => "Построй квадрат",
        _ => "Построй прямоугольник"
    };
    public string QuizInstruction => (IsMatching, session.Current?.Kind) switch
    {
        (true, ExerciseKind.Area) => "Сопоставь каждую фигуру с её площадью.",
        (true, _) => "Сопоставь каждую фигуру с её периметром.",
        (false, ExerciseKind.Area) => "Площадь фигуры должна быть равна указанному числу.",
        _ => "Периметр фигуры должен быть равен указанному числу."
    };
    public string QuizTarget => session.Current?.Target.ToString() ?? "";
    public string QuizTargetLabel => session.Current?.Kind == ExerciseKind.Area ? "Целевая площадь" : "Целевой периметр";
    public string QuizTargetUnit => session.Current?.Kind == ExerciseKind.Area ? "кв. ед." : "ед. длины";
    public int MistakesLeft => ScoreManager.MistakeLimit - (int)Incorrect;
    public double HeartOpacity => (double)MistakesLeft / ScoreManager.MistakeLimit;
    public string MistakesLeftText => $"{MistakesLeft} из {ScoreManager.MistakeLimit}";
    public string MistakesLeftHint => $"Запас попыток: {MistakesLeftText}";
    public string RoundTitle => RoundPassed ? "Поздравляем! Тест пройден!" : "Попытки закончились";
    public string RoundDescription => RoundPassed
        ? "Ты решил все 10 задач. Сохрани ответы или переходи к следующим десяти вопросам."
        : $"Решено задач: {Completed} из {SeriesLength}. В отчёт попадут решённые задачи и твои ответы.";
    public bool HasQuizError => !ShowsRoundResult && !CanGoNext &&
        (IsMatching ? lastCorrectPairs.HasValue : session.Scores.CurrentMistakes > 0);
    public string PracticePrompt => Describe(example);
    public string PracticeAnswer => example.Kind == ExerciseKind.Perimeter
        ? $"Ответ: {exampleSolution.Width} × {exampleSolution.Height}.  P = 2 × ({exampleSolution.Width} + {exampleSolution.Height}) = {example.Target} ед."
        : $"Ответ: {exampleSolution.Width} × {exampleSolution.Height}.  S = {exampleSolution.Width} × {exampleSolution.Height} = {example.Target} ед.²";
    public string PracticeFeedback => example.IsCorrect(rectangle)
        ? "Эта фигура подходит. Попробуй изменить её или перейти к новому примеру."
        : "Сравни расчёт под фигурой с ответом или верни решение.";
    public string DragHint => DragsPoints ? "Потяни за синюю точку в углу." : "Потяни за синюю метку на стороне.";
    public IReadOnlyList<MatchingFigureViewModel> MatchingFigures { get; private set; } = [];
    public IReadOnlyList<MatchingOptionViewModel> MatchingOptions { get; private set; } = [];
    public bool CanEditPairs => IsMatching && !session.IsSolved && !session.IsFinished;
    public string MatchingUnit => session.Current?.Kind == ExerciseKind.Perimeter ? "Периметр" : "Площадь";

    private static string Describe(Exercise task) => (task.Format, task.Kind) switch
    {
        (ExerciseFormat.Matching, ExerciseKind.Perimeter) => "Найди пары: фигура и её периметр.",
        (ExerciseFormat.Matching, _) => "Найди пары: фигура и её площадь.",
        (ExerciseFormat.Square, ExerciseKind.Perimeter) => $"Измени размеры квадрата, чтобы его периметр стал {task.Target} ед.",
        (ExerciseFormat.Square, _) => $"Построй квадрат площадью {task.Target} ед.².",
        (_, ExerciseKind.Perimeter) => $"Построй прямоугольник с периметром {task.Target} ед.",
        _ => $"Построй прямоугольник площадью {task.Target} ед.²."
    };
    public string Feedback => session.IsFinished ? ""
        : session.IsSolved ? "Правильно! Молодец!"
        : IsMatching ? MatchingFeedback
        : session.Scores.CurrentMistakes > 0 ? "Попробуйте ещё раз." : "Измени размеры и проверь ответ.";
    private string MatchingFeedback => lastCorrectPairs is { } correct
        ? $"Верных пар: {correct} из {MatchingPuzzle.PairCount}. Попробуйте ещё раз."
        : selectedFigure >= 0 ? $"Выбери ответ для фигуры {selectedFigure + 1}."
        : "Выбери фигуру, затем её значение. Проверь все три пары.";
    public int Completed => session.Scores.Completed;
    public int Correct => session.Scores.Correct;
    public long Incorrect => session.Scores.Incorrect;
    public int Score => session.Scores.Score;
    public int SeriesLength => ScoreManager.SeriesLength;
    public bool HasStateMessage => stateMessage.Length > 0;
    public string StateMessage => stateMessage;
    public string SettingsMessage { get; private set; } = "";
    public string[] ThemeOptions { get; } = ["Светлая", "Тёмная"];
    public string[] DifficultyOptions { get; } = ["Лёгкая", "Обычная", "Сложная"];
    public string[] ModeOptions { get; } = ["Режим обучения", "Проверка знаний"];
    public int DraftTheme { get; set; }
    public int DraftDifficulty { get; set; }
    public int DraftMode { get; set; }
    public string DraftGridSize { get; set; } = "";
    public bool DragsPoints => settings.DragByPoints;
    public bool DragsSides => !DragsPoints;

    public ICommand ResetCommand { get; }
    public ICommand ShowExampleCommand { get; }
    public ICommand NextExampleCommand { get; }
    public ICommand DragPointsCommand { get; }
    public ICommand DragSidesCommand { get; }
    public ICommand ClearPairsCommand { get; }
    public ICommand ShowHelpCommand { get; }
    public ICommand CloseHelpCommand { get; }
    public ICommand ShowLearningCommand { get; }
    public ICommand ShowTestingCommand { get; }
    public ICommand SettingsCommand { get; }
    public ICommand ApplySettingsCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand LoadCommand { get; }

    public void AdjustWidth(int delta) => RectangleWidth = Math.Clamp(RectangleWidth + delta, 1, GridSize);
    public void AdjustHeight(int delta) => RectangleHeight = Math.Clamp(RectangleHeight + delta, 1, GridSize);

    private void SetDimensions(int width, int height)
    {
        if (width < 1 || width > GridSize)
            throw new ArgumentOutOfRangeException(nameof(width), $"Ширина должна быть от 1 до {GridSize}.");
        if (height < 1 || height > GridSize)
            throw new ArgumentOutOfRangeException(nameof(height), $"Высота должна быть от 1 до {GridSize}.");
        SetSelection(new GridRectangle(
            Math.Min(gridRectangle.Left, GridSize - width),
            Math.Min(gridRectangle.Top, GridSize - height), width, height));
    }

    public void ResizeFromGrid(GridRectangle selection)
    {
        if (CanEditRectangle && CanInteract && selection.Fits(GridSize)
            && (!IsSquareTask || selection.Width == selection.Height))
            SetSelection(selection);
    }

    private void SetSelection(GridRectangle selection)
    {
        if (selection == gridRectangle) return;
        bool sizeChanged = selection.Width != RectangleWidth || selection.Height != RectangleHeight;
        gridRectangle = selection;
        rectangle.Resize(selection.Width, selection.Height);
        if (!sizeChanged) Notify(nameof(GridSelection));
    }

    private void SetDragMode(bool points)
    {
        settings = settings with { DragByPoints = points };
        Notify(nameof(DragsPoints));
        Notify(nameof(DragsSides));
        Notify(nameof(DragHint));
    }

    private void ResetExerciseRectangle()
    {
        if (session.Current is not { Puzzle: null } task) return;
        int side = task.IsCorrect(new RectangleShape(2, 2)) ? 3 : 2;
        SetSelection(GridRectangle.Centered(side, side, GridSize));
    }

    private void ShowExample() =>
        SetSelection(GridRectangle.Centered(exampleSolution.Width, exampleSolution.Height, GridSize));

    private void NextExample()
    {
        example = generator.Create(settings, rectangle, exampleIndex++, includeMatching: false);
        exampleSolution = generator.FindExample(example, settings);
        ShowExample();
        NotifyAll();
    }

    private void SelectMode(TrainerMode mode)
    {
        if (settings.Mode == mode) return;
        if (IsLearning) learningRectangle = gridRectangle;
        else testingRectangle = gridRectangle;
        settings = settings with { Mode = mode };
        if (IsTesting)
        {
            session.EnsureExercise(settings, rectangle);
            if (testingRectangle is { } saved) SetSelection(saved);
            else ResetExerciseRectangle();
        }
        else
        {
            SetSelection(learningRectangle);
        }
        NotifyAll();
    }

    /// <returns>True when the next exercise is shown.</returns>
    public bool RunQuizAction()
    {
        if (!CanInteract) return false;
        if (CanGoNext || ShowsRoundResult)
        {
            if (ShowsRoundResult) session.StartRound(settings, rectangle);
            else session.Next(settings, rectangle);
            SetReportMessage("");
            ResetExerciseRectangle();
            NotifyAll();
            return true;
        }
        if (!CanCheck) return false;
        if (session.Check(rectangle) == false && IsMatching) lastCorrectPairs = session.CorrectPairs;
        NotifyAll();
        return false;
    }

    private void ClearPairs()
    {
        session.ClearPairs();
        selectedFigure = -1;
        lastCorrectPairs = null;
        NotifyAll();
    }

    private void SelectFigure(int index)
    {
        if (!CanEditPairs) return;
        selectedFigure = index;
        lastCorrectPairs = null;
        NotifyAll();
    }

    private void AssignFigure(long value)
    {
        if (selectedFigure < 0 || !CanEditPairs) return;
        session.AssignPair(selectedFigure, value);
        selectedFigure = -1;
        lastCorrectPairs = null;
        NotifyAll();
    }

    private void RefreshMatching()
    {
        if (!ReferenceEquals(displayedPuzzle, session.Current?.Puzzle))
        {
            displayedPuzzle = session.Current?.Puzzle;
            selectedFigure = -1;
            lastCorrectPairs = null;
            MatchingFigures = displayedPuzzle?.Figures.Select((figure, index) =>
                new MatchingFigureViewModel(index, figure, new RelayCommand(() => SelectFigure(index)))).ToArray() ?? [];
            MatchingOptions = displayedPuzzle?.Options.Select(value =>
                new MatchingOptionViewModel(FormatMeasurement(value), new RelayCommand(() => AssignFigure(value)))).ToArray() ?? [];
        }
        if (displayedPuzzle is null) return;

        for (int i = 0; i < MatchingFigures.Count; i++)
        {
            var value = session.GetPair(i);
            MatchingFigures[i].Update(i == selectedFigure, value.HasValue ? FormatMeasurement(value.Value) : "Выбрать ответ");
        }
        for (int option = 0; option < MatchingOptions.Count; option++)
        {
            var value = displayedPuzzle.Options[option];
            int figureIndex = Enumerable.Range(0, MatchingFigures.Count).FirstOrDefault(i => session.GetPair(i) == value, -1);
            MatchingOptions[option].Update(CanEditPairs && selectedFigure >= 0,
                figureIndex >= 0 ? $"Фигура {figureIndex + 1}" : "Свободный ответ");
        }
    }

    private string FormatMeasurement(long value) =>
        FormatMeasurement(session.Current?.Kind ?? ExerciseKind.Perimeter, value);

    private static string FormatMeasurement(ExerciseKind kind, long value) =>
        kind == ExerciseKind.Perimeter ? $"{value} ед." : $"{value} ед.²";

    public byte[] CreateRoundReport()
    {
        if (!ShowsRoundResult) throw new InvalidOperationException("Round is still in progress.");
        // A failed round also records the last wrong submission after the solved questions.
        var questions = session.Answers.Take(Completed).Select(DescribeSolvedAnswer).ToArray();
        return RoundPdfReport.Create(session.RoundNumber, RoundPassed, Score, Incorrect, questions);
    }

    public bool IsSavingReport { get; private set; }
    public string ReportMessage { get; private set; } = "";
    public bool HasReportMessage => ReportMessage.Length > 0;

    public void SetReportSaving(bool saving)
    {
        IsSavingReport = saving;
        Notify(nameof(CanInteract));
    }

    public void SetReportMessage(string message)
    {
        ReportMessage = message;
        Notify(nameof(ReportMessage));
        Notify(nameof(HasReportMessage));
    }

    private static ReportQuestion DescribeSolvedAnswer(RoundAnswer answer)
    {
        var task = answer.Exercise;
        string prompt = Describe(task);
        if (task.Puzzle is { } puzzle)
        {
            string choices = string.Join(", ", puzzle.Options.Select(value => FormatMeasurement(task.Kind, value)));
            var lines = puzzle.Figures.Select((figure, i) =>
                $"Фигура {i + 1} ({figure.Width} × {figure.Height}): " +
                $"твой ответ {FormatMeasurement(task.Kind, answer.Pairs![i]!.Value)}, " +
                $"верный ответ {FormatMeasurement(task.Kind, figure.Measure(task.Kind))}");
            return new(prompt, [$"Варианты: {choices}", .. lines]);
        }

        var submitted = answer.Dimensions!;
        return new(prompt,
        [
            $"Твой ответ: {submitted.Width} × {submitted.Height} ({FormatMeasurement(task.Kind, submitted.Measure(task.Kind))})",
            $"Верный ответ: {submitted.Width} × {submitted.Height}. {DescribeCalculation(task.Kind, submitted)}"
        ]);
    }

    private static string DescribeCalculation(ExerciseKind kind, MatchFigure solution) =>
        kind == ExerciseKind.Perimeter
            ? $"P = 2 × ({solution.Width} + {solution.Height}) = {solution.Measure(kind)}."
            : $"S = {solution.Width} × {solution.Height} = {solution.Measure(kind)}.";

    public void OpenHelp()
    {
        if (CanInteract) OpenDialog("help");
    }

    private void OpenDialog(string name)
    {
        dialog = name;
        NotifyAll();
    }

    public void CloseDialog()
    {
        if (!IsDialogOpen) return;
        dialog = null;
        NotifyAll();
    }

    private void OpenSettings()
    {
        DraftTheme = (int)settings.Theme;
        DraftDifficulty = (int)settings.Difficulty;
        DraftMode = (int)settings.Mode;
        DraftGridSize = GridSize.ToString();
        SettingsMessage = "";
        OpenDialog("settings");
    }

    private void ApplySettings()
    {
        if (!int.TryParse(DraftGridSize, out int size))
        {
            SetSettingsMessage("Введи размер сетки целым числом от 4 до 24.");
            return;
        }
        var updated = new AppSettings((TrainerMode)DraftMode, (AppTheme)DraftTheme, (Difficulty)DraftDifficulty,
            size, DragsPoints);
        if (!updated.IsValid)
        {
            SetSettingsMessage("Выбери параметры и размер сетки от 4 до 24.");
            return;
        }

        bool startsNewSeries = updated.GridSize != GridSize || updated.Difficulty != settings.Difficulty;
        if (startsNewSeries)
        {
            settings = updated;
            session.Reset();
            SetReportMessage("");
            ResetExample();
            UpdateGrid(learningRectangle);
            if (IsTesting)
            {
                session.EnsureExercise(settings, rectangle);
                ResetExerciseRectangle();
            }
        }
        else
        {
            settings = updated with { Mode = settings.Mode };
            SelectMode(updated.Mode);
        }
        stateMessage = startsNewSeries ? "Настройки применены. Начата новая серия." : "Настройки применены.";
        CloseDialog();
    }

    private void Save()
    {
        try
        {
            store.Save(session.Capture(settings, gridRectangle, IsLearning ? testingRectangle : null));
            stateMessage = "Состояние сохранено.";
            SetSettingsMessage(stateMessage);
            Notify(nameof(StateMessage));
            Notify(nameof(HasStateMessage));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            SetSettingsMessage("Не удалось сохранить состояние. Проверь доступ к папке приложения.");
        }
    }

    private void Load()
    {
        try
        {
            var state = store.Load();
            session.Restore(state);
            SetReportMessage("");
            settings = state.Settings;
            ResetExample();
            testingRectangle = state.TestingRectangle;
            if (IsLearning) learningRectangle = state.Rectangle;
            UpdateGrid(state.Rectangle);
            stateMessage = "Сохранённое состояние загружено.";
            dialog = null;
            NotifyAll();
        }
        catch (FileNotFoundException)
        {
            ReportLoadError("Сохранённого состояния ещё нет.");
        }
        catch (DirectoryNotFoundException)
        {
            ReportLoadError("Сохранённого состояния ещё нет.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            ReportLoadError("Не удалось загрузить состояние. Проверь файл state.json.");
        }
    }

    private void ReportLoadError(string message)
    {
        stateMessage = message;
        SetSettingsMessage(message);
        Notify(nameof(StateMessage));
        Notify(nameof(HasStateMessage));
    }

    private void SetSettingsMessage(string message)
    {
        SettingsMessage = message;
        Notify(nameof(SettingsMessage));
    }

    private void NotifyRectangle()
    {
        Notify(nameof(RectangleWidth)); Notify(nameof(RectangleHeight));
        Notify(nameof(Perimeter)); Notify(nameof(Area)); Notify(nameof(DimensionsText));
        Notify(nameof(PerimeterCalculation)); Notify(nameof(AreaCalculation));
        Notify(nameof(CellCountText));
        Notify(nameof(GridSelection));
        Notify(nameof(PracticeFeedback));
    }

    private void ResetExample()
    {
        exampleIndex = 0;
        exampleSolution = new(Math.Min(6, GridSize), 4);
        example = new(ExerciseKind.Area, exampleSolution.Measure(ExerciseKind.Area));
        learningRectangle = GridRectangle.Centered(exampleSolution.Width, exampleSolution.Height, GridSize);
        testingRectangle = null;
    }

    private void UpdateGrid(GridRectangle selection)
    {
        updatingState = true;
        try
        {
            Notify(nameof(GridSize));
            SetSelection(selection);
        }
        finally
        {
            updatingState = false;
        }
    }

    private void NotifyAll()
    {
        RefreshMatching();
        Notify(string.Empty);
    }
}
