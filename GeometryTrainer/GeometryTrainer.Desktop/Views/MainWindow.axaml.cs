using System.ComponentModel;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using GeometryTrainer.Core.Models;
using GeometryTrainer.Desktop.Reports;
using GeometryTrainer.Desktop.ViewModels;

namespace GeometryTrainer.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        // NumericUpDown can handle Enter itself when it cannot parse the text.
        WidthInput.AddHandler(KeyDownEvent, DimensionKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
        HeightInput.AddHandler(KeyDownEvent, DimensionKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(KeyDownEvent, QuizShortcut, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private void DimensionKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is NumericUpDown input)
            RestoreDimension(input);
    }

    private void DimensionLostFocus(object? sender, FocusChangedEventArgs e)
    {
        if (sender is NumericUpDown input && !input.IsKeyboardFocusWithin)
            RestoreDimension(input);
    }

    private void RestoreDimension(NumericUpDown input)
    {
        if (DataContext is not MainWindowViewModel model) return;

        // Keep the committed field, slider and grid in sync with the accepted dimension.
        int dimension = input == WidthInput ? model.RectangleWidth : model.RectangleHeight;
        input.SetCurrentValue(NumericUpDown.ValueProperty, (decimal?)dimension);
        input.SetCurrentValue(NumericUpDown.TextProperty, dimension.ToString(CultureInfo.CurrentCulture));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (DataContext is not MainWindowViewModel model) return;
        if (e.Key == Key.F1) { model.OpenHelp(); e.Handled = true; }
        if (e.Key == Key.Escape && model.IsDialogOpen) { model.CloseDialog(); e.Handled = true; }
    }

    private void QuizShortcut(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainWindowViewModel { CanUseQuizAction: true, CanInteract: true } model)
            return;
        if (e.Source is not InputElement source || source is Button || source.GetVisualAncestors().OfType<Button>().Any())
            return;
        if (e.Handled && !source.GetVisualAncestors().OfType<NumericUpDown>().Any() && source is not NumericUpDown)
            return;
        UseQuizAction(model);
        e.Handled = true;
    }

    private void QuizActionClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel model) UseQuizAction(model);
    }

    private void UseQuizAction(MainWindowViewModel model)
    {
        if (model.RunQuizAction())
        {
            MainScroll.Offset = default;
            QuizHeading.Focus();
        }
        else if (model.ShowsRoundResult)
        {
            RoundHeading.Focus();
        }
        else if (model.CanGoNext)
        {
            QuizActionButton.Focus();
        }
    }

    private async void DownloadReportClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel { ShowsRoundResult: true, CanInteract: true } model) return;
        model.SetReportSaving(true);
        try
        {
            model.SetReportMessage("Сохраняю PDF…");
            using var downloads = await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Downloads);
            if (downloads?.TryGetLocalPath() is not { } folderPath)
            {
                model.SetReportMessage("Папка «Загрузки» недоступна. Проверь доступ к ней и попробуй ещё раз.");
                return;
            }
            string path = await RoundPdfReport.SaveAsync(folderPath, model.CreateRoundReport());
            model.SetReportMessage($"Файл «{Path.GetFileName(path)}» сохранён в папке «Загрузки».");
        }
        catch (UnauthorizedAccessException)
        {
            model.SetReportMessage("Нет разрешения на запись в папку «Загрузки».");
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or InvalidOperationException or Win32Exception)
        {
            model.SetReportMessage("Не удалось сохранить PDF. Попробуй ещё раз.");
        }
        finally
        {
            model.SetReportSaving(false);
        }
    }

    private void ScrollToTop(object? sender, RoutedEventArgs e) => MainScroll.Offset = default;

    private void WindowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        Classes.Set("compact", e.NewSize.Height < 740);
        Classes.Set("tall", e.NewSize.Height >= 820);
    }

    private void GridRectangleResized(object? sender, GridRectangle rectangle)
    {
        if (DataContext is MainWindowViewModel model) model.ResizeFromGrid(rectangle);
    }

    private void GridKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainWindowViewModel { CanEditRectangle: true, CanInteract: true } model) return;
        switch (e.Key)
        {
            case Key.Left: model.AdjustWidth(-1); break;
            case Key.Right: model.AdjustWidth(1); break;
            case Key.Up: model.AdjustHeight(1); break;
            case Key.Down: model.AdjustHeight(-1); break;
            default: return;
        }
        e.Handled = true;
    }
}
