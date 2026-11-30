# GeometryTrainer verification

## PDF folder selection, 30 November 2026

The Debug build completed with zero warnings and errors, and all **43 unit tests** passed. The failed-round screen opened the Windows folder chooser at Downloads. A native UI check confirmed the full path and both open buttons after saving. Concurrent saves wrote two valid PDFs into the test folder, preserved the existing file, and cleaned up temporary files.

Windows automation returned `failed to activate captured window` while confirming the chooser. File writing was verified directly against the same save method used by the dialog.

## Ten-question rounds, 30 November 2026

The .NET 10 Release build completed with zero warnings and errors. All **43 unit tests** passed. The native walkthrough verified all ten questions, four heart fades, the failure and retry path, the congratulations screen, and export after loading a saved result.

The Windows Save As dialog saved the completed round as a two-page A4 report. The completed and failed reports were rendered and checked for Russian text, question order, submitted answers, correct answers and readable formulas.

## Quiz layout revision, 28 November 2026

The .NET 10 Release build completed with zero warnings and zero errors. All **42 unit tests** and **20 native Avalonia checks** passed.

The native checks covered the perimeter, area and matching screens, wrong-answer retries, the fixed green action button changing from «Проверить» to «Далее», advancing by click and Enter, and reopening a solved question from a save. At 800 × 620, the full quiz grid and all three matching pairs fit above the footer.

## Teacher feedback revision, 27 November 2026

The .NET 10 Release build completed with zero warnings and errors. All **42 unit tests** passed, including the six exercise formats, the 24-question series, both resize modes, and reading a save from the previous version.

Fifteen checks in a native Avalonia window verified the worked example, corner and edge dragging, a square that keeps equal sides, and the first three quiz tasks. The checks also verified that incorrect pairs can be corrected, scores update once, and saving and switching modes preserve quiz progress.

With the default settings and a fresh series, the first three answers are a 4 × 4 square for perimeter 16, a 3 × 4 rectangle for area 12, and the perimeter pairs 4 × 2 → 12, 6 × 2 → 16, and 5 × 2 → 14. The Yandex sample was unavailable during verification. The three attached screenshots supplied the exercise format.

## All phases, 15 November 2026

The final solution built on Windows x64 with .NET SDK 10.0.404 and Avalonia 12.1.6. The build reported **0 warnings and 0 errors**. All **34 xUnit tests passed** with 0 failures and 0 skips. The native Avalonia smoke check passed all **20 assertions**.

| Phase | Evidence |
| --- | --- |
| 1 · Existing work | The Russian desktop window launched. The learning screen still showed 6 × 4, perimeter 20 and area 24. Numeric fields and sliders stayed synchronized and fractional input was rejected. The original 14 tests passed. |
| 2 · Learning and testing | Learning showed worked formulas. Testing showed a target and hid worked results. A wrong answer allowed retry, a correct answer enabled «Далее», and targets at all difficulty levels had a solution. |
| 3 · Dragging | Real mouse input moved the bottom-right corner from 6 × 4 to 8 × 5, with perimeter 26 and area 40. Unit tests exercised all four corners and the grid edges. The native check also verified that the drag checkbox disables pointer resizing. |
| 4 · Scores | A correct retry earned 5 points. First-try solutions earned 10. The progress bar advanced, double scoring was rejected, and the ten-exercise series could be reviewed before starting a new one. |
| 5 · Settings and JSON | Dark mode applied to the controls and grid. The application rejected grid size 3, tested both 4 × 4 and 20 × 20, and restored a saved 18 × 16 rectangle after shrinking the grid. JSON restored the mode, difficulty, active question, scores and settings. Corrupt JSON displayed an error and preserved the current state. |
| 6 · Verification and university demo | The solution and test suite passed. The real executable opened, the native smoke check exercised bindings and input, and the final light and dark renders showed complete score cards at the default window size. The demo script and English walkthrough are in [DEMO.md](DEMO.md) and [LEARNING.md](LEARNING.md). |

Enter checked the current question. F1 opened help, and Esc closed help and settings. The two existing VS Code profiles resolve to the desktop project and output. The full executable was launched directly in this run. An interactive VS Code F5 session was outside this test.

The first drag simulation passed control-relative coordinates to an API expecting window-relative coordinates. After correcting the simulation, both the native assertions and a real mouse drag passed. Visual review also caught the score card falling partly below the default window edge. The testing controls were compacted and the final render shows the full score card.

To reproduce the automated check from the GeometryTrainer folder, run `dotnet build GeometryTrainer.slnx` and `dotnet test GeometryTrainer.slnx --no-build`.

## Phase 1 verification, 12 November 2026

**PHASE 1 COMPLETE.** Verified on Windows x64 with .NET SDK 10.0.404 and Avalonia 12.1.6.

| # | Check | Final result |
| --- | --- | --- |
| 1 | .NET 10 solution build | Passed. The full rebuild and the build after the fixes both reported zero warnings and zero errors. |
| 2 | Existing unit tests | Passed. 14 passed, 0 failed, 0 skipped. |
| 3 | Desktop launch | Passed. `GeometryTrainer.Desktop.exe` opened the expected native window. |
| 4 | Russian interface | Passed. The window title, learning mode, controls and measurement labels are in Russian. |
| 5 | Grid and rectangle | Passed. The rendered window shows square cells, a blue rectangle, four corner markers and both side labels. |
| 6 | Width and height updates | Passed. Numeric entry and the slider update the grid, both controls and the result labels. |
| 7 | Perimeter and area | Passed. The displayed substitutions and results match both formulas. |
| 8 | Requested dimensions | Passed. All three requested sizes were exercised in the native window. |
| 9 | Invalid dimensions | Failed initially. After the fix, all 12 commit checks passed across the two fields. |
| 10 | Reusable calculation library | Passed. The formulas are in `GeometryTrainer.Core`. The compiled library has no Avalonia reference. |
| 11 | C# design | Passed. `RectangleShape` owns validated dimensions and raises `Changed` after a valid resize. The calculator and ViewModel have distinct responsibilities. |
| 12 | Structure and duplication | Passed. The review found one implementation of each formula and no unused source files. The input issues found during the review were corrected. |
| 13 | VS Code | Passed for launch configuration and build task. Both workspace layouts resolve to the verified desktop binary, and the configured build command succeeded. |

| Width × height | Perimeter | Area |
| --- | ---: | ---: |
| 3 × 4 | 14 units | 12 square units |
| 5 × 5 | 20 units | 25 square units |
| 2 × 8 | 20 units | 16 square units |

The numeric fields now accept whole numbers from 1 through 12. Pressing Enter or moving focus away after invalid input restores the last valid value. The checks covered zero, negative numbers, values above 12, fractions, letters and blank input. The height validation exception now identifies `height` as the invalid argument.

The Windows computer-use helper timed out. An isolated test harness opened the native Avalonia window, exercised its controls and captured a render for visual inspection. The VS Code check covered the profiles and their build command. An interactive F5 session remains untested.

To launch from VS Code, open the repository or the `GeometryTrainer` folder, press **Ctrl+Shift+D**, choose **GeometryTrainer — build + run**, then press **F5**. After a successful build, **GeometryTrainer — fast launch** opens the compiled app.

## Initial verification, 10 November 2026

Platform: Windows x64. SDK: .NET 10.0.403. Avalonia: 12.1.6.

### Environment

- .NET 10.0.400 and 10.0.403 were available.
- Avalonia templates were initially missing. `Avalonia.Templates@12.1.6` was installed into the repository's local tooling directory.
- NuGet restored the desktop and test packages into the ignored `.dotnet/packages` cache.

### Build and automated tests

The three-project solution builds with **0 warnings and 0 errors** using:

```powershell
dotnet build GeometryTrainer/GeometryTrainer.slnx --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
```

The xUnit project passed **14 tests**, with 0 failed and 0 skipped:

```powershell
dotnet test GeometryTrainer/GeometryTrainer.Tests/GeometryTrainer.Tests.csproj --no-build --no-restore
```

Tests cover rectangle and square formulas, sides of length one, the visible grid maximum, invalid sides, atomic resize validation, one change event per actual resize, swapping sides, null arguments, and large integer calculations.

The initial test run inside the restricted sandbox timed out connecting to testhost. Running the same tests outside that restriction passed in 176 ms. This was a test-runner process communication issue; no test expectations were weakened.

### Native desktop check

The actual Avalonia application was launched on Windows and inspected with the Windows computer-use tool. It displayed the Russian interface, grid, blue rectangle, four blue corner markers, dimension controls, formulas and green reset button.

Observed interactions:

- Start: 6 × 4, P = 20, S = 24.
- Square preset: 4 × 4, P = 16, S = 16; the explanation changes to the square explanation.
- Increase width: 5 × 4, P = 18, S = 20; both the numeric control and slider synchronise.
- The help button opens the Russian explanation; Esc closes it.
- After focusing the grid, the Right key changes 6 × 4 to 7 × 4, with P = 22 and S = 28.
- Changing the height slider to 3 updates the numeric field and gives 7 × 3, P = 20, S = 21.
- Swapping that rectangle gives 3 × 7 while preserving P = 20 and S = 21.
- F1 opens help from the grid; Esc closes it. Reset restores 6 × 4.
- Closing the first preview exits the application normally with exit code 0.

The final build was reopened and visually checked after spacing and colour refinements. The blue slider controls, green action button and full worked formulas are visible at the default window size. The final preview was left open for the user.

The native application's startup was exercised through `dotnet GeometryTrainer.Desktop.dll`. The helper's first attempt to launch the executable directly timed out; no application window had opened from that attempt. The subsequent .NET launch opened the desktop window successfully.

VS Code configurations are included both at repository level and inside the GeometryTrainer folder. Their JSON, launch paths and build-task references are checked separately from native UI testing.

### Phase boundary

This report covers Phase 1. Corner dragging, exercises, scores, statistics, settings screens, themes and JSON state persistence are not implemented or claimed as tested. The original design screenshot was not attached to the request, so the visual implementation was assessed against the written design requirements.
