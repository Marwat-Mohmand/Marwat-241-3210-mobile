// Import the interface and event types that report changes to properties.
using System.ComponentModel;
// Import tools for parsing and formatting numbers and dates by culture.
using System.Globalization;
// Import UI controls such as windows, buttons, and text inputs.
using Avalonia.Controls;
// Import keyboard and pointer events used by the window or grid.
using Avalonia.Input;
// Import the events that Avalonia routes through the control tree.
using Avalonia.Interactivity;
// Import native file pickers and storage locations such as Downloads.
using Avalonia.Platform.Storage;
// Import helpers for finding controls and their ancestors in the visual tree.
using Avalonia.VisualTree;
// Import the rectangle, exercise, and settings types used by the geometry trainer.
using GeometryTrainer.Core.Models;
// Import the report writer and its question data type.
using GeometryTrainer.Desktop.Reports;
// Import the view-model types that expose quiz state and actions to the window.
using GeometryTrainer.Desktop.ViewModels;

// Put this file’s types in the GeometryTrainer.Desktop.Views namespace.
namespace GeometryTrainer.Desktop.Views;

// Connect the Avalonia window’s input events and file picker to its geometry view model.
public partial class MainWindow : Window
{
    // Set up a new `MainWindow` instance and connect its starting values or handlers.
    public MainWindow()
    {
        // Load the XAML controls for this window.
        InitializeComponent();
        // NumericUpDown can handle Enter itself when it cannot parse the text.
        WidthInput.AddHandler(KeyDownEvent, DimensionKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
        // Register the handler so Avalonia forwards this event to it.
        HeightInput.AddHandler(KeyDownEvent, DimensionKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
        // Register the handler so Avalonia forwards this event to it.
        AddHandler(KeyDownEvent, QuizShortcut, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    // Restore the accepted dimension when keyboard input or focus leaves the numeric field.
    private void DimensionKeyDown(object? sender, KeyEventArgs e)
    {
        // Run this branch if `e.Key` equals `Key.Enter` and `sender` is a `NumericUpDown` available as `input`.
        if (e.Key == Key.Enter && sender is NumericUpDown input)
            // Call `RestoreDimension` with `input`.
            RestoreDimension(input);
    }

    // Restore the accepted dimension when keyboard input or focus leaves the numeric field.
    private void DimensionLostFocus(object? sender, FocusChangedEventArgs e)
    {
        // Run this branch if `sender` is a `NumericUpDown` available as `input` and `input.IsKeyboardFocusWithin` is false.
        if (sender is NumericUpDown input && !input.IsKeyboardFocusWithin)
            // Call `RestoreDimension` with `input`.
            RestoreDimension(input);
    }

    // Restore the accepted dimension when keyboard input or focus leaves the numeric field.
    private void RestoreDimension(NumericUpDown input)
    {
        // Stop here if `DataContext` matches `not MainWindowViewModel model`.
        if (DataContext is not MainWindowViewModel model) return;

        // Keep the committed field, slider and grid in sync with the accepted dimension.
        int dimension = input == WidthInput ? model.RectangleWidth : model.RectangleHeight;
        // Update the Avalonia value while preserving its existing binding.
        input.SetCurrentValue(NumericUpDown.ValueProperty, (decimal?)dimension);
        // Update the Avalonia value while preserving its existing binding.
        input.SetCurrentValue(NumericUpDown.TextProperty, dimension.ToString(CultureInfo.CurrentCulture));
    }

    // Respond to window-wide keyboard shortcuts.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Call `OnKeyDown` with `e`.
        base.OnKeyDown(e);
        // Stop here if `DataContext` matches `not MainWindowViewModel model`.
        if (DataContext is not MainWindowViewModel model) return;
        // Run this branch if `e.Key` equals `Key.F1`.
        if (e.Key == Key.F1) { model.OpenHelp(); e.Handled = true; }
        // Run this branch if `e.Key` equals `Key.Escape` and `model.IsDialogOpen` is true.
        if (e.Key == Key.Escape && model.IsDialogOpen) { model.CloseDialog(); e.Handled = true; }
    }

    // Allow the correct keyboard gesture to perform the current quiz action.
    private void QuizShortcut(object? sender, KeyEventArgs e)
    {
        // Stop here if `e.Key` differs from `Key.Enter` or `DataContext` matches
        // `not MainWindowViewModel { CanUseQuizAction: true, CanInteract: true } model`.
        if (e.Key != Key.Enter || DataContext is not MainWindowViewModel { CanUseQuizAction: true, CanInteract: true } model)
            // Leave this method because `e.Key` differs from `Key.Enter` or `DataContext` matches
            // `not MainWindowViewModel { CanUseQuizAction: true, CanInteract: true } model`.
            return;
        // Stop here if `e.Source` matches `not InputElement source` or `source is Button` is true or `Any` returns true.
        if (e.Source is not InputElement source || source is Button || source.GetVisualAncestors().OfType<Button>().Any())
            // Leave this method because `e.Source` matches `not InputElement source` or `source is Button` is true or `Any`
            // returns true.
            return;
        // Stop here if `e.Handled` is true and `Any` returns false and `source` is not `NumericUpDown`.
        if (e.Handled && !source.GetVisualAncestors().OfType<NumericUpDown>().Any() && source is not NumericUpDown)
            // Leave this method because `e.Handled` is true and `Any` returns false and `source` is not `NumericUpDown`.
            return;
        // Call `UseQuizAction` with `model`.
        UseQuizAction(model);
        // Set `e.Handled` to `true`.
        e.Handled = true;
    }

    // Perform the current quiz action and update focus for the student.
    private void QuizActionClicked(object? sender, RoutedEventArgs e)
    {
        // Run this branch if `DataContext` is a `MainWindowViewModel` available as `model`.
        if (DataContext is MainWindowViewModel model) UseQuizAction(model);
    }

    // Perform the current quiz action and update focus for the student.
    private void UseQuizAction(MainWindowViewModel model)
    {
        // Run this branch if `RunQuizAction` returns true.
        if (model.RunQuizAction())
        {
            // Set `MainScroll.Offset` to `default`.
            MainScroll.Offset = default;
            // Move keyboard focus to `QuizHeading`.
            QuizHeading.Focus();
        }
        // Otherwise, test whether `model.ShowsRoundResult` is true.
        else if (model.ShowsRoundResult)
        {
            // Move keyboard focus to `RoundHeading`.
            RoundHeading.Focus();
        }
        // Otherwise, test whether `model.CanGoNext` is true.
        else if (model.CanGoNext)
        {
            // Move keyboard focus to `QuizActionButton`.
            QuizActionButton.Focus();
        }
    }

    // Create the quiz report, save it in Downloads, and report the result.
    private async void DownloadReportClicked(object? sender, RoutedEventArgs e)
    {
        // Stop here if `DataContext` matches `not MainWindowViewModel { ShowsRoundResult: true, CanInteract: true } model`.
        if (DataContext is not MainWindowViewModel { ShowsRoundResult: true, CanInteract: true } model) return;
        // Call `SetReportSaving` with `true`.
        model.SetReportSaving(true);
        // Run the operation inside a try block so exceptions can be handled below.
        try
        {
            // Show `"Сохраняю PDF…"` as feedback in the window.
            model.SetReportMessage("Сохраняю PDF…");
            // Ask the system for Downloads and release the folder handle when this method ends.
            using var downloads = await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Downloads);
            // Run this branch if `downloads?.TryGetLocalPath()` matches `not { } folderPath`.
            if (downloads?.TryGetLocalPath() is not { } folderPath)
            {
                // Show `"Папка «Загрузки» недоступна. Проверь доступ к ней и попробуй ещё раз."` as feedback in the window.
                model.SetReportMessage("Папка «Загрузки» недоступна. Проверь доступ к ней и попробуй ещё раз.");
                // Leave this method because `downloads?.TryGetLocalPath()` matches `not { } folderPath`.
                return;
            }
            // Keep the result after awaiting calling `SaveAsync` with `folderPath`, `model.CreateRoundReport()` in `path`.
            string path = await RoundPdfReport.SaveAsync(folderPath, model.CreateRoundReport());
            // Show formatted text using `Path.GetFileName(path)` as feedback in the window.
            model.SetReportMessage($"Файл «{Path.GetFileName(path)}» сохранён в папке «Загрузки».");
        }
        // Handle UnauthorizedAccessException.
        catch (UnauthorizedAccessException)
        {
            // Show `"Нет разрешения на запись в папку «Загрузки»."` as feedback in the window.
            model.SetReportMessage("Нет разрешения на запись в папку «Загрузки».");
        }
        // Handle Exception when `ex` matches `IOException or NotSupportedException or InvalidOperationException or Win32E…`.
        catch (Exception ex) when (ex is IOException or NotSupportedException or InvalidOperationException or Win32Exception)
        {
            // Show `"Не удалось сохранить PDF. Попробуй ещё раз."` as feedback in the window.
            model.SetReportMessage("Не удалось сохранить PDF. Попробуй ещё раз.");
        }
        // Run this cleanup whether the operation succeeds or throws an exception.
        finally
        {
            // Call `SetReportSaving` with `false`.
            model.SetReportSaving(false);
        }
    }

    // Return the main scroll area to its starting position.
    private void ScrollToTop(object? sender, RoutedEventArgs e) => MainScroll.Offset = default;

    // Change the geometry layout flags to suit the current window size.
    private void WindowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        // Call `Set` with `"compact"`, `e.NewSize.Height < 740`.
        Classes.Set("compact", e.NewSize.Height < 740);
        // Call `Set` with `"tall"`, `e.NewSize.Height >= 820`.
        Classes.Set("tall", e.NewSize.Height >= 820);
    }

    // Pass the new grid rectangle from the view to the view model.
    private void GridRectangleResized(object? sender, GridRectangle rectangle)
    {
        // Run this branch if `DataContext` is a `MainWindowViewModel` available as `model`.
        if (DataContext is MainWindowViewModel model) model.ResizeFromGrid(rectangle);
    }

    // Use arrow-key input to adjust the rectangle on the grid.
    private void GridKeyDown(object? sender, KeyEventArgs e)
    {
        // Stop here if `DataContext` matches `not MainWindowViewModel { CanEditRectangle: true, CanInteract: true } model`.
        if (DataContext is not MainWindowViewModel { CanEditRectangle: true, CanInteract: true } model) return;
        // Choose the matching branch for `e.Key`.
        switch (e.Key)
        {
            // Handle the `Key.Left` case.
            case Key.Left: model.AdjustWidth(-1); break;
            // Handle the `Key.Right` case.
            case Key.Right: model.AdjustWidth(1); break;
            // Handle the `Key.Up` case.
            case Key.Up: model.AdjustHeight(1); break;
            // Handle the `Key.Down` case.
            case Key.Down: model.AdjustHeight(-1); break;
            // Handle the remaining switch cases here.
            default: return;
        }
        // Set `e.Handled` to `true`.
        e.Handled = true;
    }
}
