// Import the JSON serializer or JSON error types used by the app.
using System.Text.Json;
// Import converters that control how C# values are written to JSON.
using System.Text.Json.Serialization;

// Put this file’s types in the StudentFinance.Core namespace.
namespace StudentFinance.Core;

// Persist or restore a finance ledger as validated JSON.
public sealed class LedgerStore(string path)
{
    // Use `32 * 1024` multiplied by `1024` as the fixed value for maximum backup bytes.
    public const int MaximumBackupBytes = 32 * 1024 * 1024;
    // Keep a new value of the expected type in `Options` for this class to reuse.
    private static readonly JsonSerializerOptions Options = new()
    {
        // Set `WriteIndented` to `true`.
        WriteIndented = true,
        // Set `Converters` to `{ new JsonStringEnumConverter(allowIntegerValues: false) }`.
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    // Load when this method is called.
    public Ledger Load()
    {
        // Try to read the saved file and handle the cases where it is unavailable.
        try
        {
            // Use `input` for the result of calling `OpenRead` with `path` and dispose of it when the scope ends.
            using var input = File.OpenRead(path);
            // Return the result of calling `Read` with `input`.
            return Read(input);
        }
        // Use the described fallback when there is no saved file to open.
        catch (FileNotFoundException) { return Ledger.Empty; }
        // Use the described fallback when the save folder does not exist yet.
        catch (DirectoryNotFoundException) { return Ledger.Empty; }
    }

    // Read when this method is called.
    public static Ledger Read(Stream input)
    {
        // Reject the input if `input.CanSeek` is true and `input.Length` is greater than `MaximumBackupBytes`.
        if (input.CanSeek && input.Length > MaximumBackupBytes)
            // Signal the problem by throwing a new `InvalidDataException` using `"Backup is too large."`.
            throw new InvalidDataException("Backup is too large.");
        // Keep the result of calling `Deserialize` with `input`, `Options`, falling back to
        // `throw new InvalidDataException("Backup is empty.")` if it is null in `ledger`.
        var ledger = JsonSerializer.Deserialize<Ledger>(input, Options)
            ?? throw new InvalidDataException("Backup is empty.");
        // Call `Validate`.
        ledger.Validate();
        // Return `ledger`.
        return ledger;
    }

    // Write when this method is called.
    public static void Write(Stream output, Ledger ledger)
    {
        // Call `Validate`.
        ledger.Validate();
        // Write the current data in JSON format.
        JsonSerializer.Serialize(output, ledger, Options);
    }

    // Write `path` through `AtomicFile`.
    public void Save(Ledger ledger) => AtomicFile.Write(path, output => Write(output, ledger));
}
