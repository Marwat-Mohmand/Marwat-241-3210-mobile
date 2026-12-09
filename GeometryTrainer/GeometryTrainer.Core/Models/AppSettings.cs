// Import converters that control how C# values are written to JSON.
using System.Text.Json.Serialization;

// Put this file’s types in the GeometryTrainer.Core.Models namespace.
namespace GeometryTrainer.Core.Models;

// Define the named trainer mode choices including learning, testing.
public enum TrainerMode { Learning, Testing }
// Define the named app theme choices including light, dark.
public enum AppTheme { Light, Dark }
// Define the named difficulty choices including easy, normal, hard.
public enum Difficulty { Easy, Normal, Hard }

// Keep the geometry mode, appearance, difficulty, and grid options in one settings record.
public sealed record AppSettings(
    // Expose `Mode` as a record property with `TrainerMode.Learning` as the default.
    TrainerMode Mode = TrainerMode.Learning,
    // Expose `Theme` as a record property with `AppTheme.Light` as the default.
    AppTheme Theme = AppTheme.Light,
    // Expose `Difficulty` as a record property with `Difficulty.Normal` as the default.
    Difficulty Difficulty = Difficulty.Normal,
    // Expose `GridSize` as a record property with `12` as the default.
    int GridSize = 12,
    // Attach `JsonPropertyName` metadata to the declaration below.
    [property: JsonPropertyName("DraggingEnabled")] bool DragByPoints = true)
{
    // Use `4` as the fixed value for minimum grid size.
    public const int MinimumGridSize = 4;
    // Use `24` as the fixed value for maximum grid size.
    public const int MaximumGridSize = 24;

    // Expose `Enum.IsDefined(Mode) && Enum.IsDefined(Theme) && Enum.IsDefined(Difficulty)…` through `IsValid`.
    public bool IsValid =>
        // Call `IsDefined` with `Mode`.
        Enum.IsDefined(Mode) && Enum.IsDefined(Theme) && Enum.IsDefined(Difficulty)
        // Also require that `GridSize` matches `>= MinimumGridSize and <= MaximumGridSize`.
        && GridSize is >= MinimumGridSize and <= MaximumGridSize;
}
