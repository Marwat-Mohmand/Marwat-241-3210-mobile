using System.Text.Json.Serialization;

namespace GeometryTrainer.Core.Models;

public enum TrainerMode { Learning, Testing }
public enum AppTheme { Light, Dark }
public enum Difficulty { Easy, Normal, Hard }

public sealed record AppSettings(
    TrainerMode Mode = TrainerMode.Learning,
    AppTheme Theme = AppTheme.Light,
    Difficulty Difficulty = Difficulty.Normal,
    int GridSize = 12,
    [property: JsonPropertyName("DraggingEnabled")] bool DragByPoints = true)
{
    public const int MinimumGridSize = 4;
    public const int MaximumGridSize = 24;

    public bool IsValid =>
        Enum.IsDefined(Mode) && Enum.IsDefined(Theme) && Enum.IsDefined(Difficulty)
        && GridSize is >= MinimumGridSize and <= MaximumGridSize;
}
