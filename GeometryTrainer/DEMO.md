# GeometryTrainer — University demonstration

Project 36. A Russian desktop trainer for the perimeter and area of a rectangle.

## Five-minute demo

1. Launch **GeometryTrainer — build + run** from **Run and Debug** in VS Code. Use **fast launch** after the first build if the source is unchanged.
2. Open **Режим обучения**. The solved figure and formula appear immediately. Change its size and compare the live calculation with the example answer. Select **К решению**, then **Новый пример**.
3. Select **За точки** and drag a blue corner. Then select **За стороны** and pull one of the blue edge handles. Show that they change the same figure and update the displayed dimensions.
4. Open **Проверка знаний** with the default settings and a new series. The question and target are above the grid. For perimeter 16, build a 4 × 4 square and select **Проверить**. The green button at the bottom becomes **Далее** after a correct answer. Advance to area 12, build 3 × 4 or 2 × 6, then check and advance again.
5. The third task matches figures to perimeters. Click the 4 × 2 figure and then **12 ед.** Match 6 × 2 to **16 ед.** and 5 × 2 to **14 ед.** Check the pairs together. Select **Далее** to reach question 4 and show the progress through the 10 questions.
6. Open **Настройки**, choose **Тёмная**, and select **Применить**. Open settings again and select **Сохранить**. Change the figure, then select **Загрузить** to show the saved theme, task, rectangle and score returning. The app also restores the snapshot on the next launch.

At the result screen, click **Сохранить PDF в «Загрузки»**. Open Downloads to find the filename shown beneath the button. Select **Следующие 10 вопросов** after passing or **Попробовать снова** if the heart is empty.

## What to explain about the code

| File or class | How to explain it |
| --- | --- |
| `RectangleShape` | Owns the width and height, validates changes and raises an event when the size changes. |
| `GeometryCalculator` | Computes perimeter and area using C# methods in the shared Core library. |
| `ExerciseGenerator` and `TrainingSession` | Pick solvable targets, check the student's geometry and advance through a series. |
| `ScoreManager` | Stores mistakes and counts points without any dependency on the desktop UI. |
| `GridRectangle` and `RectangleGrid` | Keep rectangle coordinates on the grid and connect pointer movement to resizing. |
| `MainWindowViewModel` and `MainWindow.axaml` | Connect the controls and labels through data bindings. Both input methods edit the same shape. |
| `JsonStateStore` | Writes and validates a JSON snapshot of the settings, figure and exercise series. |

Before the demonstration, run the tests and open the desktop once. Follow the [build and run instructions](README.md).
