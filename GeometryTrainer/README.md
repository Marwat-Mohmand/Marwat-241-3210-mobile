# GeometryTrainer — University Project 36

«Тренажёр определения периметра и площади прямоугольника»

This is a C# .NET 10 desktop application built with Avalonia XAML. The interface is in Russian. The code explanations in this folder are in simple English.

## What the app does

- **Режим обучения** opens with a solved 6 × 4 figure and its calculations. Choose **Новый пример** for a different worked problem. Adjust the figure to experiment and choose **К решению** to restore the example.
- **Проверка знаний** includes building rectangles and squares to a target perimeter or area and matching three figures to three values. In a matching task, choose a figure, then its value. Select **Проверить** and **Далее** after a correct answer.
- Use **За точки** to drag a corner or **За стороны** to drag an edge. Both methods snap to the grid. Number fields and sliders remain available. Square exercises keep the width and height equal.
- A round has **10 exercises** across six formats. First-try solutions earn 10 points and a solution after a mistake earns 5. Each wrong submission fades the heart by one step. The fourth ends the round with **Попробовать снова**. Solving all 10 unlocks **Следующие 10 вопросов**.
- At the end of a round, click **Сохранить PDF в «Загрузки»**. The app saves directly to Downloads and shows the filename. Each click creates a new copy. The report lists each solved question with the student's accepted answer and the correct answer. It also shows the round score and mistake count. Older saves keep their settings and start a fresh round.
- **Настройки** offers light and dark themes, three difficulty levels, and a square grid from 4 × 4 to 24 × 24. Changing difficulty or grid size starts a fresh series.
- **Сохранить** writes the applied settings, active exercise, partial matching answers, and progress to JSON. **Загрузить** restores that snapshot. The app also loads the last snapshot on startup.

## Open and run in VS Code

1. Choose **File → Open Folder**.
2. Open `C:\Marwat-241-3210-mobile\GeometryTrainer`.
3. Open **Run and Debug** with **Ctrl+Shift+D**.
4. Select **GeometryTrainer — build + run** in the top dropdown.
5. Press **F5**, or click the green triangle. A separate desktop window opens.
6. Change **Ширина** or **Высота** and watch the shape, perimeter and area change.

After the first build, use **GeometryTrainer — fast launch** when you have not changed the code. Use **build + run** after editing code. The build only compiles the GeometryTrainer application and its library, not the other homework projects.

You can also keep the entire repository open: the repository's `.vscode` folder contains the same two GeometryTrainer launch options alongside the earlier homework launchers. The project also has its own configuration, so it can be opened separately.

Install the Microsoft **C#** extension if it is missing. **C# Dev Kit** is optional. Avalonia's editor extension is optional for running the application; it can help when editing XAML.

## Environment check and installation commands

The desktop project uses .NET 10 and Avalonia **12.1.6**. The build has been verified with .NET SDK **10.0.404**.

On another computer, check:

```powershell
dotnet --list-sdks
dotnet new list avalonia
```

If .NET 10 is missing on Windows, install it, then reopen VS Code:

```powershell
winget install --id Microsoft.DotNet.SDK.10 --exact
```

If the Avalonia templates are missing:

```powershell
dotnet new install Avalonia.Templates@12.1.6
```

Templates are only needed to create new Avalonia projects. Running this existing project requires the .NET SDK and its NuGet packages. See the official [Avalonia installation guide](https://docs.avaloniaui.net/docs/get-started) and [Microsoft .NET downloads](https://dotnet.microsoft.com/download/dotnet/10.0).

## Build, test and run from a terminal

These commands assume the terminal is inside the **GeometryTrainer** folder:

```powershell
dotnet restore GeometryTrainer.slnx
dotnet build GeometryTrainer.slnx --no-restore
dotnet test GeometryTrainer.Tests/GeometryTrainer.Tests.csproj --no-build --no-restore
dotnet run --project GeometryTrainer.Desktop --no-build
```

The included `NuGet.Config` downloads public packages from NuGet and caches them under the repository's ignored `.dotnet/packages` folder. Internet is needed for the first restore. Future builds normally use the cache. On a restricted environment where .NET build-server connections are blocked, use:

```powershell
$env:MSBuildEnableWorkloadResolver = 'false'
dotnet build GeometryTrainer.slnx --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
```

The VS Code task already includes those build options. It does not require MAUI or a browser.

## A simple demonstration for your teacher

| Action | Width × height | Perimeter | Area |
| --- | --- | --- | --- |
| Open the first learning example | 6 × 4 | 20 units | 24 square units |
| Set width 8, height 3 | 8 × 3 | 22 units | 24 square units |
| Solve the first quiz task | 4 × 4 | 16 units | 16 square units |
| Set both sides to 12 | 12 × 12 | 48 units | 144 square units |

Click the grid to use Left and Right for width and Up and Down for height. In testing mode, Enter checks the answer. F1 opens help and Esc closes help or settings. The [university demo guide](DEMO.md) walks through the revised teacher examples.

## Structure

```text
GeometryTrainer/
  GeometryTrainer.Core/
    Models/                   # dimensions, settings, exercise and saved state
    Services/                 # formulas, exercises, scores and JSON storage
  GeometryTrainer.Desktop/
    Views/MainWindow.axaml
    Views/MainWindow.axaml.cs
    Views/RectangleGrid.cs
    ViewModels/
    Styles/Theme.axaml
  GeometryTrainer.Tests/      # formula, exercise, drag bounds and state tests
  .vscode/
  GeometryTrainer.slnx
  README.md
  LEARNING.md
```

Read [LEARNING.md](LEARNING.md) for a beginner explanation of the C# classes, events, commands and XAML bindings. Validation results and any environment limitations are recorded in [VERIFICATION.md](VERIFICATION.md).

On Windows the save file is `%LOCALAPPDATA%\GeometryTrainer\state.json`. It belongs to the current user. Build output, package caches and saved progress stay outside the tracked project files.
