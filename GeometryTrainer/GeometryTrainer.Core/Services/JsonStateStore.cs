// Import the JSON serializer or JSON error types used by the app.
using System.Text.Json;
// Import converters that control how C# values are written to JSON.
using System.Text.Json.Serialization;
// Import the rectangle, exercise, and settings types used by the geometry trainer.
using GeometryTrainer.Core.Models;

// Put this file’s types in the GeometryTrainer.Core.Services namespace.
namespace GeometryTrainer.Core.Services;

// Read, validate, and save the geometry trainer’s JSON state on disk.
public sealed class JsonStateStore(string path)
{
    // Keep a new value of the expected type in `Options` for this class to reuse.
    private static readonly JsonSerializerOptions Options = new()
    {
        // Set `WriteIndented` to `true`.
        WriteIndented = true,
        // Set `IgnoreReadOnlyProperties` to `true`.
        IgnoreReadOnlyProperties = true,
        // Set `Converters` to `{ new JsonStringEnumConverter(allowIntegerValues: false) }`.
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    // Expose the result of calling `Exists` with `path` through `Exists`.
    public bool Exists => File.Exists(path);

    // Save when this method is called.
    public void Save(TrainingState state)
    {
        // Call `Validate` with `state`, `new ExerciseGenerator()`.
        TrainingSession.Validate(state, new ExerciseGenerator());
        // Keep the result of calling `GetFullPath` with `path` in `fullPath`.
        var fullPath = Path.GetFullPath(path);
        // Ensure the destination directory exists.
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        // Choose a unique path for the temporary write before replacing or publishing the finished file.
        var temporaryPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        // Try to write the file and let the handlers report any failure.
        try
        {
            // Use a new `FileStream` using `temporaryPath`, `FileMode.CreateNew`, `FileAccess.Write` in `stream` here and
            // dispose of it at the end of the block.
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write))
                // Write the current data in JSON format.
                JsonSerializer.Serialize(stream, state, Options);
            // Move the completed file into its destination.
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        // Run this cleanup whether the operation succeeds or throws an exception.
        finally
        {
            // Run this branch if `Exists` returns true.
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    // Load when this method is called.
    public TrainingState Load()
    {
        // Use `stream` for the result of calling `OpenRead` with `path` and dispose of it when the scope ends.
        using var stream = File.OpenRead(path);
        // Reject the input if `stream.Length` is greater than `65_536`.
        if (stream.Length > 65_536) throw new InvalidDataException("State file is too large.");
        // Keep the result of calling `Deserialize` with `stream`, `Options`, falling back to
        // `throw new InvalidDataException("State is empty.")` if it is null in `state`.
        var state = JsonSerializer.Deserialize<TrainingState>(stream, Options)
            ?? throw new InvalidDataException("State is empty.");
        // If `state.Version` equals `1`, return the result of calling `Upgrade` with `state`.
        if (state.Version == 1) return Upgrade(state);
        // Call `Validate` with `state`, `new ExerciseGenerator()`.
        TrainingSession.Validate(state, new ExerciseGenerator());
        // Return `state`.
        return state;
    }

    // Convert an older saved state while retaining compatible preferences.
    private static TrainingState Upgrade(TrainingState state)
    {
        // Older rounds lacked a question history. Keep the saved preferences and start a complete new round.
        if (state.Settings is not { IsValid: true } settings || !state.Rectangle.Fits(settings.GridSize))
            // Signal the problem by throwing a new `InvalidDataException` using `"Invalid legacy settings or dimensions."`.
            throw new InvalidDataException("Invalid legacy settings or dimensions.");

        // Keep a new `TrainingSession` in `session`.
        var session = new TrainingSession(new ExerciseGenerator());
        // Keep `state.Rectangle` in `selection`.
        var selection = state.Rectangle;
        // Run this branch if `settings.Mode` equals `TrainerMode.Testing`.
        if (settings.Mode == TrainerMode.Testing)
        {
            // Call `EnsureExercise` with `settings`, `new RectangleShape(selection.Width, selection.Height)`.
            session.EnsureExercise(settings, new RectangleShape(selection.Width, selection.Height));
            // Keep `3` or `2` based on the condition in `side`.
            int side = session.Current!.IsCorrect(new RectangleShape(2, 2)) ? 3 : 2;
            // Set `selection` to the result of calling `Centered` with `side`, `side`, `settings.GridSize`.
            selection = GridRectangle.Centered(side, side, settings.GridSize);
        }
        // Return the result of calling `Capture` with `settings`, `selection`.
        return session.Capture(settings, selection);
    }
}
