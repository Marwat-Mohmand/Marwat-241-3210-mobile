using System.Text.Json;
using System.Text.Json.Serialization;
using GeometryTrainer.Core.Models;

namespace GeometryTrainer.Core.Services;

public sealed class JsonStateStore(string path)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        IgnoreReadOnlyProperties = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public bool Exists => File.Exists(path);

    public void Save(TrainingState state)
    {
        TrainingSession.Validate(state, new ExerciseGenerator());
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        var temporaryPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write))
                JsonSerializer.Serialize(stream, state, Options);
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    public TrainingState Load()
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > 65_536) throw new InvalidDataException("State file is too large.");
        var state = JsonSerializer.Deserialize<TrainingState>(stream, Options)
            ?? throw new InvalidDataException("State is empty.");
        if (state.Version == 1) return Upgrade(state);
        TrainingSession.Validate(state, new ExerciseGenerator());
        return state;
    }

    private static TrainingState Upgrade(TrainingState state)
    {
        // Older rounds lacked a question history. Keep the saved preferences and start a complete new round.
        if (state.Settings is not { IsValid: true } settings || !state.Rectangle.Fits(settings.GridSize))
            throw new InvalidDataException("Invalid legacy settings or dimensions.");

        var session = new TrainingSession(new ExerciseGenerator());
        var selection = state.Rectangle;
        if (settings.Mode == TrainerMode.Testing)
        {
            session.EnsureExercise(settings, new RectangleShape(selection.Width, selection.Height));
            int side = session.Current!.IsCorrect(new RectangleShape(2, 2)) ? 3 : 2;
            selection = GridRectangle.Centered(side, side, settings.GridSize);
        }
        return session.Capture(settings, selection);
    }
}
